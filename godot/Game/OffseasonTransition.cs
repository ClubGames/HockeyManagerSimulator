using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Orchestrates the ported portion of startOffseason; caller supplies remaining career services.</summary>
public static class OffseasonTransition
{
    public sealed record Notice(string Type,string Text,string? Team);
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static bool B(JsonObject o,string k)=>o[k]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string k,double fallback=0){if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);}
    private static int Active(JsonObject team,JsonObject players)=>A(team["players"]).Count(x=>players[x!.GetValue<string>()] is JsonObject p&&!B(p,"inVhl")&&!B(p,"inLtir"));
    private static double Payroll(JsonObject team,JsonObject players)=>A(team["players"]).Sum(x=>players[x!.GetValue<string>()] is JsonObject p?N(O(p["contract"]),"salary"):0);
    private static int Legionnaires(JsonObject team,JsonObject players)=>A(team["players"]).Count(x=>players[x!.GetValue<string>()] is JsonObject p&&!B(p,"inVhl")&&!B(p,"inLtir")&&NationalityRules.IsLegionnaire(S(p,"country")));
    /// <summary>
    /// Records history, retires and develops players, processes contracts, then creates a draft.
    /// This is not yet standalone: the caller must provide the original-equivalent captain,
    /// free-agency/lineup and draft-generation services, plus the shared random stream. The
    /// draft factory is responsible for populating players and advancing AI picks to the user.
    /// Free-agency callbacks must preserve source behaviour including cache invalidation.
    /// Returned notices must be inserted into the game's news store in order.
    /// </summary>
    public static JsonObject Start(JsonObject state,Func<double> random,Action<JsonObject,JsonObject> ensureCaptains,
        Action<JsonObject,string,string?> toFreeAgency,Func<JsonObject,IReadOnlyList<string>,JsonObject> createDraft,Action clearTradeCache,List<Notice> notices,string leagueName="КХЛ")
    {
        CareerStatistics.RecordSeasonHistory(state);state["waivers"]=new JsonArray();state["rfaOffers"]=new JsonArray();var teams=O(state["teams"]);string user=S(state,"userTeamId")!;
        if(O(teams[user])["coaches"] is JsonArray coaches)foreach(var c in coaches.OfType<JsonObject>())if(c["contract"] is JsonObject cc)cc["years"]=Math.Max(0,N(cc,"years")-1);
        state.Remove("coachTalks");var retirementNews=new List<VeteranRetirements.Notice>();var retired=VeteranRetirements.Process(state,random,retirementNews,leagueName);
        foreach(var n in retirementNews)notices.Add(new("milestone",n.Text,n.TeamId));var players=O(state["players"]);var progressions=new JsonArray();
        foreach(string id in players.Select(x=>x.Key).ToArray())
        {
            var p=O(players[id]);bool wasYouth=N(p,"age")<=YouthDevelopment.YouthMaxAge;string? plan=wasYouth?YouthDevelopment.PlayerPlan(p).Id:null;double from=N(p,"overall");
            YouthDevelopment.Progress(p,random);if(N(p,"age")<=YouthDevelopment.YouthMaxAge&&string.IsNullOrEmpty(S(p,"trainingPlan")))p["trainingPlan"]=YouthDevelopment.Recommend(p);
            if(!string.IsNullOrEmpty(S(p,"teamId"))&&N(p,"overall")!=from)
            {
                var row=new JsonObject{["id"]=id,["from"]=from,["to"]=N(p,"overall")};if(plan!=null)row["plan"]=plan;progressions.Add(row);
            }
            p["fatigue"]=0;string? teamId=S(p,"teamId");if(teamId!=user&&B(p,"inVhl")&&teamId!=null&&teams[teamId] is JsonObject club&&Active(club,players)<30)p["inVhl"]=false;
            var c=O(p["contract"]);double years=Math.Max(0,N(c,"years")-1);c["years"]=years;
            if(years==0&&c["next"] is JsonObject next)
            {
                var newContract=new JsonObject{["salary"]=next["salary"]?.DeepClone(),["years"]=next["years"]?.DeepClone()};
                if(next.ContainsKey("twoWay"))newContract["twoWay"]=next["twoWay"]?.DeepClone();if(next["bonuses"] is JsonArray bonuses&&bonuses.Count>0)newContract["bonuses"]=bonuses.DeepClone();p["contract"]=newContract;
            }
            p.Remove("talks");
        }
        double cap=N(O(state["league"]),"salaryCap");int foreignLimit=(int)N(O(state["league"]),"foreignLimit",NationalityRules.DefaultForeignLimit);var expiring=new JsonArray();
        foreach(var t in teams.Select(x=>x.Value).OfType<JsonObject>())
        {
            string tid=S(t,"id")!;t["deadCap"]=0;t["capViolationDays"]=0;t["capViolationGames"]=0;t["capFinesTotal"]=0;t["roadStreak"]=0;
            if(tid==user)
            {
                foreach(var node in A(t["players"]))if(players[node!.GetValue<string>()] is JsonObject p&&N(O(p["contract"]),"years")==0){if(N(p,"age")<28)p["rightsTeamId"]=tid;expiring.Add(node.GetValue<string>());}
                ensureCaptains(state,t);continue;
            }
            int? fl=NationalityRules.TeamForeignLimit(tid,S(t,"city"),S(t,"name"),foreignLimit);
            foreach(string id in A(t["players"]).Select(x=>x!.GetValue<string>()).ToArray())
            {
                if(players[id] is not JsonObject p||N(O(p["contract"]),"years")!=0)continue;double age=N(p,"age"),overall=N(p,"overall");double salary=Ratings.SalaryDemand(overall,age,N(p,"potential"));
                bool over=fl!=null&&NationalityRules.IsLegionnaire(S(p,"country"))&&Legionnaires(t,players)>fl;
                if(!over&&random()<.78&&Payroll(t,players)+salary<=cap)
                {
                    int max=age>=35?1:age>=32?2:age>=30?3:5;int years=1+(int)Math.Floor(random()*Math.Min(3,max));p["contract"]=new JsonObject{["salary"]=salary,["years"]=years};
                    if(age>=29&&overall>=85&&years>=2)p["nmc"]=true;
                }
                else toFreeAgency(state,id,age<28&&overall>=70?tid:null);
            }
            ensureCaptains(state,t);
        }
        var ordered=PlayoffBracket.Rank(state).Select((t,i)=>(Team:t,Index:i)).ToList();ordered.Sort((a,b)=>{var aa=TeamRank(a.Team);var bb=TeamRank(b.Team);int cmp=Standings.Compare(bb,aa);return cmp!=0?cmp:a.Index.CompareTo(b.Index);});
        var order=ordered.Select(x=>S(x.Team,"id")!).ToList();var draft=createDraft(state,order);
        notices.Add(new("info",$"Открыта Ярмарка юниоров {leagueName} и выпуск академий МХЛ ({N(draft,"rounds")} раунда): выберите молодых игроков 17–19 лет в разделе «Межсезонье».",user));
        clearTradeCache();
        return new JsonObject{["expiring"]=expiring,["progressions"]=progressions,["revenue"]=0,["retired"]=retired,["draft"]=draft};
    }
    /// <summary>Runs with the ported captain, free-agency and draft services; caller owns the trade cache.</summary>
    public static JsonObject Start(JsonObject state,Func<double> random,DraftClassGenerator.NamePools names,
        Action clearTradeCache,List<Notice> notices,string leagueName="КХЛ",Func<double,string>? idSuffix=null)
    {
        return Start(state,random,CareerRosterOperations.EnsureCaptains,
            (s,id,rights)=>CareerRosterOperations.ToFreeAgency(s,id,rights,clearTradeCache),
            (s,order)=>DraftClassGenerator.Create(s,order,names,random,idSuffix),clearTradeCache,notices,leagueName);
    }
    private static Standings.Team TeamRank(JsonObject t){var r=O(t["record"]);return new(S(t,"id")!,S(t,"conference")!,new(N(r,"points"),N(r,"w"),N(r,"otw"),N(r,"gf"),N(r,"ga")));}
}
