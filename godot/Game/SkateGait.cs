using System;

namespace HockeyManagerSimulator.Game;

/// <summary>Visual gait state and per-player skating style from src/components/skateGait.ts.</summary>
public static class SkateGait
{
    public sealed class State {
        public double Burst, Stop, Back, Shuffle, Cross, OneHand, Acc, Hold;
        public int StopSide = 1;
    }
    public readonly record struct Style(double Wide, double Low, double Swing, int StopSide, double Carry, double Blade, double Lean, string Archetype, double Star);
    public readonly record struct Motion(double Speed, double PrevSpeed, double Fwd, double Lat, double Turn, bool Carrier, bool Busy);
    private static double Clamp(double x, double min, double max) => Math.Max(min, Math.Min(max, x));
    private static double Smooth(double x) { double t = Clamp(x, 0, 1); return t * t * (3 - 2 * t); }
    private static double Toward(double v, double target, double rate, double dt) => v + (target - v) * (1 - Math.Exp(-rate * dt));
    private static uint Hash(string id) {
        uint h = 2166136261;
        foreach (char c in id) h = unchecked((h ^ c) * 16777619);
        return h;
    }
    public static Style StyleOf(string id, PlayStyle.Player? p = null) {
        uint hash = Hash(id);
        double U(int k) => ((hash >> (k * 7)) & 127) / 127.0 * 2 - 1;
        string arch = PlayStyle.Archetype(p);
        double star = p == null ? 0 : PlayStyle.Star(p), k = .35 + .65 * star;
        double? Value(string key) => (arch, key) switch {
            ("speed", "low") => .9, ("speed", "swing") => .9, ("speed", "lean") => .8, ("speed", "wide") => -.3,
            ("power", "low") => -.6, ("power", "wide") => .9, ("power", "swing") => .4, ("power", "blade") => .6, ("power", "carry") => -.4,
            ("dangler", "carry") => .9, ("dangler", "low") => .4, ("dangler", "blade") => -.5, ("dangler", "wide") => .2,
            ("sniper", "carry") => .3, ("sniper", "lean") => .3, ("sniper", "low") => .2,
            ("stayHome", "carry") => .6, ("stayHome", "wide") => .6, ("stayHome", "low") => .3, ("stayHome", "swing") => -.4,
            ("offD", "swing") => .5, ("offD", "low") => .3, ("offD", "lean") => .3, _ => null
        };
        double Mix(double q, string key) { double? a = Value(key); return Clamp(q * (1 - .7 * k * (a.HasValue ? 1 : 0)) + (a ?? 0) * k, -1, 1); }
        return new Style(Mix(U(0), "wide"), Mix(U(1), "low"), Mix(U(2), "swing"), (hash & 1) != 0 ? 1 : -1,
            Mix(U(3) * .4, "carry"), Mix(0, "blade"), Mix(0, "lean"), arch, star);
    }
    public static State New(Style? style = null) => new() { StopSide = style?.StopSide ?? 1 };
    public static State Step(State g, Motion m, double dt) {
        if (dt <= 0) return g;
        double raw = (m.Speed - m.PrevSpeed) / .1;
        g.Acc = Toward(g.Acc, Clamp(raw, -20, 20), 7, dt);
        double sp = m.Speed;
        if (!m.Busy && g.Acc < -7 && sp > 3 && m.Fwd > .5) g.Hold = .3;
        else g.Hold = Math.Max(0, g.Hold - dt);
        if (sp < .5) g.Hold = 0;
        double stopT = g.Hold > 0 ? 1 : 0;
        double backT = m.Busy ? 0 : m.Fwd < -.9 && -m.Fwd > Math.Abs(m.Lat) * .8 ? Smooth((-m.Fwd - .9) / 1.2) : 0;
        double shufT = m.Busy || sp > 4.5 ? 0 : Math.Abs(m.Lat) > .7 && Math.Abs(m.Lat) > Math.Abs(m.Fwd) * 1.3 ? Math.Sign(m.Lat) * Smooth((Math.Abs(m.Lat) - .7) / 1.0) : 0;
        double burstT = m.Busy || stopT != 0 ? 0 : g.Acc > 3.4 && m.Fwd > .5 ? Smooth((g.Acc - 3.4) / 2.5) * (1 - Smooth((sp - 4.5) / 1.5)) : 0;
        double crossT = m.Busy || stopT != 0 || m.Fwd <= 0 || g.Acc < -2.5 ? 0 : Math.Sign(m.Turn) * Smooth((Math.Abs(m.Turn) - .45) / .8) * Smooth((sp - 3.2) / 1.5);
        double oneT = m.Busy || m.Carrier || stopT != 0 || m.Fwd <= 0 ? 0 : Smooth((sp - 6.0) / .8) * (1 - Smooth((Math.Abs(m.Turn) - .25) / .3)) * (1 - Smooth((g.Acc - 1) / 1.5));
        g.Stop = Toward(g.Stop, stopT, stopT > g.Stop ? 16 : 5, dt);
        g.Back = Toward(g.Back, backT, 5, dt);
        g.Shuffle = Toward(g.Shuffle, shufT, 6, dt);
        g.Burst = Toward(g.Burst, burstT, burstT > g.Burst ? 9 : 4, dt);
        g.Cross = Toward(g.Cross, crossT, 6, dt);
        g.OneHand = Toward(g.OneHand, oneT, 3, dt);
        return g;
    }
    public static double StrideRate(State g) => (1 + 1.5 * g.Burst + .6 * Math.Abs(g.Shuffle) + .35 * g.Back + .25 * Math.Abs(g.Cross)) * (1 - .9 * g.Stop);
}
