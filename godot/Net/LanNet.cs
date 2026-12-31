using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace HockeyManagerSimulator.Net;

/// <summary>
/// The local network under the online match — the Godot build's side of the protocol the web app's native sockets
/// speak (desktop/lan.cjs on Windows, LanNetPlugin.java on Android; see src/net/lan.ts), so a Godot build plays them:
/// <list type="bullet">
/// <item>host: a TCP server on port 47810 (the next free one up to 47815) for one guest at a time — the next ones are
/// told <c>{"t":"busy"}</c> — and a UDP broadcast «a game is here» once a second to every local network (port 47811);</item>
/// <item>join: a TCP connection to the host's address (6 seconds to answer);</item>
/// <item>messages: one JSON object per line (UTF-8);</item>
/// <item>scan: listens for the hosts' broadcasts; a game not heard for 4.5 seconds leaves the list.</item>
/// </list>
/// Pure .NET (no Godot): the sockets work on their own threads, <see cref="TryNext"/> hands their events to the main
/// loop in order. godot/tests/online-lan plays it against desktop/lan.cjs.
/// </summary>
public sealed class LanNet : IDisposable
{
    public const int Port = 47810, BeaconPort = 47811, PortSpan = 6;
    public const double RoomTtlMs = 4500;
    public enum Kind { Peer, Message, Closed, Found }
    public readonly record struct Event(Kind Type, string Data = "", string Host = "");
    /// <summary>A game found on the network (the beacon's fields).</summary>
    public sealed record Room(string Host, int Port, string Name, string? Team, string App, int V, bool Busy, double Seen);

    private readonly ConcurrentQueue<Event> _events = new();
    private readonly object _gate = new();
    private TcpListener? _server;
    private Link? _link;
    private UdpClient? _beaconSock, _scanSock;
    private Timer? _beaconTimer;
    private volatile string _beacon = "";
    private bool _disposed;
    private readonly Dictionary<string, Room> _rooms = new();
    /// <summary>Where the beacons go (tests point it at a free port).</summary>
    public int BeaconTarget { get; set; } = BeaconPort;
    /// <summary>The port the game listens on (0: not hosting).</summary>
    public int HostPort { get; private set; }
    public bool Hosting => _server != null;
    public bool Connected { get { lock (_gate) return _link != null; } }

    public bool TryNext(out Event e) => _events.TryDequeue(out e);
    private void Emit(Event e) { if (!_disposed) _events.Enqueue(e); }

    /* ---------------- the connection ---------------- */
    private sealed class Link
    {
        public readonly TcpClient Client;
        private readonly NetworkStream _stream;
        private readonly BlockingCollection<byte[]> _out = new(new ConcurrentQueue<byte[]>());
        private readonly LanNet _net;
        private int _closed;
        public string Why = "";
        public Link(LanNet net, TcpClient client)
        {
            _net = net; Client = client; client.NoDelay = true;
            try { client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true); } catch (SocketException) { }
            _stream = client.GetStream();
        }
        /// <summary>The reading and writing threads (after the link is the current one: no early line is lost).</summary>
        public void Start()
        {
            new Thread(ReadLoop) { IsBackground = true, Name = "LAN read" }.Start();
            new Thread(WriteLoop) { IsBackground = true, Name = "LAN write" }.Start();
        }
        public void Send(string line) { if (Volatile.Read(ref _closed) == 0) try { _out.Add(Encoding.UTF8.GetBytes(line + "\n")); } catch (InvalidOperationException) { } }
        private void WriteLoop()
        {
            try { foreach (var b in _out.GetConsumingEnumerable()) _stream.Write(b, 0, b.Length); }
            catch (Exception e) when (e is IOException or ObjectDisposedException or SocketException or InvalidOperationException) { if (Why.Length == 0) Why = e.Message; Drop(); }
        }
        private void ReadLoop()
        {
            var buf = new byte[65536]; var line = new MemoryStream();
            try
            {
                while (true)
                {
                    int n = _stream.Read(buf, 0, buf.Length);
                    if (n <= 0) break;
                    int start = 0;
                    for (int i = 0; i < n; i++)
                    {
                        if (buf[i] != (byte)'\n') continue;
                        line.Write(buf, start, i - start); start = i + 1;
                        var text = Encoding.UTF8.GetString(line.GetBuffer(), 0, (int)line.Length).TrimEnd('\r');
                        line.SetLength(0);
                        if (text.Length > 0) _net.Received(this, text);
                    }
                    line.Write(buf, start, n - start);
                    if (line.Length > 8_000_000) { Why = "слишком длинное сообщение"; break; }
                }
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException or SocketException or InvalidOperationException) { if (Why.Length == 0) Why = e.Message; }
            Drop();
        }
        /// <summary>The socket gone (either end): once.</summary>
        public void Drop()
        {
            if (Interlocked.Exchange(ref _closed, 1) != 0) return;
            _out.CompleteAdding();
            try { Client.Close(); } catch (Exception) { }
            _net.Dropped(this);
        }
        /// <summary>This side closes: what is queued still goes, then the socket.</summary>
        public void End()
        {
            if (Volatile.Read(ref _closed) != 0) return;
            _out.CompleteAdding();
            Task.Delay(300).ContinueWith(_ => { if (Interlocked.Exchange(ref _closed, 1) == 0) try { Client.Close(); } catch (Exception) { } });
        }
    }
    private void Received(Link l, string line) { lock (_gate) if (_link != l) return; Emit(new Event(Kind.Message, line)); }
    private void Dropped(Link l)
    {
        lock (_gate) { if (_link != l) return; _link = null; }
        Emit(new Event(Kind.Closed, l.Why.Length > 0 ? l.Why : "соединение закрыто"));
    }

    /* ---------------- host ---------------- */
    /// <summary>Opens the game: listens for a guest and tells the network about it. Returns the port.</summary>
    public int Host(string beacon, int port = Port)
    {
        StopHost();
        _beacon = beacon;
        Exception? last = null;
        for (int p = port; p < port + PortSpan; p++)
        {
            var srv = new TcpListener(IPAddress.Any, p);
            try { srv.ExclusiveAddressUse = true; } catch (Exception) { }
            try { srv.Start(); } catch (SocketException e) { last = e; continue; }
            _server = srv; HostPort = ((IPEndPoint)srv.LocalEndpoint).Port;
            _ = AcceptLoop(srv);
            StartBeacon();
            return HostPort;
        }
        throw new IOException("порт занят" + (last != null ? ": " + last.Message : ""), last);
    }
    private async Task AcceptLoop(TcpListener srv)
    {
        while (_server == srv)
        {
            TcpClient c;
            try { c = await srv.AcceptTcpClientAsync().ConfigureAwait(false); }
            catch (Exception) { return; }
            bool busy;
            lock (_gate) busy = _link != null;
            if (busy || _server != srv)
            {
                // one guest at a time: the next one hears the game is taken
                try { var b = Encoding.UTF8.GetBytes("{\"t\":\"busy\"}\n"); c.GetStream().Write(b, 0, b.Length); await Task.Delay(200).ConfigureAwait(false); } catch (Exception) { }
                try { c.Close(); } catch (Exception) { }
                continue;
            }
            var link = new Link(this, c);
            lock (_gate) _link = link;
            Emit(new Event(Kind.Peer));
            link.Start();
        }
    }
    /// <summary>What the beacon says now (the club picked, busy once a guest is in).</summary>
    public void Beacon(string beacon) => _beacon = beacon;
    public void StopHost()
    {
        StopBeacon();
        var s = _server; _server = null; HostPort = 0;
        try { s?.Stop(); } catch (Exception) { }
    }
    private void StartBeacon()
    {
        StopBeacon();
        try
        {
            var s = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
            _beaconSock = s;
            _beaconTimer = new Timer(_ => Say(s), null, 0, 1000);
        }
        catch (SocketException) { /* no broadcast here: the address is typed by hand */ }
    }
    private void Say(UdpClient s)
    {
        var bytes = Encoding.UTF8.GetBytes(_beacon);
        foreach (var addr in Broadcasts())
            try { s.Send(bytes, bytes.Length, new IPEndPoint(addr, BeaconTarget)); } catch (Exception) { }
    }
    private void StopBeacon()
    {
        _beaconTimer?.Dispose(); _beaconTimer = null;
        try { _beaconSock?.Close(); } catch (Exception) { }
        _beaconSock = null;
    }

    /* ---------------- guest ---------------- */
    /// <summary>Connects to a host (6 seconds to answer).</summary>
    public async Task Join(string host, int port = Port)
    {
        Close();
        var c = new TcpClient();
        using var cts = new CancellationTokenSource(6000);
        try { await c.ConnectAsync(host, port, cts.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) { c.Dispose(); throw new TimeoutException("нет ответа за 6 секунд"); }
        catch (Exception) { c.Dispose(); throw; }
        var link = new Link(this, c);
        lock (_gate) _link = link;
        link.Start();
    }
    /// <summary>A line to the other player (no-op without a connection).</summary>
    public void Send(string line) { Link? l; lock (_gate) l = _link; l?.Send(line); }
    /// <summary>The connection closes from this side (no «closed» event: the caller knows).</summary>
    public void Close()
    {
        Link? l; lock (_gate) { l = _link; _link = null; }
        l?.End();
    }

    /* ---------------- scan ---------------- */
    public void Scan(int port = BeaconPort)
    {
        if (_scanSock != null) return;
        var s = new UdpClient();
        try
        {
            s.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            s.Client.Bind(new IPEndPoint(IPAddress.Any, port));
        }
        catch (SocketException) { s.Dispose(); throw; }
        _scanSock = s;
        _ = ScanLoop(s);
    }
    private async Task ScanLoop(UdpClient s)
    {
        while (_scanSock == s)
        {
            try { var r = await s.ReceiveAsync().ConfigureAwait(false); Emit(new Event(Kind.Found, Encoding.UTF8.GetString(r.Buffer), r.RemoteEndPoint.Address.ToString())); }
            catch (Exception) { if (_scanSock != s) return; await Task.Delay(200).ConfigureAwait(false); }
        }
    }
    public void StopScan() { var s = _scanSock; _scanSock = null; try { s?.Close(); } catch (Exception) { } lock (_rooms) _rooms.Clear(); }

    /// <summary>A beacon heard (a «found» event) into the list; false: not one of ours.</summary>
    public bool Heard(string host, string data, double nowMs)
    {
        try
        {
            if (JsonNode.Parse(data) is not JsonObject b || (string?)b["khl"] != "lan") return false;
            int port = b["port"] is JsonValue pv && pv.TryGetValue<double>(out var pd) && pd > 0 ? (int)pd : Port;
            string S(string k) => b[k] is JsonValue v && v.TryGetValue<string>(out var x) ? x : "";
            int ver = b["v"] is JsonValue vv && vv.TryGetValue<double>(out var vd) ? (int)vd : 0;
            bool busy = b["busy"] is JsonValue bv && bv.TryGetValue<bool>(out var bb) && bb;
            var name = S("name"); var team = S("team");
            lock (_rooms) _rooms[host + ":" + port] = new Room(host, port, name.Length > 0 ? name : "Игрок", team.Length > 0 ? team : null, S("app"), ver, busy, nowMs);
            return true;
        }
        catch (Exception) { return false; }
    }
    /// <summary>The games heard in the last 4.5 seconds, by name.</summary>
    public List<Room> Rooms(double nowMs)
    {
        lock (_rooms)
        {
            foreach (var k in _rooms.Where(x => nowMs - x.Value.Seen > RoomTtlMs).Select(x => x.Key).ToList()) _rooms.Remove(k);
            return _rooms.Values.OrderBy(r => r.Name, StringComparer.CurrentCulture).ToList();
        }
    }

    /* ---------------- this device on the networks ---------------- */
    private static IEnumerable<(IPAddress Ip, IPAddress? Mask)> Ipv4()
    {
        var list = new List<(IPAddress, IPAddress?)>();
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var a in nic.GetIPProperties().UnicastAddresses)
                    if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address)) list.Add((a.Address, a.IPv4Mask));
            }
        }
        catch (Exception) { /* some phones refuse the list: the route below still knows this device's address */ }
        if (list.Count == 0)
            try
            {
                using var probe = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                probe.Connect("192.168.255.255", 9); // no packet goes: only the route is looked up
                if (probe.LocalEndPoint is IPEndPoint ep && !IPAddress.IsLoopback(ep.Address) && !ep.Address.Equals(IPAddress.Any)) list.Add((ep.Address, IPAddress.Parse("255.255.255.0")));
            }
            catch (Exception) { }
        return list;
    }
    /// <summary>This device's IPv4 addresses on its networks (no loopback).</summary>
    public static List<string> Addresses() => Ipv4().Select(x => x.Ip.ToString()).Distinct().ToList();
    /// <summary>Where the beacons go: each network's broadcast address (a phone's hotspot, a VPN), the general one and this device.</summary>
    public static List<IPAddress> Broadcasts()
    {
        // (and this device itself: two copies of the game on one computer find each other too)
        var set = new List<IPAddress> { IPAddress.Broadcast, IPAddress.Loopback };
        foreach (var (ip, mask) in Ipv4())
        {
            if (mask == null || mask.Equals(IPAddress.Any)) continue;
            var a = ip.GetAddressBytes(); var m = mask.GetAddressBytes(); var b = new byte[4];
            for (int i = 0; i < 4; i++) b[i] = (byte)((a[i] & m[i]) | (~m[i] & 255));
            var addr = new IPAddress(b);
            if (!set.Contains(addr)) set.Add(addr);
        }
        return set;
    }
    /// <summary>«192.168.1.5» or «192.168.1.5:47811» → host and port (null: not an address; OnlineScreen parseAddress).</summary>
    public static (string Host, int Port)? ParseAddress(string s)
    {
        var t = System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"^\w+://", "");
        t = System.Text.RegularExpressions.Regex.Replace(t, "/.*$", "");
        var m = System.Text.RegularExpressions.Regex.Match(t, @"^([a-zA-Z0-9.\-]+)(?::(\d{2,5}))?$");
        if (!m.Success) return null;
        int port = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture) : Port;
        if (port < 1 || port > 65535) return null;
        return (m.Groups[1].Value, port);
    }

    public void Dispose()
    {
        StopHost(); StopScan();
        Link? l; lock (_gate) { l = _link; _link = null; }
        l?.Drop();
        _disposed = true;
    }
}
