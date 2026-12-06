using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

/// <summary>Read-only season dashboard backed by the current slot; buttons navigate to actionable sections.</summary>
internal partial class CareerOverviewPanel : VBoxContainer
{
    private readonly JsonElement state;
    internal event Action<string>? Navigate;
    internal CareerOverviewPanel(JsonElement state){this.state=state;SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    private void Link(Control parent,string label,string page)
    {var b=Button(label);b.Name="Overview_"+page;b.AutowrapMode=TextServer.AutowrapMode.WordSmart;b.SizeFlagsHorizontal=SizeFlags.ExpandFill;parent.AddChild(b);b.Pressed+=()=>Navigate?.Invoke(page);}
    public override void _Ready()
    {
        Name="CareerOverview";AddThemeConstantOverride("separation",10);var teams=Member(state,"teams");string user=GetText(state,"userTeamId","");var club=Member(teams,user);var record=Member(club,"record");var league=Member(state,"league");int day=Int(state,"day")??0;
        string Team(string id)=>GetText(Member(teams,id),"name",id);
        string Player(string id)=>GetText(Member(Member(state,"players"),id),"name",id);
        AddChild(Label("ОБЗОР КАРЬЕРЫ",20,Text,true));
        var summary=PanelBox(this,"Ваш сезон");var r=record;
        var order=Member(state,"teamOrder");var rankTeams=new Dictionary<string,Standings.Team>();var ids=new List<string>();
        if(order.ValueKind==JsonValueKind.Array)foreach(var entry in order.EnumerateArray())if(entry.ValueKind==JsonValueKind.String){string id=entry.GetString()??"";var t=Member(teams,id);var tr=Member(t,"record");ids.Add(id);rankTeams[id]=new Standings.Team(id,GetText(t,"conference",""),new Standings.Record(Int(tr,"points")??0,Int(tr,"w")??0,Int(tr,"otw")??0,Int(tr,"gf")??0,Int(tr,"ga")??0));}
        string conference=GetText(club,"conference","");int place=rankTeams.ContainsKey(user)?Standings.Rank(ids,rankTeams,conference).FindIndex(x=>x.Id==user)+1:0;
        summary.AddChild(Label($"{Team(user)} · {GetText(league,"season")} · {(GetText(state,"phase","")=="playoffs"?"плей-офф":GetText(state,"phase","")=="offseason"?"межсезонье":"регулярный чемпионат")} · день {day+1}",14,Ice,true));
        summary.AddChild(Label($"Матчи {Val(Int(r,"gp"))}/{Val(Int(league,"gamesPerTeam"))} · очки {Val(Int(r,"points"))} · место {place} ({conference})",13));
        summary.AddChild(Label($"Победы {(Int(r,"w")??0)+(Int(r,"otw")??0)+(Int(r,"sow")??0)} · поражения {(Int(r,"l")??0)+(Int(r,"otl")??0)+(Int(r,"sol")??0)} · шайбы {Val(Int(r,"gf"))}:{Val(Int(r,"ga"))}",12,Muted));
        var last=Member(r,"last");if(last.ValueKind==JsonValueKind.Array)summary.AddChild(Label("Последняя форма: "+string.Join(" ",last.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>x.GetString()).TakeLast(5)),12,Muted));
        var cap=LegacyCapData.Read(state);summary.AddChild(Label($"Бюджет {Money(Long(club,"budget"))}"+(cap!=null?$" · ФОТ {cap.TotalPayroll/1e6:0.##} / {cap.Cap/1e6:0.##} млн"+(cap.Over?" · превышение":""):""),12,cap?.Over==true?Accent:Muted));
        var board=Member(state,"board");summary.AddChild(Label($"Задача: {GetText(board,"text")} · доверие {Val(Int(board,"confidence"))}",12,Muted));
        var today=PanelBox(this,"Ближайший матч");var schedule=Member(state,"schedule");JsonElement upcoming=default;int upcomingDay=-1;
        var played=new List<(int Day,JsonElement Game)>();
        if(schedule.ValueKind==JsonValueKind.Array)for(int d=0;d<schedule.GetArrayLength();d++)
        {
            if(schedule[d].ValueKind!=JsonValueKind.Array)continue;
            foreach(var g in schedule[d].EnumerateArray())if(GetText(g,"home","")==user||GetText(g,"away","")==user){if(Bool(g,"played"))played.Add((d,g));else if(d>=day&&upcomingDay<0){upcoming=g;upcomingDay=d;}}
        }
        if(upcomingDay<0)today.AddChild(Label(GetText(state,"phase","")=="offseason"?"Сезон завершён.":"Предстоящих матчей клуба пока нет.",12,Muted));
        else{string home=GetText(upcoming,"home",""),away=GetText(upcoming,"away","");today.AddChild(Label($"{(upcomingDay==day?"Сегодня":$"Через {upcomingDay-day} дн.")} · {Team(away)} — {Team(home)}",14,Ice));today.AddChild(Label(upcomingDay==day?"Доступно управление скамейкой над вкладками или быстрая симуляция дня.":"Подготовьте состав и перейдите к матчу через симуляцию.",12,Muted));}
        var links=new HFlowContainer();today.AddChild(links);Link(links,"Календарь","schedule");Link(links,"Звенья","lineup");
        var results=PanelBox(this,"Последние матчи клуба");if(played.Count==0)results.AddChild(Label("Сыгранных матчей пока нет.",12,Muted));
        foreach(var item in played.TakeLast(6).Reverse())
        {
            var g=item.Game;var result=Member(g,"result");string home=GetText(g,"home",""),away=GetText(g,"away","");var h=Int(result,"homeScore");var a=Int(result,"awayScore");string score=h.HasValue&&a.HasValue?$"{a}:{h}"+(Bool(result,"so")?" Б":Bool(result,"ot")?" ОТ":""):"результат недоступен";
            results.AddChild(Label($"День {item.Day+1} · {Team(away)}  {score}  {Team(home)}",12));
        }
        Link(results,"Открыть календарь и протоколы","schedule");
        var leaders=PanelBox(this,"Лидеры клуба");var rows=LeagueLeaders.Rank(state,"skaters","mine","ALL","points",5);
        if(rows.Count==0)leaders.AddChild(Label("Статистика появится после первых матчей.",12,Muted));
        foreach(var p in rows)leaders.AddChild(Label($"{Player(p.Id)} · {LeagueLeaders.Points(p):0} очк. ({LeagueLeaders.N(p.Stats,"goals"):0}+{LeagueLeaders.N(p.Stats,"assists"):0})",12));Link(leaders,"Лидеры лиги","leaders");
        int pending=Member(state,"press").ValueKind==JsonValueKind.Object?1:0;foreach(string key in new[]{"roomEvents","offers","rfaOffers"}){var v=Member(state,key);if(v.ValueKind==JsonValueKind.Array)pending+=v.GetArrayLength();}
        var tasks=PanelBox(this,"Решения и управление");tasks.AddChild(Label($"Пресс-конференция, предложения и раздевалка: {pending} ожидают решения. Другие сообщения и отказы — во входящих.",12,pending>0?Ice:Muted));
        var nav=new HFlowContainer();tasks.AddChild(nav);Link(nav,"Входящие","inbox");Link(nav,"Управление","manage");Link(nav,"Клуб и ФОТ","club");Link(nav,"Межсезонье","offseason");
    }
}
