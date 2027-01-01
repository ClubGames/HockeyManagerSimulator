using System;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// The online lobby's clubs (online-match.js packClub / checkPack — teamPack.ts packTeam without its fetch): a club of
/// a loaded league with its players, ratings, lines, colours and logo, ready to go to the other device whole. One
/// engine for the session, called from a big-stack thread (JsThread.Run).
/// </summary>
public static class OnlinePacker
{
    private static Engine? _engine;
    private static readonly object Gate = new();
    private static Engine EngineFor(string source)
    {
        if (_engine != null) return _engine;
        if (string.IsNullOrWhiteSpace(source)) throw new ArgumentException("Нет сетевого движка.");
        var e = new Engine(options => options.TimeoutInterval(TimeSpan.FromMinutes(1)));
        V8Math.Install(e);
        e.Execute(source);
        return _engine = e;
    }
    /// <summary>The club <paramref name="teamId"/> of a normalized roster; <paramref name="mod"/>: {id,name,version} or "null"; <paramref name="logo"/>: a data URL or "".</summary>
    public static string Pack(string source, string roster, string teamId, string mod, string logo)
    {
        lock (Gate)
        {
            var e = EngineFor(source);
            e.SetValue("__r", roster); e.SetValue("__t", teamId); e.SetValue("__m", mod); e.SetValue("__l", logo);
            try { return e.Evaluate("HockeyOnlineMatch.packClub(__r, __t, __m, __l)").AsString(); }
            catch { _engine = null; throw; }
            finally { e.SetValue("__r", ""); e.SetValue("__l", ""); }
        }
    }
    /// <summary>The protocol version the match runtime speaks (wire.ts PROTO).</summary>
    public static int Proto(string source) { lock (Gate) return (int)EngineFor(source).Evaluate("HockeyOnlineMatch.proto").AsNumber(); }
}
