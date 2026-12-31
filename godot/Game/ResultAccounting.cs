using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Deterministic accounting fragment of commitResult, not a match simulator or full commitResult.</summary>
public static class ResultAccounting
{
    public sealed record Notice(string Type,string Text,string? Team);
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static bool B(JsonObject o,string k)=>o[k]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string k,double fallback=0)
    {
        if(o[k] is not JsonValue v)return fallback;
        if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected numeric "+k);
    }
    private static double Round(double n)=>Math.Floor(n+.5);
    private static string[] Ids(JsonNode? n)=>A(n).Select(x=>x!.GetValue<string>()).ToArray();
    private static void ApplyRecord(JsonObject team,double gf,double ga,bool beyond,bool so,bool win)
    {
        var r=O(team["record"]);r["gp"]=N(r,"gp")+1;r["gf"]=N(r,"gf")+gf;r["ga"]=N(r,"ga")+ga;string code;
        if(win)
        {
            r["points"]=N(r,"points")+2;
            if(!beyond){r["w"]=N(r,"w")+1;code="В";}else if(so){r["sow"]=N(r,"sow")+1;code="ВБ";}else{r["otw"]=N(r,"otw")+1;code="ВОТ";}
            r["streak"]=S(r,"streakType")=="W"?N(r,"streak")+1:1;r["streakType"]="W";
        }
        else
        {
            if(beyond){string k=so?"sol":"otl";r[k]=N(r,k)+1;r["points"]=N(r,"points")+1;code=so?"ПБ":"ПОТ";}
            else{r["l"]=N(r,"l")+1;code="П";}
            r["streak"]=S(r,"streakType")=="L"?N(r,"streak")+1:1;r["streakType"]="L";
        }
        var last=A(r["last"]);last.Add(code);if(last.Count>10)last.RemoveAt(0);
    }
    private static Dictionary<string,CapManagement.Player> CapPlayers(JsonObject players)
    {
        var result=new Dictionary<string,CapManagement.Player>();
        foreach(var entry in players)
        {
            if(entry.Value is not JsonObject p)continue;var contract=O(p["contract"]);bool? tw=contract["twoWay"] is JsonValue v&&v.TryGetValue<bool>(out bool b)?b:null;
            var cp=new ContractRules.Player(N(p,"age"),N(p,"overall"),N(contract,"salary"),N(contract,"years"),tw,B(p,"inVhl"),B(p,"inLtir"));
            var injury=p["injury"] as JsonObject;
            result[entry.Key]=new(S(p,"id")??entry.Key,S(p,"position")??"",N(p,"overall"),cp,injury!=null,injury==null?null:(double?)N(injury,"days"),B(p,"playingThroughInjury"));
        }
        return result;
    }
    private static CapManagement.Team CapTeam(JsonObject team)
    {
        var record=O(team["record"]);return new(S(team,"id")!,S(team,"city"),S(team,"name"),Ids(team["players"]),N(team,"deadCap"),(int)N(team,"capViolationDays"),(int)N(team,"capViolationGames"),N(record,"capPenaltyPoints"),N(team,"capFinesTotal"));
    }
    private static void RecordChemistry(JsonObject team)
    {
        var opts=new JsonSerializerOptions{PropertyNameCaseInsensitive=true};var lineup=JsonSerializer.Deserialize<Lineups.Lineup>(O(team["lineup"]).ToJsonString(),opts)!;
        var map=new Dictionary<string,double>();if(team["chemGP"] is JsonObject gp)foreach(var kv in gp)if(kv.Value is JsonValue)map[kv.Key]=N(gp,kv.Key);
        var proxy=new Chemistry.Team {ChemGP=map};Chemistry.RecordLineupGames(proxy,lineup);var obj=new JsonObject();foreach(var kv in proxy.ChemGP!)obj[kv.Key]=kv.Value;team["chemGP"]=obj;
    }
    /// <param name="farEastHome">Result of the original isFarEastClub for the home team.</param>
    /// <param name="derbyMoraleMultiplier">Original derby morale multiplier, or 1 for a non-derby.</param>
    /// <remarks>Mutates normalized state, game and players; caller must only apply an uncommitted game once. Includes the playoff series result, but excludes revenue, injuries, coaching, scouting, press and other commitResult effects. Do not also call PlayoffBracket.RecordResult for this game.</remarks>
    public static List<Notice> Apply(JsonObject state,JsonObject game,JsonObject result,bool farEastHome,double derbyMoraleMultiplier=1,string leagueName="ХЛ")
    {
        var notices=new List<Notice>();var teams=O(state["teams"]);var players=O(state["players"]);string homeId=S(game,"home")!,awayId=S(game,"away")!;
        var home=O(teams[homeId]);var away=O(teams[awayId]);var league=O(state["league"]);string phase=S(state,"phase")??"season";int day=(int)N(state,"day");
        game["played"]=true;game["result"]=result.DeepClone();bool beyond=B(result,"ot")||B(result,"so"),so=B(result,"so"),homeWon=N(result,"homeScore")>N(result,"awayScore");
        RecordChemistry(home);RecordChemistry(away);home["roadStreak"]=0;away["roadStreak"]=N(away,"roadStreak")+(farEastHome?2:1);
        if(S(game,"kind")=="regular")
        {
            ApplyRecord(home,N(result,"homeScore"),N(result,"awayScore"),beyond,so,homeWon);ApplyRecord(away,N(result,"awayScore"),N(result,"homeScore"),beyond,so,!homeWon);
            var capPlayers=CapPlayers(players);double cap=N(league,"salaryCap");
            foreach(var (id,t) in new[]{(homeId,home),(awayId,away)})
            {
                var summary=CapManagement.GetSummary(CapTeam(t),capPlayers,phase,day,cap,cap);
                if(!summary.SanctionsActive)continue;int count=(int)N(t,"capViolationGames")+1;t["capViolationGames"]=count;
                if(count%SalaryCap.GamesPerPointDeduction!=0)continue;
                var r=O(t["record"]);double penalty=N(r,"capPenaltyPoints")+2;r["capPenaltyPoints"]=penalty;
                r["points"]=SalaryCap.RecomputePoints(N(r,"w"),N(r,"otw"),N(r,"sow"),N(r,"otl"),N(r,"sol"),penalty);
                notices.Add(new("info",$"Санкции {leagueName}: с клуба «{S(t,"name")}» снято 2 турнирных очка за проведение {count} матчей с превышением потолка зарплат!",id));
            }
        }
        string winner=homeWon?homeId:awayId;var homeDressed=Ids(result["homeDressed"]).ToHashSet();
        foreach(var entry in O(result["lines"]))
        {
            if(players[entry.Key] is not JsonObject p||entry.Value is not JsonObject line)continue;
            bool goalie=S(p,"position")=="G";string teamId=homeDressed.Contains(entry.Key)?homeId:awayId;var club=O(teams[teamId]);bool won=teamId==winner;
            if(goalie&&N(line,"minutes")==0){p["fatigue"]=Math.Max(0,N(p,"fatigue")-4);continue;}
            CareerStatistics.CreditGame(p,teamId,S(game,"kind")=="playoff"?"playoff":"regular",line,goalie,won,beyond);
            if(goalie)
            {
                double shots=N(line,"shotsAgainst"),load=19+(shots>=34?5:shots>=28?2:0)+(teamId==awayId&&farEastHome?4:0);
                p["fatigue"]=Math.Clamp(N(p,"fatigue")+Round(load*Math.Clamp(N(line,"minutes")/60,.35,1)),0,96);
            }
            string? captain=S(club,"captainId");bool steady=captain!=null&&players[captain] is JsonObject c&&c["injury"]==null&&N(c,"morale")>=70;
            double swing=won?3:beyond?-1:steady?-2:-3;p["morale"]=Math.Clamp(N(p,"morale")+Round(swing*derbyMoraleMultiplier)+N(line,"goals")*2+N(line,"assists"),30,99);
        }
        var seriesNotice=PlayoffBracket.RecordResult(state,game,winner);
        if(seriesNotice!=null)notices.Add(new(seriesNotice.Type,seriesNotice.Text,seriesNotice.Team));
        return notices;
    }
}
