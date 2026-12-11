using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>An isolated, stateful experimental PlayRink session. Not a career save.</summary>
public sealed class InteractiveShootoutKernel
{
    private readonly Engine _engine;
    public InteractiveShootoutKernel(string source, string roster, string request, uint seed, bool period = false, bool match = false)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(roster))
            throw new ArgumentException("Нет данных встроенной лиги или движка.");
        _engine = new Engine(options => options.TimeoutInterval(TimeSpan.FromMinutes(2)));
        V8Math.Install(_engine); // bit-identical Math with Node/V8, see V8Math
        _engine.Execute(source);
        _engine.SetValue("__roster", roster); _engine.SetValue("__request", request); _engine.SetValue("__seed", (double)seed);
        _engine.Execute(match ? "var __rinkSession = HockeyInteractiveShootout.createMatch(__roster, __request, __seed);" : period ? "var __rinkSession = HockeyInteractiveShootout.createPeriod(__roster, __request, __seed);" : "var __rinkSession = HockeyInteractiveShootout.create(__roster, __request, __seed);");
    }
    private InteractiveShootoutKernel(Engine engine) { _engine = engine; }
    /// <summary>
    /// A career match played on the ice (career-play.js). Same session API as the friendly match;
    /// <see cref="Commit"/> runs the original career transaction once the match has ended.
    /// </summary>
    public static InteractiveShootoutKernel Career(string source, string state, string request, uint seed)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(state))
            throw new ArgumentException("Нет данных карьеры или движка.");
        var engine = new Engine(options => options.TimeoutInterval(TimeSpan.FromMinutes(2)));
        V8Math.Install(engine);
        engine.Execute(source);
        engine.SetValue("__careerState", state); engine.SetValue("__request", request); engine.SetValue("__seed", (double)seed);
        engine.Execute("var __rinkSession = HockeyCareerPlay.createCareerMatch(__careerState, __request, __seed); __careerState = null;");
        return new InteractiveShootoutKernel(engine);
    }
    /// <summary>Career only: {state, randomState, gameId, clips} after the final siren; at most once.</summary>
    public JsonObject Commit(uint randomState, long now)
    {
        lock (_gate)
        {
            _engine.SetValue("__commitRandom", (double)randomState); _engine.SetValue("__commitNow", (double)now);
            return Read("__rinkSession.commit(__commitRandom, __commitNow)");
        }
    }
    // Jint is single-threaded: the career save runs Commit off the main thread while the
    // screen may still read the finished session (report, recordings).
    private readonly object _gate = new();
    private JsonObject Read(string expression) { lock (_gate) return JsonNode.Parse(_engine.Evaluate(expression).AsString()) as JsonObject
        ?? throw new FormatException("Некорректное состояние серии."); }
    public JsonObject Metadata() => Read("__rinkSession.metadata()");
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
        lock (_gate)
        {
            _engine.SetValue("__liveGoalReplayIndex", index);
            return Read("__rinkSession.liveGoalReplay(__liveGoalReplayIndex)");
        }
    }
    /// <summary>Recorded goal availability and one clip, only at a match break or final.</summary>
    public JsonObject GoalReplays() => Read("__rinkSession.goalReplays()");
    public JsonObject GoalReplay(int index)
    {
        lock (_gate)
        {
            _engine.SetValue("__goalReplayIndex", index);
            return Read("__rinkSession.goalReplay(__goalReplayIndex)");
        }
    }
    /// <summary>Match-only, read-only shootout selection at the post-overtime break.</summary>
    public JsonObject Shooters() => Read("__rinkSession.shooters()");
    public JsonObject SetShooters(string idsJson)
    {
        lock (_gate)
        {
            _engine.SetValue("__shooters", idsJson);
            return Read("__rinkSession.setShooters(__shooters)");
        }
    }
    public JsonObject Command(string name)
    {
        lock (_gate)
        {
            _engine.SetValue("__command",name);
            return Read("__rinkSession.command(__command)");
        }
    }
    /// <summary>Advance exactly one 1/60-second step. Input contains held button states.</summary>
    public JsonObject Tick(string padJson)
    {
        lock (_gate)
        {
            _engine.SetValue("__pad", padJson);
            return Read("__rinkSession.tick(__pad)");
        }
    }
}
