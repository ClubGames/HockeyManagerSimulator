using System;
using System.IO;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var fixture=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();int count=0;
foreach(var item in fixture)
{
    var c=item!.AsObject();var state=c["state"]!.AsObject();string action=c["action"]!.GetValue<string>();
    if(action=="ensure")CareerStatistics.EnsureSeasonSplits(state);
    else if(action=="record")CareerStatistics.RecordSeasonHistory(state);
    else if(action=="reset")CareerStatistics.ResetSeasonSplits(state);
    else if(action=="credit")
    {
        var argsNode=c["credit"]!.AsObject();var p=state["players"]![argsNode["id"]!.GetValue<string>()]!.AsObject();
        CareerStatistics.CreditGame(p,argsNode["teamId"]!.GetValue<string>(),argsNode["kind"]!.GetValue<string>(),argsNode["line"]!.AsObject(),argsNode["goalie"]!.GetValue<bool>(),argsNode["won"]!.GetValue<bool>(),argsNode["beyond"]!.GetValue<bool>());
    }
    var players=state["players"]!.AsObject();var projected=new JsonObject();
    foreach(var entry in players)
    {
        var p=entry.Value!.AsObject();var rows=CareerStatistics.CareerRows(state,p);
        projected[entry.Key]=new JsonObject {
            ["stats"]=p["stats"]!.DeepClone(),["seasonSplits"]=p["seasonSplits"]?.DeepClone(),["history"]=p["history"]!.DeepClone(),
            ["rows"]=rows.DeepClone(),["sum"]=CareerStatistics.SumRows(rows),["past"]=CareerStatistics.PastSeasonTotals(p),["clubs"]=CareerStatistics.CareerClubs(state,p)
        };
    }
    var actual=new JsonObject { ["splitsSeason"]=state["splitsSeason"]?.DeepClone(),["players"]=projected };
    if(!JsonNode.DeepEquals(actual,c["expected"]))throw new Exception($"career stats mismatch case {count}:\nactual {actual}\nexpected {c["expected"]}");count++;
}
Console.WriteLine($"Career statistics parity: {count} reconstruction, credit, history and reset scenarios passed.");
