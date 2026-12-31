using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Regular awards and season-end accounting from state.ts. Not a full offseason implementation.</summary>
public static class SeasonSettlement
{
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static double N(JsonObject o,string k,double fallback=0)
    {
        if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);
    }
    private static double Points(JsonObject p)=>N(O(p["stats"]),"goals")+N(O(p["stats"]),"assists");
    private static double Round(double x)=>Math.Floor(x+.5);
    // JavaScript toFixed rounds the exact binary value to nearest, ties away from zero.
    // .NET's default F formatting instead uses ties-to-even (e.g. 1.25 -> 1.2).
    private static string JsFixed(double value,int digits)
    {
        if(double.IsNaN(value)||double.IsInfinity(value))return value.ToString(CultureInfo.InvariantCulture);
        bool negative=value<0;double x=Math.Abs(value);long bits=BitConverter.DoubleToInt64Bits(x);
        int exp=(int)((bits>>52)&0x7ff);long fraction=bits&0x000fffffffffffffL;
        BigInteger number=exp==0?fraction:fraction|(1L<<52);int shift=exp==0?-1074:exp-1075;
        number*=BigInteger.Pow(10,digits);
        if(shift>=0)number<<=shift;
        else {BigInteger divisor=BigInteger.One<<(-shift);number=BigInteger.DivRem(number,divisor,out BigInteger rem);if(rem*2>=divisor)number++;}
        string str=number.ToString(CultureInfo.InvariantCulture).PadLeft(digits+1,'0');
        if(digits>0)str=str.Insert(str.Length-digits,".");return (negative?"-":"")+str;
    }
    private static string Fixed(double x,int digits)=>JsFixed(x,digits).Replace('.',',');
    internal static string Money(double v)
    {
        string sign=v<0?"−":"";double a=Math.Abs(v);
        return a>=1_000_000_000?sign+Fixed(a/1_000_000_000,2)+" млрд ₽":a>=1_000_000?sign+Fixed(a/1_000_000,1)+" млн ₽":a>=1_000?sign+Round(a/1_000).ToString(CultureInfo.InvariantCulture)+" тыс. ₽":sign+a.ToString(CultureInfo.InvariantCulture)+" ₽";
    }
    private static JsonObject? Top(IEnumerable<JsonObject> players,Func<JsonObject,double> value)=>players.OrderByDescending(value).FirstOrDefault();
    public static JsonArray Awards(JsonObject state)
    {
        var all=O(state["players"]).Select(x=>x.Value).OfType<JsonObject>().Where(p=>!string.IsNullOrEmpty(S(p,"teamId"))&&N(O(p["stats"]),"gp")>0).ToList();
        var skaters=all.Where(p=>S(p,"position")!="G").ToList();var result=new JsonArray();
        void Add(string title,JsonObject? player)
        {
            if(player==null)return;var stats=O(player["stats"]);double goals=N(stats,"goals"),assists=N(stats,"assists");
            string val=title=="Лучший вратарь"?JsFixed(N(stats,"saves")/Math.Max(1,N(stats,"shotsAgainst"))*100,1)+"% ОБ":
                (title.Contains("Снайпер")||title.Contains("снайпер")?goals:title.Contains("ассистент")?assists:goals+assists).ToString(CultureInfo.InvariantCulture)+" "+(title=="Лучший снайпер"?"шайб":title=="Лучший ассистент"?"передач":"очков");
            result.Add(new JsonObject{["title"]=title,["player"]=S(player,"id"),["team"]=S(player,"teamId"),["value"]=val});
        }
        Add("Лучший бомбардир",Top(skaters,Points));Add("Лучший снайпер",Top(skaters,p=>N(O(p["stats"]),"goals")));
        Add("Лучший ассистент",Top(skaters,p=>N(O(p["stats"]),"assists")));Add("Лучший защитник",Top(skaters.Where(p=>S(p,"position")=="D"),Points));
        Add("Лучший вратарь",Top(all.Where(p=>S(p,"position")=="G"&&N(O(p["stats"]),"gp")>=15&&N(O(p["stats"]),"shotsAgainst")>20),p=>N(O(p["stats"]),"saves")/Math.Max(1,N(O(p["stats"]),"shotsAgainst"))));
        return result;
    }
    /// <summary>
    /// Starts playoffs, settles regular bonuses and returns news. The caller supplies
    /// the original checkPromises effect; the rest of career/day orchestration is separate.
    /// </summary>
    public static PlayoffBracket.DayOutcome StartPlayoffs(JsonObject state,Func<JsonObject,IReadOnlyList<string>> checkPromises,List<PlayoffBracket.Notice> notices)
    {
        var awards=Awards(state);PlayoffBracket.Start(state,awards);var user=O(O(state["teams"])[S(state,"userTeamId")!]);string uid=S(user,"id")!;
        var regularBonus=ContractBonuses.Settle(state,"regular");
        if(regularBonus.Total>0)notices.Add(new("info",$"Бонусы по итогам регулярного чемпионата: {Money(regularBonus.Total)} — {string.Join("; ",regularBonus.Lines)}.",uid));
        var promises=checkPromises(state);if(promises.Count>0)notices.Add(new("info",$"Обещания игрокам: {string.Join("; ",promises)}.",uid));
        notices.Add(new("playoff",$"Регулярный чемпионат завершён. Обладатель Кубка Контина — {S(PlayoffBracket.Rank(state)[0],"name")}. Стартует плей-офф Кубка Гагарина!"));
        double seed=N(user,"seed");notices.Add(new("playoff",seed>0&&seed<=8?$"{S(user,"name")} выходит в плей-офф с {seed}-го места в конференции «{S(user,"conference")}»":$"{S(user,"name")} не пробилась в плей-офф",uid));
        return PlayoffBracket.EnsureDay(state,notices);
    }
    /// <summary>
    /// Settles a finished final and calls the supplied original-equivalent offseason factory.
    /// Do not call twice: like the original this pays bonuses and settlements again.
    /// The callback must implement startOffseason to achieve complete career behaviour.
    /// Returned notices must be inserted in order using the game's news mechanism.
    /// </summary>
    public static bool Finish(JsonObject state,Func<JsonObject,JsonNode?> startOffseason,List<PlayoffBracket.Notice> notices)
    {
        var po=O(state["playoffs"]);var series=A(po["series"]).OfType<JsonObject>().ToList();var final=series.FirstOrDefault(x=>N(x,"round")==3);string? champId=final==null?null:S(final,"winner");if(champId==null)return false;
        po["champion"]=champId;var players=O(state["players"]);var teams=O(state["teams"]);var champ=O(teams[champId]);var regular=PlayoffBracket.Rank(state)[0];var user=O(teams[S(state,"userTeamId")!]);string uid=S(user,"id")!;
        var userSeries=series.Where(s=>S(s,"high")==uid||S(s,"low")==uid).ToList();string userResult="Не вышла в плей-офф";
        if(champId==uid)userResult="Обладатель Кубка Гагарина";
        else if(userSeries.Count>0){var lost=userSeries.FirstOrDefault(s=>S(s,"winner")!=null&&S(s,"winner")!=uid);userResult=lost==null?"Участник плей-офф":$"Плей-офф: вылет в стадии «{Standings.RoundName((int)N(lost,"round"))}»";}
        var mvp=Top(A(champ["players"]).Select(x=>O(players[x!.GetValue<string>()])).Where(p=>S(p,"position")!="G"),Points);po["mvp"]=mvp==null?null:S(mvp,"id");
        var bonus=ContractBonuses.Settle(state,"playoffs");if(bonus.Total>0)notices.Add(new("info",$"Бонусы за плей-офф: {Money(bonus.Total)} — {string.Join("; ",bonus.Lines)}.",uid));
        double userRevenue=0,userPayroll=0;
        foreach(var team in teams.Select(x=>x.Value).OfType<JsonObject>())
        {
            double arena=team["facilities"] is JsonObject fac?N(fac,"arena",1):1;string id=S(team,"id")!;
            double revenue=260_000_000+(arena-1)*25_000_000+N(O(team["record"]),"points")*8_500_000;
            revenue+=series.Count(s=>S(s,"high")==id||S(s,"low")==id)*40_000_000;if(id==champId)revenue+=100_000_000;if(id==S(regular,"id"))revenue+=50_000_000;
            double pay=0;foreach(var p in A(team["players"]))if(players[p!.GetValue<string>()] is JsonObject player)pay+=N(O(player["contract"]),"salary");
            team["budget"]=N(team,"budget")+revenue-pay;if(id==uid){userRevenue=revenue+N(team,"seasonGateRevenue");userPayroll=pay;}
        }
        string season=S(O(state["league"]),"season")!;var trophies=A(state["trophies"]);
        if(champId==uid)trophies.Add(new JsonObject{["season"]=season,["title"]="Кубок Гагарина"});
        if(S(regular,"id")==uid)trophies.Add(new JsonObject{["season"]=season,["title"]="Кубок Контина"});
        var loser=O(teams[champId==S(final!,"high")?S(final!,"low")!:S(final!,"high")!]);int place=PlayoffBracket.Rank(state,S(user,"conference")).FindIndex(t=>ReferenceEquals(t,user))+1;
        var verdict=BoardGoals.Evaluate(state,place,userSeries.Count>0,userSeries.Count(x=>S(x,"winner")==uid));double finalBonus=N(O(user["record"]),"capPenaltyPoints")>0?Round(verdict.Bonus*.5):verdict.Bonus;
        user["budget"]=N(user,"budget")+finalBonus;string fine=N(user,"capFinesTotal")>0?$", штрафы потолка {Money(N(user,"capFinesTotal"))}":"";
        A(state["summaries"]).Add(new JsonObject{["season"]=season,["champion"]=champId,["regularWinner"]=S(regular,"id"),["userResult"]=userResult,["userPoints"]=N(O(user["record"]),"points"),["userPlace"]=place,["awards"]=po["awards"]?.DeepClone(),["revenue"]=userRevenue,["payroll"]=userPayroll,["board"]=verdict.Text,["boardBonus"]=finalBonus});
        notices.Add(new("info",$"{verdict.Text}{(finalBonus>0?$" Премиальные клубу: {Money(finalBonus)}.":"")} Финансы сезона: доходы {Money(userRevenue)}, зарплаты {Money(userPayroll)}{fine}.",uid));
        var wins=A(final!["wins"]);notices.Add(new("playoff",$"{S(champ,"name")} — обладатель Кубка Гагарина! Финал против {S(loser,"name")} — {wins[0]}:{wins[1]}. Самый ценный игрок плей-офф: {(mvp==null?"—":S(mvp,"name"))}."));
        state["phase"]="offseason";state["offseason"]=startOffseason(state);notices.Add(new("info","Межсезонье: продлите истекающие контракты и подпишите свободных агентов, затем начните новый сезон.",uid));return true;
    }
}
