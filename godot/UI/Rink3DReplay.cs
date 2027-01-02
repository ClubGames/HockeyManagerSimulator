using System;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The 3D arena as a replay (ReplayStage3D) or a goal's close-up in the played match uses it: the camera, the clock and
/// the celebrations come from outside instead of the live frames.
/// </summary>
internal partial class Rink3DView
{
    /// <summary>The replay's own camera (aspect → pose); null: the live cameras.</summary>
    internal Func<double, LiveCameras.Pose>? PoseOverride { get; set; }
    /// <summary>The picture is driven frame by frame (<see cref="Drive"/>), not by the engine's process clock.</summary>
    internal bool Driven { get; set; }
    /// <summary>Boost visual skating stride amplitude on synthetic replay clips with slow/sparse keyframes.</summary>
    internal bool ReplayBoost { get; set; }
    /// <summary>The replay clock (µs of match time): the puck's speed, its trail and the officials follow it, so a
    /// slow-motion replay or an offline video render shows the same motion as real time.</summary>
    internal ulong? ClockUsec { get; set; }
    /// <summary>A goal celebration pose for a player (id, side) — stateless, from the replay's clock.</summary>
    internal readonly record struct Celebrate(float Cheer, float Pump, float Kneel, string? Move, float MoveT);
    internal Func<string, int, Celebrate>? CelebrationOf { get; set; }
    /// <summary>Shirt numbers of players the metadata does not name (the career's own lookup).</summary>
    private Func<string, string?>? _numberOf;
    private ulong Now()
    {
        if (ClockUsec is ulong rc) return rc;
        // A driven picture without an explicit clock must not acquire wall-time history. Live puck
        // interpolation still uses the engine clock when the caller supplied no match time.
        return Driven ? 0 : Time.GetTicksUsec();
    }
    private double? ReplayMotionClock
    {
        get
        {
            if (!Driven || ClockUsec is not ulong rc) return null;
            return rc >= 1_000_000UL ? (rc - 1_000_000UL) / 1e6 : 0;
        }
    }
    private double PresentationClock => Driven ? ReplayMotionClock ?? 0 : _matchTime ?? Now() / 1e6;
    private double CrewClock()
    {
        if (Driven) return ReplayMotionClock ?? 0;
        if (ClockUsec is ulong rc) return rc / 1e6;
        if (_matchTime is double tau) return tau;
        // Only callers without a match clock use the live fallback. Replay seeks always recreate the crew.
        return (Time.GetTicksUsec() - _crewT0) / 1e6;
    }
    private string NumberOf(string id) => _numbers.TryGetValue(id, out var n) ? n : _numberOf?.Invoke(id) ?? "";
    internal SubViewport? Picture => _viewport;
    internal Camera3D? CameraNode => _camera;

    /// <summary>The kits and numbers without a match's metadata (career and quick-match replays).</summary>
    internal void SetKits(RinkPainter.Kit[] kits, Func<string, string?>? number, string? homeShort = null, string? awayShort = null, Color? homeColor = null, Color? awayColor = null)
    {
        if (kits.Length != 2) return;
        _kits = kits; _numbers.Clear(); _hands.Clear(); _numberOf = number;
        _kits3d = new[] { Kit3D.From(null, kits[0]), Kit3D.From(null, kits[1]) };
        var homeClub = Arena3D.DefaultHome with { Name = homeShort ?? Arena3D.DefaultHome.Name, Short = homeShort ?? Arena3D.DefaultHome.Short, Primary = homeColor ?? kits[0].Jersey, Secondary = kits[0].Trim };
        var awayClub = Arena3D.DefaultAway with { Name = awayShort ?? Arena3D.DefaultAway.Name, Short = awayShort ?? Arena3D.DefaultAway.Short, Primary = awayColor ?? kits[1].Jersey, Secondary = kits[1].Trim };
        if (homeClub != _homeClub || awayClub != _awayClub) { _homeClub = homeClub; _awayClub = awayClub; _arena?.Dress(_homeClub, _awayClub); }
        ClearFigures();
    }

    /// <summary>One drawn frame of a driven picture: `dt` seconds of match time (0 while paused: the bodies hold).</summary>
    internal void Drive(double dt)
    {
        if (_world == null) return;
        ApplyCamera(Math.Max(0, dt), true);
        if (_arena != null) { _arena.Tick(PresentationClock); _arena.View(_camera); }
        Animate(Math.Clamp(dt, 0, .1));
    }

    /// <summary>The coaches and the bench of a replay: the goal of `side` `since` seconds ago (negative: not yet).</summary>
    internal void ReplayGoal(int side, double since, string? scorer)
    {
        if (since < 0 || since > 6) { _goalSide = -1; return; }
        _goalSide = side; _goalT = since; _scorer = scorer;
    }

    /// <summary>Forget the bodies' motion (a replay jumped): the next frames start them afresh.</summary>
    internal void ResetMotion()
    {
        _carrier = null; _lastCarrier = null; _released = null; _releaseFrames = 0; _pickupT = 1; _pickupFrom = Vector3.Zero;
        _puckAt = 0; _puckWorld = _puckPrev = _puckTarget = Vector3.Zero; _puckVel = Vector2.Zero; _puckSpeed = 0;
        _puckHasPos = false; _puckCarried = false;
        _trailPts.Clear(); _lastTrailPt = Vector3.Zero; _trailShown = false;
        if (_trail != null) _trail.Visible = false;
        _trailMesh.ClearSurfaces(); _tracks?.Clear(); _spray?.Clear();
        _speed = 0; _hasFocus = false; _focus = Vector2.Zero; _lastPuck = Vector2.Zero;
        _iceClock = 0; _stopT = 0; _stopStart = 0; _wasStopped = false; _animFrame = 0; _shake = 0; _shakeT = 0;
        _goalSide = -1; _goalT = 0; _goalLightNet = -1; _scorer = null;
        _faceoff = false; ResetFaceoffCamera();
        _celebHas = false; _celebPos = Vector3.Zero; _celebT = 0;
        // Officials and coaches have their own gesture clocks. Recreate/reset them rather than letting the
        // preceding moment choose the next gesture after a seek.
        _crew = new OfficialCrew(); _calls.Clear(); _lastCaption = null; _crewFrame.Skaters.Clear(); _crewT0 = Time.GetTicksUsec();
        // _onIce and _benchSlot are match history, not animation state. Keep them so players who were
        // already on the ice before a seek still return to their seats when they leave the replay frame.
        foreach (var fig in _figures.Values) fig.ResetMotion();
        foreach (var fig in _crewFigs) fig?.ResetMotion();
        foreach (var (_, coach) in _coaches) coach.ResetMotion();
    }

    /* ---------- the goal's close-up in the played match (liveShow.ts: the scorer's celebration) ---------- */

    /// <summary>After a goal: the camera in front of the scorer at head height (ReplayCameras «celebrate»), eased.</summary>
    internal bool CelebrateCamera { get; set; }
    private bool _celebHas; private Vector3 _celebPos; private double _celebT;
    /// <summary>The scorer of the last goal (the last man of that team on the puck), if he is on the ice.</summary>
    internal string? Scorer => _goalSide >= 0 ? _scorer : null;
    /// <summary>The scorer as the play-by-play names him (the shot's shooter), when he is on the ice.</summary>
    internal void SetScorer(string? id) { if (id != null && _figures.ContainsKey(id)) _scorer = id; }
    /// <summary>liveShow celebrateCamera: in front of the scorer on the side of centre ice, slowly circling him,
    /// following him smoothly.</summary>
    private LiveCameras.Pose? CelebrationPose(double dt, bool snap)
    {
        if (!CelebrateCamera || _scorer == null || !_figures.TryGetValue(_scorer, out var fig) || !fig.Node.Visible || fig.Seated) { _celebHas = false; _celebT = 0; return null; }
        var p = fig.World;
        if (!_celebHas) { _celebPos = p; _celebHas = true; _celebT = 0; }
        else { float k = 1 - Mathf.Exp(-(float)dt * 5); _celebPos = _celebPos.Lerp(p, k); _celebT += dt; }
        return LiveShow.Celebrate(_celebT, _celebPos.X, _celebPos.Z);
    }
}
