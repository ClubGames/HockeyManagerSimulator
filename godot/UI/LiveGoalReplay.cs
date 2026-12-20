using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Read-only, lazy playback of already-seen goals in the live, unsaved rink.</summary>
internal partial class LiveGoalReplay : Control
{
    /// <summary>The match metadata (kits, shirt numbers) for the rink; optional.</summary>
    internal JsonObject? Metadata { get; set; }
    private readonly int count, omitted;
    private readonly JsonArray goals;
    private readonly Func<int,JsonObject> load;
    private readonly Func<JsonObject,string> describe;
    private readonly bool finished;
    private ScrollContainer scroll=null!;
    private Button back=null!,previous=null!,next=null!,listToggle=null!;
    private Label position=null!,controlModeLabel=null!;
    private VBoxContainer content=null!,goalList=null!;
    private readonly List<Button> goalButtons=new();
    private CareerGoalReplay? playback;
    private int index;
    private bool loaded,controlMode;
    internal event Action? Closed;
    internal LiveGoalReplay(JsonArray goals,int omitted,Func<int,JsonObject> load,Func<JsonObject,string> describe,bool finished)
    {
        if(goals.Count<1||goals.Count>20||omitted<0)throw new ArgumentOutOfRangeException(nameof(goals));
        foreach(var goal in goals)if(goal is not JsonObject)throw new FormatException("Некорректные сведения о голе.");
        this.goals=goals;count=goals.Count;this.omitted=omitted;this.load=load;this.describe=describe;this.finished=finished;index=count-1;
        Name="LiveGoalReplay";
    }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);var background=Background();AddChild(background);background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll=new ScrollContainer{Name="LiveGoalReplayScroll",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};AddChild(scroll);scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll.OffsetLeft=12;scroll.OffsetTop=8;scroll.OffsetRight=-12;scroll.OffsetBottom=-8;
        var body=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",8);scroll.AddChild(body);
        back=Button(finished?"← К итогу периода":"← К игре · пауза",true);back.Name="LiveGoalReplayBack";body.AddChild(back);back.Pressed+=()=>Closed?.Invoke();
        body.AddChild(Label("ПОВТОРЫ ГОЛОВ",20,Ice,true));
        var nav=new HBoxContainer{Name="LiveGoalReplayNavigation"};nav.AddThemeConstantOverride("separation",4);body.AddChild(nav);
        previous=Button("← Ранее");previous.Name="LiveGoalReplayPrevious";nav.AddChild(previous);previous.Pressed+=()=>Select(index-1);
        position=Label("",12,Ice);position.Name="LiveGoalReplayPosition";position.SizeFlagsHorizontal=SizeFlags.ExpandFill;position.HorizontalAlignment=HorizontalAlignment.Center;position.AutowrapMode=TextServer.AutowrapMode.Off;position.ClipText=true;nav.AddChild(position);
        next=Button("Позже →");next.Name="LiveGoalReplayNext";nav.AddChild(next);next.Pressed+=()=>Select(index+1);
        listToggle=Button("Список голов ↓");listToggle.Name="LiveGoalReplayListToggle";listToggle.Visible=count>1;body.AddChild(listToggle);
        goalList=new VBoxContainer{Name="LiveGoalReplayList",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};goalList.AddThemeConstantOverride("separation",4);body.AddChild(goalList);
        for(int i=0;i<count;i++){
            int selected=i;var row=new HBoxContainer();row.AddThemeConstantOverride("separation",6);goalList.AddChild(row);
            var choose=Button($"Гол {i+1}");choose.Name=$"LiveGoalReplayChoose_{i}";row.AddChild(choose);goalButtons.Add(choose);
            var label=Label(describe(goals[i]!.AsObject()),12,Text);label.Name=$"LiveGoalReplaySummary_{i}";row.AddChild(label);
            choose.Pressed+=()=>{ShowList(false);Select(selected);back.GrabFocus();};
        }
        listToggle.Pressed+=()=>{SetControlMode(false);ShowList(!goalList.Visible);if(!goalList.Visible)back.GrabFocus();};
        if(omitted>0){var omittedLabel=Label($"Показаны последние {count} голов; ещё {omitted} за пределами списка.",11,Muted);omittedLabel.Name="LiveGoalReplayOmitted";body.AddChild(omittedLabel);}
        body.AddChild(Label((finished?"Период завершён. Запись не сохраняется.":"Игра остановлена. После закрытия нажмите «Продолжить».")+" Время гола — как на табло; в протоколе может отличаться на секунду. Пробел/A — пауза повтора, стрелки или крестовина влево/вправо — перемотка; I/O или вверх/вниз на крестовине — выбор гола. G/Y открывает список; в фокусе списка крестовина перемещает фокус, A выбирает. X на геймпаде переключает управление кнопками повтора: вверх/вниз — выбор кнопки, A — нажать, влево/вправо — перемотка. B/Start — закрыть.",12,Muted));
        controlModeLabel=Label("",12,Ice);controlModeLabel.Name="LiveGoalReplayControlMode";controlModeLabel.Visible=false;body.AddChild(controlModeLabel);
        content=new VBoxContainer{Name="LiveGoalReplayContent",SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(content);
        // Leave space below the last wrapped control for focus-follow scrolling.
        body.AddChild(new Control{CustomMinimumSize=new Vector2(0,48),MouseFilter=MouseFilterEnum.Ignore});
        Select(index);back.GrabFocus();
    }
    private void ShowList(bool visible)
    {
        goalList.Visible=visible;listToggle.Text=visible?"Скрыть список ↑":"Список голов ↓";
    }
    private void Select(int selected)
    {
        if(selected<0||selected>=count||(loaded&&selected==index&&playback!=null))return;
        var focused=GetViewport().GuiGetFocusOwner();bool restoreFocus=controlMode||(focused!=null&&content.IsAncestorOf(focused));
        if(controlMode)SetControlMode(false);if(restoreFocus)back.GrabFocus();
        index=selected;loaded=true;previous.Disabled=index==0;next.Disabled=index==count-1;position.Text=$"Гол {index+1} / {count}";
        for(int i=0;i<goalButtons.Count;i++)goalButtons[i].Text=$"Гол {i+1}"+(i==index?" ✓":"");
        foreach(Node child in content.GetChildren()){content.RemoveChild(child);child.QueueFree();}playback=null;
        try {
            var result=load(index);
            if(result["goal"] is not JsonObject goal)throw new FormatException("Нет сведений о голе.");
            if(goal["available"]?.GetValue<bool>()!=true||goal["clip"] is not JsonObject clip){
                var summary=Label(describe(goal),12,Text);summary.Name="LiveGoalReplayUnavailableDescription";content.AddChild(summary);
                var missing=Label("Запись этого гола недоступна. Выберите другой гол или вернитесь к игре.",12,Muted);missing.Name="LiveGoalReplayUnavailable";content.AddChild(missing);return;
            }
            bool shortStart=goal["shortStart"]?.GetValue<bool>()==true,shortEnd=goal["shortEnd"]?.GetValue<bool>()==true;
            string warning=shortStart&&shortEnd?"Начало и конец записи сокращены.":shortStart?"Начало записи сокращено.":shortEnd?"Конец записи сокращён; будущие кадры не показываются.":"";
            if(warning.Length>0){var label=Label(warning,12,Ice);label.Name="LiveGoalReplayWarning";content.AddChild(label);}
            using var doc=JsonDocument.Parse(clip.ToJsonString());
            playback=new CareerGoalReplay(doc.RootElement.Clone(),describe(goal),recorded:true,kits:Metadata!=null?RinkPainter.KitsFrom(Metadata):null,number:Metadata==null?null:new Func<string,string?>(id=>Metadata["players"]?[id]?["number"] is JsonValue n?n.ToJsonString().Trim('"'):null)){Metadata=Metadata,Broadcast=ReplayBroadcast.FromRecorded(Metadata,goal)};content.AddChild(playback);
        } catch(Exception ex) {
            var error=Label("Не удалось открыть запись: "+ex.Message,12,Muted);error.Name="LiveGoalReplayUnavailable";content.AddChild(error);
        }
    }
    private void SetControlMode(bool enabled)
    {
        controlMode=enabled&&playback!=null;controlModeLabel.Visible=controlMode;
        controlModeLabel.Text=controlMode?"Кнопки повтора · крестовина вверх/вниз, A · X — вернуться к выбору голов":"";
    }
    private void ToggleListWithFocus()
    {
        if(count<2)return;
        SetControlMode(false);ShowList(!goalList.Visible);
        Control target=goalList.Visible?goalButtons[index]:back;target.GrabFocus();scroll.EnsureControlVisible(target);
    }
    internal bool PlaybackKey(Key key)
    {
        if(key==Key.G){ToggleListWithFocus();return true;}
        if(key is Key.I or Key.O){Select(index+(key==Key.I?-1:1));return true;}
        var focus=GetViewport().GuiGetFocusOwner();
        if(key==Key.Space){
            if(focus is Button focused&&(focused==listToggle||focused==previous||focused==next||goalButtons.Contains(focused)||(playback!=null&&playback.IsAncestorOf(focused)&&focused.Name!="ReplayPlay")))return false;
            playback?.TogglePlayback();return true;
        }
        if(key is Key.Left or Key.Right){if(playback!=null&&focus is HSlider slider&&playback.IsAncestorOf(slider))return false;playback?.SeekBy(key==Key.Left?-2:2);return true;}
        return false;
    }
    private void EnsureReplayControlVisible(Control target)
    {
        scroll.EnsureControlVisible(target);
        // Focus-follow and flow-container layout can be deferred by Godot. Correct
        // the final position after layout, especially when controls wrap on phones.
        Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||!GodotObject.IsInstanceValid(target)||!IsInsideTree()||!target.IsInsideTree()||GetViewport().GuiGetFocusOwner()!=target)return;
            scroll.EnsureControlVisible(target);
            var bounds=scroll.GetGlobalRect();var rect=target.GetGlobalRect();
            int delta=rect.End.Y>bounds.End.Y-4?(int)Math.Ceiling(rect.End.Y-bounds.End.Y+4):rect.Position.Y<bounds.Position.Y+4?(int)Math.Floor(rect.Position.Y-bounds.Position.Y-4):0;
            if(delta!=0)scroll.ScrollVertical+=delta;
        }).CallDeferred();
    }
    internal bool PlaybackButton(JoyButton button)
    {
        var focus=GetViewport().GuiGetFocusOwner();int listFocus=focus is Button focused?goalButtons.IndexOf(focused):-1;
        if(button==JoyButton.Y){ToggleListWithFocus();return true;}
        if(button==JoyButton.X){
            if(controlMode){SetControlMode(false);back.GrabFocus();scroll.EnsureControlVisible(back);}
            else if(playback!=null){ShowList(false);SetControlMode(true);EnsureReplayControlVisible(playback.FocusReplayButton(0));}
            return true;
        }
        if(controlMode&&playback!=null){
            if(button is JoyButton.DpadUp or JoyButton.DpadDown){EnsureReplayControlVisible(playback.FocusReplayButton(button==JoyButton.DpadUp?-1:1));return true;}
            if(button==JoyButton.A){playback.ActivateReplayButton();return true;}
            if(button is JoyButton.DpadLeft or JoyButton.DpadRight){playback.SeekBy(button==JoyButton.DpadLeft?-2:2);return true;}
        }
        if(button==JoyButton.A&&focus==listToggle&&listToggle.IsVisibleInTree()){
            listToggle.EmitSignal(Godot.Button.SignalName.Pressed);
            if(goalList.Visible){goalButtons[index].GrabFocus();scroll.EnsureControlVisible(goalButtons[index]);}
            return true;
        }
        if(button==JoyButton.A&&goalList.Visible&&listFocus>=0){goalButtons[listFocus].EmitSignal(Godot.Button.SignalName.Pressed);return true;}
        if(goalList.Visible&&(button is JoyButton.DpadUp or JoyButton.DpadDown)&&(listFocus>=0||focus==listToggle)){
            int target=focus==listToggle?0:listFocus+(button==JoyButton.DpadUp?-1:1);
            Control nextFocus=target<0?listToggle:goalButtons[Math.Min(target,count-1)];nextFocus.GrabFocus();scroll.EnsureControlVisible(nextFocus);return true;
        }
        if(button is JoyButton.DpadUp or JoyButton.DpadDown){Select(index+(button==JoyButton.DpadUp?-1:1));return true;}
        if(button==JoyButton.A){playback?.TogglePlayback();return true;}
        if(button is JoyButton.DpadLeft or JoyButton.DpadRight){playback?.SeekBy(button==JoyButton.DpadLeft?-2:2);return true;}
        return false;
    }
    internal int SelectedIndex=>index;
    internal double PlaybackTime=>playback?.Time??0;
    internal double PlaybackDuration=>playback?.Duration??0;
    internal bool PlaybackPlaying=>playback?.Playing==true;
    internal void Smoke()
    {
        if(playback==null||FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay)throw new Exception("Live goal playback missing");
        if(FindChild("ReplayDisclaimer",true,false) is not Godot.Label label||!label.Text.Contains("Записанные позиции"))throw new Exception("Live goal replay mislabeled");
        var info=load(index)["goal"];bool shortened=info?["shortStart"]?.GetValue<bool>()==true||info?["shortEnd"]?.GetValue<bool>()==true;
        if(shortened&&FindChild("LiveGoalReplayWarning",true,false)==null)throw new Exception("Short goal warning missing");
        if(index!=count-1||!next.Disabled||previous.Disabled!=(count==1))throw new Exception("Live goal navigation bounds wrong");
        playback.Smoke();
    }
    internal void NavigationSmoke()
    {
        var good=load(index);int calls=0;
        JsonObject Fixture(int i){calls++;if(i==0)throw new Exception("test unavailable");var result=good.DeepClone().AsObject();if(i==1){result["goal"]!["available"]=false;result["goal"]!["clip"]=null;}return result;}
        var mockGoals=new JsonArray();for(int i=0;i<3;i++)mockGoals.Add(new JsonObject{["period"]=i+1,["scorer"]=good["goal"]?["scorer"]?.DeepClone(),["side"]=good["goal"]?["side"]?.DeepClone(),["clockRemaining"]=good["goal"]?["clockRemaining"]?.DeepClone()});
        var mock=new LiveGoalReplay(mockGoals,2,Fixture,describe,finished);var parent=GetParent();parent.AddChild(mock);
        try {
            if(calls!=1||mock.index!=2||!mock.next.Disabled||mock.previous.Disabled||mock.playback==null)throw new Exception("Goal navigator eagerly loaded or opened wrong goal");
            mock.PlaybackKey(Key.I);
            if(calls!=2||mock.index!=1||mock.playback!=null||mock.FindChild("LiveGoalReplayUnavailable",true,false)==null||mock.FindChild("LiveGoalReplayUnavailableDescription",true,false) is not Label summary||summary.Text!=describe(good["goal"]!.AsObject()))throw new Exception("Unavailable goal or its metadata could not be selected");
            if(!mock.PlaybackKey(Key.Space)||!mock.PlaybackButton(JoyButton.A)||!mock.PlaybackButton(JoyButton.DpadLeft)||calls!=2||mock.index!=1)throw new Exception("Unavailable goal leaked playback input");
            mock.PlaybackButton(JoyButton.DpadUp);mock.PlaybackButton(JoyButton.DpadUp);
            if(calls!=3||mock.index!=0||!mock.previous.Disabled||mock.FindChild("LiveGoalReplayUnavailable",true,false)==null)throw new Exception("Goal navigator failed at lower bound or error");
            mock.next.EmitSignal(Godot.Button.SignalName.Pressed);mock.PlaybackKey(Key.O);mock.PlaybackKey(Key.O);
            if(calls!=5||mock.index!=2||!mock.next.Disabled||mock.playback==null)throw new Exception("Goal navigator failed to return to latest");
            mock.listToggle.EmitSignal(Godot.Button.SignalName.Pressed);
            if(!mock.goalList.Visible||calls!=5||mock.goalButtons.Count!=3||!mock.goalButtons[2].Text.Contains("✓")||mock.FindChild("LiveGoalReplaySummary_0",true,false) is not Label first||first.Text!=describe(mockGoals[0]!.AsObject()))throw new Exception("Goal list missing metadata or loaded clips eagerly");
            mock.goalButtons[0].EmitSignal(Godot.Button.SignalName.Pressed);
            if(mock.goalList.Visible||mock.index!=0||calls!=6||mock.playback!=null||mock.FindChild("LiveGoalReplayUnavailable",true,false)==null)throw new Exception("Direct selection did not preserve an error");
            mock.listToggle.EmitSignal(Godot.Button.SignalName.Pressed);mock.goalButtons[0].EmitSignal(Godot.Button.SignalName.Pressed);
            if(mock.goalList.Visible||calls!=7)throw new Exception("Failed selection could not be retried");
            mock.listToggle.EmitSignal(Godot.Button.SignalName.Pressed);mock.goalButtons[2].EmitSignal(Godot.Button.SignalName.Pressed);
            if(mock.goalList.Visible||mock.index!=2||calls!=8||mock.playback==null)throw new Exception("Direct selection could not recover from an error");
            mock.listToggle.EmitSignal(Godot.Button.SignalName.Pressed);mock.goalButtons[2].EmitSignal(Godot.Button.SignalName.Pressed);
            if(mock.goalList.Visible||calls!=8)throw new Exception("Selecting the active playback reloaded it");
            mock.back.GrabFocus();mock.PlaybackButton(JoyButton.Y);
            if(!mock.goalList.Visible||mock.GetViewport().GuiGetFocusOwner()!=mock.goalButtons[2]||calls!=8)throw new Exception("Gamepad could not open the goal list");
            mock.PlaybackButton(JoyButton.DpadUp);
            if(mock.GetViewport().GuiGetFocusOwner()!=mock.goalButtons[1]||mock.index!=2||calls!=8)throw new Exception("Gamepad list focus changed playback");
            mock.PlaybackButton(JoyButton.A);
            if(mock.goalList.Visible||mock.index!=1||calls!=9||mock.playback!=null||mock.GetViewport().GuiGetFocusOwner()!=mock.back)throw new Exception("Gamepad goal list selection failed");
            mock.PlaybackKey(Key.G);if(!mock.goalList.Visible||mock.GetViewport().GuiGetFocusOwner()!=mock.goalButtons[1])throw new Exception("Keyboard could not open goal list");
            if(mock.PlaybackKey(Key.Space))throw new Exception("Keyboard goal selection captured as playback");
            mock.PlaybackKey(Key.G);if(mock.goalList.Visible||mock.GetViewport().GuiGetFocusOwner()!=mock.back||calls!=9)throw new Exception("Keyboard could not close goal list");
            mock.listToggle.GrabFocus();mock.PlaybackButton(JoyButton.A);if(!mock.goalList.Visible||mock.GetViewport().GuiGetFocusOwner()!=mock.goalButtons[1])throw new Exception("Focused list button did not open");
            mock.PlaybackButton(JoyButton.Y);if(mock.goalList.Visible||mock.GetViewport().GuiGetFocusOwner()!=mock.back||calls!=9)throw new Exception("Gamepad could not close goal list");
            mock.PlaybackButton(JoyButton.Y);mock.PlaybackButton(JoyButton.DpadDown);mock.PlaybackButton(JoyButton.A);
            if(mock.index!=2||mock.playback==null||!mock.playback.Playing||mock.GetViewport().GuiGetFocusOwner()!=mock.back||calls!=10)throw new Exception("Gamepad playable goal selection failed");
            mock.PlaybackButton(JoyButton.A);if(mock.playback.Playing)throw new Exception("Gamepad A did not return to playback control");
            mock.PlaybackButton(JoyButton.X);
            if(!mock.controlMode||!mock.controlModeLabel.Visible||mock.GetViewport().GuiGetFocusOwner()?.Name!="ReplayPlay")throw new Exception("Gamepad replay button mode did not open");
            mock.PlaybackButton(JoyButton.DpadUp);if(mock.GetViewport().GuiGetFocusOwner()?.Name!="ReplayPlay")throw new Exception("Replay button mode escaped its first button");
            mock.PlaybackButton(JoyButton.DpadDown);if(mock.GetViewport().GuiGetFocusOwner()?.Name!="ReplayRestart")throw new Exception("Replay restart not reachable");
            mock.PlaybackButton(JoyButton.A);if(!mock.playback.Playing||mock.playback.Time!=0)throw new Exception("Gamepad replay restart failed");
            mock.PlaybackButton(JoyButton.DpadDown);if(mock.GetViewport().GuiGetFocusOwner()?.Name!="ReplayRelease")throw new Exception("Replay release not reachable");
            mock.PlaybackButton(JoyButton.A);if(mock.playback.Playing||Math.Abs(mock.playback.Time-mock.playback.Duration*(good["goal"]?["clip"]?["release"]?.GetValue<double>()??-1))>1e-9)throw new Exception("Gamepad release seek failed");
            for(int j=0;j<6;j++)mock.PlaybackButton(JoyButton.DpadDown);
            if(mock.GetViewport().GuiGetFocusOwner()?.Name!="ReplaySpeed_1_5"||mock.PlaybackKey(Key.Space))throw new Exception("Replay speed not reachable or keyboard activation intercepted");
            mock.PlaybackButton(JoyButton.A);if(mock.playback.FindChild("ReplayClock",true,false) is not Label clock||!clock.Text.Contains("1.5×"))throw new Exception("Gamepad replay speed failed");
            mock.PlaybackButton(JoyButton.DpadRight);if(mock.playback.Playing)throw new Exception("Replay seek did not pause");
            mock.PlaybackButton(JoyButton.X);if(mock.controlMode||mock.controlModeLabel.Visible||mock.GetViewport().GuiGetFocusOwner()!=mock.back)throw new Exception("Gamepad replay button mode did not close");
            mock.PlaybackButton(JoyButton.X);mock.PlaybackButton(JoyButton.Y);if(mock.controlMode||!mock.goalList.Visible||mock.GetViewport().GuiGetFocusOwner()!=mock.goalButtons[2])throw new Exception("List did not exit replay button mode");
            mock.PlaybackButton(JoyButton.Y);mock.PlaybackButton(JoyButton.X);mock.PlaybackButton(JoyButton.DpadDown);
            mock.PlaybackKey(Key.I);if(mock.controlMode||mock.index!=1||mock.playback!=null||mock.GetViewport().GuiGetFocusOwner()!=mock.back||calls!=11)throw new Exception("Changing goal did not restore focus after freeing replay controls");
        } finally {parent.RemoveChild(mock);mock.QueueFree();}
        var manyGoals=new JsonArray();for(int i=0;i<20;i++)manyGoals.Add(mockGoals[i%3]!.DeepClone());int manyCalls=0;
        var many=new LiveGoalReplay(manyGoals,80,_=>{manyCalls++;return good.DeepClone().AsObject();},describe,finished);parent.AddChild(many);
        try {
            if(manyCalls!=1||many.index!=19||many.goalButtons.Count!=20||many.FindChild("LiveGoalReplayOmitted",true,false) is not Label omittedText||!omittedText.Text.Contains("80"))throw new Exception("Bounded goal list or omission notice failed");
            many.listToggle.EmitSignal(Godot.Button.SignalName.Pressed);if(!many.goalList.Visible||manyCalls!=1)throw new Exception("Long list eagerly loaded clips");
            many.goalButtons[0].EmitSignal(Godot.Button.SignalName.Pressed);if(many.index!=0||manyCalls!=2||!many.previous.Disabled)throw new Exception("Could not jump to oldest visible goal");
            many.listToggle.EmitSignal(Godot.Button.SignalName.Pressed);many.goalButtons[19].EmitSignal(Godot.Button.SignalName.Pressed);
            if(many.index!=19||manyCalls!=3||!many.next.Disabled)throw new Exception("Could not jump to newest goal");
        } finally {parent.RemoveChild(many);many.QueueFree();}
    }
    internal bool GoalListOpen=>goalList.Visible;
    internal bool ControlModeForCapture()
    {
        if(playback==null||controlMode)return false;PlaybackButton(JoyButton.X);
        // (down the row to the last speed; the 3D controls — camera, close-ups, MP4 — follow it)
        for(int i=0;i<24&&!(GetViewport().GuiGetFocusOwner() is Button at&&at.Name=="ReplaySpeed_2");i++)PlaybackButton(JoyButton.DpadDown);
        return controlMode&&GetViewport().GuiGetFocusOwner() is Button selected&&selected.Name=="ReplaySpeed_2";
    }
    internal bool ControlModeLayoutForCapture()
    {
        if(!controlMode||GetViewport().GuiGetFocusOwner() is not Button selected||selected.Name!="ReplaySpeed_2")return false;
        var bounds=scroll.GetGlobalRect();var r=selected.GetGlobalRect();
        if(!selected.IsVisibleInTree()||r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Focused replay speed exceeds scroll viewport: {r}/{bounds}");
        var font=selected.GetThemeFont("font");if(font!=null&&font.GetStringSize(selected.Text,fontSize:selected.GetThemeFontSize("font_size")).X>selected.Size.X-8)throw new Exception("Focused replay speed text clipped");
        return true;
    }
    internal bool ControlModeCloseForCapture()
    {
        if(!controlMode)return false;PlaybackButton(JoyButton.X);
        return !controlMode&&GetViewport().GuiGetFocusOwner()==back;
    }
    internal bool ScrollListForCapture(int item)
    {
        if(!goalList.Visible||item<0||item>=count||goalButtons[item].GetParent() is not Control row)return false;
        scroll.EnsureControlVisible(row);return true;
    }
    internal bool ListLayoutForCapture(int item)
    {
        if(!goalList.Visible||item<0||item>=count||FindChild($"LiveGoalReplaySummary_{item}",true,false) is not Label label)return false;
        var bounds=scroll.GetGlobalRect();
        foreach(Control control in new Control[]{goalButtons[item],label}){
            var r=control.GetGlobalRect();
            if(!control.IsVisibleInTree()||r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)
                throw new Exception($"Goal list control {control.Name} exceeds scroll viewport: {r}/{bounds}");
        }
        if(label.Text.Length==0||label.GetVisibleLineCount()<label.GetLineCount())throw new Exception("Goal list description is clipped");
        return true;
    }
    internal bool LayoutForCapture()
    {
        var bounds=GetViewport().GetVisibleRect();
        foreach(Control c in new Control[]{scroll,back,previous,next,listToggle}){if(!c.IsVisibleInTree())continue;var r=c.GetGlobalRect();if(r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Live goal replay control {c.Name} exceeds viewport");}
        if(FindChild("ReplayPicture",true,false) is not Control rink)return false;
        scroll.EnsureControlVisible(rink);return rink.Size.X>0&&rink.Size.X<=scroll.Size.X+1;
    }
}
