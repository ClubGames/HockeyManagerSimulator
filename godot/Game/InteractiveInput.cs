using System;
using System.Collections.Generic;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Combines held keyboard, touch and gamepad controls. Button edges wait for a physics step.</summary>
public sealed class InteractiveInput
{
    private readonly bool[] keyboard = new bool[3], touch = new bool[3], gamepad = new bool[3];
    private readonly Queue<(bool Sprint, bool Shoot, bool Deke)> edges = new();
    private double kx, ky, tx, ty, gx, gy;
    private bool touchMoving;
    private (bool Sprint, bool Shoot, bool Deke) Current => (keyboard[0] || touch[0] || gamepad[0], keyboard[1] || touch[1] || gamepad[1], keyboard[2] || touch[2] || gamepad[2]);
    public void SetAction(int action, bool down, bool fromTouch = false)
    {
        if (action < 0 || action >= 3) throw new ArgumentOutOfRangeException(nameof(action));
        var before = Current; (fromTouch ? touch : keyboard)[action] = down; var after = Current;
        if (before != after) edges.Enqueue(after);
    }
    public void SetGamepadAction(int action, bool down)
    {
        if (action < 0 || action >= 3) throw new ArgumentOutOfRangeException(nameof(action));
        var before = Current; gamepad[action] = down; var after = Current;
        if (before != after) edges.Enqueue(after);
    }
    /// <summary>Radial dead zone as used by the original playInput.ts.</summary>
    public void SetGamepadDirection(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) { gx = gy = 0; return; }
        double magnitude = Math.Sqrt(x*x + y*y);
        if (magnitude < .18) { gx = gy = 0; return; }
        double scale = Math.Min(1, (magnitude - .18) / .82) / magnitude;
        gx = x * scale; gy = y * scale;
    }
    public void ClearGamepad()
    {
        var before = Current; Array.Clear(gamepad); gx = gy = 0; var after = Current;
        if (before != after) edges.Enqueue(after);
    }
    public void SetKeyboardDirection(double x, double y) { kx = Math.Clamp(x, -1, 1); ky = Math.Clamp(y, -1, 1); }
    public void SetTouchDirection(double x, double y, bool active) { tx = Math.Clamp(x, -1, 1); ty = Math.Clamp(y, -1, 1); touchMoving = active; }
    public string NextPad()
    {
        var (sprint, shoot, deke) = edges.Count > 0 ? edges.Dequeue() : Current;
        bool stick = gx != 0 || gy != 0;
        double x = touchMoving ? tx : stick ? gx : kx, y = touchMoving ? ty : stick ? gy : ky, length = Math.Sqrt(x*x + y*y);
        if (length > 1) { x /= length; y /= length; }
        return JsonSerializer.Serialize(new { mx = x, my = y, sprint, shoot, deke });
    }
    public void Clear()
    {
        Array.Clear(keyboard); Array.Clear(touch); Array.Clear(gamepad); edges.Clear(); kx = ky = tx = ty = gx = gy = 0; touchMoving = false;
    }
}
