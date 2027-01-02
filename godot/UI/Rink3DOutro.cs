using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The scene after the final siren (LiveScene3D beginOutro / poseOutro with matchOutro.ts, here MatchOutro): everybody
/// from where the last frame has him (the men on the ice, the benches, the penalty boxes), the officials off through
/// their door, the props (the Cup, its table and carpet, confetti, the thrown sticks and gloves), the show, the
/// broadcast's camera. When it is over (or skipped) the picture stays on its last moment.
/// </summary>
internal partial class Rink3DView
{
    private MatchOutro.Plan? _outro; private double _outroT; private bool _outroOver;
    private OutroProps? _outroProps;
    private readonly List<MatchOutro.P2> _outroCrew = new();
    internal bool OutroActive => _outro != null && !_outroOver;
    internal bool OutroShown => _outro != null;
    internal double OutroTime => _outroT;
    internal MatchOutro.Plan? OutroPlan => _outro;
    internal MatchOutro.Chapter? OutroChapter => _outro != null ? MatchOutro.ChapterAt(_outro, _outroT) : null;
    internal MatchOutro.Shot? OutroShot => _outro != null ? MatchOutro.ShotAt(_outro, _outroT) : null;
    /// <summary>Held (a pause, a window over the match): the scene stands still.</summary>
    internal bool OutroHold { get; set; }
    /// <summary>The scene is over (played out or skipped).</summary>
    internal event Action? OutroEnded;

    /// <summary>
    /// Starts the scene: `spec` the kernel's outroSpec (winner, kind, score, end, star, series, cup, season); `roster` the
    /// dressed players (IntroRoster: the ones who have not been on the ice sit on their benches too); `flipped` the teams
    /// have switched ends (the home side defends +x). False when there is nothing to show.
    /// </summary>
    internal bool BeginOutro(JsonObject? spec, JsonObject? roster, bool flipped)
    {
        if (_world == null || _frame == null || spec == null) return false;
        if (_intro != null) EndIntro();
        ResetFaceoffCamera();
        static string? S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var t) && t.Length > 0 ? t : null;
        static int[]? Pair(JsonNode? n) => n is JsonArray a && a.Count == 2 ? new[] { (int)D(a[0]), (int)D(a[1]) } : null;
        var sp = new MatchOutro.Spec(D(spec["winner"]) == 1 ? 1 : 0, S(spec["kind"]) is "series" or "cup" ? S(spec["kind"])! : "win", Pair(spec["score"]) ?? new[] { 0, 0 },
            S(spec["end"]), S(spec["star"]), Pair(spec["series"]), S(spec["cup"]), S(spec["season"]));
        var caps = roster?["captains"] as JsonArray;
        string? Captain(int side) => caps != null && caps.Count > side ? S(caps[side]) : null;
        var ratings = new Dictionary<string, double>();
        if (roster?["roster"] is JsonArray rl) foreach (var n in rl) if (n is JsonObject o && S(o["id"]) is string rid) ratings[rid] = D(o["rating"]);
        var list = new List<MatchOutro.Skater>(); var ids = new HashSet<string>();
        float HW = W / 2;
        // the men on the ice (and in the penalty boxes) as the last frame has them
        if (_frame["skaters"] is JsonArray frameSkaters)
            foreach (var n in frameSkaters)
            {
                if (n is not JsonObject o || o["pos"] is not JsonObject p || S(o["id"]) is not string id || !ids.Add(id)) continue;
                int side = o["side"]?.GetValue<int>() == 1 ? 1 : 0; bool goalie = o["goalie"]?.GetValue<bool>() == true;
                var fig = FigureFor(id, side, goalie);
                var w = LiveCameras.ToWorld(D(p["x"], 50), D(p["y"], 50), 0);
                bool box = o["box"]?.GetValue<bool>() == true;
                if (box) list.Add(new MatchOutro.Skater(id, side, goalie, w.X, HW - .8, -Math.PI / 2, true, Captain: Captain(side) == id, Rating: ratings.GetValueOrDefault(id)));
                else list.Add(new MatchOutro.Skater(id, side, goalie, w.X, w.Z, fig.Heading, true, Starter: goalie, Captain: Captain(side) == id, Rating: ratings.GetValueOrDefault(id)));
            }
        // the dressed men off the ice: from their bench seats (the ones who never played: the free seats, from the middle out)
        var taken = new HashSet<(int, int)>();
        foreach (var (id, slot) in _benchSlot) if (_figures.TryGetValue(id, out var f)) taken.Add((f.Side, slot));
        void Seat(string id, int side, bool goalie)
        {
            if (!ids.Add(id)) return;
            int slot;
            if (!_benchSlot.TryGetValue(id, out slot))
            {
                slot = -1;
                foreach (int cand in BenchSlotOrder) if (!taken.Contains((side, cand))) { slot = cand; break; }
                if (slot < 0) return;
                taken.Add((side, slot));
            }
            FigureFor(id, side, goalie);
            var at = BenchSeat(side, slot);
            list.Add(new MatchOutro.Skater(id, side, goalie, at.X, at.Z, Math.PI / 2 * (at.Z < 0 ? -1 : 1), false, Captain: Captain(side) == id, Rating: ratings.GetValueOrDefault(id)));
        }
        foreach (var (id, fig) in _figures.ToList()) if (_benchSlot.ContainsKey(id)) Seat(id, fig.Side, fig.Goalie);
        if (roster?["roster"] is JsonArray all)
            foreach (var n in all) if (n is JsonObject o && S(o["id"]) is string id) Seat(id, o["side"]?.GetValue<int>() == 1 ? 1 : 0, o["goalie"]?.GetValue<bool>() == true);
        if (!list.Any(s => s.Side == sp.Winner)) return false;
        // the net each team defended at the end (or as the goalies stand: after a shootout both played at the same end)
        double netX = RinkGeometry.Length / 2 - RinkGeometry.GoalLine;
        double[] nets = flipped ? new[] { netX, -netX } : new[] { -netX, netX };
        var inNet = new[] { sp.Winner, 1 - sp.Winner }.Select(sd => list.FirstOrDefault(x => x.Goalie && x.OnIce && x.Side == sd && Math.Abs(x.X) > netX - 6)).FirstOrDefault(x => x != null);
        if (inNet != null) { double own = Math.Sign(inNet.X) * netX; nets = inNet.Side == 0 ? new[] { own, -own } : new[] { -own, own }; }
        _outro = MatchOutro.PlanOutro(sp, list, nets); _outroT = 0; _outroOver = false;
        foreach (var (_, coach) in _coaches) coach.ResetMotion();
        foreach (var s in list) { var fig = _figures[s.Id]; fig.Seated = false; fig.Act = default; }
        EnsureCrew(); _outroCrew.Clear();
        for (int i = 0; i < 4; i++) _outroCrew.Add(new MatchOutro.P2(_crew.Crew[i].X, _crew.Crew[i].Z));
        // the props: the thrown sticks and gloves (the Cup) from where the men are at the siren
        var at0 = MatchOutro.Poses(_outro, 0); var throws = new List<OutroProps.Flying>();
        float Lx = (float)RinkGeometry.Length / 2;
        foreach (var th in _outro.Throws)
        {
            if (!at0.TryGetValue(th.Id, out var p)) continue;
            int sd = _outro.Skaters.First(x => x.Id == th.Id).Side; var color = _kits[sd == 1 ? 1 : 0].Jersey;
            double ang = th.Seed * Math.PI * 2, d = 2 + th.Seed * 3;
            var from = new Vector2((float)p.X, (float)p.Z);
            var to = new Vector2(Math.Clamp((float)(p.X + Math.Cos(ang) * d), -Lx + 2, Lx - 2), Math.Clamp((float)(p.Z + Math.Sin(ang) * d), -HW + 1.5f, HW - 1.5f));
            var g = new Vector2(Math.Clamp((float)(p.X - Math.Cos(ang) * d * .7), -Lx + 2, Lx - 2), Math.Clamp((float)(p.Z - Math.Sin(ang) * d * .7), -HW + 1.5f, HW - 1.5f));
            throws.Add(new OutroProps.Flying(th.T, from, to, th.Seed, false, color)); throws.Add(new OutroProps.Flying(th.T + .35, from, g, 1 - th.Seed, true, color));
        }
        _outroProps?.QueueFree();
        _outroProps = new OutroProps(_homeClub.Primary, _awayClub.Primary, throws, sp.Kind == "cup"); _world.AddChild(_outroProps);
        _show?.Dress(_homeClub.Primary, _awayClub.Primary);
        _puck.Visible = _trail.Visible = _puckShadow.Visible = _aim.Visible = false; _trailPts.Clear();
        OutroPose(0);
        return true;
    }
    /// <summary>Over (played out or skipped): the picture stays on its last moment.</summary>
    internal void EndOutro()
    {
        if (_outro is not MatchOutro.Plan plan || _outroOver) return;
        _outroT = plan.T.Length; OutroPose(1 / 30.0); _outroOver = true;
        OutroEnded?.Invoke();
    }
    /// <summary>Gone altogether (a new match on this view): the props away, the lights up, the frame's picture.</summary>
    internal void ClearOutro()
    {
        if (_outro == null) return;
        _outro = null; _outroOver = false; OutroHold = false; _outroProps?.QueueFree(); _outroProps = null;
        _show?.Update(0, 0, -1, Vector2.Zero, 0); Dim(0);
        foreach (var f in _figures.Values) { f.Act = default; f.Node.Visible = true; }
        if (_frame != null) Sync();
        _hasFocus = false; ApplyCamera(0, true);
    }
    /// <summary>Jumps to `t` s of the scene and poses it (the smokes and the review pictures).</summary>
    internal void SeekOutro(double t) { if (_outro == null) return; _outroOver = false; _outroT = Math.Clamp(t, 0, _outro.T.Length); OutroPose(1 / 30.0); }

    /// <summary>A frame of the scene; false when there is none (the normal picture goes on this frame).</summary>
    private bool OutroProcess(double dt)
    {
        if (_outro == null) return false;
        if (_outroOver) { if (_arena != null) { _arena.Tick(_outroT); _arena.View(_camera); } return true; }
        if (OutroHold) dt = 0;
        _outroT += dt;
        if (_outroT >= _outro.T.Length) { EndOutro(); return true; }
        OutroPose(dt);
        return true;
    }

    private void OutroPose(double dt)
    {
        if (_outro is not MatchOutro.Plan plan) return;
        double t = _outroT;
        var poses = MatchOutro.Poses(plan, t);
        foreach (var (id, p) in poses)
        {
            if (!_figures.TryGetValue(id, out var fig)) continue;
            fig.Node.Visible = p.Visible;
            if (!p.Visible) continue;
            fig.Seated = p.Sit;
            // (seated: on the bench floor, as the match seats them; the original's seat height is in its sit pose)
            fig.Place(new Vector3((float)p.X, p.Sit ? BenchFloor : (float)p.Y, (float)p.Z), Dir(p.Heading), 0, false, false);
            fig.Act = p.Sit ? new PlayerFigure3D.Action { Sit = true } : new PlayerFigure3D.Action
            {
                Cheer = (float)p.Cheer, Pump = (float)p.Pump, Shake = (float)p.Shake, Kneel = (float)p.Kneel, Slump = (float)p.Slump, Trophy = (float)p.Trophy, NoStick = p.NoStick,
                Walk = (float)p.Walk, Idle = p.Speed < .3 && p.Cheer == 0 && p.Trophy == 0 ? 1 : 0, T = (float)t, Seed = (float)MatchOutro.HashOf(id),
            };
            fig.Animate(dt, null, false, 0, false);
        }
        // the Cup: in the hands of whoever holds it (tilted back a little over his head), else on the table
        var cupNow = MatchOutro.CupAt(plan, t);
        if (_outroProps is OutroProps props)
        {
            props.Set(cupNow.Carpet, cupNow.Table);
            var cup = props.Cup;
            if (cupNow.Holder is string hid && poses.TryGetValue(hid, out var hp) && hp.Visible && _figures.TryGetValue(hid, out var holder))
            {
                var at = holder.Rig?.CupPoint() ?? new Vector3((float)hp.X, (float)(hp.Y + 1.2 + hp.Trophy * .8), (float)hp.Z);
                cup.Visible = true; cup.Position = new Vector3(at.X, Math.Max(at.Y, OutroProps.CupGrip), at.Z);
                cup.Rotation = new Vector3(0, (float)hp.Heading, hp.Trophy > .75 ? -.12f * (float)(hp.Trophy - .75) * 4 : 0);
            }
            else if (cupNow.OnTable) { cup.Visible = true; cup.Position = OutroProps.TableGrip; cup.Rotation = Vector3.Zero; }
            else cup.Visible = false;
            props.Throws(t);
            var show0 = MatchOutro.ShowAt(plan, t);
            props.Confetti(show0.Confetti, t);
        }
        // the officials off through their door (for the Cup: back by the table)
        EnsureCrew();
        var crew = MatchOutro.Officials(plan, t, _outroCrew);
        for (int i = 0; i < 4 && i < crew.Count; i++)
        {
            var p = crew[i]; var fig = _crewFigs[i]!;
            fig.Node.Visible = p.Visible; if (!p.Visible) continue;
            fig.Place(new Vector3((float)p.X, 0, (float)p.Z), Dir(p.Heading), 0, false, false);
            fig.Act = new PlayerFigure3D.Action { Walk = (float)p.Walk, T = (float)t };
            fig.Animate(dt, null, false, 0, false);
        }
        // the coaches: pleased or not over the first seconds, then standing
        foreach (var (team, coach) in _coaches)
        {
            var mood = t < 6 ? (team == plan.Spec.Winner ? CoachFigure.Mood.GoalFor : CoachFigure.Mood.GoalAgainst) : CoachFigure.Mood.Stop;
            coach.Update((float)t, (float)dt, new Vector2(0, 5), mood, (float)(t < 6 ? t : t - 6), 0, true);
        }
        _puck.Visible = _puckShadow.Visible = _trail.Visible = _aim.Visible = false;
        // the show and the lights
        var sh = MatchOutro.ShowAt(plan, t);
        _show?.Update((float)t, (float)sh.Level, plan.Spec.Winner, Vector2.Zero, (float)sh.Burst);
        Dim((float)sh.Level);
        // the broadcast's camera
        var cam = MatchOutro.Camera(plan, t, poses);
        _camera.Fov = (float)cam.Fov;
        var pos = new Vector3((float)cam.Pos.X, (float)cam.Pos.Y, (float)cam.Pos.Z); var look = new Vector3((float)cam.Look.X, (float)cam.Look.Y, (float)cam.Look.Z);
        _foLastPose = new LiveCameras.Pose(new(cam.Pos.X, cam.Pos.Y, cam.Pos.Z), new(cam.Look.X, cam.Look.Y, cam.Look.Z), cam.Fov);
        var up = CameraUp(pos, look);
        if (_camera.IsInsideTree() && pos.DistanceSquaredTo(look) > 1e-6f) _camera.LookAtFromPosition(pos, look, up);
        if (_arena != null) { _arena.Tick(t); _arena.View(_camera); }
    }

    /// <summary>
    /// Smoke: the scene for the real roster and the last frame in each kind (a win, a series, the Cup): the winners at
    /// their goalie, the losers gone, the handshake line, the Cup lifted, the confetti, everybody posed at the end.
    /// </summary>
    internal string OutroSmoke(JsonObject roster, bool flipped)
    {
        string self = MatchOutro.SelfTest();
        var notes = new List<string> { self };
        foreach (var kind in new[] { "win", "series", "cup" })
        {
            var spec = new JsonObject { ["winner"] = 0, ["kind"] = kind, ["score"] = new JsonArray(3, 2), ["series"] = kind == "win" ? null : new JsonArray(4, 2), ["cup"] = "Кубок Гагарина", ["season"] = "2026/27" };
            if (!BeginOutro(spec, roster, flipped) || _outro is not MatchOutro.Plan plan) throw new Exception("3D outro did not start: " + kind);
            var T = plan.T;
            SeekOutro(T.Mob - .5);
            var wGoalie = plan.Skaters.FirstOrDefault(s => s.Side == 0 && s.Goalie && s.OnIce);
            if (wGoalie != null && _figures[wGoalie.Id].Node.Visible != true) throw new Exception("3D outro: the winners' goalie is not in the picture");
            int atMob = plan.Skaters.Count(s => s.Side == 0 && _figures.TryGetValue(s.Id, out var f) && f.Node.Visible && f.World.Z > -W / 2 && Math.Abs(f.World.X - plan.Nets[0]) < 9);
            if (atMob < 2) throw new Exception($"3D outro {kind}: {atMob} winners at the goalie");
            if (kind != "win")
            {
                SeekOutro((plan.Line!.T0 + plan.Line.T1) / 2);
                int shaking = plan.Skaters.Count(s => _figures[s.Id].Act.Shake > .3f);
                if (shaking < 2) throw new Exception($"3D outro {kind}: {shaking} hands in the handshake line");
                if (OutroChapter?.Title != "Рукопожатия") throw new Exception("3D outro chapter: " + OutroChapter?.Title);
            }
            if (kind == "cup")
            {
                SeekOutro(T.Lift + 1.5);
                if (_outroProps?.Cup.Visible != true || _outroProps.Cup.Position.Y < 1.6f) throw new Exception($"3D outro: the Cup is not up ({_outroProps?.Cup.Position})");
                if ((_outroProps?.ConfettiShown ?? 0) < 100) throw new Exception("3D outro: no confetti");
                SeekOutro(T.Photo + 2);
                if (_outroProps?.Cup.Visible != true) throw new Exception("3D outro: no Cup in the photo");
            }
            else
            {
                SeekOutro(T.Salute + 1);
                int saluting = plan.Skaters.Count(s => s.Side == 0 && _figures[s.Id].Act.Cheer > .3f);
                if (saluting < 3) throw new Exception($"3D outro {kind}: {saluting} saluting");
            }
            SeekOutro(T.Length);
            int losers = plan.Skaters.Count(s => s.Side == 1 && _figures[s.Id].Node.Visible);
            if (kind != "cup" && losers > 2) throw new Exception($"3D outro {kind}: {losers} losers still out at the end");
            EndOutro();
            if (OutroActive || !OutroShown) throw new Exception("3D outro did not end on its last picture");
            notes.Add($"{kind}: {plan.Skaters.Count} men, {plan.Shots.Count} shots, {T.Length:0.0} s");
            ClearOutro();
        }
        if (_outro != null || _outroProps != null) throw new Exception("3D outro not cleared");
        return string.Join("; ", notes);
    }
}
