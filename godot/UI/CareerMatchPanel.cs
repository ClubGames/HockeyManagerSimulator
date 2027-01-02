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
    private JsonElement goalEvents;private Task<bool>? replayPending;private Task<bool>? periodPending;private Task<bool>? advicePending;private Task<bool>? statsPending;private JsonObject? pendingPp,pendingSwap;
    public event Action<string,JsonObject>? ActionRequested;
    private static string S(JsonElement e,string key,string fallback="") => e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??fallback:fallback;
    private RinkPainter.Kit[] TeamKits(string homeKey,string awayKey)
    {
        RinkPainter.Kit Kit(string id,int side)=>state.TryGetProperty("teams",out var teams)&&teams.TryGetProperty(id,out var t)?RinkPainter.ClubKit(S(t,"primaryColor") is {Length:>0} p?p:null,S(t,"secondaryColor") is {Length:>0} q?q:null,side):side==0?RinkPainter.DefaultHome:RinkPainter.DefaultAway;
        return new[]{Kit(homeKey,0),Kit(awayKey,1)};
    }
    /// <summary>Shirt numbers of the save's players, for the club kits drawn in a replay.</summary>
    private string? ShirtNumber(string id)=>state.TryGetProperty("players",out var all)&&all.ValueKind==JsonValueKind.Object&&all.TryGetProperty(id,out var p)&&p.ValueKind==JsonValueKind.Object&&p.TryGetProperty("number",out var n)&&n.ValueKind==JsonValueKind.Number?n.GetRawText():null;
    private static bool B(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.True;
    /// <summary>Set right after a coach decision: the recalculated period continues playing without a pause.</summary>
    internal bool AutoPlay{get;set;}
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
                box.AddChild(Label("Тренер: решения до игры, в перерывах и по ходу просмотра, периоды рассчитываются целиком. Или выйдите на лёд и сыграйте матч сами.",12,Muted));
                if(state.TryGetProperty("press",out var press)&&press.ValueKind==JsonValueKind.Object)box.AddChild(Label("До матча проверьте пресс-конференцию во входящих.",12,Accent));
                long id=game.GetProperty("id").GetInt64();
                SeasonalTheme.AddVenuePicker(box,"CareerVenuePicker");
                var choices=new VBoxContainer{Name="CareerMatchChoices"};choices.AddThemeConstantOverride("separation",6);box.AddChild(choices);
                var start=Button("Начать матч · тренер");start.Name="CareerMatchStart";start.SizeFlagsHorizontal=SizeFlags.ExpandFill;choices.AddChild(start);start.Pressed+=()=>ActionRequested?.Invoke("matchStart",new JsonObject{["gameId"]=id});
                var play=Button("Сыграть самому · 2D",true);play.Name="CareerMatchPlay2D";play.SizeFlagsHorizontal=SizeFlags.ExpandFill;choices.AddChild(play);play.Pressed+=()=>ActionRequested?.Invoke("matchPlay",new JsonObject{["gameId"]=id});
                box.AddChild(Label("«Сыграть самому» — вы управляете хоккеистом на льду, остальных ведёт ИИ. Результат записывается после финальной сирены.",11,Muted));
                return;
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
            var skipConfirm=new ConfirmationDialog{Title="Пропустить просмотр?",DialogText="События и итог текущего отрезка откроются сразу. Результат не изменится."};AddChild(skipConfirm);skip.Pressed+=()=>PopupSized(skipConfirm,this);skipConfirm.Confirmed+=()=>ActionRequested?.Invoke("matchReveal",new JsonObject());
            double? cursor=journal.TryGetProperty("revealCursor",out var savedCursor)&&savedCursor.TryGetDouble(out double saved)&&double.IsFinite(saved)?saved:null;
            int matchVersion=journal.TryGetProperty("version",out var ver)&&ver.TryGetInt32(out int v)?v:0;bool canCoach=matchVersion is 2 or 3 or 4 or 5 or 6 or 7;
            if(matchVersion is 2 or 3 or 4)box.AddChild(Label("Матч начат в прежней версии. Для совместимости пересчёт использует старый механизм, где состояние вратарей может восстанавливаться неточно.",11,Muted));
            AddCancel(box);periodPending=PreparePeriod(host,statusLabel,h,a,homeKey,awayKey,cursor,canCoach,matchVersion>=3,matchVersion>=4,homeKey==S(state,"userTeamId"));return;
        }
        int journalVersion=journal.TryGetProperty("version",out var savedVersion)&&savedVersion.TryGetInt32(out int journalNumber)?journalNumber:0;
        var view=journal.GetProperty("view");string status=S(view,"status");var teams=state.GetProperty("teams");string home=S(view,"home"),away=S(view,"away");homeId=home;awayId=away;
        string Team(string id)=>teams.TryGetProperty(id,out var t)?S(t,"name",id):id;
        string Player(string id)=>state.GetProperty("players").TryGetProperty(id,out var p)?S(p,"name",id):id;
        var score=view.GetProperty("score");var shots=view.GetProperty("shots");
        string stage=status switch {"done"=>"Матч завершён", "so"=>"Серия буллитов", "ot"=>"Овертайм", _=>view.GetProperty("period").GetInt32()==0?"Перед матчем":$"Перерыв после периода {view.GetProperty("period").GetInt32()}"};
        int Stat(int side,string key)=>view.TryGetProperty("stats",out var st)&&st.ValueKind==JsonValueKind.Array&&st.GetArrayLength()==2&&st[side].TryGetProperty(key,out var value)&&value.TryGetInt32(out int n)?n:0;
        bool hasStats=view.TryGetProperty("stats",out var statsArr)&&statsArr.ValueKind==JsonValueKind.Array&&statsArr.GetArrayLength()==2;
        string periodLine=view.TryGetProperty("periodScores",out var periods)&&periods.ValueKind==JsonValueKind.Array&&periods.GetArrayLength()>0?string.Join(" · ",periods.EnumerateArray().Select(p=>$"{p[0].GetInt32()}:{p[1].GetInt32()}")):"";
        box.AddChild(MatchScoreboard(teams,home,away,score[0].GetInt32(),score[1].GetInt32(),stage,periodLine,status));
        // the same lines as before for the screen readers and the smoke: the compare bars below draw them
        var sr=Label($"{Team(home)}  {score[0].GetInt32()} : {score[1].GetInt32()}  {Team(away)} · {stage} · броски {shots[0].GetInt32()} : {shots[1].GetInt32()}",1,new Color(0,0,0,0));sr.Name="MatchSummaryText";sr.Visible=false;box.AddChild(sr);
        var compare=new VBoxContainer{Name="MatchCompare",SizeFlagsHorizontal=SizeFlags.ExpandFill};compare.AddThemeConstantOverride("separation",6);box.AddChild(compare);
        CompareRow(compare,"Броски",shots[0].GetInt32(),shots[1].GetInt32());
        if(hasStats)
        {
            CompareRow(compare,"Силовые",Stat(0,"hits"),Stat(1,"hits"));
            CompareRow(compare,"Штраф, мин",Stat(0,"pim"),Stat(1,"pim"),true);
            var pp=Label($"Большинство {Stat(0,"ppGoals")}/{Stat(0,"ppChances")} : {Stat(1,"ppGoals")}/{Stat(1,"ppChances")}",11,Muted);pp.HorizontalAlignment=HorizontalAlignment.Center;compare.AddChild(pp);
        }

        var goalie=S(view,"goalie");var backup=S(view,"backup");
        var goalies=new HFlowContainer{Name="MatchGoalies"};goalies.AddThemeConstantOverride("h_separation",6);goalies.AddThemeConstantOverride("v_separation",4);box.AddChild(goalies);
        goalies.AddChild(Chip("ВРАТАРЬ",Ice,10));goalies.AddChild(Label(Player(goalie),12,Text));
        goalies.AddChild(Chip("ЗАПАСНОЙ",Muted,10));goalies.AddChild(Label(backup.Length>0?Player(backup):"нет",12,Muted));
        var log=PanelBox(box,"Последние события");
        if(view.TryGetProperty("events",out var events)&&events.ValueKind==JsonValueKind.Array)
        {
            goalEvents=events;foreach(var e in events.EnumerateArray().TakeLast(10))log.AddChild(EventRow(S(e,"time"),S(e,"text"),S(e,"type")));
        }
        var replayEvents=goalEvents.ValueKind==JsonValueKind.Array?goalEvents.EnumerateArray().Where(e=>(S(e,"type") is "goal" or "so_goal" or "so_miss")&&S(e,"player").Length>0).ToArray():Array.Empty<JsonElement>();
        if(replayEvents.Length>0)
        {
            var replayBox=PanelBox(box,"Повторы голов и буллитов");replayBox.AddChild(Label("Голы генерируются как короткие физические микро-эпизоды (боты × боты) на движке матча. Буллиты показаны условно, без записи траекторий.",11,Muted));
            foreach(var e in replayEvents){var b=Button($"▶ {S(e,"time")} · {S(e,"text")}");b.Name=S(e,"type")=="goal"?"CareerGoalReplayButton":"CareerShootoutReplayButton";b.CustomMinimumSize=new Vector2(0,42);b.AutowrapMode=TextServer.AutowrapMode.WordSmart;b.Alignment=HorizontalAlignment.Left;b.SizeFlagsHorizontal=SizeFlags.ExpandFill;replayBox.AddChild(b);b.Pressed+=()=>{replayPending=OpenReplay(e);};}
            replayStatus=Label("",11,Muted);replayStatus.Name="ReplayStatus";replayBox.AddChild(replayStatus);replayHost=new VBoxContainer{Name="ReplayHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};replayBox.AddChild(replayHost);
        }
        if((status is "so" or "done")&&view.GetProperty("period").GetInt32()>0)
        {
            var summary=PanelBox(box,status=="done"?"Статистика матча":"Статистика перед буллитами");summary.Name="FinalMatchStats";
            var summaryStatus=Label("Подготовка статистики…",11,Muted);summary.AddChild(summaryStatus);statsPending=PrepareStats(summary,summaryStatus,Team(home),Team(away));
        }
        if(status!="done")
        {
            VBoxContainer? adviceHost=null,statsHost=null;Label? adviceStatus=null,statsStatus=null;
            if((status is "playing" or "ot")&&view.GetProperty("period").GetInt32()>0)
            {
                statsHost=PanelBox(box,"Статистика перерыва");statsHost.Name="IntermissionStats";statsStatus=Label("Подготовка статистики…",11,Muted);statsHost.AddChild(statsStatus);
                adviceHost=PanelBox(box,"Помощник тренера");adviceHost.Name="IntermissionAdvice";
                adviceHost.AddChild(Label("По раскрытым событиям матча. Вбрасывания в этой реконструкции не учитываются; выбор применяется к следующему отрезку.",11,Muted));
                adviceStatus=Label("Подготовка рекомендаций…",11,Muted);adviceHost.AddChild(adviceStatus);
            }
            var tacticsCard=PanelBox(box,"Тактика на следующий отрезок");
            var choiceFlow=new HFlowContainer{Name="CareerMatchChoiceFlow"};choiceFlow.AddThemeConstantOverride("h_separation",8);choiceFlow.AddThemeConstantOverride("v_separation",8);tacticsCard.AddChild(choiceFlow);
            var tactics=view.GetProperty("tactics");
            OptionButton Choice(string label,string current,params (string key,string text)[] choices)
            {
                // A small floor lets HFlowContainer wrap whole choices. A 210 px minimum forces overflow on
                // narrow phones; clipping the caption instead would reduce its minimum width to 1 px again.
                var field=new VBoxContainer{CustomMinimumSize=new Vector2(140,0),SizeFlagsHorizontal=SizeFlags.ExpandFill};field.AddThemeConstantOverride("separation",4);choiceFlow.AddChild(field);
                var caption=Label(label,12,Muted);caption.AutowrapMode=TextServer.AutowrapMode.WordSmart;caption.ClipText=false;caption.TextOverrunBehavior=TextServer.OverrunBehavior.NoTrimming;field.AddChild(caption);
                var option=new OptionButton { SizeFlagsHorizontal=SizeFlags.ExpandFill, CustomMinimumSize=new Vector2(0,40), FitToLongestItem=false, ClipText=true, TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis };field.AddChild(option);
                for(int i=0;i<choices.Length;i++){option.AddItem(choices[i].text);option.SetItemMetadata(i,choices[i].key);if(choices[i].key==current)option.Select(i);}return option;
            }
            string Selected(OptionButton b)=>b.GetItemMetadata(b.Selected).AsString();
            var fore=Choice("Форчек",S(tactics,"forecheck"),("balanced","Сбалансированный"),("aggressive","Агрессивный"),("trap","Ловушка"));
            var style=Choice("Атака",S(tactics,"style"),("balanced","Сбалансированная"),("shoot","Броски"),("cycle","Контроль шайбы"));
            var pull=Choice("Автоматическое снятие вратаря",S(tactics,"pullGoalie"),("normal","Обычное"),("early","Раннее"),("never","Не снимать"));
            var toggles=new HFlowContainer{Name="CareerMatchToggles"};toggles.AddThemeConstantOverride("h_separation",10);toggles.AddThemeConstantOverride("v_separation",6);tacticsCard.AddChild(toggles);
            CheckButton Check(string text,bool on=false,bool disabled=false){var c=new CheckButton{Text=text,ButtonPressed=on,Disabled=disabled,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(150,38),ClipText=true,TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};toggles.AddChild(c);return c;}
            var shortBench=Check("В три звена",B(view,"shortBench"));var empty=Check("Снять вратаря",B(view,"emptyNet"));
            var timeout=Check("Тайм-аут",false,B(view,"timeoutUsed"));var swap=Check("Смена вратаря",false,backup.Length==0);
            tacticsCard.AddChild(Label("Снятие вратаря действует в следующем игровом отрезке.",11,Muted));
            var shooters=new System.Collections.Generic.List<OptionButton>();
            if(status=="so"&&view.TryGetProperty("shootoutCandidates",out var candidates))
            {
                var ids=candidates.EnumerateArray().Select(x=>x.GetString()??"").Where(x=>x.Length>0).ToArray();
                for(int i=0;i<Math.Min(3,ids.Length);i++)shooters.Add(Choice($"Буллит {i+1}",ids[i],ids.Select(id=>(id,Player(id))).ToArray()));
            }
            if(adviceHost!=null&&adviceStatus!=null&&statsHost!=null&&statsStatus!=null)
            {
                var pending=Label("Перестановка большинства не выбрана. Изменение действует только в этом матче.",11,Muted);pending.Name="IntermissionPpPending";pending.Visible=journalVersion>=6;adviceHost.AddChild(pending);
                var clear=Button("Отменить перестановку большинства");clear.Name="IntermissionPpClear";clear.Disabled=true;clear.Visible=journalVersion>=6;adviceHost.AddChild(clear);
                void StagePp(string a,string b){pendingPp=new JsonObject{["a"]=a,["b"]=b};pending.Text=$"На следующий отрезок: {Player(a)} вместо {Player(b)} в 1-й бригаде.";clear.Disabled=false;}
                clear.Pressed+=()=>{pendingPp=null;pending.Text="Перестановка большинства не выбрана. Изменение действует только в этом матче.";clear.Disabled=true;};
                var swapPending=Label("Перестановка игроков не выбрана. Изменения действуют только в матче.",11,Muted);swapPending.Name="IntermissionSwapPending";swapPending.Visible=journalVersion>=7;adviceHost.AddChild(swapPending);
                var clearSwap=Button("Отменить перестановку игроков");clearSwap.Name="IntermissionSwapClear";clearSwap.Disabled=true;clearSwap.Visible=journalVersion>=7;adviceHost.AddChild(clearSwap);
                void StageSwap(string a,string b){pendingSwap=new JsonObject{["a"]=a,["b"]=b};swapPending.Text=$"На следующий отрезок: {Player(a)} ↔ {Player(b)}. Спецбригады обновятся автоматически.";clearSwap.Disabled=false;}
                clearSwap.Pressed+=()=>{pendingSwap=null;swapPending.Text="Перестановка игроков не выбрана. Изменения действуют только в матче.";clearSwap.Disabled=true;};
                advicePending=PrepareAdvice(adviceHost,adviceStatus,statsHost,statsStatus,Team(home),Team(away),fore,style,shortBench,swap,journalVersion>=6,StagePp,journalVersion>=7,StageSwap);
            }
            var next=Button(status=="so"?"Провести буллиты":status=="ot"?"Играть овертайм":"Играть период",true);next.Name="CareerMatchAdvance";MakePrimary(next);next.CustomMinimumSize=new Vector2(0,46);next.SizeFlagsHorizontal=SizeFlags.ExpandFill;box.AddChild(next);
            next.Pressed+=()=>{var list=new JsonArray();foreach(var shooter in shooters)list.Add(Selected(shooter));var step=new JsonObject{["forecheck"]=Selected(fore),["style"]=Selected(style),["pullGoalie"]=Selected(pull),["shortBench"]=shortBench.ButtonPressed,["emptyNet"]=empty.ButtonPressed,["timeout"]=timeout.ButtonPressed,["swapGoalie"]=swap.ButtonPressed,["shooters"]=list};if(pendingPp!=null)step["ppChange"]=pendingPp.DeepClone();if(pendingSwap!=null)step["swapChange"]=pendingSwap.DeepClone();ActionRequested?.Invoke("matchAdvance",step);};
        }
        else {var finish=Button("Подтвердить результат");finish.Name="CareerMatchCommit";box.AddChild(finish);finish.Pressed+=()=>ActionRequested?.Invoke("matchCommit",new JsonObject());}
        AddCancel(box);
        box.AddChild(Label("После каждого периода ход сохраняется. Другие решения карьеры доступны после завершения или отмены матча.",11,Muted));
    }
    private static void ShowAdvice(VBoxContainer host,Label status,JsonElement advice,bool backupAvailable,OptionButton fore,OptionButton style,CheckButton shortBench,CheckButton swap,bool allowPp,bool ppAvailable,JsonElement ppOptions,JsonElement players,Action<string,string> stagePp,bool allowSwap=false,bool swapAvailable=false,JsonElement swapOptions=default,Action<string,string>? stageSwap=null,JsonElement swapPositions=default)
    {
        if(advice.ValueKind!=JsonValueKind.Array)throw new FormatException("Нет рекомендаций помощника.");
        status.Text="Нажатие выбирает настройку; она сохранится при запуске следующего отрезка.";
        if(allowPp&&ppOptions.ValueKind==JsonValueKind.Object)
        {
            var first=new OptionButton{Name="IntermissionPpFirst",SizeFlagsHorizontal=SizeFlags.ExpandFill,FitToLongestItem=false,ClipText=true};
            var second=new OptionButton{Name="IntermissionPpSecond",SizeFlagsHorizontal=SizeFlags.ExpandFill,FitToLongestItem=false,ClipText=true};
            void Fill(OptionButton picker,string key){if(!ppOptions.TryGetProperty(key,out var ids)||ids.ValueKind!=JsonValueKind.Array)return;foreach(var item in ids.EnumerateArray()){string id=item.GetString()??"";if(id.Length==0)continue;string name=players.ValueKind==JsonValueKind.Object&&players.TryGetProperty(id,out var p)?S(p,"name",id):id;picker.AddItem(name);picker.SetItemMetadata(picker.ItemCount-1,id);}}
            Fill(first,"first");Fill(second,"second");host.AddChild(Label("Поменять игроков большинства на следующий отрезок",12,Ice));host.AddChild(Label("Из 1-й бригады",11,Muted));host.AddChild(first);host.AddChild(Label("Из 2-й бригады",11,Muted));host.AddChild(second);
            var manual=Button("Выбрать перестановку");manual.Name="IntermissionPpSelect";manual.Disabled=first.ItemCount==0||second.ItemCount==0;host.AddChild(manual);
            manual.Pressed+=()=>{if(!manual.Disabled&&first.Selected>=0&&second.Selected>=0){stagePp(second.GetItemMetadata(second.Selected).AsString(),first.GetItemMetadata(first.Selected).AsString());status.Text="Перестановка выбрана. Она сохранится при запуске следующего отрезка.";}};
            if(manual.Disabled)host.AddChild(Label("Нет доступных игроков в обеих бригадах.",11,Muted));
        }
        if(allowSwap&&swapOptions.ValueKind==JsonValueKind.Array)
        {
            host.AddChild(Label("Поменять двух полевых игроков на следующий отрезок",12,Ice));
            var first=new OptionButton{Name="IntermissionSwapFirst",SizeFlagsHorizontal=SizeFlags.ExpandFill,FitToLongestItem=false,ClipText=true};var second=new OptionButton{Name="IntermissionSwapSecond",SizeFlagsHorizontal=SizeFlags.ExpandFill,FitToLongestItem=false,ClipText=true};
            foreach(var item in swapOptions.EnumerateArray()){string id=item.GetString()??"";if(id.Length==0)continue;string name=players.ValueKind==JsonValueKind.Object&&players.TryGetProperty(id,out var p)?S(p,"name",id):id;string position=S(swapPositions,id);if(position.Length>0)name=position+" · "+name;foreach(var picker in new[]{first,second}){picker.AddItem(name);picker.SetItemMetadata(picker.ItemCount-1,id);}}
            host.AddChild(first);host.AddChild(second);if(second.ItemCount>1)second.Select(1);
            var manual=Button("Выбрать игроков");manual.Name="IntermissionSwapSelect";host.AddChild(manual);
            void Update()=>manual.Disabled=first.Selected<0||second.Selected<0||first.GetItemMetadata(first.Selected).AsString()==second.GetItemMetadata(second.Selected).AsString();
            first.ItemSelected+=_=>Update();second.ItemSelected+=_=>Update();Update();
            manual.Pressed+=()=>{if(!manual.Disabled){stageSwap?.Invoke(first.GetItemMetadata(first.Selected).AsString(),second.GetItemMetadata(second.Selected).AsString());status.Text="Перестановка выбрана. Она сохранится при запуске следующего отрезка.";}};
            host.AddChild(Label("При одновременном выборе сначала применяется изменение большинства, затем перестановка игроков.",11,Muted));
        }
        foreach(var hint in advice.EnumerateArray())
        {
            var row=new VBoxContainer{Name="IntermissionHint_"+S(hint,"id")};host.AddChild(row);
            string tone=S(hint,"tone");row.AddChild(Label(S(hint,"text"),12,tone=="bad"?Accent:tone=="good"?Ice:Text));
            if(!hint.TryGetProperty("action",out var action)||action.ValueKind!=JsonValueKind.Object)continue;
            string kind=S(action,"kind"),value=S(action,"value"),a=S(action,"a"),b=S(action,"b");bool shortValue=action.TryGetProperty("value",out var on)&&on.ValueKind==JsonValueKind.True;
            if(kind=="swap"&&!allowSwap||kind=="pp"&&!allowPp){row.AddChild(Label("Изменение игроков по этой подсказке в данном матче пока недоступно.",11,Muted));continue;}
            if(kind is not ("forecheck" or "style" or "shortBench" or "goalie" or "pp" or "swap"))continue;
            var button=Button(S(hint,"actionLabel","Применить"));button.Name="IntermissionHintAction_"+S(hint,"id");row.AddChild(button);
            if(kind=="goalie"&&(!backupAvailable||swap.Disabled)){button.Disabled=true;row.AddChild(Label("Запасной вратарь недоступен.",11,Muted));}
            if(kind=="swap"&&!swapAvailable){button.Disabled=true;row.AddChild(Label("Игроки сейчас недоступны для этой перестановки.",11,Muted));}
            if(kind=="pp"&&!ppAvailable){button.Disabled=true;row.AddChild(Label("Игроки сейчас недоступны для этой перестановки.",11,Muted));}
            button.Pressed+=()=>{
                if(kind=="forecheck"||kind=="style")
                {
                    var choice=kind=="forecheck"?fore:style;
                    for(int i=0;i<choice.ItemCount;i++)if(choice.GetItemMetadata(i).AsString()==value){choice.Select(i);break;}
                }
                else if(kind=="shortBench")shortBench.ButtonPressed=shortValue;
                else if(kind=="goalie"&&!button.Disabled)swap.ButtonPressed=true;
                else if(kind=="pp"&&!button.Disabled)stagePp(a,b);
                else if(kind=="swap"&&!button.Disabled)stageSwap?.Invoke(a,b);
                status.Text="Настройка выбрана. Она сохранится при запуске следующего отрезка.";
            };
        }
    }
    private async Task<bool> PrepareAdvice(VBoxContainer host,Label status,VBoxContainer statsHost,Label statsStatus,string homeName,string awayName,OptionButton fore,OptionButton style,CheckButton shortBench,CheckButton swap,bool allowPp,Action<string,string> stagePp,bool allowSwap,Action<string,string> stageSwap)
    {
        string script=RuntimeAssets.Read("res://assets/runtime/match-timeline.js"),career=RuntimeAssets.Read("res://assets/runtime/career-kernel.js"),liveSource=RuntimeAssets.Read("res://assets/runtime/live-career-kernel.js"),live3Source=RuntimeAssets.Read("res://assets/runtime/live-career-v3.js"),live4Source=RuntimeAssets.Read("res://assets/runtime/live-career-v4.js"),live5Source=RuntimeAssets.Read("res://assets/runtime/live-career-v5.js"),live6Source=RuntimeAssets.Read("res://assets/runtime/live-career-v6.js"),live7Source=RuntimeAssets.Read("res://assets/runtime/live-career-v7.js"),input=state.GetRawText();JsonObject? result=null;string? error=null;
        try{result=await JsThread.Run(()=>CareerTimelineKernel.Prepare(script,career,input,liveSource,live3Source,live4Source,live5Source,adviceOnly:true,live6Source:live6Source,live7Source:live7Source));}catch(Exception e){error=e.Message;}
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||!IsInsideTree()||IsQueuedForDeletion()){done.TrySetResult(false);return;}
            try
            {
                if(error!=null||result==null){status.Text="Советы недоступны: "+error;statsStatus.Text="Статистика недоступна: "+error;done.TrySetResult(false);return;}
                using var doc=JsonDocument.Parse(result.ToJsonString());statsHost.AddChild(new CareerBreakStats(doc.RootElement.GetProperty("breakStats"),state.GetProperty("players"),homeName,awayName));AddMatchHistory(statsHost,doc.RootElement.GetProperty("breakStats"),homeName,awayName);AddMatchShotMap(statsHost,doc.RootElement.GetProperty("breakStats"),homeName,awayName);statsStatus.Text="Только раскрытые события; счёт периода показан отдельно от счёта матча.";ShowAdvice(host,status,doc.RootElement.GetProperty("advice"),B(doc.RootElement,"backupAvailable"),fore,style,shortBench,swap,allowPp,B(doc.RootElement,"ppAvailable"),doc.RootElement.TryGetProperty("ppOptions",out var ppOptions)?ppOptions:default,state.GetProperty("players"),stagePp,allowSwap,B(doc.RootElement,"swapAvailable"),doc.RootElement.TryGetProperty("swapOptions",out var swapOptions)?swapOptions:default,stageSwap,doc.RootElement.TryGetProperty("swapPositions",out var swapPositions)?swapPositions:default);done.TrySetResult(true);
            }
            catch(Exception e){status.Text="Советы недоступны: "+e.Message;statsStatus.Text="Не удалось показать статистику: "+e.Message;done.TrySetResult(false);}
        }).CallDeferred();return await done.Task;
    }
    private void AddMatchHistory(VBoxContainer host,JsonElement stats,string homeName,string awayName)
    {
        if(!stats.TryGetProperty("history",out var events)||events.ValueKind!=JsonValueKind.Array)return;
        var log=new CareerRevealedLog(wholeMatch:true,homeId:homeId,awayId:awayId,home:homeName,away:awayName);host.AddChild(log);foreach(var e in events.EnumerateArray())log.Append(e);
    }
    private void AddMatchShotMap(VBoxContainer host,JsonElement stats,string homeName,string awayName)
    {
        if(!stats.TryGetProperty("shotMap",out var points)||points.ValueKind!=JsonValueKind.Array)return;var shots=points.Clone();var players=state.GetProperty("players").Clone();
        var toggle=Button("Карта бросков матча · xG");toggle.Name="MatchShotMapToggle";host.AddChild(toggle);
        var mapHost=new VBoxContainer{Name="MatchShotMapHost",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};host.AddChild(mapHost);
        toggle.Pressed+=()=>{mapHost.Visible=!mapHost.Visible;if(mapHost.Visible&&mapHost.GetChildCount()==0){var map=new CareerShotMap(shots,players,homeName,awayName){Name="MatchShotMap"};mapHost.AddChild(map);}};
    }
    private async Task<bool> PrepareStats(VBoxContainer host,Label status,string homeName,string awayName)
    {
        string script=RuntimeAssets.Read("res://assets/runtime/match-timeline.js"),career=RuntimeAssets.Read("res://assets/runtime/career-kernel.js"),live=RuntimeAssets.Read("res://assets/runtime/live-career-kernel.js"),v3=RuntimeAssets.Read("res://assets/runtime/live-career-v3.js"),v4=RuntimeAssets.Read("res://assets/runtime/live-career-v4.js"),v5=RuntimeAssets.Read("res://assets/runtime/live-career-v5.js"),v6=RuntimeAssets.Read("res://assets/runtime/live-career-v6.js"),v7=RuntimeAssets.Read("res://assets/runtime/live-career-v7.js"),input=state.GetRawText();JsonObject? result=null;string? error=null;
        try{result=await JsThread.Run(()=>CareerTimelineKernel.Prepare(script,career,input,live,v3,v4,v5,live6Source:v6,statsOnly:true,live7Source:v7));}catch(Exception e){error=e.Message;}
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||!IsInsideTree()||IsQueuedForDeletion()){done.TrySetResult(false);return;}
            try{if(error!=null||result==null){status.Text="Статистика недоступна: "+error;done.TrySetResult(false);return;}
                using var doc=JsonDocument.Parse(result.ToJsonString());host.AddChild(new CareerBreakStats(doc.RootElement.GetProperty("breakStats"),state.GetProperty("players"),homeName,awayName,onlyMatch:S(doc.RootElement,"kind")=="so"));AddMatchHistory(host,doc.RootElement.GetProperty("breakStats"),homeName,awayName);AddMatchShotMap(host,doc.RootElement.GetProperty("breakStats"),homeName,awayName);status.Text="Только раскрытые события матча.";done.TrySetResult(true);}
            catch(Exception e){status.Text="Не удалось показать статистику: "+e.Message;done.TrySetResult(false);}
        }).CallDeferred();return await done.Task;
    }
    internal async Task<bool> StatsReady()=>statsPending!=null&&await statsPending;
    internal async Task<bool> AdviceReady()=>advicePending!=null&&await advicePending;
    internal static void AdviceSmoke(Node parent)
    {
        var host=new VBoxContainer();parent.AddChild(host);var status=Label("",11,Muted);host.AddChild(status);
        var fore=new OptionButton();fore.AddItem("Сбалансированный");fore.SetItemMetadata(0,"balanced");fore.AddItem("Агрессивный");fore.SetItemMetadata(1,"aggressive");host.AddChild(fore);
        var style=new OptionButton();style.AddItem("Сбалансированная");style.SetItemMetadata(0,"balanced");style.AddItem("Броски");style.SetItemMetadata(1,"shoot");host.AddChild(style);
        var bench=new CheckButton();var swap=new CheckButton();host.AddChild(bench);host.AddChild(swap);
        using(var doc=JsonDocument.Parse("""[{"id":"shots","text":"Форчек","action":{"kind":"forecheck","value":"aggressive"}},{"id":"xg","text":"Стиль","action":{"kind":"style","value":"shoot"}},{"id":"bench","text":"Скамейка","action":{"kind":"shortBench","value":true}},{"id":"g","text":"Вратарь","action":{"kind":"goalie"}},{"id":"pp","text":"Большинство","action":{"kind":"pp","a":"a","b":"b"}}]"""))ShowAdvice(host,status,doc.RootElement,false,fore,style,bench,swap,false,false,default,default,(_,_)=>throw new Exception("Old journal staged a change"));
        void Press(string id){if(host.FindChild("IntermissionHintAction_"+id,true,false) is not Button b||b.Disabled)throw new Exception("Advice action missing: "+id);b.EmitSignal(Godot.Button.SignalName.Pressed);}
        Press("shots");Press("xg");Press("bench");
        if(fore.Selected!=1||style.Selected!=1||!bench.ButtonPressed||swap.ButtonPressed||!status.Text.Contains("сохранится"))throw new Exception("Advice did not select the pending decisions");
        if(host.FindChild("IntermissionHintAction_g",true,false) is not Button goalie||!goalie.Disabled||host.FindChild("IntermissionHintAction_pp",true,false)!=null)throw new Exception("Unavailable advice action was enabled");
        var modern=new VBoxContainer();parent.AddChild(modern);var modernStatus=Label("",11,Muted);modern.AddChild(modernStatus);string stagedA="",stagedB="";
        using(var doc=JsonDocument.Parse("""[{"id":"pp","text":"Большинство","action":{"kind":"pp","a":"a","b":"b"}}]"""))ShowAdvice(modern,modernStatus,doc.RootElement,false,fore,style,bench,swap,true,true,default,default,(a,b)=>{stagedA=a;stagedB=b;});
        if(modern.FindChild("IntermissionHintAction_pp",true,false) is not Button pp||pp.Disabled)throw new Exception("Power-play advice not enabled");pp.EmitSignal(Godot.Button.SignalName.Pressed);
        if(stagedA!="a"||stagedB!="b")throw new Exception("Power-play advice staged wrong players");
        var unavailable=new VBoxContainer();parent.AddChild(unavailable);var unavailableStatus=Label("",11,Muted);unavailable.AddChild(unavailableStatus);
        using(var doc=JsonDocument.Parse("""[{"id":"pp","text":"Большинство","action":{"kind":"pp","a":"a","b":"b"}}]"""))ShowAdvice(unavailable,unavailableStatus,doc.RootElement,false,fore,style,bench,swap,true,false,default,default,(_,_)=>throw new Exception("Unavailable power-play action invoked"));
        if(unavailable.FindChild("IntermissionHintAction_pp",true,false) is not Button blocked||!blocked.Disabled)throw new Exception("Unavailable power-play advice enabled");
        var playerSwap=new VBoxContainer();parent.AddChild(playerSwap);var swapStatus=Label("",11,Muted);playerSwap.AddChild(swapStatus);string swapA="",swapB="";
        using(var doc=JsonDocument.Parse("""[{"id":"fo","text":"Центр","action":{"kind":"swap","a":"a","b":"b"}}]"""))using(var options=JsonDocument.Parse("""["a","b"]"""))using(var positions=JsonDocument.Parse("""{"a":"Звено 1 · место 1","b":"Пара 1 · место 1"}"""))ShowAdvice(playerSwap,swapStatus,doc.RootElement,false,fore,style,bench,swap,true,true,default,default,(_,_)=>{},true,true,options.RootElement,(a,b)=>{swapA=a;swapB=b;},positions.RootElement);
        if(playerSwap.FindChild("IntermissionHintAction_fo",true,false) is not Button swapHint||swapHint.Disabled)throw new Exception("Skater advice unavailable");swapHint.EmitSignal(Godot.Button.SignalName.Pressed);if(swapA!="a"||swapB!="b")throw new Exception("Skater advice selected wrong players");
        if(playerSwap.FindChild("IntermissionSwapFirst",true,false) is not OptionButton first||playerSwap.FindChild("IntermissionSwapSecond",true,false) is not OptionButton second||playerSwap.FindChild("IntermissionSwapSelect",true,false) is not Button select||select.Disabled)throw new Exception("Skater selection unavailable");
        if(!first.GetItemText(0).Contains("Звено 1")||!second.GetItemText(1).Contains("Пара 1"))throw new Exception("Match lineup positions missing");second.Select(0);second.EmitSignal(OptionButton.SignalName.ItemSelected,0L);if(!select.Disabled)throw new Exception("Identical players accepted");second.Select(1);second.EmitSignal(OptionButton.SignalName.ItemSelected,1L);select.EmitSignal(Godot.Button.SignalName.Pressed);if(swapA!="a"||swapB!="b")throw new Exception("Manual swap selected wrong players");
        foreach(var box in new[]{host,modern,unavailable,playerSwap}){parent.RemoveChild(box);box.QueueFree();}
    }
    private void AddCancel(VBoxContainer box)
    {
        var cancel=Button("Отменить матч");cancel.Name="CareerMatchCancel";box.AddChild(cancel);
        var confirm=new ConfirmationDialog{Title="Отменить матч?",DialogText="Счёт и периоды не будут учтены, но использованная случайность сохраняется. Игровой день не продвинется."};AddChild(confirm);cancel.Pressed+=()=>PopupSized(confirm,this);confirm.Confirmed+=()=>ActionRequested?.Invoke("matchCancel",new JsonObject());
    }
    private async Task<bool> PreparePeriod(VBoxContainer host,Label status,string home,string away,string homeKey,string awayKey,double? cursor,bool canCoach,bool advanced,bool canSwapLines,bool userHome)
    {
        string script=RuntimeAssets.Read("res://assets/runtime/match-timeline.js"),career=RuntimeAssets.Read("res://assets/runtime/career-kernel.js"),liveSource=RuntimeAssets.Read("res://assets/runtime/live-career-kernel.js"),live3Source=RuntimeAssets.Read("res://assets/runtime/live-career-v3.js"),live4Source=RuntimeAssets.Read("res://assets/runtime/live-career-v4.js"),live5Source=RuntimeAssets.Read("res://assets/runtime/live-career-v5.js"),live6Source=RuntimeAssets.Read("res://assets/runtime/live-career-v6.js"),live7Source=RuntimeAssets.Read("res://assets/runtime/live-career-v7.js"),input=state.GetRawText();JsonObject? result=null;string? error=null;
        try{result=await JsThread.Run(()=>CareerTimelineKernel.Prepare(script,career,input,liveSource,live3Source,live4Source,live5Source,live6Source:live6Source,live7Source:live7Source));}catch(Exception e){error=e.Message;}
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)){done.TrySetResult(false);return;}
            try
            {
                if(error!=null||result==null){status.Text="Не удалось подготовить просмотр: "+error+". Можно пропустить его или отменить матч.";done.TrySetResult(false);return;}
                using var doc=JsonDocument.Parse(result.ToJsonString());var playback=new CareerPeriodPlayback(doc.RootElement.Clone(),home,away,homeKey,awayKey,cursor,canCoach,advanced:advanced,userHome:userHome,canSwapLines:canSwapLines,players:state.GetProperty("players"));playback.RinkKits=TeamKits(homeKey,awayKey);host.AddChild(playback);if(AutoPlay)playback.Resume();if(playback.ReplayHost!=null){replayHost=playback.ReplayHost;replayStatus=playback.ReplayStatus;playback.ReplayRequested+=goal=>{replayPending=OpenReplay(goal);};}playback.CoachingRequested+=(elapsed,kind)=>ActionRequested?.Invoke("matchLive",new JsonObject{["elapsed"]=elapsed,["kind"]=kind});playback.CheckpointRequested+=position=>ActionRequested?.Invoke("matchCheckpoint",new JsonObject{["position"]=position});playback.Completed+=()=>ActionRequested?.Invoke("matchReveal",new JsonObject());status.Text="";done.TrySetResult(true);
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
        if(replayHost==null||replayStatus==null)return false;int request=++replayRequest;string script=RuntimeAssets.Read("res://assets/runtime/replay-kernel.js"),microScript=RuntimeAssets.Read("res://assets/runtime/interactive-shootout.js"),stateText=state.GetRawText(),eventText=goal.GetRawText();
        replayStatus.Text="Готовим физический 3D-повтор (боты × боты)…";string? error=null;JsonObject? result=null;
        bool shootout=S(goal,"type") is "so_goal" or "so_miss";
        uint microSeed=(uint)System.Random.Shared.Next(1,int.MaxValue);
        try{result=await JsThread.Run(()=>shootout?ShootoutReplay.Create(goal,state.GetProperty("players"),homeId,awayId):CareerReplayKernel.CreateOrMicro(microScript,script,stateText,eventText,homeId,awayId,microSeed));}catch(Exception e){error=e.Message;}
        var completion=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||request!=replayRequest){completion.TrySetResult(false);return;}
            try
            {
                foreach(Node child in replayHost.GetChildren()){replayHost.RemoveChild(child);child.QueueFree();}
                if(error!=null||result==null){replayStatus.Text=error!=null?"Не удалось построить повтор: "+error:"Недостаточно данных для повтора этого события.";completion.TrySetResult(false);return;}
                using var parsed=JsonDocument.Parse(result.ToJsonString());var kits=TeamKits(homeId,awayId);var teamsAll=state.TryGetProperty("teams",out var ta)?ta:default;JsonElement Team(string id)=>teamsAll.ValueKind==JsonValueKind.Object&&teamsAll.TryGetProperty(id,out var t)?t:default;
                var replay=new CareerGoalReplay(parsed.RootElement.Clone(),$"{S(goal,"time")} · {S(goal,"text")}",shootout:shootout,kits:kits,number:ShirtNumber){Broadcast=shootout?null:ReplayBroadcast.ForGoal(goal,homeId,Team(homeId),Team(awayId),state.TryGetProperty("players",out var pl)?pl:default,kits)};replayHost.AddChild(replay);replayStatus.Text="";
                var close=Button("Закрыть повтор");close.Name="ReplayClose";replayHost.AddChild(close);close.Pressed+=()=>{replayRequest++;foreach(Node child in replayHost.GetChildren()){replayHost.RemoveChild(child);child.QueueFree();}};
                completion.TrySetResult(true);
            }
            catch(Exception e){replayStatus.Text="Не удалось показать повтор: "+e.Message;completion.TrySetResult(false);}
        }).CallDeferred();return await completion.Task;
    }
    internal static async Task ShootoutReplaySmoke(Node parent)
    {
        using var state=JsonDocument.Parse("""{"day":0,"userTeamId":"h","schedule":[[]],"players":{"h1":{"name":"Бьющий"},"ag":{"name":"Вратарь"}}}""");
        using var attempt=JsonDocument.Parse("""{"type":"so_miss","team":"h","player":"h1","goalie":"ag","time":"1-й раунд","text":"Попытка не забита"}""");
        string original=state.RootElement.GetRawText();var panel=new CareerMatchPanel(state.RootElement.Clone()){homeId="h",awayId="a"};parent.AddChild(panel);
        panel.replayHost=new VBoxContainer();panel.AddChild(panel.replayHost);panel.replayStatus=Label("",11,Muted);panel.AddChild(panel.replayStatus);
        try{
            if(!await panel.OpenReplay(attempt.RootElement.Clone())||panel.FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay)throw new Exception("Career shootout replay failed: "+panel.replayStatus.Text);
            replay.Smoke();if(panel.FindChild("ReplayClose",true,false) is not Button close)throw new Exception("Career shootout replay close missing");close.EmitSignal(Godot.Button.SignalName.Pressed);
            if(panel.replayHost.GetChildCount()!=0||panel.state.GetRawText()!=original)throw new Exception("Career shootout replay changed state or did not close");
        }finally{parent.RemoveChild(panel);panel.QueueFree();}
    }
    internal async Task<bool> ReplaySmoke()
    {
        if(goalEvents.ValueKind!=JsonValueKind.Array)return false;var goal=goalEvents.EnumerateArray().FirstOrDefault(e=>S(e,"type")=="goal"&&S(e,"player").Length>0);
        if(goal.ValueKind!=JsonValueKind.Object)return false;
        if(FindChild("CareerGoalReplayButton",true,false) is not Button button)throw new Exception("Replay button missing");button.EmitSignal(Godot.Button.SignalName.Pressed);
        if(replayPending==null||!await replayPending)throw new Exception("Replay reconstruction failed: "+replayStatus?.Text);
        if(FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay)throw new Exception("Replay control missing");replay.Smoke();return true;
    }

    /// <summary>The intermission's scoreboard (PlayMatch.tsx header in the new palette): the clubs' emblems and names, the
    /// big score, the stage chip and the periods.</summary>
    private static Control MatchScoreboard(JsonElement teams,string home,string away,int hs,int @as,string stage,string periods,string status)
    {
        var card=new PanelContainer{Name="MatchScoreboard",SizeFlagsHorizontal=SizeFlags.ExpandFill};
        var style=UiTheme.Flat(new Color("090e17",.94f),3,12,10,new Color(Ice,.35f),1);style.BorderWidthTop=2;card.AddThemeStyleboxOverride("panel",style);
        var v=new VBoxContainer();v.AddThemeConstantOverride("separation",6);card.AddChild(v);
        var row=new HBoxContainer{Alignment=BoxContainer.AlignmentMode.Center};row.AddThemeConstantOverride("separation",10);v.AddChild(row);
        Control Side(string id)
        {
            var team=teams.TryGetProperty(id,out var t)?t:default;
            var col=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill,Alignment=BoxContainer.AlignmentMode.Center};col.AddThemeConstantOverride("separation",3);
            var logo=CareerChrome.TeamLogo(team,40);logo.SizeFlagsHorizontal=SizeFlags.ShrinkCenter;col.AddChild(logo);
            var name=Label(team.ValueKind==JsonValueKind.Object?S(team,"short",id):id,12,Text,true);name.HorizontalAlignment=HorizontalAlignment.Center;name.AutowrapMode=TextServer.AutowrapMode.Off;name.ClipText=true;col.AddChild(name);
            return col;
        }
        row.AddChild(Side(home));
        var mid=new VBoxContainer{Alignment=BoxContainer.AlignmentMode.Center};mid.AddThemeConstantOverride("separation",2);row.AddChild(mid);
        var sc=Label($"{hs} : {@as}",30,Colors.White,true);sc.HorizontalAlignment=HorizontalAlignment.Center;sc.AutowrapMode=TextServer.AutowrapMode.Off;mid.AddChild(sc);
        var chip=Chip(stage.ToUpperInvariant(),status=="done"?Good:status is "so" or "ot"?Gold:Accent,10);chip.HorizontalAlignment=HorizontalAlignment.Center;mid.AddChild(chip);
        row.AddChild(Side(away));
        if(periods.Length>0){var p=Label("По периодам: "+periods,11,Muted);p.HorizontalAlignment=HorizontalAlignment.Center;v.AddChild(p);}
        return card;
    }
    /// <summary>A compare bar (MatchReview.tsx stat rows): the numbers at the ends, the shares as ice (home) and red (away).</summary>
    private static void CompareRow(VBoxContainer parent,string title,int a,int b,bool lowerBetter=false)
    {
        var v=new VBoxContainer();v.AddThemeConstantOverride("separation",2);parent.AddChild(v);
        var head=new HBoxContainer();v.AddChild(head);
        var left=Label(a.ToString(),12,lowerBetter?(a<b?Good:Text):(a>b?Good:Text),true);left.AutowrapMode=TextServer.AutowrapMode.Off;head.AddChild(left);
        var t=Label(title,11,Muted);t.HorizontalAlignment=HorizontalAlignment.Center;t.SizeFlagsHorizontal=SizeFlags.ExpandFill;head.AddChild(t);
        var right=Label(b.ToString(),12,lowerBetter?(b<a?Good:Text):(b>a?Good:Text),true);right.AutowrapMode=TextServer.AutowrapMode.Off;head.AddChild(right);
        var bar=new HBoxContainer{CustomMinimumSize=new Vector2(0,5)};bar.AddThemeConstantOverride("separation",2);v.AddChild(bar);
        float total=Math.Max(1,a+b);
        var l=new Panel{SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsStretchRatio=Math.Max(.02f,a/total),CustomMinimumSize=new Vector2(0,5)};l.AddThemeStyleboxOverride("panel",UiTheme.Flat(a+b==0?Line:Ice,0,0,0));bar.AddChild(l);
        var r=new Panel{SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsStretchRatio=Math.Max(.02f,b/total),CustomMinimumSize=new Vector2(0,5)};r.AddThemeStyleboxOverride("panel",UiTheme.Flat(a+b==0?Line:Accent,0,0,0));bar.AddChild(r);
    }
    /// <summary>A journal line: the time as a pill, a goal in gold with a green edge, a penalty in red.</summary>
    private static Control EventRow(string time,string text,string type)
    {
        bool goal=type is "goal" or "so_goal",pen=type.Contains("pen",StringComparison.Ordinal);
        var row=new HBoxContainer{Name="MatchEventRow"};row.AddThemeConstantOverride("separation",8);
        var t=Label(time.Length>0?time:"—",10,goal?Bg:Ice,true);t.AutowrapMode=TextServer.AutowrapMode.Off;t.CustomMinimumSize=new Vector2(44,0);t.HorizontalAlignment=HorizontalAlignment.Center;t.SizeFlagsVertical=SizeFlags.ShrinkBegin;
        t.AddThemeStyleboxOverride("normal",UiTheme.Flat(goal?Gold:new Color(Bg,.7f),4,4,2,goal?Gold:new Color(Line,.8f),1));row.AddChild(t);
        var body=Label(text,12,goal?Text:pen?new Color(1f,.62f,.62f):Muted,goal);body.SizeFlagsHorizontal=SizeFlags.ExpandFill;row.AddChild(body);
        return row;
    }
}
