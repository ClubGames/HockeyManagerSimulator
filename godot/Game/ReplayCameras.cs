using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// A replay clip as the original's <c>ReplayClip</c> (rinkPlayback.ts): positions in percent of the rink (x along,
/// y across, h = height in metres) keyed by clip time 0…1, the moments of the release and of the goal.
/// </summary>
public sealed record ReplayClip(double Duration, double Release, double Goal, IReadOnlyList<ReplayClip.Track> Tracks,
    IReadOnlyList<ReplayPaths.Key> Puck, string? Scorer, int Attacking, int? Dir, string Label, bool Bodies)
{
    public sealed record Track(string Id, int Side, bool Goalie, IReadOnlyList<ReplayPaths.Key> Keys);
    /// <summary>A recorded celebration gesture (ReplayCelebration): who, which, its active interval and the gesture's start.</summary>
    public sealed record Celebration(string Id, string Kind, double T0, double T1, double Start);
    public IReadOnlyList<Celebration> Celebrations { get; init; } = Array.Empty<Celebration>();

    /// <summary>Reads a clip in the JSON shape every replay of the port already uses (CareerGoalReplay).</summary>
    public static ReplayClip Read(JsonElement clip)
    {
        double N(string k, double fallback = double.NaN) => clip.TryGetProperty(k, out var v) && v.TryGetDouble(out var d) && double.IsFinite(d) ? d : fallback;
        double duration = N("duration");
        if (!double.IsFinite(duration) || duration <= 0 || duration > 60) throw new FormatException("Некорректная длительность повтора.");
        var tracks = new List<Track>();
        if (!clip.TryGetProperty("tracks", out var raw) || raw.ValueKind != JsonValueKind.Array || raw.GetArrayLength() > 32) throw new FormatException("Некорректные игроки повтора.");
        foreach (var t in raw.EnumerateArray())
        {
            int side = t.GetProperty("side").GetInt32(); if (side is not (0 or 1)) throw new FormatException("Некорректная команда.");
            string id = t.TryGetProperty("id", out var i) ? i.ValueKind == JsonValueKind.String ? i.GetString() ?? "" : i.ToString() : "";
            bool goalie = t.TryGetProperty("goalie", out var g) && g.ValueKind == JsonValueKind.True;
            tracks.Add(new Track(id, side, goalie, ReplayPaths.Read(t.GetProperty("keys"))));
        }
        var puck = ReplayPaths.Read(clip.GetProperty("puck"));
        string? scorer = clip.TryGetProperty("scorer", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
        int attacking = clip.TryGetProperty("attacking", out var a) && a.TryGetInt32(out int ai) ? ai : 0;
        int? dir = clip.TryGetProperty("dir", out var d) && d.TryGetInt32(out int di) && di is 1 or -1 ? di : null;
        string label = clip.TryGetProperty("label", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString() ?? "" : "";
        bool bodies = clip.TryGetProperty("bodies", out var b) && b.ValueKind == JsonValueKind.True;
        double release = Math.Clamp(N("release", .7), 0, 1), goal = Math.Clamp(N("goal", .8), 0, 1);
        var celebrations = new List<Celebration>();
        if (clip.TryGetProperty("celebrations", out var cs) && cs.ValueKind == JsonValueKind.Array && cs.GetArrayLength() <= 1000)
            foreach (var c in cs.EnumerateArray())
            {
                if (c.ValueKind != JsonValueKind.Object) continue;
                string? cid = c.TryGetProperty("id", out var ci) && ci.ValueKind == JsonValueKind.String ? ci.GetString() : null;
                string? kind = c.TryGetProperty("kind", out var ck) && ck.ValueKind == JsonValueKind.String ? ck.GetString() : null;
                double C(string k) => c.TryGetProperty(k, out var v) && v.TryGetDouble(out var x) && double.IsFinite(x) ? x : double.NaN;
                double t0 = C("t0"), t1 = C("t1"), start = C("start");
                if (cid == null || kind == null || double.IsNaN(t0) || double.IsNaN(t1)) continue;
                celebrations.Add(new Celebration(cid, kind, t0, t1, double.IsNaN(start) ? t0 : start));
            }
        return new ReplayClip(duration, release, goal, tracks, puck, scorer, attacking, dir, label, bodies) { Celebrations = celebrations };
    }

    /// <summary>Presentation duration used by motion, cameras and playback. The recorded duration itself is
    /// still used by match/event timelines; very short synthetic clips get a bounded visual interval.</summary>
    public double MotionDuration => Math.Max(.5, Duration);

    /// <summary>attackDir: +1 toward the right-hand net (x = 100), −1 toward the left one.</summary>
    public int AttackDir => Dir ?? (Attacking != 0 ? -1 : 1);
}

/// <summary>
/// Port of the replay cameras of src/components/replayCameras.ts and the timing helpers of replayPlayback.ts. Every
/// pose is a pure function of (clip, time, zoom, aspect): scrubbing, pausing and replaying show the same picture, and
/// the auto director cuts at deterministic moments. World metres as LiveCameras (x along ±30, y up, z across ±15).
/// Compared with the original in godot/tests/replay-camera.
/// </summary>
public static class ReplayCameras
{
    public static readonly (string Id, string Label)[] Cameras =
    {
        ("auto", "Авто"), ("finish", "Бросок и гол"), ("broadcast", "ТВ"), ("ice", "Со льда"), ("net", "У ворот"), ("goal", "Из ворот"), ("chase", "За автором"), ("end", "Из-за ворот"), ("sky", "Сверху"),
        ("stands", "Трибуна"), ("corner", "Угол"), ("overhead", "Над зоной"), ("blue", "С синей линии"), ("rail", "Рельсовая"), ("puck", "За шайбой"),
    };
    public static readonly IReadOnlyDictionary<string, string> ViewLabel = new Dictionary<string, string>
    {
        ["finish"] = "Бросок и гол", ["broadcast"] = "ТВ", ["ice"] = "Со льда", ["net"] = "У ворот", ["goal"] = "Из ворот", ["chase"] = "За автором", ["end"] = "Из-за ворот", ["sky"] = "Сверху", ["celebrate"] = "Крупный план",
        ["stands"] = "Трибуна", ["corner"] = "Угол", ["overhead"] = "Над зоной", ["blue"] = "С синей линии", ["rail"] = "Рельсовая", ["puck"] = "За шайбой",
    };
    public const double ZoomMin = .45, ZoomMax = 1.8;
    private const double RinkLength = 60, RinkWidth = 30, GoalLine = 4, GoalWidth = 1.83, GoalHeight = 1.22, GoalDepth = 1.12;

    private static double Clamp(double x, double a, double b) => Math.Max(a, Math.Min(b, x));
    private static double Smooth01(double v) { double t = Clamp(v, 0, 1); return t * t * (3 - 2 * t); }
    private static LiveCameras.V3 W(ReplayPaths.Point p) => new((p.X - 50) * RinkLength / 100, p.H, (p.Y - 50) * RinkWidth / 100);

    /// <summary>sampleSmooth: Catmull–Rom through the keys (bodies), linear below three keys.</summary>
    public static ReplayPaths.Point SampleSmooth(IReadOnlyList<ReplayPaths.Key> path, double time)
    {
        int n = path.Count;
        if (n < 3) return ReplayPaths.Sample(path, time);
        if (time <= path[0].T) return new(path[0].X, path[0].Y, path[0].H);
        if (time >= path[n - 1].T) return new(path[n - 1].X, path[n - 1].Y, path[n - 1].H);
        int i = 1;
        while (i < n - 1 && time > path[i].T) i++;
        var p1 = path[i - 1]; var p2 = path[i]; var p0 = path[Math.Max(0, i - 2)]; var p3 = path[Math.Min(n - 1, i + 1)];
        double Or1(double v) => v == 0 ? 1 : v;
        double u = Clamp((time - p1.T) / Or1(p2.T - p1.T), 0, 1), u2 = u * u, u3 = u2 * u;
        double d = Or1(p2.T - p1.T), m1 = d / Or1(p2.T - p0.T), m2 = d / Or1(p3.T - p1.T);
        double F(double a, double b, double c, double e)
        {
            double t1 = (c - a) * m1, t2 = (e - b) * m2;
            return (2 * u3 - 3 * u2 + 1) * b + (u3 - 2 * u2 + u) * t1 + (-2 * u3 + 3 * u2) * c + (u3 - u2) * t2;
        }
        return new(F(p0.X, p1.X, p2.X, p3.X), F(p0.Y, p1.Y, p2.Y, p3.Y), p1.H + (p2.H - p1.H) * u);
    }

    /// <summary>The 32-bit FNV-1a hash over UTF-16 code units, as the original's <c>hash</c>.</summary>
    private static uint Hash(string s) { uint h = 2166136261; foreach (char c in s) h = unchecked((h ^ c) * 16777619); return h; }

    /// <summary>The game's own director: a wide shot of the build-up, then the shot and the goal from one elevated
    /// angle, then a close-up of the celebration. Each goal gets its own mix.</summary>
    public static string AutoCamera(ReplayClip clip, double time)
    {
        double S(double sec) => sec / clip.MotionDuration;
        uint seed = Hash($"{clip.Scorer ?? "undefined"}:{clip.Goal.ToString("F4", CultureInfo.InvariantCulture)}:{clip.Release.ToString("F4", CultureInfo.InvariantCulture)}");
        double finish = clip.Release - S(.7);
        if (time < finish) return new[] { "broadcast", "sky", "broadcast", "stands" }[seed % 4];
        if (time < Math.Min(1, clip.Goal + S(1.4))) return "finish";
        return "celebrate";
    }
    public static string ViewFor(string camera, ReplayClip clip, double time) => camera == "auto" ? AutoCamera(clip, time) : camera;

    /// <summary>Where the broadcast camera aims: the smoothed puck, pulled slightly toward the attacked net.</summary>
    public static (double X, double Z) BroadcastFocus(ReplayClip clip, double time)
    {
        double x = 0, z = 0, n = 0, span = .25 / clip.MotionDuration;
        for (int i = -6; i <= 6; i++) { var p = W(ReplayPaths.Sample(clip.Puck, Clamp(time + i / 6.0 * span, 0, 1))); double w = 7 - Math.Abs(i); x += p.X * w; z += p.Z * w; n += w; }
        return (Clamp(x / n + clip.AttackDir * 2, -21, 21), Clamp(z / n * .55, -6, 6));
    }
    private static (double X, double Z, double Vx, double Vz) PuckSmooth(ReplayClip clip, double time)
    {
        double span = .15 / clip.MotionDuration, x = 0, z = 0, n = 0;
        for (int i = -3; i <= 3; i++) { var p = W(ReplayPaths.Sample(clip.Puck, Clamp(time + i / 3.0 * span, 0, 1))); double w = 4 - Math.Abs(i); x += p.X * w; z += p.Z * w; n += w; }
        var a = W(ReplayPaths.Sample(clip.Puck, Clamp(time - span, 0, 1))); var b = W(ReplayPaths.Sample(clip.Puck, Clamp(time + span, 0, 1)));
        return (x / n, z / n, b.X - a.X, b.Z - a.Z);
    }
    private static (double X, double Z, double Vx, double Vz) Follow(ReplayClip clip, string? id, double time, double window = .3)
    {
        var track = clip.Tracks.FirstOrDefault(t => t.Id == id) ?? clip.Tracks.FirstOrDefault();
        if (track == null) return (0, 0, 1, 0);
        double span = window / clip.MotionDuration, x = 0, z = 0, n = 0;
        for (int i = -4; i <= 4; i++) { var p = W(SampleSmooth(track.Keys, Clamp(time + i / 4.0 * span, 0, 1))); double w = 5 - Math.Abs(i); x += p.X * w; z += p.Z * w; n += w; }
        var a = W(SampleSmooth(track.Keys, Clamp(time - span, 0, 1))); var b = W(SampleSmooth(track.Keys, Clamp(time + span, 0, 1)));
        return (x / n, z / n, b.X - a.X, b.Z - a.Z);
    }

    private static LiveCameras.Pose P(double px, double py, double pz, double lx, double ly, double lz, double fov) => new(new(px, py, pz), new(lx, ly, lz), fov);

    public static LiveCameras.Pose Pose(ReplayClip clip, double time, string view, double zoom, double aspect)
    {
        int dir = clip.AttackDir; double netX = dir * (RinkLength / 2 - GoalLine);
        double S(double sec) => sec / clip.MotionDuration;
        double wide = Clamp(1.65 / Math.Max(.4, aspect), 1, 2.1);
        double z = Clamp(zoom, ZoomMin, ZoomMax);
        var focus = BroadcastFocus(clip, time);
        switch (view)
        {
            case "finish":
            {
                var puck = W(ReplayPaths.Sample(clip.Puck, Clamp(time, clip.Release - S(.2), clip.Goal + S(.4))));
                var release = W(ReplayPaths.Sample(clip.Puck, clip.Release));
                double sign = release.Z > .25 ? -1 : 1;
                double lx = (puck.X + netX) / 2, ly = .7, lz = puck.Z / 2;
                double nx = -dir * .64, ny = .60, nz = sign * .48;
                double len = Math.Sqrt(nx * nx + ny * ny + nz * nz); nx /= len; ny /= len; nz /= len;
                double rl = Math.Sqrt(nx * nx + nz * nz), rx = nz / rl, rz = -nx / rl;
                double ux = -ny * nx / rl, uy = rl, uz = -ny * nz / rl;
                var points = new List<(double X, double Y, double Z)> { (puck.X, puck.Y, puck.Z), (puck.X, 2.1, puck.Z) };
                foreach (double depth in new[] { 0, GoalDepth }) foreach (int k in new[] { -1, 1 }) foreach (double y in new[] { 0, GoalHeight + .25 })
                    points.Add((netX + dir * depth, y, k * (GoalWidth / 2 + .3)));
                double fov = 44, tanY = Math.Tan(fov * Math.PI / 360), tanX = tanY * Math.Max(.3, aspect);
                double margin = z < 1 ? 1.12 + .13 * (z - ZoomMin) / (1 - ZoomMin) : 1.25;
                double distance = 6;
                foreach (var p in points)
                {
                    double dx = p.X - lx, dy = p.Y - ly, dz = p.Z - lz;
                    double depth = dx * nx + dy * ny + dz * nz;
                    distance = Math.Max(distance, Math.Max(depth + Math.Abs(dx * rx + dz * rz) / tanX * margin, depth + Math.Abs(dx * ux + dy * uy + dz * uz) / tanY * margin));
                }
                distance *= Math.Max(1, z);
                return P(lx + nx * distance, ly + ny * distance, lz + nz * distance, lx, ly, lz, fov);
            }
            case "broadcast":
            {
                double tight = Smooth01((time - (clip.Release - S(1.2))) / S(.9)) * (1 - Smooth01((time - (clip.Goal + S(1.2))) / S(.8)));
                double raw = (17 - 5.5 * tight) * wide * z, d = Math.Min(raw, 27);
                return P(focus.X, d * .56, focus.Z + d * .83, focus.X, .4, focus.Z, Clamp(40 * raw / d, 40, 76));
            }
            case "ice":
            {
                double x = Clamp(focus.X * .85, -24, 24);
                return P(x, 2.5, RinkWidth / 2 - .35, focus.X, .6, focus.Z - 1.2, Clamp(44 * z * Math.Min(1.3, wide), 16, 78));
            }
            case "sky":
            {
                double h = 24 * wide * z;
                return P(focus.X, h, focus.Z + h * .18, focus.X, 0, focus.Z, 40);
            }
            case "net":
            {
                double lx = dir * 21.5, ly = .6, lz = focus.Z * .45, bx = dir * 27.4, by = 2.1, bz = 7.4, k = Math.Min(z, 1.05);
                return P(lx + (bx - lx) * k, ly + (by - ly) * Math.Sqrt(k), lz + (bz - lz) * k, lx, ly, lz, Clamp(46 * z / k, 30, 78));
            }
            case "goal":
            {
                var p = W(ReplayPaths.Sample(clip.Puck, Clamp(time, 0, clip.Release)));
                return P(netX + dir * .85, .85, 0, p.X, .5, p.Z * .8, Clamp(58 * z, 22, 80));
            }
            case "end":
            {
                double lx = dir * 14, ly = 0, lz = focus.Z * .6, bx = dir * 35, by = 12, bz = 0, k = Math.Min(z, 1.1);
                return P(lx + (bx - lx) * k, by * Math.Sqrt(k), lz + (bz - lz) * k, lx, ly, lz, Clamp(42 * z / k, 30, 76));
            }
            case "chase":
            {
                var p = Follow(clip, clip.Scorer, time);
                double bx = p.X - netX, bz = p.Z; double bl = Math.Sqrt(bx * bx + bz * bz); if (bl == 0) bl = 1; bx /= bl; bz /= bl;
                double d = 5.2 * z;
                return P(p.X + bx * d, 2.4 * Math.Sqrt(z), p.Z + bz * d, (p.X * 2 + netX) / 3, .8, (p.Z * 2) / 3, 50);
            }
            case "stands": return P(dir * 4, 15, 27, dir * 16, 0, 0, Clamp(40 * z * Math.Min(1.3, wide), 16, 78));
            case "corner": return P(dir * 33, 8, 17, dir * 21, .4, 0, Clamp(44 * z * Math.Min(1.3, wide), 16, 78));
            case "overhead": return P(dir * 19.5, 21, 2.6, dir * 19.5, 0, 0, Clamp(52 * z * Math.Min(1.25, wide), 18, 80));
            case "blue": return P(dir * 7.2, 2.7, -(RinkWidth / 2 - .35), dir * 24, .6, 1.5, Clamp(38 * z * Math.Min(1.3, wide), 14, 75));
            case "rail":
            {
                var p = PuckSmooth(clip, time);
                return P(Clamp(p.X, -22, 22), .8, RinkWidth / 2 - .25, Clamp(p.X, -27, 27), .45, p.Z * .5 - 2, Clamp(56 * z * Math.Min(1.3, wide), 20, 80));
            }
            case "puck":
            {
                var p = PuckSmooth(clip, time);
                double vx = p.Vx, vz = p.Vz, vl = Math.Sqrt(vx * vx + vz * vz);
                if (vl < .3) { vx = netX - p.X; vz = -p.Z; vl = Math.Sqrt(vx * vx + vz * vz); if (vl == 0) vl = 1; }
                vx /= vl; vz /= vl;
                double d = 4.2 * z;
                return P(Clamp(p.X - vx * d, -33, 33), 1.6 * Math.Sqrt(z), Clamp(p.Z - vz * d, -17, 17), p.X + vx * 3, .35, p.Z + vz * 3, 54);
            }
            default: // celebrate
            {
                var p = Follow(clip, clip.Scorer, time, .45);
                double fx = p.Vx, fz = p.Vz, fl = Math.Sqrt(fx * fx + fz * fz);
                if (fl < .4) { fx = -p.X; fz = -p.Z; fl = Math.Sqrt(fx * fx + fz * fz); if (fl == 0) fl = 1; }
                fx /= fl; fz /= fl;
                double d = 4.2 * z;
                return P(p.X + fx * d - fz * 1.2, 1.8, p.Z + fz * d + fx * 1.2, p.X, 1.25, p.Z, 44);
            }
        }
    }

    /// <summary>goalImpact: the recorded crossing of the goal line nearest the goal moment (clip time), or null.</summary>
    public static (double T, double X, double Y, double H)? GoalImpact(ReplayClip clip)
    {
        int dir = clip.AttackDir; double line = dir > 0 ? 100 - GoalLine / RinkLength * 100 : GoalLine / RinkLength * 100;
        (double T, double X, double Y, double H)? best = null;
        for (int i = 1; i < clip.Puck.Count; i++)
        {
            var a = clip.Puck[i - 1]; var b = clip.Puck[i];
            if (b.T < clip.Release || a.T > clip.Goal + .2 / clip.MotionDuration || (b.X - a.X) * dir <= 0) continue;
            double u = (line - a.X) / (b.X - a.X);
            if (u < 0 || u > 1) continue;
            double h = a.H + (b.H - a.H) * u, y = a.Y + (b.Y - a.Y) * u;
            if (Math.Abs((y - 50) * RinkWidth / 100) > GoalWidth / 2 + .06 || h > GoalHeight + .06 || h < -.05) continue;
            var hit = (a.T + (b.T - a.T) * u, line, y, h);
            if (best == null || Math.Abs(hit.Item1 - clip.Goal) < Math.Abs(best.Value.T - clip.Goal)) best = hit;
        }
        return best;
    }

    /// <summary>replayCelebration: the stateless celebration of a player at clip time `time` — cheer 0…1, the scorer's
    /// fist pump and knee, or a recorded gesture (kind, its progress over 2.8 s) which takes precedence.</summary>
    public static (double Cheer, string? Move, double MoveT, double Pump, double Kneel, double T) Celebration(ReplayClip clip, string id, int side, double time)
    {
        static double Sm(double v) { double x = Math.Max(0, Math.Min(1, v)); return x * x * (3 - 2 * x); }
        double seconds = (time - clip.Goal) * clip.MotionDuration;
        double cheer = side == clip.Attacking && seconds > 0 ? Sm(seconds / .3) * (1 - Sm((seconds - 4) / 1.5)) * (id == clip.Scorer ? 1 : .7) : 0;
        for (int i = clip.Celebrations.Count - 1; i >= 0; i--)
        {
            var c = clip.Celebrations[i];
            if (c.Id == id && time >= c.T0 && time < c.T1) return (cheer, c.Kind, Math.Max(0, Math.Min(1, (time - c.Start) * clip.MotionDuration / 2.8)), 0, 0, seconds);
        }
        bool scorer = id == clip.Scorer && seconds > 0;
        int kneeStyle = 0; foreach (char ch in id) kneeStyle += ch; kneeStyle %= 2;
        return (cheer, null, 0, scorer ? Sm((seconds - .45) / .3) * (1 - Sm((seconds - 3.6) / .6)) : 0,
            scorer && kneeStyle != 0 ? Sm((seconds - .3) / .35) * (1 - Sm((seconds - 2.4) / .5)) : 0, seconds);
    }

    /// <summary>replayAutoSlow: the director's slow motion (×0.45) from just before the release to just after the goal.</summary>
    public static bool AutoSlow(ReplayClip clip, double time, string camera) => camera == "auto" && time >= clip.Release - .12 / clip.MotionDuration && time <= clip.Goal + .35 / clip.MotionDuration;
    /// <summary>advanceReplay: integrates through the slow-motion boundaries so crossing them is frame-rate independent.</summary>
    public static double Advance(ReplayClip clip, double time, double elapsed, double speed, string camera)
    {
        double at = time; int n = Math.Max(1, (int)Math.Ceiling(elapsed * 120));
        for (int i = 0; i < n; i++) at = Math.Min(1, at + elapsed / n * speed * (speed == 1 && AutoSlow(clip, at, camera) ? .45 : 1) / clip.MotionDuration);
        return at;
    }
}
