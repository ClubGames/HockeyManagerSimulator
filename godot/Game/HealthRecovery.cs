using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>The goalie-rest and injury-recovery portion of state.ts postDay, not the entire daily simulation.</summary>
public static class HealthRecovery
{
    public sealed record Notice(string Type,string Text,string? Team);
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static bool B(JsonObject o,string k)=>o[k]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string k)
    {
        if (o[k] is not JsonValue v) return 0;
        if (v.TryGetValue<double>(out var d)) return d;
        if (v.TryGetValue<int>(out var i)) return i;
        if (v.TryGetValue<long>(out var l)) return l;
        if (v.TryGetValue<float>(out var f)) return f;
        if (v.TryGetValue<decimal>(out var m)) return (double)m;
        throw new FormatException("Expected numeric field " + k);
    }
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    public static int CalendarStep(int day,int regularDays)
    {
        if(day<=0)return 1;int count=Math.Max(1,regularDays);
        int Offset(int d)=>d<count?d:count+1+(d-count)*2;
        return Math.Max(1,Offset(day)-Offset(day-1));
    }
    public static List<Notice> Apply(JsonObject state,int calStep)
    {
        int day=(int)N(state,"day");string? user=S(state,"userTeamId");var players=O(state["players"]);var teams=O(state["teams"]);var schedule=A(state["schedule"]);
        var notices=new List<Notice>();var played=new HashSet<string>();
        if(day>0&&day<=schedule.Count&&schedule[day-1] is JsonArray games)foreach(var g in games.OfType<JsonObject>())
        {
            if(g["result"] is not JsonObject result)continue;
            foreach(var key in new[]{"homeGoalie","awayGoalie"}) {string? id=S(result,key);if(!string.IsNullOrEmpty(id))played.Add(id);}
        }
        foreach(var e in players)
        {
            if(e.Value is not JsonObject p||S(p,"position")!="G"||N(p,"fatigue")<=0||played.Contains(S(p,"id")??""))continue;
            int level=1;string? team=S(p,"teamId");
            if(!string.IsNullOrEmpty(team)&&teams[team] is JsonObject t&&t["facilities"] is JsonObject f&&f["medical"]!=null)level=(int)N(f,"medical");
            p["fatigue"]=Math.Max(0,N(p,"fatigue")-MedicalRules.MedicalGoalieRestRecovery(level));
        }
        foreach(var e in players)
        {
            if(e.Value is not JsonObject p||p["injury"] is not JsonObject injury)continue;
            bool justSustained=injury["daySustained"]!=null&&N(injury,"daySustained")==day-1;
            int tick=justSustained?Math.Max(0,calStep-1):calStep;if(tick<=0)continue;
            double days=N(injury,"days")-tick;injury["days"]=days;
            if(days<=0)
            {
                p["injury"]=null;p["playingThroughInjury"]=false;
                if(S(p,"teamId")==user)
                {
                    string name=S(p,"name")??"";
                    string text=B(p,"inLtir")?$"{name} полностью восстановился! Выведите игрока из ДСБТ во вкладке «Состав» (нужно место под потолком зарплат).":$"{name} восстановился после травмы и готов играть.";
                    notices.Add(new Notice("injury",text,user));
                }
                else if(B(p,"inLtir"))p["inLtir"]=false;
            }
        }
        return notices;
    }
}
