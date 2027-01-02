using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// First stage of the 3D match (matchView 3d): the same PlayRink frames as the 2D rink — players, puck, faceoff
/// official and aim mark — drawn in a 3D arena built to the IIHF numbers of rinkGeometry.ts, seen through the
/// original's live cameras (liveCameraPose, ported in LiveCameras.cs) with matchCamera and matchZoom.
/// The players are simple figures in their kit colours, not the original's rigged model with gear and animation
/// (its glb needs EXT_meshopt_compression, which Godot 4.4 does not import). Physics and input are untouched.
/// </summary>
internal partial class Rink3DView : Control
{
    private SubViewport? _viewport;
    private bool _direct, _backdropsHidden;
    private readonly List<Control> _hiddenBackdrops = new();
    internal Vector2I DirectRenderSize { get; private set; }
    internal bool IsDirect => _direct;
    private Camera3D _camera = null!;
    private Node3D _world = null!, _puck = null!, _aim = null!, _puckShadow = null!;
    private MeshInstance3D _trail = null!; private readonly ImmediateMesh _trailMesh = new();
    private readonly List<(ulong T, Vector3 P)> _trailPts = new();
    private readonly HashSet<string> _seen = new();
    /// <summary>The four officials (OfficialCrew): referee +x, referee −x, linesman +x, linesman −x; their figures.</summary>
    private OfficialCrew _crew = new();
    /// <summary>The nearest deciding referee to `at` (a penalty broadcast cameras him): he is the one the rink
    /// signals. Null before the first frame.</summary>
    internal (float X, float Z, float Heading)? RefNearWorld(Vector3 at)
    {
        float bd = float.MaxValue; OfficialCrew.Official? best = null;
        foreach (var o in _crew.Crew)
        { if (o.Role != OfficialCrew.Role.Ref) continue; float d = MathF.Sqrt((o.X - at.X) * (o.X - at.X) + (o.Z - at.Z) * (o.Z - at.Z)); if (d < bd) { bd = d; best = o; } }
        return best == null ? null : (best.X, best.Z, best.Heading);
    }
    /// <summary>The crew index of the deciding referee nearest `at` (0…3, −1: none).</summary>
    internal int RefIndexNearWorld(Vector3 at)
    {
        float bd = float.MaxValue; int k = -1;
        for (int i = 0; i < _crew.Crew.Length; i++)
        {
            var o = _crew.Crew[i];
            if (o.Role != OfficialCrew.Role.Ref) continue;
            float d = MathF.Sqrt((o.X - at.X) * (o.X - at.X) + (o.Z - at.Z) * (o.Z - at.Z));
            if (d < bd) { bd = d; k = i; }
        }
        return k;
    }
    /// <summary>The referee's announcement of an infraction during the held call: the arm up, the signal of the
    /// infraction, the point to the box (the officials are otherwise frozen — the rink is held).</summary>
    internal void AnnouncePenalty(int refIndex, double t, string signalGesture, float boxX, float boxZ)
    {
        if (refIndex < 0 || refIndex >= _crewFigs.Length) return;
        var fig = _crewFigs[refIndex]; if (fig is null || fig.Node is null || !fig.Node.Visible) return;
        var a = LiveShow.PenaltyAnnounce(t);
        string gesture = a.Phase == "armUp" ? "armUp" : a.Phase == "signal" ? signalGesture : "point";
        Vector3? aim = a.Phase == "point" ? PlayerFigure3D.ToCharSpace(new Vector3(boxX, 1.2f, boxZ) - fig.World, fig.Heading) : null;
        fig.Act = new PlayerFigure3D.Action { Gesture = gesture, GestureT = (float)a.T, Aim = aim };
    }
    /// <summary>The penalised man's world position (null: not on the ice).</summary>
    internal Vector3? PlayerPos(string id) => _figures.TryGetValue(id, out var f) && f.Node.Visible ? f.World : null;
    /// <summary>The penalised man seated in the box.</summary>
    internal bool PlayerSeated(string id) => _figures.TryGetValue(id, out var f) && f.Seated;
    private Arena3D? _arena; private Arena3D.Club _homeClub = Arena3D.DefaultHome, _awayClub = Arena3D.DefaultAway;
    private readonly List<Node3D> _boardsNear = new(), _boardsFar = new(), _boardsLeft = new(), _boardsRight = new();
    private MeshInstance3D? _curbNear, _curbFar;
    internal Arena3D? Arena => _arena;
    /// <summary>The live score and clock on the scoreboard over centre ice.</summary>
    internal void SetScoreboard(int home, int away, string clock) => _arena?.SetScore(home, away, clock);
    private readonly Figure?[] _crewFigs = new Figure?[4];
    private readonly List<OfficialCrew.Call> _calls = new();
    private string? _lastCaption; private ulong _crewT0 = Time.GetTicksUsec();
    private readonly Dictionary<string, Figure> _figures = new();
    private RinkPainter.Kit[] _kits = { RinkPainter.DefaultHome, RinkPainter.DefaultAway };
    private readonly Dictionary<string, string> _numbers = new();
    private Kit3D[] _kits3d = { Kit3D.From(null, RinkPainter.DefaultHome), Kit3D.From(null, RinkPainter.DefaultAway) };
    private readonly Dictionary<string, char> _hands = new();
    private string? _carrier; private Vector3 _puckWorld, _puckPrev, _puckTarget; private Vector2 _puckVel; private double _puckSpeed; private ulong _puckAt; private bool _faceoff, _puckHasPos;
    private Vector3 _pickupFrom; private double _pickupT = 1; private const double PickupPullDur = .16;
    private float _shake; private double _shakeT;
    private string? _released; private int _releaseFrames;
    // the last goal: the side that scored, how long ago (s of drawn time), the man who last had the puck for them
    private int _goalSide = -1; private double _goalT; private string? _lastCarrier, _scorer;
    private readonly StandardMaterial3D?[] _goalLightMats = new StandardMaterial3D?[2];
    private readonly bool[] _goalLightLit = new bool[2];
    private int _goalLightNet = -1;

    /// <summary>A goal (the score went up for `side`): its skaters celebrate — the stick up, the scorer with a fist pump.</summary>
    internal void Goal(int side)
    {
        _goalSide = side; _goalT = 0;
        _goalLightNet = _puckWorld.X >= 0 ? 1 : 0;
        _shake = Math.Max(_shake, .22f);
        _calls.Add(new OfficialCrew.Call("goal", "", _puckWorld.X, _puckWorld.Z)); // (the puck in the net: that end's referee points at it)
        _scorer = _lastCarrier != null && _figures.TryGetValue(_lastCarrier, out var f) && f.Side == side ? _lastCarrier : null;
    }
    /// <summary>The celebration of the last goal for a man of `side` (0…1): in fast, held, over after ~5 s; the scorer
    /// fully, the others a little less; and the scorer's fist pump.</summary>
    internal static (float Cheer, float Pump) Celebration(double t, bool mine, bool scorer)
    {
        if (!mine || t < 0) return (0, 0);
        static float S(double v) { float x = (float)Math.Clamp(v, 0, 1); return x * x * (3 - 2 * x); }
        float cheer = (float)Math.Clamp(t / .3, 0, 1) * (1 - S((t - 4) / 1.5)) * (scorer ? 1 : .7f);
        float pump = scorer ? S((t - .45) / .3) * (1 - S((t - 3.6) / .6)) : 0;
        return (cheer, pump);
    }
    private JsonObject? _frame, _aimMarker;
    private Vector2 _focus = Vector2.Zero, _lastPuck = Vector2.Zero; private double _speed; private bool _hasFocus, _puckCarried;
    internal string CameraMode { get; set; } = "broadcast";

    /* ---- the faceoff camera ----
       LiveScene3D's sequence: after a stoppage the camera descends over the dot for 3.2 s, then play takes the
       picture back over 1.1 s. Presentation time, not the wall clock, drives it so pauses and seeks are stable. */
    private const double FaceoffDescendSeconds = LiveShow.FaceoffCameraSequence.Descend;
    private const double FaceoffEnterSeconds = .8;
    private readonly LiveShow.FaceoffCameraSequence _faceoffSequence = new();
    private double? _matchTime;
    private Vector3 _foDot;
    private LiveCameras.Pose? _foEntryFrom, _foLastPose;
    private double _foEntryStart;

    private Vector3 FaceoffDotWorld()
    {
        var dot = _frame?["dot"] as JsonObject;
        if (dot != null && double.IsFinite(D(dot["x"], double.NaN)) && double.IsFinite(D(dot["y"], double.NaN)))
        {
            var w = LiveCameras.ToWorld(D(dot["x"]), D(dot["y"]), 0); return new Vector3((float)w.X, 0, (float)w.Z);
        }
        return new Vector3(_focus.X, 0, _focus.Y);
    }

    private static double Smooth01(double v) { double t = Math.Clamp(v, 0, 1); return t * t * (3 - 2 * t); }

    private static LiveCameras.Pose FaceoffHoverPose(Vector3 dot, double k)
    {
        // MatchIntro.FaceoffCamera is the pure port of liveShow.ts: the slight near-side tilt
        // keeps the far side at the top and avoids a perpendicular, mirrored overhead picture.
        var c = MatchIntro.FaceoffCamera(new MatchIntro.P2(dot.X, dot.Z), k);
        return new LiveCameras.Pose(
            new(c.Pos.X, c.Pos.Y, c.Pos.Z),
            new(c.Look.X, c.Look.Y, c.Look.Z),
            c.Fov);
    }

    private static LiveCameras.Pose BlendPose(LiveCameras.Pose a, LiveCameras.Pose b, double k)
    {
        double u = Math.Clamp(k, 0, 1);
        return new LiveCameras.Pose(
            new(a.Pos.X + (b.Pos.X - a.Pos.X) * u, a.Pos.Y + (b.Pos.Y - a.Pos.Y) * u, a.Pos.Z + (b.Pos.Z - a.Pos.Z) * u),
            new(a.Look.X + (b.Look.X - a.Look.X) * u, a.Look.Y + (b.Look.Y - a.Look.Y) * u, a.Look.Z + (b.Look.Z - a.Look.Z) * u),
            a.Fov + (b.Fov - a.Fov) * u);
    }

    private void ResetFaceoffCamera()
    {
        // Keep _foLastPose: it is the picture actually on screen and is the safe start of an interrupted blend.
        _faceoffSequence.Reset(); _foEntryFrom = null; _foEntryStart = 0;
    }

    /// <summary>Request the overhead shot after the entrance or a broadcast. The entrance has already descended.</summary>
    internal void RequestFaceoff(double descendOffset = 0) => _faceoffSequence.Request(descendOffset);

    /// <summary>The camera effects are part of the displayed pose, not a separate afterthought: the face-off
    /// handoff must start from this same pose (including shake and the speed FOV boost).</summary>
    private LiveCameras.Pose PresentCamera(LiveCameras.Pose pose)
    {
        float fovBoost = !Driven && PoseOverride == null ? (float)Math.Clamp((_speed - 10) * .12, 0, 3.2) : 0f;
        var pos = new Vector3((float)pose.Pos.X, (float)pose.Pos.Y, (float)pose.Pos.Z);
        var look = new Vector3((float)pose.Look.X, (float)pose.Look.Y, (float)pose.Look.Z);
        if (_shake > .001f && !Driven && PoseOverride == null)
        {
            float amp = _shake * _shake * .6f;
            var offset = new Vector3(Mathf.Sin((float)_shakeT * 1.7f) * amp, Mathf.Cos((float)_shakeT * 2.3f) * amp * .7f, Mathf.Sin((float)_shakeT * 2.9f) * amp * .5f);
            pos += offset; look += offset * .35f;
        }
        return new LiveCameras.Pose(
            new(pos.X, pos.Y, pos.Z), new(look.X, look.Y, look.Z), pose.Fov + fovBoost);
    }

    private LiveCameras.Pose ApplyFaceoffCamera(LiveCameras.Pose pose)
    {
        pose = PresentCamera(pose);
        // A replay, an entrance/outro, or a missing live clock owns the picture. Do not let a stale stoppage
        // from the previous picture start a camera on the next live frame.
        if (Driven || PoseOverride != null || CelebrationOf != null || _intro != null || _outro != null || _matchTime is not double tau)
        {
            ResetFaceoffCamera(); _foLastPose = pose;
            return pose;
        }

        bool stopped = _frame?["stopped"]?.GetValue<bool>() == true;
        _faceoffSequence.Update(tau, stopped);
        if (_faceoffSequence.Started)
        {
            _foDot = FaceoffDotWorld();
            _foEntryFrom = _foLastPose ?? pose;
            _foEntryStart = tau;
            // An entrance request starts with the descent already complete; there is no reason to blend back up.
            if (_faceoffSequence.Descent >= .999) _foEntryStart = tau - FaceoffEnterSeconds;
        }
        if (!_faceoffSequence.Active) { _foLastPose = pose; return pose; }
        if (stopped) _foDot = FaceoffDotWorld();

        var hover = PresentCamera(FaceoffHoverPose(_foDot, _faceoffSequence.Descent));
        var result = hover;
        if (_foEntryFrom is LiveCameras.Pose from)
        {
            double entry = Math.Clamp((tau - _foEntryStart) / FaceoffEnterSeconds, 0, 1);
            if (entry < 1) result = BlendPose(from, hover, Smooth01(entry));
        }
        double handover = _faceoffSequence.HandoverProgress;
        if (handover > 0) result = BlendPose(result, pose, Smooth01(handover));
        _foLastPose = result;
        return result;
    }
    internal double Zoom { get; set; } = 1;
    /// <summary>The way the manager's team attacks (+1 toward +x): the vertical camera looks up the ice with it.</summary>
    internal int Attack { get; set; } = 1;
    internal LiveCameras.Pose LastPose { get; private set; }
    internal int FigureCount => _figures.Count;

    public Rink3DView()
    {
        Name = "Rink3D"; MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill; SizeFlagsVertical = SizeFlags.ExpandFill;
    }

    public override void _Ready()
    {
        bool mobile = OS.HasFeature("mobile");
        // On mobile live play, render 3D directly into the root Viewport (no SubViewport offscreen store + 2800×1260 blit!).
        // Replays (Driven=true), video exports (AutoSize=false), and desktop keep the proven SubViewport path.
        _direct = mobile && !Driven && _autoSize;
        if (_direct)
        {
            _world = new Node3D { Name = "Arena", Visible = IsVisibleInTree() };
            GetViewport().AddChild(_world);
            PreviewSettingsStore.SettingsChanged += OnSettings;
            FitViewport();
            if (IsVisibleInTree()) SyncDirectBackdrops(true);
        }
        else
        {
            _viewport = new SubViewport
            {
                Name = "Rink3DViewport", OwnWorld3D = true, Msaa3D = mobile ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X,
                HandleInputLocally = false, GuiDisableInput = true, PhysicsObjectPicking = false,
                AudioListenerEnable2D = false, AudioListenerEnable3D = false,
            };
            AddChild(_viewport); FitViewport(); PreviewSettingsStore.SettingsChanged += OnSettings;
            _world = new Node3D { Name = "Arena" }; _viewport.AddChild(_world);
        }
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Color.FromHtml("#0b1420"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Color.FromHtml("#c8d8ea"), AmbientLightEnergy = mobile ? .62f : .5f,
            // a broadcast look: filmic highlights with headroom over the ice; on mobile skip multi-pass fullscreen
            // Glow and Adjustment post-passes to keep GPU frame times well under 16.6 ms even on high-res phones
            TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = 1.0f, TonemapWhite = 1.9f,
            GlowEnabled = !mobile, GlowIntensity = .18f, GlowStrength = .9f, GlowBloom = 0f, GlowHdrThreshold = 1.85f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen,
            AdjustmentEnabled = !mobile, AdjustmentBrightness = .98f, AdjustmentContrast = 1.12f, AdjustmentSaturation = 1.25f,
        };
        _world.AddChild(new WorldEnvironment { Environment = env }); _env = env;
        // Three-point NHL broadcast lighting on desktop; 2 lights on mobile (−33% PBR fragment ALU per pixel)
        _lights.Add(new DirectionalLight3D { RotationDegrees = new Vector3(-58, 28, 0), LightColor = Color.FromHtml("#fff8ee"), LightEnergy = mobile ? 1.10f : 1.0f });
        _lights.Add(new DirectionalLight3D { RotationDegrees = new Vector3(-42, -148, 0), LightColor = Color.FromHtml("#bcd8ff"), LightEnergy = mobile ? .56f : .44f });
        if (!mobile)
            _lights.Add(new DirectionalLight3D { RotationDegrees = new Vector3(-74, 180, 0), LightColor = Color.FromHtml("#e6f2ff"), LightEnergy = .22f });
        foreach (var light in _lights) _world.AddChild(light);
        BuildArena();
        _show = new ArenaShow(); _world.AddChild(_show);
        _tracks = new SkateTracks(); _world.AddChild(_tracks); _spray = new IceSpray(); _world.AddChild(_spray);
        _puck = new Node3D { Name = "Puck" }; _world.AddChild(_puck);
        // Pro vulcanized rubber puck (drawn ~1.5x real size so it reads crisply from broadcast cameras) with glossy bevel rim
        var puckMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#0f1014"), Roughness = .32f, Metallic = .16f, ClearcoatEnabled = !mobile, Clearcoat = .25f, ClearcoatRoughness = .28f };
        _puck.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .057f, BottomRadius = .057f, Height = .038f, RadialSegments = 24 }, MaterialOverride = puckMat, Position = new Vector3(0, .019f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _puck.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = .048f, OuterRadius = .058f, Rings = 24, RingSegments = 8 }, MaterialOverride = puckMat, Position = new Vector3(0, .034f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // its trail when it flies: tapered glowing ribbon fading smoothly behind the puck
        _trail = new MeshInstance3D { Name = "PuckTrail", Mesh = _trailMesh, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, NoDepthTest = false } };
        _world.AddChild(_trail);
        _puckShadow = Mesh(new CylinderMesh { TopRadius = .068f, BottomRadius = .068f, Height = .002f, RadialSegments = 16 }, new Color(0, 0, 0, .34f), Vector3.Zero, unshaded: true);
        _puckShadow.Visible = false; _world.AddChild(_puckShadow);
        _aim = new Node3D { Name = "AimMark", Visible = false }; _world.AddChild(_aim);
        _aim.AddChild(Mesh(new TorusMesh { InnerRadius = .32f, OuterRadius = .42f, Rings = 28, RingSegments = 8 }, Color.FromHtml("#ffd23f"), new Vector3(0, .02f, 0), unshaded: true));
        _aim.AddChild(Mesh(new CylinderMesh { TopRadius = .09f, BottomRadius = .09f, Height = .012f, RadialSegments = 16 }, new Color(1f, .86f, .28f, .85f), new Vector3(0, .022f, 0), unshaded: true));
        _camera = new Camera3D { Name = "MatchCamera", Near = .05f, Far = 260, Current = !_direct || IsVisibleInTree() }; _world.AddChild(_camera);
        ApplyCamera(0, true);
    }

    internal void SetMetadata(JsonObject? metadata)
    {
        _kits = RinkPainter.KitsFrom(metadata); _numbers.Clear(); _hands.Clear();
        var homeClub = Arena3D.ClubFrom(metadata?["home"], Arena3D.DefaultHome with { Primary = _kits[0].Jersey });
        var awayClub = Arena3D.ClubFrom(metadata?["away"], Arena3D.DefaultAway with { Primary = _kits[1].Jersey });
        if (homeClub != _homeClub || awayClub != _awayClub) { _homeClub = homeClub; _awayClub = awayClub; _arena?.Dress(_homeClub, _awayClub); }
        var kits = metadata?["kits"] as JsonArray;
        _kits3d = new[] { Kit3D.From(kits?.Count == 2 ? kits[0] : null, _kits[0]), Kit3D.From(kits?.Count == 2 ? kits[1] : null, _kits[1]) };
        if (metadata?["players"] is JsonObject players) foreach (var (id, p) in players)
        {
            if (p?["number"] is JsonValue n) _numbers[id] = n.ToJsonString().Trim('"');
            if (p?["hand"] is JsonValue h && h.TryGetValue<string>(out var hs) && hs.Length > 0) _hands[id] = hs[0];
        }
        ClearFigures();
    }
    private void ClearFigures() { foreach (var f in _figures.Values) f.Node.QueueFree(); _figures.Clear(); _onIce.Clear(); _benchSlot.Clear(); _tracks?.Clear(); }
    internal void SetFrame(JsonObject? frame, JsonObject? aim, double? matchTime = null)
    {
        _frame = frame; _aimMarker = aim; _matchTime = matchTime;
        if (IsInsideTree() && _world != null && _intro == null && _outro == null) Sync();
    }

    /* ---- the picture's own resolution ----
       The picture used to be a SubViewportContainer's: the 3D drawn at the control's size in interface units — on a
       phone, whose interface is scaled ×3.5 for its density, 800×360 pixels stretched over a 2800×1260 screen. Now the
       view draws its viewport's picture itself, over its whole rect, and sizes it in the screen's real pixels, as far as
       the «3D resolution» setting's pixel budget allows (never below the old size); its 2D layer (a replay's
       graphics) keeps laying out in interface units. */
    /// <summary>Off: the viewport keeps a size set from outside (a video export renders at its own size).</summary>
    internal bool AutoSize
    {
        get => _autoSize;
        set
        {
            _autoSize = value; if (_viewport == null) return;
            if (value) { _fitted = default; FitViewport(); }
            else { _viewport.Size2DOverride = Vector2I.Zero; _viewport.Size2DOverrideStretch = false; }
        }
    }
    private bool _autoSize = true; private (Vector2 Size, float Dpr, string Q) _fitted;
    /// <summary>The pixel budget of the «matchResolution» setting (pixels of the 3D picture; 0 — the screen's own).</summary>
    internal static double PixelBudget(string quality, bool mobile) => quality switch
    {
        "low" => 900_000, "medium" => mobile ? 1_800_000 : 2_000_000, "high" => mobile ? 2_400_000 : 3_000_000, "native" => 0,
        _ => mobile ? 1_500_000 : 0, // auto: crisp ~1825×820 on widescreen phones (sharp, NOT blurry, ~2.3× fewer px than 2800×1260)
    };
    /// <summary>The picture's size in pixels for a view of `size` interface units at `dpr` pixels a unit, within `budget`.</summary>
    internal static Vector2I RenderSize(Vector2 size, float dpr, double budget)
    {
        var phys = size * Math.Max(1, dpr);
        double s = budget > 0 ? Math.Sqrt(budget / Math.Max(1, phys.X * phys.Y)) : 1;
        // Never go finer than the screen; allow downscaling below 1 px/unit when a screen reports dpr=1 at high resolution
        // (e.g. 2800×1260 phones in CanvasItems mode) so the pixel budget actually caps GPU load instead of clamping to 1.0.
        double minScale = phys.X > 640 ? Math.Max(.35, 640.0 / phys.X) : 1 / Math.Max(1, dpr);
        s = Math.Clamp(s, minScale, 1);
        return new Vector2I(Math.Max(2, (int)Math.Round(phys.X * s)), Math.Max(2, (int)Math.Round(phys.Y * s)));
    }
    private void SyncDirectBackdrops(bool hide)
    {
        if (!hide)
        {
            foreach (var c in _hiddenBackdrops) if (GodotObject.IsInstanceValid(c)) c.Visible = true;
            _hiddenBackdrops.Clear();
            _backdropsHidden = false;
            return;
        }
        if (_backdropsHidden || !IsInsideTree()) return;
        _backdropsHidden = true;
        var root = GetViewport();
        for (Node? cur = this; cur != null && cur != root; cur = cur.GetParent())
        {
            var parent = cur.GetParent();
            if (parent == null || parent == root) break;
            int myIdx = cur.GetIndex();
            foreach (Node ch in parent.GetChildren())
            {
                if (ch.GetIndex() >= myIdx) break;
                if (ch is Control c && c.Visible) { c.Visible = false; _hiddenBackdrops.Add(c); }
            }
        }
    }
    private void OnSettings() { _fitted = default; FitViewport(); }
    public override void _ExitTree()
    {
        PreviewSettingsStore.SettingsChanged -= OnSettings;
        if (_direct)
        {
            SyncDirectBackdrops(false);
            if (GetViewport() is Viewport vp) vp.Scaling3DScale = 1f;
            if (_world != null && GodotObject.IsInstanceValid(_world)) _world.QueueFree();
        }
    }
    public override void _Notification(int what)
    {
        if (what == NotificationResized) FitViewport();
        else if (what == NotificationVisibilityChanged && _direct && _world != null)
        {
            bool vis = IsVisibleInTree();
            _world.Visible = vis;
            if (_camera != null) _camera.Current = vis;
            SyncDirectBackdrops(vis);
            if (GetViewport() is Viewport vp) vp.Scaling3DScale = vis && DirectRenderSize.X > 0 ? Math.Clamp((float)DirectRenderSize.X / Math.Max(1f, vp.GetVisibleRect().Size.X * Math.Max(1f, vp.GetFinalTransform().X.Length())), .35f, 1f) : 1f;
        }
    }
    private void FitViewport()
    {
        if (_world == null || !_autoSize || Size.X < 2 || Size.Y < 2) return;
        float dpr = IsInsideTree() ? GetViewport().GetFinalTransform().X.Length() * GetGlobalTransformWithCanvas().X.Length() : 1;
        string q = PreviewSettingsStore.Open().Get("matchResolution");
        if (_fitted == (Size, dpr, q)) return;
        _fitted = (Size, dpr, q);
        var target = RenderSize(Size, dpr, PixelBudget(q, OS.HasFeature("mobile")));
        if (_direct)
        {
            DirectRenderSize = target;
            if (IsInsideTree() && GetViewport() is Viewport vp)
            {
                float physW = Math.Max(1f, Size.X * Math.Max(1f, dpr));
                vp.Scaling3DScale = IsVisibleInTree() ? Math.Clamp(target.X / physW, .35f, 1f) : 1f;
            }
            QueueRedraw();
            return;
        }
        if (_viewport == null) return;
        _viewport.Size = target;
        _viewport.Size2DOverride = new Vector2I(Math.Max(2, (int)Math.Round(Size.X)), Math.Max(2, (int)Math.Round(Size.Y))); _viewport.Size2DOverrideStretch = true;
        QueueRedraw();
    }
    public override void _Draw() { if (!_direct && _viewport != null) DrawTextureRect(_viewport.GetTexture(), new Rect2(Vector2.Zero, Size), false); }

    public override void _Process(double delta)
    {
        if (_world == null || !IsVisibleInTree()) return;
        if (_direct && (!_world.Visible || !_backdropsHidden)) { _world.Visible = true; if (_camera != null) _camera.Current = true; SyncDirectBackdrops(true); }
        FitViewport();
        using var _prof = PerfMeter.Scope("3D"); 
        if (_intro != null && IntroProcess(Math.Clamp(delta, 0, .1))) return;
        if (_outro != null && OutroProcess(Math.Clamp(delta, 0, .1))) return;
        // a replay drives the picture itself (Drive): only the building lives on its own clock
        if (Driven) { if (_arena != null) { _arena.Tick(PresentationClock); _arena.View(_camera); } return; }
        ApplyCamera(Math.Clamp(delta, 0, .1), false);
        if (_arena != null) { using var _p2 = PerfMeter.Scope("арена"); _arena.Tick(PresentationClock); _arena.View(_camera); }
        Animate(Math.Clamp(delta, 0, .1));
    }
    /// <summary>The rigs' motion between frames: stride from their speed, the blade on the puck, a charged shot.</summary>
    private void Animate(double dt)
    {
        using var _prof = PerfMeter.Scope("анимация"); 
        // A zero-delta redraw in a driven replay must still pose the exact displayed frame (a seek, pause,
        // or first frame).  Only live presentation skips it: there is no new motion to apply.
        if (dt <= 0 && !Driven) return;
        double charge = Math.Clamp(D(_aimMarker?["charge"]), 0, 1);
        if (_shake > 0) { _shake = Math.Max(0, _shake - (float)dt * 1.15f); _shakeT += dt * 46; }
        if (_puck.Visible && _puckHasPos && !Driven && !_puckCarried)
        {
            float pk = (float)(1 - Math.Exp(-dt * (_puckSpeed > 18 ? 65 : 42)));
            _puckWorld = _puckWorld.Lerp(_puckTarget, pk);
            _puck.Position = _puckWorld;
            UpdatePuckShadow();
            UpdatePuckTrail(Now());
        }
        // ReplayGoal supplies the exact clip time on every driven frame; adding dt here would count the
        // reconstruction pre-roll a second time. Live play still advances its own celebration clock.
        if (_goalSide >= 0 && !Driven && (_goalT += dt) > 6) { _goalSide = -1; _goalLightNet = -1; }
        for (int n = 0; n < 2; n++)
            if (_goalLightMats[n] is StandardMaterial3D gm)
            {
                bool lit = _goalSide >= 0 && _goalLightNet == n && Math.Sin(_goalT * 14) > -.25;
                if (lit == _goalLightLit[n]) continue;
                _goalLightLit[n] = lit;
                gm.EmissionEnabled = lit;
                gm.EmissionEnergyMultiplier = lit ? 4.5f : 0f;
                gm.AlbedoColor = lit ? Color.FromHtml("#ff2a3c") : Color.FromHtml("#5a0f18");
            }
        _animFrame++; int nth = 0;
        // (the camera's frustum, for the men out of the picture: posed every 8th frame; bench 12th/24th; far skaters every 2nd)
        bool lod = CelebrationOf == null && !Driven && _camera.IsInsideTree();
        Vector3 camPos = lod ? _camera.GlobalPosition : Vector3.Zero;
        if (lod && (_animFrame == 1 || !OS.HasFeature("mobile") || (_animFrame & 3) == 0))
        { var planes = _camera.GetFrustum(); for (int i = 0; i < 6 && i < planes.Count; i++) _frustum[i] = planes[i]; }
        bool isMobile = OS.HasFeature("mobile");
        foreach (var (id, fig) in _figures)
        {
            fig.MotionClock = ReplayMotionClock;
            if (!fig.Node.Visible) { fig.SeatDt = -1; continue; }
            nth++;
            bool carrier = _carrier == id;
            if (CelebrationOf is { } celebrate)
            {
                // a replay: the stateless pose of its clock (replayCelebration.ts), recorded gestures first
                var c = celebrate(id, fig.Side);
                fig.Act.Cheer = c.Cheer; fig.Act.Pump = c.Pump; fig.Act.Kneel = c.Kneel;
                if (c.Move != null) { fig.Act.Move = c.Move; fig.Act.MoveT = c.MoveT; }
            }
            else (fig.Act.Cheer, fig.Act.Pump) = Celebration(_goalT, _goalSide >= 0 && fig.Side == _goalSide, _scorer == id);
            if (fig.Seated)
            {
                // heads and shoulders follow the play; the bench stands up when the team scores
                float toPuck = Mathf.Atan2(-(_puckWorld.Z - fig.World.Z), _puckWorld.X - fig.World.X);
                fig.Act.Look = _puck.Visible ? Mathf.Wrap(toPuck - fig.Heading, -Mathf.Pi, Mathf.Pi) : 0; fig.Act.Up = fig.Act.Cheer;
                // (the bench barely moves: pose each seated man every 24th/36th frame on mobile, 16th/28th desktop)
                int benchEvery = isMobile ? (InView(fig.World) ? 24 : 36) : (InView(fig.World) ? 16 : 28);
                if (Skip(fig, lod && _goalSide < 0 ? benchEvery : 1, nth, true, dt)) continue;
                fig.Animate(Math.Min(.1, dt + Math.Max(0, fig.SeatDt)), null, false, 0, false); fig.SeatDt = 0; continue;
            }
            // Step world position, heading, and fall-tilt for EVERY visible skater on EVERY frame so off-puck players
            // glide as smoothly as the puck carrier instead of freezing and teleporting on skipped skeleton frames.
            fig.StepPlacement(dt);
            bool inView = !lod || InView(fig.World);
            bool nearGoalie = fig.Goalie && fig.World.DistanceSquaredTo(_puckWorld) < 196f;
            bool important = carrier || fig.Controlled || nearGoalie || fig.Act.Move == "fight" || _faceoff;
            int every = 1;
            if (lod && !important)
            {
                if (!inView && fig.World.DistanceSquaredTo(_puckWorld) > 20.25f) every = isMobile ? 10 : 8;
                else if (isMobile && fig.World.DistanceSquaredTo(camPos) > 784f) every = 2; // >28 m on mobile only; closer skaters pose every frame
            }
            if (Skip(fig, every, nth, false, dt)) continue;
            float pullU = _pickupT < 1 && !Driven ? (float)(_pickupT * _pickupT * (3 - 2 * _pickupT)) : 1f;
            fig.Animate(Math.Min(.1, dt + Math.Max(0, fig.SeatDt)),
                _puck.Visible ? (carrier ? _puckTarget : _puckWorld) : null,
                carrier, carrier && fig.Controlled ? (float)charge : 0,
                _faceoff && fig.World.DistanceTo(_puckWorld) < 1.6f, _puckVel,
                carrier && _pickupT < 1 && !Driven ? _pickupFrom : null, pullU,
                !_puckCarried && _puckSpeed < 13, _puckCarried, stepPlacement: false);
            fig.SeatDt = 0;
        }
        // Glue carried puck 0.00 mm flush against the stick blade AFTER the carrier rig posed this frame (eliminates
        // all frame lag & sideways drift between the smoothed 3D skater and the physics puck). Smoothly pulls in on pickup.
        // A driven replay already records the puck's world position.  Do not glue it to the posed blade:
        // doing so changes the recorded position (and makes a paused/seeked frame drift) instead of drawing it.
        if (_puck.Visible && _puckCarried && _puckHasPos && !Driven)
        {
            Vector3 desired = _puckTarget;
            if (_puckTarget.Y < .12f && !_faceoff && _carrier != null
                && _figures.TryGetValue(_carrier, out var cFig) && cFig.Node.Visible && !cFig.Seated && !cFig.Down && !cFig.Goalie
                && cFig.Rig is PlayerFigure3D cRig && cRig.BladePuckWorld() is var bp && bp != Vector3.Zero)
            {
                if (_pickupT < 1 && !Driven)
                {
                    _pickupT = Math.Min(1, _pickupT + dt / PickupPullDur);
                    float u = (float)(_pickupT * _pickupT * (3 - 2 * _pickupT));
                    desired = _pickupFrom.Lerp(bp, u);
                }
                else desired = bp;
            }
            _puckWorld = desired;
            _puck.Position = _puckWorld;
            UpdatePuckShadow();
            UpdatePuckTrail(Now());
        }
        // Officials animate every 3rd frame on mobile during live play (indistinguishable, cuts referee rig CPU 66%)
        for (int oi = 0; oi < _crewFigs.Length; oi++)
        {
            var o = _crewFigs[oi];
            if (o?.Node.Visible != true) continue;
            if (lod && isMobile && !_faceoff && ((_animFrame + oi) % 3) != 0) continue;
            bool selectedDropper = _crew.Crew[oi].Dropper;
            bool dropping = selectedDropper && (o.Act.Gesture is "ready" or "drop");
            float officialWindup = o.Act.Windup;
            // Only the selected official making the draw needs a hand target. The puck node origin is the
            // recorded bottom; its visible cylinder is centred .019 m higher. Use that displayed centre for
            // the hand, without changing the engine puck track or PuckH. Official/dot are different fields.
            Vector3? handPuck = dropping && _puck.Visible ? _puckWorld + Vector3.Up * .019f : null;
            o.Animate(isMobile && lod && !_faceoff ? Math.Min(.1, dt * 3) : dt, handPuck, false, officialWindup, _faceoff);
        }
        // Ice cuts and spray: sample every other frame on mobile to halve blade matrix math.
        // A driven replay's clock is absolute clip time, not a quantity to integrate a second time.
        if (Driven && ClockUsec is ulong replayClock)
            _iceClock = replayClock >= 1_000_000UL ? (replayClock - 1_000_000UL) / 1e6 : 0;
        else _iceClock += dt;
        if (!isMobile || (_animFrame & 1) == 0)
        {
            foreach (var (id, fig) in _figures)
            {
                if (!fig.Node.Visible || fig.Seated || fig.Down || fig.SeatDt > 0 || fig.Rig is not PlayerFigure3D rig) continue;
                if (lod && !InView(fig.World)) continue;
                for (int s = 0; s < 2; s++) _tracks?.Sample(fig.TrackKey(id, s), rig.BladeWorld(s), _iceClock);
                var v = rig.Velocity; float sp = v.Length();
                if (rig.Stopping > .45f && sp > 1.8f) _spray?.Emit(fig.World.X, fig.World.Z, v.X / sp, v.Y / sp, sp, isMobile ? dt * 2 : dt);
            }
        }
        { using var _p2 = PerfMeter.Scope("следы"); _tracks?.Flush(dt); _spray?.Step(dt); }
        // the coaches: update every 6th frame on mobile (far in the background behind the benches)
        bool stopped = _frame?["stopped"]?.GetValue<bool>() == true || _faceoff;
        if (stopped != _wasStopped) { _stopT = 0; _stopStart = _iceClock; _wasStopped = stopped; }
        else if (Driven) _stopT = stopped ? Math.Max(0, _iceClock - _stopStart) : 0;
        else _stopT += dt;
        if (!isMobile || !lod || _goalSide >= 0 || (_animFrame % 6) == 0)
        {
            float excite = _puck.Visible ? Mathf.Clamp((Math.Abs(_puckWorld.X) - 15) / 10, 0, 1) : 0;
            float cdt = Driven ? 0 : (float)(isMobile && lod && _goalSide < 0 ? dt * 6 : dt);
            foreach (var (team, coach) in _coaches)
            {
                var mood = _goalSide >= 0 ? (_goalSide == team ? CoachFigure.Mood.GoalFor : CoachFigure.Mood.GoalAgainst) : stopped ? CoachFigure.Mood.Stop : CoachFigure.Mood.Play;
                float moodT = (float)(_goalSide >= 0 ? _goalT : _stopT);
                var rel = _puckWorld - coach.Position;
                coach.Update((float)_iceClock, cdt, new Vector2(rel.X, rel.Z), mood, moodT, excite, Driven);
            }
        }
    }

    /// <summary>What the frame says he is doing besides skating (liveFrame in career-play.js): a body check, a poke, a deke,
    /// knocked off balance (and which way, into his own frame), a held stance, a named move with its progress.</summary>
    private static PlayerFigure3D.Action ActionOf(JsonObject o, float heading)
    {
        static string? S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var t) && t.Length > 0 ? t : null;
        var a = new PlayerFigure3D.Action { FallSide = 1 };
        JsonObject? stagDir = null;
        // Single linear pass over present keys (typically 4–5 keys) instead of 14 hash-map misses per skater per tick.
        foreach (var (k, v) in o)
        {
            if (v == null) continue;
            switch (k)
            {
                case "check": a.Check = (float)D(v); break;
                case "poke": a.Poke = (float)D(v); break;
                case "deke": a.Deke = (float)D(v); break;
                case "stagger": a.Stagger = (float)D(v); break;
                case "stance": a.Stance = S(v); break;
                case "stanceT": a.StanceT = (float)D(v); break;
                case "move": a.Move = S(v); break;
                case "moveT": a.MoveT = (float)D(v); break;
                case "fall": a.Fall = (float)D(v); break;
                case "fallKind": a.FallKind = S(v); break;
                case "fallSide": a.FallSide = D(v, 1) < 0 ? -1 : 1; break;
                case "handle": a.Handle = (float)D(v); break;
                case "staggerDir": stagDir = v as JsonObject; break;
                case "staggerK": a.JoltK = (float)D(v); break;
            }
        }
        if (stagDir != null)
            a.Jolt = PlayerFigure3D.ToCharSpace(new Vector3((float)D(stagDir["x"]), 0, (float)D(stagDir["y"])), heading);
        return a;
    }
    /// <summary>Who has been on the ice this match (he sits on the bench when he is not); bench seats taken (id → slot).</summary>
    private readonly HashSet<string> _onIce = new();
    /// <summary>The skate cuts in the ice and the snow off a hard stop (skateTracks.ts, iceSpray.ts); the drawn time (s).</summary>
    private SkateTracks? _tracks; private IceSpray? _spray; private double _iceClock;
    /// <summary>The coaches behind each bench (team, figure) and how long since the whistle went.</summary>
    private readonly List<(int Team, CoachFigure Coach)> _coaches = new();
    private double _stopT, _stopStart; private bool _wasStopped;
    private readonly Dictionary<string, int> _benchSlot = new();
    private long _animFrame;
    private readonly Plane[] _frustum = new Plane[6];
    /// <summary>A man (a sphere round his middle) is at least partly in the camera's picture (the frustum read this frame).</summary>
    private bool InView(Vector3 feet)
    {
        var c = feet + new Vector3(0, .9f, 0);
        foreach (var p in _frustum) if (p.Normal != Vector3.Zero && p.DistanceTo(c) > 1.4f) return false;
        return true;
    }
    /// <summary>
    /// Level of detail: posed only every `every`-th frame (in turn by `nth`), the time since gathered in SeatDt for the
    /// next pose — at once when his kind of pose changed (sat down, stood up, came into the picture).
    /// </summary>
    private bool Skip(Figure fig, int every, int nth, bool seated, double dt)
    {
        if (fig.LodSeated != seated || fig.LodEvery > every) fig.SeatDt = -1;
        fig.LodSeated = seated; fig.LodEvery = every;
        if (every <= 1 || fig.SeatDt < 0 || (nth + _animFrame) % every == 0) return false;
        fig.SeatDt += dt; return true;
    }
    private const int BenchSlots = 16;
    private const float BenchFloor = .05f;
    /// <summary>The seat slot in front of the passage from the tunnel (arenaBenches.ts SEAT_GAP: the last one used) and
    /// half the width of that passage; half a door in the boards; the doors (hinge, side of the ice, middle x).</summary>
    internal const int GapSlot = 7; private const double SeatGap = .36; private const float DoorHalf = .4f;
    private readonly List<(Node3D Hinge, int Z, float X)> _doors = new();
    private float _doorsOpen;
    /// <summary>The doors in the boards swung open 0…1 (away from the ice).</summary>
    private void OpenDoors(float k)
    {
        _doorsOpen = k;
        foreach (var (hinge, z, _) in _doors) hinge.Rotation = new Vector3(0, (z < 0 ? 1 : -1) * Mathf.Pi / 2 * .92f * k, 0);
    }
    private static readonly float W = (float)RinkGeometry.Width;
    /// <summary>The order the bench fills: from its middle out, the seat in front of the tunnel's passage last.</summary>
    internal static readonly int[] BenchSlotOrder = Enumerable.Range(0, BenchSlots).Select(k => BenchSlots / 2 + (k % 2 == 0 ? k / 2 : -(k + 1) / 2)).Where(c => c != GapSlot).Append(GapSlot).ToArray();
    /// <summary>A seat on a team's bench (arenaBenches.ts benchSeat): the home bench left of centre (x −6), the visitors' right; facing the ice.</summary>
    internal static Vector3 BenchSeat(int side, int slot)
    {
        float span = (float)(RinkGeometry.BenchFrontMax - RinkGeometry.BenchFrontMin) - .9f, cx = (side == 1 ? 1 : -1) * (float)((RinkGeometry.BenchFrontMin + RinkGeometry.BenchFrontMax) / 2);
        return new Vector3(cx - span / 2 + span * (Math.Clamp(slot, 0, BenchSlots - 1) + .5f) / BenchSlots, BenchFloor, -(W / 2 + 1.43f));
    }
    private static double D(JsonNode? n, double fallback = 0) => n is JsonValue v && v.TryGetValue<double>(out double d) && double.IsFinite(d) ? d : fallback;

    private void Sync()
    {
        using var _prof = PerfMeter.Scope("3D-кадр");
        _seen.Clear();
        foreach (var fig in _figures.Values) fig.Driven = Driven;
        string? carrier = _frame?["carrier"]?.GetValue<string>();
        string? prevCarrier = _carrier;
        // the puck left his stick: a shot or a pass shows in its speed over the next frames
        if (_carrier != null && carrier == null) { _released = _carrier; _releaseFrames = 4; _pickupT = 1; }
        else if (carrier != null) _released = null;
        if (carrier != null && carrier != prevCarrier && _puckHasPos && !_faceoff && !Driven)
        {
            _pickupFrom = _puckWorld; _pickupT = 0;
            if (_figures.TryGetValue(carrier, out var pf) && pf.World.DistanceTo(_pickupFrom) > .35f)
                pf.PickupReach = 1f;
        }
        _carrier = carrier; if (carrier != null) _lastCarrier = carrier;
        if (_frame?["skaters"] is JsonArray skaters)
            foreach (var s in skaters)
            {
                if (s is not JsonObject o || o["pos"] is not JsonObject p) continue;
                string id = o["id"]?.GetValue<string>() ?? ""; if (id.Length == 0) continue;
                int side = o["side"]?.GetValue<int>() ?? 0; bool goalie = o["goalie"]?.GetValue<bool>() == true;
                if (!_figures.TryGetValue(id, out var fig))
                {
                    fig = new Figure(_kits[side == 1 ? 1 : 0], _kits3d[side == 1 ? 1 : 0], goalie, NumberOf(id), _hands.GetValueOrDefault(id, 'L')) { Driven = Driven }; fig.Node.Name = "Skater_" + id.Replace("/", "_").Replace(":", "_");
                    _world.AddChild(fig.Node); _figures[id] = fig;
                }
                _seen.Add(id); fig.Side = side;
                bool inBox = o["box"]?.GetValue<bool>() == true;
                fig.Node.Visible = true; _benchSlot.Remove(id);
                var w = LiveCameras.ToWorld(D(p["x"], 50), D(p["y"], 50), 0);
                if (inBox)
                {
                    // in the penalty box: sat on its bench where the match put him (career-play.js boxSeat), facing the ice
                    fig.Seated = true; fig.Place(new Vector3((float)w.X, BenchFloor, (float)Math.Max(w.Z, W / 2 + 1.3f)), new Vector2(0, -1), 0, false, false, snap: true);
                    fig.Act = new PlayerFigure3D.Action { Sit = true };
                    continue;
                }
                fig.Seated = false; _onIce.Add(id);
                Vector2? heading = o["dir"] is JsonObject d ? new Vector2((float)D(d["x"]), (float)D(d["y"])) : null;
                // Action vectors (notably staggerDir) are in this frame's body space too. Use the
                // incoming recorded heading, not the previous frame's, before Place snaps the rig.
                float frameHeading = heading is Vector2 h && h.LengthSquared() > .0004f ? Mathf.Atan2(-h.Y, h.X) : fig.Heading;
                var act = ActionOf(o, frameHeading);
                // A replay poses exactly the frame it shows (like the web reference's group.rotation.y per frame):
                // the body faces the frame's own heading at every moment — the start, a pause, a seek, slow motion, a
                // video frame — instead of lerping a stale heading toward the current one.
                fig.Place(new Vector3((float)w.X, 0, (float)w.Z), heading, act.Fall, o["ctrl"]?.GetValue<bool>() == true, carrier == id,
                    act.FallKind, act.FallSide, act.Move == "dive", snap: Driven);
                if (fig.Rig != null) fig.Rig.ReplayBoost = ReplayBoost;
                fig.Act = act;
                fig.FightWin = act.Move == "fight" && o["fightWin"] is JsonValue fwv && fwv.TryGetValue<bool>(out var fwb) && fwb;
            }
        PairFighters();
        // the men who have been on the ice and are not now: on their team's bench (seated from its middle out)
        foreach (var (id, fig) in _figures)
        {
            if (_seen.Contains(id)) continue;
            if (_frame == null || !_onIce.Contains(id)) { fig.Node.Visible = false; continue; }
            if (!_benchSlot.TryGetValue(id, out int slot))
            {
                slot = -1;
                for (int k = 0; k < BenchSlots && slot < 0; k++)
                {
                    int cand = BenchSlotOrder[k];
                    bool taken = false;
                    foreach (var e in _benchSlot)
                        if (e.Value == cand && _figures.TryGetValue(e.Key, out var other) && other.Side == fig.Side) { taken = true; break; }
                    if (!taken) slot = cand;
                }
                if (slot < 0) { fig.Node.Visible = false; continue; }
                _benchSlot[id] = slot;
            }
            fig.Node.Visible = true; fig.Seated = true;
            fig.Place(BenchSeat(fig.Side, slot), new Vector2(0, 1), 0, false, false, snap: true);
            fig.Act = new PlayerFigure3D.Action { Sit = true };
        }
        bool faceoff = _frame?["faceoff"]?.GetValue<bool>() == true;
        bool faceoffStart = faceoff && !_faceoff; _faceoff = faceoff;
        if (_frame?["puck"] is JsonObject puck)
        {
            var pw = LiveCameras.ToWorld(D(puck["x"], 50), D(puck["y"], 50), Math.Max(0, D(puck["h"])));
            var tp = new Vector3((float)pw.X, (float)pw.Y, (float)pw.Z);
            ulong now = Now();
            _puckCarried = carrier != null;
            bool snap = !_puckHasPos || Driven || faceoffStart || _puckCarried || tp.DistanceTo(_puckTarget) > 5.0f;
            _puck.Visible = true;
            if (snap)
            {
                _puckTarget = _puckWorld = _puckPrev = tp;
                _puck.Position = tp;
                _puckVel = Vector2.Zero; _puckSpeed = 0;
                _trailPts.Clear();
                _puckHasPos = true;
            }
            else
            {
                double gap = _puckAt == 0 ? 0 : Math.Clamp((now - _puckAt) / 1e6, 0.008, 0.25);
                if (gap > 0)
                {
                    var vel = new Vector2(tp.X - _puckTarget.X, tp.Z - _puckTarget.Z) / (float)gap;
                    float inst = vel.Length();
                    _puckSpeed = _puckSpeed + (inst - _puckSpeed) * .55;
                    // a loose fast puck turned sharply by a skater's blade: a deflection — he tips it (not the goalie's save)
                    if (carrier == null && _released == null && IsDeflection(_puckVel, vel) && tp.Y < 1.2f && TipperNear(tp) is Figure tipper)
                    {
                        tipper.Rig?.Tip();
                        _shake = Math.Max(_shake, .04f);
                    }
                    _puckVel = vel;
                }
                _puckPrev = _puckTarget;
                _puckTarget = tp;
            }
            _puckAt = now;
            UpdatePuckShadow();
            if (_released != null && (_puckSpeed > 15 || --_releaseFrames <= 0))
            {
                if (_puckSpeed > 6 && _figures.TryGetValue(_released, out var shooter))
                {
                    shooter.Rig?.Release((float)_puckSpeed, _puckTarget.Y);
                    if (_puckSpeed > 26) _shake = Math.Max(_shake, .07f);
                }
                _released = null;
            }
        }
        else { _puck.Visible = false; _trail.Visible = false; _puckShadow.Visible = false; _trailPts.Clear(); _puckHasPos = false; _puckSpeed = 0; }
        // A driven replay already contains each body's recorded facing. In live play the
        // goalie may additionally turn toward the puck; never overwrite replay data here.
        if (_puck.Visible && !Driven) AimGoalies();
        SyncCrew();
        if (LiveShootoutRink.PositionForAim(_aimMarker) is Vector2 target)
        {
            var aw = LiveCameras.ToWorld(target.X, target.Y, 0); double charge = Math.Clamp(D(_aimMarker?["charge"]), 0, 1);
            _aim.Visible = true; _aim.Position = new Vector3((float)aw.X, 0, (float)aw.Z); _aim.Scale = Vector3.One * (float)(1 + charge * .6);
        }
        else _aim.Visible = false;
    }

    private Vector3 _lastTrailPt; private bool _trailShown;
    private void UpdatePuckShadow()
    {
        if (!_puck.Visible) { _puckShadow.Visible = false; return; }
        _puckShadow.Visible = true;
        _puckShadow.Position = new Vector3(_puckWorld.X, .004f, _puckWorld.Z);
        float s = 1f + Mathf.Clamp(_puckWorld.Y * .65f, 0f, 1.2f);
        _puckShadow.Scale = new Vector3(s, 1f, s);
    }

    private void UpdatePuckTrail(ulong now)
    {
        if (_trailPts.Count > 0 && _puckWorld.DistanceTo(_lastTrailPt) > 3.5f) _trailPts.Clear();
        if (_trailPts.Count == 0 || _puckWorld.DistanceTo(_lastTrailPt) > .04f)
        {
            _trailPts.Add((now, _puckWorld));
            _lastTrailPt = _puckWorld;
        }
        int drop = 0;
        while (drop < _trailPts.Count && now - _trailPts[drop].T > 165_000) drop++;
        if (drop > 0) _trailPts.RemoveRange(0, drop);
        int count = _trailPts.Count;
        bool show = _puckSpeed > 12 && count > 1;
        if (!show)
        {
            // Avoid calling ClearSurfaces() every frame when no trail is visible (huge mobile GPU stall avoidance).
            if (_trailShown) { _trailMesh.ClearSurfaces(); _trail.Visible = false; _trailShown = false; }
            return;
        }
        _trailMesh.ClearSurfaces();
        _trailShown = true;
        if (show)
        {
            // Warm gold ribbon on hard shots, crisp ice-blue on fast passes
            var baseColor = _puckSpeed > 22 ? Color.FromHtml("#ffc84a") : Color.FromHtml("#8ce0ff");
            _trailMesh.SurfaceBegin(Godot.Mesh.PrimitiveType.TriangleStrip);
            for (int i = 0; i < count; i++)
            {
                float t = count <= 1 ? 1f : i / (float)(count - 1);
                var p = _trailPts[i].P + new Vector3(0, .022f, 0);
                var dir = i == 0 ? (_trailPts[1].P - _trailPts[0].P) : (_trailPts[i].P - _trailPts[i - 1].P);
                var side = new Vector3(-dir.Z, 0, dir.X);
                if (side.LengthSquared() < 1e-6f) side = Vector3.Right; else side = side.Normalized();
                float halfW = Mathf.Lerp(.008f, _puckSpeed > 22 ? .068f : .048f, t);
                var col = new Color(baseColor, t * t * (_puckSpeed > 22 ? .72f : .48f));
                _trailMesh.SurfaceSetColor(col); _trailMesh.SurfaceAddVertex(p + side * halfW);
                _trailMesh.SurfaceSetColor(col); _trailMesh.SurfaceAddVertex(p - side * halfW);
            }
            _trailMesh.SurfaceEnd();
        }
        _trail.Visible = show;
    }

    /// <summary>A stable camera up vector, including the vertical singularity. Projecting world-up onto
    /// the image plane keeps the far side at the top without a threshold flip; the horizontal viewing
    /// direction is its continuous limit when the view is exactly vertical.</summary>
    internal static Vector3 CameraUp(Vector3 pos, Vector3 look)
    {
        var view = look - pos;
        if (view.LengthSquared() <= 1e-12f) return Vector3.Up;
        view = view.Normalized();
        var up = Vector3.Up - view * view.Dot(Vector3.Up);
        if (up.LengthSquared() > 1e-8f) return up.Normalized();
        var horizontal = new Vector3(view.X, 0, view.Z);
        if (horizontal.LengthSquared() <= 1e-8f) return Vector3.Forward;
        // Looking down and up have opposite continuous limits of projected world-up.
        return (-Math.Sign(view.Y) * horizontal).Normalized();
    }

    /// <summary>The camera follows the smoothed puck like the original's live picture; the dynamic one also reads its speed.</summary>
    private void ApplyCamera(double dt, bool snap)
    {
        using var _prof = PerfMeter.Scope("камера"); 
        var target = new Vector2(_puck.Position.X, _puck.Position.Z);
        if (!_hasFocus || snap) { _focus = target; _lastPuck = target; _hasFocus = true; }
        if (dt > 0)
        {
            double sp = (target - _lastPuck).Length() / dt; _lastPuck = target;
            _speed += (Math.Min(sp, 40) - _speed) * Math.Min(1, dt * 2.8);
            double follow = 3.8 + Math.Min(2.4, _speed * .08);
            _focus += (target - _focus) * (float)Math.Min(1, dt * follow);
        }
        var size = _direct ? DirectRenderSize : (_viewport?.Size ?? Vector2I.Zero); double aspect = size.Y > 0 ? (double)size.X / size.Y : Size.Y > 0 ? (double)Size.X / Size.Y : 16.0 / 9;
        var pose = PoseOverride?.Invoke(aspect) ?? CelebrationPose(dt, snap) ?? LiveCameras.Of(CameraMode, _focus.X, _focus.Y, Zoom, aspect, Attack, _speed);
        // Improve near-board framing on live cameras WITHOUT touching LiveCameras parity math.
        if (!Driven && PoseOverride == null && CelebrationOf == null)
        {
            double px = _focus.X, pz = _focus.Y, az = Math.Abs(pz);
            if (CameraMode == "vertical")
            {
                // "vertical" looks ALONG X (attack direction), NOT across Z!
                // Keep Z tightly centered (never swing left/right toward side walls!).
                // Instead, pull X back behind the puck and aim directly at _focus.X with extra height so the near/bottom end board stays 100% visible!
                double att = Attack < 0 ? -1 : 1;
                double nearEnd = -att * px; // positive when play is in the defending end (bottom of screen)
                double backExtra = nearEnd > 6 ? (nearEnd - 6) * 0.25 : 0;
                double lift = nearEnd > 4 ? (nearEnd - 4) * 0.16 : 0;
                double camX = Math.Clamp(pose.Pos.X - att * backExtra, -34.5, 34.5);
                double camZ = Math.Clamp(pz * 0.34, -4.8, 4.8);
                double lookX = Math.Clamp(px + att * 2.2, -29.0, 29.0);
                double lookZ = Math.Clamp(pz * 0.45, -6.5, 6.5);
                pose = new LiveCameras.Pose(
                    new(camX, pose.Pos.Y + lift, camZ),
                    new(lookX, 0.15, lookZ),
                    Math.Min(78, pose.Fov + (nearEnd > 8 ? 4 : 0)));
            }
            else if (az > 5.0 && CameraMode is "broadcast" or "dynamic" or "high" or "zone")
            {
                double extra = (az - 5.0) * 0.65 * Math.Sign(pz);
                double lift = pz > 5.0 ? (pz - 5.0) * 0.32 : 0;
                pose = new LiveCameras.Pose(
                    new(pose.Pos.X, pose.Pos.Y + lift, pose.Pos.Z),
                    new(pose.Look.X, pose.Look.Y, Math.Clamp(pose.Look.Z + extra, -13.8, 13.8)),
                    pose.Fov);
            }
        }
        pose = ApplyFaceoffCamera(pose);
        LastPose = pose;
        _camera.Fov = (float)pose.Fov;
        var pos = new Vector3((float)pose.Pos.X, (float)pose.Pos.Y, (float)pose.Pos.Z); var look = new Vector3((float)pose.Look.X, (float)pose.Look.Y, (float)pose.Look.Z);
        // Never switch to +x at the vertical singularity: that rotates/mirrors the rink.
        var up = CameraUp(pos, look);
        if (_camera.IsInsideTree()) _camera.LookAtFromPosition(pos, look, up);
        // which way the picture looks along the ice, snapped to the rink's axes (the sticks turn with it)
        var f = look - pos; f.Y = 0;
        if (f.LengthSquared() > 1e-6f) ScreenTurn = Math.Abs(f.X) > Math.Abs(f.Z) ? (f.X > 0 ? 1 : -1) : (f.Z < 0 ? 0 : 2);
    }
    /// <summary>The camera's look along the ice (PlayMatch framePad / screenToRink): 0 — across from the near side
    /// (screen right is +x, screen down +y), ±1 — along the rink toward ±x, 2 — across from the far side.</summary>
    internal int ScreenTurn { get; private set; }

    /* ---------------- the arena ---------------- */

    private static StandardMaterial3D Mat(Color c, bool unshaded = false, bool transparent = false) => new()
    {
        AlbedoColor = c, Roughness = .8f,
        ShadingMode = unshaded ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
        Transparency = transparent || c.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
        CullMode = transparent || c.A < 1 ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back,
    };
    internal static MeshInstance3D Mesh(Godot.Mesh mesh, Color color, Vector3 at, bool unshaded = false) =>
        new() { Mesh = mesh, MaterialOverride = Mat(color, unshaded), Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };

    private MeshInstance3D? _concreteFloor;
    private bool _outdoor;
    internal bool Outdoor => _outdoor;
    internal void SetOutdoor(bool outdoor)
    {
        if (_outdoor == outdoor) return;
        _outdoor = outdoor;
        ApplyArenaEnvironment();
        if (_concreteFloor != null) _concreteFloor.Visible = !outdoor;
        if (_arena != null) { _arena.Outdoor = outdoor; _arena.Dress(_homeClub, _awayClub); }
    }
    private void ApplyArenaEnvironment()
    {
        if (_env == null) return;
        bool mobile = OS.HasFeature("mobile");
        if (_outdoor)
        {
            bool light = UiTheme.IsLight;
            _env.BackgroundColor = light ? Color.FromHtml("#9bc4e8") : Color.FromHtml("#10243d");
            _env.AmbientLightColor = light ? Color.FromHtml("#dceaf8") : Color.FromHtml("#b6cde8");
            _env.AmbientLightEnergy = light ? (mobile ? .64f : .54f) : (mobile ? .58f : .48f);
            _env.TonemapExposure = light ? .88f : .96f;
            if (_lights.Count > 0) _lights[0].LightEnergy = light ? (mobile ? .88f : .78f) : (mobile ? 1.0f : .92f);
            if (_lights.Count > 1) _lights[1].LightEnergy = light ? (mobile ? .42f : .34f) : (mobile ? .50f : .40f);
            if (_lights.Count > 2) _lights[2].LightEnergy = light ? .14f : .20f;
        }
        else
        {
            _env.BackgroundColor = Color.FromHtml("#0b1420");
            _env.AmbientLightColor = Color.FromHtml("#c8d8ea");
            _env.AmbientLightEnergy = mobile ? .62f : .5f;
            _env.TonemapExposure = 1.0f;
            if (_lights.Count > 0) _lights[0].LightEnergy = mobile ? 1.10f : 1.0f;
            if (_lights.Count > 1) _lights[1].LightEnergy = mobile ? .56f : .44f;
            if (_lights.Count > 2) _lights[2].LightEnergy = .22f;
        }
    }

    private void BuildArena()
    {
        const float L = (float)RinkGeometry.Length, W = (float)RinkGeometry.Width;
        bool mobile = OS.HasFeature("mobile");
        _outdoor = SeasonalTheme.IsOutdoorSelected();
        ApplyArenaEnvironment();
        // Ice with the IIHF markings baked into one texture and glossy broadcast sheen (skip double-BRDF clearcoat and 16x aniso on mobile).
        var ice = new MeshInstance3D { Name = "Ice", Mesh = IceMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        ice.MaterialOverride = new StandardMaterial3D
        {
            AlbedoTexture = IceTexture(), AlbedoColor = Color.FromHtml("#d5e1ed"), Roughness = .34f, Metallic = .03f, MetallicSpecular = .28f,
            ClearcoatEnabled = !mobile, Clearcoat = .12f, ClearcoatRoughness = .38f,
            // Opaque (no AlphaScissor/discard): keeps hardware Early-Z / HSR active on mobile tile GPUs across the whole ice sheet.
            // The rounded mesh is double-sided so its winding cannot hide the ice on a different Godot renderer.
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            TextureFilter = mobile ? BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps : BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        };
        _world.AddChild(ice);
        // The floor under everything; hidden in outdoor Winter Classic mode so the snowy ground shows through.
        _concreteFloor = Mesh(new PlaneMesh { Size = new Vector2(L + 60, W + 60) }, Color.FromHtml("#0d1620"), new Vector3(0, -.03f, 0), unshaded: true);
        _concreteFloor.Name = "ConcreteFloor"; _concreteFloor.Visible = !_outdoor;
        _world.AddChild(_concreteFloor);
        _arena = new Arena3D { Name = "Bowl", Outdoor = _outdoor }; _world.AddChild(_arena); _arena.Dress(_homeClub, _awayClub);
        _arena.WallCutawayChanged += (near, far, left, right) =>
        {
            foreach (var n in _boardsNear) n.Visible = !near;
            foreach (var n in _boardsFar) n.Visible = !far;
            foreach (var n in _boardsLeft) n.Visible = !left;
            foreach (var n in _boardsRight) n.Visible = !right;
            if (_curbNear != null) _curbNear.Visible = near;
            if (_curbFar != null) _curbFar.Visible = far;
        };
        // Low translucent ice-edge guide curbs shown only when the solid near/far wall is cut away for the camera.
        var curbMat = Mat(new Color(.55f, .82f, 1f, .24f), transparent: true);
        float straightLen = L - (float)RinkGeometry.Corner * 2 + 2.0f;
        _curbNear = new MeshInstance3D { Name = "BoardCurbNear", Mesh = new BoxMesh { Size = new Vector3(straightLen, .14f, .08f) }, MaterialOverride = curbMat, Position = new Vector3(0, .07f, W / 2), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _curbFar = new MeshInstance3D { Name = "BoardCurbFar", Mesh = new BoxMesh { Size = new Vector3(straightLen, .14f, .08f) }, MaterialOverride = curbMat, Position = new Vector3(0, .07f, -W / 2), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _world.AddChild(_curbNear); _world.AddChild(_curbFar);
        void TagWall(Node3D node, float x, float z)
        {
            float c = (float)RinkGeometry.Corner;
            if (z > W / 2 - 2.2f && Math.Abs(x) < L / 2 - c + 1.0f) _boardsNear.Add(node);
            else if (z < -(W / 2 - 2.2f) && Math.Abs(x) < L / 2 - c + 1.0f) _boardsFar.Add(node);
            else if (x < -(L / 2 - 2.5f) && Math.Abs(z) < W / 2 - c + 2.0f) _boardsLeft.Add(node);
            else if (x > L / 2 - 2.5f && Math.Abs(z) < W / 2 - c + 2.0f) _boardsRight.Add(node);
        }
        // Boards (white with the yellow kick plate) and glass along the rounded outline.
        // On mobile, unshaded boards/kickplate/glass + back-face culled glass boxes eliminate double alpha-blend
        // and PerPixel PBR lighting across ~30 wall segments (kills the +2.3 ms GPU spike when viewing the stands).
        bool mobileWall = OS.HasFeature("mobile");
        var boardMat = Mat(Color.FromHtml("#eef2f5"), unshaded: mobileWall);
        var kickMat = Mat(Color.FromHtml("#f2c230"), unshaded: mobileWall);
        var glassMat = Mat(new Color(.75f, .88f, 1f, .13f), unshaded: mobileWall, transparent: true);
        if (mobileWall) glassMat.CullMode = BaseMaterial3D.CullModeEnum.Back;
        var outline = Outline();
        // the doors in the boards (arenaBenches.ts DOORS): two per bench, the officials' beside the visitors' penalty box
        // (here at x 7.3 — this rink's boxes run 3…6.5 m out from centre); the straight boards leave a gap for each
        var doorGaps = new List<(float X, int Z)>();
        foreach (float x0 in MatchIntro.BenchX.Select(v => (float)v)) foreach (int sx in new[] { -1, 1 }) doorGaps.Add((x0 + sx * 3.7f, -1));
        doorGaps.Add(((float)MatchIntro.OfficialsDoorX, 1));
        var segs = new List<(Vector2 A, Vector2 B)>();
        for (int i = 0; i < outline.Count; i++)
        {
            var a0 = outline[i]; var b0 = outline[(i + 1) % outline.Count];
            if (Math.Abs(a0.Y - b0.Y) > 1e-3f) { segs.Add((a0, b0)); continue; }
            int zs = a0.Y < 0 ? -1 : 1; float lo = Math.Min(a0.X, b0.X), hi = Math.Max(a0.X, b0.X), from = lo;
            foreach (var g in doorGaps.Where(g => g.Z == zs && g.X > lo && g.X < hi).OrderBy(g => g.X))
            {
                segs.Add((new Vector2(from, a0.Y), new Vector2(g.X - DoorHalf, a0.Y))); from = g.X + DoorHalf;
                var hinge = new Node3D { Name = "Door_" + (zs < 0 ? "Bench" : "Officials") + "_" + g.X.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), Position = new Vector3(g.X - DoorHalf, 0, a0.Y) };
                hinge.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(DoorHalf * 2 - .02f, (float)RinkGeometry.BoardsHeight, .1f) }, MaterialOverride = boardMat, Position = new Vector3(DoorHalf, (float)RinkGeometry.BoardsHeight / 2, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                hinge.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(DoorHalf * 2 - .02f, .2f, .105f) }, MaterialOverride = kickMat, Position = new Vector3(DoorHalf, .1f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                _world.AddChild(hinge); _doors.Add((hinge, zs, g.X)); TagWall(hinge, g.X, a0.Y);
            }
            segs.Add((new Vector2(from, a0.Y), new Vector2(hi, a0.Y)));
        }
        // Batch static boards/kickplates/glass per visibility bucket (near / far / two ends / corners) into 15 ArrayMeshes instead of ~144 MeshInstance3Ds.
        int WallBucket(float x, float z)
        {
            float c = (float)RinkGeometry.Corner;
            if (z > W / 2 - 2.2f && Math.Abs(x) < L / 2 - c + 1.0f) return 0;
            if (z < -(W / 2 - 2.2f) && Math.Abs(x) < L / 2 - c + 1.0f) return 1;
            // Keep the two ends independent. The old three-bucket version lumped them together and,
            // more importantly, never registered that batch with either cutaway list.
            if (x < -(L / 2 - 2.5f) && Math.Abs(z) < W / 2 - c + 2.0f) return 2;
            if (x > L / 2 - 2.5f && Math.Abs(z) < W / 2 - c + 2.0f) return 3;
            return 4; // rounded corners / any remaining wall segment
        }
        var boardSt = new SurfaceTool[5]; var kickSt = new SurfaceTool[5]; var glassSt = new SurfaceTool[5];
        var boardHas = new bool[5]; var kickHas = new bool[5]; var glassHas = new bool[5];
        for (int b = 0; b < 5; b++)
        {
            boardSt[b] = new SurfaceTool(); boardSt[b].Begin(Godot.Mesh.PrimitiveType.Triangles);
            kickSt[b] = new SurfaceTool(); kickSt[b].Begin(Godot.Mesh.PrimitiveType.Triangles);
            glassSt[b] = new SurfaceTool(); glassSt[b].Begin(Godot.Mesh.PrimitiveType.Triangles);
        }
        static void AppendBox(SurfaceTool st, Vector3 size, Vector3 pos, float yaw)
        {
            var arr = new BoxMesh { Size = size }.GetMeshArrays();
            var verts = arr[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
            var norms = arr[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array();
            var idx = arr[(int)Godot.Mesh.ArrayType.Index].AsInt32Array();
            var basis = new Basis(Vector3.Up, yaw);
            foreach (int k in idx)
            {
                st.SetNormal(basis * norms[k]);
                st.AddVertex(pos + basis * verts[k]);
            }
        }
        foreach (var (a, b) in segs)
        {
            var mid = (a + b) / 2; float len = a.DistanceTo(b) + .02f; if (len < .05f) continue;
            float yaw = Mathf.Atan2(-(b.Y - a.Y), b.X - a.X);
            int bk = WallBucket(mid.X, mid.Y);
            AppendBox(boardSt[bk], new Vector3(len, (float)RinkGeometry.BoardsHeight, .12f), new Vector3(mid.X, (float)RinkGeometry.BoardsHeight / 2, mid.Y), yaw);
            boardHas[bk] = true;
            AppendBox(kickSt[bk], new Vector3(len, .2f, .125f), new Vector3(mid.X, .1f, mid.Y), yaw);
            kickHas[bk] = true;
            float top = (float)RinkGeometry.GlassTop(mid.X, mid.Y), glassH = top - (float)RinkGeometry.BoardsHeight;
            if (glassH > .05f)
            {
                AppendBox(glassSt[bk], new Vector3(len, glassH, .03f), new Vector3(mid.X, (float)RinkGeometry.BoardsHeight + glassH / 2, mid.Y), yaw);
                glassHas[bk] = true;
            }
        }
        void AddWallBatch(int bk, SurfaceTool st, bool has, Material mat, string kind)
        {
            if (!has) return;
            var mi = new MeshInstance3D { Name = $"Wall{bk}_{kind}", Mesh = st.Commit(), MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _world.AddChild(mi);
            if (bk == 0) _boardsNear.Add(mi);
            else if (bk == 1) _boardsFar.Add(mi);
            else if (bk == 2) _boardsLeft.Add(mi);
            else if (bk == 3) _boardsRight.Add(mi);
        }
        for (int bk = 0; bk < 5; bk++)
        {
            AddWallBatch(bk, boardSt[bk], boardHas[bk], boardMat, "boards");
            AddWallBatch(bk, kickSt[bk], kickHas[bk], kickMat, "kick");
            AddWallBatch(bk, glassSt[bk], glassHas[bk], glassMat, "glass");
        }
        // The players' benches on the −z side, the penalty boxes opposite them across the ice (arenaBenches.ts): a rubber
        // floor behind the boards, the bench (seat .48 m over the floor) along a back wall; the boxes walled at the ends.
        var floorMat = Mat(Color.FromHtml("#23272e")); var seatMat = Mat(Color.FromHtml("#3a4c66")); var wallMat = Mat(Color.FromHtml("#1b2533"));
        void Block(Vector3 size, Vector3 at, Material m) => _world.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = m, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        foreach (int dir in new[] { -1, 1 })
        {
            float cx = dir * (float)((RinkGeometry.BenchFrontMin + RinkGeometry.BenchFrontMax) / 2), blen = (float)(RinkGeometry.BenchFrontMax - RinkGeometry.BenchFrontMin);
            float wb = W / 2 + .06f; // the back of the boards
            Block(new Vector3(blen, BenchFloor, 3.1f), new Vector3(cx, BenchFloor / 2, -(wb + 1.55f)), floorMat);
            // the bench and its back wall with the passage the players walk through from the tunnel (arenaBenches.ts
            // TUNNEL.gapX, SEAT_GAP): a gap in the seat in front of it, a doorway in the wall; the tunnel to the stands behind
            float gx = (float)MatchIntro.TunnelGapX(dir < 0 ? 0 : 1), seatL = cx - (blen - .3f) / 2, seatR = cx + (blen - .3f) / 2;
            float gapL = gx - (float)SeatGap, gapR = gx + (float)SeatGap;
            Block(new Vector3(gapL - seatL, PlayerFigure3D.SeatHeight, .44f), new Vector3((seatL + gapL) / 2, BenchFloor + PlayerFigure3D.SeatHeight / 2, -(W / 2 + 1.72f)), seatMat);
            Block(new Vector3(seatR - gapR, PlayerFigure3D.SeatHeight, .44f), new Vector3((gapR + seatR) / 2, BenchFloor + PlayerFigure3D.SeatHeight / 2, -(W / 2 + 1.72f)), seatMat);
            float wallL = cx - blen / 2, wallR = cx + blen / 2, doorL = gx - .6f, doorR = gx + .6f;
            Block(new Vector3(doorL - wallL, 1.25f, .1f), new Vector3((wallL + doorL) / 2, BenchFloor + .62f, -(W / 2 + 2.62f)), wallMat);
            Block(new Vector3(wallR - doorR, 1.25f, .1f), new Vector3((doorR + wallR) / 2, BenchFloor + .62f, -(W / 2 + 2.62f)), wallMat);
            float tz0 = W / 2 + 2.67f, tz1 = W / 2 + 5.02f, tl = tz1 - tz0;
            Block(new Vector3(1.3f, BenchFloor, tl), new Vector3(gx, BenchFloor / 2, -(tz0 + tl / 2)), floorMat);
            foreach (int sx in new[] { -1, 1 }) Block(new Vector3(.12f, 2.3f, tl), new Vector3(gx + sx * .71f, 1.15f, -(tz0 + tl / 2)), wallMat);
            Block(new Vector3(1.54f, .12f, tl), new Vector3(gx, 2.36f, -(tz0 + tl / 2)), wallMat);
            // the tunnel's mouth in the stands: dark, lit a little from inside
            _world.AddChild(new MeshInstance3D { Name = "TunnelMouth" + (dir < 0 ? "Home" : "Away"), Mesh = new BoxMesh { Size = new Vector3(1.3f, 2.3f, .05f) }, MaterialOverride = Mat(Color.FromHtml("#05080c"), unshaded: true), Position = new Vector3(gx, 1.15f, -(tz1 + .02f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            _world.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.1f, .05f, .05f) }, MaterialOverride = Mat(Color.FromHtml("#ffe9b0"), unshaded: true), Position = new Vector3(gx, 2.25f, -(tz1 - .1f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            // the coaches standing behind the players (arenaBenches.ts COACH_DX, COACH_Z): the head coach with the line card
            int team = dir < 0 ? 0 : 1; float[] dxs = { -2.4f, 1.2f, 2.6f };
            for (int k = 0; k < 3; k++)
            {
                var coach = CoachFigure.Make(k == 0 ? CoachFigure.Pose.Point : k == 1 ? CoachFigure.Pose.Clip : CoachFigure.Pose.Cross, k == 1, team * 3 + k + 1, Color.FromHtml(team == 0 ? "#8a1c24" : "#1c3a8a"));
                coach.Position = new Vector3(cx + dxs[k], BenchFloor, -(W / 2 + 2.15f)); _world.AddChild(coach); _coaches.Add((team, coach)); _coachHome.Add(coach.Position);
            }
            // the penalty box: from its door (x ±3) out along the boards
            float bx = dir * 4.75f, blenB = 3.5f;
            Block(new Vector3(blenB, BenchFloor, 2.1f), new Vector3(bx, BenchFloor / 2, wb + 1.05f), floorMat);
            Block(new Vector3(blenB - .2f, PlayerFigure3D.SeatHeight, .44f), new Vector3(bx, BenchFloor + PlayerFigure3D.SeatHeight / 2, W / 2 + 1.62f), seatMat);
            Block(new Vector3(blenB, 1.25f, .1f), new Vector3(bx, BenchFloor + .62f, W / 2 + 1.95f), wallMat);
            foreach (float end in new[] { -1f, 1f })
            {
                var pGlass = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.04f, 1.1f, 1.9f) }, MaterialOverride = glassMat, Position = new Vector3(bx + end * blenB / 2, (float)RinkGeometry.BoardsHeight + .55f, wb + .95f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                _world.AddChild(pGlass); _boardsNear.Add(pGlass);
            }
        }
        // the officials' corridor: from their door back under the stands (a dark passage between low walls)
        {
            float ox = (float)MatchIntro.OfficialsDoorX, oz0 = W / 2 + .1f, oz1 = W / 2 + 5.02f, ol = oz1 - oz0;
            Block(new Vector3(1.3f, BenchFloor, ol), new Vector3(ox, BenchFloor / 2, oz0 + ol / 2), floorMat);
            foreach (int sx in new[] { -1, 1 }) Block(new Vector3(.1f, 1.25f, ol - .1f), new Vector3(ox + sx * .7f, BenchFloor + .62f, oz0 + .1f + (ol - .1f) / 2), wallMat);
            _world.AddChild(new MeshInstance3D { Name = "OfficialsCorridor", Mesh = new BoxMesh { Size = new Vector3(1.3f, 2.3f, .05f) }, MaterialOverride = Mat(Color.FromHtml("#05080c"), unshaded: true), Position = new Vector3(ox, 1.15f, oz1 + .02f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        // the timekeepers' desk between the boxes
        Block(new Vector3(2.2f, .9f, .6f), new Vector3(0, .45f, W / 2 + 1.0f), wallMat);
        // Pro IIHF/NHL Nets: glossy enamel red tubular posts/crossbar, curved D-frame base & top bars, center spine, white skirting, diamond twine netting & goal light lamp.
        var postMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#d91c2b"), Roughness = .24f, Metallic = .34f, ClearcoatEnabled = !mobile, Clearcoat = .5f, ClearcoatRoughness = .22f };
        var skirtMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#eef2f6"), Roughness = .6f };
        var netTex = NettingTexture();
        var netMat = new StandardMaterial3D
        {
            AlbedoTexture = netTex, AlbedoColor = new Color(1, 1, 1, .9f), Roughness = .85f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            TextureFilter = mobile ? BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps : BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            Uv1Scale = new Vector3(4.5f, 3.2f, 1),
        };
        var sideNetMat = (StandardMaterial3D)netMat.Duplicate();
        sideNetMat.Uv1Scale = new Vector3(3.0f, 3.2f, 1);
        static void Pipe(Node3D to, Material m, Vector3 a, Vector3 b, float r = .032f)
        {
            var d = b - a; float len = d.Length(); if (len < 1e-4f) return;
            var mi = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = len, RadialSegments = 12 }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            var up = d / len;
            var refV = Math.Abs(up.Y) > .98f ? Vector3.Forward : Vector3.Up;
            var x = up.Cross(refV).Normalized();
            mi.Transform = new Transform3D(new Basis(x, up, x.Cross(up)), (a + b) * .5f);
            to.AddChild(mi);
        }
        foreach (int dir in new[] { -1, 1 })
        {
            float gx = dir * (float)(RinkGeometry.Length / 2 - RinkGeometry.GoalLine), hw = (float)RinkGeometry.GoalWidth / 2, gh = (float)RinkGeometry.GoalHeight, depth = (float)RinkGeometry.GoalDepth;
            var net = new Node3D { Name = dir < 0 ? "NetLeft" : "NetRight", Position = new Vector3(gx, 0, 0) }; _world.AddChild(net);
            // The cage is a single visibility unit like replayArena's GoalLeft/GoalRight. Its origin is on the
            // goal line (x = ±26), inside the wall partition threshold, so register it by end explicitly.
            if (dir < 0) _boardsLeft.Add(net); else _boardsRight.Add(net);
            // Front posts & crossbar + rounded top corners
            foreach (float z in new[] { -hw, hw })
            {
                Pipe(net, postMat, new Vector3(0, 0, z), new Vector3(0, gh, z), .034f);
                net.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .036f, Height = .072f, RadialSegments = 12, Rings = 6 }, MaterialOverride = postMat, Position = new Vector3(0, gh, z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            }
            Pipe(net, postMat, new Vector3(0, gh, -hw), new Vector3(0, gh, hw), .034f);
            // Back base D-frame + upper curved bar + rear vertical/angled spine
            float backD = dir * depth, midD = dir * depth * .68f, roofY = gh * .82f;
            Pipe(net, postMat, new Vector3(0, .03f, -hw), new Vector3(midD, .03f, -hw * .96f), .028f);
            Pipe(net, postMat, new Vector3(midD, .03f, -hw * .96f), new Vector3(backD, .03f, -hw * .55f), .028f);
            Pipe(net, postMat, new Vector3(backD, .03f, -hw * .55f), new Vector3(backD, .03f, hw * .55f), .028f);
            Pipe(net, postMat, new Vector3(backD, .03f, hw * .55f), new Vector3(midD, .03f, hw * .96f), .028f);
            Pipe(net, postMat, new Vector3(midD, .03f, hw * .96f), new Vector3(0, .03f, hw), .028f);
            // Upper rear frame pipes
            Pipe(net, postMat, new Vector3(0, gh, -hw), new Vector3(midD, roofY, -hw * .9f), .025f);
            Pipe(net, postMat, new Vector3(0, gh, hw), new Vector3(midD, roofY, hw * .9f), .025f);
            Pipe(net, postMat, new Vector3(midD, roofY, -hw * .9f), new Vector3(midD, roofY, hw * .9f), .025f);
            Pipe(net, postMat, new Vector3(midD, roofY, 0), new Vector3(backD, .03f, 0), .022f);
            // Bottom white skirting around back
            net.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.028f, .14f, hw * 1.15f) }, MaterialOverride = skirtMat, Position = new Vector3(backD, .07f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            // Diamond twine netting (back, angled roof, left & right sides)
            net.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(hw * 2, roofY) }, MaterialOverride = netMat, Position = new Vector3(backD * .86f, roofY * .5f, 0), RotationDegrees = new Vector3(0, dir < 0 ? 90 : -90, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            var roofAlong = new Vector3(midD, roofY - gh, 0); float roofLen = roofAlong.Length();
            var rbx = roofAlong / Math.Max(1e-4f, roofLen); var rby = Vector3.Back; var rbz = rbx.Cross(rby).Normalized();
            net.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(roofLen, hw * 2) }, MaterialOverride = netMat, Transform = new Transform3D(new Basis(rbx, rby, rbz), new Vector3(midD * .5f, (gh + roofY) * .5f, 0)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            foreach (float z in new[] { -hw, hw })
                net.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(depth * .86f, gh * .88f) }, MaterialOverride = sideNetMat, Position = new Vector3(depth * dir * .43f, gh * .44f, z * .97f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            // Goal light lamp behind the net on the back glass rail (flares bright red when scored!)
            var lightMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#5a0f18"), Emission = Color.FromHtml("#ff1e30"), EmissionEnabled = false, Roughness = .2f };
            _goalLightMats[dir < 0 ? 0 : 1] = lightMat;
            float lx = dir * (float)(RinkGeometry.Length / 2 + .22f);
            _world.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.18f, .12f, .24f) }, MaterialOverride = Mat(Color.FromHtml("#151a22")), Position = new Vector3(lx, (float)RinkGeometry.BoardsHeight + .32f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            _world.AddChild(new MeshInstance3D { Name = dir < 0 ? "GoalLightLeft" : "GoalLightRight", Mesh = new CylinderMesh { TopRadius = .085f, BottomRadius = .095f, Height = .16f, RadialSegments = 14 }, MaterialOverride = lightMat, Position = new Vector3(lx, (float)RinkGeometry.BoardsHeight + .45f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }

    private static ImageTexture? _netTexture;
    /// <summary>Procedural crisp diamond twine netting texture for the goal cages.</summary>
    private static ImageTexture NettingTexture()
    {
        if (_netTexture != null) return _netTexture;
        const int sz = 64; var data = new byte[sz * sz * 4];
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                int d1 = (x + y) % 16, d2 = (x - y + sz * 4) % 16;
                float edge = Math.Min(Math.Min(d1, 16 - d1), Math.Min(d2, 16 - d2));
                float a = edge <= 1.2f ? 0.72f : edge <= 2.1f ? 0.25f : 0f;
                int i = (y * sz + x) * 4;
                data[i] = 242; data[i + 1] = 246; data[i + 2] = 252; data[i + 3] = (byte)(a * 255);
            }
        var img = Image.CreateFromData(sz, sz, false, Image.Format.Rgba8, data);
        img.GenerateMipmaps();
        return _netTexture = ImageTexture.CreateFromImage(img);
    }

    /// <summary>The boards' inner outline (world x, z) round the 8.5 m corners.</summary>
    private static List<Vector2> Outline(float extra = .06f)
    {
        const float hl = (float)RinkGeometry.Length / 2, hw = (float)RinkGeometry.Width / 2, r = (float)RinkGeometry.Corner;
        var pts = new List<Vector2>(); const int seg = 10;
        void Arc(Vector2 c, float from) { for (int i = 0; i <= seg; i++) { float a = from + Mathf.Pi / 2 * i / seg; pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r + extra)); } }
        Arc(new Vector2(hl - r, hw - r), 0); Arc(new Vector2(-hl + r, hw - r), Mathf.Pi / 2); Arc(new Vector2(-hl + r, -hw + r), Mathf.Pi); Arc(new Vector2(hl - r, -hw + r), Mathf.Pi * 1.5f);
        return pts;
    }

    /// <summary>The ice is a rounded outline, not a rectangular plane with dark corners painted on it.
    /// UVs use the same 0…60 × 0…30 metre coordinates as <see cref="IceTexture"/>.</summary>
    private static ArrayMesh IceMesh()
    {
        var outline = Outline(0); var st = new SurfaceTool(); st.Begin(Godot.Mesh.PrimitiveType.Triangles);
        const double L = RinkGeometry.Length, W = RinkGeometry.Width;
        void Vertex(Vector2 p)
        {
            st.SetNormal(Vector3.Up);
            st.SetUV(new Vector2((float)((p.X + L / 2) / L), (float)((p.Y + W / 2) / W)));
            st.AddVertex(new Vector3(p.X, 0, p.Y));
        }
        for (int i = 0; i < outline.Count; i++) { Vertex(Vector2.Zero); Vertex(outline[i]); Vertex(outline[(i + 1) % outline.Count]); }
        return st.Commit();
    }

    private static ImageTexture? _iceTexture;
    /// <summary>The ice with its markings, 20 px per metre (rinkGeometry.ts), transparent outside the rounded corners.</summary>
    /// <summary>Smooth value noise in [0, 1] (a hashed lattice, smoothstep-blended) for the ice's wear.</summary>
    private static double IceNoise(double x, double y)
    {
        static double H(int i, int j) { uint h = unchecked((uint)(i * 374761393 + j * 668265263)); h = unchecked((h ^ (h >> 13)) * 1274126177u); return ((h ^ (h >> 16)) & 0xffff) / 65535.0; }
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); double fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        double a = H(ix, iy) + (H(ix + 1, iy) - H(ix, iy)) * fx, b = H(ix, iy + 1) + (H(ix + 1, iy + 1) - H(ix, iy + 1)) * fx;
        return a + (b - a) * fy;
    }
    internal static ImageTexture IceTexture()
    {
        if (_iceTexture != null) return _iceTexture;
        const int ppm = 20, w = (int)(RinkGeometry.Length * ppm), h = (int)(RinkGeometry.Width * ppm);
        var data = new byte[w * h * 4];
        Color snow2 = Color.FromHtml("#dfe7ee"), ice = Color.FromHtml("#eef5fb"), red = Color.FromHtml("#c8102e"), blue = Color.FromHtml("#0b3d91"), crease = Color.FromHtml("#8fc4ec");
        double L = RinkGeometry.Length, Wd = RinkGeometry.Width, cy = Wd / 2;
        var dots = new List<(double X, double Y, bool Red)> { (L / 2, cy, false) };
        foreach (double x in new[] { RinkGeometry.EndDot, L - RinkGeometry.EndDot, RinkGeometry.NeutralDot, L - RinkGeometry.NeutralDot })
            foreach (double y in new[] { cy - RinkGeometry.DotOffset, cy + RinkGeometry.DotOffset }) dots.Add((x, y, true));
        bool NearSegment(double x, double y, double ax, double ay, double bx, double by, double width)
        {
            double pad = width / 2;
            if (x < Math.Min(ax, bx) - pad || x > Math.Max(ax, bx) + pad || y < Math.Min(ay, by) - pad || y > Math.Max(ay, by) + pad) return false;
            double dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
            double t = len2 < 1e-12 ? 0 : Math.Clamp(((x - ax) * dx + (y - ay) * dy) / len2, 0, 1);
            double px = ax + dx * t, py = ay + dy * t;
            return (x - px) * (x - px) + (y - py) * (y - py) <= width * width / 4;
        }
        for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
            {
                double x = (px + .5) / ppm, y = (py + .5) / ppm;
                double qx = Math.Clamp(x, RinkGeometry.Corner, L - RinkGeometry.Corner), qy = Math.Clamp(y, RinkGeometry.Corner, Wd - RinkGeometry.Corner);
                Color c;
                if ((x - qx) * (x - qx) + (y - qy) * (y - qy) > RinkGeometry.Corner * RinkGeometry.Corner) c = new Color(0, 0, 0, 0);
                else
                {
                    c = ice; double lw = Math.Max(RinkGeometry.LineWidth, .08);
                    foreach (double gx in new[] { RinkGeometry.GoalLine, L - RinkGeometry.GoalLine })
                    {
                        double dx = Math.Abs(x - gx);
                        // The crease: a light blue half circle in front of the goal line, outlined in red.
                        double into = gx < L / 2 ? x - gx : gx - x, rr = Math.Sqrt(into * into + (y - cy) * (y - cy));
                        if (into >= 0 && rr <= RinkGeometry.Crease) c = rr >= RinkGeometry.Crease - lw ? red : crease;
                        if (dx <= lw / 2) c = red;
                    }
                    if (Math.Abs(x - L / 2) <= RinkGeometry.RedWidth / 2) c = red;
                    foreach (double bx in new[] { RinkGeometry.BlueLine, L - RinkGeometry.BlueLine }) if (Math.Abs(x - bx) <= RinkGeometry.BlueWidth / 2) c = blue;
                    // Faceoff circles (end zones red, centre blue) and the nine spots.
                    foreach (double fx in new[] { RinkGeometry.EndDot, L - RinkGeometry.EndDot })
                        foreach (double fy in new[] { cy - RinkGeometry.DotOffset, cy + RinkGeometry.DotOffset })
                            if (Math.Abs(Math.Sqrt((x - fx) * (x - fx) + (y - fy) * (y - fy)) - RinkGeometry.CircleRadius) <= lw / 2) c = red;
                    if (Math.Abs(Math.Sqrt((x - L / 2) * (x - L / 2) + (y - cy) * (y - cy)) - RinkGeometry.CircleRadius) <= lw / 2) c = blue;
                    foreach (var d in dots) if ((x - d.X) * (x - d.X) + (y - d.Y) * (y - d.Y) <= RinkGeometry.DotRadius * RinkGeometry.DotRadius) c = d.Red ? red : blue;
                    // The small markings are easy to lose in a texture-only review: hash marks around each
                    // end-zone circle, the goalkeeper's trapezoid and crease ticks, and the referee's crease.
                    foreach (double fx in new[] { RinkGeometry.EndDot, L - RinkGeometry.EndDot })
                        foreach (double fy in new[] { cy - RinkGeometry.DotOffset, cy + RinkGeometry.DotOffset })
                            foreach (double sx in new[] { -1.0, 1.0 }) foreach (double sy in new[] { -1.0, 1.0 })
                            {
                                if (NearSegment(x, y, fx + sx * .85, fy + sy * (RinkGeometry.CircleRadius - .05), fx + sx * .85, fy + sy * (RinkGeometry.CircleRadius + .6), lw * 1.5)) c = red;
                                if (NearSegment(x, y, fx + sx * .6, fy + sy * .9, fx + sx * .6, fy + sy * .45, lw * 1.5)
                                    || NearSegment(x, y, fx + sx * .6, fy + sy * .45, fx + sx * 1.8, fy + sy * .45, lw * 1.5)) c = red;
                            }
                    foreach (double gx in new[] { RinkGeometry.GoalLine, L - RinkGeometry.GoalLine })
                    {
                        double side = gx < L / 2 ? 1 : -1, end = side > 0 ? 0 : L;
                        foreach (double sy in new[] { -1.0, 1.0 })
                        {
                            if (NearSegment(x, y, gx, cy + sy * RinkGeometry.TrapezoidAtGoalLine, end, cy + sy * RinkGeometry.TrapezoidAtBoards, lw * 1.5)) c = red;
                            if (NearSegment(x, y, gx + side * 1.22, cy + sy * 1.22, gx + side * 1.22, cy + sy * 1.07, lw * 1.5)) c = red;
                        }
                    }
                    double refereeDistance = Math.Sqrt((x - L / 2) * (x - L / 2) + (y - Wd) * (y - Wd));
                    if (y <= Wd && Math.Abs(refereeDistance - 3) <= lw / 2) c = red;
                }
                if (c.A > 0)
                {
                    // worn ice: soft cloudy patches (two octaves of value noise) and the snow the skates push to the boards
                    double len = Math.Sqrt((x - qx) * (x - qx) + (y - qy) * (y - qy)), db = len > 1e-9 ? RinkGeometry.Corner - len : Math.Min(Math.Min(x, L - x), Math.Min(y, Wd - y));
                    float snow = (float)Math.Exp(-Math.Max(0, db) / .8), cloud = (float)(IceNoise(x / 1.6, y / 1.6) * .6 + IceNoise(x / .35 + 31, y / .35 + 17) * .4);
                    c = c.Lerp(snow2, snow * .55f) * (1 - .045f * cloud - .03f * snow); c.A = 1;
                }
                int i = (py * w + px) * 4; data[i] = (byte)(Math.Clamp(c.R, 0, 1) * 255); data[i + 1] = (byte)(Math.Clamp(c.G, 0, 1) * 255); data[i + 2] = (byte)(Math.Clamp(c.B, 0, 1) * 255); data[i + 3] = (byte)(c.A * 255);
            }
        var image = Image.CreateFromData(w, h, false, Image.Format.Rgba8, data); image.GenerateMipmaps();
        return _iceTexture = ImageTexture.CreateFromImage(image);
    }

    /* ---------------- players ---------------- */

    /// <summary>
    /// A player on the ice: the original's rigged body with its procedural motion (PlayerFigure3D) when the model is
    /// available, else simple shapes in the kit (skates, pants, jersey with the trim stripe, helmet, stick).
    /// </summary>
    private sealed class Figure
    {
        internal readonly Node3D Node = new();
        private readonly Node3D _body = new();
        private readonly MeshInstance3D _ring;
        internal readonly PlayerFigure3D? Rig;
        /// <summary>Seated: drawn time since he was last posed (−1: not seated at his last pose).</summary>
        internal double SeatDt = -1; internal bool LodSeated; internal int LodEvery = 1;
        private string?[]? _trackKeys;
        /// <summary>His two skates' keys in the ice cuts (made once, not two strings a frame).</summary>
        internal string TrackKey(string id, int s) => (_trackKeys ??= new[] { id + "/L", id + "/R" })[s]!;
        internal Vector3 World { get; private set; }
        internal float Heading { get; private set; }
        internal bool Controlled { get; private set; }
        internal bool Down { get; private set; }
        internal PlayerFigure3D.Action Act;
        internal int Side;
        internal readonly bool Goalie;
        /// <summary>Off the ice: on his team's bench or in the penalty box.</summary>
        internal bool Seated;
        /// <summary>Driven by recorded frames: use their exact action time rather than a live-only fight clock.</summary>
        internal bool Driven;
        /// <summary>Absolute replay time for the fall track; null for the live drawn-time clock.</summary>
        internal double? MotionClock;
        internal Figure(RinkPainter.Kit kit, Kit3D kit3d, bool goalie, string number, char hand = 'L', bool official = false)
        {
            Goalie = goalie;
            Node.AddChild(_body);
            if (PlayerFigure3D.Template() is PackedScene template)
            {
                Rig = new PlayerFigure3D(template, kit3d, goalie, official, hand, number);
                _body.AddChild(Rig.Model);
                // a soft contact shadow under him (the arena has no shadow maps)
                Node.AddChild(Mesh(new CylinderMesh { TopRadius = goalie ? .62f : .48f, BottomRadius = goalie ? .62f : .48f, Height = .002f, RadialSegments = 20 }, new Color(0, 0, 0, .28f), new Vector3(0, .004f, 0), unshaded: true));
            }
            else BuildShapes(kit, goalie, number, official);
            _ring = Mesh(new TorusMesh { InnerRadius = .5f, OuterRadius = .6f, Rings = 24, RingSegments = 6 }, Color.FromHtml("#ffd23f"), new Vector3(0, .02f, 0), unshaded: true);
            _ring.Visible = false; Node.AddChild(_ring);
        }
        private void BuildShapes(RinkPainter.Kit kit, bool goalie, string number, bool official)
        {
            var pants = official ? Color.FromHtml("#111111") : Color.FromHtml("#14171c");
            float torso = goalie ? .33f : .24f;
            foreach (float side in new[] { -.11f, .11f })
            {
                _body.AddChild(Mesh(new BoxMesh { Size = new Vector3(.3f, .06f, .09f) }, Color.FromHtml("#20242a"), new Vector3(.03f, .03f, side)));
                _body.AddChild(Mesh(new CylinderMesh { TopRadius = .075f, BottomRadius = .06f, Height = .55f, RadialSegments = 8 }, goalie ? Colors.White : kit.Jersey.Darkened(.25f), new Vector3(0, .34f, side)));
                if (goalie) _body.AddChild(Mesh(new BoxMesh { Size = new Vector3(.16f, .7f, .2f) }, Color.FromHtml("#f4f4f4"), new Vector3(.08f, .38f, side * 1.3f)));
            }
            _body.AddChild(Mesh(new CylinderMesh { TopRadius = torso * .95f, BottomRadius = torso * .9f, Height = .32f, RadialSegments = 12 }, pants, new Vector3(0, .75f, 0)));
            var jersey = Mesh(new CapsuleMesh { Radius = torso, Height = .78f, RadialSegments = 12, Rings = 4 }, kit.Jersey, new Vector3(0, 1.22f, 0)); _body.AddChild(jersey);
            jersey.Scale = new Vector3(.8f, 1, 1.12f);
            if (official) for (int k = 0; k < 4; k++) _body.AddChild(Mesh(new CylinderMesh { TopRadius = torso * 1.01f, BottomRadius = torso * 1.01f, Height = .06f, RadialSegments = 12 }, Colors.Black, new Vector3(0, 1.0f + k * .14f, 0)));
            else _body.AddChild(Mesh(new CylinderMesh { TopRadius = torso * 1.02f, BottomRadius = torso * 1.02f, Height = .08f, RadialSegments = 12 }, kit.Trim, new Vector3(0, .98f, 0)));
            foreach (float side in new[] { -1f, 1f })
            {
                var arm = Mesh(new CapsuleMesh { Radius = .07f, Height = .55f, RadialSegments = 8, Rings = 2 }, kit.Jersey, new Vector3(.12f, 1.25f, side * (torso + .06f))); arm.RotationDegrees = new Vector3(0, 0, -35); _body.AddChild(arm);
            }
            _body.AddChild(Mesh(new SphereMesh { Radius = .13f, Height = .26f, RadialSegments = 12, Rings = 6 }, Color.FromHtml("#e0b48c"), new Vector3(0, 1.66f, 0)));
            if (!official) _body.AddChild(Mesh(new SphereMesh { Radius = .13f, Height = .135f, RadialSegments = 14, Rings = 7, IsHemisphere = true }, goalie ? Colors.White : kit.Trim.Darkened(.1f), new Vector3(0, 1.695f, 0)));
            if (official) return;
            var stick = new Node3D { Position = new Vector3(.25f, 1.0f, goalie ? -.1f : -.18f) }; _body.AddChild(stick);
            float reach = goalie ? .75f : 1.15f; var dirStick = new Vector3(reach, -.97f, goalie ? 0 : -.12f); float len = dirStick.Length();
            var shaft = Mesh(new BoxMesh { Size = new Vector3(len, .03f, .03f) }, Color.FromHtml("#2b2b2b"), dirStick / 2);
            shaft.Basis = Basis.LookingAt(dirStick.Normalized(), Vector3.Up) * new Basis(Vector3.Up, Mathf.Pi / 2); stick.AddChild(shaft);
            stick.AddChild(Mesh(new BoxMesh { Size = new Vector3(goalie ? .1f : .3f, .07f, goalie ? .35f : .03f) }, Color.FromHtml("#1d1d1d"), dirStick + new Vector3(.1f, .02f, 0)));
            if (number.Length > 0)
                Node.AddChild(new Label3D { Text = number, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 64, PixelSize = .005f, OutlineSize = 12, Modulate = kit.NumberFill, OutlineModulate = kit.NumberStroke, Position = new Vector3(0, 2.15f, 0), NoDepthTest = true, FixedSize = false });
        }
        /// <summary>Forget the live/seek springs before the next frame is placed. The next Place snaps both the
        /// transform and the heading, so a replay seek cannot inherit the preceding moment's body or fight state.</summary>
        internal void ResetMotion()
        {
            _hasTarget = false; _targetPos = World; _targetHeading = Heading;
            _clock = 0; MotionClock = null; _track.Reset(); _fall = 0; _fallKind = "back"; _fallSide = 1; _dive = false; Down = false;
            _fightS = -1; FightMe = null; FightFoe = null; FightFoeId = null; FightPlannedWin = false; FightWin = false;
            Act = new PlayerFigure3D.Action(); Act.Fight = null; PickupReach = 0; _aimH = float.NaN;
            SeatDt = -1; LodSeated = false; LodEvery = 1; Controlled = false; _ring.Visible = false;
            Rig?.ResetMotion();
        }
        /// <param name="heading">Facing, a unit vector in metres (x along the rink, y across) — world (x, z).</param>
        /// <param name="fallKind">How he goes down (career-play.js fallK): "front" onto his chest, "back", "side" (fallSide + to his left).</param>
        /// <param name="fallKind">How he goes down (career-play.js fallK): "front" onto his chest, "back", "side" (fallSide +1 onto his right).</param>
        /// <param name="dive">Laid out on purpose to block a shot (the move "dive"), not a fall.</param>
        internal void Place(Vector3 at, Vector2? heading, double fall, bool controlled, bool carrier, string? fallKind = null, double fallSide = 1, bool dive = false, bool snap = false)
        {
            float targetH = heading is Vector2 h && h.LengthSquared() > .0004f ? Mathf.Atan2(-h.Y, h.X) : _targetHeading;
            if (!_hasTarget || snap || at.DistanceTo(_targetPos) > 3.5f)
            {
                Node.Position = at; World = at; _targetPos = at;
                Heading = targetH; _targetHeading = targetH;
                _hasTarget = true;
            }
            else
            {
                _targetPos = at; _targetHeading = targetH;
            }
            Controlled = controlled;
            _fall = (float)Math.Clamp(fall, 0, 1); _fallKind = fallKind ?? "back"; _fallSide = fallSide < 0 ? -1 : 1; _dive = dive && fallKind == "front";
            Down = fall > .05; _ring.Visible = controlled;
            _ = carrier;
            // Drive/StepPlacement is the single fall-clock sample for a driven frame. Sampling here as well
            // would initialize/advance the track twice during every replay pre-roll step.
            if (!Driven) Tilt(0);
        }
        private Vector3 _targetPos; private float _targetHeading; private bool _hasTarget;
        private float _fall; private string _fallKind = "back"; private int _fallSide = 1; private bool _dive;
        private readonly FallTrack _track = new();
        private double _clock;

        /// <summary>
        /// A fall (fallMotion.ts): the whole body tipped over about his skates the way he goes down, like a body that falls —
        /// slow at first, faster until it hits the ice, a little rebound off it — then back up under control; the body's
        /// middle (not the skates) on the 2D man's spot. Every drawn frame, so the rebound is smooth.
        /// </summary>
        private void Tilt(double dt)
        {
            // A driven frame already carries absolute clip time. Using it here keeps the fall's landing and
            // rebound phases on the same clock as the recorded bodies, including a zero-delta paused frame.
            if (Driven && MotionClock is double tau) _clock = tau; else _clock += dt;
            var t = _track.Step(_fall, _clock);
            var (pitch, roll, fwd, right) = FallTrack.Tilt(_fallKind, _fallSide, _fall, t, _dive);
            // a goalie out after a loose puck: laid out flat forward (his move, not a fall)
            if (Rig?.Goalie == true && PlayerFigure3D.GoalieDive(Act.Move, Act.MoveT).Pitch is float gp && gp > 0) { pitch = Math.Max(pitch, gp); fwd = Math.Min(fwd, -.6f * Mathf.Sin(gp)); }
            // (the body faces +x, his right is +z: onto his right side a turn about x, forward one about z)
            _body.Basis = new Basis(Vector3.Up, Heading) * new Basis(Vector3.Right, roll) * new Basis(Vector3.Back, -pitch);
            _body.Position = new Vector3(Mathf.Cos(Heading) * fwd + Mathf.Sin(Heading) * right, 0, -Mathf.Sin(Heading) * fwd + Mathf.Cos(Heading) * right);
        }
        internal float PickupReach;
        internal void StepPlacement(double dt)
        {
            if (_hasTarget && !Seated && dt > 0)
            {
                float k = (float)(1 - Math.Exp(-dt * 26));
                World = World.Lerp(_targetPos, k); Node.Position = World;
                Heading = Mathf.LerpAngle(Heading, _targetHeading, (float)(1 - Math.Exp(-dt * 22)));
            }
            Tilt(dt);
        }
        internal void Animate(double dt, Vector3? puckWorld, bool carrier, float windup, bool faceoff, Vector2 puckVel = default, Vector3? pickupFrom = null, float pickupPull = 1f, bool looseSlow = false, bool puckCarried = false, bool stepPlacement = true)
        {
            if (stepPlacement) StepPlacement(dt);
            if (Rig == null) return;
            if (PickupReach > 0 && dt > 0) PickupReach = Math.Max(0, PickupReach - (float)dt / .26f);
            Vector3? puck = null;
            float reachPull = carrier ? PickupReach : 0;
            if (puckWorld is Vector3 pw)
            {
                // For the carrier: use the SAME-FRAME body-relative offset (_targetPos / _targetHeading) so the puck never lags
                // behind the smoothed 3D skater or drifts sideways during turns. On pickup, blend smoothly from where the puck was.
                var rel = carrier && _hasTarget
                    ? PlayerFigure3D.ToCharSpace(pw - _targetPos, _targetHeading)
                    : PlayerFigure3D.ToCharSpace(pw - World, Heading);
                if (carrier && pickupFrom is Vector3 pf && pickupPull < 1f)
                {
                    var fromRel = PlayerFigure3D.ToCharSpace(pf - World, Heading);
                    rel = fromRel.Lerp(rel, pickupPull);
                    puck = rel;
                }
                else if (carrier || Rig.Official || (Rig.Goalie && rel.Length() < 4f) || (!puckCarried && rel.Length() < 2.25f))
                {
                    puck = rel;
                    // Approaching a loose puck in front: organically reach the stick blade out toward it before claiming it.
                    // Never reach magnetically onto a puck already carried on another player's blade.
                    if (!carrier && !puckCarried && looseSlow && !Rig.Goalie && !faceoff && rel.Y < .35f && rel.Z > .35f && rel.Z < 2.15f && Math.Abs(rel.X) < 1.15f)
                        reachPull = Math.Max(reachPull, Mathf.Clamp(1f - (rel.Length() - 1.1f) / 1.05f, 0, .75f));
                }
                // a fast puck coming at the goalie: he reaches for the point where it will pass him, a moment before it gets there
                if (Rig.Goalie && SavePoint(World, pw, puckVel) is Vector3 pass) puck = PlayerFigure3D.ToCharSpace(pass - World, Heading);
            }
            Rig.ReachPull = reachPull;
            // a fight: its own clock between the match's frames (the punches are quicker than the frames come)
            if (Act.Move == "fight" && FightMe != null && FightFoe != null)
            {
                float target = Math.Clamp(Act.MoveT, 0, 1) * FightMotion.Dur;
                // A recorded moveT is already the choreography's exact time. Advancing a second clock makes a
                // paused frame or a seek depend on how many frames happened to reach it.
                _fightS = Driven ? target : _fightS < 0 || Math.Abs(target - _fightS) > .4f ? target : Math.Min(_fightS + (float)dt, target + .2f);
                Act.Fight = FightMotion.PoseAt(FightMe, FightFoe, _fightS, FightWin);
            }
            else { _fightS = -1; Act.Fight = null; }
            Rig.Update(dt, World, Heading, puck, windup, faceoff, Act);
        }
        /// <summary>His fight (Rink3DView.PairFighters): his plan, the other man's, who that is, whether he wins.</summary>
        internal FightMotion.Plan? FightMe, FightFoe; internal string? FightFoeId; internal bool FightWin, FightPlannedWin;
        private float _fightS = -1;
        /// <summary>
        /// Where a fast puck (over 9 m/s, world velocity x/z) passes a goalie at `at` — the nearest point of its line,
        /// no more than 2.4 m to the side — once it is under 0.3 s away (LiveScene3D's a.save); null otherwise.
        /// </summary>
        internal static Vector3? SavePoint(Vector3 at, Vector3 puck, Vector2 vel)
        {
            float sp = vel.Length(); if (sp < 9) return null;
            float rx = at.X - puck.X, rz = at.Z - puck.Z, along = (rx * vel.X + rz * vel.Y) / sp, lat = Math.Abs(rx * vel.Y - rz * vel.X) / sp;
            if (along < -.3f || along > 12 || lat > 2.4f || along / sp > .3f) return null;
            return new Vector3(puck.X + vel.X / sp * along, Math.Max(0, puck.Y), puck.Z + vel.Y / sp * along);
        }
        /// <summary>A goalie turned to `h` (eased by k of the way; laid out: k = 1 keeps the frame's).</summary>
        internal void FaceGoalie(float h, float k) { _aimH = float.IsNaN(_aimH) || k >= 1 ? h : _aimH + Mathf.Wrap(h - _aimH, -Mathf.Pi, Mathf.Pi) * k; Heading = _aimH; _targetHeading = _aimH; }
        private float _aimH = float.NaN;
        /// <summary>Turned to face a point on the ice (world).</summary>
        internal void FaceToward(Vector3 at) { var d = at - World; if (d.X * d.X + d.Z * d.Z > 1e-4f) { Heading = Mathf.Atan2(-d.Z, d.X); _targetHeading = Heading; } }
    }

    /// <summary>
    /// The officials (OfficialCrew): the frame's skaters, puck and whistle, the calls since the last frame (a goal; the
    /// captions' delayed penalty, penalty, icing, offside) → where each one is, which way he faces and his signal.
    /// </summary>
    private readonly OfficialCrew.Frame _crewFrame = new();
    private void SyncCrew()
    {
        if (_frame == null) { foreach (var o in _crewFigs) if (o != null) o.Node.Visible = false; _crew = new(); return; }
        var f = _crewFrame;
        f.PuckX = _puckWorld.X; f.PuckZ = _puckWorld.Z; f.PuckH = _puckWorld.Y; f.Faceoff = _faceoff;
        f.Stopped = _frame["stopped"]?.GetValue<bool>() == true || _faceoff;
        f.PsStage = _frame["psStage"] is JsonValue ps && ps.TryGetValue<string>(out var pst) ? pst : null;
        if (_frame["official"] is JsonObject of) { var ow = LiveCameras.ToWorld(D(of["x"], 50), D(of["y"], 50), 0); f.Dot = ((float)ow.X, (float)ow.Z); }
        else f.Dot = null;
        f.Skaters.Clear();
        foreach (var (id, fig) in _figures)
            if (fig.Node.Visible && !fig.Seated) f.Skaters.Add(new OfficialCrew.Skater(id, fig.World.X, fig.World.Z, fig.Act.Move, fig.Act.MoveT));
        string? caption = _frame["caption"] is JsonValue cv && cv.TryGetValue<string>(out var ct) ? ct : null;
        if (caption != null && caption != _lastCaption && OfficialCrew.CallOf(caption) is string kind) _calls.Add(new OfficialCrew.Call(kind, caption, _puckWorld.X, _puckWorld.Z));
        _lastCaption = caption;
        _crew.Update(f, _calls, (float)CrewClock()); _calls.Clear();
        for (int i = 0; i < 4; i++)
        {
            var o = _crew.Crew[i];
            if (_crewFigs[i] == null)
            {
                _crewFigs[i] = new Figure(new RinkPainter.Kit(Colors.White, Color.FromHtml("#111111"), Colors.Black, Colors.White), Kit3D.Official, false, "", official: true);
                _crewFigs[i]!.Node.Name = "Official" + i; _world.AddChild(_crewFigs[i]!.Node);
            }
            var fig = _crewFigs[i]!; fig.Driven = Driven; fig.MotionClock = ReplayMotionClock; var at = new Vector3(o.X, 0, o.Z);
            fig.Node.Visible = true; fig.Place(at, new Vector2(Mathf.Cos(o.Heading), -Mathf.Sin(o.Heading)), 0, false, false, snap: true);
            Vector3? aim = o.Aim is { } am ? PlayerFigure3D.ToCharSpace(new Vector3(am.X, 1.2f, am.Z) - at, fig.Heading) : null;
            // At the dot only the selected dropper holds the displayed puck and lifts it for the windup.
            bool selectedDropper = o.Dropper;
            float windup = selectedDropper && o.Gesture == "ready" && _faceoff ? Math.Clamp((_puckWorld.Y - 1.1f) / .22f, 0, 1) : 0;
            fig.Act = new PlayerFigure3D.Action { Gesture = o.Gesture, GestureT = o.Gt, Aim = aim, Windup = windup };
        }
    }

    /// <summary>
    /// The goalies (LiveScene3D): out of the net, turned a little toward the puck (up to ~35°); out of the crease (or
    /// playing the puck, jumping out at it) facing it; laid out on the ice the way he jumped.
    /// </summary>
    private void AimGoalies()
    {
        float gl = (float)(RinkGeometry.Length / 2 - RinkGeometry.GoalLine);
        foreach (var f in _figures.Values)
        {
            if (!f.Goalie || !f.Node.Visible || f.Seated) continue;
            string? mv = f.Act.Move; float mt = f.Act.MoveT; var w = f.World;
            if (mv == "gdown" || mv == "lie" || (mv == "gjump" && mt > .3f)) { f.FaceGoalie(f.Heading, 1); continue; }
            float gx = w.X > 0 ? gl : -gl, outH = w.X > 0 ? Mathf.Pi : 0;
            bool outOfCrease = new Vector2(w.X - gx, w.Z).Length() > 2.6f || Math.Abs(w.X) > Math.Abs(gx) + .3f || mv == "gplay";
            float facePuck = Mathf.Atan2(-(_puckWorld.Z - w.Z), _puckWorld.X - w.X);
            float body = outOfCrease || mv == "gjump" ? facePuck : outH + Math.Clamp(Mathf.Wrap(facePuck - outH, -Mathf.Pi, Mathf.Pi), -.6f, .6f);
            f.FaceGoalie(body, mv == "gjump" ? .5f : .3f);
        }
    }

    /// <summary>
    /// A fight: each man faces the nearest man of the other team in it, his choreography and the other man's
    /// (FightMotion) from who the two are and who wins.
    /// </summary>
    private void PairFighters()
    {
        foreach (var (id, fig) in _figures)
        {
            if (fig.Act.Move != "fight" || !fig.Node.Visible) { fig.FightMe = null; continue; }
            Figure? foe = null; string? foeId = null; float best = 4;
            foreach (var (oid, o) in _figures)
            {
                if (o == fig || o.Side == fig.Side || o.Act.Move != "fight" || !o.Node.Visible) continue;
                float d = new Vector2(o.World.X - fig.World.X, o.World.Z - fig.World.Z).Length(); if (d < best) { best = d; foe = o; foeId = oid; }
            }
            if (foe == null || foeId == null) { fig.FightMe = null; continue; }
            if (fig.FightMe == null || fig.FightFoeId != foeId || fig.FightPlannedWin != fig.FightWin)
            {
                fig.FightMe = FightMotion.PlanFor(id, foeId, fig.FightWin); fig.FightFoe = FightMotion.PlanFor(foeId, id, !fig.FightWin);
                fig.FightFoeId = foeId; fig.FightPlannedWin = fig.FightWin;
            }
            fig.Act.FoeAhead = best;
            // Keep the choreography, but not its live-only facing override: a replay's
            // recorded direction is the body orientation for every frame, including fights.
            if (!Driven) fig.FaceToward(foe.World);
        }
    }

    /// <summary>A fast puck (over 8 m/s) turned by more than 20° from one match frame to the next, still moving (a tip).</summary>
    internal static bool IsDeflection(Vector2 before, Vector2 after)
    {
        if (before.Length() < 8 || after.Length() < 5) return false;
        return before.Normalized().Dot(after.Normalized()) < Mathf.Cos(Mathf.DegToRad(20));
    }
    /// <summary>The skater (not a goalie) whose blade could have turned the puck: the nearest within 1.8 m of it.</summary>
    private Figure? TipperNear(Vector3 puck)
    {
        Figure? best = null; float bestD = 1.8f;
        foreach (var f in _figures.Values)
        {
            if (!f.Node.Visible || f.Seated || f.Rig == null || f.Rig.Goalie || f.Rig.ReleaseLeft > 0) continue;
            float d = new Vector2(f.World.X - puck.X, f.World.Z - puck.Z).Length(); if (d < bestD) { bestD = d; best = f; }
        }
        return best;
    }

    /// <summary>
    /// The ice under a screen point (the mouse aiming, PlayMatch.tsx framePad's screenPick): the camera ray through it
    /// meets the ice plane; the hit back in rink percent (LiveCameras.ToWorld inverted). Null off the view or off the ice.
    /// </summary>
    internal Vector2? PickPercent(Vector2 global)
    {
        if (_camera == null || !IsVisibleInTree() || !_camera.IsInsideTree()) return null;
        var local = GetGlobalTransformWithCanvas().AffineInverse() * global;
        if (local.X < 0 || local.Y < 0 || local.X > Size.X || local.Y > Size.Y) return null;
        var p = _direct ? global : local * new Vector2((_viewport?.Size.X ?? Size.X) / Math.Max(1, Size.X), (_viewport?.Size.Y ?? Size.Y) / Math.Max(1, Size.Y));
        Vector3 from = _camera.ProjectRayOrigin(p), dir = _camera.ProjectRayNormal(p);
        if (dir.Y > -1e-4f) return null;
        var hit = from + dir * (-from.Y / dir.Y);
        double x = hit.X * 100 / 60 + 50, y = hit.Z * 100 / 30 + 50;
        if (!double.IsFinite(x) || !double.IsFinite(y) || x < -2 || x > 102 || y < -2 || y > 102) return null;
        return new Vector2((float)Math.Clamp(x, 0, 100), (float)Math.Clamp(y, 0, 100));
    }

    /// <summary>Smoke: the arena, a frame with skaters, the puck and every camera stays finite and inside the building.</summary>
    internal void Smoke()
    {
        // the bowl (Arena3D): geometry, painted crowd, scoreboard ray test; dressed in the clubs; hidden from above
        Arena3D.SelfCheck();
        if (_arena == null || _arena.CrowdTiers != 2 || _arena.BoardAdCount < 30) throw new Exception($"Arena bowl missing ({_arena?.CrowdTiers}, {_arena?.BoardAdCount} board panels)");
        var club = Arena3D.ClubFrom(new JsonObject { ["name"] = "Тест", ["short"] = "ТСТ", ["primaryColor"] = "#2a8a3a" }, Arena3D.DefaultHome);
        _arena.SetScore(2, 1, "2 ПЕРИОД · 12:34");
        if (_arena.ScoreText != "2:1 2 ПЕРИОД · 12:34") throw new Exception("Scoreboard score: " + _arena.ScoreText);
        if (club.Short != "ТСТ" || club.Primary != Color.FromHtml("#2a8a3a") || club.Secondary != Arena3D.DefaultHome.Secondary) throw new Exception("Arena club colours not read");
        {
            // The face-off shot must keep its slight near-side tilt, and the vertical fallback must
            // not rotate the rink by 90 degrees (which used to mirror the picture).
            var dot = new Vector3(4, 0, -2);
            var start = FaceoffHoverPose(dot, 0); var end = FaceoffHoverPose(dot, 1);
            if (Math.Abs(end.Pos.X - dot.X) > 1e-9 || Math.Abs(end.Pos.Y - 12.5) > 1e-9
                || Math.Abs(end.Pos.Z - (dot.Z + 2.15)) > 1e-9 || end.Pos.Z - dot.Z < start.Pos.Z - dot.Z + 2)
                throw new Exception("3D faceoff camera is not angled");
            var up = CameraUp(new Vector3(0, 17, .05f), Vector3.Zero);
            var vertical = CameraUp(new Vector3(0, 17, 0), Vector3.Zero);
            var upward = CameraUp(new Vector3(0, -17, .05f), Vector3.Zero);
            if (Math.Abs(up.X) > 1e-6 || up.Z >= 0 || vertical != Vector3.Forward || upward.Z <= 0) throw new Exception("3D camera up vector is mirrored");
            // Check the resulting camera basis, not just the input vector: Godot forms screen-right as
            // up.Cross(backward).  Every point of the descent must keep the rink's +x on screen-right.
            for (int i = 0; i <= 20; i++)
            {
                var p = FaceoffHoverPose(dot, i / 20.0);
                var pos = new Vector3((float)p.Pos.X, (float)p.Pos.Y, (float)p.Pos.Z);
                var look = new Vector3((float)p.Look.X, (float)p.Look.Y, (float)p.Look.Z);
                var right = Basis.LookingAt(look - pos, CameraUp(pos, look)).X;
                if (right.X < .99f) throw new Exception("3D faceoff camera rolls or mirrors during descent");
            }
            var overheadRight = Basis.LookingAt(Vector3.Down, vertical).X;
            if (overheadRight.X < .99f) throw new Exception("3D overhead camera is mirrored");
        }
        {
            var keep = _camera.GlobalTransform;
            _camera.LookAtFromPosition(new Vector3(0, 40, .5f), Vector3.Zero, Vector3.Up); _arena.View(_camera);
            if (_arena.ScoreboardShown) throw new Exception("Scoreboard drawn under the overhead camera");
            _camera.LookAtFromPosition(new Vector3(0, 2.6f, 14.6f), new Vector3(0, .6f, 0), Vector3.Up); _arena.View(_camera);
            if (!_arena.ScoreboardShown) throw new Exception("Scoreboard hidden from the ice-level camera");
            foreach(string name in new[]{"Wall2_boards","Wall2_glass","Wall3_boards","Wall3_glass","NetLeft","NetRight"})
                if(FindChild(name,true,false) == null)throw new Exception("Arena cage/board/glass/goal geometry missing: " + name);
            Node3D leftNet = FindChild("NetLeft", true, false) as Node3D ?? throw new Exception("Left goal cage missing");
            Node3D rightNet = FindChild("NetRight", true, false) as Node3D ?? throw new Exception("Right goal cage missing");
            _camera.LookAtFromPosition(new Vector3(-40, 5, 0), Vector3.Zero, Vector3.Up); _arena.View(_camera);
            if(FindChild("Wall2_glass",true,false) is Node3D endGlass && endGlass.Visible)throw new Exception("End-wall glass is not registered for cutaway");
            if(leftNet.Visible || !rightNet.Visible)throw new Exception("Left end cutaway must hide only the left goal cage");
            _camera.LookAtFromPosition(new Vector3(40, 5, 0), Vector3.Zero, Vector3.Up); _arena.View(_camera);
            if(!leftNet.Visible || rightNet.Visible)throw new Exception("Right end cutaway must hide only the right goal cage");
            _camera.LookAtFromPosition(new Vector3(0, 35, 0), Vector3.Zero, Vector3.Up); _arena.View(_camera);
            if(!leftNet.Visible || !rightNet.Visible)throw new Exception("Goal cages did not restore from the high camera");
            _camera.GlobalTransform = keep; _arena.View(_camera);
        }
        ClearFigures();
        var frame = new JsonObject
        {
            ["puck"] = new JsonObject { ["x"] = 70.0, ["y"] = 40.0, ["h"] = .3 }, ["carrier"] = "a1", ["faceoff"] = true,
            ["skaters"] = new JsonArray(
                new JsonObject { ["id"] = "a1", ["side"] = 0, ["pos"] = new JsonObject { ["x"] = 68.0, ["y"] = 40.0 }, ["dir"] = new JsonObject { ["x"] = 1.0, ["y"] = 0.0 }, ["ctrl"] = true },
                new JsonObject { ["id"] = "b1", ["side"] = 1, ["pos"] = new JsonObject { ["x"] = 90.0, ["y"] = 50.0 }, ["goalie"] = true },
                new JsonObject { ["id"] = "b2", ["side"] = 1, ["pos"] = new JsonObject { ["x"] = 50.0, ["y"] = 50.0 }, ["box"] = true }),
        };
        SetFrame(frame, new JsonObject { ["x"] = 20.0, ["z"] = 1.0, ["charge"] = .5 });
        if (_figures.Count != 3 || !_figures["b2"].Node.Visible || !_figures["a1"].Node.Visible || _crewFigs[0]?.Node.Visible != true || !_aim.Visible) throw new Exception("3D frame not placed");
        // the man in the box sits in it (behind the boards on the +z side, facing the ice); one who leaves the ice sits on
        // his bench (−z), and is back on the ice in the next frame that has him
        if (!_figures["b2"].Seated || _figures["b2"].World.Z < W / 2 + 1 || _figures["a1"].Seated) throw new Exception("3D penalty box seat");
        {
            var off = (JsonObject)frame.DeepClone(); var sk = (JsonArray)off["skaters"]!; sk.RemoveAt(0); off["carrier"] = null;
            SetFrame(off, null);
            var a1 = _figures["a1"];
            if (!a1.Node.Visible || !a1.Seated || a1.World.Z > -W / 2 - 1 || a1.World.X > 0 || Math.Abs(a1.World.Y - BenchFloor) > 1e-3f) throw new Exception($"3D bench seat ({a1.Node.Visible}, {a1.Seated}, {a1.World})");
            SetFrame(frame, new JsonObject { ["x"] = 20.0, ["z"] = 1.0, ["charge"] = .5 });
            if (a1.Seated || Math.Abs(a1.World.Y) > 1e-3f) throw new Exception("3D bench: not back on the ice");
        }
        if (_figures["a1"].Rig is not PlayerFigure3D skaterRig || _figures["b1"].Rig is not PlayerFigure3D goalieRig) throw new Exception("3D player model not available: " + PlayerFigure3D.LoadError);
        // the goalie (no heading in the frame, at his net at +x) turned out of it toward the puck; a fast shot at him: the
        // point where it will pass him, only once it is close
        if (Math.Abs(Mathf.Wrap(_figures["b1"].Heading - Mathf.Pi, -Mathf.Pi, Mathf.Pi)) > .61f) throw new Exception($"3D goalie facing {_figures["b1"].Heading:0.00} (not out of his net)");
        {
            var at = new Vector3(24, 0, 0);
            if (Figure.SavePoint(at, new Vector3(20, .5f, 1), new Vector2(25, 0)) is not Vector3 sp || Math.Abs(sp.X - 24) > 1e-3f || Math.Abs(sp.Z - 1) > 1e-3f || Math.Abs(sp.Y - .5f) > 1e-3f
                || Figure.SavePoint(at, new Vector3(10, .5f, 1), new Vector2(25, 0)) != null || Figure.SavePoint(at, new Vector3(20, .5f, 4), new Vector2(25, 0)) != null
                || Figure.SavePoint(at, new Vector3(20, .5f, 1), new Vector2(5, 0)) != null)
                throw new Exception("3D goalie save point");
        }
        if (_crewFigs[0]?.Rig is PlayerFigure3D officialRig) GD.Print("3D officials: ", officialRig.OfficialTest(), "; ", CoachFigure.SelfTest());
        if (_coaches.Count != 6) throw new Exception($"3D coaches: {_coaches.Count}");
        if (_figures["b2"].Rig is PlayerFigure3D boxRig) GD.Print("3D seated: ", boxRig.SitTest(), "; ", goalieRig.SitTest());
        GD.Print("3D rig: ", skaterRig.SelfTest(), "; ", goalieRig.SelfTest(), "; vertex colours sRGB-encoded: ", skaterRig.SrgbColors);
        // a fall followed at 60 fps: over in 0.5 s, down 1 s, up in 0.5 s — it lands, rebounds, gets up; onto the side he falls
        {
            var tr = new FallTrack(); float bounceMax = 0, upMax = 0, pitchDown = 0;
            for (int i = 0; i <= 120; i++)
            {
                double t = i / 60.0; float f = t < .5 ? (float)(t / .5) : t < 1.5 ? 1 : (float)Math.Max(0, 1 - (t - 1.5) / .5);
                if (i == 120) f = 0;
                var st = tr.Step(f, t); bounceMax = Math.Max(bounceMax, Math.Abs(st.Impact)); upMax = Math.Max(upMax, st.Up);
                if (Math.Abs(t - 1.2) < 1e-6) pitchDown = FallTrack.Tilt("front", 1, f, st, false).Pitch;
            }
            var side = FallTrack.Tilt("side", 1, 1, new FallTrack.State(1, 0, 0, 1, .5f), false);
            if (bounceMax < .05f || upMax < .9f || Math.Abs(pitchDown - 1.42f) > .05f || side.Roll < 1.2f || side.Right > -.4f)
                throw new Exception($"3D fall: rebound {bounceMax:0.00}, up {upMax:0.00}, face down {pitchDown:0.00}, side roll {side.Roll:0.00}");
        }
        // skate cuts: a blade gliding 1 m in 0.1 s steps leaves cuts; one off the ice, in the air or after a gap does not join
        {
            var trk = new SkateTracks();
            for (int i = 0; i <= 10; i++) trk.Sample("t", new Vector3(i * .1f, 0, 2), i * .02);
            int glided = trk.Count;
            trk.Sample("t", new Vector3(1.1f, .3f, 2), .22); trk.Sample("t", new Vector3(1.2f, 0, 2), .24); trk.Sample("t", new Vector3(5, 0, 2), .26);
            trk.Sample("u", new Vector3(0, 0, W / 2 + 1), 0); trk.Sample("u", new Vector3(.2f, 0, W / 2 + 1), .02);
            if (glided != 10 || trk.Count != 10) throw new Exception($"3D skate cuts: {glided} glided, {trk.Count} in all");
            trk.Flush(1); trk.Free();
            // the snow off a hard stop: thrown up, then down on the ice and gone within ~1 s
            var spr = new IceSpray(); spr.Emit(0, 0, 1, 0, 6, .1); spr.Step(1 / 60.0);
            int thrown = spr.Alive; for (int i = 0; i < 90; i++) spr.Step(1 / 60.0);
            if (thrown < 10 || spr.Alive != 0) throw new Exception($"3D ice spray: {thrown} thrown, {spr.Alive} left after 1.5 s");
            spr.Free();
        }
        // a deflection: a fast puck turned 35° (not a slow one, not a straight one, not a gentle bend)
        {
            var v = new Vector2(20, 0);
            if (!IsDeflection(v, v.Rotated(.61f)) || IsDeflection(new Vector2(6, 0), new Vector2(5, 3)) || IsDeflection(v, v) || IsDeflection(v, v.Rotated(.2f)))
                throw new Exception("3D tip: deflection detection");
        }
        // a goal for side 0 with a1 last on the puck: a1 the scorer, celebrating, then over
        Goal(0);
        if (_scorer != "a1") throw new Exception("3D goal: the scorer is not the last man on the puck");
        var (cheer, pump) = Celebration(1.5, true, true); var (mate, matePump) = Celebration(1.5, true, false); var (foe, _) = Celebration(1.5, false, false);
        if (cheer < .99f || pump < .99f || mate < .6f || matePump > 0 || foe > 0 || Celebration(6.5, true, true).Cheer > 0) throw new Exception("3D goal celebration weights");
        Animate(1 / 60.0);
        if (_figures["a1"].Act.Cheer <= 0) throw new Exception("3D goal: the scorer does not celebrate");
        _goalSide = -1;
        if (Math.Abs(_puck.Position.X - 12) > 1e-4 || Math.Abs(_puck.Position.Z + 3) > 1e-4 || Math.Abs(_puck.Position.Y - .3f) > 1e-4) throw new Exception("3D puck misplaced: " + _puck.Position);
        // a fight: the two face each other, each with his choreography (the winner's and the loser's)
        {
            static JsonObject Fighter(string fid, int fsd, double fx, bool fwin)
            {
                var fo = new JsonObject { ["id"] = fid, ["side"] = fsd, ["pos"] = new JsonObject { ["x"] = fx, ["y"] = 50.0 }, ["dir"] = new JsonObject { ["x"] = 0.0, ["y"] = 1.0 }, ["move"] = "fight", ["moveT"] = .5 };
                if (fwin) fo["fightWin"] = true;
                return fo;
            }
            SetFrame(new JsonObject { ["skaters"] = new JsonArray(Fighter("f1", 0, 40, true), Fighter("f2", 1, 41.5, false)) }, null);
            Animate(1 / 60.0);
            var f1 = _figures["f1"]; var f2 = _figures["f2"];
            if (f1.FightMe == null || f2.FightMe == null || f1.FightFoeId != "f2" || !f1.FightWin || f2.FightWin || (f1.Rig != null && f1.Act.Fight == null)
                || Math.Abs(Mathf.Wrap(f1.Heading - f2.Heading, -Mathf.Pi, Mathf.Pi)) < 3f || f1.Act.FoeAhead < .3f || f1.Act.FoeAhead > 2)
                throw new Exception($"3D fight not staged (headings {f1.Heading:0.00}/{f2.Heading:0.00}, apart {f1.Act.FoeAhead:0.00} m)");
            GD.Print("3D fight: ", FightMotion.SelfTest(), "; ", OfficialCrew.SelfTest());
        }
        string old = CameraMode;
        foreach (var mode in LiveCameras.Modes)
        {
            CameraMode = mode; ApplyCamera(1 / 60.0, true);
            var p = LastPose; if (!double.IsFinite(p.Pos.X + p.Pos.Y + p.Pos.Z + p.Fov) || p.Pos.Y <= 0 || p.Fov < 10 || p.Fov > 90 || Math.Abs(p.Pos.X) > 40) throw new Exception("3D camera " + mode + " out of the arena");
        }
        CameraMode = old; ClearFigures(); _frame = null; Sync(); ApplyCamera(0, true);
        if (IceTexture().GetWidth() != 1200 || IceTexture().GetHeight() != 600) throw new Exception("Ice texture size");
        var iceArray = FindChild("Ice", true, false) is MeshInstance3D iceMesh ? iceMesh.Mesh as ArrayMesh : null;
        if (iceArray == null || iceArray.SurfaceGetArrayLen(0) != Outline(0).Count * 3)
            throw new Exception("Ice is not a closed rounded triangle mesh");
        var icePixels = IceTexture().GetImage();
        if (icePixels.GetPixel(0, 0).A > .01f || icePixels.GetPixel(icePixels.GetWidth() / 2, icePixels.GetHeight() / 2).A < .99f)
            throw new Exception("Ice rounded-corner alpha or centre coverage is wrong");
    }
}

/// <summary>One skater's fall followed from frame to frame (fallMotion.ts trackFall / fallTilt).</summary>
internal sealed class FallTrack
{
    private float _prev, _peak, _seed; private double _land = -1;
    private float _lastFall; private double _lastTau; private State _lastState; private bool _hasLastState;
    internal readonly record struct State(float Tip, float Up, float Impact, float Settle, float Seed);
    private static float Smooth(float v) { float t = Math.Clamp(v, 0, 1); return t * t * (3 - 2 * t); }
    internal void Reset() { _prev = 0; _peak = 0; _seed = 0; _land = -1; _hasLastState = false; }

    /// <summary>The phase of the fall now (`tau` s of drawn time): going over, the rebound off the ice, getting up.</summary>
    internal State Step(float fall, double tau)
    {
        // Drive(0) is a redraw, not another simulation step.  In particular, do not let a repeated
        // fall sample re-run the landing/rebound transition while the picture is paused.
        if (_hasLastState && fall == _lastFall && tau == _lastTau) return _lastState;
        State Done(State state) { _lastFall = fall; _lastTau = tau; _lastState = state; _hasLastState = true; return state; }
        if (fall <= 0) { _prev = 0; _peak = 0; _land = -1; return Done(new State(0, 0, 0, 0, _seed)); }
        // a new fall: going down again after having started back up
        if (_prev <= 0 || (fall > _prev + .02f && _peak > _prev + .3f)) { _peak = 0; _land = -1; _seed = (float)(tau * 7.31 % 1); }
        _peak = Math.Max(_peak, fall);
        bool rising = fall >= _prev - 1e-4f;
        // down: all the way over, or it has stopped going further (a short fall)
        if (_land < 0 && (fall >= .995f || (!rising && _peak > .5f))) _land = tau;
        _prev = fall;
        float up = _land >= 0 && fall < _peak - .01f ? Math.Clamp(1 - fall / _peak, 0, 1) : 0;
        float dt = _land >= 0 ? (float)(tau - _land) : -1;
        float impact = dt >= 0 && up == 0 ? MathF.Exp(-dt * 7) * MathF.Sin(dt * 25) : 0;
        return Done(new State(fall, up, impact, dt >= 0 ? Smooth(dt / .5f) : 0, _seed));
    }

    /// <summary>How far over (rad): forward + / back −, onto his right + / left −; and how far the body's middle lies from
    /// his skates (m, along his facing and to his right).</summary>
    internal static (float Pitch, float Roll, float Fwd, float Right) Tilt(string kind, int side, float fall, State st, bool dive)
    {
        if (fall <= 0) return (0, 0, 0, 0);
        if (dive) return (fall * 1.45f, 0, -.85f * fall, 0);
        // going over: a body falling — slow at first, still moving fast when it hits; getting up: under control
        float g = st.Up > 0 ? Smooth(fall) : fall * fall * (1.6f - .6f * fall), bounce = .1f * st.Impact, s = st.Seed - .5f;
        float pitch, roll;
        if (kind == "front") { pitch = 1.42f * g - bounce; roll = s * .3f * g; }
        else if (kind == "side") { roll = side * (1.32f * g - bounce); pitch = -(.18f + .2f * st.Seed) * g; }
        else { pitch = -1.4f * g + bounce; roll = s * .35f * g; }
        return (pitch, roll, -.55f * MathF.Sin(pitch), -.55f * MathF.Sin(roll));
    }
}
