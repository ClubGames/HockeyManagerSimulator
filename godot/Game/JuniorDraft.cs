using System;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Draft picking and roster placement from dynasty.ts. Prospect generation is not included.</summary>
public static class JuniorDraft
{
    private static readonly string[] NonRussian={"barys","dinamo-mn","shanghai-dragons","kunlun","dynamo-riga"};
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static bool B(JsonObject o,string k)=>o[k]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string k,double fallback=0){if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);}
    private static bool Contains(JsonArray a,string id)=>a.Any(x=>x?.GetValue<string>()==id);
    public static string? CurrentTeam(JsonObject draft)
    {
        var order=A(draft["order"]);int index=(int)N(draft,"pickIndex");
        return B(draft,"completed")||index>=N(draft,"rounds")*order.Count||A(draft["prospects"]).Count==0?null:order[index%order.Count]!.GetValue<string>();
    }
    private static JsonObject? Choose(JsonObject state,JsonObject team,JsonObject draft)
    {
        var prospects=A(draft["prospects"]);if(prospects.Count==0)return null;var players=O(state["players"]);var members=A(team["players"]).Select(x=>players[x!.GetValue<string>()]).OfType<JsonObject>().ToList();
        int g=members.Count(p=>S(p,"position")=="G"),d=members.Count(p=>S(p,"position")=="D");bool russian=!NonRussian.Contains(S(team,"id"));
        var best=O(prospects[0]);double bestScore=-1e9;
        foreach(var node in prospects.Take(12))
        {
            var meta=O(node);if(players[S(meta,"id")!] is not JsonObject p)continue;double score=N(p,"overall")*.55+N(p,"potential")*.48;
            if(S(p,"position")=="G"&&g>=3)score-=8;if(S(p,"position")=="G"&&g<2)score+=5;if(S(p,"position")=="D"&&d<6)score+=3;if(russian&&NationalityRules.IsLegionnaire(S(p,"country")))score-=4;
            if(score>bestScore){bestScore=score;best=meta;}
        }
        return best;
    }
    /// <summary>Applies a user or AI pick and returns its record, or null when no pick remains.</summary>
    public static JsonObject? Pick(JsonObject state,JsonObject draft,string? prospectId=null)
    {
        string? teamId=CurrentTeam(draft);if(teamId==null){draft["completed"]=true;return null;}
        var team=O(O(state["teams"])[teamId]);var prospects=A(draft["prospects"]);
        var meta=(prospectId==null?null:prospects.OfType<JsonObject>().FirstOrDefault(x=>S(x,"id")==prospectId))??Choose(state,team,draft);
        if(meta==null){draft["completed"]=true;return null;}
        string id=S(meta,"id")!;var players=O(state["players"]);int index=(int)N(draft,"pickIndex"),round=index/A(draft["order"]).Count+1;
        for(int i=prospects.Count-1;i>=0;i--)if(S(O(prospects[i]),"id")==id)prospects.RemoveAt(i);draft["pickIndex"]=index+1;
        if(players[id] is JsonObject p)
        {
            double ovr=N(p,"overall"),potential=N(p,"potential");double salary=ovr>=70?12_000_000:ovr>=66?7_500_000:potential>=85?6_000_000:3_500_000;
            p["contract"]=new JsonObject{["salary"]=salary,["years"]=3,["twoWay"]=true};p["rightsTeamId"]=teamId;var members=A(team["players"]);
            int active=0,vhl=0;foreach(var item in members){if(players[item!.GetValue<string>()] is not JsonObject member)continue;if(!B(member,"inVhl")&&!B(member,"inLtir"))active++;if(B(member,"inVhl"))vhl++;}
            if(active<30){p["teamId"]=teamId;p["inVhl"]=active>=23&&ovr<67&&vhl<10;members.Add(id);}
            else if(vhl<10){p["teamId"]=teamId;p["inVhl"]=true;members.Add(id);}
            else{p["teamId"]=null;var free=A(state["freeAgents"]);if(!Contains(free,id))free.Add(id);}
        }
        var rec=new JsonObject{["overallPick"]=index+1,["round"]=round,["teamId"]=teamId,["playerId"]=id};A(draft["picks"]).Add(rec.DeepClone());
        if(index+1>=N(draft,"rounds")*A(draft["order"]).Count||prospects.Count==0)FinalizeRemaining(state,draft);return rec;
    }
    public static void FinalizeRemaining(JsonObject state,JsonObject draft)
    {
        draft["completed"]=true;var prospects=A(draft["prospects"]);var rest=prospects.Select(x=>S(O(x),"id")!).ToArray();prospects.Clear();var players=O(state["players"]);var free=A(state["freeAgents"]);
        for(int i=0;i<rest.Length;i++)if(players[rest[i]] is JsonObject p){if(i<6){if(!Contains(free,rest[i]))free.Add(rest[i]);}else if(string.IsNullOrEmpty(S(p,"teamId")))players.Remove(rest[i]);}
    }
    public static void AdvanceAiToUser(JsonObject state,JsonObject draft)
    {
        int guard=0;while(!B(draft,"completed")&&guard++<200){string? tid=CurrentTeam(draft);if(tid==null||tid==S(state,"userTeamId"))break;Pick(state,draft);}
    }
    public static void AutoComplete(JsonObject state,JsonObject? draft)
    {
        if(draft==null||B(draft,"completed"))return;int guard=0;while(!B(draft,"completed")&&guard++<200)Pick(state,draft);if(!B(draft,"completed"))FinalizeRemaining(state,draft);
    }
}
