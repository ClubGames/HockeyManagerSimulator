using System;
using System.Collections.Generic;
using System.Linq;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// matchOutro.ts — after the final siren (3D): what the teams do when the match is over, as a hockey broadcast shows it.
///  · every win — the winners pour over the boards (most of them hop it, a few go through the gate) and mob their goalie
///    at his crease, sticks up; the losers glide to a stop, heads down, tap their own goalie's pads and leave through
///    their gate down the tunnel; then the winners line up and salute the crowd, the star of the match takes a solo bow,
///    and they file off through the gate;
///  · a playoff series won — the same, and before the salute the handshake line at centre ice;
///  · the final won (the Cup) — sticks and gloves fly, the pile on the goalie, the losers on their knees, the handshake
///    line; then the red carpet and the table with the Cup, the captain lifts it (confetti, lasers), the lap of honour,
///    the hand-off and the champions' photo round the Cup.
/// Pure (no Godot nodes), a line-by-line port: seconds since the siren, world metres (origin centre ice, x along the
/// rink, z across it; the benches on −z, the cameras' side +z), headings atan2(−dz, dx). The arena's places (the gates,
/// the tunnels, the officials' door) are MatchIntro's.
/// </summary>
internal static class MatchOutro
{
    internal readonly record struct P2(double X, double Z);
    /// <summary>The scene: who won (0 home, 1 away), win / series / cup, the score (home, away) and how it ended (ot, so),
    /// the star of the match (a winner), the series after this game (home, away wins), the trophy and the season.</summary>
    internal sealed record Spec(int Winner, string Kind, int[] Score, string? End = null, string? Star = null, int[]? Series = null, string? Cup = null, string? Season = null);
    /// <summary>A man at the siren: on the ice (x, z, facing) or on a seat (the bench; a penalty box counts as the ice).</summary>
    internal sealed record Skater(string Id, int Side, bool Goalie, double X, double Z, double? Heading, bool OnIce, bool Starter = false, bool Captain = false, double Rating = 0);
    internal sealed class Pose
    {
        internal double X, Y, Z, Heading, Speed; internal bool Visible = true;
        /// <summary>walking on the skates off the ice 0…1</summary>
        internal double Walk;
        internal bool Sit;
        /// <summary>stick (or arms) raised; the free hand pumping; the right hand out shaking hands; on one knee; head down;
        /// holding the Cup (.5 at the chest, 1 high over the head) — all 0…1</summary>
        internal double Cheer, Pump, Shake, Kneel, Slump, Trophy;
        /// <summary>no stick in his hands (thrown away / the Cup in them)</summary>
        internal bool NoStick;
    }
#pragma warning disable CS0649 // (Shake: in the original's type, set by nobody — the handshake hands come from Poses)
    internal sealed class Mods { internal double? Cheer, Pump, Shake, Kneel, Slump, Trophy; internal bool? NoStick, Sit; }
#pragma warning restore CS0649
    internal sealed class PathL { internal P2[] Pts = Array.Empty<P2>(); internal double[] Cum = Array.Empty<double>(); internal double Len; }
    internal sealed class Seg
    {
        internal double T0, T1; internal PathL P = null!;
        /// <summary>glide: speeds up, cruises, slows (a skater); else steady (walking)</summary>
        internal bool Glide;
        internal double? Face;
        /// <summary>"auto": walking where the path is off the ice; "hop": over the boards</summary>
        internal string? Step;
        internal bool Hide; internal Func<double, Mods>? Mods;
    }
    internal sealed class Track { internal List<Seg> Segs = new(); internal P2 Start; internal double StartHeading; internal bool StartSit; internal Func<double, Mods>? StartMods; }
    internal sealed class Shot { internal double T0, T1; internal string Kind = ""; internal string? Id; }
    internal sealed record Chapter(double T0, string Title, string? Who = null, string? Sub = null);
    internal sealed class Times { internal double Mob, Shake = double.NaN, Salute = double.NaN, Star = double.NaN, Exit = double.NaN, Setup = double.NaN, Lift = double.NaN, Lap = double.NaN, Photo = double.NaN, Length; }
    internal sealed class Holder { internal string Id = ""; internal double T0, T1; }
    internal sealed class Line { internal double T0, T1, V, Gap; internal string[][] Files = new string[2][]; internal double[] Z = new double[2]; internal double[] X0 = new double[2]; }
    internal readonly record struct Throw(string Id, double T, double Seed);
    internal sealed class Plan
    {
        internal Spec Spec = null!; internal List<Skater> Skaters = new(); internal Dictionary<string, Track> Tracks = new();
        internal double[] Nets = new double[2]; internal Times T = new();
        internal List<Shot> Shots = new(); internal List<Chapter> Chapters = new(); internal List<Holder> Holders = new();
        internal Line? Line; internal List<Throw> Throws = new();
    }
    internal readonly record struct Vec(double X, double Y, double Z);
    internal readonly record struct Cam(Vec Pos, Vec Look, double Fov);
    internal readonly record struct Cup(string? Holder, bool OnTable, double Table, double Carpet);
    internal readonly record struct Show(double Level, double Burst, double Confetti, double Flashes);
    internal readonly record struct Official(double X, double Z, double Heading, double Speed, bool Visible, double Walk);

    private static readonly double HW = RinkGeometry.Width / 2, HL = RinkGeometry.Length / 2;
    /// <summary>Skating paces (m/s at cruise): rushing to the goalie, an easy glide, the dejected losers, walking off the ice.</summary>
    internal static class Pace { internal const double Rush = 6.4, GlideV = 4.6, Slow = 2.6, Walk = 2.1, LineV = 1.9, Lap = 6.4; }
    /// <summary>The Cup's table and the carpet to it (from the boards on the cameras' side).</summary>
    internal static class CupTable { internal const double X = 0, Z = 3.4, H = .82; }
    internal static class Carpet { internal const double X = 0, Width = 2.2; internal static double Z0 => HW; internal const double Z1 = CupTable.Z + .6; }

    internal static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
    internal static double Smooth(double v) { double t = Clamp(v, 0, 1); return t * t * (3 - 2 * t); }
    private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    private static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
    private static double Dist(P2 a, P2 b) => Hypot(a.X - b.X, a.Z - b.Z);
    private static double Head(double dx, double dz) => Math.Atan2(-dz, dx);
    private static double AngLerp(double a, double b, double u) { double d = b - a; while (d > Math.PI) d -= Math.PI * 2; while (d < -Math.PI) d += Math.PI * 2; return a + d * u; }
    /// <summary>JavaScript's Math.sign (0 for 0).</summary>
    private static double Sign(double v) => v > 0 ? 1 : v < 0 ? -1 : 0;
    /// <summary>Facing +z (the cameras, the main stands), −z (the benches).</summary>
    private const double ToCam = -Math.PI / 2, ToBench = Math.PI / 2;
    private static double Bell(double a, double b, double t) => t > a && t < b ? Math.Sin(Math.PI * (t - a) / (b - a)) : 0;
    private static double Ramp(double a, double d, double t) => Smooth((t - a) / d);
    /// <summary>A small stable pseudo-random number per id (0…1).</summary>
    internal static double HashOf(string s, int k = 0)
    {
        uint h = unchecked(2166136261u ^ (uint)k);
        foreach (char c in s) h = unchecked((h ^ c) * 16777619u);
        return (h % 10007) / 10007.0;
    }

    private static PathL MakePath(IList<P2> pts)
    {
        var clean = new List<P2>();
        for (int i = 0; i < pts.Count; i++) if (i == 0 || Dist(pts[i], pts[i - 1]) > 1e-4) clean.Add(pts[i]);
        if (clean.Count < 2) clean.Add(clean[0]);
        var cum = new double[clean.Count];
        for (int i = 1; i < clean.Count; i++) cum[i] = cum[i - 1] + Dist(clean[i - 1], clean[i]);
        return new PathL { Pts = clean.ToArray(), Cum = cum, Len = cum[^1] };
    }
    internal readonly record struct At(double X, double Z, double Dx, double Dz);
    private static At Along(PathL p, double s)
    {
        var pts = p.Pts; var cum = p.Cum;
        if (p.Len <= 0 || s <= 0) return new At(pts[0].X, pts[0].Z, pts[1].X - pts[0].X, pts[1].Z - pts[0].Z);
        if (s >= p.Len) { var a0 = pts[^2]; var b0 = pts[^1]; return new At(b0.X, b0.Z, b0.X - a0.X, b0.Z - a0.Z); }
        int lo = 0, hi = cum.Length - 1;
        while (hi - lo > 1) { int m = (lo + hi) >> 1; if (cum[m] <= s) lo = m; else hi = m; }
        double d = cum[hi] - cum[lo]; double u = (s - cum[lo]) / (d == 0 ? 1 : d); var a = pts[lo]; var b = pts[hi];
        return new At(Lerp(a.X, b.X, u), Lerp(a.Z, b.Z, u), b.X - a.X, b.Z - a.Z);
    }
    private static List<P2> Bezier(P2 a, P2 b, P2 c, P2 d, int n = 24)
    {
        var o = new List<P2>(n + 1);
        for (int i = 0; i <= n; i++)
        {
            double u = (double)i / n, v = 1 - u;
            o.Add(new P2(v * v * v * a.X + 3 * v * v * u * b.X + 3 * v * u * u * c.X + u * u * u * d.X, v * v * v * a.Z + 3 * v * v * u * b.Z + 3 * v * u * u * c.Z + u * u * u * d.Z));
        }
        return o;
    }
    /// <summary>A skater's curve from a (going his way `h`) to b, arriving along `arrive` (or straight in).</summary>
    private static PathL Curve(P2 a, double? h, P2 b, double? arrive = null)
    {
        double d = Dist(a, b);
        if (d < .05) return MakePath(new[] { a, b });
        double k = Math.Min(4, d * .4);
        var o = h is double hh ? new P2(Math.Cos(hh), -Math.Sin(hh)) : new P2((b.X - a.X) / d, (b.Z - a.Z) / d);
        var inn = arrive is double ar ? new P2(Math.Cos(ar), -Math.Sin(ar)) : new P2((b.X - a.X) / d, (b.Z - a.Z) / d);
        var c1 = new P2(Clamp(a.X + o.X * k, -HL + 1.2, HL - 1.2), Clamp(a.Z + o.Z * k, -HW + 1, HW - 1));
        return MakePath(Bezier(a, c1, new P2(b.X - inn.X * k * .7, b.Z - inn.Z * k * .7), b));
    }
    /// <summary>Glide easing (accelerate over the first `A` of the time, cruise, slow over the last `A`): position share and speed factor.</summary>
    private const double A = .28;
    private static (double E, double V) GlideE(double u)
    {
        double n = 1 / (1 - A);
        if (u <= 0) return (0, 0);
        if (u >= 1) return (1, 0);
        if (u < A) return (u * u / (2 * A) * n, u / A * n);
        if (u < 1 - A) return ((u - A / 2) * n, n);
        double w = 1 - u;
        return (1 - w * w / (2 * A) * n, w / A * n);
    }
    /// <summary>How long a glide of `len` metres takes at cruise `pace` (a long way is skated harder: up to 8.2 m/s).</summary>
    private static double GlideTime(double len, double pace) => Math.Max(.6, len / (Math.Min(Math.Max(pace, 8.2), pace * (1 + Math.Max(0, len - 12) / 36)) * (1 - A)));

    /// <summary>Off the ice he walks (the bench floor, the tunnel), on it he skates.</summary>
    internal static double WalkAt(double z) => Clamp((Math.Abs(z) - (HW - .3)) / .5, 0, 1);
    /// <summary>The bench floor stands a little above the ice.</summary>
    private static double FloorAt(double z) => z < -HW - .05 ? MatchIntro.BenchFloor : 0;
    /// <summary>The ice edge in front of a seat (bench: the −z boards, a penalty box: the +z ones).</summary>
    private static P2 EdgeOf(P2 s, double inset = .7) => new(Clamp(s.X, -HL + 3, HL - 3), Sign(s.Z != 0 ? s.Z : -1) * (HW - inset));
    private static P2 Gate(int side) { var g = MatchIntro.GateDoor(side); return new P2(g.X, g.Z); }
    /// <summary>The walk off: through a team's gate, along the bench floor, out through the gap in its back wall and into the tunnel.</summary>
    private static PathL TunnelOut(int side, P2 from)
    {
        var door = Gate(side); double gx = MatchIntro.TunnelGapX(side);
        return MakePath(new[] { from, new P2(door.X, -HW + .7), new P2(door.X, -(HW + .72)), new P2(gx, -(HW + .72)), new P2(gx, -(HW + 2.2)), new P2(gx, MatchIntro.TunnelZ) });
    }
    /// <summary>Out of a seat through the gate onto the ice (walking along the bench floor first).</summary>
    private static PathL GateIn(int side, P2 seat, P2 to)
    {
        var door = Gate(side); var onIce = new P2(door.X, -HW + .7);
        var pts = new List<P2> { seat, new(seat.X, -(HW + .72)), new(door.X, -(HW + .72)), onIce };
        pts.AddRange(Curve(onIce, ToCam, to).Pts.Skip(1));
        return MakePath(pts);
    }
    /// <summary>Over the boards from a seat: up onto them (the arc is the pose's job), down onto the ice, away to `to`.</summary>
    private static (PathL Hop, PathL Skate) HopIn(P2 seat, P2 to)
    {
        var e = EdgeOf(seat);
        return (MakePath(new[] { seat, new P2(seat.X, Sign(seat.Z) * (HW + .25)), e }), Curve(e, Sign(seat.Z) < 0 ? ToCam : ToBench, to));
    }

    /// <summary>Lays the whole scene out (once, at the siren). `nets`: the x of the goal line each side defended at the end.</summary>
    internal static Plan PlanOutro(Spec spec, List<Skater> skaters, double[] nets)
    {
        int W = spec.Winner, L = 1 - W; bool cup = spec.Kind == "cup", series = spec.Kind != "win";
        var tracks = new Dictionary<string, Track>();
        List<Skater> TeamOf(int side) => skaters.Where(s => s.Side == side).ToList();
        Skater? GoalieOf(int side) => TeamOf(side).FirstOrDefault(s => s.Goalie && s.Starter) ?? TeamOf(side).FirstOrDefault(s => s.Goalie && s.OnIce) ?? TeamOf(side).FirstOrDefault(s => s.Goalie);
        var gW = GoalieOf(W); var gL = GoalieOf(L);
        double Sgn(int side) { double s = Sign(nets[side]); return s != 0 ? s : side != 0 ? -1 : 1; }
        // in front of a side's crease, facing out toward centre ice
        P2 Crease(int side) => new(nets[side] - Sgn(side) * 1.7, 0);
        double OutFace(int side) => Sgn(side) > 0 ? Math.PI : 0;
        var cW = Crease(W); var cL = Crease(L);
        Track Add(Skater s, bool? sitAt = null)
        {
            bool sit = sitAt ?? !s.OnIce;
            var t = new Track { Start = new P2(s.X, s.Z), StartHeading = s.Heading ?? (s.OnIce ? OutFace(s.Side) : (s.Z < 0 ? ToCam : ToBench)), StartSit = sit };
            tracks[s.Id] = t; return t;
        }
        (P2 At, double H, double End) Tail(Track t)
        {
            if (t.Segs.Count == 0) return (t.Start, t.StartHeading, 0);
            var last = t.Segs[^1]; var q = Along(last.P, last.P.Len);
            return (new P2(q.X, q.Z), last.Face ?? (last.P.Len > .05 ? Head(q.Dx, q.Dz) : t.StartHeading), last.T1);
        }
        // glide from where the track ends to `to` starting at t0 (returns the arrival time)
        double Go(Track t, double t0, P2 to, double pace, double? face = null, Func<double, Mods>? mods = null, double? arrive = null)
        {
            var (at, h, _) = Tail(t);
            var p = Curve(at, Dist(at, to) > 2 ? h : null, to, arrive);
            double t1 = t0 + GlideTime(p.Len, pace);
            t.Segs.Add(new Seg { T0 = t0, T1 = t1, P = p, Glide = true, Face = face, Mods = mods });
            return t1;
        }
        void Stay(Track t, double t0, double t1, double? face = null, Func<double, Mods>? mods = null)
        {
            var (at, h, _) = Tail(t);
            t.Segs.Add(new Seg { T0 = t0, T1 = t1, P = MakePath(new[] { at, at }), Glide = false, Face = face ?? h, Mods = mods });
        }
        double Leave(Track t, int side, double t0, double pace, Func<double, Mods>? mods = null)
        {
            var (at, _, _) = Tail(t);
            var p = TunnelOut(side, at);
            // skating to the gate, walking from it: one steady pace that slows off the ice (the time is the sum of both)
            double onIce = Dist(at, new P2(Gate(side).X, -HW + .7)), off = p.Len - onIce;
            double t1 = t0 + onIce / (pace * .85) + off / Pace.Walk;
            t.Segs.Add(new Seg { T0 = t0, T1 = t1, P = p, Glide = false, Step = "auto", Hide = true, Mods = mods });
            return t1;
        }

        // ---- the winners: to the goalie ----
        var wList = TeamOf(W); var lList = TeamOf(L);
        var wSkaters = wList.Where(s => s != gW).ToList();
        // the ring round the goalie: the men on the ice close in, the bench outside them
        double ringFace = OutFace(W);
        P2 Ring(int k)
        {
            int row = k < 6 ? 0 : k < 14 ? 1 : 2, inRow = row == 0 ? k : row == 1 ? k - 6 : k - 14, n = row == 0 ? 6 : row == 1 ? 8 : 10;
            double r = new[] { 1.25, 2.15, 3.05 }[row], a = ringFace + (n > 1 ? Lerp(-1.75, 1.75, (double)inRow / (n - 1)) : 0) + (row == 1 ? .12 : 0);
            return new P2(cW.X + Math.Cos(a) * r, Clamp(cW.Z - Math.Sin(a) * r, -HW + 1, HW - 1));
        }
        double DistS(Skater s, P2 p) => Hypot(s.X - p.X, s.Z - p.Z);
        var onIceW = wSkaters.Where(s => s.OnIce).OrderBy(s => DistS(s, cW)).ToList();
        var benchW = wSkaters.Where(s => !s.OnIce).OrderBy(s => DistS(s, cW)).ToList();
        Func<double, Mods> CheerMods(double t0) => t => new Mods { Cheer = Ramp(t0, .4, t) * (cup ? .9 : 1), Pump = .5 * Bell(t0 + .6, t0 + 3.4, t) + .35 * Math.Max(0, Math.Sin(t * 2.3 + t0)), NoStick = cup && t > t0 + .1, Kneel = 0 };
        double mobEnd = 5.6;
        if (gW != null)
        {
            var g = Add(gW);
            double arrive = Go(g, .1, cW, Pace.GlideV, ringFace, t => new Mods { Cheer = Ramp(.3, .5, t), Pump = .4 * Math.Max(0, Math.Sin(t * 2.1)), NoStick = cup && t > .35, Kneel = cup ? .8 * Bell(2.6, 6.4, t) : 0 });
            mobEnd = Math.Max(mobEnd, arrive + 3);
        }
        int k = 0;
        foreach (var s in onIceW)
        {
            var tr = Add(s); var spot = Ring(k++); double t0 = .15 + HashOf(s.Id) * .35;
            double t1 = Go(tr, t0, spot, Pace.Rush, Head(cW.X - spot.X, cW.Z - spot.Z), CheerMods(t0));
            mobEnd = Math.Max(mobEnd, t1 + 2.2);
        }
        for (int i = 0; i < benchW.Count; i++)
        {
            var s = benchW[i]; var tr = Add(s); var spot = Ring(k++); double t0 = .35 + i * .11 + HashOf(s.Id, 1) * .25;
            var seat = new P2(s.X, s.Z);
            // most of them hop the boards; the goalie and every fourth man walk through the gate
            bool viaGate = s.Goalie || i % 4 == 3 || (!(seat.Z > 0) && Math.Abs(seat.X - Gate(W).X) < 1.2);
            double t1;
            if (viaGate && seat.Z < 0)
            {
                var p = GateIn(W, seat, spot);
                t1 = t0 + .25 + p.Len / (Pace.Rush * .7);
                tr.Segs.Add(new Seg { T0 = t0 + .25, T1 = t1, P = p, Glide = false, Step = "auto", Face = Head(cW.X - spot.X, cW.Z - spot.Z), Mods = CheerMods(t0) });
            }
            else
            {
                var h = HopIn(seat, spot); double hop1 = t0 + .25 + .95;
                double tt0 = t0;
                tr.Segs.Add(new Seg { T0 = t0 + .25, T1 = hop1, P = h.Hop, Glide = false, Step = "hop", Mods = t => new Mods { Cheer = .2 * Ramp(tt0, .3, t), NoStick = cup } });
                t1 = hop1 + GlideTime(h.Skate.Len, Pace.Rush);
                tr.Segs.Add(new Seg { T0 = hop1, T1 = t1, P = h.Skate, Glide = true, Face = Head(cW.X - spot.X, cW.Z - spot.Z), Mods = CheerMods(hop1) });
            }
            mobEnd = Math.Max(mobEnd, t1 + 1.6);
        }
        mobEnd = Clamp(mobEnd, 6, cup ? 10.5 : 9);

        // ---- the losers: a stop, heads down, to their goalie, then off (or to the handshake line) ----
        var lSkaters = lList.Where(s => s != gL).ToList();
        P2 LRing(int i) { double a = OutFace(L) + Lerp(-1.3, 1.3, (i % 5) / 4.0), r = 1.7 + Math.Floor(i / 5.0) * .9; return new P2(cL.X + Math.Cos(a) * r, Clamp(cL.Z - Math.Sin(a) * r, -HW + 1, HW - 1)); }
        Mods Sad(double t) => new() { Slump = Ramp(0, .8, t), Cheer = 0 };
        if (gL != null)
        {
            var g = Add(gL);
            Stay(g, 0, 1, OutFace(L), Sad);
            // he sinks to his knees in the crease for a moment (on the ice after the Cup is lost)
            Stay(g, 1, cup ? 5.5 : 3.2, OutFace(L), t => new Mods { Slump = 1, Kneel = (cup ? .95 : .55) * Bell(1, cup ? 5.5 : 3.2, t) });
        }
        int li = 0;
        foreach (var s in lSkaters.Where(x => x.OnIce))
        {
            var tr = Add(s);
            // the glide out of the play to a stop, then over to the goalie for a tap on the pads
            double t0 = .1; var here = Tail(tr).At; double h = tr.StartHeading;
            var slide = new P2(Clamp(here.X + Math.Cos(h) * 2.2, -HL + 2, HL - 2), Clamp(here.Z - Math.Sin(h) * 2.2, -HW + 1.2, HW - 1.2));
            double t1 = Go(tr, t0, slide, Pace.Slow, null, Sad);
            // (the Cup lost: some of them down on one knee where they stopped)
            bool knee = cup && li % 2 == 0;
            Stay(tr, t1, t1 + (knee ? 3.4 : .6), null, t => new Mods { Slump = 1, Kneel = knee ? Bell(t1, t1 + 3.4, t) * .95 : 0 });
            Go(tr, t1 + (knee ? 3.4 : .6), LRing(li++), Pace.GlideV * .75, null, t => new Mods { Slump = 1, Pump = .25 * Bell(0, 1, (t % 3) / 3) });
        }
        // the bench: they stay seated, heads down (they come out later for the handshakes / leave down the tunnel)
        foreach (var s in lSkaters.Where(x => !x.OnIce)) { var tr = Add(s); tr.StartMods = _ => new Mods { Slump = 1, Sit = true }; }

        // ---- the handshake line (a series / the Cup) ----
        Line? line = null; double shakeEnd = mobEnd;
        if (series)
        {
            double gap = 1.0, v = Pace.LineV;
            double gather = mobEnd + 4.6;
            // the winners' file at +z facing −x, the losers' at −z facing +x (right hand to right hand); goalies first
            string[] Order(int side) => TeamOf(side).Where(s => s.Goalie).Concat(TeamOf(side).Where(s => !s.Goalie).OrderByDescending(s => s.Captain ? 1 : 0)).Select(s => s.Id).ToArray();
            var files = new[] { Order(0), Order(1) };
            double ZOf(int side) => side == W ? .5 : -.5;
            var x0 = new double[2];
            for (int side = 0; side < 2; side++) x0[side] = side == W ? 2 : -2;
            double DirOf(int side) => side == W ? -1 : 1;
            int nMax = files[W].Length + files[L].Length;
            double dur = (4 + (nMax - 2) * gap) / (2 * v) + 1.2;
            var fileSegs = new List<(Track Tr, P2 Slot, int Side, double Face)>();
            for (int side = 0; side < 2; side++)
            {
                for (int k2 = 0; k2 < files[side].Length; k2++)
                {
                    string id = files[side][k2];
                    var s = skaters.First(q => q.Id == id); var tr = tracks.TryGetValue(id, out var have) ? have : Add(s);
                    var slot = new P2(x0[side] - DirOf(side) * k2 * gap, ZOf(side));
                    double face = DirOf(side) > 0 ? 0 : Math.PI;
                    Func<double, Mods> mods = side == W ? _ => new Mods { Cheer = .15, NoStick = cup } : _ => new Mods { Slump = .55 };
                    var from = Tail(tr);
                    double start = Math.Max(mobEnd + (side == W ? 0 : .3) + k2 * .04, from.End);
                    if (!s.OnIce && side == L && tr.Segs.Count == 0)
                    {
                        // off the bench, through the gate
                        var p = GateIn(L, tr.Start, slot);
                        double t1 = mobEnd - 1.5 + p.Len / (Pace.GlideV * .75);
                        tr.Segs.Add(new Seg { T0 = mobEnd - 1.5, T1 = t1, P = p, Glide = false, Step = "auto", Face = face, Mods = mods });
                        gather = Math.Max(gather, t1 + .2);
                    }
                    else gather = Math.Max(gather, Go(tr, start, slot, Pace.GlideV, face, mods) + .2);
                    fileSegs.Add((tr, slot, side, face));
                }
            }
            // (nobody is late: the line waits till the last man is in it)
            gather = Math.Min(gather, mobEnd + 9);
            line = new Line { T0 = gather, T1 = gather + dur, V = v, Gap = gap, Files = files, Z = new[] { ZOf(0), ZOf(1) }, X0 = x0 };
            // the files themselves (the hands in Poses): one segment each that runs the length of the line
            foreach (var (tr, slot, side, face) in fileSegs)
            {
                var end = new P2(slot.X + DirOf(side) * v * dur, slot.Z);
                tr.Segs.Add(new Seg { T0 = gather, T1 = gather + dur, P = MakePath(new[] { slot, end }), Glide = false, Face = face, Mods = side == W ? _ => new Mods { Cheer = 0, NoStick = cup } : _ => new Mods { Slump = .4 } });
            }
            shakeEnd = gather + dur + .4;
        }

        // ---- the losers leave ----
        double lGone = 0;
        {
            double t0 = series ? shakeEnd : mobEnd - 2.6;
            for (int i = 0; i < lList.Count; i++)
            {
                var s = lList[i]; var tr = tracks.TryGetValue(s.Id, out var have) ? have : Add(s);
                double start = Math.Max(t0 + i * .35, Tail(tr).End);
                if (!series && !s.OnIce)
                {
                    // from the bench straight down the tunnel (the gap in the back wall)
                    double gx = MatchIntro.TunnelGapX(L);
                    var p = MakePath(new[] { tr.Start, new P2(tr.Start.X, -(HW + .72)), new P2(gx, -(HW + .72)), new P2(gx, -(HW + 2.2)), new P2(gx, MatchIntro.TunnelZ) });
                    tr.Segs.Add(new Seg { T0 = start, T1 = start + .6 + p.Len / Pace.Walk, P = p, Glide = false, Step = "auto", Hide = true, Mods = _ => new Mods { Slump = 1 } });
                }
                else lGone = Math.Max(lGone, Leave(tr, L, start, series ? Pace.GlideV * .8 : Pace.Slow, _ => new Mods { Slump = .9 }));
            }
        }

        // ---- the salute (every win), the star, off the ice ----
        var T = new Times { Mob = mobEnd, Shake = series ? mobEnd : double.NaN };
        var holders = new List<Holder>();
        var shots = new List<Shot>(); var chapters = new List<Chapter>();
        var winners = wList.OrderByDescending(s => s.Goalie ? 1 : 0).ThenByDescending(s => s.Rating).ToList();
        string? star = spec.Star != null && wList.Any(s => s.Id == spec.Star) ? spec.Star : null;
        Skater? capt = null, next = null;
        if (!cup)
        {
            double t0 = shakeEnd + (series ? .3 : 0);
            double sp = 1.2;
            // a line across centre ice facing the main stands, goalies in the middle
            var mid = winners.OrderByDescending(s => s.Goalie ? 1 : 0).ToList();
            var slots = new Dictionary<string, P2>();
            for (int i = 0; i < mid.Count; i++) { double o = i == 0 ? 0 : (i % 2 != 0 ? 1 : -1) * Math.Ceiling(i / 2.0); slots[mid[i].Id] = new P2(o * sp, 1.6); }
            double ready = t0 + 2;
            foreach (var s in winners) { var tr = tracks.TryGetValue(s.Id, out var have) ? have : Add(s); ready = Math.Max(ready, Go(tr, Math.Max(t0 + HashOf(s.Id, 2) * .5, Tail(tr).End), slots[s.Id], Pace.GlideV, ToCam, _ => new Mods { Cheer = .25, NoStick = false })); }
            double salute = ready + .2;
            foreach (var s in winners)
            {
                var tr = tracks[s.Id];
                Stay(tr, salute, salute + 3.6, ToCam, t => new Mods { Cheer = Ramp(salute, .5, t) * (1 - Ramp(salute + 3, .5, t)), Pump = .3 * Bell(salute + .4, salute + 3.4, t) });
            }
            T.Salute = salute;
            double exitT = salute + 3.8;
            if (star != null)
            {
                var tr = tracks[star]; var bs = slots[star];
                double st = salute + 3.8;
                // out of the line a few strides, a stop, the stick raised to all four sides of the arena
                double t1 = Go(tr, st, new P2(bs.X * .3, 5.4), Pace.GlideV * .8, ToCam, _ => new Mods { Cheer = .2 });
                Stay(tr, t1, t1 + 3.2, ToCam, t => new Mods { Cheer = Ramp(t1, .4, t), Pump = .5 * Math.Max(0, Math.Sin((t - t1) * 3)) });
                T.Star = st; exitT = t1 + 3.4;
                Go(tr, exitT, bs, Pace.GlideV * .8, ToCam);
                exitT += 1.2;
            }
            T.Exit = exitT;
            // off in a file through the gate (the ones nearest it first)
            double gx = Gate(W).X;
            var byGate = winners.OrderBy(s => Math.Abs(slots[s.Id].X - gx)).ToList();
            double gone = exitT;
            for (int i = 0; i < byGate.Count; i++) { var tr = tracks[byGate[i].Id]; gone = Math.Max(gone, Leave(tr, W, Math.Max(exitT + i * .32, Tail(tr).End), Pace.GlideV, _ => new Mods { Cheer = 0 })); }
            T.Length = Math.Max(Math.Min(gone, exitT + 6.5), Math.Min(lGone, exitT + 9));
            shots.Add(new Shot { T0 = 0, T1 = 3.4, Kind = "mob" }); shots.Add(new Shot { T0 = 3.4, T1 = 6, Kind = "loser", Id = gL?.Id }); shots.Add(new Shot { T0 = 6, T1 = series ? T.Shake : salute - 1.2, Kind = "mob" });
            if (series) shots.Add(new Shot { T0 = T.Shake, T1 = shakeEnd, Kind = "handshake" });
            shots.Add(new Shot { T0 = shots[^1].T1, T1 = star != null ? T.Star : exitT, Kind = "salute" });
            if (star != null) shots.Add(new Shot { T0 = T.Star, T1 = exitT, Kind = "star", Id = star });
            shots.Add(new Shot { T0 = exitT, T1 = T.Length + 1, Kind = "exit" });
        }
        else
        {
            // ---- the Cup: the carpet and the table, the lift, the lap, the photo ----
            double setup = shakeEnd + .2;
            T.Setup = setup;
            // the champions gather in an arc on the far side of the table, facing it (and the cameras)
            capt = winners.FirstOrDefault(s => s.Captain && !s.Goalie) ?? winners.Where(s => !s.Goalie).OrderByDescending(s => s.Rating).FirstOrDefault() ?? winners[0];
            var cp = capt;
            var arc = winners.Where(s => s != cp).ToList();
            P2 ArcSpot(int i, int n) { int row = i < 12 ? 0 : 1, m = row != 0 ? n - 12 : Math.Min(12, n), j = row != 0 ? i - 12 : i; double a = Lerp(-1.05, 1.05, m > 1 ? (double)j / (m - 1) : .5); double r = 4.4 + row * 1.25; return new P2(CupTable.X + Math.Sin(a) * r * 1.35, CupTable.Z - Math.Cos(a) * r); }
            double gathered = setup + 3;
            for (int i = 0; i < arc.Count; i++) { var s = arc[i]; var tr = tracks.TryGetValue(s.Id, out var have) ? have : Add(s); gathered = Math.Max(gathered, Go(tr, Math.Max(setup + i * .08, Tail(tr).End), ArcSpot(i, arc.Count), Pace.GlideV, ToCam, _ => new Mods { Cheer = .2, NoStick = true })); }
            var ctr = tracks.TryGetValue(capt.Id, out var ch) ? ch : Add(capt);
            var standBy = new P2(CupTable.X, CupTable.Z - 2.6);
            gathered = Math.Max(gathered, Go(ctr, Math.Max(setup, Tail(ctr).End), standBy, Pace.GlideV * .8, ToCam, _ => new Mods { Cheer = .2, NoStick = true }));
            double lift = Math.Max(gathered + .8, setup + 7.5);
            T.Lift = lift;
            // the captain to the table, the Cup up to the chest, then high over his head
            var atTable = new P2(CupTable.X, CupTable.Z - .75);
            double pick = Go(ctr, lift - 1.6, atTable, 2.4, ToCam, _ => new Mods { NoStick = true });
            double up = pick + .3;
            holders.Add(new Holder { Id = capt.Id, T0 = up, T1 = double.NaN });
            Stay(ctr, pick, up + 4.4, ToCam, t => new Mods { NoStick = true, Trophy = t < up ? 0 : Lerp(.5, 1, Ramp(up + .6, .7, t)) - .08 * Math.Max(0, Math.Sin((t - up) * 4.2)) * Ramp(up + 1.4, .3, t) });
            // the team: arms up the moment it goes up
            foreach (var s in arc) { var tr = tracks[s.Id]; string sid = s.Id; Stay(tr, lift - .5, up + 4.4, ToCam, t => new Mods { NoStick = true, Cheer = Ramp(up + .3, .35, t), Pump = .5 * Math.Max(0, Math.Sin((t - up) * 3 + HashOf(sid) * 6)) * Ramp(up + .4, .3, t) }); }
            // the lap of honour: round the rink with it over his head (the team waits at the table)
            double lapStart = up + 4.4;
            T.Lap = lapStart;
            double ex = 13, ez = 7.6; var lapPts = new List<P2> { atTable };
            double a0 = Math.Atan2(atTable.Z / ez, atTable.X / ex);
            for (int i = 1; i <= 72; i++) { double a = a0 - (i / 72.0) * Math.PI * 2; lapPts.Add(new P2(Math.Cos(a) * ex, Math.Sin(a) * ez)); }
            lapPts.Add(new P2(CupTable.X + 1.2, CupTable.Z - 1.4));
            var lapPath = MakePath(lapPts);
            double lapEnd = lapStart + GlideTime(lapPath.Len, Pace.Lap);
            Mods Holding(double t) => new() { NoStick = true, Trophy = .9 + .1 * Math.Sin(t * 2.4) };
            ctr.Segs.Add(new Seg { T0 = lapStart, T1 = lapEnd, P = lapPath, Glide = true, Face = Math.PI, Mods = Holding });
            // the hand-off: to the goalie (or the best man) — a short skate in front of the team, then the photo
            next = winners.FirstOrDefault(s => s.Goalie && s.OnIce) ?? arc.OrderByDescending(s => s.Rating).FirstOrDefault();
            holders[0].T1 = lapEnd + .5;
            double handEnd = lapEnd + .5;
            if (next != null && next != capt)
            {
                var ntr = tracks[next.Id]; var meet = new P2(CupTable.X + 1.9, CupTable.Z - 1.5);
                Go(ntr, lapEnd - 1.6, meet, 2.6, 0, _ => new Mods { NoStick = true, Cheer = .4 });
                double h0 = lapEnd + .5; var run = new List<P2> { meet };
                for (int i = 1; i <= 30; i++) { double a = (i / 30.0) * Math.PI; run.Add(new P2(meet.X + Math.Sin(a) * 7.5, meet.Z + 2.2 + (1 - Math.Cos(a)) * -1.6 - 2.2 + Math.Sin(a) * 3.2)); }
                var p = MakePath(run); double h1 = h0 + .4 + GlideTime(p.Len, Pace.Lap * .75);
                Stay(ntr, h0, h0 + .4, 0, _ => new Mods { NoStick = true, Trophy = .5 });
                ntr.Segs.Add(new Seg { T0 = h0 + .4, T1 = h1, P = p, Glide = true, Face = ToCam, Mods = Holding });
                holders.Add(new Holder { Id = next.Id, T0 = h0, T1 = h1 + .4 });
                Stay(ctr, lapEnd, h1, ToCam, _ => new Mods { NoStick = true, Cheer = .9, Pump = .5 });
                handEnd = h1 + .4;
            }
            // the photo: two rows round the Cup at centre ice, the front one on a knee, the captain in the middle holding it
            double photo = handEnd + .4;
            T.Photo = photo;
            var all = new List<Skater> { capt }; all.AddRange(winners.Where(s => s != cp));
            int front = Math.Min(11, (int)Math.Ceiling(all.Count / 2.0));
            // the captain takes it back for the photo
            holders.Add(new Holder { Id = capt.Id, T0 = handEnd, T1 = double.PositiveInfinity });
            double posed = photo + 2;
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i]; var tr = tracks.TryGetValue(s.Id, out var have) ? have : Add(s);
                int row = i < front ? 0 : 1, j = row != 0 ? i - front : i, n = row != 0 ? all.Count - front : front;
                double o = j == 0 ? 0 : (j % 2 != 0 ? 1 : -1) * Math.Ceiling(j / 2.0);
                var spot = new P2(o * (row != 0 ? .78 : .86) + (row != 0 ? (n % 2 != 0 ? 0 : .39) : 0), row != 0 ? .4 : 1.55);
                bool isCapt = s == cp;
                posed = Math.Max(posed, Go(tr, Math.Max(photo + j * .05, Tail(tr).End), spot, Pace.GlideV * .7, ToCam, _ => isCapt ? new Mods { NoStick = true, Trophy = .5 } : new Mods { NoStick = true, Cheer = .1 }));
            }
            double snap = posed + .3;
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i]; var tr = tracks[s.Id];
                double kneel = i < front ? 1 : 0; bool isCapt = s == cp; int ii = i;
                Stay(tr, snap - .6, snap + 5.4, ToCam, t => new Mods { NoStick = true, Kneel = kneel * Ramp(snap - .6, .5, t), Trophy = isCapt ? .5 : 0, Cheer = ii >= front ? .6 * Ramp(snap + 2.2, .4, t) : 0, Pump = ii < front && !isCapt ? .4 * Bell(snap + 2.2, snap + 5.2, t) : 0 });
            }
            T.Length = snap + 5.6;
            shots.Add(new Shot { T0 = 0, T1 = 3.6, Kind = "mob" }); shots.Add(new Shot { T0 = 3.6, T1 = 6.4, Kind = "loser", Id = gL?.Id }); shots.Add(new Shot { T0 = 6.4, T1 = mobEnd, Kind = "mob" });
            if (line != null) shots.Add(new Shot { T0 = mobEnd, T1 = shakeEnd, Kind = "handshake" });
            shots.Add(new Shot { T0 = setup, T1 = lift - 1.8, Kind = "setup" }); shots.Add(new Shot { T0 = lift - 1.8, T1 = lapStart, Kind = "lift", Id = capt.Id }); shots.Add(new Shot { T0 = lapStart, T1 = handEnd, Kind = "lap", Id = capt.Id });
            if (next != null && next != capt) { shots[^1].T1 = lapEnd + .5; shots.Add(new Shot { T0 = lapEnd + .5, T1 = handEnd, Kind = "lap", Id = next.Id }); }
            shots.Add(new Shot { T0 = handEnd, T1 = T.Length + 1, Kind = "photo" });
        }

        // ---- the captions ----
        string how = spec.End == "ot" ? " в овертайме" : spec.End == "so" ? " по буллитам" : "";
        string sc = $"{spec.Score[0]}:{spec.Score[1]}";
        if (cup) chapters.Add(new Chapter(0, "Чемпион!", Sub: (spec.Cup ?? "Кубок") + (spec.Season != null ? " · " + spec.Season : "") + " · " + sc + how));
        else if (series) chapters.Add(new Chapter(0, "Серия выиграна", Sub: (spec.Series != null ? $"{spec.Series.Max()}–{spec.Series.Min()} в серии · " : "") + sc + how));
        else chapters.Add(new Chapter(0, "Финальная сирена", Sub: "Победа · " + sc + how));
        if (series) chapters.Add(new Chapter(T.Shake, "Рукопожатия"));
        if (!cup)
        {
            chapters.Add(new Chapter(T.Salute - 1.2, "Салют болельщикам"));
            if (star != null) chapters.Add(new Chapter(T.Star, "Звезда матча", star));
            chapters.Add(new Chapter(T.Exit, "Уход с площадки"));
        }
        else
        {
            string? cId = holders.Count > 0 ? holders[0].Id : null; string? nId = holders.Count > 1 && holders[1].Id != cId ? holders[1].Id : null;
            chapters.Add(new Chapter(T.Setup, "Вручение: " + (spec.Cup ?? "Кубок")));
            chapters.Add(new Chapter(T.Lift - .2, "Капитан поднимает Кубок", cId));
            chapters.Add(new Chapter(T.Lap, "Круг почёта", cId));
            if (nId != null) chapters.Add(new Chapter(holders[1].T0, "Кубок переходит из рук в руки", nId));
            chapters.Add(new Chapter(T.Photo, "Фото чемпионов", Sub: spec.Season));
        }
        chapters = chapters.OrderBy(c => c.T0).ToList();
        var throws = cup ? wList.Where(s => s.OnIce || s.Goalie).Select(s => new Throw(s.Id, .25 + HashOf(s.Id, 3) * .5, HashOf(s.Id, 4))).ToList() : new List<Throw>();
        return new Plan { Spec = spec, Skaters = skaters, Tracks = tracks, Nets = nets, T = T, Shots = shots, Chapters = chapters, Holders = holders, Line = line, Throws = throws };
    }

    /// <summary>Where everybody is and what he does `t` seconds after the siren.</summary>
    internal static Dictionary<string, Pose> Poses(Plan plan, double t)
    {
        var o = new Dictionary<string, Pose>();
        foreach (var (id, tr) in plan.Tracks) o[id] = PoseOf(tr, t);
        // the handshake line: a hand out to every man of the other file passing him
        var L = plan.Line;
        if (L != null && t > L.T0 - .2 && t < L.T1 + .2)
        {
            var xs = new[] { new List<(string Id, double X)>(), new List<(string Id, double X)>() };
            for (int side = 0; side < 2; side++)
                foreach (var id in L.Files[side]) if (o.TryGetValue(id, out var p) && p.Visible && Math.Abs(p.Z - L.Z[side]) < .3) xs[side].Add((id, p.X));
            for (int side = 0; side < 2; side++)
                foreach (var me in xs[side])
                {
                    double s = 0;
                    foreach (var other in xs[1 - side]) s = Math.Max(s, 1 - Smooth(Math.Abs(other.X - me.X) / 1.1));
                    var p = o[me.Id]; p.Shake = Math.Max(p.Shake, s);
                }
        }
        return o;
    }

    private static Pose Base(double x, double z, double heading, Mods? m)
    {
        var p = new Pose { X = x, Z = z, Heading = heading };
        if (m != null)
        {
            if (m.Sit is bool s) p.Sit = s;
            if (m.Cheer is double c) p.Cheer = c; if (m.Pump is double pu) p.Pump = pu; if (m.Shake is double sh) p.Shake = sh;
            if (m.Kneel is double kn) p.Kneel = kn; if (m.Slump is double sl) p.Slump = sl; if (m.Trophy is double tr) p.Trophy = tr;
            if (m.NoStick is bool ns) p.NoStick = ns;
        }
        return p;
    }
    private static Pose PoseOf(Track tr, double t)
    {
        var segs = tr.Segs;
        if (segs.Count == 0 || t < segs[0].T0)
        {
            var p0 = Base(tr.Start.X, tr.Start.Z, tr.StartHeading, tr.StartMods?.Invoke(t));
            p0.Sit = tr.StartSit; p0.Y = 0;
            return p0;
        }
        int i = segs.Count - 1;
        while (i > 0 && segs[i].T0 > t) i--;
        var sg = segs[i];
        var m = sg.Mods?.Invoke(t);
        if (t >= sg.T1)
        {
            var q0 = Along(sg.P, sg.P.Len);
            double h0 = sg.Face ?? (sg.P.Len > .05 ? Head(q0.Dx, q0.Dz) : tr.StartHeading);
            var p1 = Base(q0.X, q0.Z, h0, m);
            if (sg.Hide) p1.Visible = false;
            p1.Y = FloorAt(q0.Z);
            p1.Walk = p1.Y > 0 ? 1 : 0;
            return p1;
        }
        double d = sg.T1 - sg.T0, u = d > 0 ? (t - sg.T0) / d : 1;
        double e = u, v = 1;
        if (sg.Glide) { var g = GlideE(u); e = g.E; v = g.V; }
        var q = Along(sg.P, e * sg.P.Len); double speed = sg.P.Len / Math.Max(1e-3, d) * v;
        double travel = sg.P.Len > .05 ? Head(q.Dx, q.Dz) : (sg.Face ?? tr.StartHeading);
        // turning to the facing over the last of the move (a skater stops side-on, then squares up)
        double h = sg.Face is double f && sg.P.Len > .05 ? AngLerp(travel, f, Smooth((u - .78) / .22)) : travel;
        var p = Base(q.X, q.Z, h, m);
        p.Speed = speed;
        if (sg.Step == "hop")
        {
            // up off the bench onto the boards (both skates swung over), down onto the ice
            p.Y = Math.Sin(Math.PI * Clamp(u * 1.08, 0, 1)) * .95 + FloorAt(q.Z) * (1 - u);
            p.Walk = .35 * (1 - u);
        }
        else
        {
            p.Y = FloorAt(q.Z);
            p.Walk = sg.Step == "auto" ? WalkAt(q.Z) : 0;
        }
        return p;
    }

    /// <summary>The Cup: in whose hands at `t`, else standing on the table (once the table is out).</summary>
    internal static Cup CupAt(Plan plan, double t)
    {
        if (plan.Spec.Kind != "cup") return new Cup(null, false, 0, 0);
        var h = plan.Holders.FirstOrDefault(x => t >= x.T0 && t < x.T1);
        var T = plan.T;
        double carpet = Smooth((t - T.Setup) / 2.6) * (1 - Smooth((t - T.Photo) / 1.2));
        double table = Smooth((t - T.Setup - 1.4) / .8) * (1 - Smooth((t - T.Photo) / .8));
        return new Cup(h?.Id, h == null && t > T.Setup + 1.6 && t < T.Photo, table, carpet);
    }

    /// <summary>The arena: the lights and lasers (level 0 normal … 1 dark show), a burst of fireworks, confetti falling (0…1), the camera flashes.</summary>
    internal static Show ShowAt(Plan plan, double t)
    {
        var T = plan.T; bool cup = plan.Spec.Kind == "cup";
        double siren = Math.Max(0, 1 - t / 2.2);
        if (!cup) return new Show(.25 * siren, siren * .8, 0, 1 + siren);
        double lift = double.IsNaN(T.Lift) ? 0 : Math.Max(0, 1 - Math.Abs(t - T.Lift - .4) / 1.4);
        double dim = Smooth((t - T.Setup) / 2) * (1 - Smooth((t - T.Photo - 2) / 3));
        return new Show(Math.Max(.35 * siren, .5 * dim), Math.Max(siren, lift), Math.Max(Smooth(t / .6) * (1 - Smooth((t - 9) / 3)), Smooth((t - T.Lift - .3) / .5)), 1 + 2 * Smooth((t - T.Photo - 1) / 1));
    }

    /// <summary>The officials: off through their door at the siren; for the Cup they come back to stand by the table.</summary>
    internal static List<Official> Officials(Plan plan, double t, IList<P2> from)
    {
        double dx = MatchIntro.OfficialsDoorX;
        var door = new P2(dx, HW - .6); var o = new P2(dx, MatchIntro.OfficialsZ);
        var T = plan.T; bool cup = plan.Spec.Kind == "cup";
        var list = new List<Official>();
        for (int i = 0; i < from.Count; i++)
        {
            var f = from[i];
            double t0 = .6 + i * .5;
            var p1 = Curve(f, null, door); double d1 = GlideTime(p1.Len, 4.2);
            var p2 = MakePath(new[] { door, new P2(door.X, HW + .4), o }); double d2 = p2.Len / Pace.Walk;
            if (cup && t > T.Setup)
            {
                // back out of the corridor to the table: wide of it on either side, level with the captain (out of the cameras' way)
                var spot = new P2(CupTable.X + (i % 2 != 0 ? 1 : -1) * (2.6 + (i >> 1) * 1.1), CupTable.Z - .9 - (i >> 1) * .4);
                var back = MakePath(new[] { o, new P2(door.X, HW + .4), door, spot }); double s0 = T.Setup + i * .4, dur = back.Len / 3;
                if (t > T.Photo) { list.Add(new Official(spot.X, spot.Z, ToBench, 0, false, 0)); continue; }
                double u = Clamp((t - s0) / dur, 0, 1); var q = Along(back, u * back.Len);
                list.Add(new Official(q.X, q.Z, u >= 1 ? ToBench : Head(q.Dx, q.Dz), u > 0 && u < 1 ? 3 : 0, t > s0, WalkAt(q.Z)));
                continue;
            }
            if (t < t0) { list.Add(new Official(f.X, f.Z, ToCam, 0, true, 0)); continue; }
            if (t < t0 + d1) { var g = GlideE((t - t0) / d1); var q = Along(p1, g.E * p1.Len); list.Add(new Official(q.X, q.Z, Head(q.Dx, q.Dz), p1.Len / d1 * g.V, true, 0)); continue; }
            double w = (t - t0 - d1) / d2;
            if (w >= 1) { list.Add(new Official(o.X, o.Z, ToCam, 0, false, 1)); continue; }
            var q2 = Along(p2, w * p2.Len);
            list.Add(new Official(q2.X, q2.Z, Head(q2.Dx, q2.Dz), Pace.Walk, true, WalkAt(q2.Z)));
        }
        return list;
    }

    /// <summary>The caption at `t`: the chapter, whose moment it is.</summary>
    internal static Chapter ChapterAt(Plan plan, double t)
    {
        var c = plan.Chapters[0];
        foreach (var x in plan.Chapters) if (x.T0 <= t) c = x;
        return c;
    }
    internal static Shot ShotAt(Plan plan, double t) => plan.Shots.FirstOrDefault(s => t >= s.T0 && t < s.T1) ?? plan.Shots[^1];

    private static Cam CamMix(Cam a, Cam b, double k)
    {
        double L(double x, double y) => x + (y - x) * k;
        return new Cam(new Vec(L(a.Pos.X, b.Pos.X), L(a.Pos.Y, b.Pos.Y), L(a.Pos.Z, b.Pos.Z)), new Vec(L(a.Look.X, b.Look.X), L(a.Look.Y, b.Look.Y), L(a.Look.Z, b.Look.Z)), L(a.Fov, b.Fov));
    }
    /// <summary>The middle of a group of visible skaters.</summary>
    private static P2? Centroid(Dictionary<string, Pose> poses, IEnumerable<string> ids)
    {
        double x = 0, z = 0; int n = 0;
        foreach (var id in ids) if (poses.TryGetValue(id, out var p) && p.Visible) { x += p.X; z += p.Z; n++; }
        return n != 0 ? new P2(x / n, z / n) : null;
    }

    /// <summary>The broadcast's camera for the scene: a cut per shot, eased over half a second between them.</summary>
    internal static Cam Camera(Plan plan, double t, Dictionary<string, Pose> poses)
    {
        Shot Find(double tt) => plan.Shots.FirstOrDefault(s => tt >= s.T0 && tt < s.T1) ?? plan.Shots[^1];
        var cur = plan.Shots.FirstOrDefault(s => t >= s.T0 && t < s.T1);
        if (cur != null && t - cur.T0 < .6 && cur.T0 > 0)
        {
            var prev = plan.Shots.FirstOrDefault(s => cur.T0 - .01 >= s.T0 && cur.T0 - .01 < s.T1);
            if (prev != null) return CamMix(ShotCam(plan, prev, t, poses), ShotCam(plan, cur, t, poses), Smooth((t - cur.T0) / .6));
        }
        return ShotCam(plan, Find(t), t, poses);
    }

    /// <summary>The winners start on their bench (a shootout: only the goalies were on the ice at the end).</summary>
    private static bool FromBench(Plan plan) => plan.Skaters.Count(s => s.Side == plan.Spec.Winner && !s.Goalie && s.OnIce) < 2;

    private static Cam ShotCam(Plan plan, Shot shot, double t, Dictionary<string, Pose> poses)
    {
        int W = plan.Spec.Winner; double sg = Sign(plan.Nets[W]); if (sg == 0) sg = 1;
        var winners = plan.Skaters.Where(s => s.Side == W).Select(s => s.Id).ToList();
        double u = (t - shot.T0) / Math.Max(.1, shot.T1 - shot.T0);
        Pose? who = shot.Id != null && poses.TryGetValue(shot.Id, out var wp) ? wp : null;
        switch (shot.Kind)
        {
            case "mob":
            {
                // on the pile at the crease (the bench pours over the boards toward it)
                var crease = new P2(plan.Nets[W] - sg * 1.7, 0); var cc = Centroid(poses, winners) ?? crease;
                // (after a shootout the pile is still on the bench: on them pouring over the boards and skating across)
                double far = FromBench(plan) ? Smooth(Clamp((Hypot(cc.X - crease.X, cc.Z - crease.Z) - 3) / 9, 0, 1)) : 0;
                double w = .25 + .6 * far; var c = new P2(Lerp(crease.X, cc.X, w), Lerp(crease.Z, cc.Z, w));
                // from the slot in front of the pile, a little to the cameras' side, easing in (further back while they cross)
                double d = Lerp(9.5, 7, Smooth(u)) + 3 * far;
                return new Cam(new Vec(Clamp(c.X - sg * d * .8, -27, 27), Lerp(4.2, 2.8, Smooth(u)), Clamp(c.Z + d * .6, -12, 13.5)), new Vec(c.X, 1, c.Z), 40);
            }
            case "loser":
            {
                var p = who != null ? new P2(who.X, who.Z) : new P2(plan.Nets[1 - W] * .9, 0);
                double s2 = Sign(plan.Nets[1 - W]); if (s2 == 0) s2 = 1;
                return new Cam(new Vec(Clamp(p.X - s2 * 4.2, -28, 28), 1.6, Clamp(p.Z + 2.2, -13, 13.5)), new Vec(p.X, .9, p.Z), 36);
            }
            case "handshake":
            {
                var L = plan.Line; var mid = new P2(0, 0);
                double drift = L != null ? Math.Sin((t - L.T0) * .12) * 2.5 : 0;
                // broadside from the cameras' side, on the middle of the line where the hands meet
                return new Cam(new Vec(mid.X + 2.5 + drift, 2.1, mid.Z + 7.2), new Vec(mid.X + drift * .3, 1.05, mid.Z), 46);
            }
            case "salute":
            {
                var c = Centroid(poses, winners) ?? new P2(0, 1.6);
                return new Cam(new Vec(c.X + Math.Sin(t * .15) * 3, 2.4, Math.Min(13.5, c.Z + 11.5)), new Vec(c.X, 1.1, c.Z), 44);
            }
            case "star":
            {
                var p = who != null ? new P2(who.X, who.Z) : new P2(0, 5);
                double a = -Math.PI / 2 + Math.Sin(t * .4) * .5;
                return new Cam(new Vec(p.X + Math.Cos(a) * 4.2, 1.8, Clamp(p.Z - Math.Sin(a) * 4.2, -13, 13.8)), new Vec(p.X, 1.25, p.Z), 34);
            }
            case "exit":
            {
                var g = Gate(W);
                return new Cam(new Vec(g.X + (g.X > 0 ? -5 : 5), 2.3, -HW + 6.8), new Vec(g.X, 1, -HW + .5), 42);
            }
            case "setup":
            {
                double k = Smooth(u);
                return new Cam(new Vec(Lerp(12, 4, k), Lerp(9, 4.5, k), Lerp(16, 12.5, k)), new Vec(CupTable.X, .6, CupTable.Z - 1.6), 42);
            }
            case "lift":
            {
                var p = who != null ? new P2(who.X, who.Z) : new P2(0, CupTable.Z - .8);
                double k = Smooth(u * 1.4);
                return new Cam(new Vec(p.X + Lerp(2.6, .8, k), Lerp(1.5, 1.8, k), Math.Min(13.8, p.Z + Lerp(9, 5.6, k))), new Vec(p.X, Lerp(1.3, 1.9, k), p.Z), Lerp(38, 34, k));
            }
            case "lap":
            {
                double px = who?.X ?? 0, pz = who?.Z ?? 0, ph = who?.Heading ?? 0;
                // from outside the lap (the team waits in the middle), a little ahead of him, looking back at him
                double hr = Hypot(px, pz); var r = hr > 1 ? new P2(px / hr, pz / hr) : new P2(0, 1);
                var fwd = new P2(Math.Cos(ph), -Math.Sin(ph));
                return new Cam(new Vec(Clamp(px + r.X * 4.2 + fwd.X * 3.6, -27, 27), 2.4, Clamp(pz + r.Z * 4.2 + fwd.Z * 3.6, -13, 13.6)), new Vec(px, 1.55, pz), 40);
            }
            default:
            {
                // the photo
                double k = Smooth(u * 2);
                return new Cam(new Vec(0, Lerp(2.6, 1.7, k), Lerp(13, 9.6, k)), new Vec(0, .95, 1), Lerp(44, 40, k));
            }
        }
    }

    /// <summary>A quick check of the plan's shape (the smokes): phases in order, everybody gone or posed at the end, no NaN.</summary>
    internal static string SelfTest()
    {
        var notes = new List<string>();
        foreach (var kind in new[] { "win", "series", "cup" })
        {
            var list = new List<Skater>();
            for (int side = 0; side < 2; side++)
            {
                double e = side == 0 ? -1 : 1;
                list.Add(new Skater($"g{side}", side, true, e * 26, 0, null, true, Starter: true, Rating: 80));
                for (int k = 0; k < 5; k++) list.Add(new Skater($"s{side}{k}", side, false, e * (k * 3 - 6), (k - 2) * 2.5, null, true, Captain: k == 1, Rating: 70 + k));
                for (int k = 0; k < 14; k++) { var seat = MatchIntro.BenchSeat(side, k); list.Add(new Skater($"r{side}{k}", side, false, seat.X, seat.Z, null, false, Rating: 60 + k)); }
                var b = MatchIntro.BenchSeat(side, 15); list.Add(new Skater($"b{side}", side, true, b.X, b.Z, null, false, Rating: 70));
            }
            var plan = PlanOutro(new Spec(0, kind, new[] { 3, 2 }, Star: "s01", Series: kind == "win" ? null : new[] { 4, 2 }, Cup: "Кубок", Season: "2026/27"), list, new[] { -RinkGeometry.Length / 2 + RinkGeometry.GoalLine, RinkGeometry.Length / 2 - RinkGeometry.GoalLine });
            var T = plan.T;
            if (!(T.Length > T.Mob) || !double.IsFinite(T.Length)) throw new Exception($"Outro {kind}: length {T.Length}");
            for (int i = 1; i < plan.Chapters.Count; i++) if (plan.Chapters[i].T0 < plan.Chapters[i - 1].T0) throw new Exception($"Outro {kind}: chapters out of order");
            var places = new List<P2> { new(0, 0), new(3, 2), new(-3, -2), new(5, 5) };
            for (double t = 0; t <= T.Length; t += .5)
            {
                var ps = Poses(plan, t); var c = Camera(plan, t, ps);
                if (!double.IsFinite(c.Pos.X + c.Pos.Y + c.Pos.Z + c.Look.X + c.Fov)) throw new Exception($"Outro {kind}: camera NaN at {t}");
                foreach (var (id, p) in ps) if (!double.IsFinite(p.X + p.Y + p.Z + p.Heading + p.Speed)) throw new Exception($"Outro {kind}: {id} NaN at {t}");
                Officials(plan, t, places); ShowAt(plan, t); CupAt(plan, t);
            }
            var end = Poses(plan, T.Length);
            int losersLeft = plan.Skaters.Count(s => s.Side == 1 && end[s.Id].Visible);
            if (kind != "cup" && losersLeft > 0) throw new Exception($"Outro {kind}: {losersLeft} losers still out at the end");
            if (kind == "cup" && CupAt(plan, T.Photo + 1).Holder == null) throw new Exception("Outro cup: nobody holds the Cup for the photo");
            notes.Add($"{kind} {T.Length:0.0} s");
        }
        return string.Join(", ", notes);
    }
}
