using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Read and aggregate saved shot maps using ShotMap.tsx semantics; invalid saved points are skipped.</summary>
public static class ShotMapData
{
    public sealed record Shot(int Index, int Team, double X, double Y, double Xg, string Zone, string Outcome, int Period, string Time, string Player, string ShotType, string Strength);
    public sealed record Parsed(IReadOnlyList<Shot> Shots, int Invalid);
    /// <summary>A visible 6.25×6.25 view-box cell from the original 32×16 Gaussian grid.</summary>
    public sealed record HeatCell(int Column, int Row, string Fill, double Opacity);
    public sealed record Totals(double HomeXg, double AwayXg, int HomeDanger, int AwayDanger, int HomeShots, int AwayShots, int[] SlotCrease, int[] Circles, int[] Point);
    private static JsonElement Get(JsonElement o,string k)=>o.ValueKind==JsonValueKind.Object&&o.TryGetProperty(k,out var v)?v:default;
    private static string S(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.String?Get(o,k).GetString()??"":"";
    private static bool Number(JsonElement o,string k,out double n){n=0;var v=Get(o,k);return v.ValueKind==JsonValueKind.Number&&v.TryGetDouble(out n)&&double.IsFinite(n);}
    public static Parsed Read(JsonElement raw)
    {
        var shots=new List<Shot>();int invalid=0;if(raw.ValueKind!=JsonValueKind.Array)return new Parsed(shots,0);
        int index=0;foreach(var p in raw.EnumerateArray())
        {
            int i=index++; if(i>=10000){invalid++;continue;}
            string zone=S(p,"zone"),outcome=S(p,"outcome");
            if(!Number(p,"t",out var team)||team is not (0 or 1)||!Number(p,"x",out var x)||x<0||x>100||!Number(p,"y",out var y)||y<0||y>100||!Number(p,"xg",out var xg)||xg<0||xg>1||!Number(p,"period",out var period)||period<1||period>100||period!=Math.Floor(period)||zone is not ("crease" or "slot" or "circles" or "point" or "perimeter")||outcome is not ("goal" or "save" or "miss")) {invalid++;continue;}
            string strength=S(p,"strength");if(strength is not ("EV" or "4v4" or "PP" or "SH" or "EN" or "SO"))strength="";
            shots.Add(new Shot(i,(int)team,x,y,xg,zone,outcome,(int)period,S(p,"time"),S(p,"player"),S(p,"shotType"),strength));
        }
        return new Parsed(shots,invalid);
    }
    // team = -1 means both. Danger filter includes goals below the xG threshold, like the original.
    public static IReadOnlyList<Shot> Filter(IReadOnlyList<Shot> shots,int team,int period,bool danger,string strength="*") => shots.Where(s=>(team==-1||s.Team==team)&&(period==0||s.Period==period)&&(!danger||s.Xg>=.12||s.Outcome=="goal")&&(strength=="*"||s.Strength==strength)).ToArray();
    // Like the original, totals depend on period only, not team or danger filters.
    public static Totals Sum(IReadOnlyList<Shot> shots,int period)
    {
        double[] xg={0,0};int[] danger={0,0},count={0,0},slot={0,0},circles={0,0},point={0,0};
        foreach(var s in shots){if(period!=0&&s.Period!=period)continue;xg[s.Team]+=s.Xg;count[s.Team]++;if(s.Xg>=.12)danger[s.Team]++;(s.Zone is "crease" or "slot"?slot:s.Zone=="circles"?circles:point)[s.Team]++;}
        return new Totals(xg[0],xg[1],danger[0],danger[1],count[0],count[1],slot,circles,point);
    }
    /// <summary>Original heat weights, cutoff, normalization, color thresholds and opacity. The draw layer may interpolate pixels.</summary>
    public static IReadOnlyList<HeatCell> Heat(IReadOnlyList<Shot> shots)
    {
        if(shots.Count==0)return Array.Empty<HeatCell>();
        const int columns=32, rows=16;const double cell=6.25, sigma2=2*11.5*11.5, cutoff=620;
        double[] grid=new double[columns*rows];double reach=Math.Sqrt(cutoff);
        // The bounded region is an optimization only: every cell receives shots in original order.
        foreach(var s in shots)
        {
            double sx=s.X*2,sy=s.Y,weight=.55+s.Xg*3.2;
            int c0=Math.Max(0,(int)Math.Ceiling((sx-reach)/cell-.5)),c1=Math.Min(columns-1,(int)Math.Floor((sx+reach)/cell-.5));
            int r0=Math.Max(0,(int)Math.Ceiling((sy-reach)/cell-.5)),r1=Math.Min(rows-1,(int)Math.Floor((sy+reach)/cell-.5));
            for(int r=r0;r<=r1;r++)for(int c=c0;c<=c1;c++)
            {
                double dx=(c+.5)*cell-sx,dy=(r+.5)*cell-sy,d2=dx*dx+dy*dy;if(d2>cutoff)continue;
                grid[r*columns+c]+=weight*Math.Exp(-d2/sigma2);
            }
        }
        double peak=grid.Max();if(peak<=.001)return Array.Empty<HeatCell>();var output=new List<HeatCell>();
        for(int r=0;r<rows;r++)for(int c=0;c<columns;c++)
        {
            double norm=grid[r*columns+c]/peak;if(norm<.08)continue;
            string fill=norm>=.72?"#EF4444":norm>=.48?"#F97316":norm>=.26?"#FACC15":"#38BDF8";
            output.Add(new HeatCell(c,r,fill,Math.Min(.78,.16+norm*.66)));
        }
        return output;
    }
    public static double Radius(double xg)=>Math.Max(1.9,Math.Min(6.4,1.6+Math.Sqrt(xg)*8.2));
}
