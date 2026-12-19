using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Veteran retirements, career totals and Hall of Fame from dynasty.ts.</summary>
public static class VeteranRetirements
{
    public sealed record Notice(string Text,string? TeamId);
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static double N(JsonObject o,string k,double fallback=0){if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);}
    private sealed record Totals(double Games,double Goals,double Assists,double Wins,double Shutouts,double Peak);
    private static Totals CareerTotals(JsonObject p,string season)
    {
        var history=A(p["history"]);bool already=history.Count>0&&S(O(history[history.Count-1]),"season")==season;
        var live=already?null:O(p["stats"]);double gp=live==null?0:N(live,"gp"),goals=live==null?0:N(live,"goals"),assists=live==null?0:N(live,"assists"),wins=live==null?0:N(live,"wins"),shutouts=live==null?0:N(live,"shutouts"),peak=N(p,"overall");
        foreach(var node in history){var h=O(node);gp+=N(h,"gp");goals+=N(h,"goals");assists+=N(h,"assists");wins+=N(h,"wins");shutouts+=N(h,"shutouts");if(N(h,"overall")>peak)peak=N(h,"overall");}
        return new(gp,goals,assists,wins,shutouts,peak);
    }
    public static bool ShouldRetire(JsonObject p,Func<double> random)
    {
        double age=N(p,"age"),overall=N(p,"overall");if(age<35)return false;if(age>=42)return true;
        double chance=age==35?.11:age==36?.22:age==37?.36:age==38?.52:age==39?.68:age==40?.82:.92;
        if(overall>=82&&age<=37)chance*=.4;else if(overall<=67)chance+=.2;if(string.IsNullOrEmpty(S(p,"teamId")))chance+=.22;
        return random()<Math.Clamp(chance,.03,.98);
    }
    public static JsonObject HallOfFameEntry(JsonObject state,JsonObject p,bool forceJersey=false,string leagueName="КХЛ")
    {
        string season=S(O(state["league"]),"season")!;var totals=CareerTotals(p,season);string? lastTeam=S(p,"teamId");
        if(lastTeam==null)lastTeam=A(p["history"]).OfType<JsonObject>().Reverse().Select(h=>S(h,"teamId")).FirstOrDefault(x=>!string.IsNullOrEmpty(x));
        var teams=O(state["teams"]);string name=lastTeam!=null&&teams[lastTeam] is JsonObject club?S(club,"name")!:leagueName;
        bool jersey=forceJersey||totals.Peak>=82||(lastTeam==S(state,"userTeamId")&&totals.Peak>=78)||totals.Goals+totals.Assists>=120||totals.Wins>=60;
        return new JsonObject{["id"]=S(p,"id"),["name"]=S(p,"name"),["position"]=S(p,"position"),["number"]=p["number"]?.DeepClone(),["teamId"]=lastTeam,["teamName"]=name,["retiredSeason"]=season,["age"]=N(p,"age"),["peakOverall"]=totals.Peak,["gp"]=totals.Games,["goals"]=totals.Goals,["assists"]=totals.Assists,["wins"]=totals.Wins,["shutouts"]=totals.Shutouts,["jerseyRetired"]=jersey};
    }
    private static void RemoveId(JsonArray arr,string id){for(int i=arr.Count-1;i>=0;i--)if(arr[i]?.GetValue<string>()==id)arr.RemoveAt(i);}
    /// <summary>Mutates players, club memberships, free agents and Hall of Fame; caller must first record season history.</summary>
    public static JsonArray Process(JsonObject state,Func<double> random,List<Notice> notices,string leagueName="КХЛ")
    {
        var hall=state["hallOfFame"] as JsonArray;if(hall==null){hall=new JsonArray();state["hallOfFame"]=hall;}var retired=new JsonArray();var players=O(state["players"]);var teams=O(state["teams"]);var free=A(state["freeAgents"]);
        foreach(string id in players.Select(x=>x.Key).ToArray())
        {
            if(players[id] is not JsonObject p)continue;string? teamId=S(p,"teamId");
            if(string.IsNullOrEmpty(teamId)&&N(p,"age")>=33&&N(p,"overall")<=66&&random()<.65){RemoveId(free,id);players.Remove(id);continue;}
            if(!ShouldRetire(p,random))continue;var total=CareerTotals(p,S(O(state["league"]),"season")!);bool isUser=teamId==S(state,"userTeamId");
            bool notable=isUser||total.Peak>=77||total.Games>=90||total.Goals+total.Assists>=65||total.Wins>=35;var entry=HallOfFameEntry(state,p,false,leagueName);
            if(notable)
            {
                hall.Insert(0,entry.DeepClone());retired.Add(entry.DeepClone());
                if(isUser||total.Peak>=81)
                {
                    string banner=entry["jerseyRetired"]!.GetValue<bool>()?$" Свитер №{p["number"]} поднят под своды арены!":"";
                    notices.Add(new($"Завершение карьеры: {S(p,"name")} ({N(p,"age")} л., «{S(entry,"teamName")}») повесил коньки на гвоздь.{banner}",isUser?S(state,"userTeamId"):S(entry,"teamId")));
                }
            }
            if(teamId!=null&&teams[teamId] is JsonObject t)
            {
                RemoveId(A(t["players"]),id);if(S(t,"captainId")==id)t["captainId"]=null;if(t["assistantIds"] is JsonArray assistants)RemoveId(assistants,id);
            }
            RemoveId(free,id);players.Remove(id);
        }
        while(hall.Count>80)hall.RemoveAt(hall.Count-1);return retired;
    }
}
