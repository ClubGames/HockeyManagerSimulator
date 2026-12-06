using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

// Adapter for the shipped HL mod only; not a general mod loader or a new career.
internal static class BuiltInSeason
{
    internal static SeasonSchedule.Result Generate(IReadOnlyList<LeagueCatalog.Team> teams)
    {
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
        using var roster = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(LeagueCatalog.Base + "roster.json"));
        string season=roster.RootElement.GetProperty("league").GetProperty("season").GetString()!;
        var state=new {
            userTeamId=userId, league=new { season }, day=0,
            teams=teams.ToDictionary(t=>t.Id,t=>new {name=t.Name, @short=t.Short}),
            schedule=schedule.Days.Select(day=>day.Select(g=>new {id=g.Id,day=g.Day,home=g.Home,away=g.Away,played=false,result=(object?)null,kind="regular",seriesId=(int?)null}).ToArray()).ToArray()
        };
        return JsonSerializer.SerializeToElement(state);
    }
}
