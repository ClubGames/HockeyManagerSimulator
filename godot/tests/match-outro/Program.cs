using System.Text.Json;
using HockeyManagerSimulator.UI;

using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
int checks = 0;
void Same(double a, double b, string what) { if (!(Math.Abs(a - b) <= 1e-7 * Math.Max(1, Math.Abs(b)))) throw new Exception($"{what}: {a} != {b}"); checks++; }
// NaN (a phase the scene does not have) and Infinity (the last Cup holder's end) come as null
double Num(JsonElement e) => e.ValueKind == JsonValueKind.Null ? double.NaN : e.GetDouble();
void SameN(double a, JsonElement b, string what) { if (b.ValueKind == JsonValueKind.Null) { if (double.IsFinite(a)) throw new Exception($"{what}: {a} != NaN"); checks++; } else Same(a, b.GetDouble(), what); }
string? Str(JsonElement e) => e.ValueKind == JsonValueKind.Null ? null : e.GetString();
void SameS(string? a, JsonElement b, string what) { if (a != Str(b)) throw new Exception($"{what}: «{a}» != «{Str(b)}»"); checks++; }
double[] Arr(JsonElement e) => e.EnumerateArray().Select(Num).ToArray();
double[] PoseArr(MatchOutro.Pose p) => new[] { p.X, p.Y, p.Z, p.Heading, p.Speed, p.Visible ? 1 : 0, p.Walk, p.Sit ? 1 : 0, p.Cheer, p.Pump, p.Shake, p.Kneel, p.Slump, p.Trophy, p.NoStick ? 1 : 0 };
string[] PoseNames = { "x", "y", "z", "heading", "speed", "visible", "walk", "sit", "cheer", "pump", "shake", "kneel", "slump", "trophy", "noStick" };
// headings compare as angles (the same direction one turn apart is the same)
void SameAngle(double a, double b, string what) { double d = Math.IEEERemainder(a - b, Math.PI * 2); if (!(Math.Abs(d) <= 1e-7)) throw new Exception($"{what}: {a} != {b}"); checks++; }
int[]? Pair(JsonElement o, string name) => o.TryGetProperty(name, out var e) && e.ValueKind == JsonValueKind.Array ? e.EnumerateArray().Select(x => x.GetInt32()).ToArray() : null;
string? Opt(JsonElement o, string name) => o.TryGetProperty(name, out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
// (this rink's officials' door is further out than the original's: the original's for the comparison)
MatchIntro.OfficialsDoorX = doc.RootElement.GetProperty("officialsDoorX").GetDouble();
int ci = 0;
foreach (var c in doc.RootElement.GetProperty("cases").EnumerateArray())
{
    var sp = c.GetProperty("spec");
    var spec = new MatchOutro.Spec(sp.GetProperty("winner").GetInt32(), sp.GetProperty("kind").GetString()!, Pair(sp, "score")!, Opt(sp, "end"), Opt(sp, "star"), Pair(sp, "series"), Opt(sp, "cup"), Opt(sp, "season"));
    var skaters = new List<MatchOutro.Skater>();
    foreach (var s in c.GetProperty("skaters").EnumerateArray())
        skaters.Add(new MatchOutro.Skater(s.GetProperty("id").GetString()!, s.GetProperty("side").GetInt32(), s.GetProperty("goalie").GetBoolean(), s.GetProperty("x").GetDouble(), s.GetProperty("z").GetDouble(),
            s.TryGetProperty("heading", out var h) ? h.GetDouble() : null, s.GetProperty("onIce").GetBoolean(), s.TryGetProperty("starter", out var st) && st.GetBoolean(),
            s.TryGetProperty("captain", out var cp) && cp.GetBoolean(), s.TryGetProperty("rating", out var r) ? r.GetDouble() : 0));
    var nets = Arr(c.GetProperty("nets"));
    var places = c.GetProperty("places").EnumerateArray().Select(p => new MatchOutro.P2(p.GetProperty("x").GetDouble(), p.GetProperty("z").GetDouble())).ToList();
    var plan = MatchOutro.PlanOutro(spec, skaters, nets); var T = plan.T;
    string sc = $"case {ci} ({spec.Kind}, winner {spec.Winner}{(spec.End != null ? ", " + spec.End : "")})";
    var times = c.GetProperty("times").EnumerateArray().ToList(); double[] got = { T.Mob, T.Shake, T.Salute, T.Star, T.Exit, T.Setup, T.Lift, T.Lap, T.Photo, T.Length };
    string[] tn = { "mob", "shake", "salute", "star", "exit", "setup", "lift", "lap", "photo", "length" };
    for (int i = 0; i < times.Count; i++) SameN(got[i], times[i], $"{sc} t.{tn[i]}");
    var shots = c.GetProperty("shots").EnumerateArray().ToList();
    if (shots.Count != plan.Shots.Count) throw new Exception($"{sc}: {plan.Shots.Count} shots, expected {shots.Count} ({string.Join(",", plan.Shots.Select(s => s.Kind))} / {string.Join(",", shots.Select(s => s[0].GetString()))})");
    for (int i = 0; i < shots.Count; i++)
    {
        var e = shots[i]; var s = plan.Shots[i];
        SameS(s.Kind, e[0], $"{sc} shot {i} kind"); SameS(s.Id, e[1], $"{sc} shot {i} id"); Same(s.T0, e[2].GetDouble(), $"{sc} shot {i} t0"); Same(s.T1, e[3].GetDouble(), $"{sc} shot {i} t1");
    }
    var chapters = c.GetProperty("chapters").EnumerateArray().ToList();
    if (chapters.Count != plan.Chapters.Count) throw new Exception($"{sc}: {plan.Chapters.Count} chapters, expected {chapters.Count} ({string.Join(" | ", plan.Chapters.Select(x => x.Title))})");
    for (int i = 0; i < chapters.Count; i++)
    {
        var e = chapters[i]; var x = plan.Chapters[i];
        Same(x.T0, e[0].GetDouble(), $"{sc} chapter {i} t0"); SameS(x.Title, e[1], $"{sc} chapter {i} title"); SameS(x.Who, e[2], $"{sc} chapter {i} who"); SameS(x.Sub, e[3], $"{sc} chapter {i} sub");
    }
    var holders = c.GetProperty("holders").EnumerateArray().ToList();
    if (holders.Count != plan.Holders.Count) throw new Exception($"{sc}: {plan.Holders.Count} Cup holders, expected {holders.Count}");
    for (int i = 0; i < holders.Count; i++) { SameS(plan.Holders[i].Id, holders[i][0], $"{sc} holder {i}"); Same(plan.Holders[i].T0, holders[i][1].GetDouble(), $"{sc} holder {i} t0"); SameN(plan.Holders[i].T1, holders[i][2], $"{sc} holder {i} t1"); }
    var throws = c.GetProperty("throws").EnumerateArray().ToList();
    if (throws.Count != plan.Throws.Count) throw new Exception($"{sc}: {plan.Throws.Count} throws, expected {throws.Count}");
    for (int i = 0; i < throws.Count; i++) { SameS(plan.Throws[i].Id, throws[i][0], $"{sc} throw {i}"); Same(plan.Throws[i].T, throws[i][1].GetDouble(), $"{sc} throw {i} t"); Same(plan.Throws[i].Seed, throws[i][2].GetDouble(), $"{sc} throw {i} seed"); }
    var line = c.GetProperty("line");
    if ((line.ValueKind == JsonValueKind.Null) != (plan.Line == null)) throw new Exception($"{sc}: handshake line {(plan.Line == null ? "missing" : "unexpected")}");
    if (plan.Line is MatchOutro.Line ln)
    {
        Same(ln.T0, line.GetProperty("t0").GetDouble(), $"{sc} line t0"); Same(ln.T1, line.GetProperty("t1").GetDouble(), $"{sc} line t1");
        Same(ln.V, line.GetProperty("v").GetDouble(), $"{sc} line v"); Same(ln.Gap, line.GetProperty("gap").GetDouble(), $"{sc} line gap");
        for (int sd = 0; sd < 2; sd++)
        {
            var files = line.GetProperty("files")[sd].EnumerateArray().Select(x => x.GetString()).ToArray();
            if (!files.SequenceEqual(ln.Files[sd])) throw new Exception($"{sc} line file {sd}: {string.Join(",", ln.Files[sd])} != {string.Join(",", files)}");
            Same(ln.Z[sd], line.GetProperty("z")[sd].GetDouble(), $"{sc} line z{sd}"); Same(ln.X0[sd], line.GetProperty("x0")[sd].GetDouble(), $"{sc} line x0 {sd}");
        }
    }
    foreach (var smp in c.GetProperty("samples").EnumerateArray())
    {
        double t = smp.GetProperty("t").GetDouble(); string at = $"{sc} t={t:0.###}";
        var poses = MatchOutro.Poses(plan, t);
        var expected = smp.GetProperty("poses");
        foreach (var e in expected.EnumerateObject())
        {
            if (!poses.TryGetValue(e.Name, out var p)) throw new Exception($"{at}: no pose for {e.Name}");
            var a = PoseArr(p); var b = Arr(e.Value);
            for (int i = 0; i < b.Length; i++) { if (i == 3) SameAngle(a[i], b[i], $"{at} {e.Name} heading"); else Same(a[i], b[i], $"{at} {e.Name} {PoseNames[i]}"); }
        }
        if (poses.Count != expected.EnumerateObject().Count()) throw new Exception($"{at}: {poses.Count} poses");
        var cup = MatchOutro.CupAt(plan, t); var ec = smp.GetProperty("cup");
        SameS(cup.Holder, ec[0], $"{at} Cup holder"); Same(cup.OnTable ? 1 : 0, ec[1].GetDouble(), $"{at} Cup on the table"); Same(cup.Table, ec[2].GetDouble(), $"{at} table"); Same(cup.Carpet, ec[3].GetDouble(), $"{at} carpet");
        var sh = MatchOutro.ShowAt(plan, t); var es = Arr(smp.GetProperty("show")); double[] sa = { sh.Level, sh.Burst, sh.Confetti, sh.Flashes };
        for (int k = 0; k < es.Length; k++) Same(sa[k], es[k], $"{at} show [{k}]");
        var off = MatchOutro.Officials(plan, t, places); var eo = smp.GetProperty("officials").EnumerateArray().ToList();
        if (off.Count != eo.Count) throw new Exception($"{at}: {off.Count} officials");
        for (int i = 0; i < eo.Count; i++)
        {
            var o = off[i]; double[] a = { o.X, o.Z, o.Heading, o.Speed, o.Visible ? 1 : 0, o.Walk }; var b = Arr(eo[i]);
            for (int k = 0; k < b.Length; k++) { if (k == 2) SameAngle(a[k], b[k], $"{at} official {i} heading"); else Same(a[k], b[k], $"{at} official {i} [{k}]"); }
        }
        var ch = MatchOutro.ChapterAt(plan, t); var ech = smp.GetProperty("chapter");
        Same(ch.T0, ech[0].GetDouble(), $"{at} chapter t0"); SameS(ch.Title, ech[1], $"{at} chapter"); SameS(ch.Who, ech[2], $"{at} chapter who"); SameS(ch.Sub, ech[3], $"{at} chapter sub");
        var shot = MatchOutro.ShotAt(plan, t); var esh = smp.GetProperty("shot");
        SameS(shot.Kind, esh[0], $"{at} shot"); SameS(shot.Id, esh[1], $"{at} shot id"); Same(shot.T0, esh[2].GetDouble(), $"{at} shot t0");
        var cam = MatchOutro.Camera(plan, t, poses); var ek = Arr(smp.GetProperty("camera")); double[] ca = { cam.Pos.X, cam.Pos.Y, cam.Pos.Z, cam.Look.X, cam.Look.Y, cam.Look.Z, cam.Fov };
        for (int k = 0; k < ek.Length; k++) Same(ca[k], ek[k], $"{at} camera [{k}]");
    }
    ci++;
}
MatchIntro.OfficialsDoorX = 7.3; Console.WriteLine(MatchOutro.SelfTest());
Console.WriteLine($"MatchOutro matches matchOutro.ts: {checks} checks.");
