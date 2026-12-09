using System;
using System.Text.Json;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Read-only playback of a goal already seen in the live, unsaved rink.</summary>
internal partial class LiveGoalReplay : Control
{
    private readonly JsonElement clip;
    private readonly string description;
    private readonly bool shortStart, shortEnd, finished;
    private ScrollContainer scroll=null!;
    private Button back=null!;
    private CareerGoalReplay playback=null!;
    internal event Action? Closed;
    internal LiveGoalReplay(JsonElement clip,string description,bool shortStart,bool shortEnd,bool finished)
    {
        this.clip=clip;this.description=description;this.shortStart=shortStart;this.shortEnd=shortEnd;this.finished=finished;
        Name="LiveGoalReplay";
    }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);var background=Background();AddChild(background);background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll=new ScrollContainer{Name="LiveGoalReplayScroll",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};AddChild(scroll);scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll.OffsetLeft=12;scroll.OffsetTop=8;scroll.OffsetRight=-12;scroll.OffsetBottom=-8;
        var body=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",8);scroll.AddChild(body);
        back=Button(finished?"← К итогу периода":"← К игре · пауза",true);back.Name="LiveGoalReplayBack";body.AddChild(back);back.Pressed+=()=>Closed?.Invoke();
        body.AddChild(Label("ПОВТОР ПОСЛЕДНЕГО ГОЛА",20,Ice,true));
        string warning=shortStart&&shortEnd?"Начало и конец записи сокращены.":shortStart?"Начало записи сокращено.":shortEnd?"Конец записи сокращён; будущие кадры не показываются.":"";
        if(warning.Length>0){var label=Label(warning,12,Ice);label.Name="LiveGoalReplayWarning";body.AddChild(label);}
        body.AddChild(Label((finished?"Период завершён. Запись не сохраняется.":"Игра остановлена. После закрытия нажмите «Продолжить».")+" Пробел/A — пауза повтора, стрелки или крестовина влево/вправо — перемотка, B/Start — закрыть.",12,Muted));
        playback=new CareerGoalReplay(clip,description,recorded:true);body.AddChild(playback);
        back.GrabFocus();
    }
    internal bool PlaybackKey(Key key)
    {
        if(key==Key.Space)playback.TogglePlayback();
        else if(key is Key.Left or Key.Right)playback.SeekBy(key==Key.Left?-2:2);
        else return false;
        return true;
    }
    internal bool PlaybackButton(JoyButton button)
    {
        if(button==JoyButton.A)playback.TogglePlayback();
        else if(button is JoyButton.DpadLeft or JoyButton.DpadRight)playback.SeekBy(button==JoyButton.DpadLeft?-2:2);
        else return false;
        return true;
    }
    internal double PlaybackTime=>playback.Time;
    internal double PlaybackDuration=>playback.Duration;
    internal bool PlaybackPlaying=>playback.Playing;
    internal void Smoke()
    {
        if(FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay)throw new Exception("Live goal playback missing");
        if(FindChild("ReplayDisclaimer",true,false) is not Godot.Label label||!label.Text.Contains("Записанные позиции"))throw new Exception("Live goal replay mislabeled");
        if(shortEnd&&FindChild("LiveGoalReplayWarning",true,false)==null)throw new Exception("Short live goal warning missing");
        playback.Smoke();
    }
    internal bool LayoutForCapture()
    {
        var bounds=GetViewport().GetVisibleRect();
        foreach(Control c in new Control[]{scroll,back}){var r=c.GetGlobalRect();if(r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Live goal replay control {c.Name} exceeds viewport");}
        if(FindChild("ReplayRink",true,false) is not Control rink)return false;
        scroll.EnsureControlVisible(rink);return rink.Size.X>0&&rink.Size.X<=scroll.Size.X+1;
    }
}
