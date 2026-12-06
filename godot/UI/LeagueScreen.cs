using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Early UI-only port of Startup/TeamSelect and QuickPlay/ClubPicker.</summary>
public partial class LeagueScreen : Control
{
    public enum ScreenKind { Career, Friendly, Shootout }
    private readonly ScreenKind _kind;
    private List<LeagueCatalog.Team> _teams = new();
    private LeagueCatalog.Team? _mine, _opponent;
    private bool _opponentTab, _away, _spectator;
    private string _query = "", _conference = "", _sort = "conf";
    private ScrollContainer _scroll = null!;
    private GridContainer _grid = null!;
    private VBoxContainer _selection = null!, _details = null!;
    private Label _hint = null!;
    public event Action? Closed;
    public LeagueScreen(ScreenKind kind) { _kind = kind; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bg = Background(); AddChild(bg); bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _scroll = new ScrollContainer { Name = "PageScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }; AddChild(_scroll);
        var content = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; content.AddThemeConstantOverride("separation", 12); _scroll.AddChild(content);
        var header = new HBoxContainer(); content.AddChild(header);
        var back = Button("← Меню"); back.Name = "Back"; back.Pressed += () => Closed?.Invoke(); header.AddChild(back);
        var head = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; header.AddChild(head);
        head.AddChild(Label(_kind == ScreenKind.Career ? "HOCKEY SIMULATOR MANAGER · КАРЬЕРА" : "ВНЕ КАРЬЕРЫ · БЕЗ СОХРАНЕНИЯ", 11, Ice, true));
        head.AddChild(Label(_kind == ScreenKind.Career ? "КАРЬЕРА" : _kind == ScreenKind.Shootout ? "СЕРИЯ БУЛЛИТОВ" : "ТОВАРИЩЕСКИЙ МАТЧ", 27, Text, true));
        var fullscreen = Button("⛶"); fullscreen.TooltipText = "Во весь экран"; fullscreen.Pressed += () => {
            var full = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
            DisplayServer.WindowSetMode(full ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
        }; header.AddChild(fullscreen);
        content.AddChild(Label("ПРОТОТИП GODOT: выбор клубов доступен, сама игра пока не перенесена", 12, Ice));
        try { _teams = LeagueCatalog.Load(); }
        catch (Exception e) { content.AddChild(Label("Не удалось загрузить встроенную лигу: " + e.Message, 14, Accent)); back.GrabFocus(); LayoutPage(); return; }
        if (_kind == ScreenKind.Career) BuildCareer(content); else BuildQuick(content);
        Resized += LayoutPage; LayoutPage(); back.GrabFocus();
        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1.0, .25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }
    private void LayoutPage()
    {
        if (_scroll == null) return;
        float margin = Size.X >= 640 ? 16 : 12;
        float width = Math.Max(1, Math.Min(1024, Size.X - margin * 2));
        _scroll.Position = new Vector2((Size.X - width) / 2, 16); _scroll.Size = new Vector2(width, Math.Max(1, Size.Y - 32));
        if (_grid != null) _grid.Columns = width >= 640 ? 3 : 2;
    }
    private void BuildCareer(VBoxContainer content)
    {
        var saves = PanelBox(content, "Продолжить карьеру");
        saves.AddChild(Label("Сохранения ещё не перенесены. Оригинальные сохранения не открываются и не изменяются.", 13, Muted));
        content.AddChild(Label("НОВАЯ КАРЬЕРА", 22, Text, true));
        content.AddChild(Label("Выберите мод и клуб — новая карьера займёт отдельный слот и не затронет существующие сохранения.", 13, Muted));
        var mod = PanelBox(content, "Моды");
        mod.AddChild(Label("ХЛ — Хоккейная Лига 2026/27 · ClubGames · 1.0", 14));
        mod.AddChild(Label("Стандартная лига: 24 вымышленных клуба в двух конференциях.", 12, Muted));
        mod.AddChild(Label("Пользовательские моды и импорт ростеров пока не перенесены.", 12, Ice));
        content.AddChild(Label("Лига «ХЛ» · фарм-лига «ВЛ» · сезон 2026/27 · 24 команды · 648 игроков", 12, Muted));
        var tools = new HFlowContainer(); content.AddChild(tools);
        var search = new LineEdit { Name = "TeamSearch", PlaceholderText = "Клуб или город", ClearButtonEnabled = true, CustomMinimumSize = new Vector2(190, 32), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        search.TextChanged += text => { _query = text.Trim(); RefreshGrid(); }; tools.AddChild(search);
        var conf = new OptionButton { Name = "Conference" }; conf.AddItem("Все"); conf.AddItem("Запад"); conf.AddItem("Восток");
        conf.ItemSelected += i => { _conference = i == 1 ? "Запад" : i == 2 ? "Восток" : ""; RefreshGrid(); }; tools.AddChild(conf);
        var sort = new OptionButton { Name = "Sort" }; foreach (var text in new[] { "По конференциям", "По силе", "А–Я", "По бюджету" }) sort.AddItem(text);
        sort.ItemSelected += i => { _sort = new[] { "conf", "strength", "name", "budget" }[(int)i]; RefreshGrid(); }; tools.AddChild(sort);
        var list = PanelBox(content, "Выберите клуб"); BuildGrid(list);
        _details = PanelBox(content, "Клуб");
        _hint = Label("Выберите клуб, которым будете управлять", 12, Muted); content.AddChild(_hint);
        var start = Button("Начать карьеру"); start.Name = "StartCareer"; start.Disabled = true; content.AddChild(start);
        RefreshGrid(); RefreshSelection();
    }
    private void BuildQuick(VBoxContainer content)
    {
        content.AddChild(Label(_kind == ScreenKind.Shootout
            ? "Вы бьёте за свой клуб — один на один с вратарём, от центральной линии. Вратари и бьющие соперника — за компьютером. По три броска, при равенстве — по одному до первого промаха."
            : "Целый матч между любыми двумя клубами из установленных модов — вы управляете хоккеистом своей команды. Результат никуда не записывается.", 13, Muted));
        if (_kind == ScreenKind.Friendly)
        {
            content.AddChild(Label("Кто играет", 12, Muted)); var modes = new HBoxContainer(); content.AddChild(modes);
            var player = Button("Игрок против бота", true); var bots = Button("Боты против ботов"); modes.AddChild(player); modes.AddChild(bots);
            player.Pressed += () => { _spectator = false; player.AddThemeStyleboxOverride("normal", Box(new Color(Ice.R, Ice.G, Ice.B, .15f), Ice)); bots.AddThemeStyleboxOverride("normal", Box(Panel2, Line)); RefreshSelection(); };
            bots.Pressed += () => { _spectator = true; bots.AddThemeStyleboxOverride("normal", Box(new Color(Ice.R, Ice.G, Ice.B, .15f), Ice)); player.AddThemeStyleboxOverride("normal", Box(Panel2, Line)); RefreshSelection(); };
        }
        _selection = new VBoxContainer(); content.AddChild(_selection);
        var picker = PanelBox(content, "Выберите клуб · ХЛ — Хоккейная Лига 2026/27");
        picker.AddChild(Label("Доступна только встроенная лига; другие моды пока не перенесены.", 12, Muted));
        BuildGrid(picker);
        var sides = new HBoxContainer(); content.AddChild(sides);
        var home = Button(_kind == ScreenKind.Shootout ? "Вы бьёте первыми" : "Вы дома", true);
        var away = Button(_kind == ScreenKind.Shootout ? "Первым бьёт соперник" : "Вы в гостях");
        home.SizeFlagsHorizontal = SizeFlags.ExpandFill; away.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        home.Pressed += () => { _away = false; home.AddThemeStyleboxOverride("normal", Box(new Color(Ice.R, Ice.G, Ice.B, .15f), Ice)); away.AddThemeStyleboxOverride("normal", Box(Panel2, Line)); RefreshSelection(); };
        away.Pressed += () => { _away = true; away.AddThemeStyleboxOverride("normal", Box(new Color(Ice.R, Ice.G, Ice.B, .15f), Ice)); home.AddThemeStyleboxOverride("normal", Box(Panel2, Line)); RefreshSelection(); };
        sides.AddChild(home); sides.AddChild(away);
        _hint = Label("Выберите свой клуб", 12, Muted); content.AddChild(_hint);
        var start = Button(_kind == ScreenKind.Shootout ? "На лёд — к буллитам" : "На лёд"); start.Name = "StartMatch"; start.Disabled = true; content.AddChild(start);
        content.AddChild(Label("Матч, выбор формы и порядок бросающих пока не перенесены.", 12, Ice));
        RefreshGrid(); RefreshSelection();
    }
    private void BuildGrid(VBoxContainer parent)
    {
        _grid = new GridContainer { Name = "TeamGrid", Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _grid.AddThemeConstantOverride("h_separation", 6); _grid.AddThemeConstantOverride("v_separation", 6); parent.AddChild(_grid);
    }
    private void RefreshGrid()
    {
        foreach (Node child in _grid.GetChildren()) { _grid.RemoveChild(child); child.QueueFree(); }
        var teams = _teams.Where(t => (_conference.Length == 0 || t.Conference == _conference) && (_query.Length == 0 || $"{t.Name} {t.City} {t.Short}".Contains(_query, StringComparison.OrdinalIgnoreCase)));
        teams = _sort switch { "strength" => teams.OrderByDescending(t => t.Strength), "name" => teams.OrderBy(t => t.Name, StringComparer.Create(CultureInfo.GetCultureInfo("ru-RU"), false)), "budget" => teams.OrderByDescending(t => t.Budget), _ when _kind == ScreenKind.Career => teams.OrderBy(t => t.Conference == "Запад" ? 0 : 1), _ => teams.OrderBy(t => t.Name, StringComparer.Create(CultureInfo.GetCultureInfo("ru-RU"), false)) };
        foreach (var team in teams)
        {
            bool selected = (_kind == ScreenKind.Career || !_opponentTab ? _mine : _opponent)?.Id == team.Id;
            var tile = Button("", selected); tile.Name = "Team_" + team.Id; tile.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; tile.AddChild(row); row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            var logo = Logo(team, 28); row.AddChild(logo);
            var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore }; row.AddChild(info);
            var name = Label(team.Short, 13); name.ClipText = true; name.AutowrapMode = TextServer.AutowrapMode.Off; info.AddChild(name);
            var city = Label(team.City, 10, Muted); city.ClipText = true; city.AutowrapMode = TextServer.AutowrapMode.Off; info.AddChild(city);
            var strength = Label(team.Strength.ToString(), 11, Muted); strength.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; row.AddChild(strength);
            tile.CustomMinimumSize = new Vector2(0, 50);
            tile.Pressed += () => { if (_kind == ScreenKind.Career || !_opponentTab) { _mine = team; if (_kind != ScreenKind.Career && _opponent == null) _opponentTab = true; } else _opponent = team; RefreshGrid(); RefreshSelection(); };
            _grid.AddChild(tile);
        }
    }
    private void RefreshSelection()
    {
        if (_kind == ScreenKind.Career)
        {
            foreach (Node child in _details.GetChildren()) { _details.RemoveChild(child); child.QueueFree(); }
            if (_mine == null) { _details.AddChild(Label("Выберите клуб — здесь появится его состав.", 13, Muted)); return; }
            var heading = new HBoxContainer(); _details.AddChild(heading); heading.AddChild(Logo(_mine, 56));
            var texts = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; heading.AddChild(texts);
            texts.AddChild(Label(_mine.Name.ToUpperInvariant(), 21, Text, true)); texts.AddChild(Label($"{_mine.City} · {_mine.Conference} · {_mine.Division}", 12, Muted));
            texts.AddChild(Label($"Сила {_mine.Strength} · бюджет {_mine.Budget / 1_000_000:N0} млн ₽ · игроков {_mine.Players.Count}", 12, Ice));
            _details.AddChild(Label("СОСТАВ · ЛИДЕРЫ", 15, Text, true));
            foreach (var player in _mine.Players.OrderByDescending(p => p.Overall).Take(10))
                _details.AddChild(Label($"#{player.Number}   {player.Name}    {player.Position}    {player.Overall}", 12));
            _hint.Text = $"Выбран клуб «{_mine.Name}» · запуск карьеры пока недоступен"; return;
        }
        foreach (Node child in _selection.GetChildren()) { _selection.RemoveChild(child); child.QueueFree(); }
        var cards = new HBoxContainer(); _selection.AddChild(cards);
        AddCard(cards, _spectator ? "Команда 1" : "Ваш клуб", _mine, !_opponentTab, _away ? "в гостях" : "дома", () => { _opponentTab = false; RefreshSelection(); RefreshGrid(); });
        AddCard(cards, _spectator ? "Команда 2" : "Соперник", _opponent, _opponentTab, _away ? "дома" : "в гостях", () => { _opponentTab = true; RefreshSelection(); RefreshGrid(); });
        _hint.Text = _mine == null ? "Выберите свой клуб" : _opponent == null ? "Выберите соперника" : "Клубы выбраны · игровой матч пока не перенесён";
    }
    private void AddCard(HBoxContainer parent, string title, LeagueCatalog.Team? team, bool active, string side, Action onPress)
    {
        var b = Button("", active); b.CustomMinimumSize = new Vector2(0, 125); b.SizeFlagsHorizontal = SizeFlags.ExpandFill; b.Pressed += () => onPress(); parent.AddChild(b);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; b.AddChild(box); box.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        box.AddChild(Label(title.ToUpperInvariant() + " · " + side, 11, active ? Ice : Muted));
        if (team == null) box.AddChild(Label("Выберите клуб ниже", 13, Muted));
        else { box.AddChild(Logo(team, 56)); box.AddChild(Label(team.Name, 18, Text, true)); box.AddChild(Label($"ХЛ · сила {team.Strength}", 11, Muted)); }
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        Closed?.Invoke(); GetViewport().SetInputAsHandled();
    }
    internal void Smoke()
    {
        if (_teams.Count != 24 || _teams.Sum(t => t.Players.Count) != 648 || _teams[0].Id != "vyuga") throw new Exception("Built-in league is missing or incorrect");
        foreach (var club in _teams)
            if (GD.Load<Texture2D>(LeagueCatalog.Base + club.Logo) == null) throw new Exception("Club logo missing: " + club.Id);
        var startName = _kind == ScreenKind.Career ? "StartCareer" : "StartMatch";
        if (FindChild(startName, true, false) is not Button start || !start.Disabled) throw new Exception("Unported start must be disabled");
        var team = _grid.FindChild("Team_vyuga", true, false) as Button;
        if (team == null) throw new Exception("Team tile missing"); team.EmitSignal(Godot.Button.SignalName.Pressed);
        if (_mine?.Id != "vyuga") throw new Exception("Team selection failed");
        if (_kind == ScreenKind.Career)
        {
            var search = FindChild("TeamSearch", true, false) as LineEdit;
            if (search == null) throw new Exception("Search missing"); search.Text = "не найдено"; _query = search.Text; RefreshGrid();
            if (_grid.GetChildCount() != 0) throw new Exception("Team search failed");
        }
        else
        {
            var other = _grid.FindChild("Team_vyuga", true, false) as Button;
            if (other == null || !_opponentTab) throw new Exception("Opponent selection failed"); other.EmitSignal(Godot.Button.SignalName.Pressed);
            if (_opponent?.Id != "vyuga") throw new Exception("Opponent selection failed");
        }
    }
    internal bool LayoutIsVisible() => _scroll.Position.X >= 0 && _scroll.Size.X > 0 && _scroll.Size.Y > 0 && _scroll.Position.X + _scroll.Size.X <= Size.X + 1;
}
