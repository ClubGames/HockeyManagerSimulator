using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var cases=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();var opts=new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase};int count=0;
foreach(var c in cases)
{
    uint seed=c!["seed"]!.GetValue<uint>();int calls=0;double Random(){seed=unchecked(seed*1664525+1013904223);calls++;return seed/4294967296.0;}
    var data=c["input"]!.AsObject();JsonNode? value=null;
    switch(c["action"]!.GetValue<string>()){
        case "offseason":
            var osNotes=new List<OffseasonTransition.Notice>();
            var plan=OffseasonTransition.Start(data,Random,
                (state,team)=>team["testCaptainCalls"]=(team["testCaptainCalls"]?.GetValue<int>()??0)+1,
                (state,id,rights)=>{
                    var p=state["players"]![id]!.AsObject();var tid=p["teamId"]?.GetValue<string>();
                    if(tid!=null){var roster=state["teams"]![tid]!["players"]!.AsArray();for(int i=roster.Count-1;i>=0;i--)if(roster[i]!.GetValue<string>()==id)roster.RemoveAt(i);}
                    p["teamId"]=null;p["inVhl"]=false;p["inLtir"]=false;p["playingThroughInjury"]=false;p["nmc"]=false;p["rightsTeamId"]=rights;p["contract"]=new JsonObject{["salary"]=0,["years"]=0};p.Remove("tradeFlag");p.Remove("talks");
                    var free=state["freeAgents"]!.AsArray();bool has=false;foreach(var item in free)if(item!.GetValue<string>()==id)has=true;if(!has)free.Add(id);
                },
                (state,order)=>{var a=new JsonArray();foreach(var id in order)a.Add(id);return new JsonObject{["rounds"]=2,["order"]=a,["completed"]=false};},()=>{},osNotes);
            value=new JsonObject{["plan"]=plan,["notices"]=JsonSerializer.SerializeToNode(osNotes,opts)};break;
        case "draft-pick":value=JuniorDraft.Pick(data,data["draft"]!.AsObject(),c["prospect"]?.GetValue<string>());break;
        case "draft-current":value=JsonValue.Create(JuniorDraft.CurrentTeam(data["draft"]!.AsObject()));break;
        case "draft-advance":JuniorDraft.AdvanceAiToUser(data,data["draft"]!.AsObject());break;
        case "draft-auto":JuniorDraft.AutoComplete(data,data["draft"]!.AsObject());break;
        case "draft-finalize":JuniorDraft.FinalizeRemaining(data,data["draft"]!.AsObject());break;
        case "retire-check":value=JsonValue.Create(VeteranRetirements.ShouldRetire(data,Random));break;
        case "hall":value=VeteranRetirements.HallOfFameEntry(data,c["player"]!.AsObject(),c["force"]!.GetValue<bool>());break;
        case "retire":var notes=new List<VeteranRetirements.Notice>();var retired=VeteranRetirements.Process(data,Random,notes);value=new JsonObject{["retired"]=retired,["notices"]=JsonSerializer.SerializeToNode(notes,opts)};break;
        case "progress":YouthDevelopment.Progress(data,Random);break;
        case "weekly":value=JsonSerializer.SerializeToNode(YouthDevelopment.StepWeek(data,Random),opts);break;
        case "plan":value=new JsonObject{["plan"]=YouthDevelopment.PlayerPlan(data).Id,["recommend"]=YouthDevelopment.Recommend(data)};break;
        default:throw new Exception("Unknown action");
    }
    var actual=new JsonObject{["data"]=data.DeepClone(),["value"]=value,["calls"]=calls};
    if(!JsonNode.DeepEquals(actual,c["expected"]))throw new Exception($"Development case {count}, {c["action"]}: {actual} != {c["expected"]}");count++;
}
Console.WriteLine($"Development, retirement, draft or offseason parity: {count} original-source scenarios passed.");
