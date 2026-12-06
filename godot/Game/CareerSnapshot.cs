using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Port of state.ts snapshot, not migrateState. Never mutates the caller's state.</summary>
public static class CareerSnapshot
{
    public static JsonObject Create(JsonObject state)
    {
        var copy = (JsonObject)state.DeepClone();
        var schedule = copy["schedule"] as JsonArray ?? throw new FormatException("schedule missing");
        string? user = copy["userTeamId"]?.GetValue<string>();
        var keep = new Queue<string>();
        foreach (var day in schedule)
        {
            if (day is not JsonArray games) throw new FormatException("invalid schedule day");
            foreach (var node in games)
            {
                if (node is not JsonObject game || game["result"] is not JsonObject result) continue;
                if (Truth(game["played"]) && Truth(result["shotMap"]) && (String(game["home"]) == user || String(game["away"]) == user))
                {
                    var id = game["id"]?.ToJsonString() ?? "null";
                    keep.Enqueue(id); if (keep.Count > 12) keep.Dequeue();
                }
            }
        }
        var keepShots = new HashSet<string>(keep);
        foreach (var day in schedule)
            foreach (var node in (JsonArray)day!)
            {
                if (node is not JsonObject game || game["result"] is not JsonObject result) continue;
                var lines = new JsonObject();
                var oldLines = result["lines"] as JsonObject ?? throw new FormatException("result lines missing");
                foreach (var key in new[] { "homeGoalie", "awayGoalie" })
                {
                    string? goalie = String(result[key]);
                    if (!string.IsNullOrEmpty(goalie) && oldLines.TryGetPropertyValue(goalie, out var line) && Truth(line)) lines[goalie] = line!.DeepClone();
                }
                result["events"] = new JsonArray(); result["homeDressed"] = new JsonArray(); result["awayDressed"] = new JsonArray(); result["lines"] = lines;
                if (!keepShots.Contains(game["id"]?.ToJsonString() ?? "null")) result.Remove("shotMap");
            }
        return copy;
    }
    private static string? String(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    // JSON arrays and objects, including empty ones, are truthy in JavaScript.
    private static bool Truth(JsonNode? node)
    {
        if (node == null) return false;
        if (node is not JsonValue value) return true;
        if (value.TryGetValue<bool>(out var b)) return b;
        if (value.TryGetValue<string>(out var s)) return s.Length > 0;
        if (value.TryGetValue<double>(out var n)) return n != 0 && !double.IsNaN(n);
        return true;
    }
}
