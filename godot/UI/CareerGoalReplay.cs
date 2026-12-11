using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.LegacyViewData;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>2D playback of event-based reconstructions or explicitly labelled PlayRink recordings; not 3D gameplay.</summary>
internal partial class CareerGoalReplay : VBoxContainer
{
    private readonly JsonElement clip;private readonly string description;private readonly bool archived,shootout,recorded;private ReplayRink rink=null!;private HSlider scrub=null!;private Button play=null!;private Label clock=null!,annotation=null!;
    private RecordedReplayAnnotations? recordedInfo;
    private readonly List<Button> replayButtons=new();
    private double time,duration,speed,releaseAt,goalAt;private bool playing,updating;
    private readonly RinkPainter.Kit[]? kits;private readonly Func<string,string?>? number;
    internal CareerGoalReplay(JsonElement clip,string description,bool archived=false,PreviewSettingsStore? settings=null,bool shootout=false,bool recorded=false,RinkPainter.Kit[]? kits=null,Func<string,string?>? number=null)
    {
        this.kits=kits;this.number=number;
        speed=(settings??PreviewSettingsStore.Open()).PlaybackSpeed("replaySpeed");
        var duration=clip.GetProperty("duration").GetDouble();if(!double.IsFinite(duration)||duration<=0||duration>60)throw new FormatException("Некорректная длительность повтора.");
        if(recorded){
            releaseAt=clip.GetProperty("release").GetDouble();goalAt=clip.GetProperty("goal").GetDouble();
            if(!double.IsFinite(releaseAt)||!double.IsFinite(goalAt)||releaseAt<0||releaseAt>1||goalAt<0||goalAt>1)throw new FormatException("Некорректные отметки записи.");
        }
        var raw=clip.GetProperty("tracks");if(raw.ValueKind!=JsonValueKind.Array||raw.GetArrayLength()>32)throw new FormatException("Некорректные игроки повтора.");
        foreach(var track in raw.EnumerateArray()){int side=track.GetProperty("side").GetInt32();if(side is not (0 or 1))throw new FormatException("Некорректная команда.");ReplayPaths.Read(track.GetProperty("keys"));}ReplayPaths.Read(clip.GetProperty("puck"));
        this.clip=clip;this.description=description;this.archived=archived;this.shootout=shootout;this.recorded=recorded;Name="CareerGoalReplay";SizeFlagsHorizontal=SizeFlags.ExpandFill;
    }
    public override void _Ready()
    {
        AddThemeConstantOverride("separation",8);AddChild(Label(recorded?"ЗАПИСЬ ГОЛА · 2D":shootout?"ПОВТОР БУЛЛИТА · 2D":archived?"СОХРАНЁННЫЙ ПОВТОР · 2D":"ПОВТОР ГОЛА · 2D",16,Ice,true));
        var descriptionLabel=Label(description+" · "+GetText(clip,"label"),12,Text);descriptionLabel.Name="ReplayDescription";AddChild(descriptionLabel);
        var disclaimer=Label(recorded?"Записанные позиции сыгранного матча, с интерполяцией между кадрами. Показаны игроки на льду в момент гола; вне записанного для игрока пути его крайняя позиция повторяется. Высота шайбы показана подъёмом диска над кольцом на льду; анимаций игроков в 2D нет.":shootout?"Условная реконструкция: в событии нет записи траектории. Путь шайбы не воспроизводит указанную в тексте причину незабитого броска — сейв, промах или штангу.":"Схематическая реконструкция по событию. Движение игроков не является записью реального матча; 3D пока недоступно.",11,Muted);disclaimer.Name="ReplayDisclaimer";AddChild(disclaimer);
        duration=clip.GetProperty("duration").GetDouble();if(!double.IsFinite(duration)||duration<=0||duration>60)throw new FormatException("Некорректная длительность повтора.");
        recordedInfo=recorded?RecordedReplayAnnotations.Read(clip):null;
        rink=new ReplayRink(clip,recordedInfo);rink.Name="ReplayRink";if(kits!=null)rink.Kits=kits;rink.Number=number;AddChild(rink);
        string legend="Тёмная форма — хозяева, светлая — гости · кольцо — точка шайбы на льду, шайба поднята по высоте полёта";
        if(kits!=null)legend="Форма команд как в матче · кольцо — точка шайбы на льду, шайба поднята по высоте полёта";
        if(recordedInfo?.Scorer!=null)legend+=" · золотой ореол — автор гола";
        if(recordedInfo?.HasTouches==true)legend+=" · бирюзовое кольцо — записанное владение";
        var legendLabel=Label(legend,11,Muted);legendLabel.Name="ReplayLegend";AddChild(legendLabel);
        if(recorded){annotation=Label("",11,Ice);annotation.Name="ReplayAnnotation";AddChild(annotation);}
        clock=Label("",12,Muted);clock.Name="ReplayClock";AddChild(clock);
        scrub=new HSlider { Name="ReplaySeek",MinValue=0,MaxValue=1,Step=.001,SizeFlagsHorizontal=SizeFlags.ExpandFill };AddChild(scrub);
        scrub.ValueChanged+=v=>{if(updating)return;time=v*duration;UpdateFrame();};
        var buttons=new HFlowContainer();AddChild(buttons);play=Button("Пауза");play.Name="ReplayPlay";buttons.AddChild(play);replayButtons.Add(play);play.Pressed+=TogglePlayback;
        var restart=Button("С начала");restart.Name="ReplayRestart";buttons.AddChild(restart);replayButtons.Add(restart);restart.Pressed+=()=>{time=0;playing=true;play.Text="Пауза";UpdateFrame();};
        if(recorded){
            var release=Button("К броску");release.Name="ReplayRelease";buttons.AddChild(release);replayButtons.Add(release);release.Pressed+=()=>SeekMoment(releaseAt);
            var goal=Button("К голу");goal.Name="ReplayGoal";buttons.AddChild(goal);replayButtons.Add(goal);goal.Pressed+=()=>SeekMoment(goalAt);
        }
        foreach(var (v,title) in new[]{(.25,"0.25×"),(.5,"0.5×"),(.75,"0.75×"),(1.0,"1×"),(1.5,"1.5×"),(2.0,"2×")}){var b=Button(title);b.Name="ReplaySpeed_"+v.ToString(System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_');buttons.AddChild(b);replayButtons.Add(b);b.Pressed+=()=>{speed=v;UpdateFrame();};}
        playing=true;UpdateFrame();
    }
    public override void _Process(double delta)
    {
        if(!playing)return;time=Math.Min(duration,time+Math.Clamp(delta,0,.1)*speed);if(time>=duration){playing=false;play.Text="Воспроизвести";}UpdateFrame();
    }
    internal bool Playing=>playing;
    internal double Time=>time;
    internal double Duration=>duration;
    // Deterministic sequential navigation for gamepads, independent of how the
    // flow container wraps its buttons at different viewport widths.
    internal Control FocusReplayButton(int offset)
    {
        int current=GetViewport().GuiGetFocusOwner() is Button b?replayButtons.IndexOf(b):-1;
        int target=current<0?0:Math.Clamp(current+offset,0,replayButtons.Count-1);
        var button=replayButtons[target];button.GrabFocus();return button;
    }
    internal void ActivateReplayButton()
    {
        if(GetViewport().GuiGetFocusOwner() is Button b&&replayButtons.Contains(b)&&!b.Disabled)b.EmitSignal(Godot.Button.SignalName.Pressed);
    }
    internal void TogglePlayback()
    {
        playing=!playing;if(playing&&time>=duration)time=0;play.Text=playing?"Пауза":"Воспроизвести";UpdateFrame();
    }
    internal void SeekBy(double seconds)
    {
        time=Math.Clamp(time+seconds,0,duration);playing=false;play.Text="Воспроизвести";UpdateFrame();
    }
    private void SeekMoment(double progress)
    {
        time=progress*duration;playing=false;play.Text="Воспроизвести";UpdateFrame();
    }
    private void UpdateFrame()
    {
        double progress=Math.Clamp(time/duration,0,1);rink.SetTime(progress);updating=true;scrub.Value=progress;updating=false;clock.Text=FormattableString.Invariant($"{time:0.0} / {duration:0.0} с · {speed:0.##}×");
        if(recorded){
            string direction=recordedInfo?.Direction is int d?$"Атака {(d==1?"→":"←")}":"Направление атаки не записано";
            string? kind=recordedInfo?.CelebrationAt(progress),name=kind==null?null:RecordedReplayAnnotations.CelebrationName(kind);
            annotation.Text=direction+(name==null?"":$" · Записанное празднование: {name} (без анимации)");
        }
    }
    internal void Smoke()
    {
        const string settingsPath="user://replay-speed-smoke.cfg";var settings=new PreviewSettingsStore(settingsPath,false);settings.Reset();settings.Set("replaySpeed",".75");settings=new PreviewSettingsStore(settingsPath,false);
        var configured=new CareerGoalReplay(clip,description,archived,settings,shootout,recorded);GetParent().AddChild(configured);if(configured.speed!=.75||!configured.clock.Text.Contains("0.75×"))throw new Exception("Saved replay speed not applied");if(configured.FindChild("ReplaySpeed_1_5",true,false) is not Button selected)throw new Exception("Fractional replay speed missing");selected.EmitSignal(Godot.Button.SignalName.Pressed);if(configured.speed!=1.5)throw new Exception("Fractional replay speed failed");GetParent().RemoveChild(configured);configured.QueueFree();settings.Reset();DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(settingsPath));
        if(rink.TrackCount<1||!playing)throw new Exception("Replay did not start");play.EmitSignal(Godot.Button.SignalName.Pressed);if(playing)throw new Exception("Replay pause failed");
        scrub.Value=.5;if(Math.Abs(time-duration*.5)>.02)throw new Exception("Replay seek failed");
        if(FindChild("ReplayRestart",true,false) is not Button restart)throw new Exception("Replay restart missing");restart.EmitSignal(Godot.Button.SignalName.Pressed);if(!playing||time!=0)throw new Exception("Replay restart failed");
        if(recorded){
            if(FindChild("ReplayRelease",true,false) is not Button release||FindChild("ReplayGoal",true,false) is not Button goal)throw new Exception("Recorded goal markers missing");
            release.EmitSignal(Godot.Button.SignalName.Pressed);if(playing||Math.Abs(time-releaseAt*duration)>1e-9)throw new Exception("Release seek failed");
            goal.EmitSignal(Godot.Button.SignalName.Pressed);if(playing||Math.Abs(time-goalAt*duration)>1e-9)throw new Exception("Goal seek failed");
            restart.EmitSignal(Godot.Button.SignalName.Pressed);
        }
        if(FindChild("ReplaySpeed_2",true,false) is not Button fast)throw new Exception("Replay speed missing");fast.EmitSignal(Godot.Button.SignalName.Pressed);if(speed!=2)throw new Exception("Replay speed failed");
        playing=false;play.Text="Воспроизвести";time=duration*.5;UpdateFrame();
    }
}

internal partial class ReplayRink : Control
{
    private sealed record Track(string Id,int Side,bool Goalie,IReadOnlyList<ReplayPaths.Key> Keys);
    private readonly List<Track> tracks=new();private readonly IReadOnlyList<ReplayPaths.Key> puck;private readonly RecordedReplayAnnotations? annotations;private double time;
    internal int TrackCount=>tracks.Count;
    internal ReplayRink(JsonElement clip,RecordedReplayAnnotations? annotations=null)
    {
        this.annotations=annotations;
        var raw=clip.GetProperty("tracks");if(raw.ValueKind!=JsonValueKind.Array||raw.GetArrayLength()>32)throw new FormatException("Некорректные игроки повтора.");
        foreach(var e in raw.EnumerateArray()){int side=e.GetProperty("side").GetInt32();if(side is not (0 or 1))throw new FormatException("Некорректная команда.");tracks.Add(new Track(GetText(e,"id"),side,Bool(e,"goalie"),ReplayPaths.Read(e.GetProperty("keys"))));}
        puck=ReplayPaths.Read(clip.GetProperty("puck"));CustomMinimumSize=new Vector2(0,180);SizeFlagsHorizontal=SizeFlags.ExpandFill;
    }
    internal void SetTime(double t){time=t;QueueRedraw();}
    /// <summary>Club kits and shirt numbers when the caller knows them; otherwise the default home/away kits.</summary>
    internal RinkPainter.Kit[] Kits{get;set;}={RinkPainter.DefaultHome,RinkPainter.DefaultAway};
    internal Func<string,string?>? Number{get;set;}
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),Color.FromHtml("#0a1828"));
        var r=RinkPainter.Fit(Size,4);if(r.Size.X<8)return;
        RinkPainter.Markings(this,r);
        string? carrier=annotations?.CarrierAt(time);
        foreach(var t in tracks){
            var v=ReplayPaths.Sample(t.Keys,time);var next=ReplayPaths.Sample(t.Keys,Math.Min(1,time+.012));
            var heading=new Vector2((float)(next.X-v.X),(float)(next.Y-v.Y)/2);
            bool scorer=t.Id==annotations?.Scorer&&t.Side==annotations?.Attacking;
            RinkPainter.Skater(this,r,v.X,v.Y,Kits[t.Side==1?1:0],t.Side,t.Goalie,Number?.Invoke(t.Id),t.Id==carrier,false,0,heading.LengthSquared()>.000025f?heading:null,scorer?Color.FromHtml("#fbbf24"):null);
        }
        var point=ReplayPaths.Sample(puck,time);RinkPainter.Puck(this,r,point.X,point.Y,point.H);
    }
}
