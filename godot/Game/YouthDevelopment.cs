using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Youth training and yearly player development from training.ts. Operates on normalized career data.</summary>
public static class YouthDevelopment
{
    public const int YouthMaxAge=23;
    public sealed record Plan(string Id,string Label,string? ForGoalie,double SpeedMult,IReadOnlyDictionary<string,double> Weights);
    public sealed record Breakthrough(string PlayerId,double From,double To,string SkillLabel,string PlanLabel);
    private static readonly string[] SkaterKeys={"skating","shooting","passing","puckControl","checking","defense"};
    private static readonly string[] GoalieKeys={"reflexes","positioning","reboundControl","puckHandling","endurance"};
    private static readonly Dictionary<string,string> Labels=new(){{"skating","Катание"},{"shooting","Бросок"},{"passing","Пас"},{"puckControl","Владение шайбой"},{"checking","Силовая игра"},{"defense","Оборона"},{"reflexes","Рефлексы"},{"positioning","Позиционная игра"},{"reboundControl","Контроль отскоков"},{"puckHandling","Игра клюшкой"},{"endurance","Выносливость"}};
    private static Dictionary<string,double> W(params (string Key,double Value)[] pairs)=>pairs.ToDictionary(x=>x.Key,x=>x.Value);
    public static readonly IReadOnlyDictionary<string,Plan> Plans=new Dictionary<string,Plan>{
        ["balanced"]=new("balanced","Сбалансированный",null,1,W(("skating",1),("shooting",1),("passing",1),("puckControl",1),("checking",1),("defense",1),("reflexes",1),("positioning",1),("reboundControl",1),("puckHandling",1),("endurance",1))),
        ["sniper"]=new("sniper","Снайпер (Бросок)","skater",1.12,W(("skating",1),("shooting",2.6),("passing",.9),("puckControl",1.8),("checking",.5),("defense",.5))),
        ["playmaker"]=new("playmaker","Диспетчер (Пас и катание)","skater",1.12,W(("skating",2),("shooting",.8),("passing",2.5),("puckControl",1.7),("checking",.5),("defense",.7))),
        ["twoway"]=new("twoway","Двусторонний (Оборона)","skater",1.12,W(("skating",1.4),("shooting",.6),("passing",1),("puckControl",.8),("checking",2.1),("defense",2.5))),
        ["intensive"]=new("intensive","Интенсив (Прорыв)",null,1.4,W(("skating",1.5),("shooting",1.5),("passing",1.5),("puckControl",1.4),("checking",1.1),("defense",1.2),("reflexes",1.6),("positioning",1.6),("reboundControl",1.4),("puckHandling",1),("endurance",1.4))),
        ["goalie_reflex"]=new("goalie_reflex","Реакция и отскоки","goalie",1.14,W(("reflexes",2.6),("positioning",1.1),("reboundControl",2.1),("puckHandling",.6),("endurance",.9))),
        ["goalie_pos"]=new("goalie_pos","Позиция и выносливость","goalie",1.14,W(("reflexes",1),("positioning",2.5),("reboundControl",1.1),("puckHandling",1.6),("endurance",2)))
    };
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static bool B(JsonObject o,string k)=>o[k]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string k,double fallback=0){if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);}
    private static double Round(double v)=>Math.Floor(v+.5);
    private static bool IsGoalie(JsonObject p)=>S(p,"position")=="G";
    private static double Weight(Plan p,string k)=>p.Weights.TryGetValue(k,out double w)?w:1;
    private static string[] Keys(JsonObject p)=>IsGoalie(p)?GoalieKeys:SkaterKeys;
    private static double Overall(JsonObject p)
    {
        var skills=O(p["skills"]);var values=new Dictionary<string,double?>();foreach(var kv in skills)if(kv.Value!=null)values[kv.Key]=N(skills,kv.Key);
        return Ratings.ComputeOverall(new Ratings.Player(S(p,"position")!,values));
    }
    public static Plan PlayerPlan(JsonObject p)
    {
        string id=S(p,"trainingPlan")??"balanced";if(!Plans.TryGetValue(id,out var plan))return Plans["balanced"];
        if(plan.ForGoalie!=null&&(plan.ForGoalie=="goalie")!=IsGoalie(p))return Plans["balanced"];return plan;
    }
    public static string Recommend(JsonObject p)
    {
        if(N(p,"potential")-N(p,"overall")>=8&&N(p,"age")<=20)return "intensive";
        var skills=O(p["skills"]);if(IsGoalie(p))return N(skills,"reflexes",65)<=N(skills,"positioning",65)?"goalie_reflex":"goalie_pos";
        if(S(p,"position")=="D")return "twoway";if(S(p,"position")=="C")return "playmaker";
        return N(skills,"shooting",65)>=N(skills,"passing",65)?"sniper":"playmaker";
    }
    private static bool Has(JsonNode? node,string id)=>node is JsonArray a&&a.Any(x=>x is JsonValue v&&v.TryGetValue<string>(out string? s)&&s==id);
    private static bool OnLine(JsonNode? node,int index,string id)=>node is JsonArray a&&index<a.Count&&Has(a[index],id);
    public static string IceRole(JsonObject lineup,string id,bool inVhl=false)
    {
        if(inVhl)return "vhl";if(S(lineup,"starterG")==id)return "top";
        if(OnLine(lineup["F"],0,id)||OnLine(lineup["F"],1,id)||OnLine(lineup["D"],0,id)||OnLine(lineup["D"],1,id)||Has(lineup["pp1"],id))return "top";
        if(OnLine(lineup["F"],2,id)||OnLine(lineup["F"],3,id)||OnLine(lineup["D"],2,id)||S(lineup,"backupG")==id||S(lineup,"u20F")==id||S(lineup,"u20D")==id)return "depth";
        return "bench";
    }
    private static bool Mentor(JsonObject team,JsonObject players,string id)
    {
        var ids=new List<string>();if(S(team,"captainId") is string c)ids.Add(c);if(team["assistantIds"] is JsonArray aa)ids.AddRange(aa.Where(x=>x!=null).Select(x=>x!.GetValue<string>()));
        var leaders=ids.Where(x=>players[x] is JsonObject p&&N(p,"age")>=26&&p["injury"]==null).ToHashSet();if(leaders.Count==0)return false;
        var l=O(team["lineup"]);return new[]{A(l["F"]),A(l["D"])}.SelectMany(x=>x).Any(x=>x is JsonArray line&&Has(line,id)&&line.Any(n=>n is JsonValue v&&v.TryGetValue<string>(out var t)&&leaders.Contains(t)));
    }
    private static double Development(JsonObject team)
    {
        if(team["management"] is not JsonObject||team["coaches"] is not JsonArray coaches||coaches.Count==0)return 1;
        var h=coaches.OfType<JsonObject>().FirstOrDefault(c=>S(c,"role")=="head");var a=coaches.OfType<JsonObject>().FirstOrDefault(c=>S(c,"role")=="assistant");
        double skill=(h==null?65:N(h,"development",65))*.65+(a==null?65:N(a,"development",65))*.35;return Math.Clamp(1+(skill-65)*.006,.85,1.18);
    }
    private static string WeightedSkill(JsonObject p,Plan plan,Func<double> random)
    {
        var skills=O(p["skills"]);var keys=Keys(p);var weights=keys.Select(k=>Weight(plan,k)*Math.Max(.15,(95-N(skills,k,65))/30)).ToArray();
        double total=0;foreach(double w in weights)total+=w;double r=random()*total;
        for(int i=0;i<keys.Length;i++){r-=weights[i];if(r<=0)return keys[i];}return keys[0];
    }
    /// <summary>Weekly development; random must supply the same stream used for the entire career.</summary>
    public static List<Breakthrough> StepWeek(JsonObject state,Func<double> random)
    {
        var players=O(state["players"]);var teams=O(state["teams"]);var output=new List<Breakthrough>();
        foreach(var item in A(state["teamOrder"]))
        {
            string tid=item!.GetValue<string>();var team=O(teams[tid]);double development=Development(team);
            foreach(var pid in A(team["players"]))
            {
                string id=pid!.GetValue<string>();if(players[id] is not JsonObject p||N(p,"age")>YouthMaxAge||p["injury"]!=null)continue;
                var plan=PlayerPlan(p);string role=IceRole(O(team["lineup"]),id,B(p,"inVhl"));double gap=Math.Max(1,N(p,"potential")-N(p,"overall"));
                double roleMult=role=="top"?1.45:role=="depth"?1.15:role=="vhl"?1.05:.65;double mentor=Mentor(team,players,id)?1.2:1;
                double age=N(p,"age"),ageMult=age<=20?1.25:age<=22?1.08:.92;double morale=N(p,"morale"),moraleMult=morale>=75?1.1:morale<50?.82:1;
                if(plan.Id=="intensive"&&role=="bench")p["morale"]=Math.Clamp(morale-2,30,99);
                int level=(int)Math.Clamp(team["facilities"] is JsonObject f?N(f,"academy",1):1,1,5);double academy=new[]{1.0,1.08,1.16,1.24,1.32}[level-1];
                double gain=(4.2+gap*1.45)*roleMult*mentor*ageMult*moraleMult*plan.SpeedMult*academy*development;
                double xp=N(p,"trainingXp")+gain;p["trainingXp"]=xp;
                if(xp<100)continue;p["trainingXp"]=xp-100;double from=N(p,"overall");var skills=O(p["skills"]);string k1=WeightedSkill(p,plan,random);
                double cap=Math.Min(99,Math.Max(N(p,"potential")+3,N(skills,k1,65)+1));skills[k1]=Math.Clamp(N(skills,k1,65)+1,30,cap);
                var growth=p["seasonGrowth"] as JsonObject;if(growth==null){growth=new JsonObject();p["seasonGrowth"]=growth;}growth[k1]=N(growth,k1)+1;
                if(gap>=4||plan.Id=="intensive"){string k2=WeightedSkill(p,plan,random);skills[k2]=Math.Clamp(N(skills,k2,65)+1,30,Math.Min(99,N(p,"potential")+4));growth[k2]=N(growth,k2)+1;}
                if(plan.Id=="intensive"&&role!="bench"&&N(p,"potential")<94&&random()<.22)p["potential"]=N(p,"potential")+1;
                double to=Overall(p);p["overall"]=to;if(age<=24)p["potential"]=Math.Max(N(p,"potential"),to);
                if(tid==S(state,"userTeamId")&&to>from)output.Add(new(id,from,to,Labels.TryGetValue(k1,out var label)?label:k1,plan.Label));
            }
        }
        return output;
    }
    /// <summary>Ages and develops one player at offseason. Caller owns scheduling and random stream.</summary>
    public static void Progress(JsonObject p,Func<double> random)
    {
        bool wasYouth=N(p,"age")<=YouthMaxAge;var plan=PlayerPlan(p);double age=N(p,"age")+1;p["age"]=age;double d;
        if(age<=23)d=Math.Max(0,N(p,"potential")-N(p,"overall"))*(.25+random()*.35)*plan.SpeedMult-(random()<.12?1:0);
        else if(age<=25)d=Math.Max(0,N(p,"potential")-N(p,"overall"))*(.15+random()*.3)*(wasYouth?plan.SpeedMult:1)+random()*1.5-.5;
        else if(age<=29)d=random()*3-1;else if(age<=32)d=-(random()*2.5);else d=-(1+random()*3.5);
        var skills=O(p["skills"]);var keys=Keys(p);double avg=0;foreach(string k in keys)avg+=Weight(plan,k);avg/=keys.Length;
        foreach(string k in keys)
        {
            if(skills[k]==null)continue;double ratio=wasYouth&&d>0?Weight(plan,k)/Math.Max(.1,avg):1;double delta=Round(d*ratio+(random()*2-1));skills[k]=Math.Clamp(N(skills,k)+delta,30,99);
        }
        if(wasYouth&&plan.Id=="intensive"&&N(O(p["stats"]),"gp")>=20&&N(p,"potential")<95&&random()<.28)p["potential"]=N(p,"potential")+1;
        double overall=Overall(p);p["overall"]=overall;if(age>28)p["potential"]=Math.Max(overall,N(p,"potential")-1);if(age<=27)p["potential"]=Math.Max(N(p,"potential"),overall);
        p["trainingXp"]=0;p.Remove("seasonGrowth");if(age>YouthMaxAge)p.Remove("trainingPlan");
    }
}
