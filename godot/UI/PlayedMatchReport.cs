using System;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Read-only books of an isolated, actually played match; never a career result.</summary>
internal partial class PlayedMatchReport : Control
{
    private readonly JsonObject data, metadata, replayInfo;
    private readonly Func<int,JsonObject> loadReplay;
    private ScrollContainer scroll = null!;
    private Button back = null!;
    private CareerGoalReplay? activeReplay;
    internal event Action? Closed;
    internal PlayedMatchReport(JsonObject data, JsonObject metadata, JsonObject replayInfo, Func<int,JsonObject> loadReplay)
    { this.data=data;this.metadata=metadata;this.replayInfo=replayInfo;this.loadReplay=loadReplay;Name="PlayedMatchReport"; }
    private static string Str(JsonNode? n,string fallback="") => n is JsonValue v&&v.TryGetValue<string>(out var s)?s:fallback;
    private static int Int(JsonNode? n) => n is JsonValue v&&v.TryGetValue<int>(out var x)?x:0;
    private string Player(string id)=>Str(metadata["players"]?[id]?["name"],id);
    private string? ShirtNumber(string id)=>metadata["players"]?[id]?["number"] is JsonValue n?n.ToJsonString().Trim('"'):null;
    private string Team(JsonNode? n)
    {
        string id=Str(n);
        if(id==Str(metadata["home"]?["id"]))return "Х · "+Str(metadata["home"]?["short"],"Хозяева");
        if(id==Str(metadata["away"]?["id"]))return "Г · "+Str(metadata["away"]?["short"],"Гости");
        return "—";
    }
    private static string Clock(double value)
    {
        int seconds=(int)Math.Ceiling(Math.Clamp(value,0,100000));
        return $"{seconds/60:00}:{seconds%60:00}";
    }
    private void Section(VBoxContainer body,string title,string contents,string name)
    {
        var section=PanelBox(body,title);var label=Label(contents,13,Text);label.Name=name;section.AddChild(label);
    }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);var bg=Background();AddChild(bg);bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll=new ScrollContainer{Name="PlayedReportScroll",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};AddChild(scroll);scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll.OffsetLeft=12;scroll.OffsetTop=8;scroll.OffsetRight=-12;scroll.OffsetBottom=-8;
        var body=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",8);scroll.AddChild(body);
        back=Button("← Назад к матчу",true);back.Name="PlayedReportBack";body.AddChild(back);back.Pressed+=()=>Closed?.Invoke();
        bool done=Str(data["phase"])=="done",live=Str(data["phase"])=="playing";
        body.AddChild(Label(done?"ИТОГ УПРАВЛЯЕМОГО МАТЧА":live?"ПРОТОКОЛ · ПАУЗА":"ПРОТОКОЛ · ПЕРЕРЫВ",20,Ice,true));
        var score=data["score"] as JsonArray;string home=Str(metadata["home"]?["short"],"Хозяева"),away=Str(metadata["away"]?["short"],"Гости");
        var scoreLabel=Label($"Х {home}  {Int(score?[0])} : {Int(score?[1])}  {away} Г",20,Text,true);scoreLabel.Name="PlayedReportScore";body.AddChild(scoreLabel);
        body.AddChild(Label("Только сыгранные события; время — до конца периода. Результат не сохраняется и не влияет на карьеру.",12,Muted));
        var periods=data["periodScores"] as JsonArray;bool shootout=data["shootout"] is JsonArray;
        if(periods!=null){var parts=periods.Select((p,i)=>$"{(shootout&&i==periods.Count-1?"Б":i<3?(i+1).ToString(CultureInfo.InvariantCulture):"ОТ")} {Int(p?[0])}:{Int(p?[1])}");
            var line=Label("По отрезкам: "+string.Join(" · ",parts)+(live?" · текущий отрезок не завершён":""),13,Ice);line.Name="PlayedReportPeriods";body.AddChild(line);}
        if(shootout){var so=(JsonArray)data["shootout"]!;body.AddChild(Label($"Буллиты {Int(so[0])}:{Int(so[1])}. В итоговый счёт победителю добавлена одна шайба.",12,Muted));}
        var stats=data["stats"] as JsonArray;var h=stats?[0];var a=stats?[1];
        Section(body,"Статистика",$"Броски в створ: {Int(h?["shots"])} : {Int(a?["shots"])}\nСиловые приёмы: {Int(h?["hits"])} : {Int(a?["hits"])}\nШтрафные минуты: {Int(h?["pim"])} : {Int(a?["pim"])}\nБольшинство: {Int(h?["ppGoals"])} / {Int(h?["ppChances"])} : {Int(a?["ppGoals"])} / {Int(a?["ppChances"])}","PlayedReportStats");
        if(data["shotMap"] is JsonArray shots)
        {
            var mapToggle=Button("Карта бросков · xG");mapToggle.Name="PlayedShotMapToggle";body.AddChild(mapToggle);
            var host=new VBoxContainer{Name="PlayedShotMapHost",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(host);
            mapToggle.Pressed+=()=>{
                host.Visible=!host.Visible;
                if(host.Visible&&host.GetChildCount()==0){using var shotDoc=JsonDocument.Parse(shots.ToJsonString());using var playerDoc=JsonDocument.Parse(metadata["players"]!.ToJsonString());
                    host.AddChild(new CareerShotMap(shotDoc.RootElement.Clone(),playerDoc.RootElement.Clone(),home,away));}
            };
        }
        var events=data["events"] as JsonArray;
        var goals=events?.Where(e=>Str(e?["type"])=="goal").Select(e=>$"{Period(Int(e?["period"]))} · {Str(e?["time"])} · {Team(e?["team"])} · {Str(e?["text"])}").ToArray()??Array.Empty<string>();
        var penalties=events?.Where(e=>Str(e?["type"])=="penalty").Select(e=>$"{Period(Int(e?["period"]))} · {Str(e?["time"])} · {Team(e?["team"])} · {Str(e?["text"])}").ToArray()??Array.Empty<string>();
        Section(body,"Голы",goals.Length==0?(done?"Голов с игры не было.":"Голов с игры пока нет."):string.Join("\n",goals),"PlayedReportGoals");
        if(live&&goals.Length>0)body.AddChild(Label("Для записей голов закройте протокол и нажмите «Повтор».",12,Muted));
        if(!live&&goals.Length>0)
        {
            var section=PanelBox(body,"Записи голов");
            section.AddChild(Label("Позиции из сыгранного матча. Не сохраняются; доступны последние 20 голов. Серия буллитов сюда не входит.",12,Muted));
            var info=replayInfo["goals"] as JsonArray;
            var host=new VBoxContainer{Name="PlayedGoalReplayHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};
            for(int i=0;i<goals.Length;i++)
            {
                int index=i;var entry=info!=null&&i<info.Count?info[i]:null;
                bool available=entry?["available"]?.GetValue<bool>()==true;
                var row=new VBoxContainer{Name=$"PlayedGoalReplayRow_{i}",SizeFlagsHorizontal=SizeFlags.ExpandFill};row.AddThemeConstantOverride("separation",3);section.AddChild(row);
                var summary=Label($"Гол {i+1} · {goals[i]}",12,Text);summary.Name=$"PlayedGoalReplaySummary_{i}";row.AddChild(summary);
                var open=Button(available?"Смотреть запись":"Нет записи");open.Name=$"PlayedGoalReplay_{i}";open.Disabled=!available;row.AddChild(open);
                string note=Str(entry?["reason"])=="limit"?"Запись удалена из памяти: лимит 20 голов.":"Запись недоступна.";
                if(available)
                {
                    bool shortStart=entry?["shortStart"]?.GetValue<bool>()==true,shortEnd=entry?["shortEnd"]?.GetValue<bool>()==true;
                    note=shortStart&&shortEnd?"Начало и конец записи сокращены.":shortStart?"Начало записи сокращено.":shortEnd?"Конец записи сокращён.":"";
                    open.Pressed+=()=>{
                        foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}activeReplay=null;
                        try {
                            var result=loadReplay(index);if(result["clip"] is not JsonObject clip)throw new FormatException("Запись недоступна.");
                            using var doc=JsonDocument.Parse(clip.ToJsonString());
                            if(note.Length>0)host.AddChild(Label(note,12,Ice));
                            var hint=Label("Когда выбрана кнопка воспроизведения: пробел/A — пауза, стрелки влево/вправо или LB/RB — перемотка на 2 секунды. Крестовина перемещает фокус между кнопками.",12,Muted);hint.Name="PlayedGoalReplayHint";host.AddChild(hint);
                            var playback=new CareerGoalReplay(doc.RootElement.Clone(),goals[index],recorded:true,kits:RinkPainter.KitsFrom(metadata),number:ShirtNumber){Metadata=metadata,Broadcast=ReplayBroadcast.FromRecorded(metadata,entry)};host.AddChild(playback);activeReplay=playback;
                            if(playback.FindChild("ReplayPlay",true,false) is Button play)play.GrabFocus();
                        } catch(Exception ex) {var error=Label("Не удалось открыть запись: "+ex.Message,12,Muted);error.Name="PlayedGoalReplayError";host.AddChild(error);}
                        var close=Button("Закрыть запись");close.Name="PlayedGoalReplayClose";host.AddChild(close);
                        if(activeReplay==null)close.GrabFocus();
                        close.Pressed+=()=>{activeReplay=null;foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}open.GrabFocus();};
                        Callable.From(()=>{if(GodotObject.IsInstanceValid(this)&&GodotObject.IsInstanceValid(host)&&IsInsideTree()&&host.IsInsideTree())scroll.EnsureControlVisible(host);}).CallDeferred();
                    };
                }
                if(note.Length>0){var label=Label(note,11,Muted);label.Name=$"PlayedGoalReplayNote_{i}";row.AddChild(label);}
            }
            section.AddChild(host);
        }
        Section(body,"Удаления",penalties.Length==0?(done?"Удалений не было.":"Удалений пока нет."):string.Join("\n",penalties),"PlayedReportPenalties");
        if(live&&data["boxed"] is JsonArray boxed)
        {
            var lines=new System.Collections.Generic.List<string>();
            for(int side=0;side<2;side++)if(boxed[side] is JsonArray entries)foreach(var entry in entries){
                string name=Player(Str(entry?["id"]));double left=entry?["left"]?.GetValue<double>()??0;
                lines.Add($"{(side==0?"Х":"Г")} · {(side==0?home:away)} · {name} · {Clock(left)} игрового времени");
            }
            Section(body,"Игроки в боксе · меньшинство",(lines.Count==0?"Нет игроков в боксе, уменьшающих состав.":string.Join("\n",lines))+"\nВзаимные и дисциплинарные удаления без меньшинства здесь не показаны.","PlayedReportLiveBox");
        }
        if(!done&&data["carry"] is JsonArray carry)
        {
            var lines=new System.Collections.Generic.List<string>();
            for(int side=0;side<2;side++)if(carry[side] is JsonArray entries)foreach(var entry in entries)
            {
                string name=Player(Str(entry?["id"]));bool ejected=entry?["ejected"]?.GetValue<bool>()==true,full=entry?["fullStrength"]?.GetValue<bool>()==true;
                double left=entry?["left"]?.GetValue<double>()??0;
                lines.Add($"{(side==0?"Х":"Г")} · {(side==0?home:away)} · {name} · {(ejected?"до конца матча":"до окончания: "+Clock(left)+" игрового времени")}{(full&&!ejected?" · без уменьшения состава":"")}");
            }
            Section(body,"Перенос удалений",lines.Count==0?"Незаконченных удалений нет.":string.Join("\n",lines),"PlayedReportCarry");
        }
        if(data["attempts"] is JsonArray attempts&&attempts.Count>0)
        {
            var lines=attempts.Select(x=>$"Раунд {Int(x?["round"])} · {(Int(x?["side"])==0?"Х":"Г")} · {(Int(x?["side"])==0?home:away)} · {Player(Str(x?["shooter"]))} — {(x?["goal"]?.GetValue<bool>()==true?"гол":"не забит")}");
            Section(body,"Буллиты",string.Join("\n",lines),"PlayedReportAttempts");
        }
        back.GrabFocus();
    }
    private static string Period(int p)=>p<=3?$"{p} период":"ОТ";
    internal bool ShowMapForCapture()
    {
        if(FindChild("PlayedShotMapToggle",true,false) is not Button toggle)return false;
        if(FindChild("PlayedShotMapHost",true,false) is not VBoxContainer host)return false;
        if(!host.Visible)toggle.EmitSignal(Godot.Button.SignalName.Pressed);
        return host.Visible&&FindChild("CareerShotMap",true,false) is CareerShotMap map&&map.TotalShotCount==(data["shotMap"] as JsonArray)?.Count;
    }
    internal bool ScrollMapForCapture()
    {
        if(FindChild("ShotRink",true,false) is not Control rink)return false;
        scroll.EnsureControlVisible(rink);return rink.Size.X>0&&rink.Size.X<=scroll.Size.X+1;
    }
    internal void MapSmoke()
    {
        if(!Team(metadata["home"]?["id"]).StartsWith("Х · ",StringComparison.Ordinal)||!Team(metadata["away"]?["id"]).StartsWith("Г · ",StringComparison.Ordinal))throw new Exception("Played report lost home/away identity");
        if(!ShowMapForCapture())throw new Exception("Played shot map did not open or lost shots");
        if(FindChild("CareerShotMap",true,false) is not CareerShotMap map)throw new Exception("Played shot map missing");map.PlayedMapSmoke();
        if(FindChild("PlayedShotMapToggle",true,false) is not Button toggle||FindChild("PlayedShotMapHost",true,false) is not VBoxContainer host)throw new Exception("Played shot map controls missing");
        toggle.EmitSignal(Godot.Button.SignalName.Pressed);if(host.Visible)throw new Exception("Played shot map did not close");
    }
    // Shortcuts are scoped to the playback button: other report buttons and the
    // seek slider retain normal keyboard/gamepad focus and activation behaviour.
    private bool PlaybackFocused()=>activeReplay!=null&&activeReplay.FindChild("ReplayPlay",true,false) is Button play&&play.HasFocus();
    internal bool PlaybackKey(Key key)
    {
        if(!PlaybackFocused())return false;
        if(key==Key.Space){activeReplay!.TogglePlayback();return true;}
        if(key is Key.Left or Key.Right){activeReplay!.SeekBy(key==Key.Left?-2:2);return true;}
        return false;
    }
    internal bool PlaybackButton(JoyButton button)
    {
        if(!PlaybackFocused())
        {
            // Godot 4.4.1 ui_accept has no gamepad mapping: activate the focused
            // report button (back, map, goal replay entries) explicitly.
            if(button==JoyButton.A&&GetViewport()?.GuiGetFocusOwner() is Godot.Button focused&&focused is not OptionButton&&!focused.Disabled&&IsAncestorOf(focused))
            {focused.EmitSignal(Godot.Button.SignalName.Pressed);return true;}
            return false;
        }
        if(button==JoyButton.A){activeReplay!.TogglePlayback();return true;}
        if(button is JoyButton.LeftShoulder or JoyButton.RightShoulder){activeReplay!.SeekBy(button==JoyButton.LeftShoulder?-2:2);return true;}
        return false;
    }
    internal void LiveBoxSmoke()
    {
        var teams=new JsonObject{["home"]=new JsonObject{["id"]="h",["short"]="Х"},["away"]=new JsonObject{["id"]="a",["short"]="Г"},
            ["players"]=new JsonObject{["hp"]=new JsonObject{["name"]="Игрок Х"},["ap"]=new JsonObject{["name"]="Игрок Г"}}};
        var sample=new JsonObject{["phase"]="playing",["score"]=new JsonArray(0,0),["stats"]=new JsonArray(new JsonObject(),new JsonObject()),["events"]=new JsonArray(),
            ["boxed"]=new JsonArray(new JsonArray(new JsonObject{["id"]="hp",["left"]=.1}),new JsonArray(new JsonObject{["id"]="ap",["left"]=120.1}))};
        var mock=new PlayedMatchReport(sample,teams,new JsonObject(),_=>throw new Exception("Unexpected replay load"));var parent=GetParent();parent.AddChild(mock);
        try{
            if(mock.FindChild("PlayedReportLiveBox",true,false) is not Label box||!box.Text.Contains("Х · Х · Игрок Х · 00:01")||!box.Text.Contains("Г · Г · Игрок Г · 02:01")||!box.Text.Contains("Взаимные")||mock.FindChild("PlayedReportCarry",true,false)!=null)throw new Exception("Live box side, player or time wrong");
        }finally{parent.RemoveChild(mock);mock.QueueFree();}
        back.GrabFocus();
    }
    internal bool CloseReplay()
    {
        if(FindChild("PlayedGoalReplayClose",true,false) is not Button close)return false;
        close.EmitSignal(Godot.Button.SignalName.Pressed);return true;
    }
    internal bool ReplaySmoke(bool leaveOpen=false)
    {
        if(replayInfo["goals"] is not JsonArray entries||entries.Count==0)return false;
        int selected=-1;
        for(int i=0;i<entries.Count;i++){
            if(FindChild($"PlayedGoalReplay_{i}",true,false) is not Button button)throw new Exception("Goal replay control missing");
            bool available=entries[i]?["available"]?.GetValue<bool>()==true;
            if(button.Disabled==available)throw new Exception("Goal replay availability wrong");
            if(available&&selected<0)selected=i;
        }
        if(selected<0)return false;
        var open=(Button)FindChild($"PlayedGoalReplay_{selected}",true,false);open.EmitSignal(Godot.Button.SignalName.Pressed);
        if(FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay||FindChild("ReplayDisclaimer",true,false) is not Label disclaimer||!disclaimer.Text.Contains("Записанные позиции"))throw new Exception("Recorded goal replay missing or mislabeled");
        replay.Smoke();
        if(!CloseReplay())throw new Exception("Goal replay close missing");
        if(FindChild("CareerGoalReplay",true,false)!=null||CloseReplay())throw new Exception("Goal replay did not close");
        if(leaveOpen)open.EmitSignal(Godot.Button.SignalName.Pressed);
        return true;
    }
    internal void MissingReplaySmoke()
    {
        var events=new JsonArray();
        for(int i=0;i<4;i++)events.Add(new JsonObject{["type"]="goal",["period"]=i+1,["time"]=$"0{i}:12",["team"]=i%2==0?"home":"away",["text"]=$"Автор {i+1}"});
        var sample=new JsonObject{["phase"]="break",["score"]=new JsonArray(4,0),["stats"]=new JsonArray(new JsonObject(),new JsonObject()),["events"]=events};
        var teams=new JsonObject{["home"]=new JsonObject{["id"]="home",["short"]="Х"},["away"]=new JsonObject{["id"]="away",["short"]="Г"},["players"]=new JsonObject()};
        var infos=JsonNode.Parse("{\"goals\":[{\"available\":true,\"shortStart\":true,\"shortEnd\":true,\"reason\":null},{\"available\":false,\"shortStart\":false,\"shortEnd\":false,\"reason\":\"limit\"},{\"available\":false,\"shortStart\":false,\"shortEnd\":false,\"reason\":\"unavailable\"},{\"available\":true,\"shortStart\":false,\"shortEnd\":false,\"reason\":null}]}")!.AsObject();
        var clip=JsonNode.Parse("{\"duration\":4,\"release\":0.25,\"goal\":0.5,\"label\":\"Бросок\",\"scorer\":\"p\",\"attacking\":0,\"dir\":-1,\"touches\":[{\"id\":\"p\",\"t0\":0,\"t1\":0.5}],\"celebrations\":[{\"id\":\"p\",\"kind\":\"celKnee\",\"t0\":0.5,\"t1\":0.75,\"start\":0.5}],\"tracks\":[{\"id\":\"p\",\"side\":0,\"keys\":[{\"t\":0,\"x\":10,\"y\":50,\"h\":0},{\"t\":1,\"x\":20,\"y\":50,\"h\":0}]}],\"puck\":[{\"t\":0,\"x\":10,\"y\":50,\"h\":0},{\"t\":1,\"x\":30,\"y\":50,\"h\":0}]}")!.AsObject();
        clip["celebrations"]!.AsArray().Add(new JsonObject{["id"]="p",["kind"]="future",["t0"]=.6,["t1"]=.7,["start"]=.6});
        int loads=0;var mock=new PlayedMatchReport(sample,teams,infos,index=>{loads++;return new JsonObject{["clip"]=index==0?clip.DeepClone():null};});
        var parent=GetParent();parent.AddChild(mock);
        try{
            if(mock.FindChild("PlayedGoalReplay_1",true,false) is not Button limit||!limit.Disabled||mock.FindChild("PlayedGoalReplay_2",true,false) is not Button missing||!missing.Disabled||loads!=0)throw new Exception("Unavailable replay was enabled or eagerly loaded");
            if(mock.FindChild("PlayedGoalReplayNote_0",true,false) is not Label shortened||!shortened.Text.Contains("Начало и конец")||mock.FindChild("PlayedGoalReplayNote_1",true,false) is not Label removed||!removed.Text.Contains("лимит")||mock.FindChild("PlayedGoalReplayNote_2",true,false) is not Label absent||!absent.Text.Contains("недоступна"))throw new Exception("Replay status warning missing");
            if(mock.FindChild("PlayedGoalReplaySummary_1",true,false) is not Label second||!second.Text.Contains("Гол 2 · 2 период · 01:12 · Г · Г · Автор 2")||mock.FindChild("PlayedGoalReplaySummary_3",true,false) is not Label overtime||!overtime.Text.Contains("Гол 4 · ОТ · 03:12 · Г · Г · Автор 4"))throw new Exception("Goal list lost period, time, team or scorer");
            if(mock.PlaybackKey(Key.Space)||mock.PlaybackButton(JoyButton.LeftShoulder))throw new Exception("Replay shortcuts captured report controls");
            if(mock.FindChild("PlayedGoalReplay_0",true,false) is not Button open)throw new Exception("Replay fixture missing");
            open.GrabFocus();if(!mock.PlaybackButton(JoyButton.A))throw new Exception("Gamepad A did not activate focused goal replay entry");
            if(loads!=1||mock.FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay playback)throw new Exception("Short replay fixture failed");
            if(!mock.PlaybackKey(Key.Space)||playback.Playing||!mock.PlaybackButton(JoyButton.A)||!playback.Playing)throw new Exception("Focused replay pause shortcuts failed");
            if(mock.PlaybackButton(JoyButton.DpadRight))throw new Exception("Replay shortcut blocked gamepad focus navigation");
            if(!mock.PlaybackButton(JoyButton.RightShoulder)||playback.Playing||Math.Abs(playback.Time-2)>1e-9||!mock.PlaybackKey(Key.Left)||playback.Time!=0)throw new Exception("Focused replay seek shortcuts failed");
            if(playback.FindChild("ReplayRestart",true,false) is not Button restart)throw new Exception("Replay restart missing");restart.GrabFocus();
            if(mock.PlaybackKey(Key.Space)||mock.PlaybackButton(JoyButton.DpadLeft)||mock.PlaybackButton(JoyButton.LeftShoulder))throw new Exception("Replay shortcuts captured another focused control");
            if(!mock.PlaybackButton(JoyButton.A)||!playback.Playing)throw new Exception("Gamepad A did not activate focused replay restart");
            playback.ModeForSmoke(false); // (the 2D picture names the scorer's halo and the possession rings)
            if(playback.FindChild("ReplayLegend",true,false) is not Label legend||!legend.Text.Contains("автор гола")||!legend.Text.Contains("записанное владение")||playback.FindChild("ReplayAnnotation",true,false) is not Label annotation||!annotation.Text.Contains("Атака ←")||annotation.Text.Contains("празднование"))throw new Exception("Recorded replay annotations missing or premature");
            if(playback.FindChild("ReplaySeek",true,false) is not HSlider seek)throw new Exception("Replay seek missing");seek.Value=.5;
            if(!annotation.Text.Contains("на одном колене")||!annotation.Text.Contains("анимация — в 3D"))throw new Exception("Recorded celebration missing on seek");
            seek.Value=.65;if(annotation.Text.Contains("празднование"))throw new Exception("Unknown celebration incorrectly showed an earlier gesture");
            seek.Value=.71;if(!annotation.Text.Contains("на одном колене"))throw new Exception("Known celebration did not resume after unknown gesture");
            seek.Value=.75;if(annotation.Text.Contains("празднование"))throw new Exception("Recorded celebration outlived its interval");
            playback.ModeForSmoke(true);seek.Value=.71;
            if(!playback.Use3D||!legend.Text.Contains("камера «Авто»")||!annotation.Text.Contains("Празднование: ")||!annotation.Text.Contains("на одном колене")||annotation.Text.Contains("анимация — в 3D"))throw new Exception("3D replay annotations: "+legend.Text+" | "+annotation.Text);
            if(!mock.CloseReplay()||!open.HasFocus()||mock.PlaybackKey(Key.Space))throw new Exception("Short replay did not close or restore focus");
            if(mock.FindChild("PlayedGoalReplay_3",true,false) is not Button broken)throw new Exception("Broken replay fixture missing");broken.EmitSignal(Godot.Button.SignalName.Pressed);
            if(loads!=2||mock.FindChild("PlayedGoalReplayError",true,false) is not Godot.Label||mock.FindChild("PlayedGoalReplayClose",true,false) is not Button close||!close.HasFocus()||!mock.CloseReplay()||!broken.HasFocus())throw new Exception("Unavailable replay error could not close or restore focus");
        }finally{parent.RemoveChild(mock);mock.QueueFree();}
    }
    internal bool ScrollLiveBoxForCapture()
    {
        if(FindChild("PlayedReportLiveBox",true,false) is not Label box)return false;
        scroll.EnsureControlVisible(box);return true;
    }
    internal bool LiveBoxLayoutForCapture()
    {
        if(FindChild("PlayedReportLiveBox",true,false) is not Label box)return false;
        var bounds=scroll.GetGlobalRect();var r=box.GetGlobalRect();
        if(!box.IsVisibleInTree()||r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1||box.GetVisibleLineCount()<box.GetLineCount())throw new Exception($"Live penalty box exceeds scroll viewport: {r}/{bounds}");
        return true;
    }
    internal bool ScrollGoalSummaryForCapture(int index)
    {
        if(FindChild($"PlayedGoalReplayRow_{index}",true,false) is not Control row)return false;
        scroll.EnsureControlVisible(row);return true;
    }
    internal bool GoalSummaryLayoutForCapture(int index)
    {
        if(FindChild($"PlayedGoalReplaySummary_{index}",true,false) is not Label summary||FindChild($"PlayedGoalReplay_{index}",true,false) is not Button button)return false;
        var bounds=scroll.GetGlobalRect();
        foreach(Control control in new Control[]{summary,button}){
            var r=control.GetGlobalRect();
            if(!control.IsVisibleInTree()||r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Recorded goal control {control.Name} exceeds scroll viewport: {r}/{bounds}");
        }
        if(summary.Text.Length==0||summary.GetVisibleLineCount()<summary.GetLineCount())throw new Exception("Recorded goal description is clipped");
        return true;
    }
    internal bool ScrollReplayForCapture()
    {
        if(FindChild("ReplayPicture",true,false) is not Control rink)return false;
        scroll.EnsureControlVisible(rink);return rink.Size.X>0&&rink.Size.X<=scroll.Size.X+1;
    }
    internal bool LayoutForCapture()
    {
        var bounds=GetViewport().GetVisibleRect();
        foreach(Control c in new Control[]{scroll,back}){var r=c.GetGlobalRect();if(r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Played report control {c.Name} exceeds viewport: {r}/{bounds}");}
        return true;
    }
}
