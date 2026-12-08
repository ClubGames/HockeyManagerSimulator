using System;
using System.Collections.Generic;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Combines held keyboard and touch controls. Button edges wait for a physics step.</summary>
public sealed class InteractiveInput
{
    private readonly bool[] keyboard = new bool[3], touch = new bool[3];
    private readonly Queue<(bool Sprint, bool Shoot, bool Deke)> edges = new();
    private double kx, ky, tx, ty;
    private bool touchMoving;
    private (bool Sprint, bool Shoot, bool Deke) Current => (keyboard[0] || touch[0], keyboard[1] || touch[1], keyboard[2] || touch[2]);
    public void SetAction(int action, bool down, bool fromTouch = false)
    {
        if (action < 0 || action >= 3) throw new ArgumentOutOfRangeException(nameof(action));
        var before = Current; (fromTouch ? touch : keyboard)[action] = down; var after = Current;
        if (before != after) edges.Enqueue(after);
    }
    public void SetKeyboardDirection(double x, double y) { kx = Math.Clamp(x, -1, 1); ky = Math.Clamp(y, -1, 1); }
    public void SetTouchDirection(double x, double y, bool active) { tx = Math.Clamp(x, -1, 1); ty = Math.Clamp(y, -1, 1); touchMoving = active; }
    public string NextPad()
    {
        var (sprint, shoot, deke) = edges.Count > 0 ? edges.Dequeue() : Current;
        double x = touchMoving ? tx : kx, y = touchMoving ? ty : ky, length = Math.Sqrt(x*x + y*y);
        if (length > 1) { x /= length; y /= length; }
        return JsonSerializer.Serialize(new { mx = x, my = y, sprint, shoot, deke });
    }
    public void Clear()
    {
        Array.Clear(keyboard); Array.Clear(touch); edges.Clear(); kx = ky = tx = ty = 0; touchMoving = false;
    }
}
