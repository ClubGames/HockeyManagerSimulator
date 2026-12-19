using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyManagerSimulator.Game;

/// <summary>Lineup editing operations from lineupEdit.ts. They mutate the supplied working lineup only.</summary>
public static class LineupEditing
{
    public sealed record SpecialSpot(string Unit,int Idx);
    public static Lineups.Lineup Clone(Lineups.Lineup l)=>new() {F=l.F.Select(x=>x.ToArray()).ToArray(),D=l.D.Select(x=>x.ToArray()).ToArray(),Pp1=l.Pp1.ToArray(),Pp2=l.Pp2.ToArray(),Pk1=l.Pk1.ToArray(),Pk2=l.Pk2.ToArray(),StarterG=l.StarterG,BackupG=l.BackupG,U20F=l.U20F,U20D=l.U20D};
    private static string?[] Unit(Lineups.Lineup l,string unit)=>unit switch {"pp1"=>l.Pp1,"pp2"=>l.Pp2,"pk1"=>l.Pk1,"pk2"=>l.Pk2,_=>throw new ArgumentException("Unknown special unit")};
    private static void SetUnit(Lineups.Lineup l,string unit,string?[] value)
    { switch(unit) {case "pp1":l.Pp1=value;break;case "pp2":l.Pp2=value;break;case "pk1":l.Pk1=value;break;case "pk2":l.Pk2=value;break;default:throw new ArgumentException("Unknown special unit");} }
    private static string[] Units(string kind)=>kind switch {"pp"=>new[]{"pp1","pp2"},"pk"=>new[]{"pk1","pk2"},_=>throw new ArgumentException("Unknown special kind")};
    private static int Size(string kind)=>kind=="pp"?5:kind=="pk"?4:throw new ArgumentException("Unknown special kind");
    private static string?[] Pad(IEnumerable<string?> items,int size){var result=items.Take(size).ToList();while(result.Count<size)result.Add(null);return result.ToArray();}
    public static HashSet<string> DressedSkaters(Lineups.Lineup l)=>l.F.SelectMany(x=>x).Concat(l.D.SelectMany(x=>x)).Where(x=>!string.IsNullOrEmpty(x)).Select(x=>x!).ToHashSet();
    public static void Dedupe(Lineups.Lineup l,Lineups.Lineup? prev=null)
    {
        var seen=new HashSet<string>();
        string? Unique(string? id)=>string.IsNullOrEmpty(id)||!seen.Add(id)?null:id;
        l.F=l.F.Select(line=>line.Select(Unique).ToArray()).ToArray();l.D=l.D.Select(line=>line.Select(Unique).ToArray()).ToArray();
        l.StarterG=Unique(l.StarterG);l.BackupG=Unique(l.BackupG);
        if(!string.IsNullOrEmpty(l.U20F)&&!seen.Add(l.U20F))l.U20F=null;
        if(!string.IsNullOrEmpty(l.U20D)&&!seen.Add(l.U20D))l.U20D=null;
        var dressed=DressedSkaters(l);
        string? Successor(string id)
        {
            if(prev==null)return null;
            foreach(var (oldLines,newLines) in new[]{(prev.F,l.F),(prev.D,l.D)})for(int i=0;i<oldLines.Length;i++)
            {int j=Array.IndexOf(oldLines[i],id);if(j>=0)return i<newLines.Length&&j<newLines[i].Length?newLines[i][j]:null;}
            return null;
        }
        foreach(string kind in new[]{"pp","pk"})
        {
            var names=Units(kind);var all=names.SelectMany(u=>Unit(l,u)).ToArray();var used=new HashSet<string>();
            foreach(string unit in names)
            {
                var arr=Pad(Unit(l,unit),Size(kind));
                for(int i=0;i<arr.Length;i++)
                {
                    string? id=arr[i];if(!string.IsNullOrEmpty(id)&&!dressed.Contains(id)){string? next=Successor(id);id=!string.IsNullOrEmpty(next)&&dressed.Contains(next)&&!all.Contains(next)?next:null;}
                    arr[i]=string.IsNullOrEmpty(id)||!used.Add(id)?null:id;
                }
                SetUnit(l,unit,arr);
            }
        }
    }
    public static SpecialSpot? FindSpecial(Lineups.Lineup l,string kind,string id)
    {foreach(string unit in Units(kind)) {int index=Array.IndexOf(Unit(l,unit),id);if(index>=0)return new SpecialSpot(unit,index);}return null;}
    public static void AssignSpecial(Lineups.Lineup l,string unit,int index,string? id)
    {
        string kind=unit.StartsWith("pp",StringComparison.Ordinal)?"pp":"pk";int size=Size(kind);
        if(!Units(kind).Contains(unit)||index<0||index>=size)throw new ArgumentOutOfRangeException(nameof(index));
        foreach(string u in Units(kind))SetUnit(l,u,Pad(Unit(l,u),size));
        string? current=Unit(l,unit)[index];
        if(!string.IsNullOrEmpty(id)) {var at=FindSpecial(l,kind,id);if(at!=null&&(at.Unit!=unit||at.Idx!=index))Unit(l,at.Unit)[at.Idx]=current;}
        Unit(l,unit)[index]=id;
    }
    public static void AutoSpecialTeams(Lineups.Lineup l,IReadOnlyDictionary<string,Lineups.Player> players,string? kind=null)
    {
        var result=Clone(l);Lineups.BuildSpecialUnits(result,players);
        if(kind!="pk"){l.Pp1=result.Pp1;l.Pp2=result.Pp2;}if(kind!="pp"){l.Pk1=result.Pk1;l.Pk2=result.Pk2;}
    }
    public static string? EvenStrengthSpot(Lineups.Lineup l,string id)
    {
        for(int i=0;i<l.F.Length;i++)if(l.F[i].Contains(id))return $"{i+1}-е звено";
        for(int i=0;i<l.D.Length;i++)if(l.D[i].Contains(id))return $"{i+1}-я пара";return null;
    }
}
