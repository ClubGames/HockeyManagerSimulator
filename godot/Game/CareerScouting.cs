using System;
namespace HockeyManagerSimulator.Game;

// Read-only projection of scouting.ts; no mutation of the career state.
public static class CareerScouting
{
    public sealed record Estimate(int Value,int Error,bool Exact,double Knowledge);
    private static int Round(double x)=>(int)Math.Floor(x+0.5);
    private static int Level(double level)=>Math.Clamp(Round(level),1,5);
    public static int Slots(double level)=>1+Level(level);
    public static double Knowledge(int overall,double rawKnowledge,bool own)
    {
        if(own)return 100;
        int fame=overall>=84?70:overall>=80?55:overall>=75?35:overall>=70?20:8;
        return Math.Clamp(Math.Max(rawKnowledge,fame)+(rawKnowledge>0?Math.Min(15,fame*.25):0),0,100);
    }
    private static double Noise(string id,string salt)
    {
        uint h=2166136261;foreach(char c in id+"|"+salt){h^=c;h=unchecked(h*16777619);}
        return (h%20001)/10000.0-1;
    }
    public static Estimate Overall(string id,string season,int overall,double rawKnowledge,double facilityLevel,bool own)
    {
        double k=Knowledge(overall,rawKnowledge,own);
        if(k>=96)return new Estimate(overall,0,true,k);
        int[] spread={8,7,6,5,4};int err=Math.Max(1,Round(spread[Level(facilityLevel)-1]*(1-k/100)));
        int bias=Round(Noise(id,season)*err*.75);
        return new Estimate(Math.Clamp(overall+bias,40,99),err,false,k);
    }
    public static Estimate Potential(string id,string season,int overall,int potential,int age,double rawKnowledge,double facilityLevel,bool own)
    {
        double k=Knowledge(overall,rawKnowledge,own);
        if(k>=96)return new Estimate(potential,0,true,k);
        double youth=age<=21?1.6:age<=24?1.3:1;
        int[] spread={8,7,6,5,4};int err=Math.Max(1,Round(spread[Level(facilityLevel)-1]*youth*(1-k/100)));
        int bias=Round(Noise(id,season+"pot")*err*.8);
        return new Estimate(Math.Clamp(potential+bias,40,99),err,false,k);
    }
}
