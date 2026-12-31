using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

// The season calendar preview of the selected league: the shipped HL mod from its own files, a user mod
// through its normalized roster (its calendar file, or one built around its pauses — as a new career gets it).
internal static class BuiltInSeason
{
    private static int Int(System.Text.Json.Nodes.JsonNode n) => n is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<int>(out var i) ? i : (int)n.GetValue<double>();
    internal static SeasonSchedule.Result Generate(IReadOnlyList<LeagueCatalog.Team> teams)
    {
        if (!LeagueCatalog.IsBuiltIn)
        {
            var (days, next) = CareerCreation.Schedule(LeagueCatalog.NormalizedRoster());
            return new SeasonSchedule.Result(days.Select(d => d!.AsArray().Select(g => new SeasonSchedule.Game(Int(g!["id"]!), Int(g["day"]!), g["home"]!.GetValue<string>(), g["away"]!.GetValue<string>())).ToList()).ToList(), next);
        }
        using var roster = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(LeagueCatalog.Base + "roster.json"));
        var league=roster.RootElement.GetProperty("league"); string season=league.GetProperty("season").GetString() ?? throw new FormatException("Нет сезона лиги");
        int games=league.GetProperty("gamesPerTeam").GetInt32();
        using var calendar = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(LeagueCatalog.Base + "schedule.json"));
        var parsed = CalendarFiles.ParseEvents(calendar.RootElement, season);
        if (parsed.Events == null || parsed.Warnings.Count != 0) throw new FormatException("Не удалось прочитать события встроенной лиги");
        var breaks = CalendarFiles.EventBreaks(CalendarFiles.EventsForSeason(parsed.Events, season, season));
        return SeasonSchedule.Build(teams.Select(t=>new SeasonSchedule.Team(t.Id,t.Conference,t.Division)).ToArray(),games,1,season,breaks);
    }
    internal static JsonElement AsCalendarState(IReadOnlyList<LeagueCatalog.Team> teams, string userId, SeasonSchedule.Result schedule)
    {
        string season;
        if (!LeagueCatalog.IsBuiltIn) season = (string?)LeagueCatalog.NormalizedRoster()["season"] ?? "2026/27";
        else { using var roster = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(LeagueCatalog.Base + "roster.json")); season=roster.RootElement.GetProperty("league").GetProperty("season").GetString()!; }
        var state=new {
            userTeamId=userId, league=new { season }, day=0,
            teams=teams.ToDictionary(t=>t.Id,t=>new {name=t.Name, @short=t.Short}),
            schedule=schedule.Days.Select(day=>day.Select(g=>new {id=g.Id,day=g.Day,home=g.Home,away=g.Away,played=false,result=(object?)null,kind="regular",seriesId=(int?)null}).ToArray()).ToArray()
        };
        return JsonSerializer.SerializeToElement(state);
    }
}
