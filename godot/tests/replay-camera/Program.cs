using System.Text.Json;
using HockeyManagerSimulator.Game;

using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
var root = doc.RootElement;
int checks = 0;
void Same(double a, double b, string what) { if (!(Math.Abs(a - b) <= 1e-9 * Math.Max(1, Math.Abs(b)))) throw new Exception($"{what}: {a} != {b}"); checks++; }
void Eq(object? a, object? b, string what) { if (!Equals(a, b)) throw new Exception($"{what}: {a ?? "null"} != {b ?? "null"}"); checks++; }
var cams = root.GetProperty("cameras").EnumerateArray().Select(c => (c[0].GetString()!, c[1].GetString()!)).ToArray();
Eq(string.Join(",", ReplayCameras.Cameras.Select(c => c.Id)), string.Join(",", cams.Select(c => c.Item1)), "camera list");
foreach (var (id, label) in cams) Eq(ReplayCameras.Cameras.First(c => c.Id == id).Label, label, "camera label " + id);
foreach (var l in root.GetProperty("labels").EnumerateObject()) Eq(ReplayCameras.ViewLabel.TryGetValue(l.Name, out var v) ? v : null, l.Value.GetString(), "view label " + l.Name);
Same(ReplayCameras.ZoomMin, root.GetProperty("zoom")[0].GetDouble(), "zoom min"); Same(ReplayCameras.ZoomMax, root.GetProperty("zoom")[1].GetDouble(), "zoom max");
int n = 0;
foreach (var c in root.GetProperty("clips").EnumerateArray())
{
    var clip = ReplayClip.Read(c.GetProperty("clip")); string at = $"clip {n++}";
    var times = c.GetProperty("times").EnumerateArray().Select(t => t.GetDouble()).ToArray();
    var autos = c.GetProperty("autos").EnumerateArray().ToArray(); var focus = c.GetProperty("focus").EnumerateArray().ToArray(); var slow = c.GetProperty("slow").EnumerateArray().ToArray();
    for (int i = 0; i < times.Length; i++)
    {
        Eq(ReplayCameras.AutoCamera(clip, times[i]), autos[i].GetString(), $"{at} autoCamera t={times[i]}");
        var f = ReplayCameras.BroadcastFocus(clip, times[i]); Same(f.X, focus[i][0].GetDouble(), $"{at} broadcastFocus x t={times[i]}"); Same(f.Z, focus[i][1].GetDouble(), $"{at} broadcastFocus z");
        string[] camsSlow = { "auto", "broadcast", "ice" };
        for (int k = 0; k < 3; k++) Eq(ReplayCameras.AutoSlow(clip, times[i], camsSlow[k]), slow[i * 3 + k].GetBoolean(), $"{at} autoSlow {camsSlow[k]} t={times[i]}");
    }
    foreach (var p in c.GetProperty("poses").EnumerateArray())
    {
        double t = p[0].GetDouble(), zoom = p[2].GetDouble(), aspect = p[3].GetDouble(); string view = p[1].GetString()!;
        var q = ReplayCameras.Pose(clip, t, view, zoom, aspect);
        double[] got = { q.Pos.X, q.Pos.Y, q.Pos.Z, q.Look.X, q.Look.Y, q.Look.Z, q.Fov };
        for (int i = 0; i < 7; i++) Same(got[i], p[4 + i].GetDouble(), $"{at} cameraPose {view} t={t} zoom={zoom} aspect={aspect} [{i}]");
    }
    foreach (var a in c.GetProperty("adv").EnumerateArray())
        Same(ReplayCameras.Advance(clip, a[0].GetDouble(), a[1].GetDouble(), a[2].GetDouble(), a[3].GetString()!), a[4].GetDouble(), $"{at} advanceReplay {a}");
    foreach (var e in c.GetProperty("celeb").EnumerateArray())
    {
        var r = ReplayCameras.Celebration(clip, e[1].GetString()!, e[2].GetInt32(), e[0].GetDouble()); string w = $"{at} celebration {e[1]} t={e[0]}";
        Same(r.Cheer, e[3].GetDouble(), w + " cheer"); Eq(r.Move, e[4].ValueKind == JsonValueKind.Null ? null : e[4].GetString(), w + " move");
        Same(r.MoveT, e[5].GetDouble(), w + " moveT"); Same(r.Pump, e[6].GetDouble(), w + " pump"); Same(r.Kneel, e[7].GetDouble(), w + " kneel"); Same(r.T, e[8].GetDouble(), w + " t");
    }
    foreach (var s in c.GetProperty("smooth").EnumerateArray())
    {
        var p = ReplayCameras.SampleSmooth(clip.Tracks[s[0].GetInt32()].Keys, s[1].GetDouble());
        Same(p.X, s[2].GetDouble(), $"{at} sampleSmooth x"); Same(p.Y, s[3].GetDouble(), $"{at} sampleSmooth y"); Same(p.H, s[4].GetDouble(), $"{at} sampleSmooth h");
    }
    var imp = ReplayCameras.GoalImpact(clip); var ie = c.GetProperty("impact");
    if (ie.ValueKind == JsonValueKind.Null) { if (imp != null) throw new Exception($"{at} goalImpact: unexpected {imp}"); checks++; }
    else
    {
        if (imp is not { } m) throw new Exception($"{at} goalImpact missing");
        Same(m.T, ie[0].GetDouble(), at + " impact t"); Same(m.X, ie[1].GetDouble(), at + " impact x"); Same(m.Y, ie[2].GetDouble(), at + " impact y"); Same(m.H, ie[3].GetDouble(), at + " impact h");
    }
}
Console.WriteLine($"ReplayCameras matches the original replay cameras: {checks} checks.");
