using System;
using System.IO;
using System.Text.Json;
using HockeyManagerSimulator.Game;
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0;
foreach(var c in doc.RootElement.EnumerateArray())
{
 var result=CareerScouting.Overall(c.GetProperty("id").GetString()!,c.GetProperty("season").GetString()!,c.GetProperty("overall").GetInt32(),c.GetProperty("knowledge").GetDouble(),c.GetProperty("level").GetInt32(),c.GetProperty("own").GetBoolean());var e=c.GetProperty("expected");
 if(result.Value!=e.GetProperty("value").GetInt32()||result.Error!=e.GetProperty("err").GetInt32()||result.Exact!=e.GetProperty("exact").GetBoolean()||result.Knowledge!=e.GetProperty("knowledge").GetDouble())throw new Exception($"Scouting case {count}: {result} expected {e}");count++;
}
Console.WriteLine($"Scouting estimate parity: {count} cases passed.");
