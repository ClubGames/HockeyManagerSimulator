using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var cases=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();var opts=new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase};int count=0;
foreach(var c in cases)
{
    var state=c!["state"]!.AsObject();var notices=new List<PlayoffBracket.Notice>();string? outcome=null;JsonNode? value=null;
    switch(c["action"]!.GetValue<string>())
    {
        case "fullstart":outcome=SeasonSettlement.StartPlayoffs(state, s=>new[]{"Тест обещания"},notices).ToString();break;
        case "awards":value=SeasonSettlement.Awards(state);break;
        case "finish":outcome=SeasonSettlement.Finish(state, s=>new JsonObject{["marker"]="offseason",["phase"]=s["phase"]!.GetValue<string>()},notices)?"Finished":"NoChampion";break;
        case "start":PlayoffBracket.Start(state,c["awards"]!.AsArray());break;
        case "result":var note=PlayoffBracket.RecordResult(state,c["game"]!.AsObject(),c["winner"]!.GetValue<string>());if(note!=null)notices.Add(note);break;
        case "day":outcome=PlayoffBracket.EnsureDay(state,notices).ToString();break;
        default:throw new Exception("Unknown action");
    }
    var actual=new JsonObject{["state"]=state.DeepClone(),["notices"]=JsonSerializer.SerializeToNode(notices,opts),["outcome"]=outcome};
    if(c["action"]!.GetValue<string>()=="awards")actual["value"]=value;
    if(!JsonNode.DeepEquals(actual,c["expected"]))throw new Exception($"playoff case {count}, {c["action"]}:\n{actual}\nexpected\n{c["expected"]}");count++;
}
Console.WriteLine($"Playoff bracket parity: {count} original-source scenarios passed.");
