using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>Club colours of the 3D kit — the original's UniformColors (src/game/uniforms.ts).</summary>
internal sealed record Kit3D(Color Jersey, Color Trim, Color Trim2, Color Pants, Color Socks, Color SockTrim, Color Helmet, Color Glove, Color NumberFill, Color NumberStroke, Color Pads)
{
    internal static Kit3D From(System.Text.Json.Nodes.JsonNode? node, RinkPainter.Kit fallback)
    {
        Color C(string key, Color d) => node?[key] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var s) && Color.HtmlIsValid(s) ? Color.FromHtml(s) : d;
        var dark = Color.FromHtml("#161c26");
        var jersey = C("jersey", fallback.Jersey); var trim = C("trim", fallback.Trim);
        return new Kit3D(jersey, trim, C("trim2", fallback.NumberStroke), C("pants", dark), C("socks", jersey), C("sockTrim", trim), C("helmet", jersey),
            C("glove", jersey.Luminance > .7f ? trim : dark), C("numberFill", fallback.NumberFill), C("numberStroke", fallback.NumberStroke), C("pads", Color.FromHtml("#f4f6f8")));
    }
    internal static readonly Kit3D Official = new(Color.FromHtml("#f2f2f2"), Color.FromHtml("#111111"), Color.FromHtml("#ff7a1a"), Color.FromHtml("#111111"), Color.FromHtml("#111111"),
        Color.FromHtml("#111111"), Color.FromHtml("#111111"), Color.FromHtml("#111111"), Colors.Black, Colors.White, Colors.Black);
}

/// <summary>
/// A player in the 3D match on the original's body (Quaternius «Ultimate Modular Men», CC0 — the same file as
/// src/assets/hockey-player.glb, decoded for Godot and with kitUp's pads baked in by godot/tools/build-player-model.mjs),
/// painted by a port of the original's kit shader (stripes from the rest-pose coordinates in COLOR_0).
/// The motion is procedural, as in the original (playerModel.ts): every frame the skeleton is posed from the player's
/// speed and heading with two-bone IK — blades on the ice in a skating stride, both gloves on the stick, the blade on the
/// puck for the carrier, a windup and a follow-through on a shot, the goalie's stance and butterfly. It is a much
/// smaller rig than the original's (no dekes, checks, celebrations, fights or grip solver).
/// Character space (this figure's Model node): +y up, +z forward, +x the player's left — as in the original.
/// </summary>
internal sealed class PlayerFigure3D
{
    internal const string ModelPath = "res://assets/models/hockey-player.glb";
    /// <summary>The blades lift the body off the ice (playerModel.ts LIFT).</summary>
    internal const float Lift = .06f;
    /// <summary>COLOR_0.g maximum of the Jersey section as written by the converter; ~0.90 would mean the importer sRGB-encoded it.</summary>
    internal const float JerseyColorMaxG = .7869f;

    private static PackedScene? _template; private static bool _templateTried;
    internal static string? LoadError { get; private set; }
    /// <summary>The imported model, or null (with LoadError) — the caller then keeps the simple figures.</summary>
    internal static PackedScene? Template()
    {
        if (_templateTried) return _template;
        _templateTried = true;
        try
        {
            if (!ResourceLoader.Exists(ModelPath)) { LoadError = "model not imported: " + ModelPath; return null; }
            _template = GD.Load<PackedScene>(ModelPath);
            if (_template == null) LoadError = "model did not load";
        }
        catch (Exception e) { LoadError = e.Message; _template = null; }
        return _template;
    }

    internal readonly Node3D Model = new() { Name = "Model" };
    private readonly Node3D _instance;
    private readonly Skeleton3D _sk;
    private readonly Transform3D _k, _kInv; // skeleton space ↔ character space
    private readonly Basis _kRot, _kRotInv;
    private readonly int[] _parent, _order; private readonly Transform3D[] _rest, _restG; private readonly Vector3[] _restScale, _restPos;
    private readonly Quaternion[] _restRot;
    private readonly Basis[] _restScaleBasis, _restBasisOrthoInv, _kRestOrtho;
    private readonly Quaternion[] _rot; private readonly Vector3[] _pos; private readonly Transform3D[] _g;
    private readonly int _hips, _abdomen, _torso, _chest, _neck, _head;
    private readonly int[] _upperArm = new int[2], _lowerArm = new int[2], _hand = new int[2], _upperLeg = new int[2], _lowerLeg = new int[2], _foot = new int[2];
    private readonly float _armReach, _legLen;
    private readonly bool _goalie, _official;
    /// <summary>+1 when the blade is on the player's left (+x): a left-handed shot. Goalies: +1 = catching glove on the left.</summary>
    private readonly int _bladeSide;
    private readonly Node3D _stick = new() { Name = "Stick" }, _helmet = new() { Name = "Helmet" };
    /// <summary>In a fight: what lies on the ice (bit 0/1 the gloves, bit 2 the helmet) and his punching side.</summary>
    private int _offGear; private float _offSide = 1;
    internal int GearOff => _offGear;
    private readonly MeshInstance3D _shaft, _blade;
    private readonly MeshInstance3D? _knob, _paddle, _bladeTape;
    private readonly Node3D[] _gloves = new Node3D[2], _blades = new Node3D[2], _pads = new Node3D[2];
    private readonly Label3D? _number;
    internal bool SrgbColors { get; }

    // motion state
    private Vector3 _lastWorld; private bool _hasLast; private Vector2 _vel; private float _heading, _turn; private double _phase;
    private float _bank, _release, _drop, _dribbleT, _windPeak;
    /// <summary>The last release's follow-through: 0 a pass, 1 a wrist shot, 2 a snap shot, 3 a slap shot.</summary>
    private int _releaseKind;
    /// <summary>
    /// A hard stop (skateGait.ts): a big drop in speed going forward, held a moment while the blades dig in. _stopSide
    /// is the way his hips and toes turn in it (+1 to his left), each player's own.
    /// </summary>
    private float _lastSpeed, _acc, _stopHold, _stop, _sinceMove, _burst, _cross, _shuffle, _oneHand, _save; private Vector3 _saveAt; private Vector2 _velSample; private readonly int _stopSide;
    // subtle per-player skating style seeded from shirt number (power/speed/glide feel)
    private readonly float _styleWide, _styleLow, _styleLean, _styleSeed;
    internal float Stopping => _stop;
    internal float Speed => _vel.Length();
    /// <summary>When driving a synthetic replay clip with slow/sparse tracks, amplify the visual stride curve so skaters look alive.</summary>
    internal bool ReplayBoost { get; set; }
    /// <summary>Clears cached velocity/heading/gait springs after a replay jump or seek.</summary>
    internal void ResetMotion()
    {
        _hasLast = false; _lastWorld = Vector3.Zero; _heading = 0;
        _vel = Vector2.Zero; _velSample = Vector2.Zero; _sinceMove = 0; _phase = 0;
        _turn = 0; _bank = 0; _lastSpeed = 0; _acc = 0; _stopHold = 0; _stop = 0;
        _burst = 0; _cross = 0; _shuffle = 0; _oneHand = 0;
        _release = 0; _releaseKind = 0; _drop = 0; _dribbleT = 0; _windPeak = 0;
        _save = 0; _saveAt = Vector3.Zero; _lastCarry = Vector3.Zero; _carrySince = 9; _sitUp = 0;
        _lastBladeCenter = Vector3.Zero; _lastBladeNormal = Vector3.Right; LastBlade = Vector3.Zero; _lastPuckChar = null;
        Array.Clear(LastGrip); _stickDir = Vector3.Up; ReachPull = 0; _offGear = 0; _offSide = 1; _act = new Action();
        Array.Clear(_legAt); Array.Clear(_legPole); Array.Clear(_legW); Array.Clear(_legYaw);
        _sent = false; _sentHand[0] = _sentHand[1] = -1;
    }
    /// <summary>His velocity from the moves between frames (world x, z; m/s).</summary>
    internal Vector2 Velocity => _vel;
    /// <summary>Where blade `s` (0 his left) touches: the bottom of its steel, world (the cuts in the ice follow it).</summary>
    /// <summary>Where a trophy held in both hands sits (world): between the gloves (playerModel.ts cupPoint).</summary>
    internal Vector3 CupPoint() { var c = (ToChar(_g[_hand[0]].Origin) + ToChar(_g[_hand[1]].Origin)) * .5f; return Model.IsInsideTree() ? Model.GlobalTransform * c : c; }
    internal Vector3 BladeWorld(int s) => _blades[s].IsInsideTree() ? _blades[s].GlobalPosition : Vector3.Zero;
    internal float LegLength => _legLen;
    internal float ArmReach => _armReach;
    internal bool Goalie => _goalie;
    internal bool Official => _official;
    internal float Drop => _drop;
    internal float ReleaseLeft => _release;
    internal Vector3 LastBlade { get; private set; }
    private Vector3 _lastBladeCenter, _lastBladeNormal = Vector3.Right;
    private Vector3? _lastPuckChar;
    /// <summary>Transient stick-reach lunge (0..1) set by Rink3DView when reaching for a loose puck or pulling it in.</summary>
    internal float ReachPull;
    /// <summary>Where the carried puck rests flush against the blade tape on the ice (world space, Y = 0).</summary>
    internal Vector3 BladePuckWorld()
    {
        if (!Model.IsInsideTree() || !_stick.Visible || _lastBladeCenter.Y > .2f) return Vector3.Zero;
        // puck cylinder radius (0.057 m) + half blade thickness (0.007 m) = 0.064 m: kisses the tape with zero clipping or gap
        var w = Model.GlobalTransform * (_lastBladeCenter + _lastBladeNormal * .064f);
        return new Vector3(w.X, 0, w.Z);
    }
    internal Vector3[] LastGrip { get; } = new Vector3[2];

    internal PlayerFigure3D(PackedScene template, Kit3D kit, bool goalie, bool official, char hand, string number)
    {
        _goalie = goalie; _official = official;
        _bladeSide = hand == 'R' ? -1 : 1;
        int hash = 17; foreach (char c in number) hash = hash * 31 + c;
        _stopSide = (hash & 1) != 0 ? 1 : -1;
        _styleSeed = ((hash >> 2) & 63) / 63f;
        _styleWide = (((hash >> 4) & 31) / 31f - .5f) * .045f;
        _styleLow = (((hash >> 6) & 31) / 31f - .5f) * .04f;
        _styleLean = (((hash >> 8) & 31) / 31f - .5f) * .07f;
        _instance = template.Instantiate<Node3D>(); _instance.Name = "Body"; _instance.Position = new Vector3(0, Lift, 0);
        Model.AddChild(_instance);
        _sk = Find<Skeleton3D>(_instance) ?? throw new Exception("player model has no Skeleton3D");
        // skeleton space → instance space (the importer may keep the FBX armature's −90°/×100 on a parent node)
        var k = Transform3D.Identity;
        for (Node? n = _sk; n != null; n = n == _instance ? null : n.GetParent()) if (n is Node3D n3) k = n3.Transform * k;
        _k = k; // character space = the Model node: the body stands on its blades, LIFT over the ice at y = 0
        _kInv = _k.AffineInverse(); _kRot = _k.Basis.Orthonormalized(); _kRotInv = _kRot.Inverse();

        int count = _sk.GetBoneCount();
        _parent = new int[count]; _rest = new Transform3D[count]; _restG = new Transform3D[count]; _restScale = new Vector3[count];
        _restPos = new Vector3[count]; _restRot = new Quaternion[count];
        _restScaleBasis = new Basis[count]; _restBasisOrthoInv = new Basis[count]; _kRestOrtho = new Basis[count];
        _rot = new Quaternion[count]; _pos = new Vector3[count]; _g = new Transform3D[count];
        for (int i = 0; i < count; i++)
        {
            _parent[i] = _sk.GetBoneParent(i); _rest[i] = _sk.GetBoneRest(i); _restScale[i] = _rest[i].Basis.Scale;
            _restRot[i] = _rest[i].Basis.GetRotationQuaternion(); _restPos[i] = _rest[i].Origin;
            _restScaleBasis[i] = Basis.FromScale(_restScale[i]);
        }
        _order = Order(_parent);
        _hips = Bone("Hips"); _abdomen = Bone("Abdomen"); _torso = Bone("Torso"); _chest = Bone("Chest"); _neck = Bone("Neck"); _head = Bone("Head");
        for (int s = 0; s < 2; s++)
        {
            string side = s == 0 ? "L" : "R";
            _upperArm[s] = Bone("UpperArm." + side); _lowerArm[s] = Bone("LowerArm." + side); _hand[s] = Bone("Hand." + side);
            _upperLeg[s] = Bone("UpperLeg." + side); _lowerLeg[s] = Bone("LowerLeg." + side); _foot[s] = Bone("Foot." + side);
        }
        ResetPose(); Solve();
        Array.Copy(_g, _restG, count);
        for (int i = 0; i < count; i++)
        {
            var bo = _restG[i].Basis.Orthonormalized();
            _restBasisOrthoInv[i] = bo.Inverse() * _kRotInv;
            _kRestOrtho[i] = _kRot * bo;
        }
        // the bones the motion turns (the named ones and what they hang from); the fingers stay as they rest and are
        // left out of the solves; each posed bone's own subtree, so turning it re-solves only what hangs from it
        var posed = new bool[count];
        foreach (int b in new[] { _hips, _abdomen, _torso, _chest, _neck, _head, _upperArm[0], _upperArm[1], _lowerArm[0], _lowerArm[1], _hand[0], _hand[1],
                     _upperLeg[0], _upperLeg[1], _lowerLeg[0], _lowerLeg[1], _foot[0], _foot[1] })
            for (int i = b; i >= 0 && !posed[i]; i = _parent[i]) posed[i] = true;
        _posedOrder = _order.Where(i => posed[i]).ToArray();
        _sub = new int[count][];
        for (int b = 0; b < count; b++)
            _sub[b] = posed[b] ? _posedOrder.Where(i => { for (int j = i; j >= 0; j = _parent[j]) if (j == b) return true; return false; }).ToArray() : Array.Empty<int>();
        _sentRot = new Quaternion[count]; _sentPos = new Vector3[count];
        _armReach = (Dist(_upperArm[0], _lowerArm[0]) + Dist(_lowerArm[0], _hand[0])) * ScaleChar();
        _legLen = (Dist(_upperLeg[0], _lowerLeg[0]) + Dist(_lowerLeg[0], _foot[0])) * ScaleChar();

        // kit materials on the imported sections (by section material: Jersey/Skin/Pants/Skate…)
        bool srgb = false;
        foreach (var mi in FindAll<MeshInstance3D>(_instance))
        {
            mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            var mesh = mi.Mesh; if (mesh == null) continue;
            bool legs = mi.Name.ToString().Contains("Legs") || HasSurface(mesh, "Pants"), feet = mi.Name.ToString().Contains("Feet") || HasSurface(mesh, "Skate");
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                string m = mesh.SurfaceGetMaterial(i)?.ResourceName ?? "";
                Material? mat = null;
                if (feet) mat = Glossy(Color.FromHtml("#141820"), .38f, .18f, .35f);
                else if (m == "Jersey") { mat = KitMaterial(official ? 4 : 0, kit.Jersey, kit.Trim, kit.Trim2); if (mesh is ArrayMesh am && MaxColorG(am, i) is float g) srgb = g > .84f; }
                else if (legs && m == "Skin") mat = KitMaterial(1, kit.Socks, kit.SockTrim, kit.Trim2);
                else if (legs && m == "Pants") mat = KitMaterial(2, kit.Pants, kit.Trim, kit.Trim2);
                if (mat != null) mi.SetSurfaceOverrideMaterial(i, mat);
            }
        }
        SrgbColors = srgb;
        if (srgb) foreach (var mi in FindAll<MeshInstance3D>(_instance)) for (int i = 0; i < (mi.Mesh?.GetSurfaceCount() ?? 0); i++)
            if (mi.GetSurfaceOverrideMaterial(i) is ShaderMaterial sm) sm.SetShaderParameter("srgb_colors", true);

        // gear: sculpted pro helmet/mask, gloves, blocker/catcher, leg pads, skate holders & runners, stick with tape/paddle
        var shellMat = Glossy(goalie ? kit.Helmet.Lerp(Colors.White, .26f) : kit.Helmet, .24f, .12f, .65f);
        var darkTrimMat = Glossy(Color.FromHtml("#141820"), .48f, .1f);
        var visorMat = Glossy(new Color(.62f, .82f, .98f, .36f), .08f, .18f, .8f, transparent: true);
        var steelMat = Glossy(Color.FromHtml("#dce6ee"), .18f, .92f);
        var holderMat = Glossy(Color.FromHtml("#eef2f6"), .34f, .05f);
        var padMat = Glossy(kit.Pads, .52f, .02f, .12f);
        var padAccentMat = Glossy(kit.Jersey, .55f, .04f);
        var padTrimMat = Glossy(kit.Trim, .52f, .04f);
        var gloveMat = Glossy(kit.Glove, .62f, .04f);
        var gloveCuffMat = Glossy(kit.Glove.Darkened(.18f), .56f, .05f);
        var stickCarbonMat = Glossy(Color.FromHtml("#1d2229"), .36f, .32f, .25f);
        var tapeMat = Glossy(Color.FromHtml("#f0f3f7"), .82f);
        var darkTapeMat = Glossy(Color.FromHtml("#1a1d22"), .84f);
        var goalieWoodMat = Glossy(Color.FromHtml("#dfd8c8"), .48f, .08f);

        static MeshInstance3D Part(Node3D to, Mesh mesh, Material mat, Vector3 at, Vector3? rotDeg = null, Vector3? scale = null)
        {
            var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            if (rotDeg is Vector3 r) mi.RotationDegrees = r;
            if (scale is Vector3 sc) mi.Scale = sc;
            to.AddChild(mi);
            return mi;
        }

        Model.AddChild(_helmet);
        if (official)
        {
            // Open-face referee helmet fitted to measured Casual_Head bounds (crown Y=0.238, brow Y=0.130, nose Z=0.132)
            Part(_helmet, new SphereMesh { Radius = .118f, Height = .126f, IsHemisphere = true, RadialSegments = 20, Rings = 8 }, shellMat, new Vector3(0, .134f, .008f), new Vector3(-4, 0, 0), new Vector3(1.0f, 1.0f, 1.18f));
            Part(_helmet, new SphereMesh { Radius = .114f, Height = .134f, IsHemisphere = true, RadialSegments = 16, Rings = 6 }, shellMat, new Vector3(0, .122f, -.004f), new Vector3(-94, 0, 0), new Vector3(1.0f, 1.0f, .92f));
            Part(_helmet, new TorusMesh { InnerRadius = .112f, OuterRadius = .123f, Rings = 22, RingSegments = 8 }, darkTrimMat, new Vector3(0, .134f, .008f), new Vector3(-4, 0, 0), new Vector3(1.0f, .42f, 1.18f));
            foreach (float sx in new[] { -1f, 1f })
                Part(_helmet, new BoxMesh { Size = new Vector3(.014f, .072f, .054f) }, darkTrimMat, new Vector3(sx * .116f, .088f, -.004f), new Vector3(0, sx * -10, sx * -6));
        }
        else if (goalie)
        {
            // Anatomical open-front goalie mask fitted strictly outside Casual_Head bounds (X=±0.107, Y=-0.088..0.238, Z=-0.105..0.132)
            Part(_helmet, new SphereMesh { Radius = .124f, Height = .132f, IsHemisphere = true, RadialSegments = 20, Rings = 9 }, shellMat, new Vector3(0, .136f, .008f), new Vector3(-4, 0, 0), new Vector3(1.0f, 1.0f, 1.19f));
            // Back occipital dome
            Part(_helmet, new SphereMesh { Radius = .120f, Height = .138f, IsHemisphere = true, RadialSegments = 16, Rings = 7 }, shellMat, new Vector3(0, .120f, -.006f), new Vector3(-95, 0, 0), new Vector3(1.0f, 1.0f, .96f));
            // Cheek/temple side shells framing the open face port (outside ear width)
            foreach (float sx in new[] { -1f, 1f })
            {
                Part(_helmet, new SphereMesh { Radius = .092f, Height = .152f, RadialSegments = 12, Rings = 6 }, shellMat, new Vector3(sx * .112f, .076f, .042f), new Vector3(14, sx * 16, sx * -6), new Vector3(.34f, .86f, 1.02f));
                Part(_helmet, new BoxMesh { Size = new Vector3(.012f, .036f, .105f) }, padAccentMat, new Vector3(sx * .134f, .080f, .045f), new Vector3(-16, sx * 14, 0));
            }
            // Sculpted angled chin/jaw guard wrapping cleanly outside Z=0.132 chin
            Part(_helmet, new SphereMesh { Radius = .102f, Height = .098f, IsHemisphere = true, RadialSegments = 16, Rings = 6 }, shellMat, new Vector3(0, .062f, .056f), new Vector3(148, 0, 0), new Vector3(.96f, 1.0f, 1.15f));
            // Flush crown stripe hugging the dome curve
            Part(_helmet, new SphereMesh { Radius = .126f, Height = .134f, IsHemisphere = true, RadialSegments = 16, Rings = 7 }, padAccentMat, new Vector3(0, .136f, .008f), new Vector3(-4, 0, 0), new Vector3(.26f, 1.01f, 1.20f));
            Part(_helmet, new SphereMesh { Radius = .127f, Height = .135f, IsHemisphere = true, RadialSegments = 14, Rings = 6 }, padTrimMat, new Vector3(0, .136f, .008f), new Vector3(-4, 0, 0), new Vector3(.09f, 1.015f, 1.205f));
            // Dark recessed interior strictly in front of the face mesh (Z=0.142 > 0.132) so no skin pokes through
            Part(_helmet, GoalieFacePortMesh(), darkTrimMat, new Vector3(0, .092f, .022f));
            // Low-profile rear backplate & elastic harness straps
            Part(_helmet, new BoxMesh { Size = new Vector3(.156f, .142f, .022f) }, darkTrimMat, new Vector3(0, .106f, -.142f), new Vector3(-10, 0, 0));
            foreach (float sy in new[] { .062f, .148f })
                Part(_helmet, new TorusMesh { InnerRadius = .118f, OuterRadius = .126f, Rings = 16, RingSegments = 6 }, holderMat, new Vector3(0, sy, -.030f), Vector3.Zero, new Vector3(1.0f, .32f, 1.04f));
            // Contoured curved wire cage well clear in front of the dark cavity (Z=0.158..0.172)
            Part(_helmet, GoalieCageMesh(), steelMat, new Vector3(0, .094f, .026f));
        }
        else
        {
            // Pro open-face skater helmet fitted to measured Casual_Head bounds (crown Y=0.238, brow Y=0.130, ears X=±0.107, nose Z=0.132)
            Part(_helmet, new SphereMesh { Radius = .118f, Height = .126f, IsHemisphere = true, RadialSegments = 20, Rings = 9 }, shellMat, new Vector3(0, .134f, .008f), new Vector3(-4, 0, 0), new Vector3(1.0f, 1.0f, 1.18f));
            Part(_helmet, new SphereMesh { Radius = .114f, Height = .134f, IsHemisphere = true, RadialSegments = 16, Rings = 6 }, shellMat, new Vector3(0, .122f, -.004f), new Vector3(-94, 0, 0), new Vector3(1.0f, 1.0f, .92f));
            // Flush center seam ridge hugging the dome
            Part(_helmet, new SphereMesh { Radius = .120f, Height = .128f, IsHemisphere = true, RadialSegments = 14, Rings = 6 }, padTrimMat, new Vector3(0, .134f, .008f), new Vector3(-4, 0, 0), new Vector3(.14f, 1.01f, 1.19f));
            // Flush dark rubber brow rim sitting cleanly above the eyebrows
            Part(_helmet, new TorusMesh { InnerRadius = .112f, OuterRadius = .123f, Rings = 22, RingSegments = 8 }, darkTrimMat, new Vector3(0, .134f, .008f), new Vector3(-4, 0, 0), new Vector3(1.0f, .42f, 1.18f));
            // Rear occipital pad
            Part(_helmet, new BoxMesh { Size = new Vector3(.146f, .054f, .026f) }, darkTrimMat, new Vector3(0, .068f, -.122f), new Vector3(-18, 0, 0));
            foreach (float sx in new[] { -1f, 1f })
            {
                // Sleek ear loop guard clearing ears (X=±0.116 > 0.107)
                Part(_helmet, new BoxMesh { Size = new Vector3(.014f, .072f, .052f) }, darkTrimMat, new Vector3(sx * .116f, .088f, -.004f), new Vector3(0, sx * -10, sx * -6));
                // Slim side crown vent recess
                Part(_helmet, new BoxMesh { Size = new Vector3(.012f, .016f, .074f) }, darkTrimMat, new Vector3(sx * .092f, .192f, .036f), new Vector3(10, sx * 22, sx * -26));
                // Chinstrap descending cleanly outside the cheeks to the jaw
                Part(_helmet, new BoxMesh { Size = new Vector3(.009f, .082f, .016f) }, darkTrimMat, new Vector3(sx * .096f, .024f, .024f), new Vector3(14, 0, sx * 20));
            }
            // Curved tinted half-visor cleanly in front of the eyes/brow (max skin r=0.112 vs visor r=0.128)
            Part(_helmet, VisorMesh(), visorMat, new Vector3(0, .106f, .008f));
        }

        for (int s = 0; s < 2; s++)
        {
            _gloves[s] = new Node3D { Name = s == 0 ? "GloveL" : "GloveR" }; Model.AddChild(_gloves[s]);
            if (official)
                Part(_gloves[s], new SphereMesh { Radius = .05f, Height = .1f, RadialSegments = 10, Rings = 5 }, Glossy(Color.FromHtml("#e0b48c"), .72f), Vector3.Zero);
            else if (goalie && (s == 0) == (_bladeSide > 0))
            {
                // Goalie Catcher (Trapper): broad oval cuff + flared palm + dark laced web pocket
                Part(_gloves[s], new SphereMesh { Radius = .135f, Height = .27f, RadialSegments = 14, Rings = 7 }, padMat, Vector3.Zero, scale: new Vector3(1.28f, 1.18f, .62f));
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.19f, .19f, .038f) }, darkTrimMat, new Vector3(_bladeSide * .04f, .05f, .068f), new Vector3(-12, _bladeSide * 10, 0));
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.23f, .032f, .05f) }, padAccentMat, new Vector3(0, -.07f, .05f));
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.21f, .02f, .052f) }, padTrimMat, new Vector3(0, -.095f, .05f));
                Part(_gloves[s], new CylinderMesh { TopRadius = .085f, BottomRadius = .098f, Height = .12f, RadialSegments = 12 }, gloveCuffMat, new Vector3(0, -.06f, -.08f), new Vector3(90, 0, 0));
            }
            else if (goalie)
            {
                // Goalie Blocker: angled rectangular deflection board + curved top ramp + club graphic stripe
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.23f, .34f, .052f) }, padMat, Vector3.Zero);
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.232f, .065f, .068f) }, padMat, new Vector3(0, .148f, .016f), new Vector3(-28, 0, 0));
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.055f, .30f, .058f) }, padAccentMat, new Vector3(-_bladeSide * .065f, -.01f, .004f));
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.02f, .30f, .06f) }, padTrimMat, new Vector3(-_bladeSide * .025f, -.01f, .004f));
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.13f, .16f, .08f) }, darkTrimMat, new Vector3(0, -.02f, -.055f));
            }
            else
            {
                // Pro skater glove: contoured hand + rounded knuckle roll + thumb + flared split cuff with stripe
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.096f, .105f, .118f) }, gloveMat, Vector3.Zero);
                Part(_gloves[s], new CylinderMesh { TopRadius = .044f, BottomRadius = .044f, Height = .098f, RadialSegments = 8 }, gloveMat, new Vector3(0, .035f, .048f), new Vector3(0, 0, 90));
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.032f, .048f, .072f) }, gloveMat, new Vector3(s == 0 ? -.052f : .052f, -.012f, .025f), new Vector3(-18, 0, 0));
                Part(_gloves[s], new CylinderMesh { TopRadius = .056f, BottomRadius = .064f, Height = .115f, RadialSegments = 10 }, gloveCuffMat, new Vector3(0, 0, -.108f), new Vector3(90, 0, 0), new Vector3(.95f, 1, 1.05f));
                Part(_gloves[s], new BoxMesh { Size = new Vector3(.112f, .02f, .024f) }, padTrimMat, new Vector3(0, .048f, -.112f));
            }
            _blades[s] = new Node3D(); Model.AddChild(_blades[s]);
            // Pro skate blade holder (white molded towers + bridge) + polished steel runner
            Part(_blades[s], new BoxMesh { Size = new Vector3(.011f, .022f, .31f) }, steelMat, new Vector3(0, .011f, .03f));
            Part(_blades[s], new BoxMesh { Size = new Vector3(.028f, .038f, .07f) }, holderMat, new Vector3(0, .038f, -.055f));
            Part(_blades[s], new BoxMesh { Size = new Vector3(.028f, .038f, .075f) }, holderMat, new Vector3(0, .038f, .105f));
            Part(_blades[s], new BoxMesh { Size = new Vector3(.024f, .022f, .22f) }, holderMat, new Vector3(0, .032f, .025f));
            if (goalie)
            {
                // Multi-roll butterfly leg pads (unit Y span 1.0 scaled by PlaceGear)
                _pads[s] = new Node3D(); Model.AddChild(_pads[s]);
                Part(_pads[s], new BoxMesh { Size = new Vector3(.27f, .96f, .16f) }, padMat, Vector3.Zero);
                Part(_pads[s], new BoxMesh { Size = new Vector3(.265f, .16f, .19f) }, padMat, new Vector3(0, -.42f, .035f), new Vector3(14, 0, 0));
                // 3 horizontal knee/thigh rolls
                foreach (float ry in new[] { .22f, .34f, .44f })
                    Part(_pads[s], new CylinderMesh { TopRadius = .052f, BottomRadius = .052f, Height = .268f, RadialSegments = 10 }, padMat, new Vector3(0, ry, .078f), new Vector3(0, 0, 90), new Vector3(.72f, 1, 1.05f));
                // Outer club-color graphic bands
                float outX = s == 0 ? .095f : -.095f;
                Part(_pads[s], new BoxMesh { Size = new Vector3(.058f, .86f, .17f) }, padAccentMat, new Vector3(outX, -.02f, .004f));
                Part(_pads[s], new BoxMesh { Size = new Vector3(.022f, .86f, .175f) }, padTrimMat, new Vector3(outX * .64f, -.02f, .005f));
                // Dark rear leg channel & straps
                Part(_pads[s], new BoxMesh { Size = new Vector3(.18f, .78f, .05f) }, darkTrimMat, new Vector3(0, -.02f, -.085f));
            }
        }
        _shaft = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.026f, .026f, 1) }, MaterialOverride = goalie ? goalieWoodMat : stickCarbonMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _blade = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.013f, goalie ? .095f : .072f, goalie ? .40f : .33f) }, MaterialOverride = goalie ? goalieWoodMat : tapeMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _stick.AddChild(_shaft); _stick.AddChild(_blade);
        if (!official)
        {
            _knob = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.036f, .036f, .085f) }, MaterialOverride = darkTapeMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _bladeTape = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.016f, goalie ? .098f : .076f, goalie ? .22f : .20f) }, MaterialOverride = goalie ? tapeMat : darkTapeMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _stick.AddChild(_knob); _stick.AddChild(_bladeTape);
            if (goalie)
            {
                _paddle = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.024f, .086f, .56f) }, MaterialOverride = goalieWoodMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                var pStripe = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.026f, .088f, .10f) }, MaterialOverride = padAccentMat, Position = new Vector3(0, 0, .06f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                _paddle.AddChild(pStripe);
                _stick.AddChild(_paddle);
            }
        }
        MergeGroup(_helmet);
        for (int s = 0; s < 2; s++) { MergeGroup(_gloves[s]); MergeGroup(_blades[s]); if (_pads[s] != null) MergeGroup(_pads[s]!); }
        _stick.Visible = !official; Model.AddChild(_stick);
        if (!official && number.Length > 0)
        {
            _number = new Label3D { Text = number, FontSize = 96, PixelSize = .0024f, OutlineSize = 18, Modulate = kit.NumberFill, OutlineModulate = kit.NumberStroke, DoubleSided = false, Shaded = false, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps };
            Model.AddChild(_number);
        }
        Update(1 / 60.0, Vector3.Zero, 0, null, 0, false);
    }

    private static T? Find<T>(Node n) where T : Node { if (n is T t) return t; foreach (var c in n.GetChildren()) if (Find<T>(c) is T f) return f; return null; }
    private static List<T> FindAll<T>(Node n, List<T>? into = null) where T : Node { into ??= new(); if (n is T t) into.Add(t); foreach (var c in n.GetChildren()) FindAll(c, into); return into; }
    private static bool HasSurface(Mesh m, string name) { for (int i = 0; i < m.GetSurfaceCount(); i++) if (m.SurfaceGetMaterial(i)?.ResourceName == name) return true; return false; }
    private static float? MaxColorG(ArrayMesh m, int surface)
    {
        var arrays = m.SurfaceGetArrays(surface); if (arrays.Count <= (int)Mesh.ArrayType.Color || arrays[(int)Mesh.ArrayType.Color].VariantType != Variant.Type.PackedColorArray) return null;
        var colors = arrays[(int)Mesh.ArrayType.Color].AsColorArray(); if (colors.Length == 0) return null;
        float g = 0; foreach (var c in colors) g = Math.Max(g, c.G); return g;
    }
    private int Bone(string name)
    {
        int i = _sk.FindBone(name); if (i < 0) i = _sk.FindBone(name.Replace('.', '_')); if (i < 0) i = _sk.FindBone(name.Replace(".", ""));
        if (i < 0) throw new Exception("player model bone missing: " + name); return i;
    }
    private static int[] Order(int[] parent)
    {
        var order = new List<int>(); var done = new bool[parent.Length];
        void Visit(int i) { if (done[i]) return; if (parent[i] >= 0) Visit(parent[i]); done[i] = true; order.Add(i); }
        for (int i = 0; i < parent.Length; i++) Visit(i);
        return order.ToArray();
    }
    private float Dist(int a, int b) => _g[a].Origin.DistanceTo(_g[b].Origin);

    /* ---------------- the skeleton ---------------- */

    private void ResetPose()
    {
        Array.Copy(_restRot, _rot, _rot.Length);
        Array.Copy(_restPos, _pos, _pos.Length);
    }
    private void Solve() => Solve(_order);
    private void Solve(int[] bones)
    {
        foreach (int i in bones)
        {
            var local = new Transform3D(new Basis(_rot[i]) * _restScaleBasis[i], _pos[i]);
            _g[i] = _parent[i] < 0 ? local : _g[_parent[i]] * local;
        }
    }
    private void SolveOne(int i)
    {
        var local = new Transform3D(new Basis(_rot[i]) * _restScaleBasis[i], _pos[i]);
        _g[i] = _parent[i] < 0 ? local : _g[_parent[i]] * local;
    }
    /// <summary>The bone was turned or moved: re-solve it and what hangs from it (all else is unchanged — the same result as a full solve).</summary>
    private void SolveFrom(int bone) { var sub = _sub[bone]; Solve(sub.Length > 0 ? sub : _order); }
    private readonly int[] _posedOrder; private readonly int[][] _sub;
    /// <summary>What the skeleton was last given (only changed bones are sent: each is a call into the engine).</summary>
    private readonly Quaternion[] _sentRot; private readonly Vector3[] _sentPos; private bool _sent; private readonly float[] _sentHand = { -1, -1 };
    private Vector3 ToSk(Vector3 character) => _kInv * character;
    private Vector3 ToChar(Vector3 skeleton) => _k * skeleton;
    /// <summary>A world offset from him (metres) in his character space, for the heading he faces (world yaw about +y).</summary>
    internal static Vector3 ToCharSpace(Vector3 rel, float heading)
    {
        var fwd = new Vector3(Mathf.Cos(heading), 0, -Mathf.Sin(heading)); var left = new Vector3(-Mathf.Sin(heading), 0, -Mathf.Cos(heading));
        return new Vector3(rel.Dot(left), rel.Y, rel.Dot(fwd));
    }
    /// <summary>Bone position in character space (after the last solve).</summary>
    internal Vector3 BoneChar(string name) { Solve(); return ToChar(_g[Bone(name)].Origin); }
    private Basis ParentRot(int i) => _parent[i] < 0 ? Basis.Identity : _g[_parent[i]].Basis.Orthonormalized();
    /// <summary>The bone's world (skeleton) orientation = a character-space rotation applied to its rest orientation.</summary>
    private void SetCharRotNoSolve(int bone, Basis characterRotation)
    {
        var desired = _kRotInv * characterRotation * _kRestOrtho[bone];
        _rot[bone] = (ParentRot(bone).Inverse() * desired).Orthonormalized().GetRotationQuaternion().Normalized();
        SolveOne(bone);
    }
    private void SetCharPosNoSolve(int bone, Vector3 character)
    {
        var p = _parent[bone] < 0 ? Transform3D.Identity : _g[_parent[bone]];
        _pos[bone] = p.AffineInverse() * ToSk(character);
        SolveOne(bone);
    }
    private void SetCharRot(int bone, Basis characterRotation)
    {
        var desired = _kRotInv * characterRotation * _kRestOrtho[bone];
        _rot[bone] = (ParentRot(bone).Inverse() * desired).Orthonormalized().GetRotationQuaternion().Normalized(); SolveFrom(bone);
    }
    private void SetCharPos(int bone, Vector3 character)
    {
        var p = _parent[bone] < 0 ? Transform3D.Identity : _g[_parent[bone]];
        _pos[bone] = p.AffineInverse() * ToSk(character); SolveFrom(bone);
    }
    /// <summary>Turns a bone so that its child lies on the line to the target (skeleton space).</summary>
    private void Aim(int bone, int child, Vector3 target)
    {
        var g = _g[bone]; Vector3 childPos = _g[child].Origin;
        Vector3 from = childPos - g.Origin, to = target - g.Origin;
        if (from.LengthSquared() < 1e-12f || to.LengthSquared() < 1e-12f) return;
        from = from.Normalized(); to = to.Normalized(); float dot = from.Dot(to);
        if (dot > .999999f) return;
        Quaternion arc = dot < -.9999f ? new Quaternion(from.Cross(Math.Abs(from.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized(), Mathf.Pi) : new Quaternion(from, to);
        var desired = new Basis(arc) * g.Basis.Orthonormalized();
        _rot[bone] = (ParentRot(bone).Inverse() * desired).Orthonormalized().GetRotationQuaternion().Normalized();
    }
    /// <summary>Two-bone IK in character space: direct 3-bone chain update (skips redundant full subtree sweeps).</summary>
    private void Limb(int upper, int lower, int end, Vector3 targetChar, Vector3 poleChar)
    {
        Vector3 a = _g[upper].Origin, target = ToSk(targetChar), pole = (_kRotInv * poleChar).Normalized();
        float l1 = Dist(upper, lower), l2 = Dist(lower, end);
        Vector3 d = target - a; float len = d.Length(); if (len < 1e-6f) return;
        Vector3 n = d / len; float dist = Mathf.Clamp(len, Math.Abs(l1 - l2) + 1e-4f, (l1 + l2) * .9995f);
        float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist), -1, 1), sinA = Mathf.Sqrt(Math.Max(0, 1 - cosA * cosA));
        Vector3 m = pole - n * pole.Dot(n); if (m.LengthSquared() < 1e-8f) m = n.Cross(Vector3.Right); m = m.Normalized();
        Aim(upper, lower, a + n * (l1 * cosA) + m * (l1 * sinA));
        SolveOne(upper); SolveOne(lower); SolveOne(end);
        Aim(lower, end, a + n * dist);
        SolveOne(lower); SolveOne(end);
    }
    private static readonly float BoneRotDot = OS.HasFeature("mobile") ? .99996f : .99999985f;
    private static readonly float BonePosDistSq = OS.HasFeature("mobile") ? 1e-8f : 1e-10f;
    private void Commit()
    {
        // Only push posed bones (~18 vs ~45+ including fingers) using world-calibrated thresholds:
        // desktop keeps 0.03° / 1 mm accuracy; mobile uses ~0.5° / 1 cm to slash C++ SetBonePose calls ~60%.
        foreach (int i in _posedOrder)
        {
            if (!_sent || Math.Abs(_sentRot[i].Dot(_rot[i])) < BoneRotDot) { _sk.SetBonePoseRotation(i, _rot[i]); _sentRot[i] = _rot[i]; }
            if (!_sent || _sentPos[i].DistanceSquaredTo(_pos[i]) > BonePosDistSq) { _sk.SetBonePosePosition(i, _pos[i]); _sentPos[i] = _pos[i]; }
        }
        _sent = true;
        // gloved fists: the open hands shrink inside the gloves (playerModel.ts)
        for (int s = 0; s < 2; s++)
        {
            float k = _official || (_offGear & (1 << s)) != 0 ? 1 : .6f;
            if (_sentHand[s] != k) { _sk.SetBonePoseScale(_hand[s], _restScale[_hand[s]] * k); _sentHand[s] = k; }
        }
    }

    /* ---------------- the motion ---------------- */

    private static float Smooth(float v) { float t = Mathf.Clamp(v, 0, 1); return t * t * (3 - 2 * t); }
    private static Basis Yaw(float a) => new(Vector3.Up, a);
    private static Basis Pitch(float a) => new(Vector3.Right, a); // + leans forward (+y toward +z)
    private static Basis Roll(float a) => new(Vector3.Back, a);

    /// <summary>A shot or a pass left his stick: the follow-through (hard = a shot).</summary>
    internal void Release(bool hard) => Release(hard ? 16f : 8f);
    /// <summary>
    /// The puck has left his blade at `puckSpeed` m/s: the follow-through it gets (playerModel.ts) — a slap shot's (high,
    /// the shaft rising to the blade) after a full windup or a very hard shot, a snap shot's, a wrist shot's, a pass's low and long.
    /// </summary>
    /// <param name="puckHeight">How high the puck is a moment after (m): a pass in the air is a saucer pass.</param>
    internal void Release(float puckSpeed, float puckHeight = 0)
    {
        _release = 1;
        _releaseKind = _windPeak > .75f || puckSpeed > 34 ? 3 : puckSpeed > 24 ? 2 : puckSpeed > 15 ? 1 : 0;
        // off the backhand: the puck was last on the far side of his blade (not after a slap shot's windup)
        if (_releaseKind != 3 && _carrySince < .5f && _lastCarry.X * _bladeSide < -.05f) _releaseKind = 4;
        else if (_releaseKind == 0 && puckHeight > .08f) _releaseKind = 5;
        _windPeak = 0;
    }
    /// <summary>A loose puck deflected off his blade: a short tip follow-through (playerModel.ts kind 'tip').</summary>
    internal void Tip() { _release = .7f; _releaseKind = 6; _windPeak = 0; }
    /// <summary>Where the puck last was on (or by) his blade, and how long ago (s).</summary>
    private Vector3 _lastCarry; private float _carrySince = 9;
    internal int ReleaseKind => _releaseKind;

    /// <param name="world">Where he is (world metres, on the ice).</param>
    /// <param name="heading">Facing, world yaw (rad) — the same as his node's.</param>
    /// <param name="puckChar">The puck in his character space when he carries it or it is near; null otherwise.</param>
    /// <param name="windup">0…1 a shot being charged (the manager's player).</param>
    /// <summary>
    /// What the match says a skater is doing besides skating (career-play.js liveFrame): a body check and a poke check
    /// (0…1 over the act), a deke (the puck sideways, + to his left), knocked off balance (Stagger 1 → 0, Jolt the way
    /// of the hit in his frame, JoltK how hard), a held stance (block, oneTimer, call, vision, hustle, protect, board,
    /// sweep; StanceT its blend), a named move (toe, between, spin, hip, pin, lift, push, reach, cel…; MoveT 0 → 1).
    /// </summary>
    internal struct Action
    {
        public float Check, Poke, Deke, Stagger, JoltK, StanceT, MoveT;
        public Vector3 Jolt;
        public string? Stance, Move;
        /// <summary>Knocked down 0…1 (the frame's fall), which way ("front", "back", "side") and to which side (+1 his left).</summary>
        public float Fall; public string? FallKind; public int FallSide;
        /// <summary>The manager's own stickhandling: where he has the puck across, −1…1 (+ his left).</summary>
        public float Handle;
        /// <summary>A goal of his team (Rink3DView): the celebration 0…1, the scorer's fist pump 0…1.</summary>
        public float Cheer, Pump;
        /// <summary>A fight's choreography (FightMotion, Rink3DView: the other man, who wins); how far ahead of him the other man stands (m).</summary>
        public FightMotion.Pose? Fight; public float FoeAhead;
        /// <summary>An official's signal (OfficialCrew): which, how long into it (s), where a pointing arm points (character
        /// space), the windup of the puck at the dot 0…1.</summary>
        public string? Gesture; public float GestureT, Windup; public Vector3? Aim;
        /// <summary>On the bench or in the penalty box (playerModel.ts sit): seated, the head and shoulders turned `Look`
        /// rad toward the play (+ to his left), standing up `Up` 0…1 (his team scored).</summary>
        public bool Sit; public float Look, Up;
        /// <summary>
        /// The entrance and the end of the match (matchIntro.ts IntroPose): the stick raised to the crowd `Wave` 0…1; the
        /// right hand out for a handshake `Shake` 0…1; walking on his skates off the ice `Walk` 0…1; standing about `Idle`
        /// 0…1 (the weight shifting, the blade worked on the ice; `Look` then turns the head, + to his left); the stick
        /// tapped on the ice `Tap` 0…1; upright and quiet for the anthem `Still` 0…1; pulling up hard `Stop` 0…1; climbing
        /// over the boards `Vault` 0…1 (null: not); `T` the scene's clock and `Seed` his own rhythm.
        /// </summary>
        public float Wave, Shake, Walk, Idle, Tap, Still, Stop, T, Seed;
        public float? Vault;
        /// <summary>
        /// After the final siren (matchOutro.ts OutroPose): on one knee `Kneel` 0…1; a loser's head down, shoulders sunk, the
        /// stick dragged `Slump` 0…1; the stick gone `NoStick` (thrown away: the gloves at his sides, both fists up with
        /// `Cheer`); a Cup in both hands `Trophy` (.5 at the chest, 1 high over his head; <see cref="CupPoint"/> is where it goes).
        /// </summary>
        public float Kneel, Slump, Trophy; public bool NoStick;
        /// <summary>A goalie in the scene after the siren poses as a skater (sticks up, on a knee, the Cup).</summary>
        internal readonly bool Celebrates => Trophy > 0 || NoStick || Cheer > .02f || Kneel > .02f || Slump > .02f || Pump > .02f;
    }
    private Action _act;
    private static float C01(float v) => Math.Clamp(v, 0, 1);

    internal void Update(double delta, Vector3 world, float heading, Vector3? puckChar, float windup, bool faceoff, in Action act)
    {
        using var _prof = PerfMeter.Scope("скелеты"); 
        // (a goalie keeps only his own moves: the puck held in the glove, covered, pressed to his chest, lain on)
        _act = _official ? new Action { Gesture = act.Gesture, GestureT = act.GestureT, Aim = act.Aim, Windup = act.Windup, Walk = act.Walk, T = act.T }
            : _goalie ? new Action { Move = act.Move, MoveT = act.MoveT, Sit = act.Sit, Look = act.Look, Up = act.Up, Walk = act.Walk, Wave = act.Wave, Shake = act.Shake, Vault = act.Vault, T = act.T,
                Cheer = act.Cheer, Pump = act.Pump, Kneel = act.Kneel, Slump = act.Slump, Trophy = act.Trophy, NoStick = act.NoStick, Seed = act.Seed } : act;
        Update(delta, world, heading, puckChar, windup, faceoff);
    }
    internal void Update(double delta, Vector3 world, float heading, Vector3? puckChar, float windup, bool faceoff)
    {
        bool poseOnly = delta <= 0;
        float dt = poseOnly ? 0 : (float)Math.Clamp(delta, 1e-4, .1);
        float safeDt = Math.Max(dt, 1e-4f);
        // velocity from the moves between frames (paused → it settles to standing)
        // (the match's frames come at their own rate, not every drawn frame: a move is measured over the time since the
        // last one, and a figure that has not moved for a while is standing)
        bool moved = false; _sinceMove += dt;
        bool firstSample = !_hasLast;
        if (firstSample) { _lastWorld = world; _heading = heading; }
        else if (!poseOnly && new Vector2(world.X - _lastWorld.X, world.Z - _lastWorld.Z).LengthSquared() > 1e-10f)
        {
            var v = new Vector2(world.X - _lastWorld.X, world.Z - _lastWorld.Z) / Math.Max(_sinceMove, safeDt);
            _velSample = v.Length() > 25 ? Vector2.Zero : v; _lastWorld = world; _sinceMove = 0; moved = true;
        }
        else if (!poseOnly && _sinceMove > .15f) { _velSample = Vector2.Zero; _lastWorld = world; }
        _vel += (_velSample - _vel) * Math.Min(1, dt * 8);
        // A replay seek resets the motion springs but not the old heading. Do not turn
        // through that stale angle on the first sample of the new frame.
        float dHead = firstSample ? 0 : Mathf.Wrap(heading - _heading, -Mathf.Pi, Mathf.Pi);
        _turn += (dHead / safeDt - _turn) * Math.Min(1, dt * 5);
        _heading = heading; _hasLast = true;
        var fwd = new Vector2(Mathf.Cos(heading), -Mathf.Sin(heading)); // world (x, z) of his facing
        float vf = _vel.Dot(fwd), speed = _vel.Length();
        bool backward = vf < -.6f;
        float amp = Smooth(speed / (ReplayBoost ? 2.4f : 6.5f));
        // the hard stop: not while shooting, at a faceoff, nor for goalies and officials
        bool busy = _goalie || _official || windup > 0 || _release > 0 || faceoff;
        if (!poseOnly)
        {
            _acc += (Mathf.Clamp((speed - _lastSpeed) / safeDt, -20, 20) - _acc) * (1 - Mathf.Exp(-7 * dt));
            _lastSpeed = speed;
        }
        if (!busy && moved && _acc < -7 && speed > 3 && vf > .5f) _stopHold = .3f; else _stopHold = Math.Max(0, _stopHold - dt);
        if (speed < .5f || busy) _stopHold = 0;
        float stopT = _stopHold > 0 ? 1 : 0;
        _stop += (stopT - _stop) * (1 - Mathf.Exp(-(stopT > _stop ? 16 : 5) * dt));
        if (_act.Stop > 0 && !_official) _stop = Math.Max(_stop, Smooth(C01(_act.Stop))); // (the entrance's pull-up on the spot)
        // the rest of the gait (skateGait.ts): an explosive start, crossovers through a turn, a lateral shuffle — not while
        // the match has him doing something else
        var a = _act;
        bool acting = busy || a.Move != null || a.Check > 0 || a.Poke > 0 || a.Fall > 0 || a.Stagger > 0 || (a.Stance != null && a.Stance != "hustle") || a.Walk > .3f || a.Vault != null;
        float vl = _vel.Dot(new Vector2(-Mathf.Sin(heading), -Mathf.Cos(heading))); // to his left
        float burstT = acting || stopT > 0 ? 0 : _acc > 3.4f && vf > .5f ? Smooth((_acc - 3.4f) / 2.5f) * (1 - Smooth((speed - 4.5f) / 1.5f)) : 0;
        float crossT = acting || stopT > 0 || vf <= 0 || _acc < -2.5f ? 0 : Math.Sign(_turn) * Smooth((Math.Abs(_turn) - .45f) / .8f) * Smooth((speed - 3.2f) / 1.5f);
        float shufT = acting || speed > 4.5f ? 0 : Math.Abs(vl) > .7f && Math.Abs(vl) > Math.Abs(vf) * 1.3f ? Math.Sign(vl) * Smooth((Math.Abs(vl) - .7f) / 1f) : 0;
        _burst += (burstT - _burst) * (1 - Mathf.Exp(-(burstT > _burst ? 9 : 4) * dt));
        _cross += (crossT - _cross) * (1 - Mathf.Exp(-6 * dt)); _shuffle += (shufT - _shuffle) * (1 - Mathf.Exp(-6 * dt));
        // one hand off the stick: flying along at top speed without the puck the bottom hand lets go and swings with the
        // strides (not in a turn nor speeding up; from a little faster than the original's 6 m/s, as the estimate here jitters); skating backwards it is held out to the side
        float oneT = acting || stopT > 0 || puckChar != null ? 0
            : vf > 0 ? Smooth((speed - 6.6f) / .8f) * (1 - Smooth((Math.Abs(_turn) - .25f) / .3f)) * (1 - Smooth((_acc - 1) / 1.5f))
            : .6f * Smooth((-vf - .9f) / 1.2f);
        _oneHand += (oneT - _oneHand) * (1 - Mathf.Exp(-3 * dt));
        // strides per metre: short quick ones in a start, steps in a shuffle, none in a stop (a shuffle steps even slowly)
        float rate = (1 + 1.5f * _burst + .6f * Math.Abs(_shuffle) + .25f * Math.Abs(_cross)) * (1 - .9f * _stop);
        // (walking off the ice: matchIntro's WALK_CYCLE, 1.3 m per two steps; the long glides of the entrance a little longer)
        float walkW = Smooth(C01(_act.Walk)), cycle = Mathf.Lerp(3.6f, 1.3f, walkW);
        _phase += dt * Math.Max(.6, speed) / cycle * Math.PI * 2 * (amp > .03f || Math.Abs(_shuffle) > .1f || (walkW > 0 && speed > .2f) ? 1 : 0) * (walkW > 0 ? 1 : rate);
        _release = Math.Max(0, _release - dt / .45f);
        if (puckChar is Vector3 pc && pc.Y < .2f && pc.Z > .1f && pc.Z < 1.6f && Math.Abs(pc.X) < 1.1f) { _lastCarry = pc; _carrySince = 0; } else _carrySince += dt;
        _bank += (Mathf.Clamp(-_turn * speed * .045f, -.4f, .4f) - _bank) * Math.Min(1, dt * 4);
        // (knocked sideways: the body goes with the hit)
        float jw = _act.JoltK > 0 ? C01(_act.JoltK) * Smooth(C01(_act.Stagger * 1.8f)) : 0;
        Model.Transform = new Transform3D(Yaw(Mathf.Pi / 2) * Roll(_bank + _act.Jolt.X * jw * .34f), Vector3.Zero);
        ResetPose(); Array.Copy(_restG, _g, _g.Length); _offGear = 0; // (the rest pose solved once, when he was made)
        if (_act.Sit && !_official) { _sitUp += (Smooth(C01(_act.Up)) - _sitUp) * (1 - Mathf.Exp(-6 * dt)); PoseSit(_sitUp); }
        else if (_act.Vault is float vault && !_official) PoseVault(C01(vault));
        else if (_goalie && !_act.Celebrates) PoseGoalie(dt, puckChar); else PoseSkater(amp, backward, puckChar, windup, faceoff, dt);
        Commit(); PlaceGear();
    }

    /// <summary>The seat of a bench or penalty box above the floor the figure stands on (arenaBenches.ts: .48 over a .05 floor).</summary>
    internal const float SeatHeight = .43f;
    private float _sitUp;
    /// <summary>
    /// On the bench or in the penalty box (playerModel.ts sit): the hips on the seat behind him, the thighs level, the
    /// skates on the floor under the knees, leaning on the stick held upright between the knees (blade on the floor out in
    /// front, the knob up by his chin, both gloves on the shaft), head and shoulders turned toward the play; standing up
    /// (a goal of his team) he rises to his skates with the stick before him.
    /// </summary>
    private void PoseSit(float up)
    {
        float look = Math.Clamp(_act.Look, -1.1f, 1.1f);
        float hipY = ToChar(_restG[_upperLeg[0]].Origin).Y, crouch = Mathf.Lerp(hipY - (SeatHeight + .1f), 0, up);
        Body(crouch, Mathf.Lerp(.32f, .12f, up), look * .45f, 0, 0, Mathf.Lerp(.1f, 0, up));
        SetCharRot(_neck, Pitch(-Mathf.Lerp(.32f, .12f, up) * .8f + Mathf.Lerp(.32f, .12f, up) * .45f) * Yaw(look * .45f));
        float fz = Mathf.Lerp(.36f, .04f, up);
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? 1 : -1;
            Limb(_upperLeg[s], _lowerLeg[s], _foot[s], new Vector3(side * .16f, Lift + .023f, fz), new Vector3(side * .2f, Mathf.Lerp(.6f, 0, up), 1).Normalized());
            SetCharRot(_foot[s], Yaw(side * .12f));
        }
        _legW[0] = _legW[1] = 0;
        // the stick: its blade on the floor out in front, the knob up by the chin, both gloves on the shaft
        float L = _goalie ? GoalieStick : SkaterStick;
        var heel = new Vector3(_bladeSide * .04f, .018f, Mathf.Lerp(1.05f, .62f, up));
        var top = new Vector3(_bladeSide * .02f, Mathf.Lerp(.74f, 1.2f, up), Mathf.Lerp(.5f, .3f, up));
        var dir = (top - heel).Normalized();
        _stickDir = dir; _stick.Visible = true; SetStick(heel, dir, L, _goalie);
        int topS = _bladeSide > 0 ? 1 : 0, lowS = 1 - topS;
        float sideT = topS == 0 ? 1 : -1;
        HoldOn(topS, heel + dir * (L - .06f), new Vector3(sideT * .9f, -.5f, -.1f));
        HoldOn(lowS, heel + dir * (L - .36f), new Vector3(-sideT * .9f, -.6f, -.1f));
        LastGrip[0] = ToChar(_g[_hand[0]].Origin); LastGrip[1] = ToChar(_g[_hand[1]].Origin);
    }

    private void Stride(float amp, bool backward, float crouch, float width)
    {
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? 1 : -1;
            double psi = _phase + (s == 0 ? 0 : Math.PI);
            float u = (float)(psi / (Math.PI * 2) - Math.Floor(psi / (Math.PI * 2)));
            float x, z, y = 0, yaw;
            // forward: non-linear athletic power push out & back with crisp toe-flick, tight recovery tuck under hip
            float outX = (.43f + _styleWide * .5f) * amp, startZ = (backward ? -.05f : .13f) * amp, endZ = (backward ? .19f : -.34f) * amp;
            float toePitch = 0;
            if (u < .62f)
            {
                float k = u / .62f, pk = MathF.Pow(k, .78f);
                x = side * (width + outX * pk);
                z = Mathf.Lerp(startZ, endZ, pk);
                // ball-of-foot push-off pitch ramps up sharply near end of stride (0.35 -> 0.62)
                toePitch = backward ? -.06f * amp * k : (.22f * amp * Smooth((k - .45f) / .55f) - .06f * amp * (1 - k));
            }
            else
            {
                float k = Smooth((u - .62f) / .38f);
                x = side * (width + outX * (1 - k) * (1 - .18f * MathF.Sin(Mathf.Pi * k)));
                z = Mathf.Lerp(endZ, startZ, k);
                y = .098f * amp * Mathf.Sin(Mathf.Pi * k);
                toePitch = backward ? 0 : .12f * amp * (1 - k) - .05f * amp * k;
            }
            yaw = side * (backward ? -.2f : .18f + .32f * amp) * (u < .62f ? 1 : .42f);
            float push = (float)Math.Max(0, Math.Sin(psi)), backS = (float)Math.Sin(psi);
            if (_burst > .01f)
            {
                // the start: short, quick, V-shaped pushes on the toes, the skates turned well out, high off the ice coming back
                float b = Smooth(_burst), up = Smooth((float)Math.Max(0, -Math.Sin(psi + .5)));
                x = Mathf.Lerp(x, side * (.21f + .12f * push), b); y = Mathf.Lerp(y, .1f * up, b); z = Mathf.Lerp(z, .02f - .2f * backS, b); yaw = Mathf.Lerp(yaw, side * (.6f + .2f * push), b);
                toePitch = Mathf.Lerp(toePitch, .2f * push, b);
            }
            if (Math.Abs(_cross) > .01f)
            {
                // crossovers: the outside skate lifted over in front of the inside one, the inside one pushing out under him
                float c = Math.Sign(_cross), cw = Math.Abs(_cross), rec = Smooth((float)Math.Max(0, -Math.Sin(psi + .3)));
                var to = side == -c ? new Vector3(side * .17f + c * .32f * rec, .1f * rec, .1f + .12f * rec - .2f * push) : new Vector3(side * .16f - c * .3f * push, .03f * rec, .1f - .1f * backS);
                x = Mathf.Lerp(x, to.X, cw) - c * .08f * cw; y = Mathf.Lerp(y, to.Y, cw); z = Mathf.Lerp(z, to.Z, cw); yaw = Mathf.Lerp(yaw, c * .35f, cw);
            }
            if (Math.Abs(_shuffle) > .01f)
            {
                // a shuffle: wide, low side steps, the skates never crossing
                float sw = Math.Abs(_shuffle);
                x = Mathf.Lerp(x, side * (.25f + .07f * backS), sw); y = Mathf.Lerp(y, .06f * push, sw); z = Mathf.Lerp(z, .06f, sw); yaw = Mathf.Lerp(yaw, side * .2f, sw);
                toePitch *= 1 - sw;
            }
            var ankle = new Vector3(x, Lift + .023f + y, z + .03f);
            // NHL edge carving: roll blades into the turn proportional to body bank (flat in hard stop)
            float edgeRoll = Mathf.Clamp(_bank * .72f * (1 - _stop), -.24f, .24f);
            if (_stop > 0)
            {
                // the stop: both skates turned across, one out ahead of the other, the blades scraping the ice (playerModel.ts)
                bool front = side == -_stopSide;
                ankle = ankle.Lerp(new Vector3((front ? -.02f : .06f) * _stopSide, Lift + .023f, front ? .46f : 0), _stop);
                yaw = Mathf.Lerp(yaw, _stopSide * 1.45f, _stop);
                toePitch *= 1 - _stop;
                edgeRoll = Mathf.Lerp(edgeRoll, -_stopSide * .18f, _stop);
            }
            var pole = new Vector3(side * .25f, 0, 1);
            if (_legW[s] > 0)
            {
                // an act's leg (a kick of the puck, a knee, laid out in a dive, thrown about in a fall)
                ankle = ankle.Lerp(_legAt[s], _legW[s]); yaw = Mathf.Lerp(yaw, _legYaw[s], _legW[s]); pole = pole.Lerp(_legPole[s], _legW[s]).Normalized();
                toePitch *= 1 - _legW[s]; edgeRoll *= 1 - _legW[s];
            }
            Limb(_upperLeg[s], _lowerLeg[s], _foot[s], ankle, pole);
            SetCharRotNoSolve(_foot[s], Yaw(yaw) * Pitch(toePitch) * Roll(edgeRoll));
        }
        _legW[0] = _legW[1] = 0;
    }
    private readonly Vector3[] _legAt = new Vector3[2], _legPole = new Vector3[2];
    private readonly float[] _legW = new float[2], _legYaw = new float[2];
    private void Leg(int s, Vector3 at, float yaw, float w, Vector3? pole = null)
    {
        if (w <= 0) return;
        float k = _legW[s] <= 0 ? 1 : w / (_legW[s] + w); // two at once: weighted together
        _legAt[s] = _legW[s] <= 0 ? at : _legAt[s].Lerp(at, k); _legYaw[s] = _legW[s] <= 0 ? yaw : Mathf.Lerp(_legYaw[s], yaw, k);
        _legPole[s] = pole ?? new Vector3(s == 0 ? .25f : -.25f, 0, 1); _legW[s] = Math.Min(1, Math.Max(_legW[s], w));
    }

    /// <param name="hipYaw">The hips (and the legs with them) turned across, the shoulders kept square: a stop.</param>
    /// <param name="back">The hips this far back (m): sitting back against a stop.</param>
    private void Body(float crouch, float lean, float twist, float sway, float hipYaw = 0, float back = 0)
    {
        // Single-pass spine solve (1 subtree update instead of 7 nested full-body solves)
        var hips = ToChar(_restG[_hips].Origin);
        SetCharPosNoSolve(_hips, new Vector3(hips.X + sway, hips.Y - crouch, hips.Z - lean * .12f - back));
        SetCharRotNoSolve(_hips, Pitch(lean * .55f) * Yaw(twist * .3f + hipYaw));
        SetCharRotNoSolve(_abdomen, Pitch(lean * .85f) * Yaw(twist * .55f + hipYaw * .12f));
        SetCharRotNoSolve(_torso, Pitch(lean) * Yaw(twist * .8f));
        SetCharRotNoSolve(_chest, Pitch(lean * 1.05f) * Yaw(twist));
        SetCharRotNoSolve(_neck, Pitch(lean * .45f) * Yaw(twist * .6f));
        SetCharRotNoSolve(_head, Pitch(lean * .15f) * Yaw(twist * .3f));
        SolveFrom(_hips);
    }

    /* ---------------- the stick in both hands (a smaller port of the original's grip / fitStick / holdOn) ---------------- */

    /// <summary>From the wrist to the middle of the fist round the shaft (playerModel.ts FIST).</summary>
    private const float Fist = .07f;
    private const float SkaterStick = 1.48f, GoalieStick = 1.32f, GripNear = .16f, GripFar = .5f, StickRise = .78f;
    private static readonly float[] Pulls = { .9f, .84f, .78f };
    /// <summary>Shoulder-to-wrist over the arm's length with the elbow at ~130° (sin 65°): where the bottom hand would rather hold.</summary>
    private const float BentReach = .9f;
    private readonly (Vector3 A, Vector3 B, float R)[] _caps = new (Vector3, Vector3, float)[6];
    /// <summary>This frame's shaft: from the blade's heel up to the knob (character space).</summary>
    private Vector3 _stickDir = Vector3.Up;
    internal Vector3 StickDir => _stickDir;
    internal float StickRiseNow => _stickDir.Y;
    private struct StickFit { public Vector3 Heel, Dir; public float Top, Low, LowFree, TopMiss; }

    /// <summary>One hand onto the stick at `at`: the arm solved, then once refined with the fist's middle on the shaft.</summary>
    private void HoldOn(int s, Vector3 at, Vector3 pole)
    {
        Limb(_upperArm[s], _lowerArm[s], _hand[s], at, pole);
        var f = (ToChar(_g[_hand[s]].Origin) - ToChar(_g[_lowerArm[s]].Origin)).Normalized();
        Limb(_upperArm[s], _lowerArm[s], _hand[s], at - f * Fist, pole);
    }

    /// <summary>The closest points of two segments.</summary>
    private static (Vector3 P, Vector3 Q, float D) SegSeg(Vector3 p1, Vector3 p2, Vector3 q1, Vector3 q2)
    {
        Vector3 d1 = p2 - p1, d2 = q2 - q1, r = p1 - q1; float a = d1.Dot(d1), e = d2.Dot(d2), f = d2.Dot(r), s, t;
        if (a <= 1e-9f && e <= 1e-9f) { s = t = 0; }
        else if (a <= 1e-9f) { s = 0; t = Mathf.Clamp(f / e, 0, 1); }
        else
        {
            float c = d1.Dot(r);
            if (e <= 1e-9f) { t = 0; s = Mathf.Clamp(-c / a, 0, 1); }
            else
            {
                float b = d1.Dot(d2), den = a * e - b * b; s = den != 0 ? Mathf.Clamp((b * f - c * e) / den, 0, 1) : 0; t = (b * s + f) / e;
                if (t < 0) { t = 0; s = Mathf.Clamp(-c / a, 0, 1); } else if (t > 1) { t = 1; s = Mathf.Clamp((b - c) / a, 0, 1); }
            }
        }
        Vector3 p = p1 + d1 * s, q = q1 + d2 * t; return (p, q, p.DistanceTo(q));
    }

    /// <summary>
    /// The stick from the blade's heel toward the authored top-hand target: never steeper than ~51° with the blade on the
    /// ice, swung out of the torso and the legs, then where each hand gets on it — the top hand as high up the shaft as
    /// its arm reaches (on the knob, or choked down it), the bottom one 16–50 cm lower (the profile gap if it can), off
    /// the stick (LowFree) when it is out of that arm's reach; the shaft swung in toward the bottom shoulder first.
    /// </summary>
    private StickFit FitStick(Vector3 heel, Vector3 top, float gap)
    {
        const float L = SkaterStick; int m = -_bladeSide;
        heel.Y = Math.Max(heel.Y, .018f);
        Vector3 Flatten(Vector3 d)
        {
            if (heel.Y >= .7f || d.Y <= StickRise) return d;
            float hx = d.X, hz = d.Z, hl = Mathf.Sqrt(hx * hx + hz * hz);
            if (hl < .12f) { float k = hl / .12f; hx = hx * k - m * .8f * (1 - k); hz = hz * k - .3f * (1 - k); }
            float n = Mathf.Sqrt(hx * hx + hz * hz); if (n < 1e-6f) n = 1; float fl = Mathf.Sqrt(1 - StickRise * StickRise);
            return new Vector3(hx / n * fl, StickRise, hz / n * fl);
        }
        var chest = ToChar(_g[_chest].Origin);
        _caps[0] = (ToChar(_g[_hips].Origin), chest, .17f); _caps[1] = (chest, ToChar(_g[_neck].Origin), .15f);
        for (int s = 0; s < 2; s++) { var knee = ToChar(_g[_lowerLeg[s]].Origin); _caps[2 + 2 * s] = (ToChar(_g[_upperLeg[s]].Origin), knee, .095f); _caps[3 + 2 * s] = (knee, ToChar(_g[_foot[s]].Origin), .07f); }
        Vector3 Clear(Vector3 d)
        {
            for (int it = 0; it < 4; it++)
            {
                bool hit = false;
                for (int ci = _caps.Length - 1; ci >= 0; ci--)
                {
                    var (a, b, r) = _caps[ci];
                    var (p, q, dd) = SegSeg(heel + d * (ci < 2 ? 0 : .12f), heel + d * L, a, b);
                    float need = r + .03f - dd; if (need <= 0) continue;
                    hit = true;
                    var push = p - q; if (push.LengthSquared() < 1e-10f) push = new Vector3(0, 0, 1);
                    push -= d * push.Dot(d); if (push.LengthSquared() < 1e-10f) push = new Vector3(0, 0, 1);
                    d = (p + push.Normalized() * (need + .002f) - heel).Normalized();
                }
                if (!hit) break;
            }
            return Flatten(d);
        }
        float R = _armReach * .99f + Fist, RBent = _armReach * BentReach + Fist; int topS = _bladeSide > 0 ? 1 : 0, lowS = 1 - topS;
        Vector3 sT = ToChar(_g[_upperArm[topS]].Origin), sL = ToChar(_g[_upperArm[lowS]].Origin);
        (float pr, float perp) Reach(Vector3 sh, Vector3 d) { var q = sh - heel; float pr = q.Dot(d); return (pr, (q - d * pr).Length()); }
        StickFit Place(Vector3 d)
        {
            var (tpr, tperp) = Reach(sT, d); float ht = Mathf.Sqrt(Math.Max(0, R * R - tperp * tperp));
            var (lpr, lperp) = Reach(sL, d); float hl = lperp < R ? Mathf.Sqrt(R * R - lperp * lperp) : -1;
            float topT = Math.Min(L * .97f, tperp < R ? tpr + ht : tpr), floor = tperp < R ? tpr - ht : -1e9f;
            if (hl >= 0) { topT = Math.Min(topT, lpr + hl + GripFar); floor = Math.Max(floor, lpr - hl + GripNear); }
            // not tucked in at the shoulder, the elbow folded flat: down the shaft a little way
            float h6 = tperp < R * .6f ? Mathf.Sqrt(R * R * .36f - tperp * tperp) : -1;
            if (h6 >= 0 && topT > tpr - h6 && topT < tpr + h6) topT = Math.Min(topT, Math.Max(tpr - h6, floor));
            topT = Math.Max(L * .5f, topT);
            float lo = topT - GripFar, hi = topT - GripNear, miss = Math.Max(0, tperp - R);
            if (hl >= 0)
            {
                float a = Math.Max(lo, lpr - hl), b = Math.Min(hi, lpr + hl);
                if (a <= b)
                {
                    // the bottom elbow bent (a hockey player's never locks it): first where that arm reaches with ~130° at the
                    // elbow, else the reachable grip nearest that shoulder
                    float hb = lperp < RBent ? Mathf.Sqrt(RBent * RBent - lperp * lperp) : -1, ab = Math.Max(a, lpr - hb), bb = Math.Min(b, lpr + hb);
                    float grip = hb >= 0 && ab <= bb ? Mathf.Clamp(topT - gap, ab, bb) : Mathf.Clamp(lpr, a, b);
                    return new StickFit { Heel = heel, Dir = d, Top = topT, Low = grip, LowFree = 0, TopMiss = miss };
                }
            }
            float low = Mathf.Clamp(lpr, lo, hi), shortBy = (heel + d * low).DistanceTo(sL) - R;
            return new StickFit { Heel = heel, Dir = d, Top = topT, Low = low, LowFree = Smooth(shortBy / .12f), TopMiss = miss };
        }
        var best = Place(Clear(Flatten((top - heel).Normalized())));
        bool GapMiss(StickFit f) => f.LowFree <= 0 && f.Top - f.Low < gap * .85f;
        if (best.LowFree > 0 || GapMiss(best)) foreach (float k in Pulls)
        {
            var p = heel + best.Dir * (best.Top - .3f);
            if (p.DistanceTo(sL) <= k * R) continue;
            var q = sL + (p - sL).Normalized() * (k * R);
            var again = Place(Clear((q - heel).Normalized()));
            bool better = again.LowFree < best.LowFree || (best.LowFree <= 0 && again.LowFree <= 0 && again.Top - again.Low > best.Top - best.Low + .01f);
            if (better && again.TopMiss <= 0) { best = again; if (best.LowFree <= 0 && !GapMiss(best)) break; }
        }
        return best;
    }

    private void PoseSkater(float amp, bool backward, Vector3? puckChar, float windup, bool faceoff, float dt)
    {
        int bs = _bladeSide, m = -bs; // m: the original's right-shot frame → his
        float idle = 1 - amp, w = Smooth(windup);
        _windPeak = windup > 0 ? Math.Max(_windPeak, windup) : Math.Max(0, _windPeak - dt * 1.5f);
        float done = 1 - _release, through = _release > 0 ? Smooth(done / .3f) * (1 - Smooth((done - .5f) / .5f)) : 0;
        // a hockey stance: knees well bent, the chest leant out over them, the head up (Body keeps the face forward)
        // (an official at the dot: bent over the puck held out, upright again after the drop)
        float offReady = !_official ? 0 : _act.Gesture == "ready" ? Smooth(Math.Min(1, _act.GestureT / .4f)) : _act.Gesture == "drop" ? 1 - Smooth((_act.GestureT - .25f) / .3f) : 0;
        float crouch = _official ? .03f + .04f * amp + offReady * .14f : .15f + _styleLow + .06f * amp + (faceoff ? .1f : 0) + .03f * w;
        float lean = _official ? .08f + .18f * amp + offReady * .45f + (_act.Gesture == "goal" ? .08f : 0) : (backward ? .36f : .6f + _styleLean + .16f * amp) + (faceoff ? .18f : 0) + .06f * w;
        float bob = .022f * amp * Mathf.Cos((float)_phase * 2), sway = .048f * amp * Mathf.Cos((float)_phase);
        _dribbleT += dt;
        // subtle pelvic/shoulder counter-rotation synced with each push stride (NHL athletic torso feel)
        float strideTwist = _official ? 0 : .08f * amp * Mathf.Sin((float)_phase);
        // subtle alive breathing on idle skaters standing on the ice
        float idleBreath = !_official && amp < .08f && !faceoff ? Mathf.Sin(_dribbleT * 1.9f + _styleSeed * 6.28f) * (1 - amp / .08f) : 0;
        crouch += idleBreath * .009f;
        // the shoulders: the bottom hand's one a little forward carrying it, turned back in the windup, round through the release
        float twist = _official ? 0 : m * (.22f * (1 - w) - .35f * w + (_releaseKind == 4 ? -.4f : .45f) * through) + strideTwist;
        float st = _official ? 0 : _stop;
        // what the match has him doing (playerModel.ts pose: the same weights and targets, simplified)
        var a = _act;
        float chk = Smooth(C01(a.Check)), poke = Smooth(C01(a.Poke)), deke = a.Deke * m; // deke in the right-shot frame
        float mu = C01(a.MoveT), bell = a.Move != null ? Mathf.Sin(Mathf.Pi * mu) : 0;
        float Mv(string k) => a.Move == k ? bell : 0;
        float toe = Mv("toe"), btw = Mv("between"), spin = Mv("spin"), hip = Mv("hip"), pin = Mv("pin"), lift = Mv("lift"), shove = Mv("push"), rch = Math.Max(Mv("reach"), Math.Clamp(ReachPull, 0, 1));
        // a goal celebration (moveT over the whole of it): in quickly, held, out at the end — the stick raised
        float cheer = a.Move != null && a.Move.StartsWith("cel") ? Smooth(mu / .25f) * (1 - Smooth((mu - .7f) / .3f)) : 0;
        cheer = Math.Max(cheer, Smooth(C01(a.Cheer))); // (a goal of his team)
        cheer = Math.Max(cheer, Smooth(C01(a.Wave)) * .8f); // (the entrance: the stick raised to the crowd)
        float stw = Smooth(C01(a.StanceT));
        float Sk(string k) => a.Stance == k ? stw : 0;
        float blk = Sk("block"), ot = Sk("oneTimer"), call = Sk("call"), vis = Sk("vision"), hus = Sk("hustle"), prot = Sk("protect"), brd = Sk("board"), swp = Sk("sweep");
        float stag = C01(a.Stagger), jw = a.JoltK > 0 ? C01(a.JoltK) * Smooth(C01(stag * 1.8f)) : 0, wob = stag * Mathf.Sin(stag * 18) * (1 - .7f * C01(a.JoltK));
        // infractions (rinkPlayback.ts FoulMove), acted by the man who commits it: a quick rise into the act, held, out
        float Fw(string f) => a.Move == f ? Smooth(mu / .22f) * (1 - Smooth((mu - .72f) / .28f)) : 0;
        float fHead = Fw("fHead"), fElbow = Fw("fElbow"), fKnee = Fw("fKnee"), fSlash = Fw("fSlash"), fTrip = Fw("fTrip"), fHook = Fw("fHook");
        float fHold = Fw("fHold"), fCross = Fw("fCross"), fBoard = Fw("fBoard"), fRough = Fw("fRough");
        // a fight: the gloves and the stick dropped, the fists up and punches (the original's loop, without its choreography)
        float fgt = a.Move == "fight" ? Smooth(mu / .08f) : 0;
        // (with the choreography, FightMotion: the shoulders into the punch, knocked round and the head snapped away by one
        // that lands, over him holding on, upright over the loser at the end; without it the old loop of punches)
        FightMotion.Pose? fp = a.Move == "fight" ? a.Fight : null;
        float fpX = fp is { Righty: false } ? -1 : 1, pExt = 0, pCock = 0, fgTwist = 0, fgLean = 0, hitUp = 0, hitTurn = 0;
        if (fp is FightMotion.Pose fq)
        {
            pExt = fq.Punching ? fq.Ext * (fq.Kind == FightMotion.PunchKind.Jab ? .5f : 1) : 0; pCock = fq.Punching ? fq.Cock : 0;
            float upper = fq.HitKind == FightMotion.PunchKind.Upper ? 1 : 0;
            fgTwist = fpX * (.55f * pExt - .3f * pCock) - fq.HitSide * .3f * fq.Hit * (upper > 0 ? .3f : 1);
            fgLean = .13f * fq.Grab + .12f * pExt - .22f * fq.Hit * (upper > 0 ? 1.3f : .7f) - .1f * fq.Over + .06f * fq.Drop;
            hitUp = fq.Hit * upper; hitTurn = fq.Hit * (1 - upper) * fq.HitSide;
        }
        else fRough = Math.Max(fRough, fgt);
        float fArm = Math.Max(Math.Max(fHead, fElbow), Math.Max(fHold, fRough)), now = _dribbleT;
        // a kick of the puck off the skate; a dive to block (laid out once he is down); knocked down, which way
        float kick = Mv("kick"), dive = a.Move == "dive" ? Smooth(mu / .2f) : 0, down = Smooth(C01(a.Fall)), lay = dive * down;
        string? fkd = down > 0 && lay < .01f ? a.FallKind : null;
        float fF = fkd == "front" ? down : 0, fB = fkd == "back" ? down : 0, fS = fkd == "side" ? down : 0;
        blk = Math.Max(blk, dive * (1 - down));
        crouch += Math.Abs(deke) * .06f + chk * .1f + poke * .07f + ot * .06f + vis * .08f + hus * .04f + shove * .05f + prot * .1f + brd * .2f + swp * .12f
            + blk * .3f - cheer * .1f
            - fHead * .05f + fTrip * .14f + fKnee * .05f + fHook * .05f + fCross * .04f + fBoard * .06f - fRough * .03f + fgt * .06f - kick * .04f + down * .22f * (1 - lay);
        lean += chk * .22f + poke * .28f + btw * .25f + spin * .2f + toe * .1f - pin * .05f + lift * .18f - stag * .35f + rch * .42f - blk * .2f
            + vis * .06f + hus * .16f + shove * .22f + prot * .12f + brd * .3f + swp * .2f - cheer * .35f
            + fHead * .12f + fElbow * .06f + fTrip * .3f + fHook * .14f + fCross * .24f + fBoard * .3f - fHold * .04f + fRough * .04f + fSlash * .1f
            - (fkd != null ? fF * .2f + fS * .3f - fB * .3f : down * .45f) * (1 - lay) + fgLean * fgt;
        // after the siren: down on one knee, a loser's shoulders sunk (playerModel.ts kneel, slump)
        float kneel = Smooth(C01(a.Kneel)), slump = Smooth(C01(a.Slump)); bool noStick = a.NoStick || a.Trophy > 0;
        crouch += kneel * .42f; lean += slump * .26f;
        // laid out flat (the whole figure is pitched forward by Rink3DView): the body and legs straight
        crouch = Mathf.Lerp(crouch, .04f, lay); lean = Mathf.Lerp(lean, 0, lay);
        // the free arm's shoulder driven into the man (head, elbow, punches), the stick swung across (slash, trip)
        // the manager's stickhandling turns the shoulders with the puck (handle is his left +; the twist here the other way)
        float hdl = Math.Clamp(a.Handle, -1, 1) * (1 - blk) * (1 - ot);
        crouch += Math.Abs(hdl) * .05f; lean += Math.Abs(hdl) * .08f; twist -= hdl * .22f;
        twist -= m * (-(fHead * .55f + fElbow * .5f + fRough * (.3f + .25f * Mathf.Sin(now * 9))) + fSlash * .3f + fTrip * .35f - fHook * .2f);
        // the legs: the right skate swung forward and across under him (kick), out knee first (a knee), straight out behind
        // (laid out); in a fall face first the skates fly up behind, on his back up in front, over the hip scissored
        Leg(1, new Vector3(-.02f, Lift + .07f, .48f), .7f, kick);
        Leg(1, new Vector3(-.46f, Lift + .3f, .22f), -.6f, fKnee, new Vector3(-1, .1f, .7f));
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? 1 : -1, hi = (side > 0) == (bs > 0) ? 1 : .55f;
            Leg(s, new Vector3(side * .2f, Lift * .3f + .03f, -.12f), side * .15f, lay);
            float yawF = side * (.25f + .2f * hi);
            Leg(s, new Vector3(side * (.19f + .06f * hi), Lift + .34f + .16f * hi, -.4f - .14f * hi), yawF, fF);
            Leg(s, new Vector3(side * (.22f + .06f * hi), Lift + .3f, .66f), yawF, fB);
            bool upper = side == a.FallSide;
            Leg(s, new Vector3(side * .14f, Lift + .22f + (upper ? .1f : 0), upper ? .38f : -.18f), yawF, fS);
        }
        // the lead shoulder into a check, the top hand reaching in a poke, the shoulders selling a deke; turned back
        // with a one-timer loaded, the shoulder into the man protecting the puck (this frame's twist has the opposite sign)
        twist -= m * (deke * .5f + chk * .5f - poke * .3f - ot * .4f - prot * .55f + brd * .25f);
        twist += fgTwist * fgt;
        sway = sway * (1 - cheer) + a.Deke * .12f + wob * .08f + a.Jolt.X * jw * .1f;
        // a stop: lower, back against it, the hips turned across the way he slides, no sway
        // a start: low, far forward over the toes; a shuffle: low, the hips carried the way he steps
        crouch += _burst * .08f + Math.Abs(_shuffle) * .07f; lean += _burst * .5f; sway += _shuffle * .05f;
        // the entrance and the end (matchIntro.ts): walking on his skates off the ice — upright, short steps, the skates
        // under the hips, lifted clear as they swing through; standing about alive (the weight from one skate to the
        // other, breathing); upright and quiet for the anthem; the head (and a little of the chest) turned where he looks
        float walk = Smooth(C01(a.Walk)), still = Smooth(C01(a.Still)), idl = Smooth(C01(a.Idle)) * (1 - C01(amp * 3)) * (1 - walk);
        float fid = idl * (1 - .85f * still), it = a.T, sd = a.Seed;
        float breath = Mathf.Sin(it * 1.7f + sd * 3), shift = Mathf.Sin(it * .55f + sd * 6.28f);
        if (walk > 0)
        {
            crouch = Mathf.Lerp(crouch, .05f + .018f * Mathf.Cos((float)_phase * 2), walk); lean = Mathf.Lerp(lean, .14f, walk);
            bob *= 1 - walk; sway = Mathf.Lerp(sway, .025f * Mathf.Sin((float)_phase), walk); twist *= 1 - walk;
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? 1 : -1; double ph = _phase + (s == 0 ? 0 : Math.PI); float raise = (float)Math.Max(0, Math.Cos(ph));
                Leg(s, new Vector3(.13f * side, Lift + .023f + .14f * Mathf.Pow(raise, 1.5f), .02f + .3f * (float)Math.Sin(ph)), side * .07f, walk);
            }
        }
        crouch = Mathf.Lerp(crouch, .05f, still) + fid * .012f * breath; lean = Mathf.Lerp(lean, .16f, still);
        sway = sway * (1 - still) + fid * .05f * shift;
        float look = Math.Clamp(a.Look, -1.2f, 1.2f) * (1 - .9f * still);
        if (_official) look = 0;
        twist += look * .3f;
        Body(crouch + bob + .14f * st, lean - .3f * st, twist, sway * (1 - st), _stopSide * st * .8f, .06f * st - a.Jolt.Z * jw * .08f);
        if (Math.Abs(look) > 1e-3f || slump > 0) SetCharRot(_neck, Pitch((lean - .3f * st) * .45f + slump * .72f) * Yaw(twist * .6f + look * .55f));
        // a punch landing: the head snapped back (an uppercut) or round away from it
        if (hitUp + Math.Abs(hitTurn) > 0) SetCharRot(_head, Pitch((lean - .3f * st) * .15f - hitUp * .6f) * Yaw(twist * .3f - hitTurn * .6f) * Roll(hitTurn * .25f));
        if (kneel > 0)
        {
            // on one knee: the left skate planted out in front, the right knee down on the ice behind
            Leg(0, new Vector3(.2f, Lift * .2f + .023f, .38f), .1f, kneel);
            Leg(1, new Vector3(-.16f, .1f, -.62f), -.1f, kneel);
        }
        Stride(amp, backward, crouch, .15f + .03f * idle);
        if (_official) { Officiate(amp, crouch, lean, puckChar); return; }
        // where the blade and the top hand go, in the original's right-shot frame (playerModel.ts skate): the blade on the
        // ice about a metre ahead and half a metre out on the forehand, the top hand at the waist a little in front
        _lastPuckChar = puckChar;
        var heelO = new Vector3(-.52f + .07f * Mathf.Sin((float)_phase) * amp, 0, .98f); var topO = new Vector3(.1f, 1.02f - crouch, .3f);
        bool hasPuckTarget = false;
        if (puckChar is Vector3 pc && pc.Z > -.05f && pc.Z < 2.25f && Math.Abs(pc.X) < 1.45f)
        {
            // Solve heel so the blade pocket (mid-blade along toe away from top hand) lands squarely behind the puck
            // rather than placing the heel off to the side with a hard-coded offset.
            float px = pc.X * m;
            var toTop = new Vector2(topO.X - px, topO.Z - pc.Z);
            var toeApprox = toTop.LengthSquared() > 1e-4f ? -toTop.Normalized() : new Vector2(0, 1);
            float pocket = (_goalie ? .40f : .33f) * .45f - .02f;
            var tgt = new Vector3(Mathf.Clamp(px - toeApprox.X * pocket, -1.25f, .95f), 0, Mathf.Clamp(pc.Z - toeApprox.Y * pocket, .25f, 1.95f));
            heelO = tgt; hasPuckTarget = true;
            float reachBlend = Math.Max(rch, Mathf.Clamp((pc.Length() - 1.15f) / .75f, 0, 1));
            topO = topO.Lerp(new Vector3(.1f + tgt.X * .28f, 1.02f - crouch - reachBlend * .08f, .22f + tgt.Z * (.12f + reachBlend * .22f)), .6f + reachBlend * .35f);
        }
        else heelO.X += .05f * Mathf.Sin(_dribbleT * 4.2f) * idle;
        heelO.X += deke * .55f; topO.X += deke * .2f;
        if (faceoff) { heelO = new Vector3(-.3f, 0, .9f); topO = new Vector3(.24f, .94f - crouch, .4f); }
        ActionStick(ref heelO, ref topO, crouch, a, chk, poke, rch, hasPuckTarget, mu, bell, toe, btw, spin, hip, pin, lift, shove, blk, ot, call, vis, hus, prot, brd, swp, cheer);
        // a stop: the stick lifted a little off the ice to the side, out of the way of the skates
        if (st > 0) { heelO = heelO.Lerp(new Vector3(-.62f, .12f, .78f), st * .7f); topO = topO.Lerp(new Vector3(.14f, 1.02f - crouch, .26f), st * .7f); }
        // standing about: the blade worked on the ice; the anthem: the stick planted in front; a few taps on the ice
        heelO.X += .07f * Mathf.Sin(it * 1.3f + sd * 5) * fid; heelO.Z += .05f * Mathf.Sin(it * .8f + sd * 2) * fid;
        if (still > 0) { heelO = heelO.Lerp(new Vector3(-.12f, 0, .62f), still); topO = topO.Lerp(new Vector3(.06f, 1.0f - crouch, .28f), still); }
        float tap = Smooth(C01(a.Tap)) * (1 - still);
        if (tap > 0) heelO.Y += .14f * tap * Math.Max(0, Mathf.Sin(it * 9 + sd * 4));
        if (walk > 0) { heelO = heelO.Lerp(new Vector3(-.42f, .16f, .74f + .06f * Mathf.Sin((float)_phase)), walk); topO = topO.Lerp(new Vector3(.12f, .98f - crouch, .24f), walk); }
        // dejected: the blade dragged along the ice close in, the knob low
        if (slump > 0) { heelO = heelO.Lerp(new Vector3(-.38f, 0, .78f), slump * .7f); topO = topO.Lerp(new Vector3(.12f, .86f - crouch, .22f), slump * .7f); }
        if (w > 0)
        {
            // a short drag back on the forehand side, then (charged further) the full backswing over the shoulder
            var drag = new Vector3(Math.Min(heelO.X - .08f, -.64f), .04f, Math.Max(.55f, heelO.Z - .3f)); var dragTop = topO.Lerp(new Vector3(.12f, 1.12f, .02f), .5f);
            float sw = Smooth((w - .6f) / .4f);
            heelO = heelO.Lerp(drag.Lerp(new Vector3(-.65f, 1.75f, -.6f), sw), w); topO = topO.Lerp(dragTop.Lerp(new Vector3(.12f, 1.0f, .3f), sw), w);
        }
        if (through > 0)
        {
            // through toward the target (playerModel.ts): high for a shot, the slap shot's blade highest with the knob back
            // at the hip, low and long for a pass (the blade points where the puck goes)
            var (fh, ft) = _releaseKind switch
            {
                3 => (new Vector3(.05f, 1.3f, 1.15f), new Vector3(.42f, 1.05f, .55f)),
                2 => (new Vector3(-.15f, .7f, 1.3f), new Vector3(.32f, .98f, .6f)),
                1 => (new Vector3(-.08f, 1.0f, 1.25f), new Vector3(.36f, .98f, .6f)),
                // off the backhand: the blade through across to the other side, high; a saucer pass: the blade opened and
                // lifted (the puck flips up and spins)
                4 => (new Vector3(.8f, 1.05f, 1.0f), new Vector3(-.18f, 1.0f, .5f)),
                5 => (new Vector3(-.22f, .5f, 1.3f), new Vector3(.26f, 1.0f, .58f)),
                // a tip: the blade turned up a little out front, the puck redirected
                6 => (new Vector3(-.35f, .35f, 1.3f), new Vector3(.15f, 1.0f, .5f)),
                _ => (new Vector3(-.2f, .1f, 1.35f), new Vector3(.24f, .95f, .6f)),
            };
            heelO = heelO.Lerp(fh, through); topO = topO.Lerp(ft, through);
        }
        var fit = FitStick(new Vector3(heelO.X * m, heelO.Y, heelO.Z), new Vector3(topO.X * m, topO.Y, topO.Z), faceoff ? .44f : w > 0 ? .4f : .36f);
        int top = bs > 0 ? 1 : 0, bottom = 1 - top; // a left shot: right hand on the knob, left hand low
        var topC = fit.Heel + fit.Dir * fit.Top; var lowC = fit.Heel + fit.Dir * fit.Low;
        float free = Smooth((fit.LowFree - .35f) / .65f);
        if (free > 0) lowC = lowC.Lerp(ToChar(_g[_upperArm[bottom]].Origin) + new Vector3((bottom == 0 ? 1 : -1) * .12f, -.46f, .14f), free);
        HoldOn(top, topC, new Vector3(m, -.6f, -.6f));
        HoldOn(bottom, lowC, new Vector3(-m, -.8f, -.3f));
        _stickDir = fit.Dir; LowFree = free;
        SetStick(fit.Heel, fit.Dir, _goalie ? GoalieStick : SkaterStick, _goalie);
        LastGrip[top] = topC; LastGrip[bottom] = lowC;
        _stick.Visible = fp is null ? fgt < .5f : true;
        if (noStick)
        {
            // no stick: the gloves at his sides, fists up when he cheers; a Cup at the chest (.5) and high overhead (1)
            float hold = Smooth(C01(a.Trophy * 2)), high = Smooth(C01((a.Trophy - .5f) * 2));
            Vector3 Hand(float x) => new Vector3(x * .3f, .98f - crouch, .1f).Lerp(new Vector3(x * .34f, 2.02f - crouch, .16f), cheer)
                .Lerp(new Vector3(x * .18f, 1.22f - crouch, .4f).Lerp(new Vector3(x * .16f, 2.06f - crouch, .1f), high), hold);
            Limb(_upperArm[0], _lowerArm[0], _hand[0], Hand(1), new Vector3(1, -.5f + .4f * cheer, -.4f));
            Limb(_upperArm[1], _lowerArm[1], _hand[1], Hand(-1), new Vector3(-1, -.5f + .4f * cheer, -.4f));
            LastGrip[0] = ToChar(_g[_hand[0]].Origin); LastGrip[1] = ToChar(_g[_hand[1]].Origin);
            _stick.Visible = false; LowFree = 1; bottom = 1; lowC = LastGrip[1];
        }
        // fightGear.ts: the gloves shaken off and the helmet pulled off lie on the ice where they fell (bare fists then)
        if (fp is FightMotion.Pose fo) { _offGear = (fo.Glove0Off ? 1 : 0) | (fo.Glove1Off ? 2 : 0) | (fo.HelmetOff ? 4 : 0); _offSide = fpX; }
        if (fp is { StickOff: true })
        {
            // the stick let go of: lying on the ice at his skates, across in front of him
            var lie = new Vector3(-.9f * fpX, .012f, .25f).Normalized();
            SetStick(new Vector3(.55f * fpX, .02f, .62f), lie, SkaterStick, false);
        }
        float pump = Smooth(C01(a.Pump)) * (1 - fArm);
        if (pump > .01f)
        {
            // the scorer's fist pump: the bottom hand off the stick, punched up beside his head again and again
            float fx = bottom == 1 ? 1 : -1, up = Mathf.Pow(Math.Max(0, Mathf.Sin(now * 6.5f)), .6f);
            Limb(_upperArm[bottom], _lowerArm[bottom], _hand[bottom], lowC.Lerp(new Vector3(-.3f * fx, 1.42f - crouch + .36f * up, .22f), pump), new Vector3(-fx, -.2f, -.6f));
            LastGrip[bottom] = ToChar(_g[_hand[bottom]].Origin); LowFree = Math.Max(LowFree, pump);
        }
        float one = Smooth(C01(_oneHand)) * (1 - pump) * (1 - w) * (1 - through) * (1 - chk) * (1 - poke) * (1 - fArm) * (1 - lay) * (noStick ? 0 : 1);
        if (one > .01f)
        {
            // the bottom hand off the stick, swinging with the strides (backwards: out to the side)
            float swing = Mathf.Sin((float)_phase) * .9f;
            var tgt = backward ? new Vector3(-.4f, .9f - crouch, .3f) : new Vector3(-.3f, .98f - crouch + .05f * Math.Abs(swing), .12f + .34f * swing);
            float fx = bottom == 1 ? 1 : -1;
            Limb(_upperArm[bottom], _lowerArm[bottom], _hand[bottom], lowC.Lerp(new Vector3(tgt.X * fx, tgt.Y, tgt.Z), one), new Vector3(-fx, -.5f, -.3f));
            LastGrip[bottom] = ToChar(_g[_hand[bottom]].Origin); LowFree = Math.Max(LowFree, one);
        }
        if (fArm > 0)
        {
            // a forearm / elbow up into his head, an elbow out, a glove grabbing his jersey, punches (with the stick: the
            // bottom hand; in a fight, the stick gone: the right, the left holding on to the man's jersey)
            float drive = Smooth(mu / .3f);
            var hand = fHead == fArm ? new Vector3(Mathf.Lerp(-.4f, -.02f, drive), Mathf.Lerp(1.25f, 1.66f, drive) - crouch, Mathf.Lerp(.1f, .42f, drive))
                : fElbow == fArm ? new Vector3(-.08f, 1.42f - crouch, .1f + .08f * drive)
                : fHold == fArm ? new Vector3(-.12f, 1.18f - crouch, Mathf.Lerp(.72f, .5f, Smooth((mu - .3f) / .5f)))
                : new Vector3(-.06f, 1.5f - crouch, .3f + .32f * Mathf.Pow(Math.Max(0, Mathf.Sin(now * 9)), .7f));
            var pole = fHead == fArm || fElbow == fArm ? new Vector3(-1, .55f, .35f) : fHold == fArm ? new Vector3(-1, -.6f, -.2f) : new Vector3(-1, -.3f, -.4f);
            int fs = fgt > .5f ? 1 : bottom; float fx = fs == 1 ? 1 : -1; // (the original's right-shot frame, the free hand's side)
            var from = ToChar(_g[_hand[fs]].Origin);
            Limb(_upperArm[fs], _lowerArm[fs], _hand[fs], from.Lerp(new Vector3(hand.X * fx, hand.Y, hand.Z), fArm), new Vector3(pole.X * fx, pole.Y, pole.Z));
            LastGrip[fs] = ToChar(_g[_hand[fs]].Origin);
            if (fs == bottom) LowFree = Math.Max(LowFree, fArm);
            if (fgt > 0)
            {
                var hold = ToChar(_g[_hand[0]].Origin).Lerp(new Vector3(.14f, 1.2f - crouch, .55f), fgt);
                Limb(_upperArm[0], _lowerArm[0], _hand[0], hold, new Vector3(1, -.6f, -.2f));
                LastGrip[0] = ToChar(_g[_hand[0]].Origin);
            }
        }
        if (fp is FightMotion.Pose fa && fgt > 0) FightArms(fa, fgt, crouch, now, a.FoeAhead);
        // a handshake (the captains with the officials and each other): the right hand out, shaking; the stick in the other
        float shake = Smooth(C01(a.Shake));
        if (shake > .01f)
        {
            Limb(_upperArm[1], _lowerArm[1], _hand[1], ToChar(_g[_hand[1]].Origin).Lerp(new Vector3(-.12f, 1.02f - crouch + .035f * Mathf.Sin(it * 13), .52f), shake), new Vector3(-1, -.8f, -.2f));
            LastGrip[1] = ToChar(_g[_hand[1]].Origin); if (bottom == 1) LowFree = Math.Max(LowFree, shake);
        }
    }
    /// <summary>
    /// Over the boards onto the bench (playerModel.ts vault, simplified): crouched over the boards' top, the gloves on it,
    /// the lead leg up and over, then the other one, the stick upright in his hand; `u` 0…1 the move's progress (the
    /// figure's root rises onto the boards and comes down on the bench floor in Rink3DView).
    /// </summary>
    private void PoseVault(float u)
    {
        float bell = Mathf.Sin(Mathf.Pi * u), lead = _act.Seed < .5f ? 1 : -1, crouch = .12f + .22f * bell;
        Body(crouch, .25f + .35f * bell, 0, 0);
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? 1 : -1, first = side == lead ? 1 : 0;
            float k = Smooth(C01((u - .1f - (1 - first) * .22f) / .5f)), up = Mathf.Sin(Mathf.Pi * k);
            Leg(s, new Vector3(side * .18f, Lift + .023f + .55f * up, .1f + .28f * up - .15f * (1 - k) * first), side * .2f, 1);
        }
        Stride(0, false, crouch, .15f);
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? 1 : -1;
            Limb(_upperArm[s], _lowerArm[s], _hand[s], new Vector3(side * .26f, 1.02f - crouch * .5f, .36f + .1f * bell), new Vector3(side, -.6f, -.3f));
            LastGrip[s] = ToChar(_g[_hand[s]].Origin);
        }
        var grip = LastGrip[_bladeSide > 0 ? 1 : 0]; var dir = new Vector3(0, -1, .25f).Normalized();
        float L = _goalie ? GoalieStick : SkaterStick;
        _stickDir = -dir; _stick.Visible = true; SetStick(grip + dir * (L - .3f), -dir, L, _goalie);
    }
    /// <summary>
    /// An official's arms (playerModel.ts officiate): at his sides swinging with the stride, or the signals of the IIHF
    /// rule book — the arm straight up, a point (to the box, at the net), tripping, hooking, holding, slashing,
    /// interference, boarding, charging, high-sticking, roughing, icing, a wash-out, elbowing, a check to the head, from
    /// behind, kneeing, delay of game; at a faceoff bent over with the puck held out, then the drop; breaking up a fight,
    /// both arms round the man. Character space, x his left (the right hand, index 1, at −x).
    /// </summary>
    private void Officiate(float amp, float crouch, float lean, Vector3? puckChar)
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        var a = _act; string g = a.Gesture ?? "none"; float t = a.GestureT;
        var shRest = ToChar(_restG[_upperArm[0]].Origin);
        float sy = shRest.Y - crouch - lean * .12f, sx = Math.Abs(shRest.X), sz = lean * .32f;
        Vector3 Rest(int s)
        {
            float side = s == 0 ? 1 : -1, swing = .16f * amp * Mathf.Sin((float)_phase + (s == 0 ? 0 : Mathf.Pi));
            return ToChar(_g[_upperArm[s]].Origin) + V(side * .1f, -.5f, .08f + swing);
        }
        Vector3 PoleOut(float side) => V(side, -.3f, -.6f);
        Vector3 PoleDown(float side) => V(side * .8f, -1, -.2f);
        Vector3 L = Rest(0), R = Rest(1), PL = PoleOut(1), PR = PoleOut(-1);
        float chest = sy - .18f, front = sz + .32f;
        float Osc(float fr) => Mathf.Sin(t * fr);
        Vector3 PointAt(Vector3? target, float down = 0)
        {
            var s0 = V(-sx, sy, sz); var d = target is Vector3 tg ? tg - s0 : V(-1, 0, 1);
            d.Y = Math.Clamp(d.Y * .2f, -.5f, .35f) - down;
            // the right arm points to his right and forward: a target behind him or across his body as far round as the shoulder goes
            float flat = MathF.Sqrt(d.X * d.X + d.Z * d.Z); if (flat < 1e-4f) flat = 1; d.X /= flat; d.Z /= flat;
            if (d.X > -.3f) { d.X = -.3f; d.Z = Math.Sign(d.Z == 0 ? 1 : d.Z) * MathF.Sqrt(1 - .09f); }
            if (d.Z < -.35f) { d.Z = -.35f; d.X = -MathF.Sqrt(1 - .35f * .35f); }
            return s0 + d.Normalized() * .62f;
        }
        switch (g)
        {
            case "armUp": R = V(-sx + .04f, sy + .62f, sz + .05f); PR = V(-1, 0, -.2f); break;
            case "point": R = PointAt(a.Aim); PR = V(-.3f, -1, 0); break;
            case "goal": R = PointAt(a.Aim, .25f); PR = V(-.3f, -1, 0); L = V(sx + .05f, sy - .45f, sz + .2f); break;
            case "trip": R = V(-.12f, .55f + .06f * Osc(10), sz + .32f); PR = PoleDown(-1); break;
            case "hook": { float k = (Osc(7) + 1) / 2; L = V(.12f, chest - .12f, front + .12f - .2f * k); R = V(-.12f, chest - .12f, front + .12f - .2f * k); PL = PoleDown(1); PR = PoleDown(-1); break; }
            case "hold": L = V(.02f, chest - .05f, front + .02f); R = V(-.06f, chest - .05f, front + .05f); PL = PoleDown(1); PR = PoleDown(-1); break;
            case "slash": L = V(.18f, chest, front + .05f); R = V(-.02f, chest + .07f + .16f * Math.Abs(Osc(6)), front + .1f); PL = PoleDown(1); PR = V(-1, -.3f, -.3f); break;
            case "interference": L = V(-.16f, chest + .02f, front - .06f); R = V(.16f, chest + .05f, front - .04f); PL = PoleDown(1); PR = PoleDown(-1); break;
            case "boarding": L = V(.04f, chest, front + .02f); R = V(-.04f, chest + .02f, front + .12f - .1f * Math.Abs(Osc(6))); PL = PoleDown(1); PR = PoleDown(-1); break;
            case "charging": { float an = t * 9; var c = V(0, chest, front + .02f); L = c + V(.09f * Mathf.Cos(an), .09f * Mathf.Sin(an), 0); R = c + V(-.09f * Mathf.Cos(an), -.09f * Mathf.Sin(an), 0); PL = PoleDown(1); PR = PoleDown(-1); break; }
            case "highstick": L = V(.03f, sy + .24f, front - .04f); R = V(.03f, sy + .1f, front); PL = V(1, -.4f, -.2f); PR = V(-1, -.4f, -.2f); break;
            case "fist": R = V(-sx - .55f, sy + .05f, sz + .25f); PR = V(0, -1, -.3f); break;
            case "icing": L = V(-.12f, sy - .08f, front - .1f); R = V(.12f, sy - .1f, front - .08f); PL = PoleDown(1); PR = PoleDown(-1); break;
            case "washout": { float k = Osc(7); L = V(sx + .25f + .3f * k, sy - .05f, front); R = V(-sx - .25f - .3f * k, sy - .05f, front); PL = V(.3f, -1, -.3f); PR = V(-.3f, -1, -.3f); break; }
            case "elbow": { float k = Math.Abs(Osc(8)); R = V(-sx - .12f, chest + .02f, front + .1f); L = V(-sx + .02f + .05f * k, chest - .04f, front - .02f); PL = PoleDown(1); PR = V(-.2f, -1, .2f); break; }
            case "head": R = V(-.2f, sy + .3f + .03f * Osc(9), sz + .02f); PR = V(-.3f, .8f, -.2f); break;
            case "behind": { float k = (Osc(6) + 1) / 2; L = V(.14f, sy - .02f, front + .1f + .28f * k); R = V(-.14f, sy - .02f, front + .1f + .28f * k); PL = V(.1f, 1, .1f); PR = V(-.1f, 1, .1f); break; }
            case "knee": R = V(-.14f, .62f + .06f * Math.Abs(Osc(8)), sz + .28f); PR = PoleDown(-1); break;
            case "delay": { float k = Smooth(Math.Clamp((t - .5f) / .4f, 0, 1)); R = V(-sx + sx * 1.6f * (1 - k), chest + .04f + .1f * k, front + .02f + .45f * k); PR = V(0, 1, .1f); break; }
            case "shake": R = V(-.1f, chest - .14f + .035f * Osc(13), front + .42f); PR = PoleDown(-1); break;
            case "separate": { float tug = .03f * Mathf.Sin(t * 7); L = V(.2f, chest + .02f, front + .3f - tug); R = V(-.2f, chest + .02f, front + .3f - tug); PL = V(1, -.4f, -.3f); PR = V(-1, -.4f, -.3f); break; }
            case "ready": case "drop":
            {
                // the puck held out over the dot; the windup brings it up and back, the throw snaps it down and the arm swings back
                float w = g == "ready" ? Smooth(C01(a.Windup)) : 0;
                float d = g == "drop" ? Smooth(Math.Min(1, t / .12f)) : 0, back = g == "drop" ? Smooth((t - .14f) / .3f) : 0;
                R = V(-.06f, sy - .3f + .26f * w - .34f * d + .1f * back, front + .3f - .1f * w + .06f * d - .25f * back); PR = PoleDown(-1);
                if (g == "drop" && t < .1f) R.Y += .26f * (1 - t / .1f) * (1 - d);
                L = V(.22f, sy - .55f + .05f * w, sz + .25f); break;
            }
        }
        if (puckChar is Vector3 puck && (g == "ready" || g == "drop"))
        {
            // The glove approaches from behind/below the puck centre. During the throw blend back to
            // the authored follow-through instead of chasing the puck all the way onto the ice.
            var target = puck + new Vector3(0, -.035f, -.055f);
            float attach = g == "ready" ? 1 : 1 - Smooth(C01(t / .12f));
            R = R.Lerp(target, attach);
        }
        // the arms swing into a signal from his sides
        if (g != "none" && g != "ready" && g != "drop") { float into = Smooth(Math.Min(1, t / .22f)); L = Rest(0).Lerp(L, into); R = Rest(1).Lerp(R, into); }
        Limb(_upperArm[0], _lowerArm[0], _hand[0], L, PL);
        Limb(_upperArm[1], _lowerArm[1], _hand[1], R, PR);
        LastGrip[0] = ToChar(_g[_hand[0]].Origin); LastGrip[1] = ToChar(_g[_hand[1]].Origin);
    }
    /// <summary>
    /// Both arms in a fight (playerModel.ts fightArms), solved for a man who throws with his right and mirrored for a lefty:
    /// the arms flicked down and out shaking the gloves off, the fists up in front of the face, the other hand on the man's
    /// jersey at the collar (or up on his helmet, yanking it off), the punch drawn back and thrown at his head — a hook round
    /// from the side, an uppercut up from below, a jab straight and short; over the loser at the end, the arms down.
    /// w eases it in from wherever the hands were.
    /// </summary>
    private void FightArms(in FightMotion.Pose fp, float w, float crouch, float now, float foeAhead)
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        float mx = fp.Righty ? 1 : -1, sy = 1.42f - crouch;
        int ph = fp.Righty ? 1 : 0, hh = 1 - ph; // (index 1: his right hand)
        // the other man's head, straight ahead of him (Rink3DView turns the two to face each other)
        var head = V(0, 1.55f - crouch, Mathf.Clamp((foeAhead > 0 ? foeAhead : 1) - .25f, .5f, .9f));
        var shP = V(-.19f, sy, .02f); var shH = V(.19f, sy, .02f);
        static Vector3 Reach(Vector3 sh, Vector3 t, float max) { var d = t - sh; float l = d.Length(); return l > max ? sh + d * (max / l) : t; }
        var guardP = V(-.13f, sy - .03f, .26f); var guardH = V(.12f, sy + .01f, .31f);
        Vector3 Flick(float side, float f) => V(side * (.36f + .05f * Mathf.Sin(now * f)), .98f - crouch + .06f * Mathf.Sin(now * f * 1.3f), .22f);
        Vector3 Rest(float side) => V(side * .3f, .98f - crouch, .14f);
        // the punching hand
        var hp = Flick(-1, 19).Lerp(guardP, fp.Guard).Lerp(Rest(-1), fp.Over);
        var poleP = V(-.8f, -1, -.3f);
        if (fp.Punching)
        {
            var cocked = fp.Kind == FightMotion.PunchKind.Hook ? V(-.36f, sy + .05f, -.03f) : fp.Kind == FightMotion.PunchKind.Upper ? V(-.2f, sy - .4f, .14f) : V(-.12f, sy, .16f);
            var aim = fp.Kind == FightMotion.PunchKind.Upper ? head + V(0, -.11f, -.02f) : head + V(-.04f, -.02f, -.05f);
            var target = Reach(shP, aim, fp.Kind == FightMotion.PunchKind.Jab ? .46f : .7f);
            hp = hp.Lerp(cocked, fp.Cock).Lerp(target, fp.Ext);
            // a hook comes round from the side (out wide half way), an uppercut up from underneath
            if (fp.Kind == FightMotion.PunchKind.Hook) { hp.X -= .17f * Mathf.Sin(Mathf.Pi * fp.Ext); poleP = poleP.Lerp(V(-.9f, .25f, -.35f), Math.Max(fp.Cock, fp.Ext)); }
            if (fp.Kind == FightMotion.PunchKind.Upper) { hp.Z -= .08f * Mathf.Sin(Mathf.Pi * fp.Ext); poleP = poleP.Lerp(V(-.5f, -1, .1f), Math.Max(fp.Cock, fp.Ext)); }
        }
        // the holding hand: the collar of his jersey, up on his helmet to pull it off, back by his side over the loser
        var collar = Reach(shH, head + V(.02f, -.3f, -.1f), .64f);
        var hold = Flick(1, 23).Lerp(guardH, fp.Guard).Lerp(collar, fp.Grab);
        if (fp.Pull > 0) hold = hold.Lerp(Reach(shH, head + V(0, .1f, -.02f), .72f), fp.Pull);
        if (fp.Yank > 0) hold += V(.06f, -.16f, -.26f) * fp.Yank;
        hold = hold.Lerp(Rest(1), fp.Over);
        var poleH = V(.8f, -1, -.3f).Lerp(V(.9f, -.4f, -.2f), fp.Grab);
        // into his own frame (a lefty: mirrored), eased in from where the hands were
        Vector3 Mir(Vector3 v) => new(v.X * mx, v.Y, v.Z);
        foreach (var (s, t, pole) in new[] { (ph, hp, poleP), (hh, hold, poleH) })
        {
            var cur = ToChar(_g[_hand[s]].Origin);
            Limb(_upperArm[s], _lowerArm[s], _hand[s], cur.Lerp(Mir(t), w), Mir(pole));
            LastGrip[s] = ToChar(_g[_hand[s]].Origin);
        }
        LowFree = 1;
    }
    /// <summary>The blade and top-hand targets of the match's acts (playerModel.ts, the original's right-shot frame).</summary>
    private void ActionStick(ref Vector3 heel, ref Vector3 top, float crouch, in Action a, float chk, float poke, float reachLunge, bool hasPuck, float mu, float bell,
        float toe, float btw, float spin, float hip, float pin, float lift, float shove, float blk, float ot, float call, float vis,
        float hus, float prot, float brd, float swp, float cheer)
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        float now = _dribbleT;
        // reaching out for a loose puck or pull-in on pickup: lunge the stick toward the target (or straight ahead if no target yet)
        if (reachLunge > 0 && !hasPuck) { heel = heel.Lerp(V(-.18f, 0, 1.92f), reachLunge); top = top.Lerp(V(.06f, .92f - crouch, .68f), reachLunge); }
        else if (reachLunge > 0) top = top.Lerp(V(top.X * .7f + heel.X * .18f, .92f - crouch, Math.Min(.76f, top.Z + .34f)), reachLunge * .85f);
        // a body check: the stick down and tight; a poke: shot out along the ice at arm's length
        if (chk > 0) { heel = heel.Lerp(V(-.38f, 0, .62f), chk); top = top.Lerp(V(.05f, .95f - crouch, .28f), chk); }
        if (poke > 0) { heel = heel.Lerp(V(-.25f, 0, 1.85f), poke); top = top.Lerp(V(.05f, .98f - crouch, .78f), poke); }
        if (a.Move == "toe")
        {
            // the toe turned over the puck: pulled back in to the skates, then dragged across to the backhand side
            float pull = Smooth(mu / .55f), across = Smooth((mu - .45f) / .45f);
            heel = heel.Lerp(V(Mathf.Lerp(-.55f, .38f, across), 0, Mathf.Lerp(.95f, .5f, pull) + across * .15f), Math.Min(1, bell * 1.6f));
            top = top.Lerp(V(.05f, .95f - crouch, .3f), toe);
        }
        else if (a.Move == "between")
        {
            // forehand → between the skates (the blade almost under him) → out on the backhand
            float x = mu < .5f ? Mathf.Lerp(-.55f, 0, Smooth(mu / .5f)) : Mathf.Lerp(0, .45f, Smooth((mu - .5f) / .5f)), z = Mathf.Lerp(.95f, .05f, Mathf.Sin(Mathf.Pi * mu));
            heel = heel.Lerp(V(x, 0, z), Math.Min(1, bell * 2)); top = top.Lerp(V(.08f, .8f - crouch, .12f), btw);
        }
        else if (spin > 0) { heel = heel.Lerp(V(-.5f, 0, .5f), spin); top = top.Lerp(V(.1f, .95f - crouch, .22f), spin); }
        else if (a.Move == "shoulder" || hip > 0) { heel = heel.Lerp(V(-.45f, 0, .5f), Math.Max(chk, hip)); top = top.Lerp(V(.1f, .95f - crouch, .2f), hip); }
        else if (pin > 0) { heel = heel.Lerp(V(-.55f, .7f, .7f), pin); top = top.Lerp(V(.45f, 1.15f - crouch, .5f), pin); }
        else if (lift > 0) { float up = Smooth(mu / .5f); heel = heel.Lerp(V(-.2f, .05f + .4f * up, 1.35f), lift); top = top.Lerp(V(.05f, .82f - crouch, .55f), lift); }
        if (shove > 0)
        {
            // a push check: the stick held across in both hands at the chest, shoved out into the man
            float k = Math.Min(1, shove * 1.5f);
            heel = heel.Lerp(V(-.95f, .92f - crouch, .5f + .3f * shove), k); top = top.Lerp(V(.38f, .98f - crouch, .38f + .3f * shove), k);
        }
        // down to block: the stick laid flat across in front; a one-timer coming: wound up high behind him
        if (blk > 0) { heel = heel.Lerp(V(-.85f, .02f, .5f), blk); top = top.Lerp(V(.38f, .5f, .42f), blk); }
        if (ot > 0) { heel = heel.Lerp(V(-.72f, 1.3f, -.45f), ot); top = top.Lerp(V(.12f, 1.06f - crouch, .26f), ot); }
        if (call > 0)
        {
            // «Пас!»: the blade tapping the ice
            float tap = Mathf.Pow(Math.Max(0, Mathf.Sin(now * 13)), 2);
            heel = heel.Lerp(V(-.5f, .16f * tap, .95f), call); top = top.Lerp(V(.1f, 1.05f - crouch, .32f), call);
        }
        if (vis > 0) { heel = heel.Lerp(V(-.3f, 0, 1.38f), vis); top = top.Lerp(V(.06f, .98f - crouch, .52f), vis); }
        if (hus > 0) { heel = heel.Lerp(V(-.45f + .12f * Mathf.Sin((float)_phase), .05f, .75f), hus * .7f); top = top.Lerp(V(.14f, 1.0f - crouch, .22f), hus * .6f); }
        // protecting the puck: the stick out wide on the forehand side
        if (prot > 0) { heel = heel.Lerp(V(-1.0f, 0, .62f), prot); top = top.Lerp(V(.06f, .96f - crouch, .22f), prot); }
        // on the boards: the blade down in his skates, the shaft almost upright, his body over the puck
        if (brd > 0) { heel = heel.Lerp(V(-.18f, 0, .32f), brd); top = top.Lerp(V(.1f, .92f - crouch, .3f), brd); }
        if (swp > 0)
        {
            // a stick sweep: the blade flat on the ice in a wide arc in front, side to side
            float sw = Mathf.Sin(now * 8.5f);
            heel = heel.Lerp(V(-.35f + .8f * sw, 0, 1.25f - .25f * Math.Abs(sw)), swp); top = top.Lerp(V(.05f + .1f * sw, .9f - crouch, .45f), swp);
        }
        if (cheer > 0) { heel = heel.Lerp(V(-.2f, 2.25f, .45f), cheer); top = top.Lerp(V(.2f, 1.12f, .3f), cheer); }
        // the stick fouls: raised over the shoulder and chopped down (slash), the blade at face height swinging across
        // (high stick), swept low into his skates (trip), round his waist and pulled back (hook), the shaft across in both
        // hands shoved into him at the chest (cross-check; into the boards from behind lower and harder)
        string? move = a.Move; // (an `in` parameter cannot be captured by a local function)
        float Fw(string f) => move == f ? Smooth(mu / .22f) * (1 - Smooth((mu - .72f) / .28f)) : 0;
        float fSlash = Fw("fSlash"), fHigh = Fw("fHigh"), fTrip = Fw("fTrip"), fHook = Fw("fHook"), fCross = Fw("fCross"), fBoard = Fw("fBoard");
        if (fSlash > 0)
        {
            float chop = Smooth((mu - .35f) / .18f);
            heel = heel.Lerp(V(-.55f, 1.45f, .35f).Lerp(V(-.25f, .45f, 1.25f), chop), fSlash); top = top.Lerp(V(.1f, 1.12f - crouch, .32f + .12f * chop), fSlash);
        }
        if (fHigh > 0) { heel = heel.Lerp(V(-.35f + .35f * Mathf.Sin(mu * Mathf.Pi * 2), 1.65f, 1.15f), fHigh); top = top.Lerp(V(.12f, 1.12f - crouch, .38f), fHigh); }
        if (fTrip > 0) { heel = heel.Lerp(V(Mathf.Lerp(-1.05f, .35f, Smooth(mu)), .03f, .95f), fTrip); top = top.Lerp(V(.1f, .8f - crouch, .38f), fTrip); }
        if (fHook > 0) { heel = heel.Lerp(V(-.25f, .9f, Mathf.Lerp(1.45f, .85f, Smooth((mu - .2f) / .6f))), fHook); top = top.Lerp(V(.12f, 1.02f - crouch, .3f), fHook); }
        if (fCross > 0 || fBoard > 0)
        {
            float k = Math.Max(fCross, fBoard), thrust = Smooth((mu - .1f) / .25f), lo = fBoard > fCross ? .12f : 0;
            heel = heel.Lerp(V(-.95f, 1.08f - crouch - lo, .45f + .5f * thrust), k); top = top.Lerp(V(.4f, 1.1f - crouch - lo, .45f + .5f * thrust), k);
        }
        if (a.Move == "kick") heel = heel.Lerp(V(-.6f, .02f, .7f), bell * .7f);
        float down = Smooth(C01(a.Fall)), lay = a.Move == "dive" ? Smooth(mu / .2f) * down : 0;
        if (lay > 0)
        {
            // laid out in a dive: the top hand out past his helmet just off the ice, the blade flat a stick's length ahead,
            // swept in an arc from the forehand across to the backhand and back (in the frame of the figure pitched forward)
            float th = 1.45f * down, c = Mathf.Cos(th), sn = Mathf.Sin(th), hh = .2f, hf = 1.6f;
            var hand = V(-.08f, c * hh + sn * hf, -sn * hh + c * hf);
            float reach = Mathf.Sqrt(Math.Max(.2f, SkaterStick * .97f * SkaterStick * .97f - hh * hh));
            float phi = .62f * Mathf.Sin((mu - .12f) * Mathf.Pi * 2 * 1.25f) - .1f;
            float bx = hand.X - reach * Mathf.Sin(phi), bf = hf + reach * Mathf.Cos(phi), bh = .01f;
            heel = heel.Lerp(V(bx, c * bh + sn * bf, -sn * bh + c * bf), lay); top = top.Lerp(hand, lay);
        }
    }
    /// <summary>How far the bottom hand is off the stick (0 on it … 1 down by his side).</summary>
    internal float LowFree { get; private set; }

    /// <summary>
    /// A goalie out after a loose puck (the frame's move, LiveScene3D): "gjump" the launch 0…1, "gdown" down after it
    /// (lying, then getting up from 0.55 on); "lie" on the puck. How laid out he is (0…1) and how far the whole figure is
    /// pitched forward (rad, Rink3DView tips him).
    /// </summary>
    internal static (float Dive, float Pitch) GoalieDive(string? move, float t)
    {
        float up = move == "gdown" ? Smooth((t - .55f) / .45f) : 0;
        float dive = move == "gjump" ? Smooth(t) : move == "gdown" ? 1 - up : 0;
        return (dive, dive * 1.3f + (move == "lie" ? .35f * Math.Clamp(t, 0, 1) : 0));
    }

    private void PoseGoalie(float dt, Vector3? puckChar)
    {
        _lastPuckChar = puckChar;
        // the butterfly when the puck is close in front of him
        float want = puckChar is Vector3 p && p.Z > -.2f && p.Z < 3.2f && Math.Abs(p.X) < 1.6f && p.Y < .42f ? 1 : 0;
        int glove = _bladeSide > 0 ? 0 : 1, blocker = 1 - glove; float gs = glove == 0 ? 1 : -1;
        // a save off the ice (playerModel.ts goalie): a puck coming in high close in front — the glove out to it on the
        // glove side, the blocker (the stick with it) on the other; held a moment after it has gone
        if (puckChar is Vector3 q && q.Y >= .42f && q.Z > -.3f && q.Z < 2.2f && Math.Abs(q.X) < 1.4f)
        { _saveAt = new Vector3(q.X * gs, q.Y, q.Z); _save += (1 - _save) * Math.Min(1, dt * 14); }
        else _save = Math.Max(0, _save - dt * 2.5f);
        float sw = Smooth(_save), gSave = _saveAt.X > -.12f ? sw : 0, bSave = sw - gSave;
        if (sw > 0 && _saveAt.Y < .95f) want = Math.Max(want, .75f * sw);
        // the puck frozen (the frame's move): caught — the glove closed up at his chest; covered — down in the butterfly,
        // bent over it, the glove flat on the ice in front; pressed to his chest — sitting back upright, the blocker over the
        // glove; lain on — on his knees, the chest down over it
        var a = _act; var (dive, gPitch) = GoalieDive(a.Move, C01(a.MoveT));
        float hw = a.Move is "glove" or "cover" or "clutch" or "lie" ? Smooth(C01(a.MoveT > 0 ? a.MoveT * 1.25f : 1)) : 0;
        float gHold = a.Move == "glove" ? hw : 0, cHold = a.Move == "cover" ? hw : 0, clHold = a.Move == "clutch" ? hw : 0, lHold = a.Move == "lie" ? hw : 0;
        // playing the puck out of his crease (behind the net, in the corner): up on his skates, the paddle out on it
        float gPlay = a.Move == "gplay" ? Smooth(C01(a.MoveT)) * (1 - dive) : 0;
        want = Math.Max(want, Math.Max(cHold, Math.Max(clHold, lHold))) * (1 - dive) * (1 - gPlay);
        _drop += (want - _drop) * Math.Min(1, dt * 6); float d = Smooth(_drop);
        float gCrouch = .2f + .3f * d - (gSave + bSave) * (1 - d) * .04f + lHold * .04f;
        // subtle alive breathing sway & active head tracking toward the puck (shootouts & live play!)
        _dribbleT += dt;
        bool gBusy = dive > .05f || gHold > .05f || cHold > .05f || clHold > .05f || lHold > .05f;
        float gBreath = !gBusy ? Mathf.Sin(_dribbleT * 2.1f + _styleSeed * 6.28f) * .012f * (1 - d) : 0;
        float gSway = !gBusy ? Mathf.Sin(_dribbleT * 1.15f + _styleSeed * 5f) * .022f * (1 - d) : 0;
        float gLook = !gBusy && puckChar is Vector3 lp && lp.Z > -.4f ? Mathf.Clamp(Mathf.Atan2(lp.X, Math.Max(.4f, lp.Z)), -.68f, .68f) : 0;
        // (laid out after the puck: the body straight, the head up)
        gCrouch = Mathf.Lerp(gCrouch + gBreath, .05f, dive);
        float gLean = (.42f - .12f * d + cHold * .75f) * (1 - dive) - gHold * .08f - clHold * .16f + lHold * .95f + gPlay * .14f;
        Body(gCrouch, gLean, gLook * .22f, gSway, 0, clHold * .06f);
        if (Math.Abs(gLook) > 1e-3f) SetCharRot(_neck, Pitch(gLean * .45f) * Yaw(gLook * .62f));
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? 1 : -1;
            var stance = new Vector3(side * .33f, Lift + .023f, .02f); var fly = new Vector3(side * .6f, Lift + .06f, -.18f);
            // laid out: the legs straight, a little apart, the skates' toes on the ice behind him
            var foot = stance.Lerp(fly, d).Lerp(new Vector3(side * .28f, Lift * .3f + .02f, -.12f), dive);
            Limb(_upperLeg[s], _lowerLeg[s], _foot[s], foot, new Vector3(side * (.35f - .3f * d), -.2f * d, 1));
            SetCharRot(_foot[s], Yaw(Mathf.Lerp(side * (.35f + .9f * d), side * .2f, dive)) * Roll(-side * .6f * d * (1 - dive)));
        }
        var gloveSh = ToChar(_g[_upperArm[glove]].Origin); var blockSh = ToChar(_g[_upperArm[blocker]].Origin);
        var sv = _saveAt;
        var gloveAt = new Vector3(gs * Mathf.Clamp(sv.X, .2f, 1.15f), Mathf.Clamp(sv.Y + .05f, .25f, 1.75f), Mathf.Clamp(sv.Z + .1f, .15f, .65f));
        var gl = (gloveSh + new Vector3(gs * .3f, -.42f, .3f)).Lerp(gloveAt, gSave);
        if (gHold > 0) gl = gl.Lerp(new Vector3(gs * .26f, 1.12f - gCrouch * .3f, .3f), gHold);
        if (cHold > 0) gl = gl.Lerp(new Vector3(gs * .04f, .07f, .5f), cHold);
        if (clHold > 0) gl = gl.Lerp(new Vector3(gs * .07f, .86f - gCrouch * .4f, .3f), clHold);
        if (lHold > 0) gl = gl.Lerp(new Vector3(gs * .08f, .07f, .4f), lHold);
        // laid out: the glove and the stick out ahead along the ice at full stretch, first (the body follows them down);
        // a point `ahead` metres out along the ice at `up` metres height, in the pitched body's own frame
        float th = gPitch, reachOut = Smooth(C01(dive * 2.5f));
        Vector3 OnIce(float x, float ahead, float up) => new(x, up * Mathf.Cos(th) + ahead * Mathf.Sin(th), -up * Mathf.Sin(th) + ahead * Mathf.Cos(th));
        if (reachOut > 0) gl = gl.Lerp(OnIce(gs * .34f, 1.85f, .22f), reachOut);
        Limb(_upperArm[glove], _lowerArm[glove], _hand[glove], gl, new Vector3(gs, -.8f + Math.Max(gSave, gHold) * .9f, -.3f));
        // the paddle flat on the ice a stride in front of his skates, the shaft leaning up and back into the blocker
        // at the waist (a real goalie's stick is never upright); the shaft is laid through wherever the fist ends up
        var heel = new Vector3(-gs * .08f, .02f, .92f + .1f * d);
        var blockAt = blockSh + new Vector3(-gs * .2f, -.46f, .32f);
        if (bSave > 0)
        {
            // the blocker up at the puck, the blade low and slanting out under it
            var b = new Vector3(Mathf.Clamp(sv.X, -1.05f, -.25f), Mathf.Clamp(sv.Y, .45f, 1.5f), Mathf.Clamp(sv.Z, .2f, .65f));
            blockAt = blockAt.Lerp(new Vector3(gs * (b.X + .15f), b.Y + .2f, b.Z - .1f), bSave);
            heel = heel.Lerp(new Vector3(gs * (b.X - .3f), Math.Max(.02f, b.Y - .88f), b.Z + .35f), bSave);
        }
        // pressed to his chest: the blocker in over the glove, the blade on the ice in front; lain on: the stick flat beside him
        if (clHold > 0) { heel = heel.Lerp(new Vector3(-gs * .32f, .02f, .5f), clHold); blockAt = blockAt.Lerp(new Vector3(-gs * .04f, .92f - gCrouch * .4f, .26f), clHold); }
        if (lHold > 0) { heel = heel.Lerp(new Vector3(-gs * .55f, .02f, .62f), lHold); blockAt = blockAt.Lerp(new Vector3(-gs * .12f, .3f, .42f), lHold); }
        if (gPlay > 0)
        {
            var tgt = puckChar is Vector3 pk ? new Vector3(Mathf.Clamp(pk.X, -.9f, .9f), .02f, Mathf.Clamp(pk.Z, .6f, 1.5f)) : new Vector3(-gs * .1f, .02f, 1.2f);
            heel = heel.Lerp(tgt, .9f * gPlay); blockAt = blockAt.Lerp(new Vector3(-gs * .16f + tgt.X * .3f, .8f - gCrouch * .3f, .42f), gPlay);
        }
        if (reachOut > 0) { heel = heel.Lerp(OnIce(-gs * .32f, 2.0f, .02f), reachOut); blockAt = blockAt.Lerp(OnIce(-gs * .26f, 1.3f, .35f), reachOut); }
        HoldOn(blocker, blockAt, new Vector3(-gs, -.5f, -.5f));
        var bw = ToChar(_g[_hand[blocker]].Origin); var grip = bw + (bw - ToChar(_g[_lowerArm[blocker]].Origin)).Normalized() * Fist;
        var dir = (grip - heel).Normalized();
        _stickDir = dir; SetStick(heel, dir, GoalieStick, true);
        LastGrip[glove] = ToChar(_g[_hand[glove]].Origin); LastGrip[blocker] = grip;
    }

    /// <summary>Character-space length of one skeleton-space metre (the armature may be scaled by the importer).</summary>
    private float ScaleChar() => _k.Basis.Scale.X;

    /// <summary>The stick from the blade's heel along `dir` (up to the knob); the blade on its edge on the ice, its toe out along the shaft's line.</summary>
    private void SetStick(Vector3 heel, Vector3 dir, float length, bool goalie)
    {
        var up = Math.Abs(dir.Y) > .98f ? Vector3.Forward : Vector3.Up;
        var shaftBasis = Basis.LookingAt(dir, up);
        _shaft.Transform = new Transform3D(shaftBasis, heel + dir * (length / 2)).ScaledLocal(new Vector3(1, 1, length));
        if (_knob != null) _knob.Transform = new Transform3D(shaftBasis, heel + dir * (length - .04f));
        if (_paddle != null) _paddle.Transform = new Transform3D(shaftBasis, heel + dir * .31f);
        var toe = new Vector3(-dir.X, 0, -dir.Z); if (toe.LengthSquared() < 1e-4f) toe = new Vector3(0, 0, 1); toe = toe.Normalized();
        float bladeLen = goalie ? .40f : .33f;
        float bladeY = (goalie ? .045f : .035f) - .02f;
        var bladeBasis = Basis.LookingAt(toe, Vector3.Up);
        _blade.Transform = new Transform3D(bladeBasis, heel + toe * (bladeLen / 2 - .02f) + new Vector3(0, bladeY, 0));
        if (_bladeTape != null) _bladeTape.Transform = new Transform3D(bladeBasis, heel + toe * (bladeLen * .58f) + new Vector3(0, bladeY, 0));
        LastBlade = heel;
        _lastBladeCenter = heel + toe * (bladeLen * .45f - .02f);
        var bn = new Vector3(-toe.Z, 0, toe.X);
        if (_lastPuckChar is Vector3 lp)
        {
            var toPuck = new Vector3(lp.X - _lastBladeCenter.X, 0, lp.Z - _lastBladeCenter.Z);
            if (toPuck.LengthSquared() > 1e-6f && bn.Dot(toPuck) < 0) bn = -bn;
        }
        else if (bn.Dot(new Vector3(-_bladeSide, 0, -.25f)) < 0) bn = -bn;
        _lastBladeNormal = bn;
    }

    private void PlaceGear()
    {
        Transform3D CharOf(int bone) { var g = _g[bone]; return new Transform3D(_kRot * g.Basis.Orthonormalized() * _restBasisOrthoInv[bone], ToChar(g.Origin)); }
        // gear is modelled in character space at rest: placed by the bone's rotation away from its rest orientation
        _helmet.Transform = CharOf(_head);
        for (int s = 0; s < 2; s++)
        {
            var hand = _g[_hand[s]]; var fore = ToChar(hand.Origin) - ToChar(_g[_lowerArm[s]].Origin);
            var hb = CharOf(_hand[s]);
            if (_goalie || _official) _gloves[s].Transform = new Transform3D(hb.Basis, ToChar(hand.Origin) + fore.Normalized() * .05f);
            else
            {
                var f = fore.Normalized(); var x = _stickDir - f * _stickDir.Dot(f); x = x.LengthSquared() < 1e-6f ? Vector3.Right : x.Normalized();
                _gloves[s].Transform = new Transform3D(new Basis(x, f.Cross(x), f), ToChar(hand.Origin) + f * Fist);
            }
            var foot = CharOf(_foot[s]);
            var ankle = foot.Origin; _blades[s].Transform = new Transform3D(foot.Basis, new Vector3(ankle.X, ankle.Y - Lift - .023f, ankle.Z));
            if (_pads[s] != null)
            {
                var knee = ToChar(_g[_lowerLeg[s]].Origin); var seg = ankle - knee; float l = seg.Length();
                var up = -seg / Math.Max(l, 1e-4f); var fwd = new Vector3(0, 0, 1); fwd = (fwd - up * fwd.Dot(up)).Normalized(); var x = up.Cross(fwd);
                _pads[s].Transform = new Transform3D(new Basis(x, up, fwd), knee + seg * .5f + fwd * .07f).ScaledLocal(new Vector3(1, l + .14f, 1));
            }
        }
        if (_offGear != 0)
        {
            // flat on the ice by his skates, a glove to each side in front, the helmet tipped over behind him
            for (int s = 0; s < 2; s++)
                if ((_offGear & (1 << s)) != 0)
                    _gloves[s].Transform = new Transform3D(new Basis(Vector3.Up, .6f + 1.9f * s) * new Basis(Vector3.Back, Mathf.Pi / 2), new Vector3((s == 0 ? .46f : -.4f) * _offSide, .058f, .42f + .22f * s));
            if ((_offGear & 4) != 0) _helmet.Transform = new Transform3D(new Basis(Vector3.Up, 2.2f * _offSide) * new Basis(Vector3.Right, 1.75f), new Vector3(-.55f * _offSide, .13f, -.4f));
        }
        if (_number != null) { var chest = CharOf(_chest); _number.Transform = new Transform3D(chest.Basis * Yaw(Mathf.Pi), chest.Origin + chest.Basis * new Vector3(0, -.1f, -.21f)); }
    }

    /* ---------------- self-test (smoke) ---------------- */

    private static float LineDistance(Vector3 p, Vector3 a, Vector3 b) { var ab = b - a; float t = Mathf.Clamp((p - a).Dot(ab) / Math.Max(ab.LengthSquared(), 1e-6f), 0, 1); return p.DistanceTo(a + ab * t); }
    /// <summary>The angle at one elbow, degrees (180 = the arm straight).</summary>
    private float Elbow(int s)
    {
        var e = ToChar(_g[_lowerArm[s]].Origin);
        return Mathf.RadToDeg((ToChar(_g[_upperArm[s]].Origin) - e).AngleTo(ToChar(_g[_hand[s]].Origin) - e));
    }
    /// <summary>An official's signals: the arm straight up above his head, a point out to his right, every signal finite, back down after.</summary>
    /// <summary>Seated: the hips down at the seat, the skates on the floor in front, the stick's blade on the floor, both gloves on it.</summary>
    internal string SitTest()
    {
        var act = new Action { Sit = true, Look = .8f };
        for (int i = 0; i < 40; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, act);
        float hips = ToChar(_g[_upperLeg[0]].Origin).Y;
        if (Math.Abs(hips - (SeatHeight + .1f)) > .12f) throw new Exception($"3D sit: hips at {hips:0.00}, not on the seat");
        for (int s = 0; s < 2; s++)
        {
            var ft = ToChar(_g[_foot[s]].Origin);
            if (ft.Y > Lift + .12f || ft.Z < .15f) throw new Exception($"3D sit: skate {s} not on the floor in front ({ft})");
        }
        if (LastBlade.Y > .05f || LastBlade.Z < .4f) throw new Exception($"3D sit: blade not on the floor in front ({LastBlade})");
        var shaftEnd = LastBlade + _stickDir * (_goalie ? GoalieStick : SkaterStick);
        for (int s = 0; s < 2; s++) if (LineDistance(LastGrip[s], LastBlade, shaftEnd) > .1f) throw new Exception($"3D sit: glove {s} off the stick ({LineDistance(LastGrip[s], LastBlade, shaftEnd):0.00})");
        var standUp = new Action { Sit = true, Up = 1 };
        for (int i = 0; i < 90; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, standUp);
        if (ToChar(_g[_upperLeg[0]].Origin).Y < hips + .2f) throw new Exception("3D sit: does not stand up");
        for (int i = 0; i < 90; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, default);
        return "sit ok";
    }
    internal string OfficialTest()
    {
        if (!_official) throw new Exception("3D rig: not an official");
        float sh = ToChar(_restG[_upperArm[1]].Origin).Y;
        Vector3 Run(string g, Vector3? aim = null) { var act = new Action { Gesture = g, GestureT = 1, Aim = aim }; for (int i = 0; i < 30; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, act); return ToChar(_g[_hand[1]].Origin); }
        var up = Run("armUp");
        if (up.Y < sh + .35f) throw new Exception($"3D official: arm not up ({up}, shoulder {sh:0.00})");
        var pt = Run("point", new Vector3(-5, 1.2f, 3));
        if (pt.X > -.3f || pt.Z < .1f) throw new Exception($"3D official: no point to his right ({pt})");
        foreach (var g in new[] { "goal", "trip", "hook", "hold", "slash", "interference", "boarding", "charging", "highstick", "fist", "icing", "washout", "elbow", "head", "behind", "knee", "delay", "separate", "ready", "drop" })
        {
            var h = Run(g); if (!float.IsFinite(h.X + h.Y + h.Z)) throw new Exception($"3D official: signal {g} broke the pose");
        }
        var down = Run("none");
        if (down.Y > sh - .2f) throw new Exception($"3D official: arm stays up ({down})");
        return "official ok";
    }
    /// <summary>The rig's geometry, not its looks: blades on the ice standing and skating, gloves on the stick, a windup, the butterfly.</summary>
    internal string SelfTest()
    {
        float ankleY = Lift + .023f, restHips = ToChar(_restG[_hips].Origin).Y;
        for (int i = 0; i < 40; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false);
        for (int s = 0; s < 2; s++)
        {
            var f = ToChar(_g[_foot[s]].Origin);
            if (Math.Abs(f.Y - ankleY) > .015f) throw new Exception($"3D rig: standing blade {s} off the ice ({f.Y:0.000})");
            if (Math.Abs(Math.Abs(f.X) - (_goalie ? .33f : .18f)) > .03f || Math.Sign(f.X) != (s == 0 ? 1 : -1)) throw new Exception($"3D rig: stance foot {s} at {f}");
        }
        if (_goalie)
        {
            for (int i = 0; i < 70; i++) Update(1 / 60.0, Vector3.Zero, 0, new Vector3(0, 0, 1.5f), 0, false);
            if (_drop < .8f || ToChar(_g[_hips].Origin).Y > restHips - .35f) throw new Exception($"3D rig: no butterfly (drop {_drop:0.00})");
            for (int i = 0; i < 70; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false);
            if (_drop > .2f) throw new Exception("3D rig: goalie stays down");
            // a high shot on the glove side: the glove goes up to it; on the blocker side the blocker does
            int gl = _bladeSide > 0 ? 0 : 1; float gx = gl == 0 ? 1 : -1;
            for (int i = 0; i < 20; i++) Update(1 / 60.0, Vector3.Zero, 0, new Vector3(gx * .55f, 1.2f, .5f), 0, false);
            var gh = ToChar(_g[_hand[gl]].Origin);
            if (gh.Y < 1.0f || gh.X * gx < .3f) throw new Exception($"3D rig: no glove save (glove at {gh})");
            for (int i = 0; i < 90; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false);
            for (int i = 0; i < 20; i++) Update(1 / 60.0, Vector3.Zero, 0, new Vector3(-gx * .6f, 1.0f, .5f), 0, false);
            var bh = ToChar(_g[_hand[1 - gl]].Origin);
            if (bh.Y < .85f || bh.X * gx > -.25f || !float.IsFinite(LastBlade.X + LastBlade.Y + LastBlade.Z)) throw new Exception($"3D rig: no blocker save (blocker at {bh}, blade {LastBlade})");
            for (int i = 0; i < 90; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false);
            if (_save > .05f) throw new Exception("3D rig: goalie keeps the save pose");
            // the puck frozen: caught — the glove up at his chest; covered — down, the glove on the ice in front of him
            for (int i = 0; i < 40; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, new Action { Move = "glove", MoveT = 1 });
            var caught = ToChar(_g[_hand[gl]].Origin);
            if (caught.Y < .75f || caught.Z < .05f) throw new Exception($"3D rig: puck not held in the glove (glove at {caught})");
            for (int i = 0; i < 60; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, new Action { Move = "cover", MoveT = 1 });
            var covered = ToChar(_g[_hand[gl]].Origin);
            // (bent right over it — this rig's arms do not quite reach the ice from the butterfly: the glove well down in front)
            if (covered.Y > Math.Min(.6f, caught.Y - .3f) || covered.Z < .2f || _drop < .7f || !float.IsFinite(LastBlade.X + LastBlade.Y + LastBlade.Z)) throw new Exception($"3D rig: puck not covered (glove at {covered}, drop {_drop:0.00})");
            foreach (var hold in new[] { "clutch", "lie" })
            {
                for (int i = 0; i < 40; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, new Action { Move = hold, MoveT = 1 });
                var h = ToChar(_g[_hand[gl]].Origin);
                if (!float.IsFinite(h.X + h.Y + h.Z + LastBlade.X + LastBlade.Y + LastBlade.Z)) throw new Exception($"3D rig: goalie {hold} broke the pose");
            }
            // out after a loose puck, laid out: the stick and the glove far ahead (in the frame of the figure pitched forward,
            // that is up past his head)
            for (int i = 0; i < 30; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, new Action { Move = "gdown", MoveT = .3f });
            var outGlove = ToChar(_g[_hand[gl]].Origin);
            if (outGlove.Y < 1.5f || LastBlade.Y < 1.6f || !float.IsFinite(outGlove.X + LastBlade.X)) throw new Exception($"3D rig: goalie not laid out (glove {outGlove}, paddle {LastBlade})");
            // playing the puck behind his net: standing, the paddle on it
            var played = new Vector3(.3f, .0125f, 1.2f);
            for (int i = 0; i < 40; i++) Update(1 / 60.0, Vector3.Zero, 0, played, 0, false, new Action { Move = "gplay", MoveT = 1 });
            if (_drop > .3f || LastBlade.DistanceTo(new Vector3(played.X, .02f, played.Z)) > .3f) throw new Exception($"3D rig: goalie not playing the puck (paddle {LastBlade}, drop {_drop:0.00})");
            _act = default;
            for (int i = 0; i < 90; i++) Update(1 / 60.0, Vector3.Zero, 0, null, 0, false);
            if (_drop > .2f) throw new Exception("3D rig: goalie stays down after covering");
            float lean = Mathf.RadToDeg(Mathf.Asin(_stickDir.Y)), reach = LastGrip[1 - (_bladeSide > 0 ? 0 : 1)].DistanceTo(LastBlade);
            if (LastBlade.Z < .85f || lean < 25 || lean > 72) throw new Exception($"3D rig: goalie stick at {lean:0}°, paddle at {LastBlade}");
            if (reach > GoalieStick - .1f) throw new Exception($"3D rig: goalie blocker {reach:0.00} m up a {GoalieStick} m stick");
            return $"goalie ok, legs {_legLen:0.00} m, stick {lean:0}°";
        }
        float minY = 9, maxY = -9;
        for (int i = 0; i < 120; i++)
        {
            Update(1 / 60.0, new Vector3(i * .1f, 0, 0), 0, null, 0, false); // 6 m/s straight ahead
            if (i < 60) continue;
            for (int s = 0; s < 2; s++) { float y = ToChar(_g[_foot[s]].Origin).Y; minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
        }
        if (Speed < 4.5f || Speed > 7.5f) throw new Exception($"3D rig: speed estimate {Speed:0.0} m/s for 6");
        if (minY < ankleY - .015f || maxY > ankleY + .12f || maxY - minY < .02f) throw new Exception($"3D rig: stride blades {minY:0.000}…{maxY:0.000}");
        if (ToChar(_g[_hips].Origin).Y > restHips - .08f) throw new Exception("3D rig: no skating crouch");
        // both fists round the shaft (the middle of the fist, FIST past the wrist), the stick at a skater's angle, the blade on the ice ahead
        for (int s = 0; s < 2; s++)
        {
            var wrist = ToChar(_g[_hand[s]].Origin); var fist = wrist + (wrist - ToChar(_g[_lowerArm[s]].Origin)).Normalized() * Fist;
            float off = LineDistance(fist, LastBlade, LastBlade + _stickDir * SkaterStick);
            if (off > .03f) throw new Exception($"3D rig: glove {s} {off:0.000} m off the shaft (bottom hand free {LowFree:0.00})");
        }
        float bottomElbow = Elbow(_bladeSide > 0 ? 0 : 1);
        if (LowFree <= 0 && bottomElbow > 158) throw new Exception($"3D rig: bottom elbow locked at {bottomElbow:0}° on the stick");
        if (_stickDir.Y > StickRise + .01f || _stickDir.Y < .45f) throw new Exception($"3D rig: stick at {Mathf.RadToDeg(Mathf.Asin(_stickDir.Y)):0}°");
        if (Math.Abs(LastBlade.Y - .018f) > .01f || LastBlade.Z < .6f || Math.Abs(LastBlade.X) < .25f || Math.Sign(LastBlade.X) != _bladeSide) throw new Exception($"3D rig: blade not on the ice ahead on his forehand ({LastBlade})");
        // a hard stop from 6 m/s: the stance turned across, the blades on the ice; over once he has stopped
        {
            // braking at 20 m/s² (6 m/s to a standstill in 0.3 s), still sliding as it digs in
            float x = 11.9f, v = 6, most = 0;
            for (int i = 0; i < 40; i++)
            {
                v = Math.Max(0, v - 20f / 60); x += v / 60;
                Update(1 / 60.0, new Vector3(x, 0, 0), 0, null, 0, false); most = Math.Max(most, _stop);
                // (the stride's swinging blade is lifted until the stop has taken over)
                if (_stop > .9f) for (int s = 0; s < 2; s++) { float y = ToChar(_g[_foot[s]].Origin).Y; if (Math.Abs(y - ankleY) > .03f) throw new Exception($"3D rig: blade {s} off the ice in a stop ({y - ankleY:0.000} m, stop {_stop:0.00})"); }
            }
            if (most < .5f) throw new Exception($"3D rig: no hard stop (stop {most:0.00}, acc {_acc:0.0})");
            for (int i = 0; i < 90; i++) Update(1 / 60.0, new Vector3(x, 0, 0), 0, null, 0, false);
            if (_stop > .1f) throw new Exception($"3D rig: still in a stop standing ({_stop:0.00})");
        }
        for (int i = 0; i < 20; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 1, false);
        if (LastBlade.Y < .45f || LastBlade.Z > .2f) throw new Exception($"3D rig: no windup ({LastBlade})");
        Release(true); for (int i = 0; i < 8; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        if (LastBlade.Z < .8f) throw new Exception($"3D rig: no follow-through ({LastBlade})");
        if (_releaseKind != 3) throw new Exception($"3D rig: a full windup followed through as kind {_releaseKind}, not a slap shot");
        for (int i = 0; i < 60; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        Release(8f); for (int i = 0; i < 8; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        if (_releaseKind != 0 || LastBlade.Y > .5f || LastBlade.Z < .8f) throw new Exception($"3D rig: a pass followed through as kind {_releaseKind} ({LastBlade})");
        // a saucer pass (the puck in the air after): the blade lifted; off the backhand: through across to the other side
        for (int i = 0; i < 60; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        Release(9f, .2f); for (int i = 0; i < 8; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        if (_releaseKind != 5 || LastBlade.Y < .2f || LastBlade.Y > .9f) throw new Exception($"3D rig: a saucer pass followed through as kind {_releaseKind} ({LastBlade})");
        for (int i = 0; i < 60; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        var backhand = new Vector3(-.3f * _bladeSide, .0125f, .8f);
        for (int i = 0; i < 20; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, backhand, 0, false);
        Release(20f); for (int i = 0; i < 10; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        if (_releaseKind != 4 || LastBlade.X * _bladeSide > 0 || LastBlade.Y < .5f) throw new Exception($"3D rig: a backhand followed through as kind {_releaseKind} ({LastBlade})");
        for (int i = 0; i < 60; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        Tip(); for (int i = 0; i < 8; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        if (_releaseKind != 6 || _release <= 0 || LastBlade.Y < .1f || LastBlade.Y > .7f || LastBlade.Z < .8f) throw new Exception($"3D rig: a tip followed through as kind {_releaseKind} ({LastBlade})");
        for (int i = 0; i < 60; i++) Update(1 / 60.0, new Vector3(12, 0, 0), 0, null, 0, false);
        // the match's acts: a poke shoots the blade out, a celebration raises the stick, a block lays it on the ice low
        // down; every stance and move keeps the rig finite
        var here = new Vector3(12, 0, 0);
        Action Hold(Action act, int frames) { for (int i = 0; i < frames; i++) Update(1 / 60.0, here, 0, null, 0, false, act); _act = default; return act; }
        for (int i = 0; i < 60; i++) Update(1 / 60.0, here, 0, null, 0, false);
        float standHips = ToChar(_g[_hips].Origin).Y;
        Hold(new Action { Poke = 1 }, 20);
        if (LastBlade.Z < 1.4f || LastBlade.Y > .05f) throw new Exception($"3D rig: a poke check left the blade at {LastBlade}");
        Hold(new Action { Move = "cel1", MoveT = .5f }, 30);
        if (LastBlade.Y < 1.4f) throw new Exception($"3D rig: a celebration kept the stick down ({LastBlade})");
        // a goal of his team: the stick up; the scorer's free fist pumped up beside his head
        Hold(new Action { Cheer = 1, Pump = 1 }, 40);
        var pumpFist = ToChar(_g[_hand[_bladeSide > 0 ? 0 : 1]].Origin);
        if (LastBlade.Y < 1.2f || pumpFist.Y < 1.15f) throw new Exception($"3D rig: no goal celebration (blade {LastBlade}, free fist {pumpFist})");
        Hold(new Action { Stance = "block", StanceT = 1 }, 30);
        if (LastBlade.Y > .06f || ToChar(_g[_hips].Origin).Y > standHips - .15f) throw new Exception($"3D rig: no block (blade {LastBlade}, hips {ToChar(_g[_hips].Origin).Y - standHips:0.00})");
        foreach (var act in new[]
        {
            new Action { Check = 1 }, new Action { Deke = .55f }, new Action { Deke = -.55f }, new Action { Stagger = 1, Jolt = new Vector3(1, 0, 0), JoltK = 1 },
            new Action { Stance = "oneTimer", StanceT = 1 }, new Action { Stance = "call", StanceT = 1 }, new Action { Stance = "vision", StanceT = 1 },
            new Action { Stance = "hustle", StanceT = 1 }, new Action { Stance = "protect", StanceT = 1 }, new Action { Stance = "board", StanceT = 1 },
            new Action { Stance = "sweep", StanceT = 1 }, new Action { Move = "toe", MoveT = .5f }, new Action { Move = "between", MoveT = .5f },
            new Action { Move = "spin", MoveT = .5f }, new Action { Move = "pin", MoveT = .5f }, new Action { Move = "lift", MoveT = .5f }, new Action { Move = "push", MoveT = .5f },
            new Action { Move = "fHead", MoveT = .5f }, new Action { Move = "fElbow", MoveT = .5f }, new Action { Move = "fKnee", MoveT = .5f }, new Action { Move = "fHigh", MoveT = .5f },
            new Action { Move = "fHook", MoveT = .5f }, new Action { Move = "fHold", MoveT = .5f }, new Action { Move = "fCross", MoveT = .5f }, new Action { Move = "fRough", MoveT = .5f },
            new Action { Move = "fBoard", MoveT = .5f }, new Action { Move = "kick", MoveT = .5f }, new Action { Move = "dive", MoveT = .5f, Fall = 1, FallKind = "front" },
            new Action { Fall = 1, FallKind = "front" }, new Action { Fall = 1, FallKind = "back" }, new Action { Fall = 1, FallKind = "side", FallSide = -1 },
        })
        {
            Hold(act, 20);
            bool finite = float.IsFinite(LastBlade.X + LastBlade.Y + LastBlade.Z);
            for (int s = 0; s < 2; s++) { var h = ToChar(_g[_hand[s]].Origin); finite &= float.IsFinite(h.X + h.Y + h.Z) && h.Length() < 3; }
            if (!finite) throw new Exception($"3D rig: {act.Stance ?? act.Move ?? "an act"} broke the pose (blade {LastBlade})");
        }
        // a slash raised before the chop, a trip swept along the ice, a fight with the stick dropped and the right fist up
        Hold(new Action { Move = "fSlash", MoveT = .3f }, 20);
        if (LastBlade.Y < .7f) throw new Exception($"3D rig: a slash kept the stick down ({LastBlade})");
        Hold(new Action { Move = "fTrip", MoveT = .5f }, 20);
        if (LastBlade.Y > .15f) throw new Exception($"3D rig: a trip lifted the blade ({LastBlade})");
        Hold(new Action { Move = "fight", MoveT = .5f }, 20);
        var punch = ToChar(_g[_hand[1]].Origin);
        if (_stick.Visible || punch.Y < 1.0f || !float.IsFinite(punch.X + punch.Y + punch.Z)) throw new Exception($"3D rig: no fight (stick shown {_stick.Visible}, right punch {punch})");
        // the choreographed fight (FightMotion): the winner's last punch out at the other man's head, the stick on the ice
        {
            var fWin = FightMotion.PlanFor("h:1", "a:2", true); var fLose = FightMotion.PlanFor("a:2", "h:1", false);
            float fT = fWin.Punches[^1].T; int fIdx = fWin.Righty ? 1 : 0;
            Hold(new Action { Move = "fight", MoveT = fT / FightMotion.Dur, Fight = FightMotion.PoseAt(fWin, fLose, fT, true), FoeAhead = 1 }, 30);
            var fHand = ToChar(_g[_hand[fIdx]].Origin);
            if (!_stick.Visible || LastBlade.Y > .05f || fHand.Y < 1.0f || fHand.Z < .3f || !float.IsFinite(fHand.X + fHand.Y + fHand.Z))
                throw new Exception($"3D rig: no choreographed punch (fist {fHand}, stick at {LastBlade})");
            if ((_offGear & 3) == 0 || ((_offGear & 1) != 0 && _gloves[0].Position.Y > .15f) || ((_offGear & 2) != 0 && _gloves[1].Position.Y > .15f))
                throw new Exception($"3D rig: the gloves are not on the ice in the fight (off {_offGear}, {_gloves[0].Position}, {_gloves[1].Position})");
            Hold(new Action { Move = "fight", MoveT = (fT + .06f) / FightMotion.Dur, Fight = FightMotion.PoseAt(fLose, fWin, fT + .06f, false), FoeAhead = 1 }, 5);
            if (!float.IsFinite(ToChar(_g[_head].Origin).Y)) throw new Exception("3D rig: a punch landing broke the head");
        }
        Hold(new Action { Move = "kick", MoveT = .5f }, 20);
        if (ToChar(_g[_foot[1]].Origin).Z < .25f) throw new Exception($"3D rig: a kick left the skate at {ToChar(_g[_foot[1]].Origin)}");
        for (int i = 0; i < 30; i++) Update(1 / 60.0, here, 0, null, 0, false);
        if (!_stick.Visible) throw new Exception("3D rig: the stick stayed hidden after a fight");
        // the gait: an explosive start from standing, a shuffle to his left (the skates never crossing), crossovers
        // through a left turn at speed
        var go = new Vector3(30, 0, 0); float vNow = 0, burstPeak = 0, shufPeak = 0, crossPeak = 0;
        for (int i = 0; i < 60; i++) Update(1 / 60.0, go, 0, null, 0, false);
        for (int i = 0; i < 36; i++) { vNow += 6f / 60; go.X += vNow / 60; Update(1 / 60.0, go, 0, null, 0, false); burstPeak = Math.Max(burstPeak, _burst); }
        for (int i = 0; i < 90; i++) Update(1 / 60.0, go, 0, null, 0, false);
        for (int i = 0; i < 60; i++)
        {
            go.Z -= 2f / 60; Update(1 / 60.0, go, 0, null, 0, false); shufPeak = Math.Max(shufPeak, _shuffle);
            float lx = ToChar(_g[_foot[0]].Origin).X, rx = ToChar(_g[_foot[1]].Origin).X;
            if (_shuffle > .5f && lx < rx + .1f) throw new Exception($"3D rig: the skates crossed in a shuffle ({lx:0.00} / {rx:0.00})");
        }
        for (int i = 0; i < 90; i++) Update(1 / 60.0, go, 0, null, 0, false);
        float turnH = 0;
        for (int i = 0; i < 90; i++) { turnH += 1.4f / 60; go += new Vector3(Mathf.Cos(turnH), 0, -Mathf.Sin(turnH)) * 5f / 60; Update(1 / 60.0, go, turnH, null, 0, false); crossPeak = Math.Max(crossPeak, _cross); }
        if (burstPeak < .4f || shufPeak < .4f || crossPeak < .3f || !float.IsFinite(LastBlade.X + LastBlade.Y + LastBlade.Z))
            throw new Exception($"3D rig: the gait missed a start {burstPeak:0.00}, a shuffle {shufPeak:0.00} or crossovers {crossPeak:0.00}");
        for (int i = 0; i < 90; i++) Update(1 / 60.0, go, turnH, null, 0, false);
        // flying straight at 8.5 m/s without the puck: the bottom hand off the stick; with the puck on the blade: both on it
        float flying = 0;
        for (int i = 0; i < 150; i++) { go.X += 8.5f / 60; Update(1 / 60.0, go, 0, null, 0, false); if (i > 110) flying = Math.Max(flying, LowFree); }
        for (int i = 0; i < 60; i++) { go.X += 8.5f / 60; Update(1 / 60.0, go, 0, new Vector3(.3f * _bladeSide, .0125f, .95f), 0, false); }
        if (flying < .5f || _oneHand > .3f) throw new Exception($"3D rig: one hand off at top speed {flying:0.00}, still off with the puck {_oneHand:0.00}");
        for (int i = 0; i < 120; i++) Update(1 / 60.0, go, 0, null, 0, false);
        return $"skater ok, legs {_legLen:0.00} m, reach {_armReach:0.00} m, stride {minY:0.000}…{maxY:0.000}, bottom elbow {bottomElbow:0}°";
    }

    /* ---------------- kit material ---------------- */

    private static Shader? _kitShader;
    private static ArrayMesh? _visorMesh, _goalieFacePortMesh, _goalieCageMesh;
    private static readonly Dictionary<string, Material> _materials = new();
    private static readonly StandardMaterial3D _mergedGearMat = new()
    {
        VertexColorUseAsAlbedo = true,
        VertexColorIsSrgb = true,
        Roughness = .48f,
        Metallic = .08f,
    };
    /// <summary>
    /// Collapses opaque matte/satin primitive child meshes under a rigid gear bone node into one vertex-colored
    /// ArrayMesh (preserving transparent visors and shiny metallic steel blades/cages separately). Cuts ~600 draw calls/frame.
    /// </summary>
    private static void MergeGroup(Node3D group)
    {
        var batch = new List<(MeshInstance3D Mi, Color Col)>();
        foreach (var child in group.GetChildren())
        {
            if (child is not MeshInstance3D mi || mi.Mesh == null || mi.Mesh.GetSurfaceCount() != 1) continue;
            if (mi.MaterialOverride is not StandardMaterial3D std) continue;
            if (std.Transparency != BaseMaterial3D.TransparencyEnum.Disabled || std.Metallic > .5f) continue;
            batch.Add((mi, std.AlbedoColor));
        }
        if (batch.Count < 2) return;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        bool any = false;
        foreach (var (mi, col) in batch)
        {
            var arr = mi.Mesh.SurfaceGetArrays(0);
            if (arr.Count <= (int)Mesh.ArrayType.Vertex || arr[(int)Mesh.ArrayType.Vertex].VariantType != Variant.Type.PackedVector3Array) continue;
            var verts = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if (verts.Length == 0) continue;
            bool hasN = arr.Count > (int)Mesh.ArrayType.Normal && arr[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.PackedVector3Array;
            var norms = hasN ? arr[(int)Mesh.ArrayType.Normal].AsVector3Array() : Array.Empty<Vector3>();
            bool hasI = arr.Count > (int)Mesh.ArrayType.Index && arr[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.PackedInt32Array;
            var idx = hasI ? arr[(int)Mesh.ArrayType.Index].AsInt32Array() : Array.Empty<int>();
            var xf = mi.Transform;
            var nBasis = xf.Basis.Inverse().Transposed();
            st.SetColor(col);
            void Emit(int k)
            {
                if (hasN && k < norms.Length)
                {
                    var n = nBasis * norms[k];
                    if (n.LengthSquared() > 1e-8f) st.SetNormal(n.Normalized());
                }
                st.AddVertex(xf * verts[k]);
            }
            if (idx.Length > 0) foreach (int k in idx) Emit(k);
            else for (int k = 0; k < verts.Length; k++) Emit(k);
            any = true;
        }
        if (!any) return;
        var merged = st.Commit();
        foreach (var (mi, _) in batch) { group.RemoveChild(mi); mi.Free(); }
        group.AddChild(new MeshInstance3D { Mesh = merged, MaterialOverride = _mergedGearMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    private static Material Glossy(Color c, float rough, float metallic = 0, float clearcoat = 0, bool transparent = false)
    {
        string key = $"g{c.ToHtml()}{rough:0.##}{metallic:0.##}{clearcoat:0.##}{(transparent ? 1 : 0)}";
        if (_materials.TryGetValue(key, out var m)) return m;
        var mat = new StandardMaterial3D
        {
            AlbedoColor = c, Roughness = rough, Metallic = metallic,
            ClearcoatEnabled = clearcoat > 0 && !OS.HasFeature("mobile"), Clearcoat = clearcoat, ClearcoatRoughness = Math.Max(.08f, rough * .65f),
            Transparency = transparent || c.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
            CullMode = transparent ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back,
        };
        return _materials[key] = mat;
    }
    /// <summary>Curved polycarbonate visor arc shared by all skaters.</summary>
    private static ArrayMesh VisorMesh()
    {
        if (_visorMesh != null) return _visorMesh;
        const int seg = 14; const float r = .128f, halfH = .022f, span = 1.00f;
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var idx = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float t = i / (float)seg, a = (t - .5f) * 2 * span;
            float taper = 1f - .34f * MathF.Pow(MathF.Abs(t - .5f) * 2, 1.8f);
            float sx = MathF.Sin(a), sz = MathF.Cos(a);
            var n = new Vector3(sx, 0, sz);
            verts.Add(new Vector3(sx * r, halfH, sz * r));
            verts.Add(new Vector3(sx * r * 1.03f, halfH - halfH * 2 * taper, sz * r * 1.03f));
            norms.Add(n); norms.Add(n);
            if (i > 0) { int k = i * 2; idx.AddRange(new[] { k - 2, k - 1, k, k - 1, k + 1, k }); }
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = verts.ToArray(); arr[(int)Mesh.ArrayType.Normal] = norms.ToArray(); arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        _visorMesh = new ArrayMesh(); _visorMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        return _visorMesh;
    }
    /// <summary>Dark concave liner inside the goalie mask eye port so the steel cage reads with depth.</summary>
    private static ArrayMesh GoalieFacePortMesh()
    {
        if (_goalieFacePortMesh != null) return _goalieFacePortMesh;
        const int seg = 12; const float r = .120f, top = .052f, bot = -.048f, span = .88f;
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var idx = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float t = i / (float)seg, a = (t - .5f) * 2 * span;
            float sx = MathF.Sin(a), sz = MathF.Cos(a);
            float arch = 1f - .28f * MathF.Pow(MathF.Abs(t - .5f) * 2, 2f);
            var n = new Vector3(sx, 0, sz);
            verts.Add(new Vector3(sx * r, top * arch, sz * r));
            verts.Add(new Vector3(sx * r * .92f, bot * arch, sz * r * .96f));
            norms.Add(n); norms.Add(n);
            if (i > 0) { int k = i * 2; idx.AddRange(new[] { k - 2, k - 1, k, k - 1, k + 1, k }); }
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = verts.ToArray(); arr[(int)Mesh.ArrayType.Normal] = norms.ToArray(); arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        _goalieFacePortMesh = new ArrayMesh(); _goalieFacePortMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        return _goalieFacePortMesh;
    }
    /// <summary>Single batched curved steel wire cage mesh shared by all goalies.</summary>
    private static ArrayMesh GoalieCageMesh()
    {
        if (_goalieCageMesh != null) return _goalieCageMesh;
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var idx = new List<int>();
        void AddWire(Vector3[] pts, float radius)
        {
            const int sides = 5;
            int baseIdx = verts.Count;
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 tangent = i == 0 ? (pts[1] - pts[0]).Normalized()
                    : i == pts.Length - 1 ? (pts[i] - pts[i - 1]).Normalized()
                    : (pts[i + 1] - pts[i - 1]).Normalized();
                Vector3 refUp = Math.Abs(tangent.Y) > .9f ? Vector3.Right : Vector3.Up;
                Vector3 u = tangent.Cross(refUp).Normalized();
                Vector3 v = tangent.Cross(u).Normalized();
                for (int s = 0; s < sides; s++)
                {
                    float ang = s / (float)sides * MathF.Tau;
                    var n = u * MathF.Cos(ang) + v * MathF.Sin(ang);
                    verts.Add(pts[i] + n * radius);
                    norms.Add(n);
                }
            }
            for (int i = 0; i < pts.Length - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int sn = (s + 1) % sides;
                    int a = baseIdx + i * sides + s, b = baseIdx + i * sides + sn;
                    int c = baseIdx + (i + 1) * sides + s, d = baseIdx + (i + 1) * sides + sn;
                    idx.AddRange(new[] { a, b, c, b, d, c });
                }
        }
        const int hSeg = 10;
        foreach (var (hy, bulge, span) in new[] { (.046f, .134f, .86f), (.016f, .146f, .84f), (-.014f, .144f, .80f), (-.044f, .132f, .70f) })
        {
            var pts = new Vector3[hSeg + 1];
            for (int i = 0; i <= hSeg; i++)
            {
                float a = (i / (float)hSeg - .5f) * 2 * span;
                pts[i] = new Vector3(MathF.Sin(a) * bulge * .92f, hy, MathF.Cos(a) * bulge);
            }
            AddWire(pts, .0036f);
        }
        const int vSeg = 6;
        foreach (float a in new[] { -.62f, -.30f, 0f, .30f, .62f })
        {
            var pts = new Vector3[vSeg + 1];
            for (int i = 0; i <= vSeg; i++)
            {
                float t = i / (float)vSeg;
                float hy = Mathf.Lerp(-.046f, .048f, t);
                float bulge = .132f + .018f * MathF.Sin(t * MathF.PI);
                pts[i] = new Vector3(MathF.Sin(a) * bulge * .92f, hy, MathF.Cos(a) * bulge);
            }
            AddWire(pts, .0034f);
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = verts.ToArray(); arr[(int)Mesh.ArrayType.Normal] = norms.ToArray(); arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        _goalieCageMesh = new ArrayMesh(); _goalieCageMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        return _goalieCageMesh;
    }
    /// <summary>Port of kitMaterial (playerModel.ts): kind 0 jersey, 1 socks, 2 pants, 3 referee, 4 linesman; bands from rest |x| and y.</summary>
    internal static Material KitMaterial(int kind, Color baseColor, Color trim, Color trim2)
    {
        string key = $"k{kind}{baseColor.ToHtml()}{trim.ToHtml()}{trim2.ToHtml()}"; if (_materials.TryGetValue(key, out var cached)) return cached;
        _kitShader ??= new Shader { Code = KitShaderCode };
        var m = new ShaderMaterial { Shader = _kitShader };
        m.SetShaderParameter("base_color", baseColor); m.SetShaderParameter("trim", trim); m.SetShaderParameter("trim2", trim2);
        m.SetShaderParameter("kind", kind); m.SetShaderParameter("roughness_value", kind == 2 ? .72f : .80f);
        return _materials[key] = m;
    }
    internal const string KitShaderCode = @"shader_type spatial;
render_mode cull_back;
uniform vec3 base_color : source_color;
uniform vec3 trim : source_color;
uniform vec3 trim2 : source_color;
uniform int kind = 0;
uniform float roughness_value = 0.80;
uniform bool srgb_colors = false;
varying vec2 rest;
float band(float v, float a, float b) { return step(a, v) * step(v, b); }
vec3 to_linear(vec3 c) { return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c)); }
void vertex() {
	vec3 c = COLOR.rgb;
	if (srgb_colors) c = to_linear(c);
	rest = vec2(c.r, c.g * 2.0);
}
void fragment() {
	vec3 col = base_color;
	float ax = abs(rest.x), y = rest.y;
	if (kind > 2) {
		float st = step(0.5, fract(ax * 9.0 + 0.25)) * step(ax, 0.3) + step(0.5, fract(y * 9.0)) * step(0.3, ax);
		col = mix(col, trim, clamp(st + step(1.46, y) * step(ax, 0.29) * step(0.03, ax), 0.0, 1.0));
		if (kind < 4) col = mix(col, trim2, band(ax, 0.3, 0.36));
	} else if (kind == 0) {
		// crisp jersey waist/hem, sleeve stripes, shoulder yoke accent & V-collar trim
		float hem = band(y, 1.045, 1.072) * step(ax, 0.305);
		float t1 = band(y, 1.072, 1.118) * step(ax, 0.305) + band(ax, 0.432, 0.482) + step(1.472, y) * step(ax, 0.295) * step(0.035, ax);
		float t2 = band(y, 1.126, 1.150) * step(ax, 0.305) + band(ax, 0.494, 0.514);
		float collar = band(y, 1.448, 1.474) * step(ax, 0.088);
		col = mix(col, trim2, clamp(hem + collar, 0.0, 1.0));
		col = mix(col, trim, clamp(t1, 0.0, 1.0));
		col = mix(col, trim2, clamp(t2, 0.0, 1.0));
		// subtle vertical chest seam & shoulder depth darkening
		col *= 1.0 - 0.06 * smoothstep(1.09, 1.02, y) * step(ax, 0.30);
	} else if (kind == 1) {
		col = mix(mix(col, trim, band(y, 0.335, 0.40)), trim2, band(y, 0.415, 0.448));
	} else {
		col = mix(col, trim, clamp(band(y, 0.642, 0.678) + band(ax, 0.172, 0.202) * step(0.7, y), 0.0, 1.0));
	}
	if (kind < 3) {
		float folds = sin(y * 95.0 + sin(ax * 24.0) * 2.0) * sin(ax * 38.0 + y * 19.0);
		float weave = sin(y * 280.0) * sin(ax * 280.0) * 0.012;
		col *= 0.97 + 0.025 * folds + weave;
	}
	ALBEDO = col;
	ROUGHNESS = roughness_value;
	RIM = 0.26;
	RIM_TINT = 0.45;
}
";
}
