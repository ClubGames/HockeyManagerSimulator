using System;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Reusable themed popup modal for career actions (contract negotiations, trades, buyouts,
/// coach offers, facility upgrades). Renders cleanly across Dark, Light, and New Year themes
/// without native OS dialog chrome.
/// </summary>
internal partial class ActionModal : Control
{
    internal VBoxContainer Body { get; }
    internal HFlowContainer Footer { get; }
    private readonly PanelContainer _card;
    private readonly VBoxContainer _root;
    private readonly float _maxWidth;
    private readonly Action? _onClose;

    internal ActionModal(string title, string? subtitle = null, Action? onClose = null, float maxWidth = 500)
    {
        _onClose = onClose;
        _maxWidth = Math.Max(280, maxWidth);
        Name = "ActionModal";
        MouseFilter = MouseFilterEnum.Stop;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ZIndex = 90;

        // Dimmed click-outside backdrop
        var dim = new ColorRect { Color = new Color(0f, 0.02f, 0.05f, 0.62f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        dim.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                Close();
        };
        AddChild(dim);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_left", 16);
        margin.AddThemeConstantOverride("margin_right", 16);
        margin.AddThemeConstantOverride("margin_top", 18);
        margin.AddThemeConstantOverride("margin_bottom", 18);
        center.AddChild(margin);

        _card = new PanelContainer
        {
            Name = "ActionModalCard",
            MouseFilter = MouseFilterEnum.Stop,
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(Math.Min(_maxWidth, 320), 0),
        };
        var sb = new StyleBoxFlat
        {
            BgColor = UiTheme.Surface,
            BorderColor = UiTheme.IsLight ? UiTheme.Line : new Color(0.35f, 0.72f, 0.96f, 0.30f),
            ContentMarginLeft = 18,
            ContentMarginRight = 18,
            ContentMarginTop = 14,
            ContentMarginBottom = 14,
            ShadowColor = new Color(0, 0, 0, UiTheme.IsLight ? 0.18f : 0.48f),
            ShadowSize = 24,
            ShadowOffset = new Vector2(0, 10),
        };
        sb.SetCornerRadiusAll(16);
        sb.SetBorderWidthAll(1);
        sb.BorderWidthTop = 3;
        _card.AddThemeStyleboxOverride("panel", sb);
        margin.AddChild(_card);

        _root = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _root.AddThemeConstantOverride("separation", 10);
        _card.AddChild(_root);

        // Header bar
        var head = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        head.AddThemeConstantOverride("separation", 10);
        _root.AddChild(head);

        var titleBox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        titleBox.AddThemeConstantOverride("separation", 2);
        head.AddChild(titleBox);
        var titleLbl = Label(title, 17, Ice, true);
        titleLbl.Name = "ActionModalTitle";
        titleLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        titleLbl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        titleBox.AddChild(titleLbl);
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            var subLbl = Label(subtitle, 12, Muted);
            subLbl.Name = "ActionModalSubtitle";
            subLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            subLbl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            titleBox.AddChild(subLbl);
        }

        var closeBtn = Button("✕");
        closeBtn.Name = "ActionModalClose";
        closeBtn.CustomMinimumSize = new Vector2(36, 36);
        closeBtn.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        closeBtn.Pressed += Close;
        head.AddChild(closeBtn);

        _root.AddChild(new HSeparator());

        // Scrollable content area so long forms fit comfortably on phones and desktops without widening the card.
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            FollowFocus = true,
        };
        _root.AddChild(scroll);

        Body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        Body.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(Body);

        Footer = new HFlowContainer { Name = "ActionModalFooter", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        Footer.AddThemeConstantOverride("h_separation", 8);
        Footer.AddThemeConstantOverride("v_separation", 6);
        _root.AddChild(Footer);

        _card.Resized += FitViewport;
        CallDeferred(nameof(FitViewport));
    }

    private void FitViewport()
    {
        if (!IsInsideTree()) return;
        var vp = GetViewportRect().Size;
        if (vp.X <= 0 || vp.Y <= 0) return;
        float w = Math.Clamp(vp.X - 36, 280, _maxWidth);
        float innerW = Math.Max(220, w - 36);
        _card.CustomMinimumSize = new Vector2(w, 0);
        _root.CustomMinimumSize = new Vector2(innerW, 0);
        if (Body.GetParent() is ScrollContainer sc)
        {
            Body.CustomMinimumSize = new Vector2(Math.Max(200, innerW - 6), 0);
            float h = Math.Min(Math.Max(60, Body.GetCombinedMinimumSize().Y + 8), Math.Max(180, vp.Y - 210));
            sc.CustomMinimumSize = new Vector2(innerW, h);
        }
        // Strictly clamp final card width so unwrapped text never widens the dialog edge-to-edge.
        if (_card.Size.X > w + 2) _card.Size = new Vector2(w, _card.Size.Y);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized) FitViewport();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } && IsVisibleInTree())
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    internal void Close()
    {
        _onClose?.Invoke();
        if (IsInsideTree() && GetParent() != null)
            GetParent().RemoveChild(this);
        QueueFree();
    }

    /// <summary>Opens a sleek themed confirmation modal attached to the given host node.</summary>
    internal static ActionModal Confirm(
        Node host,
        string title,
        string message,
        string confirmLabel,
        Action onConfirm,
        bool danger = false,
        string cancelLabel = "Отмена")
    {
        var modal = new ActionModal(title, maxWidth: 460);
        var txt = Label(message, 13, Text);
        txt.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        txt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        modal.Body.AddChild(txt);

        var ok = Button(confirmLabel);
        ok.Name = "ActionModalConfirm";
        MakePrimary(ok, danger ? Accent : Ice);
        ok.Pressed += () =>
        {
            modal.Close();
            onConfirm();
        };
        modal.Footer.AddChild(ok);

        var cancel = Button(cancelLabel);
        cancel.Name = "ActionModalCancel";
        cancel.Pressed += modal.Close;
        modal.Footer.AddChild(cancel);

        var root = host.GetTree()?.CurrentScene ?? host;
        root.AddChild(modal);
        ok.GrabFocus();
        return modal;
    }

    /// <summary>Compact themed notice / rejection modal (never stretches across the whole screen).</summary>
    internal static ActionModal Notice(
        Node host,
        string title,
        string message,
        bool danger = false,
        string okLabel = "Понятно")
    {
        var modal = new ActionModal(title, maxWidth: 440);
        var txt = Label(message, 13, danger ? Accent : Text);
        txt.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        txt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        modal.Body.AddChild(txt);

        var ok = Button(okLabel);
        ok.Name = "ActionModalOk";
        MakePrimary(ok, danger ? Accent : Ice);
        ok.Pressed += modal.Close;
        modal.Footer.AddChild(ok);

        var root = host.GetTree()?.CurrentScene ?? host;
        root.AddChild(modal);
        ok.GrabFocus();
        return modal;
    }

    /// <summary>Mounts this modal cleanly at the root of the active scene so it covers all panels.</summary>
    internal void ShowOn(Node host)
    {
        var root = host.GetTree()?.CurrentScene ?? host;
        root.AddChild(this);
        CallDeferred(nameof(FitViewport));
    }
}
