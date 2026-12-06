using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Adapters connecting normalized career JSON to the ported lineup, cap and leadership rules.</summary>
public static class CareerRosterOperations
{
    private static readonly JsonSerializerOptions JsonOptions=new(){PropertyNameCaseInsensitive=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static bool B(JsonObject o,string k)=>o[k]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string k,double fallback=0){if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);}
    private static string[] Ids(JsonNode? n)=>A(n).Select(x=>x!.GetValue<string>()).ToArray();
    private static Dictionary<string,double?> Skills(JsonObject p)
    {
        var skills=new Dictionary<string,double?>();if(p["skills"] is JsonObject obj)foreach(var x in obj)skills[x.Key]=x.Value==null?null:N(obj,x.Key);return skills;
    }
    public static void EnsureCaptains(JsonObject state,JsonObject team)
    {
        var dict=new Dictionary<string,Chemistry.Player>();
        foreach(var item in O(state["players"]))if(item.Value is JsonObject p)dict[item.Key]=new(S(p,"id")??item.Key,S(p,"position")??"",(int)N(p,"age"),N(p,"overall"),N(p,"morale"),N(p,"weight"),S(p,"hand"),Skills(p),p["injury"]!=null,B(p,"inVhl"),B(p,"playingThroughInjury"),N(p,"fatigue"));
        var proxy=new Chemistry.Team{Players=Ids(team["players"]),CaptainId=S(team,"captainId"),AssistantIds=team["assistantIds"] is JsonArray a?a.Select(x=>x!.GetValue<string>()).ToArray():Array.Empty<string>()};
        Chemistry.EnsureCaptains(proxy,dict);team["captainId"]=proxy.CaptainId;var assistants=new JsonArray();foreach(string id in proxy.AssistantIds!)assistants.Add(id);team["assistantIds"]=assistants;
    }
    private static void RebuildLineup(JsonObject state,JsonObject team)
    {
        var capPlayers=new Dictionary<string,CapManagement.Player>();var lineupPlayers=new Dictionary<string,Lineups.Player>();
        foreach(var item in O(state["players"]))if(item.Value is JsonObject p)
        {
            var contract=O(p["contract"]);var injury=p["injury"] as JsonObject;bool? twoWay=contract["twoWay"] is JsonValue v&&v.TryGetValue<bool>(out bool b)?b:null;
            var cp=new ContractRules.Player(N(p,"age"),N(p,"overall"),N(contract,"salary"),N(contract,"years"),twoWay,B(p,"inVhl"),B(p,"inLtir"));
            capPlayers[item.Key]=new(S(p,"id")??item.Key,S(p,"position")??"",N(p,"overall"),cp,injury!=null,injury==null?null:N(injury,"days"),B(p,"playingThroughInjury"));
            lineupPlayers[item.Key]=new(S(p,"id")??item.Key,S(p,"position")??"",(int)N(p,"overall"),(int)N(p,"age"),S(p,"country"),Skills(p),injury!=null,injury==null?null:(int)N(injury,"days"),B(p,"inLtir"),B(p,"playingThroughInjury"),B(p,"inVhl"),N(p,"fatigue"));
        }
        var record=O(team["record"]);string id=S(team,"id")!;var ids=Ids(team["players"]);var capTeam=new CapManagement.Team(id,S(team,"city"),S(team,"name"),ids,N(team,"deadCap"),(int)N(team,"capViolationDays"),(int)N(team,"capViolationGames"),N(record,"capPenaltyPoints"),N(team,"capFinesTotal"));
        var league=O(state["league"]);var opts=CapManagement.LineupConstraints(capTeam,capPlayers,S(state,"phase")??"season",(int)N(state,"day"),N(league,"salaryCap"),(int)N(league,"foreignLimit",NationalityRules.DefaultForeignLimit));
        var input=JsonSerializer.Deserialize<Lineups.Lineup>(O(team["lineup"]).ToJsonString(),JsonOptions)!;
        var result=id==S(state,"userTeamId")?Lineups.Sanitize(input,ids,lineupPlayers,opts):Lineups.Auto(ids,lineupPlayers,opts);
        team["lineup"]=JsonSerializer.SerializeToNode(result,JsonOptions);
    }
    /// <summary>Removes a player from a club and updates leaders, lineup and RFA rights. Invalidates caller's trade cache.</summary>
    public static void ToFreeAgency(JsonObject state,string id,string? keepRightsTeamId,Action clearTradeCache)
    {
        var players=O(state["players"]);if(players[id] is not JsonObject p)return;string? teamId=S(p,"teamId");
        if(!string.IsNullOrEmpty(teamId))
        {
            var t=O(O(state["teams"])[teamId]);var ids=A(t["players"]);for(int i=ids.Count-1;i>=0;i--)if(ids[i]!.GetValue<string>()==id)ids.RemoveAt(i);
            EnsureCaptains(state,t);RebuildLineup(state,t);
        }
        p["teamId"]=null;p["inVhl"]=false;p["inLtir"]=false;p["playingThroughInjury"]=false;p["nmc"]=false;
        p["rightsTeamId"]=!string.IsNullOrEmpty(keepRightsTeamId)&&N(p,"age")<28?keepRightsTeamId:null;p["contract"]=new JsonObject{["salary"]=0,["years"]=0};p.Remove("tradeFlag");p.Remove("talks");
        var free=A(state["freeAgents"]);if(!free.Any(x=>x!.GetValue<string>()==id))free.Add(id);clearTradeCache();
    }
}
