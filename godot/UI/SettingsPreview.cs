using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// NHL 27-style broadcast settings sheet: razor-sharp obsidian geometry (4 px corners, 3 px cyan top rule),
/// flat underline tabs along a crisp baseline, 2-column aligned rows (label/hint left, switch/dropdown/slider/
/// sharp segmented choices right), and a pinned action footer (Reset left, Done right).
/// </summary>
public partial class SettingsPreview : Control
{
    private static readonly string[] Tabs = { "Матч", "Игра за хоккеиста", "Управление", "Повторы и видео", "Звук", "Прочее" };
    private static readonly string[] Ids = { "match", "play", "controls", "replays", "sound", "other" };
    private static Color Bg => PreviewUi.Bg;
    private static Color Panel => PreviewUi.Panel;
    private static Color Panel2 => PreviewUi.Panel2;
    private static Color Line => PreviewUi.Line;
    private static Color Muted => PreviewUi.Muted;
    private static Color Ice => PreviewUi.Ice;
    private static Color Text => PreviewUi.Text;
    private LineEdit _search = null!;
    private Button _closeX = null!;
    private Label _heading = null!;
    private Panel _slash = null!, _tabLine = null!;
    private HBoxContainer _tabs = null!;
    private VBoxContainer _rows = null!;
    private ScrollContainer _scroll = null!;
    private PanelContainer _panel = null!;
    private ColorRect _backdrop = null!;
    private HBoxContainer _footer = null!;
    private PreviewSettingsStore _settings = null!;
    private string _tab = "match", _query = "", _device = "keyboard";
    private bool _confirmReset, _closing;
    private Tween? _animation;
    private Button? _resetButton;
    private string _animateKey = "", _previousValue = "";
    public event Action? Closed;

    private static StyleBoxFlat Box(Color fill, Color border, int padX = 10, int padY = 6, int radius = 3, int borderWidth = 1)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border, ContentMarginLeft = padX, ContentMarginRight = padX, ContentMarginTop = padY, ContentMarginBottom = padY, AntiAliasing = true };
        box.SetBorderWidthAll(borderWidth); box.SetCornerRadiusAll(radius);
        return box;
    }
    private static StyleBoxFlat SheetStyle()
    {
        var fill = UiTheme.IsLight ? new Color(UiTheme.Surface, .98f) : new Color(Color.FromHtml("#090e17"), .98f);
        var edge = UiTheme.IsLight ? new Color(0, 0.08f, 0.16f, .16f) : new Color(1, 1, 1, .11f);
        var s = Box(fill, edge, 18, 16, 4, 1);
        s.ShadowColor = new Color(0, 0, 0, UiTheme.IsLight ? .22f : .68f); s.ShadowSize = 24; s.ShadowOffset = new Vector2(0, 8);
        return s;
    }
    private static Label TextLabel(string text, int size, Color color)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        label.AddThemeFontSizeOverride("font_size", size); label.AddThemeColorOverride("font_color", color); return label;
    }
    private static Button SegButton(string text, bool selected = false)
    {
        var b = new Button { Text = text, FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(0, 32) };
        var hoverTxt = UiTheme.IsLight ? Text : Colors.White;
        var edge = UiTheme.IsLight ? new Color(0, 0.08f, 0.16f, .14f) : new Color(1, 1, 1, .09f);
        b.AddThemeFontSizeOverride("font_size", 12);
        b.AddThemeColorOverride("font_color", selected ? UiTheme.OnPrimary : Text);
        b.AddThemeColorOverride("font_hover_color", selected ? UiTheme.OnPrimary : hoverTxt);
        b.AddThemeColorOverride("font_focus_color", selected ? UiTheme.OnPrimary : Text);
        b.AddThemeColorOverride("font_pressed_color", selected ? UiTheme.OnPrimary : hoverTxt);
        b.AddThemeColorOverride("font_disabled_color", new Color(Muted, .45f));
        if (UiTheme.Semibold != null) b.AddThemeFontOverride("font", UiTheme.Semibold);
        b.AddThemeStyleboxOverride("normal", Box(selected ? Ice : Panel2, selected ? Ice : edge, 11, 5, 3, 1));
        b.AddThemeStyleboxOverride("hover", Box(selected ? Ice.Lightened(.08f) : UiTheme.Raised, Ice, 11, 5, 3, 1));
        b.AddThemeStyleboxOverride("pressed", Box(selected ? Ice.Darkened(.1f) : new Color(Ice, .2f), Ice, 11, 5, 3, 1));
        b.AddThemeStyleboxOverride("disabled", Box(new Color(Panel, .6f), new Color(1, 1, 1, .04f), 11, 5, 3, 1));
        var focus = Box(new Color(0, 0, 0, 0), Ice, 11, 5, 3, 2); focus.SetExpandMarginAll(1);
        b.AddThemeStyleboxOverride("focus", focus);
        return b;
    }
    public override void _Ready()
    {
        _settings = PreviewSettingsStore.Open();
        _device = OS.HasFeature("mobile") ? "touch" : "keyboard";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _backdrop = new ColorRect { Color = new Color(0.01f, 0.02f, 0.04f, .78f) }; AddChild(_backdrop); _backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _backdrop.GuiInput += e => { if (e is InputEventMouseButton m && m.Pressed && m.ButtonIndex == MouseButton.Left) RequestClose(); };
        _panel = new PanelContainer(); _panel.AddThemeStyleboxOverride("panel", SheetStyle()); AddChild(_panel);
        var content = new VBoxContainer(); content.AddThemeConstantOverride("separation", 10); _panel.AddChild(content);

        // Top electric cyan broadcast bar
        var topAccent = new Panel { CustomMinimumSize = new Vector2(0, 3), MouseFilter = MouseFilterEnum.Ignore };
        topAccent.AddThemeStyleboxOverride("panel", UiTheme.Flat(Ice, 0, 0, 0)); content.AddChild(topAccent);

        // Header: sharp slash + bold uppercase title + search + close X
        var header = new HBoxContainer(); header.AddThemeConstantOverride("separation", 10); content.AddChild(header);
        _slash = new Panel { CustomMinimumSize = new Vector2(4, 24), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        _slash.AddThemeStyleboxOverride("panel", UiTheme.Flat(PreviewUi.Accent, 0, 0, 0)); header.AddChild(_slash);
        _heading = TextLabel("НАСТРОЙКИ", 22, Text); if (PreviewUi.HeadingFont != null) _heading.AddThemeFontOverride("font", PreviewUi.HeadingFont); _heading.VerticalAlignment = VerticalAlignment.Center; header.AddChild(_heading);
        _search = new LineEdit { PlaceholderText = "Поиск…", ClearButtonEnabled = true, Name = "Search", CustomMinimumSize = new Vector2(180, 34), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        header.AddChild(_search);
        _search.TextChanged += text => { _query = text.Trim(); _confirmReset = false; Refresh(); };
        _closeX = SegButton(""); _closeX.Icon = PreviewUi.Icon("close"); _closeX.AddThemeConstantOverride("icon_max_width", 18); _closeX.IconAlignment = HorizontalAlignment.Center;
        _closeX.CustomMinimumSize = new Vector2(36, 34); _closeX.TooltipText = "Закрыть"; _closeX.Name = "CloseX"; _closeX.Pressed += RequestClose; header.AddChild(_closeX);

        // NHL 27 underline tab strip with baseline rule
        var tabWrap = new VBoxContainer(); tabWrap.AddThemeConstantOverride("separation", 0); content.AddChild(tabWrap);
        var tabStrip = new ScrollContainer { Name = "TabStrip", SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        tabWrap.AddChild(tabStrip);
        _tabs = new HBoxContainer(); _tabs.AddThemeConstantOverride("separation", 4); tabStrip.AddChild(_tabs);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int index = i; var button = new Button { Text = Tabs[i], Name = "Tab" + Ids[i], FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(0, 36) };
            button.AddThemeFontSizeOverride("font_size", 13); if (UiTheme.Semibold != null) button.AddThemeFontOverride("font", UiTheme.Semibold);
            button.Pressed += () => { _tab = Ids[index]; _query = ""; _search.Text = ""; _confirmReset = false; Refresh(false); }; _tabs.AddChild(button);
        }
        _tabLine = new Panel { CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore };
        _tabLine.AddThemeStyleboxOverride("panel", UiTheme.Flat(UiTheme.IsLight ? new Color(0, 0.08f, 0.16f, .14f) : new Color(1, 1, 1, .10f), 0, 0, 0)); tabWrap.AddChild(_tabLine);

        // Scrollable rows
        _scroll = new ScrollContainer { Name = "SettingsScroll", SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.ShowAlways, FollowFocus = true };
        content.AddChild(_scroll); _rows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _rows.AddThemeConstantOverride("separation", 10); _scroll.AddChild(_rows);

        // Pinned action footer: Reset on left, primary Done on right (always visible, never buried in scroll)
        var footerLine = new Panel { CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore };
        footerLine.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(1, 1, 1, .09f), 0, 0, 0)); content.AddChild(footerLine);
        _footer = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _footer.AddThemeConstantOverride("separation", 10); content.AddChild(_footer);

        Resized += LayoutPanel;
        Refresh(false); LayoutPanel();
        _closeX.GrabFocus();
        _panel.Modulate = new Color(1, 1, 1, 0); _backdrop.Modulate = new Color(1, 1, 1, 0);
        _animation = CreateTween().SetParallel();
        _animation.TweenProperty(_panel, "modulate:a", 1.0, .20).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _animation.TweenProperty(_backdrop, "modulate:a", 1.0, .20).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }
    private void RebuildFooter()
    {
        foreach (Node child in _footer.GetChildren()) { _footer.RemoveChild(child); child.QueueFree(); }
        bool changedAny = PreviewSettingsStore.Specs.Keys.Any(_settings.Changed);
        _resetButton = null;
        if (_confirmReset)
        {
            var ask = TextLabel("Сбросить все настройки?", 13, Text); ask.AutowrapMode = TextServer.AutowrapMode.Off; ask.VerticalAlignment = VerticalAlignment.Center; ask.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; _footer.AddChild(ask);
            var yes = SegButton("Да, сбросить"); yes.AddThemeStyleboxOverride("normal", Box(new Color(PreviewUi.Accent, .25f), PreviewUi.Accent, 12, 5, 3, 1));
            yes.Pressed += () => { _settings.Reset(); _confirmReset = false; Refresh(); }; _footer.AddChild(yes);
            var no = SegButton("Отмена"); no.Pressed += () => { _confirmReset = false; Refresh(); }; _footer.AddChild(no);
        }
        else
        {
            var reset = SegButton("Сбросить настройки"); _resetButton = reset; reset.Disabled = !changedAny;
            reset.Pressed += () => { _confirmReset = true; Refresh(); }; _footer.AddChild(reset);
        }
        _footer.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var close = PreviewUi.PrimaryButton("ГОТОВО"); close.Name = "Close"; close.CustomMinimumSize = new Vector2(132, 38); close.Pressed += RequestClose; _footer.AddChild(close);
    }
    private void LayoutPanel()
    {
        if (_panel == null) return;
        float edge = Size.X < 600 || Size.Y < 500 ? 12 : 32;
        var w = Math.Max(220, Math.Min(860, Size.X - edge));
        var h = Math.Max(200, Math.Min(Size.Y - edge, Size.Y * (edge < 32 ? .97f : .90f)));
        _panel.Position = new Vector2((Size.X - w) / 2, (Size.Y - h) / 2); _panel.Size = new Vector2(w, h);
        if (_search != null) _search.CustomMinimumSize = new Vector2(w < 500 ? 110 : 200, 34);
        if (_panel.GetChildCount() > 0 && _panel.GetChild(0) is VBoxContainer content) content.AddThemeConstantOverride("separation", Size.Y < 480 ? 6 : 10);
    }
    private void RequestClose()
    {
        if (_closing) return; _closing = true; MouseFilter = MouseFilterEnum.Stop;
        _animation?.Kill(); _animation = CreateTween().SetParallel();
        _animation.TweenProperty(_panel, "modulate:a", 0.0, .18).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _animation.TweenProperty(_panel, "position:y", _panel.Position.Y + 8, .18).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _animation.TweenProperty(_backdrop, "modulate:a", 0.0, .18).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _animation.Chain().TweenCallback(Callable.From(() => Closed?.Invoke()));
    }
    private void Refresh(bool keepScroll = true)
    {
        var look = SeasonalTheme.Resolve(_settings);
        if (look.Light != UiTheme.IsLight || look.NewYear != UiTheme.IsNewYear)
            if (IsInsideTree()) GetTree().Root.Theme = UiTheme.Build(_settings, rebuild: true);
        _panel.AddThemeStyleboxOverride("panel", SheetStyle());
        _slash.AddThemeStyleboxOverride("panel", UiTheme.Flat(PreviewUi.Accent, 0, 0, 0));
        _heading.AddThemeColorOverride("font_color", Text);
        _tabLine.AddThemeStyleboxOverride("panel", UiTheme.Flat(UiTheme.IsLight ? new Color(0, 0.08f, 0.16f, .14f) : new Color(1, 1, 1, .10f), 0, 0, 0));
        var edgeX = UiTheme.IsLight ? new Color(0, 0.08f, 0.16f, .14f) : new Color(1, 1, 1, .09f);
        var hoverTxt = UiTheme.IsLight ? Text : Colors.White;
        _closeX.AddThemeColorOverride("font_color", Text);
        _closeX.AddThemeColorOverride("font_hover_color", hoverTxt);
        _closeX.AddThemeColorOverride("icon_normal_color", Text);
        _closeX.AddThemeColorOverride("icon_hover_color", hoverTxt);
        _closeX.AddThemeColorOverride("icon_focus_color", Text);
        _closeX.AddThemeColorOverride("icon_pressed_color", hoverTxt);
        _closeX.AddThemeStyleboxOverride("normal", Box(Panel2, edgeX, 11, 5, 3, 1));
        _closeX.AddThemeStyleboxOverride("hover", Box(UiTheme.Raised, Ice, 11, 5, 3, 1));
        _closeX.AddThemeStyleboxOverride("pressed", Box(new Color(Ice, .2f), Ice, 11, 5, 3, 1));
        int scroll = keepScroll ? _scroll.ScrollVertical : 0;
        foreach (Node child in _rows.GetChildren()) { _rows.RemoveChild(child); child.QueueFree(); }
        UpdateTabStyles();
        if (_tab == "match" && _query.Length == 0) AddProfiles();
        if (_tab == "controls" && _query.Length == 0) AddDeviceTabs();
        string section = ""; VBoxContainer? group = null; int count = 0;
        foreach (var row in SettingsRows.All)
        {
            if (_query.Length == 0 && row.Tab == "controls" && _device != "touch") continue;
            if (_query.Length == 0 ? row.Tab != _tab : !$"{row.Label} {row.Hint}".Contains(_query, StringComparison.OrdinalIgnoreCase)) continue;
            if (section != row.Section)
            {
                section = row.Section; TrimSeparator(group);
                var headRow = new HBoxContainer(); headRow.AddThemeConstantOverride("separation", 8);
                var bar = new Panel { CustomMinimumSize = new Vector2(3, 13), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
                bar.AddThemeStyleboxOverride("panel", UiTheme.Flat(Ice, 0, 0, 0)); headRow.AddChild(bar);
                var heading = TextLabel(section.ToUpperInvariant(), 13, Ice); if (PreviewUi.HeadingFont != null) heading.AddThemeFontOverride("font", PreviewUi.HeadingFont); headRow.AddChild(heading);
                var headingBox = new MarginContainer(); headingBox.AddThemeConstantOverride("margin_left", 2); headingBox.AddThemeConstantOverride("margin_top", 4); headingBox.AddChild(headRow); _rows.AddChild(headingBox);
                var panel = new PanelContainer(); panel.AddThemeStyleboxOverride("panel", Section()); _rows.AddChild(panel);
                group = new VBoxContainer(); group.AddThemeConstantOverride("separation", 0); panel.AddChild(group);
            }
            AddRow(group!, row.Key, row.Label, row.Hint); count++;
        }
        TrimSeparator(group);
        if (_tab == "controls" && _query.Length == 0 && _device != "touch")
        {
            if (_device is "keyboard" or "gamepad") { var box = new PanelContainer(); box.AddThemeStyleboxOverride("panel", Section()); _rows.AddChild(box); box.AddChild(_device == "keyboard" ? new KeyBindingPanel() : new PadBindingPanel()); }
            ControlReference.Add(_rows, _device == "gamepad"); count++;
        }
        if (_tab == "controls" && _query.Length == 0 && _device == "touch") { AddTouchPreview(); count++; }
        if (count == 0) _rows.AddChild(TextLabel("Ничего не найдено", 13, Muted));
        _rows.AddChild(new Control { CustomMinimumSize = new Vector2(0, 28), MouseFilter = MouseFilterEnum.Ignore });
        RebuildFooter();
        _scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, scroll);
        _animateKey = "";
    }
    private static StyleBoxFlat Section()
    {
        var fill = UiTheme.IsLight ? new Color(UiTheme.Surface2, .72f) : new Color(Color.FromHtml("#0f1623"), .88f);
        var edge = UiTheme.IsLight ? new Color(0, 0.08f, 0.16f, .10f) : new Color(1, 1, 1, .07f);
        return Box(fill, edge, 14, 2, 4, 1);
    }
    private static void TrimSeparator(VBoxContainer? group)
    {
        if (group != null && group.GetChildCount() > 0 && group.GetChild(group.GetChildCount() - 1) is HSeparator last) { group.RemoveChild(last); last.QueueFree(); }
    }
    private void AddDeviceTabs()
    {
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 6); _rows.AddChild(row);
        foreach (var (id, title) in new[] { ("keyboard", "Клавиатура"), ("gamepad", "Геймпад"), ("touch", "Сенсорный экран") })
        {
            var button = SegButton(title, id == _device); button.Name = "Device_" + id; button.SizeFlagsHorizontal = SizeFlags.ExpandFill; row.AddChild(button);
            button.Pressed += () => { _device = id; Refresh(false); };
        }
    }
    private void AddTouchPreview()
    {
        var box = new PanelContainer(); box.AddThemeStyleboxOverride("panel", Section()); _rows.AddChild(box);
        var body = new VBoxContainer(); body.AddThemeConstantOverride("separation", 6); box.AddChild(body);
        var head = TextLabel("ПОЛОЖЕНИЕ КНОПОК", 15, Text); if (PreviewUi.HeadingFont != null) head.AddThemeFontOverride("font", PreviewUi.HeadingFont); body.AddChild(head);
        body.AddChild(TextLabel("Перетащите кнопки на макете телефона или двигайте стрелками.", 12, Muted));
        var value = TextLabel("", 12, Ice);
        void Update() { value.Text = $"Сдвиг: {_settings.Get("touchShiftX")} × {_settings.Get("touchShiftY")} px"; if (_resetButton != null) _resetButton.Disabled = !PreviewSettingsStore.Specs.Keys.Any(_settings.Changed); UpdateTabStyles(); }
        var preview = new TouchPreview(_settings, Update) { Name = "TouchMap" }; body.AddChild(preview); body.AddChild(value);
        var reset = SegButton("Вернуть раскладку по умолчанию"); reset.Name = "ResetTouch"; reset.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; body.AddChild(reset);
        reset.Pressed += () => { foreach (var key in new[] { "touchSize", "touchAlpha", "touchLefty", "touchStick", "touchSimple", "touchSkill", "touchHaptics", "touchShiftX", "touchShiftY" }) _settings.Set(key, _settings.Default(key)); Refresh(); };
        Update();
    }
    private void UpdateTabStyles()
    {
        for (int i = 0; i < _tabs.GetChildCount(); i++)
        {
            var button = (Button)_tabs.GetChild(i); bool selected = _query.Length == 0 && Ids[i] == _tab;
            var hoverTxt = UiTheme.IsLight ? Text : Colors.White;
            var idleEdge = UiTheme.IsLight ? new Color(0, 0.08f, 0.16f, .18f) : new Color(1, 1, 1, .2f);
            var idleBg = UiTheme.IsLight ? new Color(0, 0.08f, 0.16f, .05f) : new Color(1, 1, 1, .05f);
            var norm = new StyleBoxFlat { BgColor = selected ? new Color(Ice, .10f) : new Color(0, 0, 0, 0), BorderColor = selected ? Ice : new Color(0, 0, 0, 0), BorderWidthBottom = selected ? 3 : 0, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 7, ContentMarginBottom = 7 };
            var hov = new StyleBoxFlat { BgColor = selected ? new Color(Ice, .16f) : idleBg, BorderColor = selected ? Ice : idleEdge, BorderWidthBottom = selected ? 3 : 2, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 7, ContentMarginBottom = 7 };
            var foc = new StyleBoxFlat { BgColor = selected ? new Color(Ice, .14f) : idleBg, BorderColor = Ice, BorderWidthBottom = 3, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 7, ContentMarginBottom = 7 };
            button.AddThemeStyleboxOverride("normal", norm);
            button.AddThemeStyleboxOverride("hover", hov);
            button.AddThemeStyleboxOverride("pressed", hov);
            button.AddThemeStyleboxOverride("focus", foc);
            button.AddThemeColorOverride("font_color", selected ? hoverTxt : Muted);
            button.AddThemeColorOverride("font_hover_color", hoverTxt);
            button.AddThemeColorOverride("font_focus_color", hoverTxt);
            bool changed = SettingsRows.All.Any(row => row.Tab == Ids[i] && _settings.Changed(row.Key));
            button.Text = Tabs[i] + (changed ? " *" : "");
        }
    }
    private void AddRow(VBoxContainer group, string key, string label, string hint)
    {
        // Clean 2-column NHL 27 row: title/hint aligned left; switch, dropdown, or slider pinned right on the exact same axis.
        var outer = new MarginContainer { Name = "Row_" + key, SizeFlagsHorizontal = SizeFlags.ExpandFill }; group.AddChild(outer);
        outer.AddThemeConstantOverride("margin_top", 10); outer.AddThemeConstantOverride("margin_bottom", 10);
        var row = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; row.AddThemeConstantOverride("separation", 6); outer.AddChild(row);
        var top = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; top.AddThemeConstantOverride("separation", 14); row.AddChild(top);
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; text.AddThemeConstantOverride("separation", 2); top.AddChild(text);
        var heading = new HBoxContainer(); heading.AddThemeConstantOverride("separation", 8); text.AddChild(heading);
        var title = TextLabel(label, 14, Text); if (UiTheme.Semibold != null) title.AddThemeFontOverride("font", UiTheme.Semibold); heading.AddChild(title);
        if (SettingsGodot.Notes.TryGetValue(key, out var godot) && !godot.Applies)
        {
            var chip = PreviewUi.Chip("пока не действует", Color.FromHtml("#f0b45a"), 10); chip.Name = "NotApplicable_" + key; chip.TooltipText = godot.Note;
            chip.MouseFilter = MouseFilterEnum.Pass; chip.SizeFlagsVertical = SizeFlags.ShrinkCenter; heading.AddChild(chip);
            title.AddThemeColorOverride("font_color", new Color(Text, .72f));
        }
        var reset = SegButton("↺"); reset.Visible = _settings.Changed(key); reset.TooltipText = "Вернуть по умолчанию"; reset.CustomMinimumSize = new Vector2(28, 26);
        reset.SizeFlagsVertical = SizeFlags.ShrinkCenter; reset.Pressed += () => { _settings.Set(key, _settings.Default(key)); Refresh(); }; heading.AddChild(reset);
        if (hint.Length > 0) text.AddChild(TextLabel(hint, 12, Muted));
        var spec = PreviewSettingsStore.Specs[key];
        bool disabled = (key is "replayQuality" or "replayCamera" or "replayPrewarm") && _settings.Get("replay3d") == "false" || (key is "soundVolume" or "soundCrowd" or "musicVolume" or "uiSounds" or "soundOrgan") && _settings.Get("sound") == "false";
        if (spec.Slider)
        {
            var box = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(210, 0) }; box.AddThemeConstantOverride("separation", 10); top.AddChild(box);
            var slider = new HSlider { MinValue = 0, MaxValue = 100, Step = 5, Value = int.Parse(_settings.Get(key)), CustomMinimumSize = new Vector2(150, 24), Editable = !disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, Name = "Control_" + key };
            var value = TextLabel($"{slider.Value}%", 12, Ice); value.AutowrapMode = TextServer.AutowrapMode.Off; value.HorizontalAlignment = HorizontalAlignment.Right; value.CustomMinimumSize = new Vector2(44, 0); value.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; value.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            slider.ValueChanged += n => { _settings.Set(key, ((int)n).ToString()); value.Text = $"{n}%"; reset.Visible = _settings.Changed(key); if (_resetButton != null) _resetButton.Disabled = !PreviewSettingsStore.Specs.Keys.Any(_settings.Changed); UpdateTabStyles(); };
            box.AddChild(slider); box.AddChild(value);
        }
        else if (key != "touchLefty" && spec.Options.Length == 2 && spec.Options[0].Value == "false" && spec.Options[1].Value == "true")
        {
            bool current = _settings.Get(key) == "true";
            bool previous = _animateKey == key ? _previousValue == "true" : current;
            var toggle = new SettingsSwitch(current, previous) { Name = "Control_" + key, Disabled = disabled, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            top.AddChild(toggle);
            toggle.Pressed += () => { _previousValue = _settings.Get(key); _animateKey = key; _settings.Set(key, current ? "false" : "true"); Refresh(); };
            if (_animateKey == key && !disabled) toggle.CallDeferred(Control.MethodName.GrabFocus);
        }
        else if (key == "replayCamera" || key == "replaySpeed")
        {
            var choice = new OptionButton { Name = "Control_" + key, Disabled = disabled, SizeFlagsHorizontal = SizeFlags.ShrinkEnd, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(170, 34) };
            for (int i = 0; i < spec.Options.Length; i++) { choice.AddItem(spec.Options[i].Label); if (spec.Options[i].Value == _settings.Get(key)) choice.Select(i); }
            choice.ItemSelected += i => { _settings.Set(key, spec.Options[(int)i].Value); Refresh(); }; top.AddChild(choice);
        }
        else
        {
            var choices = new HFlowContainer { Name = "Control_" + key, SizeFlagsHorizontal = SizeFlags.ExpandFill }; choices.AddThemeConstantOverride("h_separation", 4); choices.AddThemeConstantOverride("v_separation", 4); row.AddChild(choices);
            foreach (var option in spec.Options)
            {
                var button = SegButton(option.Label, option.Value == _settings.Get(key)); button.Disabled = disabled;
                button.Pressed += () => { _settings.Set(key, option.Value); Refresh(); }; choices.AddChild(button);
            }
        }
        if (disabled) outer.Modulate = new Color(1, 1, 1, .48f);
        group.AddChild(new HSeparator());
    }
    private void AddProfiles()
    {
        var box = new PanelContainer();
        var s = Box(new Color(Ice, .07f), new Color(Ice, .28f), 14, 12, 4, 1); s.BorderWidthLeft = 3; s.BorderColor = Ice;
        box.AddThemeStyleboxOverride("panel", s); _rows.AddChild(box);
        var body = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; body.AddThemeConstantOverride("separation", 12); box.AddChild(body);
        var meta = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; meta.AddThemeConstantOverride("separation", 2); body.AddChild(meta);
        var title = TextLabel("БЫСТРАЯ НАСТРОЙКА ГРАФИКИ", 14, Text); if (PreviewUi.HeadingFont != null) title.AddThemeFontOverride("font", PreviewUi.HeadingFont); meta.AddChild(title);
        meta.AddChild(TextLabel("3D, шоу и повторы одним нажатием.", 12, Muted));
        var buttons = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter }; buttons.AddThemeConstantOverride("separation", 5); body.AddChild(buttons);
        foreach (var profile in new[] { ("Максимум", "high", true), ("Баланс", "auto", true), ("Экономия", "standard", false) })
        {
            var b = SegButton(profile.Item1); buttons.AddChild(b);
            b.Pressed += () =>
            {
                string on = profile.Item3 ? "true" : "false";
                _settings.SetMany(new Dictionary<string, string> { ["replay3d"] = on, ["replayQuality"] = profile.Item2, ["replayPrewarm"] = on,
                    ["matchView"] = profile.Item3 ? "3d" : "2d", ["matchIntro"] = on, ["matchReplays"] = on, ["matchOutro"] = on,
                    ["matchMinimap"] = on, ["videoQuality"] = profile.Item3 ? "view" : "fast" }); Refresh();
            };
        }
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (_closing || !e.IsActionPressed("ui_cancel")) return;
        if (_query.Length > 0) { _search.Text = ""; _query = ""; Refresh(); }
        else RequestClose();
        GetViewport().SetInputAsHandled();
    }
    internal bool LayoutIsVisible() => _panel.Position.X >= 0 && _panel.Position.Y >= 0 &&
        _panel.Position.X + _panel.Size.X <= Size.X + 1 && _panel.Position.Y + _panel.Size.Y <= Size.Y + 1 &&
        _scroll.Size.X > 0 && _scroll.Size.Y > 0 && _panel.Modulate.A > .99f &&
        _tabs.GetChildren().OfType<Control>().All(tab => tab.Position.X >= 0 && tab.Position.X + tab.Size.X <= _tabs.Size.X + 1 && tab.Position.Y + tab.Size.Y <= _tabs.Size.Y + 1);
    internal void CloseForSmoke() => RequestClose();
    internal void Smoke()
    {
        if (_rows.FindChild("Row_showFps", true, false) == null) throw new Exception("Settings rows missing");
        _search.Text = "музыка"; _query = _search.Text; Refresh();
        if (_rows.FindChild("Row_musicVolume", true, false) == null || _rows.FindChild("Row_showFps", true, false) != null) throw new Exception("Settings search failed");
        ((Button)_tabs.GetChild(2)).EmitSignal(Button.SignalName.Pressed);
        if (_tab != "controls" || _query != "") throw new Exception("Settings tabs failed");
        var touch = _rows.FindChild("Device_touch", true, false) as Button;
        if (touch == null) throw new Exception("Control device tabs missing"); touch.EmitSignal(Button.SignalName.Pressed);
        if (_rows.FindChild("Control_touchSize", true, false) == null || _rows.FindChild("TouchMap", true, false) == null) throw new Exception("Touch settings missing");
        foreach (var row in SettingsRows.All) if (!PreviewSettingsStore.Specs.ContainsKey(row.Key)) throw new Exception("Missing setting spec: " + row.Key);
        foreach (var key in PreviewSettingsStore.Specs.Keys) if (!SettingsGodot.Notes.ContainsKey(key)) throw new Exception("Setting without a Godot note: " + key);
        KeyBindings.Smoke();
        var keyboard = _rows.FindChild("Device_keyboard", true, false) as Button;
        if (keyboard == null) throw new Exception("Keyboard device tab missing"); keyboard.EmitSignal(Button.SignalName.Pressed);
        if (_rows.FindChild("KeyBindingPanel", true, false) == null) throw new Exception("Key binding panel missing");
        if (_rows.FindChild("NotApplicable_matchIntro", true, false) != null) throw new Exception("Controls tab shows match rows");
        PadBindings.Smoke();
        var gamepad = _rows.FindChild("Device_gamepad", true, false) as Button;
        if (gamepad == null) throw new Exception("Gamepad device tab missing"); gamepad.EmitSignal(Button.SignalName.Pressed);
        if (_rows.FindChild("PadBindingPanel", true, false) == null) throw new Exception("Pad binding panel missing");
        var testPath = "user://preview-settings-smoke.cfg";
        var original = _settings;
        var store = new PreviewSettingsStore(testPath, false); store.Reset();
        _settings = store; _tab = "controls"; _device = "touch"; _query = ""; _search.Text = ""; Refresh(false);
        var map = _rows.FindChild("TouchMap", true, false) as TouchPreview;
        if (map == null) throw new Exception("Touch map missing");
        map._GuiInput(new InputEventKey { Keycode = Key.Left, Pressed = true });
        if (store.Get("touchShiftX") != "6") throw new Exception("Touch map keyboard movement failed");
        store.Set("touchLefty", "true");
        map._GuiInput(new InputEventKey { Keycode = Key.Right, Pressed = true });
        if (store.Get("touchShiftX") != "12") throw new Exception("Mirrored touch movement failed");
        var resetTouch = _rows.FindChild("ResetTouch", true, false) as Button;
        if (resetTouch == null) throw new Exception("Touch reset missing"); resetTouch.EmitSignal(Button.SignalName.Pressed);
        if (store.Get("touchShiftX") != "0" || store.Get("touchLefty") != "false") throw new Exception("Touch reset failed");
        _tab = "match"; Refresh(false);
        var toggle = _rows.FindChild("Control_showFps", true, false) as SettingsSwitch;
        if (toggle == null) throw new Exception("Setting control missing");
        toggle.EmitSignal(Button.SignalName.Pressed);
        if (_settings.Get("showFps") != "true" || !_settings.Changed("showFps")) throw new Exception("Settings control failed");
        ((Button)_tabs.GetChild(4)).EmitSignal(Button.SignalName.Pressed);
        var sound = _rows.FindChild("Control_sound", true, false) as SettingsSwitch;
        if (sound == null) throw new Exception("Sound control missing");
        sound.EmitSignal(Button.SignalName.Pressed);
        var slider = _rows.FindChild("Control_soundVolume", true, false) as HSlider;
        if (slider == null || slider.Editable) throw new Exception("Sound dependency failed");
        store.Reset();
        _settings = original;
        if (store.Get("playDifficulty") != "pro" || store.Get("showFps") != "false") throw new Exception("Incorrect defaults");
        store.Set("showFps", "true"); store.Set("playDifficulty", "star"); store.Set("broadcastStyle", "nhl"); store.Set("touchLefty", "true"); store.Set("touchShiftX", "42");
        var loaded = new PreviewSettingsStore(testPath, false);
        if (loaded.Get("showFps") != "true" || loaded.Get("playDifficulty") != "star" || loaded.Get("broadcastStyle") != "nhl" || loaded.Get("touchLefty") != "true" || loaded.Get("touchShiftX") != "42") throw new Exception("Settings persistence failed");
        loaded.Reset(); if (loaded.Get("showFps") != "false") throw new Exception("Settings reset failed");
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(testPath));
    }
}
