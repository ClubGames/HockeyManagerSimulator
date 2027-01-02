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
    private readonly JsonElement data;private readonly string home,away,homeId,awayId;private readonly RinkTimeline timeline;private readonly JsonElement[] events;private readonly bool shootout,canCoach,advanced,userHome,canSwapLines,standalone;private bool timeoutUsed,pressActive,protectActive,shortBench;private string activeFore,activeStyle,backupName;private readonly JsonElement players;private JsonElement manualEmptyData,benchAfter,activeLineup,shotsAfter;private readonly List<JsonElement> shownShots=new();private VBoxContainer? shotHost;private CareerShotMap? shotMap;private CareerRevealedLog eventLog=null!;private bool manualEmpty,benchDirty=true,backupAvailable=true;private Button? pullButton,goalieButton,benchButton,timeoutButton,pressButton,protectButton;private OptionButton? foreChoice,styleChoice;private Label? goalieStatus,backupLabel,ppFirstLabel,ppSecondLabel,manpowerLabel,liveGoalies;private readonly List<Label> forwardLabels=new(),defenceLabels=new();private readonly List<Button> coachButtons=new();
    private readonly int[] score=new int[2];private readonly Dictionary<int,string>[] attempts={new(),new()};private JsonElement live,liveAfter;private double clock,start,end,blockDuration,soClock,speed;private int index;private bool playing=true,finished;
    private VBoxContainer replayArea=null!,replayButtons=null!;internal VBoxContainer ReplayHost {get;private set;}=null!;internal Label ReplayStatus {get;private set;}=null!;
    // Device settings that shape the live view (settings.ts): autoReplay — which revealed goals open their replay by
    // themselves; matchAdvice — at a whistle the view pauses with a bench recommendation; matchRink2d — the rink
    // under the match centre (the toggle beside the playback buttons still shows or hides it).
    private string autoReplay;private bool adviceOn;private bool rinkShown,liveTick;private JsonElement? autoGoal;private bool whistle;
    private PanelContainer? advicePanel;private Label? adviceTitle,adviceText,adviceTimer;private HFlowContainer? adviceActions;private double adviceLeft;
    /// <summary>Recommendations already offered, per match (survives the playback being rebuilt after a coach decision).</summary>
    private static readonly HashSet<string> AdviceDone=new();
    private const double AdviceSeconds=15;
    private readonly Queue<string> recent=new();private Label scoreLabel=null!,clockLabel=null!,feed=null!,soLabel=null!,liveLabel=null!,periodsLabel=null!,homeAttempts=null!,awayAttempts=null!;private Button play=null!,continueButton=null!;private PeriodRink? rink;private Label? rinkNote;
    internal event Action? Completed;
    internal event Action<double>? CheckpointRequested;
    internal event Action<double,string>? CoachingRequested;
    internal event Action<JsonElement>? ReplayRequested;
    internal CareerPeriodPlayback(JsonElement data,string home,string away,string homeId,string awayId,double? position=null,bool canCoach=false,bool timeoutUsed=false,bool pressActive=false,bool protectActive=false,bool advanced=false,string activeFore="balanced",string activeStyle="balanced",bool shortBench=false,string backupName="",bool userHome=true,bool canSwapLines=false,JsonElement players=default,PreviewSettingsStore? settings=null,bool standalone=false)
    {
        var store=settings??PreviewSettingsStore.Open();speed=store.PlaybackSpeed("matchSpeed");
        autoReplay=store.Get("autoReplay");adviceOn=store.Get("matchAdvice")=="true";rinkShown=store.Get("matchRink2d")=="true";
        this.standalone=standalone;this.data=data;this.home=home;this.away=away;this.homeId=homeId;this.awayId=awayId;this.canCoach=canCoach;this.timeoutUsed=timeoutUsed;this.pressActive=pressActive;this.protectActive=protectActive;this.advanced=advanced;this.activeFore=activeFore;this.activeStyle=activeStyle;this.shortBench=shortBench;this.backupName=backupName;this.userHome=userHome;this.canSwapLines=canSwapLines;this.players=players;shootout=data.GetProperty("kind").GetString()=="so";
        start=data.GetProperty("start").GetDouble();end=data.GetProperty("end").GetDouble();blockDuration=data.TryGetProperty("blockDuration",out var dur)?dur.GetDouble():Math.Max(0,end-start);clock=start;
        if(data.TryGetProperty("liveBefore",out var initial))live=initial;if(data.TryGetProperty("liveAfter",out var after))liveAfter=after;
        if(data.TryGetProperty("benchAfter",out var benchStates))benchAfter=benchStates;
        if(data.TryGetProperty("shotsAfter",out var shotStates))shotsAfter=shotStates;
        if(data.TryGetProperty("shotsBefore",out var shotHistory)&&shotHistory.ValueKind==JsonValueKind.Array)foreach(var shot in shotHistory.EnumerateArray())shownShots.Add(shot.Clone());
        if(data.TryGetProperty("benchBefore",out var initialBench)&&initialBench.ValueKind==JsonValueKind.Object)ReadBench(initialBench);
        if(data.TryGetProperty("manualEmpty",out manualEmptyData)&&manualEmptyData.ValueKind==JsonValueKind.Object)manualEmpty=manualEmptyData.GetProperty("before").GetBoolean();
        var before=data.GetProperty("before");score[0]=before[0].GetInt32();score[1]=before[1].GetInt32();events=data.GetProperty("events").EnumerateArray().Select(e=>e.Clone()).ToArray();
        if(position.HasValue){if(shootout)soClock=Math.Clamp(position.Value,0,Math.Max(0,events.Length-1));else clock=Math.Clamp(start+position.Value,start,end);playing=false;}timeline=new RinkTimeline(data.GetProperty("timeline"));
        Name="CareerPeriodPlayback";SizeFlagsHorizontal=SizeFlags.ExpandFill;
    }
    private static string S(JsonElement e,string key)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    private void ReadBench(JsonElement bench)
    {
        benchDirty=true;activeFore=S(bench,"forecheck");activeStyle=S(bench,"style");shortBench=bench.TryGetProperty("shortBench",out var shortValue)&&shortValue.ValueKind==JsonValueKind.True;
        timeoutUsed=bench.TryGetProperty("timeoutUsed",out var used)&&used.ValueKind==JsonValueKind.True;
        pressActive=activeFore=="aggressive"&&activeStyle=="shoot";protectActive=activeFore=="trap"&&activeStyle=="cycle"&&shortBench;
        backupAvailable=!bench.TryGetProperty("backupAvailable",out var available)||available.ValueKind==JsonValueKind.True;
        if(bench.TryGetProperty("lineup",out var lineup)&&lineup.ValueKind==JsonValueKind.Object){activeLineup=lineup;string id=S(lineup,"backupG");backupName=id.Length>0&&players.ValueKind==JsonValueKind.Object&&players.TryGetProperty(id,out var player)?S(player,"name"):"";}
    }
    private void RefreshBench()
    {
        if(!benchDirty)return;benchDirty=false;
        if(pressButton!=null)pressButton.Disabled=pressActive;if(protectButton!=null)protectButton.Disabled=protectActive;if(timeoutButton!=null)timeoutButton.Disabled=timeoutUsed;
        if(benchButton!=null)benchButton.Text=shortBench?"Вернуть четвёртое звено":"Играть в три звена";
        if(goalieButton!=null){goalieButton.Disabled=backupName.Length==0||!backupAvailable;goalieButton.Text=backupName.Length>0&&backupAvailable?"Сменить вратаря":"Запасной вратарь недоступен";}
        if(backupLabel!=null)backupLabel.Text=backupName.Length>0?"Запасной вратарь: "+backupName+(backupAvailable?"":" · недоступен"):"Запасной вратарь недоступен";
        void Select(OptionButton? picker,string key){if(picker==null)return;for(int i=0;i<picker.ItemCount;i++)if(picker.GetItemMetadata(i).AsString()==key){picker.Select(i);return;}}
        Select(foreChoice,activeFore);Select(styleChoice,activeStyle);
        string Players(JsonElement ids)=>string.Join(" · ",ids.EnumerateArray().Select(x=>{string id=x.ValueKind==JsonValueKind.String?x.GetString()??"":"";return id.Length>0&&players.ValueKind==JsonValueKind.Object&&players.TryGetProperty(id,out var p)?S(p,"name"):"—";}));
        if(activeLineup.ValueKind!=JsonValueKind.Object)return;
        if(activeLineup.TryGetProperty("F",out var forwards)&&forwards.ValueKind==JsonValueKind.Array)for(int i=0;i<Math.Min(forwardLabels.Count,forwards.GetArrayLength());i++)forwardLabels[i].Text=$"Нападение {i+1}: {Players(forwards[i])}";
        if(activeLineup.TryGetProperty("D",out var defence)&&defence.ValueKind==JsonValueKind.Array)for(int i=0;i<Math.Min(defenceLabels.Count,defence.GetArrayLength());i++)defenceLabels[i].Text=$"Защита {i+1}: {Players(defence[i])}";
        if(ppFirstLabel!=null&&activeLineup.TryGetProperty("pp1",out var pp1)&&pp1.ValueKind==JsonValueKind.Array)ppFirstLabel.Text="Большинство 1: "+Players(pp1);
        if(ppSecondLabel!=null&&activeLineup.TryGetProperty("pp2",out var pp2)&&pp2.ValueKind==JsonValueKind.Array)ppSecondLabel.Text="Большинство 2: "+Players(pp2);
    }
    /// <summary>Club kits for the rink (set before the playback enters the tree).</summary>
    internal RinkPainter.Kit[]? RinkKits{get;set;}
    private string? ShirtNumber(string id)=>players.ValueKind==JsonValueKind.Object&&players.TryGetProperty(id,out var p)&&p.ValueKind==JsonValueKind.Object&&p.TryGetProperty("number",out var n)&&n.ValueKind==JsonValueKind.Number?n.GetRawText():null;
    public override void _Ready()
    {
        GameAudio.EnterMatch(this);
        AddThemeConstantOverride("separation",8);
        var scoreCard=PanelBox(this,"СЧЁТ И ВРЕМЯ");
        var scoreTop=new HFlowContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};scoreTop.AddThemeConstantOverride("h_separation",10);scoreTop.AddThemeConstantOverride("v_separation",4);scoreCard.AddChild(scoreTop);
        scoreLabel=Label("",24,Ice,true);scoreLabel.Name="PeriodScore";scoreLabel.AutowrapMode=TextServer.AutowrapMode.Off;scoreLabel.ClipText=false;scoreLabel.TextOverrunBehavior=TextServer.OverrunBehavior.NoTrimming;scoreLabel.SizeFlagsHorizontal=SizeFlags.ExpandFill;scoreTop.AddChild(scoreLabel);
        clockLabel=Label("",12,Muted);clockLabel.Name="PeriodClock";clockLabel.AutowrapMode=TextServer.AutowrapMode.Off;clockLabel.ClipText=false;clockLabel.TextOverrunBehavior=TextServer.OverrunBehavior.NoTrimming;clockLabel.SizeFlagsHorizontal=SizeFlags.ShrinkEnd;clockLabel.SizeFlagsVertical=SizeFlags.ShrinkCenter;scoreTop.AddChild(clockLabel);
        if(!shootout){manpowerLabel=Label("",11,Ice);manpowerLabel.Name="PeriodManpower";scoreCard.AddChild(manpowerLabel);}
        soLabel=Label(shootout?"Буллиты: 0 : 0":"",12,Ice);soLabel.Name="ShootoutTally";soLabel.Visible=shootout;scoreCard.AddChild(soLabel);
        if(shootout){homeAttempts=Label("",12,Text);homeAttempts.Name="ShootoutHome";scoreCard.AddChild(homeAttempts);awayAttempts=Label("",12,Text);awayAttempts.Name="ShootoutAway";scoreCard.AddChild(awayAttempts);}
        scoreCard.AddChild(Label(shootout?"Серия буллитов показывается по попыткам.":canCoach?"Схематическая реконструкция по событиям. Решение тренера пересчитывает непоказанную часть периода.":"Схематическая реконструкция по событиям; повторы голов генерируются в 3D/2D (боты × боты).",11,Muted));
        if(!shootout){rink=new PeriodRink();rink.Name="PeriodRink";rink.Number=ShirtNumber;if(RinkKits!=null)rink.Kits=RinkKits;rink.Visible=rinkShown;AddChild(rink);rinkNote=Label("Тёмная форма — хозяева, светлая — гости · номера на игроках · кольцо — точка шайбы на льду",11,Muted);rinkNote.Visible=rinkShown;AddChild(rinkNote);}
        advicePanel=new PanelContainer{Name="PeriodAdvice",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};AddChild(advicePanel);
        {var box=new VBoxContainer();box.AddThemeConstantOverride("separation",6);advicePanel.AddChild(box);box.AddChild(Label("СОВЕТ ШТАБА · МАТЧ НА ПАУЗЕ",11,Accent,true));adviceTitle=Label("",17,Text,true);box.AddChild(adviceTitle);adviceText=Label("",12,Text);box.AddChild(adviceText);adviceActions=new HFlowContainer{Name="PeriodAdviceActions"};box.AddChild(adviceActions);adviceTimer=Label("",11,Muted);box.AddChild(adviceTimer);}

        var barCard=PanelBox(this,"УПРАВЛЕНИЕ ПРОСМОТРОМ");
        var controls=new HFlowContainer();controls.AddThemeConstantOverride("h_separation",6);controls.AddThemeConstantOverride("v_separation",6);barCard.AddChild(controls);
        play=Button(playing?"Пауза":"Продолжить просмотр");play.Name="PeriodPlay";play.CustomMinimumSize=new Vector2(0,44);MakePrimary(play);controls.AddChild(play);play.Pressed+=()=>{playing=!playing;if(playing)CloseAdvice();play.Text=playing?"Пауза":"Продолжить просмотр";};
        if(rink!=null){var rinkToggle=Button(rinkShown?"Скрыть площадку":"Показать площадку");rinkToggle.Name="PeriodRinkToggle";rinkToggle.CustomMinimumSize=new Vector2(0,42);controls.AddChild(rinkToggle);rinkToggle.Pressed+=()=>{rinkShown=!rinkShown;rink.Visible=rinkShown;if(rinkNote!=null)rinkNote.Visible=rinkShown;rinkToggle.Text=rinkShown?"Скрыть площадку":"Показать площадку";};}
        foreach(var (value,title) in new[]{(1.0,"1×"),(2.0,"2×"),(4.0,"4×"),(8.0,"8×")}){var b=Button(title);b.Name="PeriodSpeed_"+value.ToString(System.Globalization.CultureInfo.InvariantCulture);b.CustomMinimumSize=new Vector2(48,42);controls.AddChild(b);b.Pressed+=()=>{speed=value;clockLabel.Text=ClockText();};}
        if(!standalone){var save=Button("Сохранить позицию");save.Name="PeriodSave";save.CustomMinimumSize=new Vector2(0,42);controls.AddChild(save);save.Pressed+=()=>CheckpointRequested?.Invoke(shootout?soClock:Math.Max(0,clock-start));}
        continueButton=Button("К перерыву / результату");continueButton.Name="PeriodContinue";continueButton.CustomMinimumSize=new Vector2(0,44);continueButton.SizeFlagsHorizontal=SizeFlags.ExpandFill;continueButton.Disabled=true;barCard.AddChild(continueButton);continueButton.Pressed+=()=>Completed?.Invoke();

        var statsCard=PanelBox(this,"СТАТИСТИКА И ЛЕНТА");
        liveLabel=Label("",12,Text);liveLabel.Name="PeriodLiveStats";statsCard.AddChild(liveLabel);
        if(!shootout){liveGoalies=Label("",11,Muted);liveGoalies.Name="PeriodGoalieStats";statsCard.AddChild(liveGoalies);}
        periodsLabel=Label("",11,Muted);periodsLabel.Name="PeriodScores";statsCard.AddChild(periodsLabel);
        feed=Label("",12,Text);feed.Name="PeriodFeed";statsCard.AddChild(feed);
        eventLog=new CareerRevealedLog(shootout:shootout,homeId:homeId,awayId:awayId,home:home,away:away);statsCard.AddChild(eventLog);
        if(!shootout&&shotsAfter.ValueKind==JsonValueKind.Array)
        {
            var toggle=Button("Карта показанных бросков · xG");toggle.Name="PeriodShotMapToggle";toggle.CustomMinimumSize=new Vector2(0,40);statsCard.AddChild(toggle);
            shotHost=new VBoxContainer{Name="PeriodShotMapHost",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};statsCard.AddChild(shotHost);
            toggle.Pressed+=()=>{if(shotHost.Visible){shotHost.Visible=false;return;}shotHost.Visible=true;SyncShotMap();};
        }

        {
            replayArea=new VBoxContainer{Name="PeriodReplayArea",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};AddChild(replayArea);
            var replayCard=PanelBox(replayArea,shootout?"ПОВТОРЫ ПОКАЗАННЫХ БУЛЛИТОВ":"ПОВТОРЫ ПОКАЗАННЫХ ГОЛОВ");
            replayCard.AddChild(Label("Открытие повтора ставит просмотр на паузу. Следующие события не показываются.",11,Muted));
            replayButtons=new VBoxContainer{Name="PeriodReplayButtons",SizeFlagsHorizontal=SizeFlags.ExpandFill};replayCard.AddChild(replayButtons);
            ReplayStatus=Label("",11,Muted);ReplayStatus.Name="PeriodReplayStatus";replayCard.AddChild(ReplayStatus);
            ReplayHost=new VBoxContainer{Name="PeriodReplayHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};replayCard.AddChild(ReplayHost);
        }

        if(canCoach&&!shootout)
        {
            var coachCard=PanelBox(this,"ТАКТИКА И СКАМЕЙКА");
            coachCard.AddChild(Label("Решения сохраняются сразу; после пересчёта остатка периода просмотр продолжится сам.",11,Muted));
            var bench=new HFlowContainer();bench.AddThemeConstantOverride("h_separation",6);bench.AddThemeConstantOverride("v_separation",6);coachCard.AddChild(bench);
            void Coach(string command)=>RequestCoach(command);
            foreach(var (command,title) in new[]{("press","Все вперёд"),("protect","Удержать счёт"),("timeout","Тайм-аут")})
            {
                var b=Button(title);b.Name="PeriodCoach_"+command;b.CustomMinimumSize=new Vector2(0,42);b.Disabled=command=="timeout"&&timeoutUsed||command=="press"&&pressActive||command=="protect"&&protectActive;bench.AddChild(b);coachButtons.Add(b);if(command=="timeout")timeoutButton=b;else if(command=="press")pressButton=b;else protectButton=b;
                b.Pressed+=()=>Coach(command);
            }
            if(advanced)
            {
                var choiceFlow=new HFlowContainer{Name="PeriodCoachChoiceFlow"};choiceFlow.AddThemeConstantOverride("h_separation",8);choiceFlow.AddThemeConstantOverride("v_separation",8);coachCard.AddChild(choiceFlow);
                OptionButton Choice(Control parent,string label,string name,string current,params (string key,string text)[] choices)
                {
                    var field=new VBoxContainer{CustomMinimumSize=new Vector2(140,0),SizeFlagsHorizontal=SizeFlags.ExpandFill};field.AddThemeConstantOverride("separation",4);
                    var caption=Label(label,11,Muted);caption.AutowrapMode=TextServer.AutowrapMode.WordSmart;caption.ClipText=false;caption.TextOverrunBehavior=TextServer.OverrunBehavior.NoTrimming;field.AddChild(caption);
                    var choice=new OptionButton{Name=name,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,40),FitToLongestItem=false,ClipText=true,TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};field.AddChild(choice);if(parent==coachCard)choiceFlow.AddChild(field);else parent.AddChild(field);coachButtons.Add(choice);
                    for(int i=0;i<choices.Length;i++){choice.AddItem(choices[i].text);choice.SetItemMetadata(i,choices[i].key);if(choices[i].key==current)choice.Select(i);}return choice;
                }
                var fore=foreChoice=Choice(coachCard,"Форчек","PeriodCoachForecheck",activeFore,("balanced","Сбалансированный"),("aggressive","Агрессивный"),("trap","Ловушка"));
                fore.ItemSelected+=i=>{string selected=fore.GetItemMetadata((int)i).AsString();if(selected!=activeFore)Coach("fore_"+selected);};
                var style=styleChoice=Choice(coachCard,"Атака","PeriodCoachStyle",activeStyle,("balanced","Сбалансированная"),("shoot","Броски"),("cycle","Контроль шайбы"));
                style.ItemSelected+=i=>{string selected=style.GetItemMetadata((int)i).AsString();if(selected!=activeStyle)Coach("style_"+selected);};
                var lineup=new HFlowContainer();lineup.AddThemeConstantOverride("h_separation",6);lineup.AddThemeConstantOverride("v_separation",6);coachCard.AddChild(lineup);
                var shortButton=benchButton=Button(shortBench?"Вернуть четвёртое звено":"Играть в три звена");shortButton.Name="PeriodCoachBench";shortButton.CustomMinimumSize=new Vector2(0,42);lineup.AddChild(shortButton);coachButtons.Add(shortButton);shortButton.Pressed+=()=>Coach(shortBench?"bench_full":"bench_short");
                pullButton=Button("");pullButton.Name="PeriodCoachPull";pullButton.CustomMinimumSize=new Vector2(0,42);lineup.AddChild(pullButton);coachButtons.Add(pullButton);pullButton.Pressed+=()=>Coach(manualEmpty?"return":"pull");
                var goalie=goalieButton=Button(backupName.Length>0?"Сменить вратаря":"Нет запасного вратаря");goalie.Name="PeriodCoachGoalie";goalie.CustomMinimumSize=new Vector2(0,42);goalie.Disabled=backupName.Length==0;lineup.AddChild(goalie);coachButtons.Add(goalie);goalie.Pressed+=()=>Coach("goalie");
                backupLabel=Label("",11,Muted);backupLabel.Name="PeriodBackup";coachCard.AddChild(backupLabel);
                goalieStatus=Label("",11,Ice);goalieStatus.Name="PeriodGoalieStatus";coachCard.AddChild(goalieStatus);
                if(canSwapLines&&activeLineup.ValueKind==JsonValueKind.Object)
                {
                    var linesToggle=Button("▾ Звенья на скамейке и смена сочетаний");linesToggle.CustomMinimumSize=new Vector2(0,40);coachCard.AddChild(linesToggle);
                    var linesBox=new VBoxContainer{Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};linesBox.AddThemeConstantOverride("separation",4);coachCard.AddChild(linesBox);
                    linesToggle.Pressed+=()=>{linesBox.Visible=!linesBox.Visible;linesToggle.Text=(linesBox.Visible?"▴ ":"▾ ")+"Звенья на скамейке и смена сочетаний";};
                    var forwards=activeLineup.GetProperty("F");var defence=activeLineup.GetProperty("D");
                    for(int n=0;n<forwards.GetArrayLength();n++){var line=Label("",11,Muted);line.Name="PeriodForward_"+n;linesBox.AddChild(line);forwardLabels.Add(line);}
                    for(int n=0;n<defence.GetArrayLength();n++){var line=Label("",11,Muted);line.Name="PeriodDefense_"+n;linesBox.AddChild(line);defenceLabels.Add(line);}
                    if(activeLineup.TryGetProperty("pp1",out var pp1)&&pp1.ValueKind==JsonValueKind.Array){ppFirstLabel=Label("",11,Muted);ppFirstLabel.Name="PeriodPP1";linesBox.AddChild(ppFirstLabel);}
                    if(activeLineup.TryGetProperty("pp2",out var pp2)&&pp2.ValueKind==JsonValueKind.Array){ppSecondLabel=Label("",11,Muted);ppSecondLabel.Name="PeriodPP2";linesBox.AddChild(ppSecondLabel);}
                    var lines=Choice(linesBox,"Поменять местами звенья","PeriodCoachLines","12",("12","1 ↔ 2"),("13","1 ↔ 3"),("14","1 ↔ 4"),("23","2 ↔ 3"),("24","2 ↔ 4"),("34","3 ↔ 4"));
                    var swap=Button("Поменять звенья");swap.Name="PeriodCoachSwap";swap.CustomMinimumSize=new Vector2(0,42);linesBox.AddChild(swap);coachButtons.Add(swap);swap.Pressed+=()=>Coach("swap_"+lines.GetItemMetadata(lines.Selected).AsString());
                    linesBox.AddChild(Label("Меняются тройки нападения и соответствующие пары защиты; для четвёртого звена используется первая пара.",11,Muted));
                }
            }
        }
        Refresh();
    }
    private string ClockText()
    {
        if(shootout)return $"Буллиты · скорость {speed:0}×";
        int remaining=(int)Math.Floor(Math.Max(0,blockDuration-(clock-start)));string kind=data.GetProperty("kind").GetString()=="ot"?"Овертайм":events.Length>0&&events[0].TryGetProperty("period",out var p)?$"Период {p.GetInt32()}":"Период";
        return $"{kind} · осталось {remaining/60}:{remaining%60:00} · скорость {speed:0}×";
    }
    private void SyncShotMap()
    {
        if(shotHost==null)return;
        using var doc=JsonDocument.Parse("["+string.Join(",",shownShots.Select(shot=>shot.GetRawText()))+"]");
        if(shotMap==null){shotMap=new CareerShotMap(doc.RootElement,players,home,away);shotMap.Name="PeriodShotMap";shotHost.AddChild(shotMap);}
        else shotMap.UpdateShots(doc.RootElement);
    }
    private void Apply(JsonElement e,int eventIndex)
    {
        if(liveAfter.ValueKind==JsonValueKind.Array&&eventIndex<liveAfter.GetArrayLength())live=liveAfter[eventIndex];
        if(shotsAfter.ValueKind==JsonValueKind.Array&&eventIndex<shotsAfter.GetArrayLength()&&shotsAfter[eventIndex].ValueKind==JsonValueKind.Object){shownShots.Add(shotsAfter[eventIndex].Clone());if(shotHost?.Visible==true)SyncShotMap();}
        if(benchAfter.ValueKind==JsonValueKind.Array&&eventIndex<benchAfter.GetArrayLength()&&benchAfter[eventIndex].ValueKind==JsonValueKind.Object)ReadBench(benchAfter[eventIndex]);
        if(manualEmptyData.ValueKind==JsonValueKind.Object&&manualEmptyData.GetProperty("after") is var values&&values.ValueKind==JsonValueKind.Array&&eventIndex<values.GetArrayLength())manualEmpty=values[eventIndex].GetBoolean();
        string type=S(e,"type");
        if(playing&&!finished)GameAudio.Instance?.SimulatedEvent(type);
        if(liveTick&&playing&&!finished&&!shootout)
        {
            string team=S(e,"team");
            if(type=="goal"&&S(e,"player").Length>0&&(autoReplay=="all"||autoReplay=="mine"&&team==(userHome?homeId:awayId)))autoGoal??=e.Clone();
            if(type is "goal" or "penalty")whistle=true;
        }
        if((!shootout&&type=="goal"||shootout&&(type is "so_goal" or "so_miss"))&&S(e,"player").Length>0)
        {
            var goal=e.Clone();var button=Button($"▶ {S(goal,"time")} · {S(goal,"text")}");button.Name=shootout?"PeriodShootoutReplayButton":"PeriodGoalReplayButton";button.AutowrapMode=TextServer.AutowrapMode.WordSmart;button.Alignment=HorizontalAlignment.Left;button.SizeFlagsHorizontal=SizeFlags.ExpandFill;replayButtons.AddChild(button);replayArea.Visible=true;
            button.Pressed+=()=>{playing=false;if(!finished)play.Text="Продолжить просмотр";ReplayRequested?.Invoke(goal);};
        }
        if(shootout&&(type is "so_goal" or "so_miss")&&e.TryGetProperty("round",out var r)&&r.TryGetInt32(out int round)&&round>0&&round<=200)
        {string team=S(e,"team");int side=team==homeId?0:team==awayId?1:-1;if(side>=0)attempts[side][round]=type=="so_goal"?"●":"×";}

        if(e.TryGetProperty("score",out var s)&&s.ValueKind==JsonValueKind.Array&&s.GetArrayLength()==2){score[0]=s[0].GetInt32();score[1]=s[1].GetInt32();}
        if(shootout&&e.TryGetProperty("so",out var so)&&so.ValueKind==JsonValueKind.Array&&so.GetArrayLength()==2)soLabel.Text=$"Буллиты: {so[0].GetInt32()} : {so[1].GetInt32()}";
        string text=S(e,"text");if(text.Length>0)eventLog.Append(e);
        if(text.Length>0&&(type is "goal" or "penalty" or "period_start" or "period_end" or "info" or "so_goal" or "so_miss" or "shot" or "miss"))
        {recent.Enqueue((S(e,"time").Length>0?S(e,"time")+"  ":"")+text);while(recent.Count>6)recent.Dequeue();}
    }
    private void Refresh()
    {
        if(shootout){int shown=Math.Min(events.Length,1+(int)soClock);while(index<shown){Apply(events[index],index);index++;}}
        else
        {
            while(index<events.Length&&events[index].GetProperty("sec").GetDouble()<=clock){Apply(events[index],index);index++;}
            if(autoGoal is JsonElement goal){autoGoal=null;whistle=false;playing=false;play.Text="Продолжить просмотр";ReplayRequested?.Invoke(goal);}
            else if(whistle){whistle=false;if(adviceOn&&canCoach&&clock<end-1)CheckAdvice();}
            var frame=timeline.Sample(clock);if(frame!=null&&advanced&&manualEmpty)frame=frame with {Skaters=frame.Skaters.Where(p=>!p.Goalie||p.Side!=(userHome?0:1)).ToArray()};rink?.SetFrame(frame);
        }
        scoreLabel.Text=$"{home}  {score[0]} : {score[1]}  {away}";clockLabel.Text=ClockText();feed.Text=string.Join("\n",recent);UpdateStats();UpdateManpower();eventLog.Flush();RefreshBench();
        if(pullButton!=null)pullButton.Text=manualEmpty?"Вернуть вратаря":"Снять вратаря";
        if(goalieStatus!=null)goalieStatus.Text=manualEmpty?"Ваш вратарь снят · пустые ворота":"";
        if(data.GetProperty("kind").GetString()=="ot"&&events.Take(index).Any(e=>S(e,"type")=="goal"))foreach(var b in coachButtons)b.Disabled=true;
        if((shootout?index>=events.Length:clock>=end)) {while(index<events.Length){Apply(events[index],index);index++;}scoreLabel.Text=$"{home}  {score[0]} : {score[1]}  {away}";feed.Text=string.Join("\n",recent);UpdateStats();UpdateManpower();eventLog.Flush();RefreshBench();finished=true;playing=false;play.Disabled=true;foreach(var b in coachButtons)b.Disabled=true;continueButton.Disabled=false;}
    }
    private void UpdateManpower()
    {
        if(manpowerLabel==null)return;
        if(live.ValueKind!=JsonValueKind.Object||!live.TryGetProperty("penUntil",out _)){manpowerLabel.Visible=false;return;}
        manpowerLabel.Visible=true;
        if(data.GetProperty("kind").GetString()=="ot"&&blockDuration<=300){manpowerLabel.Text="Овертайм: 3 на 3 · штрафы в этой модели не меняют численность";return;}
        var situation=MatchManpower.Calculate(live,clock);string label=situation.Advantage switch {-1=>"равные составы",-2=>"равные сокращённые составы",0=>home+" в большинстве",_=>away+" в большинстве"};
        int seconds=(int)Math.Ceiling(Math.Max(0,situation.Remaining)-1e-6);string remaining=seconds>0?$" · изменение через {seconds/60}:{seconds%60:00}":"";
        manpowerLabel.Text=$"Штрафной состав: {situation.Home} на {situation.Away} · {label}{remaining} (без учёта снятия вратаря)";
    }
    private void UpdateStats()
    {
        if(live.ValueKind==JsonValueKind.Object)
        {
            int V(string key,int side)=>live.GetProperty(key)[side].GetInt32();
            double X(int side)=>live.GetProperty("xg")[side].GetDouble();
            liveLabel.Text=$"Броски {V("shots",0)} : {V("shots",1)} · xG {X(0):0.00} : {X(1):0.00} · опасные {V("dangerShots",0)} : {V("dangerShots",1)}\nБольшинство {V("ppGoals",0)}/{V("ppChances",0)} : {V("ppGoals",1)}/{V("ppChances",1)} · штраф {V("pim",0)} : {V("pim",1)} мин · силовые {V("hits",0)} : {V("hits",1)}";
            var periods=live.GetProperty("periods");periodsLabel.Text=periods.GetArrayLength()==0?"":"По отрезкам: "+string.Join(" · ",periods.EnumerateArray().Select(p=>$"{p[0].GetInt32()}:{p[1].GetInt32()}"));
            if(liveGoalies!=null&&live.TryGetProperty("goalies",out var goalies)&&goalies.ValueKind==JsonValueKind.Object)
            {
                var rows=goalies.EnumerateObject().Select(g=>{
                    string name=players.ValueKind==JsonValueKind.Object&&players.TryGetProperty(g.Name,out var p)?S(p,"name"):g.Name;
                    int saves=g.Value.GetProperty("saves").GetInt32(),shots=g.Value.GetProperty("shotsAgainst").GetInt32();
                    return $"{(name.Length>0?name:g.Name)} {saves}/{shots} ({(shots>0?((double)saves/shots*100).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+"%":"—")})";
                }).ToArray();liveGoalies.Text=rows.Length==0?"Вратари: пока нет учтённых бросков":"Вратари: "+string.Join(" · ",rows);
            }
        }
        if(shootout)
        {
            int max=Math.Max(3,attempts.SelectMany(a=>a.Keys).DefaultIfEmpty(0).Max()),first=Math.Max(1,max-11);
            string Row(int side,string name)=>name+"  "+(first>1?"… ":"")+string.Join("  ",Enumerable.Range(first,max-first+1).Select(i=>$"{i} {(attempts[side].TryGetValue(i,out var mark)?mark:"○")}"));
            homeAttempts.Text=Row(0,home);awayAttempts.Text=Row(1,away);
        }
    }
    public override void _Process(double delta)
    {
        if(!playing||finished)return;delta=Math.Clamp(delta,0,.25);
        if(shootout)soClock+=delta*speed/3;else clock=Math.Min(end,timeline.Advance(clock,delta,speed));
        liveTick=true;try{Refresh();}finally{liveTick=false;}
    }
    /// <summary>Continues the view on its own (after a coach decision was saved and the period recalculated).</summary>
    internal void Resume(){if(finished)return;playing=true;if(play!=null)play.Text="Пауза";}
    internal bool Playing=>playing;
    private void RequestCoach(string command){if(finished)return;CloseAdvice();playing=false;play.Text="Продолжить просмотр";CoachingRequested?.Invoke(Math.Max(0,clock-start),command);}
    private int UserSide=>userHome?0:1;
    /// <summary>The bench advice of Match.tsx (adviceCheck), in its order, at a whistle of the live view.</summary>
    private void CheckAdvice()
    {
        int me=UserSide,op=1-me;int diff=score[me]-score[op];double left=Math.Max(0,blockDuration-(clock-start));string scoreKey=$"{score[0]}:{score[1]}";
        string mine=me==0?home:away,theirs=me==0?away:home,myId=me==0?homeId:awayId,oppId=me==0?awayId:homeId;
        int period=1;for(int i=index-1;i>=0;i--)if(events[i].TryGetProperty("period",out var p)&&p.TryGetInt32(out int found)){period=found;break;}
        bool regulation=data.GetProperty("kind").GetString()=="reg";
        bool Ask(string id,string title,string text,params (string key,string label)[] actions)
        {
            string full=$"{homeId}:{awayId}:{id}";if(!AdviceDone.Add(full))return false;
            ShowAdvice(title,text,actions);return true;
        }
        // 1. The goalie is out but the team is no longer behind.
        if(advanced&&manualEmpty&&diff>=0&&Ask("return:"+scoreKey,"Верните вратаря",diff>0?$"«{mine}» впереди — пустые ворота больше не нужны.":$"Счёт сравнялся ({scoreKey}) — вратарь может вернуться в ворота.",("return","Вернуть вратаря")))return;
        // 2. Late in the third, one or two goals down: the six-on-five.
        if(advanced&&regulation&&period==3&&!manualEmpty&&diff<0&&diff>=-2&&left<=(diff==-1?150:210)&&left>25)
        {
            var actions=new List<(string,string)>{("pull","Снять вратаря")};if(!timeoutUsed)actions.Add(("timeout","Взять тайм-аут"));
            if(Ask("pull:"+scoreKey,"Время для шестого полевого",$"До конца {(int)left/60}:{(int)left%60:00}, «{mine}» {(diff==-1?"проигрывает в одну шайбу":"проигрывает две шайбы")}. Штаб предлагает снять вратаря{(timeoutUsed?"":"; тайм-аут можно взять отдельно — каждое решение пересчитывает остаток периода")}.",actions.ToArray()))return;
        }
        // 3. The goalie is having a bad night.
        if(advanced&&backupName.Length>0&&backupAvailable&&!(period>=3&&left<300)&&live.ValueKind==JsonValueKind.Object&&live.TryGetProperty("goalies",out var goalies)&&goalies.ValueKind==JsonValueKind.Object)
        {
            foreach(var g in goalies.EnumerateObject())
            {
                if(!(players.ValueKind==JsonValueKind.Object&&players.TryGetProperty(g.Name,out var info)&&S(info,"teamId")==myId))continue;
                int saves=g.Value.TryGetProperty("saves",out var sv)?sv.GetInt32():0,shots=g.Value.TryGetProperty("shotsAgainst",out var sa)?sa.GetInt32():0,against=g.Value.TryGetProperty("goalsAgainst",out var ga)?ga.GetInt32():shots-saves;
                if(against>=4||against>=3&&shots>0&&(double)saves/shots<.86)
                {
                    string name=S(info,"name");string pct=shots>0?((double)saves/shots*100).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+"%":"—";
                    if(Ask("goalie:"+g.Name,"Замена вратаря?",$"{(name.Length>0?name:"Вратарь")}: {against} пропущенных, {saves}/{shots} ({pct}). Свежий вратарь может переломить игру.",("goalie","Выпустить: "+backupName)))return;
                }
            }
        }
        // 4. Two opponent goals in a row within five minutes: a timeout breaks the run.
        var goals=events.Take(index).Where(x=>S(x,"type")=="goal").TakeLast(2).ToArray();
        if(!timeoutUsed&&goals.Length==2&&goals.All(x=>S(x,"team")==oppId)&&goals[1].GetProperty("sec").GetDouble()-goals[0].GetProperty("sec").GetDouble()<=300&&clock-goals[1].GetProperty("sec").GetDouble()<=60&&diff<=0)
        {
            int minutes=Math.Max(1,(int)Math.Round((goals[1].GetProperty("sec").GetDouble()-goals[0].GetProperty("sec").GetDouble())/60));
            Ask("timeout:"+scoreKey,"Соперник на кураже",$"Две шайбы подряд за {minutes} мин. Тайм-аут даст передохнуть и сбить темп «{theirs}».",("timeout","Взять тайм-аут"));
        }
    }
    private void ShowAdvice(string title,string text,(string key,string label)[] actions)
    {
        if(advicePanel==null||adviceActions==null)return;
        playing=false;play.Text="Продолжить просмотр";adviceTitle!.Text=title;adviceText!.Text=text;
        foreach(var child in adviceActions.GetChildren())child.QueueFree();
        foreach(var (key,label) in actions){var b=Button(label);b.Name="PeriodAdvice_"+key;string command=key;b.Pressed+=()=>RequestCoach(command);adviceActions.AddChild(b);}
        var skip=Button("Продолжить без изменений");skip.Name="PeriodAdviceSkip";skip.Pressed+=ResumeAfterAdvice;adviceActions.AddChild(skip);
        adviceLeft=AdviceSeconds;adviceTimer!.Text=$"Без ответа матч продолжится через {AdviceSeconds:0} с.";advicePanel.Visible=true;
    }
    private void CloseAdvice(){if(advicePanel!=null)advicePanel.Visible=false;adviceLeft=0;}
    private void ResumeAfterAdvice(){CloseAdvice();if(finished)return;playing=true;play.Text="Пауза";}
    public override void _PhysicsProcess(double delta)
    {
        if(advicePanel==null||!advicePanel.Visible||adviceLeft<=0)return;
        adviceLeft-=delta;adviceTimer!.Text=$"Без ответа матч продолжится через {Math.Max(0,Math.Ceiling(adviceLeft)):0} с.";
        if(adviceLeft<=0)ResumeAfterAdvice();
    }
    /// <summary>Smoke: autoReplay opens a revealed goal by itself; matchAdvice pauses with a recommendation.</summary>
    internal static void SettingsSmoke(Node parent)
    {
        const string fixture="""{"kind":"reg","start":2400,"end":3600,"before":[0,0],"timeline":[{"start":2400,"end":3600,"duration":300,"from":{"puck":{"x":50,"y":50,"h":0},"skaters":[]},"to":{"puck":{"x":60,"y":50,"h":0},"skaters":[]}}],"events":[{"sec":2400,"period":3,"type":"period_start","text":"Начало"},{"sec":2410,"period":3,"type":"goal","player":"b","team":"a","text":"Гости","score":[0,1]},{"sec":2420,"period":3,"type":"goal","player":"d","team":"a","text":"Гости ещё","score":[0,2]},{"sec":2500,"period":3,"type":"goal","player":"c","team":"h","text":"Хозяева","score":[1,2]},{"sec":3600,"period":3,"type":"period_end","score":[1,2]}]}""";
        const string path="user://playback-settings-smoke.cfg";
        PreviewSettingsStore Store(string replay,string advice,string rink){var st=new PreviewSettingsStore(path,false);st.Reset();st.Set("autoReplay",replay);st.Set("matchAdvice",advice);st.Set("matchRink2d",rink);return new PreviewSettingsStore(path,false);}
        // autoReplay=mine: the opponent's two goals pass, the user's goal opens its replay and pauses the view; matchRink2d off hides the rink.
        using(var doc=JsonDocument.Parse(fixture))
        {
            var playback=new CareerPeriodPlayback(doc.RootElement.Clone(),"Хозяева","Гости","h","a",settings:Store("mine","false","false"));parent.AddChild(playback);
            if(playback.rink==null||playback.rink.Visible)throw new Exception("matchRink2d off still shows the rink");
            if(playback.FindChild("PeriodRinkToggle",true,false) is not Button toggle)throw new Exception("Rink toggle missing");toggle.EmitSignal(Godot.Button.SignalName.Pressed);if(!playback.rink.Visible)throw new Exception("Rink toggle failed");
            JsonElement? opened=null;playback.ReplayRequested+=g=>opened=g;
            for(int i=0;i<4000&&!playback.finished&&opened==null;i++)playback._Process(.25);
            if(opened is not JsonElement goal||S(goal,"team")!="h")throw new Exception("autoReplay=mine did not open exactly the user's goal");
            if(playback.playing)throw new Exception("Automatic replay did not pause the view");
            playback.QueueFree();
        }
        // matchAdvice on, autoReplay off: two quick opponent goals → «Соперник на кураже» with a timeout; «Продолжить» resumes.
        using(var doc=JsonDocument.Parse(fixture))
        {
            var playback=new CareerPeriodPlayback(doc.RootElement.Clone(),"Хозяева","Гости","h","a",canCoach:true,settings:Store("off","true","true"));parent.AddChild(playback);
            bool replay=false;playback.ReplayRequested+=_=>replay=true;
            for(int i=0;i<4000&&!playback.finished&&playback.playing;i++)playback._Process(.25);
            if(replay)throw new Exception("autoReplay=off opened a replay");
            if(playback.advicePanel?.Visible!=true||playback.FindChild("PeriodAdvice_timeout",true,false) is not Godot.Button)throw new Exception("matchAdvice did not offer the timeout");
            if(playback.FindChild("PeriodAdviceSkip",true,false) is not Button skip)throw new Exception("Advice skip missing");skip.EmitSignal(Godot.Button.SignalName.Pressed);
            if(!playback.playing||playback.advicePanel.Visible)throw new Exception("Advice skip did not resume");
            playback.QueueFree();
        }
        // matchAdvice off: no pause at all.
        using(var doc=JsonDocument.Parse(fixture))
        {
            var playback=new CareerPeriodPlayback(doc.RootElement.Clone(),"Хозяева","Гости","h","a",canCoach:true,settings:Store("off","false","true"));parent.AddChild(playback);
            for(int i=0;i<4000&&!playback.finished;i++){playback._Process(.25);if(!playback.playing&&!playback.finished)throw new Exception("matchAdvice off still paused");}
            playback.QueueFree();
        }
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
    }
    internal static void ReplayRevealSmoke(Node parent)
    {
        using var json=JsonDocument.Parse("""{"kind":"playing","start":0,"end":1200,"before":[0,0],"timeline":[],"events":[{"sec":0,"type":"period_start","text":"Начало"},{"sec":10,"type":"goal","player":"a","team":"h","text":"Первый","score":[1,0]},{"sec":10,"type":"goal","player":"b","team":"a","text":"Второй","score":[1,1]},{"sec":30,"type":"goal","player":"c","team":"h","text":"Будущий","score":[2,1]},{"sec":1200,"type":"period_end","score":[2,1]}]}""");
        const string settingsPath="user://playback-speed-smoke.cfg";var settings=new PreviewSettingsStore(settingsPath,false);settings.Reset();settings.Set("matchSpeed","4");settings=new PreviewSettingsStore(settingsPath,false);
        var playback=new CareerPeriodPlayback(json.RootElement.Clone(),"Хозяева","Гости","h","a",settings:settings);parent.AddChild(playback);if(playback.speed!=4||!playback.clockLabel.Text.Contains("4×"))throw new Exception("Saved match speed not applied");if(playback.FindChild("PeriodSpeed_1",true,false) is not Button slower)throw new Exception("Speed control missing");slower.EmitSignal(Godot.Button.SignalName.Pressed);if(playback.speed!=1||new PreviewSettingsStore(settingsPath,false).Get("matchSpeed")!="4")throw new Exception("Manual speed changed saved default");playback.VerifyReplayButtons();
        if(playback.replayArea.Visible)throw new Exception("Replay area visible before a goal");
        playback.clock=10;playback.Refresh();playback.VerifyReplayButtons();if(playback.replayButtons.GetChildCount()!=2)throw new Exception("Simultaneous goals not revealed together");
        string selected="";playback.ReplayRequested+=goal=>selected=S(goal,"player");playback.replayButtons.GetChild<Button>(1).EmitSignal(Godot.Button.SignalName.Pressed);
        if(selected!="b")throw new Exception("Wrong goal selected for replay");playback.VerifyReplayPaused();
        var restored=new CareerPeriodPlayback(json.RootElement.Clone(),"Хозяева","Гости","h","a",9);parent.AddChild(restored);restored.VerifyReplayButtons();
        if(restored.replayArea.Visible)throw new Exception("Checkpoint exposed a future goal");parent.RemoveChild(restored);restored.QueueFree();
        var resumed=new CareerPeriodPlayback(json.RootElement.Clone(),"Хозяева","Гости","h","a",10);parent.AddChild(resumed);resumed.VerifyReplayButtons();
        if(resumed.replayButtons.GetChildCount()!=2)throw new Exception("Revealed goals missing after checkpoint");parent.RemoveChild(resumed);resumed.QueueFree();
        parent.RemoveChild(playback);playback.QueueFree();settings.Reset();DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(settingsPath));
    }
    internal static void BenchRevealSmoke(Node parent)
    {
        using var json=JsonDocument.Parse("""{"kind":"playing","start":0,"end":1200,"before":[0,0],"timeline":[],"events":[{"sec":0,"type":"period_start","text":"Начало"},{"sec":10,"type":"info","text":"Замена"},{"sec":20,"type":"info","text":"Перестановка"},{"sec":1200,"type":"period_end"}],"benchBefore":{"forecheck":"balanced","style":"balanced","timeoutUsed":false,"shortBench":false,"lineup":{"backupG":"b","F":[["a"],["b"]],"D":[["a"]],"pp1":["a"],"pp2":["b"]}},"benchAfter":[null,{"forecheck":"aggressive","style":"shoot","timeoutUsed":true,"shortBench":true,"lineup":{"backupG":"a","F":[["a"],["b"]],"D":[["a"]],"pp1":["b"],"pp2":["a"]}},{"forecheck":"trap","style":"cycle","timeoutUsed":true,"shortBench":true,"lineup":{"backupG":"a","F":[["b"],["a"]],"D":[["a"]],"pp1":["b"],"pp2":["a"]}},null]}""");
        using var roster=JsonDocument.Parse("""{"a":{"name":"Альфа"},"b":{"name":"Бета"}}""");
        CareerPeriodPlayback Create(double? position=null)=>new(json.RootElement.Clone(),"Хозяева","Гости","h","a",position,true,false,false,false,true,"balanced","balanced",false,"",true,true,roster.RootElement.Clone());
        void Check(CareerPeriodPlayback p,string backup,string forward,bool used,bool shortBench,string fore,string pp)
        {
            if(p.backupLabel?.Text!="Запасной вратарь: "+backup||!p.forwardLabels[0].Text.Contains(forward)||p.timeoutButton?.Disabled!=used||p.shortBench!=shortBench||p.activeFore!=fore||p.ppFirstLabel?.Text!="Большинство 1: "+pp)throw new Exception("Bench exposed a future decision or failed to restore a revealed one");
        }
        var playback=Create();parent.AddChild(playback);Check(playback,"Бета","Альфа",false,false,"balanced","Альфа");
        playback.clock=10;playback.Refresh();Check(playback,"Альфа","Альфа",true,true,"aggressive","Бета");
        playback.clock=20;playback.Refresh();Check(playback,"Альфа","Бета",true,true,"trap","Бета");
        var before=Create(9);parent.AddChild(before);Check(before,"Бета","Альфа",false,false,"balanced","Альфа");
        var at=Create(10);parent.AddChild(at);Check(at,"Альфа","Альфа",true,true,"aggressive","Бета");
        playback.clock=1200;playback.Refresh();playback.Refresh();if(playback.coachButtons.Any(b=>!b.Disabled))throw new Exception("Finished period re-enabled coaching");
        using var overtime=JsonDocument.Parse("""{"kind":"ot","start":3600,"end":3900,"before":[0,0],"timeline":[],"events":[{"sec":3600,"type":"period_start"},{"sec":3610,"type":"goal","player":"a","team":"h","score":[1,0]}],"benchBefore":{"forecheck":"balanced","style":"balanced","timeoutUsed":false,"shortBench":false,"backupAvailable":false,"lineup":{"backupG":"b","F":[["a"],["b"]],"D":[["a"]]}},"benchAfter":[null,{"forecheck":"aggressive","style":"shoot","timeoutUsed":false,"shortBench":false,"backupAvailable":true,"lineup":{"backupG":"b","F":[["a"],["b"]],"D":[["a"]]}}]}""");
        var ot=new CareerPeriodPlayback(overtime.RootElement.Clone(),"Хозяева","Гости","h","a",canCoach:true,advanced:true,canSwapLines:true,players:roster.RootElement.Clone());parent.AddChild(ot);
        if(ot.goalieButton?.Disabled!=true)throw new Exception("Unavailable backup enabled");ot.clock=3610;ot.Refresh();ot.Refresh();if(ot.coachButtons.Any(b=>!b.Disabled))throw new Exception("Overtime goal re-enabled coaching");
        foreach(var p in new[]{playback,before,at,ot}){parent.RemoveChild(p);p.QueueFree();}
    }
    internal static void ManpowerSmoke(Node parent)
    {
        using var json=JsonDocument.Parse("""{"kind":"playing","start":0,"end":1200,"before":[0,0],"timeline":[],"events":[{"sec":0,"type":"period_start","text":"Начало"},{"sec":10,"type":"penalty","text":"Удаление"}],"liveBefore":{"score":[0,0],"shots":[0,0],"xg":[0,0],"dangerShots":[0,0],"hits":[0,0],"pim":[0,0],"ppGoals":[0,0],"ppChances":[0,0],"periods":[],"penUntil":[0,0],"box":[[],[]]},"liveAfter":[{"score":[0,0],"shots":[0,0],"xg":[0,0],"dangerShots":[0,0],"hits":[0,0],"pim":[0,0],"ppGoals":[0,0],"ppChances":[0,0],"periods":[],"penUntil":[0,0],"box":[[],[]]},{"score":[0,0],"shots":[0,0],"xg":[0,0],"dangerShots":[0,0],"hits":[0,0],"pim":[2,0],"ppGoals":[0,0],"ppChances":[0,1],"periods":[],"penUntil":[130,0],"box":[[[10,130]],[]]}]}""");
        CareerPeriodPlayback Create(double? position=null)=>new(json.RootElement.Clone(),"Хозяева","Гости","h","a",position);
        var p=Create();parent.AddChild(p);if(!p.manpowerLabel!.Text.Contains("5 на 5"))throw new Exception("Future penalty leaked");
        p.clock=10;p.Refresh();if(!p.manpowerLabel.Text.Contains("4 на 5")||!p.manpowerLabel.Text.Contains("Гости в большинстве")||!p.manpowerLabel.Text.Contains("2:00"))throw new Exception("Penalty situation is wrong");
        p.clock=129.5;p.Refresh();if(!p.manpowerLabel.Text.Contains("0:01"))throw new Exception("Penalty clock rounded incorrectly");p.clock=130;p.Refresh();if(!p.manpowerLabel.Text.Contains("5 на 5"))throw new Exception("Expired penalty did not clear");
        var before=Create(9);parent.AddChild(before);if(!before.manpowerLabel!.Text.Contains("5 на 5"))throw new Exception("Checkpoint leaked future penalty");var at=Create(10);parent.AddChild(at);if(!at.manpowerLabel!.Text.Contains("4 на 5"))throw new Exception("Checkpoint lost revealed penalty");
        using var ot=JsonDocument.Parse(json.RootElement.GetRawText().Replace("\"kind\":\"playing\"","\"kind\":\"ot\"").Replace("\"end\":1200","\"end\":300"));
        var overtime=new CareerPeriodPlayback(ot.RootElement.Clone(),"Хозяева","Гости","h","a",10);parent.AddChild(overtime);if(!overtime.manpowerLabel!.Text.Contains("3 на 3"))throw new Exception("Three-on-three overtime displayed regulation penalty numbers");
        foreach(var panel in new[]{p,before,at,overtime}){parent.RemoveChild(panel);panel.QueueFree();}
    }
    internal static void ShotRevealSmoke(Node parent)
    {
        using var json=JsonDocument.Parse("""{"kind":"playing","start":0,"end":1200,"before":[0,0],"timeline":[],"events":[{"sec":0,"type":"period_start"},{"sec":10,"type":"shot","text":"Бросок"},{"sec":10,"type":"goal","team":"h","player":"b","text":"Гол"},{"sec":20,"type":"shot","text":"Будущий"}],"shotsBefore":[{"t":0,"x":60,"y":40,"xg":0.1,"zone":"slot","outcome":"save","period":1,"time":"10:00","player":"a","shotType":"wrist","strength":"PP"}],"shotsAfter":[null,{"t":1,"x":30,"y":40,"xg":0.2,"zone":"slot","outcome":"save","period":2,"time":"09:50","player":"b","shotType":"wrist","strength":"PP"},{"t":0,"x":80,"y":40,"xg":0.3,"zone":"crease","outcome":"goal","period":2,"time":"09:50","player":"b","shotType":"wrist","strength":"PP"},{"t":0,"x":70,"y":50,"xg":0.05,"zone":"point","outcome":"miss","period":4,"time":"09:40","player":"c","shotType":"wrist","strength":"PP"}]}""");
        using var roster=JsonDocument.Parse("""{"a":{"name":"Альфа"},"b":{"name":"Бета"},"c":{"name":"Будущий"}}""");
        CareerPeriodPlayback Create(double? position=null)=>new(json.RootElement.Clone(),"Хозяева","Гости","h","a",position,players:roster.RootElement.Clone());
        void Open(CareerPeriodPlayback p){if(p.FindChild("PeriodShotMapToggle",true,false) is not Button toggle)throw new Exception("Live shot map missing");toggle.EmitSignal(Godot.Button.SignalName.Pressed);}
        var p=Create();parent.AddChild(p);Open(p);if(p.shotMap?.TotalShotCount!=1)throw new Exception("Future shots shown at start");
        p.clock=10;p.Refresh();if(p.shotMap?.TotalShotCount!=3||p.shotMap.FindChild("ShotPeriod_4",true,false)!=null)throw new Exception("Simultaneous shots not revealed together");
        if(p.shotMap.FindChild("ShotTeam_0",true,false) is not Button team||p.shotMap.FindChild("ShotCount",true,false) is not Label count)throw new Exception("Live shot filters unavailable");team.EmitSignal(Godot.Button.SignalName.Pressed);if(!count.Text.Contains("Показано 2"))throw new Exception("Live shot team filter is wrong");if(p.shotMap.FindChild("ShotStrength",true,false) is not OptionButton situation)throw new Exception("Live situation filter unavailable");situation.Select(3);situation.EmitSignal(OptionButton.SignalName.ItemSelected,3L);if(!count.Text.Contains("Показано 2"))throw new Exception("Live situation filter is wrong");
        Open(p);p.clock=20;p.Refresh();if(p.shotMap?.TotalShotCount!=3)throw new Exception("Hidden map updated before reopening");Open(p);
        if(p.shotMap?.TotalShotCount!=4||p.shotMap.FindChild("ShotPeriod_4",true,false)==null||!count.Text.Contains("Показано 3"))throw new Exception("Reopened shot map missed a revealed shot or filter");
        var before=Create(9);parent.AddChild(before);Open(before);if(before.shotMap?.TotalShotCount!=1)throw new Exception("Checkpoint exposed future shots");
        var at=Create(10);parent.AddChild(at);Open(at);if(at.shotMap?.TotalShotCount!=3)throw new Exception("Checkpoint lost revealed shots");
        foreach(var panel in new[]{p,before,at}){parent.RemoveChild(panel);panel.QueueFree();}
    }
    internal static void GoalieRevealSmoke(Node parent)
    {
        using var data=JsonDocument.Parse("""{"kind":"playing","start":0,"end":1200,"before":[0,0],"timeline":[],"events":[{"sec":0,"type":"period_start"},{"sec":10,"type":"shot"},{"sec":20,"type":"goal"}],"liveBefore":{"score":[0,0],"shots":[0,0],"xg":[0,0],"dangerShots":[0,0],"hits":[0,0],"pim":[0,0],"ppGoals":[0,0],"ppChances":[0,0],"periods":[],"goalies":{}},"liveAfter":[{"score":[0,0],"shots":[0,0],"xg":[0,0],"dangerShots":[0,0],"hits":[0,0],"pim":[0,0],"ppGoals":[0,0],"ppChances":[0,0],"periods":[],"goalies":{}},{"score":[0,0],"shots":[1,0],"xg":[0.1,0],"dangerShots":[0,0],"hits":[0,0],"pim":[0,0],"ppGoals":[0,0],"ppChances":[0,0],"periods":[],"goalies":{"g":{"saves":1,"shotsAgainst":1,"goalsAgainst":0}}},{"score":[1,0],"shots":[2,0],"xg":[0.3,0],"dangerShots":[1,0],"hits":[0,0],"pim":[0,0],"ppGoals":[0,0],"ppChances":[0,0],"periods":[[1,0]],"goalies":{"g":{"saves":1,"shotsAgainst":2,"goalsAgainst":1}}}]}""");
        using var roster=JsonDocument.Parse("""{"g":{"name":"Вратарь"}}""");
        CareerPeriodPlayback Create(double? position=null)=>new(data.RootElement.Clone(),"Хозяева","Гости","h","a",position,players:roster.RootElement.Clone());
        var p=Create();parent.AddChild(p);if(!p.liveGoalies!.Text.Contains("пока нет"))throw new Exception("Future goalie stats leaked");p.clock=10;p.Refresh();if(!p.liveGoalies.Text.Contains("Вратарь 1/1 (100.0%)"))throw new Exception("Save not revealed");
        p.clock=20;p.Refresh();if(!p.liveGoalies.Text.Contains("Вратарь 1/2 (50.0%)"))throw new Exception("Goalie goal against not revealed");
        var at=Create(10);parent.AddChild(at);if(!at.liveGoalies!.Text.Contains("Вратарь 1/1 (100.0%)"))throw new Exception("Checkpoint goalie stats wrong");
        foreach(var panel in new[]{p,at}){parent.RemoveChild(panel);panel.QueueFree();}
    }
    internal static void EventLogSmoke(Node parent)
    {
        string shots=string.Join(",",Enumerable.Range(0,25).Select(n=>"{\"sec\":20,\"type\":\"shot\",\"text\":\"Бросок "+n+"\"}"));
        using var data=JsonDocument.Parse("{\"kind\":\"playing\",\"start\":0,\"end\":1200,\"before\":[0,0],\"timeline\":[],\"events\":[{\"sec\":0,\"type\":\"period_start\",\"text\":\"Начало\"},{\"sec\":10,\"type\":\"goal\",\"text\":\"Первый гол\"},{\"sec\":10,\"type\":\"penalty\",\"text\":\"Удаление\"},"+shots+",{\"sec\":30,\"type\":\"goal\",\"text\":\"Будущий гол\"}]}");
        CareerPeriodPlayback Create(double? position=null)=>new(data.RootElement.Clone(),"Хозяева","Гости","h","a",position);
        void Click(CareerPeriodPlayback p,string name){if(p.FindChild(name,true,false) is not Button b)throw new Exception("Event log control missing: "+name);b.EmitSignal(Godot.Button.SignalName.Pressed);}
        var p=Create();parent.AddChild(p);Click(p,"PeriodLogToggle");if(!p.eventLog.DisplayText.Contains("Начало")||p.eventLog.DisplayText.Contains("Первый гол"))throw new Exception("Event log revealed future events");
        p.clock=10;p.Refresh();Click(p,"PeriodLogFilter_goals");if(!p.eventLog.DisplayText.Contains("Первый гол")||p.eventLog.DisplayText.Contains("Удаление")||p.eventLog.DisplayText.Contains("Будущий"))throw new Exception("Event log goal filter leaked or omitted events");
        Click(p,"PeriodLogFilter_penalties");if(!p.eventLog.DisplayText.Contains("Удаление")||p.eventLog.DisplayText.Contains("Первый"))throw new Exception("Event log penalty filter is wrong");
        p.clock=20;p.Refresh();Click(p,"PeriodLogFilter_shots");if(!p.eventLog.CountText.Contains("Событий: 26")||!p.eventLog.DisplayText.Contains("Бросок 24"))throw new Exception("Event log newest page is wrong");
        Click(p,"PeriodLogPrevious");if(!p.eventLog.DisplayText.Contains("Первый гол")||p.eventLog.DisplayText.Contains("Бросок 24"))throw new Exception("Event log older page is wrong");
        p.clock=30;p.Refresh();if(p.eventLog.DisplayText.Contains("Будущий гол")||!p.eventLog.DisplayText.Contains("Первый гол"))throw new Exception("Event log moved away from earlier page");
        Click(p,"PeriodLogNext");if(!p.eventLog.DisplayText.Contains("Будущий гол"))throw new Exception("Event log newest page missing revealed goal");
        var before=Create(9);parent.AddChild(before);Click(before,"PeriodLogToggle");if(before.eventLog.DisplayText.Contains("Первый гол"))throw new Exception("Event log checkpoint leaked future");
        var at=Create(10);parent.AddChild(at);Click(at,"PeriodLogToggle");if(!at.eventLog.DisplayText.Contains("Первый гол")||!at.eventLog.DisplayText.Contains("Удаление")||at.eventLog.DisplayText.Contains("Будущий"))throw new Exception("Event log checkpoint lost events");
        foreach(var panel in new[]{p,before,at}){parent.RemoveChild(panel);panel.QueueFree();}
    }
    internal static void ShootoutSmoke(Node parent)
    {
        using var json=JsonDocument.Parse("""{"kind":"so","start":3900,"end":3900,"before":[1,1],"timeline":[],"events":[{"type":"period_start","text":"Серия началась"},{"type":"so_goal","text":"Первый буллит забит","player":"h1","team":"h","round":1,"so":[1,0]},{"type":"so_miss","text":"Второй буллит мимо","player":"a1","team":"a","round":1,"so":[1,0]},{"type":"period_end","text":"Победа хозяев","score":[2,1],"so":[1,0]}]}""");
        var playback=new CareerPeriodPlayback(json.RootElement.Clone(),"Хозяева","Гости","h","a");parent.AddChild(playback);
        if(playback.FindChild("PeriodLogToggle",true,false) is not Button logToggle)throw new Exception("Shootout log unavailable");logToggle.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!playback.eventLog.DisplayText.Contains("Серия началась")||playback.eventLog.DisplayText.Contains("Первый буллит"))throw new Exception("Shootout log leaked attempts");
        playback.VerifyReplayButtons();
        if(playback.index!=1||playback.score[0]!=1||playback.score[1]!=1||playback.feed.Text.Contains("Победа")||playback.soLabel.Text!="Буллиты: 0 : 0"||!playback.homeAttempts.Text.Contains("1 ○")||!playback.awayAttempts.Text.Contains("1 ○"))throw new Exception("Shootout result disclosed early");
        playback.speed=4;for(int i=0;i<4;i++)playback._Process(.25);
        if(!playback.eventLog.DisplayText.Contains("Первый буллит")||playback.eventLog.DisplayText.Contains("Второй буллит"))throw new Exception("Shootout log did not update by attempt");
        if(playback.index!=2||!playback.homeAttempts.Text.Contains("1 ●")||!playback.awayAttempts.Text.Contains("1 ○")||playback.feed.Text.Contains("Второй")||playback.score[0]!=1||playback.score[1]!=1)throw new Exception("Shootout attempts disclosed out of order");
        playback.VerifyReplayButtons();if(playback.replayButtons.GetChildCount()!=1)throw new Exception("Shootout replay revealed too early");
        JsonElement requested=default;playback.ReplayRequested+=e=>requested=e;
        if(playback.FindChild("PeriodShootoutReplayButton",true,false) is not Button replay)throw new Exception("Shootout replay unavailable");
        replay.EmitSignal(Godot.Button.SignalName.Pressed);playback.VerifyReplayPaused();if(S(requested,"player")!="h1")throw new Exception("Wrong shootout replay requested");
        var restored=new CareerPeriodPlayback(json.RootElement.Clone(),"Хозяева","Гости","h","a",1.1);parent.AddChild(restored);restored.VerifyCheckpoint(1.1);restored.VerifyReplayButtons();
        if(restored.index!=2||!restored.homeAttempts.Text.Contains("1 ●")||!restored.awayAttempts.Text.Contains("1 ○")||restored.feed.Text.Contains("Второй"))throw new Exception("Shootout checkpoint revealed future attempts");
        parent.RemoveChild(restored);restored.QueueFree();
        playback.Smoke();playback.VerifyReplayButtons();if(playback.replayButtons.GetChildCount()!=2)throw new Exception("Revealed shootout replay missing");if(playback.score[0]!=2||playback.score[1]!=1||!playback.soLabel.Text.Contains("1 : 0")||!playback.homeAttempts.Text.Contains("1 ●")||!playback.awayAttempts.Text.Contains("1 ×"))throw new Exception("Shootout presentation result differs");
        parent.RemoveChild(playback);playback.QueueFree();
    }
    private int RevealedGoalCount()=>events.Take(index).Count(e=>S(e,"type")=="goal"&&S(e,"player").Length>0);
    private int RevealedReplayCount()=>events.Take(index).Count(e=>S(e,"player").Length>0&&(shootout?(S(e,"type") is "so_goal" or "so_miss"):S(e,"type")=="goal"));
    private void VerifyReplayButtons()
    {
        int actual=replayButtons.GetChildCount();if(actual!=RevealedReplayCount())throw new Exception("Replay list disclosed an unrevealed event");
        if(replayArea.Visible!=(actual>0))throw new Exception("Replay visibility invalid");
    }
    internal bool RevealGoalForSmoke()
    {
        if(shootout)return false;VerifyReplayButtons();
        var goal=events.FirstOrDefault(e=>S(e,"type")=="goal"&&S(e,"player").Length>0);if(goal.ValueKind!=JsonValueKind.Object)return false;
        double goalTime=goal.GetProperty("sec").GetDouble();
        if(goalTime>start+.001)
        {
            var restored=new CareerPeriodPlayback(data,home,away,homeId,awayId,Math.Max(0,goalTime-start-.001));GetParent().AddChild(restored);restored.VerifyReplayButtons();
            if(restored.events.Take(restored.index).Any(e=>S(e,"type")=="goal"&&S(e,"player").Length>0))throw new Exception("Checkpoint disclosed future goal");
            GetParent().RemoveChild(restored);restored.QueueFree();
        }
        var after=new CareerPeriodPlayback(data,home,away,homeId,awayId,Math.Max(0,goalTime-start));GetParent().AddChild(after);after.VerifyReplayButtons();
        int expected=events.Count(e=>e.GetProperty("sec").GetDouble()<=goalTime&&S(e,"type")=="goal"&&S(e,"player").Length>0);if(after.RevealedGoalCount()!=expected)throw new Exception("Checkpoint failed to restore goal replays");
        GetParent().RemoveChild(after);after.QueueFree();
        playing=false;clock=Math.Max(clock,goalTime);Refresh();VerifyReplayButtons();return RevealedGoalCount()>0;
    }
    internal bool RevealAttemptForSmoke()
    {
        if(!shootout)return false;VerifyReplayButtons();
        int target=Array.FindIndex(events,e=>(S(e,"type") is "so_goal" or "so_miss")&&S(e,"player").Length>0);
        if(target<0)return false;playing=false;soClock=Math.Max(soClock,target);Refresh();VerifyReplayButtons();return RevealedReplayCount()>0;
    }
    internal void VerifyReplayPaused()
    {
        if(playing)throw new Exception("Period did not pause for replay");double beforeClock=clock,beforeShootout=soClock;int beforeIndex=index;_Process(.25);
        if(clock!=beforeClock||soClock!=beforeShootout||index!=beforeIndex)throw new Exception("Period advanced during replay");VerifyReplayButtons();
    }
    internal void VerifyCheckpoint(double expected)
    {
        double current=shootout?soClock:clock-start;
        if(playing||Math.Abs(current-expected)>0.00001)throw new Exception("Period checkpoint was not restored paused");
    }
    internal void InitialQuickSmoke()
    {
        if(!standalone||finished||index<1||!continueButton.Disabled)throw new Exception("Quick playback initial state invalid");
        int expected=shootout?1:events.TakeWhile(e=>e.GetProperty("sec").GetDouble()<=start).Count();
        if(index!=expected)throw new Exception("Quick playback exposed a future event");
        VerifyReplayButtons();
        if(liveAfter.ValueKind==JsonValueKind.Array&&index>0){var snapshot=liveAfter[index-1];var shots=snapshot.GetProperty("shots");if(!liveLabel.Text.Contains($"Броски {shots[0].GetInt32()} : {shots[1].GetInt32()}"))throw new Exception("Quick playback exposed future stats");}
    }
    internal void Smoke()
    {
        if(index<1||finished||continueButton.Disabled==false)throw new Exception("Playback initial state invalid");
        autoReplay="off";adviceOn=false; // the run-through checks the reveal; SettingsSmoke covers the automatic pauses
        if(!playing)play.EmitSignal(Godot.Button.SignalName.Pressed);
        double beforeClock=clock;play.EmitSignal(Godot.Button.SignalName.Pressed);if(playing)throw new Exception("Period pause failed");_Process(.2);if(clock!=beforeClock)throw new Exception("Paused clock moved");
        play.EmitSignal(Godot.Button.SignalName.Pressed);if(!playing)throw new Exception("Period resume failed");
        if(FindChild("PeriodSpeed_8",true,false) is not Button fast)throw new Exception("Period speed missing");fast.EmitSignal(Godot.Button.SignalName.Pressed);if(speed!=8)throw new Exception("Period speed failed");
        if(!shootout&&rink?.HasFrame!=true)throw new Exception("Period rink frame missing");
        if(liveAfter.ValueKind==JsonValueKind.Array&&index>0&&!liveLabel.Text.Contains($"Броски {liveAfter[index-1].GetProperty("shots")[0].GetInt32()} : {liveAfter[index-1].GetProperty("shots")[1].GetInt32()}"))throw new Exception("Live stats differ from revealed events");

        for(int i=0;i<30000&&!finished;i++)_Process(.25);
        if(!finished||continueButton.Disabled||index!=events.Length)throw new Exception("Period playback did not finish");
        var last=events.LastOrDefault(e=>e.TryGetProperty("score",out var s)&&s.ValueKind==JsonValueKind.Array&&s.GetArrayLength()==2);
        if(last.ValueKind==JsonValueKind.Object){var result=last.GetProperty("score");if(score[0]!=result[0].GetInt32()||score[1]!=result[1].GetInt32())throw new Exception("Playback final score differs");}
        if(liveAfter.ValueKind==JsonValueKind.Array&&liveAfter.GetArrayLength()>0){var shots=liveAfter[liveAfter.GetArrayLength()-1].GetProperty("shots");if(!liveLabel.Text.Contains($"Броски {shots[0].GetInt32()} : {shots[1].GetInt32()}"))throw new Exception("Final playback stats differ");}
    }
}

internal partial class PeriodRink : Control
{
    private RinkTimeline.Frame? frame;
    internal bool HasFrame=>frame!=null;
    internal PeriodRink(){CustomMinimumSize=new Vector2(0,180);SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    internal void SetFrame(RinkTimeline.Frame? value){frame=value;QueueRedraw();}
    internal RinkPainter.Kit[] Kits{get;set;}={RinkPainter.DefaultHome,RinkPainter.DefaultAway};
    internal Func<string,string?>? Number{get;set;}
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),Color.FromHtml("#0a1828"));
        var r=RinkPainter.Fit(Size,4);if(r.Size.X<8)return;
        RinkPainter.Markings(this,r);
        if(frame==null)return;
        foreach(var t in frame.Skaters)RinkPainter.Skater(this,r,t.Pos.X,t.Pos.Y,Kits[t.Side==1?1:0],t.Side,t.Goalie,Number?.Invoke(t.Id));
        if(frame.Faceoff)RinkPainter.Official(this,r,frame.Puck.X+1,frame.Puck.Y+6);
        RinkPainter.Puck(this,r,frame.Puck.X,frame.Puck.Y,frame.Puck.H);
    }
}
