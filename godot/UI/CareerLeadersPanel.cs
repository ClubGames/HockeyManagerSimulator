using System;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

/// <summary>Compact, responsive league leaderboard over saved season statistics.</summary>
internal partial class CareerLeadersPanel : VBoxContainer
{
    internal sealed record View(string Tab,string Scope,string Position,string Key,string Player);
    private readonly JsonElement state;
    internal event Action<string>? PlayerRequested;
    private string tab="skaters",scope="all",position="ALL",key="points",player="";
    private OptionButton stat=null!;private VBoxContainer list=null!,detail=null!;private Label note=null!;
    private readonly System.Collections.Generic.Dictionary<string,Button> tabs=new(),scopes=new(),positions=new();
    private static readonly (string Id,string Title)[] skKeys={ ("points","Очки"),("goals","Голы"),("assists","Передачи"),("plusMinus","Полезность"),("pim","Штраф"),("shots","Броски"),("pct","Реализация"),("ppg","Очки за игру"),("gp","Матчи") };
    private static readonly (string Id,string Title)[] gKeys={ ("sv","% отражённых"),("gaa","Пропущено за 60 мин"),("wins","Победы"),("shutouts","Сухие матчи"),("gp","Матчи"),("saves","Сейвы") };
    internal CareerLeadersPanel(JsonElement state){this.state=state;SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    internal View Capture()=>new(tab,scope,position,key,player);
    internal void Restore(View? view){if(view==null)return;tab=view.Tab;scope=view.Scope;position=view.Position;key=view.Key;player=view.Player;BuildStats();Refresh();}
    public override void _Ready()
    {
        Name="CareerLeaders";AddThemeConstantOverride("separation",10);AddChild(Label("ЛИДЕРЫ ЛИГИ",20,Text,true));
        AddChild(Label("Статистика текущего сезона: в плей-офф показатели включают регулярный чемпионат и плей-офф, как в оригинале.",12,Muted));
        var tabBar=new HFlowContainer();AddChild(tabBar);
        foreach(var (id,title) in new[]{("skaters","Полевые"),("goalies","Вратари")}){var b=Button(title);b.Name="LeadersTab_"+id;tabs[id]=b;tabBar.AddChild(b);b.Pressed+=()=>{tab=id;key=id=="goalies"?"sv":"points";player="";BuildStats();Refresh();};}
        var scopeBar=new HFlowContainer();AddChild(scopeBar);
        foreach(var (id,title) in new[]{("all","Вся лига"),("mine","Мой клуб"),("Запад","Запад"),("Восток","Восток")}){var b=Button(title);b.Name="LeadersScope_"+id;scopes[id]=b;scopeBar.AddChild(b);b.Pressed+=()=>{scope=id;player="";Refresh();};}
        var positionBar=new HFlowContainer();positionBar.Name="LeadersPositions";AddChild(positionBar);
        foreach(var (id,title) in new[]{("ALL","Все"),("F","Нападающие"),("D","Защитники")}){var b=Button(title);b.Name="LeadersPosition_"+id;positions[id]=b;positionBar.AddChild(b);b.Pressed+=()=>{position=id;player="";Refresh();};}
        AddChild(Label("Сортировать по",12,Muted));stat=new OptionButton{Name="LeadersStat",FitToLongestItem=false,ClipText=true,SizeFlagsHorizontal=SizeFlags.ExpandFill};AddChild(stat);
        stat.ItemSelected+=index=>{key=stat.GetItemMetadata((int)index).AsString();player="";Refresh();};
        note=Label("",12,Ice);note.Name="LeadersNote";AddChild(note);detail=new VBoxContainer{Name="LeadersDetail",SizeFlagsHorizontal=SizeFlags.ExpandFill};AddChild(detail);
        list=PanelBox(this,"Рейтинг · первые 40");list.Name="LeadersList";BuildStats();Refresh();
    }
    private void BuildStats()
    {
        stat.Clear();var options=tab=="goalies"?gKeys:skKeys;int idx=0;foreach(var (id,title) in options){stat.AddItem(title);stat.SetItemMetadata(idx,id);if(id==key)stat.Select(idx);idx++;}if(stat.Selected<0&&stat.ItemCount>0){stat.Select(0);key=stat.GetItemMetadata(0).AsString();}
        if(FindChild("LeadersPositions",true,false) is Control p)p.Visible=tab=="skaters";
    }
    private static string Num(double n)=>n.ToString("0",CultureInfo.InvariantCulture);
    private string Metric(LeagueLeaders.Player p)
    {
        double v=LeagueLeaders.Value(p,key);
        if(key=="pct")return LeagueLeaders.N(p.Stats,"shots")>0?(LeagueLeaders.N(p.Stats,"goals")/LeagueLeaders.N(p.Stats,"shots")*100).ToString("0.0",CultureInfo.InvariantCulture)+"%":"—";
        if(key=="ppg")return (LeagueLeaders.Points(p)/Math.Max(1,LeagueLeaders.N(p.Stats,"gp"))).ToString("0.00",CultureInfo.InvariantCulture);
        if(key=="sv")return (v*100).ToString("0.0",CultureInfo.InvariantCulture)+"%";
        if(key=="gaa")return (-v).ToString("0.00",CultureInfo.InvariantCulture);
        return Num(v);
    }
    private void Refresh()
    {
        foreach(var (id,b) in tabs)b.AddThemeStyleboxOverride("normal",UiTheme.Flat(id==tab?new Color(Ice,.18f):Panel2,3,12,5,id==tab?Ice:new Color(1,1,1,.08f),1));
        foreach(var (id,b) in scopes)b.AddThemeStyleboxOverride("normal",UiTheme.Flat(id==scope?new Color(Ice,.18f):Panel2,3,11,5,id==scope?Ice:new Color(1,1,1,.08f),1));
        foreach(var (id,b) in positions)b.AddThemeStyleboxOverride("normal",UiTheme.Flat(id==position?new Color(Ice,.18f):Panel2,3,11,5,id==position?Ice:new Color(1,1,1,.08f),1));
        foreach(Node c in list.GetChildren()){list.RemoveChild(c);c.QueueFree();}foreach(Node c in detail.GetChildren()){detail.RemoveChild(c);c.QueueFree();}
        var rows=LeagueLeaders.Rank(state,tab,scope,position,key);int min=LeagueLeaders.MinGoalieGames(state);note.Text=tab=="goalies"?$"Для сортировки по долям: минимум {min} игр. Неквалифицированные вратари показаны ниже.":"Реализация — от 20 бросков; очки за игру — от 5 матчей.";
        if(rows.Count==0){list.AddChild(Label("Нет статистики по выбранному фильтру.",12,Muted));return;}
        var teams=Member(state,"teams");int index=0;
        foreach(var p in rows)
        {
            index++;string team=GetText(Member(teams,p.TeamId),"short",p.TeamId),q=tab=="goalies"&&LeagueLeaders.N(p.Stats,"gp")<min&&(key is "sv" or "gaa")?" · вне зачёта":"";
            if(tab=="skaters"&&LeagueLeaders.Value(p,key)<0&&(key is "pct" or "ppg"))q=" · < порога";
            bool selected=p.Id==player;
            var button=Button("",selected);button.Name="LeaderPlayer_"+p.Id;button.CustomMinimumSize=new Vector2(0,48);button.SizeFlagsHorizontal=SizeFlags.ExpandFill;list.AddChild(button);
            var rBg=UiTheme.Flat(selected?new Color(Ice,.14f):index%2==1?new Color(1,1,1,.025f):new Color(0,0,0,.05f),2,0,0,selected?Ice:new Color(1,1,1,.05f),selected?1:0);
            if(selected)rBg.BorderWidthLeft=3;
            button.AddThemeStyleboxOverride("normal",rBg);
            var row=new HBoxContainer{MouseFilter=MouseFilterEnum.Ignore};row.AddThemeConstantOverride("separation",8);button.AddChild(row);row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);row.OffsetLeft=10;row.OffsetRight=-10;
            var rankLbl=Label($"#{index}",12,index<=3?Gold:Muted,true);rankLbl.AutowrapMode=TextServer.AutowrapMode.Off;rankLbl.CustomMinimumSize=new Vector2(28,0);rankLbl.SizeFlagsHorizontal=SizeFlags.ShrinkBegin;rankLbl.VerticalAlignment=VerticalAlignment.Center;rankLbl.MouseFilter=MouseFilterEnum.Ignore;row.AddChild(rankLbl);
            var info=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ShrinkCenter,MouseFilter=MouseFilterEnum.Ignore};info.AddThemeConstantOverride("separation",0);row.AddChild(info);
            var nameLbl=Label(p.Name,13,selected?Colors.White:Text);if(UiTheme.Semibold!=null)nameLbl.AddThemeFontOverride("font",UiTheme.Semibold);nameLbl.AutowrapMode=TextServer.AutowrapMode.Off;nameLbl.ClipText=true;nameLbl.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;info.AddChild(nameLbl);
            string statsLine=tab=="skaters"?$"{team} · {Position(p.Position)} · И {Num(LeagueLeaders.N(p.Stats,"gp"))} · {Num(LeagueLeaders.N(p.Stats,"goals"))}+{Num(LeagueLeaders.N(p.Stats,"assists"))}{q}":$"{team} · {Position(p.Position)} · И {Num(LeagueLeaders.N(p.Stats,"gp"))} · В {Num(LeagueLeaders.N(p.Stats,"wins"))} · С {Num(LeagueLeaders.N(p.Stats,"shutouts"))}{q}";
            var subLbl=Label(statsLine,11,Muted);subLbl.AutowrapMode=TextServer.AutowrapMode.Off;subLbl.ClipText=true;subLbl.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;info.AddChild(subLbl);
            var metricLbl=Label(Metric(p),16,index==1?Gold:Ice,true);metricLbl.AutowrapMode=TextServer.AutowrapMode.Off;metricLbl.CustomMinimumSize=new Vector2(46,0);metricLbl.HorizontalAlignment=HorizontalAlignment.Right;metricLbl.SizeFlagsHorizontal=SizeFlags.ShrinkEnd;metricLbl.VerticalAlignment=VerticalAlignment.Center;metricLbl.MouseFilter=MouseFilterEnum.Ignore;row.AddChild(metricLbl);
            button.Pressed+=()=>{player=p.Id;Refresh();};
            if(selected)ShowDetail(p,team);
        }
    }
    internal void Smoke()
    {
        if(FindChild("LeadersScope_mine",true,false) is not Button mine)throw new Exception("Leaders scope missing");mine.EmitSignal(Godot.Button.SignalName.Pressed);
        if(scope!="mine")throw new Exception("Leaders scope failed");
        if(FindChild("LeadersTab_goalies",true,false) is not Button goalies)throw new Exception("Goalies tab missing");goalies.EmitSignal(Godot.Button.SignalName.Pressed);
        if(tab!="goalies"||key!="sv"||stat.ItemCount!=gKeys.Length)throw new Exception("Goalies tab failed");
        stat.Select(1);stat.EmitSignal(OptionButton.SignalName.ItemSelected,1L);if(key!="gaa")throw new Exception("Leader sort failed");
        var rows=LeagueLeaders.Rank(state,tab,scope,position,key);if(rows.Count>0){if(FindChild("LeaderPlayer_"+rows[0].Id,true,false) is not Button first)throw new Exception("Leader row missing");first.EmitSignal(Godot.Button.SignalName.Pressed);if(player!=rows[0].Id||detail.GetChildCount()==0)throw new Exception("Leader details failed");}
        var saved=Capture();tab="skaters";scope="all";key="points";player="";Restore(saved);if(Capture()!=saved)throw new Exception("Leader view restore failed");
    }
    private void ShowDetail(LeagueLeaders.Player p,string team)
    {
        var box=PanelBox(detail,p.Name);box.AddChild(Label($"{team} · {Position(p.Position)} · игр {Num(LeagueLeaders.N(p.Stats,"gp"))}",12,Ice));
        if(p.Position=="G")box.AddChild(Label($"Побед {Num(LeagueLeaders.N(p.Stats,"wins"))} · сухих матчей {Num(LeagueLeaders.N(p.Stats,"shutouts"))} · отражено {Num(LeagueLeaders.N(p.Stats,"saves"))}/{Num(LeagueLeaders.N(p.Stats,"shotsAgainst"))} · {(LeagueLeaders.SaveRate(p)*100):0.0}% · КН {LeagueLeaders.GoalsAgainstAverage(p):0.00}",12));
        else box.AddChild(Label($"Голы {Num(LeagueLeaders.N(p.Stats,"goals"))} · передачи {Num(LeagueLeaders.N(p.Stats,"assists"))} · очки {Num(LeagueLeaders.Points(p))} · +/− {Num(LeagueLeaders.N(p.Stats,"plusMinus"))} · броски {Num(LeagueLeaders.N(p.Stats,"shots"))} · штраф {Num(LeagueLeaders.N(p.Stats,"pim"))}",12));
        var acts=new HFlowContainer();acts.AddThemeConstantOverride("h_separation",8);acts.AddThemeConstantOverride("v_separation",6);box.AddChild(acts);
        if(PlayerRequested!=null){string pid=p.Id;var open=Button("Карточка игрока");open.Name="LeaderOpenCard";MakePrimary(open);acts.AddChild(open);open.Pressed+=()=>PlayerRequested?.Invoke(pid);}
        var close=Button("Закрыть");acts.AddChild(close);close.Pressed+=()=>{player="";Refresh();};
    }
}
