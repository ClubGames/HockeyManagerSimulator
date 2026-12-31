using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

// An explicit slot picker: each edit is checked by the same original rules as Lines.tsx.
internal partial class CareerLineupEditor : VBoxContainer
{
    private sealed record Slot(string Key,int Row,int Col,string Title,string? Current);
    private readonly JsonElement _state;
    private readonly List<Slot> _slots = new();
    private OptionButton _slot = null!, _player = null!;
    private Label _current = null!, _status = null!;
    internal event Action<string,JsonObject>? ActionRequested;
    internal int SelectedSlot => _slot?.Selected ?? 0;
    internal void RestoreSlot(int index) { if(_slot!=null && index>=0 && index<_slot.ItemCount) { _slot.Select(index); _slot.EmitSignal(OptionButton.SignalName.ItemSelected,(long)index); } }
    internal CareerLineupEditor(JsonElement state) { _state=state; }
    private static JsonElement Get(JsonElement obj,string key) => obj.ValueKind==JsonValueKind.Object && obj.TryGetProperty(key,out var x)?x:default;
    private static string Str(JsonElement obj,string key) => Get(obj,key).ValueKind==JsonValueKind.String?Get(obj,key).GetString()??"":"";
    private static string? Id(JsonElement e) => e.ValueKind==JsonValueKind.String?e.GetString():null;
    private static string Selected(OptionButton b) => b.Selected>=0?b.GetItemMetadata(b.Selected).AsString():"";
    private static OptionButton Picker(Control parent) {var b=new OptionButton{FitToLongestItem=false,ClipText=true,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,36)};parent.AddChild(b);return b;}
    private static void Add(OptionButton b,string text,string id){b.AddItem(text);b.SetItemMetadata(b.ItemCount-1,id);}
    public override void _Ready()
    {
        Name="CareerLineupEditor"; SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var team=Get(Get(_state,"teams"),Str(_state,"userTeamId"));var players=Get(_state,"players");var lineup=Get(team,"lineup");
        foreach(var (key,rows,cols,prefix) in new[]{("F",4,3,"Звено"),("D",3,2,"Пара")})
        { var a=Get(lineup,key); for(int i=0;i<rows;i++)for(int j=0;j<cols;j++) { string? id=a.ValueKind==JsonValueKind.Array&&a.GetArrayLength()>i&&a[i].ValueKind==JsonValueKind.Array&&a[i].GetArrayLength()>j?Id(a[i][j]):null;_slots.Add(new Slot(key,i,j,$"{prefix} {i+1} · место {j+1}",id)); } }
        foreach(var (key,title) in new[]{("starterG","Основной вратарь"),("backupG","Запасной вратарь"),("u20F","13-й нападающий U20"),("u20D","7-й защитник U20")})_slots.Add(new Slot(key,0,0,title,Id(Get(lineup,key))));
        foreach(var (key,title,n) in new[]{("pp1","Большинство 1",5),("pp2","Большинство 2",5),("pk1","Меньшинство 1",4),("pk2","Меньшинство 2",4)})
        {var a=Get(lineup,key);for(int j=0;j<n;j++)_slots.Add(new Slot(key,0,j,$"{title} · место {j+1}",a.ValueKind==JsonValueKind.Array&&a.GetArrayLength()>j?Id(a[j]):null));}
        var box=PanelBox(this,"Изменить звенья");
        box.AddChild(Label("Выберите место и игрока. Если игрок уже в звеньях, он поменяется местами с текущим; спецбригады используют игроков звеньев 5×5.",12,Muted));
        _status=Label("",12,Ice);box.AddChild(_status);box.AddChild(Label("Место в заявке",12,Muted));_slot=Picker(box);_slot.Name="LineupSlot";
        foreach(var s in _slots)Add(_slot,s.Title, _slots.IndexOf(s).ToString());
        _current=Label("",12,Ice);box.AddChild(_current);box.AddChild(Label("Игрок",12,Muted));_player=Picker(box);_player.Name="LineupPlayer";
        void RefreshPlayers()
        {
            _player.Clear();Add(_player,"— Освободить место —","");if(_slot.Selected<0)return;var s=_slots[_slot.Selected];
            _current.Text="Сейчас: "+(s.Current==null?"свободно":Str(Get(players,s.Current),"name"));
            bool special=s.Key.StartsWith("pp")||s.Key.StartsWith("pk"); var dressed=new HashSet<string>();
            foreach(var k in new[]{"F","D"}){var group=Get(lineup,k);if(group.ValueKind==JsonValueKind.Array)foreach(var line in group.EnumerateArray())if(line.ValueKind==JsonValueKind.Array)foreach(var e in line.EnumerateArray())if(Id(e) is string id)dressed.Add(id);}
            var ids=Get(team,"players");if(ids.ValueKind!=JsonValueKind.Array)return;
            foreach(var e in ids.EnumerateArray())
            {string? id=Id(e);if(id==null)continue;var p=Get(players,id);bool goalie=Str(p,"position")=="G";if(Get(p,"inVhl").ValueKind==JsonValueKind.True)continue;
             if(special&&!dressed.Contains(id))continue; if(!special && ((s.Key=="starterG"||s.Key=="backupG")!=goalie))continue;
             string note=Get(p,"injury").ValueKind==JsonValueKind.Object?" · травма":"";if(Get(p,"inLtir").ValueKind==JsonValueKind.True)note+=" · ДСБТ";
             Add(_player,$"{Str(p,"name")} · {Str(p,"position")}{note}",id);}
        }
        _slot.ItemSelected += _ => RefreshPlayers(); RefreshPlayers();
        var apply=Button("Поставить игрока");apply.Name="LineupApply";MakePrimary(apply,Ice);box.AddChild(apply);apply.Pressed += () => {if(_slot.Selected<0)return;var s=_slots[_slot.Selected];string id=Selected(_player);ActionRequested?.Invoke("lineupSlot",new JsonObject{["slot"]=s.Key,["row"]=s.Row,["col"]=s.Col,["id"]=id.Length==0?null:id});};
        var actions=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};actions.AddThemeConstantOverride("h_separation",6);actions.AddThemeConstantOverride("v_separation",6);box.AddChild(actions);
        foreach(var (title,kind) in new[]{("Автобольшинство","pp"),("Автоменьшинство","pk"),("Все спецбригады","all")}){string k=kind;var b=Button(title);b.SizeFlagsHorizontal=SizeFlags.ExpandFill;b.ClipText=true;b.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;actions.AddChild(b);b.Pressed+=()=>ActionRequested?.Invoke("specialAuto",new JsonObject{["kind"]=k});}
    }
    internal void SetStatus(string text){if(_status!=null)_status.Text=text;}
}
