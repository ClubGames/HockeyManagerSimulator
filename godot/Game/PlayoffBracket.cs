using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Playoff seeding, series advancement and scheduling from state.ts. Requires normalized
/// career state. This is not finishSeason, match simulation, awards or a career controller.
/// The caller handles start-of-playoff bonuses, promises, awards and announcements, and
/// invokes the season settlement when EnsureDay reports Finished.
/// </summary>
public static class PlayoffBracket
{
    public enum DayOutcome { Waiting, Scheduled, Finished, GuardLimit }
    public sealed record Notice(string Type, string Text, string? Team = null);
    private static readonly string[] Conferences = { "Запад", "Восток" };
    private static JsonObject O(JsonNode? n) => n as JsonObject ?? throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n) => n as JsonArray ?? throw new FormatException("Expected array");
    private static string? S(JsonObject o,string key) => o[key]?.GetValue<string>();
    private static bool B(JsonObject o,string key) => o[key]?.GetValue<bool>() ?? false;
    private static int I(JsonObject o,string key,int fallback=0) => o[key]?.GetValue<int>() ?? fallback;
    private static Standings.Team RankTeam(JsonObject team)
    {
        var r=O(team["record"]);
        return new(S(team,"id")!,S(team,"conference")!,new(I(r,"points"),I(r,"w"),I(r,"otw"),I(r,"gf"),I(r,"ga")));
    }
    internal static List<JsonObject> Rank(JsonObject state,string? conference=null)
    {
        var teams=O(state["teams"]); var list=new List<(JsonObject Team,Standings.Team Rank,int Index)>();int index=0;
        foreach(var entry in A(state["teamOrder"]))
        {
            var team=O(teams[entry!.GetValue<string>()]);
            if(conference==null||S(team,"conference")==conference)list.Add((team,RankTeam(team),index));index++;
        }
        list.Sort((a,b)=>{int c=Standings.Compare(a.Rank,b.Rank);return c!=0?c:a.Index.CompareTo(b.Index);});
        return list.Select(x=>x.Team).ToList();
    }
    private static JsonObject Series(int id,int round,string conf,string high,string low,bool bye=false) => new()
    {
        ["id"]=id,["round"]=round,["conf"]=conf,["high"]=high,["low"]=low,
        ["wins"]=new JsonArray(bye?4:0,0),["games"]=new JsonArray(),["done"]=bye,["winner"]=bye?high:null
    };
    /// <summary>Sets phase, seeds and first-round bracket; awards must be supplied by caller.</summary>
    public static void Start(JsonObject state,JsonArray awards)
    {
        state["phase"]="playoffs";var series=new JsonArray();int id=1;
        foreach(string conf in Conferences)
        {
            var ranked=Rank(state,conf);
            for(int i=0;i<ranked.Count;i++)ranked[i]["seed"]=i+1;
            int k=Math.Min(8,ranked.Count-ranked.Count%2);
            for(int i=0;i<k/2;i++)series.Add(Series(id++,0,conf,S(ranked[i],"id")!,S(ranked[k-1-i],"id")!));
        }
        state["playoffs"]=new JsonObject{["round"]=0,["series"]=series,["champion"]=null,["mvp"]=null,["awards"]=awards.DeepClone()};
    }
    /// <summary>Applies the series-only part of commitResult. Call once for an uncommitted result.</summary>
    public static Notice? RecordResult(JsonObject state,JsonObject game,string winnerId)
    {
        if(S(game,"kind")!="playoff"||game["seriesId"]==null||state["playoffs"] is not JsonObject po)return null;
        var series=A(po["series"]).OfType<JsonObject>().FirstOrDefault(x=>I(x,"id")==I(game,"seriesId"));
        if(series==null)return null;
        int wi=winnerId==S(series,"high")?0:1;var wins=A(series["wins"]);int value=wins[wi]!.GetValue<int>()+1;wins[wi]=value;
        if(value<4||B(series,"done"))return null;
        series["done"]=true;series["winner"]=winnerId;var teams=O(state["teams"]);string loser=winnerId==S(series,"high")?S(series,"low")!:S(series,"high")!;
        return new("playoff",$"{S(O(teams[winnerId]),"name")} выигрывает серию ({Standings.RoundName(I(series,"round"))}) у {S(O(teams[loser]),"name")} — {wins[0]}:{wins[1]}");
    }
    private static void NextRound(JsonObject state,List<Notice> notices)
    {
        var po=O(state["playoffs"]);var series=A(po["series"]);int round=I(po,"round");var previous=series.OfType<JsonObject>().Where(s=>I(s,"round")==round).ToList();
        int id=series.OfType<JsonObject>().Max(s=>I(s,"id"))+1;var teams=O(state["teams"]);var next=new List<JsonObject>();
        if(round<2)
        {
            foreach(string conf in Conferences)
            {
                var winners=previous.Where(s=>S(s,"conf")==conf&&S(s,"winner")!=null).Select(s=>O(teams[S(s,"winner")!])).ToList();
                if(winners.Count==0)winners.Add(Rank(state,conf)[0]);
                winners=winners.Select((team,index)=>(team,index)).OrderBy(x=>I(x.team,"seed",99)).ThenBy(x=>x.index).Select(x=>x.team).ToList();
                while(winners.Count>2)
                {
                    var high=winners[0];var low=winners[^1];winners.RemoveAt(winners.Count-1);winners.RemoveAt(0);
                    next.Add(Series(id++,round+1,conf,S(high,"id")!,S(low,"id")!));
                }
                if(winners.Count==2)next.Add(Series(id++,round+1,conf,S(winners[0],"id")!,S(winners[1],"id")!));
                else if(winners.Count==1)next.Add(Series(id++,round+1,conf,S(winners[0],"id")!,S(winners[0],"id")!,true));
            }
        }
        else
        {
            string? westId=S(previous.FirstOrDefault(s=>S(s,"conf")=="Запад")??new JsonObject(),"winner");
            string? eastId=S(previous.FirstOrDefault(s=>S(s,"conf")=="Восток")??new JsonObject(),"winner");
            var west=westId==null?Rank(state,"Запад")[0]:O(teams[westId]);var east=eastId==null?Rank(state,"Восток")[0]:O(teams[eastId]);
            var high=Standings.Compare(RankTeam(west),RankTeam(east))<=0?west:east;var low=ReferenceEquals(high,west)?east:west;
            next.Add(Series(id++,3,"Финал",S(high,"id")!,S(low,"id")!));
            notices.Add(new("playoff",$"Финал Кубка Гагарина: {S(high,"name")} против {S(low,"name")}. Преимущество площадки у {S(high,"name")}.") );
        }
        foreach(var s in next)series.Add(s);po["round"]=round+1;
    }
    /// <summary>
    /// Schedules at most one new match day, only when the current day is beyond the schedule.
    /// Finished means the original would call finishSeason; caller must perform it once.
    /// Notices are returned for the final pairing; series completion notices come from RecordResult.
    /// </summary>
    public static DayOutcome EnsureDay(JsonObject state,List<Notice> notices)
    {
        var schedule=A(state["schedule"]);if(I(state,"day")<schedule.Count)return DayOutcome.Waiting;
        if(state["playoffs"] is not JsonObject po||S(po,"champion")!=null)return DayOutcome.Waiting;
        for(int guard=0;guard<10;guard++)
        {
            int round=I(po,"round");var active=A(po["series"]).OfType<JsonObject>().Where(s=>I(s,"round")==round&&!B(s,"done")).ToList();
            if(active.Count==0)
            {
                if(round==3)return DayOutcome.Finished;
                NextRound(state,notices);continue;
            }
            int day=schedule.Count;var games=new JsonArray();
            foreach(var series in active)
            {
                int k=A(series["games"]).Count;string high=S(series,"high")!,low=S(series,"low")!;string home=k==0||k==1||k==4||k==6?high:low;
                int id=I(state,"nextGameId");state["nextGameId"]=id+1;
                var game=new JsonObject{["id"]=id,["day"]=day,["home"]=home,["away"]=home==high?low:high,["played"]=false,["result"]=null,["kind"]="playoff",["seriesId"]=I(series,"id")};
                A(series["games"]).Add(id);games.Add(game);
            }
            schedule.Add(games);return DayOutcome.Scheduled;
        }
        return DayOutcome.GuardLimit;
    }
}
