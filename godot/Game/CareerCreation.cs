using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Constructs a new career from an already normalized roster (createGameState in state.ts).</summary>
public static class CareerCreation
{
    private static readonly JsonSerializerOptions JsonOptions=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
    private static readonly string[] ClubBudgetKeys = {
        "salaryBudget", "playerBudget", "playersBudget", "playerSalaryBudget", "budgetPlayers", "payrollLimit", "wageBudget",
        "salary_budget", "player_budget", "players_budget", "budget_players", "payroll_limit", "wage_budget"
    };
    private static readonly string[] ClubCapFallbackKeys = {
        "salaryCap", "playerSalaryCap", "salaryLimit", "salary_cap", "salary_limit"
    };
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static double N(JsonObject o,string k,double fallback=0){if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);}
    private static bool B(JsonObject o,string k)=>o[k]?.GetValue<bool>()??false;
    private static string Identity(JsonObject coach)=>(S(coach,"name")??"").ToLowerInvariant().Replace('ё','е').Trim();
    private static void Coaching(JsonObject state,CoachingManagement.Resources resources)
    {
        var teams=O(state["teams"]);foreach(var t in teams.Select(k=>k.Value).OfType<JsonObject>())CoachingManagement.Ensure(t,resources);
        var staff=teams.SelectMany(k=>A(O(k.Value)["coaches"]).OfType<JsonObject>()).ToArray();var occupied=staff.Select(Identity).ToHashSet();var ids=staff.Select(x=>S(x,"id")??"").ToHashSet();
        var defaults=A(resources.Data["market"]);var market=state["coachMarket"] as JsonArray;var candidates=market?.Select(x=>x?.DeepClone()).ToList()??new List<JsonNode?>();
        if(market==null||N(state,"coachMarketVersion")!=2){candidates=candidates.Where(x=>x is JsonObject c&&!(S(c,"id")??"").StartsWith("generated-",StringComparison.Ordinal)).ToList();candidates.AddRange(defaults.Select(x=>x?.DeepClone()));}
        var result=new JsonArray();foreach(var node in candidates)
        {
            if(node is not JsonObject raw||S(raw,"role") is not ("head" or "assistant"))continue;var fallback=(JsonObject)O(defaults[0]).DeepClone();fallback["role"]=S(raw,"role");var coach=CoachingManagement.NormalizeCoach(raw,fallback,resources);string ident=Identity(coach),id=S(coach,"id")!;
            if(occupied.Contains(ident)||ids.Contains(id))continue;occupied.Add(ident);ids.Add(id);result.Add(coach);
        }
        state["coachMarket"]=result;state["coachMarketVersion"]=2;
    }
    public static (JsonArray Days,int Next) Schedule(JsonObject roster)
    {
        if(roster["schedule"] is JsonObject predefined)return ((JsonArray)A(predefined["days"]).DeepClone(),(int)N(predefined,"nextId"));
        string season=S(roster,"season")!;var teams=A(roster["teams"]).Select(x=>O(x)).Select(t=>new SeasonSchedule.Team(S(t,"id")!,S(t,"conference"),S(t,"division"))).ToArray();List<(int,int)>? breaks=null;
        if(roster["calendarEvents"] is JsonObject cal)
        {
            var ev=A(cal["events"]).Select(x=>O(x)).Select(x=>new CalendarFiles.CalendarEvent(S(x,"type")!,S(x,"title")!,S(x,"note"),S(x,"from")!,S(x,"to")!,S(x,"date")!)).ToList();
            breaks=CalendarFiles.EventBreaks(CalendarFiles.EventsForSeason(ev,S(cal,"season")??season,season));
        }
        var built=SeasonSchedule.Build(teams,(int)N(roster,"gamesPerTeam"),1,season,breaks);var days=new JsonArray();
        foreach(var day in built.Days){var games=new JsonArray();foreach(var g in day)games.Add(new JsonObject{["id"]=g.Id,["day"]=g.Day,["home"]=g.Home,["away"]=g.Away,["played"]=false,["result"]=null,["kind"]="regular",["seriesId"]=null});days.Add(games);}
        return (days,built.NextId);
    }
    private static Dictionary<string,ContractRules.Player> Contracts(JsonObject players)
    {
        var result=new Dictionary<string,ContractRules.Player>();foreach(var (id,node) in players){var p=O(node);var c=O(p["contract"]);bool? tw=c["twoWay"] is JsonValue v&&v.TryGetValue<bool>(out bool b)?b:null;result[id]=new(N(p,"age"),N(p,"overall"),N(c,"salary"),N(c,"years"),tw,B(p,"inVhl"),B(p,"inLtir"));}return result;
    }
    /// <param name="roster">Normalized roster; not mutated. Parsing arbitrary mods is separate.</param>
    /// <param name="saveId">Unique caller-generated ID; its randomness is separate from game decisions.</param>
    public static JsonObject Create(JsonObject roster,string userTeamId,string saveId,long createdAt,Func<double> random,CoachingManagement.Resources coaches)
    {
        if(string.IsNullOrWhiteSpace(saveId))throw new ArgumentException("Save ID is required",nameof(saveId));
        var teams=new JsonObject();var order=new JsonArray();foreach(var node in A(roster["teams"])){var t=O(node);string id=S(t,"id")??throw new FormatException("Team ID is missing");if(teams.ContainsKey(id))throw new FormatException("Duplicate team ID");teams[id]=t.DeepClone();order.Add(id);}
        if(teams[userTeamId] is not JsonObject user)throw new ArgumentException("Unknown team",nameof(userTeamId));var schedule=Schedule(roster);string season=S(roster,"season")!,league=S(roster,"leagueName")!,farm=S(roster,"farmName")!;var name=S(user,"name")!;
        var news=new JsonArray(new JsonObject{["id"]=1,["day"]=0,["type"]="info",["text"]=$"Вы назначены генеральным менеджером {name}. Сезон {season} начинается: {N(roster,"gamesPerTeam")} матчей регулярного чемпионата. Проверьте звенья и сыграйте первый матч."});
        var leagueNode=new JsonObject{["name"]=league,["farm"]=farm,["season"]=season,["gamesPerTeam"]=roster["gamesPerTeam"]!.DeepClone(),["salaryCap"]=roster["salaryCap"]!.DeepClone(),["foreignLimit"]=roster["foreignLimit"]!.DeepClone()};
        foreach(var key in new[]{"salaryFloor","minSalary","minSalaryU21","maxSalary","maxBonusShare","maxSigningShare","commercialPool","bonusCapExemptShare"})
            if(roster[key] is JsonNode optVal) leagueNode[key]=optVal.DeepClone();
        var state=new JsonObject{["version"]=2,["saveId"]=saveId,["saveName"]=name,["createdAt"]=createdAt,["league"]=leagueNode,
            ["mod"]=roster["mod"]?.DeepClone()??new JsonObject{["id"]="",["name"]="Свой файл",["base"]=".",["roster"]=null},["seasonNumber"]=1,["teams"]=teams,["teamOrder"]=order,["players"]=roster["players"]!.DeepClone(),["freeAgents"]=roster["freeAgents"]!.DeepClone(),
            ["coachMarketSource"]=roster["freeCoaches"] is JsonArray?"roster":"builtin",["facesSynced"]=true,["splitsSeason"]=season,["schedule"]=schedule.Days,["day"]=0,["nextGameId"]=schedule.Next,["userTeamId"]=userTeamId,["phase"]="season",["news"]=news,["offers"]=new JsonArray(),["playoffs"]=null,["trophies"]=new JsonArray(),["summaries"]=new JsonArray(),["offseason"]=null,["deadlinePassed"]=false,["announcedWindows"]=new JsonArray("autumn"),["hallOfFame"]=new JsonArray(),["waivers"]=new JsonArray(),["rfaOffers"]=new JsonArray(),["allStar"]=null,["fans"]=60,["press"]=null,["inboxDismissed"]=new JsonObject()};
        if(roster["freeCoaches"] is JsonArray free){state["coachMarket"]=free.DeepClone();state["coachMarketVersion"]=2;}
        if(roster["calendarEvents"] is JsonObject calendar){state["calendarEvents"]=calendar["events"]!.DeepClone();state["calendarEventsSeason"]=calendar["season"]!.DeepClone();}
        foreach(var t in teams.Select(x=>x.Value).OfType<JsonObject>()){using var d=JsonDocument.Parse(t.ToJsonString());t["facilities"]=JsonSerializer.SerializeToNode(MedicalRules.EnsureFacilities(d.RootElement),JsonOptions);t["seasonGateRevenue"]=0;}
        Coaching(state,coaches);state["scouting"]=new JsonObject{["knowledge"]=new JsonObject(),["assignments"]=new JsonArray()};state["tradeBlock"]=new JsonObject{["wants"]=new JsonObject{["positions"]=new JsonArray(),["minOvr"]=0,["maxAge"]=40,["maxSalary"]=0}};
        BoardGoals.SetGoal(state);state["preseason"]=PreseasonTournament.Create(state,random);var first=O(news[0]);first["text"]=S(first,"text")+$" Задача руководства на сезон: {S(O(state["board"]),"text")!.ToLowerInvariant()}.";
        var players=O(state["players"]);var ids=A(user["players"]).Select(x=>x!.GetValue<string>()).ToArray();
        double leagueCap=N(roster,"salaryCap"),clubCap=0;
        var userFin=user["financials"] as JsonObject;
        double ReadCapKey(JsonObject? o,string k)=>o!=null&&o[k] is JsonValue v&&(v.TryGetValue<double>(out var d)||v.TryGetValue<long>(out var l)&&((d=l)==l))&&double.IsFinite(d)&&d>0?d:0;
        foreach(var key in ClubBudgetKeys) if(ReadCapKey(user,key) is double v && v>0){clubCap=v;break;}
        if(clubCap<=0) foreach(var key in ClubBudgetKeys) if(ReadCapKey(userFin,key) is double v && v>0){clubCap=v;break;}
        if(clubCap<=0) foreach(var key in ClubCapFallbackKeys) if(ReadCapKey(user,key) is double v && v>0){clubCap=v;break;}
        if(clubCap<=0) foreach(var key in ClubCapFallbackKeys) if(ReadCapKey(userFin,key) is double v && v>0){clubCap=v;break;}
        double cap=clubCap>0?(leagueCap>0?Math.Min(leagueCap,clubCap):clubCap):leagueCap;
        double pay=SalaryCap.EffectivePayroll(ids,Contracts(players),N(user,"deadCap"));int newsId=2;
        if(pay>cap)news.Insert(0,new JsonObject{["id"]=newsId++,["day"]=0,["type"]="info",["text"]=clubCap>0&&(leagueCap<=0||clubCap<leagueCap)?$"ДОЛГ ПО З/П {league}: ФОТ «{name}» ({SeasonSettlement.Money(pay)}) превышает бюджет зарплат игроков ({SeasonSettlement.Money(clubCap)}). Текущий долг: {SeasonSettlement.Money(pay-clubCap)}.":$"ВНИМАНИЕ {league}: ФОТ «{name}» превышает потолок зарплат ({SeasonSettlement.Money(pay)} при лимите {SeasonSettlement.Money(cap)})! У вас есть {SalaryCap.GraceDays} игровых дней на разгрузку ведомости до блокировки контрактов, штрафов и снятия очков.",["team"]=userTeamId});
        int? limit=NationalityRules.TeamForeignLimit(userTeamId,S(user,"city"),name,(int)N(roster,"foreignLimit"));int legs=ids.Count(id=>players[id] is JsonObject p&&!B(p,"inVhl")&&!B(p,"inLtir")&&NationalityRules.IsLegionnaire(S(p,"country")));
        if(limit!=null&&legs>limit)news.Insert(0,new JsonObject{["id"]=newsId,["day"]=0,["type"]="info",["text"]=$"Регламент {league}: в составе «{name}» {legs} легионеров при лимите {limit} на матч — лишние легионеры останутся вне заявки до обмена.",["team"]=userTeamId});return state;
    }
}
