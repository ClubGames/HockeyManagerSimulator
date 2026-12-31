using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

namespace HockeyManagerSimulator.Game;

/// <summary>Unit chemistry, leadership and goalkeeper freshness from chemistry.ts. No game-state mutation except the explicit team operations.</summary>
public static class Chemistry
{
    public sealed record Player(string Id,string Position,int Age,double Overall,double Morale,double Weight,string? Hand,IReadOnlyDictionary<string,double?> Skills,bool Injured=false,bool InVhl=false,bool PlayingThroughInjury=false,double Fatigue=0);
    public sealed record Archetype(string Id,string Short,string Label,string Color);
    public sealed record Breakdown(int Score,double GamesTogether,string Summary,Archetype[] Roles);
    public sealed record Tone(string Label,string Color,bool Warn);
    public sealed class Team
    {
        public string[] Players {get;set;}=Array.Empty<string>();
        public string? CaptainId {get;set;}
        public string[]? AssistantIds {get;set;}=Array.Empty<string>();
        public Lineups.Lineup Lineup {get;set;}=new();
        public Dictionary<string,double>? ChemGP {get;set;}=new();
        public Dictionary<string,double>? ChemPractice {get;set;}=new();
    }
    public static readonly IReadOnlyDictionary<string,Archetype> Archetypes=new Dictionary<string,Archetype> {
        ["sniper"]=new("sniper","СНП","Снайпер","#E5323E"),["playmaker"]=new("playmaker","ДИС","Диспетчер","#8FD8F0"),
        ["twoway"]=new("twoway","ДВУ","Двусторонний","#3FCF8E"),["power"]=new("power","СИЛ","Силовик","#F2B544"),
        ["universal"]=new("universal","УНИ","Универсал","#B9C7DA"),["offensive_d"]=new("offensive_d","АТЗ","Атакующий защ.","#8FD8F0"),
        ["stayhome_d"]=new("stayhome_d","ДОМ","Домосед","#F2B544"),["twoway_d"]=new("twoway_d","ДВЗ","Двусторонний защ.","#3FCF8E"),
        ["butterfly_g"]=new("butterfly_g","РФЛ","Вратарь-реакция","#8FD8F0"),["positional_g"]=new("positional_g","ПОЗ","Позиционный ВР","#3FCF8E")};
    private static double Skill(Player p,string name,double fallback)=>p.Skills.TryGetValue(name,out var v)?v??fallback:fallback;
    private static bool Forward(Player p)=>p.Position is "C" or "LW" or "RW";
    private static bool Defense(Player p)=>p.Position=="D";
    private static bool Goalie(Player p)=>p.Position=="G";
    private static double Round(double n)=>Math.Floor(n+.5);
    public static Archetype GetArchetype(Player p)
    {
        string id;
        if(Goalie(p))id=Skill(p,"reflexes",65)>=Skill(p,"positioning",65)+2?"butterfly_g":"positional_g";
        else if(Defense(p))
        {
            double off=(Skill(p,"passing",65)+Skill(p,"puckControl",65)+Skill(p,"shooting",60))/3,def=(Skill(p,"defense",65)+Skill(p,"checking",65))/2;
            id=off>=def+2.5?"offensive_d":def>=off+6.5?"stayhome_d":"twoway_d";
        }
        else
        {
            double sh=Skill(p,"shooting",65),pa=Skill(p,"passing",65)*.65+Skill(p,"puckControl",65)*.35,df=Skill(p,"defense",62),ch=Skill(p,"checking",62);
            id=sh>=pa+3&&sh>=df+4?"sniper":pa>=sh+2.5&&pa>=df+3?"playmaker":ch>=73&&(p.Weight>=89||ch>=sh+4)?"power":df>=71&&df>=sh-2?"twoway":"universal";
        }
        return Archetypes[id];
    }
    public static string? UnitKey(IEnumerable<string?> ids)
    { var valid=ids.Where(x=>!string.IsNullOrEmpty(x)).OrderBy(x=>x,StringComparer.Ordinal).ToArray();return valid.Length<2?null:string.Join("|",valid); }
    private static double Value(IReadOnlyDictionary<string,double>? map,string? key)=>key!=null&&map!=null&&map.TryGetValue(key,out var x)?x:0;
    public static Breakdown ForwardChemistry(string?[]? ids,IReadOnlyDictionary<string,Player> players,IReadOnlyDictionary<string,double>? games=null,IReadOnlyDictionary<string,double>? practice=null)=>Calc(ids,players,games,practice,true);
    public static Breakdown DefenseChemistry(string?[]? ids,IReadOnlyDictionary<string,Player> players,IReadOnlyDictionary<string,double>? games=null,IReadOnlyDictionary<string,double>? practice=null)=>Calc(ids,players,games,practice,false);
    private static Breakdown Calc(string?[]? ids,IReadOnlyDictionary<string,Player> players,IReadOnlyDictionary<string,double>? games,IReadOnlyDictionary<string,double>? practice,bool forward)
    {
        ids??=Array.Empty<string?>();var ps=ids.Where(id=>!string.IsNullOrEmpty(id)&&players.ContainsKey(id)).Select(id=>players[id!]).Where(p=>forward?Forward(p):Defense(p)).ToArray();
        var roles=ps.Select(GetArchetype).ToArray();
        if(ps.Length<(forward?3:2))return new(ps.Length==0?0:-2,0,forward?"Неполная тройка":"Неполная пара",roles);
        var types=roles.Select(r=>r.Id).ToArray();double pts=0;var notes=new List<string>();
        if(forward)
        {
            bool sniper=types.Contains("sniper"),play=types.Contains("playmaker"),glue=types.Any(t=>t is "twoway" or "power" or "universal");
            if(sniper&&play&&glue){pts+=2.5;notes.Add("идеальный баланс ролей");}
            else if((sniper&&play)||(play&&glue)||(sniper&&glue)){pts+=1.2;notes.Add("дополняющие роли");}
            else if(types[0]==types[1]&&types[1]==types[2]&&types[0]!="universal"&&types[0]!="twoway"){pts-=2.2;notes.Add("три однотипных игрока");}
            if(ids.Length>0&&!string.IsNullOrEmpty(ids[0])&&players.TryGetValue(ids[0]!,out var center))
            {if(center.Position=="C")pts+=.5;else{pts-=1;notes.Add("крайний на точке вбрасывания");}}
            if(ps.Any(p=>p.Hand=="L")&&ps.Any(p=>p.Hand=="R"))pts+=.5;
        }
        else
        {
            string a=types[0],b=types[1];
            if((a=="offensive_d"&&b=="stayhome_d")||(b=="offensive_d"&&a=="stayhome_d")){pts+=2.5;notes.Add("пакмувер + домосед");}
            else if(a=="twoway_d"||b=="twoway_d"){pts+=1.2;notes.Add("надёжная пара");}
            else if(a=="offensive_d"&&b=="offensive_d"){pts-=2;notes.Add("два атакующих без страховки");}
            if(ps[0].Hand!=ps[1].Hand){pts+=1;notes.Add("левый + правый хват");}
        }
        string? key=UnitKey(ids);double gp=Value(games,key),sessions=Math.Clamp(Value(practice,key),0,12);
        if(gp>=12){pts+=forward?2:1.5;notes.Add($"сыграны ({gp.ToString(CultureInfo.InvariantCulture)} игр)");}
        else if(gp>=4){pts+=forward?1:.8;notes.Add($"{gp.ToString(CultureInfo.InvariantCulture)} игр вместе");}
        if(sessions>=3){pts+=Math.Min(1,sessions/6);notes.Add($"тренировок вместе: {sessions.ToString(CultureInfo.InvariantCulture)}");}
        return new((int)Math.Clamp(Round(pts),-5,5),gp,notes.Count==0?(forward?"стандартное сочетание":"стандартная пара"):string.Join(" · ",notes),roles);
    }
    public static double UnitUnderstanding(string[] ids,IReadOnlyDictionary<string,double>? games=null,IReadOnlyDictionary<string,double>? practice=null)
    {
        if(ids.Length is not (2 or 3)||ids.Distinct().Count()!=ids.Length)return 0;var key=UnitKey(ids);return key==null?0:Math.Clamp((Value(games,key)+Value(practice,key)*.5)/12,0,1);
    }
    public static void RecordLineupGames(Team team,Lineups.Lineup lineup)
    {
        var map=new Dictionary<string,double>(team.ChemGP??new());var active=new HashSet<string>();
        foreach(var ids in lineup.F.Concat(lineup.D)){string? key=UnitKey(ids);if(key!=null){map[key]=Value(map,key)+1;active.Add(key);}}
        team.ChemGP=map.Count>16?map.OrderByDescending(x=>(active.Contains(x.Key)?1000:0)+x.Value).Take(14).ToDictionary(x=>x.Key,x=>x.Value):map;
    }
    public static void PracticeLineup(Team team,IReadOnlyDictionary<string,Player> players)
    {
        var map=new Dictionary<string,double>(team.ChemPractice??new());var active=new HashSet<string>();
        foreach(var (lines,size) in new[]{(team.Lineup.F,3),(team.Lineup.D,2)})foreach(var ids in lines)
        {
            var valid=ids.Where(id=>!string.IsNullOrEmpty(id)&&players.TryGetValue(id,out var p)&&team.Players.Contains(id)&&!p.Injured).Select(id=>id!).ToArray();
            if(valid.Length!=size||valid.Distinct().Count()!=size)continue;
            string key=UnitKey(valid)!;active.Add(key);map[key]=Math.Min(12,Value(map,key)+1);
        }
        team.ChemPractice=map.OrderByDescending(x=>active.Contains(x.Key)).ThenByDescending(x=>x.Value).Take(24).ToDictionary(x=>x.Key,x=>x.Value);
    }
    public static double LeaderScore(Player p)=>Goalie(p)?-999:p.Overall*1.15+(p.Age>=28?14:p.Age>=25?9:p.Age>=23?3:-8)+(p.Morale-65)*.25+(Skill(p,"defense",65)-65)*.15;
    public static void EnsureCaptains(Team t,IReadOnlyDictionary<string,Player> players)
    {
        var valid=t.Players.Where(id=>players.TryGetValue(id,out var p)&&!Goalie(p)&&!p.InVhl).Distinct().ToList();
        string? captain=t.CaptainId!=null&&valid.Contains(t.CaptainId)?t.CaptainId:null;
        var assistants=(t.AssistantIds??Array.Empty<string>()).Where(id=>valid.Contains(id)&&id!=captain).ToList();
        var candidates=valid.Select(id=>players[id]).OrderByDescending(LeaderScore).ToList();
        captain??=candidates.FirstOrDefault()?.Id;
        foreach(var c in candidates){if(assistants.Count>=2)break;if(c.Id!=captain&&!assistants.Contains(c.Id))assistants.Add(c.Id);}
        t.CaptainId=captain;t.AssistantIds=assistants.Take(2).ToArray();
    }
    public static void AssignTeamRole(Team t,IReadOnlyDictionary<string,Player> players,string id,string? role)
    {
        var assistants=(t.AssistantIds??Array.Empty<string>()).ToList();
        if(role=="C") {string? old=t.CaptainId;t.CaptainId=id;assistants.RemoveAll(x=>x==id);if(!string.IsNullOrEmpty(old)&&old!=id&&assistants.Count<2)assistants.Add(old);t.AssistantIds=assistants.ToArray();}
        else if(role=="A") {if(t.CaptainId==id)t.CaptainId=null;if(!assistants.Contains(id)){if(assistants.Count>=2)assistants.RemoveAt(0);assistants.Add(id);}t.AssistantIds=assistants.ToArray();EnsureCaptains(t,players);}
        else {if(t.CaptainId==id)t.CaptainId=null;t.AssistantIds=assistants.Where(x=>x!=id).ToArray();EnsureCaptains(t,players);}
    }
    public static string? PlayerRole(Team? t,string id)=>t?.CaptainId==id?"C":t?.AssistantIds?.Contains(id)==true?"A":null;
    public static double LeadershipBonus(Team? t,IReadOnlyDictionary<string,Player> players)
    {
        if(t==null)return 0;double bonus=0;
        if(t.CaptainId!=null&&players.TryGetValue(t.CaptainId,out var c)&&!c.Injured&&!c.InVhl)bonus+=c.Age>=26&&c.Morale>=70?.9:.4;
        foreach(string id in t.AssistantIds??Array.Empty<string>())if(players.TryGetValue(id,out var a)&&!a.Injured&&!a.InVhl&&a.Age>=25)bonus+=.3;
        return Math.Clamp(bonus,0,1.5);
    }
    public static bool HasMentor(Team team,IReadOnlyDictionary<string,Player> players,string youthId)
    {
        var leaders=new[]{team.CaptainId}.Concat(team.AssistantIds??Array.Empty<string>()).Where(id=>!string.IsNullOrEmpty(id)&&players.TryGetValue(id,out var p)&&p.Age>=26&&!p.Injured).ToHashSet();
        return team.Lineup.F.Concat(team.Lineup.D).Any(line=>line.Contains(youthId)&&line.Any(id=>id!=null&&leaders.Contains(id)));
    }
    public static int GoalieFreshness(Player? p)=>p==null?100:(int)Math.Clamp(Round(100-p.Fatigue),0,100);
    public static double EffectiveGoalieOverall(Player? p,int roadStreak=0)
    {
        if(p==null)return 55;int fresh=GoalieFreshness(p);double penalty=fresh<45?6+Round((45-fresh)*.15):fresh<65?Round((65-fresh)*.18):0;
        if(roadStreak>=4)penalty++;if(p.Injured&&p.PlayingThroughInjury)penalty+=3;return Math.Clamp(p.Overall-penalty,45,99);
    }
    public static Tone FreshnessTone(double fresh)=>fresh>=82?new("Свежий","#3FCF8E",false):fresh>=65?new("В тонусе","#8FD8F0",false):fresh>=48?new("Подустал","#F2B544",true):new("Измотан","#E5323E",true);
}
