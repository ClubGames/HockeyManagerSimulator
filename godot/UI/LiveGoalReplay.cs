using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Read-only, lazy playback of already-seen goals in the live, unsaved rink.</summary>
internal partial class LiveGoalReplay : Control
{
    private readonly int count, omitted;
    private readonly Func<int,JsonObject> load;
    private readonly Func<JsonObject,string> describe;
    private readonly bool finished;
    private ScrollContainer scroll=null!;
    private Button back=null!,previous=null!,next=null!;
    private Label position=null!;
    private VBoxContainer content=null!;
    private CareerGoalReplay? playback;
    private int index;
    internal event Action? Closed;
    internal LiveGoalReplay(int count,int omitted,Func<int,JsonObject> load,Func<JsonObject,string> describe,bool finished)
    {
        if(count<1||count>20||omitted<0)throw new ArgumentOutOfRangeException(nameof(count));
        this.count=count;this.omitted=omitted;this.load=load;this.describe=describe;this.finished=finished;index=count-1;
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
        if(omitted>0)body.AddChild(Label($"Показаны последние {count} голов; ещё {omitted} за пределами списка.",11,Muted));
        body.AddChild(Label((finished?"Период завершён. Запись не сохраняется.":"Игра остановлена. После закрытия нажмите «Продолжить».")+" Время гола — как на табло; в протоколе может отличаться на секунду. Пробел/A — пауза повтора, стрелки или крестовина влево/вправо — перемотка; I/O или вверх/вниз на крестовине — выбор гола. B/Start — закрыть.",12,Muted));
        content=new VBoxContainer{Name="LiveGoalReplayContent",SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(content);
        Select(index);back.GrabFocus();
    }
    private void Select(int selected)
    {
        if(selected<0||selected>=count)return;
        index=selected;previous.Disabled=index==0;next.Disabled=index==count-1;position.Text=$"Гол {index+1} / {count}";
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
            playback=new CareerGoalReplay(doc.RootElement.Clone(),describe(goal),recorded:true);content.AddChild(playback);
        } catch(Exception ex) {
            var error=Label("Не удалось открыть запись: "+ex.Message,12,Muted);error.Name="LiveGoalReplayUnavailable";content.AddChild(error);
        }
    }
    internal bool PlaybackKey(Key key)
    {
        if(key is Key.I or Key.O){Select(index+(key==Key.I?-1:1));return true;}
        if(key==Key.Space){playback?.TogglePlayback();return true;}
        if(key is Key.Left or Key.Right){playback?.SeekBy(key==Key.Left?-2:2);return true;}
        return false;
    }
    internal bool PlaybackButton(JoyButton button)
    {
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
        var mock=new LiveGoalReplay(3,2,Fixture,describe,finished);var parent=GetParent();parent.AddChild(mock);
        try {
            if(calls!=1||mock.index!=2||!mock.next.Disabled||mock.previous.Disabled||mock.playback==null)throw new Exception("Goal navigator eagerly loaded or opened wrong goal");
            mock.PlaybackKey(Key.I);
            if(calls!=2||mock.index!=1||mock.playback!=null||mock.FindChild("LiveGoalReplayUnavailable",true,false)==null||mock.FindChild("LiveGoalReplayUnavailableDescription",true,false) is not Label summary||summary.Text!=describe(good["goal"]!.AsObject()))throw new Exception("Unavailable goal or its metadata could not be selected");
            if(!mock.PlaybackKey(Key.Space)||!mock.PlaybackButton(JoyButton.A)||!mock.PlaybackButton(JoyButton.DpadLeft)||calls!=2||mock.index!=1)throw new Exception("Unavailable goal leaked playback input");
            mock.PlaybackButton(JoyButton.DpadUp);mock.PlaybackButton(JoyButton.DpadUp);
            if(calls!=3||mock.index!=0||!mock.previous.Disabled||mock.FindChild("LiveGoalReplayUnavailable",true,false)==null)throw new Exception("Goal navigator failed at lower bound or error");
            mock.next.EmitSignal(Godot.Button.SignalName.Pressed);mock.PlaybackKey(Key.O);mock.PlaybackKey(Key.O);
            if(calls!=5||mock.index!=2||!mock.next.Disabled||mock.playback==null)throw new Exception("Goal navigator failed to return to latest");
        } finally {parent.RemoveChild(mock);mock.QueueFree();}
    }
    internal bool LayoutForCapture()
    {
        var bounds=GetViewport().GetVisibleRect();
        foreach(Control c in new Control[]{scroll,back,previous,next}){var r=c.GetGlobalRect();if(r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Live goal replay control {c.Name} exceeds viewport");}
        if(FindChild("ReplayRink",true,false) is not Control rink)return false;
        scroll.EnsureControlVisible(rink);return rink.Size.X>0&&rink.Size.X<=scroll.Size.X+1;
    }
}
