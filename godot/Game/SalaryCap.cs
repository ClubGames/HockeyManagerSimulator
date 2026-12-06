using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.Game;

/// <summary>Payroll and cap accounting from src/game/cap.ts; suspensions and summaries remain to be ported.</summary>
public static class SalaryCap
{
    public const int GraceDays = 7;
    public const double BuyoutDeadCapShare = .2;
    public const int GamesPerPointDeduction = 5;
    private static double RoundJs(double value) => Math.Floor(value + .5);
    public static double TeamLtirRelief(IEnumerable<string> ids, IReadOnlyDictionary<string, ContractRules.Player> players) {
        double result = 0;
        foreach (var id in ids) if (players.TryGetValue(id, out var p) && !p.InFarm && p.InLtir) result += p.Salary;
        return result;
    }
    public static double BasePayroll(IEnumerable<string> ids, IReadOnlyDictionary<string, ContractRules.Player> players, bool offseason = false) {
        double total = 0;
        foreach (var id in ids) if (players.TryGetValue(id, out var p) && (!offseason || p.ContractYears > 0)) total += p.Salary;
        return total;
    }
    public static double EffectivePayroll(IReadOnlyList<string> ids, IReadOnlyDictionary<string, ContractRules.Player> players, double deadCap = 0, bool offseason = false) {
        double basis = BasePayroll(ids, players, offseason);
        double farm = offseason ? 0 : ContractRules.TeamFarmCapRelief(ids, players);
        double ltir = offseason ? 0 : TeamLtirRelief(ids, players);
        return Math.Max(0, basis - farm - ltir + (offseason ? 0 : deadCap));
    }
    public static double BuyoutDeadCap(double salary) => RoundJs(salary * BuyoutDeadCapShare / 100_000) * 100_000;
    public static double Excess(double effectivePayroll, double cap) => Math.Max(0, effectivePayroll - cap);
    public static double DailyFine(double excess) => excess <= 0 ? 0 : Math.Max(500_000, RoundJs((excess / 170 * 3) / 100_000) * 100_000);
    public static double RecomputePoints(double wins, double otWins, double shootoutWins, double otLosses, double shootoutLosses, double penaltyPoints = 0) =>
        Math.Max(0, 2 * (wins + otWins + shootoutWins) + otLosses + shootoutLosses - penaltyPoints);
}
