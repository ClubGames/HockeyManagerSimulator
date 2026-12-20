// The Godot build's online lobby over real sockets (godot/Net/LanNet.cs + OnlineSession.cs):
// 1. a Godot host and a Godot guest on this machine: hello, clubs, settings, «ready», start, a match message, the
//    ping's round trip, a third device told the game is busy, an older build refused with a clear message;
// 2. against the web app's own lobby on the Windows app's own sockets (desktop/lan.cjs + src/net/session.ts, see
//    peer.mjs) both ways: the Godot build finds the web host's beacon and joins it; the web guest finds the Godot
//    host's beacon and joins it — they reach the match;
// 3. a match between two Godot devices as the screens run it: each side's online-match.js kernel in Jint
//    (InteractiveShootoutKernel.Online), its lines over LanNet through OnlineSession — the guest steers his skater,
//    the intermission has the same score on both and waits for both players, the second period begins.
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
using HockeyManagerSimulator.Net;

static void Check(bool ok, string what) { if (!ok) throw new Exception(what); }
// a result line, also as a notice on the CI run (its log is not always downloadable)
static void Note(string s) { Console.WriteLine(s); Console.WriteLine("::notice title=online-lan::" + s.Replace("%", "%25").Replace("\n", "%0A")); }
var clock = Stopwatch.StartNew();
double Now() => clock.Elapsed.TotalMilliseconds;

static JsonObject Pack(string id, string shortName)
{
    var players = new JsonArray();
    string[] pos = { "C", "LW", "RW", "D", "D", "C", "G" };
    for (int i = 0; i < pos.Length; i++)
        players.Add(new JsonObject { ["id"] = $"{id}-{i}", ["name"] = $"Игрок {i}", ["position"] = pos[i], ["overall"] = 60 + i, ["skills"] = new JsonObject { ["skating"] = 70 } });
    return new JsonObject
    {
        ["mod"] = new JsonObject { ["id"] = "HL_2627", ["name"] = "ХЛ", ["version"] = "1" },
        ["team"] = new JsonObject { ["id"] = id, ["name"] = "Клуб " + shortName, ["short"] = shortName, ["city"] = "Город", ["primaryColor"] = "#123456", ["secondaryColor"] = "#ffffff" },
        ["players"] = players,
        ["lineup"] = new JsonObject { ["F"] = new JsonArray(new JsonArray($"{id}-0", $"{id}-1", $"{id}-2")), ["D"] = new JsonArray(new JsonArray($"{id}-3", $"{id}-4")), ["starterG"] = $"{id}-6", ["backupG"] = null },
        ["hash"] = "x",
    };
}
Check(OnlineSession.ValidPack(Pack("a", "AAA")), "a test club is not valid");
Check(!OnlineSession.ValidPack(new JsonObject { ["team"] = new JsonObject() }), "a broken club passes");
Check(OnlineSession.PackStrength(Pack("a", "AAA")) == 63, "pack strength " + OnlineSession.PackStrength(Pack("a", "AAA")));
Check(LanNet.ParseAddress("192.168.1.5") == ("192.168.1.5", 47810) && LanNet.ParseAddress("http://10.0.0.2:47812/") == ("10.0.0.2", 47812) && LanNet.ParseAddress("a b") == null && LanNet.ParseAddress("1.2.3.4:99999") == null, "parseAddress");
var cmp = OnlineSession.CompareMods(new() { new("a", "A", "1"), new("b", "B", null), new("c", "C", "2") }, new() { new("a", "A", "1"), new("c", "C", "3"), new("d", "D", null) });
Check(cmp.Common.Count == 1 && cmp.Mine.Single().Id == "b" && cmp.Theirs.Single().Id == "d" && cmp.Versions.Single().Theirs.Version == "3", "compareMods");
Console.WriteLine($"addresses: {string.Join(", ", LanNet.Addresses())}; broadcasts: {string.Join(", ", LanNet.Broadcasts())}");

// Pumps a LanNet into its session (what OnlineScreen does every frame); the session is read after each event
// (the host's one is made on the «peer» event, the guest's hello may follow it in the same pump).
static void Pump(LanNet net, Func<OnlineSession?>? session, List<string>? found = null, Action<LanNet.Event>? other = null)
{
    while (net.TryNext(out var e))
    {
        other?.Invoke(e);
        var s = session?.Invoke();
        if (e.Type == LanNet.Kind.Message) s?.Receive(e.Data);
        else if (e.Type == LanNet.Kind.Closed) s?.Lost(e.Data);
        else if (e.Type == LanNet.Kind.Found) found?.Add(e.Host + " " + e.Data);
    }
    session?.Invoke()?.Tick();
}
void Until(Func<bool> done, string what, int ms = 8000, Action? pump = null)
{
    var t = Stopwatch.StartNew();
    while (!done()) { pump?.Invoke(); if (t.ElapsedMilliseconds > ms) throw new Exception("timed out: " + what); Thread.Sleep(5); }
}
List<OnlineSession.ModInfo> Mods(string v) => new() { new("HL_2627", "ХЛ", v) };

// 1. Godot ↔ Godot
{
    using var hostNet = new LanNet { BeaconTarget = 47831 };
    using var guestNet = new LanNet();
    int port = hostNet.Host("{\"khl\":\"lan\",\"port\":47830,\"name\":\"Хозяин\",\"app\":\"godot-test\",\"v\":4}", 47830);
    Check(port == 47830, "host port " + port);
    OnlineSession? host = null;
    bool peerSeen = false;
    void PumpHost() => Pump(hostNet, () => host, other: e =>
    {
        if (e.Type != LanNet.Kind.Peer) return;
        peerSeen = true;
        host = new OnlineSession(true, "Хозяин", "windows", "godot-test", Mods("1"), hostNet.Send, _ => hostNet.Close(), Now);
    });
    guestNet.Join("127.0.0.1", port).Wait(7000);
    var guest = new OnlineSession(false, "Гость с очень длинным именем больше лимита", "android", "godot-test", Mods("2"), guestNet.Send, _ => guestNet.Close(), Now);
    void PumpAll() { PumpHost(); Pump(guestNet, () => guest); }
    Until(() => host?.Now == OnlineSession.Stage.Lobby && guest.Now == OnlineSession.Stage.Lobby, "both in the lobby", pump: PumpAll);
    Check(peerSeen, "no peer event");
    Check(host!.Peer!.Name.Length == 24 && host.Peer.Platform == "android", "the guest's hello: " + host.Peer.Name);
    Check(guest.Peer!.Name == "Хозяин" && guest.Mods!.Versions.Count == 1, "the host's hello / the mods' versions");
    // a third device: the game is busy
    using (var third = new TcpClient())
    {
        third.Connect("127.0.0.1", port);
        var buf = new byte[64]; third.ReceiveTimeout = 3000;
        int n = third.GetStream().Read(buf, 0, buf.Length);
        Check(Encoding.UTF8.GetString(buf, 0, n).Trim() == "{\"t\":\"busy\"}", "the third device was not told «busy»");
    }
    // clubs, settings (they take back «ready»), ready, start
    host.PickTeam(Pack("h", "HOS")); guest.PickTeam(Pack("g", "GUE"));
    Until(() => host.PeerPack != null && guest.PeerPack != null, "the clubs crossed", pump: PumpAll);
    guest.SetReady(true);
    Until(() => host.PeerReady, "the guest's ready reached the host", pump: PumpAll);
    host.SetSettings(new OnlineSession.Settings(3, "4", 1));
    Until(() => guest.Match.PeriodMinutes == 3 && !guest.MyReady, "the settings reached the guest and took back his ready", pump: PumpAll);
    Check(guest.Match.PenaltyClock == "4" && guest.Match.HostSide == 1 && !host.PeerReady, "settings / ready after the change");
    host.SetReady(true); guest.SetReady(true);
    Until(() => host.Now == OnlineSession.Stage.Match && guest.Now == OnlineSession.Stage.Match, "the match began", pump: PumpAll);
    Check(guest.Packs!.Value.Host["team"]!["short"]!.GetValue<string>() == "HOS" && guest.Packs.Value.Guest["team"]!["short"]!.GetValue<string>() == "GUE" && host.MatchNo == 1 && guest.MatchNo == 1, "the match's clubs");
    // match messages go to the match handler (kept until it is there)
    hostNet.Send("{\"t\":\"view\",\"v\":{\"phase\":\"loading\"}}");
    for (var t = Stopwatch.StartNew(); t.ElapsedMilliseconds < 300; Thread.Sleep(5)) PumpAll();
    var got = new List<string>();
    guest.SetMatchHandler(got.Add);
    Until(() => got.Count == 1, "the early match message", pump: PumpAll);
    Check(got[0].Contains("\"view\""), "the early match message: " + got[0]);
    // the clock: a ping after 2 seconds, its pong measures the round trip
    Until(() => host.Rtt != null && guest.Rtt != null, "the ping's round trip", 6000, PumpAll);
    // rematch: the host takes both back to the lobby
    host.BackToLobby();
    Until(() => guest.Now == OnlineSession.Stage.Lobby, "the rematch", pump: PumpAll);
    guest.Leave("тест");
    Until(() => host.Now == OnlineSession.Stage.Closed, "the host saw the guest leave", pump: PumpAll);
    Check(host.ClosedReason!.Contains("тест"), "the leave reason: " + host.ClosedReason);
    Note($"Godot ↔ Godot over TCP: lobby, busy, settings, ready, start, early match message, rtt {host.Rtt} ms, rematch, leave.");

    // an older build: refused with who has to update
    Until(() => !hostNet.Connected, "the host's socket freed", pump: PumpAll);
    using var oldNet = new LanNet();
    host = null; peerSeen = false;
    oldNet.Join("127.0.0.1", port).Wait(7000);
    oldNet.Send("{\"t\":\"hello\",\"v\":3,\"app\":\"old\",\"name\":\"Старый\",\"platform\":\"web\",\"mods\":[]}");
    Until(() => host?.Now == OnlineSession.Stage.Closed, "the old build refused", pump: () => { PumpHost(); Pump(oldNet, null); });
    Check(host!.ClosedReason == "у соперника старая версия игры — ему нужно обновиться", "old build: " + host.ClosedReason);
    // the beacon reaches a scanner on this machine
    using var scanNet = new LanNet();
    scanNet.Scan(47831);
    var heard = new List<string>();
    Until(() => heard.Count > 0, "the Godot host's beacon", 5000, () => Pump(scanNet, null, heard));
    var parts = heard[0].Split(' ', 2);
    Check(scanNet.Heard(parts[0], parts[1], Now()) && scanNet.Rooms(Now()).Any(r => r.Name == "Хозяин" && r.Port == 47830 && r.V == 4), "the beacon's room");
    Check(scanNet.Rooms(Now() + 5000).Count == 0, "a silent room did not expire");
    Note($"beacon heard from {parts[0]}; an older build refused.");
}

// 3. a match over the sockets: both devices' kernels (online-match.js in Jint) through LanNet + OnlineSession
{
    string source = File.ReadAllText("godot/assets/runtime/online-match.js");
    string roster = File.ReadAllText("godot/assets/reference/builtin-career-roster.json");
    var teams = JsonNode.Parse(roster)!["teams"]!.AsArray();
    string t0 = teams[0]!["id"]!.GetValue<string>(), t1 = teams[1]!["id"]!.GetValue<string>();
    Check(OnlinePacker.Proto(source) == OnlineSession.Proto, "the match runtime's protocol differs from the lobby's");
    var packH = JsonNode.Parse(OnlinePacker.Pack(source, roster, t0, "{\"id\":\"HL_2627\",\"name\":\"ХЛ — Хоккейная Лига 2026/27\",\"version\":\"1.0\"}", ""))!.AsObject();
    var packG = JsonNode.Parse(OnlinePacker.Pack(source, roster, t1, "null", ""))!.AsObject();
    Check(OnlineSession.ValidPack(packH) && OnlineSession.ValidPack(packG) && packH["players"]!.AsArray().Count >= 18, "the packed clubs");
    Check(packH["mod"]?["id"]?.GetValue<string>() == "HL_2627" && packG["mod"] == null, "the packed clubs' mods");

    using var hn = new LanNet { BeaconTarget = 47871 };
    using var gn = new LanNet();
    int port = hn.Host("{\"khl\":\"lan\",\"port\":47870,\"name\":\"Хозяин\",\"app\":\"godot-test\",\"v\":4}", 47870);
    OnlineSession? hs = null;
    gn.Join("127.0.0.1", port).Wait(7000);
    var gs = new OnlineSession(false, "Гость", "android", "godot-test", Mods("1.0"), gn.Send, _ => gn.Close(), Now);
    var hLines = new Queue<string>(); var gLines = new Queue<string>();
    void P()
    {
        Pump(hn, () => hs, other: e => { if (e.Type == LanNet.Kind.Peer) hs = new OnlineSession(true, "Хозяин", "windows", "godot-test", Mods("1.0"), hn.Send, _ => hn.Close(), Now); });
        Pump(gn, () => gs);
    }
    Until(() => hs?.Now == OnlineSession.Stage.Lobby && gs.Now == OnlineSession.Stage.Lobby, "the match lobby", pump: P);
    hs!.PickTeam(packH); gs.PickTeam(packG);
    Until(() => hs.PeerPack != null && gs.PeerPack != null, "the match clubs crossed", pump: P);
    hs.SetSettings(new OnlineSession.Settings(1, "period", 1));
    Until(() => gs.Match.PeriodMinutes == 1, "the one-minute periods", pump: P);
    hs.SetReady(true); gs.SetReady(true);
    Until(() => hs.Now == OnlineSession.Stage.Match && gs.Now == OnlineSession.Stage.Match, "the match start", pump: P);
    hs.SetMatchHandler(hLines.Enqueue); gs.SetMatchHandler(gLines.Enqueue);
    string Packs(OnlineSession s) => new JsonArray(s.Packs!.Value.Host.DeepClone(), s.Packs.Value.Guest.DeepClone()).ToJsonString();
    var sw = Stopwatch.StartNew();
    var H = InteractiveShootoutKernel.Online(source, Packs(hs), hs.Match.ToJson().ToJsonString(), "host");
    var G = InteractiveShootoutKernel.Online(source, Packs(gs), gs.Match.ToJson().ToJsonString(), "guest");
    Check(H.IsOnline && G.IsOnline, "online kernels");
    Note($"  two online kernels in {sw.ElapsedMilliseconds} ms");
    var meta = G.Metadata();
    Check(meta["userSide"]!.GetValue<int>() == 0 && meta["home"]!["short"]!.GetValue<string>() == packG["team"]!["short"]!.GetValue<string>(), "hostSide 1: the guest's club is at home");
    Check(H.Metadata()["userSide"]!.GetValue<int>() == 1, "hostSide 1: the host plays away");
    static string S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var x) ? x : "";
    static string PadFor(JsonObject st, int side, int i)
    {
        string ctl = S(st["hud"]?["ctl"]);
        var me = ctl.Length == 0 ? null : (st["frame"]?["skaters"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault(x => S(x["id"]) == ctl);
        var pad = new JsonObject { ["sprint"] = false, ["shoot"] = false, ["deke"] = false, ["pass"] = false, ["swap"] = false, ["faceoff"] = false };
        if (me == null) { pad["mx"] = Math.Sin(i / 60.0 + side); pad["my"] = Math.Cos(i / 90.0); pad["sprint"] = i % 180 < 50; return pad.ToJsonString(); }
        bool flip = st["flip"] is JsonValue f && f.TryGetValue<bool>(out var fb) && fb;
        bool right = (side == 0) != flip;
        double nx = right ? 89 : 11, x = me["pos"]!["x"]!.GetValue<double>(), y = me["pos"]!["y"]!.GetValue<double>(), dx = nx - x, dy = 50 - y, d = Math.Sqrt(dx * dx + dy * dy);
        if (d < 1e-9) d = 1;
        bool close = Math.Abs(dx) < 16 && Math.Abs(dy) < 25;
        pad["mx"] = Math.Clamp(dx / d, -1, 1); pad["my"] = Math.Clamp(dy / d, -1, 1); pad["sprint"] = !close; pad["shoot"] = close && i % 40 < 12; pad["pass"] = i % 211 == 0;
        return pad.ToJsonString();
    }
    static string Take(Queue<string> q) { var l = new List<string>(); while (q.Count > 0) l.Add(q.Dequeue()); return string.Join("\n", l); }
    static int Out(string lines, LanNet net) { int n = 0; foreach (var l in lines.Split('\n')) if (l.Length > 0) { net.Send(l); n++; } return n; }
    JsonObject h = H.Snapshot(), g = G.Snapshot();
    int steps = 0, guestCtl = 0, sent = 0; bool broke = false, second = false, waitChecked = false;
    sw.Restart();
    while (sw.Elapsed.TotalSeconds < 300 && !second)
    {
        P();
        Check(hs.Now == OnlineSession.Stage.Match && gs.Now == OnlineSession.Stage.Match, $"the session left the match: {hs.ClosedReason ?? gs.ClosedReason}");
        sent += Out(H.Pump(Take(hLines)), hn) + Out(G.Pump(Take(gLines)), gn);
        h = H.Tick(PadFor(h, 1, steps)); g = G.Tick(PadFor(g, 0, steps)); steps++;
        sent += Out(H.Pump(""), hn) + Out(G.Pump(""), gn);
        bool gLive = S(g["phase"]) == "playing" && g["online"]?["waiting"]?.GetValue<bool>() != true && g["frame"] is JsonObject;
        if (gLive && S(g["hud"]?["ctl"]) is var gc && gc.Length > 0) { Check(gc.StartsWith("0~"), "the guest steers " + gc); guestCtl++; }
        if (S(h["phase"]) == "playing" && S(h["hud"]?["ctl"]) is var hc && hc.Length > 0) Check(hc.StartsWith("1~"), "the host steers " + hc);
        if (!broke && S(h["phase"]) == "break" && S(g["phase"]) == "break")
        {
            broke = true;
            Check(h["score"]!.ToJsonString() == g["score"]!.ToJsonString(), $"the intermission score differs: {h["score"]!.ToJsonString()} / {g["score"]!.ToJsonString()}");
            var hr = H.Report(); var gr = G.Report();
            Check(hr["score"]!.ToJsonString() == gr["score"]!.ToJsonString(), "the intermission reports differ");
            H.Next();
            Note($"  first intermission after {steps} steps ({sw.ElapsedMilliseconds} ms): {h["score"]!.ToJsonString()}, guest steered {guestCtl} steps");
        }
        if (broke && !waitChecked && S(h["phase"]) == "break" && steps % 30 == 0)
        {
            // the host is ready, the guest is not: the second period waits for him
            if (h["online"]?["ready"]?[0]?.GetValue<bool>() == true && g["online"]?["ready"]?[1]?.GetValue<bool>() == true)
            {
                waitChecked = true;
                Check(S(h["phase"]) == "break" && h["online"]!["ready"]![1]!.GetValue<bool>() == false, "the host went on without the guest");
                g = G.Next();
            }
        }
        if (waitChecked && S(h["phase"]) == "playing" && S(g["phase"]) == "playing" && h["period"]?.GetValue<int>() == 2 && g["period"]?.GetValue<int>() == 2 && g["frame"] is JsonObject) second = true;
    }
    Check(broke, $"no intermission in {steps} steps: host {S(h["phase"])} {h["online"]?.ToJsonString()}, guest {S(g["phase"])} {g["online"]?.ToJsonString()}");
    Check(waitChecked, "the guest never saw the host ready");
    Check(second, $"the second period did not begin: host {S(h["phase"])} {h["period"]}, guest {S(g["phase"])} {g["period"]}");
    Check(guestCtl > 300, "the guest never had his skater: " + guestCtl);
    gs.Leave("конец теста");
    Until(() => hs.Now == OnlineSession.Stage.Closed, "the host saw the guest leave the match", pump: P);
    Note($"Godot ↔ Godot match over TCP: {steps} steps in {sw.ElapsedMilliseconds} ms, {sent} lines sent, the second period began on both, guest steered {guestCtl} steps.");
}

// 2. against the web app's lobby on desktop/lan.cjs
var packFile = Path.Combine(Path.GetTempPath(), "online-lan-pack.json");
File.WriteAllText(packFile, Pack("w", "WEB").ToJsonString());
Process Peer(string role, int port, int beaconPort, List<string> lines)
{
    var p = new Process { StartInfo = new ProcessStartInfo("node", $"godot/tests/online-lan/peer.mjs {role} {port} {beaconPort} \"{packFile}\"") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
    p.OutputDataReceived += (_, e) => { if (e.Data != null) lock (lines) { lines.Add(e.Data); Console.WriteLine("  web> " + e.Data); } };
    p.ErrorDataReceived += (_, e) => { if (e.Data != null) Console.WriteLine("  web! " + e.Data); };
    p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
    return p;
}
bool Has(List<string> lines, string prefix) { lock (lines) return lines.Any(l => l.StartsWith(prefix, StringComparison.Ordinal)); }

// 2a. the web hosts, Godot finds it and joins
{
    var lines = new List<string>();
    using var proc = Peer("host", 47840, 47841, lines);
    Until(() => Has(lines, "HOSTING"), "the web host", 20000);
    using var net = new LanNet();
    net.Scan(47841);
    var heard = new List<string>();
    for (var t = Stopwatch.StartNew(); heard.Count == 0 && t.ElapsedMilliseconds < 6000; Thread.Sleep(5)) Pump(net, null, heard);
    var room = new LanNet.Room("127.0.0.1", 47840, "Веб-хозяин", null, "web-test", 4, false, Now());
    if (heard.Count == 0) Console.WriteLine("  (this machine does not loop its own broadcasts back: joining by address)");
    else
    {
        var hp = heard[0].Split(' ', 2);
        Check(net.Heard(hp[0], hp[1], Now()), "the web beacon is not a room: " + heard[0]);
        room = net.Rooms(Now()).Single();
        Check(room.Name == "Веб-хозяин" && room.Port == 47840 && room.V == 4, "the web room: " + room);
    }
    net.StopScan();
    net.Join("127.0.0.1", room.Port).Wait(7000);
    var s = new OnlineSession(false, "Godot-гость", "linux", "godot-test", Mods("1"), net.Send, _ => net.Close(), Now);
    bool started = false;
    Until(() => proc.HasExited, "the web host's match", 30000, () =>
    {
        Pump(net, () => s);
        if (s.Now == OnlineSession.Stage.Lobby && s.MyPack == null && s.Peer != null) s.PickTeam(Pack("g", "GOD"));
        if (s.Now == OnlineSession.Stage.Lobby && s.PeerPack != null && s.MyPack != null && s.Match.PeriodMinutes == 3 && !s.MyReady) s.SetReady(true);
        if (s.Now == OnlineSession.Stage.Match && !started) { started = true; s.SetMatchHandler(_ => { }); net.Send("{\"t\":\"next\"}"); }
    });
    Check(proc.ExitCode == 0, "the web host failed");
    Check(started && Has(lines, "MATCH WEB GOD") && Has(lines, "GOT {\"t\":\"next\"}") && Has(lines, "LOBBY peer=Godot-гость platform=linux"), "web host ↔ Godot guest did not reach the match");
    Check(s.Packs!.Value.Host["team"]!["short"]!.GetValue<string>() == "WEB" && s.Match.PeriodMinutes == 3, "the Godot guest's match");
    Note("web host (desktop/lan.cjs + session.ts) ↔ Godot guest: beacon, lobby, settings, ready, match.");
}

// 2b. Godot hosts, the web finds it and joins
{
    var lines = new List<string>();
    using var net = new LanNet { BeaconTarget = 47851 };
    int port = net.Host("{\"khl\":\"lan\",\"port\":47850,\"name\":\"Godot-хозяин\",\"app\":\"godot-test\",\"v\":4}", 47850);
    using var proc = Peer("guest", port, 47851, lines);
    OnlineSession? s = null;
    bool started = false, set = false;
    Until(() => proc.HasExited, "the web guest's match", 30000, () =>
    {
        Pump(net, () => s, other: e => { if (e.Type == LanNet.Kind.Peer) s = new OnlineSession(true, "Godot-хозяин", "windows", "godot-test", Mods("1"), net.Send, _ => net.Close(), Now); });
        if (s == null) return;
        if (s.Now == OnlineSession.Stage.Lobby && s.MyPack == null && s.Peer != null) s.PickTeam(Pack("h", "GOD"));
        if (s.Now == OnlineSession.Stage.Lobby && s.PeerPack != null && !set) { set = true; s.SetSettings(new OnlineSession.Settings(8, "real", 1)); }
        if (s.Now == OnlineSession.Stage.Lobby && s.PeerReady && !s.MyReady) s.SetReady(true);
        if (s.Now == OnlineSession.Stage.Match && !started) { started = true; s.SetMatchHandler(_ => { }); net.Send("{\"t\":\"block\",\"init\":{}}"); }
    });
    Check(proc.ExitCode == 0, "the web guest failed");
    Check(Has(lines, "FOUND"), "the web guest did not hear the Godot host's beacon");
    Check(started && Has(lines, "MATCH GOD WEB settings={\"periodMinutes\":8,\"penaltyClock\":\"real\",\"hostSide\":1}") && Has(lines, "GOT {\"t\":\"block\""), "Godot host ↔ web guest did not reach the match");
    Note("Godot host ↔ web guest (desktop/lan.cjs + session.ts): beacon, lobby, settings, ready, match.");
}
Console.WriteLine("online-lan: all checks passed.");
