using System;
using System.Collections.Generic;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Linear clip sampling, equivalent to samplePath in rinkPlayback.ts.</summary>
public static class ReplayPaths
{
    public readonly record struct Key(double T,double X,double Y,double H);
    public readonly record struct Point(double X,double Y,double H);
    public static IReadOnlyList<Key> Read(JsonElement input)
    {
        if(input.ValueKind!=JsonValueKind.Array||input.GetArrayLength()>1000)throw new FormatException("Некорректная траектория повтора.");
        var list=new List<Key>();double previous=double.NegativeInfinity;
        foreach(var e in input.EnumerateArray())
        {
            double N(string k){if(!e.TryGetProperty(k,out var n)||!n.TryGetDouble(out double value)||!double.IsFinite(value))throw new FormatException("Некорректная точка повтора.");return value;}
            var p=new Key(N("t"),N("x"),N("y"),N("h"));if(p.T<previous)throw new FormatException("Нарушен порядок точек повтора.");previous=p.T;list.Add(p);
        }
        return list;
    }
    public static Point Sample(IReadOnlyList<Key> path,double time,bool smooth=false)
    {
        if(path.Count==0)return new Point(50,50,0);if(time<=path[0].T)return new Point(path[0].X,path[0].Y,path[0].H);
        for(int i=1;i<path.Count;i++)
        {
            var a=path[i-1];var b=path[i];if(time>b.T)continue;double d=b.T-a.T;double u=Math.Clamp((time-a.T)/(d==0?1:d),0,1);if(smooth)u=u*u*(3-2*u);
            return new Point(a.X+(b.X-a.X)*u,a.Y+(b.Y-a.Y)*u,a.H+(b.H-a.H)*u);
        }
        var last=path[^1];return new Point(last.X,last.Y,last.H);
    }
}
