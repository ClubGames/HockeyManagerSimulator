using System;
using System.Collections.Generic;
using System.Linq;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// matchIntro.ts — the teams take the ice before the first period (3D), the way a hockey broadcast shows it:
/// the lights go down and the laser show starts; the four officials walk out of their corridor and skate to the red
/// line; the visitors walk out of the dressing-room tunnel behind their bench, through the bench and its door onto the
/// ice, the starting goalie first, and circle their half; their reserves peel off to the bench, the starting five, the
/// goalie and the captain line up on their blue line; then the home team the same way; the anthem; the goalies to their
/// nets and the officials to their zone; the captains' handshake; the close-ups with this season's numbers; the lights
/// come up and everybody skates to his place for the opening faceoff while the camera comes down over centre ice.
/// Pure (no Godot nodes), a line-by-line port: seconds of real time since the start, world metres (origin at centre ice,
/// x along the rink, z across it, the benches on −z, the cameras' side +z), headings atan2(−dz, dx).
/// </summary>
internal static class MatchIntro
{
    internal readonly record struct P2(double X, double Z);
    internal readonly record struct Seat(double X, double Y, double Z, double Heading);
    internal sealed record Skater(string Id, int Side, bool Goalie, bool Start, double X, double Z, Seat? Seat = null, bool Captain = false, double Rating = 0);
    internal readonly record struct Vault(double U, int Lead, double From, double To, double X, double Z);
    internal record struct Pose(double X, double Y, double Z, double Heading, double Speed, bool Visible, double Wave, bool Sit, double Shake,
        double Walk = 0, double Idle = 0, double Look = 0, double Tap = 0, double Still = 0, double Stop = 0, Vault? Vault = null);
    internal readonly record struct Shot(string Id, int Side, string Kind, double T0, double T1);
    internal sealed class PathL { internal P2[] Pts = Array.Empty<P2>(); internal double[] Cum = Array.Empty<double>(); internal double Len; }
    internal sealed class Team
    {
        internal int Side; internal int End; internal double Walk, Out, Peel, Arrive;
        internal List<Skater> Order = new(), Lined = new(); internal Skater? Captain, RealCaptain;
    }
    internal sealed class Route
    {
        internal double Walk; internal PathL Carousel = null!; internal double Out, Peel; internal PathL PeelPath = null!; internal double PeelDur;
        internal P2? Spot; internal Seat? Seat; internal Team Team = null!;
    }
    internal sealed class Times { internal double Officials, Away, Home, Lineup, Anthem, Posts, Hands, Present, Settle, Length; }
    internal sealed class Plan
    {
        internal List<Skater> Skaters = new(); internal Team[] Teams = new Team[2]; internal Times T = new();
        internal List<Shot> Shots = new(); internal Dictionary<string, Route> Route = new();
    }
    internal readonly record struct Cam(Vec Pos, Vec Look, double Fov);
    internal readonly record struct Vec(double X, double Y, double Z);

    private static readonly double HL = RinkGeometry.Length / 2, HW = RinkGeometry.Width / 2, BLUE = HL - RinkGeometry.BlueLine;

    /* ---------------- arenaBenches.ts / liveShow.ts ---------------- */
    internal static readonly double[] BenchX = { -6, 6 };
    internal const double BenchFloor = .05, BenchLength = 9; internal const int BenchSlots = 16;
    internal static double BenchSeatZ => -(HW + 1.35);
    /// <summary>The officials' door (arenaBenches.ts has it at 6.2 beside its boxes at ±2.6; this rink's penalty boxes run
    /// 3…6.5 m out from centre ice, so the door is just past the visitors' box).</summary>
    internal static double OfficialsDoorX { get; set; } = 7.3; // (the parity run sets the original's 6.2)
    /// <summary>The outer bench door a team comes out of the tunnel through.</summary>
    internal static P2 GateDoor(int side) => new(BenchX[side] + (BenchX[side] < 0 ? -1 : 1) * 3.7, -HW);
    internal static double TunnelZ => -(HW + 4.7);
    internal static double TunnelGapX(int side) => BenchX[side] - .25;
    internal static double OfficialsZ => HW + 4.7;
    internal static readonly double[] CoachDx = { -2.4, 1.2, 2.6 };
    internal static double CoachZ => -(HW + 2.15);
    internal static Seat BenchSeat(int side, int slot)
    {
        double span = BenchLength - .9; int i = ((slot % BenchSlots) + BenchSlots) % BenchSlots;
        return new Seat(BenchX[side] - span / 2 + span * (i + .5) / BenchSlots, BenchFloor, BenchSeatZ - .08, -Math.PI / 2);
    }
    internal const double FaceoffDescend = 3.2;
    internal static Cam FaceoffCamera(P2 dot, double k)
    {
        double u = Clamp(k, 0, 1), e = u * u * (3 - 2 * u);
        return new Cam(new Vec(dot.X, 17 + (12.5 - 17) * e, dot.Z + .05 + 2.1 * e), new Vec(dot.X, 0, dot.Z), 46 - 4 * e);
    }

    /* ---------------- constants ---------------- */
    internal static class Pace { internal const double Lap = 5.2, Gap = .5, PeelV = 4.6, Officials = 4.2, WalkV = 2.4, Coach = 1.35; }
    internal static class Times0 { internal const double Anthem = 8, Posts = 5.5, Settle = 5.4; }
    internal static readonly P2[] OfficialsZone = { new(-.65, HW - 1.0), new(.65, HW - 1.0), new(-2.15, HW - .85), new(2.15, HW - .85) };
    internal const double Stride = 5.2, WalkCycle = 1.3;
    internal static double WalkWeight(double z) => Clamp((Math.Abs(z) - (HW - .3)) / .5, 0, 1);
    private const double ShotLen = 3.2;
    internal static class Climb { internal const double VaultT = 1, WalkT = 1; }
    internal static class Handshake { internal const double Arrive = 5.5, ShakeT = 1.2, Cross = 1.4, Meet = 1, Back = 7, Length = 18.9; }

    internal static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
    internal static double Smooth(double v) { double t = Clamp(v, 0, 1); return t * t * (3 - 2 * t); }
    private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    private static double Dist(P2 a, P2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
    private static double Head(double dx, double dz) => Math.Atan2(-dz, dx);
    private static double AngDiff(double a, double b) { double d = b - a; while (d > Math.PI) d -= Math.PI * 2; while (d < -Math.PI) d += Math.PI * 2; return d; }
    private static double AngLerp(double a, double b, double u) => a + AngDiff(a, b) * u;

    internal static PathL MakePath(IList<P2> pts)
    {
        var cum = new double[pts.Count];
        for (int i = 1; i < pts.Count; i++) cum[i] = cum[i - 1] + Dist(pts[i - 1], pts[i]);
        return new PathL { Pts = pts.ToArray(), Cum = cum, Len = cum[^1] };
    }
    internal readonly record struct At(double X, double Z, double Dx, double Dz);
    internal static At Along(PathL p, double s)
    {
        var pts = p.Pts; var cum = p.Cum;
        if (s <= 0) return new At(pts[0].X, pts[0].Z, pts[1].X - pts[0].X, pts[1].Z - pts[0].Z);
        if (s >= p.Len) { var a0 = pts[^2]; var b0 = pts[^1]; return new At(b0.X, b0.Z, b0.X - a0.X, b0.Z - a0.Z); }
        int lo = 0, hi = cum.Length - 1;
        while (hi - lo > 1) { int m = (lo + hi) >> 1; if (cum[m] <= s) lo = m; else hi = m; }
        double d = cum[hi] - cum[lo]; double u = (s - cum[lo]) / (d == 0 ? 1 : d); var a = pts[lo]; var b = pts[hi];
        return new At(Lerp(a.X, b.X, u), Lerp(a.Z, b.Z, u), b.X - a.X, b.Z - a.Z);
    }

    private static Pose ClimbToSeat(string id, Seat seat, double t, double look)
    {
        double u = t / Climb.VaultT, bz = -HW;
        if (u < 1)
        {
            double off = Lerp(-.38, .48, Smooth((u - .1) / .75));
            return new Pose(seat.X, 0, bz - off, Math.PI / 2, 0, true, 0, false, 0, Vault: new Vault(u, HashOf(id) < .5 ? 1 : -1, 0, BenchFloor, seat.X, bz));
        }
        double w = (t - Climb.VaultT) / Climb.WalkT;
        if (w >= 1) return new Pose(seat.X, seat.Y, seat.Z, seat.Heading, 0, true, 0, true, 0, Look: look);
        double z0 = bz - .48, k = Smooth(w);
        return new Pose(seat.X, BenchFloor, Lerp(z0, seat.Z, k), AngLerp(Math.PI / 2, seat.Heading, Smooth((w - .35) / .6)), Math.Abs(seat.Z - z0) / Climb.WalkT * (1 - Math.Abs(2 * w - 1)), true, 0, false, 0, Walk: 1);
    }
    private static List<P2> Bezier(P2 a, P2 b, P2 c, P2 d, int n = 40)
    {
        var o = new List<P2>(n + 1);
        for (int i = 0; i <= n; i++)
        {
            double u = (double)i / n, v = 1 - u;
            o.Add(new P2(v * v * v * a.X + 3 * v * v * u * b.X + 3 * v * u * u * c.X + u * u * u * d.X, v * v * v * a.Z + 3 * v * v * u * b.Z + 3 * v * u * u * c.Z + u * u * u * d.Z));
        }
        return o;
    }

    internal static P2 GateOf(int side) => new(GateDoor(side).X, -HW + .6);
    internal static PathL TunnelWalk(int side)
    {
        double gx = TunnelGapX(side); var door = GateDoor(side);
        return MakePath(new[] { new P2(gx, TunnelZ), new P2(gx, -(HW + 2.2)), new P2(gx, -(HW + .72)), new P2(door.X, -(HW + .72)), new P2(door.X, -HW + .6) });
    }
    internal static double WalkHop(double z) => z < -HW - .05 ? BenchFloor : 0;
    internal static int HomeEnd(List<Skater> skaters, int side)
    {
        var own = skaters.Where(s => s.Side == side && s.Start).ToList();
        var list = own.Count > 0 ? own : skaters.Where(s => s.Side == side).ToList();
        double mx = list.Sum(s => s.X) / Math.Max(1, list.Count);
        return mx >= 0 ? 1 : -1;
    }
    internal static List<Skater> Lineup(List<Skater> skaters, int side)
    {
        var own = skaters.Where(s => s.Side == side).ToList();
        return own.Where(s => s.Goalie && s.Start).Concat(own.Where(s => !s.Goalie)).Concat(own.Where(s => s.Goalie && !s.Start)).ToList();
    }
    private static P2 DoorOf(Seat s) => new(s.X, Math.Sign(s.Z == 0 ? -1 : s.Z) * (HW - .45));

    private static PathL Carousel(int side, int end, int lane)
    {
        var g = GateOf(side); double cx = end * 14.6, R = 7.6 + lane * .9;
        double a0 = Math.Atan2(g.Z - 0, g.X - cx); int dir = -end;
        var entry = new P2(cx + Math.Cos(a0) * R, Math.Sin(a0) * R);
        var tangent = new P2(-Math.Sin(a0) * dir, Math.Cos(a0) * dir);
        var pts = Bezier(g, new P2(g.X, g.Z + 3.2), new P2(entry.X - tangent.X * 3, entry.Z - tangent.Z * 3), entry, 16);
        const int steps = 64, laps = 5;
        for (int i = 1; i <= steps * laps; i++) { double a = a0 + dir * (double)i / steps * Math.PI * 2; pts.Add(new P2(cx + Math.Cos(a) * R, Math.Sin(a) * R)); }
        return MakePath(pts);
    }

    /// <summary>Lays the whole entrance out (once, when it starts).</summary>
    internal static Plan PlanIntro(List<Skater> skaters)
    {
        var plan = new Plan { Skaters = skaters }; var route = plan.Route;
        const double officials = 1.6, away = 7;
        double WalkDur(int side) => TunnelWalk(side).Len / Pace.WalkV;
        Team Mk(int side, double walk)
        {
            var order = Lineup(skaters, side); int end = HomeEnd(skaters, side);
            var realCaptain = order.FirstOrDefault(s => s.Captain && !s.Goalie);
            var captain = realCaptain ?? order.Where(s => s.Start && !s.Goalie).OrderByDescending(s => s.Rating).FirstOrDefault();
            var lined = order.Where(s => s.Start || s == captain).ToList();
            double o = walk + WalkDur(side), last = o + Math.Max(0, order.Count - 1) * Pace.Gap, peel = last + 4.5;
            return new Team { Side = side, End = end, Walk = walk, Out = o, Peel = peel, Arrive = peel, Order = order, Lined = lined, Captain = captain, RealCaptain = realCaptain };
        }
        var A = Mk(1, away);
        var H = Mk(0, A.Peel + 1.2 - WalkDur(0));
        foreach (var team in new[] { A, H })
        {
            var spots = new Dictionary<string, P2>(); int m = team.Lined.Count;
            double PeelAt(int k) => team.Peel + k * .14;
            for (int i = 0; i < team.Order.Count; i++)
            {
                var s = team.Order[i]; var c = Carousel(team.Side, team.End, i % 3 == 2 ? 1 : 0);
                route[s.Id] = new Route { Walk = team.Walk + i * Pace.Gap, Carousel = c, Out = team.Out + i * Pace.Gap, Peel = PeelAt(i), PeelPath = c, PeelDur = 0, Spot = null, Seat = s.Seat, Team = team };
            }
            var byZ = team.Lined.OrderBy(p => LapAt(route[p.Id], route[p.Id].Peel).Z).ToList();
            for (int k = 0; k < byZ.Count; k++) spots[byZ[k].Id] = new P2(team.End * (BLUE + .9), (k - (m - 1) / 2.0) * 1.75);
            foreach (var s in team.Order)
            {
                var r = route[s.Id]; var q = LapAt(r, r.Peel); double dl = Math.Sqrt(q.Dx * q.Dx + q.Dz * q.Dz); if (dl == 0) dl = 1; double tx = q.Dx / dl, tz = q.Dz / dl;
                P2? spot = spots.TryGetValue(s.Id, out var sp) ? sp : null; List<P2> pts;
                var qp = new P2(q.X, q.Z);
                if (spot is P2 spv) pts = Bezier(qp, new P2(q.X + tx * 4, q.Z + tz * 4), new P2(spv.X + team.End * 3.5, spv.Z), spv);
                else
                {
                    var target = r.Seat is Seat st ? DoorOf(st) : GateOf(team.Side);
                    pts = Bezier(qp, new P2(q.X + tx * 4, q.Z + tz * 4), new P2(target.X, target.Z + 3), target);
                }
                r.PeelPath = MakePath(pts); r.Spot = spot;
                r.PeelDur = r.PeelPath.Len / Pace.PeelV * 1.5;
                team.Arrive = Math.Max(team.Arrive, r.Peel + r.PeelDur + (spot != null ? .6 : r.Seat != null ? Climb.VaultT + Climb.WalkT : 0));
            }
        }
        double lineupT = H.Peel, anthem = H.Arrive + .6, posts = anthem + Times0.Anthem, hands = posts + Times0.Posts;
        double present = hands + (A.Captain != null && H.Captain != null ? Handshake.Length : .4);
        double t = present;
        foreach (var team in new[] { A, H })
        {
            var g = team.Lined.FirstOrDefault(s => s.Goalie && s.Start);
            var leader = team.Lined.Where(s => !s.Goalie && s != team.RealCaptain).OrderByDescending(s => s.Rating).FirstOrDefault();
            foreach (var (s, kind) in new[] { (g, "goalie"), (team.RealCaptain, "captain"), (leader, "leader") })
                if (s != null) { plan.Shots.Add(new Shot(s.Id, team.Side, kind, t, t + ShotLen)); t += ShotLen; }
        }
        double settle = t + .3;
        plan.Teams = new[] { H, A };
        plan.T = new Times { Officials = officials, Away = away, Home = H.Out, Lineup = lineupT, Anthem = anthem, Posts = posts, Hands = hands, Present = present, Settle = settle, Length = settle + Times0.Settle };
        return plan;
    }

    private static At LapAt(Route r, double t)
    {
        double u = t - r.Out;
        double s = u < .8 ? Pace.Lap * u * u / 1.6 : Pace.Lap * (u - .4);
        return Along(r.Carousel, s);
    }

    internal readonly record struct Key(double T, double X, double Z, double? Face = null, bool Brisk = false);
    private const double BA = .3, BB = .13, BAREA = 1 - (BA + BB) / 2;
    private static (double S, double V) BriskAt(double u)
    {
        double s = u < BA ? u * u / (2 * BA) : u < 1 - BB ? BA / 2 + (u - BA) : BA / 2 + (1 - BA - BB) + (BB * BB - (1 - u) * (1 - u)) / (2 * BB);
        double v = u < BA ? u / BA : u < 1 - BB ? 1 : (1 - u) / BB;
        return (s / BAREA, v / BAREA);
    }
    internal readonly record struct Keyed(double X, double Z, double? Heading, double Speed, double Stop);
    internal static Keyed KeyedAt(IList<Key> keys, double t)
    {
        if (t <= keys[0].T) return new Keyed(keys[0].X, keys[0].Z, keys[0].Face, 0, 0);
        for (int i = 1; i < keys.Count; i++)
        {
            var a = keys[i - 1]; var b = keys[i];
            if (t > b.T) continue;
            double d = b.T - a.T, u = d > 0 ? (t - a.T) / d : 1;
            double len = Dist(new P2(a.X, a.Z), new P2(b.X, b.Z));
            if (len < .05) return new Keyed(b.X, b.Z, b.Face ?? a.Face, 0, 0);
            (double S, double V)? br = b.Brisk ? BriskAt(u) : null; double k = br?.S ?? Smooth(u);
            double sp = br is { } bv ? len / d * bv.V : len / d * 6 * u * (1 - u);
            double stop = br != null && u > 1 - BB && len / d / BAREA > 2.2 ? Smooth((u - (1 - BB)) / .03) * (1 - Smooth((u - .985) / .015)) : 0;
            double travel = Head(b.X - a.X, b.Z - a.Z);
            double h = u < .2 && a.Face is double af ? AngLerp(af, travel, u / .2) : u > .8 && b.Face is double bf ? AngLerp(travel, bf, (u - .8) / .2) : travel;
            return new Keyed(Lerp(a.X, b.X, k), Lerp(a.Z, b.Z, k), h, sp, stop);
        }
        var z = keys[^1];
        return new Keyed(z.X, z.Z, z.Face, 0, 0);
    }

    internal static double HashOf(string id)
    {
        uint h = 2166136261; foreach (char ch in id) h = unchecked((h ^ ch) * 16777619);
        h ^= h >> 16; h = unchecked(h * 2246822507); h ^= h >> 13; h = unchecked(h * 3266489909); h ^= h >> 16;
        return h / 4294967296.0;
    }
    private static double Wander(string id, double t) { double h = HashOf(id) * 6.283; return .55 * Math.Sin(t * .29 + h) * (.6 + .4 * Math.Sin(t * .11 + h * 1.7)); }
    private static double LookAt(double x, double z, double heading, P2 p) => Clamp(AngDiff(heading, Head(p.X - x, p.Z - z)), -1.2, 1.2);

    private static P2 Facing(P2 r) => new(r.X + .2, r.Z - .95);
    private sealed class Hs
    {
        internal List<Key> CapH = null!, CapA = null!; internal Func<double, double> ShakeCaps = null!; internal Func<double, bool> RefShake = null!;
        internal string[] Ids = null!; internal double Ta, Tb, Tc, Te;
    }
    private static Hs? HandshakeOf(Plan plan)
    {
        var H = plan.Teams[0]; var A = plan.Teams[1]; double t0 = plan.T.Hands;
        if (H.Captain == null || A.Captain == null) return null;
        double ta = t0 + Handshake.Arrive, tb = ta + Handshake.ShakeT + Handshake.Cross, tc = tb + Handshake.ShakeT + Handshake.Meet, te = tc + Handshake.ShakeT;
        double up = -Math.PI / 2;
        int RefOf(int e) => OfficialsZone[0].X * e > 0 ? 0 : 1;
        List<Key> Keys(Team team)
        {
            int e = team.End; var sp = plan.Route[team.Captain!.Id].Spot!.Value; double f = e > 0 ? Math.PI : 0;
            var first = Facing(OfficialsZone[RefOf(e)]); var second = Facing(OfficialsZone[1 - RefOf(e)]);
            var list = new List<Key> { new(t0, sp.X, sp.Z, f), new(ta, first.X, first.Z, up, true), new(ta + Handshake.ShakeT, first.X, first.Z, up) };
            if (e > 0) list.Add(new Key(ta + Handshake.ShakeT + Handshake.Cross * .5, (first.X + second.X) / 2, first.Z - 1.1));
            var meet = new P2(second.X > 0 ? .45 : -.45, second.Z - 1); double mf = meet.X > 0 ? Math.PI : 0;
            list.Add(new Key(tb, second.X, second.Z, up)); list.Add(new Key(tb + Handshake.ShakeT, second.X, second.Z, up));
            list.Add(new Key(tc, meet.X, meet.Z, mf)); list.Add(new Key(te, meet.X, meet.Z, mf));
            if (e > 0) { list.Add(new Key(te + .8, meet.X, meet.Z - 1.45)); list.Add(new Key(te + 2.1, -meet.X * 3.3, meet.Z - 1.45)); }
            else { list.Add(new Key(te + .8, meet.X, meet.Z)); list.Add(new Key(te + 2.1, -meet.X * 3.3, meet.Z + .15)); }
            list.Add(new Key(te + Handshake.Back, sp.X, sp.Z, f, true));
            return list;
        }
        static double Bell(double a, double b, double t) => t > a && t < b ? Math.Sin(Math.PI * Smooth((t - a) / (b - a))) : 0;
        return new Hs
        {
            CapH = Keys(H), CapA = Keys(A), Ids = new[] { H.Captain.Id, A.Captain.Id }, Ta = ta, Tb = tb, Tc = tc, Te = te,
            ShakeCaps = t => Bell(ta + .1, ta + Handshake.ShakeT - .1, t) + Bell(tb + .1, tb + Handshake.ShakeT - .1, t) + Bell(tc + .1, tc + Handshake.ShakeT - .1, t),
            RefShake = t => (t >= ta && t < ta + Handshake.ShakeT) || (t >= tb && t < tb + Handshake.ShakeT),
        };
    }

    /// <summary>Where everyone is at time t of the entrance.</summary>
    internal static Dictionary<string, Pose> Poses(Plan plan, double t)
    {
        var o = new Dictionary<string, Pose>();
        var hs = HandshakeOf(plan); double S = plan.T.Settle; var T = plan.T;
        static Pose Hidden(double x, double z) => new(x, 0, z, Math.PI / 2, 0, false, 0, false, 0);
        (double Idle, double Look, double Tap, double Still) Alive(Skater s, Team team, P2 at, double heading, double tt, bool mine)
        {
            var rr = plan.Route[s.Id];
            double idle = Smooth((tt - (rr.Peel + rr.PeelDur)) / 1.2);
            double still = Smooth((tt - T.Anthem - .2) / .8) * (1 - Smooth((tt - T.Posts + .3) / .6));
            double look = Wander(s.Id, tt), tap = 0;
            var shot = plan.Shots.FirstOrDefault(x => tt >= x.T0 && tt < x.T1);
            if (shot.Id != null && !mine && shot.Side == s.Side)
            {
                var who = plan.Skaters.First(x => x.Id == shot.Id); var r = plan.Route[who.Id];
                var wp = who.Goalie && who.Start ? new P2(who.X, who.Z) : r.Spot ?? new P2(who.X, who.Z);
                look = LookAt(at.X, at.Z, heading, wp);
                tap = Math.Sin(Math.PI * Smooth((tt - shot.T0 - .3) / (shot.T1 - shot.T0 - .4)));
            }
            else if (hs != null && tt >= T.Hands && tt < hs.Te + 1.5)
            {
                var c = KeyedAt(team.Side == 0 ? hs.CapH : hs.CapA, tt);
                look = LookAt(at.X, at.Z, heading, new P2(c.X, c.Z));
            }
            if (tt >= T.Posts - .2 && tt < T.Posts + 1.6) tap = Math.Max(tap, Math.Sin(Math.PI * Smooth((tt - T.Posts + .2) / 1.8)) * (HashOf(s.Id) < .8 ? 1 : 0));
            return (idle, look * (1 - still), tap * (1 - still), still);
        }
        Pose Before(Skater s, double tt)
        {
            var r = plan.Route[s.Id]; var team = r.Team;
            if (tt < r.Walk) return Hidden(TunnelGapX(s.Side), TunnelZ);
            if (tt < r.Out)
            {
                var w = TunnelWalk(s.Side); var p0 = Along(w, Math.Min(w.Len, (tt - r.Walk) * Pace.WalkV));
                return new Pose(p0.X, WalkHop(p0.Z), p0.Z, Head(p0.Dx, p0.Dz), Pace.WalkV, true, 0, false, 0, Walk: WalkWeight(p0.Z));
            }
            double faceIn = team.End > 0 ? Math.PI : 0;
            if (hs != null && (s.Id == hs.Ids[0] || s.Id == hs.Ids[1]) && tt >= plan.T.Hands)
            {
                var k = KeyedAt(s.Id == hs.Ids[0] ? hs.CapH : hs.CapA, tt);
                return new Pose(k.X, 0, k.Z, k.Heading ?? faceIn, k.Speed, true, 0, false, hs.ShakeCaps(tt), Stop: k.Stop, Idle: k.Speed < .3 ? 1 : 0, Look: 0);
            }
            if (tt < r.Peel)
            {
                var p1 = LapAt(r, tt); double u = tt - r.Out;
                double speed = u < .8 ? Pace.WalkV + (Pace.Lap - Pace.WalkV) * u / .8 : Pace.Lap;
                double wave = Smooth(u / .4) * (1 - Smooth((u - 1.4) / .5)) * .8;
                return new Pose(p1.X, 0, p1.Z, Head(p1.Dx, p1.Dz), speed, true, wave, false, 0);
            }
            double v = Clamp((tt - r.Peel) / r.PeelDur, 0, 1);
            double sN = 1.5 * v - .5 * v * v * v; var p = Along(r.PeelPath, sN * r.PeelPath.Len);
            double spd = r.PeelPath.Len / r.PeelDur * 1.5 * (1 - v * v);
            if (v < 1) return new Pose(p.X, 0, p.Z, Head(p.Dx, p.Dz), spd, true, 0, false, 0);
            if (r.Spot != null)
            {
                if (s.Goalie && s.Start && tt >= plan.T.Posts)
                {
                    var k = KeyedAt(new[] { new Key(plan.T.Posts, p.X, p.Z, faceIn), new Key(plan.T.Posts + Times0.Posts - .3, s.X, s.Z, faceIn, true) }, tt);
                    bool there = tt >= plan.T.Posts + Times0.Posts - .3;
                    return new Pose(k.X, 0, k.Z, k.Heading ?? faceIn, k.Speed, true, 0, false, 0, Stop: k.Stop, Idle: there ? 1 : 0, Look: there ? Wander(s.Id, tt) * .6 : 0);
                }
                var shot = plan.Shots.FirstOrDefault(x => x.Id == s.Id && tt >= x.T0 && tt < x.T1);
                double wave = shot.Id != null ? Math.Sin(Math.PI * Smooth((tt - shot.T0 - .5) / 1.6)) * .45 : 0;
                double kk = Clamp((tt - r.Peel - r.PeelDur) / .6, 0, 1), heading = AngLerp(Head(p.Dx, p.Dz), faceIn, kk);
                var al = Alive(s, team, new P2(p.X, p.Z), heading, tt, shot.Id != null);
                return new Pose(p.X, 0, p.Z, heading, 0, true, Math.Max(0, wave), false, 0, Idle: al.Idle, Look: al.Look, Tap: al.Tap, Still: al.Still);
            }
            if (r.Seat is not Seat seat) return Hidden(p.X, p.Z);
            return ClimbToSeat(s.Id, seat, tt - r.Peel - r.PeelDur, Wander(s.Id, tt) * 1.3);
        }
        foreach (var s in plan.Skaters)
        {
            if (!plan.Route.TryGetValue(s.Id, out var r)) continue;
            if (t < S) { o[s.Id] = Before(s, t); continue; }
            var from = Before(s, S);
            if (!from.Visible || from.Sit) { o[s.Id] = from; continue; }
            if (!s.Start)
            {
                var door = r.Seat is Seat st ? DoorOf(st) : GateOf(s.Side);
                var k = KeyedAt(new[] { new Key(S, from.X, from.Z, from.Heading), new Key(S + 3, door.X, door.Z) }, t);
                if (t < S + 3) { o[s.Id] = new Pose(k.X, 0, k.Z, k.Heading ?? from.Heading, k.Speed, true, 0, false, 0); continue; }
                if (r.Seat is not Seat seat2) { o[s.Id] = Hidden(door.X, door.Z); continue; }
                o[s.Id] = ClimbToSeat(s.Id, seat2, t - S - 3, 0);
                continue;
            }
            double face = r.Team.End > 0 ? Math.PI : 0; int j = Math.Max(0, r.Team.Lined.IndexOf(s));
            double dur = Clamp(Dist(new P2(from.X, from.Z), new P2(s.X, s.Z)) / 3.8, 2.6, 4.4);
            var kf = KeyedAt(new[] { new Key(S + j * .07, from.X, from.Z, from.Heading), new Key(S + j * .07 + dur, s.X, s.Z, face, true) }, t);
            bool arrived = t >= S + j * .07 + dur;
            o[s.Id] = new Pose(kf.X, 0, kf.Z, kf.Heading ?? face, kf.Speed, true, 0, false, 0, Stop: kf.Stop,
                Idle: arrived ? Smooth((t - S - j * .07 - dur) / .8) : from.Idle > 0 && t < S + j * .07 + .2 ? from.Idle : 0, Look: arrived ? Wander(s.Id, t) * .5 : 0);
        }
        return o;
    }

    internal static PathL OfficialsWalk() => MakePath(new[] { new P2(OfficialsDoorX, OfficialsZ), new P2(OfficialsDoorX, HW + .2), new P2(OfficialsDoorX, HW - 1.2) });

    /// <summary>The officials: out of their corridor to the red line for the anthem, then to their zone, then to their places.</summary>
    internal static List<(Pose Pose, bool Shaking)> Officials(Plan plan, double t, IList<P2> places)
    {
        double S = plan.T.Settle, P = plan.T.Posts; var walk = OfficialsWalk(); double walkDur = walk.Len / (Pace.WalkV * .9); var hs = HandshakeOf(plan);
        var list = new List<(Pose, bool)>();
        for (int i = 0; i < places.Count; i++)
        {
            var p = places[i]; double t0 = plan.T.Officials + i * .7;
            var gate = walk.Pts[^1]; var line = new P2(0, -2.6 - i * 2.1); var zone = i < OfficialsZone.Length ? OfficialsZone[i] : OfficialsZone[0];
            double toCam = -Math.PI / 2, toIce = Math.PI / 2;
            (double X, double Z, double H, double Sp, bool Vis) OffAt(double tt)
            {
                if (tt < t0) return (walk.Pts[0].X, walk.Pts[0].Z, toCam, 0, false);
                if (tt < t0 + walkDur) { var q = Along(walk, (tt - t0) * Pace.WalkV * .9); return (q.X, q.Z, Head(q.Dx, q.Dz), Pace.WalkV * .9, true); }
                var k = tt < P
                    ? KeyedAt(new[] { new Key(t0 + walkDur, gate.X, gate.Z, toIce), new Key(t0 + walkDur + Dist(gate, line) / Pace.Officials * 1.5, line.X, line.Z, toCam) }, tt)
                    : KeyedAt(new[] { new Key(P + i * .15, line.X, line.Z, toCam), new Key(P + Times0.Posts - .6, zone.X, zone.Z, toIce) }, tt);
                return (k.X, k.Z, k.Heading ?? toCam, k.Speed, true);
            }
            var a = OffAt(Math.Min(t, S)); var pose = a;
            if (t > S)
            {
                var k = KeyedAt(new[] { new Key(S + .2, a.X, a.Z, a.H), new Key(S + .2 + Clamp(Dist(new P2(a.X, a.Z), p) / 5.8, 3.2, Times0.Settle - .2), p.X, p.Z) }, t);
                pose = (k.X, k.Z, k.Heading ?? a.H, k.Speed, true);
            }
            bool shaking = i < 2 && t < S && hs != null && hs.RefShake(t);
            list.Add((new Pose(pose.X, 0, pose.Z, pose.H, pose.Sp, pose.Vis, 0, false, shaking ? 1 : 0, Walk: pose.Vis && pose.Sp > 0 ? WalkWeight(pose.Z) : 0), shaking));
        }
        return list;
    }

    /// <summary>The coaches: each team's three walk out of the tunnel after the players and take their places behind the bench.</summary>
    internal static List<(int Side, int I, double X, double Z, double Heading, double Speed, bool Visible)> Coaches(Plan plan, double t)
    {
        var o = new List<(int, int, double, double, double, double, bool)>();
        foreach (var team in plan.Teams)
        {
            double lastWalk = team.Walk + Math.Max(0, team.Order.Count - 1) * Pace.Gap;
            for (int i = 0; i < CoachDx.Length; i++)
            {
                double gx = TunnelGapX(team.Side); var spot = new P2(BenchX[team.Side] + CoachDx[i], CoachZ);
                var w = MakePath(new[] { new P2(gx, TunnelZ), new P2(gx, CoachZ - .15), spot });
                double t0 = lastWalk + 2.2 + i * 1.1, u = (t - t0) * Pace.Coach;
                if (u < 0) { o.Add((team.Side, i, gx, TunnelZ, Math.PI / 2, 0, false)); continue; }
                var q = Along(w, u); bool done = u >= w.Len; double face = Math.Atan2(-1, 0);
                o.Add((team.Side, i, q.X, q.Z, done ? face : Head(q.Dx, q.Dz), done ? 0 : Pace.Coach, true));
            }
        }
        return o;
    }

    private static P2? TeamFocus(Plan plan, Dictionary<string, Pose> poses, int side)
    {
        double x = 0, z = 0; int n = 0;
        foreach (var s in plan.Skaters) { if (s.Side != side) continue; if (poses.TryGetValue(s.Id, out var p) && p.Visible && !p.Sit && p.Y < .05) { x += p.X; z += p.Z; n++; } }
        return n > 0 ? new P2(x / n, z / n) : null;
    }

    /// <summary>The show: how dark the arena is and how strong the lasers are, whose colours, where the spots are, a burst of flashes.</summary>
    internal static (double Level, int Team, P2 Focus, double Burst) Show(Plan plan, double t, Dictionary<string, Pose> poses)
    {
        var T = plan.T;
        double level = Smooth(t / 1.2) * (1 - .45 * Smooth((t - T.Posts) / 2)) * (1 - Smooth((t - T.Settle + .4) / 1.6));
        var shot = plan.Shots.FirstOrDefault(s => t >= s.T0 && t < s.T1); bool hasShot = shot.Id != null;
        int team = t < T.Away - .3 ? -1 : t < T.Home - .2 ? 1 : t < T.Anthem ? 0 : hasShot ? shot.Side : -1;
        var focus = new P2(0, 0);
        if (hasShot) { if (poses.TryGetValue(shot.Id!, out var p)) focus = new P2(p.X, p.Z); }
        else if (team != -1) focus = TeamFocus(plan, poses, team) ?? focus;
        double burst = Math.Max(0, 1 - Math.Abs(t - T.Home) / .6) + Math.Max(0, 1 - Math.Abs(t - T.Away) / .6) * .6 + (hasShot ? Math.Max(0, 1 - (t - shot.T0) / .5) * .35 : 0);
        return (level, team, focus, burst);
    }

    internal static Shot? ShotAt(Plan plan, double t) { var s = plan.Shots.FirstOrDefault(x => t >= x.T0 && t < x.T1); return s.Id != null ? s : null; }
    internal static string Chapter(Plan plan, double t)
    {
        var T = plan.T;
        if (t < T.Away) return "Выход судей";
        if (t < T.Anthem) return "Выход команд";
        if (t < T.Posts) return "Гимн";
        if (t < T.Hands) return "Судьи и вратари на местах";
        if (t < T.Present) return "Приветствие капитанов";
        if (t < T.Settle) return "Стартовые составы";
        return "На вбрасывание";
    }

    private static Cam Mix(Cam a, Cam b, double k) => new(
        new Vec(Lerp(a.Pos.X, b.Pos.X, k), Lerp(a.Pos.Y, b.Pos.Y, k), Lerp(a.Pos.Z, b.Pos.Z, k)),
        new Vec(Lerp(a.Look.X, b.Look.X, k), Lerp(a.Look.Y, b.Look.Y, k), Lerp(a.Look.Z, b.Look.Z, k)), Lerp(a.Fov, b.Fov, k));

    /// <summary>The entrance's camera (see matchIntro.ts introCamera).</summary>
    internal static Cam Camera(Plan plan, double t, Dictionary<string, Pose> poses)
    {
        var T = plan.T;
        Cam SweepAt(double tt) { double a = -1.9 + tt * .09; return new Cam(new Vec(Math.Cos(a) * 34, Lerp(24, 15, Smooth(tt / T.Away)), Math.Sin(a) * -24 + 4), new Vec(0, 1, 0), 50); }
        Cam Crane(P2 f) => new(new Vec(Clamp(f.X * .75, -18, 18), 8.5, 22), new Vec(f.X * .92, 1, f.Z * .4), 42);
        Cam TunnelCam(Team team, double tt)
        {
            double gx = TunnelGapX(team.Side); var door = GateDoor(team.Side); double u = Smooth((tt - team.Walk) / 5);
            return new Cam(new Vec(Lerp(gx + (door.X - gx) * .3, door.X + Math.Sign(door.X) * 1.5, u), 2.4, -HW + 6.5 - u), new Vec(Lerp(gx, door.X, u), 1.1, Lerp(-(HW + 2.4), -HW, u)), 40);
        }
        if (t >= T.Settle) return FaceoffCamera(new P2(0, 0), (t - T.Settle) / FaceoffDescend);
        var shotN = ShotAt(plan, t);
        if (shotN is Shot shot)
        {
            poses.TryGetValue(shot.Id, out var p); var r = plan.Route[shot.Id];
            int e = r.Team.End; double u = (t - shot.T0) / (shot.T1 - shot.T0);
            double px = p.X, pz = p.Z, d = Lerp(3.6, 2.9, Smooth(u)), side = shot.Kind == "goalie" ? .2 : .6;
            return new Cam(new Vec(px - e * d, shot.Kind == "goalie" ? 1.55 : 1.7, pz + side + u * .3), new Vec(px, shot.Kind == "goalie" ? 1.15 : 1.42, pz), 30);
        }
        if (t >= T.Hands && t < T.Present)
        {
            double u = t - T.Hands, z0 = OfficialsZone[0].Z;
            var wide = new Cam(new Vec(Math.Sin(u * .12) * 3, 4.2, z0 - 15), new Vec(0, 1, z0 - 4), 50);
            var close = new Cam(new Vec(Math.Sin(u * .2) * 1.2, 1.9, z0 - 5.6), new Vec(0, 1.3, z0 - 1), 38);
            double inK = Smooth((u - (Handshake.Arrive - 1.6)) / 1.6), outK = Smooth((u - (Handshake.Length - Handshake.Back + .4)) / 1.6);
            return Mix(wide, close, inK * (1 - outK));
        }
        if (t >= T.Posts)
        {
            double u = Smooth((t - T.Posts) / 1.5);
            return Mix(new Cam(new Vec(0, 2.2, 9), new Vec(0, 1.3, 0), 48), new Cam(new Vec(0, 10.5, 24), new Vec(0, .5, 3), 58), u);
        }
        if (t >= T.Anthem)
        {
            double u = (t - T.Anthem) / Times0.Anthem; int side = u < .5 ? -1 : 1; double v = (u % .5) / .5;
            double lx = side * (BLUE + .9);
            var c = new Cam(new Vec(lx * .45, 1.9, Lerp(-6, 6, v) * .6 + 5.5), new Vec(lx, 1.3, Lerp(-4, 4, v)), 38);
            return t - T.Anthem < 1.2 ? Mix(new Cam(new Vec(0, 10.5, 25), new Vec(0, 1, 0), 48), c, Smooth((t - T.Anthem) / 1.2)) : c;
        }
        if (t < T.Away)
        {
            double walkLen = OfficialsWalk().Len / (Pace.WalkV * .9), w0 = T.Officials - .4, w1 = T.Officials + 2.1 + walkLen + 1.2;
            if (t < w0 || t > T.Away) return SweepAt(t);
            double u = Smooth((t - T.Officials) / (2.1 + walkLen));
            var door = new Cam(new Vec(OfficialsDoorX - 4.2 + u * 1.4, 1.5, HW - 6.6 + u * .9), new Vec(OfficialsDoorX, 1.25 - u * .2, Lerp(HW + 2.6, HW - .4, u)), 42);
            double inK = Smooth((t - w0) / 1.1), outK = Smooth((t - w1) / Math.Max(.4, T.Away - w1));
            return Mix(Mix(SweepAt(t), door, inK), SweepAt(t), outK);
        }
        foreach (var team in new[] { plan.Teams[1], plan.Teams[0] })
            if (t >= team.Walk && t < team.Out + 1.6)
            {
                var c = TunnelCam(team, t);
                return team == plan.Teams[1] && t < team.Walk + 1.4 ? Mix(SweepAt(T.Away), c, Smooth((t - team.Walk) / 1.4)) : c;
            }
        Cam Wide(double tt) => new(new Vec(Math.Sin(tt * .05) * 3, 10.5 - Smooth((tt - T.Lineup) / 6) * 2, 25 - Smooth((tt - T.Lineup) / 6) * 3), new Vec(0, 1, 0), 48);
        var fa = TeamFocus(plan, poses, 1) ?? new P2(0, 0); var fh = TeamFocus(plan, poses, 0) ?? fa;
        double km = Smooth((t - T.Home) / 2.5);
        var cr = Crane(new P2(Lerp(fa.X, fh.X, km), Lerp(fa.Z, fh.Z, km)));
        if (t < T.Lineup) return cr;
        return Mix(cr, Wide(t), Smooth((t - T.Lineup) / 2.5));
    }

    /// <summary>Smoke: a plan for two full teams runs its phases in order and everybody ends up on his spot or his seat.</summary>
    internal static void SelfTest()
    {
        var list = new List<Skater>();
        for (int side = 0; side < 2; side++)
        {
            double e = side == 0 ? -1 : 1;
            list.Add(new Skater($"g{side}", side, true, true, e * 26, 0, Rating: 80));
            for (int k = 0; k < 5; k++) list.Add(new Skater($"s{side}{k}", side, false, true, e * (k < 3 ? 1 + k * .6 : 6), (k - 2) * 3, Captain: k == 1, Rating: 70 + k));
            for (int k = 0; k < 14; k++) list.Add(new Skater($"r{side}{k}", side, false, false, 0, 0, BenchSeat(side, k), Rating: 60));
            list.Add(new Skater($"b{side}", side, true, false, 0, 0, BenchSeat(side, 15), Rating: 70));
        }
        var plan = PlanIntro(list); var T = plan.T;
        double[] order = { T.Officials, T.Away, T.Home, T.Anthem, T.Posts, T.Hands, T.Present, T.Settle, T.Length };
        for (int i = 1; i < order.Length; i++) if (!(order[i] > order[i - 1])) throw new Exception($"Intro phases out of order at {i}");
        if (plan.Shots.Count != 6) throw new Exception("Intro close-ups missing: " + plan.Shots.Count);
        var end = Poses(plan, T.Length);
        foreach (var s in list)
        {
            var p = end[s.Id];
            if (s.Start && (Math.Abs(p.X - s.X) > .05 || Math.Abs(p.Z - s.Z) > .05)) throw new Exception("Intro starter off his spot: " + s.Id);
            if (!s.Start && s.Seat is Seat seat && (!p.Sit || Math.Abs(p.X - seat.X) > .05)) throw new Exception("Intro reserve not on his seat: " + s.Id);
        }
        if (Chapter(plan, T.Anthem + 1) != "Гимн") throw new Exception("Intro chapter differs");
        for (double t = 0; t < T.Length; t += .5) { var ps = Poses(plan, t); var c = Camera(plan, t, ps); if (!double.IsFinite(c.Pos.X + c.Pos.Y + c.Pos.Z + c.Fov)) throw new Exception("Intro camera NaN at " + t); Officials(plan, t, OfficialsZone); Coaches(plan, t); Show(plan, t, ps); }
    }
}
