using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Contract bonus rules from bonuses.ts. Settle mutates only the user club's budget; caller controls stage and prevents duplicate payments.</summary>
public static class ContractBonuses
{
    public sealed record Definition(string Label,string Group,int[] Targets,bool Per68=false);
    public sealed record Bonus(string Kind,double Target,double Amount);
    public sealed record Settlement(string[] Lines,double Total);
    public static readonly IReadOnlyDictionary<string,Definition> Definitions=new Dictionary<string,Definition> {
        ["goals"]=new("Заброшенные шайбы","skater",new[]{10,15,20,25,30,35},true),["points"]=new("Очки (голы + передачи)","skater",new[]{20,30,40,50,60,70},true),
        ["games"]=new("Сыгранные матчи","any",new[]{20,30,40,50,60},true),["wins"]=new("Победы вратаря","goalie",new[]{10,15,20,25,30},true),
        ["svpct"]=new("Отражённые броски (от 20 матчей)","goalie",new[]{910,915,920,925,930}),["shutouts"]=new("Сухие матчи","goalie",new[]{2,3,5,7},true),
        ["playoffs"]=new("Выход в плей-офф","team",new[]{0}),["round2"]=new("Проход первого раунда плей-офф","team",new[]{0}),
        ["confFinal"]=new("Выход в финал конференции","team",new[]{0}),["final"]=new("Выход в финал Кубка Гагарина","team",new[]{0}),["cup"]=new("Победа в Кубке Гагарина","team",new[]{0})};
    private static readonly HashSet<string> Regular=new(){"goals","points","games","wins","svpct","shutouts","playoffs"};
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string key)=>o[key]?.GetValue<string>();
    private static bool B(JsonObject o,string key)=>o[key]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string key,double fallback=0)
    {
        if(o[key] is not JsonValue v)return fallback;
        if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+key);
    }
    private static double Round(double n)=>Math.Floor(n+.5);
    private static IEnumerable<string> Ids(JsonNode? n)=>A(n).Select(x=>x!.GetValue<string>());
    public static string[] KindsFor(string? position)=>Definitions.Where(x=>position==null?x.Value.Group=="team":x.Value.Group is "team" or "any" || (x.Value.Group=="goalie")==(position=="G")).Select(x=>x.Key).ToArray();
    public static int[] Targets(string kind,double gamesPerTeam)
    {
        var d=Definitions[kind];if(!d.Per68)return (int[])d.Targets.Clone();double k=Math.Max(.2,(gamesPerTeam==0?68:gamesPerTeam)/68);
        return d.Targets.Select(t=>(int)Math.Max(1,Round(t*k))).Distinct().ToArray();
    }
    public static string Text(string kind,double target)=>kind switch {
        "goals"=>$"{target.ToString(CultureInfo.InvariantCulture)}+ шайб","points"=>$"{target.ToString(CultureInfo.InvariantCulture)}+ очков","games"=>$"{target.ToString(CultureInfo.InvariantCulture)}+ матчей","wins"=>$"{target.ToString(CultureInfo.InvariantCulture)}+ побед",
        "svpct"=>$"{(target/1000d).ToString("0.000",CultureInfo.InvariantCulture).TrimStart('0')}+ ОБ","shutouts"=>$"{target.ToString(CultureInfo.InvariantCulture)}+ сухих матчей",_=>Definitions[kind].Label};
    public static Bonus[] Sanitize(JsonElement raw)
    {
        var output=new List<Bonus>();if(raw.ValueKind!=JsonValueKind.Array)return output.ToArray();
        foreach(var b in raw.EnumerateArray())
        {
            if(b.ValueKind!=JsonValueKind.Object||!b.TryGetProperty("kind",out var k)||k.ValueKind!=JsonValueKind.String)continue;
            string kind=k.GetString()??"";if(!Definitions.ContainsKey(kind)||output.Any(x=>x.Kind==kind))continue;
            if(!b.TryGetProperty("amount",out var a)||a.ValueKind!=JsonValueKind.Number||!a.TryGetDouble(out double amount)||!double.IsFinite(amount)||amount<=0)continue;
            double target=b.TryGetProperty("target",out var t)&&t.ValueKind==JsonValueKind.Number&&t.TryGetDouble(out double x)&&double.IsFinite(x)?Math.Max(0,Round(x)):0;
            output.Add(new Bonus(kind,target,Math.Min(Round(amount),1e9)));
        }
        return output.ToArray();
    }
    public static double TeamStrength(JsonObject state,JsonObject team)
    {
        var players=O(state["players"]);var ps=Ids(team["players"]).Select(id=>players[id] as JsonObject).Where(p=>p!=null).Select(p=>p!).ToArray();
        var sk=ps.Where(p=>S(p,"position")!="G").Select(p=>N(p,"overall")).OrderByDescending(x=>x).Take(18).ToArray();
        double g=ps.Where(p=>S(p,"position")=="G").Select(p=>N(p,"overall")).Prepend(50).Max();return sk.Length>0?sk.Average()*.85+g*.15:0;
    }
    public static double StrengthFraction(JsonObject state,string id)
    {
        var teams=O(state["teams"]);if(teams[id] is not JsonObject team)return .5;double mine=TeamStrength(state,team);var order=Ids(state["teamOrder"]).ToArray();
        return (double)order.Count(x=>x!=id&&TeamStrength(state,O(teams[x]))>mine)/Math.Max(1,order.Length-1);
    }
    public static int DepthRank(JsonObject state,JsonObject p,string teamId)
    {
        var teams=O(state["teams"]);if(teams[teamId] is not JsonObject team)return 0;var players=O(state["players"]);
        static string Group(JsonObject x)=>S(x,"position")=="G"?"G":S(x,"position")=="D"?"D":"F";
        return Ids(team["players"]).Where(id=>id!=S(p,"id")).Select(id=>players[id] as JsonObject).Count(x=>x!=null&&!B(x,"inVhl")&&Group(x)==Group(p)&&N(x,"overall")>N(p,"overall"));
    }
    private static double Erf(double x)
    {
        double s=Math.Sign(x),a=Math.Abs(x),t=1/(1+.3275911*a);return s*(1-((((1.061405429*t-1.453152027)*t+1.421413741)*t-.284496736)*t+.254829592)*t*Math.Exp(-a*a));
    }
    private static double AtLeast(double mean,double sd,double target)=>Math.Min(.99,Math.Max(.01,.5*(1-Erf((target-mean)/(Math.Max(1e-6,sd)*Math.Sqrt(2))))));
    public static double Chance(JsonObject state,string kind,double target,string teamId,JsonObject? p)
    {
        double r=StrengthFraction(state,teamId),playoffs=Math.Min(.97,Math.Max(.05,.97-.85*r));
        double round2=playoffs*(.75-.5*r),conf=round2*(.7-.45*r),final=conf*(.65-.35*r),cup=final*(.6-.2*r);
        switch(kind){case "playoffs":return playoffs;case "round2":return round2;case "confFinal":return conf;case "final":return final;case "cup":return cup;}
        if(p==null)return 0;double G=N(O(state["league"]),"gamesPerTeam");if(G==0)G=68;int rank=DepthRank(state,p,teamId);double overall=N(p,"overall");
        if(S(p,"position")=="G")
        {
            double games=G*(rank==0?.82:rank==1?.25:.06);
            if(kind=="games")return AtLeast(games,G*.1,target-.5);
            if(kind=="wins")return AtLeast(games*(.5+(.5-r)*.3),Math.Sqrt(games*.5)+1,target-.5);
            if(kind=="shutouts"){double m=games*Math.Max(.02,Math.Min(.12,.05+(overall-72)*.004));return AtLeast(m,Math.Sqrt(m*1.3)+.7,target-.5);}
            if(kind=="svpct")return AtLeast(Ratings.GoalieSavePct(overall)*1000-14,8,target)*(games>=24?1:.3);
            return 0;
        }
        bool d=S(p,"position")=="D";int top=d?4:6,dressed=d?6:12;double gp=G*(rank<top?.93:rank<dressed?.82:.45);
        if(kind=="games")return AtLeast(gp,G*.12,target-.5);
        double goals=d?.002*(overall-60)+.01:.0125*(overall-60)+.047,points=d?.021*(overall-60)+.095:.0235*(overall-60)+.1;
        var history=CareerStatistics.PastSeasonTotals(p).OfType<JsonObject>().Reverse().FirstOrDefault(x=>N(x,"gp")>=20);
        if(history!=null){goals=(goals+N(history,"goals")/N(history,"gp"))/2;points=(points+(N(history,"goals")+N(history,"assists"))/N(history,"gp"))/2;}
        double role=rank<top/2?1.12:rank<top?1:.8,m2=Math.Max(.2,(kind=="goals"?goals:points)*role*gp);return AtLeast(m2,Math.Sqrt(m2*1.4)+1,target-.5);
    }
    public static bool Earned(JsonObject state,Bonus bonus,string teamId,JsonObject? player)
    {
        var stats=player?["stats"] as JsonObject;double target=bonus.Target;
        bool series(int round)=>state["playoffs"] is JsonObject po&&po["series"] is JsonArray arr&&arr.OfType<JsonObject>().Any(x=>N(x,"round")==round&&(S(x,"high")==teamId||S(x,"low")==teamId));
        return bonus.Kind switch {
            "goals"=>stats!=null&&N(stats,"goals")>=target,"points"=>stats!=null&&N(stats,"goals")+N(stats,"assists")>=target,
            "games"=>stats!=null&&N(stats,"gp")>=target,"wins"=>stats!=null&&N(stats,"wins")>=target,"shutouts"=>stats!=null&&N(stats,"shutouts")>=target,
            "svpct"=>stats!=null&&N(stats,"gp")>=20&&N(stats,"shotsAgainst")>0&&N(stats,"saves")/N(stats,"shotsAgainst")*1000>=target,
            "playoffs"=>series(0),"round2"=>series(1),"confFinal"=>series(2),"final"=>series(3),"cup"=>state["playoffs"] is JsonObject playoff&&S(playoff,"champion")==teamId,_=>false};
    }
    private static Bonus ParseBonus(JsonObject b)=>new(S(b,"kind")!,N(b,"target"),N(b,"amount"));
    public static Settlement Settle(JsonObject state,string stage)
    {
        var teams=O(state["teams"]);string id=S(state,"userTeamId")!;if(teams[id] is not JsonObject team)return new(Array.Empty<string>(),0);
        var players=O(state["players"]);var lines=new List<string>();double total=0;
        void Pay(string who,JsonNode? bonuses,JsonObject? p)
        {
            if(bonuses is not JsonArray arr)return;
            foreach(var node in arr){var b=ParseBonus(O(node));if((stage=="regular")!=Regular.Contains(b.Kind)||!Earned(state,b,id,p))continue;total+=b.Amount;lines.Add($"{who} — «{Text(b.Kind,b.Target)}»");}
        }
        foreach(string pid in Ids(team["players"]))if(players[pid] is JsonObject p)Pay(S(p,"name")!,O(p["contract"])["bonuses"],p);
        if(team["coaches"] is JsonArray coaches)foreach(var item in coaches.OfType<JsonObject>())Pay(S(item,"name")!,item["contract"] is JsonObject c?c["bonuses"]:null,null);
        team["budget"]=N(team,"budget")-total;return new(lines.ToArray(),total);
    }
}
