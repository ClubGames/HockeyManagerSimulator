using System;
using System.Collections.Generic;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Combines held keyboard, mouse, touch and gamepad controls into the original PadState (playInput.ts mergePads).
/// Button edges wait for a physics step, so a tap shorter than a frame still reaches the rink.
/// Actions 0–5 are the basic buttons (sprint, shoot, deke, pass, swap, faceoff); 6–16 the extra ones every device has
/// in the original (the gamepad's NHL buttons): poke, lift, pin, lb, vision, hustle, push, r3, fight, o, sq.
/// </summary>
public sealed class InteractiveInput
{
    public const int Sprint = 0, Shoot = 1, Deke = 2, Pass = 3, Swap = 4, Faceoff = 5,
        Poke = 6, Lift = 7, Pin = 8, Lb = 9, Vision = 10, Hustle = 11, Push = 12, R3 = 13, Fight = 14, O = 15, Sq = 16, Count = 17;
    /// <summary>PadState names of the actions, by index.</summary>
    public static readonly string[] Names = { "sprint", "shoot", "deke", "pass", "swap", "faceoff", "poke", "lift", "pin", "lb", "vision", "hustle", "push", "r3", "fight", "o", "sq" };
    public static int IndexOf(string name) => Array.IndexOf(Names, name);

    private readonly Buttons keyboard = new(), touch = new(), gamepad = new(), mouse = new();

    // Per-device queues make disconnect discard that device's unconsumed presses,
    // without dropping a short tap from a different device. A swiped deke travels with its press.
    private readonly record struct Snapshot(bool[] Held, string? DekeKind, int DekeSide);
    private sealed class Buttons
    {
        private readonly bool[] held = new bool[Count];
        private string? kind; private int side;
        private readonly Queue<Snapshot> edges = new();
        private Snapshot Current => new((bool[])held.Clone(), kind, side);
        public void Set(int action, bool down) => SetMany(new[] { action }, down);
        /// <summary>Several actions of one button (RB pokes and takes the draw) change in one edge.</summary>
        public void SetMany(IReadOnlyList<int> actions, bool down)
        {
            bool changed = false;
            foreach (int action in actions)
            {
                if (action < 0 || action >= held.Length) throw new ArgumentOutOfRangeException(nameof(actions));
                if (held[action] == down) continue;
                held[action] = down; changed = true;
                if (!down && action == Deke) { kind = null; side = 0; }
            }
            if (!changed) return;
            if (edges.Count >= 120) { edges.Clear(); edges.Enqueue(new Snapshot(new bool[Count], null, 0)); }
            edges.Enqueue(Current);
        }
        public void SetDekeKind(string? value, int dekeSide) { kind = value; side = value == null ? 0 : Math.Sign(dekeSide); }
        public Snapshot Next() => edges.Count > 0 ? edges.Dequeue() : Current;
        public void Clear() { Array.Clear(held); edges.Clear(); kind = null; side = 0; }
    }
    private readonly SkillStick gamepadSkill = new(), touchSkill = new(), mouseSkill = new();

    // Queue direction/rest crossings independently per device. This preserves a short
    // flick between physics ticks, without letting one device erase the other's input.
    private sealed class SkillStick
    {
        private readonly Queue<(double X, double Y, bool Active)> edges = new();
        private (double X, double Y, bool Active) current;
        private int zone;
        public void Set(double x, double y, bool active)
        {
            if (!double.IsFinite(x) || !double.IsFinite(y) || !active) x = y = 0;
            double magnitude = Math.Sqrt(x*x+y*y);
            if (magnitude > 1) { x /= magnitude; y /= magnitude; magnitude = 1; }
            int nextZone = magnitude < .3 ? 0 : magnitude < .62 ? 1 : 2 + (int)Math.Floor((Math.Atan2(y,x)+Math.PI)*(16/(2*Math.PI)))%16;
            bool changed = zone != nextZone || current.Active != active;
            current = (x,y,active); zone = nextZone;
            if (!changed) return;
            // On extreme overflow, discard stale flicks and return through neutral.
            if (edges.Count >= 120) { edges.Clear(); edges.Enqueue((0,0,false)); }
            edges.Enqueue(current);
        }
        public (double X, double Y, bool Active) Next() => edges.Count > 0 ? edges.Dequeue() : current;
        public void Clear() { edges.Clear(); current=(0,0,false); zone=0; }
    }
    private double kx, ky, tx, ty, gx, gy;
    private bool touchMoving, gamepadUsed;
    private (double X, double Y)? aim;

    public void SetAction(int action, bool down, bool fromTouch = false) => (fromTouch ? touch : keyboard).Set(action,down);
    public void SetGamepadAction(int action, bool down) { if (down) gamepadUsed = true; gamepad.Set(action,down); }
    public void SetGamepadActions(IReadOnlyList<int> actions, bool down) { if (down && actions.Count > 0) gamepadUsed = true; gamepad.SetMany(actions,down); }
    public void SetMouseAction(int action, bool down) => mouse.Set(action,down);
    /// <summary>The deke the touch button was swiped for (spin, between, toe; null — the usual one), sent with its press.</summary>
    public void SetTouchDeke(string? kind, int side) => touch.SetDekeKind(kind, side);
    /// <summary>The mouse cursor on the 2D rink (rink percent as drawn), or null when it is not aiming.</summary>
    public void SetAim(double? x, double? y)
    {
        aim = x is double ax && y is double ay && double.IsFinite(ax) && double.IsFinite(ay) ? (Math.Clamp(ax,0,100), Math.Clamp(ay,0,100)) : null;
    }
    /// <summary>Whether the gamepad is in use: its NHL scheme then applies (playInput.ts gamepadPad nhl).</summary>
    public bool GamepadActive => gamepadUsed;
    public void SetGamepadActive(bool value) => gamepadUsed = value;
    /// <summary>Radial dead zone as used by the original playInput.ts.</summary>
    public void SetGamepadDirection(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) { gx = gy = 0; return; }
        double magnitude = Math.Sqrt(x*x + y*y);
        if (magnitude < .18) { gx = gy = 0; return; }
        double scale = Math.Min(1, (magnitude - .18) / .82) / magnitude;
        gx = x * scale; gy = y * scale; gamepadUsed = true;
    }
    /// <summary>Right-stick values in original top-view screen coordinates.</summary>
    public void SetGamepadSkill(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) x = y = 0;
        double magnitude = Math.Sqrt(x*x+y*y);
        if (magnitude < .18) x = y = 0;
        else { double scale = Math.Min(1, (magnitude-.18)/.82)/magnitude; x *= scale; y *= scale; gamepadUsed = true; }
        gamepadSkill.Set(x,y,true);
    }
    /// <summary>Touch skill stick takes precedence while its finger is down.</summary>
    public void SetTouchSkill(double x, double y, bool active) => touchSkill.Set(x,y,active);
    /// <summary>The mouse dragged with the left button held: the skill stick (playInput.ts mouseMove).</summary>
    public void SetMouseSkill(double x, double y, bool active) => mouseSkill.Set(x,y,active);
    public void ClearGamepad()
    {
        gamepad.Clear(); gx = gy = 0; gamepadSkill.Clear(); gamepadUsed = false;
    }
    public void SetKeyboardDirection(double x, double y) { kx = Math.Clamp(x, -1, 1); ky = Math.Clamp(y, -1, 1); }
    public void SetTouchDirection(double x, double y, bool active) { tx = Math.Clamp(x, -1, 1); ty = Math.Clamp(y, -1, 1); touchMoving = active; }
    /// <summary>The 3D camera turned along the rink (playRink.ts screenToRink): 0 — the sticks are the rink's own axes
    /// (the top view, the side cameras); +1 — the picture looks toward +x (screen up is +x, screen right +y); −1 — toward −x; 2 — across from the far side.</summary>
    public int ScreenToward { get; set; }
    /// <summary>screenToRink: a stick's screen direction in rink terms for a camera looking `toward` along the rink.</summary>
    public static (double X, double Y) ScreenToRink(double sx, double sy, int toward) => toward switch { 0 => (sx, sy), 1 => (-sy, sx), -1 => (sy, -sx), _ => (-sx, -sy) };
    public string NextPad()
    {
        var k = keyboard.Next(); var t = touch.Next(); var g = gamepad.Next(); var m = mouse.Next();
        bool On(int i) => k.Held[i] || t.Held[i] || g.Held[i] || m.Held[i];
        bool stick = gx != 0 || gy != 0;
        double x = touchMoving ? tx : stick ? gx : kx, y = touchMoving ? ty : stick ? gy : ky, length = Math.Sqrt(x*x + y*y);
        if (length > 1) { x /= length; y /= length; }
        var gameSkill = gamepadSkill.Next(); var fingerSkill = touchSkill.Next(); var dragSkill = mouseSkill.Next();
        var (sx,sy,_) = fingerSkill.Active ? fingerSkill : dragSkill.Active ? dragSkill : gameSkill;
        // a draw is also won with the right stick, as in NHL (gamepadPad)
        bool faceoff = On(Faceoff) || (gamepadUsed && Math.Sqrt(gameSkill.X*gameSkill.X+gameSkill.Y*gameSkill.Y) > .6);
        // (framePad: the move stick turns with the camera; the skill stick's up/down stays the screen's — NHL style —
        // and only the side of a deke or the stickhandling turns, as srx/sry)
        int toward = ScreenToward; (x, y) = ScreenToRink(x, y, toward);
        var pad = new Dictionary<string, object> { ["mx"] = x, ["my"] = y, ["sx"] = sx, ["sy"] = sy,
            ["sprint"] = On(Sprint), ["shoot"] = On(Shoot), ["deke"] = On(Deke), ["pass"] = On(Pass), ["swap"] = On(Swap), ["faceoff"] = faceoff };
        for (int i = Poke; i < Count; i++) if (On(i)) pad[Names[i]] = true;
        if (gamepadUsed) pad["nhl"] = true;
        if (toward != 0 && (sx != 0 || sy != 0)) { var (rx, ry) = ScreenToRink(sx, sy, toward); pad["srx"] = rx; pad["sry"] = ry; }
        // the swiped deke of whichever device holds the deke with one (mergePads)
        foreach (var s in new[] { t, k, m, g }) if (s.Held[Deke] && s.DekeKind != null) { pad["dekeKind"] = s.DekeKind; if (s.DekeSide != 0) pad["dekeSide"] = s.DekeSide; break; }
        if (aim is var (ax, ay)) pad["aimPct"] = new Dictionary<string, double> { ["x"] = ax, ["y"] = ay };
        return JsonSerializer.Serialize(pad);
    }
    public void Clear()
    {
        keyboard.Clear();touch.Clear();gamepad.Clear();mouse.Clear();gamepadSkill.Clear();touchSkill.Clear();mouseSkill.Clear();
        kx = ky = tx = ty = gx = gy = 0; touchMoving = false; gamepadUsed = false; aim = null;
    }
}
