using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

// Compute only from complete enough data; never normalize or mutate the export.
internal static class LegacyCapData
{
    private static double? Number(JsonElement o,string key)
    {
        var v=Member(o,key);return v.ValueKind==JsonValueKind.Number&&v.TryGetDouble(out var n)&&double.IsFinite(n)&&Math.Abs(n)<=1e15?n:null;
    }
    internal static double? LeagueCap(JsonElement state) => Number(Member(state,"league"),"salaryCap");
    internal static readonly string[] ClubBudgetKeys = {
        "salaryBudget", "playerBudget", "playersBudget", "playerSalaryBudget", "budgetPlayers", "payrollLimit", "wageBudget",
        "salary_budget", "player_budget", "players_budget", "budget_players", "payroll_limit", "wage_budget"
    };
    internal static readonly string[] ClubCapFallbackKeys = {
        "salaryCap", "playerSalaryCap", "salaryLimit", "salary_cap", "salary_limit"
    };
    internal static double? ClubCap(JsonElement state,string? teamId=null)
    {
        teamId??=GetText(state,"userTeamId","");
        var team=Member(Member(state,"teams"),teamId);
        var fin=Member(team,"financials");
        foreach(var key in ClubBudgetKeys) if(Number(team,key) is double v && v>0) return v;
        foreach(var key in ClubBudgetKeys) if(Number(fin,key) is double v && v>0) return v;
        foreach(var key in ClubCapFallbackKeys) if(Number(team,key) is double v && v>0) return v;
        foreach(var key in ClubCapFallbackKeys) if(Number(fin,key) is double v && v>0) return v;
        return null;
    }
    internal static CapManagement.Summary? Read(JsonElement state,string? teamId=null)
    {
        teamId??=GetText(state,"userTeamId","");
        var team=Member(Member(state,"teams"),teamId);var players=Member(state,"players");var league=Member(state,"league");var ids=Member(team,"players");
        double? leagueCap=Number(league,"salaryCap");double? clubCap=ClubCap(state,teamId);
        double? cap=clubCap is double cc ? (leagueCap is double lc && lc>0 ? Math.Min(lc,cc) : cc) : leagueCap;
        int? day=Int(state,"day");string phase=GetText(state,"phase","");
        if(cap==null||day==null||phase is not ("season" or "playoffs" or "offseason")||team.ValueKind!=JsonValueKind.Object||players.ValueKind!=JsonValueKind.Object||ids.ValueKind!=JsonValueKind.Array||ids.GetArrayLength()>2000)return null;
        var members=new List<string>();var pp=new Dictionary<string,CapManagement.Player>();
        foreach(var item in ids.EnumerateArray())
        {
            if(item.ValueKind!=JsonValueKind.String)return null;string id=item.GetString()??"";members.Add(id);var p=Member(players,id);var c=Member(p,"contract");
            var salary=Number(c,"salary");var years=Number(c,"years");var age=Number(p,"age");var overall=Number(p,"overall");var position=Member(p,"position");
            if(p.ValueKind!=JsonValueKind.Object||salary==null||years==null||age==null||overall==null||position.ValueKind!=JsonValueKind.String)return null;
            var two=Member(c,"twoWay");bool? twoWay=two.ValueKind is JsonValueKind.True or JsonValueKind.False?two.GetBoolean():null;
            var injury=Member(p,"injury");if(injury.ValueKind is not (JsonValueKind.Object or JsonValueKind.Null or JsonValueKind.Undefined))return null;
            var days=Number(injury,"days");if(injury.ValueKind==JsonValueKind.Object&&days==null)return null;
            var contract=new ContractRules.Player(age.Value,overall.Value,salary.Value,years.Value,twoWay,Bool(p,"inVhl"),Bool(p,"inLtir"));
            pp[id]=new CapManagement.Player(GetText(p,"id",id),position.GetString()??"",overall.Value,contract,injury.ValueKind==JsonValueKind.Object,days,Bool(p,"playingThroughInjury"));
        }
        var record=Member(team,"record");var info=new CapManagement.Team(GetText(team,"id",teamId),GetText(team,"city",""),GetText(team,"name",""),members,
            Number(team,"deadCap")??0,Int(team,"capViolationDays")??0,Int(team,"capViolationGames")??0,Number(record,"capPenaltyPoints")??0,Number(team,"capFinesTotal")??0);
        return CapManagement.GetSummary(info,pp,phase,day.Value,cap.Value,leagueCap??0,clubCap);
    }
}
