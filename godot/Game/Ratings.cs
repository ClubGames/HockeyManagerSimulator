using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.Game;

/// <summary>Calculation subset of src/game/ratings.ts. Values are doubles to match JS numbers.</summary>
public static class Ratings
{
    public sealed record Player(string Position, IReadOnlyDictionary<string, double?> Skills,
        bool Injured = false, bool PlayingThroughInjury = false, bool InLtir = false);
    private static readonly (string key, double weight)[] ForwardWeights = {
        ("skating", .2), ("shooting", .25), ("passing", .2), ("puckControl", .2), ("checking", .07), ("defense", .08)
    };
    private static readonly (string key, double weight)[] DefenseWeights = {
        ("skating", .15), ("shooting", .1), ("passing", .15), ("puckControl", .15), ("checking", .2), ("defense", .25)
    };
    private static readonly (string key, double weight)[] GoalieWeights = {
        ("reflexes", .3), ("positioning", .3), ("reboundControl", .2), ("puckHandling", .1), ("endurance", .1)
    };
    private static double Skill(Player p, string key) => p.Skills.TryGetValue(key, out double? v) ? v ?? 65 : 65;
    // JavaScript Math.round chooses the greater integer at exact half, unlike .NET's default banker's rounding.
    private static double JsRound(double x) => Math.Floor(x + 0.5);
    public static bool IsForward(Player p) => p.Position == "C" || p.Position == "LW" || p.Position == "RW";
    public static bool IsDefense(Player p) => p.Position == "D";
    public static bool IsGoalie(Player p) => p.Position == "G";
    public static bool IsSkater(Player p) => p.Position != "G";
    public static double ComputeOverall(Player p) {
        var weights = IsGoalie(p) ? GoalieWeights : IsDefense(p) ? DefenseWeights : ForwardWeights;
        double sum = 0;
        foreach (var (key, weight) in weights) sum += Skill(p, key) * weight;
        return Math.Max(1, Math.Min(99, JsRound(sum)));
    }
    public static double Attack(Player? p) {
        if (p == null || IsGoalie(p)) return 20;
        int penalty = p.Injured && p.PlayingThroughInjury ? 3 : 0;
        return Math.Max(20, .25 * Skill(p, "skating") + .3 * Skill(p, "shooting") + .25 * Skill(p, "passing") + .2 * Skill(p, "puckControl") - penalty);
    }
    public static double Defense(Player? p) {
        if (p == null || IsGoalie(p)) return 20;
        int penalty = p.Injured && p.PlayingThroughInjury ? 3 : 0;
        return Math.Max(20, .35 * Skill(p, "defense") + .3 * Skill(p, "checking") + .2 * Skill(p, "skating") + .15 * Skill(p, "passing") - penalty);
    }
    public static double UnitRating(IReadOnlyList<string?>? ids, int n, IReadOnlyDictionary<string, Player> players, bool attack) {
        double sum = 0;
        for (int i = 0; i < n; i++) {
            string? id = ids != null && i < ids.Count ? ids[i] : null;
            Player? p = id != null && id.Length > 0 && players.TryGetValue(id, out var found) ? found : null;
            bool available = p != null && IsSkater(p) && !p.InLtir && (!p.Injured || p.PlayingThroughInjury);
            sum += available ? (attack ? Attack(p) : Defense(p)) : 50;
        }
        return n > 0 ? sum / n : 0;
    }
    public static double GoalieSavePct(double overall) => .925 + (overall - 75) * .0016;
    public static string OverallColor(double v) => v >= 85 ? "#F2B544" : v >= 80 ? "#E5323E" : v >= 75 ? "#8FD8F0" : v >= 70 ? "#B9C7DA" : "#7F8FA6";
    public static string OverallTier(double v) => v >= 85 ? "Звезда" : v >= 80 ? "Лидер" : v >= 75 ? " Top-4" : v >= 70 ? "Основной" : "Рольевой";
    public static double FairSalary(double overall) => Math.Max(1, JsRound(Math.Pow(Math.Max(1, overall - 62), 1.9) * .15)) * 1_000_000;
    public static double SalaryDemand(double overall, double age, double potential) {
        if (age <= 20) {
            double yf = overall >= 70 ? .42 : .65;
            double raw = Math.Min(6_000_000, JsRound(FairSalary(overall) * yf / 500_000) * 500_000);
            return Math.Max(overall <= 65 ? 2_000_000 : 3_000_000, raw);
        }
        double factor = age <= 22 ? (potential >= overall + 8 ? .65 : .58)
            : age <= 24 ? (potential >= overall + 6 ? .8 : .74)
            : age <= 29 ? .96
            : 1.12;
        return Math.Max(3_000_000, Math.Min(105_000_000, JsRound(FairSalary(overall) * factor / 500_000) * 500_000));
    }
}
