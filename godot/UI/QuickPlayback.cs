using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Watch an already calculated, unsaved quick game without exposing future events.</summary>
internal partial class QuickPlayback : Control
{
    private readonly JsonElement data;private readonly string input,home,away,homeId,awayId;
    private VBoxContainer body=null!,host=null!;private Label status=null!;private int request,block;private bool busy;private Task<bool>? pending,replayPending;
    internal event Action? Closed;internal event Action? ResultRequested;
    internal QuickPlayback(JsonElement data)
    {
        this.data=data;input=data.GetRawText();home=data.GetProperty("home").GetProperty("name").GetString()??"";away=data.GetProperty("away").GetProperty("name").GetString()??"";
        homeId=data.GetProperty("home").GetProperty("id").GetString()??"";awayId=data.GetProperty("away").GetProperty("id").GetString()??"";Name="QuickPlayback";
    }
    /// <summary>The clubs' kits and the players' shirt numbers for the 2D rink and replays.</summary>
    private RinkPainter.Kit[] ClubKits()=>new[]{RinkPainter.ClubKit(JsonNode.Parse(data.GetProperty("home").GetRawText()),0),RinkPainter.ClubKit(JsonNode.Parse(data.GetProperty("away").GetRawText()),1)};
    private string? ShirtNumber(string id)=>data.TryGetProperty("players",out var all)&&all.ValueKind==JsonValueKind.Object&&all.TryGetProperty(id,out var p)&&p.ValueKind==JsonValueKind.Object&&p.TryGetProperty("number",out var n)&&n.ValueKind==JsonValueKind.Number?n.GetRawText():null;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);var bg=Background();AddChild(bg);bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var scroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};AddChild(scroll);scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);scroll.OffsetLeft=16;scroll.OffsetTop=16;scroll.OffsetRight=-16;scroll.OffsetBottom=-16;
        body=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",10);scroll.AddChild(body);
        var header=new HBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};header.AddThemeConstantOverride("separation",8);body.AddChild(header);
        var back=Button("← К выбору команд");back.Name="QuickPlaybackBack";back.CustomMinimumSize=new Vector2(0,42);header.AddChild(back);back.Pressed+=()=>{request++;Closed?.Invoke();};back.GrabFocus();
        var spacer=new Control{SizeFlagsHorizontal=SizeFlags.ExpandFill,MouseFilter=MouseFilterEnum.Ignore};header.AddChild(spacer);
        var skip=Button("Пропустить →");skip.Name="QuickPlaybackSkip";skip.CustomMinimumSize=new Vector2(0,42);header.AddChild(skip);
        var titleCard=PanelBox(body,"ПРОСМОТР БЫСТРОЙ СИМУЛЯЦИИ");
        titleCard.AddChild(Label("Матч уже рассчитан. Повторы голов генерируются как короткие физические 3D-эпизоды (боты × боты). Результат не сохраняется.",12,Muted));
        var confirm=new ConfirmationDialog{Name="QuickPlaybackSkipConfirm",Title="Пропустить просмотр?",DialogText="Все оставшиеся события и итог откроются сразу. Результат не изменится."};AddChild(confirm);skip.Pressed+=()=>PopupSized(confirm,this);confirm.Confirmed+=()=>{request++;ResultRequested?.Invoke();};
        status=Label("",12,Muted);body.AddChild(status);host=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(host);pending=LoadBlock(0);
    }
    private async Task<bool> LoadBlock(int next)
    {
        if(busy)return false;busy=true;int token=++request;status.Text="Подготовка отрезка…";
        string source=Godot.FileAccess.GetFileAsString("res://assets/runtime/quick-playback.js");JsonObject? result=null;string? error=null;
        try{result=await JsThread.Run(()=>QuickSimulationKernel.PreparePlayback(source,input,next));}catch(Exception e){error=e.Message;}
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||!IsInsideTree()||IsQueuedForDeletion()||request!=token){done.TrySetResult(false);return;}
            busy=false;if(result==null){status.Text="Не удалось подготовить просмотр: "+error;done.TrySetResult(false);return;}
            try{
                using var doc=JsonDocument.Parse(result.ToJsonString());var prepared=doc.RootElement.Clone();int count=prepared.GetProperty("count").GetInt32();block=next;
                foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}
                var playback=new CareerPeriodPlayback(prepared,home,away,homeId,awayId,position:0,players:data.GetProperty("players"),standalone:true);playback.RinkKits=ClubKits();host.AddChild(playback);
                playback.Completed+=()=>{if(block+1<count)pending=LoadBlock(block+1);else{request++;ResultRequested?.Invoke();}};
                playback.ReplayRequested+=goal=>{replayPending=OpenReplay(playback,goal);};status.Text="";done.TrySetResult(true);
            }catch(Exception e){status.Text="Не удалось показать отрезок: "+e.Message;done.TrySetResult(false);}
        }).CallDeferred();return await done.Task;
    }
    private async Task<bool> OpenReplay(CareerPeriodPlayback playback,JsonElement goal)
    {
        int token=++request;string script=Godot.FileAccess.GetFileAsString("res://assets/runtime/replay-kernel.js"),microScript=Godot.FileAccess.GetFileAsString("res://assets/runtime/interactive-shootout.js");
        var state=new JsonObject{["teams"]=new JsonObject{[homeId]=JsonNode.Parse(data.GetProperty("home").GetRawText()),[awayId]=JsonNode.Parse(data.GetProperty("away").GetRawText())},["players"]=JsonNode.Parse(data.GetProperty("players").GetRawText())};
        string stateText=state.ToJsonString(),eventText=goal.GetRawText();playback.ReplayStatus.Text="Готовим физический 3D-повтор (боты × боты)…";JsonObject? clip=null;string? error=null;
        bool shootout=goal.TryGetProperty("type",out var type)&&type.GetString() is "so_goal" or "so_miss";
        uint microSeed=(uint)System.Random.Shared.Next(1,int.MaxValue);
        try{clip=await JsThread.Run(()=>shootout?ShootoutReplay.Create(goal,data.GetProperty("players"),homeId,awayId):CareerReplayKernel.CreateOrMicro(microScript,script,stateText,eventText,homeId,awayId,microSeed));}catch(Exception e){error=e.Message;}
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||!IsInsideTree()||IsQueuedForDeletion()||request!=token||!GodotObject.IsInstanceValid(playback)||!playback.IsInsideTree()){done.TrySetResult(false);return;}
            foreach(Node child in playback.ReplayHost.GetChildren()){playback.ReplayHost.RemoveChild(child);child.QueueFree();}
            if(clip==null){playback.ReplayStatus.Text=error==null?"Недостаточно данных для повтора.":"Не удалось построить повтор: "+error;done.TrySetResult(false);return;}
            try{using var doc=JsonDocument.Parse(clip.ToJsonString());playback.ReplayHost.AddChild(new CareerGoalReplay(doc.RootElement.Clone(),goal.GetProperty("time").GetString()+" · "+goal.GetProperty("text").GetString(),shootout:shootout,kits:ClubKits(),number:ShirtNumber){Broadcast=shootout?null:ReplayBroadcast.ForGoal(goal,homeId,data.GetProperty("home"),data.GetProperty("away"),data.TryGetProperty("players",out var pl)?pl:default,ClubKits())});playback.ReplayStatus.Text="";
                var close=Button("Закрыть повтор");close.Name="QuickPlaybackReplayClose";playback.ReplayHost.AddChild(close);close.Pressed+=()=>{request++;foreach(Node child in playback.ReplayHost.GetChildren()){playback.ReplayHost.RemoveChild(child);child.QueueFree();}};done.TrySetResult(true);
            }catch(Exception e){playback.ReplayStatus.Text="Не удалось показать повтор: "+e.Message;done.TrySetResult(false);}
        }).CallDeferred();return await done.Task;
    }
    internal async Task SkipSmoke()
    {
        if(pending==null||!await pending)throw new Exception("Quick playback failed: "+status.Text);
        if(FindChild("CareerPeriodPlayback",true,false) is not CareerPeriodPlayback p)throw new Exception("Quick block missing");p.InitialQuickSmoke();
        if(FindChild("QuickPlaybackSkip",true,false) is not Button skip||FindChild("QuickPlaybackSkipConfirm",true,false) is not ConfirmationDialog confirm)throw new Exception("Quick skip confirmation missing");
        skip.EmitSignal(Godot.Button.SignalName.Pressed);if(!confirm.Visible||!IsInsideTree())throw new Exception("Quick skip did not ask for confirmation");
        confirm.EmitSignal(AcceptDialog.SignalName.Confirmed);
    }
    internal async Task Smoke()
    {
        if(pending==null||!await pending)throw new Exception("Quick playback failed: "+status.Text);
        int visited=0;
        while(FindChild("CareerPeriodPlayback",true,false) is CareerPeriodPlayback p){
            p.InitialQuickSmoke();
            if(p.FindChild("PeriodSave",true,false)!=null)throw new Exception("Unsaved quick playback offered a checkpoint");
            if(visited==0&&data.GetProperty("kind").GetString()=="match"&&p.RevealGoalForSmoke()){
                if(p.FindChild("PeriodGoalReplayButton",true,false) is not Button replay)throw new Exception("Revealed quick goal missing");replay.EmitSignal(Godot.Button.SignalName.Pressed);
                if(replayPending==null||!await replayPending)throw new Exception("Quick live replay failed");p.VerifyReplayPaused();
                if(p.FindChild("QuickPlaybackReplayClose",true,false) is not Button close)throw new Exception("Quick live replay close missing");close.EmitSignal(Godot.Button.SignalName.Pressed);
            }
            if(data.GetProperty("kind").GetString()=="so"&&p.RevealAttemptForSmoke()){
                if(p.FindChild("PeriodShootoutReplayButton",true,false) is not Button replay)throw new Exception("Revealed quick shootout attempt missing");replay.EmitSignal(Godot.Button.SignalName.Pressed);
                if(replayPending==null||!await replayPending||p.FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay clip)throw new Exception("Quick shootout replay failed");p.VerifyReplayPaused();clip.Smoke();
                if(p.FindChild("QuickPlaybackReplayClose",true,false) is not Button close)throw new Exception("Quick shootout replay close missing");close.EmitSignal(Godot.Button.SignalName.Pressed);
            }
            p.Smoke();visited++;if(p.FindChild("PeriodContinue",true,false) is not Button next)throw new Exception("Quick playback continue missing");next.EmitSignal(Godot.Button.SignalName.Pressed);
            if(!IsInsideTree()||IsQueuedForDeletion())break;
            if(pending==null||!await pending)throw new Exception("Quick next block failed: "+status.Text);
        }
        if(visited<1)throw new Exception("No quick playback blocks");
    }
}
