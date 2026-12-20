using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace HockeyManagerSimulator.UI;

// Preview-local settings; only the advertised playback speeds are connected.
public partial class SettingsPreview : Control
{
    private static readonly string[] Tabs = { "Матч", "Игра за хоккеиста", "Управление", "Повторы и видео", "Звук", "Прочее" };
    private static readonly string[] Ids = { "match", "play", "controls", "replays", "sound", "other" };
    private static readonly Color Bg = PreviewUi.Bg, Panel = PreviewUi.Panel, Panel2 = PreviewUi.Panel2, Line = PreviewUi.Line, Muted = PreviewUi.Muted, Ice = PreviewUi.Ice, Text = PreviewUi.Text;
    private LineEdit _search = null!;
    private HBoxContainer _tabs = null!;
    private VBoxContainer _rows = null!;
    private ScrollContainer _scroll = null!;
    private PanelContainer _panel = null!;
    private ColorRect _backdrop = null!;
    private PreviewSettingsStore _settings = null!;
    private string _tab = "match", _query = "", _device = "keyboard";
    private bool _confirmReset, _closing;
    private Tween? _animation;
    private Button? _resetButton;
    private string _animateKey = "", _previousValue = "";
    public event Action? Closed;

    private static StyleBoxFlat Box(Color fill, Color border, int margin = 0)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border, ContentMarginLeft = margin, ContentMarginRight = margin, ContentMarginTop = margin, ContentMarginBottom = margin };
        // small margins = a pill (tabs, choices), larger = a rounded card
        box.SetBorderWidthAll(1); box.SetCornerRadiusAll(margin <= 5 ? 99 : margin >= 14 ? 18 : 12); box.AntiAliasing = true;
        if (margin <= 5) { box.ContentMarginLeft = box.ContentMarginRight = 12; }
        if (margin >= 14) { box.ShadowColor = new Color(0, 0, 0, .58f); box.ShadowSize = 28; box.BorderColor = new Color(1, 1, 1, .11f); box.SetCornerRadiusAll(20); }
        return box;
    }
    private static Label TextLabel(string text, int size, Color color)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        label.AddThemeFontSizeOverride("font_size", size); label.AddThemeColorOverride("font_color", color); return label;
    }
    private static Button StyledButton(string text, bool selected = false)
    {
        var b = new Button { Text = text, FocusMode = FocusModeEnum.All };
        b.AddThemeFontSizeOverride("font_size", 13); b.AddThemeColorOverride("font_color", selected ? UiTheme.OnPrimary : Text);
        b.AddThemeColorOverride("font_hover_color", selected ? UiTheme.OnPrimary : Colors.White); b.AddThemeColorOverride("font_focus_color", selected ? UiTheme.OnPrimary : Text);
        if (UiTheme.Semibold != null) b.AddThemeFontOverride("font", UiTheme.Semibold);
        b.CustomMinimumSize = new Vector2(0, 32);
        b.AddThemeStyleboxOverride("normal", Box(selected ? Ice : Panel2, selected ? Ice : new Color(1, 1, 1, .06f), 5));
        b.AddThemeStyleboxOverride("hover", Box(selected ? Ice : Panel2, Ice, 5));
        b.AddThemeStyleboxOverride("focus", Box(new Color(0, 0, 0, 0), Ice, 5));
        return b;
    }
    public override void _Ready()
    {
        _settings = PreviewSettingsStore.Open();
        _device = OS.HasFeature("mobile") ? "touch" : "keyboard";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _backdrop = new ColorRect { Color = new Color(0, 0, 0, .7f) }; AddChild(_backdrop); _backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _backdrop.GuiInput += e => { if (e is InputEventMouseButton m && m.Pressed && m.ButtonIndex == MouseButton.Left) RequestClose(); };
        _panel = new PanelContainer(); _panel.AddThemeStyleboxOverride("panel", Box(Panel, Line, 14)); AddChild(_panel);
        Resized += LayoutPanel; LayoutPanel();
        var content = new VBoxContainer(); content.AddThemeConstantOverride("separation", 12); _panel.AddChild(content);
        var header = new HBoxContainer(); content.AddChild(header);
        var heading = TextLabel("НАСТРОЙКИ", 22, Text); if (PreviewUi.HeadingFont != null) heading.AddThemeFontOverride("font", PreviewUi.HeadingFont); heading.VerticalAlignment = VerticalAlignment.Center; header.AddChild(heading);
        var closeX = StyledButton(""); closeX.Icon = PreviewUi.Icon("close"); closeX.AddThemeConstantOverride("icon_max_width", 18); closeX.IconAlignment = HorizontalAlignment.Center; closeX.CustomMinimumSize = new Vector2(38, 38); closeX.TooltipText = "Закрыть"; closeX.Name = "CloseX"; closeX.Pressed += RequestClose; header.AddChild(closeX);
        _search = new LineEdit { PlaceholderText = "Найти настройку…", ClearButtonEnabled = true, Name = "Search" }; content.AddChild(_search);
        _search.TextChanged += text => { _query = text.Trim(); _confirmReset = false; Refresh(); };
        // One row of pill tabs; on a phone it scrolls sideways under the finger instead of wrapping into rows.
        var tabStrip = new ScrollContainer { Name = "TabStrip", SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        content.AddChild(tabStrip);
        _tabs = new HBoxContainer(); _tabs.AddThemeConstantOverride("separation", 6); tabStrip.AddChild(_tabs);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int index = i; var button = StyledButton(Tabs[i]); button.Name = "Tab" + Ids[i];
            button.Pressed += () => { _tab = Ids[index]; _query = ""; _search.Text = ""; _confirmReset = false; Refresh(false); }; _tabs.AddChild(button);
        }
        _scroll = new ScrollContainer { Name = "SettingsScroll", SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        content.AddChild(_scroll); _rows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _rows.AddThemeConstantOverride("separation", 8); _scroll.AddChild(_rows);
        var close = StyledButton("Готово", true); close.Name = "Close"; close.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; close.CustomMinimumSize = new Vector2(120, 40); close.Pressed += RequestClose; content.AddChild(close);
        Refresh(false); LayoutPanel();
        closeX.GrabFocus();
        _panel.Modulate = new Color(1, 1, 1, 0); _backdrop.Modulate = new Color(1, 1, 1, 0);
        _animation = CreateTween().SetParallel();
        _animation.TweenProperty(_panel, "modulate:a", 1.0, .25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _animation.TweenProperty(_backdrop, "modulate:a", 1.0, .25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }
    private void LayoutPanel()
    {
        if (_panel == null) return;
        float edge = Size.X < 600 || Size.Y < 500 ? 12 : 32; // phones: nearly full screen
        var w = Math.Max(220, Math.Min(800, Size.X - edge));
        var h = Math.Max(200, Math.Min(Size.Y - edge, Size.Y * (edge < 32 ? .97f : .92f)));
        _panel.Position = new Vector2((Size.X - w) / 2, (Size.Y - h) / 2); _panel.Size = new Vector2(w, h);
        // Short (landscape phone): tighter spacing so the list keeps most of the height.
        if (_panel.GetChildCount() > 0 && _panel.GetChild(0) is VBoxContainer content) content.AddThemeConstantOverride("separation", Size.Y < 480 ? 6 : 12);
    }
    private void RequestClose()
    {
        if (_closing) return; _closing = true; MouseFilter = MouseFilterEnum.Stop;
        _animation?.Kill(); _animation = CreateTween().SetParallel();
        _animation.TweenProperty(_panel, "modulate:a", 0.0, .2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _animation.TweenProperty(_panel, "position:y", _panel.Position.Y + 10, .2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _animation.TweenProperty(_backdrop, "modulate:a", 0.0, .2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _animation.Chain().TweenCallback(Callable.From(() => Closed?.Invoke()));
    }
    private void Refresh(bool keepScroll = true)
    {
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
                var heading = TextLabel(section.ToUpperInvariant(), 13, Ice); if (PreviewUi.HeadingFont != null) heading.AddThemeFontOverride("font", PreviewUi.HeadingFont);
                var headingBox = new MarginContainer(); headingBox.AddThemeConstantOverride("margin_left", 4); headingBox.AddThemeConstantOverride("margin_top", 6); headingBox.AddChild(heading); _rows.AddChild(headingBox);
                var panel = new PanelContainer(); panel.AddThemeStyleboxOverride("panel", Section()); _rows.AddChild(panel);
                group = new VBoxContainer(); group.AddThemeConstantOverride("separation", 0); panel.AddChild(group);
            }
            AddRow(group!, row.Key, row.Label, row.Hint); count++;
        }
        TrimSeparator(group);
        if (_tab == "controls" && _query.Length == 0 && _device != "touch")
        { if (_device is "keyboard" or "gamepad") { var box = new PanelContainer(); box.AddThemeStyleboxOverride("panel", Box(Panel2, Line, 10)); _rows.AddChild(box); box.AddChild(_device == "keyboard" ? new KeyBindingPanel() : new PadBindingPanel()); } ControlReference.Add(_rows, _device == "gamepad"); count++; }
        if (_tab == "controls" && _query.Length == 0 && _device == "touch")
        { AddTouchPreview(); count++; }
        if (count == 0) _rows.AddChild(TextLabel("Ничего не найдено", 13, Muted));
        var bottom = new HBoxContainer(); _rows.AddChild(bottom);
        bool changedAny = PreviewSettingsStore.Specs.Keys.Any(_settings.Changed);
        _resetButton = null;
        if (_confirmReset)
        {
            bottom.AddChild(TextLabel("Сбросить все настройки?", 12, Text));
            var yes = StyledButton("Да, сбросить"); yes.Pressed += () => { _settings.Reset(); _confirmReset = false; Refresh(); }; bottom.AddChild(yes);
            var no = StyledButton("Нет"); no.Pressed += () => { _confirmReset = false; Refresh(); }; bottom.AddChild(no);
        }
        else
        {
            var reset = StyledButton("Сбросить настройки"); _resetButton = reset; reset.Disabled = !changedAny;
            reset.Pressed += () => { _confirmReset = true; Refresh(); }; bottom.AddChild(reset);
        }
        _scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, scroll);
        _animateKey = "";
    }
    /// <summary>A settings section: one quiet card (rows inside are split by hairlines).</summary>
    private static StyleBoxFlat Section()
    {
        var box = UiTheme.Flat(new Color(Panel2, .55f), UiTheme.Radius, 16, 4, new Color(1, 1, 1, .05f), 1);
        return box;
    }
    private static void TrimSeparator(VBoxContainer? group)
    {
        if (group != null && group.GetChildCount() > 0 && group.GetChild(group.GetChildCount() - 1) is HSeparator last) { group.RemoveChild(last); last.QueueFree(); }
    }
    private void AddDeviceTabs()
    {
        var row = new HFlowContainer(); _rows.AddChild(row);
        foreach (var (id, title) in new[] { ("keyboard", "Клавиатура"), ("gamepad", "Геймпад"), ("touch", "Сенсорный экран") })
        {
            var button = StyledButton(title, id == _device); button.Name = "Device_" + id; row.AddChild(button);
            button.Pressed += () => { _device = id; Refresh(false); };
        }
    }
    private void AddTouchPreview()
    {
        var box = new PanelContainer(); box.AddThemeStyleboxOverride("panel", Box(Panel2, Line, 10)); _rows.AddChild(box);
        var body = new VBoxContainer(); box.AddChild(body);
        body.AddChild(TextLabel("ПОЛОЖЕНИЕ КНОПОК", 15, Text));
        body.AddChild(TextLabel("Перетащите кнопки на макете телефона или двигайте стрелками.", 11, Muted));
        var value = TextLabel("", 11, Muted);
        void Update() { value.Text = $"Сдвиг: {_settings.Get("touchShiftX")} × {_settings.Get("touchShiftY")} px"; if (_resetButton != null) _resetButton.Disabled = !PreviewSettingsStore.Specs.Keys.Any(_settings.Changed); UpdateTabStyles(); }
        var preview = new TouchPreview(_settings, Update) { Name = "TouchMap" }; body.AddChild(preview); body.AddChild(value);
        var reset = StyledButton("Вернуть раскладку по умолчанию"); reset.Name = "ResetTouch"; body.AddChild(reset);
        reset.Pressed += () => { foreach (var key in new[] { "touchSize", "touchAlpha", "touchLefty", "touchStick", "touchSkill", "touchHaptics", "touchShiftX", "touchShiftY" }) _settings.Set(key, _settings.Default(key)); Refresh(); };
        Update();
    }
    private void UpdateTabStyles()
    {
        for (int i = 0; i < _tabs.GetChildCount(); i++)
        {
            var button = (Button)_tabs.GetChild(i); bool selected = _query.Length == 0 && Ids[i] == _tab;
            button.AddThemeStyleboxOverride("normal", Box(selected ? new Color(Ice, .20f) : new Color(Panel2, .72f), selected ? new Color(Ice, .75f) : new Color(1, 1, 1, .07f), 5));
            button.AddThemeColorOverride("font_color", selected ? Ice : Muted);
            button.AddThemeColorOverride("font_hover_color", selected ? Colors.White : Text); button.AddThemeColorOverride("font_focus_color", selected ? Ice : Muted);
            button.AddThemeStyleboxOverride("hover", Box(selected ? new Color(Ice, .28f) : PreviewUi.Panel2.Lightened(.08f), new Color(Ice, .8f), 5));
            bool changed = SettingsRows.All.Any(row => row.Tab == Ids[i] && _settings.Changed(row.Key));
            button.Text = Tabs[i] + (changed ? " •" : "");
        }
    }
    private void AddRow(VBoxContainer group, string key, string label, string hint)
    {
        // A row: the title and a short hint on the left; a switch sits on the right of the title, other controls
        // (choices, sliders) under the text. Settings this build does not use carry a quiet chip (details in its tooltip).
        var outer = new MarginContainer { Name = "Row_" + key, SizeFlagsHorizontal = SizeFlags.ExpandFill }; group.AddChild(outer);
        outer.AddThemeConstantOverride("margin_top", 10); outer.AddThemeConstantOverride("margin_bottom", 10);
        var row = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; row.AddThemeConstantOverride("separation", 6); outer.AddChild(row);
        var top = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; top.AddThemeConstantOverride("separation", 12); row.AddChild(top);
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; text.AddThemeConstantOverride("separation", 3); top.AddChild(text);
        var heading = new HBoxContainer(); heading.AddThemeConstantOverride("separation", 8); text.AddChild(heading);
        var title = TextLabel(label, 15, Text); if (UiTheme.Semibold != null) title.AddThemeFontOverride("font", UiTheme.Semibold); heading.AddChild(title);
        if (SettingsGodot.Notes.TryGetValue(key, out var godot) && !godot.Applies)
        {
            var chip = PreviewUi.Chip("пока не действует", Color.FromHtml("#f0b45a"), 10); chip.Name = "NotApplicable_" + key; chip.TooltipText = godot.Note;
            chip.MouseFilter = MouseFilterEnum.Pass; chip.SizeFlagsVertical = SizeFlags.ShrinkCenter; heading.AddChild(chip);
            title.AddThemeColorOverride("font_color", new Color(Text, .7f));
        }
        var reset = StyledButton("↺"); reset.Visible = _settings.Changed(key); reset.TooltipText = "Вернуть как было по умолчанию"; reset.CustomMinimumSize = new Vector2(32, 28);
        reset.SizeFlagsVertical = SizeFlags.ShrinkCenter; reset.Pressed += () => { _settings.Set(key, _settings.Default(key)); Refresh(); }; heading.AddChild(reset);
        if (hint.Length > 0) text.AddChild(TextLabel(hint, 12, Muted));
        var spec = PreviewSettingsStore.Specs[key];
        bool disabled = (key is "replayQuality" or "replayCamera" or "replayPrewarm") && _settings.Get("replay3d") == "false" || (key is "soundVolume" or "soundCrowd" or "musicVolume" or "uiSounds" or "soundOrgan") && _settings.Get("sound") == "false";
        if (spec.Slider)
        {
            var box = new HBoxContainer(); row.AddChild(box);
            var slider = new HSlider { MinValue = 0, MaxValue = 100, Step = 5, Value = int.Parse(_settings.Get(key)), CustomMinimumSize = new Vector2(180, 24), Editable = !disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill, Name = "Control_" + key };
            var value = TextLabel($"{slider.Value}%", 12, Muted); value.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
            slider.ValueChanged += n => { _settings.Set(key, ((int)n).ToString()); value.Text = $"{n}%"; reset.Visible = _settings.Changed(key); if (_resetButton != null) _resetButton.Disabled = !PreviewSettingsStore.Specs.Keys.Any(_settings.Changed); UpdateTabStyles(); };
            box.AddChild(slider); box.AddChild(value);
        }
        else if (key != "touchLefty" && spec.Options.Length == 2 && spec.Options[0].Value == "false" && spec.Options[1].Value == "true")
        {
            bool current = _settings.Get(key) == "true";
            bool previous = _animateKey == key ? _previousValue == "true" : current;
            var toggle = new SettingsSwitch(current, previous) { Name = "Control_" + key, Disabled = disabled, SizeFlagsVertical = SizeFlags.ShrinkBegin };
            top.AddChild(toggle);
            toggle.Pressed += () => { _previousValue = _settings.Get(key); _animateKey = key; _settings.Set(key, current ? "false" : "true"); Refresh(); };
            if (_animateKey == key && !disabled) toggle.CallDeferred(Control.MethodName.GrabFocus);
        }
        else if (key == "replayCamera" || key == "replaySpeed")
        {
            var choice = new OptionButton { Name = "Control_" + key, Disabled = disabled, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
            for (int i = 0; i < spec.Options.Length; i++) { choice.AddItem(spec.Options[i].Label); if (spec.Options[i].Value == _settings.Get(key)) choice.Select(i); }
            choice.ItemSelected += i => { _settings.Set(key, spec.Options[(int)i].Value); Refresh(); }; row.AddChild(choice);
        }
        else
        {
            var choices = new HFlowContainer { Name = "Control_" + key, SizeFlagsHorizontal = SizeFlags.ExpandFill }; choices.AddThemeConstantOverride("h_separation", 2); choices.AddThemeConstantOverride("v_separation", 2); row.AddChild(choices);
            foreach (var option in spec.Options)
            {
                var button = StyledButton(option.Label, option.Value == _settings.Get(key)); button.Disabled = disabled;
                button.Pressed += () => { _settings.Set(key, option.Value); Refresh(); }; choices.AddChild(button);
            }
        }
        if (disabled) outer.Modulate = new Color(1, 1, 1, .55f);
        group.AddChild(new HSeparator());
    }
    private void AddProfiles()
    {
        var box = new PanelContainer(); box.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Ice, .08f), UiTheme.Radius, 16, 14, new Color(Ice, .25f), 1)); _rows.AddChild(box);
        var body = new VBoxContainer(); body.AddThemeConstantOverride("separation", 6); box.AddChild(body);
        var title = TextLabel("Быстрая настройка графики", 15, Text); if (UiTheme.Semibold != null) title.AddThemeFontOverride("font", UiTheme.Semibold); body.AddChild(title);
        body.AddChild(TextLabel("Одним нажатием выставляет 3D, шоу и повторы под ваше устройство.", 12, Muted));
        var buttons = new HFlowContainer(); buttons.AddThemeConstantOverride("h_separation", 8); buttons.AddThemeConstantOverride("v_separation", 8); body.AddChild(buttons);
        foreach (var profile in new[] { ("Максимум", "high", true), ("Баланс", "auto", true), ("Экономия", "standard", false) })
        {
            var b = StyledButton(profile.Item1); buttons.AddChild(b);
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
        _tabs.GetChildren().OfType<Control>().All(tab=>tab.Position.X>=0 && tab.Position.X+tab.Size.X<=_tabs.Size.X+1 && tab.Position.Y+tab.Size.Y<=_tabs.Size.Y+1);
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
        store.Set("showFps", "true"); store.Set("playDifficulty", "star"); store.Set("touchLefty", "true"); store.Set("touchShiftX", "42");
        var loaded = new PreviewSettingsStore(testPath, false);
        if (loaded.Get("showFps") != "true" || loaded.Get("playDifficulty") != "star" || loaded.Get("touchLefty") != "true" || loaded.Get("touchShiftX") != "42") throw new Exception("Settings persistence failed");
        loaded.Reset(); if (loaded.Get("showFps") != "false") throw new Exception("Settings reset failed");
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(testPath));
    }
}
