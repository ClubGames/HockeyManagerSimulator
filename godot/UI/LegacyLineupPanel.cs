using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

// Displays exactly what the export stored; no auto-selection, mutation or match preparation.
internal partial class LegacyLineupPanel : VBoxContainer
{
    private readonly JsonElement _lineup,_players;
    private readonly Dictionary<string,List<string?>> _slots=new();
    internal LegacyLineupPanel(JsonElement state)
    {
        var team=Member(Member(state,"teams"),GetText(state,"userTeamId",""));
        _lineup=Member(team,"lineup");_players=Member(state,"players");
        foreach(var (key,count) in new[]{("F",4),("D",3)})
        {
            var lines=Member(_lineup,key);var values=new List<string?>();
            if(lines.ValueKind==JsonValueKind.Array)foreach(var line in lines.EnumerateArray().Take(count))
            {
                int size=key=="F"?3:2;var row=new List<string?>();
                if(line.ValueKind==JsonValueKind.Array)row.AddRange(line.EnumerateArray().Take(size).Select(Id));
                while(row.Count<size)row.Add(null);values.AddRange(row);
            }
            _slots[key]=values;
        }
        foreach(string key in new[]{"pp1","pp2","pk1","pk2"})
        {
            var raw=Member(_lineup,key);_slots[key]=raw.ValueKind==JsonValueKind.Array?raw.EnumerateArray().Take(key.StartsWith("pp")?5:4).Select(Id).ToList():new List<string?>();
        }
        foreach(string key in new[]{"starterG","backupG","u20F","u20D"})_slots[key]=new List<string?>{Id(Member(_lineup,key))};
    }
    private static string? Id(JsonElement value)=>value.ValueKind==JsonValueKind.String?value.GetString():null;
    private string PlayerName(string? id)
    {
        if(string.IsNullOrEmpty(id))return "—";
        var p=Member(_players,id);return p.ValueKind==JsonValueKind.Object?GetText(p,"name",id):id+" · нет данных";
    }
    public override void _Ready()
    {
        Name="LineupView";SizeFlagsHorizontal=SizeFlags.ExpandFill;AddThemeConstantOverride("separation",10);
        AddChild(Label("ЗВЕНЬЯ · СОХРАНЕНИЕ",20,Text,true));
        AddChild(Label("Только просмотр записанных звеньев. Автоподбор, изменения и подготовка к матчу здесь не выполняются.",12,Ice));
        if(_lineup.ValueKind!=JsonValueKind.Object){AddChild(Label("В файле нет данных о звеньях",13,Muted));return;}
        var even=PanelBox(this,"Равные составы");even.Name="EvenStrength";
        for(int i=0;i<4;i++)AddLine(even,$"{i+1}-е звено",_slots["F"].Skip(i*3).Take(3));
        for(int i=0;i<3;i++)AddLine(even,$"{i+1}-я пара",_slots["D"].Skip(i*2).Take(2));
        var goalies=PanelBox(this,"Вратари и U20");goalies.Name="LineupGoalies";
        foreach(var (key,title) in new[]{("starterG","Основной"),("backupG","Запасной"),("u20F","U20 нападающий"),("u20D","U20 защитник")})AddLine(goalies,title,_slots[key]);
        var special=PanelBox(this,"Спецбригады");special.Name="SpecialUnits";
        foreach(var (key,title) in new[]{("pp1","Большинство 1"),("pp2","Большинство 2"),("pk1","Меньшинство 1"),("pk2","Меньшинство 2")})AddLine(special,title,_slots[key]);
    }
    private void AddLine(VBoxContainer parent,string title,IEnumerable<string?> ids)
    {
        var list=ids.ToList();parent.AddChild(Label(title,13,Ice,true));
        parent.AddChild(Label(list.Count==0?"Нет данных":string.Join("  ·  ",list.Select(PlayerName)),13,Text));
    }
    internal void VerifyReference(JsonElement expected)
    {
        var fixture=expected.GetProperty("lineup");
        foreach(var (key,values) in _slots)
        {
            var e=fixture.GetProperty(key).EnumerateArray().Select(Id);
            if(!values.SequenceEqual(e))throw new Exception("Saved lineup differs: "+key);
        }
        if(FindChild("EvenStrength",true,false)==null||FindChild("LineupGoalies",true,false)==null||FindChild("SpecialUnits",true,false)==null)throw new Exception("Lineup panels missing");
    }
}
