using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Bounded in-memory samples of recent completed interactive attempts.
/// Frames come directly from PlayRink; no trajectory is invented. Not a save file.
/// </summary>
public sealed class InteractiveReplayBuffer
{
    public sealed record Sample(double Time, JsonObject Frame);
    public sealed record Recording(IReadOnlyList<Sample> Frames, JsonObject? Attempt, bool Truncated);
    public const int MaxFrames = 480, MaxStoredFrames = 960, MaxAttempts = 5;
    private readonly List<Sample> recording = new();
    private readonly List<Recording> history = new();
    private int storedFrames;
    private double lastSample;
    private int attemptsAtStart;
    private bool active, truncated;
    public IReadOnlyList<Recording> History => history;
    public IReadOnlyList<Sample> Frames => history.Count>0 ? history[^1].Frames : Array.Empty<Sample>();
    public bool Truncated => history.Count>0 && history[^1].Truncated;
    public JsonObject? Attempt => history.Count>0 ? history[^1].Attempt : null;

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
        active=false;
        // A one-frame attempt cannot be played; keep earlier recordings instead.
        if(recording.Count>=2 && recording[^1].Time>recording[0].Time)
        {
            var entry=new Recording(recording.ToArray(),attempts[^1]?.DeepClone() as JsonObject,truncated);
            while(history.Count>0 && (history.Count>=MaxAttempts || storedFrames+entry.Frames.Count>MaxStoredFrames))
            { storedFrames-=history[0].Frames.Count;history.RemoveAt(0); }
            history.Add(entry);storedFrames+=entry.Frames.Count;
        }
        recording.Clear();return true;
    }
}
