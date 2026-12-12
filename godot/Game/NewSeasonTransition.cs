using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace HockeyManagerSimulator.Game;

/// <summary>New-season rollover from offseason.ts. Coaching normalization is supplied by the caller.</summary>
public static class NewSeasonTransition
{
    public sealed record Notice(string Type,string Text,string? Team);
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static bool B(JsonObject o,string k)=>o[k]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string k,double fallback=0){if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);}
    private static double Round(double n)=>Math.Floor(n+.5);
    private static string Group(JsonObject p)=>S(p,"position")=="G"?"G":S(p,"position")=="D"?"D":"F";
    private static double Payroll(JsonObject t,JsonObject players)=>A(t["players"]).Sum(x=>players[x!.GetValue<string>()] is JsonObject p?N(O(p["contract"]),"salary"):0);
    private static int Legionnaires(JsonObject t,JsonObject players)=>A(t["players"]).Count(x=>players[x!.GetValue<string>()] is JsonObject p&&!B(p,"inVhl")&&!B(p,"inLtir")&&NationalityRules.IsLegionnaire(S(p,"country")));
    public static string NextSeason(string s)
    {
        var m=Regex.Match(s,@"^(\d{4})/(\d{2})$");if(!m.Success)return s+" • 2";int year=int.Parse(m.Groups[1].Value)+1;return $"{year}/{(year+1)%100:00}";
    }
    /// <summary>AI signs free agents to fill roster groups with original salary, rights and cap restrictions.</summary>
    public static void FillRoster(JsonObject state,JsonObject team,Func<double> random)
    {
        var players=O(state["players"]);var league=O(state["league"]);double cap=N(league,"salaryCap");string teamId=S(team,"id")!,userId=S(state,"userTeamId")!;
        int? limit=NationalityRules.TeamForeignLimit(teamId,S(team,"city"),S(team,"name"),(int)N(league,"foreignLimit",NationalityRules.DefaultForeignLimit));
        foreach(var (group,min) in new[]{("F",12),("D",6),("G",2)})
        {
            int count=A(team["players"]).Count(x=>Group(O(players[x!.GetValue<string>()]))==group);
            while(count<min)
            {
                int leg=Legionnaires(team,players);var best=A(state["freeAgents"]).Select(x=>players[x!.GetValue<string>()]).OfType<JsonObject>().Where(p=>Group(p)==group&&
                    (string.IsNullOrEmpty(S(p,"rightsTeamId"))||S(p,"rightsTeamId")==teamId||S(p,"rightsTeamId")!=userId)&&
                    (limit==null||!NationalityRules.IsLegionnaire(S(p,"country"))||leg<limit))
                    .OrderByDescending(p=>N(p,"overall")).ThenBy(p=>N(p,"age")).FirstOrDefault();
                if(best==null)break;double salary=Ratings.SalaryDemand(N(best,"overall"),N(best,"age"),N(best,"potential"));
                if(A(team["players"]).Count>=18&&Payroll(team,players)+salary>cap)break;double age=N(best,"age");int max=age>=35?1:age>=32?2:age>=30?3:5;
                int years=1+(int)Math.Floor(random()*Math.Min(3,max));best["contract"]=new JsonObject{["salary"]=salary,["years"]=years};best["teamId"]=teamId;best["rightsTeamId"]=age<28?teamId:null;
                string id=S(best,"id")!;A(team["players"]).Add(id);var free=A(state["freeAgents"]);for(int i=free.Count-1;i>=0;i--)if(free[i]!.GetValue<string>()==id)free.RemoveAt(i);count++;
            }
        }
    }
    /// <summary>Full rollover using the ported coaching normalizer and supplied original data.</summary>
    public static void Begin(JsonObject state,Func<double> random,CoachingManagement.Resources coaching,Action clearTradeCache,List<Notice> notices)
        => Begin(state,random,t=>CoachingManagement.Ensure(t,coaching),clearTradeCache,notices);
    private static JsonObject EmptyRecord()=>new(){["gp"]=0,["w"]=0,["otw"]=0,["sow"]=0,["otl"]=0,["sol"]=0,["l"]=0,["gf"]=0,["ga"]=0,["points"]=0,["streak"]=0,["streakType"]=null,["last"]=new JsonArray()};
    private static void AgeScouting(JsonObject state)
    {
        var scouting=state["scouting"] as JsonObject;if(scouting==null){scouting=new JsonObject();state["scouting"]=scouting;}
        var knowledge=scouting["knowledge"] as JsonObject;if(knowledge==null){knowledge=new JsonObject();scouting["knowledge"]=knowledge;}
        foreach(string id in knowledge.Select(x=>x.Key).ToArray()){double value=Round(N(knowledge,id)*.55);if(value<5)knowledge.Remove(id);else knowledge[id]=value;}
        scouting["assignments"]=new JsonArray();
    }
    private static List<(int From,int To)>? Breaks(JsonObject state)
    {
        if(state["calendarEvents"] is not JsonArray events)return null;var list=new List<CalendarFiles.CalendarEvent>();foreach(var item in events){var e=O(item);list.Add(new(S(e,"type")!,S(e,"title")!,S(e,"note"),S(e,"from")!,S(e,"to")!,S(e,"date")!));}
        string season=S(O(state["league"]),"season")!;return CalendarFiles.EventBreaks(CalendarFiles.EventsForSeason(list,S(state,"calendarEventsSeason")??season,season));
    }
    /// <summary>
    /// Completes the draft, releases expired contracts, resets players/teams, regenerates the calendar,
    /// objectives and preseason. Caller must supply original-equivalent coaching normalization,
    /// cache invalidation and persist returned news. Requires a normalized complete career state.
    /// </summary>
    public static void Begin(JsonObject state,Func<double> random,Func<JsonObject,JsonObject> ensureManagement,Action clearTradeCache,List<Notice> notices)
    {
        if(state["offseason"] is JsonObject plan)
        {
            if(plan["draft"] is JsonObject draft&&!B(draft,"completed"))JuniorDraft.AutoComplete(state,draft);
            foreach(string id in A(plan["expiring"]).Select(x=>x!.GetValue<string>()).ToArray())
            {
                var player=O(state["players"])[id] as JsonObject;string? rights=player!=null&&N(player,"age")<28?S(state,"userTeamId"):null;CareerRosterOperations.ToFreeAgency(state,id,rights,clearTradeCache);
            }
        }
        CareerStatistics.RecordSeasonHistory(state);var teams=O(state["teams"]);var players=O(state["players"]);var user=O(teams[S(state,"userTeamId")!]);string uid=S(user,"id")!;
        foreach(var t in teams.Select(x=>x.Value).OfType<JsonObject>())if(S(t,"id")!=uid)FillRoster(state,t,random);
        foreach(var p in players.Select(x=>x.Value).OfType<JsonObject>())
        {
            p["stats"]=CareerStatistics.EmptyStats();p["injury"]=null;p["inLtir"]=false;p["playingThroughInjury"]=false;p["fatigue"]=0;p.Remove("seasonGrowth");p["morale"]=70+Round(random()*10);p.Remove("talks");
        }
        state["seasonNumber"]=N(state,"seasonNumber")+1;var league=O(state["league"]);league["season"]=NextSeason(S(league,"season")!);CareerStatistics.ResetSeasonSplits(state);
        state["waivers"]=new JsonArray();state["rfaOffers"]=new JsonArray();state["allStar"]=null;
        foreach(var t in teams.Select(x=>x.Value).OfType<JsonObject>())
        {
            var m=ensureManagement(t);m["load"]=10;m["familiarity"]=100;m["focusDays"]=0;m["meetingCooldown"]=0;m["staffCooldown"]=new JsonObject{["head"]=0,["assistant"]=0};m["disciplineDays"]=0;m["trust"]=Math.Max(60,N(m,"trust"));
            t["record"]=EmptyRecord();t["seed"]=null;t["deadCap"]=0;t["capViolationDays"]=0;t["capViolationGames"]=0;t["capFinesTotal"]=0;t["roadStreak"]=0;t["seasonGateRevenue"]=0;
            if(t["tactics"]==null)t["tactics"]=new JsonObject{["forecheck"]="balanced",["style"]="balanced",["pullGoalie"]="normal"};CareerRosterOperations.EnsureCaptains(state,t);CareerRosterOperations.RebuildLineup(state,t);
        }
        var ordered=A(state["teamOrder"]).Select(x=>O(teams[x!.GetValue<string>()])).Select(t=>new SeasonSchedule.Team(S(t,"id")!,S(t,"conference"),S(t,"division"))).ToList();
        var schedule=SeasonSchedule.Build(ordered,(int)N(league,"gamesPerTeam"),1,S(league,"season")!,Breaks(state));var days=new JsonArray();foreach(var day in schedule.Days)
        {
            var games=new JsonArray();foreach(var g in day)games.Add(new JsonObject{["id"]=g.Id,["day"]=g.Day,["home"]=g.Home,["away"]=g.Away,["played"]=false,["result"]=null,["kind"]="regular",["seriesId"]=null});days.Add(games);
        }
        state["schedule"]=days;state["day"]=0;state["nextGameId"]=schedule.NextId;state["phase"]="season";state["playoffs"]=null;state["offseason"]=null;state["offers"]=new JsonArray();state["deadlinePassed"]=false;state["announcedWindows"]=new JsonArray();
        clearTradeCache();BoardGoals.SetGoal(state);AgeScouting(state);state["press"]=null;state["preseason"]=PreseasonTournament.Create(state,random);
        int forwards=0,defenders=0,goalies=0;foreach(var node in A(user["players"])){string g=Group(O(players[node!.GetValue<string>()]));if(g=="F")forwards++;else if(g=="D")defenders++;else goalies++;}
        notices.Add(new("info",$"Стартует сезон {S(league,"season")}. Состав {S(user,"name")}: {forwards} нападающих, {defenders} защитников, {goalies} вратаря. ФОТ: {SeasonSettlement.Money(Payroll(user,players))}. Задача руководства: {S(O(state["board"]),"text")!.ToLowerInvariant()}.",uid));
    }
}
