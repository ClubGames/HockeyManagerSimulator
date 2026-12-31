using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>2D sampling and pacing of rinkPlayback.ts timelines. Positions are reconstructed, not recorded tracking.</summary>
public sealed class RinkTimeline
{
    public sealed record Skater(string Id,int Side,bool Goalie,ReplayPaths.Point Pos);
    public sealed record Frame(ReplayPaths.Point Puck,IReadOnlyList<Skater> Skaters,bool Faceoff=false);
    private sealed record Track(string Id,int Side,bool Goalie,IReadOnlyList<ReplayPaths.Key> Keys);
    private sealed record Clip(double Goal,IReadOnlyList<Track> Tracks,IReadOnlyList<ReplayPaths.Key> Puck);
    private sealed record Segment(double Start,double End,double Duration,Clip? Clip,double EventSec,Frame? From,Frame? To,bool Faceoff);
    private readonly List<Segment> segments=new();
    private static JsonElement G(JsonElement o,string k)=>o.ValueKind==JsonValueKind.Object&&o.TryGetProperty(k,out var v)?v:default;
    private static string S(JsonElement o,string k)=>G(o,k).ValueKind==JsonValueKind.String?G(o,k).GetString()??"":"";
    private static bool B(JsonElement o,string k)=>G(o,k).ValueKind==JsonValueKind.True;
    private static double N(JsonElement o,string k){var v=G(o,k);if(v.ValueKind!=JsonValueKind.Number||!v.TryGetDouble(out double n)||!double.IsFinite(n))throw new FormatException("Некорректные данные периода: "+k);return n;}
    private static ReplayPaths.Point Pos(JsonElement e)=>new(N(e,"x"),N(e,"y"),N(e,"h"));
    private static Frame ParseFrame(JsonElement value)
    {
        var list=G(value,"skaters");if(list.ValueKind!=JsonValueKind.Array||list.GetArrayLength()>32)throw new FormatException("Некорректный состав кадра.");
        var skaters=new List<Skater>();foreach(var e in list.EnumerateArray()){int side=(int)N(e,"side");if(side is not(0 or 1))throw new FormatException("Некорректная команда.");skaters.Add(new Skater(S(e,"id"),side,B(e,"goalie"),Pos(G(e,"pos"))));}return new Frame(Pos(G(value,"puck")),skaters,B(value,"faceoff"));
    }
    private static Clip ParseClip(JsonElement value)
    {
        var entries=G(value,"tracks");if(entries.ValueKind!=JsonValueKind.Array||entries.GetArrayLength()>32)throw new FormatException("Некорректная траектория.");
        var list=new List<Track>();foreach(var e in entries.EnumerateArray()){int side=(int)N(e,"side");if(side is not(0 or 1))throw new FormatException("Некорректная команда.");list.Add(new Track(S(e,"id"),side,B(e,"goalie"),ReplayPaths.Read(G(e,"keys"))));}
        return new Clip(N(value,"goal"),list,ReplayPaths.Read(G(value,"puck")));
    }
    public RinkTimeline(JsonElement timeline)
    {
        if(timeline.ValueKind!=JsonValueKind.Array||timeline.GetArrayLength()>3000)throw new FormatException("Некорректная лента периода.");
        foreach(var e in timeline.EnumerateArray())
        {
            double start=N(e,"start"),end=N(e,"end"),duration=N(e,"duration");if(end<start||duration<=0)throw new FormatException("Некорректная длительность отрезка.");
            var clip=G(e,"clip");if(clip.ValueKind==JsonValueKind.Object)segments.Add(new Segment(start,end,duration,ParseClip(clip),N(G(e,"event"),"sec"),null,null,false));
            else segments.Add(new Segment(start,end,duration,null,0,ParseFrame(G(e,"from")),ParseFrame(G(e,"to")),B(e,"faceoff")));
        }
    }
    private static ReplayPaths.Point Mix(ReplayPaths.Point a,ReplayPaths.Point b,double u)=>new(a.X+(b.X-a.X)*u,a.Y+(b.Y-a.Y)*u,a.H+(b.H-a.H)*u);
    public Frame? Sample(double sec)
    {
        var s=segments.FirstOrDefault(x=>sec<=x.End&&sec>=x.Start)??(segments.Count==0?null:sec<segments[0].Start?segments[0]:segments[^1]);if(s==null)return null;
        double d=s.End-s.Start,u=Math.Clamp((sec-s.Start)/(d==0?1:d),0,1);
        if(s.Clip is Clip clip)
        {
            double t=s.End==s.EventSec?u*clip.Goal:clip.Goal+u*(1-clip.Goal);
            return new Frame(ReplayPaths.Sample(clip.Puck,t),clip.Tracks.Select(p=>new Skater(p.Id,p.Side,p.Goalie,ReplayPaths.Sample(p.Keys,t))).ToArray());
        }
        var from=s.From!;var to=s.To!;var result=new List<Skater>();
        for(int i=0;i<to.Skaters.Count;i++)
        {
            var p=to.Skaters[i];var old=from.Skaters.FirstOrDefault(q=>q.Id==p.Id);
            if(old==null){var same=from.Skaters.Where(q=>q.Side==p.Side&&q.Goalie==p.Goalie).ToArray();if(same.Length>0)old=same[i%same.Length];}
            result.Add(p with {Pos=Mix(old?.Pos??p.Pos,p.Pos,u)});
        }
        return new Frame(Mix(from.Puck,to.Puck,u),result,s.Faceoff);
    }
    public double Advance(double sec,double delta,double speed)
    {
        double remaining=delta*speed,clock=sec;
        foreach(var segment in segments){if(segment.End<=clock)continue;double rate=(segment.End-segment.Start)/Math.Max(.01,segment.Duration);if(rate<=0)continue;double needed=(segment.End-clock)/rate;if(remaining<=needed)return clock+remaining*rate;remaining-=needed;clock=segment.End;}
        return clock;
    }
}
