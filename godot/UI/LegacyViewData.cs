using System;
using System.Globalization;
using System.Text.Json;

namespace HockeyManagerSimulator.UI;

// Defensive readers: a legacy file is not normalized or changed, and missing values are not invented.
internal static class LegacyViewData
{
    internal static JsonElement Member(JsonElement value, string key) => value.ValueKind == JsonValueKind.Object && value.TryGetProperty(key, out var member) ? member : default;
    internal static string GetText(JsonElement value, string key, string fallback = "—")
    {
        var member = Member(value, key);
        return member.ValueKind == JsonValueKind.String ? member.GetString() ?? fallback : fallback;
    }
    internal static int? Int(JsonElement value, string key)
    {
        var member = Member(value, key);
        return member.ValueKind == JsonValueKind.Number && member.TryGetInt32(out int n) ? n : null;
    }
    internal static long? Long(JsonElement value, string key)
    {
        var member = Member(value, key);
        return member.ValueKind == JsonValueKind.Number && member.TryGetInt64(out long n) ? n : null;
    }
    internal static bool Bool(JsonElement value, string key) => Member(value, key).ValueKind == JsonValueKind.True;
    internal static string Val(int? n) => n?.ToString(CultureInfo.InvariantCulture) ?? "—";
    internal static string Position(string pos) => pos switch { "C" => "Ц", "LW" => "ЛК", "RW" => "ПК", "D" => "З", "G" => "В", _ => pos };
    internal static string Money(long? n) => n.HasValue ? n.Value.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) + " ₽" : "—";
}
