using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Read-only inspection of JSON career exports produced by src/game/state.ts.
/// This is not migrateState or a playable import. It never writes to the original
/// file or silently drops unknown properties, and it does not normalize old saves.
/// </summary>
public static class LegacySaveEnvelope
{
    public sealed record ReadResult(string OriginalText, JsonElement State, bool Wrapped, int? StateVersion);

    public static bool TryRead(string text, out ReadResult? result)
    {
        result = null;
        if (text == null) return false;
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return false;
            bool wrapped = root.TryGetProperty("format", out var format) &&
                           format.ValueKind == JsonValueKind.String && format.GetString() == "khl-gm-save";
            JsonElement state;
            if (wrapped)
            {
                if (!root.TryGetProperty("state", out state)) return false;
            }
            else state = root;
            if (!HasCareerShape(state)) return false;
            int? version = null;
            if (state.TryGetProperty("version", out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int n)) version = n;
            result = new ReadResult(text, state.Clone(), wrapped, version);
            return true;
        }
        catch (JsonException) { return false; }
    }

    // Deliberately checks only the envelope's basic shape; deeper compatibility,
    // source migrateState defaults and legacy upgrades must be implemented separately.
    private static bool HasCareerShape(JsonElement state)
    {
        if (state.ValueKind != JsonValueKind.Object ||
            !state.TryGetProperty("teams", out var teams) || teams.ValueKind != JsonValueKind.Object ||
            !state.TryGetProperty("players", out var players) || players.ValueKind != JsonValueKind.Object ||
            !state.TryGetProperty("schedule", out var schedule) || schedule.ValueKind != JsonValueKind.Array ||
            !state.TryGetProperty("teamOrder", out var teamOrder) || teamOrder.ValueKind != JsonValueKind.Array ||
            !state.TryGetProperty("userTeamId", out var userId) || userId.ValueKind != JsonValueKind.String ||
            !state.TryGetProperty("league", out var league) || league.ValueKind != JsonValueKind.Object)
            return false;
        string? id = userId.GetString();
        return !string.IsNullOrEmpty(id) && teams.TryGetProperty(id, out var team) && team.ValueKind == JsonValueKind.Object;
    }
}
