using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Port of liveShow.ts (src/components): the played 3D match as a TV broadcast shows it between the plays — after a
/// goal the scorer's celebration in close-up and then the goal's replay; at a stoppage the replay of a big moment just
/// before it (a save, a shot off the post, a hit that put a man down). The replays read the rink's own frames again
/// with a slow-motion stretch around the key moment and TV angles. Pure: rink time `tau`, world metres (centre ice
/// origin). Compared with the original in godot/tests/live-show.
/// </summary>
public static class LiveShow
{
    public sealed record Spec(string Kind, double From, double To, double Key, double? NetX, string Text, string? Player);
    public sealed record Play(double Tau, string Kind, string Text, string? Player);
    public sealed record Moment(Play Play, string Kind, double Score);

    /// <summary>Goals: the live celebration (rink seconds), then the replay from a few seconds before the goal.</summary>
    public const double GoalCelebrate = 3.4, GoalBefore = 5.4, GoalAfter = 3.2;
    /// <summary>Slow motion around the key moment: from `before` seconds ahead to `after` past it, at `rate`.</summary>
    public const double SlowBefore = 1.0, SlowAfter = .55, SlowRate = .36;
    /// <summary>The least game time between two replays of moments at stoppages (seconds of the game clock).</summary>
    public const double MomentGap = 150;
    /// <summary>The goal line's distance from centre ice (replayMotion NET_X).</summary>
    public const double NetX = 26;

    private static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));

    /// <summary>Real seconds the replay lasts.</summary>
    public static double Length(Spec r)
    {
        double a = Math.Max(r.From, r.Key - SlowBefore), b = Math.Min(r.To, r.Key + SlowAfter);
        return (a - r.From) + Math.Max(0, b - a) / SlowRate + Math.Max(0, r.To - b);
    }
    /// <summary>The rink time shown `real` seconds into the replay.</summary>
    public static double Tau(Spec r, double real)
    {
        double a = Math.Max(r.From, r.Key - SlowBefore), b = Math.Min(r.To, r.Key + SlowAfter);
        if (real <= a - r.From) return r.From + Math.Max(0, real);
        double slow = (b - a) / SlowRate;
        if (real <= a - r.From + slow) return a + (real - (a - r.From)) * SlowRate;
        return Math.Min(r.To, b + real - (a - r.From) - slow);
    }
    /// <summary>Whether `tau` is inside the slow-motion stretch.</summary>
    public static bool Slow(Spec r, double tau) => tau >= Math.Max(r.From, r.Key - SlowBefore) && tau <= Math.Min(r.To, r.Key + SlowAfter);

    /// <summary>How much a play is worth a replay (null: not).</summary>
    public static (string Kind, double Score)? Score(Play p)
    {
        string t = p.Text.ToLowerInvariant();
        if (p.Kind == "wide" && t.Contains("штанга")) return ("post", 3);
        if (p.Kind == "wide" && t.Contains("пустых")) return ("miss", 2.5);
        if (p.Kind == "save" || (p.Kind == "freeze" && (t.Contains("сейв") || t.Contains("ловит")))) return ("save", 2.2);
        if (p.Kind == "freeze" && t.Contains("накрывает")) return ("save", 2);
        if (p.Kind == "hit" && t.Contains("на льду")) return ("hit", 2.6);
        if (p.Kind == "hit" && !t.Contains("увернулся") && !t.Contains("устоял")) return ("hit", 1.2);
        if (p.Kind == "block") return ("save", 1.4);
        return null;
    }
    /// <summary>The moment worth a replay among the plays in (from, to] — the best one (the latest of equals), at
    /// least a proper chance or a big hit; none when a goal or the siren is among them.</summary>
    public static Moment? Pick(IEnumerable<Play> plays, double from, double to)
    {
        Moment? best = null;
        foreach (var p in plays)
        {
            if (p.Tau <= from || p.Tau > to) continue;
            if (p.Kind == "goal") return null;
            if (p.Kind == "freeze" && p.Text.StartsWith("Сирена", StringComparison.Ordinal)) return null;
            if (Score(p) is not { } m || m.Score < 2) continue;
            if (best == null || m.Score >= best.Score) best = new Moment(p, m.Kind, m.Score);
        }
        return best;
    }
    /// <summary>A moment's replay window: a few seconds of the build-up, the key moment, a moment after (not past `limit`).</summary>
    public static Spec MomentReplay(Moment m, double? netX, double limit)
    {
        double key = m.Play.Tau;
        return new Spec(m.Kind, key - (m.Kind == "hit" ? 3 : 3.8), Math.Min(limit, key + 1.5), key, m.Kind == "hit" ? null : netX, m.Play.Text, m.Play.Player);
    }
    /// <summary>A goal's replay window.</summary>
    public static Spec GoalReplay(double goalTau, double netX, string text, string? player) =>
        new("goal", goalTau - GoalBefore, goalTau + GoalAfter, goalTau, netX, text, player);

    /// <summary>The side camera along the build-up, the close one from just before the key moment.</summary>
    public static string Angle(Spec r, double vt) => vt < r.Key - SlowBefore - .1 ? "side" : "close";

    /// <summary>The replay's camera at rink time `vt` looking at `focus` (the puck, smoothed by the caller): low on the
    /// near side along the build-up; then for a play at a net from behind and above it looking out at the shooter;
    /// for a hit low at ice level beside it.</summary>
    public static LiveCameras.Pose Camera(Spec r, double vt, double fx, double fz)
    {
        if (Angle(r, vt) == "side") return new(new(Clamp(fx * .82, -22, 22), 4.4, 17.5), new(fx, .7, fz * .6), 36);
        if (r.NetX is double nx)
        {
            double s = Math.Sign(nx) is int sg && sg != 0 ? sg : 1;
            return new(new(s * 29.2, 2.9, Clamp(-fz * .35, -3.5, 3.5) + 1.2), new(fx - s * 1.5, .6, fz), 44);
        }
        double zSide = fz > 0 ? -1 : 1;
        return new(new(Clamp(fx + 4.5, -27, 27), 1.35, Clamp(fz + zSide * 7.5, -13.8, 13.8)), new(fx, 1, fz), 38);
    }
    /// <summary>The celebration close-up: in front of the scorer (on the side of centre ice), slowly circling him.</summary>
    public static LiveCameras.Pose Celebrate(double t, double sx, double sz)
    {
        double a = Math.Atan2(-sz, -sx) + Math.Sin(t * .4) * .55;
        double d = 4.8 - Math.Min(1, t / 3) * .8;
        return new(new(Clamp(sx + Math.Cos(a) * d, -28.5, 28.5), 1.9, Clamp(sz + Math.Sin(a) * d, -13.5, 13.5)), new(sx, 1.2, sz), 34);
    }
}
