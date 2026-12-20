using System.Text.Json;
using HockeyManagerSimulator.Game;

using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
var root = doc.RootElement;
int checks = 0;
void Same(double a, double b, string what) { if (!(Math.Abs(a - b) <= 1e-9 * Math.Max(1, Math.Abs(b)))) throw new Exception($"{what}: {a} != {b}"); checks++; }
var modes = root.GetProperty("modes").EnumerateArray().Select(m => m.GetString()!).ToArray();
if (!modes.SequenceEqual(LiveCameras.Modes)) throw new Exception("Camera list differs: " + string.Join(",", modes));
Same(LiveCameras.ZoomMin, root.GetProperty("zoom")[0].GetDouble(), "zoom min"); Same(LiveCameras.ZoomMax, root.GetProperty("zoom")[1].GetDouble(), "zoom max");
foreach (var c in root.GetProperty("cases").EnumerateArray())
{
    string mode = c.GetProperty("mode").GetString()!;
    var p = LiveCameras.Of(mode, c.GetProperty("fx").GetDouble(), c.GetProperty("fz").GetDouble(), c.GetProperty("zoom").GetDouble(), c.GetProperty("aspect").GetDouble(), c.GetProperty("attack").GetInt32(), c.GetProperty("speed").GetDouble());
    var e = c.GetProperty("pose").EnumerateArray().Select(x => x.GetDouble()).ToArray();
    double[] got = { p.Pos.X, p.Pos.Y, p.Pos.Z, p.Look.X, p.Look.Y, p.Look.Z, p.Fov };
    for (int i = 0; i < 7; i++) Same(got[i], e[i], $"{mode} {c}: [{i}]");
}
foreach (var w in root.GetProperty("world").EnumerateArray())
{
    var v = LiveCameras.ToWorld(w.GetProperty("x").GetDouble(), w.GetProperty("y").GetDouble(), w.GetProperty("h").GetDouble());
    var e = w.GetProperty("w").EnumerateArray().Select(x => x.GetDouble()).ToArray();
    Same(v.X, e[0], "toWorld x"); Same(v.Y, e[1], "toWorld y"); Same(v.Z, e[2], "toWorld z");
}
Console.WriteLine($"LiveCameras matches liveCameraPose: {checks} checks.");
