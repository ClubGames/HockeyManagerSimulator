using System;
using Godot;

namespace HockeyManagerSimulator.UI;

// Navigation/search scaffold only: no settings are changed or persisted yet.
public partial class SettingsPreview : Control
{
    private static readonly string[] Tabs = { "Матч", "Игра за хоккеиста", "Управление", "Повторы и видео", "Звук", "Прочее" };
    private static readonly string[] Ids = { "match", "play", "controls", "replays", "sound", "other" };
    private readonly Color _line = Color.FromHtml("#24354f"), _muted = Color.FromHtml("#93a4bc"), _ice = Color.FromHtml("#8fd8f0");
    private LineEdit _search = null!;
    private HBoxContainer _tabs = null!;
    private VBoxContainer _rows = null!;
    private string _tab = "match";
    private string _query = "";
    public event Action? Closed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var backdrop = new ColorRect { Color = new Color(0, 0, 0, .72f) }; AddChild(backdrop); backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer(); AddChild(center); center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(300, 250), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        var box = new StyleBoxFlat { BgColor = Color.FromHtml("#121d2e"), BorderColor = _line, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 12, ContentMarginBottom = 12 };
        box.SetBorderWidthAll(1); box.SetCornerRadiusAll(6); panel.AddThemeStyleboxOverride("panel", box);
        center.AddChild(panel);
        void ResizePanel() { panel.CustomMinimumSize = new Vector2(Math.Max(260, Math.Min(800, Size.X - 32)), Math.Max(220, Math.Min(700, Size.Y - 32))); }
        Resized += ResizePanel; ResizePanel();
        var content = new VBoxContainer(); panel.AddChild(content);
        var title = new Label { Text = "НАСТРОЙКИ" }; title.AddThemeFontSizeOverride("font_size", 20); content.AddChild(title);
        var warning = new Label { Text = "ПРОТОТИП: настройки пока не действуют и не сохраняются", AutowrapMode = TextServer.AutowrapMode.WordSmart }; warning.AddThemeColorOverride("font_color", _ice); content.AddChild(warning);
        _search = new LineEdit { PlaceholderText = "Поиск настройки: звук, камера, повтор…", ClearButtonEnabled = true }; content.AddChild(_search);
        _search.TextChanged += text => { _query = text.Trim(); Refresh(); };
        var tabScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Auto, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        content.AddChild(tabScroll); _tabs = new HBoxContainer(); tabScroll.AddChild(_tabs);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int index = i; var button = new Button { Text = Tabs[i], Name = "Tab" + Ids[i] };
            button.Pressed += () => { _tab = Ids[index]; _query = ""; _search.Text = ""; Refresh(); }; _tabs.AddChild(button);
        }
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        content.AddChild(scroll); _rows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; scroll.AddChild(_rows);
        var close = new Button { Text = "Готово", Name = "Close", SizeFlagsHorizontal = SizeFlags.ShrinkEnd }; close.Pressed += () => Closed?.Invoke(); content.AddChild(close);
        Refresh();
    }
    private void Refresh()
    {
        foreach (Node child in _rows.GetChildren()) { _rows.RemoveChild(child); child.QueueFree(); }
        for (int i = 0; i < _tabs.GetChildCount(); i++)
            if (_tabs.GetChild(i) is Button button) button.Modulate = _query.Length == 0 && Ids[i] == _tab ? _ice : Colors.White;
        string section = ""; int count = 0;
        foreach (var row in SettingsRows.All)
        {
            if (_query.Length == 0 ? row.Tab != _tab : !($"{row.Section} {row.Label} {row.Hint}".Contains(_query, StringComparison.OrdinalIgnoreCase))) continue;
            if (section != row.Section)
            {
                section = row.Section; var heading = new Label { Text = section.ToUpperInvariant() }; heading.AddThemeFontSizeOverride("font_size", 17); _rows.AddChild(heading);
            }
            var line = new Label { Text = row.Label + "  ·  недоступно", AutowrapMode = TextServer.AutowrapMode.WordSmart }; line.AddThemeFontSizeOverride("font_size", 14); _rows.AddChild(line);
            if (row.Hint.Length > 0) { var hint = new Label { Text = row.Hint, AutowrapMode = TextServer.AutowrapMode.WordSmart }; hint.AddThemeFontSizeOverride("font_size", 12); hint.AddThemeColorOverride("font_color", _muted); _rows.AddChild(hint); }
            var divider = new HSeparator(); _rows.AddChild(divider); count++;
        }
        if ((_tab == "controls" && _query.Length == 0) || (_query.Length > 0 && "управление клавиатура геймпад сенсорный экран".Contains(_query, StringComparison.OrdinalIgnoreCase)))
        { _rows.AddChild(new Label { Text = "Управление и переназначение клавиш ещё не перенесены.", AutowrapMode = TextServer.AutowrapMode.WordSmart }); count++; }
        if (count == 0) _rows.AddChild(new Label { Text = "Ничего не найдено" });
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        if (_query.Length > 0) { _search.Text = ""; _query = ""; Refresh(); }
        else Closed?.Invoke();
        GetViewport().SetInputAsHandled();
    }
    internal void Smoke()
    {
        if (_rows.GetChildCount() < 2) throw new Exception("Settings rows missing");
        _search.Text = "музыка"; _query = _search.Text; Refresh();
        if (_rows.GetChildCount() < 2) throw new Exception("Settings search failed");
        ((Button)_tabs.GetChild(2)).EmitSignal(Button.SignalName.Pressed);
        if (_tab != "controls" || _query != "") throw new Exception("Settings tabs failed");
    }
}
