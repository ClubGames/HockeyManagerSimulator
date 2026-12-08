using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;
using System.Threading.Tasks;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Period-by-period coaching controls; the original engine advances each complete block.</summary>
public partial class CareerMatchPanel : VBoxContainer
{
    private readonly JsonElement state;
    private VBoxContainer? replayHost;private Label? replayStatus;private string homeId="",awayId="";private int replayRequest;
    private JsonElement goalEvents;private Task<bool>? replayPending;private Task<bool>? periodPending;
    public event Action<string,JsonObject>? ActionRequested;
    private static string S(JsonElement e,string key,string fallback="") => e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??fallback:fallback;
    private static bool B(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.True;
    public CareerMatchPanel(JsonElement state){this.state=state;SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    public override void _Ready()
    {
        Name="CareerMatchPanel";var box=PanelBox(this,"Матч · тренерская скамейка");
        if(!state.TryGetProperty("godotMatch",out var journal)||journal.ValueKind!=JsonValueKind.Object)
        {
            int day=state.GetProperty("day").GetInt32();var schedule=state.GetProperty("schedule");
            if(day<0||day>=schedule.GetArrayLength())return;
            string user=S(state,"userTeamId");
            foreach(var game in schedule[day].EnumerateArray())
            {
                if(B(game,"played")||(S(game,"home")!=user&&S(game,"away")!=user))continue;
                box.AddChild(Label("Решения доступны до игры, в перерывах и по ходу просмотра. Периоды рассчитываются целиком, без покадрового управления.",12,Muted));
                if(state.TryGetProperty("press",out var press)&&press.ValueKind==JsonValueKind.Object)box.AddChild(Label("До матча проверьте пресс-конференцию во входящих.",12,Accent));
                long id=game.GetProperty("id").GetInt64();var start=Button("Начать матч");start.Name="CareerMatchStart";box.AddChild(start);start.Pressed+=()=>ActionRequested?.Invoke("matchStart",new JsonObject{["gameId"]=id});return;
            }
            box.AddChild(Label("Сегодня матч вашей команды не запланирован.",12,Muted));return;
        }
        if(B(journal,"revealPending"))
        {
            var viewPending=journal.GetProperty("view");var teamsPending=state.GetProperty("teams");
            string TeamName(string id)=>teamsPending.TryGetProperty(id,out var t)?S(t,"name",id):id;
            string homeKey=S(viewPending,"home"),awayKey=S(viewPending,"away");homeId=homeKey;awayId=awayKey;string h=TeamName(homeKey),a=TeamName(awayKey);
            box.AddChild(Label("ПРОСМОТР ОТРЕЗКА",16,Ice,true));
            box.AddChild(Label("Результат откроется по событиям. Сохраните позицию вручную, чтобы вернуться к ней после выхода. Счёт и случайность уже сохранены.",11,Muted));
            var statusLabel=Label("Подготовка просмотра…",12,Muted);statusLabel.Name="PeriodStatus";box.AddChild(statusLabel);
            var host=new VBoxContainer{Name="PeriodHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};box.AddChild(host);
            var skip=Button("Пропустить просмотр");skip.Name="PeriodSkip";box.AddChild(skip);
            var skipConfirm=new ConfirmationDialog{Title="Пропустить просмотр?",DialogText="События и итог текущего отрезка откроются сразу. Результат не изменится."};AddChild(skipConfirm);skip.Pressed+=()=>skipConfirm.PopupCentered();skipConfirm.Confirmed+=()=>ActionRequested?.Invoke("matchReveal",new JsonObject());
            double? cursor=journal.TryGetProperty("revealCursor",out var savedCursor)&&savedCursor.TryGetDouble(out double saved)&&double.IsFinite(saved)?saved:null;
            int matchVersion=journal.TryGetProperty("version",out var ver)&&ver.TryGetInt32(out int v)?v:0;bool canCoach=matchVersion is 2 or 3 or 4 or 5;bool timeoutUsed=false,pressActive=false,protectActive=false,shortBenchActive=false;string activeFore="balanced",activeStyle="balanced";
            if(matchVersion is 2 or 3 or 4)box.AddChild(Label("Матч начат в прежней версии. Для совместимости пересчёт использует старый механизм, где состояние вратарей может восстанавливаться неточно.",11,Muted));
            if(journal.TryGetProperty("steps",out var steps)&&steps.ValueKind==JsonValueKind.Array)
            {
                foreach(var step in steps.EnumerateArray())
                {if(B(step,"timeout"))timeoutUsed=true;if(step.TryGetProperty("interventions",out var actions)&&actions.ValueKind==JsonValueKind.Array&&actions.EnumerateArray().Any(x=>S(x,"kind")=="timeout"))timeoutUsed=true;}
                if(steps.GetArrayLength()>0)
                {
                    var current=steps[steps.GetArrayLength()-1];string fore=S(current,"forecheck"),style=S(current,"style");bool shortBench=B(current,"shortBench");
                    if(current.TryGetProperty("interventions",out var actions)&&actions.ValueKind==JsonValueKind.Array)foreach(var action in actions.EnumerateArray())
                    {
                        string kind=S(action,"kind");if(kind=="press"){fore="aggressive";style="shoot";}else if(kind=="protect"){fore="trap";style="cycle";shortBench=true;}
                        else if(kind.StartsWith("fore_",StringComparison.Ordinal))fore=kind[5..];else if(kind.StartsWith("style_",StringComparison.Ordinal))style=kind[6..];else if(kind=="bench_short")shortBench=true;else if(kind=="bench_full")shortBench=false;
                    }
                    activeFore=fore;activeStyle=style;shortBenchActive=shortBench;pressActive=fore=="aggressive"&&style=="shoot";protectActive=fore=="trap"&&style=="cycle"&&shortBench;
                }
            }
            string pendingBackup=S(viewPending,"backup"),backupName=pendingBackup.Length>0&&state.GetProperty("players").TryGetProperty(pendingBackup,out var backupPlayer)?S(backupPlayer,"name",pendingBackup):"";
            AddCancel(box);periodPending=PreparePeriod(host,statusLabel,h,a,homeKey,awayKey,cursor,canCoach,timeoutUsed,pressActive,protectActive,matchVersion>=3,matchVersion>=4,activeFore,activeStyle,shortBenchActive,backupName,homeKey==S(state,"userTeamId"));return;
        }
        var view=journal.GetProperty("view");string status=S(view,"status");var teams=state.GetProperty("teams");string home=S(view,"home"),away=S(view,"away");homeId=home;awayId=away;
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
        {
            goalEvents=events;foreach(var e in events.EnumerateArray().TakeLast(10))log.AddChild(Label($"{S(e,"time")}  {S(e,"text")}",12,Muted));
        }
        var goals=goalEvents.ValueKind==JsonValueKind.Array?goalEvents.EnumerateArray().Where(e=>S(e,"type")=="goal"&&S(e,"player").Length>0).ToArray():Array.Empty<JsonElement>();
        if(goals.Length>0)
        {
            var replayBox=PanelBox(box,"Повторы голов");replayBox.AddChild(Label("Доступны голы из текущего журнала матча; повторы голов тренерского матча сохраняются после подтверждения результата.",11,Muted));
            foreach(var e in goals){var b=Button($"▶ {S(e,"time")} · {S(e,"text")}");b.Name="CareerGoalReplayButton";b.AutowrapMode=TextServer.AutowrapMode.WordSmart;b.Alignment=HorizontalAlignment.Left;b.SizeFlagsHorizontal=SizeFlags.ExpandFill;replayBox.AddChild(b);b.Pressed+=()=>{replayPending=OpenReplay(e);};}
            replayStatus=Label("",11,Muted);replayStatus.Name="ReplayStatus";replayBox.AddChild(replayStatus);replayHost=new VBoxContainer{Name="ReplayHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};replayBox.AddChild(replayHost);
        }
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
        AddCancel(box);
        box.AddChild(Label("После каждого периода ход сохраняется. Другие решения карьеры доступны после завершения или отмены матча.",11,Muted));
    }
    private void AddCancel(VBoxContainer box)
    {
        var cancel=Button("Отменить матч");cancel.Name="CareerMatchCancel";box.AddChild(cancel);
        var confirm=new ConfirmationDialog{Title="Отменить матч?",DialogText="Счёт и периоды не будут учтены, но использованная случайность сохраняется. Игровой день не продвинется."};AddChild(confirm);cancel.Pressed+=()=>confirm.PopupCentered();confirm.Confirmed+=()=>ActionRequested?.Invoke("matchCancel",new JsonObject());
    }
    private async Task<bool> PreparePeriod(VBoxContainer host,Label status,string home,string away,string homeKey,string awayKey,double? cursor,bool canCoach,bool timeoutUsed,bool pressActive,bool protectActive,bool advanced,bool canSwapLines,string activeFore,string activeStyle,bool shortBench,string backupName,bool userHome)
    {
        string script=Godot.FileAccess.GetFileAsString("res://assets/runtime/match-timeline.js"),career=Godot.FileAccess.GetFileAsString("res://assets/runtime/career-kernel.js"),liveSource=Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-kernel.js"),live3Source=Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v3.js"),live4Source=Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v4.js"),live5Source=Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v5.js"),input=state.GetRawText();JsonObject? result=null;string? error=null;
        try{result=await Task.Run(()=>CareerTimelineKernel.Prepare(script,career,input,liveSource,live3Source,live4Source,live5Source));}catch(Exception e){error=e.Message;}
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)){done.TrySetResult(false);return;}
            try
            {
                if(error!=null||result==null){status.Text="Не удалось подготовить просмотр: "+error+". Можно пропустить его или отменить матч.";done.TrySetResult(false);return;}
                using var doc=JsonDocument.Parse(result.ToJsonString());var playback=new CareerPeriodPlayback(doc.RootElement.Clone(),home,away,homeKey,awayKey,cursor,canCoach,timeoutUsed,pressActive,protectActive,advanced,activeFore,activeStyle,shortBench,backupName,userHome,canSwapLines,state.GetProperty("players"));host.AddChild(playback);if(playback.ReplayHost!=null){replayHost=playback.ReplayHost;replayStatus=playback.ReplayStatus;playback.ReplayRequested+=goal=>{replayPending=OpenReplay(goal);};}playback.CoachingRequested+=(elapsed,kind)=>ActionRequested?.Invoke("matchLive",new JsonObject{["elapsed"]=elapsed,["kind"]=kind});playback.CheckpointRequested+=position=>ActionRequested?.Invoke("matchCheckpoint",new JsonObject{["position"]=position});playback.Completed+=()=>ActionRequested?.Invoke("matchReveal",new JsonObject());status.Text="";done.TrySetResult(true);
            }
            catch(Exception e){status.Text="Не удалось показать отрезок: "+e.Message+". Можно пропустить его или отменить матч.";done.TrySetResult(false);}
        }).CallDeferred();return await done.Task;
    }
    internal async Task<bool> PeriodReady()=>periodPending!=null&&await periodPending;
    internal async Task<bool> PeriodSmoke(double? checkpoint=null)
    {
        if(periodPending==null||!await periodPending)return false;
        if(FindChild("CareerPeriodPlayback",true,false) is not CareerPeriodPlayback playback)throw new Exception("Period playback missing");if(checkpoint.HasValue)playback.VerifyCheckpoint(checkpoint.Value);playback.Smoke();return true;
    }
    internal async Task<bool> PeriodReplaySmoke(bool leaveOpen=false)
    {
        if(periodPending==null||!await periodPending||FindChild("CareerPeriodPlayback",true,false) is not CareerPeriodPlayback playback||!playback.RevealGoalForSmoke())return false;
        if(FindChild("PeriodGoalReplayButton",true,false) is not Button button)throw new Exception("Revealed goal replay button missing");
        int actions=0;void Count(string _,JsonObject __)=>actions++;ActionRequested+=Count;
        try
        {
            button.EmitSignal(Godot.Button.SignalName.Pressed);playback.VerifyReplayPaused();
            if(replayPending==null||!await replayPending)throw new Exception("Live goal replay failed: "+replayStatus?.Text);
            playback.VerifyReplayPaused();if(actions!=0)throw new Exception("Replay modified the match journal");
            if(FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay)throw new Exception("Live replay control missing");replay.Smoke();
            if(!leaveOpen){if(FindChild("ReplayClose",true,false) is not Button close)throw new Exception("Live replay close missing");close.EmitSignal(Godot.Button.SignalName.Pressed);playback.VerifyReplayPaused();if(FindChild("CareerGoalReplay",true,false)!=null)throw new Exception("Live replay failed to close");}
            return true;
        }
        finally{ActionRequested-=Count;}
    }
    private async Task<bool> OpenReplay(JsonElement goal)
    {
        if(replayHost==null||replayStatus==null)return false;int request=++replayRequest;string script=Godot.FileAccess.GetFileAsString("res://assets/runtime/replay-kernel.js"),stateText=state.GetRawText(),eventText=goal.GetRawText();
        replayStatus.Text="Подготовка повтора…";string? error=null;JsonObject? result=null;
        try{result=await Task.Run(()=>CareerReplayKernel.Create(script,stateText,eventText,homeId,awayId));}catch(Exception e){error=e.Message;}
        var completion=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||request!=replayRequest){completion.TrySetResult(false);return;}
            try
            {
                foreach(Node child in replayHost.GetChildren()){replayHost.RemoveChild(child);child.QueueFree();}
                if(error!=null||result==null){replayStatus.Text=error!=null?"Не удалось построить повтор: "+error:"Недостаточно данных для повтора этого гола.";completion.TrySetResult(false);return;}
                using var parsed=JsonDocument.Parse(result.ToJsonString());var replay=new CareerGoalReplay(parsed.RootElement.Clone(),$"{S(goal,"time")} · {S(goal,"text")}");replayHost.AddChild(replay);replayStatus.Text="";
                var close=Button("Закрыть повтор");close.Name="ReplayClose";replayHost.AddChild(close);close.Pressed+=()=>{replayRequest++;foreach(Node child in replayHost.GetChildren()){replayHost.RemoveChild(child);child.QueueFree();}};
                completion.TrySetResult(true);
            }
            catch(Exception e){replayStatus.Text="Не удалось показать повтор: "+e.Message;completion.TrySetResult(false);}
        }).CallDeferred();return await completion.Task;
    }
    internal async Task<bool> ReplaySmoke()
    {
        if(goalEvents.ValueKind!=JsonValueKind.Array)return false;var goal=goalEvents.EnumerateArray().FirstOrDefault(e=>S(e,"type")=="goal"&&S(e,"player").Length>0);
        if(goal.ValueKind!=JsonValueKind.Object)return false;
        if(FindChild("CareerGoalReplayButton",true,false) is not Button button)throw new Exception("Replay button missing");button.EmitSignal(Godot.Button.SignalName.Pressed);
        if(replayPending==null||!await replayPending)throw new Exception("Replay reconstruction failed: "+replayStatus?.Text);
        if(FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay)throw new Exception("Replay control missing");replay.Smoke();return true;
    }

}
