using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Leaderboard filters, thresholds and ordering from Leaders.tsx. Statistics are season totals, including playoffs.</summary>
public static class LeagueLeaders
{
    public sealed record Player(string Id,string Name,string TeamId,string Position,JsonElement Stats);
    private static JsonElement Get(JsonElement o,string k)=>o.ValueKind==JsonValueKind.Object&&o.TryGetProperty(k,out var v)?v:default;
    private static string S(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.String?Get(o,k).GetString()??"":"";
    public static double N(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.Number&&Get(o,k).TryGetDouble(out var n)&&double.IsFinite(n)?n:0;
    public static int MinGoalieGames(JsonElement state)
    {
        var teams=Get(state,"teams");var order=Get(state,"teamOrder");double max=0;
        if(order.ValueKind==JsonValueKind.Array)foreach(var id in order.EnumerateArray())if(id.ValueKind==JsonValueKind.String)max=Math.Max(max,N(Get(Get(teams,id.GetString()??""),"record"),"gp"));
        return (int)Math.Max(1,Math.Ceiling(max*.25));
    }
    public static double Points(Player p)=>N(p.Stats,"goals")+N(p.Stats,"assists");
    public static double SaveRate(Player p)=>N(p.Stats,"shotsAgainst")>0?N(p.Stats,"saves")/N(p.Stats,"shotsAgainst"):0;
    public static double GoalsAgainstAverage(Player p)=>N(p.Stats,"minutes")>0?(N(p.Stats,"shotsAgainst")-N(p.Stats,"saves"))*60/N(p.Stats,"minutes"):99;
    public static double Value(Player p,string key)=>key switch {
        "points"=>Points(p),"goals"=>N(p.Stats,"goals"),"assists"=>N(p.Stats,"assists"),"plusMinus"=>N(p.Stats,"plusMinus"),"pim"=>N(p.Stats,"pim"),"shots"=>N(p.Stats,"shots"),
        "pct"=>N(p.Stats,"shots")>=20?N(p.Stats,"goals")/N(p.Stats,"shots"):-1,"ppg"=>N(p.Stats,"gp")>=5?Points(p)/N(p.Stats,"gp"):-1,"gp"=>N(p.Stats,"gp"),
        "sv"=>SaveRate(p),"gaa"=>-GoalsAgainstAverage(p),"wins"=>N(p.Stats,"wins"),"shutouts"=>N(p.Stats,"shutouts"),"saves"=>N(p.Stats,"saves"),_=>throw new ArgumentException("Unknown leader statistic")};
    public static IReadOnlyList<Player> Rank(JsonElement state,string tab,string scope,string position,string key,int limit=40)
    {
        if(tab is not ("skaters" or "goalies")||scope is not ("all" or "mine" or "Запад" or "Восток")||position is not ("ALL" or "F" or "D")||limit<0||limit>1000)throw new ArgumentException("Invalid leaderboard filter");
        if(tab=="skaters"&&!new[]{"points","goals","assists","plusMinus","pim","shots","pct","ppg","gp"}.Contains(key)||tab=="goalies"&&!new[]{"sv","gaa","wins","shutouts","gp","saves"}.Contains(key))throw new ArgumentException("Invalid leaderboard statistic");
        var people=Get(state,"players");var teams=Get(state,"teams");string user=S(state,"userTeamId");if(people.ValueKind!=JsonValueKind.Object)return Array.Empty<Player>();
        var players=new List<Player>();foreach(var item in people.EnumerateObject())
        {
            var p=item.Value;string team=S(p,"teamId"),pos=S(p,"position");var st=Get(p,"stats");
            if(team.Length==0||N(st,"gp")<=0||(tab=="goalies")!=(pos=="G"))continue;
            if(scope!="all"&&(scope=="mine"?team!=user:S(Get(teams,team),"conference")!=scope))continue;
            if(tab=="skaters"&&(position=="D"?pos!="D":position=="F"&&pos is not ("C" or "LW" or "RW")))continue;
            players.Add(new Player(item.Name,S(p,"name"),team,pos,st));
        }
        if(tab=="skaters")return players.OrderByDescending(p=>Value(p,key)).ThenByDescending(Points).ThenByDescending(p=>N(p.Stats,"goals")).ThenBy(p=>N(p.Stats,"gp")).Take(limit).ToArray();
        bool rate=key is "sv" or "gaa";int min=MinGoalieGames(state);
        return players.OrderByDescending(p=>rate&&N(p.Stats,"gp")>=min?1:0).ThenByDescending(p=>Value(p,key)).ThenByDescending(p=>N(p.Stats,"wins")).Take(limit).ToArray();
    }
}
