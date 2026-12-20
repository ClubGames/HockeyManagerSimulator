using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Read-only projection of the original trade block's top eight suggestions.</summary>
public static class CareerTradeMarket
{
    public sealed record Suggestion(string Id,string Team,string Name,string Position,int Age,double Salary,CareerScouting.Estimate Rating);
    private static JsonElement Get(JsonElement o,string k)=>o.ValueKind==JsonValueKind.Object&&o.TryGetProperty(k,out var v)?v:default;
    private static string Str(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.String?Get(o,k).GetString()??"":"";
    private static double Num(JsonElement o,string k,double fallback=0)=>Get(o,k).ValueKind==JsonValueKind.Number?Get(o,k).GetDouble():fallback;
    public static IReadOnlyList<Suggestion> Suggestions(JsonElement state)
    {
        var wants=Get(Get(state,"tradeBlock"),"wants");var positions=Get(wants,"positions");var pos=new HashSet<string>();
        if(positions.ValueKind==JsonValueKind.Array)foreach(var item in positions.EnumerateArray())if(item.ValueKind==JsonValueKind.String)pos.Add(item.GetString()??"");
        double min=Num(wants,"minOvr"),ageMax=Num(wants,"maxAge",40),salMax=Num(wants,"maxSalary");
        if(pos.Count==0&&min<=0&&ageMax>=40&&salMax<=0)return Array.Empty<Suggestion>();
        string user=Str(state,"userTeamId"),season=Str(Get(state,"league"),"season");var teams=Get(state,"teams");var players=Get(state,"players");var knowledge=Get(Get(state,"scouting"),"knowledge");double level=Num(Get(Get(teams,user),"facilities"),"scouting",1);
        var list=new List<Suggestion>();var order=Get(state,"teamOrder");if(order.ValueKind!=JsonValueKind.Array)return list;
        foreach(var teamId in order.EnumerateArray())
        {
            if(teamId.ValueKind!=JsonValueKind.String)continue;string team=teamId.GetString()??"";if(team==user)continue;
            var ids=Get(Get(teams,team),"players");if(ids.ValueKind!=JsonValueKind.Array)continue;
            foreach(var entry in ids.EnumerateArray())
            {
                if(entry.ValueKind!=JsonValueKind.String)continue;string id=entry.GetString()??"";var player=Get(players,id);if(player.ValueKind!=JsonValueKind.Object)continue;
                string position=Str(player,"position");double age=Num(player,"age"),salary=Num(Get(player,"contract"),"salary"),ov=Num(player,"overall");
                var raw=Get(knowledge,id);double k=raw.ValueKind==JsonValueKind.Number?raw.GetDouble():0;
                var rating=CareerScouting.Overall(id,season,(int)ov,k,level,Str(player,"teamId")==user);
                if((pos.Count>0&&!pos.Contains(position))||(min>0&&rating.Value<min)||(ageMax<40&&age>ageMax)||(salMax>0&&salary>salMax))continue;
                list.Add(new Suggestion(id,team,Str(player,"name"),position,(int)age,salary,rating));
            }
        }
        return list.OrderByDescending(p=>p.Rating.Value).Take(8).ToArray();
    }
}
