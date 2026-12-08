using System;
using System.Collections.Generic;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Combines held keyboard, touch and gamepad controls. Button edges wait for a physics step.</summary>
public sealed class InteractiveInput
{
    private readonly bool[] keyboard = new bool[3], touch = new bool[3], gamepad = new bool[3];
    private readonly Queue<(bool Sprint, bool Shoot, bool Deke)> edges = new();
    private readonly Queue<(double X, double Y)> skillEdges = new();
    private double skillX, skillY;
    private int skillZone;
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
    /// <summary>Right-stick values in the original top-view screen coordinates.
    /// Significant direction/rest transitions are queued, so a fast flick survives a slow frame.</summary>
    public void SetGamepadSkill(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) x=y=0;
        double magnitude=Math.Sqrt(x*x+y*y);
        if(magnitude<.18){x=y=0;}else {double k=Math.Min(1,(magnitude-.18)/.82)/magnitude;x*=k;y*=k;}
        double m=Math.Sqrt(x*x+y*y);
        int zone=m<.3?0:m<.62?1:2+(int)Math.Floor((Math.Atan2(y,x)+Math.PI)*(16/(2*Math.PI)))%16;
        skillX=x;skillY=y;
        if(zone==skillZone)return;
        skillZone=zone;
        // A bounded queue avoids unbounded memory if a device floods the application while it is stalled.
        // On extreme overflow return to neutral first rather than retaining stale flicks.
        if(skillEdges.Count>=120){skillEdges.Clear();skillEdges.Enqueue((0,0));}
        skillEdges.Enqueue((x,y));
    }
    public void ClearGamepad()
    {
        var before = Current; Array.Clear(gamepad); gx = gy = 0; skillX=skillY=0;skillZone=0;skillEdges.Clear();skillEdges.Enqueue((0,0));var after = Current;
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
        var (sx,sy)=skillEdges.Count>0?skillEdges.Dequeue():(skillX,skillY);
        return JsonSerializer.Serialize(new { mx = x, my = y, sx, sy, sprint, shoot, deke });
    }
    public void Clear()
    {
        Array.Clear(keyboard); Array.Clear(touch); Array.Clear(gamepad); edges.Clear();skillEdges.Clear();skillX=skillY=0;skillZone=0;kx = ky = tx = ty = gx = gy = 0; touchMoving = false;
    }
}
