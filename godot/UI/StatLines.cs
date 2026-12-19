using System;
using System.Globalization;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// statLines.ts — the numbers the broadcast puts under a close-up: a skater's or a goalie's season (games, goals +
/// assists, points, plus/minus; wins, save percentage, goals against average) from the match metadata's player.
/// </summary>
internal static class StatLines
{
    internal static string Plural(int n, string one, string few, string many)
    {
        int a = Math.Abs(n) % 100, b = a % 10;
        if (a > 10 && a < 20) return many;
        if (b == 1) return one;
        if (b >= 2 && b <= 4) return few;
        return many;
    }
    private static string Signed(int n) => n > 0 ? "+" + n : n.ToString(CultureInfo.InvariantCulture);
    private static int I(JsonNode? s, string key) => s?[key] is JsonValue v && v.TryGetValue<double>(out double d) && double.IsFinite(d) ? (int)Math.Round(d) : 0;
    private static double Dn(JsonNode? s, string key) => s?[key] is JsonValue v && v.TryGetValue<double>(out double d) && double.IsFinite(d) ? d : 0;

    /// <summary>The season so far (null without a player or his stats).</summary>
    internal static string? SeasonLine(JsonNode? p)
    {
        var s = p?["stats"] as JsonObject;
        if (p == null || s == null) return null;
        bool goalie = p["position"] is JsonValue pv && pv.TryGetValue<string>(out var pos) && pos == "G";
        int gp = I(s, "gp");
        if (gp == 0) return "Сезон: первая игра";
        if (goalie)
        {
            double sa = Dn(s, "shotsAgainst"), saves = Dn(s, "saves"), minutes = Dn(s, "minutes");
            string sv = sa > 0 ? (saves / sa * 100).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') : "—";
            string gaa = minutes > 0 ? ((sa - saves) * 60 / minutes).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',') : "—";
            int wins = I(s, "wins"), so = I(s, "shutouts");
            return "Сезон: " + gp + " " + Plural(gp, "игра", "игры", "игр") + " · " + wins + " " + Plural(wins, "победа", "победы", "побед") + " · " + sv + "% · КН " + gaa
                + (so > 0 ? " · " + so + " «" + Plural(so, "сухарь", "сухаря", "сухарей") + "»" : "");
        }
        int g = I(s, "goals"), a = I(s, "assists");
        return "Сезон: " + gp + " " + Plural(gp, "игра", "игры", "игр") + " · " + g + "+" + a + "=" + (g + a) + " · " + Signed(I(s, "plusMinus"));
    }
}
