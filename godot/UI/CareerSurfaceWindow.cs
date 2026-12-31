using System;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Shared themed modal window for interactive sub-surfaces (the preseason tournament, the press
/// conference, the room events, the trade offers, the RFA sheets, the waiver sign-ups, the season
/// desk, the manual lineup picker, …). Same idiom as CareerPlayerCard/CareerTeamCard: dimmed backdrop
/// with click-outside close, a centered 680px sheet, Escape close and a «Закрыть» button. Callers
/// add content to <see cref="Body"/> (the title row already sits on top).
/// Raises <see cref="Closed"/> before destruction so callers can re-home temporary children.
/// </summary>
internal partial class CareerSurfaceWindow : Control
{
    internal event Action? Closed;
    internal VBoxContainer Body { get; }
    private readonly PanelContainer _panel = null!;
    internal CareerSurfaceWindow(string title)
    {
        Name = "SurfaceWindow";
        MouseFilter = MouseFilterEnum.Stop;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var dim = new ColorRect { Color = new Color(0, 0, 0, .66f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);
        dim.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Close(); };

        _panel = new PanelContainer { Name = "SurfaceWindowPanel" };
        var style = UiTheme.Flat(new Color(Color.FromHtml("#0c1828"), .97f), 12, 0, 0, new Color(1, 1, 1, .14f), 1);
        _panel.AddThemeStyleboxOverride("panel", style);
        AddChild(_panel);
        var scroll = new ScrollContainer { Name = "SurfaceWindowScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var layout = new VBoxContainer { Name = "SurfaceWindowLayout", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        layout.AddThemeConstantOverride("separation", 10);
        _panel.AddChild(layout);

        // Title row: the current surface name on the left, a quiet «Закрыть» on the right. Fixed
        // above the scrolling body so the close button never scrolls out of reach.
        var head = new HBoxContainer { Name = "SurfaceWindowHead", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        head.AddThemeConstantOverride("separation", 10);
        layout.AddChild(head);
        var titleLabel = Label(title, 16, Ice, true);
        titleLabel.Name = "SurfaceWindowTitle";
        titleLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        titleLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(titleLabel);
        var close = Button("Закрыть");
        close.Name = "SurfaceWindowClose";
        close.CustomMinimumSize = new Vector2(0, 34);
        MakeGhost(close);
        head.AddChild(close);
        close.Pressed += Close;

        scroll.Name = "SurfaceWindowScroll";
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        scroll.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        layout.AddChild(scroll);
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, 16);
        scroll.AddChild(margin);

        Body = new VBoxContainer { Name = "SurfaceWindowBody", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        Body.AddThemeConstantOverride("separation", 12);
        margin.AddChild(Body);

        Resized += Place;
        Place();
        Callable.From(GrabClose).CallDeferred();
    }

    private void Place()
    {
        float w = Math.Min(680, Math.Max(280, Size.X - 16));
        float h = Math.Max(200, Size.Y - (Size.Y > 600 ? 64 : 16));
        _panel.Size = new Vector2(w, h);
        _panel.Position = new Vector2((Size.X - w) / 2, (Size.Y - h) / 2);
    }

    private void GrabClose() { if (FindChild("SurfaceWindowClose", true, false) is Button b && IsInsideTree()) b.GrabFocus(); }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel")) { GetViewport()?.SetInputAsHandled(); Close(); }
    }

    internal void Close()
    {
        // Detach synchronously so stale nodes are never matched by later lookups; freeing still runs at frame end.
        if (IsInstanceValid(this) && GetParent() is Node parent) parent.RemoveChild(this, true);
        Closed?.Invoke();
        if (IsInstanceValid(this)) QueueFree();
    }
}
