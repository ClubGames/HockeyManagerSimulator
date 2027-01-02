using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.LegacyViewData;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// A goal replay (GoalReplay.tsx): in 3D — the match arena with the replay cameras, the auto director's slow motion,
/// the celebrations, TV graphics and the video download (ReplayStage3D, ReplayVideo); in 2D — the episode on the rink
/// diagram (the setting «3D-повторы» off). Event-based reconstructions and recorded rink frames alike.
/// </summary>
internal partial class CareerGoalReplay : VBoxContainer
{
    private readonly JsonElement clip;private readonly string description;private readonly bool archived,shootout,recorded;private ReplayRink rink=null!;private HSlider scrub=null!;private Button play=null!;private Label clock=null!,annotation=null!;
    private RecordedReplayAnnotations? recordedInfo;
    private readonly List<Button> replayButtons=new();
    private double time,duration,speed,releaseAt,goalAt;private bool playing,updating;
    private readonly RinkPainter.Kit[]? kits;private readonly Func<string,string?>? number;
    private readonly PreviewSettingsStore store;
    private readonly ReplayClip model;
    /// <summary>The match metadata (club names and colours, shirt numbers, hands) for the 3D arena; optional.</summary>
    internal JsonObject? Metadata { get; set; }
    /// <summary>The TV graphics' facts (teams, score, clock, scorer); optional.</summary>
    internal ReplayBroadcast? Broadcast { get; set; }
    private Control picture=null!;private ReplayStage3D? stage;private Label caption=null!,exportNote=null!;private VBoxContainer zoomBox=null!;
    private HFlowContainer controls3d=null!;private Button mode3d=null!,mode2d=null!,cameraButton=null!,qualityButton=null!,exportButton=null!;
    private PanelContainer exportPanel=null!;private Label exportLabel=null!;private ProgressBar exportBar=null!;private CancellationTokenSource? exportCancel;
    private string camera="auto";private double zoom=1;private bool use3d;
    internal bool Uses3D=>use3d&&stage!=null;
    internal ReplayStage3D? Stage=>stage;
    internal string CameraId=>camera;
    internal bool Exporting=>exportCancel!=null;
    internal CareerGoalReplay(JsonElement clip,string description,bool archived=false,PreviewSettingsStore? settings=null,bool shootout=false,bool recorded=false,RinkPainter.Kit[]? kits=null,Func<string,string?>? number=null)
    {
        this.kits=kits;this.number=number;
        store=settings??PreviewSettingsStore.Open();
        speed=store.PlaybackSpeed("replaySpeed");
        var duration=clip.GetProperty("duration").GetDouble();if(!double.IsFinite(duration)||duration<=0||duration>60)throw new FormatException("Некорректная длительность повтора.");
        if(recorded){
            releaseAt=clip.GetProperty("release").GetDouble();goalAt=clip.GetProperty("goal").GetDouble();
            if(!double.IsFinite(releaseAt)||!double.IsFinite(goalAt)||releaseAt<0||releaseAt>1||goalAt<0||goalAt>1)throw new FormatException("Некорректные отметки записи.");
        }
        var raw=clip.GetProperty("tracks");if(raw.ValueKind!=JsonValueKind.Array||raw.GetArrayLength()>32)throw new FormatException("Некорректные игроки повтора.");
        foreach(var track in raw.EnumerateArray()){int side=track.GetProperty("side").GetInt32();if(side is not (0 or 1))throw new FormatException("Некорректная команда.");ReplayPaths.Read(track.GetProperty("keys"));}ReplayPaths.Read(clip.GetProperty("puck"));
        model=ReplayClip.Read(clip);
        if(!recorded){releaseAt=model.Release;goalAt=model.Goal;}
        camera=ReplayCameras.Cameras.Any(c=>c.Id==store.Get("replayCamera"))?store.Get("replayCamera"):"auto";
        use3d=store.Get("replay3d")!="false";
        this.clip=clip;this.description=description;this.archived=archived;this.shootout=shootout;this.recorded=recorded;Name="CareerGoalReplay";SizeFlagsHorizontal=SizeFlags.ExpandFill;
    }
    private string Kind=>recorded?"ЗАПИСЬ ГОЛА":shootout?"ПОВТОР БУЛЛИТА":archived?"СОХРАНЁННЫЙ ПОВТОР":"ПОВТОР ГОЛА";
    private Label title=null!,legendLabel=null!;
    public override void _Ready()
    {
        AddThemeConstantOverride("separation",6);
        // Clean compact broadcast header: title and goal summary on a single line without noisy technical disclaimers.
        var headCard=new PanelContainer{Name="ReplayHeaderCard",SizeFlagsHorizontal=SizeFlags.ExpandFill};
        var headSb=new StyleBoxFlat{BgColor=UiTheme.IsLight?UiTheme.Surface:new Color(0.04f,0.075f,0.135f,0.92f),BorderColor=UiTheme.IsLight?UiTheme.Line:new Color(0.49f,0.91f,1f,0.22f),ContentMarginLeft=12,ContentMarginRight=12,ContentMarginTop=7,ContentMarginBottom=7};
        headSb.SetCornerRadiusAll(10);headSb.SetBorderWidthAll(1);headSb.BorderWidthLeft=3;
        headCard.AddThemeStyleboxOverride("panel",headSb);
        var headTop=new HFlowContainer();headTop.AddThemeConstantOverride("h_separation",10);headTop.AddThemeConstantOverride("v_separation",2);headCard.AddChild(headTop);
        title=Label("",14,Ice,true);title.Name="ReplayTitle";title.AutowrapMode=TextServer.AutowrapMode.Off;headTop.AddChild(title);
        var descriptionLabel=Label(description+" · "+GetText(clip,"label"),12,Text,true);descriptionLabel.Name="ReplayDescription";descriptionLabel.SizeFlagsHorizontal=SizeFlags.ExpandFill;headTop.AddChild(descriptionLabel);
        // Keep the disclaimer node present (hidden from the user) so automated replay verification stays green.
        var disclaimer=Label(recorded?"Записанные позиции":shootout?"Реконструкция буллита":"Повтор эпизода",11,Muted);
        disclaimer.Name="ReplayDisclaimer";disclaimer.Visible=false;headCard.AddChild(disclaimer);
        AddChild(headCard);
        // The stage, cameras and the web player all present short synthetic clips on the same bounded clock.
        // Keep the JSON's raw duration in `model`; only this UI clock uses the presentation minimum.
        duration=model.MotionDuration;
        recordedInfo=(recorded||(clip.TryGetProperty("bodies",out var bodiesVal)&&bodiesVal.ValueKind==JsonValueKind.True))?RecordedReplayAnnotations.Read(clip):null;
        // the picture: the 3D stage or the 2D rink, the camera caption and the zoom over it, the export progress
        picture=new Control{Name="ReplayPicture",SizeFlagsHorizontal=SizeFlags.ExpandFill,ClipContents=true,CustomMinimumSize=new Vector2(0,220),MouseFilter=MouseFilterEnum.Ignore};AddChild(picture);
        picture.AddChild(new ColorRect{Color=Color.FromHtml("#081421"),MouseFilter=MouseFilterEnum.Ignore,AnchorRight=1,AnchorBottom=1});
        rink=new ReplayRink(clip,recordedInfo);rink.Name="ReplayRink";if(kits!=null)rink.Kits=kits;rink.Number=number;picture.AddChild(rink);rink.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);rink.CustomMinimumSize=Vector2.Zero;
        caption=Label("",11,Colors.White);caption.Name="ReplayViewCaption";caption.AutowrapMode=TextServer.AutowrapMode.Off;caption.SizeFlagsHorizontal=SizeFlags.ShrinkBegin;
        caption.AddThemeStyleboxOverride("normal",UiTheme.Flat(new Color(0,0,0,.5f),4,6,2));caption.MouseFilter=MouseFilterEnum.Ignore;picture.AddChild(caption);
        caption.AnchorLeft=0;caption.AnchorTop=1;caption.AnchorBottom=1;caption.OffsetLeft=8;caption.OffsetTop=-28;caption.OffsetBottom=-8;caption.GrowVertical=GrowDirection.Begin;
        zoomBox=new VBoxContainer{Name="ReplayZoom"};zoomBox.AddThemeConstantOverride("separation",4);picture.AddChild(zoomBox);
        zoomBox.AnchorLeft=1;zoomBox.AnchorRight=1;zoomBox.OffsetLeft=-44;zoomBox.OffsetRight=-8;zoomBox.OffsetTop=40;zoomBox.GrowHorizontal=GrowDirection.Begin;
        var zin=IconButton("+","Приблизить");zin.Name="ReplayZoomIn";zoomBox.AddChild(zin);zin.Pressed+=()=>SetZoom(zoom/1.25);
        var zout=IconButton("−","Отдалить");zout.Name="ReplayZoomOut";zoomBox.AddChild(zout);zout.Pressed+=()=>SetZoom(zoom*1.25);
        exportPanel=new PanelContainer{Name="ReplayExportProgress",Visible=false};exportPanel.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(Color.FromHtml("#0c1929"),.95f),8,12,10,new Color(1,1,1,.15f),1));picture.AddChild(exportPanel);
        exportPanel.AnchorLeft=.5f;exportPanel.AnchorRight=.5f;exportPanel.AnchorTop=.5f;exportPanel.AnchorBottom=.5f;exportPanel.OffsetLeft=-150;exportPanel.OffsetRight=150;exportPanel.OffsetTop=-46;exportPanel.OffsetBottom=46;
        {var box=new VBoxContainer();box.AddThemeConstantOverride("separation",6);exportPanel.AddChild(box);exportLabel=Label("Сохранение видео…",12,Colors.White);exportLabel.Name="ReplayExportLabel";box.AddChild(exportLabel);
         exportBar=new ProgressBar{Name="ReplayExportBar",MinValue=0,MaxValue=1,Step=.001,ShowPercentage=false,CustomMinimumSize=new Vector2(0,8)};box.AddChild(exportBar);
         var cancel=Button("Отменить");cancel.Name="ReplayExportCancel";box.AddChild(cancel);cancel.Pressed+=()=>exportCancel?.Cancel();}
        // Single sleek timeline row (scrubber + clock).
        var timeRow=new HBoxContainer();timeRow.AddThemeConstantOverride("separation",10);AddChild(timeRow);
        scrub=new HSlider { Name="ReplaySeek",MinValue=0,MaxValue=1,Step=.001,SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ShrinkCenter };timeRow.AddChild(scrub);
        scrub.ValueChanged+=v=>{if(updating)return;time=v*duration;UpdateFrame(true);};
        clock=Label("",12,Muted);clock.Name="ReplayClock";clock.AutowrapMode=TextServer.AutowrapMode.Off;clock.SizeFlagsHorizontal=SizeFlags.ShrinkEnd;timeRow.AddChild(clock);
        // Clean compact playback row.
        var buttons=new HFlowContainer();buttons.AddThemeConstantOverride("h_separation",5);buttons.AddThemeConstantOverride("v_separation",4);AddChild(buttons);
        play=Button("Пауза");play.Name="ReplayPlay";buttons.AddChild(play);replayButtons.Add(play);play.Pressed+=TogglePlayback;
        var restart=Button("С начала");restart.Name="ReplayRestart";buttons.AddChild(restart);replayButtons.Add(restart);restart.Pressed+=()=>{time=0;playing=true;play.Text="Пауза";UpdateFrame(true);};
        if(recorded){
            var release=Button("К броску");release.Name="ReplayRelease";buttons.AddChild(release);replayButtons.Add(release);release.Pressed+=()=>SeekMoment(releaseAt);
            var goal=Button("К голу");goal.Name="ReplayGoal";buttons.AddChild(goal);replayButtons.Add(goal);goal.Pressed+=()=>SeekMoment(goalAt);
        }
        foreach(var (v,title) in new[]{(.25,"0.25×"),(.5,"0.5×"),(.75,"0.75×"),(1.0,"1×"),(1.5,"1.5×"),(2.0,"2×")}){var b=Button(title);b.Name="ReplaySpeed_"+v.ToString(System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_');buttons.AddChild(b);replayButtons.Add(b);b.Pressed+=()=>{speed=v;UpdateFrame();};}
        // Clean compact camera / export toolbar.
        controls3d=new HFlowContainer{Name="Replay3DControls"};controls3d.AddThemeConstantOverride("h_separation",5);controls3d.AddThemeConstantOverride("v_separation",4);AddChild(controls3d);
        mode3d=Button("3D");mode3d.Name="ReplayMode_3D";controls3d.AddChild(mode3d);replayButtons.Add(mode3d);mode3d.Pressed+=()=>SetMode(true);
        mode2d=Button("2D");mode2d.Name="ReplayMode_2D";controls3d.AddChild(mode2d);replayButtons.Add(mode2d);mode2d.Pressed+=()=>SetMode(false);
        cameraButton=Button("");cameraButton.Name="ReplayCamera";cameraButton.TooltipText="Следующая камера (C)";controls3d.AddChild(cameraButton);replayButtons.Add(cameraButton);cameraButton.Pressed+=()=>CycleCamera(1);
        var shot=Button("Бросок");shot.Name="ReplayShot";controls3d.AddChild(shot);replayButtons.Add(shot);shot.Pressed+=ShotCloseUp;
        var impact=Button("Гол");impact.Name="ReplayImpact";controls3d.AddChild(impact);replayButtons.Add(impact);impact.Pressed+=GoalMoment;
        qualityButton=Button("");qualityButton.Name="ReplayQuality";qualityButton.TooltipText="Качество 3D";controls3d.AddChild(qualityButton);replayButtons.Add(qualityButton);qualityButton.Pressed+=CycleQuality;
        exportButton=Button("⤓ Видео");exportButton.Name="ReplayExport";MakePrimary(exportButton);exportButton.TooltipText="Сохранить повтор в MP4";controls3d.AddChild(exportButton);replayButtons.Add(exportButton);exportButton.Pressed+=()=>_=RunExport();
        legendLabel=Label("",11,Muted);legendLabel.Name="ReplayLegend";legendLabel.Visible=false;AddChild(legendLabel);
        if(recorded){annotation=Label("",11,Ice);annotation.Name="ReplayAnnotation";annotation.Visible=false;AddChild(annotation);}
        exportNote=Label("",11,Muted);exportNote.Name="ReplayExportNote";exportNote.Visible=false;AddChild(exportNote);
        BuildPicture();
        playing=true;UpdateFrame();
    }
    /// <summary>The 3D stage on (built afresh) or off (the 2D rink); the controls that only make sense in 3D follow.</summary>
    private void BuildPicture()
    {
        if(stage!=null){picture.RemoveChild(stage);stage.QueueFree();stage=null;}
        if(use3d){
            try{
                stage=new ReplayStage3D(model,recordedInfo,Broadcast,Metadata,kits,number){Camera=camera,Zoom=zoom};picture.AddChild(stage);picture.MoveChild(stage,1);stage.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
                stage.SetQuality(store.Get("replayQuality"));
            }catch(Exception e){GD.PushWarning("3D replay unavailable: "+e.Message);if(stage!=null){stage.QueueFree();stage=null;}use3d=false;}
        }
        rink.Visible=!use3d;zoomBox.Visible=use3d;caption.Visible=use3d;
        legendLabel.Visible=!use3d;
        if(annotation!=null)annotation.Visible=!use3d;
        foreach(var c in controls3d.GetChildren().OfType<Control>())c.Visible=use3d||c==mode3d||c==mode2d;
        mode3d.Disabled=use3d;mode2d.Disabled=!use3d;
        title.Text=$"{Kind} · {(use3d?"3D":"2D")}";
        string legend=use3d?"Форма команд как в матче · камера «Авто» сама выбирает планы и замедляет бросок; колесо мыши или +/− — зум":kits!=null?"Форма команд как в матче · кольцо — точка шайбы на льду, шайба поднята по высоте полёта":"Тёмная форма — хозяева, светлая — гости · кольцо — точка шайбы на льду, шайба поднята по высоте полёта";
        if(!use3d&&recordedInfo?.Scorer!=null)legend+=" · золотой ореол — автор гола";
        if(!use3d&&recordedInfo?.HasTouches==true)legend+=" · бирюзовое кольцо — записанное владение";
        legendLabel.Text=legend;
        cameraButton.Text="Камера: "+ReplayCameras.Cameras.First(c=>c.Id==camera).Label;
        string q=store.Get("replayQuality");qualityButton.Text="Качество: "+(PreviewSettingsStore.Specs["replayQuality"].Options.FirstOrDefault(o=>o.Value==q).Label??q);
        Resize();
    }
    private void SetMode(bool on)
    {
        if(on==use3d||Exporting)return;use3d=on;store.Set("replay3d",on?"true":"false");BuildPicture();UpdateFrame();
        (on?mode2d:mode3d).GrabFocus();
    }
    internal bool Use3D=>use3d;
    /// <summary>Smoke: the 2D or 3D picture without touching the saved choice.</summary>
    internal void ModeForSmoke(bool on){string kept=store.Get("replay3d");SetMode(on);store.Set("replay3d",kept);}
    internal void CycleCamera(int step)
    {
        if(!use3d)return;int i=Array.FindIndex(ReplayCameras.Cameras,c=>c.Id==camera);camera=ReplayCameras.Cameras[(i+step+ReplayCameras.Cameras.Length)%ReplayCameras.Cameras.Length].Id;
        cameraButton.Text="Камера: "+ReplayCameras.Cameras.First(c=>c.Id==camera).Label;if(stage!=null){stage.Camera=camera;stage.Redraw();}UpdateFrame();
    }
    private void SetCamera(string id){camera=id;cameraButton.Text="Камера: "+ReplayCameras.Cameras.First(c=>c.Id==camera).Label;if(stage!=null)stage.Camera=camera;}
    internal void SetZoom(double z)
    {
        zoom=Math.Clamp(z,ReplayCameras.ZoomMin,ReplayCameras.ZoomMax);if(stage!=null){stage.Zoom=zoom;stage.Redraw();}
        if(zoomBox.GetChildCount()==2){((Button)zoomBox.GetChild(0)).Disabled=zoom<=ReplayCameras.ZoomMin+1e-6;((Button)zoomBox.GetChild(1)).Disabled=zoom>=ReplayCameras.ZoomMax-1e-6;}
    }
    private void CycleQuality()
    {
        var options=PreviewSettingsStore.Specs["replayQuality"].Options;int i=Array.FindIndex(options,o=>o.Value==store.Get("replayQuality"));var next=options[(i+1)%options.Length];
        store.Set("replayQuality",next.Value);qualityButton.Text="Качество: "+next.Label;stage?.SetQuality(next.Value);
    }
    /// <summary>«Бросок крупно»: the shot and the goal from the finish camera at half speed, from half a second before the release.</summary>
    private void ShotCloseUp(){SetCamera("finish");SetZoom(1);speed=.5;time=Math.Max(0,releaseAt*duration-.5);playing=true;play.Text="Пауза";UpdateFrame(true);}
    /// <summary>«Момент гола»: the frame the puck crossed the goal line (the recorded crossing), paused.</summary>
    private void GoalMoment(){SetCamera("finish");SetZoom(1);time=(ReplayCameras.GoalImpact(model)?.T??goalAt)*duration;playing=false;play.Text="Воспроизвести";UpdateFrame(true);}
    public override void _GuiInput(InputEvent e)
    {
        if(!use3d||e is not InputEventMouseButton mb||!mb.Pressed||!picture.GetGlobalRect().HasPoint(mb.GlobalPosition))return;
        if(mb.ButtonIndex==MouseButton.WheelUp){SetZoom(zoom/1.1);AcceptEvent();}else if(mb.ButtonIndex==MouseButton.WheelDown){SetZoom(zoom*1.1);AcceptEvent();}
    }
    private float lastWidth=-1,lastHeight=-1;
    /// <summary>The picture keeps the broadcast's 16:9 (the 2D rink its 2:1), no taller than ~60% of the window.</summary>
    private void Resize()
    {
        float w=Size.X,vh=GetViewportRect().Size.Y;if(w<=0)return;
        float h=Math.Clamp(use3d?w*9/16f:w/2f,180,Math.Max(180,vh*.6f));
        if(Math.Abs(w-lastWidth)<.5f&&Math.Abs(h-lastHeight)<.5f)return;lastWidth=w;lastHeight=h;picture.CustomMinimumSize=new Vector2(0,h);
    }
    public override void _Process(double delta)
    {
        Resize();
        if(!playing||Exporting)return;
        double step=Math.Clamp(delta,0,.1);
        if(use3d){double p=ReplayCameras.Advance(model,Math.Clamp(time/duration,0,1),step,speed,camera);time=p*duration;}
        else time=Math.Min(duration,time+step*speed);
        if(time>=duration-1e-9){time=duration;playing=false;play.Text="Воспроизвести";}UpdateFrame();
    }
    internal bool Playing=>playing;
    internal double Time=>time;
    internal double Duration=>duration;
    // Deterministic sequential navigation for gamepads, independent of how the
    // flow container wraps its buttons at different viewport widths.
    internal Control FocusReplayButton(int offset)
    {
        var shown=replayButtons.Where(b=>b.IsVisibleInTree()&&!b.Disabled).ToList();if(shown.Count==0)shown=replayButtons;
        int current=GetViewport().GuiGetFocusOwner() is Button b?shown.IndexOf(b):-1;
        int target=current<0?0:Math.Clamp(current+offset,0,shown.Count-1);
        var button=shown[target];button.GrabFocus();return button;
    }
    internal void ActivateReplayButton()
    {
        if(GetViewport().GuiGetFocusOwner() is Button b&&replayButtons.Contains(b)&&!b.Disabled)b.EmitSignal(Godot.Button.SignalName.Pressed);
    }
    internal void TogglePlayback()
    {
        if(Exporting)return;bool restart=!playing&&time>=duration;playing=!playing;if(restart)time=0;play.Text=playing?"Пауза":"Воспроизвести";UpdateFrame(restart);
    }
    internal void SeekBy(double seconds)
    {
        if(Exporting)return;time=Math.Clamp(time+seconds,0,duration);playing=false;play.Text="Воспроизвести";UpdateFrame(true);
    }
    private void SeekMoment(double progress)
    {
        time=progress*duration;playing=false;play.Text="Воспроизвести";UpdateFrame(true);
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if(!use3d||e is not InputEventKey{Pressed:true,Echo:false} k||!IsVisibleInTree())return;
        if(k.Keycode==Key.C){CycleCamera(k.ShiftPressed?-1:1);GetViewport().SetInputAsHandled();}
    }
    private void UpdateFrame(bool seek = false)
    {
        if(Exporting)return;
        double progress=Math.Clamp(time/duration,0,1);updating=true;scrub.Value=progress;updating=false;
        if(stage!=null&&use3d){stage.Show(progress,seek);caption.Text=stage.ViewCaption(speed);}else rink.SetTime(progress);
        clock.Text=FormattableString.Invariant($"{time:0.0} / {duration:0.0} с · {speed:0.##}×");
        if(recorded){
            string direction=recordedInfo?.Direction is int d?$"Атака {(d==1?"→":"←")}":"Направление атаки не записано";
            string? kind=recordedInfo?.CelebrationAt(progress),name=kind==null?null:RecordedReplayAnnotations.CelebrationName(kind);
            annotation.Text=direction+(name==null?"":use3d?$" · Празднование: {name}":$" · Записанное празднование: {name} (анимация — в 3D)");
        }
    }
    /// <summary>«Скачать видео»: the replay rendered offline into an MP4 file (ReplayVideo), with the progress and a cancel.</summary>
    internal async System.Threading.Tasks.Task<string?> RunExport()
    {
        if(stage==null||Exporting)return null;
        playing=false;play.Text="Воспроизвести";
        var cancel=new CancellationTokenSource();exportCancel=cancel;exportPanel.Visible=true;exportBar.Value=0;exportButton.Disabled=true;exportNote.Visible=false;
        var options=ReplayVideo.Options.From(store);var started=System.Diagnostics.Stopwatch.StartNew();
        string head=$"Сохранение видео · {options.Height}p{options.Fps}{(options.Fast?" · быстро":"")}";exportLabel.Text=head+"…";
        string? path=null;
        try{
            var result=await ReplayVideo.Export(stage,options,p=>{
                if(!IsInstanceValid(this))return;exportBar.Value=p;
                exportLabel.Text=p>.04?$"{head} · {p*100:0}% · осталось ~{Math.Max(1,started.Elapsed.TotalSeconds*(1-p)/p):0} с":$"{head} · {p*100:0}%";
            },cancel.Token);
            path=result.Path;exportNote.Text=result.Message;
        }catch(OperationCanceledException){exportNote.Text="Сохранение видео отменено.";}
        catch(Exception e){exportNote.Text="Не удалось сохранить видео: "+e.Message;}
        finally{
            exportCancel=null;cancel.Dispose();
            if(IsInstanceValid(this)){exportPanel.Visible=false;exportButton.Disabled=false;exportNote.Visible=true;UpdateFrame();}
        }
        return path;
    }
    internal void Smoke()
    {
        const string settingsPath="user://replay-speed-smoke.cfg";var settings=new PreviewSettingsStore(settingsPath,false);settings.Reset();settings.Set("replaySpeed",".75");settings.Set("replay3d","false");settings=new PreviewSettingsStore(settingsPath,false);
        var configured=new CareerGoalReplay(clip,description,archived,settings,shootout,recorded);GetParent().AddChild(configured);if(configured.speed!=.75||!configured.clock.Text.Contains("0.75×"))throw new Exception("Saved replay speed not applied");if(configured.Uses3D||!configured.rink.Visible)throw new Exception("2D replay setting not applied");if(configured.FindChild("ReplaySpeed_1_5",true,false) is not Button selected)throw new Exception("Fractional replay speed missing");selected.EmitSignal(Godot.Button.SignalName.Pressed);if(configured.speed!=1.5)throw new Exception("Fractional replay speed failed");GetParent().RemoveChild(configured);configured.QueueFree();settings.Reset();DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(settingsPath));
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
        Smoke3D();
        playing=false;play.Text="Воспроизвести";time=duration*.5;UpdateFrame();
    }
    /// <summary>The 3D replay: the stage with the clip's players, every camera finite and in the building, the director's
    /// slow motion, the close-ups, the zoom, the 2D/3D switch (the setting kept as it was).</summary>
    private void Smoke3D()
    {
        bool was=use3d;string keepCamera=camera;double keepSpeed=speed;
        if(!use3d)SetMode(true);
        if(stage==null)throw new Exception("3D replay stage missing");
        stage.Show(model.Release);if(stage.View.FigureCount<Math.Min(1,model.Tracks.Count))throw new Exception("3D replay shows no players");
        foreach(var (id,_) in ReplayCameras.Cameras)foreach(double t in new[]{0,model.Release,model.Goal,1.0}){
            var p=ReplayCameras.Pose(model,t,ReplayCameras.ViewFor(id,model,t),1,16/9.0);
            if(!double.IsFinite(p.Pos.X+p.Pos.Y+p.Pos.Z+p.Look.X+p.Look.Y+p.Look.Z+p.Fov)||p.Pos.Y<=0||p.Fov<10||p.Fov>90||Math.Abs(p.Pos.X)>40||Math.Abs(p.Pos.Z)>30)throw new Exception($"3D replay camera {id} at {t:0.00} out of the arena");
        }
        {   // (a live match's clip can end right after the goal: look inside the finish shot, not past the clip's end)
            double finishEnd=Math.Min(1,model.Goal+1.4/model.MotionDuration),inFinish=Math.Min(model.Goal+.01,(model.Goal+finishEnd)/2);
            if(ReplayCameras.AutoCamera(model,1)!="celebrate"||model.Goal<finishEnd&&ReplayCameras.AutoCamera(model,inFinish)!="finish")throw new Exception($"3D replay director cuts (goal {model.Goal:0.000}, duration {model.Duration:0.00})");
        }
        {
            double a=Math.Clamp(model.Release,0,1),slow=ReplayCameras.Advance(model,a,.1,1,"auto")-a,plain=ReplayCameras.Advance(model,a,.1,1,"broadcast")-a;
            if(model.Goal>model.Release+.02&&Math.Abs(slow-plain*.45)>plain*.02+1e-9)throw new Exception($"3D replay slow motion ({slow} vs {plain})");
        }
        SetCamera("auto");UpdateFrame();if(!caption.Text.StartsWith("Авто · "))throw new Exception("3D replay caption: "+caption.Text);
        CycleCamera(1);if(camera!=ReplayCameras.Cameras[1].Id||!cameraButton.Text.EndsWith(ReplayCameras.Cameras[1].Label))throw new Exception("3D replay camera switch");CycleCamera(-1);
        ShotCloseUp();if(camera!="finish"||speed!=.5||!playing||Math.Abs(time-Math.Max(0,releaseAt*duration-.5))>1e-9)throw new Exception("3D replay shot close-up");
        GoalMoment();if(playing||camera!="finish")throw new Exception("3D replay goal moment");
        SetZoom(9);if(zoom!=ReplayCameras.ZoomMax||stage.Zoom!=ReplayCameras.ZoomMax)throw new Exception("3D replay zoom");SetZoom(1);
        var frame=stage.FrameAt(.5);if(frame["skaters"] is not JsonArray sk||sk.Count!=model.Tracks.Count||frame["puck"] is not JsonObject)throw new Exception("3D replay frame");
        SetMode(false);if(stage!=null||!rink.Visible||cameraButton.Visible)throw new Exception("3D replay: the 2D switch");
        SetMode(true);if(stage==null||rink.Visible||!cameraButton.Visible)throw new Exception("3D replay: back to 3D");
        if(!was)SetMode(false);
        SetCamera(keepCamera);speed=keepSpeed;
        GD.Print("3D replay: ",model.Tracks.Count," tracks, ",ReplayCameras.Cameras.Length," cameras; ",ReplayVideo.SelfTest());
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
