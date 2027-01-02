using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The teams' entrance before the first period (LiveScene3D beginIntro / endIntro with matchIntro.ts, here MatchIntro):
/// the whole dressed roster out of the tunnels, the officials out of their corridor, the coaches to their benches, the
/// laser show over the darkened arena, the broadcast's camera; at the end everybody is where the opening faceoff has him,
/// the reserves on their bench seats, and the match's frames take over.
/// </summary>
internal partial class Rink3DView
{
    private MatchIntro.Plan? _intro; private double _introT;
    private readonly Dictionary<string, int> _introSlot = new();
    private readonly List<MatchIntro.P2> _introPlaces = new();
    private ArenaShow? _show; private Godot.Environment? _env; private readonly List<DirectionalLight3D> _lights = new();
    private readonly List<Vector3> _coachHome = new();
    private static readonly float[] LightBase = { .9f, .35f }; private const float AmbientBase = .5f, ExposureBase = 1.0f;
    internal bool IntroActive => _intro != null;
    internal double IntroTime => _introT;
    internal double IntroLength => _intro?.T.Length ?? 0;
    internal MatchIntro.Plan? IntroPlan => _intro;
    internal string IntroChapter => _intro != null ? MatchIntro.Chapter(_intro, _introT) : "";
    internal MatchIntro.Shot? IntroShot => _intro != null ? MatchIntro.ShotAt(_intro, _introT) : null;
    internal float ShowLevel => _show?.Level ?? 0;
    /// <summary>Held (a pause, a window over the match): the entrance stands still.</summary>
    internal bool IntroHold { get; set; }
    /// <summary>The entrance is over (played out or skipped): the match's frames take over.</summary>
    internal event Action? IntroEnded;

    /// <summary>
    /// Starts the entrance from the dressed players (InteractiveShootoutKernel.IntroRoster) and the current frame (the
    /// opening faceoff: who starts and where). False when there is nothing to show (no frame, no roster).
    /// </summary>
    internal bool BeginIntro(JsonObject? roster)
    {
        if (_world == null || _frame == null || roster?["roster"] is not JsonArray list) return false;
        static string? S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var t) && t.Length > 0 ? t : null;
        var starts = new Dictionary<string, (Vector3 W, int Side, bool Goalie)>();
        if (_frame["skaters"] is JsonArray frameSkaters)
            foreach (var n in frameSkaters)
            {
                if (n is not JsonObject o || o["pos"] is not JsonObject p || o["box"]?.GetValue<bool>() == true || S(o["id"]) is not string id) continue;
                var w = LiveCameras.ToWorld(D(p["x"], 50), D(p["y"], 50), 0);
                starts[id] = (new Vector3((float)w.X, 0, (float)w.Z), o["side"]?.GetValue<int>() == 1 ? 1 : 0, o["goalie"]?.GetValue<bool>() == true);
            }
        var caps = roster["captains"] as JsonArray;
        string? Captain(int side) => caps != null && caps.Count > side ? S(caps[side]) : null;
        var skaters = new List<MatchIntro.Skater>(); var seen = new HashSet<string>(); int[] next = { 0, 0 };
        _introSlot.Clear();
        void Add(string id, int side, bool goalie, double rating)
        {
            if (!seen.Add(id)) return;
            bool start = starts.TryGetValue(id, out var st);
            MatchIntro.Seat? seat = null;
            if (!start && next[side] < BenchSlots)
            {
                int slot = BenchSlotOrder[next[side]++]; var at = BenchSeat(side, slot);
                seat = new MatchIntro.Seat(at.X, at.Y, at.Z, -Math.PI / 2); _introSlot[id] = slot;
            }
            skaters.Add(new MatchIntro.Skater(id, side, goalie, start, start ? st.W.X : 0, start ? st.W.Z : 0, seat, Captain(side) == id, rating));
        }
        foreach (var n in list)
            if (n is JsonObject o && S(o["id"]) is string id) Add(id, o["side"]?.GetValue<int>() == 1 ? 1 : 0, o["goalie"]?.GetValue<bool>() == true, D(o["rating"]));
        // (a starter the roster does not list: he comes out with his team all the same)
        foreach (var (id, st) in starts) Add(id, st.Side, st.Goalie, 0);
        if (!skaters.Any(s => s.Start)) return false;
        _intro = MatchIntro.PlanIntro(skaters); _introT = 0;
        ResetFaceoffCamera();
        foreach (var (_, coach) in _coaches) coach.ResetMotion();
        foreach (var s in skaters) { var fig = FigureFor(s.Id, s.Side, s.Goalie); fig.Seated = false; fig.Act = default; }
        // the officials end the entrance where the faceoff has them
        EnsureCrew(); _introPlaces.Clear();
        for (int i = 0; i < 4; i++) _introPlaces.Add(new MatchIntro.P2(_crew.Crew[i].X, _crew.Crew[i].Z));
        _show?.Dress(_homeClub.Primary, _awayClub.Primary);
        _puck.Visible = _trail.Visible = _puckShadow.Visible = _aim.Visible = false; _trailPts.Clear(); _tracks?.Clear();
        IntroPose(0);
        return true;
    }
    /// <summary>Over: the reserves stay on their seats (as men who have been on the ice), the lights up, the doors shut, the frame's picture.</summary>
    internal void EndIntro()
    {
        if (_intro is not MatchIntro.Plan plan) return;
        _intro = null;
        foreach (var s in plan.Skaters)
            if (!s.Start && _introSlot.TryGetValue(s.Id, out int slot)) { _onIce.Add(s.Id); _benchSlot[s.Id] = slot; }
        _show?.Update(0, 0, -1, Vector2.Zero, 0); Dim(0); OpenDoors(0);
        for (int i = 0; i < _coaches.Count && i < _coachHome.Count; i++) { var c = _coaches[i].Coach; c.Visible = true; c.Position = _coachHome[i]; c.Rotation = Vector3.Zero; }
        foreach (var f in _figures.Values) f.Act = default;
        if (_frame != null) Sync();
        RequestFaceoff(FaceoffDescendSeconds);
        _hasFocus = false; ApplyCamera(0, true);
        IntroEnded?.Invoke();
    }
    /// <summary>Jumps to `t` s of the entrance and poses it (the smokes and the review pictures).</summary>
    internal void SeekIntro(double t) { if (_intro == null) return; _introT = Math.Clamp(t, 0, _intro.T.Length); IntroPose(1 / 30.0); }

    /// <summary>A frame of the entrance; false once it is over (the normal picture goes on this frame).</summary>
    private bool IntroProcess(double dt)
    {
        if (_intro == null) return false;
        if (IntroHold) dt = 0;
        _introT += dt;
        if (_introT >= _intro.T.Length) { EndIntro(); return false; }
        IntroPose(dt);
        return true;
    }

    private Figure FigureFor(string id, int side, bool goalie)
    {
        if (_figures.TryGetValue(id, out var fig)) return fig;
        fig = new Figure(_kits[side == 1 ? 1 : 0], _kits3d[side == 1 ? 1 : 0], goalie, _numbers.GetValueOrDefault(id, ""), _hands.GetValueOrDefault(id, 'L'))
        { Side = side };
        fig.Node.Name = "Skater_" + id.Replace("/", "_").Replace(":", "_");
        _world.AddChild(fig.Node); _figures[id] = fig;
        return fig;
    }
    private void EnsureCrew()
    {
        for (int i = 0; i < 4; i++)
        {
            if (_crewFigs[i] != null) continue;
            _crewFigs[i] = new Figure(new RinkPainter.Kit(Colors.White, Color.FromHtml("#111111"), Colors.Black, Colors.White), Kit3D.Official, false, "", official: true);
            _crewFigs[i]!.Node.Name = "Official" + i; _world.AddChild(_crewFigs[i]!.Node);
        }
    }
    /// <summary>The arena darkened for the show (0 normal … 1 dark).</summary>
    private void Dim(float level)
    {
        for (int i = 0; i < _lights.Count && i < LightBase.Length; i++) _lights[i].LightEnergy = LightBase[i] * (1 - .8f * level);
        if (_env != null) { _env.AmbientLightEnergy = AmbientBase * (1 - .62f * level); _env.TonemapExposure = ExposureBase * (1 - .42f * level); }
    }
    private static Vector2 Dir(double heading) => new(Mathf.Cos((float)heading), -Mathf.Sin((float)heading));

    private void IntroPose(double dt)
    {
        if (_intro is not MatchIntro.Plan plan) return;
        double t = _introT; var T = plan.T;
        var poses = MatchIntro.Poses(plan, t);
        foreach (var (id, p) in poses)
        {
            if (!_figures.TryGetValue(id, out var fig)) continue;
            fig.Node.Visible = p.Visible;
            if (!p.Visible) continue;
            float y = (float)p.Y;
            if (p.Vault is MatchIntro.Vault v)
            {
                // up onto the boards and down onto the bench floor (the body over the boards in the middle of the climb)
                float u = (float)MatchIntro.Clamp(v.U, 0, 1);
                y = (float)(v.From + (v.To - v.From) * MatchIntro.Smooth((u - .5) / .4)) + .62f * Mathf.Sin(Mathf.Pi * Math.Clamp((u - .08f) / .84f, 0, 1));
            }
            fig.Seated = p.Sit;
            fig.Place(new Vector3((float)p.X, y, (float)p.Z), Dir(p.Heading), 0, false, false, snap: true);
            fig.Act = new PlayerFigure3D.Action
            {
                Sit = p.Sit, Look = (float)p.Look, Wave = (float)p.Wave, Shake = (float)p.Shake, Walk = (float)p.Walk, Idle = (float)p.Idle,
                Tap = (float)p.Tap, Still = (float)p.Still, Stop = (float)p.Stop, T = (float)t, Seed = (float)MatchIntro.HashOf(id), Vault = p.Vault is MatchIntro.Vault vv ? (float)vv.U : null,
            };
            fig.Animate(dt, null, false, 0, false);
        }
        // the officials
        EnsureCrew();
        var crew = MatchIntro.Officials(plan, t, _introPlaces);
        for (int i = 0; i < 4 && i < crew.Count; i++)
        {
            var (p, shaking) = crew[i]; var fig = _crewFigs[i]!;
            fig.Node.Visible = p.Visible; if (!p.Visible) continue;
            fig.Place(new Vector3((float)p.X, 0, (float)p.Z), Dir(p.Heading), 0, false, false, snap: true);
            fig.Act = new PlayerFigure3D.Action { Gesture = shaking ? "shake" : null, GestureT = (float)t, Walk = (float)p.Walk, T = (float)t };
            fig.Animate(dt, null, false, 0, false);
        }
        // the coaches out of the tunnels after their players
        foreach (var c in MatchIntro.Coaches(plan, t))
        {
            var coach = _coaches.Where(x => x.Team == c.Side).Select(x => x.Coach).ElementAtOrDefault(c.I);
            if (coach == null) continue;
            coach.Visible = c.Visible; if (!c.Visible) continue;
            float bob = c.Speed > 0 ? .025f * Math.Abs(Mathf.Sin((float)t * 5.2f + c.I)) : 0;
            coach.Position = new Vector3((float)c.X, BenchFloor + bob, (float)c.Z); coach.Rotation = new Vector3(0, (float)c.Heading + Mathf.Pi / 2, 0);
            coach.Update((float)t, (float)dt, new Vector2(0, 5), CoachFigure.Mood.Play, 99, 0, true);
        }
        // the show and the lights, the doors (open while the teams and the officials come out)
        var sh = MatchIntro.Show(plan, t, poses);
        _show?.Update((float)t, (float)sh.Level, sh.Team, new Vector2((float)sh.Focus.X, (float)sh.Focus.Z), (float)sh.Burst);
        Dim((float)sh.Level);
        OpenDoors((float)(MatchIntro.Smooth(t / 1.2) * (1 - MatchIntro.Smooth((t - T.Anthem) / 1.5)) + MatchIntro.Smooth((t - T.Settle - 1) / 1) * (1 - MatchIntro.Smooth((t - T.Settle - 3.5) / 1))));
        // the broadcast's camera
        var cam = MatchIntro.Camera(plan, t, poses);
        _camera.Fov = (float)cam.Fov;
        var pos = new Vector3((float)cam.Pos.X, (float)cam.Pos.Y, (float)cam.Pos.Z); var look = new Vector3((float)cam.Look.X, (float)cam.Look.Y, (float)cam.Look.Z);
        _foLastPose = new LiveCameras.Pose(new(cam.Pos.X, cam.Pos.Y, cam.Pos.Z), new(cam.Look.X, cam.Look.Y, cam.Look.Z), cam.Fov);
        // Use the same continuous overhead convention as the live face-off camera.  In particular,
        // the intro ends on FaceoffCamera; a different fallback would roll the picture at handoff.
        var up = CameraUp(pos, look);
        if (_camera.IsInsideTree() && pos.DistanceSquaredTo(look) > 1e-6f) _camera.LookAtFromPosition(pos, look, up);
        if (_arena != null) { _arena.Tick(t); _arena.View(_camera); }
    }

    /// <summary>Smoke: the entrance of the real roster runs its chapters, everyone visible where he should be, and hands over to the frame.</summary>
    internal string IntroSmoke(JsonObject roster)
    {
        MatchIntro.SelfTest();
        if (!BeginIntro(roster) || _intro is not MatchIntro.Plan plan) throw new Exception("3D intro did not start");
        var T = plan.T; int dressed = plan.Skaters.Count;
        SeekIntro(T.Officials + 1.5);
        if (!_crewFigs.Any(f => f?.Node.Visible == true)) throw new Exception("3D intro: no official walking out");
        if (ShowLevel < .3f) throw new Exception("3D intro: the arena show is off");
        SeekIntro(T.Anthem + 1);
        int lined = plan.Teams.Sum(tm => tm.Lined.Count);
        int standing = plan.Teams.SelectMany(tm => tm.Lined).Count(s => _figures.TryGetValue(s.Id, out var f) && f.Node.Visible && Math.Abs(f.World.X) > 5);
        if (standing < lined) throw new Exception($"3D intro: {standing}/{lined} in line for the anthem");
        if (IntroChapter != "Гимн") throw new Exception("3D intro chapter: " + IntroChapter);
        int seated = plan.Skaters.Count(s => !s.Start && s.Seat != null && _figures.TryGetValue(s.Id, out var f) && f.Seated && Math.Abs(f.World.Z + (float)RinkGeometry.Width / 2 + 1.43f) < .05f);
        int seats = plan.Skaters.Count(s => !s.Start && s.Seat != null);
        if (seated < seats) throw new Exception($"3D intro: {seated}/{seats} reserves on the bench");
        if (plan.Shots.Count > 0) { SeekIntro(plan.Shots[0].T0 + .5); if (IntroShot == null) throw new Exception("3D intro: no close-up"); }
        SeekIntro(T.Length - .05);
        foreach (var s in plan.Skaters.Where(s => s.Start))
            if (!_figures.TryGetValue(s.Id, out var f) || f.World.DistanceTo(new Vector3((float)s.X, 0, (float)s.Z)) > .3f) throw new Exception("3D intro: starter off his spot " + s.Id);
        EndIntro();
        if (_intro != null || _show?.Visible == true || _doorsOpen > .01f) throw new Exception("3D intro did not hand over");
        int onBench = plan.Skaters.Count(s => !s.Start && s.Seat != null && _figures.TryGetValue(s.Id, out var f) && f.Node.Visible && f.Seated);
        if (onBench < seats) throw new Exception($"3D intro: {onBench}/{seats} reserves left the bench at the handover");
        return $"{dressed} dressed, {lined} lined up, {seats} seated, {plan.Shots.Count} close-ups, {T.Length:0.0} s";
    }
}
