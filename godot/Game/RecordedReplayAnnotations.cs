using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Optional metadata from an actual PlayRink goal clip, never inferred for a reconstruction.</summary>
public sealed class RecordedReplayAnnotations
{
    private readonly record struct Span(string Id, double Start, double End, string Kind = "");
    private readonly List<Span> touches = new(), celebrations = new();
    public string? Scorer { get; private set; }
    public int? Attacking { get; private set; }
    public int? Direction { get; private set; }
    public bool HasTouches => touches.Count > 0;
    public bool HasCelebrations => celebrations.Count > 0;

    public static RecordedReplayAnnotations Read(JsonElement clip)
    {
        var result = new RecordedReplayAnnotations();
        if (clip.ValueKind != JsonValueKind.Object) return result;
        string? Text(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        int? Number(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int n) ? n : null;
        var attacking = Number(clip, "attacking");
        var scorer = Text(clip, "scorer");
        if (attacking is 0 or 1) result.Attacking = attacking;
        int? direction = Number(clip, "dir");
        if (direction is -1 or 1) result.Direction = direction;
        var known = new HashSet<string>();
        if (clip.TryGetProperty("tracks", out var tracks) && tracks.ValueKind == JsonValueKind.Array && tracks.GetArrayLength() <= 32)
        {
            foreach (var t in tracks.EnumerateArray())
            {
                string? id = Text(t, "id"); int? side = Number(t, "side");
                bool goalie = t.ValueKind == JsonValueKind.Object && t.TryGetProperty("goalie", out var g) && g.ValueKind == JsonValueKind.True;
                if (string.IsNullOrEmpty(id) || side is not (0 or 1)) continue;
                if (!goalie) known.Add(id);
                if (result.Attacking == side && id == scorer) result.Scorer = id;
            }
        }
        bool Interval(JsonElement e, out double start, out double end)
        {
            start = end = 0;
            return e.ValueKind == JsonValueKind.Object && e.TryGetProperty("t0", out var a) && a.ValueKind == JsonValueKind.Number && a.TryGetDouble(out start) &&
                e.TryGetProperty("t1", out var b) && b.ValueKind == JsonValueKind.Number && b.TryGetDouble(out end) &&
                double.IsFinite(start) && double.IsFinite(end) && start >= 0 && end <= 1 && start <= end;
        }
        if (clip.TryGetProperty("touches", out var touchArray) && touchArray.ValueKind == JsonValueKind.Array && touchArray.GetArrayLength() <= 1000)
        {
            foreach (var e in touchArray.EnumerateArray())
            {
                string? id = Text(e, "id");
                if (id != null && known.Contains(id) && Interval(e, out double a, out double b)) result.touches.Add(new Span(id, a, b));
            }
            // Same stable chronological order as replayMotion.planMotion.
            var sorted = result.touches.OrderBy(x => x.Start).ToArray(); result.touches.Clear(); result.touches.AddRange(sorted);
        }
        if (clip.TryGetProperty("celebrations", out var celebrationArray) && celebrationArray.ValueKind == JsonValueKind.Array && celebrationArray.GetArrayLength() <= 1000)
        {
            foreach (var e in celebrationArray.EnumerateArray())
            {
                string? id = Text(e, "id"), kind = Text(e, "kind");
                // Preserve unknown gestures as intervals too: a later unknown gesture
                // must mask an earlier known one rather than inventing the wrong label.
                // The UI only displays names known to CelebrationName.
                if (id != null && id == result.Scorer && kind != null && Interval(e, out double a, out double b))
                    result.celebrations.Add(new Span(id, a, b, kind));
            }
        }
        return result;
    }
    /// <summary>Only recorded intervals; gaps remain unknown. Endpoints match original carrierAt.</summary>
    public string? CarrierAt(double time)
    {
        if (!double.IsFinite(time)) return null;
        foreach (var s in touches) if (time >= s.Start - 1e-9 && time <= s.End + 1e-9) return s.Id;
        return null;
    }
    /// <summary>The original replay chooses the last overlapping recorded gesture and excludes its end.</summary>
    public string? CelebrationAt(double time)
    {
        if (!double.IsFinite(time)) return null;
        for (int i = celebrations.Count - 1; i >= 0; i--)
            if (time >= celebrations[i].Start && time < celebrations[i].End) return celebrations[i].Kind;
        return null;
    }
    public static string? CelebrationName(string kind) => kind switch
    {
        "cel1" => "руки вверх", "cel2" => "лук и стрела", "cel3" => "палец в небо", "cel4" => "слышу трибуны",
        "celStick" => "верхом на клюшке", "celKnee" => "на одном колене", "celPump" => "кулак",
        "celStickPump" => "на клюшке с кулаком", "celKneePump" => "на колене с кулаком", _ => null
    };
}
