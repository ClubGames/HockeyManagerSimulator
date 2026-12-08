using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// A bounded, in-memory sample of the last completed interactive attempt.
/// Frames come directly from PlayRink; no trajectory is invented. Not a save file.
/// </summary>
public sealed class InteractiveReplayBuffer
{
    public sealed record Sample(double Time, JsonObject Frame);
    public const int MaxFrames = 480;
    private readonly List<Sample> recording = new();
    private List<Sample> last = new();
    private double lastSample;
    private int attemptsAtStart;
    private bool active, truncated;
    public IReadOnlyList<Sample> Frames => last;
    public bool Truncated { get; private set; }
    public JsonObject? Attempt { get; private set; }

    /// <summary>Call after each physics tick. Returns true only for a newly completed attempt.</summary>
    public bool Observe(JsonObject state)
    {
        var so=state["shootout"] as JsonObject;
        var attempts=state["attempts"] as JsonArray;
        if(so==null||attempts==null||state["frame"] is not JsonObject frame)return false;
        double now=state["tau"]?.GetValue<double>()??0;
        if(!double.IsFinite(now))return false;
        if(!active && so["live"] is JsonObject)
        {
            active=true;recording.Clear();attemptsAtStart=attempts.Count;lastSample=double.NegativeInfinity;truncated=false;
        }
        if(!active)return false;
        bool completed=attempts.Count>attemptsAtStart;
        if(completed||now-lastSample>=1.0/30-1e-7)
        {
            if(recording.Count==MaxFrames){recording.RemoveAt(0);truncated=true;}
            recording.Add(new Sample(now,(JsonObject)frame.DeepClone()));lastSample=now;
        }
        if(!completed)return false;
        active=false;last=new List<Sample>(recording);recording.Clear();
        Truncated=truncated;Attempt=attempts[^1]?.DeepClone() as JsonObject;
        return true;
    }
}
