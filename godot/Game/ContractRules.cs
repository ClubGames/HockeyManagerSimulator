using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.Game;

/// <summary>Deterministic roster/contract rules from src/game/khlRules.ts.</summary>
public static class ContractRules
{
    public const int UfaMinAge = 28;
    public const double MaxFarmReliefPerPlayer = 35_000_000;
    public const double FarmReliefShare = .6;
    public const int MaxFarmPlayers = 10;
    public const int WaiverExemptMaxAge = 22;
    public const int WaiverDays = 2;

    // Nullable TwoWay preserves the distinction between absent and explicitly false.
    public sealed record Player(double Age, double Overall, double Salary, double ContractYears,
        bool? TwoWay = null, bool InFarm = false, bool InLtir = false);
    private static double RoundJs(double value) => Math.Floor(value + .5);
    public static bool IsRfaEligibleAge(double age) => age < UfaMinAge;
    public static string PlayerStatusTag(Player p) => IsRfaEligibleAge(p.Age) ? "ОСА" : "НСА";
    public static double QualifyingOfferSalary(Player p) {
        double basis = p.Salary > 0 ? p.Salary * 1.05 : Ratings.FairSalary(p.Overall) * .85;
        return Math.Max(2_000_000, RoundJs(basis / 500_000) * 500_000);
    }
    public static double OfferSheetCompensation(double salary, double overall) {
        double tier = overall >= 83 ? .45 : overall >= 78 ? .32 : overall >= 74 ? .22 : .14;
        return Math.Max(3_000_000, RoundJs(salary * tier / 500_000) * 500_000);
    }
    public static bool CanHaveNoMoveClause(Player p) => p.Age >= UfaMinAge && p.Overall >= 79;
    public static bool CanSignTwoWay(Player p) => p.Age <= 23 || p.Overall <= 76;
    public static bool HasTwoWayContract(Player? p) => p != null && (p.TwoWay ?? (p.Age <= WaiverExemptMaxAge));
    public static bool IsWaiverExempt(Player p) => HasTwoWayContract(p);
    public static double FarmPlayerCapRelief(Player? p) {
        if (p == null || !p.InFarm || p.Salary <= 0) return 0;
        if (HasTwoWayContract(p)) return p.Salary;
        return Math.Min(MaxFarmReliefPerPlayer, RoundJs(p.Salary * FarmReliefShare / 100_000) * 100_000);
    }
    public static double TeamFarmCapRelief(IEnumerable<string> ids, IReadOnlyDictionary<string, Player> players) {
        double relief = 0;
        foreach (var id in ids) relief += FarmPlayerCapRelief(players.TryGetValue(id, out var p) ? p : null);
        return relief;
    }
    public static int ActiveCount(IEnumerable<string> ids, IReadOnlyDictionary<string, Player> players) {
        int count = 0;
        foreach (var id in ids) if (players.TryGetValue(id, out var p) && !p.InFarm && !p.InLtir) count++;
        return count;
    }
    public static int FarmCount(IEnumerable<string> ids, IReadOnlyDictionary<string, Player> players) {
        int count = 0;
        foreach (var id in ids) if (players.TryGetValue(id, out var p) && p.InFarm) count++;
        return count;
    }
}
