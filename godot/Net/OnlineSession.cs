using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Net;

/// <summary>
/// The online lobby (src/net/session.ts): two players connected — who they are, which clubs they picked (from their own
/// mods: the clubs travel to the other device whole), the match settings the host sets, «ready» on both sides, then the
/// match and back to the lobby for a rematch. Pings keep an eye on the connection: nothing heard for 12 seconds is a
/// lost connection. The same messages as the web app (PROTO 4), so a Godot build sits in a lobby with a phone running
/// the Android app or a computer running the Windows one. Pure .NET: the caller feeds it lines and the clock.
/// </summary>
public sealed class OnlineSession
{
    public const int Proto = 4;
    public const double TimeoutMs = 12000, BeatMs = 2000;
    public enum Stage { Hello, Lobby, Match, Closed }
    public sealed record ModInfo(string Id, string Name, string? Version)
    {
        public JsonObject ToJson() { var o = new JsonObject { ["id"] = Id, ["name"] = Name }; if (!string.IsNullOrEmpty(Version)) o["version"] = Version; return o; }
        public static ModInfo? From(JsonNode? n) => n is JsonObject o && o["id"] is JsonValue i && i.TryGetValue<string>(out var id) ? new ModInfo(id, Str(o["name"], id), o["version"] is JsonValue v && v.TryGetValue<string>(out var ver) ? ver : null) : null;
    }
    public sealed record PeerInfo(string Name, string Platform, string App, List<ModInfo> Mods);
    /// <summary>How two devices' mods compare (teamPack.ts compareMods).</summary>
    public sealed record ModCompare(List<ModInfo> Common, List<ModInfo> Mine, List<ModInfo> Theirs, List<(ModInfo Mine, ModInfo Theirs)> Versions)
    {
        public bool Same => Mine.Count == 0 && Theirs.Count == 0 && Versions.Count == 0;
    }
    /// <summary>The match settings (wire.ts MatchSettings): real minutes a period takes, the penalty clock, the host's side.</summary>
    public sealed record Settings(int PeriodMinutes, string PenaltyClock, int HostSide)
    {
        public static readonly Settings Default = new(5, "period", 0);
        public JsonObject ToJson() => new() { ["periodMinutes"] = PeriodMinutes, ["penaltyClock"] = PenaltyClock is "2" or "4" ? JsonValue.Create(int.Parse(PenaltyClock)) : JsonValue.Create(PenaltyClock), ["hostSide"] = HostSide };
        public static Settings From(JsonNode? n)
        {
            if (n is not JsonObject o) return Default;
            int pm = o["periodMinutes"] is JsonValue p && p.TryGetValue<double>(out var pd) ? (int)pd : Default.PeriodMinutes;
            string pc = o["penaltyClock"] is JsonValue c ? (c.TryGetValue<string>(out var cs) ? cs : c.TryGetValue<double>(out var cd) ? ((int)cd).ToString(System.Globalization.CultureInfo.InvariantCulture) : "period") : "period";
            int hs = o["hostSide"] is JsonValue h && h.TryGetValue<double>(out var hd) && hd == 1 ? 1 : 0;
            return new Settings(new[] { 1, 3, 5, 8, 12, 20 }.Contains(pm) ? pm : Default.PeriodMinutes, pc is "period" or "real" or "2" or "4" ? pc : "period", hs);
        }
    }

    public Stage Now { get; private set; } = Stage.Hello;
    public readonly bool IsHost;
    public readonly string Name;
    public JsonObject? MyPack { get; private set; }
    public bool MyReady { get; private set; }
    public PeerInfo? Peer { get; private set; }
    public JsonObject? PeerPack { get; private set; }
    public bool PeerReady { get; private set; }
    public Settings Match { get; private set; } = Settings.Default;
    public ModCompare? Mods { get; private set; }
    /// <summary>Round trip, ms (null: not measured yet).</summary>
    public int? Rtt { get; private set; }
    public string? ClosedReason { get; private set; }
    /// <summary>[the host's club, the guest's club] of the match being played.</summary>
    public (JsonObject Host, JsonObject Guest)? Packs { get; private set; }
    /// <summary>Counts the matches of this session (a rematch is a new one).</summary>
    public int MatchNo { get; private set; }
    /// <summary>The lobby changed (any field).</summary>
    public event Action? Changed;

    private readonly Action<string> _send;
    private readonly Action<string?> _close;
    private readonly Func<double> _now;
    private readonly List<ModInfo> _mine;
    private double _heard, _beat;
    private Action<string>? _onMatch;
    private readonly List<string> _early = new();
    private static readonly HashSet<string> LobbyMsgs = new() { "hello", "busy", "lobby", "team", "ready", "start", "lobbyAgain", "ping", "pong", "bye" };

    public OnlineSession(bool host, string name, string platform, string app, List<ModInfo> mods, Action<string> send, Action<string?> close, Func<double> now)
    {
        IsHost = host; Name = name; _mine = mods; _send = send; _close = close; _now = now;
        var list = new JsonArray(); foreach (var m in mods) list.Add(m.ToJson());
        _send(new JsonObject { ["t"] = "hello", ["v"] = Proto, ["app"] = app, ["name"] = name, ["platform"] = platform, ["mods"] = list }.ToJsonString());
        _heard = _beat = now();
    }
    private static string Str(JsonNode? n, string fallback = "") => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : fallback;
    private static bool Bool(JsonNode? n) => n is JsonValue v && v.TryGetValue<bool>(out var b) && b;
    private void Set() => Changed?.Invoke();
    public void Send(JsonObject m) { if (Now != Stage.Closed) _send(m.ToJsonString()); }

    /// <summary>The match's messages (raw lines): the match screen takes them — kept until it is there (it opens a moment after «start»).</summary>
    public void SetMatchHandler(Action<string>? f)
    {
        _onMatch = f;
        if (f == null) return;
        var q = _early.ToList(); _early.Clear();
        foreach (var m in q) f(m);
    }
    /// <summary>The clock: a ping every 2 seconds, the connection given up after 12 silent ones.</summary>
    public void Tick()
    {
        if (Now == Stage.Closed) return;
        double t = _now();
        if (t - _beat < BeatMs) return;
        _beat = t;
        if (t - _heard > TimeoutMs) { _close("нет связи"); End("нет связи с соперником (12 секунд без ответа)"); return; }
        _send(new JsonObject { ["t"] = "ping", ["at"] = Math.Round(t) }.ToJsonString());
    }
    /// <summary>The transport closed the connection.</summary>
    public void Lost(string reason) => End($"связь с соперником прервалась ({reason})");

    public void Receive(string line)
    {
        _heard = _now();
        JsonObject? m;
        try { m = JsonNode.Parse(line) as JsonObject; } catch (Exception) { return; }
        if (m == null || m["t"] is not JsonValue tv || !tv.TryGetValue<string>(out var t)) return;
        if (!LobbyMsgs.Contains(t))
        {
            if (_onMatch != null) _onMatch(line);
            else if (Now == Stage.Match && _early.Count < 400) _early.Add(line);
            return;
        }
        switch (t)
        {
            case "ping": _send(new JsonObject { ["t"] = "pong", ["at"] = m["at"]?.DeepClone() }.ToJsonString()); return;
            case "pong": if (m["at"] is JsonValue a && a.TryGetValue<double>(out var at)) { Rtt = Math.Max(0, (int)Math.Round(_now() - at)); Set(); } return;
            case "busy": _close(null); End("в этой игре уже есть соперник"); return;
            case "bye": { var why = Str(m["reason"]); End(why.Length > 0 ? $"соперник вышел: {why}" : "соперник вышел из игры"); return; }
            case "hello":
            {
                int v = m["v"] is JsonValue vv && vv.TryGetValue<double>(out var vd) ? (int)vd : 0;
                if (v != Proto)
                {
                    _close("разные версии игры");
                    End(v > Proto ? "у соперника более новая версия игры — обновите свою" : "у соперника старая версия игры — ему нужно обновиться");
                    return;
                }
                var mods = (m["mods"] as JsonArray ?? new JsonArray()).Select(ModInfo.From).Where(x => x != null).Cast<ModInfo>().ToList();
                var name = Str(m["name"], "Соперник"); if (name.Length == 0) name = "Соперник";
                Peer = new PeerInfo(name.Length > 24 ? name[..24] : name, Str(m["platform"]), Str(m["app"]), mods);
                Mods = CompareMods(_mine, mods);
                if (Now == Stage.Hello) Now = Stage.Lobby;
                Set();
                // the host tells the guest the lobby; each sends the club already picked
                if (IsHost) PushLobby();
                if (MyPack != null) _send(new JsonObject { ["t"] = "team", ["pack"] = MyPack.DeepClone() }.ToJsonString());
                return;
            }
            case "lobby":
                if (!IsHost) { Match = Settings.From(m["settings"]); var r = m["ready"] as JsonArray; MyReady = Bool(r?[1]); PeerReady = Bool(r?[0]); Set(); }
                return;
            case "team":
                PeerPack = m["pack"] is JsonObject p && ValidPack(p) ? (JsonObject)p.DeepClone() : null; PeerReady = false;
                if (IsHost) { MyReady = false; PushLobby(); }
                Set();
                return;
            case "ready":
                if (IsHost) { PeerReady = Bool(m["on"]) && PeerPack != null; Set(); PushLobby(); MaybeStart(); }
                return;
            case "start":
                if (!IsHost && m["packs"] is JsonArray ps && ps.Count == 2 && ps[0] is JsonObject h && ps[1] is JsonObject g && ValidPack(h) && ValidPack(g))
                {
                    _early.Clear(); Now = Stage.Match; Match = Settings.From(m["settings"]); Packs = ((JsonObject)h.DeepClone(), (JsonObject)g.DeepClone()); MatchNo++; MyReady = PeerReady = false; Set();
                }
                return;
            case "lobbyAgain":
                if (!IsHost) { Now = Stage.Lobby; Packs = null; MyReady = PeerReady = false; Set(); }
                return;
        }
    }
    private void PushLobby() { if (IsHost) _send(new JsonObject { ["t"] = "lobby", ["settings"] = Match.ToJson(), ["ready"] = new JsonArray(MyReady, PeerReady) }.ToJsonString()); }
    private void MaybeStart()
    {
        if (!IsHost || Now != Stage.Lobby || !MyReady || !PeerReady || MyPack == null || PeerPack == null) return;
        _send(new JsonObject { ["t"] = "start", ["settings"] = Match.ToJson(), ["packs"] = new JsonArray(MyPack.DeepClone(), PeerPack.DeepClone()) }.ToJsonString());
        Now = Stage.Match; Packs = ((JsonObject)MyPack.DeepClone(), (JsonObject)PeerPack.DeepClone()); MatchNo++; MyReady = PeerReady = false; Set();
    }

    /// <summary>This player's club (null: none). Picking another takes back «ready» on both sides.</summary>
    public void PickTeam(JsonObject? pack)
    {
        MyPack = pack; MyReady = false;
        Send(new JsonObject { ["t"] = "team", ["pack"] = pack?.DeepClone() });
        if (IsHost) { PeerReady = false; PushLobby(); }
        Set();
    }
    public void SetReady(bool on)
    {
        if (Now != Stage.Lobby || (on && MyPack == null)) return;
        MyReady = on; Set();
        if (IsHost) { PushLobby(); MaybeStart(); }
        else Send(new JsonObject { ["t"] = "ready", ["on"] = on });
    }
    /// <summary>The host's match settings (both players' «ready» is taken back: the match changed).</summary>
    public void SetSettings(Settings s)
    {
        if (!IsHost || Now != Stage.Lobby) return;
        Match = s; MyReady = PeerReady = false; Set();
        PushLobby();
    }
    /// <summary>After the match: both back to the lobby (the host decides; the clubs stay picked).</summary>
    public void BackToLobby()
    {
        if (Now != Stage.Match) return;
        if (IsHost) Send(new JsonObject { ["t"] = "lobbyAgain" });
        Now = Stage.Lobby; Packs = null; MyReady = PeerReady = false; Set();
    }
    public void Leave(string? reason = null)
    {
        if (Now != Stage.Closed) { var bye = new JsonObject { ["t"] = "bye" }; if (reason != null) bye["reason"] = reason; _send(bye.ToJsonString()); }
        _close(reason);
        End("вы вышли из игры");
    }
    private void End(string reason)
    {
        if (Now == Stage.Closed) return;
        Now = Stage.Closed; ClosedReason = reason; Set();
    }

    /// <summary>teamPack.ts validPack: a club a match can be played with (≥5 skaters, a goalie, every player with an id and skills).</summary>
    public static bool ValidPack(JsonObject? x)
    {
        if (x == null || x["team"] is not JsonObject team || Str(team["id"], "\0") == "\0" || Str(team["short"], "\0") == "\0" || x["players"] is not JsonArray players || x["lineup"] is not JsonObject lineup || lineup["F"] is not JsonArray) return false;
        int skaters = 0, goalies = 0;
        foreach (var p in players)
        {
            if (p is not JsonObject o || o["id"] is not JsonValue id || !id.TryGetValue<string>(out _) || o["skills"] is not JsonObject) return false;
            if (Str(o["position"]) == "G") goalies++; else skaters++;
        }
        return skaters >= 5 && goalies >= 1;
    }
    public static ModCompare CompareMods(List<ModInfo> mine, List<ModInfo> theirs)
    {
        var T = new Dictionary<string, ModInfo>(); foreach (var t in theirs) T[t.Id] = t;
        var M = new HashSet<string>(mine.Select(m => m.Id));
        var out_ = new ModCompare(new(), new(), new(), new());
        foreach (var m in mine)
        {
            if (!T.TryGetValue(m.Id, out var t)) out_.Mine.Add(m);
            else if ((t.Version ?? "") != (m.Version ?? "")) out_.Versions.Add((m, t));
            else out_.Common.Add(m);
        }
        foreach (var t in theirs) if (!M.Contains(t.Id)) out_.Theirs.Add(t);
        return out_;
    }
    /// <summary>packStrength (OnlineScreen): the average overall of the best 12 skaters and the best goalie.</summary>
    public static int PackStrength(JsonObject? pack)
    {
        if (pack?["players"] is not JsonArray players) return 0;
        // (a parsed number or one set from C#: JsonValue<int> does not convert itself to double)
        static double Ov(JsonNode? p) => p?["overall"] is JsonValue v && double.TryParse(v.ToJsonString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0;
        var sk = players.Where(p => Str(p?["position"]) != "G").Select(Ov).OrderByDescending(x => x).Take(12).ToList();
        var g = players.Where(p => Str(p?["position"]) == "G").Select(Ov).OrderByDescending(x => x).Take(1).ToList();
        var all = sk.Concat(g).ToList();
        return all.Count == 0 ? 0 : (int)Math.Round(all.Average(), MidpointRounding.AwayFromZero);
    }
}
