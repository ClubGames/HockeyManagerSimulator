using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var cases=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();var options=new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase};int count=0;
bool Same(JsonNode? a,JsonNode? b)
{
    if(a==null||b==null)return a==null&&b==null;
    if(a is JsonValue av&&b is JsonValue bv)
    {
        bool Number(JsonValue v,out double n){if(v.TryGetValue<double>(out n))return true;if(v.TryGetValue<int>(out int i)){n=i;return true;}if(v.TryGetValue<long>(out long l)){n=l;return true;}return false;}
        if(Number(av,out var x)&&Number(bv,out var y))return Math.Abs(x-y)<=1e-12*Math.Max(1,Math.Max(Math.Abs(x),Math.Abs(y)));
        return JsonNode.DeepEquals(a,b);
    }
    if(a is JsonArray aa&&b is JsonArray ba)return aa.Count==ba.Count&&aa.Zip(ba).All(pair=>Same(pair.First,pair.Second));
    if(a is JsonObject ao&&b is JsonObject bo)return ao.Count==bo.Count&&ao.All(pair=>bo.ContainsKey(pair.Key)&&Same(pair.Value,bo[pair.Key]));
    return false;
}
foreach(var c0 in cases)
{
    var c=c0!.AsObject();string action=c["action"]!.GetValue<string>();object actual;
    if(action=="sanitize")
    {
        using var raw=JsonDocument.Parse(c["raw"]?.ToJsonString()??"null");actual=ContractBonuses.Sanitize(raw.RootElement);
    }
    else if(action=="board")
    {
        var state=c["state"]!.AsObject();if(c["setGoal"]!.GetValue<bool>())BoardGoals.SetGoal(state);
        var before=state["board"]!.DeepClone();int place=BoardGoals.ConferencePlace(state);bool? track=BoardGoals.OnTrack(state);
        var verdict=BoardGoals.Evaluate(state,c["place"]!.GetValue<int>(),c["madePlayoffs"]!.GetValue<bool>(),c["roundsWon"]!.GetValue<int>());
        actual=new {boardBefore=before,place,track,verdict,boardAfter=state["board"]!.DeepClone()};
    }
    else
    {
        var state=c["state"]!.AsObject();string kind=c["kind"]!.GetValue<string>(),teamId=c["teamId"]!.GetValue<string>();int target=c["target"]!.GetValue<int>();string? id=c["playerId"]?.GetValue<string>();var p=id==null?null:state["players"]![id] as JsonObject;
        var bonus=new ContractBonuses.Bonus(kind,target,1);
        if(action=="calculate")actual=new {kinds=ContractBonuses.KindsFor(p==null?null:p["position"]!.GetValue<string>()),targets=ContractBonuses.Targets(kind,c["gamesPerTeam"]!.GetValue<double>()),text=ContractBonuses.Text(kind,target),strength=ContractBonuses.StrengthFraction(state,teamId),rank=p==null?(int?)null:ContractBonuses.DepthRank(state,p,teamId),chance=ContractBonuses.Chance(state,kind,target,teamId,p),earned=ContractBonuses.Earned(state,bonus,teamId,p)};
        else {var result=ContractBonuses.Settle(state,c["stage"]!.GetValue<string>());actual=new {result,budget=state["teams"]![teamId]!["budget"]!.GetValue<double>()};}
    }
    var got=JsonSerializer.SerializeToNode(actual,options);if(!Same(got,c["expected"]))throw new Exception($"bonuses {action} case {count}:\n{got}\nvs\n{c["expected"]}");count++;
}
Console.WriteLine($"Contract bonuses parity: {count} original-source scenarios passed.");
