using System;
namespace HockeyManagerSimulator.Game;

// Read-only projection of scouting.ts; no mutation of the career state.
public static class CareerScouting
{
    public sealed record Estimate(int Value,int Error,bool Exact,double Knowledge);
    private static int Round(double x)=>(int)Math.Floor(x+0.5);
    public static Estimate Overall(string id,string season,int overall,double rawKnowledge,int facilityLevel,bool own)
    {
        if(own)return new Estimate(overall,0,true,100);
        int fame=overall>=84?70:overall>=80?55:overall>=75?35:overall>=70?20:8;
        double k=Math.Clamp(Math.Max(rawKnowledge,fame)+(rawKnowledge>0?Math.Min(15,fame*.25):0),0,100);
        if(k>=96)return new Estimate(overall,0,true,k);
        int[] spread={8,7,6,5,4};int err=Math.Max(1,Round(spread[Math.Clamp(facilityLevel,1,5)-1]*(1-k/100)));
        uint h=2166136261;foreach(char c in id+"|"+season){h^=c;h=unchecked(h*16777619);}
        double noise=(h%20001)/10000.0-1;int bias=Round(noise*err*.75);
        return new Estimate(Math.Clamp(overall+bias,40,99),err,false,k);
    }
}
