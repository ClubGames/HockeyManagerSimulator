using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Visualises a precomputed block. It is not an interactive live simulation.</summary>
internal partial class CareerPeriodPlayback : VBoxContainer
{
    private readonly JsonElement data;private readonly string home,away;private readonly RinkTimeline timeline;private readonly JsonElement[] events;private readonly bool shootout;
    private readonly int[] score=new int[2];private double clock,start,end,soClock,speed=4;private int index;private bool playing=true,finished;
    private readonly Queue<string> recent=new();private Label scoreLabel=null!,clockLabel=null!,feed=null!,soLabel=null!;private Button play=null!,continueButton=null!;private PeriodRink? rink;
    internal event Action? Completed;
    internal event Action<double>? CheckpointRequested;
    internal CareerPeriodPlayback(JsonElement data,string home,string away,double? position=null)
    {
        this.data=data;this.home=home;this.away=away;shootout=data.GetProperty("kind").GetString()=="so";
        start=data.GetProperty("start").GetDouble();end=data.GetProperty("end").GetDouble();clock=start;
        var before=data.GetProperty("before");score[0]=before[0].GetInt32();score[1]=before[1].GetInt32();events=data.GetProperty("events").EnumerateArray().Select(e=>e.Clone()).ToArray();
        if(position.HasValue){if(shootout)soClock=Math.Clamp(position.Value,0,Math.Max(0,events.Length-1));else clock=Math.Clamp(start+position.Value,start,end);playing=false;}timeline=new RinkTimeline(data.GetProperty("timeline"));
        Name="CareerPeriodPlayback";SizeFlagsHorizontal=SizeFlags.ExpandFill;
    }
    private static string S(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    public override void _Ready()
    {
        AddThemeConstantOverride("separation",8);scoreLabel=Label("",20,Ice,true);scoreLabel.Name="PeriodScore";AddChild(scoreLabel);
        clockLabel=Label("",12,Muted);clockLabel.Name="PeriodClock";AddChild(clockLabel);
        AddChild(Label(shootout?"Серия буллитов показывается по попыткам.":"Схематическая 2D-реконструкция по событиям, не запись движения игроков. Период уже рассчитан; управление доступно в перерыве.",11,Muted));
        if(!shootout){rink=new PeriodRink();rink.Name="PeriodRink";AddChild(rink);AddChild(Label("Голубой — хозяева · красный — гости · белая точка — шайба",11,Muted));}
        soLabel=Label("",12,Ice);soLabel.Name="ShootoutTally";AddChild(soLabel);
        feed=Label("",12,Text);feed.Name="PeriodFeed";AddChild(feed);
        var controls=new HFlowContainer();AddChild(controls);play=Button(playing?"Пауза":"Продолжить просмотр");play.Name="PeriodPlay";controls.AddChild(play);play.Pressed+=()=>{playing=!playing;play.Text=playing?"Пауза":"Продолжить просмотр";};
        foreach(var (value,title) in new[]{(1.0,"1×"),(2.0,"2×"),(4.0,"4×"),(8.0,"8×")}){var b=Button(title);b.Name="PeriodSpeed_"+value.ToString(System.Globalization.CultureInfo.InvariantCulture);controls.AddChild(b);b.Pressed+=()=>{speed=value;clockLabel.Text=ClockText();};}
        var save=Button("Сохранить позицию");save.Name="PeriodSave";controls.AddChild(save);save.Pressed+=()=>CheckpointRequested?.Invoke(shootout?soClock:Math.Max(0,clock-start));
        continueButton=Button("К перерыву / результату");continueButton.Name="PeriodContinue";continueButton.Disabled=true;AddChild(continueButton);continueButton.Pressed+=()=>Completed?.Invoke();
        Refresh();
    }
    private string ClockText()=>shootout?$"Буллиты · скорость {speed:0}×":$"Игровое время от начала отрезка: {(int)Math.Max(0,clock-start)/60:00}:{(int)Math.Max(0,clock-start)%60:00} · скорость {speed:0}×";
    private void Apply(JsonElement e)
    {
        if(e.TryGetProperty("score",out var s)&&s.ValueKind==JsonValueKind.Array&&s.GetArrayLength()==2){score[0]=s[0].GetInt32();score[1]=s[1].GetInt32();}
        if(shootout&&e.TryGetProperty("so",out var so)&&so.ValueKind==JsonValueKind.Array&&so.GetArrayLength()==2)soLabel.Text=$"Буллиты: {so[0].GetInt32()} : {so[1].GetInt32()}";
        string text=S(e,"text"),type=S(e,"type");if(text.Length>0&&(type is "goal" or "penalty" or "period_start" or "period_end" or "info" or "so_goal" or "so_miss" or "shot" or "miss"))
        {recent.Enqueue((S(e,"time").Length>0?S(e,"time")+"  ":"")+text);while(recent.Count>6)recent.Dequeue();}
    }
    private void Refresh()
    {
        if(shootout){int shown=Math.Min(events.Length,1+(int)soClock);while(index<shown)Apply(events[index++]);}
        else {while(index<events.Length&&events[index].GetProperty("sec").GetDouble()<=clock)Apply(events[index++]);rink?.SetFrame(timeline.Sample(clock));}
        scoreLabel.Text=$"{home}  {score[0]} : {score[1]}  {away}";clockLabel.Text=ClockText();feed.Text=string.Join("\n",recent);
        if((shootout?index>=events.Length:clock>=end)) {while(index<events.Length)Apply(events[index++]);scoreLabel.Text=$"{home}  {score[0]} : {score[1]}  {away}";feed.Text=string.Join("\n",recent);finished=true;playing=false;play.Disabled=true;continueButton.Disabled=false;}
    }
    public override void _Process(double delta)
    {
        if(!playing||finished)return;delta=Math.Clamp(delta,0,.25);
        if(shootout)soClock+=delta*speed/3;else clock=Math.Min(end,timeline.Advance(clock,delta,speed));
        Refresh();
    }
    internal static void ShootoutSmoke(Node parent)
    {
        using var json=JsonDocument.Parse("""{"kind":"so","start":3900,"end":3900,"before":[1,1],"timeline":[],"events":[{"type":"period_start","text":"Серия началась"},{"type":"so_goal","text":"Первый буллит забит","so":[1,0]},{"type":"so_miss","text":"Второй буллит мимо","so":[1,0]},{"type":"period_end","text":"Победа хозяев","score":[2,1],"so":[1,0]}]}""");
        var playback=new CareerPeriodPlayback(json.RootElement.Clone(),"Хозяева","Гости");parent.AddChild(playback);
        if(playback.index!=1||playback.score[0]!=1||playback.score[1]!=1||playback.feed.Text.Contains("Победа")||playback.soLabel.Text.Length!=0)throw new Exception("Shootout result disclosed early");
        playback.Smoke();if(playback.score[0]!=2||playback.score[1]!=1||!playback.soLabel.Text.Contains("1 : 0"))throw new Exception("Shootout presentation result differs");
        parent.RemoveChild(playback);playback.QueueFree();
    }
    internal void VerifyCheckpoint(double expected)
    {
        double current=shootout?soClock:clock-start;
        if(playing||Math.Abs(current-expected)>0.00001)throw new Exception("Period checkpoint was not restored paused");
    }
    internal void Smoke()
    {
        if(index<1||finished||continueButton.Disabled==false)throw new Exception("Playback initial state invalid");
        if(!playing)play.EmitSignal(Godot.Button.SignalName.Pressed);
        double beforeClock=clock;play.EmitSignal(Godot.Button.SignalName.Pressed);if(playing)throw new Exception("Period pause failed");_Process(.2);if(clock!=beforeClock)throw new Exception("Paused clock moved");
        play.EmitSignal(Godot.Button.SignalName.Pressed);if(!playing)throw new Exception("Period resume failed");
        if(FindChild("PeriodSpeed_8",true,false) is not Button fast)throw new Exception("Period speed missing");fast.EmitSignal(Godot.Button.SignalName.Pressed);if(speed!=8)throw new Exception("Period speed failed");
        if(!shootout&&rink?.HasFrame!=true)throw new Exception("Period rink frame missing");
        for(int i=0;i<30000&&!finished;i++)_Process(.25);
        if(!finished||continueButton.Disabled||index!=events.Length)throw new Exception("Period playback did not finish");
        var last=events.LastOrDefault(e=>e.TryGetProperty("score",out var s)&&s.ValueKind==JsonValueKind.Array&&s.GetArrayLength()==2);
        if(last.ValueKind==JsonValueKind.Object){var result=last.GetProperty("score");if(score[0]!=result[0].GetInt32()||score[1]!=result[1].GetInt32())throw new Exception("Playback final score differs");}
    }
}

internal partial class PeriodRink : Control
{
    private RinkTimeline.Frame? frame;
    internal bool HasFrame=>frame!=null;
    internal PeriodRink(){CustomMinimumSize=new Vector2(0,180);SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    internal void SetFrame(RinkTimeline.Frame? value){frame=value;QueueRedraw();}
    public override void _Draw()
    {
        float w=Math.Min(Size.X,Size.Y*2),h=w/2;if(w<1)return;var r=new Rect2((Size.X-w)/2,(Size.Y-h)/2,w,h);float scale=w/200;
        Vector2 P(double x,double y)=>r.Position+new Vector2((float)(x/100*w),(float)(y/100*h));
        DrawRect(r,Color.FromHtml("#0e1e32"));DrawRect(r,Color.FromHtml("#436280"),false,Math.Max(1,scale));
        foreach(var (x,col) in new[]{(13.3,"#963c4a"),(75.7,"#256d8f"),(100.0,"#963c4a"),(124.3,"#256d8f"),(186.7,"#963c4a")})DrawLine(P(x/2,2),P(x/2,98),Color.FromHtml(col),Math.Max(1,scale));
        foreach(var (x,y) in new[]{(33.3,26.7),(33.3,73.3),(166.7,26.7),(166.7,73.3),(100.0,50.0)})DrawArc(P(x/2,y),15*scale,0,Mathf.Tau,36,new Color(.55f,.65f,.75f,.45f),Math.Max(1,scale));
        foreach(int x in new[]{7,93})DrawArc(P(x,50),6*scale,0,Mathf.Tau,24,new Color(.4f,.8f,1,.45f),Math.Max(1,scale));
        if(frame==null)return;foreach(var t in frame.Skaters){var center=P(t.Pos.X,t.Pos.Y);var color=t.Side==0?Color.FromHtml("#38bdf8"):Color.FromHtml("#f87171");float radius=Math.Max(3,t.Goalie?3.4f*scale:2.8f*scale);DrawCircle(center,radius,color);if(t.Goalie)DrawArc(center,radius+1,0,Mathf.Tau,16,Colors.White,1);}
        DrawCircle(P(frame.Puck.X,frame.Puck.Y),Math.Max(2,1.6f*scale),Colors.White);
    }
}
