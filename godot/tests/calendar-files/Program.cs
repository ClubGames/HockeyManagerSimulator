using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using HockeyManagerSimulator.Game;
var options=new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.CamelCase,DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull};
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int cases=0;
foreach(var c in doc.RootElement.EnumerateArray())
{
    string mode=c.GetProperty("mode").GetString()!,season=c.GetProperty("season").GetString()!;object? value;
    try
    {
        if(mode=="date") value=new {day=CalendarFiles.DateToDay(c.GetProperty("date").GetString(),season), iso=CalendarFiles.DayToDate(c.GetProperty("number").GetInt32(),season)};
        else if(mode=="events")
        {
            var events=CalendarFiles.ParseEvents(c.GetProperty("data"),season);
            var shifted=CalendarFiles.EventsForSeason(events.Events,season,c.GetProperty("nextSeason").GetString()!);
            var result=new JsonObject { ["warnings"]=JsonSerializer.SerializeToNode(events.Warnings,options), ["shifted"]=JsonSerializer.SerializeToNode(shifted,options) };
            if(events.Events!=null)result["events"]=JsonSerializer.SerializeToNode(events.Events,options);
            var breaks=CalendarFiles.EventBreaks(shifted);if(breaks!=null)result["breaks"]=JsonSerializer.SerializeToNode(breaks.Select(x=>new[]{x.From,x.To}).ToArray(),options);
            value=result;
        }
        else
        {
            var parsed=CalendarFiles.ParseSchedule(c.GetProperty("data"),c.GetProperty("teams").EnumerateArray().Select(x=>x.GetString()!).ToArray(),season,c.GetProperty("firstId").GetInt32());
            value=new {days=parsed.Days.Select(day=>day.Select(g=>new {id=g.Id,day=g.Day,home=g.Home,away=g.Away,played=false,result=(object?)null,kind="regular",seriesId=(int?)null}).ToArray()).ToArray(),nextId=parsed.NextId,gamesPerTeam=parsed.GamesPerTeam,warnings=parsed.Warnings};
            // Schedule output includes nulls, as the original does.
            var withNull=new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
            var actualSchedule=JsonSerializer.SerializeToNode(value,withNull);var expectedSchedule=JsonNode.Parse(c.GetProperty("expected").GetRawText());
            if(!JsonNode.DeepEquals(actualSchedule,expectedSchedule))throw new Exception($"case {cases} schedule mismatch: {actualSchedule} vs {expectedSchedule}");
            cases++;continue;
        }
    }
    catch(FormatException e) {value=new {error=e.Message};}
    var actual=JsonSerializer.SerializeToNode(value,options);var expected=JsonNode.Parse(c.GetProperty("expected").GetRawText());
    // Explicit null is required for invalid date but absent event fields remain absent.
    if(mode=="date"&&value is not null) actual=JsonSerializer.SerializeToNode(value,new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.CamelCase});
    if(!JsonNode.DeepEquals(actual,expected))throw new Exception($"case {cases} {mode} mismatch: {actual} vs {expected}");cases++;
}
Console.WriteLine($"Calendar files parity: {cases} date, event and schedule cases passed.");
