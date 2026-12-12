using System;
using System.IO;
using System.Text.Json;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Fixture required");
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0;
foreach(var test in doc.RootElement.EnumerateArray())
{
 var actual=MatchManpower.Calculate(test.GetProperty("live"),test.GetProperty("sec").GetDouble());var expected=test.GetProperty("expected");var state=expected.GetProperty("state");
 int advantage=state.ValueKind==JsonValueKind.Null?-1:state.ValueKind==JsonValueKind.String?-2:state.GetInt32();
 if(actual.Home!=expected.GetProperty("men")[0].GetInt32()||actual.Away!=expected.GetProperty("men")[1].GetInt32()||actual.Advantage!=advantage||Math.Abs(actual.Remaining-expected.GetProperty("remaining").GetDouble())>1e-8)throw new Exception("Manpower differs at fixture "+count);
 count++;
}
Console.WriteLine($"Manpower: {count} cases matched original live.ts.");
