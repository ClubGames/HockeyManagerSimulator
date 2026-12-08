using System;
using System.Collections.Generic;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Combines held keyboard, touch and gamepad controls. Button edges wait for a physics step.</summary>
public sealed class InteractiveInput
{
    private readonly Buttons keyboard = new(), touch = new(), gamepad = new();

    // Per-device queues make disconnect discard that device's unconsumed presses,
    // without dropping a short tap from a different device.
    private sealed class Buttons
    {
        private readonly bool[] held = new bool[6];
        private readonly Queue<(bool Sprint, bool Shoot, bool Deke, bool Pass, bool Swap, bool Faceoff)> edges = new();
        private (bool Sprint, bool Shoot, bool Deke, bool Pass, bool Swap, bool Faceoff) Current => (held[0],held[1],held[2],held[3],held[4],held[5]);
        public void Set(int action, bool down)
        {
            if (action < 0 || action >= held.Length) throw new ArgumentOutOfRangeException(nameof(action));
            if (held[action] == down) return;
            held[action] = down;
            if (edges.Count >= 120) { edges.Clear(); edges.Enqueue((false,false,false,false,false,false)); }
            edges.Enqueue(Current);
        }
        public (bool Sprint, bool Shoot, bool Deke, bool Pass, bool Swap, bool Faceoff) Next() => edges.Count > 0 ? edges.Dequeue() : Current;
        public void Clear() { Array.Clear(held); edges.Clear(); }
    }
    private readonly SkillStick gamepadSkill = new(), touchSkill = new();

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
    private bool touchMoving;
    public void SetAction(int action, bool down, bool fromTouch = false) => (fromTouch ? touch : keyboard).Set(action,down);
    public void SetGamepadAction(int action, bool down) => gamepad.Set(action,down);
    /// <summary>Radial dead zone as used by the original playInput.ts.</summary>
    public void SetGamepadDirection(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) { gx = gy = 0; return; }
        double magnitude = Math.Sqrt(x*x + y*y);
        if (magnitude < .18) { gx = gy = 0; return; }
        double scale = Math.Min(1, (magnitude - .18) / .82) / magnitude;
        gx = x * scale; gy = y * scale;
    }
    /// <summary>Right-stick values in original top-view screen coordinates.</summary>
    public void SetGamepadSkill(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) x = y = 0;
        double magnitude = Math.Sqrt(x*x+y*y);
        if (magnitude < .18) x = y = 0;
        else { double scale = Math.Min(1, (magnitude-.18)/.82)/magnitude; x *= scale; y *= scale; }
        gamepadSkill.Set(x,y,true);
    }
    /// <summary>Touch skill stick takes precedence while its finger is down.</summary>
    public void SetTouchSkill(double x, double y, bool active) => touchSkill.Set(x,y,active);
    public void ClearGamepad()
    {
        gamepad.Clear(); gx = gy = 0; gamepadSkill.Clear();
    }
    public void SetKeyboardDirection(double x, double y) { kx = Math.Clamp(x, -1, 1); ky = Math.Clamp(y, -1, 1); }
    public void SetTouchDirection(double x, double y, bool active) { tx = Math.Clamp(x, -1, 1); ty = Math.Clamp(y, -1, 1); touchMoving = active; }
    public string NextPad()
    {
        var k = keyboard.Next(); var t = touch.Next(); var g = gamepad.Next();
        bool sprint = k.Sprint || t.Sprint || g.Sprint, shoot = k.Shoot || t.Shoot || g.Shoot, deke = k.Deke || t.Deke || g.Deke;
        bool pass = k.Pass || t.Pass || g.Pass, swap = k.Swap || t.Swap || g.Swap, faceoff = k.Faceoff || t.Faceoff || g.Faceoff;
        bool stick = gx != 0 || gy != 0;
        double x = touchMoving ? tx : stick ? gx : kx, y = touchMoving ? ty : stick ? gy : ky, length = Math.Sqrt(x*x + y*y);
        if (length > 1) { x /= length; y /= length; }
        var gameSkill = gamepadSkill.Next(); var fingerSkill = touchSkill.Next();
        var (sx,sy,_) = fingerSkill.Active ? fingerSkill : gameSkill;
        return JsonSerializer.Serialize(new { mx = x, my = y, sx, sy, sprint, shoot, deke, pass, swap, faceoff });
    }
    public void Clear()
    {
        keyboard.Clear();touch.Clear();gamepad.Clear();gamepadSkill.Clear();touchSkill.Clear();kx = ky = tx = ty = gx = gy = 0; touchMoving = false;
    }
}
