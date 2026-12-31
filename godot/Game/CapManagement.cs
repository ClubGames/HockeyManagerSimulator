using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyManagerSimulator.Game;

/// <summary>Cap summary and lineup restrictions from cap.ts and ai.ts.</summary>
public static class CapManagement
{
    public sealed record Player(string Id,string Position,double Overall,ContractRules.Player Contract,bool Injured=false,double? InjuryDays=null,bool PlayingThroughInjury=false);
    public sealed record Team(string Id,string? City,string? Name,IReadOnlyList<string> Players,double DeadCap=0,int ViolationDays=0,int ViolationGames=0,double PenaltyPoints=0,double FinesTotal=0);
    public sealed record Summary(double BasePayroll,double VhlRelief,double LtirRelief,double DeadCap,double TotalPayroll,double Cap,double LeagueCap,double? ClubCap,double Debt,double Space,double Excess,bool Over,bool SanctionsActive,int GraceDaysLeft,string[] SuspendedIds,double DailyFine,int ViolationDays,int ViolationGames,double PointsDeducted,double FinesTotal);
    private static Dictionary<string,ContractRules.Player> Contracts(IReadOnlyDictionary<string,Player> players)=>players.ToDictionary(x=>x.Key,x=>x.Value.Contract);
    private static bool Available(Player p,string phase)=>!p.Contract.InFarm&&!p.Contract.InLtir&&(!p.Injured||(phase=="playoffs"&&p.PlayingThroughInjury&&p.InjuryDays<=6));
    public static string[] SuspendedPlayers(Team team,IReadOnlyDictionary<string,Player> players,string phase,int day,double cap)
    {
        if(phase=="offseason"||day<SalaryCap.GraceDays)return Array.Empty<string>();
        double excess=SalaryCap.Excess(SalaryCap.EffectivePayroll(team.Players,Contracts(players),team.DeadCap,phase=="offseason"),cap);if(excess<=0)return Array.Empty<string>();
        var available=team.Players.Where(players.ContainsKey).Select(id=>players[id]).Where(p=>Available(p,phase)).ToList();
        int goalies=available.Count(p=>p.Position=="G");double covered=0;var blocked=new List<string>();
        foreach(var p in available.Where(p=>p.Contract.Salary>0).OrderByDescending(p=>p.Contract.Salary).ThenBy(p=>p.Overall))
        {
            if(covered>=excess)break;
            if(p.Position=="G"&&goalies<=1)continue;
            if(p.Position=="G")goalies--;blocked.Add(p.Id);covered+=p.Contract.Salary;
        }
        return blocked.ToArray();
    }
    public static Summary GetSummary(Team team,IReadOnlyDictionary<string,Player> players,string phase,int day,double cap,double leagueCap,double? clubCap=null)
    {
        bool off=phase=="offseason";var contracts=Contracts(players);double basis=SalaryCap.BasePayroll(team.Players,contracts,off);
        double farm=off?0:ContractRules.TeamFarmCapRelief(team.Players,contracts),ltir=off?0:SalaryCap.TeamLtirRelief(team.Players,contracts),dead=off?0:team.DeadCap;
        double payroll=Math.Max(0,basis-farm-ltir+dead),excess=SalaryCap.Excess(payroll,cap);bool over=excess>0,active=over&&!off&&day>=SalaryCap.GraceDays;
        double debt=clubCap is double cc?Math.Max(0,payroll-cc):0;
        return new(basis,farm,ltir,dead,payroll,cap,leagueCap,clubCap,debt,cap-payroll,excess,over,active,phase=="season"?Math.Max(0,SalaryCap.GraceDays-day):0,
            active?SuspendedPlayers(team,players,phase,day,cap):Array.Empty<string>(),over&&!off?SalaryCap.DailyFine(excess):0,team.ViolationDays,team.ViolationGames,team.PenaltyPoints,team.FinesTotal);
    }
    /// <summary>Builds the exact cap/foreign/phase constraints required by lineup preparation.</summary>
    public static Lineups.Constraints LineupConstraints(Team team,IReadOnlyDictionary<string,Player> players,string phase,int day,double cap,int leagueForeignLimit=NationalityRules.DefaultForeignLimit)=>
        new(NationalityRules.TeamForeignLimit(team.Id,team.City,team.Name,leagueForeignLimit),SuspendedPlayers(team,players,phase,day,cap).ToHashSet(),phase);
}
