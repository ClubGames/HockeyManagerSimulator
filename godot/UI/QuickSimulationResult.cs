using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using HockeyManagerSimulator.Game;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Immediate, unsaved result; it is not the on-ice interactive quick-play mode.</summary>
internal partial class QuickSimulationResult : Control
{
    private readonly JsonElement data;
    private VBoxContainer? replayHost;private Label? replayStatus;private Task<bool>? replayPending;private int replayRequest;
    internal JsonElement Data=>data;
    internal event Action? Closed;
    internal QuickSimulationResult(JsonElement data){this.data=data;Name="QuickSimulationResult";}
    private static string TextOf(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    private static int Number(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.TryGetInt32(out int n)?n:0;
    /// <summary>The clubs' kits and the players' shirt numbers for the 2D rink and replays.</summary>
    private RinkPainter.Kit[] ClubKits()=>new[]{RinkPainter.ClubKit(JsonNode.Parse(data.GetProperty("home").GetRawText()),0),RinkPainter.ClubKit(JsonNode.Parse(data.GetProperty("away").GetRawText()),1)};
    private string? ShirtNumber(string id)=>data.TryGetProperty("players",out var all)&&all.ValueKind==JsonValueKind.Object&&all.TryGetProperty(id,out var p)&&p.ValueKind==JsonValueKind.Object&&p.TryGetProperty("number",out var n)&&n.ValueKind==JsonValueKind.Number?n.GetRawText():null;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);var bg=Background();AddChild(bg);bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var scroll=new ScrollContainer{Name="QuickResultScroll",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};AddChild(scroll);scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);scroll.OffsetLeft=16;scroll.OffsetTop=16;scroll.OffsetRight=-16;scroll.OffsetBottom=-16;
        var body=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",10);scroll.AddChild(body);
        var back=Button("← К выбору команд");back.Name="QuickResultBack";body.AddChild(back);back.Pressed+=()=>Closed?.Invoke();
        var h=data.GetProperty("home");var a=data.GetProperty("away");var result=data.GetProperty("result");var players=data.GetProperty("players");string home=TextOf(h,"name"),away=TextOf(a,"name"),homeId=TextOf(h,"id"),awayId=TextOf(a,"id");
        bool so=result.TryGetProperty("so",out var soValue)&&soValue.ValueKind==JsonValueKind.True,ot=result.TryGetProperty("ot",out var otValue)&&otValue.ValueKind==JsonValueKind.True;string kind=TextOf(data,"kind");
        body.AddChild(Label(kind=="so"?"СИМУЛЯЦИЯ СЕРИИ БУЛЛИТОВ":"СИМУЛЯЦИЯ ТОВАРИЩЕСКОГО МАТЧА",20,Ice,true));
        var score=Label($"{home}  {Number(result,"homeScore")} : {Number(result,"awayScore")}  {away}"+(so?" · Б":ot?" · ОТ":""),22,Text,true);score.Name="QuickResultScore";body.AddChild(score);
        body.AddChild(Label("Результат рассчитан сразу по движку оригинала и никуда не сохранён. В этой симуляции управление недоступно; просмотр — схематическая реконструкция событий. Выбор формы на расчёт не влияет.",12,Muted));
        if(so&&result.TryGetProperty("events",out var shootoutEvents)&&shootoutEvents.ValueKind==JsonValueKind.Array)
        {
            var attempts=shootoutEvents.EnumerateArray().Where(e=>TextOf(e,"type") is "so_goal" or "so_miss").ToArray();
            int homeAttempts=attempts.Count(e=>TextOf(e,"team")==homeId),awayAttempts=attempts.Count(e=>TextOf(e,"team")==awayId);
            int homeGoals=attempts.Count(e=>TextOf(e,"team")==homeId&&TextOf(e,"type")=="so_goal"),awayGoals=attempts.Count(e=>TextOf(e,"team")==awayId&&TextOf(e,"type")=="so_goal");
            var tally=Label($"Серия буллитов: {homeGoals} : {awayGoals} · попытки: {homeAttempts} : {awayAttempts}",12,Ice);tally.Name="QuickShootoutTally";body.AddChild(tally);
        }
        if(kind=="match")
        {
            var hs=result.GetProperty("homeStats");var @as=result.GetProperty("awayStats");
            body.AddChild(Label($"Броски: {Number(hs,"shots")} : {Number(@as,"shots")} · Штраф: {Number(hs,"pim")} : {Number(@as,"pim")} мин · Силовые: {Number(hs,"hits")} : {Number(@as,"hits")}",12,Text));
            if(result.TryGetProperty("periodScores",out var periods)&&periods.ValueKind==JsonValueKind.Array)body.AddChild(Label("По отрезкам: "+string.Join(" · ",periods.EnumerateArray().Where(p=>p.ValueKind==JsonValueKind.Array&&p.GetArrayLength()==2).Select(p=>$"{p[0].GetInt32()}:{p[1].GetInt32()}")),12,Muted));
            if(result.TryGetProperty("shotMap",out var shots)&&shots.ValueKind==JsonValueKind.Array){var toggle=Button("Карта бросков · xG");toggle.Name="QuickShotMapToggle";body.AddChild(toggle);var map=new VBoxContainer{Name="QuickShotMapHost",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(map);toggle.Pressed+=()=>{map.Visible=!map.Visible;if(map.Visible&&map.GetChildCount()==0)map.AddChild(new CareerShotMap(shots.Clone(),players.Clone(),home,away));};}
        }
        if(result.TryGetProperty("events",out var replayEvents)&&replayEvents.ValueKind==JsonValueKind.Array)
        {
            var entries=replayEvents.EnumerateArray().Where(e=>TextOf(e,"player").Length>0&&(TextOf(e,"type") is "goal" or "so_goal" or "so_miss")).ToArray();
            if(entries.Length>0){var box=PanelBox(body,"Повторы голов и буллитов · 3D / 2D");box.AddChild(Label("Голы воспроизводятся как короткие физические микро-эпизоды (боты × боты) на движке матча. Траектория незабитого буллита условна. Результат не сохраняется.",11,Muted));
                int goals=0,attempts=0;foreach(var entry in entries){var e=entry.Clone();bool attempt=TextOf(e,"type") is "so_goal" or "so_miss";var button=Button("▶ "+TextOf(e,"time")+" · "+TextOf(e,"text"));button.Name=attempt?"QuickShootoutReplay_"+attempts++:"QuickGoalReplay_"+goals++;button.CustomMinimumSize=new Vector2(0,42);button.Alignment=HorizontalAlignment.Left;button.AutowrapMode=TextServer.AutowrapMode.WordSmart;box.AddChild(button);button.Pressed+=()=>{replayPending=OpenReplay(e,homeId,awayId);};}
                replayStatus=Label("",11,Muted);box.AddChild(replayStatus);replayHost=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};box.AddChild(replayHost);}
        }
        var log=new CareerRevealedLog(wholeMatch:true,homeId:homeId,awayId:awayId,home:home,away:away);body.AddChild(log);
        if(result.TryGetProperty("events",out var events)&&events.ValueKind==JsonValueKind.Array)
        {
            int finalPeriod=Number(result,"periods");
            foreach(var e in events.EnumerateArray())
            {
                if(so&&Number(e,"period")==finalPeriod){var marked=JsonNode.Parse(e.GetRawText())!.AsObject();marked["shootout"]=true;using var doc=JsonDocument.Parse(marked.ToJsonString());log.Append(doc.RootElement);}
                else log.Append(e);
            }
        }
        back.GrabFocus();
    }
    private async Task<bool> OpenReplay(JsonElement goal,string homeId,string awayId)
    {
        if(replayHost==null||replayStatus==null)return false;int request=++replayRequest;string script=Godot.FileAccess.GetFileAsString("res://assets/runtime/replay-kernel.js"),microScript=Godot.FileAccess.GetFileAsString("res://assets/runtime/interactive-shootout.js");
        var teams=new JsonObject{[homeId]=JsonNode.Parse(data.GetProperty("home").GetRawText()),[awayId]=JsonNode.Parse(data.GetProperty("away").GetRawText())};
        var state=new JsonObject{["teams"]=teams,["players"]=JsonNode.Parse(data.GetProperty("players").GetRawText())};string stateText=state.ToJsonString(),eventText=goal.GetRawText();replayStatus.Text="Готовим физический 3D-повтор (боты × боты)…";JsonObject? clip=null;string? error=null;
        bool shootout=TextOf(goal,"type") is "so_goal" or "so_miss";
        uint microSeed=(uint)System.Random.Shared.Next(1,int.MaxValue);
        try{clip=await JsThread.Run(()=>shootout?ShootoutReplay.Create(goal,data.GetProperty("players"),homeId,awayId):CareerReplayKernel.CreateOrMicro(microScript,script,stateText,eventText,homeId,awayId,microSeed));}catch(Exception e){error=e.Message;}
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||!IsInsideTree()||IsQueuedForDeletion()||request!=replayRequest){done.TrySetResult(false);return;}
            try{foreach(Node child in replayHost.GetChildren()){replayHost.RemoveChild(child);child.QueueFree();}
                if(clip==null){replayStatus.Text=error==null?"Недостаточно данных для повтора.":"Не удалось построить повтор: "+error;done.TrySetResult(false);return;}
                using var doc=JsonDocument.Parse(clip.ToJsonString());replayHost.AddChild(new CareerGoalReplay(doc.RootElement.Clone(),TextOf(goal,"time")+" · "+TextOf(goal,"text"),shootout:shootout,kits:ClubKits(),number:ShirtNumber){Broadcast=shootout?null:ReplayBroadcast.ForGoal(goal,homeId,data.GetProperty("home"),data.GetProperty("away"),data.TryGetProperty("players",out var pl)?pl:default,ClubKits())});replayStatus.Text="";
                var close=Button("Закрыть повтор");close.Name="QuickReplayClose";replayHost.AddChild(close);close.Pressed+=()=>{replayRequest++;foreach(Node child in replayHost.GetChildren()){replayHost.RemoveChild(child);child.QueueFree();}};done.TrySetResult(true);
            }catch(Exception e){replayStatus.Text="Не удалось показать повтор: "+e.Message;done.TrySetResult(false);}
        }).CallDeferred();return await done.Task;
    }
    internal bool ScrollReplayForCapture()
    {
        if(FindChild("QuickResultScroll",true,false) is not ScrollContainer scroll||FindChild("ReplayPicture",true,false) is not Control rink)return false;
        scroll.EnsureControlVisible(rink);return scroll.Size.X>0&&rink.Size.X>0&&rink.Size.X<=scroll.Size.X+1;
    }
    internal async Task ReplaySmoke(bool shootout=false,bool leaveOpen=false)
    {
        if(FindChild(shootout?"QuickShootoutReplay_0":"QuickGoalReplay_0",true,false) is not Button button)throw new Exception("Quick goal replay button missing");button.EmitSignal(Godot.Button.SignalName.Pressed);
        if(replayPending==null||!await replayPending||FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay)throw new Exception("Quick goal replay failed: "+replayStatus?.Text);
        replay.Smoke();if(FindChild("QuickReplayClose",true,false) is not Button close)throw new Exception("Quick replay close missing");if(!leaveOpen){close.EmitSignal(Godot.Button.SignalName.Pressed);if(replayHost?.GetChildCount()!=0)throw new Exception("Quick replay did not close");}
    }

}
