using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>An isolated, stateful experimental PlayRink session. Not a career save.</summary>
public sealed class InteractiveShootoutKernel
{
    private readonly Engine _engine;
    // Jint runs on this session's own big-stack thread (see JsThread): on Android the default stacks are too
    // small for building a rink session, and a stack overflow kills the process.
    private readonly JsThread.Worker _js;
    public InteractiveShootoutKernel(string source, string roster, string request, uint seed, bool period = false, bool match = false)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(roster))
            throw new ArgumentException("Нет данных встроенной лиги или движка.");
        _js = new JsThread.Worker("Jint rink");
        try
        {
            _engine = _js.Invoke(() =>
            {
                var engine = new Engine(options => options.TimeoutInterval(TimeSpan.FromMinutes(2)));
                V8Math.Install(engine); // bit-identical Math with Node/V8, see V8Math
                engine.Execute(source);
                engine.SetValue("__roster", roster); engine.SetValue("__request", request); engine.SetValue("__seed", (double)seed);
                engine.Execute(match ? "var __rinkSession = HockeyInteractiveShootout.createMatch(__roster, __request, __seed);" : period ? "var __rinkSession = HockeyInteractiveShootout.createPeriod(__roster, __request, __seed);" : "var __rinkSession = HockeyInteractiveShootout.create(__roster, __request, __seed);");
                return engine;
            });
        }
        catch { _js.Dispose(); throw; }
    }
    private InteractiveShootoutKernel(Engine engine, JsThread.Worker js) { _engine = engine; _js = js; }
    ~InteractiveShootoutKernel() { _js.Dispose(); }
    /// <summary>
    /// A career match played on the ice (career-play.js). Same session API as the friendly match;
    /// <see cref="Commit"/> runs the original career transaction once the match has ended.
    /// </summary>
    public static InteractiveShootoutKernel Career(string source, string state, string request, uint seed)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(state))
            throw new ArgumentException("Нет данных карьеры или движка.");
        var js = new JsThread.Worker("Jint career rink");
        try
        {
            var engine = js.Invoke(() =>
            {
                var engine = new Engine(options => options.TimeoutInterval(TimeSpan.FromMinutes(2)));
                V8Math.Install(engine);
                engine.Execute(source);
                engine.SetValue("__careerState", state); engine.SetValue("__request", request); engine.SetValue("__seed", (double)seed);
                engine.Execute("var __rinkSession = HockeyCareerPlay.createCareerMatch(__careerState, __request, __seed); __careerState = null;");
                return engine;
            });
            return new InteractiveShootoutKernel(engine, js);
        }
        catch { js.Dispose(); throw; }
    }
    /// <summary>
    /// The online match on this device (online-match.js: the web's HostMatch / GuestMatch behind the same session API).
    /// packs: [the host's club, the guest's club]; role: "host" or "guest". The wire goes through <see cref="Pump"/>.
    /// </summary>
    public static InteractiveShootoutKernel Online(string source, string packs, string settings, string role)
    {
        if (string.IsNullOrWhiteSpace(source)) throw new ArgumentException("Нет сетевого движка.");
        var js = new JsThread.Worker("Jint online rink");
        try
        {
            var engine = js.Invoke(() =>
            {
                var engine = new Engine(options => options.TimeoutInterval(TimeSpan.FromMinutes(2)));
                V8Math.Install(engine);
                engine.Execute(source);
                engine.SetValue("__packs", packs); engine.SetValue("__settings", settings); engine.SetValue("__role", role);
                engine.Execute("var __rinkSession = HockeyOnlineMatch.createOnline(__packs, __settings, __role); __packs = null;");
                return engine;
            });
            return new InteractiveShootoutKernel(engine, js) { IsOnline = true };
        }
        catch { js.Dispose(); throw; }
    }
    /// <summary>An online match (the wire through <see cref="Pump"/>; pause and hold go to the other device).</summary>
    public bool IsOnline { get; private init; }
    /// <summary>Online: the peer's lines in ('\n'-separated, may be empty), this side's lines out (empty: none).</summary>
    public string Pump(string incoming)
    {
        lock (_gate) return _js.Invoke(() => { _engine.SetValue("__netIn", incoming); return _engine.Evaluate("if (__netIn) __rinkSession.receive(__netIn); __netIn = null; __rinkSession.outbox()").AsString(); });
    }
    /// <summary>Online: this player in his menu (the match goes on, the AI skates his team meanwhile).</summary>
    public void Pause(bool on) { lock (_gate) _js.Invoke(() => { _engine.SetValue("__netOn", on); _engine.Evaluate("__rinkSession.pause(__netOn)"); return 0; }); }
    /// <summary>Online: this screen holds the play (the entrance): the host waits for both screens.</summary>
    public void Hold(bool on) { lock (_gate) _js.Invoke(() => { _engine.SetValue("__netOn", on); _engine.Evaluate("__rinkSession.hold(__netOn)"); return 0; }); }
    /// <summary>Career only: {state, randomState, gameId, clips} after the final siren; at most once.</summary>
    public JsonObject Commit(uint randomState, long now)
    {
        return Read("__rinkSession.commit(__commitRandom, __commitNow)", e => { e.SetValue("__commitRandom", (double)randomState); e.SetValue("__commitNow", (double)now); });
    }
    // Jint is single-threaded: the career save runs Commit off the main thread while the
    // screen may still read the finished session (report, recordings).
    private readonly object _gate = new();
    private JsonObject Read(string expression, Action<Engine>? setup = null)
    {
        string json; lock (_gate) json = _js.Invoke(() => { setup?.Invoke(_engine); return _engine.Evaluate(expression).AsString(); });
        return JsonNode.Parse(json) as JsonObject ?? throw new FormatException("Некорректное состояние серии.");
    }
    public JsonObject Metadata() => Read("__rinkSession.metadata()");
    /// <summary>The dressed players of both teams for the 3D entrance (PlayMatch roster3d) and the captains' ids.</summary>
    public JsonObject IntroRoster() => Read("__rinkSession.introRoster()");
    /// <summary>The scene after the final siren (matchOutro outroSpecOf): {spec} (null before the end or without one).</summary>
    public JsonObject? OutroSpec() => Read("typeof __rinkSession.outroSpec === 'function' ? __rinkSession.outroSpec() : '{}'")["spec"] as JsonObject;
    public JsonObject Snapshot() => Read("__rinkSession.snapshot()");
    public JsonObject Next() => Read("__rinkSession.next()");
    /// <summary>«Досимулировать»: the rest of the period by the rink AI, the rest of the match by the engine.</summary>
    public JsonObject SimRest() => Read("__rinkSession.simRest()");
    public JsonObject Report() => Read("__rinkSession.report()");
    /// <summary>Already-booked match statistics and events during live regulation/overtime.</summary>
    public JsonObject LiveReport() => Read("__rinkSession.liveReport()");
    /// <summary>Live period/match: the last goal seen so far, without advancing the rink.</summary>
    public JsonObject LastGoalReplay() => Read("__rinkSession.lastGoalReplay()");
    /// <summary>A bounded count and one lazy clip for already-played goals in a live rink.</summary>
    public JsonObject LiveGoalCount() => Read("__rinkSession.liveGoalCount()");
    /// <summary>At most twenty already-played goal descriptions, without transferring clips.</summary>
    public JsonObject LiveGoalList() => Read("__rinkSession.liveGoalList()");
    public JsonObject LiveGoalReplay(int index)
    {
        return Read("__rinkSession.liveGoalReplay(__liveGoalReplayIndex)", e => { e.SetValue("__liveGoalReplayIndex", index); });
    }
    /// <summary>Recorded goal availability and one clip, only at a match break or final.</summary>
    public JsonObject GoalReplays() => Read("__rinkSession.goalReplays()");
    public JsonObject GoalReplay(int index)
    {
        return Read("__rinkSession.goalReplay(__goalReplayIndex)", e => { e.SetValue("__goalReplayIndex", index); });
    }
    /// <summary>Match-only, read-only shootout selection at the post-overtime break.</summary>
    public JsonObject Shooters() => Read("__rinkSession.shooters()");
    public JsonObject SetShooters(string idsJson)
    {
        return Read("__rinkSession.setShooters(__shooters)", e => { e.SetValue("__shooters", idsJson); });
    }
    public JsonObject Command(string name)
    {
        return Read("__rinkSession.command(__command)", e => { e.SetValue("__command",name); });
    }
    /// <summary>Advance exactly one 1/60-second step. Input contains held button states.</summary>
    public JsonObject Tick(string padJson)
    {
        return Read("__rinkSession.tick(__pad)", e => { e.SetValue("__pad", padJson); });
    }
}
