using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace HockeyManagerSimulator.Game;

/// <summary>Regular-season matchup and calendar generator ported from game/schedule.ts.</summary>
public static class SeasonSchedule
{
    public sealed record Team(string Id, string? Conference = null, string? Division = null);
    public sealed record Game(int Id, int Day, string Home, string Away);
    public sealed record Result(List<List<Game>> Days, int NextId);
    public sealed record Layout(int Days, int Start, List<(int From, int To)> Breaks);
    private sealed record Pair(string Home, string Away, double Random);
    private sealed class TeamState { public int Played, Last = -99, Streak, Target, RemH, RemA; public string Venue = "", Host = ""; }
    private static int Round(double n) => (int)Math.Floor(n + .5);
    public static int StartYear(string season = "2025/26")
    {
        var match = Regex.Match(season ?? "", @"^\d{4}");
        return match.Success && int.TryParse(match.Value, out int year) && year != 0 ? year : 2025;
    }
    // JavaScript Date/Date.UTC interpret years 0..99 as 1900..1999.
    public static int CalendarYear(int year) => year is >= 0 and <= 99 ? year + 1900 : year;
    public static Layout SeasonLayout(int gamesPerTeam, string season = "2025/26")
    {
        int year = StartYear(season);
        if (gamesPerTeam < 40) return new Layout(Math.Max(1, Round(gamesPerTeam * 2.6)), 0, new());
        int start = 2;
        while (new DateTime(CalendarYear(year), 9, 1).AddDays(start).DayOfWeek != DayOfWeek.Saturday) start++;
        int days = start + Round(gamesPerTeam * 2.9), nov = (int)Math.Floor(days * .39);
        int at(double f) => Round(days * f);
        int asg = Math.Max(12, Math.Min(Math.Max(12, days - 8), at(.62)));
        return new Layout(days, start, new() { (nov, nov + 5), (at(.525), at(.525) + 4), (asg - 1, asg + 1), (at(.8), at(.8) + 5) });
    }
    private static Func<double> Rng(uint seed)
    {
        uint n = seed == 0 ? 1 : seed;
        return () => { n = unchecked(n * 1664525 + 1013904223); return n / 4294967296.0; };
    }
    public static List<(string Home, string Away)> BuildMatchups(IReadOnlyList<Team> teams, int gamesPerTeam, Func<double> rand)
    {
        int n = teams.Count; if (n < 2) return new();
        var need = Enumerable.Repeat(gamesPerTeam, n).ToArray(); var count = new int[n,n];
        void Add(int a, int b, int k) { count[a,b] += k; count[b,a] += k; need[a] -= k; need[b] -= k; }
        var confs = teams.Select(t => t.Conference ?? "").Distinct().Where(c => c.Length > 0).ToList();
        bool hasConf = confs.Count == 2 && teams.All(t => !string.IsNullOrEmpty(t.Conference)) && confs.All(c => teams.Count(t => t.Conference == c) >= 2);
        bool Same(int a, int b) => hasConf && teams[a].Conference == teams[b].Conference;
        bool SameDiv(int a, int b) => Same(a,b) && !string.IsNullOrEmpty(teams[a].Division) && teams[a].Division == teams[b].Division;
        while (need.All(x => x >= 2 * (n - 1))) for (int a=0; a<n; a++) for (int b=a+1; b<n; b++) Add(a,b,2);
        if (hasConf)
        {
            int[] sizes = teams.Select(t => teams.Count(x => x.Conference == t.Conference)).ToArray();
            while (need.Select((x,i) => x >= 2*(sizes[i]-1)).All(x=>x))
                for (int a=0; a<n; a++) for (int b=a+1; b<n; b++) if (Same(a,b)) Add(a,b,2);
        }
        var extra = new List<(int A, int B)>();
        void Fill(List<int> pool)
        {
            var used = new HashSet<(int,int)>();
            for (int guard=0; guard<10000; guard++)
            {
                var open = pool.Where(i => need[i]>0).OrderByDescending(i => need[i]).ThenBy(i=>i).ToList();
                if (open.Count<2) return;
                int a=open[0]; var cands=open.Skip(1).Where(b=>!used.Contains((Math.Min(a,b),Math.Max(a,b)))).ToList();
                var list=(cands.Count>0?cands:open.Skip(1)).Select(b => (B:b, K:need[b]*10+(SameDiv(a,b)?3:Same(a,b)?1.5:0)-count[a,b]*.1+rand()*.2)).OrderByDescending(x=>x.K).Take(need[a]).ToList();
                if (list.Count==0) return;
                foreach (var x in list) { Add(a,x.B,1); extra.Add((a,x.B)); used.Add((Math.Min(a,x.B),Math.Max(a,x.B))); }
            }
        }
        if (hasConf) foreach (string conf in confs) Fill(Enumerable.Range(0,n).Where(i=>teams[i].Conference==conf).ToList());
        Fill(Enumerable.Range(0,n).ToList());
        var homes=new int[n]; var away=new int[n]; var output=new List<(int H,int A)>();
        for (int a=0;a<n;a++) for (int b=a+1;b<n;b++)
        {
            int countBase=count[a,b]-extra.Count(e=>(e.A==a&&e.B==b)||(e.A==b&&e.B==a));
            for(int k=0;k<countBase;k++) { int h=k%2!=0?b:a, v=k%2!=0?a:b; output.Add((h,v)); homes[h]++; away[v]++; }
        }
        // The original orients all extra pairs using the same initial home/away counts.
        var ext=extra.Select(e=>homes[e.A]-away[e.A]<=homes[e.B]-away[e.B]?(H:e.A,A:e.B):(H:e.B,A:e.A)).ToList();
        foreach (var (h,v) in ext) { homes[h]++; away[v]++; }
        for (int pass=0;pass<20;pass++)
        {
            bool changed=false;
            for(int i=0;i<ext.Count;i++)
            {
                var (h,v)=ext[i]; int dh=homes[h]-away[h], dv=homes[v]-away[v];
                if ((dh-dv>=2+1e-9 && dh>0 && dv<0) || dh-dv>2)
                { ext[i]=(v,h); homes[h]--; away[h]++; homes[v]++; away[v]--; changed=true; }
            }
            if (!changed) break;
        }
        output.AddRange(ext);
        return output.Select(x=>(teams[x.H].Id,teams[x.A].Id)).ToList();
    }
    public static Result Build(IReadOnlyList<Team> teams, int gamesPerTeam, int firstId = 1, string season = "2025/26", IReadOnlyList<(int From, int To)>? breaks = null)
    {
        int n=teams.Count; if(n<2) return new Result(new(), firstId);
        int year=StartYear(season); var rand=Rng(unchecked((uint)(year*7919+n*131+gamesPerTeam)));
        var pool=BuildMatchups(teams,gamesPerTeam,rand).Select(p=>new Pair(p.Home,p.Away,rand())).ToList();
        int total=pool.Count; if(total==0) return new Result(new(),firstId);
        var conf=teams.ToDictionary(t=>t.Id,t=>t.Conference??""); var div=teams.ToDictionary(t=>t.Id,t=>t.Division??"");
        var layout=SeasonLayout(gamesPerTeam,season);
        int D=Math.Max(layout.Days,(int)Math.Ceiling(total/(double)Math.Max(1,n/2)*1.6)+layout.Start);
        var off=new bool[D];
        foreach(var (a,b) in breaks??layout.Breaks) for(int d=Math.Max(a,0);d<=b&&d<D;d++) off[d]=true;
        for(int d=0;d<layout.Start;d++) off[d]=true;
        var playable=Enumerable.Range(0,D).Where(d=>!off[d]).ToArray();
        int maxPerDay=n/2;
        var weights=playable.Select(d=> {var wd=new DateTime(CalendarYear(year),9,1).AddDays(d).DayOfWeek; return wd is DayOfWeek.Sunday or DayOfWeek.Tuesday or DayOfWeek.Thursday or DayOfWeek.Saturday ? 1.25 : .8;}).ToArray();
        double sum=weights.Sum(), acc=0; int given=0; var quota=new Dictionary<int,int>();
        for(int i=0;i<playable.Length;i++) { acc+=total*weights[i]/sum; int q=Math.Min(maxPerDay,Round(acc)-given); quota[playable[i]]=Math.Max(0,q); given+=Math.Max(0,q); }
        var states=teams.ToDictionary(t=>t.Id,_=>new TeamState());
        foreach(var g in pool) { states[g.Home].Target++;states[g.Away].Target++;states[g.Home].RemH++;states[g.Away].RemA++; }
        string Key(string a,string b)=>string.CompareOrdinal(a,b)<0?a+"|"+b:b+"|"+a;
        var pairTotal=new Dictionary<string,int>();var pairMet=new Dictionary<string,int>();var pairLast=new Dictionary<string,int>();
        foreach(var g in pool) { string k=Key(g.Home,g.Away); pairTotal[k]=pairTotal.GetValueOrDefault(k)+1; }
        int first=playable.Length>0?playable[0]:0, span=Math.Max(1,(playable.Length>0?playable[^1]:D-1)-first);
        double ScoreSide(TeamState t,string venue,int d)
        {
            double progress=(d-first)/(double)span, sc=(t.Target*progress-t.Played)*1.6;
            int rem=t.RemH+t.RemA, lean=venue=="H"?t.RemH-t.RemA:t.RemA-t.RemH;
            sc+=lean*(rem<16?.6:.25); int rest=d-t.Last;
            sc+=rest>=5?2:rest>=4?1.2:rest==3?.5:0;
            if(t.Venue==venue) sc+=t.Streak==1?.6:t.Streak==2?.1:t.Streak==3?-1.4:-4;
            else if(t.Venue!="") sc+=t.Streak>=4?1.6:t.Streak==3?.9:t.Streak==1?-.25:0;
            return sc;
        }
        var days=new List<List<Game>>(); int gid=firstId;
        void Place(int d,Pair g)
        {
            var h=states[g.Home];var a=states[g.Away];
            foreach(var (t,v) in new[]{(h,"H"),(a,"A")}) {t.Streak=t.Venue==v?t.Streak+1:1;t.Venue=v;t.Last=d;t.Played++;}
            a.Host=g.Home;h.Host=g.Home;h.RemH--;a.RemA--;
            string k=Key(g.Home,g.Away);pairMet[k]=pairMet.GetValueOrDefault(k)+1;pairLast[k]=d;
            while(days.Count<=d) days.Add(new());days[d].Add(new Game(gid++,d,g.Home,g.Away));
        }
        int RunDay(int d,int want,bool strict)
        {
            var busy=new HashSet<string>();double progress=(d-first)/(double)span;var scored=new List<(int Index,double Score)>();
            for(int i=0;i<pool.Count;i++)
            {
                var g=pool[i];var h=states[g.Home];var a=states[g.Away];
                if(h.Last>=d-1||a.Last>=d-1) {if(strict||h.Last==d||a.Last==d) continue;}
                if(strict&&((h.Venue=="H"&&h.Streak>=5)||(a.Venue=="A"&&a.Streak>=5))) continue;
                string k=Key(g.Home,g.Away); double sc=ScoreSide(h,"H",d)+ScoreSide(a,"A",d)+((g.Random*7.3+d*.618)%1)*1.2;
                if(h.Last>=d-1||a.Last>=d-1) sc-=6;
                if(a.Venue=="A"&&a.Host!="") sc+=conf[a.Host]==conf[g.Home]?(div[a.Host]!=""&&div[a.Host]==div[g.Home]?.9:.5):-.4;
                int met=pairMet.GetValueOrDefault(k),tot=pairTotal.GetValueOrDefault(k,1);double ratio=(met+.5)/tot;
                if(ratio>progress+.25) sc-=2.5; else if(ratio<progress-.2) sc+=1.5+(progress-.2-ratio)*6;
                if(pairLast.TryGetValue(k,out int last)&&d-last<20) sc-=(20-(d-last))*.2;
                scored.Add((i,sc));
            }
            var take=new List<int>();
            foreach(var item in scored.OrderByDescending(x=>x.Score))
            {
                if(take.Count>=want) break;var g=pool[item.Index];if(busy.Contains(g.Home)||busy.Contains(g.Away))continue;
                busy.Add(g.Home);busy.Add(g.Away);take.Add(item.Index);
            }
            take.Sort((a,b)=>b.CompareTo(a));foreach(int i in take) {var g=pool[i];pool.RemoveAt(i);Place(d,g);}return take.Count;
        }
        var suffix=new int[playable.Length+1];for(int i=playable.Length-1;i>=0;i--) suffix[i]=suffix[i+1]+quota[playable[i]];
        for(int idx=0;idx<playable.Length;idx++)
        {
            if(pool.Count==0) break;int d=playable[idx],left=playable.Length-idx,behind=pool.Count-suffix[idx];
            int want=Math.Min(maxPerDay,Math.Min(quota[d]+Math.Max(0,(int)Math.Ceiling(behind/(double)Math.Max(1,Math.Min(left,10)))),pool.Count));
            int got=RunDay(d,want,true);if(got<want)RunDay(d,want-got,false);
        }
        int extraDay=D;while(pool.Count>0) {if(RunDay(extraDay,maxPerDay,false)==0)RunDay(extraDay,maxPerDay,false);extraDay++;if(extraDay>D+400)break;}
        while(days.Count<D)days.Add(new());return new Result(days,gid);
    }
}
