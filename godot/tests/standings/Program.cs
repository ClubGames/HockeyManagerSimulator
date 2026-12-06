using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Expected reference JSON path");
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));
var root=doc.RootElement;var teams=new Dictionary<string,Standings.Team>();var order=new List<string>();
foreach(var item in root.GetProperty("teams").EnumerateObject()) {
    var t=item.Value;var r=t.GetProperty("record");
    teams[item.Name]=new Standings.Team(item.Name,t.GetProperty("conference").GetString()!,new Standings.Record(
        r.GetProperty("points").GetDouble(),r.GetProperty("w").GetDouble(),r.GetProperty("otw").GetDouble(),r.GetProperty("gf").GetDouble(),r.GetProperty("ga").GetDouble()));
}
foreach(var id in root.GetProperty("teamOrder").EnumerateArray())order.Add(id.GetString()!);
int count=0;
foreach(var pair in root.GetProperty("pairs").EnumerateArray()) {
    var a=teams[pair.GetProperty("a").GetString()!];var b=teams[pair.GetProperty("b").GetString()!];
    Check(pair.GetProperty("sign").GetInt32(),Math.Sign(Standings.Compare(a,b)),"comparison "+count);count++;
}
var ranking=root.GetProperty("ranking");
CheckRanking("all",null);CheckRanking("east","East");CheckRanking("west","West");CheckRanking("empty","unknown");
foreach(var item in root.GetProperty("rounds").EnumerateArray()) Check(item.GetProperty("name").GetString(),Standings.RoundName(item.GetProperty("round").GetInt32()),"round");
Console.WriteLine($"Standings parity: {count} comparisons, 4 ordered standings and playoff labels passed.");
void CheckRanking(string name,string? conference) {
    var actual=Standings.Rank(order,teams,conference);var expected=ranking.GetProperty(name);
    Check(expected.GetArrayLength(),actual.Count,name+" count");
    for(int i=0;i<actual.Count;i++)Check(expected[i].GetString(),actual[i].Id,name+" #"+i);
}
static void Check<T>(T expected,T actual,string label){if(!Equals(expected,actual))throw new Exception($"{label}: expected {expected}, got {actual}");}
