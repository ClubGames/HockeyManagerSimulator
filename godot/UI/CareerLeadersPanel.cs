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
        double v=LeagueLeaders.Value(p,key);if(key=="pct")return LeagueLeaders.N(p.Stats,"shots")>0?(LeagueLeaders.N(p.Stats,"goals")/LeagueLeaders.N(p.Stats,"shots")*100).ToString("0.0",CultureInfo.InvariantCulture)+"%":"—";
        if(key=="ppg")return (LeagueLeaders.Points(p)/Math.Max(1,LeagueLeaders.N(p.Stats,"gp"))).ToString("0.00",CultureInfo.InvariantCulture);
        if(key=="pct"||key=="sv")return (v*100).ToString("0.0",CultureInfo.InvariantCulture)+"%";
        if(key=="gaa")return (-v).ToString("0.00",CultureInfo.InvariantCulture);
        if(key=="ppg")return v.ToString("0.00",CultureInfo.InvariantCulture);
        return Num(v);
    }
    private void Refresh()
    {
        foreach(var (id,b) in tabs)b.AddThemeStyleboxOverride("normal",Box(id==tab?new Color(Ice.R,Ice.G,Ice.B,.15f):Panel2,id==tab?Ice:Line));
        foreach(var (id,b) in scopes)b.AddThemeStyleboxOverride("normal",Box(id==scope?new Color(Ice.R,Ice.G,Ice.B,.15f):Panel2,id==scope?Ice:Line));
        foreach(var (id,b) in positions)b.AddThemeStyleboxOverride("normal",Box(id==position?new Color(Ice.R,Ice.G,Ice.B,.15f):Panel2,id==position?Ice:Line));
        foreach(Node c in list.GetChildren()){list.RemoveChild(c);c.QueueFree();}foreach(Node c in detail.GetChildren()){detail.RemoveChild(c);c.QueueFree();}
        var rows=LeagueLeaders.Rank(state,tab,scope,position,key);int min=LeagueLeaders.MinGoalieGames(state);note.Text=tab=="goalies"?$"Для сортировки по долям: минимум {min} игр. Неквалифицированные вратари показаны ниже.":"Реализация — от 20 бросков; очки за игру — от 5 матчей.";
        if(rows.Count==0){list.AddChild(Label("Нет статистики по выбранному фильтру.",12,Muted));return;}
        var teams=Member(state,"teams");int index=0;
        foreach(var p in rows)
        {
            index++;string team=GetText(Member(teams,p.TeamId),"short",p.TeamId),q=tab=="goalies"&&LeagueLeaders.N(p.Stats,"gp")<min&&(key is "sv" or "gaa")?" · вне зачёта":"";
            if(tab=="skaters"&&LeagueLeaders.Value(p,key)<0&&(key is "pct" or "ppg"))q=" · ниже порога сортировки";
            string info=tab=="skaters"?$"И {Num(LeagueLeaders.N(p.Stats,"gp"))} · Г {Num(LeagueLeaders.N(p.Stats,"goals"))} · П {Num(LeagueLeaders.N(p.Stats,"assists"))} · О {Num(LeagueLeaders.Points(p))}":$"И {Num(LeagueLeaders.N(p.Stats,"gp"))} · В {Num(LeagueLeaders.N(p.Stats,"wins"))} · сух. {Num(LeagueLeaders.N(p.Stats,"shutouts"))}";
            var button=Button($"{index}. {p.Name} · {team} · {Position(p.Position)}\n{info} · {Metric(p)}{q}",p.Id==player);button.Name="LeaderPlayer_"+p.Id;button.Alignment=HorizontalAlignment.Left;button.AutowrapMode=TextServer.AutowrapMode.WordSmart;button.SizeFlagsHorizontal=SizeFlags.ExpandFill;list.AddChild(button);button.Pressed+=()=>{player=p.Id;Refresh();};
            if(p.Id==player)ShowDetail(p,team);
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
        var close=Button("Закрыть");box.AddChild(close);close.Pressed+=()=>{player="";Refresh();};
    }
}
