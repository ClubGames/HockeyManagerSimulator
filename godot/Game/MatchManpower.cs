using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Presentation-only equivalent of live.ts manpower; never reads unrevealed events.</summary>
public static class MatchManpower
{
    // Advantage: -1 = full strength, -2 = equal short-handed, 0 = home, 1 = away.
    public readonly record struct Situation(int Home,int Away,int Advantage,double Remaining);
    public static Situation Calculate(JsonElement live,double sec)
    {
        if(!double.IsFinite(sec))throw new ArgumentOutOfRangeException(nameof(sec));
        if(live.ValueKind!=JsonValueKind.Object)throw new FormatException("Нет статистики штрафов.");
        int home,away;double remaining=0;
        if(live.TryGetProperty("box",out var box)&&box.ValueKind==JsonValueKind.Array&&box.GetArrayLength()==2)
        {
            var intervals=new List<(double Start,double End)>[]{new(),new()};var marks=new List<double>();
            for(int side=0;side<2;side++)
            {
                if(box[side].ValueKind!=JsonValueKind.Array)throw new FormatException("Некорректная скамейка штрафников.");
                foreach(var pair in box[side].EnumerateArray())
                {
                    if(pair.ValueKind!=JsonValueKind.Array||pair.GetArrayLength()!=2)throw new FormatException("Некорректный штраф.");
                    double start=pair[0].GetDouble(),end=pair[1].GetDouble();intervals[side].Add((start,end));
                    if(start>sec)marks.Add(start);if(end>sec)marks.Add(end);
                }
            }
            int Men(int side,double time)=>5-Math.Min(2,intervals[side].Count(p=>p.Start<=time&&time<p.End));
            home=Men(0,sec);away=Men(1,sec);
            foreach(double mark in marks.OrderBy(x=>x))if(Men(0,mark)!=home||Men(1,mark)!=away){remaining=mark-sec;break;}
        }
        else
        {
            var until=live.GetProperty("penUntil");double h=Math.Max(0,until[0].GetDouble()-sec),a=Math.Max(0,until[1].GetDouble()-sec);
            home=h>0?4:5;away=a>0?4:5;remaining=h>0&&a>0?Math.Min(h,a):Math.Max(h,a);
        }
        int advantage=home==away?(home==5?-1:-2):home>away?0:1;
        return new Situation(home,away,advantage,advantage==-1?0:remaining);
    }
}
