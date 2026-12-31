using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// A fight in the 3D match (port of fightMotion.ts): the stick dropped and the gloves shaken off, the fists up, circling;
/// then the left hand grabs the jersey and the right throws — hooks over the top, uppercuts in close — a punch that lands
/// snaps the other man's head away; often one helmet comes off (pulled off by the other man); the winner's last punch
/// puts the loser down (the rink knocks him over at <see cref="Ko"/>).
/// Pure: what each of the two does at a moment of the fight, from who they are, who wins and how long it has gone
/// (the frames carry the fight's progress and the winner, nothing else). Seconds from the gloves dropped.
/// </summary>
internal static class FightMotion
{
    /// <summary>The whole fight (rinkPlayback.ts FIGHT_DUR), s.</summary>
    internal const float Dur = 5.2f;
    /// <summary>The loser goes down (the rink knocks him over then).</summary>
    internal const float Ko = Dur - 1.1f;
    /// <summary>A punch: drawn back, thrown (the fist gets there at the punch's T), brought back to the guard (s).</summary>
    internal const float Wind = .17f, Strike = .1f, Back = .26f;
    private const float Cycle = Wind + Strike + Back + .02f;

    internal enum PunchKind { Hook, Upper, Jab }
    internal readonly record struct Punch(float T, PunchKind Kind, bool Land);
    internal sealed record Plan(bool Righty, float Stick, float Glove0, float Glove1, float Guard, float Grab, Punch[] Punches, float? Pull);

    /// <summary>FNV-1a over the string: a number 0…1 per (key, salt), the same on every device (fightMotion.ts h01).</summary>
    internal static float H01(string key, int salt)
    {
        unchecked
        {
            uint h = 2166136261u ^ ((uint)(salt + 1) * 2654435761u);
            foreach (char c in key) h = (h ^ c) * 16777619u;
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            return (float)(h / 4294967296.0);
        }
    }

    /// <summary>One fighter's fight (me against foe; win: he wins it).</summary>
    internal static Plan PlanFor(string me, string foe, bool win)
    {
        string k = me + "|" + foe, pair = string.CompareOrdinal(me, foe) < 0 ? me + "|" + foe : foe + "|" + me;
        float R(int i) => H01(k, i);
        bool righty = R(1) < .82f;
        float stick = .1f + .1f * R(2), g0 = .28f + .1f * R(3), g1 = g0 + .1f + .08f * R(4);
        float guard = g1 + .1f, grab = 1.35f + .3f * R(5);
        // a helmet comes off in most fights: the winner pulls the loser's off, now and then the other way round
        bool helmet = H01(pair, 7) < .68f, loserPulls = H01(pair, 8) < .18f;
        float? pull = helmet && win != loserPulls ? 2.25f + .55f * H01(pair, 9) : null;
        var punches = new List<Punch>();
        // the winner throws more and lands more; his last one, just before the KO, lands
        float gap0 = win ? Cycle : Cycle + .06f, gap1 = win ? Cycle + .2f : Cycle + .32f, lands = win ? .72f : .34f, last = win ? Ko - .1f : Ko - .45f;
        float t = grab + .3f + (win ? 0 : .22f) + .15f * R(10);
        float end = win ? last - .15f : last + .15f;
        for (int i = 0; t < end; i++)
        {
            // (not while his hand is up on the helmet: the next one after the yank)
            if (pull is float pl && t > pl - .55f && t < pl + .3f) t = pl + .3f + .1f * R(80 + i);
            if (t >= end) break;
            punches.Add(new Punch(t, R(20 + i) < .62f ? PunchKind.Hook : PunchKind.Upper, R(40 + i) < lands));
            t += gap0 + (gap1 - gap0) * R(60 + i);
        }
        if (win)
        {
            while (punches.Count > 0 && last - punches[^1].T < Cycle) punches.RemoveAt(punches.Count - 1);
            punches.Add(new Punch(last, R(90) < .5f ? PunchKind.Hook : PunchKind.Upper, true));
        }
        // a jab or two while they size each other up (well short)
        float jab = .85f + .25f * R(11);
        if (jab + Back < grab - .1f && (punches.Count == 0 || punches[0].T - jab >= Cycle)) punches.Insert(0, new Punch(jab, PunchKind.Jab, false));
        return new Plan(righty, stick, g0, g1, guard, grab, punches.ToArray(), pull);
    }

    /// <summary>What one fighter does at a moment (fightMotion.ts FightPose).</summary>
    internal struct Pose
    {
        /// <summary>The gloves being shaken off: the arms flicked down and out 0…1.</summary>
        public float Drop;
        /// <summary>The fists up 0…1; the holding hand on his jersey 0…1.</summary>
        public float Guard, Grab;
        /// <summary>The holding hand up to the other man's helmet 0…1, and the yank 0…1.</summary>
        public float Pull, Yank;
        /// <summary>The punch under way (none: Cock = Ext = 0): drawn back 0…1, out 0…1 (at the target at 1).</summary>
        public bool Punching; public PunchKind Kind; public float Cock, Ext;
        /// <summary>A punch of the other man's landing on him: the snap 0…1 and which kind; the side of his head (+1 his left).</summary>
        public float Hit; public PunchKind HitKind; public int HitSide;
        /// <summary>The winner after the KO: standing tall over him, the arms down 0…1.</summary>
        public float Over;
        /// <summary>What is off by now.</summary>
        public bool StickOff, Glove0Off, Glove1Off, HelmetOff;
        /// <summary>He throws with his right (most do).</summary>
        public bool Righty;
    }

    private static float Sm(float v) { float t = Math.Clamp(v, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>What he does s seconds into the fight.</summary>
    internal static Pose PoseAt(Plan me, Plan foe, float s, bool win)
    {
        var p = new Pose { Righty = me.Righty, HitSide = foe.Righty ? 1 : -1 };
        p.Drop = s < me.Stick ? 0 : s < me.Guard ? MathF.Sin(MathF.PI * Math.Min(1, (s - me.Stick) / (me.Guard - me.Stick))) : 0;
        p.Over = win ? Sm((s - Ko - .15f) / .5f) : 0;
        p.Guard = Sm((s - me.Guard) / .3f) * (1 - p.Over);
        p.Grab = Sm((s - me.Grab) / .22f) * (1 - p.Over);
        if (me.Pull is float pl)
        {
            // up to the helmet (.35 s), the yank (.2 s), back to the jersey
            float u = s - pl;
            p.Pull = u < -.35f ? 0 : u < 0 ? Sm((u + .35f) / .3f) : u < .25f ? 1 : 1 - Sm((u - .25f) / .3f);
            p.Yank = u < -.05f ? 0 : u < .15f ? Sm((u + .05f) / .2f) : 1 - Sm((u - .15f) / .4f);
            p.Grab *= 1 - p.Pull;
        }
        foreach (var pu in me.Punches)
        {
            float a = pu.T - Strike - Wind, b = pu.T + Back;
            if (s < a || s >= b) continue;
            p.Punching = true; p.Kind = pu.Kind;
            if (s < pu.T - Strike) { p.Cock = Sm((s - a) / Wind); p.Ext = 0; }
            else if (s < pu.T) { float u = (s - (pu.T - Strike)) / Strike; p.Cock = 1 - u; p.Ext = MathF.Pow(u, .7f); }
            else { p.Cock = 0; p.Ext = 1 - Sm((s - pu.T) / Back); }
            break;
        }
        if (p.Over > 0) { p.Cock *= 1 - p.Over; p.Ext *= 1 - p.Over; }
        foreach (var pu in foe.Punches)
        {
            if (!pu.Land) continue;
            float e = s - pu.T;
            if (e < 0 || e > .7f) continue;
            float v = e < .05f ? e / .05f : MathF.Exp(-(e - .05f) * 6);
            if (v > p.Hit) { p.Hit = v; p.HitKind = pu.Kind; }
        }
        p.StickOff = s >= me.Stick; p.Glove0Off = s >= me.Glove0; p.Glove1Off = s >= me.Glove1;
        p.HelmetOff = foe.Pull is float fp && s >= fp + .05f;
        return p;
    }

    /// <summary>Smoke: plans are deterministic, the winner's last punch lands just before the KO, poses stay in range.</summary>
    internal static string SelfTest()
    {
        var w = PlanFor("h:1", "a:2", true); var l = PlanFor("a:2", "h:1", false);
        if (!System.Linq.Enumerable.SequenceEqual(PlanFor("h:1", "a:2", true).Punches, w.Punches)) throw new Exception("fight: plan not deterministic");
        if (w.Punches.Length < 3 || !w.Punches[^1].Land || Math.Abs(w.Punches[^1].T - (Ko - .1f)) > 1e-4f) throw new Exception("fight: the winner's last punch");
        for (int i = 1; i < w.Punches.Length; i++) if (w.Punches[i].T - w.Punches[i - 1].T < Cycle - 1e-4f) throw new Exception("fight: punches too close");
        if (w.Pull != null && l.Pull != null) throw new Exception("fight: both pull a helmet");
        int punching = 0; float hit = 0;
        for (float s = 0; s < Dur; s += 1 / 60f)
        {
            var a = PoseAt(w, l, s, true); var b = PoseAt(l, w, s, false);
            foreach (var q in new[] { a, b })
                if (!float.IsFinite(q.Drop + q.Guard + q.Grab + q.Pull + q.Yank + q.Cock + q.Ext + q.Hit + q.Over) || q.Guard > 1 || q.Ext > 1 || q.Hit > 1.0001f) throw new Exception($"fight: pose out of range at {s:0.00}");
            if (a.Punching) punching++; hit = Math.Max(hit, b.Hit);
        }
        var end = PoseAt(w, l, Dur - .05f, true);
        if (punching < 20 || hit < .9f || end.Over < .9f || !end.StickOff || !end.Glove1Off) throw new Exception($"fight: choreography (punching {punching} frames, hit {hit:0.00}, over {end.Over:0.00})");
        return $"fight ok, {w.Punches.Length}+{l.Punches.Length} punches";
    }
}
