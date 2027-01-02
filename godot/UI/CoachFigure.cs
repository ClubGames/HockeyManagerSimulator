using System;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// A coach behind the bench who is alive (coachRig.ts): a little low-poly man in a suit made of a few jointed pieces
/// (legs, the body, the head, the upper and lower arms, a line card) posed every frame — no skinning.
///
/// He follows the play with his eyes and turns his shoulders with it, shifts his weight, breathes; now and then he
/// points at the ice, explains something to the bench with his hand, looks down the bench, puts his hands on his hips
/// or his chin in his hand. A goal for his team: a fist pump, then clapping; against: hands on the hips or on the back
/// of the head, the head down. At a whistle he leans over to his players.
///
/// Coach-local space: feet at the origin (on the bench floor), facing +z (the ice), metres.
/// </summary>
internal sealed partial class CoachFigure : Node3D
{
    internal enum Pose { Cross, Clip, Hands, Point }
    internal enum Mood { Play, Stop, GoalFor, GoalAgainst }

    private const float LU = .29f, LF = .27f, Hip = .95f, Shoulder = .66f, NeckY = .78f;
    private static readonly string[] Suits = { "#1d222b", "#2a2f3a", "#23272f" }, Skins = { "#e3b796", "#d6a585", "#c48f6c", "#ebc3a4" }, Hairs = { "#3b2a20", "#8f8f8f", "#1c1c1c", "#6b4a2e", "#c9c2b8" };

    private readonly Node3D _body = new(), _head = new();
    private readonly Node3D[] _legs = { new(), new() }, _upper = { new(), new() }, _fore = { new(), new() };
    private Node3D? _card;
    private readonly Vector3[] _hands = new Vector3[2];
    private readonly float[] _elbowOut = { 1, 1 };
    private float _lean, _twist, _nod, _turn, _sway;
    private string _gesture = "none"; private float _gestureEnd;
    private bool _scheduleValid; private float _scheduleAt, _scheduleEnd; private string _scheduleGesture = "none";
    private bool _ready;
    internal Pose Kind { get; private set; }
    internal bool Head { get; private set; }
    internal float Seed { get; private set; }

    public CoachFigure() { }

    internal static CoachFigure Make(Pose pose, bool head, int seed, Color tie)
    {
        var c = new CoachFigure { Kind = pose, Head = head, Seed = seed, Name = "Coach" + seed };
        c.Build(Color.FromHtml(Suits[seed % Suits.Length]), tie, Color.FromHtml(Skins[seed % Skins.Length]), Color.FromHtml(Hairs[(seed * 7 + 3) % Hairs.Length]));
        return c;
    }

    /* ---- low-poly parts (benchParts.ts) ---- */
    private static void Box(Node3D to, Color c, float sx, float sy, float sz, Vector3 at) => to.AddChild(Rink3DView.Mesh(new BoxMesh { Size = new Vector3(sx, sy, sz) }, c, at));
    private static void Ball(Node3D to, Color c, float r, Vector3 at, Vector3? scale = null)
    {
        var m = Rink3DView.Mesh(new SphereMesh { Radius = r, Height = 2 * r, RadialSegments = 10, Rings = 6 }, c, at); m.Scale = scale ?? Vector3.One; to.AddChild(m);
    }
    private static void Cyl(Node3D to, Color c, float rt, float rb, float h, Vector3 at, Vector3? scale = null)
    {
        var m = Rink3DView.Mesh(new CylinderMesh { TopRadius = rt, BottomRadius = rb, Height = h, RadialSegments = 10 }, c, at); m.Scale = scale ?? Vector3.One; to.AddChild(m);
    }
    /// <summary>A round limb from a to b (radius r at a, rb at b).</summary>
    private static void Limb(Node3D to, Color c, float r, Vector3 a, Vector3 b, float rb)
    {
        var d = b - a; float len = d.Length(); if (len < 1e-4f) return;
        var m = Rink3DView.Mesh(new CylinderMesh { TopRadius = rb, BottomRadius = r, Height = len, RadialSegments = 7 }, c, Vector3.Zero);
        m.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, d / len)), (a + b) / 2); to.AddChild(m);
    }

    private void Build(Color suit, Color tie, Color skin, Color hair)
    {
        var shoe = Color.FromHtml("#0e1013");
        for (int i = 0; i < 2; i++)
        {
            float s = i == 1 ? 1 : -1; var g = _legs[i];
            g.Position = new Vector3(s * .1f, Hip, 0); AddChild(g);
            Limb(g, suit, .072f, Vector3.Zero, new Vector3(s * .005f, -Hip + .08f, 0), .068f);
            Box(g, shoe, .11f, .07f, .27f, new Vector3(s * .005f, -Hip + .035f, .04f));
        }
        _body.Position = new Vector3(0, Hip, 0); AddChild(_body);
        Box(_body, suit, .37f, .2f, .23f, new Vector3(0, .04f, 0));
        Cyl(_body, suit, .215f, .18f, .62f, new Vector3(0, .43f, 0), new Vector3(1, 1, .64f));
        Box(_body, Color.FromHtml("#eef1f4"), .11f, .22f, .02f, new Vector3(0, .6f, .128f));
        Box(_body, tie, .045f, .3f, .016f, new Vector3(0, .51f, .138f));
        foreach (float s in new[] { -1f, 1f }) Ball(_body, suit, .1f, new Vector3(s * .2f, .67f, 0), new Vector3(1, .85f, 1));
        Cyl(_body, skin, .048f, .055f, .1f, new Vector3(0, .76f, 0));
        _head.Position = new Vector3(0, NeckY, 0); _body.AddChild(_head);
        Ball(_head, skin, .108f, new Vector3(0, .1f, .005f), new Vector3(1, 1.12f, 1.05f));
        Box(_head, skin, .035f, .05f, .04f, new Vector3(0, .08f, .115f));
        Ball(_head, hair, .113f, new Vector3(0, .145f, -.025f), new Vector3(1.02f, .78f, 1.02f));
        for (int i = 0; i < 2; i++)
        {
            AddChild(_upper[i]); Limb(_upper[i], suit, .056f, Vector3.Zero, new Vector3(0, -LU, 0), .05f);
            AddChild(_fore[i]); Limb(_fore[i], suit, .05f, Vector3.Zero, new Vector3(0, -LF, 0), .045f); Ball(_fore[i], skin, .045f, new Vector3(0, -LF - .02f, 0));
        }
        if (Kind == Pose.Clip)
        {
            _card = new Node3D(); AddChild(_card);
            Box(_card, Color.FromHtml("#6b4e2e"), .25f, .34f, .015f, Vector3.Zero);
            Box(_card, Color.FromHtml("#f4f6f8"), .21f, .27f, .004f, new Vector3(0, .005f, .008f));
        }
        var b = Base(0); _hands[0] = b.L; _hands[1] = b.R;
        Place(0, b.L, b.R, false, 0);
    }

    /// <summary>His own resting hands (left, right) for his pose.</summary>
    private (Vector3 L, Vector3 R) Base(float t)
    {
        float br = MathF.Sin(t * 1.3f + Seed) * .006f;
        return Kind switch
        {
            Pose.Cross => (new(.12f, 1.33f + br, .17f), new(-.12f, 1.3f + br, .18f)),
            Pose.Clip => (new(-.15f, 1.22f + br, .3f), new(.24f, 1.1f, .08f)),
            Pose.Point => (new(-.16f, 1.06f, -.15f), new(.16f, 1.06f, -.15f)),
            _ => (new(-.14f, 1.08f, -.16f), new(.14f, 1.08f, -.16f)),
        };
    }

    /// <summary>Deterministic gesture schedule for absolute-time playback.  Live playback keeps its incremental
    /// schedule below; a snapped frame evaluates the same schedule instead of inheriting a prior seek.  The current
    /// interval is cached so long replays do not rescan their entire history on every drawn frame.</summary>
    private string GestureAt(float t, out float end)
    {
        if (t < 0 || !float.IsFinite(t)) { _scheduleValid = false; end = 0; return "none"; }
        if (!_scheduleValid || t < _scheduleAt)
        {
            _scheduleValid = true; _scheduleAt = 0; _scheduleEnd = 0; _scheduleGesture = "none";
        }
        string[] pool = { "none", "none", "point", "talk", "hips", "bench", "chin" };
        while (t >= _scheduleEnd)
        {
            float at = _scheduleEnd;
            float r = Frac(MathF.Sin((at + Seed) * 12.9898f) * 43758.5453f);
            _scheduleGesture = _scheduleGesture == "none" ? pool[Math.Min(pool.Length - 1, (int)(r * pool.Length))] : "none";
            var (a, b) = _scheduleGesture switch { "point" => (1.2f, 2.2f), "talk" => (1.8f, 3.2f), "hips" => (2.5f, 5f), "bench" => (1.2f, 2.2f), "chin" => (2f, 4f), _ => (3f, 7f) };
            _scheduleAt = at;
            _scheduleEnd = at + a + (b - a) * Frac(r * 7.13f);
            if (_scheduleEnd <= at) _scheduleEnd = at + .001f; // float precision guard at very large times
        }
        end = _scheduleEnd;
        return _scheduleGesture;
    }

    /// <param name="t">Real seconds (the idle life).</param>
    /// <param name="puck">The puck, coach-local (x, z toward the ice).</param>
    /// <param name="moodT">Seconds since the mood began (a goal, the whistle).</param>
    /// <param name="excite">0…1 how dangerous the play is (he leans in).</param>
    internal void Update(float t, float dt, Vector2 puck, Mood mood, float moodT, float excite, bool snap = false)
    {
        // Driven replays supply absolute clip time; snap to that pose instead of integrating a second
        // spring clock (which would make a paused frame depend on how it was reached).
        float k = snap || !_ready ? 1 : 1 - MathF.Exp(-Math.Max(0, dt) * 7); _ready = true;
        float look = MathF.Atan2(puck.X, Math.Max(.3f, puck.Y));
        var (hl, hr) = Base(t);
        float lean = excite * .1f, twist = Math.Clamp(look * .3f, -.35f, .35f), turn = Math.Clamp(look - twist, -1, 1), nod = .12f;
        float eL = 1, eR = 1; bool odd = Seed % 2 < 1;
        if (mood == Mood.GoalFor && moodT < 6)
        {
            float u = moodT;
            if (u < 2.2f && (Head || odd))
            {
                // a fist pump: the right arm up, twice
                float up = Math.Abs(MathF.Sin(u * 3.2f));
                hr = new(.3f, 1.6f + .5f * up, .2f);
                if (Kind != Pose.Clip) hl = new(-.22f, 1.25f, .25f);
            }
            else
            {
                // clapping
                float cl = Math.Abs(MathF.Sin(u * 7 + Seed));
                hl = new(-.04f - .1f * cl, 1.36f, .32f); hr = new(.04f + .1f * cl, 1.36f, .32f);
                if (Kind == Pose.Clip) hl = new(-.15f, 1.22f, .3f);
            }
            lean = -.04f; nod = -.1f; turn *= .3f;
        }
        else if (mood == Mood.GoalAgainst && moodT < 6)
        {
            // hands on the hips (or one on the back of the head), the head down, then a look at the bench
            if (Head || Kind == Pose.Point) { hl = new(-.27f, 1.0f, .02f); hr = new(.27f, 1.0f, .02f); eL = eR = 1.6f; }
            else { hr = new(.08f, 1.92f, -.06f); eR = 1.4f; }
            nod = moodT < 2.5f ? .45f : .2f; turn = moodT < 2.5f ? 0 : -.6f * MathF.Sin(Seed); twist *= .2f; lean = .06f;
        }
        else if (mood == Mood.Stop)
        {
            // the whistle: a word for the players in front of him (he leans over the bench, a hand explains)
            lean = .22f; nod = .38f; turn = Math.Clamp(look * .3f, -.4f, .4f);
            float g = MathF.Sin(t * 3.4f + Seed);
            if (moodT > .6f && moodT < 4.5f && (Head || Kind == Pose.Point)) hr = new(.16f + g * .07f, 1.28f + g * .03f, .36f);
        }
        else
        {
            // play: gestures now and then.  Snapped frames use the pure absolute-time schedule;
            // live frames retain the incremental schedule and its natural frame-rate behaviour.
            string gesture;
            if (snap)
            {
                gesture = GestureAt(t, out float end);
                // Keep the handoff to live playback coherent without letting that state affect this pose.
                _gesture = gesture; _gestureEnd = end;
            }
            else
            {
                // Live incremental gestures are a different clock; never reuse a snapped schedule across the handoff.
                _scheduleValid = false;
                if (t >= _gestureEnd)
                {
                    float r = Frac(MathF.Sin((t + Seed) * 12.9898f) * 43758.5453f);
                    string[] pool = { "none", "none", "point", "talk", "hips", "bench", "chin" };
                    _gesture = _gesture != "none" ? "none" : pool[Math.Min(pool.Length - 1, (int)(r * pool.Length))];
                    var (a, b) = _gesture switch { "point" => (1.2f, 2.2f), "talk" => (1.8f, 3.2f), "hips" => (2.5f, 5f), "bench" => (1.2f, 2.2f), "chin" => (2f, 4f), _ => (3f, 7f) };
                    _gestureEnd = t + a + (b - a) * Frac(r * 7.13f);
                }
                gesture = _gesture;
            }
            switch (gesture)
            {
                case "point":
                {
                    // at the play: the right arm out toward the puck
                    float d = puck.Length(); if (d < 1e-4f) d = 1;
                    hr = new(.22f + puck.X / d * .5f, 1.5f, Math.Max(.15f, puck.Y / d * .5f)); twist = Math.Clamp(look * .45f, -.45f, .45f);
                    break;
                }
                case "talk":
                {
                    float w = MathF.Sin(t * 3.1f + Seed), w2 = MathF.Sin(t * 1.7f);
                    hr = new(.16f + .06f * w, 1.3f + .04f * w2, .34f);
                    if (Kind != Pose.Clip && Kind != Pose.Cross) hl = new(-.14f - .04f * w2, 1.25f, .3f);
                    nod = .25f; turn = (odd ? 1 : -1) * .7f; break;
                }
                case "hips" when Kind != Pose.Clip: hl = new(-.27f, 1.0f, .02f); hr = new(.27f, 1.0f, .02f); eL = eR = 1.6f; break;
                case "bench": turn = (odd ? 1 : -1) * 1.0f; nod = .3f; lean = .12f; break;
                case "chin": hr = new(.03f, 1.74f, .1f); eR = .6f; if (Kind == Pose.Cross) hl = new(.1f, 1.36f, .15f); break;
            }
        }
        if (snap)
        {
            // Absolute-time playback must not depend on the preceding frame's springs.
            _hands[0] = hl; _hands[1] = hr; _elbowOut[0] = eL; _elbowOut[1] = eR;
            _lean = lean; _twist = twist; _nod = nod; _turn = turn;
        }
        else
        {
            _hands[0] = _hands[0].Lerp(hl, k); _hands[1] = _hands[1].Lerp(hr, k);
            _elbowOut[0] += (eL - _elbowOut[0]) * k; _elbowOut[1] += (eR - _elbowOut[1]) * k;
            _lean += (lean - _lean) * k * .6f; _twist += (twist - _twist) * k * .5f; _nod += (nod - _nod) * k * .6f; _turn += (turn - _turn) * k * .45f;
        }
        _sway = MathF.Sin(t * .37f + Seed) * .018f;
        Place(t, _hands[0], _hands[1], true, 0);
    }

    /// <summary>Restore the same initial springs and gesture schedule used when the coach was built.</summary>
    internal void ResetMotion()
    {
        _lean = _twist = _nod = _turn = 0; _sway = 0;
        _gesture = "none"; _gestureEnd = 0; _scheduleValid = false; _ready = false;
        _elbowOut[0] = _elbowOut[1] = 1;
        var b = Base(0); _hands[0] = b.L; _hands[1] = b.R;
        Place(0, _hands[0], _hands[1], false, 0);
    }

    private void Place(float t, Vector3 handL, Vector3 handR, bool live, float unused)
    {
        float breath = live ? MathF.Sin(t * 1.3f + Seed) * .008f : 0;
        _body.Transform = new Transform3D(Basis.FromEuler(new Vector3(_lean + breath, _twist, -_sway * .6f)), new Vector3(_sway, Hip, 0));
        _head.Transform = new Transform3D(Basis.FromEuler(new Vector3(_nod - _lean * .6f, _turn, 0)), new Vector3(0, NeckY, 0));
        for (int i = 0; i < 2; i++)
            _legs[i].Transform = new Transform3D(Basis.FromEuler(new Vector3(0, 0, (i == 1 ? 1 : -1) * _sway * .3f)), new Vector3((i == 1 ? .1f : -.1f) + _sway, Hip, 0));
        var hipAt = new Vector3(0, Hip, 0); var bodyRot = Basis.FromEuler(new Vector3(_lean * .8f, _twist, 0));
        for (int i = 0; i < 2; i++)
        {
            float s = i == 1 ? 1 : -1;
            // the shoulder through the body's pose; the hand as the pose wants it (relative to his chest); the elbow out, a little back and down
            var S = _body.Transform * new Vector3(s * .22f, Shoulder, 0);
            var H = i == 0 ? handL : handR;
            var rel = bodyRot * (H - hipAt) + new Vector3(_sway, Hip, 0);
            var E = ElbowOf(S, ref rel, new Vector3(s * _elbowOut[i], -.35f, -.45f));
            _upper[i].Transform = new Transform3D(new Basis(Arc(Vector3.Down, (E - S).Normalized())), S);
            var hand = rel - E; float hlen = hand.Length();
            _fore[i].Transform = new Transform3D(new Basis(Arc(Vector3.Down, hlen > 1e-4f ? hand / hlen : Vector3.Down)), E);
            if (i == 0 && _card != null) _card.Transform = new Transform3D(Basis.FromEuler(new Vector3(-1.05f + _lean, _twist, 0)), rel + new Vector3(.08f, .03f, .03f));
        }
    }

    /// <summary>The rotation taking `from` onto `to` (both unit), safe when they are opposite.</summary>
    private static Quaternion Arc(Vector3 from, Vector3 to)
    {
        if (from.Dot(to) < -.9999f) return new Quaternion(Vector3.Right, Mathf.Pi);
        return new Quaternion(from, to).Normalized();
    }

    /// <summary>Two-bone IK: the elbow for a shoulder S, a hand H (pulled in to what the arm reaches) and a hint which way the elbow points.</summary>
    internal static Vector3 ElbowOf(Vector3 S, ref Vector3 H, Vector3 hint)
    {
        var d = H - S; float len = d.Length();
        if (len < 1e-4f) return S + new Vector3(0, -LU, 0);
        var n = d / len;
        len = Math.Min(len, LU + LF - 1e-3f); len = Math.Max(len, Math.Abs(LU - LF) + 1e-3f);
        H = S + n * len;
        float a = (LU * LU - LF * LF + len * len) / (2 * len), h = MathF.Sqrt(Math.Max(0, LU * LU - a * a));
        var p = hint - n * hint.Dot(n); if (p.LengthSquared() < 1e-6f) p = new Vector3(0, 0, -1);
        return S + n * a + p.Normalized() * h;
    }

    private static float Frac(float x) => x - MathF.Floor(x);

    /// <summary>Smoke: every mood stays finite, the arms keep their length, a goal for his team brings a hand up over his head.</summary>
    internal static string SelfTest()
    {
        var c = Make(Pose.Cross, true, 1, Colors.Red);
        float maxHand = 0;
        foreach (var mood in new[] { Mood.Play, Mood.Stop, Mood.GoalFor, Mood.GoalAgainst })
            for (int i = 0; i < 120; i++)
            {
                float t = i / 60f; c.Update(t + 10 * (int)mood, 1 / 60f, new Vector2(3, 8), mood, t, .5f);
                for (int s = 0; s < 2; s++)
                {
                    var o = c._fore[s].Position; var sh = c._upper[s].Position;
                    if (!float.IsFinite(o.X + o.Y + o.Z) || Math.Abs(sh.DistanceTo(o) - LU) > 1e-3f) throw new Exception($"coach: arm broken in {mood} ({sh} → {o})");
                    if (mood == Mood.GoalFor && t < 1) maxHand = Math.Max(maxHand, (c._fore[s].Transform * new Vector3(0, -LF, 0)).Y);
                }
            }
        if (maxHand < 1.75f) throw new Exception($"coach: no fist pump (hand up to {maxHand:0.00} m)");
        c.Free();
        return "coaches ok";
    }
}
