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
    private readonly HashSet<Key> keys = new();
    private readonly Dictionary<int, int> fingers = new();
    private LiveShootoutRink rink = null!;
    private ShootoutTouch touch = null!;
    private Label score = null!, status = null!, detail = null!;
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
    private int gamepadDevice = -1;
    private float padX, padY, skillX, skillY;
    private Vector2 touchSkillOrigin;
    private double connectionCheck;
    private double accumulator;
    private bool paused, failed, replaying, pausedBeforeReplay, replayPlaying, updatingSeek;
    private double replayTime;
    private const string ControlsHint="WASD/стрелки · Shift рывок · Пробел/J бросок · Q/L/E финт · геймпад: стик, A, X, LB · золото: ваш игрок";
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
        var row=new HBoxContainer();row.AddThemeConstantOverride("separation",6);body.AddChild(row);
        var back=IconButton("back","Выход");back.Name="InteractiveBack";back.FocusMode=FocusModeEnum.None;row.AddChild(back);back.Pressed+=RequestExit;
        score=Label("",16,Colors.White,true);score.Name="InteractiveScore";score.HorizontalAlignment=HorizontalAlignment.Center;score.VerticalAlignment=VerticalAlignment.Center;score.SizeFlagsHorizontal=SizeFlags.ExpandFill;score.ClipText=true;score.AutowrapMode=TextServer.AutowrapMode.Off;
        var scoreCard=new PanelContainer{Name="InteractiveScoreboard",SizeFlagsHorizontal=SizeFlags.ExpandFill};scoreCard.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(UiTheme.Surface,.94f),UiTheme.Radius,10,3,new Color(1,1,1,.06f),1));scoreCard.AddChild(score);row.AddChild(scoreCard);
        pause=Button("Пауза");pause.Name="InteractivePause";pause.FocusMode=FocusModeEnum.None;row.AddChild(pause);pause.Pressed+=PauseControl;
        touchToggle=IconButton("touch","Сенсор");touchToggle.Name="InteractiveTouchToggle";touchToggle.FocusMode=FocusModeEnum.None;row.AddChild(touchToggle);touchToggle.Pressed+=()=>SetTouchVisible(!touch.Visible);
        status=Label("",13,Text);status.Name="InteractiveStatus";if(UiTheme.Semibold!=null)status.AddThemeFontOverride("font",UiTheme.Semibold);status.AutowrapMode=TextServer.AutowrapMode.Off;status.ClipText=true;body.AddChild(status);
        detail=Label(ControlsHint,11,Muted);detail.AutowrapMode=TextServer.AutowrapMode.Off;detail.ClipText=true;body.AddChild(detail);
        var indicators=new HBoxContainer();body.AddChild(indicators);
        attemptsLabel=Label("",11,Muted);attemptsLabel.Name="InteractiveAttempts";attemptsLabel.ClipText=true;attemptsLabel.AutowrapMode=TextServer.AutowrapMode.Off;indicators.AddChild(attemptsLabel);
        charge=Label("",11,Ice);charge.Name="InteractiveCharge";charge.SizeFlagsHorizontal=SizeFlags.ShrinkEnd;indicators.AddChild(charge);
        replayButton=Button("▶ Повтор");replayButton.Name="InteractiveReplay";replayButton.FocusMode=FocusModeEnum.None;replayButton.Disabled=true;indicators.AddChild(replayButton);replayButton.Pressed+=ToggleReplay;
        var helpButton=IconButton("help","Справка");helpButton.Name="InteractiveHelp";helpButton.FocusMode=FocusModeEnum.None;indicators.AddChild(helpButton);
        string helpCopy="Ваша попытка: двигайтесь к воротам. Зажмите и отпустите бросок; направление движения влияет на прицел. Финт — отдельная кнопка. В попытке соперника управляемого игрока нет.\n\nКлавиатура: WASD/стрелки, Shift — рывок, пробел/J — бросок, Q/L/E — финт, Esc/P — пауза.\nГеймпад (упрощённая схема): левый стик — движение, A — бросок, X — финт, LB — рывок, Start — пауза. Правый стик: вверх — бросок, вбок — финт, назад и вверх — замах и бросок. Это не полная NHL-раскладка; переназначение пока недоступно.\nСенсорные зоны можно включить кнопкой «Сенсор». В зоне «Клюшка» проведите вверх для броска, вбок для финта, вниз и вверх для броска с замахом. В настройках можно отключить эту зону или выбрать вариант для левши.\n\nСиние — хозяева (Х), красные — гости (Г). Золотое кольцо — ваш игрок, чёрная точка — шайба, полоска у игрока — направление, голубое кольцо — владелец шайбы. Жёлтая метка на воротах показывает исходный прицел до ошибки броска (не гарантию гола); в 2D высота не показана. ● — гол, ○ — незабитая попытка. Повтор показывает записанные кадры недавних попыток, только в памяти; старые удаляются при достижении лимита. Повтор: R или крестовина вниз — открыть; пробел/A — пауза, стрелки или крестовина влево/вправо — перемотка, вверх/вниз — выбор попытки, Esc/Start/B — закрыть. F1 или Back открывает эту справку, крестовина прокручивает её. После закрытия справки игра остаётся на паузе. После завершения N или Y предлагает новую серию с подтверждением; Esc или B возвращает к выбору команд. Стрелки вверх/вниз или LB/RB прокручивают список попыток. Серия не сохраняется.";
        helpCopy+="\n\nКлавиши и кнопки геймпада переназначаются в настройках: Управление → Клавиатура или Геймпад"+(KeyBindings.IsDefault?".":" (сейчас своя раскладка: бросок — "+KeyBindings.Describe("shoot")+", финт — "+KeyBindings.Describe("deke")+").");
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
        rinkStack.AddChild(rink);rink.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);rink.SetMetadata(metadata);
        replayNav=new HBoxContainer{Name="InteractiveReplayNavigation",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(replayNav);
        replayPrev=Button("◀");replayPrev.Name="InteractiveReplayPrevious";replayPrev.FocusMode=FocusModeEnum.None;replayNav.AddChild(replayPrev);replayPrev.Pressed+=()=>SelectReplay(replayIndex-1);
        replayCount=Label("",11,Ice);replayCount.Name="InteractiveReplayCount";replayCount.SizeFlagsHorizontal=SizeFlags.ShrinkCenter;replayNav.AddChild(replayCount);
        replaySeek=new HSlider{Name="InteractiveReplaySeek",MinValue=0,MaxValue=1,Step=.001,SizeFlagsHorizontal=SizeFlags.ExpandFill,FocusMode=FocusModeEnum.None};replayNav.AddChild(replaySeek);
        replayNext=Button("▶");replayNext.Name="InteractiveReplayNext";replayNext.FocusMode=FocusModeEnum.None;replayNav.AddChild(replayNext);replayNext.Pressed+=()=>SelectReplay(replayIndex+1);
        replaySeek.ValueChanged+=value=>{if(!replaying||updatingSeek)return;var frames=SelectedReplay.Frames;replayTime=frames[0].Time+(frames[^1].Time-frames[0].Time)*value;ShowReplayFrame();};
        var settings=PreviewSettingsStore.Open();
        // transparent pads over the lower part of the ice
        touch=new ShootoutTouch{ Name="InteractiveTouch",CustomMinimumSize=new Vector2(0,110),MouseFilter=MouseFilterEnum.Ignore };rinkStack.AddChild(touch);ShootoutTouch.DockBottom(touch);
        resultScroll=new ScrollContainer{Name="InteractiveResultScroll",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,72),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};body.AddChild(resultScroll);
        resultDetails=Label("",12,Text);resultDetails.Name="InteractiveResultDetails";resultScroll.AddChild(resultDetails);
        restart=Button("Новая серия · N / Y");restart.Name="InteractiveRestart";MakePrimary(restart);restart.CustomMinimumSize=new Vector2(0,34);restart.Visible=false;restart.FocusMode=FocusModeEnum.None;body.AddChild(restart);restart.Pressed+=RequestRestart;
        touch.SetLefty(settings.Get("touchLefty")=="true");touch.SetSkillEnabled(settings.Get("touchSkill")=="true");touch.ApplySettings(settings,110);
        SetMeta(GameAudio.MatchScope,true);GameAudio.EnterMatch(this);
        SetTouchVisible(settings.Get("playTouch")=="on" || (settings.Get("playTouch")=="auto" && OS.HasFeature("mobile")));
        foreach(var ghost in new Button[]{back,touchToggle,helpButton})MakeGhost(ghost);
        GetWindow().FocusExited+=FocusLost; UpdateState();
    }
    public override void _ExitTree() { GetWindow().FocusExited-=FocusLost; }
    private void FocusLost() { if(replaying)EndReplay();if(!paused && !Ended) TogglePause(); else ClearInput(); }
    private bool Ended => state["ended"]?.GetValue<bool>() == true;
    private void ClearInput() { keys.Clear();fingers.Clear();input.Clear();gamepadDevice=-1;padX=padY=skillX=skillY=0;touch.SetState(Vector2.Zero,false,false,false); }
    private void SetTouchVisible(bool visible)
    {
        // Changing layout releases active contacts instead of leaving a stuck action.
        ClearInput();touch.Visible=visible;rink.MinimapTop=visible;touchToggle.TooltipText=visible?"Сенсор ✓":"Сенсор";touchToggle.AddThemeColorOverride("icon_normal_color",visible?Ice:Text);
    }
    private void GamepadDisconnected()
    {
        input.ClearGamepad();gamepadDevice=-1;padX=padY=skillX=skillY=0;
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
        if(!replayPlaying&&replayTime>=frames[^1].Time)replayTime=frames[0].Time;
        replayPlaying=!replayPlaying;pause.Text=replayPlaying?"Пауза повтора":"Играть повтор";ShowReplayFrame();
    }
    private void ToggleReplay()
    {
        if(ModalOpen)return;
        if(replaying){EndReplay();return;}
        if(replay.Frames.Count<2)return;
        pausedBeforeReplay=paused;paused=true;replaying=true;replayPlaying=true;accumulator=0;ClearInput();pause.Disabled=false;pause.Text="Пауза повтора";replayButton.Text="Закрыть повтор";replayNav.Visible=true;if(Ended)restart.Disabled=true;
        SelectReplay(replay.History.Count-1);
    }
    private void EndReplay()
    {
        if(!replaying)return;replaying=false;replayPlaying=false;replayNav.Visible=false;paused=pausedBeforeReplay;accumulator=0;ClearInput();pause.Disabled=Ended||failed;if(Ended&&!failed)restart.Disabled=false;
        pause.Text=paused?"Продолжить":"Пауза";replayButton.Text="▶ Повтор";detail.Text=ControlsHint;UpdateState();
    }
    private InteractiveReplayBuffer.Recording SelectedReplay => replay.History[replayIndex];
    private void SelectReplay(int index)
    {
        if(!replaying||index<0||index>=replay.History.Count)return;
        replayIndex=index;replayTime=SelectedReplay.Frames[0].Time;
        replayPrev.Disabled=index==0;replayNext.Disabled=index==replay.History.Count-1;replayCount.Text=$"{index+1}/{replay.History.Count}";ShowReplayFrame();
    }
    private void SeekReplay(double seconds)
    {
        var frames=SelectedReplay.Frames;replayTime=Math.Clamp(replayTime+seconds,frames[0].Time,frames[^1].Time);ShowReplayFrame();
    }
    private void ShowReplayFrame()
    {
        var selected=SelectedReplay;var frames=selected.Frames;int lo=0,hi=frames.Count-1;
        while(hi-lo>1){int mid=(lo+hi)/2;if(frames[mid].Time<=replayTime)lo=mid;else hi=mid;}
        if(replayTime>=frames[hi].Time)lo=hi;
        rink.SetFrame(frames[lo].Frame);double duration=frames[^1].Time-frames[0].Time;
        updatingSeek=true;replaySeek.Value=duration>0?(replayTime-frames[0].Time)/duration:0;updatingSeek=false;
        status.Text=FormattableString.Invariant($"Повтор · {replayTime-frames[0].Time:0.0} / {duration:0.0} с · реальное движение")+(selected.Truncated?" · начало обрезано":"");
        var attempt=selected.Attempt;int side=attempt?["side"]?.GetValue<int>()??0;
        detail.Text=$"Раунд {attempt?["round"]} · {(side==0?"хозяева":"гости")} · {PlayerName(Str(attempt?["shooter"]))} · {(attempt?["goal"]?.GetValue<bool>()==true?"гол":"не забит")} · запись в памяти";
    }
    public override void _Process(double delta)
    {
        if(replaying){var frames=SelectedReplay.Frames;if(replayPlaying)replayTime=Math.Min(frames[^1].Time,replayTime+Math.Clamp(delta,0,.1));ShowReplayFrame();if(replayPlaying&&replayTime>=frames[^1].Time){replayPlaying=false;pause.Text="Играть повтор";}return;}
        if(paused||failed||Ended)return;
        connectionCheck+=Math.Max(0,delta);
        if(connectionCheck>=.5){connectionCheck=0;if(gamepadDevice>=0&&!Input.GetConnectedJoypads().Contains(gamepadDevice))GamepadDisconnected();}
        // Avoid a spiral after stalls: simulation slows instead of skipping physics or input edges.
        accumulator=Math.Min(accumulator+Math.Clamp(delta,0,.1),.1);
        int count=0;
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
        string home=Str(metadata["home"]?["short"],"Хозяева"),away=Str(metadata["away"]?["short"],"Гости");
        var tally=state["shootout"]?["so"] as JsonArray;
        int h=tally?[0]?.GetValue<int>()??0,a=tally?[1]?.GetValue<int>()??0;
        score.Text=$"Х {home}  {h} : {a}  {away} Г";
        var attempts=state["attempts"] as JsonArray;
        string last="";
        if(attempts is { Count: > 0 }) {var x=attempts[^1]!;last=$" · {PlayerName(Str(x["shooter"]))}: {(x["goal"]?.GetValue<bool>()==true?"гол":"не забит")}";}
        int seen=attempts?.Count??0;
        if(shownAttempts>=0&&seen>shownAttempts&&!replaying&&attempts![^1] is JsonNode done){bool scored=done["goal"]?.GetValue<bool>()==true;int side=done["side"]?.GetValue<int>()??0;
            rink.Flash(scored?"ГОЛ!":"НЕ ЗАБИТ",$"{PlayerName(Str(done["shooter"]))} · {h}:{a}",scored?(rink.KitFor(side).Jersey.Luminance>.85f?rink.KitFor(side).Trim:rink.KitFor(side).Jersey):Color.FromHtml("#93a4bc"),1.6);}
        shownAttempts=seen;
        var live=state["shootout"]?["live"];
        string player=Str(live?["shooter"]);
        int liveSide=live?["side"]?.GetValue<int>()??-1;
        string phase=Ended?(h==a?"Серия завершена без победителя":$"Победитель: {(h>a?home:away)} ({(h>a?"хозяева":"гости")})"):paused?"Пауза":player.Length>0?$"Раунд {live!["round"]} · {(liveSide==userSide?"ваш":"соперник")} {(liveSide==0?"→":"←")} · {PlayerName(player)}":"Подготовка попытки";
        status.Text=phase+last;
        string move=Str(state["hud"]?["move"]);detail.Text=move.Length>0?$"Действие: {move} · ? — управление":ControlsHint;
        var mine=new List<string>();var theirs=new List<string>();
        if(attempts!=null)foreach(var attempt in attempts){if(attempt==null)continue;int side=attempt["side"]?.GetValue<int>()??0;bool goal=attempt["goal"]?.GetValue<bool>()==true;(side==0?mine:theirs).Add(goal?"●":"○");}
        attemptsLabel.Text=$"Х {home}: {string.Join(" ",mine)}     Г {away}: {string.Join(" ",theirs)}";
        double power=state["hud"]?["power"]?.GetValue<double>()??0;charge.Text=power>.01?$"Замах {Math.Round(power*100):0}%":"";
        if(Ended){pause.Disabled=true;detail.Text="R/↓ повтор · N/Y заново · Esc/B выход · ↑/↓, LB/RB список";ClearInput();
            if(!resultShown){
                resultShown=true;touch.Visible=false;touchToggle.Disabled=true;resultScroll.Visible=true;restart.Visible=true;
                var lines=new List<string>();if(attempts!=null)foreach(var x in attempts){if(x==null)continue;int side=x["side"]?.GetValue<int>()??0;string who=PlayerName(Str(x["shooter"]));string result=x["goal"]?.GetValue<bool>()==true?"ГОЛ":"не забит";lines.Add($"Раунд {x["round"]} · {(side==0?"хозяева":"гости")} {(side==0?home:away)} · {who} — {result}");}
                resultDetails.Text=lines.Count==0?"Нет попыток.":string.Join("\n",lines);
            }
        }
    }
    private void UpdateDirection()
    {
        bool H(string id)=>KeyBindings.Held(id,keys);
        int x=(H("right")?1:0)-(H("left")?1:0),y=(H("down")?1:0)-(H("up")?1:0);
        input.SetKeyboardDirection(x,y);
        input.SetAction(0,H("sprint"));input.SetAction(1,H("shoot"));input.SetAction(2,H("deke"));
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
            if(KeyBindings.Is("up",k)||KeyBindings.Is("down",k)||KeyBindings.Is("left",k)||KeyBindings.Is("right",k)||KeyBindings.Is("sprint",k)||KeyBindings.Is("shoot",k)||KeyBindings.Is("deke",k))
            {
                if(!paused&&!failed&&!Ended){if(key.Pressed)keys.Add(k);else keys.Remove(k);UpdateDirection();}
                GetViewport().SetInputAsHandled();return;
            }
        }
        if(e is InputEventJoypadButton button)
        {
            if(button.ButtonIndex==JoyButton.Back&&button.Pressed&&(gamepadDevice<0||gamepadDevice==button.Device)){OpenHelp();GetViewport().SetInputAsHandled();return;}
            if(button.ButtonIndex==JoyButton.Start && button.Pressed && (gamepadDevice<0||gamepadDevice==button.Device))
            {if(replaying)EndReplay();else TogglePause();GetViewport().SetInputAsHandled();return;}
            if(button.Pressed&&(gamepadDevice<0||gamepadDevice==button.Device))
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
            int action=PadBindings.ActionOf(button.ButtonIndex);if(action>2)action=-1;
            if(action<0||paused||failed||Ended)return;
            if(gamepadDevice<0 && button.Pressed)gamepadDevice=button.Device;
            if(gamepadDevice!=button.Device)return;
            input.SetGamepadAction(action,button.Pressed);GetViewport().SetInputAsHandled();return;
        }
        if(replaying||paused||failed||Ended)return;
        if(e is InputEventJoypadMotion motion && motion.Axis is JoyAxis.LeftX or JoyAxis.LeftY or JoyAxis.RightX or JoyAxis.RightY)
        {
            if(gamepadDevice<0 && Math.Abs(motion.AxisValue)>=.18)gamepadDevice=motion.Device;
            if(gamepadDevice!=motion.Device)return;
            if(motion.Axis==JoyAxis.LeftX||motion.Axis==JoyAxis.LeftY){if(motion.Axis==JoyAxis.LeftX)padX=motion.AxisValue;else padY=motion.AxisValue;input.SetGamepadDirection(padX,padY);}
            else {if(motion.Axis==JoyAxis.RightX)skillX=motion.AxisValue;else skillY=motion.AxisValue;input.SetGamepadSkill(skillX,skillY);}
            GetViewport().SetInputAsHandled();return;
        }
        if(e is InputEventScreenTouch screen && touch.Visible)
        {
            if(screen.Pressed){int region=touch.Region(screen.Position);if(region<0||fingers.ContainsKey(screen.Index))return;if((region==0||region==4)&&fingers.ContainsValue(region))return;fingers[screen.Index]=region;GameAudio.Buzz();if(region==0)touch.BeginStick(screen.Position);if(region==4)touchSkillOrigin=touch.LocalPoint(screen.Position);UpdateFinger(screen.Index,screen.Position);}
            else {if(!fingers.TryGetValue(screen.Index,out int region))return;fingers.Remove(screen.Index);if(region==0)input.SetTouchDirection(0,0,false);else if(region==4)input.SetTouchSkill(0,0,false);else input.SetAction(region-1,fingers.ContainsValue(region),true);touch.SetActive(region,fingers.ContainsValue(region));}
            GetViewport().SetInputAsHandled();
        }
        else if(e is InputEventScreenDrag drag && touch.Visible && fingers.ContainsKey(drag.Index)){UpdateFinger(drag.Index,drag.Position);GetViewport().SetInputAsHandled();}
    }
    private void UpdateFinger(int index,Vector2 position)
    {
        int region=fingers[index];
        if(region==0){var vector=touch.Direction(position);input.SetTouchDirection(vector.X,vector.Y,true);touch.SetStick(vector);}
        else if(region==4){var vector=touch.SkillDirection(position,touchSkillOrigin);input.SetTouchSkill(vector.X,vector.Y,true);touch.SetSkill(touchSkillOrigin,vector);}
        else {input.SetAction(region-1,true,true);touch.SetActive(region,true);}
    }
    internal void PrepareForSmoke() { touch.SetSkillEnabled(true);SetTouchVisible(true); }
    internal bool LayoutForCapture()
    {
        if(!paused)TogglePause();
        var bounds=GetViewport().GetVisibleRect();
        var controls=new List<Control>{score,status,detail,attemptsLabel,charge,rink,touch,pause,touchToggle,replayButton,replayNav,replayPrev,replayCount,replaySeek,replayNext,resultScroll,restart};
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
        if(!touch.Visible||touch.Size.X<=0)throw new Exception("Touch layout not ready");touch.SetLefty(true);
        if(touch.Region(touch.GetGlobalTransformWithCanvas()*new Vector2(touch.Size.X*.8f,touch.Size.Y*.5f))!=0)throw new Exception("Left-handed stick not mirrored");
        Vector2 mirroredSkill=touch.GetGlobalTransformWithCanvas()*new Vector2(touch.Size.X*.555f,touch.Size.Y*.5f);
        if(touch.Region(mirroredSkill)!=4)throw new Exception("Left-handed skill stick not mirrored");
        touch.SetSkillEnabled(false);if(touch.Region(mirroredSkill)==4)throw new Exception("Disabled skill region still active");touch.SetSkillEnabled(true);touch.SetLefty(false);
        // Simultaneous touch movement and shot, then release independently.
        Vector2 move=touch.GetGlobalTransformWithCanvas()*new Vector2(touch.Size.X*.27f,touch.Size.Y*.5f);
        Vector2 fire=touch.GetGlobalTransformWithCanvas()*new Vector2(touch.Size.X*.715f,touch.Size.Y*.5f);
        // The default floating stick centres where the finger lands (TouchSettings.tsx), so the finger then slides right.
        Vector2 moveRight=touch.GetGlobalTransformWithCanvas()*new Vector2(touch.Size.X*.33f,touch.Size.Y*.5f);
        _Input(new InputEventScreenTouch{Index=7,Position=move,Pressed=true});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(touch.Floating&&p.RootElement.GetProperty("mx").GetDouble()!=0)throw new Exception("Floating stick did not centre under the finger");
        _Input(new InputEventScreenDrag{Index=7,Position=moveRight});_Input(new InputEventScreenTouch{Index=8,Position=fire,Pressed=true});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(!p.RootElement.GetProperty("shoot").GetBoolean()||p.RootElement.GetProperty("mx").GetDouble()<=0)throw new Exception("Multi-touch press failed");
        _Input(new InputEventScreenTouch{Index=8,Position=fire,Pressed=false});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("shoot").GetBoolean()||p.RootElement.GetProperty("mx").GetDouble()<=0)throw new Exception("Multi-touch release failed");
        _Input(new InputEventScreenTouch{Index=7,Position=move,Pressed=false});ClearInput();
        // A full skill flick can occur between ticks, alongside movement, and a second finger cannot steal it.
        Vector2 skillCenter=touch.GetGlobalTransformWithCanvas()*new Vector2(touch.Size.X*.445f,touch.Size.Y*.5f);
        Vector2 skillUp=touch.GetGlobalTransformWithCanvas()*new Vector2(touch.Size.X*.445f,0);
        _Input(new InputEventScreenTouch{Index=7,Position=move,Pressed=true});_Input(new InputEventScreenDrag{Index=7,Position=moveRight});
        _Input(new InputEventScreenTouch{Index=9,Position=skillCenter,Pressed=true});
        _Input(new InputEventScreenTouch{Index=10,Position=skillCenter,Pressed=true});
        _Input(new InputEventScreenDrag{Index=9,Position=skillUp});_Input(new InputEventScreenTouch{Index=9,Position=skillUp,Pressed=false});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("mx").GetDouble()<=0||p.RootElement.GetProperty("sy").GetDouble()!=0)throw new Exception("Touch skill start failed");
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()>-.9)throw new Exception("Touch skill flick lost");
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=0)throw new Exception("Touch skill release lost");
        _Input(new InputEventScreenTouch{Index=7,Position=move,Pressed=false});ClearInput();
        _Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.LeftX,AxisValue=.7f});
        _Input(new InputEventJoypadButton{Device=7,ButtonIndex=JoyButton.A,Pressed=true});
        _Input(new InputEventJoypadButton{Device=7,ButtonIndex=JoyButton.A,Pressed=false});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(!p.RootElement.GetProperty("shoot").GetBoolean()||p.RootElement.GetProperty("mx").GetDouble()<=0)throw new Exception("Gamepad press failed");
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("shoot").GetBoolean())throw new Exception("Gamepad release failed");
        GamepadDisconnected();using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("mx").GetDouble()!=0)throw new Exception("Gamepad disconnect stuck movement");ClearInput();
        _Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.RightY,AxisValue=-1});_Input(new InputEventJoypadMotion{Device=7,Axis=JoyAxis.RightY,AxisValue=0});
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()>=-.9)throw new Exception("Skill-stick flick lost");
        using(var p=System.Text.Json.JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=0)throw new Exception("Skill-stick release lost");GamepadDisconnected();ClearInput();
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
                if(age==90){_Input(new InputEventScreenTouch{Index=9,Position=skillCenter,Pressed=true});_Input(new InputEventScreenDrag{Index=9,Position=skillCenter+new Vector2(80,0)});_Input(new InputEventScreenTouch{Index=9,Position=skillCenter+new Vector2(80,0),Pressed=false});}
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
    internal void SetFrame(JsonObject? value,JsonObject? marker=null){frame=value;aim=marker;QueueRedraw();}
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
    public override void _Process(double delta){if(flashLeft<=0)return;flashLeft-=Math.Clamp(delta,0,.25);QueueRedraw();}
    private void DrawFlash()
    {
        if(flashLeft<=0||flash.Length==0||Size.X<160||Size.Y<70)return;
        var font=GD.Load<Font>("res://assets/reference/fonts/oswald-cyrillic-700-normal.woff2")??ThemeDB.FallbackFont;
        float a=(float)Math.Clamp(Math.Min(flashLeft/.35,1),0,1),grow=(float)Math.Clamp((2.2-flashLeft)/.18,0,1);
        int big=(int)Math.Clamp(Size.Y*.16f,18,44),small=Math.Max(11,big/3);float h=big+small+18,w=Math.Min(Size.X-24,Math.Max(260,big*7))*(.6f+.4f*grow);
        var box=new Rect2((Size.X-w)/2,(Size.Y-h)/2,w,h);
        var banner=new StyleBoxFlat{BgColor=new Color(.03f,.06f,.11f,.92f*a),BorderColor=new Color(flashColor,.85f*a),ShadowColor=new Color(0,0,0,.45f*a),ShadowSize=18,AntiAliasing=true};
        banner.SetCornerRadiusAll(16);banner.SetBorderWidthAll(0);banner.BorderWidthTop=4;DrawStyleBox(banner,box);
        DrawString(font,box.Position+new Vector2(0,big+4),flash,HorizontalAlignment.Center,w,big,new Color(1,1,1,a));
        if(flashSub.Length>0)DrawString(font,box.Position+new Vector2(0,big+small+10),flashSub,HorizontalAlignment.Center,w,small,new Color(Color.FromHtml("#cfe6f5"),a));
    }
    private void DrawHud()
    {
        var font=GD.Load<Font>("res://assets/reference/fonts/oswald-cyrillic-500-normal.woff2")??ThemeDB.FallbackFont;
        if(hudName.Length>0&&Size.X>=220&&Size.Y>=90)
        {
            float w=Math.Min(190,Size.X*.42f);var box=new Rect2(6,6,w,hudPower>.01?40:30);
            var card=new StyleBoxFlat{BgColor=new Color(.03f,.06f,.11f,.8f),AntiAliasing=true};card.SetCornerRadiusAll(8);DrawStyleBox(card,box);
            var stripe=new StyleBoxFlat{BgColor=KitFor(hudSide).Jersey,AntiAliasing=true};stripe.CornerRadiusTopLeft=stripe.CornerRadiusBottomLeft=8;DrawStyleBox(stripe,new Rect2(box.Position,new Vector2(4,box.Size.Y)));
            DrawString(font,box.Position+new Vector2(9,14),hudName,HorizontalAlignment.Left,w-14,12,Colors.White);
            if(hudEnergy>=0){var bar=new Rect2(box.Position+new Vector2(9,20),new Vector2(w-16,5));float e=(float)Math.Clamp(hudEnergy,0,1);
                DrawRect(bar,new Color(1,1,1,.14f));DrawRect(new Rect2(bar.Position,new Vector2(bar.Size.X*e,bar.Size.Y)),e>.6f?Color.FromHtml("#3ddc84"):e>.3f?Color.FromHtml("#ffd23f"):Color.FromHtml("#ff5a4f"));}
            if(hudPower>.01){var bar=new Rect2(box.Position+new Vector2(9,30),new Vector2(w-16,5));float pw=(float)Math.Clamp(hudPower,0,1);
                DrawRect(bar,new Color(1,1,1,.14f));DrawRect(new Rect2(bar.Position,new Vector2(bar.Size.X*pw,bar.Size.Y)),pw>.6f?Color.FromHtml("#ff3b30"):Color.FromHtml("#ffd23f"));}
        }
        if(hudMen.Length>0&&Size.X>=220){var size=font.GetStringSize(hudMen,HorizontalAlignment.Left,-1,13);var box=new Rect2(Size.X-size.X-20,6,size.X+14,22);
            var menCard=new StyleBoxFlat{BgColor=hudMen.Contains('×')&&hudMen.Split('×') is var m&&m.Length==2&&m[0]!=m[1]?new Color(UiTheme.Accent,.9f):new Color(.03f,.06f,.11f,.8f),AntiAliasing=true};menCard.SetCornerRadiusAll(8);DrawStyleBox(menCard,box);
            DrawString(font,box.Position+new Vector2(7,16),hudMen,HorizontalAlignment.Left,-1,13,Colors.White);}
    }
    /// <summary>Over the 3D view (matchView 3d): no ice of its own, only the HUD, the banner and, with matchMinimap, a small 2D rink in the corner.</summary>
    internal bool Overlay3D{get=>overlay3D;set{overlay3D=value;QueueRedraw();}}
    internal bool Minimap{get=>minimap;set{minimap=value;QueueRedraw();}}
    private bool overlay3D,minimap=true;
    // With the touch pads over the lower ice the minimap moves to the top right corner, under the men-on-ice tag.
    internal Rect2 MinimapRect{get{float w=minimapTop?Math.Clamp(Size.X*.19f,100,190):Math.Clamp(Size.X*.24f,110,240);return minimapTop?new Rect2(Size.X-w-8,36,w,w/2):new Rect2(Size.X-w-8,Size.Y-w/2-8,w,w/2);}}
    internal bool MinimapTop{get=>minimapTop;set{minimapTop=value;QueueRedraw();}}private bool minimapTop;
    public override void _Draw()
    {
        Rect2 r;
        if(overlay3D)
        {
            if(!minimap||Size.X<260||Size.Y<150){DrawHud();DrawFlash();return;}
            r=MinimapRect;DrawRect(r.Grow(3),new Color(.04f,.08f,.13f,.72f));
        }
        else{DrawRect(new Rect2(Vector2.Zero,Size),Color.FromHtml("#0a1828"));r=RinkPainter.Fit(Size,4);}
        if(r.Size.X<8)return;
        RinkPainter.Markings(this,r);
        string? carrier=frame?["carrier"]?.GetValue<string>();
        if(frame?["skaters"] is JsonArray skaters)foreach(var s in skaters)
        {
            if(s?["box"]?.GetValue<bool>()==true||s?["pos"] is not JsonObject p)continue;
            double x=p["x"]?.GetValue<double>()??50,y=p["y"]?.GetValue<double>()??50;string id=s["id"]?.GetValue<string>()??"";
            bool goalie=s["goalie"]?.GetValue<bool>()==true,ctrl=s["ctrl"]?.GetValue<bool>()==true,hasPuck=carrier!=null&&carrier==id;
            int side=s["side"]?.GetValue<int>()??0;double fall=s["fall"] is JsonValue fv&&fv.TryGetValue<double>(out double f)?f:0;
            Vector2? heading=s["dir"] is JsonObject d?new Vector2((float)(d["x"]?.GetValue<double>()??0),(float)(d["y"]?.GetValue<double>()??0)):null;
            RinkPainter.Skater(this,r,x,y,KitFor(side),side,goalie,numbers.GetValueOrDefault(id),hasPuck,ctrl,fall,heading);
        }
        if(frame?["faceoff"]?.GetValue<bool>()==true)
        {
            if(frame["official"] is JsonObject o)RinkPainter.Official(this,r,o["x"]?.GetValue<double>()??50,o["y"]?.GetValue<double>()??50);
            else if(frame["puck"] is JsonObject fp)RinkPainter.Official(this,r,(fp["x"]?.GetValue<double>()??50)+1,(fp["y"]?.GetValue<double>()??50)+6);
        }
        if(PositionForAim(aim) is Vector2 target)RinkPainter.Aim(this,r,target,aim?["charge"]?.GetValue<double>()??0);
        if(frame?["puck"] is JsonObject puck)RinkPainter.Puck(this,r,puck["x"]?.GetValue<double>()??50,puck["y"]?.GetValue<double>()??50,puck["h"] is JsonValue hv&&hv.TryGetValue<double>(out double ph)?ph:0);
        DrawHud();DrawFlash();
    }
}

/// <summary>Independent movement, optional floating skill stick, and three action regions.</summary>
internal partial class ShootoutTouch : Control
{
    private Vector2 stick, skill, skillOrigin;
    private bool lefty, skillEnabled, passEnabled;
    internal void SetLefty(bool value){lefty=value;QueueRedraw();}
    internal void SetSkillEnabled(bool value){skillEnabled=value;QueueRedraw();}
    internal void SetPassEnabled(bool value){passEnabled=value;QueueRedraw();}
    private readonly bool[] active = new bool[6];
    private int[] Regions => skillEnabled ? (passEnabled ? new[]{0,1,2,3,4,5} : new[]{0,1,2,3,4}) : (passEnabled ? new[]{0,1,2,3,5} : new[]{0,1,2,3});
    private float scale=1,shiftX,shiftY,opacity=1;private bool solid,floating;private Vector2? stickOrigin;
    /// <summary>Anchors the pads to the bottom of their parent (the rink stack); the height comes from the touch settings.</summary>
    internal static void DockBottom(ShootoutTouch t)
    {
        t.AnchorLeft=0;t.AnchorRight=1;t.AnchorTop=1;t.AnchorBottom=1;t.OffsetLeft=t.OffsetRight=t.OffsetTop=t.OffsetBottom=0;
        t.GrowVertical=GrowDirection.Begin;t.GrowHorizontal=GrowDirection.Both;
    }
    /// <summary>The period HUD on a narrow screen: action buttons in a 2×2 grid instead of one row.</summary>
    internal bool GridActions{get=>gridActions;set{gridActions=value;QueueRedraw();}}private bool gridActions;
    internal float ButtonScale=>scale;internal bool Floating=>floating;internal Vector2 Shift=>new(shiftX,shiftY);
    /// <summary>The touch settings (TouchSettings.tsx): button size, opacity, a floating or fixed stick, the shift from the edges.</summary>
    internal void ApplySettings(PreviewSettingsStore settings,float baseHeight)
    {
        scale=float.Parse(settings.Get("touchSize"),System.Globalization.CultureInfo.InvariantCulture);
        string alpha=settings.Get("touchAlpha");opacity=alpha=="faint"?.45f:1f;solid=alpha=="solid";Modulate=new Color(1,1,1,opacity);
        floating=settings.Get("touchStick")=="float";
        shiftX=int.Parse(settings.Get("touchShiftX"));shiftY=Math.Min(int.Parse(settings.Get("touchShiftY")),60);
        CustomMinimumSize=new Vector2(0,baseHeight*scale+shiftY);QueueRedraw();
    }
    // The action buttons move in from their screen edge by the X shift; the whole strip rises by the Y shift.
    private Rect2 Area(int region)
    {
        float sx=Math.Min(shiftX,Size.X*.25f),w=Math.Max(40,Size.X-sx),h=Math.Max(30,Size.Y-Math.Min(shiftY,Size.Y*.4f));
        float movement=skillEnabled ? .34f : .43f, start=skillEnabled ? .55f : .43f, each=w*(1-start)/(passEnabled?4:3);
        int action=region==5?3:region-1;
        var r=region==0?new Rect2(4,4,w*movement-8,h-8):region==4?new Rect2(w*movement+3,4,w*(start-movement)-6,h-8):new Rect2(w*start+action*each+3,4,each-6,h-8);
        if(region!=0&&region!=4&&GridActions&&Size.X<560)
        {
            // Narrow (portrait phone): the actions as a 2×2 grid — sprint · deke over shoot · pass (shoot spans the row without pass).
            float x0=w*start,cw=(w-x0)/2,ch=h/2;
            int col=action is 2 or 3?1:0,row=action is 1 or 3?1:0;
            r=action==1&&!passEnabled?new Rect2(x0+3,4+ch,w-x0-6,ch-8):new Rect2(x0+col*cw+3,4+row*ch,cw-6,ch-8);
        }
        if(lefty)r.Position=new Vector2(Size.X-r.End.X,r.Position.Y);
        return r;
    }
    // Test the actual, possibly scaled viewport geometry, including disabled skill and both hands.
    internal void ValidateRegions()
    {
        bool oldLefty=lefty,oldSkill=skillEnabled,oldPass=passEnabled;
        try
        {
            foreach(bool enabled in new[]{false,true})foreach(bool left in new[]{false,true})foreach(bool pass in new[]{false,true})
            {
                skillEnabled=enabled;lefty=left;passEnabled=pass;int[] regions=Regions;
                for(int index=0;index<regions.Length;index++)
                {
                    int i=regions[index];Rect2 r=Area(i);
                    if(r.Size.X<=0||r.Size.Y<=0||r.Position.X<0||r.Position.Y<0||r.End.X>Size.X||r.End.Y>Size.Y)throw new Exception("Touch region out of bounds");
                    for(int j=0;j<index;j++)if(r.Intersects(Area(regions[j])))throw new Exception("Touch regions overlap");
                    Vector2 center=GetGlobalTransformWithCanvas()*(r.Position+r.Size/2);
                    if(Region(center)!=i)throw new Exception("Touch region not reachable");
                }
            }
        }
        finally {lefty=oldLefty;skillEnabled=oldSkill;passEnabled=oldPass;}
    }
    internal Vector2 LocalPoint(Vector2 global) => GetGlobalTransformWithCanvas().AffineInverse()*global;
    internal int Region(Vector2 global){var p=LocalPoint(global);foreach(int i in Regions)if(Area(i).HasPoint(p))return i;return -1;}
    /// <summary>A finger lands on the movement zone: a floating stick centres there, a fixed one stays in the zone's middle.</summary>
    internal void BeginStick(Vector2 global){stickOrigin=floating?LocalPoint(global):null;}
    internal Vector2 Direction(Vector2 global)
    {
        var r=Area(0);var v=LocalPoint(global)-(stickOrigin??(r.Position+r.Size/2));float radius=Math.Max(1,Math.Min(r.Size.X,r.Size.Y)*.40f);return (v/radius).LimitLength(1);
    }
    internal Vector2 SkillDirection(Vector2 global,Vector2 origin)
    {
        var r=Area(4);float radius=Math.Max(1,Math.Min(r.Size.X,r.Size.Y)*.40f);return ((LocalPoint(global)-origin)/radius).LimitLength(1);
    }
    internal void SetStick(Vector2 value){stick=value;active[0]=true;QueueRedraw();}
    internal void SetSkill(Vector2 origin,Vector2 value){skillOrigin=origin;skill=value;active[4]=true;QueueRedraw();}
    internal void SetActive(int region,bool value){active[region]=value;if(region==0&&!value){stick=Vector2.Zero;stickOrigin=null;}if(region==4&&!value)skill=Vector2.Zero;QueueRedraw();}
    internal void SetState(Vector2 value,bool sprint,bool shoot,bool deke){stick=value;stickOrigin=null;active[0]=false;active[1]=sprint;active[2]=shoot;active[3]=deke;active[4]=false;active[5]=false;skill=Vector2.Zero;QueueRedraw();}
    public override void _Draw()
    {
        var font=GD.Load<Font>("res://assets/reference/fonts/oswald-cyrillic-500-normal.woff2")??ThemeDB.FallbackFont;
        // Transparent controls over the ice: a ring stick, round glass buttons with a thin coloured rim. The hit areas
        // stay the full regions (bigger than what is drawn), so a thumb that lands near a button still presses it.
        var outline=new Color(0,0,0,.4f);
        foreach(int i in Regions)
        {
            var r=Area(i);
            var tone=i switch {1=>UiTheme.Gold,2=>UiTheme.Accent,3=>Color.FromHtml("#b49cf5"),5=>PreviewUi.Ice,_=>Colors.White};
            float glass=solid?.5f:.08f;
            int big=(int)Math.Round(12*Math.Min(1.3f,scale)),small=(int)Math.Round(10*Math.Min(1.3f,scale));
            if(i==0||i==4)
            {
                Vector2 c=i==4&&active[4]?skillOrigin:i==0&&stickOrigin is Vector2 o?o:r.Position+r.Size/2;Vector2 v=i==0?stick:skill;
                float rad=Math.Max(18,Math.Min(r.Size.X,r.Size.Y)*.40f);
                DrawCircle(c,rad,new Color(.04f,.08f,.14f,active[i]?glass+.1f:glass));
                DrawArc(c,rad,0,Mathf.Tau,48,new Color(1,1,1,active[i]?.75f:.4f),2,true);
                var knob=c+v*rad*.85f;float kr=Math.Max(9,rad*.36f);
                DrawCircle(knob+new Vector2(0,1.5f),kr,new Color(0,0,0,.25f));
                DrawCircle(knob,kr,new Color(active[i]?PreviewUi.Ice:Colors.White,active[i]?.9f:.5f));
                string caption=i==0?(floating?"ДВИЖЕНИЕ · где коснулись":"ДВИЖЕНИЕ"):"КЛЮШКА";
                var at=new Vector2(r.Position.X,Math.Max(r.Position.Y+small+2,c.Y-rad-6));
                DrawStringOutline(font,at,caption,HorizontalAlignment.Center,r.Size.X,small,3,outline);
                DrawString(font,at,caption,HorizontalAlignment.Center,r.Size.X,small,new Color(1,1,1,.8f));
                continue;
            }
            var center=r.Position+r.Size/2;float radius=Math.Clamp(Math.Min(r.Size.X,r.Size.Y)*.42f,18,52);
            DrawCircle(center,radius,active[i]?new Color(tone,.42f):new Color(.04f,.08f,.14f,glass));
            DrawArc(center,radius,0,Mathf.Tau,40,new Color(tone,active[i]?1f:.75f),active[i]?3:2,true);
            string text=i switch {1=>"РЫВОК",2=>"БРОСОК",3=>"ФИНТ",_=>"ПАС"};
            int size=(int)Math.Min(big,Math.Max(9,radius*.36f));
            var pos=new Vector2(center.X-radius,center.Y+size*.36f);
            DrawStringOutline(font,pos,text,HorizontalAlignment.Center,radius*2,size,3,outline);
            DrawString(font,pos,text,HorizontalAlignment.Center,radius*2,size,Colors.White);
        }
    }
}
