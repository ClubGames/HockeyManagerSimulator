using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.Game;

/// <summary>Ranking and playoff round labels from src/game/state.ts.</summary>
public static class Standings
{
    public sealed record Record(double Points, double Wins, double OvertimeWins, double GoalsFor, double GoalsAgainst);
    public sealed record Team(string Id, string Conference, Record Record);

    /// <summary>Points, regulation wins, regulation plus overtime wins, goal difference, goals scored.</summary>
    public static int Compare(Team a, Team b)
    {
        Record x = a.Record, y = b.Record;
        int c = y.Points.CompareTo(x.Points);
        if (c != 0) return c;
        c = y.Wins.CompareTo(x.Wins);
        if (c != 0) return c;
        c = (y.Wins + y.OvertimeWins).CompareTo(x.Wins + x.OvertimeWins);
        if (c != 0) return c;
        c = (y.GoalsFor - y.GoalsAgainst).CompareTo(x.GoalsFor - x.GoalsAgainst);
        return c != 0 ? c : y.GoalsFor.CompareTo(x.GoalsFor);
    }
    public static List<Team> Rank(IReadOnlyList<string> teamOrder, IReadOnlyDictionary<string, Team> teams, string? conference = null)
    {
        var result = new List<(Team Team, int Index)>();
        for (int i = 0; i < teamOrder.Count; i++)
        {
            Team team = teams[teamOrder[i]];
            if (conference == null || team.Conference == conference) result.Add((team, i));
        }
        // JavaScript's sort is stable: original teamOrder resolves fully tied teams.
        result.Sort((a, b) => { int c = Compare(a.Team, b.Team); return c != 0 ? c : a.Index.CompareTo(b.Index); });
        var ranked = new List<Team>(result.Count);
        foreach (var entry in result) ranked.Add(entry.Team);
        return ranked;
    }
    public static string RoundName(int round) => round switch {
        0 => "1/8 финала", 1 => "1/4 финала", 2 => "Финал конференции", 3 => "Финал Кубка Гагарина", _ => "Плей-офф"
    };
}
