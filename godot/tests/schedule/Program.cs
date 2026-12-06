using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Collections.Generic;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Expected fixture");
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0,gameCount=0;
foreach(var c in doc.RootElement.EnumerateArray())
{
    var teams=c.GetProperty("teams").EnumerateArray().Select(t=>new SeasonSchedule.Team(t.GetProperty("id").GetString()!,t.TryGetProperty("conference",out var a)?a.GetString():null,t.TryGetProperty("division",out var b)?b.GetString():null)).ToArray();
    int gp=c.GetProperty("games").GetInt32(),first=c.GetProperty("firstId").GetInt32();string season=c.GetProperty("season").GetString()!;
    List<(int,int)>? breaks=null;if(c.TryGetProperty("breaks",out var br)&&br.ValueKind==JsonValueKind.Array) breaks=br.EnumerateArray().Select(b=>(b[0].GetInt32(),b[1].GetInt32())).ToList();
    var lay=SeasonSchedule.SeasonLayout(gp,season);var expectedLay=c.GetProperty("layout");
    if(lay.Days!=expectedLay.GetProperty("days").GetInt32()||lay.Start!=expectedLay.GetProperty("start").GetInt32()||!lay.Breaks.SequenceEqual(expectedLay.GetProperty("breaks").EnumerateArray().Select(b=>(b[0].GetInt32(),b[1].GetInt32()))))throw new Exception($"layout mismatch {count}");
    var result=SeasonSchedule.Build(teams,gp,first,season,breaks);var expected=c.GetProperty("expected");
    if(result.NextId!=expected.GetProperty("nextId").GetInt32()||result.Days.Count!=expected.GetProperty("days").GetArrayLength())throw new Exception($"counts mismatch {count}: {result.Days.Count}/{result.NextId} expected {expected.GetProperty("days").GetArrayLength()}/{expected.GetProperty("nextId")}");
    int d=0;foreach(var day in expected.GetProperty("days").EnumerateArray())
    {
        var actual=result.Days[d];if(actual.Count!=day.GetArrayLength())throw new Exception($"game count mismatch case {count}, day {d}: {actual.Count} vs {day.GetArrayLength()}");
        int i=0;foreach(var e in day.EnumerateArray()) {var g=actual[i++]; if(g.Id!=e.GetProperty("id").GetInt32()||g.Day!=e.GetProperty("day").GetInt32()||g.Home!=e.GetProperty("home").GetString()||g.Away!=e.GetProperty("away").GetString()) throw new Exception($"game mismatch case {count}, day {d}, index {i-1}: {g} vs {e}");gameCount++;}d++;
    }
    count++;
}
Console.WriteLine($"Schedule parity: {count} seasons, {gameCount} game placements, exact original order and IDs.");
