using System;
using System.Collections.Generic;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Linear clip sampling, equivalent to samplePath in rinkPlayback.ts.</summary>
public static class ReplayPaths
{
    public readonly record struct Key(double T,double X,double Y,double H,(double X,double Y)? Dir=null);
    public readonly record struct Point(double X,double Y,double H);
    public static IReadOnlyList<Key> Read(JsonElement input)
    {
        if(input.ValueKind!=JsonValueKind.Array||input.GetArrayLength()>1000)throw new FormatException("Некорректная траектория повтора.");
        var list=new List<Key>();double previous=double.NegativeInfinity;
        foreach(var e in input.EnumerateArray())
        {
            double N(string k){if(!e.TryGetProperty(k,out var n)||!n.TryGetDouble(out double value)||!double.IsFinite(value))throw new FormatException("Некорректная точка повтора.");return value;}
            (double X,double Y)? dir=null;
            if(e.TryGetProperty("dir",out var d)&&d.ValueKind==JsonValueKind.Object)
            {double? dx=null,dy=null;if(d.TryGetProperty("x",out var dxp)&&dxp.TryGetDouble(out var x)&&double.IsFinite(x))dx=x;if(d.TryGetProperty("y",out var dyp)&&dyp.TryGetDouble(out var y)&&double.IsFinite(y))dy=y;if(dx!=null&&dy!=null&&(dx.Value!=0||dy.Value!=0))dir=(dx.Value,dy.Value);}
            var p=new Key(N("t"),N("x"),N("y"),N("h"),dir);if(p.T<previous)throw new FormatException("Нарушен порядок точек повтора.");previous=p.T;list.Add(p);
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

    /// <summary>The recorded facing at `time`, interpolated on the circle rather than through the origin.
    /// Linearly blending opposite unit vectors would collapse them to zero and make a skater turn the wrong way.</summary>
    public static (double X,double Y)? HeadingAt(IReadOnlyList<Key> path,double time)
    {
        if(path.Count==0)return null;
        (double X,double Y)? N((double X,double Y)? d)
        {
            if(d is not { } v)return null;
            double m=Math.Sqrt(v.X*v.X+v.Y*v.Y);
            return m>1e-12?(v.X/m,v.Y/m):null;
        }
        if(time<=path[0].T)return N(path[0].Dir);
        for(int i=1;i<path.Count;i++)
        {
            var p1=path[i-1];var p2=path[i];if(time>p2.T)continue;
            var d1=N(p1.Dir);var d2=N(p2.Dir);
            // A repeated key is an exact pose, not an interval with zero length.
            if(time==p2.T)return d2??d1;
            if(d1==null||d2==null)return d1??d2;
            var a=d1.Value;var b=d2.Value;
            double u=Math.Clamp((time-p1.T)/Math.Max(1e-12,p2.T-p1.T),0,1);
            double a1=Math.Atan2(a.Y,a.X),a2=Math.Atan2(b.Y,b.X);
            double delta=Math.Atan2(Math.Sin(a2-a1),Math.Cos(a2-a1));
            double angle=a1+delta*u;
            return (Math.Cos(angle),Math.Sin(angle));
        }
        return N(path[^1].Dir);
    }
}
