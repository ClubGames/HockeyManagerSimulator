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
        case "career-create":
            var createCoaches=new CoachingManagement.Resources(JsonNode.Parse(File.ReadAllText("godot/assets/reference/coaches.json"))!.AsObject());
            Random(); // JS createGameState consumes a random value for its save ID.
            value=CareerCreation.Create(data,c["team"]!.GetValue<string>(),c["saveId"]!.GetValue<string>(),c["createdAt"]!.GetValue<long>(),Random,createCoaches);break;
        case "coach-normalize":
            var coachRes=new CoachingManagement.Resources(JsonNode.Parse(File.ReadAllText("godot/assets/reference/coaches.json"))!.AsObject());
            value=CoachingManagement.NormalizeCoach(c["raw"],data,coachRes);break;
        case "management":
            var managementRes=new CoachingManagement.Resources(JsonNode.Parse(File.ReadAllText("godot/assets/reference/coaches.json"))!.AsObject());
            CoachingManagement.Ensure(data,managementRes);break;
        case "new-season-real":
            var newRes=new CoachingManagement.Resources(JsonNode.Parse(File.ReadAllText("godot/assets/reference/coaches.json"))!.AsObject());
            var realNews=new List<NewSeasonTransition.Notice>();NewSeasonTransition.Begin(data,Random,newRes,()=>{},realNews);
            value=JsonSerializer.SerializeToNode(realNews,opts);break;
        case "new-season":
            var newSeasonNews=new List<NewSeasonTransition.Notice>();
            NewSeasonTransition.Begin(data,Random, t=>{var m=t["management"]!.AsObject();m["normalizedByTest"]=true;return m;},()=>{},newSeasonNews);
            value=JsonSerializer.SerializeToNode(newSeasonNews,opts);break;
        case "preseason-create":value=PreseasonTournament.Create(data,Random);break;
        case "preseason-table":value=new JsonObject{["table"]=PreseasonTournament.Table(data),["next"]=PreseasonTournament.NextRound(data)};break;
        case "finish-and-start":
            var flowNames=new DraftClassGenerator.NamePools(JsonNode.Parse(File.ReadAllText("godot/assets/reference/junior-names.json"))!.AsObject());
            var flowCoaches=new CoachingManagement.Resources(JsonNode.Parse(File.ReadAllText("godot/assets/reference/coaches.json"))!.AsObject());
            var flowNotes=new List<PlayoffBracket.Notice>();bool flowFinished=CareerSeasonFlow.Finish(data,Random,flowNames,()=>{},flowNotes);
            if(flowFinished){var nextNotes=new List<NewSeasonTransition.Notice>();NewSeasonTransition.Begin(data,Random,flowCoaches,()=>{},nextNotes);foreach(var note in nextNotes)flowNotes.Add(new PlayoffBracket.Notice(note.Type,note.Text,note.Team));}
            value=new JsonObject{["finished"]=flowFinished,["notices"]=JsonSerializer.SerializeToNode(flowNotes,opts)};break;
        case "finish-real":
            var finishNames=new DraftClassGenerator.NamePools(JsonNode.Parse(File.ReadAllText("godot/assets/reference/junior-names.json"))!.AsObject());
            var finishNotes=new List<PlayoffBracket.Notice>();bool finished=CareerSeasonFlow.Finish(data,Random,finishNames,()=>{},finishNotes);
            value=new JsonObject{["finished"]=finished,["notices"]=JsonSerializer.SerializeToNode(finishNotes,opts)};break;
        case "offseason-real":
            var namePools=new DraftClassGenerator.NamePools(JsonNode.Parse(File.ReadAllText("godot/assets/reference/junior-names.json"))!.AsObject());
            var actualNews=new List<OffseasonTransition.Notice>();var actualPlan=OffseasonTransition.Start(data,Random,namePools,()=>{},actualNews);
            value=new JsonObject{["plan"]=actualPlan,["notices"]=JsonSerializer.SerializeToNode(actualNews,opts)};break;
        case "free-agency":
            CareerRosterOperations.ToFreeAgency(data,c["playerId"]!.GetValue<string>(),c["rights"]?.GetValue<string>(),()=>calls++);break;
        case "captains":CareerRosterOperations.EnsureCaptains(data,data["teams"]![c["teamId"]!.GetValue<string>()]!.AsObject());break;
        case "draft-generate":
            var pools=new DraftClassGenerator.NamePools(JsonNode.Parse(File.ReadAllText("godot/assets/reference/junior-names.json"))!.AsObject());
            var order=new List<string>();foreach(var item in c["order"]!.AsArray())order.Add(item!.GetValue<string>());
            value=DraftClassGenerator.Create(data,order,pools,Random);break;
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
    if(!JsonNode.DeepEquals(actual,c["expected"]))throw new Exception($"Development case {count}, {c["action"]}: {Diff(actual,c["expected"],"$")}");count++;
}
Console.WriteLine($"Development, retirement, draft or offseason parity: {count} original-source scenarios passed.");

static string Diff(JsonNode? a,JsonNode? b,string path){
    if(JsonNode.DeepEquals(a,b))return "";
    if(a is JsonObject ao&&b is JsonObject bo){foreach(var kv in ao){if(!bo.ContainsKey(kv.Key))return path+"."+kv.Key+" unexpected";var d=Diff(kv.Value,bo[kv.Key],path+"."+kv.Key);if(d!="")return d;}foreach(var kv in bo)if(!ao.ContainsKey(kv.Key))return path+"."+kv.Key+" missing";}
    if(a is JsonArray aa&&b is JsonArray ba){if(aa.Count!=ba.Count)return path+" count "+aa.Count+" != "+ba.Count;for(int i=0;i<aa.Count;i++){var d=Diff(aa[i],ba[i],path+"["+i+"]");if(d!="")return d;}}
    return path+" "+a+" != "+b;
}
