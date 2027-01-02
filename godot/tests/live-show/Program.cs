using System.Text.Json;
using HockeyManagerSimulator.Game;

void FaceoffRegression()
{
    var faceoff = new LiveShow.FaceoffCameraSequence();
    faceoff.Update(0, true); if (faceoff.Active) throw new Exception("stoppage started too early");
    faceoff.Update(1, true); if (faceoff.Active) throw new Exception("delay was not applied");
    faceoff.Update(1.1, true); if (!faceoff.Active || !faceoff.Started) throw new Exception("delayed camera did not start");
    if (faceoff.Descent != 0) throw new Exception("descent start");
    faceoff.Update(2.7, true);
    if (Math.Abs(faceoff.Descent - .5) > 1e-9) throw new Exception("descent midpoint");
    faceoff.Update(2.7, true);
    if (Math.Abs(faceoff.Descent - .5) > 1e-9) throw new Exception("pause advanced descent");
    faceoff.Update(4.3, true);
    if (Math.Abs(faceoff.Descent - 1) > 1e-9) throw new Exception("descent end");
    faceoff.Update(4.3, false); if (!faceoff.Active || faceoff.HandoverProgress != 0) throw new Exception("handover start");
    faceoff.Update(4.85, false);
    if (Math.Abs(faceoff.HandoverProgress - .5) > 1e-9) throw new Exception("handover midpoint");
    faceoff.Update(5.4, false); if (faceoff.Active) throw new Exception("handover did not finish");
    var introSequence = new LiveShow.FaceoffCameraSequence();
    introSequence.Request(LiveShow.FaceoffCameraSequence.Descend);
    introSequence.Update(10, true); if (!introSequence.Active || !introSequence.Started || introSequence.Descent != 1) throw new Exception("intro request");
    introSequence.Update(10, false); if (introSequence.HandoverProgress != 0) throw new Exception("intro handover missing");
    introSequence.Update(11.1, false); if (introSequence.Active) throw new Exception("intro handover did not finish");
    var nextStop = new LiveShow.FaceoffCameraSequence();
    nextStop.Update(0, true); nextStop.Update(1.1, true); if (!nextStop.Active) throw new Exception("first stop missing");
    nextStop.Update(2, false); nextStop.Update(2, true); if (nextStop.Active) throw new Exception("new stop started immediately");
    nextStop.Update(3.1, true); if (!nextStop.Active) throw new Exception("new stop did not start after delay");
    nextStop.Update(2, true); if (nextStop.Active) throw new Exception("backward seek retained camera");
    var consumedRequest = new LiveShow.FaceoffCameraSequence();
    consumedRequest.Request(); consumedRequest.Update(0, false); if (consumedRequest.Active) throw new Exception("request started without stoppage");
    consumedRequest.Update(1, true); consumedRequest.Update(2.1, true); if (!consumedRequest.Active) throw new Exception("later stop did not start");
    Console.WriteLine("Face-off sequence regression passed.");
}
if(args.Length==0) { FaceoffRegression(); return; }
using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
var root = doc.RootElement;
int checks = 0;
void Same(double a, double b, string what) { if (!(Math.Abs(a - b) <= 1e-9 * Math.Max(1, Math.Abs(b)))) throw new Exception($"{what}: {a} != {b}"); checks++; }
void Eq(string? a, string? b, string what) { if (a != b) throw new Exception($"{what}: {a ?? "null"} != {b ?? "null"}"); checks++; }
double? Opt(JsonElement e) => e.ValueKind == JsonValueKind.Null ? null : e.GetDouble();
void Pose(LiveCameras.Pose p, JsonElement row, int at, string what)
{
    double[] got = { p.Pos.X, p.Pos.Y, p.Pos.Z, p.Look.X, p.Look.Y, p.Look.Z, p.Fov };
    for (int i = 0; i < 7; i++) Same(got[i], row[at + i].GetDouble(), $"{what} [{i}]");
}
var c = root.GetProperty("consts");
double[] mine = { LiveShow.GoalCelebrate, LiveShow.GoalBefore, LiveShow.GoalAfter, LiveShow.SlowBefore, LiveShow.SlowAfter, LiveShow.SlowRate, LiveShow.MomentGap, LiveShow.NetX };
for (int i = 0; i < mine.Length; i++) Same(mine[i], c[i].GetDouble(), "constant " + i);
var g = LiveShow.GoalReplay(100, -LiveShow.NetX, "ГОЛ!", "a1"); var ge = root.GetProperty("goal");
Same(g.From, ge[0].GetDouble(), "goal from"); Same(g.To, ge[1].GetDouble(), "goal to"); Same(g.Key, ge[2].GetDouble(), "goal key"); Same(g.NetX!.Value, ge[3].GetDouble(), "goal net");
foreach (var s in root.GetProperty("specs").EnumerateArray())
{
    var spec = new LiveShow.Spec(s.GetProperty("kind").GetString()!, s.GetProperty("from").GetDouble(), s.GetProperty("to").GetDouble(), s.GetProperty("key").GetDouble(), Opt(s.GetProperty("netX")), "x", null);
    Same(LiveShow.Length(spec), s.GetProperty("len").GetDouble(), "replayLength");
    foreach (var t in s.GetProperty("taus").EnumerateArray()) Same(LiveShow.Tau(spec, t[0].GetDouble()), t[1].GetDouble(), "replayTau");
    foreach (var k in s.GetProperty("cams").EnumerateArray())
    {
        double vt = k[0].GetDouble(), fx = k[1].GetDouble(), fz = k[2].GetDouble();
        Eq(LiveShow.Angle(spec, vt), k[3].GetString(), "replayAngle");
        Pose(LiveShow.Camera(spec, vt, fx, fz), k, 4, "replayCamera");
    }
}
foreach (var k in root.GetProperty("celebrate").EnumerateArray()) Pose(LiveShow.Celebrate(k[0].GetDouble(), k[1].GetDouble(), k[2].GetDouble()), k, 3, "celebrateCamera");
foreach (var p in root.GetProperty("picks").EnumerateArray())
{
    var plays = p.GetProperty("plays").EnumerateArray().Select(x => new LiveShow.Play(x.GetProperty("tau").GetDouble(), x.GetProperty("kind").GetString()!, x.GetProperty("text").GetString()!, x.TryGetProperty("player", out var pl) ? pl.GetString() : null)).ToList();
    var scores = p.GetProperty("scores").EnumerateArray().ToList();
    for (int i = 0; i < plays.Count; i++)
    {
        var s = LiveShow.Score(plays[i]);
        if (scores[i].ValueKind == JsonValueKind.Null) { if (s != null) throw new Exception("momentScore: unexpected " + plays[i].Text); checks++; }
        else { Eq(s?.Kind, scores[i][0].GetString(), "momentScore kind " + plays[i].Text); Same(s!.Value.Score, scores[i][1].GetDouble(), "momentScore"); }
    }
    var m = LiveShow.Pick(plays, p.GetProperty("from").GetDouble(), p.GetProperty("to").GetDouble());
    var e = p.GetProperty("pick");
    if (e.ValueKind == JsonValueKind.Null) { if (m != null) throw new Exception("pickMoment: unexpected pick " + m.Play.Text); checks++; continue; }
    if (m == null) throw new Exception("pickMoment: missing pick " + e);
    Same(m.Play.Tau, e.GetProperty("tau").GetDouble(), "pick tau"); Eq(m.Kind, e.GetProperty("kind").GetString(), "pick kind"); Same(m.Score, e.GetProperty("score").GetDouble(), "pick score"); Eq(m.Play.Text, e.GetProperty("text").GetString(), "pick text");
    var r = LiveShow.MomentReplay(m, p.GetProperty("netX").GetDouble(), p.GetProperty("limit").GetDouble()); var re = p.GetProperty("replay");
    Eq(r.Kind, re[0].GetString(), "momentReplay kind"); Same(r.From, re[1].GetDouble(), "momentReplay from"); Same(r.To, re[2].GetDouble(), "momentReplay to"); Same(r.Key, re[3].GetDouble(), "momentReplay key");
    if (re[4].ValueKind == JsonValueKind.Null) { if (r.NetX != null) throw new Exception("momentReplay netX"); } else Same(r.NetX!.Value, re[4].GetDouble(), "momentReplay netX");
    Eq(r.Player, re[5].ValueKind == JsonValueKind.Null ? null : re[5].GetString(), "momentReplay player");
}
Console.WriteLine($"LiveShow matches liveShow.ts: {checks} checks.");
