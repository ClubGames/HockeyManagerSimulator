using System.Text.Json;
using HockeyManagerSimulator.UI;

using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
int checks = 0;
void Same(double a, double b, string what) { if (!(Math.Abs(a - b) <= 1e-7 * Math.Max(1, Math.Abs(b)))) throw new Exception($"{what}: {a} != {b}"); checks++; }
double[] Arr(JsonElement e) => e.EnumerateArray().Select(x => x.GetDouble()).ToArray();
double[] PoseArr(MatchIntro.Pose p) => new[] { p.X, p.Y, p.Z, p.Heading, p.Speed, p.Visible ? 1 : 0, p.Wave, p.Sit ? 1 : 0, p.Shake, p.Walk, p.Idle, p.Look, p.Tap, p.Still, p.Stop,
    p.Vault != null ? 1 : 0, p.Vault?.U ?? 0, p.Vault?.Lead ?? 0, p.Vault?.From ?? 0, p.Vault?.To ?? 0, p.Vault?.X ?? 0, p.Vault?.Z ?? 0 };
string[] PoseNames = { "x", "y", "z", "heading", "speed", "visible", "wave", "sit", "shake", "walk", "idle", "look", "tap", "still", "stop", "vault", "vault.u", "vault.lead", "vault.from", "vault.to", "vault.x", "vault.z" };
// headings compare as angles (the same direction one turn apart is the same)
void SameAngle(double a, double b, string what) { double d = Math.IEEERemainder(a - b, Math.PI * 2); if (!(Math.Abs(d) <= 1e-7)) throw new Exception($"{what}: {a} != {b}"); checks++; }
// (this rink's officials' door is further out than the original's: the original's for the comparison)
MatchIntro.OfficialsDoorX = doc.RootElement.GetProperty("officialsDoorX").GetDouble();
int ci = 0;
foreach (var c in doc.RootElement.GetProperty("cases").EnumerateArray())
{
    var skaters = new List<MatchIntro.Skater>();
    foreach (var s in c.GetProperty("skaters").EnumerateArray())
    {
        MatchIntro.Seat? seat = s.TryGetProperty("seat", out var se) && se.ValueKind == JsonValueKind.Object
            ? new MatchIntro.Seat(se.GetProperty("x").GetDouble(), se.GetProperty("y").GetDouble(), se.GetProperty("z").GetDouble(), se.GetProperty("heading").GetDouble()) : null;
        skaters.Add(new MatchIntro.Skater(s.GetProperty("id").GetString()!, s.GetProperty("side").GetInt32(), s.GetProperty("goalie").GetBoolean(), s.GetProperty("start").GetBoolean(),
            s.GetProperty("x").GetDouble(), s.GetProperty("z").GetDouble(), seat, s.TryGetProperty("captain", out var cp) && cp.GetBoolean(), s.TryGetProperty("rating", out var r) ? r.GetDouble() : 0));
    }
    var places = c.GetProperty("places").EnumerateArray().Select(p => new MatchIntro.P2(p.GetProperty("x").GetDouble(), p.GetProperty("z").GetDouble())).ToList();
    var plan = MatchIntro.PlanIntro(skaters); var T = plan.T;
    var times = Arr(c.GetProperty("times")); double[] got = { T.Officials, T.Away, T.Home, T.Lineup, T.Anthem, T.Posts, T.Hands, T.Present, T.Settle, T.Length };
    for (int i = 0; i < times.Length; i++) Same(got[i], times[i], $"case {ci} phase {i}");
    var shots = c.GetProperty("shots").EnumerateArray().ToList();
    if (shots.Count != plan.Shots.Count) throw new Exception($"case {ci}: {plan.Shots.Count} close-ups, expected {shots.Count}");
    for (int i = 0; i < shots.Count; i++)
    {
        var e = shots[i]; var s = plan.Shots[i];
        if (s.Id != e[0].GetString() || s.Side != e[1].GetInt32() || s.Kind != e[2].GetString()) throw new Exception($"case {ci} close-up {i}: {s.Id} {s.Kind}");
        Same(s.T0, e[3].GetDouble(), $"case {ci} close-up {i} t0"); Same(s.T1, e[4].GetDouble(), $"case {ci} close-up {i} t1");
    }
    foreach (var smp in c.GetProperty("samples").EnumerateArray())
    {
        double t = smp.GetProperty("t").GetDouble(); string at = $"case {ci} t={t:0.###}";
        var poses = MatchIntro.Poses(plan, t);
        var expected = smp.GetProperty("poses");
        foreach (var e in expected.EnumerateObject())
        {
            if (!poses.TryGetValue(e.Name, out var p)) throw new Exception($"{at}: no pose for {e.Name}");
            var a = PoseArr(p); var b = Arr(e.Value);
            for (int i = 0; i < b.Length; i++) { if (i == 3) SameAngle(a[i], b[i], $"{at} {e.Name} heading"); else Same(a[i], b[i], $"{at} {e.Name} {PoseNames[i]}"); }
        }
        if (poses.Count != expected.EnumerateObject().Count()) throw new Exception($"{at}: {poses.Count} poses");
        var off = MatchIntro.Officials(plan, t, places); var eo = smp.GetProperty("officials").EnumerateArray().ToList();
        for (int i = 0; i < eo.Count; i++)
        {
            var a = PoseArr(off[i].Pose).Append(off[i].Shaking ? 1 : 0).ToArray(); var b = Arr(eo[i]);
            for (int k = 0; k < b.Length; k++) { if (k == 3) SameAngle(a[k], b[k], $"{at} official {i} heading"); else Same(a[k], b[k], $"{at} official {i} [{k}]"); }
        }
        var co = MatchIntro.Coaches(plan, t); var ec = smp.GetProperty("coaches").EnumerateArray().ToList();
        if (co.Count != ec.Count) throw new Exception($"{at}: {co.Count} coaches");
        for (int i = 0; i < ec.Count; i++)
        {
            var x = co[i]; var b = Arr(ec[i]); double[] a = { x.Side, x.I, x.X, x.Z, x.Heading, x.Speed, x.Visible ? 1 : 0 };
            for (int k = 0; k < b.Length; k++) { if (k == 4) SameAngle(a[k], b[k], $"{at} coach {i} heading"); else Same(a[k], b[k], $"{at} coach {i} [{k}]"); }
        }
        var sh = MatchIntro.Show(plan, t, poses); var es = Arr(smp.GetProperty("show")); double[] sa = { sh.Level, sh.Team, sh.Focus.X, sh.Focus.Z, sh.Burst };
        for (int k = 0; k < es.Length; k++) Same(sa[k], es[k], $"{at} show [{k}]");
        var cam = MatchIntro.Camera(plan, t, poses); var ek = Arr(smp.GetProperty("camera")); double[] ca = { cam.Pos.X, cam.Pos.Y, cam.Pos.Z, cam.Look.X, cam.Look.Y, cam.Look.Z, cam.Fov };
        for (int k = 0; k < ek.Length; k++) Same(ca[k], ek[k], $"{at} camera [{k}]");
        string ch = MatchIntro.Chapter(plan, t); if (ch != smp.GetProperty("chapter").GetString()) throw new Exception($"{at}: chapter {ch}");
        var shot = MatchIntro.ShotAt(plan, t); var esh = smp.GetProperty("shot");
        if ((shot?.Id) != (esh.ValueKind == JsonValueKind.Null ? null : esh.GetString())) throw new Exception($"{at}: close-up {shot?.Id}");
        checks += 2;
    }
    ci++;
}
MatchIntro.OfficialsDoorX = 7.3; MatchIntro.SelfTest();
Console.WriteLine($"MatchIntro matches matchIntro.ts: {checks} checks.");
