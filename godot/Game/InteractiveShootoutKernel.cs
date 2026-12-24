using System;
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Threading;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>An isolated, stateful experimental PlayRink session. Not a career save.</summary>
public sealed class InteractiveShootoutKernel
{
    private readonly Engine _engine;
    private readonly Jint.Native.JsValue _session;
    private readonly Jint.Native.JsValue _tickFn;
    private readonly Jint.Native.JsValue[] _tickArgs = new Jint.Native.JsValue[1];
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
            (_engine, _session, _tickFn) = _js.Invoke(() =>
            {
                // Built-in trusted match engine: skip per-statement TimeoutInterval checks in the 60 Hz simulation loop.
                var engine = new Engine();
                V8Math.Install(engine); // bit-identical Math with Node/V8, see V8Math
                engine.Execute(source);
                engine.SetValue("__roster", roster); engine.SetValue("__request", request); engine.SetValue("__seed", (double)seed);
                engine.Execute(match ? "var __rinkSession = HockeyInteractiveShootout.createMatch(__roster, __request, __seed);" : period ? "var __rinkSession = HockeyInteractiveShootout.createPeriod(__roster, __request, __seed);" : "var __rinkSession = HockeyInteractiveShootout.create(__roster, __request, __seed);");
                var sess = engine.GetValue("__rinkSession");
                var fn = sess.Get("tick");
                return (engine, sess, fn);
            });
        }
        catch { _js.Dispose(); throw; }
    }
    private InteractiveShootoutKernel(Engine engine, JsThread.Worker js)
    {
        _engine = engine; _js = js;
        (_session, _tickFn) = js.Invoke(() => { var s = engine.GetValue("__rinkSession"); return (s, s.Get("tick")); });
    }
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
                var engine = new Engine();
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
    /// <summary>The thread that starts batches (the screen's): only its calls hand a pending batch over.</summary>
    private int _owner = -1;
    private JsonObject Read(string expression, Action<Engine>? setup = null)
    {
        if (Thread.CurrentThread.ManagedThreadId == _owner) Flush();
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
        Flush();
        lock (_gate) return _js.Invoke(() => TickOnWorker(padJson));
    }

    /* ---- ticks in the background (the played match on a phone) ----
       Jint is an interpreter: a step of the rink costs milliseconds (far more on a phone's Mono), and the main thread
       used to wait for every one of them before it could draw. BeginTicks hands this frame's steps to the session's
       own thread and returns at once; the screen draws meanwhile and takes the states at its next frame (Collect).
       Any other call into the session first hands the pending states to the screen (Flushing), so nothing it reads
       or commands can be overtaken by an older state. */
    private sealed class Batch
    {
        internal readonly JsonObject[] States; internal int Done; internal Exception? Error;
        internal readonly ManualResetEventSlim Finished = new(false);
        internal Batch(int n) { States = new JsonObject[n]; }
    }
    private Batch? _batch;
    /// <summary>Called on the screen's thread with a finished batch's states before any other call reads the session.</summary>
    public Action<JsonObject[], Exception?>? Flushing;
    /// <summary>A batch of steps is under way (its states not yet taken).</summary>
    public bool Pending => _batch != null;
    /// <summary>Starts `pads.Length` steps on the session's thread (one state per step, in order); returns at once.</summary>
    public void BeginTicks(string[] pads)
    {
        Flush();
        if (pads.Length == 0) return;
        var batch = new Batch(pads.Length); _batch = batch; _owner = Thread.CurrentThread.ManagedThreadId;
        _js.Post(() =>
        {
            // (no _gate here: the session's thread runs one queued call at a time, and a caller holding _gate waits for this one)
            try { for (int i = 0; i < pads.Length; i++) { batch.States[i] = TickOnWorker(pads[i]); batch.Done = i + 1; } }
            catch (Exception e) { batch.Error = e; }
            finally { batch.Finished.Set(); }
        });
    }
    /// <summary>The pending batch's states (waits for the rest of it); empty when none. A failed step rethrows.</summary>
    public JsonObject[] Collect()
    {
        var batch = _batch; if (batch == null) return Array.Empty<JsonObject>();
        _batch = null;
        var sw = Stopwatch.StartNew(); batch.Finished.Wait(); Stats.AddWait(sw.Elapsed.TotalMilliseconds);
        batch.Finished.Dispose();
        var done = batch.Done == batch.States.Length ? batch.States : batch.States[..batch.Done];
        if (batch.Error != null) { if (done.Length > 0) Flushing?.Invoke(done, null); throw new InvalidOperationException(batch.Error.Message, batch.Error); }
        return done;
    }
    /// <summary>Hands a pending batch to the screen before another call (see Flushing).</summary>
    private void Flush()
    {
        if (_batch == null) return;
        JsonObject[] states; Exception? error = null;
        try { states = Collect(); } catch (Exception e) { states = Array.Empty<JsonObject>(); error = e; }
        Flushing?.Invoke(states, error);
    }
    private JsonObject TickOnWorker(string padJson)
    {
        long t0 = Stopwatch.GetTimestamp();
        _tickArgs[0] = padJson;
        string json = _engine.Call(_tickFn, _session, _tickArgs).AsString();
        long t1 = Stopwatch.GetTimestamp();
        var state = JsonNode.Parse(json) as JsonObject ?? throw new FormatException("Некорректное состояние серии.");
        Stats.AddTick(Stopwatch.GetElapsedTime(t0, t1).TotalMilliseconds, Stopwatch.GetElapsedTime(t1).TotalMilliseconds);
        return state;
    }

    /// <summary>Where a played match's time goes (the FPS overlay, the session trail, the device smoke).</summary>
    public static class Stats
    {
        private static readonly object Gate = new();
        private static long _ticks; private static double _js, _parse, _wait;
        internal static void AddTick(double js, double parse) { lock (Gate) { _ticks++; _js += js; _parse += parse; } }
        internal static void AddWait(double ms) { lock (Gate) _wait += ms; }
        /// <summary>Since the last call: steps, ms of the rink per step, ms of reading its state per step, ms the screen waited.</summary>
        public static (long Ticks, double JsMs, double ParseMs, double WaitMs) Take()
        {
            lock (Gate)
            {
                var r = (_ticks, _ticks > 0 ? _js / _ticks : 0, _ticks > 0 ? _parse / _ticks : 0, _wait);
                _ticks = 0; _js = _parse = _wait = 0; return r;
            }
        }
    }
}
