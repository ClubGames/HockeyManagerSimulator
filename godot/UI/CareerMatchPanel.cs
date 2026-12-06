using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Period-by-period coaching controls; the original engine advances each complete block.</summary>
public partial class CareerMatchPanel : VBoxContainer
{
    private readonly JsonElement state;
    public event Action<string,JsonObject>? ActionRequested;
    private static string S(JsonElement e,string key,string fallback="") => e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??fallback:fallback;
    private static bool B(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.True;
    public CareerMatchPanel(JsonElement state){this.state=state;SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    public override void _Ready()
    {
        var box=PanelBox(this,"Матч · тренерская скамейка");
        if(!state.TryGetProperty("godotMatch",out var journal)||journal.ValueKind!=JsonValueKind.Object)
        {
            int day=state.GetProperty("day").GetInt32();var schedule=state.GetProperty("schedule");
            if(day<0||day>=schedule.GetArrayLength())return;
            string user=S(state,"userTeamId");
            foreach(var game in schedule[day].EnumerateArray())
            {
                if(B(game,"played")||(S(game,"home")!=user&&S(game,"away")!=user))continue;
                box.AddChild(Label("Управление доступно до игры и в перерывах. Периоды симулируются целиком, без покадрового управления.",12,Muted));
                if(state.TryGetProperty("press",out var press)&&press.ValueKind==JsonValueKind.Object)box.AddChild(Label("До матча проверьте пресс-конференцию во входящих.",12,Accent));
                long id=game.GetProperty("id").GetInt64();var start=Button("Начать матч");start.Name="CareerMatchStart";box.AddChild(start);start.Pressed+=()=>ActionRequested?.Invoke("matchStart",new JsonObject{["gameId"]=id});return;
            }
            box.AddChild(Label("Сегодня матч вашей команды не запланирован.",12,Muted));return;
        }
        var view=journal.GetProperty("view");string status=S(view,"status");var teams=state.GetProperty("teams");string home=S(view,"home"),away=S(view,"away");
        string Team(string id)=>teams.TryGetProperty(id,out var t)?S(t,"name",id):id;
        string Player(string id)=>state.GetProperty("players").TryGetProperty(id,out var p)?S(p,"name",id):id;
        var score=view.GetProperty("score");var shots=view.GetProperty("shots");
        box.AddChild(Label($"{Team(home)}  {score[0].GetInt32()} : {score[1].GetInt32()}  {Team(away)}",20,Ice,true));
        string stage=status switch {"done"=>"Матч завершён", "so"=>"Серия буллитов", "ot"=>"Овертайм", _=>view.GetProperty("period").GetInt32()==0?"Перед матчем":$"Перерыв после периода {view.GetProperty("period").GetInt32()}"};
        box.AddChild(Label($"{stage} · броски {shots[0].GetInt32()} : {shots[1].GetInt32()}",13,Text));
        if(view.TryGetProperty("periodScores",out var periods)&&periods.ValueKind==JsonValueKind.Array&&periods.GetArrayLength()>0)
            box.AddChild(Label("По периодам: "+string.Join(" · ",periods.EnumerateArray().Select(p=>$"{p[0].GetInt32()}:{p[1].GetInt32()}")),12,Muted));
        if(view.TryGetProperty("stats",out var stats)&&stats.ValueKind==JsonValueKind.Array&&stats.GetArrayLength()==2)
        {
            int Stat(int side,string key)=>stats[side].TryGetProperty(key,out var value)&&value.TryGetInt32(out int n)?n:0;
            box.AddChild(Label($"Большинство {Stat(0,"ppGoals")}/{Stat(0,"ppChances")} : {Stat(1,"ppGoals")}/{Stat(1,"ppChances")} · штраф {Stat(0,"pim")} : {Stat(1,"pim")} мин · силовые {Stat(0,"hits")} : {Stat(1,"hits")}",12,Muted));
        }

        var goalie=S(view,"goalie");var backup=S(view,"backup");box.AddChild(Label($"Вратарь: {Player(goalie)} · запасной: {(backup.Length>0?Player(backup):"нет")}",12,Muted));
        var log=PanelBox(box,"Последние события");
        if(view.TryGetProperty("events",out var events)&&events.ValueKind==JsonValueKind.Array)
            foreach(var e in events.EnumerateArray().TakeLast(10))log.AddChild(Label($"{S(e,"time")}  {S(e,"text")}",12,Muted));
        if(status!="done")
        {
            var tactics=view.GetProperty("tactics");
            OptionButton Choice(string label,string current,params (string key,string text)[] choices)
            {
                box.AddChild(Label(label,12,Muted));var option=new OptionButton { SizeFlagsHorizontal=SizeFlags.ExpandFill, FitToLongestItem=false, ClipText=true };box.AddChild(option);
                for(int i=0;i<choices.Length;i++){option.AddItem(choices[i].text);option.SetItemMetadata(i,choices[i].key);if(choices[i].key==current)option.Select(i);}return option;
            }
            string Selected(OptionButton b)=>b.GetItemMetadata(b.Selected).AsString();
            var fore=Choice("Форчек",S(tactics,"forecheck"),("balanced","Сбалансированный"),("aggressive","Агрессивный"),("trap","Ловушка"));
            var style=Choice("Атака",S(tactics,"style"),("balanced","Сбалансированная"),("shoot","Броски"),("cycle","Контроль шайбы"));
            var pull=Choice("Автоматическое снятие вратаря",S(tactics,"pullGoalie"),("normal","Обычное"),("early","Раннее"),("never","Не снимать"));
            CheckButton Check(string text,bool on=false,bool disabled=false){var c=new CheckButton{Text=text,ButtonPressed=on,Disabled=disabled};box.AddChild(c);return c;}
            var shortBench=Check("Играть в три звена",B(view,"shortBench"));var empty=Check("Снять вратаря",B(view,"emptyNet"));
            box.AddChild(Label("Снятие действует в следующем игровом отрезке.",11,Muted));
            var timeout=Check("Взять тайм-аут",false,B(view,"timeoutUsed"));var swap=Check("Поменять вратаря",false,backup.Length==0);
            var shooters=new System.Collections.Generic.List<OptionButton>();
            if(status=="so"&&view.TryGetProperty("shootoutCandidates",out var candidates))
            {
                var ids=candidates.EnumerateArray().Select(x=>x.GetString()??"").Where(x=>x.Length>0).ToArray();
                for(int i=0;i<Math.Min(3,ids.Length);i++)shooters.Add(Choice($"Буллит {i+1}",ids[i],ids.Select(id=>(id,Player(id))).ToArray()));
            }
            var next=Button(status=="so"?"Провести буллиты":status=="ot"?"Играть овертайм":"Играть период");next.Name="CareerMatchAdvance";box.AddChild(next);
            next.Pressed+=()=>{var list=new JsonArray();foreach(var shooter in shooters)list.Add(Selected(shooter));ActionRequested?.Invoke("matchAdvance",new JsonObject{["forecheck"]=Selected(fore),["style"]=Selected(style),["pullGoalie"]=Selected(pull),["shortBench"]=shortBench.ButtonPressed,["emptyNet"]=empty.ButtonPressed,["timeout"]=timeout.ButtonPressed,["swapGoalie"]=swap.ButtonPressed,["shooters"]=list});};
        }
        else {var finish=Button("Подтвердить результат");finish.Name="CareerMatchCommit";box.AddChild(finish);finish.Pressed+=()=>ActionRequested?.Invoke("matchCommit",new JsonObject());}
        var cancel=Button("Отменить матч");cancel.Name="CareerMatchCancel";box.AddChild(cancel);
        var confirm=new ConfirmationDialog{Title="Отменить матч?",DialogText="Счёт и периоды не будут учтены, но использованная случайность сохраняется. Игровой день не продвинется."};AddChild(confirm);cancel.Pressed+=()=>confirm.PopupCentered();confirm.Confirmed+=()=>ActionRequested?.Invoke("matchCancel",new JsonObject());
        box.AddChild(Label("После каждого периода ход сохраняется. Другие решения карьеры доступны после завершения или отмены матча.",11,Muted));
    }
}
