using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using HockeyManagerSimulator.Game;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

// Displays exactly what the export stored; no auto-selection, mutation or match preparation.
internal partial class LegacyLineupPanel : VBoxContainer
{
    private readonly JsonElement _lineup,_players,_team, _state;
    private readonly bool _careerSlot;
    private CareerLineupEditor? _editor;
    internal event Action<string,JsonObject>? ActionRequested;
    private readonly Dictionary<string,double>? _games,_practice;
    private readonly Dictionary<string,List<string?>> _slots=new();
    internal LegacyLineupPanel(JsonElement state, bool careerSlot=false)
    {
        _state=state; _careerSlot=careerSlot;
        var team=Member(Member(state,"teams"),GetText(state,"userTeamId",""));
        _team=team;_lineup=Member(team,"lineup");_players=Member(state,"players");
        _games=ReadMap(Member(team,"chemGP"));_practice=ReadMap(Member(team,"chemPractice"));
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
    internal void SetStatus(string message) => _editor?.SetStatus(message);
    internal int SelectedSlot => _editor?.SelectedSlot ?? 0;
    internal void RestoreSlot(int slot) => _editor?.RestoreSlot(slot);
    private static Dictionary<string,double>? ReadMap(JsonElement raw)
    {
        var map=new Dictionary<string,double>();if(raw.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)return map;
        if(raw.ValueKind!=JsonValueKind.Object)return null;
        foreach(var p in raw.EnumerateObject()) {if(p.Value.ValueKind!=JsonValueKind.Number||!p.Value.TryGetDouble(out double n)||!double.IsFinite(n))return null;map[p.Name]=n;}
        return map;
    }
    private bool TryPlayers(IEnumerable<string?> ids,out Dictionary<string,Chemistry.Player> players)
    {
        players=new Dictionary<string,Chemistry.Player>();
        foreach(string id in ids.Where(x=>!string.IsNullOrEmpty(x)).Select(x=>x!).Distinct())
        {
            var p=Member(_players,id);var skills=Member(p,"skills");var hand=Member(p,"hand");var weight=Member(p,"weight");var pos=Member(p,"position");
            if(p.ValueKind!=JsonValueKind.Object||skills.ValueKind!=JsonValueKind.Object||hand.ValueKind!=JsonValueKind.String||weight.ValueKind!=JsonValueKind.Number||!weight.TryGetDouble(out double w)||!double.IsFinite(w)||pos.ValueKind!=JsonValueKind.String)return false;
            var dict=new Dictionary<string,double?>();
            foreach(var sk in skills.EnumerateObject())
            {
                if(sk.Value.ValueKind==JsonValueKind.Null)dict[sk.Name]=null;
                else if(sk.Value.ValueKind==JsonValueKind.Number&&sk.Value.TryGetDouble(out double n)&&double.IsFinite(n))dict[sk.Name]=n;
                else return false;
            }
            players[id]=new Chemistry.Player(id,pos.GetString()??"",Int(p,"age")??0,Int(p,"overall")??0,Int(p,"morale")??0,w,hand.GetString(),dict);
        }
        return true;
    }
    private string? ChemistryText(string key,int index)
    {
        int size=key=="F"?3:2;var ids=_slots[key].Skip(index*size).Take(size).ToArray();
        if(ids.Length==0)return null;
        if(_games==null||_practice==null||!TryPlayers(ids,out var players))return "Сыгранность: недостаточно данных";
        var result=key=="F"?Chemistry.ForwardChemistry(ids,players,_games,_practice):Chemistry.DefenseChemistry(ids,players,_games,_practice);
        string score=result.Score>0?"+"+result.Score.ToString(CultureInfo.InvariantCulture):result.Score.ToString(CultureInfo.InvariantCulture);
        return $"Сыгранность {score} · {result.Summary}";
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
        AddChild(Label(_careerSlot?"ЗВЕНЬЯ":"ЗВЕНЬЯ · СОХРАНЕНИЕ",20,Text,true));
        AddChild(Label(_careerSlot ? "Заявка сохраняется в этом слоте и используется симуляцией." : "Только просмотр записанных звеньев. Изменения недоступны.",12,Ice));
        if(_careerSlot) { _editor=new CareerLineupEditor(_state); AddChild(_editor); _editor.ActionRequested += (action,args)=>ActionRequested?.Invoke(action,args); }
        if(_lineup.ValueKind!=JsonValueKind.Object){AddChild(Label("В файле нет данных о звеньях",13,Muted));return;}
        var even=PanelBox(this,"Равные составы");even.Name="EvenStrength";
        if(Member(_team,"chemGP").ValueKind is JsonValueKind.Undefined or JsonValueKind.Null || Member(_team,"chemPractice").ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            even.AddChild(Label("Отсутствующая история игр или тренировок считается нулевой, как в оригинале.",12,Muted));
        for(int i=0;i<4;i++)AddLine(even,$"{i+1}-е звено",_slots["F"].Skip(i*3).Take(3),ChemistryText("F",i),"ChemF"+i);
        for(int i=0;i<3;i++)AddLine(even,$"{i+1}-я пара",_slots["D"].Skip(i*2).Take(2),ChemistryText("D",i),"ChemD"+i);
        var goalies=PanelBox(this,"Вратари и U20");goalies.Name="LineupGoalies";
        foreach(var (key,title) in new[]{("starterG","Основной"),("backupG","Запасной"),("u20F","U20 нападающий"),("u20D","U20 защитник")})AddLine(goalies,title,_slots[key]);
        foreach(string key in new[]{"starterG","backupG"})
        {
            string? id=_slots[key][0];if(string.IsNullOrEmpty(id))continue;var p=Member(_players,id);var fatigue=Member(p,"fatigue");
            if(fatigue.ValueKind==JsonValueKind.Number&&fatigue.TryGetDouble(out var f)&&double.IsFinite(f))
            {
                int fresh=(int)Math.Clamp(Math.Floor(100-f+.5),0,100);var tone=Chemistry.FreshnessTone(fresh);
                var label=Label($"{PlayerName(id)}: свежесть {fresh} · {tone.Label}",12,Muted);label.Name="Freshness_"+key;goalies.AddChild(label);
            }
        }
        var leaders=PanelBox(this,"Лидеры и тактика");leaders.Name="LineupLeadership";
        var captain=Member(_team,"captainId");var assistants=Member(_team,"assistantIds");
        var captainLabel=Label(captain.ValueKind==JsonValueKind.Undefined?"Капитан: нет данных":"Капитан: "+PlayerName(Id(captain)),13);captainLabel.Name="SavedCaptain";leaders.AddChild(captainLabel);
        var assistantsLabel=Label(assistants.ValueKind==JsonValueKind.Array?"Ассистенты: "+string.Join("  ·  ",assistants.EnumerateArray().Take(2).Select(x=>PlayerName(Id(x)))):"Ассистенты: нет данных",13);assistantsLabel.Name="SavedAssistants";leaders.AddChild(assistantsLabel);
        var tactics=Member(_team,"tactics");
        if(tactics.ValueKind==JsonValueKind.Object)
            leaders.AddChild(Label($"Форчекинг: {GetText(tactics,"forecheck","по умолчанию")} · атака: {GetText(tactics,"style","по умолчанию")} · снятие вратаря: {GetText(tactics,"pullGoalie","по умолчанию")}",12,Muted));
        else leaders.AddChild(Label("Тактика: нет данных",12,Muted));
        var special=PanelBox(this,"Спецбригады");special.Name="SpecialUnits";
        foreach(var (key,title) in new[]{("pp1","Большинство 1"),("pp2","Большинство 2"),("pk1","Меньшинство 1"),("pk2","Меньшинство 2")})AddLine(special,title,_slots[key]);
        if(_careerSlot)AddSections(even,special,goalies,leaders);
    }
    /// <summary>
    /// Lines.tsx on a phone: the legionnaire tag with «Автосостав», then four section tabs
    /// (5×5 Звенья · ЧБ и ЧМ · Вратари U20 · Тактика) so every block is one tap away; the slot editor follows.
    /// </summary>
    private void AddSections(Control even,Control special,Control goalies,Control leaders)
    {
        var head=new HFlowContainer{Name="LineupHead"};head.AddThemeConstantOverride("h_separation",8);head.AddThemeConstantOverride("v_separation",6);AddChild(head);MoveChild(head,2);
        var team=_team;int leagueLimit=Int(Member(_state,"league"),"foreignLimit")??NationalityRules.DefaultForeignLimit;
        int? limit=NationalityRules.TeamForeignLimit(GetText(team,"id",""),GetText(team,"city",""),GetText(team,"name",""),leagueLimit);
        int legs=new[]{"F","D","starterG","backupG","u20F","u20D"}.SelectMany(k=>_slots[k]).Where(id=>!string.IsNullOrEmpty(id)).Distinct().Count(id=>NationalityRules.IsLegionnaire(GetText(Member(_players,id!),"country","")));
        var tag=limit is int fl?Chip($"Легионеры: {legs} / {fl}",legs>fl?Accent:legs==fl?Gold:Ice,11):Chip($"Без лимита легионеров ({legs})",Good,11);
        tag.Name="LineupLegionnaires";tag.SizeFlagsVertical=SizeFlags.ShrinkCenter;head.AddChild(tag);
        var auto=Button("Автосостав");auto.Name="LineupAuto";auto.CustomMinimumSize=new Vector2(0,32);head.AddChild(auto);auto.Pressed+=()=>ActionRequested?.Invoke("autoLineupBest",new JsonObject());
        var reset=Button("Сбросить");reset.Name="LineupReset";reset.CustomMinimumSize=new Vector2(0,32);MakeGhost(reset);head.AddChild(reset);reset.Pressed+=()=>ActionRequested?.Invoke("autoLineup",new JsonObject());
        var tabs=new GridContainer{Name="LineupSections",Columns=4,SizeFlagsHorizontal=SizeFlags.ExpandFill};tabs.AddThemeConstantOverride("h_separation",2);
        var tabsBox=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};tabsBox.AddThemeStyleboxOverride("panel",UiTheme.Flat(Color.FromHtml("#090e17"),0,0,0,new Color(1,1,1,.09f),0));
        ((StyleBoxFlat)tabsBox.GetThemeStylebox("panel")).BorderWidthBottom=1;
        tabsBox.AddChild(tabs);AddChild(tabsBox);MoveChild(tabsBox,3);
        var sections=new (string Id,string Title,Control Box)[]{("5v5","5×5 Звенья",even),("special","ЧБ и ЧМ",special),("goalies","Вратари U20",goalies),("tactics","Тактика",leaders)};
        var buttons=new List<Godot.Button>();
        void Show(string id)
        {
            foreach(var (sid,_,box) in sections)if(box.GetParent() is Control card)card.Visible=sid==id;
            for(int i=0;i<buttons.Count;i++)
            {
                bool on=sections[i].Id==id;var b=buttons[i];
                var nStyle=UiTheme.Flat(on?new Color(Accent,.14f):new Color(0,0,0,0),0,6,8,on?Accent:new Color(0,0,0,0),0);nStyle.BorderWidthBottom=on?3:0;
                var hStyle=UiTheme.Flat(on?new Color(Accent,.20f):new Color(1,1,1,.05f),0,6,8,on?Accent:new Color(1,1,1,.25f),0);hStyle.BorderWidthBottom=on?3:2;
                b.AddThemeStyleboxOverride("normal",nStyle);
                b.AddThemeStyleboxOverride("hover",hStyle);
                b.AddThemeColorOverride("font_color",on?Colors.White:Muted);b.AddThemeColorOverride("font_hover_color",Colors.White);
            }
        }
        foreach(var (id,title,_) in sections)
        {
            var b=new Godot.Button{Name="LineupSection_"+id,Text=title,FocusMode=FocusModeEnum.All,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,38),ClipText=true,TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};
            b.AddThemeFontSizeOverride("font_size",12);if(UiTheme.Semibold!=null)b.AddThemeFontOverride("font",UiTheme.Semibold);
            var pStyle=UiTheme.Flat(new Color(Accent,.24f),0,6,8,Accent,0);pStyle.BorderWidthBottom=3;
            b.AddThemeStyleboxOverride("pressed",pStyle);b.AddThemeStyleboxOverride("focus",UiTheme.Flat(new Color(0,0,0,0),0,6,8,Ice,2));
            string sid=id;b.Pressed+=()=>Show(sid);tabs.AddChild(b);buttons.Add(b);
        }
        if(_editor!=null)MoveChild(_editor,GetChildCount()-1);
        Show("5v5");
    }
    private void AddLine(VBoxContainer parent,string title,IEnumerable<string?> ids,string? chemistry=null,string? labelName=null)
    {
        var list=ids.ToList();
        var chemTone=chemistry!=null&&chemistry.Contains("+")?Good:chemistry!=null&&chemistry.Contains("−")?Accent:Ice;
        var card=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};
        var cs=UiTheme.Flat(new Color(Color.FromHtml("#0d1a2c"),.76f),8,10,9,new Color(chemTone,.32f),1);cs.BorderWidthLeft=3;
        card.AddThemeStyleboxOverride("panel",cs);parent.AddChild(card);
        var col=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};col.AddThemeConstantOverride("separation",8);card.AddChild(col);
        var head=new HBoxContainer();head.AddThemeConstantOverride("separation",8);col.AddChild(head);
        var tLbl=Label(title.ToUpperInvariant(),12,chemTone,true);tLbl.AutowrapMode=TextServer.AutowrapMode.Off;head.AddChild(tLbl);
        if(chemistry!=null)
        {
            var cLbl=Label(chemistry,11,Muted);cLbl.HorizontalAlignment=HorizontalAlignment.Right;cLbl.AutowrapMode=TextServer.AutowrapMode.Off;cLbl.ClipText=true;cLbl.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            if(labelName!=null)cLbl.Name=labelName;head.AddChild(cLbl);
        }
        if(list.Count==0){col.AddChild(Label("Нет данных",12,Muted));return;}
        int cols=list.Count>=4?Math.Min(3,list.Count):Math.Max(1,list.Count);
        var grid=new GridContainer{Columns=cols,SizeFlagsHorizontal=SizeFlags.ExpandFill};
        grid.AddThemeConstantOverride("h_separation",8);grid.AddThemeConstantOverride("v_separation",8);col.AddChild(grid);
        string captainId=Id(Member(_team,"captainId"))??"";
        var assistantIds=new HashSet<string>();
        var rawAs=Member(_team,"assistantIds");
        if(rawAs.ValueKind==JsonValueKind.Array)foreach(var x in rawAs.EnumerateArray())if(Id(x) is string aid)assistantIds.Add(aid);

        foreach(var id in list)
        {
            var p=string.IsNullOrEmpty(id)?default:Member(_players,id);
            bool hasP=p.ValueKind==JsonValueKind.Object;
            string pos=hasP?Position(GetText(p,"position","")):"";
            int? ovr=hasP?Int(p,"overall"):null;
            int? num=hasP?Int(p,"number"):null;
            int? age=hasP?Int(p,"age"):null;
            bool injured=hasP&&Member(p,"injury").ValueKind==JsonValueKind.Object;
            bool isC=!string.IsNullOrEmpty(id)&&id==captainId;
            bool isA=!string.IsNullOrEmpty(id)&&assistantIds.Contains(id);
            var tierCol=ovr>=84?Gold:ovr>=76?Ice:new Color(1,1,1,.22f);

            // NHL 26/27 vertical hockey player card (side-by-side in actual line formation!)
            var slot=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,78)};
            var cardBg=hasP?new Color(Color.FromHtml("#132338"),.92f):new Color(0,0,0,.22f);
            var ss=UiTheme.Flat(cardBg,7,9,8,hasP?new Color(tierCol,.45f):new Color(1,1,1,.06f),1);
            ss.BorderWidthTop=hasP?3:1;
            slot.AddThemeStyleboxOverride("panel",ss);
            grid.AddChild(slot);

            var cardCol=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};cardCol.AddThemeConstantOverride("separation",4);slot.AddChild(cardCol);
            var topRow=new HBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};topRow.AddThemeConstantOverride("separation",5);cardCol.AddChild(topRow);

            var oLbl=Label(ovr.HasValue?ovr.Value.ToString():"—",20,ovr.HasValue?(ovr.Value>=84?Gold:ovr.Value>=76?Colors.White:Muted):Muted,true);
            oLbl.AutowrapMode=TextServer.AutowrapMode.Off;oLbl.SizeFlagsHorizontal=SizeFlags.ShrinkBegin;topRow.AddChild(oLbl);
            topRow.AddChild(new Control{SizeFlagsHorizontal=SizeFlags.ExpandFill});

            if(isC||isA)
            {
                var rBadge=Chip(isC?"К":"А",isC?Gold:Ice,9);rBadge.CustomMinimumSize=new Vector2(18,18);
                rBadge.AddThemeStyleboxOverride("normal",UiTheme.Flat(isC?Gold:Ice,3,3,0));rBadge.AddThemeColorOverride("font_color",Bg);
                rBadge.SizeFlagsVertical=SizeFlags.ShrinkCenter;topRow.AddChild(rBadge);
            }
            if(injured)
            {
                var injDot=Chip("Т",Accent,9);injDot.CustomMinimumSize=new Vector2(18,18);
                injDot.AddThemeStyleboxOverride("normal",UiTheme.Flat(Accent,3,3,0));injDot.AddThemeColorOverride("font_color",Colors.White);
                injDot.SizeFlagsVertical=SizeFlags.ShrinkCenter;topRow.AddChild(injDot);
            }
            if(pos.Length>0)
            {
                var pCol=pos is "ЛЗ" or "ПЗ" or "З"?Gold:pos is "В"?Good:Ice;
                var pChip=Chip(pos,pCol,9);pChip.CustomMinimumSize=new Vector2(24,18);pChip.AddThemeStyleboxOverride("normal",UiTheme.Flat(new Color(pCol,.18f),3,3,0,new Color(pCol,.40f),1));pChip.SizeFlagsVertical=SizeFlags.ShrinkCenter;topRow.AddChild(pChip);
            }

            var nLbl=Label(PlayerName(id),12,string.IsNullOrEmpty(id)?Muted:Colors.White);
            if(UiTheme.Semibold!=null)nLbl.AddThemeFontOverride("font",UiTheme.Semibold);
            nLbl.AutowrapMode=TextServer.AutowrapMode.Off;nLbl.ClipText=true;nLbl.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;nLbl.SizeFlagsHorizontal=SizeFlags.ExpandFill;cardCol.AddChild(nLbl);

            string metaStr=hasP?$"#{Val(num)} · {Val(age)} л. · {GetText(p,"country","—")}":"свободный слот";
            var mLbl=Label(metaStr,10,Muted);mLbl.AutowrapMode=TextServer.AutowrapMode.Off;mLbl.ClipText=true;mLbl.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;cardCol.AddChild(mLbl);
        }
    }
    internal void VerifyReference(JsonElement expected)
    {
        var fixture=expected.GetProperty("lineup");
        foreach(var (key,values) in _slots)
        {
            var e=fixture.GetProperty(key).EnumerateArray().Select(Id);
            if(!values.SequenceEqual(e))throw new Exception("Saved lineup differs: "+key);
        }
        var expectedChem=expected.GetProperty("chemistry");
        foreach(var (key,count) in new[]{("F",4),("D",3)})for(int i=0;i<count;i++)
        {
            string? text=expectedChem.GetProperty(key)[i].GetString();
            if(ChemistryText(key,i)!=text || FindChild("Chem"+key+i,true,false) is not Label label || label.Text!=text)throw new Exception("Line chemistry differs: "+key+i);
        }
        foreach(var (name,key) in new[]{("SavedCaptain","captain"),("SavedAssistants","assistants"),("Freshness_starterG","starterFresh"),("Freshness_backupG","backupFresh")})
            if(FindChild(name,true,false) is not Label label || label.Text!=expected.GetProperty("leadership").GetProperty(key).GetString())throw new Exception("Leadership or freshness differs: "+key);
        if(FindChild("LineupLeadership",true,false)==null||FindChild("EvenStrength",true,false)==null||FindChild("LineupGoalies",true,false)==null||FindChild("SpecialUnits",true,false)==null)throw new Exception("Lineup panels missing");
    }
}
