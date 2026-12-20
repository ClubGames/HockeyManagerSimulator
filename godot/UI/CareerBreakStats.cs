using System;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Statistics reconstructed from revealed events, never from a future period.</summary>
internal partial class CareerBreakStats : VBoxContainer
{
    private readonly JsonElement data,players;private readonly string home,away;private readonly bool onlyMatch;
    private bool full;private Label title=null!,stats=null!,goals=null!,penalties=null!,goalies=null!;
    internal CareerBreakStats(JsonElement data,JsonElement players,string home,string away,bool onlyMatch=false)
    {this.onlyMatch=onlyMatch;full=onlyMatch;this.data=data.Clone();this.players=players.ValueKind==JsonValueKind.Object?players.Clone():default;this.home=home;this.away=away;Name="CareerBreakStats";SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    private static string S(JsonElement e,string key)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    private Button? _periodTab,_matchTab;
    public override void _Ready()
    {
        var tabs=new GridContainer{Columns=onlyMatch?1:2,SizeFlagsHorizontal=SizeFlags.ExpandFill};tabs.AddThemeConstantOverride("h_separation",2);AddChild(tabs);if(!onlyMatch){_periodTab=Button("За период");_periodTab.Name="BreakStatsPeriod";_periodTab.SizeFlagsHorizontal=SizeFlags.ExpandFill;tabs.AddChild(_periodTab);}_matchTab=Button("За матч");_matchTab.Name="BreakStatsMatch";_matchTab.SizeFlagsHorizontal=SizeFlags.ExpandFill;tabs.AddChild(_matchTab);
        if(onlyMatch)AddChild(Label("Строка «Голы» — итоговый счёт с победой по буллитам; список голов и броски относятся только к игре, без попыток серии.",11,Muted));
        title=Label("",12,Ice,true);title.Name="BreakStatsTitle";AddChild(title);
        stats=Label("",12,Text);stats.Name="BreakStatsValues";AddChild(stats);
        goals=Label("",11,Muted);goals.Name="BreakStatsGoals";AddChild(goals);
        penalties=Label("",11,Muted);penalties.Name="BreakStatsPenalties";AddChild(penalties);
        goalies=Label("",11,Muted);goalies.Name="BreakStatsGoalies";AddChild(goalies);
        if(_periodTab!=null)_periodTab.Pressed+=()=>{full=false;Refresh();};_matchTab.Pressed+=()=>{full=true;Refresh();};Refresh();
    }
    private void StyleTab(Button? b,bool on){if(b==null)return;var n=UiTheme.Flat(on?new Color(Ice,.14f):new Color(0,0,0,0),0,10,6,on?Ice:new Color(1,1,1,.10f),0);n.BorderWidthBottom=on?3:1;var h=UiTheme.Flat(on?new Color(Ice,.20f):new Color(1,1,1,.05f),0,10,6,on?Ice:new Color(1,1,1,.25f),0);h.BorderWidthBottom=on?3:2;b.AddThemeStyleboxOverride("normal",n);b.AddThemeStyleboxOverride("hover",h);b.AddThemeStyleboxOverride("pressed",h);foreach(string k in new[]{"font_color","font_hover_color","font_focus_color"})b.AddThemeColorOverride(k,on?Colors.White:k=="font_hover_color"?Colors.White:Muted);}
    private void Refresh()
    {
        StyleTab(_periodTab,!full);StyleTab(_matchTab,full);
        var live=data.GetProperty(full?"match":"period");var events=data.GetProperty(full?"matchEvents":"periodEvents").EnumerateArray().ToArray();
        title.Text=(full?"Весь матч":"Последний отрезок")+$" · {home} / {away}";
        int N(string key,int side)=>live.GetProperty(key)[side].GetInt32();
        string X(int side)=>live.GetProperty("xg")[side].GetDouble().ToString("0.00",CultureInfo.InvariantCulture);
        stats.Text=$"Голы {N("score",0)} : {N("score",1)}\nБроски {N("shots",0)} : {N("shots",1)} · xG {X(0)} : {X(1)}\nОпасные моменты {N("dangerShots",0)} : {N("dangerShots",1)}\nБольшинство {N("ppGoals",0)}/{N("ppChances",0)} : {N("ppGoals",1)}/{N("ppChances",1)}\nШтраф {N("pim",0)} : {N("pim",1)} мин · силовые {N("hits",0)} : {N("hits",1)}";
        string EventList(string kind,string caption)
        {
            var selected=events.Where(e=>S(e,"type")==kind).ToArray();if(selected.Length==0)return caption+": не было";
            var rows=selected.TakeLast(20).Select(e=>{
                string period=e.TryGetProperty("period",out var p)&&p.ValueKind==JsonValueKind.Number?p.GetInt32() switch { <=3=>p.GetInt32()+"П",4=>"ОТ",_=>"ОТ"+(p.GetInt32()-3) }:"";
                string score=e.TryGetProperty("score",out var s)&&s.ValueKind==JsonValueKind.Array&&s.GetArrayLength()==2?$" · {s[0].GetInt32()}:{s[1].GetInt32()}":"";
                return $"{(period.Length>0?period+" ":"")}{S(e,"time")}{score} · {S(e,"text")}";
            });
            return caption+(selected.Length>20?$" (последние 20 из {selected.Length})":"")+":\n"+string.Join("\n",rows);
        }
        goals.Text=EventList("goal","Голы");penalties.Text=EventList("penalty","Удаления");
        var keepers=live.GetProperty("goalies").EnumerateObject().Select(p=>{
            string name=players.ValueKind==JsonValueKind.Object&&players.TryGetProperty(p.Name,out var player)?S(player,"name"):p.Name;
            int saves=p.Value.GetProperty("saves").GetInt32(),shots=p.Value.GetProperty("shotsAgainst").GetInt32();
            string pct=shots>0?((double)saves/shots*100).ToString("0.0",CultureInfo.InvariantCulture)+"%":"—";
            return $"{(name.Length>0?name:p.Name)}: {saves}/{shots} · {pct}";
        }).ToArray();
        goalies.Text=keepers.Length==0?"Вратари: нет учтённых бросков":"Вратари:\n"+string.Join("\n",keepers);
    }
    internal static void Smoke(Node parent)
    {
        using var data=JsonDocument.Parse("""{"period":{"score":[1,0],"shots":[4,5],"xg":[0.25,0.4],"dangerShots":[1,2],"ppGoals":[0,0],"ppChances":[1,0],"pim":[0,2],"hits":[2,1],"goalies":{"g":{"saves":4,"shotsAgainst":5,"goalsAgainst":1}}},"match":{"score":[3,2],"shots":[20,18],"xg":[1.5,1.2],"dangerShots":[5,4],"ppGoals":[1,0],"ppChances":[3,2],"pim":[4,6],"hits":[7,8],"goalies":{"g":{"saves":16,"shotsAgainst":18,"goalsAgainst":2}}},"periodEvents":[{"type":"goal","period":2,"time":"12:00","score":[3,2],"text":"Гол в периоде"}],"matchEvents":[{"type":"goal","time":"03:00","text":"Ранний гол"},{"type":"goal","period":2,"time":"12:00","score":[3,2],"text":"Гол в периоде"},{"type":"penalty","time":"09:00","text":"Удаление"}]}""");
        using var roster=JsonDocument.Parse("""{"g":{"name":"Вратарь"}}""");var panel=new CareerBreakStats(data.RootElement,roster.RootElement,"Хозяева","Гости");parent.AddChild(panel);
        if(!panel.stats.Text.Contains("Голы 1 : 0")||panel.goals.Text.Contains("Ранний гол")||!panel.goalies.Text.Contains("Вратарь: 4/5"))throw new Exception("Period statistics disclose or omit events");
        if(panel.FindChild("BreakStatsMatch",true,false) is not Button match)throw new Exception("Match statistics tab missing");match.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!panel.stats.Text.Contains("Голы 3 : 2")||!panel.goals.Text.Contains("Ранний гол")||!panel.goals.Text.Contains("2П 12:00 · 3:2")||!panel.penalties.Text.Contains("Удаление")||!panel.goalies.Text.Contains("Вратарь: 16/18"))throw new Exception("Match statistics tab is wrong");
        var shootout=new CareerBreakStats(data.RootElement,roster.RootElement,"Хозяева","Гости",onlyMatch:true);parent.AddChild(shootout);
        if(shootout.FindChild("BreakStatsPeriod",true,false)!=null||!shootout.stats.Text.Contains("Голы 3 : 2")||!shootout.title.Text.Contains("Весь матч"))throw new Exception("Shootout statistics should show match totals only");
        parent.RemoveChild(shootout);shootout.QueueFree();parent.RemoveChild(panel);panel.QueueFree();
    }
}
