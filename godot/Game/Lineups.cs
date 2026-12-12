using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace HockeyManagerSimulator.Game;

/// <summary>Auto, sanitize and match preparation from ai.ts; caller supplies cap suspensions and foreign limit.</summary>
public static class Lineups
{
    public sealed record Player(string Id,string Position,int Overall,int Age,string? Country,IReadOnlyDictionary<string,double?> Skills,
        bool Injured=false,int? InjuryDays=null,bool InLtir=false,bool PlayingThroughInjury=false,bool InVhl=false,double Fatigue=0);
    public sealed record Constraints(int? ForeignLimit=null,IReadOnlySet<string>? Excluded=null,string? Phase=null);
    public sealed class Lineup
    {
        [JsonPropertyName("F")] public string?[][] F {get;set;}=Enumerable.Range(0,4).Select(_=>new string?[3]).ToArray();
        [JsonPropertyName("D")] public string?[][] D {get;set;}=Enumerable.Range(0,3).Select(_=>new string?[2]).ToArray();
        public string?[] Pp1 {get;set;}=Array.Empty<string?>(); public string?[] Pp2 {get;set;}=Array.Empty<string?>();
        public string?[] Pk1 {get;set;}=Array.Empty<string?>(); public string?[] Pk2 {get;set;}=Array.Empty<string?>();
        public string? StarterG {get;set;} public string? BackupG {get;set;} public string? U20F {get;set;} public string? U20D {get;set;}
    }
    private static bool Forward(Player p)=>p.Position is "C" or "LW" or "RW";
    private static bool Defense(Player p)=>p.Position=="D";
    private static bool Goalie(Player p)=>p.Position=="G";
    private static bool Leg(Player p)=>NationalityRules.IsLegionnaire(p.Country);
    private static bool U20(Player p)=>p.Age<=20&&!Goalie(p)&&!Leg(p)&&!p.InVhl;
    private static bool Unavailable(Player p,string? phase)=>p.InLtir||(p.Injured&&!(phase=="playoffs"&&p.PlayingThroughInjury&&p.InjuryDays<=6));
    private static IOrderedEnumerable<Player> ByOverall(IEnumerable<Player> list)=>list.OrderByDescending(p=>p.Overall).ThenBy(p=>p.Age);
    private static Ratings.Player Rating(Player p)=>new(p.Position,p.Skills,p.Injured,p.PlayingThroughInjury,p.InLtir);
    private static double Attack(Player p)=>Ratings.Attack(Rating(p));
    private static double DefenseRating(Player p)=>Ratings.Defense(Rating(p));
    private static string?[] Pad(IEnumerable<string> list,int n) {var items=list.Cast<string?>().Take(n).ToList();while(items.Count<n)items.Add(null);return items.ToArray();}
    public static void BuildSpecialUnits(Lineup lineup,IReadOnlyDictionary<string,Player> players)
    {
        var dressed=lineup.F.SelectMany(x=>x).Concat(lineup.D.SelectMany(x=>x)).Where(x=>!string.IsNullOrEmpty(x)&&players.ContainsKey(x)&&!Goalie(players[x])).Select(x=>x!).ToArray();
        var f=dressed.Where(id=>!Defense(players[id])).ToArray();var d=dressed.Where(id=>Defense(players[id])).ToArray();
        var fa=f.OrderByDescending(id=>Attack(players[id])).ToArray();var da=d.OrderByDescending(id=>Attack(players[id])).ToArray();
        var fd=f.OrderByDescending(id=>DefenseRating(players[id])).ToArray();var dd=d.OrderByDescending(id=>DefenseRating(players[id])).ToArray();
        lineup.Pp1=Pad(fa.Take(3).Concat(da.Take(2)),5);lineup.Pp2=Pad(fa.Skip(3).Take(3).Concat(da.Skip(2).Take(2)),5);
        lineup.Pk1=Pad(fd.Take(2).Concat(dd.Take(2)),4);lineup.Pk2=Pad(fd.Skip(2).Take(2).Concat(dd.Skip(2).Take(2)),4);
    }
    private static List<Player> Available(IReadOnlyList<string> ids,IReadOnlyDictionary<string,Player> players,Constraints opts)=>ids.Where(players.ContainsKey).Select(id=>players[id]).Where(p=>!Unavailable(p,opts.Phase)&&!p.InVhl&&!(opts.Excluded?.Contains(p.Id)??false)).ToList();
    public static Lineup Auto(IReadOnlyList<string> ids,IReadOnlyDictionary<string,Player> players,Constraints? options=null)
    {
        var opts=options??new Constraints();var avail=Available(ids,players,opts);
        if(opts.ForeignLimit is int limit)
        {
            var legs=ByOverall(avail.Where(Leg)).ToList();
            if(legs.Count>limit)
            {
                bool hasDomGoalie=avail.Any(p=>Goalie(p)&&!Leg(p));var allowed=new HashSet<string>();
                if(!hasDomGoalie&&limit>0) {var top=legs.FirstOrDefault(Goalie);if(top!=null)allowed.Add(top.Id);}
                foreach(var p in legs) {if(allowed.Count>=limit)break;allowed.Add(p.Id);}
                avail=avail.Where(p=>!Leg(p)||allowed.Contains(p.Id)).ToList();
            }
        }
        var f=avail.Where(Forward).ToList();var d=ByOverall(avail.Where(Defense)).ToList();var g=ByOverall(avail.Where(Goalie)).ToList();var used=new HashSet<string>();
        string? Take(string pref)
        {
            Player? best=null;int bv=-1_000_000_000;
            foreach(var p in f) {if(used.Contains(p.Id))continue;int pen=p.Position==pref?0:p.Position=="C"?5:3;int v=p.Overall-pen;if(v>bv){bv=v;best=p;}}
            if(best!=null)used.Add(best.Id);return best?.Id;
        }
        var l=new Lineup();for(int i=0;i<4;i++)l.F[i]=new[]{Take("C"),Take("LW"),Take("RW")};
        for(int i=0;i<3;i++) {string? x=d.ElementAtOrDefault(2*i)?.Id,y=d.ElementAtOrDefault(2*i+1)?.Id;if(x!=null)used.Add(x);if(y!=null)used.Add(y);l.D[i]=new[]{x,y};}
        BuildSpecialUnits(l,players);l.StarterG=g.ElementAtOrDefault(0)?.Id;l.BackupG=g.ElementAtOrDefault(1)?.Id;
        l.U20F=ByOverall(f.Where(p=>!used.Contains(p.Id)&&U20(p))).FirstOrDefault()?.Id;
        l.U20D=ByOverall(d.Where(p=>!used.Contains(p.Id)&&U20(p))).FirstOrDefault()?.Id;return l;
    }
    private static string? Slot(string?[][] lines,int row,int column)=>row<lines.Length&&lines[row]!=null&&column<lines[row].Length?lines[row][column]:null;
    public static Lineup Sanitize(Lineup input,IReadOnlyList<string> ids,IReadOnlyDictionary<string,Player> players,Constraints? options=null)
    {
        var opts=options??new Constraints();int legCount=0;var used=new HashSet<string>();
        bool CanLeg(Player p)=>opts.ForeignLimit==null||!Leg(p)||legCount<opts.ForeignLimit;
        void Mark(Player p) {used.Add(p.Id);if(Leg(p))legCount++;}
        bool Ok(string? id)=>!string.IsNullOrEmpty(id)&&players.TryGetValue(id,out var p)&&!Unavailable(p,opts.Phase)&&!p.InVhl&&!(opts.Excluded?.Contains(id)??false)&&ids.Contains(id)&&!Goalie(p);
        var avail=Available(ids,players,opts);var f=ByOverall(avail.Where(Forward)).ToList();var d=ByOverall(avail.Where(Defense)).ToList();var g=ByOverall(avail.Where(Goalie)).ToList();var output=new Lineup();
        bool GoalieOk(string? id)=>!string.IsNullOrEmpty(id)&&players.TryGetValue(id,out var p)&&Goalie(p)&&!Unavailable(p,opts.Phase)&&!p.InVhl&&!(opts.Excluded?.Contains(id)??false)&&ids.Contains(id);
        string? PickGoalie(params string?[] pref)
        {
            foreach(var id in pref)if(GoalieOk(id)&&!used.Contains(id!)&&CanLeg(players[id!])){Mark(players[id!]);return id;}
            var goalie=g.FirstOrDefault(p=>!used.Contains(p.Id)&&CanLeg(p))??g.FirstOrDefault(p=>!used.Contains(p.Id));
            if(goalie!=null)Mark(goalie);return goalie?.Id;
        }
        string? Pick(string? id,string pref)
        {
            if(Ok(id)&&!used.Contains(id!)&&CanLeg(players[id!])){Mark(players[id!]);return id;}
            var list=pref=="D"?d:f;Player? best=null;int bestValue=-1_000_000_000;
            foreach(var p in list) {if(used.Contains(p.Id)||!CanLeg(p))continue;int pen=pref=="D"?0:p.Position==pref?0:p.Position=="C"?5:3;int v=p.Overall-pen;if(v>bestValue){best=p;bestValue=v;}}
            if(best!=null)Mark(best);return best?.Id;
        }
        output.StarterG=PickGoalie(input.StarterG,input.BackupG);
        for(int i=0;i<4;i++)output.F[i]=new[]{Pick(Slot(input.F,i,0),"C"),Pick(Slot(input.F,i,1),"LW"),Pick(Slot(input.F,i,2),"RW")};
        for(int i=0;i<3;i++)output.D[i]=new[]{Pick(Slot(input.D,i,0),"D"),Pick(Slot(input.D,i,1),"D")};
        output.BackupG=PickGoalie(input.BackupG);
        var dressed=output.F.SelectMany(x=>x).Concat(output.D.SelectMany(x=>x)).Where(x=>!string.IsNullOrEmpty(x)).Select(x=>x!).Distinct().ToArray();
        var df=dressed.Where(id=>Forward(players[id])).ToArray();var dd=dressed.Where(id=>Defense(players[id])).ToArray();
        var fa=df.OrderByDescending(id=>Attack(players[id])).ToArray();var da=dd.OrderByDescending(id=>Attack(players[id])).ToArray();
        var fd=df.OrderByDescending(id=>DefenseRating(players[id])).ToArray();var de=dd.OrderByDescending(id=>DefenseRating(players[id])).ToArray();
        string?[] Unit(string?[]? orig,int n,IEnumerable<string> fallback,HashSet<string>? reserved=null)
        {
            reserved??=new();var res=new List<string?>();
            foreach(var id in orig??Array.Empty<string?>()) {if(res.Count>=n)break;if(!string.IsNullOrEmpty(id)&&dressed.Contains(id)&&!reserved.Contains(id)&&!res.Contains(id))res.Add(id);}
            foreach(var id in fallback){if(res.Count>=n)break;if(!reserved.Contains(id)&&!res.Contains(id))res.Add(id);}return res.ToArray();
        }
        output.Pp1=Unit(input.Pp1,5,fa.Concat(da));var ppUsed=output.Pp1.Where(x=>x!=null).Select(x=>x!).ToHashSet();
        output.Pp2=Unit(input.Pp2,5,fa.Skip(3).Concat(da.Skip(2)).Concat(fa).Concat(da),ppUsed);
        output.Pk1=Unit(input.Pk1,4,fd.Concat(de));var pkUsed=output.Pk1.Where(x=>x!=null).Select(x=>x!).ToHashSet();
        output.Pk2=Unit(input.Pk2,4,fd.Skip(2).Concat(de.Skip(2)).Concat(fd).Concat(de),pkUsed);
        if(Ok(input.U20F)&&!used.Contains(input.U20F!)&&U20(players[input.U20F!])&&Forward(players[input.U20F!]))output.U20F=input.U20F;
        else output.U20F=f.FirstOrDefault(p=>!used.Contains(p.Id)&&U20(p))?.Id;
        if(output.U20F!=null)used.Add(output.U20F);
        if(Ok(input.U20D)&&!used.Contains(input.U20D!)&&U20(players[input.U20D!])&&Defense(players[input.U20D!]))output.U20D=input.U20D;
        else output.U20D=d.FirstOrDefault(p=>!used.Contains(p.Id)&&U20(p))?.Id;
        return output;
    }
    private static int Freshness(Player p)=>Math.Clamp((int)Math.Floor(100-p.Fatigue+.5),0,100);
    public static bool RestTiredStarter(Lineup l,IReadOnlyDictionary<string,Player> players)
    {
        if(l.StarterG==null||l.BackupG==null||!players.TryGetValue(l.StarterG,out var s)||!players.TryGetValue(l.BackupG,out var b)||b.Injured)return false;
        int sf=Freshness(s),bf=Freshness(b);return sf<60&&bf>=sf+15&&b.Overall>=s.Overall-12;
    }
    public static Lineup Prepare(Lineup input,IReadOnlyList<string> ids,IReadOnlyDictionary<string,Player> players,Constraints opts,bool user,bool autoGoalie,Func<double> random)
    {
        var l=user?Sanitize(input,ids,players,opts):Auto(ids,players,opts);
        if(user) {if(autoGoalie&&RestTiredStarter(l,players))(l.StarterG,l.BackupG)=(l.BackupG,l.StarterG);}
        else if(l.StarterG!=null&&l.BackupG!=null)
        {
            var s=players[l.StarterG];var b=players[l.BackupG];int sf=Freshness(s),bf=Freshness(b);
            if((sf<64&&bf>=sf+12)||(b.Overall>=s.Overall-7&&random()<.24))(l.StarterG,l.BackupG)=(l.BackupG,l.StarterG);
        }
        return l;
    }
}
