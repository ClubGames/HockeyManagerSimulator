using System;
using System.Text.Json;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

// The generated schedule is an ephemeral preview, not a created or saved career.
internal partial class GeneratedScheduleView : Control
{
    private readonly JsonElement _state;
    private ScrollContainer _scroll = null!;
    private LegacySchedulePanel _calendar = null!;
    internal event Action? Closed;
    internal GeneratedScheduleView(JsonElement state) { _state=state; }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bg=Background();AddChild(bg);bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _scroll=new ScrollContainer { Name="GeneratedScroll", HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled, FollowFocus=true }; AddChild(_scroll);
        var page=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};page.AddThemeConstantOverride("separation",10);_scroll.AddChild(page);
        var back=Button("← К выбору клуба");back.Name="GeneratedBack";back.Pressed+=()=>Closed?.Invoke();page.AddChild(back);
        page.AddChild(Label("ПРЕДВАРИТЕЛЬНЫЙ КАЛЕНДАРЬ · ХЛ 2026/27",20,Text,true));
        page.AddChild(Label("Календарь рассчитан по правилам оригинала и паузам встроенной лиги. Карьера не создана, матчи не запущены и изменения не сохраняются.",12,Ice));
        _calendar=new LegacySchedulePanel(_state, true);page.AddChild(_calendar);
        Resized+=LayoutPage;LayoutPage();back.GrabFocus();
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        // Mark handled first: the owner removes this view synchronously from Closed.
        GetViewport()?.SetInputAsHandled(); Closed?.Invoke();
    }
    private void LayoutPage() {float margin=Size.X>=640?16:12;float width=Math.Max(1,Math.Min(1024,Size.X-margin*2));_scroll.Position=new Vector2((Size.X-width)/2,16);_scroll.Size=new Vector2(width,Math.Max(1,Size.Y-32));}
    internal void Smoke() {if(_calendar.Days==0||_calendar.Games!=816)throw new Exception("Generated schedule missing");_calendar.Smoke();}
    internal bool LayoutIsVisible()=>_scroll.Position.X>=0&&_scroll.Size.X>0&&_scroll.Size.Y>0&&_scroll.Position.X+_scroll.Size.X<=Size.X+1;
}
