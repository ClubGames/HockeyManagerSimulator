using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Expected fixture file");
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0;
foreach(var fixture in doc.RootElement.EnumerateArray())
{
 var state=fixture.GetProperty("state");var actual=LeagueLeaders.Rank(state,fixture.GetProperty("tab").GetString()!,fixture.GetProperty("scope").GetString()!,fixture.GetProperty("position").GetString()!,fixture.GetProperty("key").GetString()!);
 var expected=fixture.GetProperty("ids").EnumerateArray().Select(x=>x.GetString()).ToArray();if(!actual.Select(x=>x.Id).SequenceEqual(expected))throw new Exception("Leaderboard order mismatch at case "+count);
 if(LeagueLeaders.MinGoalieGames(state)!=fixture.GetProperty("min").GetInt32())throw new Exception("Goalie qualification mismatch");
 var values=fixture.GetProperty("values").EnumerateArray().Select(x=>x.GetDouble()).ToArray();for(int i=0;i<actual.Count;i++)if(Math.Abs(LeagueLeaders.Value(actual[i],fixture.GetProperty("key").GetString()!)-values[i])>1e-10)throw new Exception("Leaderboard statistic mismatch at "+count);
 count++;
}
Console.WriteLine($"League leaders: {count} original comparator, scope and qualification scenarios passed.");
