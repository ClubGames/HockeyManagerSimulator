using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Unsaved experimental top-down presentation of the original PlayRink shootout.</summary>
internal partial class InteractiveShootout : Control
{
    private readonly InteractiveShootoutKernel game;
    private readonly JsonObject metadata;
    private readonly int userSide;
    private JsonObject state;
    private readonly InteractiveInput input = new();
    private readonly InteractiveReplayBuffer replay = new();
    private PlayControls controls = null!;
    private Rink3DView rink3d = null!;
    private Button viewButton = null!;
    private bool view3d;
    private LiveShootoutRink rink = null!;
    private ShootoutTouch touch = null!;
    private Label score = null!, status = null!, detail = null!;
    private MarginContainer hudMargin = null!; private VBoxContainer hudBody = null!; private HBoxContainer hudRow = null!, hudIndicators = null!; private bool cleanOn;
    private bool cleanScreen = InteractivePeriod.CleanByDefault;
    /// <summary>The clean screen of the series (as in the match): while a shot runs only the ice, the scorebug and (touch) the pads with the pause corner.</summary>
    internal bool CleanScreen { get => cleanScreen; set { cleanScreen = value; ApplyClean(); } }
    private void ApplyClean()
    {
        if (hudMargin == null || rink == null || state == null) return;
        bool on = cleanScreen && Live;
        var tally = state["shootout"]?["so"] as JsonArray; var live = state["shootout"]?["live"];
            string roundLbl=live?["round"] is JsonNode rn?(rn.GetValue<int>()>3?$"ДОП. Р{rn}":$"РАУНД {rn}/3"):"";
            rink.SetScorebug(on ? Str(metadata["home"]?["short"], "ХОЗ") : null, Str(metadata["away"]?["short"], "ГОС"), tally?[0]?.GetValue<int>() ?? 0, tally?[1]?.GetValue<int>() ?? 0, "БУЛЛИТЫ", roundLbl);
        touch.SetPauseShown(on && touch.Visible);
        if (on == cleanOn) return;
        cleanOn = on;
        hudRow.Visible = !on; status.Visible = !on; detail.Visible = !on; hudIndicators.Visible = !on;
        foreach (string key in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" }) hudMargin.AddThemeConstantOverride(key, on ? 0 : 8);
        hudBody.AddThemeConstantOverride("separation", on ? 0 : 4);
    }
    private Button pause = null!, touchToggle = null!, replayButton = null!;
    private HSlider replaySeek = null!;
    private HBoxContainer replayNav = null!;
    private Button replayPrev = null!, replayNext = null!;
    private Label replayCount = null!;
    private int replayIndex;
    private AcceptDialog help = null!;
    private RichTextLabel helpText = null!;
    private ConfirmationDialog exitConfirm = null!, restartConfirm = null!;
    private Label charge = null!, attemptsLabel = null!, resultDetails = null!;
    private ScrollContainer resultScroll = null!;
    private Button restart = null!;
    private bool resultShown;
    private double connectionCheck;
    private double accumulator;
    private bool paused, failed, replaying, pausedBeforeReplay, replayPlaying, updatingSeek;
    private double replayTime;
    // The last clip time actually sent to the 3D view.  Keeping it separate from replayTime lets a
    // paused redraw use Drive(0), while a seek can reconstruct the bounded pre-roll instead of
    // inheriting springs from the previous attempt.
    private double replayRenderedTime = double.NaN;
    private int replayRenderedIndex = -1;
    private const string ControlsHint="WASD · Shift рывок · пробел/ЛКМ бросок · L финт · геймпад: стики · золото: ваш игрок";
    internal event Action? Closed;
    internal event Action? RestartRequested;
    internal InteractiveShootout(InteractiveShootoutKernel game, JsonObject metadata, JsonObject state, int userSide)
    { this.game=game; this.metadata=metadata; this.state=state; this.userSide=userSide; Name="InteractiveShootout"; }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bg=Background();AddChild(bg);bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var margin=new MarginContainer();AddChild(margin);margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach(string s in new[]{"margin_left","margin_right","margin_top","margin_bottom"})margin.AddThemeConstantOverride(s,8);
        var body=new VBoxContainer();body.AddThemeConstantOverride("separation",4);margin.AddChild(body);
        var row=new HBoxContainer();row.AddThemeConstantOverride("separation",6);body.AddChild(row);hudMargin=margin;hudBody=body;hudRow=row;
        var back=IconButton("back","Выход");back.Name="InteractiveBack";back.FocusMode=FocusModeEnum.None;row.AddChild(back);back.Pressed+=RequestExit;
        score=Label("",16,Colors.White,true);score.Name="InteractiveScore";score.HorizontalAlignment=HorizontalAlignment.Center;score.VerticalAlignment=VerticalAlignment.Center;score.SizeFlagsHorizontal=SizeFlags.ExpandFill;score.ClipText=true;score.AutowrapMode=TextServer.AutowrapMode.Off;
        var scoreCard=new PanelContainer{Name="InteractiveScoreboard",SizeFlagsHorizontal=SizeFlags.ExpandFill};scoreCard.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(UiTheme.Surface,.94f),UiTheme.Radius,10,3,new Color(1,1,1,.06f),1));scoreCard.AddChild(score);row.AddChild(scoreCard);
        pause=Button("Пауза");pause.Name="InteractivePause";pause.FocusMode=FocusModeEnum.None;row.AddChild(pause);pause.Pressed+=PauseControl;
        touchToggle=IconButton("touch","Сенсор");touchToggle.Name="InteractiveTouchToggle";touchToggle.FocusMode=FocusModeEnum.None;row.AddChild(touchToggle);touchToggle.Pressed+=()=>SetTouchVisible(!touch.Visible);
        status=Label("",13,Text);status.Name="InteractiveStatus";if(UiTheme.Semibold!=null)status.AddThemeFontOverride("font",UiTheme.Semibold);status.AutowrapMode=TextServer.AutowrapMode.Off;status.ClipText=true;body.AddChild(status);
        detail=Label(ControlsHint,11,Muted);detail.AutowrapMode=TextServer.AutowrapMode.Off;detail.ClipText=true;body.AddChild(detail);
        var indicators=new HBoxContainer();body.AddChild(indicators);hudIndicators=indicators;
        attemptsLabel=Label("",11,Muted);attemptsLabel.Name="InteractiveAttempts";attemptsLabel.ClipText=true;attemptsLabel.AutowrapMode=TextServer.AutowrapMode.Off;indicators.AddChild(attemptsLabel);
        charge=Label("",11,Ice);charge.Name="InteractiveCharge";charge.SizeFlagsHorizontal=SizeFlags.ShrinkEnd;indicators.AddChild(charge);
        replayButton=Button("▶ Повтор");replayButton.Name="InteractiveReplay";replayButton.FocusMode=FocusModeEnum.None;replayButton.Disabled=true;indicators.AddChild(replayButton);replayButton.Pressed+=ToggleReplay;
        viewButton=IconButton("cube","3D","3D");viewButton.Name="InteractiveView3D";viewButton.FocusMode=FocusModeEnum.None;viewButton.TooltipText="Переключить 2D/3D (настройка «Матч в 3D»)";indicators.AddChild(viewButton);viewButton.Pressed+=ToggleView;
        var helpButton=IconButton("help","Справка");helpButton.Name="InteractiveHelp";helpButton.FocusMode=FocusModeEnum.None;indicators.AddChild(helpButton);
        string helpCopy="Ваша попытка: двигайтесь к воротам. Зажмите и отпустите бросок; направление движения влияет на прицел. Финт — отдельная кнопка. В попытке соперника управляемого игрока нет.\n\n"+ControlReference.HelpText(true)+"\n\nСиние — хозяева (Х), красные — гости (Г). Золотое кольцо — ваш игрок, чёрная точка — шайба, полоска у игрока — направление, голубое кольцо — владелец шайбы. Жёлтая метка на воротах показывает исходный прицел до ошибки броска (не гарантию гола); в 2D высота не показана. ● — гол, ○ — незабитая попытка. Повтор показывает записанные кадры недавних попыток, только в памяти; старые удаляются при достижении лимита. Повтор: R или крестовина вниз — открыть; пробел/A — пауза, стрелки или крестовина влево/вправо — перемотка, вверх/вниз — выбор попытки, Esc/Start/B — закрыть. F1 или Back открывает эту справку, крестовина прокручивает её. После закрытия справки игра остаётся на паузе. После завершения N или Y предлагает новую серию с подтверждением; Esc или B возвращает к выбору команд. Стрелки вверх/вниз или LB/RB прокручивают список попыток. Серия не сохраняется.";
        helpCopy+="\n\nКлавиши и кнопки геймпада переназначаются в настройках: Управление → Клавиатура или Геймпад.";
        help=new AcceptDialog{Name="InteractiveHelpDialog",Title="Управление буллитами",OkButtonText="Закрыть"};AddChild(help);
        helpText=new RichTextLabel{Name="InteractiveHelpText",Text=helpCopy,ScrollActive=true,FitContent=false,CustomMinimumSize=new Vector2(0,120),FocusMode=FocusModeEnum.All};
        helpText.AddThemeFontSizeOverride("normal_font_size",13);helpText.AddThemeColorOverride("default_color",Text);help.AddChild(helpText);
        help.WindowInput+=HandleHelpGamepad;GamepadUiBridge.MarkExplicit(help);
        helpButton.Pressed+=OpenHelp;
        exitConfirm=new ConfirmationDialog{Name="InteractiveExitConfirm",Title="Выйти из серии?",OkButtonText="Выйти",CancelButtonText="Отмена",DialogText="Серия не сохраняется. Выйти и потерять текущий результат? После отмены игра останется на паузе."};AddChild(exitConfirm);exitConfirm.Confirmed+=()=>Closed?.Invoke();
        exitConfirm.WindowInput+=e=>HandleDialogGamepad(exitConfirm,e);GamepadUiBridge.MarkExplicit(exitConfirm);
        restartConfirm=new ConfirmationDialog{Name="InteractiveRestartConfirm",Title="Начать новую серию?",OkButtonText="Начать заново",CancelButtonText="Отмена",DialogText="Текущий результат и записи попыток не сохранятся. Начать заново с теми же клубами и настройками?"};AddChild(restartConfirm);restartConfirm.Confirmed+=ConfirmRestart;
        restartConfirm.WindowInput+=e=>HandleDialogGamepad(restartConfirm,e);GamepadUiBridge.MarkExplicit(restartConfirm);
        rink=new LiveShootoutRink{ Name="InteractiveRink",CustomMinimumSize=new Vector2(0,80) };
        var rinkStack=new Control{Name="InteractiveRinkStack",SizeFlagsVertical=SizeFlags.ExpandFill,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,80),ClipContents=true};body.AddChild(rinkStack);
        rink3d=new Rink3DView{Visible=false};rinkStack.AddChild(rink3d);rink3d.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);rink3d.SetMetadata(metadata);
        rinkStack.AddChild(rink);rink.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);rink.SetMetadata(metadata);
        replayNav=new HBoxContainer{Name="InteractiveReplayNavigation",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(replayNav);
        replayPrev=Button("◀");replayPrev.Name="InteractiveReplayPrevious";replayPrev.FocusMode=FocusModeEnum.None;replayNav.AddChild(replayPrev);replayPrev.Pressed+=()=>SelectReplay(replayIndex-1);
        replayCount=Label("",11,Ice);replayCount.Name="InteractiveReplayCount";replayCount.SizeFlagsHorizontal=SizeFlags.ShrinkCenter;replayNav.AddChild(replayCount);
        replaySeek=new HSlider{Name="InteractiveReplaySeek",MinValue=0,MaxValue=1,Step=.001,SizeFlagsHorizontal=SizeFlags.ExpandFill,FocusMode=FocusModeEnum.None};replayNav.AddChild(replaySeek);
        replayNext=Button("▶");replayNext.Name="InteractiveReplayNext";replayNext.FocusMode=FocusModeEnum.None;replayNav.AddChild(replayNext);replayNext.Pressed+=()=>SelectReplay(replayIndex+1);
        replaySeek.ValueChanged+=value=>{if(!replaying||updatingSeek)return;var frames=SelectedReplay.Frames;replayTime=frames[0].Time+(frames[^1].Time-frames[0].Time)*value;ShowReplayFrame(true);};
        var settings=PreviewSettingsStore.Open();
        // transparent pads over the lower part of the ice
        touch=new ShootoutTouch{ Name="InteractiveTouch",MouseFilter=MouseFilterEnum.Ignore };rinkStack.AddChild(touch);ShootoutTouch.DockBottom(touch);
        controls=new PlayControls(input,touch){ShootoutOnly=true,Pick=PickRink,OverRink=screenAt=>rinkStack.GetGlobalRect().HasPoint(screenAt)};controls.Command+=c=>{if(c=="pause")PauseControl();};
        resultScroll=new ScrollContainer{Name="InteractiveResultScroll",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,72),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};body.AddChild(resultScroll);
        resultDetails=Label("",12,Text);resultDetails.Name="InteractiveResultDetails";resultScroll.AddChild(resultDetails);
        restart=Button("Новая серия · N / Y");restart.Name="InteractiveRestart";MakePrimary(restart);restart.CustomMinimumSize=new Vector2(0,34);restart.Visible=false;restart.FocusMode=FocusModeEnum.None;body.AddChild(restart);restart.Pressed+=RequestRestart;
        touch.SetLefty(settings.Get("touchLefty")=="true");touch.SetSkillEnabled(settings.Get("touchSkill")=="true");touch.SetSimple(settings.Get("touchSimple")=="true");touch.ApplySettings(settings,110);
        ApplyViewSettings(settings);
        SetMeta(GameAudio.MatchScope,true);GameAudio.EnterMatch(this);
        SetTouchVisible(settings.Get("playTouch")=="on" || (settings.Get("playTouch")=="auto" && OS.HasFeature("mobile")));
        foreach(var ghost in new Button[]{back,touchToggle,viewButton,helpButton})MakeGhost(ghost);
        GetWindow().FocusExited+=FocusLost; UpdateState();
    }
    public override void _ExitTree() { GetWindow().FocusExited-=FocusLost; }
    private void FocusLost() { if(replaying)EndReplay();if(!paused && !Ended) TogglePause(); else ClearInput(); }
    private bool Ended => state["ended"]?.GetValue<bool>() == true;
    private void ClearInput()=>controls.Clear();
    private void SetTouchVisible(bool visible)
    {
        // Changing layout releases active contacts instead of leaving a stuck action.
        ClearInput();touch.Visible=visible;rink.MinimapTop=visible;touchToggle.TooltipText=visible?"Сенсор ✓":"Сенсор";touchToggle.AddThemeColorOverride("icon_normal_color",visible?Ice:Text);
    }
    private void GamepadDisconnected()
    {
        controls.Disconnect();
    }
    private bool ModalOpen => help.Visible || exitConfirm.Visible || restartConfirm.Visible;
    private void HandleHelpGamepad(InputEvent e)
    {
        if(e is not InputEventJoypadButton nav||!nav.Pressed)return;
        if(nav.ButtonIndex is JoyButton.B or JoyButton.A)help.Hide();
        else if(nav.ButtonIndex is JoyButton.DpadUp or JoyButton.DpadDown){var bar=helpText.GetVScrollBar();bar.Value+=Math.Max(40,bar.Page/3)*(nav.ButtonIndex==JoyButton.DpadUp?-1:1);}
        else return;
        help.SetInputAsHandled();GetViewport()?.SetInputAsHandled();
    }
    private void TogglePause()
    {
        if(Ended||failed||ModalOpen)return;paused=!paused;accumulator=0;ClearInput();pause.Text=paused?"Продолжить":"Пауза";UpdateState();
    }
    private void OpenHelp()
    {
        if(ModalOpen)return;
        if(replaying)EndReplay();if(!paused&&!Ended&&!failed)TogglePause();
        helpText.GetVScrollBar().Value=0;
        help.PopupCentered(new Vector2I((int)Math.Min(600,Math.Max(260,Size.X-32)),(int)Math.Min(520,Math.Max(220,Size.Y-32))));
        helpText.GrabFocus();
    }
    private void RequestExit()
    {
        if(ModalOpen)return;
        if(Ended||failed){Closed?.Invoke();return;}
        if(replaying)EndReplay();if(!paused)TogglePause();
        exitConfirm.PopupCentered(new Vector2I((int)Math.Min(500,Math.Max(260,Size.X-32)),(int)Math.Min(240,Math.Max(160,Size.Y-32))));
    }
    private void RequestRestart()
    {
        if(!Ended||failed||replaying||restart.Disabled||ModalOpen)return;
        restartConfirm.PopupCentered(new Vector2I((int)Math.Min(500,Math.Max(260,Size.X-32)),(int)Math.Min(240,Math.Max(160,Size.Y-32))));
        restartConfirm.GetOkButton().GrabFocus();
    }
    private void ConfirmRestart()
    {
        if(!Ended||failed||replaying||restart.Disabled)return;
        restart.Disabled=true;RestartRequested?.Invoke();
    }
    private void ScrollResults(int direction)
    {
        var bar=resultScroll.GetVScrollBar();
        bar.Value+=direction*Math.Max(40,bar.Page*2/3);
    }
    private void PauseControl()
    {
        if(!replaying){TogglePause();return;}
        var frames=SelectedReplay.Frames;
        bool restart=!replayPlaying&&replayTime>=frames[^1].Time;
        if(restart)replayTime=frames[0].Time;
        replayPlaying=!replayPlaying;pause.Text=replayPlaying?"Пауза повтора":"Играть повтор";ShowReplayFrame(restart);
    }
    private void ToggleReplay()
    {
        if(ModalOpen)return;
        if(replaying){EndReplay();return;}
        if(replay.Frames.Count<2)return;
        pausedBeforeReplay=paused;paused=true;replaying=true;replayPlaying=true;accumulator=0;ClearInput();pause.Disabled=false;pause.Text="Пауза повтора";replayButton.Text="Закрыть повтор";replayNav.Visible=true;if(Ended)restart.Disabled=true;
        replayRenderedTime=double.NaN;replayRenderedIndex=-1;
        SelectReplay(replay.History.Count-1);ApplyClean();
    }
    private void EndReplay()
    {
        if(!replaying)return;replaying=false;replayPlaying=false;replayNav.Visible=false;paused=pausedBeforeReplay;accumulator=0;ClearInput();pause.Disabled=Ended||failed;if(Ended&&!failed)restart.Disabled=false;
        // A recorded attempt is not a second live simulation.  Leave driven mode before restoring the
        // current live frame, otherwise the next live frame would smooth from the replay's last pose.
        rink3d.Driven=false;rink3d.ClockUsec=null;rink3d.ResetMotion();rink3d.ReplayGoal(-1,-1,null);
        replayRenderedTime=double.NaN;replayRenderedIndex=-1;
        pause.Text=paused?"Продолжить":"Пауза";replayButton.Text="▶ Повтор";detail.Text=ControlsHint;UpdateState();
    }
    private InteractiveReplayBuffer.Recording SelectedReplay => replay.History[replayIndex];
    private void SelectReplay(int index)
    {
        if(!replaying||index<0||index>=replay.History.Count)return;
        replayIndex=index;replayTime=SelectedReplay.Frames[0].Time;
        replayPrev.Disabled=index==0;replayNext.Disabled=index==replay.History.Count-1;replayCount.Text=$"{index+1}/{replay.History.Count}";ShowReplayFrame(true);
    }
    private void SeekReplay(double seconds)
    {
        var frames=SelectedReplay.Frames;replayTime=Math.Clamp(replayTime+seconds,frames[0].Time,frames[^1].Time);ShowReplayFrame(true);
    }
    private void ResetReplayMotion()
    {
        // Driven mode is what stops Rink3DView._Process from integrating a second, wall-clock animation.
        // ResetMotion also clears the coaches, officials, puck trail and the figures' gait/fight springs.
        rink3d.Driven=true;rink3d.CelebrateCamera=false;rink3d.ResetMotion();rink3d.ReplayGoal(-1,-1,null);
        replayRenderedTime=double.NaN;replayRenderedIndex=-1;
    }
    private void RenderReplayFrame(InteractiveReplayBuffer.Recording selected,double at,double step)
    {
        var frames=selected.Frames;int lo=0,hi=frames.Count-1;
        while(hi-lo>1){int mid=(lo+hi)/2;if(frames[mid].Time<=at)lo=mid;else hi=mid;}
        if(at>=frames[hi].Time)lo=hi;
        var frame=frames[lo].Frame;
        rink.SetFrame(frame);
        if(view3d)
        {
            // The recorded tau is absolute match time.  Use the same offset and absolute clock as
            // InteractiveShow, and pass the actual frame step to Drive (zero while paused).
            rink3d.ClockUsec=1_000_000UL+(ulong)Math.Round(Math.Max(0,at)*1e6);
            rink3d.SetFrame(frame,null,at);rink3d.Drive(Math.Max(0,step));
        }
    }
    private void ShowReplayFrame(bool seek = false)
    {
        if(!replaying||replay.History.Count==0)return;
        var selected=SelectedReplay;var frames=selected.Frames;
        double previous=replayRenderedTime;
        bool changed=replayRenderedIndex!=replayIndex||!double.IsFinite(previous);
        bool reset=seek||changed||replayTime<previous-1e-9||(double.IsFinite(previous)&&replayTime-previous>.25);
        if(reset)
        {
            ResetReplayMotion();
            // Rebuild the last 0.6 s at a fixed rate.  Besides avoiding a stale gait, this makes a
            // small forward scrub deterministic just like a backwards seek or a restart.
            double start=Math.Max(frames[0].Time,replayTime-.6);
            int count=Math.Max(1,(int)Math.Ceiling((replayTime-start)*60-1e-8));
            for(int i=0;i<=count;i++)
            {
                double at=start+(replayTime-start)*i/count;
                RenderReplayFrame(selected,at,i==0?0:(replayTime-start)/count);
            }
        }
        else
        {
            double step=double.IsFinite(previous)?Math.Max(0,replayTime-previous):0;
            RenderReplayFrame(selected,replayTime,step);
        }
        replayRenderedTime=replayTime;replayRenderedIndex=replayIndex;
        double duration=frames[^1].Time-frames[0].Time;
        updatingSeek=true;replaySeek.Value=duration>0?(replayTime-frames[0].Time)/duration:0;updatingSeek=false;
        status.Text=FormattableString.Invariant($"Повтор · {replayTime-frames[0].Time:0.0} / {duration:0.0} с · реальное движение")+(selected.Truncated?" · начало обрезано":"");
        var attempt=selected.Attempt;int side=attempt?["side"]?.GetValue<int>()??0;
        detail.Text=$"Раунд {attempt?["round"]} · {(side==0?"хозяева":"гости")} · {PlayerName(Str(attempt?["shooter"]))} · {(attempt?["goal"]?.GetValue<bool>()==true?"гол":"не забит")} · запись в памяти";
    }
    internal bool View3D => view3d;
    private int PadToward() => view3d && rink3d != null && rink3d.Visible ? rink3d.ScreenTurn : 0;
    private void ApplyViewSettings(PreviewSettingsStore settings)
    {
        rink3d.CameraMode = settings.Get("matchCamera");
        rink3d.Zoom = double.TryParse(settings.Get("matchZoom"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double zoom) ? zoom : 1;
        rink.Minimap = settings.Get("matchMinimap") == "true";
        SetView3D(settings.Get("matchView") == "3d");
    }
    /// <summary>The guarded switch (see InteractivePeriod for the same reasoning): a 3D failure falls back to 2D.</summary>
    private void SetView3D(bool on)
    {
        if (on)
        {
            try
            {
                view3d = true;
                rink3d.Visible = true;
                rink.Overlay3D = true;
                viewButton.Text = "2D";
                viewButton.AddThemeColorOverride("icon_normal_color", Ice);
                if (state != null) PushFrame3D();
                return;
            }
            catch (Exception e)
            {
                GD.PushWarning("3D view off: " + e.Message);
                SessionTrail.Mark("3D view off: " + e.Message);
            }
        }
        Disable3DView();
    }
    private void Disable3DView()
    {
        view3d = false;
        rink3d.Visible = false;
        rink.Overlay3D = false;
        viewButton.Text = "3D";
        viewButton.AddThemeColorOverride("icon_normal_color", Text);
    }
    private void ToggleView()
    {
        SetView3D(!view3d);
        PreviewSettingsStore.Open().Set("matchView", view3d ? "3d" : "2d");
    }
    private void PushFrame3D()
    {
        int liveSide = state?["shootout"]?["live"]?["side"]?.GetValue<int>() ?? userSide;
        rink3d.Attack = liveSide == 1 ? -1 : 1;
        if (replaying) { if (replay.History.Count > 0) ShowReplayFrame(true); return; }
        double? matchTime = state?["tau"] is JsonValue tau && tau.TryGetValue<double>(out double t) ? t : null;
        rink3d.SetFrame(state?["frame"] as JsonObject, state?["aim"] as JsonObject, matchTime);
    }
    public override void _Process(double delta)
    {
        controls.Tick(delta);
        if(replaying){var frames=SelectedReplay.Frames;if(replayPlaying)replayTime=Math.Min(frames[^1].Time,replayTime+Math.Clamp(delta,0,.1));ShowReplayFrame();if(replayPlaying&&replayTime>=frames[^1].Time){replayPlaying=false;pause.Text="Играть повтор";}return;}
        if(paused||failed||Ended)return;
        connectionCheck+=Math.Max(0,delta);
        if(connectionCheck>=.5){connectionCheck=0;if(controls.Device>=0&&!Input.GetConnectedJoypads().Contains(controls.Device))GamepadDisconnected();}
        // Avoid a spiral after stalls: simulation slows instead of skipping physics or input edges.
        accumulator=Math.Min(accumulator+Math.Clamp(delta,0,.1),.1);
        int count=0;
        input.ScreenToward=PadToward();
        try {
            while(accumulator>=1.0/60 && count++<4 && !Ended){accumulator-=1.0/60;state=game.Tick(input.NextPad());GameAudio.Instance?.MatchEvents(state,userSide);if(replay.Observe(state))replayButton.Disabled=replay.Frames.Count<2;}
            if(count>0 || Ended)UpdateState();
        } catch(Exception e) { failed=true;ClearInput();pause.Disabled=true;status.Text="Ошибка движка: "+e.Message; }
    }
    private static string Str(JsonNode? n,string fallback="") => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : fallback;
    private string PlayerName(string id) => Str(metadata["players"]?[id]?["name"],id);
    private int shownAttempts=-1;
    private void UpdateState()
    {
        rink.SetFrame(state["frame"] as JsonObject,state["aim"] as JsonObject);
        if(view3d)PushFrame3D();
        string home=Str(metadata["home"]?["short"],"Хозяева"),away=Str(metadata["away"]?["short"],"Гости");
        var tally=state["shootout"]?["so"] as JsonArray;
        int h=tally?[0]?.GetValue<int>()??0,a=tally?[1]?.GetValue<int>()??0;
        score.Text=$"Х {home}  {h} : {a}  {away} Г";
        var live=state["shootout"]?["live"];
        string bTitle=live?["round"] is JsonNode rnb?(rnb.GetValue<int>()>3?$"БУЛЛИТЫ · ДОП. Р{rnb}":$"БУЛЛИТЫ · Р{rnb}/3"):"БУЛЛИТЫ";
        rink3d.SetScoreboard(h,a,bTitle);
        var attempts=state["attempts"] as JsonArray;
        string last="";
        if(attempts is { Count: > 0 }) {var x=attempts[^1]!;last=$" · {PlayerName(Str(x["shooter"]))}: {(x["goal"]?.GetValue<bool>()==true?"гол":"не забит")}";}
        int seen=attempts?.Count??0;
        if(shownAttempts>=0&&seen>shownAttempts&&!replaying&&attempts![^1] is JsonNode done){bool scored=done["goal"]?.GetValue<bool>()==true;int side=done["side"]?.GetValue<int>()??0;
            rink.Flash(scored?"ГОЛ!":"НЕ ЗАБИТ",$"{PlayerName(Str(done["shooter"]))} · {h}:{a}",scored?(rink.KitFor(side).Jersey.Luminance>.85f?rink.KitFor(side).Trim:rink.KitFor(side).Jersey):Color.FromHtml("#93a4bc"),1.6);
            if(scored)rink3d.Goal(side);}
        shownAttempts=seen;
        string player=Str(live?["shooter"]);
        int liveSide=live?["side"]?.GetValue<int>()??-1;
        string phase=Ended?(h==a?"Серия завершена без победителя":$"Победитель: {(h>a?home:away)} ({(h>a?"хозяева":"гости")})"):paused?"Пауза":player.Length>0?$"Раунд {live!["round"]} · {(liveSide==userSide?"ваш":"соперник")} {(liveSide==0?"→":"←")} · {PlayerName(player)}":"Подготовка попытки";
        status.Text=phase+last;
        {var hud=state["hud"];string ctx=Str(hud?["context"]);controls.Situation(ctx.Length>0?ctx:null,Str(hud?["labels"]?["shoot"]),null,Str(hud?["labels"]?["deke"]),false,false,false,false);}
        string move=Str(state["hud"]?["move"]);detail.Text=move.Length>0?$"Действие: {move} · ? — управление":ControlsHint;
        var mine=new List<string>();var theirs=new List<string>();
        if(attempts!=null)foreach(var attempt in attempts){if(attempt==null)continue;int side=attempt["side"]?.GetValue<int>()??0;bool goal=attempt["goal"]?.GetValue<bool>()==true;(side==0?mine:theirs).Add(goal?"●":"○");}
        attemptsLabel.Text=$"Х {home}: {string.Join(" ",mine)}     Г {away}: {string.Join(" ",theirs)}";
        double power=state["hud"]?["power"]?.GetValue<double>()??0;charge.Text=power>.01?$"Замах {Math.Round(power*100):0}%":"";
        ApplyClean();
        if(Ended){pause.Disabled=true;detail.Text="R/↓ повтор · N/Y заново · Esc/B выход · ↑/↓, LB/RB список";ClearInput();
            if(!resultShown){
                resultShown=true;touch.Visible=false;touchToggle.Disabled=true;resultScroll.Visible=true;restart.Visible=true;
                var lines=new List<string>();if(attempts!=null)foreach(var x in attempts){if(x==null)continue;int side=x["side"]?.GetValue<int>()??0;string who=PlayerName(Str(x["shooter"]));string result=x["goal"]?.GetValue<bool>()==true?"ГОЛ":"не забит";lines.Add($"Раунд {x["round"]} · {(side==0?"хозяева":"гости")} {(side==0?home:away)} · {who} — {result}");}
                resultDetails.Text=lines.Count==0?"Нет попыток.":string.Join("\n",lines);
            }
        }
    }
    public override void _Input(InputEvent e)
    {
        if(help.Visible){HandleHelpGamepad(e);return;}
        if(restartConfirm.Visible)
        {
            HandleDialogGamepad(restartConfirm,e);
            if(e is InputEventKey keyCancel&&!keyCancel.Echo&&keyCancel.Pressed&&(keyCancel.Keycode==Key.Escape||keyCancel.PhysicalKeycode==Key.Escape))restartConfirm.Hide();
            GetViewport()?.SetInputAsHandled();return;
        }
        if(exitConfirm.Visible)
        {
            HandleDialogGamepad(exitConfirm,e);
            if(e is InputEventKey keyCancel&&!keyCancel.Echo&&keyCancel.Pressed&&(keyCancel.Keycode==Key.Escape||keyCancel.PhysicalKeycode==Key.Escape))exitConfirm.Hide();
            GetViewport()?.SetInputAsHandled();return;
        }
        if(e is InputEventKey key && !key.Echo)
        {
            Key k=key.PhysicalKeycode!=Key.None ? key.PhysicalKeycode : key.Keycode;
            if(k==Key.F1&&key.Pressed){OpenHelp();GetViewport().SetInputAsHandled();return;}
            if(KeyBindings.Is("replay",k)&&key.Pressed){ToggleReplay();GetViewport().SetInputAsHandled();return;}
            if((Ended||failed)&&!replaying&&key.Pressed)
            {
                if(Ended&&k==Key.N){RequestRestart();GetViewport().SetInputAsHandled();return;}
                if(k==Key.Escape){GetViewport()?.SetInputAsHandled();RequestExit();return;}
                if(Ended&&k is Key.Up or Key.Down){ScrollResults(k==Key.Up?-1:1);GetViewport().SetInputAsHandled();return;}
            }
            if((k==Key.Escape||KeyBindings.Is("pause",k)) && key.Pressed){if(replaying)EndReplay();else TogglePause();GetViewport().SetInputAsHandled();return;}
            if(replaying && key.Pressed && (k is Key.Space or Key.Left or Key.Right or Key.Up or Key.Down))
            {
                if(k==Key.Space)PauseControl();else if(k is Key.Up or Key.Down)SelectReplay(replayIndex+(k==Key.Up?-1:1));else SeekReplay(k==Key.Left?-2:2);
                GetViewport().SetInputAsHandled();return;
            }
            if(controls.KeyInput(k,key.Pressed,Live)){GetViewport().SetInputAsHandled();return;}
        }
        if(e is InputEventJoypadMotion trigger&&controls.TriggerEdge(trigger) is InputEventJoypadButton edge)e=edge;
        if(e is InputEventJoypadButton button)
        {
            if(button.ButtonIndex==JoyButton.Back&&button.Pressed&&controls.FromDevice(button.Device)){OpenHelp();GetViewport().SetInputAsHandled();return;}
            if(button.ButtonIndex==JoyButton.Start && button.Pressed && controls.FromDevice(button.Device))
            {if(replaying)EndReplay();else TogglePause();GetViewport().SetInputAsHandled();return;}
            if(button.Pressed&&controls.FromDevice(button.Device))
            {
                if(replaying)
                {
                    bool handled=true;
                    if(button.ButtonIndex==JoyButton.A)PauseControl();
                    else if(button.ButtonIndex==JoyButton.B)EndReplay();
                    else if(button.ButtonIndex is JoyButton.DpadUp or JoyButton.DpadDown)SelectReplay(replayIndex+(button.ButtonIndex==JoyButton.DpadUp?-1:1));
                    else if(button.ButtonIndex is JoyButton.DpadLeft or JoyButton.DpadRight)SeekReplay(button.ButtonIndex==JoyButton.DpadLeft?-2:2);
                    else handled=false;
                    if(handled){GetViewport().SetInputAsHandled();return;}
                }
                if(button.ButtonIndex==JoyButton.DpadDown){ToggleReplay();GetViewport().SetInputAsHandled();return;}
                if((Ended||failed)&&!replaying)
                {
                    if(Ended&&button.ButtonIndex==JoyButton.Y){RequestRestart();GetViewport().SetInputAsHandled();return;}
                    if(button.ButtonIndex==JoyButton.B){GetViewport()?.SetInputAsHandled();RequestExit();return;}
                    if(Ended&&button.ButtonIndex is JoyButton.LeftShoulder or JoyButton.RightShoulder){ScrollResults(button.ButtonIndex==JoyButton.LeftShoulder?-1:1);GetViewport().SetInputAsHandled();return;}
                }
            }
            if(controls.PadButton(button.ButtonIndex,button.Device,button.Pressed,Live))GetViewport().SetInputAsHandled();
            return;
        }
        if(e is InputEventMouseButton click){if(controls.MouseButtonInput(click,Live))GetViewport().SetInputAsHandled();return;}
        if(e is InputEventMouseMotion hover){controls.MouseMotion(hover);return;}
        if(!Live)return;
        if(e is InputEventJoypadMotion motion){if(controls.Stick(motion.Axis,motion.AxisValue,motion.Device))GetViewport().SetInputAsHandled();return;}
        if(e is InputEventScreenTouch screen&&touch.Visible)
        {
            if(screen.Pressed?controls.TouchPress(screen.Index,screen.Position):controls.Fingers.ContainsKey(screen.Index)){if(!screen.Pressed)controls.TouchRelease(screen.Index,screen.Position);GetViewport().SetInputAsHandled();}
        }
        else if(e is InputEventScreenDrag drag&&touch.Visible&&controls.Fingers.ContainsKey(drag.Index)){controls.TouchMove(drag.Index,drag.Position);GetViewport().SetInputAsHandled();}
    }
    private bool Live=>!replaying&&!paused&&!failed&&!Ended;
    /// <summary>The mouse's point on the rink (3D raycast when 3D view is on, else 2D rink fit).</summary>
    private Vector2? PickRink(Vector2 global)
    {
        if (view3d && rink3d != null && rink3d.Visible) return rink3d.PickPercent(global);
        var local=rink.GetGlobalTransformWithCanvas().AffineInverse()*global;var r=RinkPainter.Fit(rink.Size,4);
        if(r.Size.X<8)return null;
        float x=(local.X-r.Position.X)/r.Size.X*100,y=(local.Y-r.Position.Y)/r.Size.Y*100;
        if(x<-2||x>102||y<-2||y>102)return null;
        return new Vector2(Math.Clamp(x,0,100),Math.Clamp(y,0,100));
    }
    internal void PrepareForSmoke() { touch.SetSkillEnabled(true);SetTouchVisible(true); }
    internal bool LayoutForCapture()
    {
        if(!paused)TogglePause();
        var bounds=GetViewport().GetVisibleRect();
        var controls=new List<Control>{score,status,detail,attemptsLabel,charge,rink,touch,pause,touchToggle,replayButton,viewButton,replayNav,replayPrev,replayCount,replaySeek,replayNext,resultScroll,restart};
        if(FindChild("InteractiveHelp",true,false) is Control helpButton)controls.Add(helpButton);
        foreach(Control c in controls)
        {
            if(!c.IsVisibleInTree()||(c is Label label&&label.Text.Length==0))continue;
            var r=c.GetGlobalRect();if(r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Interactive control {c.Name} exceeds viewport: {r} / {bounds}");
        }
        if(touch.Visible)touch.ValidateRegions();
        return true;
    }
    internal bool HelpForCapture()
    {
        OpenHelp();return help.Visible&&paused;
    }
    internal bool HelpLayoutForCapture()
    {
        var viewport=GetViewport().GetVisibleRect().Size;var bar=helpText.GetVScrollBar();
        if(!help.Visible||help.Size.X>viewport.X||help.Size.Y>viewport.Y||helpText.Size.X<=0||helpText.Size.Y<=0||helpText.GetContentHeight()<=0||(viewport.Y<=400&&bar.MaxValue<=bar.Page))
            throw new Exception($"Shootout help layout: dialog={help.Size}, viewport={viewport}, text={helpText.Size}, content={helpText.GetContentHeight()}, scroll={bar.Value}/{bar.MaxValue}/{bar.Page}");
        return true;
    }
    internal bool HelpScrollForCapture()
    {
        var bar=helpText.GetVScrollBar();if(bar.MaxValue<=bar.Page)return true;bar.Value=0;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadDown,Pressed=true});if(bar.Value<=0)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadUp,Pressed=true});if(bar.Value>0)return false;
        bar.Value=bar.MaxValue;return bar.Value>0;
    }
    internal void CloseHelpForCapture()=>help.Hide();
    internal bool AimForCapture()
    {
        if(paused)TogglePause();
        for(int i=0;i<4000&&!failed&&!Ended&&state["aim"]==null;i++)_Process(1.0/60+.00000001);
        if(state["aim"]==null||!rink.HasAim||failed)return false;
        TogglePause();return rink.HasAim && paused;
    }
    internal bool ResultScrollForCapture()
    {
        if(!Ended||replaying||!resultScroll.Visible)return false;
        string before=game.Snapshot().ToJsonString();var bar=resultScroll.GetVScrollBar();
        if(bar.MaxValue<=bar.Page+1)return true;
        bar.Value=0;
        _Input(new InputEventKey{Keycode=Key.Down,Pressed=true});if(bar.Value<=0)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.LeftShoulder,Pressed=true});if(bar.Value>0)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.RightShoulder,Pressed=true});if(bar.Value<=0)return false;
        _Input(new InputEventKey{Keycode=Key.Up,Pressed=true});
        return bar.Value<=0&&game.Snapshot().ToJsonString()==before;
    }
    internal bool FinishedReplayForCapture()
    {
        if(!Ended||replay.History.Count<1)return false;
        string before=game.Snapshot().ToJsonString();replayButton.EmitSignal(Godot.Button.SignalName.Pressed);_Process(.1);
        return replaying&&replayNav.Visible&&!rink.HasAim&&game.Snapshot().ToJsonString()==before;
    }
    internal bool ReplayForCapture()
    {
        if(paused)TogglePause();
        for(int i=0;i<1800 && replayButton.Disabled && !failed;i++)_Process(1.0/60+.00000001);
        if(replayButton.Disabled)return false;
        replayButton.EmitSignal(Godot.Button.SignalName.Pressed);_Process(.1);
        return replaying && status.Text.Contains("реальное движение");
    }
    internal bool FinishForSmoke()
    {
        if(replaying)EndReplay();if(paused&&!Ended)TogglePause();ClearInput();
        for(int i=0;i<40000&&!Ended&&!failed;i++)_Process(1.0/60+.00000001);
        if(!Ended||failed||!resultShown||!resultScroll.Visible||!restart.Visible||restart.Disabled||state["attempts"] is not JsonArray attempts||attempts.Count==0)return false;
        int home=0,away=0;foreach(var attempt in attempts){if(attempt?["goal"]?.GetValue<bool>()==true){if(attempt["side"]?.GetValue<int>()==0)home++;else away++;}}
        var so=state["shootout"]?["so"] as JsonArray;
        if(so?[0]?.GetValue<int>()!=home||so?[1]?.GetValue<int>()!=away||!score.Text.Contains($"{home} : {away}")||resultDetails.Text.Split('\n').Length!=attempts.Count)return false;
        string winner=home==away?"без победителя":Str(metadata[home>away?"home":"away"]?["short"]);
        return status.Text.Contains(winner);
    }
    internal void ResultControlsSmoke()
    {
        if(!Ended||replaying||replay.History.Count==0)throw new Exception("Finished series controls fixture missing");
        string before=game.Snapshot().ToJsonString();
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});
        _Input(new InputEventKey{Keycode=Key.P,Pressed=true});
        if(restartConfirm.Visible||restart.Disabled||!pause.Disabled)throw new Exception("Shot or pause button altered finished series");
        if(!ResultScrollForCapture())throw new Exception("Finished series result scroll failed");
        restart.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!restartConfirm.Visible||restart.Disabled)throw new Exception("Restart button did not request confirmation");
        _Input(new InputEventKey{Keycode=Key.R,Pressed=true});
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadDown,Pressed=true});
        if(replaying)throw new Exception("Replay opened through restart confirmation");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});
        if(restartConfirm.Visible||restart.Disabled)throw new Exception("Restart cancellation failed");
        _Input(new InputEventKey{Keycode=Key.N,Pressed=true});
        if(!restartConfirm.Visible)throw new Exception("Keyboard restart shortcut failed");
        _Input(new InputEventKey{Keycode=Key.Escape,Pressed=true});
        if(restartConfirm.Visible||!IsInsideTree())throw new Exception("Keyboard restart cancellation failed");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Y,Pressed=true});
        restartConfirm.GetCancelButton().GrabFocus();
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});
        if(restartConfirm.Visible||restart.Disabled)throw new Exception("Gamepad cancel button activation failed");
        _Input(new InputEventKey{Keycode=Key.F1,Pressed=true});
        if(!help.Visible)throw new Exception("Finished shootout help did not open");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});
        if(help.Visible||restart.Disabled)throw new Exception("Finished shootout help did not close");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadDown,Pressed=true});
        if(!replaying||!restart.Disabled)throw new Exception("Finished replay was not opened safely");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Y,Pressed=true});
        _Input(new InputEventKey{Keycode=Key.N,Pressed=true});
        if(restartConfirm.Visible)throw new Exception("Restart was available during replay");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});
        if(replaying||restart.Disabled||game.Snapshot().ToJsonString()!=before)throw new Exception("Finished replay changed result or did not restore controls");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Y,Pressed=true});
        if(!restartConfirm.Visible||game.Snapshot().ToJsonString()!=before)throw new Exception("Gamepad restart shortcut failed");
    }
    internal void SmokeAway(string expectedShooter)
    {
        if(userSide!=1)throw new Exception("Away fixture on wrong side");
        int age=0;double? startX=null;bool moved=false,shot=false,opponent=false,seenAim=false;
        for(int i=0;i<4000&&!failed&&!Ended;i++)
        {
            var live=state["shootout"]?["live"];int side=live?["side"]?.GetValue<int>()??-1;string controlled=Str(state["hud"]?["ctl"]);
            if(side==0){opponent=true;if(controlled.Length!=0||state["aim"]!=null)throw new Exception("Opponent shooter was controllable or aimed");}
            if(side==1){
                if(controlled!=expectedShooter)throw new Exception("Wrong away shooter: "+controlled);age++;
                if(LiveShootoutRink.PositionForAim(state["aim"] as JsonObject) is Vector2 aim){if(aim.X>8||aim.X<5||aim.Y<45||aim.Y>55)throw new Exception("Away aim marker in wrong net");seenAim=true;}
                var player=(state["frame"]?["skaters"] as JsonArray)?.FirstOrDefault(x=>Str(x?["id"])==controlled);
                double x=player?["pos"]?["x"]?.GetValue<double>()??50;startX??=x;if(x<startX.Value-1)moved=true;
                if(age==1)_Input(new InputEventKey{Keycode=Key.Left,Pressed=true});
                if(age==120)_Input(new InputEventKey{Keycode=Key.Space,Pressed=true});
                if(age==145){_Input(new InputEventKey{Keycode=Key.Space,Pressed=false});shot=true;}
            }
            _Process(1.0/60+.00000001);
            if((state["attempts"] as JsonArray)?.Any(x=>x?["side"]?.GetValue<int>()==1)==true)break;
        }
        var own=(state["attempts"] as JsonArray)?.FirstOrDefault(x=>x?["side"]?.GetValue<int>()==1);
        if(!opponent||!moved||!shot||!seenAim||Str(own?["shooter"])!=expectedShooter||failed)throw new Exception("Away shootout control failed: "+status.Text);
        if(FindChild("InteractiveBack",true,false) is not Button back)throw new Exception("Interactive back missing");back.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!exitConfirm.Visible||!paused)throw new Exception("Away exit confirmation missing");exitConfirm.EmitSignal(AcceptDialog.SignalName.Confirmed);exitConfirm.Hide();
    }
    internal void Smoke(string expectedShooter, bool leaveOpen=false)
    {
        if(FindChild("InteractiveRink",true,false) is not LiveShootoutRink || pause.Disabled)throw new Exception("Interactive rink missing");
        if(LiveShootoutRink.PositionForAim(null)!=null||LiveShootoutRink.PositionForAim(new JsonObject{["x"]=40.0,["z"]=0.0})!=null||LiveShootoutRink.PositionForAim(new JsonObject{["x"]=0.0})!=null)throw new Exception("Invalid aim marker accepted");
        var left=LiveShootoutRink.PositionForAim(new JsonObject{["x"]=-26.0,["z"]=-.6});var right=LiveShootoutRink.PositionForAim(new JsonObject{["x"]=26.0,["z"]=.6});
        if(left==null||right==null||Math.Abs(left.Value.X+right.Value.X-100)>.001||Math.Abs(left.Value.Y+right.Value.Y-100)>.001)throw new Exception("Aim projection not mirrored");
        if(FindChild("InteractiveHelp",true,false) is not Button helpButton)throw new Exception("Interactive help missing");
        string beforeHelp=game.Snapshot().ToJsonString();
        _Input(new InputEventKey{Keycode=Key.F1,Pressed=true});_Process(.1);
        if(!help.Visible||!paused||game.Snapshot().ToJsonString()!=beforeHelp)throw new Exception("Help did not pause the rink");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});if(help.Visible||!paused)throw new Exception("Help close resumed the rink");TogglePause();
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Back,Pressed=true});if(!help.Visible||!paused)throw new Exception("Gamepad help failed");help.Hide();TogglePause();
        if(FindChild("InteractiveBack",true,false) is not Button exitButton)throw new Exception("Interactive back missing");
        double initial=state["tau"]!.GetValue<double>();exitButton.EmitSignal(Godot.Button.SignalName.Pressed);_Process(.1);
        if(!exitConfirm.Visible||!paused||state["tau"]!.GetValue<double>()!=initial)throw new Exception("Exit confirmation did not pause");
        _Input(new InputEventKey{Keycode=Key.P,Pressed=true});if(!paused)throw new Exception("Input escaped exit dialog");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});if(exitConfirm.Visible||!IsInsideTree())throw new Exception("Gamepad B did not cancel exit");if(!paused)throw new Exception("Cancelled exit resumed game");TogglePause();
        pause.EmitSignal(Godot.Button.SignalName.Pressed);_Process(.1);
        if(state["tau"]!.GetValue<double>()!=initial)throw new Exception("Pause advanced the series");pause.EmitSignal(Godot.Button.SignalName.Pressed);
        // A press and release between two physics ticks must not disappear.
        _Input(new InputEventKey{Keycode=Key.Space,Pressed=true});_Input(new InputEventKey{Keycode=Key.Space,Pressed=false});
        using(var a=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(!a.RootElement.GetProperty("shoot").GetBoolean())throw new Exception("Shot press lost");
        using(var b=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(b.RootElement.GetProperty("shoot").GetBoolean())throw new Exception("Shot release lost");
        ClearInput();
        // The on-screen layout is optional on desktop; exercise it and both handednesses.
        if(!touch.Visible||touch.Size.X<=0)throw new Exception("Touch layout not ready");
        controls.Situation("carry",null,null,null,false,false,false,false);touch.SetLefty(true);
        Vector2 mirroredStick=touch.CenterOf(ShootoutTouch.Move);
        if(touch.LocalPoint(mirroredStick).X<touch.Size.X*.5f||touch.Region(mirroredStick)!=ShootoutTouch.Move)throw new Exception("Left-handed stick not mirrored");
        // the skill zone lies between the stick and the buttons and, as in the original, is gone on a narrow rink
        if(touch.Regions().Contains(ShootoutTouch.Skill))
        {
            Vector2 mirroredSkill=touch.CenterOf(ShootoutTouch.Skill);
            if(touch.LocalPoint(mirroredSkill).X>touch.Size.X*.6f||touch.Region(mirroredSkill)!=ShootoutTouch.Skill)throw new Exception($"Left-handed skill stick not mirrored: {touch.LocalPoint(mirroredSkill)} / {touch.Size} → {touch.Region(mirroredSkill)}");
            touch.SetSkillEnabled(false);if(touch.Region(mirroredSkill)==ShootoutTouch.Skill)throw new Exception("Disabled skill region still active");touch.SetSkillEnabled(true);
        }
        if(touch.LocalPoint(touch.CenterOf(ShootoutTouch.ButtonBase+InteractiveInput.Shoot)).X>touch.Size.X*.4f)throw new Exception("Left-handed buttons not mirrored");
        touch.SetLefty(false);
        if(touch.Regions().Contains(ShootoutTouch.ButtonBase+InteractiveInput.Pass)||touch.Regions().Any(r=>r>=ShootoutTouch.CallBase))throw new Exception("Shootout touch shows match buttons");
        touch.ValidateRegions();
        // Simultaneous touch movement and shot, then release independently (a tap is held for TAP_MS).
        Vector2 move=touch.CenterOf(ShootoutTouch.Move);
        Vector2 fire=touch.CenterOf(ShootoutTouch.ButtonBase+InteractiveInput.Shoot);
        // The default floating stick centres where the finger lands (TouchSettings.tsx), so the finger then slides right.
        Vector2 moveRight=move+new Vector2(30,0);
        _Input(new InputEventScreenTouch{Index=7,Position=move,Pressed=true});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(touch.Floating&&p.RootElement.GetProperty("mx").GetDouble()!=0)throw new Exception("Floating stick did not centre under the finger");
        _Input(new InputEventScreenDrag{Index=7,Position=moveRight});_Input(new InputEventScreenTouch{Index=8,Position=fire,Pressed=true});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(!p.RootElement.GetProperty("shoot").GetBoolean()||p.RootElement.GetProperty("mx").GetDouble()<=0)throw new Exception("Multi-touch press failed");
        _Input(new InputEventScreenTouch{Index=8,Position=fire,Pressed=false});controls.Tick(.2);
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("shoot").GetBoolean()||p.RootElement.GetProperty("mx").GetDouble()<=0)throw new Exception("Multi-touch release failed");
        _Input(new InputEventScreenTouch{Index=7,Position=move,Pressed=false});ClearInput();
        // the deke swiped sideways: a toe drag that way
        Vector2 dekeButton=touch.CenterOf(ShootoutTouch.ButtonBase+InteractiveInput.Deke);
        _Input(new InputEventScreenTouch{Index=11,Position=dekeButton,Pressed=true});_Input(new InputEventScreenTouch{Index=11,Position=dekeButton+new Vector2(-30,0),Pressed=false});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(!p.RootElement.GetProperty("deke").GetBoolean()||!p.RootElement.TryGetProperty("dekeKind",out var kind)||kind.GetString()!="toe"||p.RootElement.GetProperty("dekeSide").GetInt32()!=-1)throw new Exception("Swiped toe drag lost");
        ClearInput();
        // A full skill flick can occur between ticks, alongside movement, and a second finger cannot steal it.
        bool skillShown=touch.Regions().Contains(ShootoutTouch.Skill);Vector2 skillCenter=skillShown?touch.CenterOf(ShootoutTouch.Skill):Vector2.Zero;
        if(skillShown){
        Vector2 skillUp=skillCenter+new Vector2(0,-80);
        _Input(new InputEventScreenTouch{Index=7,Position=move,Pressed=true});_Input(new InputEventScreenDrag{Index=7,Position=moveRight});
        _Input(new InputEventScreenTouch{Index=9,Position=skillCenter,Pressed=true});
        _Input(new InputEventScreenTouch{Index=10,Position=skillCenter,Pressed=true});
        _Input(new InputEventScreenDrag{Index=9,Position=skillUp});_Input(new InputEventScreenTouch{Index=9,Position=skillUp,Pressed=false});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("mx").GetDouble()<=0||p.RootElement.GetProperty("sy").GetDouble()!=0)throw new Exception("Touch skill start failed");
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()>-.9)throw new Exception("Touch skill flick lost");
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=0)throw new Exception("Touch skill release lost");
        _Input(new InputEventScreenTouch{Index=7,Position=move,Pressed=false});ClearInput();}
        // the pad: the left stick skates; A (lift) and RT (pass) are match buttons, not the shootout's
        _Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.LeftX,AxisValue=.7f});
        _Input(new InputEventJoypadButton{Device=7,ButtonIndex=JoyButton.A,Pressed=true});_Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.TriggerRight,AxisValue=1});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("mx").GetDouble()<=0||p.RootElement.TryGetProperty("lift",out _)||p.RootElement.GetProperty("pass").GetBoolean()||!p.RootElement.TryGetProperty("nhl",out _))throw new Exception("Gamepad shootout mapping failed");
        _Input(new InputEventJoypadButton{Device=7,ButtonIndex=JoyButton.A,Pressed=false});_Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.TriggerRight,AxisValue=0});
        GamepadDisconnected();using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("mx").GetDouble()!=0)throw new Exception("Gamepad disconnect stuck movement");ClearInput();
        _Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.RightY,AxisValue=-1});_Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.RightY,AxisValue=0});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()>=-.9)throw new Exception("Skill-stick flick lost");
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=0)throw new Exception("Skill-stick release lost");GamepadDisconnected();ClearInput();
        // the mouse: a click over the ice shoots, the right button does not pass in a shootout
        var ice=rink.GetGlobalRect().GetCenter();
        _Input(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=ice,Pressed=true});_Input(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=ice,Pressed=false});
        _Input(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Position=ice,Pressed=true});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(!p.RootElement.GetProperty("shoot").GetBoolean()||p.RootElement.GetProperty("pass").GetBoolean()||!p.RootElement.TryGetProperty("aimPct",out _))throw new Exception("Shootout mouse failed");
        _Input(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Position=ice,Pressed=false});ClearInput();
        // Exercise the actual original rink from the UI: skate the selected first shooter and release a shot.
        int age=0;double? startX=null;bool moved=false,shot=false,touchDeke=false,seenAim=false;
        for(int i=0;i<1800 && (state["attempts"] as JsonArray)!.Count==0 && !failed;i++)
        {
            string controlled=Str(state["hud"]?["ctl"]);
            if(controlled.Length>0)
            {
                if(controlled!=expectedShooter)throw new Exception("Wrong controlled shooter: "+controlled);
                if(LiveShootoutRink.PositionForAim(state["aim"] as JsonObject) is Vector2 aim){if(aim.X<92||aim.X>95||aim.Y<45||aim.Y>55)throw new Exception("Home aim marker in wrong net");seenAim=true;}
                age++;
                var skaters=state["frame"]?["skaters"] as JsonArray;
                var player=skaters?.FirstOrDefault(x=>Str(x?["id"])==controlled);
                double x=player?["pos"]?["x"]?.GetValue<double>()??50;
                startX??=x;if(Math.Abs(x-startX.Value)>1)moved=true;
                if(Str(player?["move"])=="side"){touchDeke=true;if(Str(state["hud"]?["move"]).Length>0&&!detail.Text.Contains(Str(state["hud"]?["move"])))throw new Exception("Deke feedback missing");}
                if(age==90&&skillShown){_Input(new InputEventScreenTouch{Index=9,Position=skillCenter,Pressed=true});_Input(new InputEventScreenDrag{Index=9,Position=skillCenter+new Vector2(80,0)});_Input(new InputEventScreenTouch{Index=9,Position=skillCenter+new Vector2(80,0),Pressed=false});}
                // a narrow rink has no skill zone (as in the original): the same sideways flick from the right stick
                if(age==90&&!skillShown){_Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.RightX,AxisValue=1});_Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.RightX,AxisValue=0});}
                if(age==94&&!skillShown)GamepadDisconnected();
                if(age==1)_Input(new InputEventKey{Keycode=Key.Right,Pressed=true});
                if(age==120)_Input(new InputEventKey{Keycode=Key.Space,Pressed=true});
                if(age==145){_Input(new InputEventKey{Keycode=Key.Space,Pressed=false});shot=true;}
            }
            _Process(1.0/60+.00000001);
        }
        var attempts=state["attempts"] as JsonArray;
        if(failed||!moved||!shot||!touchDeke||!seenAim||attempts is not {Count:>0}||Str(attempts[0]?["shooter"])!=expectedShooter)throw new Exception("Interactive movement, shot or attempt failed: "+status.Text);
        if(replayButton.Disabled||replay.Frames.Count<2)throw new Exception("Live attempt replay missing");
        double at=state["tau"]!.GetValue<double>();string rinkBefore=game.Snapshot().ToJsonString(),displayBefore=state.ToJsonString();
        replayButton.EmitSignal(Godot.Button.SignalName.Pressed);_Process(.1);
        if(!replaying||rink.HasAim||state["tau"]!.GetValue<double>()!=at||!status.Text.Contains("реальное движение"))throw new Exception("Replay advanced the live rink");
        _Input(new InputEventKey{Keycode=Key.Space,Pressed=true});double held=replayTime;_Process(.1);if(replayPlaying||replayTime!=held)throw new Exception("Replay pause failed");
        replaySeek.Value=.5;double middle=(replay.Frames[0].Time+replay.Frames[^1].Time)/2;if(Math.Abs(replayTime-middle)>.04||state["tau"]!.GetValue<double>()!=at)throw new Exception("Replay seek failed");
        _Input(new InputEventKey{Keycode=Key.Space,Pressed=true});_Process(.1);if(!replayPlaying||replayTime<=middle)throw new Exception("Replay resume failed");
        replayButton.EmitSignal(Godot.Button.SignalName.Pressed);if(replaying||paused||state["tau"]!.GetValue<double>()!=at||state.ToJsonString()!=displayBefore||game.Snapshot().ToJsonString()!=rinkBefore)throw new Exception("Replay changed the live rink or did not restore play");
        pause.EmitSignal(Godot.Button.SignalName.Pressed);replayButton.EmitSignal(Godot.Button.SignalName.Pressed);replayButton.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!paused||replaying)throw new Exception("Replay did not restore pause");
        // Collect another actual attempt, then navigate both recordings without advancing the live session.
        TogglePause();ClearInput();
        for(int i=0;i<4000&&replay.History.Count<2&&!failed&&!Ended;i++)_Process(1.0/60+.00000001);
        if(replay.History.Count<2)throw new Exception("Multiple real attempts were not recorded");
        string beforeNavigation=game.Snapshot().ToJsonString();replayButton.EmitSignal(Godot.Button.SignalName.Pressed);
        int latest=replay.History.Count-1;if(replayIndex!=latest||!replayNext.Disabled||replayPrev.Disabled)throw new Exception("Replay history initial selection failed");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadUp,Pressed=true});
        if(replayIndex!=latest-1||replayTime!=SelectedReplay.Frames[0].Time||!detail.Text.Contains(PlayerName(Str(SelectedReplay.Attempt?["shooter"]))))throw new Exception("Previous recording selection failed");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadDown,Pressed=true});if(replayIndex!=latest||!replayNext.Disabled)throw new Exception("Next recording selection failed");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});
        double first=SelectedReplay.Frames[0].Time,last=SelectedReplay.Frames[^1].Time;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadRight,Pressed=true});
        if(replayPlaying||Math.Abs(replayTime-Math.Min(first+2,last))>.0001)throw new Exception("Gamepad replay seek failed");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadLeft,Pressed=true});if(Math.Abs(replayTime-first)>.0001)throw new Exception("Gamepad replay seek boundary failed");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});
        if(replaying||paused||game.Snapshot().ToJsonString()!=beforeNavigation)throw new Exception("Replay navigation changed live rink");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadDown,Pressed=true});if(!replaying)throw new Exception("Gamepad replay open failed");
        _Input(new InputEventKey{Keycode=Key.R,Pressed=true});if(replaying||paused||game.Snapshot().ToJsonString()!=beforeNavigation)throw new Exception("Replay shortcut changed live rink");TogglePause();
        if(!leaveOpen){exitButton.EmitSignal(Godot.Button.SignalName.Pressed);if(!exitConfirm.Visible)throw new Exception("Exit confirmation missing");exitConfirm.EmitSignal(AcceptDialog.SignalName.Confirmed);exitConfirm.Hide();}
    }

}

internal partial class LiveShootoutRink : Control
{
    private JsonObject? frame, aim;
    internal bool HasAim => PositionForAim(aim) != null;
    private int _overlayTick;
    internal void SetFrame(JsonObject? value,JsonObject? marker=null)
    {
        frame=value;aim=marker;
        // In 3D mode this layer only draws the corner minimap + HUD: skip every other frame unless a banner is animating.
        if(overlay3D&&flashLeft<=0&&toastLeft<=0&&(++_overlayTick&1)!=0)return;
        QueueRedraw();
    }
    // AimMark is in centred world metres (x and z); LiveFrame is in rink percentages.
    // Height is intentionally not shown by the top view.
    internal static Vector2? PositionForAim(JsonObject? marker)
    {
        if(marker?["x"] is not JsonValue xv||marker["z"] is not JsonValue zv||!xv.TryGetValue<double>(out double x)||!zv.TryGetValue<double>(out double z)||!double.IsFinite(x)||!double.IsFinite(z)||Math.Abs(x)>RinkGeometry.Length/2||Math.Abs(z)>RinkGeometry.Width/2)return null;
        return new Vector2((float)(50+x/RinkGeometry.Length*100),(float)(50+z/RinkGeometry.Width*100));
    }
    private RinkPainter.Kit[] kits={RinkPainter.DefaultHome,RinkPainter.DefaultAway};
    private readonly Dictionary<string,string> numbers=new();
    /// <summary>Kits (metadata.kits) and shirt numbers (metadata.players) of the two clubs.</summary>
    internal void SetMetadata(JsonObject? metadata)
    {
        kits=RinkPainter.KitsFrom(metadata);numbers.Clear();
        if(metadata?["players"] is JsonObject players)foreach(var (id,p) in players)if(p?["number"] is JsonValue n)numbers[id]=n.ToJsonString().Trim('"');
        QueueRedraw();
    }
    internal RinkPainter.Kit KitFor(int side)=>kits[side==1?1:0];
    private string hudName="",hudMen="";private double hudEnergy=-1,hudPower;private int hudSide;
    /// <summary>On-ice HUD: the controlled player with his energy and shot charge, and the manpower.</summary>
    internal void SetHud(string name,int side,double energy,double power,string men){if(name==hudName&&side==hudSide&&Math.Abs(energy-hudEnergy)<.005&&Math.Abs(power-hudPower)<.005&&men==hudMen)return;hudName=name;hudSide=side;hudEnergy=energy;hudPower=power;hudMen=men;QueueRedraw();}
    internal string HudText=>hudName;
    private string flash="",flashSub="";private Color flashColor;private double flashLeft;
    /// <summary>A short broadcast banner over the ice (goal, end of period).</summary>
    internal void Flash(string text,string sub,Color color,double seconds=2.2){flash=text;flashSub=sub;flashColor=color;flashLeft=seconds;QueueRedraw();}
    internal string FlashText=>flashLeft>0?flash:"";
    public override void _Process(double delta){if(flashLeft<=0&&toastLeft<=0)return;flashLeft-=Math.Clamp(delta,0,.25);toastLeft-=Math.Clamp(delta,0,.25);QueueRedraw();}
    private string toast="";private double toastLeft;
    /// <summary>A short note over the ice (PlayMatch toast): a bench call made during play.</summary>
    internal void Toast(string text,double seconds=1.8){toast=text;toastLeft=seconds;QueueRedraw();}
    internal string ToastText=>toastLeft>0?toast:"";
    private void DrawToast()
    {
        if(toastLeft<=0||toast.Length==0||Size.X<120)return;
        var font=UiTheme.Semibold??ThemeDB.FallbackFont;float a=(float)Math.Clamp(toastLeft/.3,0,1);
        float w=Math.Min(Size.X-24,font.GetStringSize(toast,HorizontalAlignment.Left,-1,13).X+28);var box=new Rect2((Size.X-w)/2,Math.Max(40,Size.Y*.2f),w,28);
        var pill=new StyleBoxFlat{BgColor=new Color(0,0,0,.6f*a),AntiAliasing=true};pill.SetCornerRadiusAll(14);DrawStyleBox(pill,box);
        DrawString(font,box.Position+new Vector2(0,19),toast,HorizontalAlignment.Center,w,13,new Color(1,1,1,a));
    }
    private void DrawFlash()
    {
        DrawToast();
        if(flashLeft<=0||flash.Length==0||Size.X<160||Size.Y<70)return;
        var font=flashFont??=GD.Load<Font>("res://assets/reference/fonts/oswald-cyrillic-700-normal.woff2")??ThemeDB.FallbackFont;
        float a=(float)Math.Clamp(Math.Min(flashLeft/.35,1),0,1),grow=(float)Math.Clamp((2.2-flashLeft)/.18,0,1);
        int big=(int)Math.Clamp(Size.Y*.16f,18,44),small=Math.Max(11,big/3);float h=big+small+18,w=Math.Min(Size.X-24,Math.Max(260,big*7))*(.6f+.4f*grow);
        var box=new Rect2((Size.X-w)/2,(Size.Y-h)/2,w,h);
        var banner=new StyleBoxFlat{BgColor=new Color(.03f,.06f,.11f,.92f*a),BorderColor=new Color(flashColor,.85f*a),ShadowColor=new Color(0,0,0,.45f*a),ShadowSize=18,AntiAliasing=true};
        banner.SetCornerRadiusAll(16);banner.SetBorderWidthAll(0);banner.BorderWidthTop=4;DrawStyleBox(banner,box);
        DrawString(font,box.Position+new Vector2(0,big+4),flash,HorizontalAlignment.Center,w,big,new Color(1,1,1,a));
        if(flashSub.Length>0)DrawString(font,box.Position+new Vector2(0,big+small+10),flashSub,HorizontalAlignment.Center,w,small,new Color(Color.FromHtml("#cfe6f5"),a));
    }
    private (string Home,string Away,int HomeScore,int AwayScore,string Period,string Clock,int HomeShots,int AwayShots,bool Pulled)? bug;
    private string _bugStyle="";private ulong _bugStyleChecked;
    private string BugStyle
    {
        get
        {
            ulong now=Time.GetTicksMsec();
            if(_bugStyle.Length==0||now-_bugStyleChecked>1000)
            {_bugStyle=PreviewSettingsStore.Open().Get("broadcastStyle");_bugStyleChecked=now;}
            return _bugStyle;
        }
    }
    /// <summary>The clean match screen: a TV scorebug in the top left corner (clubs stacked vertically with shots tucked
    /// between name and score, period and clock tower, live power-play countdown, and animated faceoff stat drawer to the right).</summary>
    internal void SetScorebug(string? home,string? away,int homeScore,int awayScore,string period,string clock,int homeShots=-1,int awayShots=-1,bool pulled=false)
    {
        var next=home==null||away==null?((string,string,int,int,string,string,int,int,bool)?)null:(home,away,homeScore,awayScore,period,clock,homeShots,awayShots,pulled);
        if(next==bug)return;bug=next;QueueRedraw();
    }
    private int ppSide=-1; private double ppLeft; private bool faceoffBanner; private string faceoffTitle="",faceoffLine1="",faceoffLine2="";
    private float drawerAnim; private ulong drawerTick;
    /// <summary>Live extra metadata for the broadcast scorebug: active power-play countdown and faceoff slide-out stat drawer.</summary>
    internal void SetScorebugExtra(int advantageSide,double secondsLeft,bool showDrawer,string title,string line1,string line2)
    {
        bool changed=ppSide!=advantageSide||Math.Abs(ppLeft-secondsLeft)>=.5||faceoffBanner!=showDrawer||faceoffTitle!=title||faceoffLine1!=line1||faceoffLine2!=line2;
        ppSide=advantageSide;ppLeft=secondsLeft;faceoffBanner=showDrawer;faceoffTitle=title;faceoffLine1=line1;faceoffLine2=line2;
        if(changed)QueueRedraw();
    }
    internal bool ScorebugShown=>bug!=null;
    private static StyleBoxFlat? _bugBack,_hudCard,_hudStripe,_barBg,_barFill,_powFill,_menCardNorm,_menCardPp;
    private static StyleBoxFlat? _khlBack,_khlScoreBox,_khlSub,_khlPp,_nhlBack,_nhlTower,_nhlRowTint,_nhlPp,_drawerBox;
    private static readonly StyleBoxFlat[] _cellBoxes=new StyleBoxFlat[6];
    private static string ShortAbbr(string name){var w=name.Split(' ',StringSplitOptions.RemoveEmptyEntries);var t=w.Length>0?w[^1]:name;return (t.Length<=4?t:t[..3]).ToUpperInvariant();}
    private static string ShortPeriod(string p)=>p.Replace(" ПЕРИОД","П").Replace("БУЛЛИТЫ","Б").Replace("ПЕРЕРЫВ","ПЕР");
    private static string FmtPp(double sec){int s=Math.Max(0,(int)Math.Ceiling(sec));return $"{s/60}:{s%60:00}";}
    private bool ParseUneven(out int m0,out int m1)
    {
        m0=m1=5;
        if(!hudMen.Contains('×'))return false;
        var sp=hudMen.Split('×');
        return sp.Length==2&&int.TryParse(sp[0].Trim(),out m0)&&int.TryParse(sp[1].Trim(),out m1)&&m0!=m1;
    }
    private Color ClubAccent(int side){var k=KitFor(side);return k.Jersey.Luminance>.82f?k.Trim:k.Jersey;}
    private float DrawScorebug(Font font)
    {
        if(bug is not { } b||Size.X<200)return 0;
        // Inter (the app face): it has the digits and Cyrillic both, unlike the Oswald subsets
        font=UiTheme.Semibold??font;var bold=UiTheme.Bold??font;
        // Smooth ease-out slide animation for the faceoff stat drawer to the right of the scorebug.
        ulong now=Time.GetTicksMsec();
        float dt=drawerTick==0?0.016f:Math.Clamp((now-drawerTick)/1000f,0f,0.1f);drawerTick=now;
        float target=faceoffBanner&&faceoffTitle.Length>0?1f:0f;
        if(Math.Abs(drawerAnim-target)>0.004f)
        {
            float speed=target>drawerAnim?3.6f:4.8f;
            drawerAnim=target>drawerAnim?Math.Min(1f,drawerAnim+dt*speed):Math.Max(0f,drawerAnim-dt*speed);
            QueueRedraw();
        }
        else drawerAnim=target;
        return DrawStackedBroadcastBug(b,font,bold);
    }
    private float DrawStackedBroadcastBug((string Home,string Away,int HomeScore,int AwayScore,string Period,string Clock,int HomeShots,int AwayShots,bool Pulled) b,Font font,Font bold)
    {
        // 2026 TV Broadcast Vertical-Stack Scorebug:
        // [Home row: color | SHORT NAME | SHOTS | SCORE]
        // [Away row: color | SHORT NAME | SHOTS | SCORE]  | [Period / Clock / Live PP timer]  [Animated Faceoff Stat Drawer ->]
        const float rowH=22f,totalH=rowH*2+1f,x0=8f,y0=8f,barW=5f,scoreW=26f;
        float room=minimapTop&&Size.X>Size.Y*1.3f?MinimapRect.Position.X-x0-10:Size.X-x0-56;
        bool uneven=ParseUneven(out int m0,out int m1);
        bool hasShots=b.HomeShots>=0&&b.AwayShots>=0;
        string hName=ShortAbbr(b.Home),aName=ShortAbbr(b.Away);
        string pText=ShortPeriod(b.Period);
        float nameW=Math.Max(46f,Math.Max(bold.GetStringSize(hName,HorizontalAlignment.Left,-1,12).X,bold.GetStringSize(aName,HorizontalAlignment.Left,-1,12).X)+14f);
        float shotW=hasShots?22f:0f;
        float clockW=Math.Max(52f,Math.Max(bold.GetStringSize(pText,HorizontalAlignment.Left,-1,10).X,bold.GetStringSize(b.Clock,HorizontalAlignment.Left,-1,13).X)+14f);
        float mainW=barW+nameW+shotW+scoreW+1f+clockW;
        if(mainW>room){nameW=Math.Max(34f,nameW-(mainW-room));mainW=barW+nameW+shotW+scoreW+1f+clockW;}

        _khlBack??=new StyleBoxFlat{BgColor=new Color(0.03f,0.055f,0.105f,0.94f),BorderColor=new Color(0.45f,0.74f,1f,0.22f),ShadowColor=new Color(0,0,0,0.55f),ShadowSize=14,ShadowOffset=new Vector2(0,4),AntiAliasing=true};
        _khlBack.SetCornerRadiusAll(6);_khlBack.SetBorderWidthAll(1);
        DrawStyleBox(_khlBack,new Rect2(x0,y0,mainW,totalH));
        // Subtle electric ice-blue top broadcast hairline
        DrawRect(new Rect2(x0+6,y0,Math.Max(0,mainW-12),2),Color.FromHtml("#38bdf8"));

        _khlScoreBox??=new StyleBoxFlat{BgColor=Color.FromHtml("#edf3fa"),AntiAliasing=true};
        _khlScoreBox.SetCornerRadiusAll(3);
        void TeamRow(int side,string name,int shots,int score,float ry)
        {
            Color accent=ClubAccent(side);
            // Club color bar + faint club tint wash behind the team name
            DrawRect(new Rect2(x0+1,ry,barW,rowH),accent);
            DrawRect(new Rect2(x0+1+barW,ry,nameW+shotW,rowH),new Color(accent.R,accent.G,accent.B,0.12f));
            DrawString(bold,new Vector2(x0+1+barW+6,ry+rowH/2+4.5f),name,HorizontalAlignment.Left,nameW-8,12,Colors.White);
            // Shots tucked cleanly between club name and score
            if(hasShots)
                DrawString(font,new Vector2(x0+1+barW+nameW,ry+rowH/2+4f),shots.ToString(),HorizontalAlignment.Center,shotW,10,new Color(0.68f,0.79f,0.92f));
            // Bold high-contrast score cell
            DrawStyleBox(_khlScoreBox,new Rect2(x0+1+barW+nameW+shotW,ry+2,scoreW-2,rowH-4));
            DrawString(bold,new Vector2(x0+1+barW+nameW+shotW,ry+rowH/2+5.5f),score.ToString(),HorizontalAlignment.Center,scoreW-2,15,Color.FromHtml("#08111e"));
        }
        TeamRow(0,hName,b.HomeShots,b.HomeScore,y0+1);
        DrawRect(new Rect2(x0+2,y0+rowH+0.5f,barW+nameW+shotW+scoreW-2,1),new Color(1,1,1,0.12f));
        TeamRow(1,aName,b.AwayShots,b.AwayScore,y0+rowH+1);

        // Right column: Period + Clock + thin separator
        float cx=x0+barW+nameW+shotW+scoreW+1;
        DrawRect(new Rect2(cx-1,y0+5,1,totalH-10),new Color(1,1,1,0.16f));
        DrawString(font,new Vector2(cx,y0+15),pText,HorizontalAlignment.Center,clockW,10,new Color(0.75f,0.84f,0.95f));
        DrawString(bold,new Vector2(cx,y0+34),b.Clock,HorizontalAlignment.Center,clockW,13,Color.FromHtml("#7ce8ff"));

        float bottom=y0+totalH;
        // Live power-play / empty-net drop strip right beneath the scorebug with exact countdown remaining!
        if(uneven||b.Pulled||ppLeft>0.2)
        {
            const float stripH=16f;
            float sy=bottom+2;
            string stripText; Color stripColor;
            if(uneven||ppLeft>0.2)
            {
                int adv=ppSide is 0 or 1?ppSide:(m0>m1?0:1);
                string who=ShortAbbr(adv==0?b.Home:b.Away);
                string timer=ppLeft>0.2?" · "+FmtPp(ppLeft):"";
                stripText=$"БОЛ {who} {Math.Max(m0,m1)}×{Math.Min(m0,m1)}{timer}";
                stripColor=new Color(0.92f,0.44f,0.08f,0.95f);
            }
            else
            {
                stripText="ПУСТЫЕ ВОРОТА";
                stripColor=new Color(0.82f,0.16f,0.22f,0.95f);
            }
            _khlPp??=new StyleBoxFlat{AntiAliasing=true};
            _khlPp.BgColor=stripColor;_khlPp.SetCornerRadiusAll(4);
            DrawStyleBox(_khlPp,new Rect2(x0,sy,mainW,stripH));
            DrawString(bold,new Vector2(x0,sy+12),stripText,HorizontalAlignment.Center,mainW,9,Colors.White);
            bottom=sy+stripH;
        }

        // Animated slide-out stat drawer to the RIGHT of the scorebug (before & during faceoffs!)
        if(drawerAnim>0.01f&&faceoffTitle.Length>0)
        {
            float ease=1f-MathF.Pow(1f-drawerAnim,3f);
            float avail=room-mainW-8f;
            float dw=Math.Min(164f,avail);
            if(dw>=92f)
            {
                float dx=x0+mainW+5f-(1f-ease)*14f;
                _drawerBox??=new StyleBoxFlat{BgColor=new Color(0.035f,0.065f,0.12f,0.92f),BorderColor=new Color(0.35f,0.74f,1f,0.35f),AntiAliasing=true};
                _drawerBox.SetCornerRadiusAll(6);_drawerBox.SetBorderWidthAll(1);_drawerBox.BorderWidthLeft=3;
                _drawerBox.BgColor=new Color(0.035f,0.065f,0.12f,0.92f*ease);
                _drawerBox.BorderColor=new Color(ppLeft>0.2?0.98f:0.35f,ppLeft>0.2?0.58f:0.74f,ppLeft>0.2?0.15f:1f,0.45f*ease);
                DrawStyleBox(_drawerBox,new Rect2(dx,y0,dw,totalH));
                DrawString(bold,new Vector2(dx+8,y0+13),faceoffTitle,HorizontalAlignment.Left,dw-14,9,new Color(ppLeft>0.2?1f:0.49f,ppLeft>0.2?0.78f:0.91f,ppLeft>0.2?0.35f:1f,ease));
                if(faceoffLine1.Length>0)DrawString(bold,new Vector2(dx+8,y0+26),faceoffLine1,HorizontalAlignment.Left,dw-14,10,new Color(1f,1f,1f,ease));
                if(faceoffLine2.Length>0)DrawString(font,new Vector2(dx+8,y0+38),faceoffLine2,HorizontalAlignment.Left,dw-14,9,new Color(0.74f,0.84f,0.94f,ease));
            }
        }
        LastScorebug=new Rect2(x0,y0,mainW,bottom-y0);
        return bottom+6;
    }
    private float DrawKhlScorebug((string Home,string Away,int HomeScore,int AwayScore,string Period,string Clock,int HomeShots,int AwayShots,bool Pulled) b,Font font,Font bold)
    {
        // KHL TV / KHL Prime 2026 look: flat high-contrast obsidian bar, razor 3px corners, crisp cyan top rule,
        // bold outer club color shields, white/silver score cells, sleek period/clock tower & optional SOG/PP drop-strip.
        const float h=34,x0=8,y=8;
        float room=minimapTop&&Size.X>Size.Y*1.3f?MinimapRect.Position.X-x0-10:Size.X-x0-56;
        bool uneven=ParseUneven(out int m0,out int m1);
        bool hasShots=b.HomeShots>=0&&b.AwayShots>=0;
        string pText=ShortPeriod(b.Period);
        bool compact=room<320;
        string hName=(compact?ShortAbbr(b.Home):b.Home).ToUpperInvariant();
        string aName=(compact?ShortAbbr(b.Away):b.Away).ToUpperInvariant();
        float badgeW=6f,namePad=compact?7f:10f,scoreW=26f,divW=1f;
        float hw=bold.GetStringSize(hName,HorizontalAlignment.Left,-1,12).X+namePad*2;
        float aw=bold.GetStringSize(aName,HorizontalAlignment.Left,-1,12).X+namePad*2;
        float pw=bold.GetStringSize(pText,HorizontalAlignment.Left,-1,10).X+(compact?10f:14f);
        float cw=bold.GetStringSize(b.Clock,HorizontalAlignment.Left,-1,14).X+(compact?12f:16f);
        float total=badgeW+hw+scoreW+2+scoreW+aw+badgeW+divW+pw+cw;
        if(total>room&&!compact)
        {
            compact=true;hName=ShortAbbr(b.Home);aName=ShortAbbr(b.Away);namePad=7f;
            hw=bold.GetStringSize(hName,HorizontalAlignment.Left,-1,12).X+namePad*2;
            aw=bold.GetStringSize(aName,HorizontalAlignment.Left,-1,12).X+namePad*2;
            pw=bold.GetStringSize(pText,HorizontalAlignment.Left,-1,10).X+10f;
            cw=bold.GetStringSize(b.Clock,HorizontalAlignment.Left,-1,14).X+12f;
            total=badgeW+hw+scoreW+2+scoreW+aw+badgeW+divW+pw+cw;
        }
        _khlBack??=new StyleBoxFlat{BgColor=Color.FromHtml("#0a0f18f2"),BorderColor=new Color(1,1,1,.14f),ShadowColor=new Color(0,0,0,.52f),ShadowSize=12,ShadowOffset=new Vector2(0,4),AntiAliasing=true};
        _khlBack.SetCornerRadiusAll(3);_khlBack.SetBorderWidthAll(1);
        DrawStyleBox(_khlBack,new Rect2(x0,y,total,h));
        // Crisp KHL electric cyan top broadcast hairline
        DrawRect(new Rect2(x0,y,total,2),Color.FromHtml("#38bdf8"));

        float x=x0;
        // Home bold club badge + name
        Color hc=ClubAccent(0),ac=ClubAccent(1);
        DrawRect(new Rect2(x,y+2,badgeW,h-2),hc);x+=badgeW;
        DrawString(bold,new Vector2(x,y+h/2+4.5f),hName,HorizontalAlignment.Center,hw,12,Colors.White);x+=hw;
        // High-contrast crisp score cells
        _khlScoreBox??=new StyleBoxFlat{BgColor=Color.FromHtml("#e9eff7"),AntiAliasing=true};
        _khlScoreBox.SetCornerRadiusAll(2);
        DrawStyleBox(_khlScoreBox,new Rect2(x,y+5,scoreW,h-8));
        DrawString(bold,new Vector2(x,y+h/2+6f),b.HomeScore.ToString(),HorizontalAlignment.Center,scoreW,17,Color.FromHtml("#09101c"));
        x+=scoreW+2;
        DrawStyleBox(_khlScoreBox,new Rect2(x,y+5,scoreW,h-8));
        DrawString(bold,new Vector2(x,y+h/2+6f),b.AwayScore.ToString(),HorizontalAlignment.Center,scoreW,17,Color.FromHtml("#09101c"));
        x+=scoreW;
        // Away name + bold club badge
        DrawString(bold,new Vector2(x,y+h/2+4.5f),aName,HorizontalAlignment.Center,aw,12,Colors.White);x+=aw;
        DrawRect(new Rect2(x,y+2,badgeW,h-2),ac);x+=badgeW;
        // Sharp divider + Period pill + Ice-cyan clock
        DrawRect(new Rect2(x,y+6,divW,h-12),new Color(1,1,1,.18f));x+=divW;
        DrawRect(new Rect2(x,y+2,pw,h-2),new Color(1,1,1,.045f));
        DrawString(bold,new Vector2(x,y+h/2+4f),pText,HorizontalAlignment.Center,pw,10,Color.FromHtml("#a9bfd4"));x+=pw;
        DrawString(bold,new Vector2(x,y+h/2+5f),b.Clock,HorizontalAlignment.Center,cw,14,Color.FromHtml("#7ee7ff"));

        float bottom=y+h;
        // KHL broadcast lower slide-out strip: Power Play / Empty Net takes priority, otherwise sleek SOG bar
        if(uneven||b.Pulled)
        {
            const float sh=16;
            bool homePp=m0>m1;
            Color stripCol=uneven?ClubAccent(homePp?0:1):Color.FromHtml("#f59e0b");
            string label=uneven?$"БОЛЬШИНСТВО · {m0}×{m1}": "ПУСТЫЕ ВОРОТА";
            _khlPp??=new StyleBoxFlat{AntiAliasing=true};_khlPp.BgColor=new Color(stripCol,.94f);
            _khlPp.CornerRadiusBottomLeft=3;_khlPp.CornerRadiusBottomRight=3;
            DrawStyleBox(_khlPp,new Rect2(x0,bottom,total,sh));
            Color ink=stripCol.Luminance>.55f?Color.FromHtml("#0a0f18"):Colors.White;
            DrawString(bold,new Vector2(x0,bottom+sh/2+3.6f),label,HorizontalAlignment.Center,total,9,ink);
            bottom+=sh;
        }
        else if(hasShots)
        {
            const float sh=15;
            _khlSub??=new StyleBoxFlat{BgColor=Color.FromHtml("#060a10e2"),BorderColor=new Color(1,1,1,.10f),AntiAliasing=true};
            _khlSub.CornerRadiusBottomLeft=3;_khlSub.CornerRadiusBottomRight=3;_khlSub.BorderWidthBottom=1;_khlSub.BorderWidthLeft=1;_khlSub.BorderWidthRight=1;
            DrawStyleBox(_khlSub,new Rect2(x0,bottom,total,sh));
            DrawString(font,new Vector2(x0+8,bottom+sh/2+3.2f),$"БРОСКИ  {b.HomeShots} — {b.AwayShots}",HorizontalAlignment.Center,total-16,9,Color.FromHtml("#9cb4ca"));
            bottom+=sh;
        }
        LastScorebug=new Rect2(x0,y,total,bottom-y);
        return bottom+5;
    }
    private float DrawNhlScorebug((string Home,string Away,int HomeScore,int AwayScore,string Period,string Clock,int HomeShots,int AwayShots,bool Pulled) b,Font font,Font bold)
    {
        // NHL on ESPN / Broadcast 2026 look: stacked two-row team panel with full club accent bars, crisp team codes,
        // subtle SOG micro-counts, right-hand dark clock tower spanning both rows, and dynamic drop-down PP/EN strip.
        const float rowH=21,h=rowH*2,x0=8,y=8;
        bool uneven=ParseUneven(out int m0,out int m1);
        bool hasShots=b.HomeShots>=0&&b.AwayShots>=0;
        string hCode=ShortAbbr(b.Home),aCode=ShortAbbr(b.Away);
        string pText=ShortPeriod(b.Period);
        float accentW=5f,codeW=44f,sogW=hasShots?24f:0f,scoreW=26f;
        float teamBlockW=accentW+codeW+sogW+scoreW;
        float towerW=Math.Max(58f,bold.GetStringSize(b.Clock,HorizontalAlignment.Left,-1,14).X+16f);
        float total=teamBlockW+towerW;

        _nhlBack??=new StyleBoxFlat{BgColor=Color.FromHtml("#0d131ff5"),BorderColor=new Color(1,1,1,.16f),ShadowColor=new Color(0,0,0,.55f),ShadowSize=14,ShadowOffset=new Vector2(0,4),AntiAliasing=true};
        _nhlBack.SetCornerRadiusAll(4);_nhlBack.SetBorderWidthAll(1);
        DrawStyleBox(_nhlBack,new Rect2(x0,y,total,h));

        // Right-hand dark clock tower spanning both rows
        _nhlTower??=new StyleBoxFlat{BgColor=Color.FromHtml("#05080ef8"),AntiAliasing=true};
        _nhlTower.CornerRadiusTopRight=4;_nhlTower.CornerRadiusBottomRight=4;
        DrawStyleBox(_nhlTower,new Rect2(x0+teamBlockW,y,towerW,h));
        DrawRect(new Rect2(x0+teamBlockW,y+2,1,h-4),new Color(1,1,1,.16f));
        DrawString(bold,new Vector2(x0+teamBlockW,y+15),pText,HorizontalAlignment.Center,towerW,10,Color.FromHtml("#b4c6d8"));
        DrawString(bold,new Vector2(x0+teamBlockW,y+34),b.Clock,HorizontalAlignment.Center,towerW,14,Colors.White);

        // Two stacked team rows
        _nhlRowTint??=new StyleBoxFlat{AntiAliasing=true};
        void TeamRow(int side,string code,int sc,int sog,float ry)
        {
            Color col=ClubAccent(side);
            // Faint club-color gradient backing behind the row
            _nhlRowTint.BgColor=new Color(col,.20f);
            DrawStyleBox(_nhlRowTint,new Rect2(x0+accentW,ry,teamBlockW-accentW,rowH));
            DrawRect(new Rect2(x0,ry,accentW,rowH),col);
            DrawString(bold,new Vector2(x0+accentW+7,ry+rowH/2+4.5f),code,HorizontalAlignment.Left,codeW-6,12,Colors.White);
            if(hasShots)
                DrawString(font,new Vector2(x0+accentW+codeW,ry+rowH/2+3.6f),sog.ToString(),HorizontalAlignment.Center,sogW,9,Color.FromHtml("#8aa3ba"));
            DrawString(bold,new Vector2(x0+accentW+codeW+sogW,ry+rowH/2+5.5f),sc.ToString(),HorizontalAlignment.Center,scoreW,15,Colors.White);
        }
        TeamRow(0,hCode,b.HomeScore,b.HomeShots,y);
        DrawRect(new Rect2(x0,y+rowH,teamBlockW,1),new Color(1,1,1,.12f));
        TeamRow(1,aCode,b.AwayScore,b.AwayShots,y+rowH);
        if(hasShots)DrawRect(new Rect2(x0+accentW+codeW,y+3,1,h-6),new Color(1,1,1,.08f));

        float bottom=y+h;
        // NHL drop-down strip for Power Play / 5-on-3 / Empty Net
        if(uneven||b.Pulled)
        {
            const float sh=16;
            bool homePp=m0>m1;
            Color stripCol=uneven?ClubAccent(homePp?0:1):Color.FromHtml("#f59e0b");
            string team=uneven?(homePp?hCode:aCode):"";
            string label=uneven?$"{team} · БОЛЬШИНСТВО {m0}×{m1}":"ПУСТЫЕ ВОРОТА";
            _nhlPp??=new StyleBoxFlat{AntiAliasing=true};_nhlPp.BgColor=new Color(stripCol,.95f);
            _nhlPp.CornerRadiusBottomLeft=4;_nhlPp.CornerRadiusBottomRight=4;
            DrawStyleBox(_nhlPp,new Rect2(x0,bottom,total,sh));
            Color ink=stripCol.Luminance>.55f?Color.FromHtml("#0a0f18"):Colors.White;
            DrawString(bold,new Vector2(x0,bottom+sh/2+3.6f),label,HorizontalAlignment.Center,total,9,ink);
            bottom+=sh;
        }
        else if(hasShots)
        {
            // Tiny micro-caption marking the SOG column
            DrawString(font,new Vector2(x0+accentW+codeW,y+rowH+1),"",HorizontalAlignment.Center,sogW,7,Colors.Transparent);
        }
        LastScorebug=new Rect2(x0,y,total,bottom-y);
        return bottom+5;
    }
    private float DrawClassicScorebug((string Home,string Away,int HomeScore,int AwayScore,string Period,string Clock,int HomeShots,int AwayShots,bool Pulled) b,Font font,Font bold)
    {
        const float h=30,x0=8,y=8;
        // room: up to the minimap at the top centre (a landscape phone) or short of the pause corner
        float room=minimapTop&&Size.X>Size.Y*1.3f?MinimapRect.Position.X-x0-10:Size.X-x0-56;
        bool uneven=ParseUneven(out _,out _);
        (string Text,Font F,int Size,float Pad,int Kind)[] Parts(bool brief)=>new[]{
            (brief?ShortAbbr(b.Home):b.Home,bold,12,brief?8f:10f,0),(b.HomeScore.ToString(),bold,16,9f,2),(b.AwayScore.ToString(),bold,16,9f,2),(brief?ShortAbbr(b.Away):b.Away,bold,12,brief?8f:10f,1),
            (brief?b.Period.Replace(" ПЕРИОД","-й"):b.Period,font,11,brief?6f:9f,3),(b.Clock,bold,13,brief?7f:9f,4)}
            .Concat(uneven?new[]{(hudMen,bold,11,brief?6f:9f,5)}:Array.Empty<(string,Font,int,float,int)>()).ToArray();
        float Width((string Text,Font F,int Size,float Pad,int Kind)[] ps)=>ps.Sum(p=>p.F.GetStringSize(p.Text,HorizontalAlignment.Left,-1,p.Size).X+p.Pad*2);
        var parts=Parts(false);if(Width(parts)>room)parts=Parts(true);
        float total=Width(parts);
        if(_bugBack==null){_bugBack=UiTheme.Flat(new Color(.02f,.04f,.085f,.94f),10,0,0,new Color(1,1,1,.15f),1);if(!OS.HasFeature("mobile")){_bugBack.ShadowColor=new Color(0,0,0,.48f);_bugBack.ShadowSize=12;_bugBack.ShadowOffset=new Vector2(0,4);}}
        DrawStyleBox(_bugBack,new Rect2(x0,y,total,h));
        DrawRect(new Rect2(x0+8,y+1,Math.Max(0,total-16),1),new Color(1,1,1,.12f));
        float x=x0;int prev=-1;
        foreach(var p in parts)
        {
            float w=p.F.GetStringSize(p.Text,HorizontalAlignment.Left,-1,p.Size).X+p.Pad*2;
            var cell=new Rect2(x,y,w,h);
            if(p.Kind==2)
            {
                var sb=_cellBoxes[2]??=new StyleBoxFlat{BgColor=new Color(.09f,.14f,.24f),AntiAliasing=true};
                DrawStyleBox(sb,new Rect2(x,y+2,w,h-4));
            }
            else if(p.Kind==5)
            {
                var sb=_cellBoxes[5]??=new StyleBoxFlat{BgColor=new Color(UiTheme.Accent,.95f),AntiAliasing=true};
                sb.CornerRadiusTopRight=10;sb.CornerRadiusBottomRight=10;
                DrawStyleBox(sb,cell);
            }
            if(p.Kind==0)
            {
                var strip=_cellBoxes[0]??=new StyleBoxFlat{AntiAliasing=true};
                strip.BgColor=ClubAccent(0);strip.CornerRadiusTopLeft=10;strip.CornerRadiusBottomLeft=10;
                DrawStyleBox(strip,new Rect2(x,y,5,h));
            }
            else if(p.Kind==1)
            {
                var strip=_cellBoxes[1]??=new StyleBoxFlat{AntiAliasing=true};
                strip.BgColor=ClubAccent(1);strip.CornerRadiusTopLeft=0;strip.CornerRadiusBottomLeft=0;
                DrawStyleBox(strip,new Rect2(x+w-4,y+4,4,h-8));
            }
            Color ink=p.Kind switch{3=>new Color(.70f,.80f,.90f),4=>Color.FromHtml("#6ee7ff"),_=>Colors.White};
            DrawString(p.F,new Vector2(x,y+h/2+p.Size*.36f),p.Text,HorizontalAlignment.Center,w,p.Size,ink);
            if(p.Kind==2&&prev==2)DrawRect(new Rect2(x-.5f,y+7,1,h-14),new Color(1,1,1,.22f));
            if(p.Kind==3)DrawRect(new Rect2(x-.5f,y+7,1,h-14),new Color(1,1,1,.14f));
            x+=w;prev=p.Kind;
        }
        LastScorebug=new Rect2(x0,y,total,h);
        return y+h+6;
    }
    internal Rect2 LastScorebug{get;private set;}
    private static Font? hudFont,flashFont;
    private void DrawHud()
    {
        using var _prof = PerfMeter.Scope("схема-HUD");
        var font=UiTheme.Semibold??(hudFont??=GD.Load<Font>("res://assets/reference/fonts/oswald-cyrillic-500-normal.woff2")??ThemeDB.FallbackFont);
        float top=Math.Max(6,DrawScorebug(font));
        // a portrait phone: the call buttons of the pad run along y=50 on the right — the chip goes under them
        if(bug!=null&&minimapTop&&Size.X<=Size.Y*1.3f)top=ShootoutTouch.CallsTop+34;
        if(hudName.Length>0&&Size.X>=220&&Size.Y>=90)
        {
            float w=Math.Min(196,Size.X*.42f);var box=new Rect2(8,top,w,hudPower>.01?42:32);
            if(_hudCard==null){_hudCard=UiTheme.Flat(new Color(.02f,.045f,.09f,.86f),8,0,0,new Color(1,1,1,.12f),1);if(!OS.HasFeature("mobile")){_hudCard.ShadowColor=new Color(0,0,0,.32f);_hudCard.ShadowSize=6;}}
            DrawStyleBox(_hudCard,box);
            if(_hudStripe==null){_hudStripe=new StyleBoxFlat{AntiAliasing=true};_hudStripe.CornerRadiusTopLeft=_hudStripe.CornerRadiusBottomLeft=8;}
            _hudStripe.BgColor=KitFor(hudSide).Jersey;
            DrawStyleBox(_hudStripe,new Rect2(box.Position,new Vector2(4,box.Size.Y)));
            DrawString(font,box.Position+new Vector2(10,15),hudName,HorizontalAlignment.Left,w-16,12,Colors.White);
            _barBg??=UiTheme.Flat(new Color(1,1,1,.14f),3,0,0);
            if(hudEnergy>=0){var bar=new Rect2(box.Position+new Vector2(10,21),new Vector2(w-18,5));float e=(float)Math.Clamp(hudEnergy,0,1);
                _barFill??=UiTheme.Flat(UiTheme.Good,3,0,0);_barFill.BgColor=e>.6f?UiTheme.Good:e>.3f?UiTheme.Gold:UiTheme.Accent;
                DrawStyleBox(_barBg,bar);DrawStyleBox(_barFill,new Rect2(bar.Position,new Vector2(bar.Size.X*e,bar.Size.Y)));}
            if(hudPower>.01){var bar=new Rect2(box.Position+new Vector2(10,31),new Vector2(w-18,5));float pw=(float)Math.Clamp(hudPower,0,1);
                _powFill??=UiTheme.Flat(UiTheme.Gold,3,0,0);_powFill.BgColor=pw>.6f?UiTheme.Accent:UiTheme.Gold;
                DrawStyleBox(_barBg,bar);DrawStyleBox(_powFill,new Rect2(bar.Position,new Vector2(bar.Size.X*pw,bar.Size.Y)));}
        }
        if(hudMen.Length>0&&Size.X>=220&&bug==null){var size=font.GetStringSize(hudMen,HorizontalAlignment.Left,-1,13);var box=new Rect2(Size.X-size.X-20,6,size.X+14,22);
            bool uneven=hudMen.Contains('×')&&hudMen.Split('×') is var m&&m.Length==2&&m[0]!=m[1];
            var menCard=uneven?(_menCardPp??=UiTheme.Flat(new Color(UiTheme.Accent,.92f),8,0,0,new Color(1,1,1,.2f),1)):(_menCardNorm??=UiTheme.Flat(new Color(.02f,.045f,.09f,.84f),8,0,0,new Color(1,1,1,.12f),1));
            DrawStyleBox(menCard,box);
            DrawString(font,box.Position+new Vector2(7,16),hudMen,HorizontalAlignment.Left,-1,13,Colors.White);}
    }
    /// <summary>Over the 3D view (matchView 3d): no ice of its own, only the HUD, the banner and, with matchMinimap, a small 2D rink in the corner.</summary>
    internal bool Overlay3D{get=>overlay3D;set{overlay3D=value;QueueRedraw();}}
    internal bool Minimap{get=>minimap;set{minimap=value;QueueRedraw();}}
    private bool overlay3D,minimap=true;
    // With the touch pads over the lower ice the minimap moves to the top right corner, under the men-on-ice tag.
    internal Rect2 MinimapRect{get{float w=minimapTop?Math.Clamp(Size.X*.19f,100,190):Math.Clamp(Size.X*.24f,110,240);// landscape with the touch pad: top centre, clear of the thumb cluster on the right and the name chip on the left
            if(minimapTop&&Size.X>Size.Y*1.3f){w=Math.Clamp(Size.X*.17f,96,170);return new Rect2((Size.X-w)/2,8,w,w/2);}
            return minimapTop?new Rect2(Size.X-w-8,ShootoutTouch.CallsTop+34,w,w/2):new Rect2(Size.X-w-8,Size.Y-w/2-8,w,w/2);}}
    internal bool MinimapTop{get=>minimapTop;set{minimapTop=value;QueueRedraw();}}private bool minimapTop;
    public override void _Draw()
    {
        using var _prof = PerfMeter.Scope("схема"); 
        Rect2 r;
        if(overlay3D)
        {
            if(!minimap||Size.X<260||Size.Y<150){Marks(null);DrawHud();DrawFlash();return;}
            r=MinimapRect;
        }
        else r=RinkPainter.Fit(Size,4);
        Marks(r);
        if(r.Size.X<8)return;
        using var _p2 = PerfMeter.Scope("схема-игроки");
        string? carrier=frame?["carrier"]?.GetValue<string>();
        bool compact=overlay3D&&r.Size.X<240;
        if(frame?["skaters"] is JsonArray skaters)foreach(var s in skaters)
        {
            if(s?["box"]?.GetValue<bool>()==true||s?["pos"] is not JsonObject p)continue;
            double x=p["x"]?.GetValue<double>()??50,y=p["y"]?.GetValue<double>()??50;string id=s["id"]?.GetValue<string>()??"";
            bool goalie=s["goalie"]?.GetValue<bool>()==true,ctrl=s["ctrl"]?.GetValue<bool>()==true,hasPuck=carrier!=null&&carrier==id;
            int side=s["side"]?.GetValue<int>()??0;double fall=s["fall"] is JsonValue fv&&fv.TryGetValue<double>(out double f)?f:0;
            if(compact)RinkPainter.SkaterCompact(this,r,x,y,KitFor(side),side,goalie,hasPuck,ctrl,fall);
            else
            {
                Vector2? heading=s["dir"] is JsonObject d?new Vector2((float)(d["x"]?.GetValue<double>()??0),(float)(d["y"]?.GetValue<double>()??0)):null;
                RinkPainter.Skater(this,r,x,y,KitFor(side),side,goalie,numbers.GetValueOrDefault(id),hasPuck,ctrl,fall,heading);
            }
        }
        if(frame?["faceoff"]?.GetValue<bool>()==true&&!compact)
        {
            if(frame["official"] is JsonObject o)RinkPainter.Official(this,r,o["x"]?.GetValue<double>()??50,o["y"]?.GetValue<double>()??50);
            else if(frame["puck"] is JsonObject fp)RinkPainter.Official(this,r,(fp["x"]?.GetValue<double>()??50)+1,(fp["y"]?.GetValue<double>()??50)+6);
        }
        if(PositionForAim(aim) is Vector2 target)RinkPainter.Aim(this,r,target,aim?["charge"]?.GetValue<double>()??0);
        if(frame?["puck"] is JsonObject puck)
        {
            if(compact)RinkPainter.PuckCompact(this,r,puck["x"]?.GetValue<double>()??50,puck["y"]?.GetValue<double>()??50);
            else RinkPainter.Puck(this,r,puck["x"]?.GetValue<double>()??50,puck["y"]?.GetValue<double>()??50,puck["h"] is JsonValue hv&&hv.TryGetValue<double>(out double ph)?ph:0);
        }
        DrawHud();DrawFlash();
    }
    private RinkMarkingsLayer? marks;
    public override void _Ready()
    {
        marks=new RinkMarkingsLayer{Name="RinkMarkings",ShowBehindParent=true,MouseFilter=MouseFilterEnum.Ignore};
        AddChild(marks);marks.SetAnchorsPreset(LayoutPreset.FullRect);
    }
    private void Marks(Rect2? r)
    {
        if(marks==null){if(r is Rect2 own)RinkMarkingsLayer.Paint(this,own,overlay3D,Size);return;} // (not in the tree yet: drawn with the rest)
        if(marks.Rink==r&&marks.Overlay==overlay3D)return;
        marks.Rink=r;marks.Overlay=overlay3D;marks.QueueRedraw();
    }
}

/// <summary>
/// The ice and its markings do not change from frame to frame: they are drawn once into a layer behind the rink
/// (ShowBehindParent) and only again when the rink's place or the view changes, not with every frame of the play.
/// </summary>
internal sealed partial class RinkMarkingsLayer : Control
{
    internal Rect2? Rink; internal bool Overlay;
    public override void _Draw(){if(Rink is Rect2 r)Paint(this,r,Overlay,Size);}
    internal static void Paint(CanvasItem c,Rect2 r,bool overlay,Vector2 size)
    {
        if(overlay)
        {
            var bezel=UiTheme.Flat(new Color(.02f,.04f,.085f,.90f),14,0,0,new Color(.52f,.76f,.98f,.24f),1);
            bezel.ShadowColor=new Color(0,0,0,.52f);bezel.ShadowSize=12;bezel.ShadowOffset=new Vector2(0,4);
            c.DrawStyleBox(bezel,r.Grow(4));
            if(r.Size.X>=8)RinkPainter.MarkingsDark(c,r);
        }
        else
        {
            c.DrawRect(new Rect2(Vector2.Zero,size),Color.FromHtml("#07111e"));
            if(r.Size.X>=8)RinkPainter.Markings(c,r);
        }
    }
}
