using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

// Read-only subset of Schedule: monthly calendar and filtered game list.
internal partial class LegacySchedulePanel : VBoxContainer
{
    private sealed record Game(int Day, int? Id, string Home, string Away, string Kind, bool Played, int? HomeScore, int? AwayScore, bool Ot, bool So, JsonElement Result, JsonElement Replays, JsonElement ShootoutReplays, bool RinkRecorded = false);
    private readonly JsonElement _players, _teams;
    private readonly List<List<Game>> _days = new();
    private readonly Dictionary<string, string> _names = new(), _short = new();
    private readonly Dictionary<string, (string? Primary, string? Secondary)> _colors = new();
    private RinkPainter.Kit[] Kits(Game g)
    {
        RinkPainter.Kit Kit(string id, int side) => _colors.TryGetValue(id, out var c) ? RinkPainter.ClubKit(c.Primary, c.Secondary, side) : side == 0 ? RinkPainter.DefaultHome : RinkPainter.DefaultAway;
        return new[] { Kit(g.Home, 0), Kit(g.Away, 1) };
    }
    private string? ShirtNumber(string id) => _players.ValueKind == JsonValueKind.Object && _players.TryGetProperty(id, out var p) && p.ValueKind == JsonValueKind.Object && p.TryGetProperty("number", out var n) && n.ValueKind == JsonValueKind.Number ? n.GetRawText() : null;
    private readonly List<DateTime> _months = new();
    private readonly string _userId, _league;
    /// <summary>TeamInfo.tsx TeamLink: a club name in the game box asks for the club card.</summary>
    internal event Action<string>? TeamRequested;
    internal event Action<CareerSurfaceWindow>? SurfaceRequested;
    private readonly Dictionary<long, CareerSurfaceWindow> _reportWindows = new();
    private readonly bool _generated;
    private readonly int _today, _regular, _year, _firstMatch;
    private readonly string _phase;
    private readonly LegacySeasonDates _dates;
    private int _month, _selected, _listPage;
    private string _view = "grid", _filter = "all";
    private VBoxContainer _body = null!;
    internal LegacySchedulePanel(JsonElement state, bool generated = false)
    {
        _generated = generated; _players=Member(state,"players"); _teams = Member(state, "teams");
        _userId = GetText(state, "userTeamId", ""); _league = GetText(Member(state, "league"), "name", "ХЛ"); _today = Math.Max(0, Int(state, "day") ?? 0);
        string season = GetText(Member(state, "league"), "season", "2025/26");
        _year = season.Length >= 4 && int.TryParse(season[..4], out int year) && year >= 1 && year <= 9900 ? year : 2025;
        var teams = Member(state, "teams");
        if (teams.ValueKind == JsonValueKind.Object) foreach (var entry in teams.EnumerateObject())
        { _names[entry.Name] = GetText(entry.Value, "name", entry.Name); _short[entry.Name] = GetText(entry.Value, "short", _names[entry.Name]);
          string primary = GetText(entry.Value, "primaryColor", ""), secondary = GetText(entry.Value, "secondaryColor", ""); _colors[entry.Name] = (primary.Length > 0 ? primary : null, secondary.Length > 0 ? secondary : null); }
        var schedule = Member(state, "schedule");
        int firstPlayoff = -1;
        if (schedule.ValueKind == JsonValueKind.Array)
        {
            foreach (var day in schedule.EnumerateArray())
            {
                if (_days.Count >= 5000) break;
                var games = new List<Game>();
                if (day.ValueKind == JsonValueKind.Array) foreach (var game in day.EnumerateArray())
                {
                    if (game.ValueKind != JsonValueKind.Object || games.Count >= 500) continue;
                    var result = Member(game, "result"); string kind = GetText(game, "kind", "regular");
                    if (kind == "playoff" && firstPlayoff < 0) firstPlayoff = _days.Count;
                    games.Add(new Game(_days.Count, Int(game,"id"), GetText(game, "home", ""), GetText(game, "away", ""), kind, Bool(game, "played"), Int(result, "homeScore"), Int(result, "awayScore"), Bool(result, "ot"), Bool(result, "so"),result,Member(game,"godotGoalReplays"),Member(game,"godotShootoutReplays"),GetText(game,"godotGoalReplaySource","")=="rink"));
                }
                _days.Add(games);
            }
        }
        _regular = firstPlayoff < 0 ? _days.Count : firstPlayoff;
        _phase = GetText(state, "phase", "season"); _firstMatch = Math.Max(0, _days.FindIndex(d => d.Count > 0));
        _dates = new LegacySeasonDates(state, _regular, _days.Count);
        for (int day = 0; day < _days.Count; day++)
        {
            var d = Date(day); var m = new DateTime(d.Year, d.Month, 1);
            if (_months.Count == 0 || _months[^1] != m) _months.Add(m);
        }
        _selected = Math.Min(_today, Math.Max(0, _days.Count - 1));
        if (_days.Count > 0) { var d = Date(_selected); _month = Math.Max(0, _months.FindIndex(m => m.Year == d.Year && m.Month == d.Month)); }
    }
    private DateTime Date(int day) => SeasonDate(day, _regular, _year);
    internal static DateTime SeasonDate(int day, int regular, int year)
    {
        // schedule.ts seasonDateObj: playoffs advance every two days.
        int count = Math.Max(1, regular), safe = Math.Max(0, day);
        int offset = safe < count ? safe : count + 1 + (safe - count) * 2;
        return new DateTime(year, 9, 1).AddDays(offset);
    }
    private string DateText(int day) => Date(day).ToString("d MMMM, ddd", CultureInfo.GetCultureInfo("ru-RU"));
    private string NameOf(string id) => _names.TryGetValue(id, out var s) ? s : id.Length > 0 ? id : "—";
    private string ShortOf(string id) => _short.TryGetValue(id, out var s) ? s : NameOf(id);
    private bool IsMine(Game g) => g.Home == _userId || g.Away == _userId;
    private string Score(Game g) => g.HomeScore.HasValue && g.AwayScore.HasValue ? $"{g.AwayScore}:{g.HomeScore}{(g.So ? " Б" : g.Ot ? " ОТ" : "")}" : g.Played ? "счёт недоступен" : "VS";
    public override void _Ready()
    {
        Name = "ScheduleView"; SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 10);
        AddChild(Label("КАЛЕНДАРЬ", 20, Text, true));
        AddChild(Label(_generated ? "Предварительный календарь · только просмотр (создайте карьеру, чтобы играть матчи)." : "Календарь и сохранённые результаты. Протокол содержит только данные, оставшиеся в слоте.", 12, Ice));
        _body = new VBoxContainer { Name = "CalendarBody", SizeFlagsHorizontal = SizeFlags.ExpandFill }; AddChild(_body); Refresh();
    }
    private void Refresh()
    {
        CloseReportWindows();
        foreach (Node child in _body.GetChildren()) { _body.RemoveChild(child); child.QueueFree(); }
        if (_days.Count == 0) { _body.AddChild(Label("В сохранении нет календаря", 13, Muted)); return; }
        DrawWindows(); DrawEvents();
        var views = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill }; views.AddThemeConstantOverride("h_separation", 2); _body.AddChild(views);
        foreach (var (id, text) in new[] { ("grid", "Календарь (Пн–Вс)"), ("list", "Список матчей") })
        {
            bool on = _view == id;
            var b = Button(text, on); b.Name = "CalendarView_" + id; b.SizeFlagsHorizontal = SizeFlags.ExpandFill; b.ClipText = true; b.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            var n = UiTheme.Flat(on ? new Color(Ice, .14f) : new Color(0, 0, 0, 0), 0, 10, 7, on ? Ice : new Color(1, 1, 1, .10f), 0); n.BorderWidthBottom = on ? 3 : 1;
            var h = UiTheme.Flat(on ? new Color(Ice, .20f) : new Color(1, 1, 1, .05f), 0, 10, 7, on ? Ice : new Color(1, 1, 1, .25f), 0); h.BorderWidthBottom = on ? 3 : 2;
            b.AddThemeStyleboxOverride("normal", n); b.AddThemeStyleboxOverride("hover", h); b.AddThemeStyleboxOverride("pressed", h);
            foreach (string k in new[] { "font_color", "font_hover_color", "font_focus_color" }) b.AddThemeColorOverride(k, on ? Colors.White : k == "font_hover_color" ? Colors.White : Muted);
            views.AddChild(b);
            b.Pressed += () => { _view = id; _listPage = 0; Refresh(); };
        }
        int shown = Math.Min(_today, Math.Max(0, _days.Count - 1));
        var todayLine = Label($"Сегодня: {DateText(shown)} · день {Math.Min(_today + 1, _days.Count)}/{_days.Count}", 12, Muted); todayLine.Name = "CalendarToday"; _body.AddChild(todayLine);
        if (_view == "grid") DrawMonth(); else DrawList();
    }
    private void DrawMonth()
    {
        // Schedule.tsx: the months as chips (the active one red, the current one outlined), then a compact Mon–Sun month
        var chips = new HFlowContainer { Name = "CalendarMonths" }; chips.AddThemeConstantOverride("h_separation", 5); chips.AddThemeConstantOverride("v_separation", 5); _body.AddChild(chips);
        var ru = CultureInfo.GetCultureInfo("ru-RU"); var todayDate = Date(Math.Min(_today, Math.Max(0, _days.Count - 1)));
        for (int i = 0; i < _months.Count; i++)
        {
            int at = i; var m = _months[i]; bool active = i == _month, current = m.Year == todayDate.Year && m.Month == todayDate.Month;
            var chip = new Button { Name = "CalendarMonth_" + i, Text = ru.DateTimeFormat.GetMonthName(m.Month).ToUpperInvariant(), FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(0, 28), TooltipText = m.ToString("MMMM yyyy", ru) };
            chip.AddThemeFontSizeOverride("font_size", 11); if (UiTheme.Semibold != null) chip.AddThemeFontOverride("font", UiTheme.Semibold);
            var fill = active ? Accent : current ? Panel2 : new Color(Bg, .6f); var edge = active ? Accent : current ? new Color(Accent, .4f) : new Color(0, 0, 0, 0);
            foreach (string look in new[] { "normal", "hover", "pressed", "focus" }) chip.AddThemeStyleboxOverride(look, UiTheme.Flat(look == "hover" && !active ? Panel2 : fill, 4, 9, 3, look == "focus" ? Ice : edge, 1));
            foreach (string k in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) chip.AddThemeColorOverride(k, active ? Colors.White : current || k == "font_hover_color" ? Ice : Muted);
            chip.Pressed += () => { _month = at; Refresh(); }; chips.AddChild(chip);
        }
        var nav = new HBoxContainer(); _body.AddChild(nav);
        var prev = Button("‹"); prev.Name = "CalendarPrev"; prev.Disabled = _month <= 0; nav.AddChild(prev); prev.Pressed += () => { _month--; Refresh(); };
        var title = Label(_months[_month].ToString("MMMM yyyy", ru).ToUpperInvariant(), 15, Text, true); title.HorizontalAlignment = HorizontalAlignment.Center; title.SizeFlagsHorizontal = SizeFlags.ExpandFill; title.SizeFlagsVertical = SizeFlags.ShrinkCenter; nav.AddChild(title);
        var next = Button("›"); next.Name = "CalendarNext"; next.Disabled = _month >= _months.Count - 1; nav.AddChild(next); next.Pressed += () => { _month++; Refresh(); };
        // the compact month (max-w-[30rem]): centred, the cells square
        // a plain Control: the grid's square cells must not push their width up the containers (it would never shrink back)
        var holder = new Control { Name = "CalendarGridHolder", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipContents = true }; _body.AddChild(holder);
        var grid = new GridContainer { Name = "CalendarGrid", Columns = 7 }; grid.AddThemeConstantOverride("h_separation", 4); grid.AddThemeConstantOverride("v_separation", 4); holder.AddChild(grid);
        var cells = new List<Control>(); var captions = new List<Control>();
        void Fit()
        {
            if (!GodotObject.IsInstanceValid(holder) || holder.IsQueuedForDeletion()) return;
            float avail = Math.Min(480, Math.Max(196, holder.Size.X)); float side = MathF.Floor((avail - 6 * 4) / 7);
            foreach (var c in cells) if (GodotObject.IsInstanceValid(c) && !c.IsQueuedForDeletion()) c.CustomMinimumSize = new Vector2(side, c.Name.ToString().StartsWith("CalendarHead", StringComparison.Ordinal) ? 0 : side);
            foreach (var c in captions) if (GodotObject.IsInstanceValid(c)) c.Visible = side >= 60;
            Place();
        }
        void Place()
        {
            if (!GodotObject.IsInstanceValid(grid) || !GodotObject.IsInstanceValid(holder)) return;
            var m = grid.GetCombinedMinimumSize(); grid.Size = m; grid.Position = new Vector2(MathF.Max(0, MathF.Floor((holder.Size.X - m.X) / 2)), 0);
            if (!Mathf.IsEqualApprox(holder.CustomMinimumSize.Y, m.Y)) holder.CustomMinimumSize = new Vector2(0, m.Y);
        }
        holder.Resized += Fit; grid.MinimumSizeChanged += Place;
        string[] weekdays = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };
        for (int i = 0; i < 7; i++)
        {
            var head = new PanelContainer { Name = "CalendarHead" + i }; head.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Bg, .6f), 4, 0, 3));
            var label = Label(weekdays[i].ToUpperInvariant(), 10, i >= 5 ? Gold : Muted, true); label.AutowrapMode = TextServer.AutowrapMode.Off; label.HorizontalAlignment = HorizontalAlignment.Center; head.AddChild(label);
            grid.AddChild(head); cells.Add(head);
        }
        var month = _months[_month]; int lead = ((int)month.DayOfWeek + 6) % 7;
        for (int i = 0; i < lead; i++)
        {
            var blank = new Panel { Name = "CalendarBlank" + i, MouseFilter = MouseFilterEnum.Ignore }; blank.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Bg, .2f), 6, 0, 0, new Color(Line, .2f), 1));
            grid.AddChild(blank); cells.Add(blank);
        }
        var dayMap = new Dictionary<int, int>();
        for (int d = 0; d < _days.Count; d++) { var dt = Date(d); if (dt.Year == month.Year && dt.Month == month.Month) dayMap[dt.Day] = d; }
        for (int dom = 1; dom <= DateTime.DaysInMonth(month.Year, month.Month); dom++)
        {
            bool exists = dayMap.TryGetValue(dom, out int index); Game? own = exists ? _days[index].FirstOrDefault(IsMine) : null;
            var date = new DateTime(month.Year, month.Month, dom); bool weekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            bool today = exists && index == _today, selected = exists && index == _selected;
            bool? won = own != null && own.HomeScore.HasValue && own.AwayScore.HasValue ? (own.Home == _userId ? own.HomeScore > own.AwayScore : own.AwayScore > own.HomeScore) : null;
            var cell = new Button { Name = exists ? "CalendarDay_" + index : "CalendarEmpty_" + dom, Disabled = !exists, FocusMode = FocusModeEnum.All, ClipContents = true };
            Color fill = today ? new Color(Accent, .12f) : selected ? new Color(Panel2, .8f) : own != null ? new Color(Panel2, .45f) : new Color(Bg, .4f);
            Color edge = today ? Accent : selected ? new Color(Ice, .6f) : own != null ? won == true ? new Color(Good, .5f) : won == false ? new Color(CareerChrome.Loss, .5f) : Line : new Color(Line, .5f);
            foreach (string look in new[] { "normal", "pressed", "disabled" }) cell.AddThemeStyleboxOverride(look, UiTheme.Flat(fill, 6, 0, 0, edge, today ? 2 : 1));
            cell.AddThemeStyleboxOverride("hover", UiTheme.Flat(fill, 6, 0, 0, new Color(Accent, .6f), 1));
            cell.AddThemeStyleboxOverride("focus", UiTheme.Flat(new Color(0, 0, 0, 0), 6, 0, 0, Ice, 2));
            if (!exists) cell.Modulate = new Color(1, 1, 1, .45f);
            Color dateTone = today ? Accent : weekend ? Gold : Ice;
            if (own != null)
            {
                bool home = own.Home == _userId; string opponent = home ? own.Away : own.Home;
                // the opponent's logo over the cell, the date in a chip, the strip: our score (green / red) or дом / выезд
                var logo = CareerChrome.TeamLogo(Member(_teams, opponent), 26); logo.MouseFilter = MouseFilterEnum.Ignore; cell.AddChild(logo);
                logo.SetAnchorsAndOffsetsPreset(LayoutPreset.Center); logo.OffsetLeft = -13; logo.OffsetRight = 13; logo.OffsetTop = -17; logo.OffsetBottom = 9;
                if (won != null) logo.Modulate = new Color(1, 1, 1, .8f);
                var chip = Label(dom.ToString(), 10, dateTone, true); chip.AutowrapMode = TextServer.AutowrapMode.Off; chip.MouseFilter = MouseFilterEnum.Ignore; chip.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(Bg, .7f), 3, 3, 0));
                cell.AddChild(chip); chip.Position = new Vector2(2, 2);
                string score = own.HomeScore.HasValue && own.AwayScore.HasValue ? home ? $"{own.HomeScore}:{own.AwayScore}" : $"{own.AwayScore}:{own.HomeScore}" : home ? "дом" : "выезд";
                var strip = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore }; strip.AddThemeStyleboxOverride("panel", UiTheme.Flat(won == true ? new Color(Good, .85f) : won == false ? new Color(CareerChrome.Loss, .85f) : new Color(Bg, .85f), 0, 2, 0));
                var sl = Label(score, 9, won != null ? Colors.White : Ice, true); sl.HorizontalAlignment = HorizontalAlignment.Center; sl.AutowrapMode = TextServer.AutowrapMode.Off; sl.ClipText = true; strip.AddChild(sl);
                cell.AddChild(strip); strip.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide); strip.OffsetTop = -14; strip.OffsetBottom = 0;
                cell.TooltipText = $"{(home ? "Дома" : "В гостях")}: {NameOf(opponent)}{(won != null ? " — " + Score(own) : "")}{(own.Played ? "\nНажмите на матч ниже, чтобы открыть статистику" : "")}";
            }
            else
            {
                var num = Label(dom.ToString(), 12, dateTone, true); num.AutowrapMode = TextServer.AutowrapMode.Off; num.MouseFilter = MouseFilterEnum.Ignore; cell.AddChild(num); num.Position = new Vector2(5, 3);
                if (today) { var dot = new Panel { MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(6, 6) }; dot.AddThemeStyleboxOverride("panel", UiTheme.Flat(Accent, 3, 0, 0)); cell.AddChild(dot); dot.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight); dot.OffsetLeft = -10; dot.OffsetRight = -4; dot.OffsetTop = 5; dot.OffsetBottom = 11; }
                if (exists && _days[index].Count > 0) cell.TooltipText = $"{_days[index].Count} м.";
            }
            if (exists) Marks(cell, index, own, captions);
            if (exists) cell.Pressed += () => { _selected = index; Refresh(); };
            grid.AddChild(cell); cells.Add(cell);
        }
        Callable.From(Fit).CallDeferred();
        AddDayGames(_selected);
    }
    private static readonly Dictionary<string, (string Label, Color Fill, Color Ink)> EventBadge = new()
    {
        ["break"] = ("Пауза", new Color(Ice, .15f), Ice), ["allstar"] = ("Звёзды", new Color(Gold, .8f), Bg), ["deadline"] = ("Дедлайн", new Color(CareerChrome.Loss, .8f), Colors.White),
        ["freeze"] = ("Мораторий", new Color(Gold, .25f), Gold), ["custom"] = ("Событие", new Color(Accent, .8f), Colors.White),
    };
    private static Color EventDot(string type) => type switch { "break" => Ice, "allstar" => Gold, "deadline" => CareerChrome.Loss, "freeze" => new Color(Gold, .6f), _ => Accent };
    private string DateOnly(int day) => Date(day).ToString("d MMMM", CultureInfo.GetCultureInfo("ru-RU"));
    /// <summary>Schedule.tsx: the league's dates as dots under the date (a phone has no room for the marks), the game's own
    /// trade milestones (deadline, the winter window's opening, the moratorium), the derby flame, the empty day's caption.</summary>
    private void Marks(Button cell, int day, Game? own, List<Control> captions)
    {
        var events = _dates.OnDay(day).Where(e => e.Type != "deadline" || e.Day == day).ToList();
        bool modDeadline = events.Any(e => e.Type == "deadline"), modFreeze = events.Any(e => e.Type == "freeze");
        bool isDeadline = day == _dates.DeadlineMark, inFreeze = _dates.Freeze is { } f && day >= f.From && day < f.To, winter = _dates.Freeze is { } g && day == g.To;
        var dots = new List<(Color Tone, string Title)>(events.Select(e => (EventDot(e.Type), e.Title)));
        if (isDeadline && !modDeadline) dots.Add((CareerChrome.Loss, "Дедлайн обменов"));
        if (winter) dots.Add((Good, "Зимнее окно обменов"));
        if (inFreeze && !isDeadline && !modFreeze) dots.Add((new Color(Gold, .6f), "Мораторий на обмены"));
        if (dots.Count > 0)
        {
            var row = new HBoxContainer { Name = "CalendarDots", MouseFilter = MouseFilterEnum.Ignore }; row.AddThemeConstantOverride("separation", 2);
            foreach (var (tone, _) in dots.Take(4)) { var dot = new Panel { CustomMinimumSize = new Vector2(5, 5), MouseFilter = MouseFilterEnum.Ignore }; dot.AddThemeStyleboxOverride("panel", UiTheme.Flat(tone, 3, 0, 0)); row.AddChild(dot); }
            cell.AddChild(row); row.Position = new Vector2(4, own != null ? 17 : 18);
            cell.TooltipText = string.Join("\n", new[] { cell.TooltipText }.Where(t => t.Length > 0).Concat(dots.Select(d => d.Title)));
        }
        if (own != null && LegacySeasonDates.Derby(Member(_teams, own.Home), Member(_teams, own.Away)) is { } derby)
        {
            var flame = new Panel { Name = "CalendarDerby", MouseFilter = MouseFilterEnum.Ignore }; flame.AddThemeStyleboxOverride("panel", UiTheme.Flat(Color.FromHtml("#ff7a1a"), 4, 0, 0, Color.FromHtml("#ffd166"), 1));
            cell.AddChild(flame); flame.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight); flame.OffsetLeft = -11; flame.OffsetRight = -3; flame.OffsetTop = 3; flame.OffsetBottom = 11;
            cell.TooltipText += "\n🔥 " + derby;
        }
        if (own == null)
        {
            var pause = events.FirstOrDefault(e => e.Type is "break" or "allstar");
            string caption = day < _regular && _days[day].Count == 0
                ? day == _dates.AllStar ? (pause?.Type == "allstar" ? pause.Title : "Матч звёзд") : day < _firstMatch ? "до старта" : pause != null ? pause.Title : "пауза КХЛ"
                : _days[day].Count > 0 ? $"{_days[day].Count} м." : "выходной клуба";
            if (!events.Any(e => e.Title == caption))
            {
                var cap = Label(caption, 8, new Color(Muted, .75f)); cap.Name = "CalendarCaption"; cap.MouseFilter = MouseFilterEnum.Ignore; cap.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                cap.ClipText = true; cap.MaxLinesVisible = 2; cell.AddChild(cap); cap.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide); cap.OffsetLeft = 4; cap.OffsetRight = -3; cap.OffsetTop = -22; cap.OffsetBottom = -2;
                cap.VerticalAlignment = VerticalAlignment.Bottom; captions.Add(cap);
            }
        }
    }
    /// <summary>Schedule.tsx «Окна обменов и трансферный регламент сезона»: a card per window, the current one green (open) or gold.</summary>
    private void DrawWindows()
    {
        var box = PanelBox(_body, "Окна обменов и трансферный регламент сезона"); if (box.GetParent() is Control card) card.Name = "CalendarTradeWindows";
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Auto, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill }; box.AddChild(scroll);
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8); scroll.AddChild(row);
        foreach (var w in _dates.Windows)
        {
            bool active = w.Status == "active";
            var c = new PanelContainer { Name = "TradeWindow_" + w.Id, CustomMinimumSize = new Vector2(205, 0) };
            var fill = active ? new Color(w.Open ? Good : Gold, .1f) : new Color(Bg, .45f); var edge = active ? new Color(w.Open ? Good : Gold, .6f) : new Color(Line, .7f);
            c.AddThemeStyleboxOverride("panel", UiTheme.Flat(fill, 8, 10, 8, edge, 1)); if (!active) c.Modulate = new Color(1, 1, 1, .8f); row.AddChild(c);
            var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 3); c.AddChild(v);
            var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 4); v.AddChild(head);
            var title = Label(w.Title.ToUpperInvariant(), 11, Text, true); title.AutowrapMode = TextServer.AutowrapMode.Off; title.ClipText = true; title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; title.SizeFlagsHorizontal = SizeFlags.ExpandFill; head.AddChild(title);
            head.AddChild(Chip(w.Open ? "Открыто" : "Закрыто", w.Open ? Good : CareerChrome.Loss, 9));
            v.AddChild(Label(w.Id == "offseason" ? "Май – Август" : $"{DateOnly(w.StartDay)} — {DateOnly(w.EndDay)}", 11, Ice));
            var note = Label(w.Note, 10, Muted); note.CustomMinimumSize = new Vector2(185, 0); v.AddChild(note);
        }
    }
    /// <summary>Schedule.tsx «Календарь КХЛ: даты сезона» (a mod's calendar): a button per date opens its day in the month.</summary>
    private void DrawEvents()
    {
        var shown = _dates.Events?.Where(e => e.From < _regular).ToList();
        if (shown == null || shown.Count == 0) return;
        var box = PanelBox(_body, $"Календарь {_league}: даты сезона"); if (box.GetParent() is Control card) card.Name = "CalendarSeasonEvents";
        // one row that scrolls sideways on a phone (overflow-x-auto), as the windows strip
        var strip = new ScrollContainer { Name = "CalendarEventsStrip", HorizontalScrollMode = ScrollContainer.ScrollMode.Auto, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill }; box.AddChild(strip);
        var flow = new HBoxContainer(); flow.AddThemeConstantOverride("separation", 6); strip.AddChild(flow);
        foreach (var e in shown)
        {
            string status = _phase != "season" || _today > e.To ? "past" : _today >= e.From ? "active" : "upcoming";
            string when = e.Type == "allstar" || e.From == e.To ? DateOnly(e.Day) : $"{DateOnly(e.From)} — {DateOnly(Math.Min(e.To, _regular - 1))}";
            var b = new Button { Name = "CalendarEvent_" + e.Index, TooltipText = e.Note ?? e.Title, CustomMinimumSize = new Vector2(170, 46), FocusMode = FocusModeEnum.All };
            var fill = status == "active" ? new Color(Accent, .1f) : status == "past" ? new Color(Bg, .4f) : new Color(Panel2, .5f);
            var edge = status == "active" ? new Color(Accent, .6f) : status == "past" ? new Color(Line, .5f) : Line;
            foreach (string look in new[] { "normal", "pressed" }) b.AddThemeStyleboxOverride(look, UiTheme.Flat(fill, 8, 8, 5, edge, 1));
            b.AddThemeStyleboxOverride("hover", UiTheme.Flat(fill, 8, 8, 5, new Color(Accent, .6f), 1)); b.AddThemeStyleboxOverride("focus", UiTheme.Flat(new Color(0, 0, 0, 0), 8, 8, 5, Ice, 2));
            if (status == "past") b.Modulate = new Color(1, 1, 1, .6f);
            var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; v.AddThemeConstantOverride("separation", 2); b.AddChild(v); v.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); v.OffsetLeft = 8; v.OffsetTop = 5; v.OffsetRight = -8; v.OffsetBottom = -5;
            var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; head.AddThemeConstantOverride("separation", 5); v.AddChild(head);
            var badge = EventBadge.TryGetValue(e.Type, out var eb) ? eb : EventBadge["custom"];
            var tag = Label(badge.Label.ToUpperInvariant(), 9, badge.Ink, true); tag.AutowrapMode = TextServer.AutowrapMode.Off; tag.MouseFilter = MouseFilterEnum.Ignore; tag.AddThemeStyleboxOverride("normal", UiTheme.Flat(badge.Fill, 3, 4, 1)); head.AddChild(tag);
            var title = Label(e.Title, 12, Ice, true); title.AutowrapMode = TextServer.AutowrapMode.Off; title.ClipText = true; title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; title.SizeFlagsHorizontal = SizeFlags.ExpandFill; title.MouseFilter = MouseFilterEnum.Ignore; head.AddChild(title);
            var whenLabel = Label(when, 11, Muted); whenLabel.MouseFilter = MouseFilterEnum.Ignore; v.AddChild(whenLabel);
            int day = e.Day;
            b.Pressed += () =>
            {
                var d = Date(day); int m = _months.FindIndex(x => x.Year == d.Year && x.Month == d.Month); if (m >= 0) _month = m;
                if (day >= 0 && day < _days.Count) _selected = day; _view = "grid"; Refresh();
            };
            flow.AddChild(b);
        }
    }
    private void AddDayGames(int day)
    {
        var body = PanelBox(_body, $"Матчи дня: {DateText(day)}" + (day == _today ? " · сегодня" : ""));
        if (_days[day].Count == 0) { body.AddChild(Label("Матчей нет", 12, Muted)); return; }
        foreach (var g in _days[day]) AddGame(body, g);
    }
    /// <summary>
    /// A played match is its own card: pressing anywhere on it opens the match report window.
    /// The card keeps a real button (the name drives the smoke hooks) so it stays keyboard-focusable.
    /// </summary>
    private void AddGame(VBoxContainer parent, Game g)
    {
        bool mine = IsMine(g);
        bool played = g.Played && g.Result.ValueKind == JsonValueKind.Object;
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var cs = UiTheme.Flat(new Color(Color.FromHtml(mine ? "#132944" : "#0f1e31"), .86f), 8, 12, 9, mine ? new Color(Ice, .75f) : new Color(1, 1, 1, .10f), 1);
        if (mine) cs.BorderWidthLeft = 3;
        card.AddThemeStyleboxOverride("panel", cs);
        parent.AddChild(card);

        var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore }; col.AddThemeConstantOverride("separation", 6); card.AddChild(col);
        var top = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore }; top.AddThemeConstantOverride("separation", 8); col.AddChild(top);

        var awayLogo = CareerChrome.TeamLogo(Member(_teams, g.Away), 28); awayLogo.SizeFlagsVertical = SizeFlags.ShrinkCenter; awayLogo.MouseFilter = MouseFilterEnum.Ignore; top.AddChild(awayLogo);
        var awayName = Label(ShortOf(g.Away).ToUpperInvariant(), 14, mine && g.Away == _userId ? Colors.White : Text, true);
        awayName.AutowrapMode = TextServer.AutowrapMode.Off; awayName.ClipText = true; awayName.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; awayName.SizeFlagsHorizontal = SizeFlags.ExpandFill; awayName.VerticalAlignment = VerticalAlignment.Center; awayName.MouseFilter = MouseFilterEnum.Ignore; top.AddChild(awayName);

        var scoreChip = Chip(Score(g), g.Played ? (mine ? Ice : Text) : Muted, 12);
        scoreChip.CustomMinimumSize = new Vector2(62, 26);
        scoreChip.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(g.Played ? Ice : new Color(1, 1, 1, .35f), g.Played ? .16f : .07f), 5, 8, 2, new Color(g.Played ? Ice : new Color(1, 1, 1, .2f), .45f), 1));
        scoreChip.SizeFlagsVertical = SizeFlags.ShrinkCenter; top.AddChild(scoreChip);

        var homeName = Label(ShortOf(g.Home).ToUpperInvariant(), 14, mine && g.Home == _userId ? Colors.White : Text, true);
        homeName.AutowrapMode = TextServer.AutowrapMode.Off; homeName.HorizontalAlignment = HorizontalAlignment.Right; homeName.ClipText = true; homeName.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; homeName.SizeFlagsHorizontal = SizeFlags.ExpandFill; homeName.VerticalAlignment = VerticalAlignment.Center; homeName.MouseFilter = MouseFilterEnum.Ignore; top.AddChild(homeName);
        var homeLogo = CareerChrome.TeamLogo(Member(_teams, g.Home), 28); homeLogo.SizeFlagsVertical = SizeFlags.ShrinkCenter; homeLogo.MouseFilter = MouseFilterEnum.Ignore; top.AddChild(homeLogo);

        // Full matchup caption keeps both club names clear and preserves CalendarGameLine layout check.
        var row = Label($"{NameOf(g.Away)}  {Score(g)}  {NameOf(g.Home)}", 11, mine ? Ice : Muted);
        row.Name = "CalendarGameLine"; row.HorizontalAlignment = HorizontalAlignment.Center; row.SizeFlagsHorizontal = SizeFlags.ExpandFill; row.MouseFilter = MouseFilterEnum.Ignore; col.AddChild(row);

        if (played)
        {
            // Whole-card press (with drag-scroll to the scroll container behind it still working),
            // plus a persistent keyboard-focusable entry point into the match report window.
            card.MouseFilter = MouseFilterEnum.Stop;
            card.MouseDefaultCursorShape = CursorShape.PointingHand;
            card.TooltipText = "Открыть статистику матча и повторы голов";
            Vector2? pressAt = null;
            card.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } b) return;
                if (b.Pressed) { pressAt = b.GlobalPosition; return; }
                if (pressAt is { } at && b.GlobalPosition.DistanceTo(at) < 10) OpenReportWindow(g);
                pressAt = null;
            };
            var open = Button("Просмотр матча · статистика и повторы"); open.Name = "CalendarReport_" + (g.Id?.ToString() ?? $"{g.Day}_{g.Home}_{g.Away}"); open.CustomMinimumSize = new Vector2(0, 36); open.TooltipText = "Открыть протокол матча: статистика, голы и повторы"; col.AddChild(open);
            open.Pressed += () => OpenReportWindow(g);
        }
    }
    // derbies.ts: the line under the title in the game box
    private string DerbySubtitle(string title) => title switch
    {
        "Зелёное дерби" => "Казань против Уфы — главное противостояние Востока",
        "Армейское дерби" => "Битва двух армейских столиц " + _league,
        "Сибирское дерби" => "Новосибирск против Омска — битва за Сибирь",
        "Уральское дерби" => "Южноуральская классика Магнитогорска и Челябинска",
        "Дальневосточное дерби" => "Хабаровск против Владивостока — битва за Тихий океан",
        "Столичное дерби" => "Принципиальная битва московских клубов",
        "Большое уральское дерби" => "Соперничество лидеров Урала",
        "Татарстанское дерби" => "Республиканское противостояние Казани и Нижнекамска",
        "Дерби двух столиц" => "Санкт-Петербург против Москвы",
        "Волжское дерби" => "Противостояние клубов Поволжья",
        _ => "",
    };
    private static Label Cell(string text,int size,Color color,HorizontalAlignment align=HorizontalAlignment.Right,bool heading=false)
    {
        var l=Label(text,size,color,heading);l.AutowrapMode=TextServer.AutowrapMode.Off;l.HorizontalAlignment=align;l.SizeFlagsHorizontal=SizeFlags.Fill;l.VerticalAlignment=VerticalAlignment.Center;return l;
    }
    /// <summary>
    /// Schedule.tsx GameBox: the clubs with their emblems and the big score, the date and the stage, the derby banner,
    /// the period table with shots, xG, danger, power play, penalty minutes and hits, the goals, the goalies and three stars.
    /// </summary>
    private void DrawReport(Control parent,Game g)
    {
        var card=new PanelContainer{Name="GameBox",SizeFlagsHorizontal=SizeFlags.ExpandFill};
        card.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(Color.FromHtml("#0c1828"),.90f),10,12,12,new Color(Ice,.30f),1));parent.AddChild(card);
        var box=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};box.AddThemeConstantOverride("separation",10);card.AddChild(box);
        // the clubs and the score: guests left, hosts right (as the original)
        var head=new HBoxContainer{Name="GameBoxHead"};head.AddThemeConstantOverride("separation",6);box.AddChild(head);
        Control Side(string id,bool home)
        {
            var col=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};col.AddThemeConstantOverride("separation",3);
            var logo=CareerChrome.TeamLogo(Member(_teams,id),38);logo.SizeFlagsHorizontal=SizeFlags.ShrinkCenter;col.AddChild(logo);
            var name=Label(NameOf(id).ToUpperInvariant(),13,id==_userId?Ice:Text,true);name.Name=home?"GameBoxHome":"GameBoxAway";name.HorizontalAlignment=HorizontalAlignment.Center;col.AddChild(name);
            if(TeamRequested!=null)
            {
                // the emblem and the name open the club card
                foreach(var c in new Control[]{logo,name}){c.MouseFilter=MouseFilterEnum.Stop;c.MouseDefaultCursorShape=CursorShape.PointingHand;c.TooltipText=$"О клубе «{NameOf(id)}»";string club=id;c.GuiInput+=e=>{if(e is InputEventMouseButton{Pressed:true,ButtonIndex:MouseButton.Left})TeamRequested?.Invoke(club);};}
            }
            var role=Cell(home?"хозяева":"гости",11,Muted,HorizontalAlignment.Center);col.AddChild(role);return col;
        }
        head.AddChild(Side(g.Away,false));
        var mid=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ShrinkCenter,SizeFlagsVertical=SizeFlags.ShrinkCenter};mid.AddThemeConstantOverride("separation",2);head.AddChild(mid);
        var score=Cell(g.HomeScore.HasValue&&g.AwayScore.HasValue?$"{g.AwayScore}:{g.HomeScore}":"VS",34,Text,HorizontalAlignment.Center,true);score.Name="GameBoxScore";mid.AddChild(score);
        mid.AddChild(Cell(g.HomeScore.HasValue?(g.So?"буллиты":g.Ot?"овертайм":"осн. время"):"предстоящий",11,Muted,HorizontalAlignment.Center));
        head.AddChild(Side(g.Home,true));
        var when=Label($"{DateText(g.Day)} · {(g.Kind=="playoff"?"Плей-офф":"Регулярный чемпионат")}",11,Muted);when.HorizontalAlignment=HorizontalAlignment.Center;box.AddChild(when);
        if(LegacySeasonDates.Derby(Member(_teams,g.Home),Member(_teams,g.Away)) is string derby)
        {
            var banner=new PanelContainer{Name="GameBoxDerby"};banner.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(Gold,.1f),UiTheme.RadiusSmall,12,6,new Color(Gold,.5f),1));box.AddChild(banner);
            string sub=DerbySubtitle(derby);var text=Label("🔥 "+derby+(sub.Length>0?" — "+sub:""),12,Gold);text.HorizontalAlignment=HorizontalAlignment.Center;banner.AddChild(text);
        }
        // the period table (periodScores are [home, away]); wider than a phone, so it scrolls sideways
        var periods=Member(g.Result,"periodScores");int np=periods.ValueKind==JsonValueKind.Array?periods.GetArrayLength():0;
        var away=Member(g.Result,"awayStats");var home=Member(g.Result,"homeStats");bool stats=away.ValueKind==JsonValueKind.Object&&home.ValueKind==JsonValueKind.Object;
        if(np>0||stats)
        {
            var scroll=new ScrollContainer{Name="GameBoxTableScroll",SizeFlagsHorizontal=SizeFlags.ExpandFill,VerticalScrollMode=ScrollContainer.ScrollMode.Disabled};box.AddChild(scroll);
            var grid=new GridContainer{Name="GameBoxTable",Columns=1+np+(stats?6:0),SizeFlagsHorizontal=SizeFlags.ExpandFill};grid.AddThemeConstantOverride("h_separation",14);grid.AddThemeConstantOverride("v_separation",6);scroll.AddChild(grid);
            grid.AddChild(Cell("ПЕРИОДЫ",10,Muted,HorizontalAlignment.Left));
            for(int i=0;i<np;i++)grid.AddChild(Cell(i<3?$"{i+1}":g.So&&i==np-1?"Б":"ОТ",10,Muted));
            if(stats)foreach(string h in new[]{"БРОСКИ","XG","ОПАСН.","БОЛЬШИНСТВО","ШТРАФ","СИЛОВЫЕ"})grid.AddChild(Cell(h,10,Muted));
            foreach(var (id,side,st) in new[]{(g.Away,1,away),(g.Home,0,home)})
            {
                var team=new HBoxContainer();team.AddThemeConstantOverride("separation",6);
                var logo=CareerChrome.TeamLogo(Member(_teams,id),18);logo.SizeFlagsVertical=SizeFlags.ShrinkCenter;team.AddChild(logo);team.AddChild(Cell(ShortOf(id),12,Text,HorizontalAlignment.Left));grid.AddChild(team);
                if(periods.ValueKind==JsonValueKind.Array)foreach(var p in periods.EnumerateArray())grid.AddChild(Cell(p.ValueKind==JsonValueKind.Array&&p.GetArrayLength()==2?p[side].ToString():"—",13,Text));
                if(!stats)continue;
                string V(string k)=>Val(Int(st,k));
                var shotCell=Cell(V("shots"),13,Text);shotCell.Name=side==1?"GameBoxShotsAway":"GameBoxShotsHome";grid.AddChild(shotCell);
                double xg=st.TryGetProperty("xg",out var x)&&x.ValueKind==JsonValueKind.Number?x.GetDouble():0;
                grid.AddChild(Cell(xg.ToString("0.00",CultureInfo.InvariantCulture),13,Accent));
                grid.AddChild(Cell(Val(Int(st,"dangerShots")??0),13,Gold));
                grid.AddChild(Cell($"{V("ppGoals")}/{V("ppChances")}",13,Text));
                grid.AddChild(Cell(V("pim"),13,Text));grid.AddChild(Cell(V("hits"),13,Text));
            }
        }
        else box.AddChild(Label("Командная статистика в этом сохранении отсутствует.",12,Muted));
        string Player(string id)=>GetText(Member(_players,id),"name",id.Length>0?id:"—");
        Label Caption(string text){var l=Cell(text.ToUpperInvariant(),11,Muted,HorizontalAlignment.Left);return l;}
        // the goals
        box.AddChild(Caption("Заброшенные шайбы"));
        var scorers=Member(g.Result,"scorers");
        if(scorers.ValueKind==JsonValueKind.Array&&scorers.GetArrayLength()>0)
        {
            var list=new VBoxContainer{Name="GameBoxGoals"};list.AddThemeConstantOverride("separation",4);box.AddChild(list);
            foreach(var sc in scorers.EnumerateArray())
            {
                var row=new HBoxContainer{Name="GameBoxGoal"};row.AddThemeConstantOverride("separation",8);list.AddChild(row);
                int period=Int(sc,"period")??0;
                var time=Cell($"{(period>0&&period<=3?period.ToString():"ОТ")} · {GetText(sc,"time","")}",12,Muted,HorizontalAlignment.Left);time.CustomMinimumSize=new Vector2(64,0);row.AddChild(time);
                string team=GetText(sc,"team","");row.AddChild(Cell(ShortOf(team),12,team==g.Home?Ice:Color.FromHtml("#f5b547"),HorizontalAlignment.Left,true));
                var assists=Member(sc,"assists");string names=assists.ValueKind==JsonValueKind.Array?string.Join(", ",assists.EnumerateArray().Where(v=>v.ValueKind==JsonValueKind.String).Select(v=>Player(v.GetString()??""))):"";
                string strength=GetText(sc,"strength","") switch{"PP"=>" · Бол","SH"=>" · Мен","EN"=>" · ПВ",_=>""};
                var who=Label(Player(GetText(sc,"scorer",""))+(names.Length>0?$" ({names})":"")+strength,12,Text);who.SizeFlagsHorizontal=SizeFlags.ExpandFill;row.AddChild(who);
            }
        }
        else box.AddChild(Label(g.Played?"Шайб не было (или авторы голов не сохранены).":"Матч ещё не сыгран.",12,Muted));
        // goalies (saves / shots against from the player lines) and three stars
        box.AddChild(Caption("Вратари и звёзды"));
        var goalies=new VBoxContainer{Name="GameBoxGoalies"};goalies.AddThemeConstantOverride("separation",3);box.AddChild(goalies);
        var lines=Member(g.Result,"lines");
        foreach(string key in new[]{"awayGoalie","homeGoalie"})
        {
            string gid=GetText(g.Result,key,"");var line=gid.Length>0?Member(lines,gid):default;
            var row=new HBoxContainer();row.AddThemeConstantOverride("separation",8);goalies.AddChild(row);
            var n=Label(gid.Length>0?Player(gid):"—",12,Text);n.SizeFlagsHorizontal=SizeFlags.ExpandFill;row.AddChild(n);
            if(line.ValueKind==JsonValueKind.Object)row.AddChild(Cell($"{Val(Int(line,"saves"))}/{Val(Int(line,"shotsAgainst"))} сейвов",12,Muted));
        }
        var stars=Member(g.Result,"stars");
        var flow=new HFlowContainer{Name="GameBoxStars"};flow.AddThemeConstantOverride("h_separation",6);flow.AddThemeConstantOverride("v_separation",6);box.AddChild(flow);
        int rank=0;
        if(stars.ValueKind==JsonValueKind.Array)foreach(var st in stars.EnumerateArray().Where(v=>v.ValueKind==JsonValueKind.String))flow.AddChild(Chip($"★ {++rank}. {Player(st.GetString()??"")}",Gold,12));
        if(rank==0)flow.AddChild(Label("—",12,Muted));
        if(g.Replays.ValueKind!=JsonValueKind.Array||g.Replays.GetArrayLength()==0)
        {
            var note=PanelBox(box,"Повторы голов");note.AddChild(Label("Повторы ключевых моментов этого матча отсутствуют — они создаются для матчей вашей команды.",11,Muted));
        }
        if(g.Replays.ValueKind==JsonValueKind.Array&&g.Replays.GetArrayLength()>0)
        {
            var archive=PanelBox(box,g.RinkRecorded?"Записи голов":"Сохранённые повторы голов");archive.AddChild(Label(g.RinkRecorded?"Повторы сыгранного матча.":"Повторы ключевых моментов матча.",11,Muted));
            var host=new VBoxContainer{Name="ArchivedReplayHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};
            foreach(var item in g.Replays.EnumerateArray().Take(30))
            {
                var ev=Member(item,"event");var clip=Member(item,"clip");if(ev.ValueKind!=JsonValueKind.Object||clip.ValueKind!=JsonValueKind.Object)continue;
                var button=Button($"▶ {GetText(ev,"time","")} · {GetText(ev,"text","Гол")}");button.Name="ArchivedReplayButton";button.Alignment=HorizontalAlignment.Left;button.AutowrapMode=TextServer.AutowrapMode.WordSmart;button.SizeFlagsHorizontal=SizeFlags.ExpandFill;button.CustomMinimumSize=new Vector2(0,40);MakeGhost(button);archive.AddChild(button);
                button.Pressed+=()=>{
                    foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}
                    try{var replay=new CareerGoalReplay(clip.Clone(),$"{GetText(ev,"time","")} · {GetText(ev,"text","Гол")}",true,recorded:g.RinkRecorded,kits:Kits(g),number:ShirtNumber){Broadcast=ReplayBroadcast.FromEvent(ev,g.Home,ShortOf(g.Home),ShortOf(g.Away),Kits(g)[0].Jersey,Kits(g)[1].Jersey,id=>GetText(Member(_players,id),"name","") is {Length:>0} n?n:null,ShirtNumber)};host.AddChild(replay);var close=Button("Закрыть повтор");host.AddChild(close);close.Pressed+=()=>{foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}};}
                    catch(Exception){host.AddChild(Label("Данные повтора повреждены или недоступны.",12,Accent));}
                };
            }
            archive.AddChild(host);
        }
        if(g.ShootoutReplays.ValueKind==JsonValueKind.Array&&g.ShootoutReplays.GetArrayLength()>0)
        {
            var archive=PanelBox(box,"Сохранённые повторы буллитов");archive.AddChild(Label("До 30 попыток тренерского матча: при длинной серии первые 29 и последняя. Траектория условна и не показывает причину незабитого броска. Старые матчи могут не содержать повторов.",11,Muted));
            var host=new VBoxContainer{Name="ArchivedShootoutReplayHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};
            foreach(var item in g.ShootoutReplays.EnumerateArray().Take(30))
            {
                var ev=Member(item,"event");var clip=Member(item,"clip");if(ev.ValueKind!=JsonValueKind.Object||clip.ValueKind!=JsonValueKind.Object)continue;
                var button=Button($"▶ {GetText(ev,"time","")} · {GetText(ev,"text","Буллит")}");button.Name="ArchivedShootoutReplayButton";button.Alignment=HorizontalAlignment.Left;button.AutowrapMode=TextServer.AutowrapMode.WordSmart;button.SizeFlagsHorizontal=SizeFlags.ExpandFill;button.CustomMinimumSize=new Vector2(0,40);MakeGhost(button);archive.AddChild(button);
                button.Pressed+=()=>{
                    foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}
                    try{var replay=new CareerGoalReplay(clip.Clone(),$"{GetText(ev,"time","")} · {GetText(ev,"text","Буллит")}",true,shootout:true,kits:Kits(g),number:ShirtNumber);host.AddChild(replay);var close=Button("Закрыть повтор");close.Name="ArchivedShootoutReplayClose";host.AddChild(close);close.Pressed+=()=>{foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}};}
                    catch(Exception){host.AddChild(Label("Данные повтора повреждены или недоступны.",12,Accent));}
                };
            }
            archive.AddChild(host);
        }
        var shots=Member(g.Result,"shotMap");
        if(shots.ValueKind==JsonValueKind.Array && shots.GetArrayLength()>0){var toggle=Button("🗺 Карта бросков · xG");toggle.Name="ShotMapToggle";toggle.Alignment=HorizontalAlignment.Left;MakeGhost(toggle);box.AddChild(toggle);var map=new VBoxContainer{Name="ShotMapContainer",SizeFlagsHorizontal=SizeFlags.ExpandFill,Visible=false};box.AddChild(map);toggle.Pressed+=()=>{if(map.Visible){map.Visible=false;return;}if(map.GetChildCount()==0)map.AddChild(new CareerShotMap(shots,_players,ShortOf(g.Home),ShortOf(g.Away)));map.Visible=true;};}
        else box.AddChild(Label("Карта бросков не сохранена; подробные события могли быть сокращены при сохранении.",11,Muted));
    }
    internal void ShowFirstPlayedForSmoke()
    {
        var game=_days.SelectMany(d=>d).FirstOrDefault(g=>g.Played&&g.Result.ValueKind==JsonValueKind.Object&&g.Id.HasValue);if(game==null)throw new Exception("No report fixture");
        ShowGameForSmoke(game);
        if(RootSearch("CalendarReport_"+game.Id) is not Button button)throw new Exception("Report button missing");button.EmitSignal(Godot.Button.SignalName.Pressed);
        if(RootSearch("CalendarReportDetail") is not Control report||!report.Visible)throw new Exception("Report did not open");
        var texts=report.FindChildren("*","Label",true,false).OfType<Label>().Select(x=>x.Text).ToArray();
        string Txt(string name)=>report.FindChild(name,true,false) is Label l?l.Text:"";
        if(Txt("GameBoxScore")!=$"{game.AwayScore}:{game.HomeScore}"||Txt("GameBoxHome")!=NameOf(game.Home).ToUpperInvariant()||Txt("GameBoxAway")!=NameOf(game.Away).ToUpperInvariant())throw new Exception("Report score or teams differ");
        var home=Member(game.Result,"homeStats");var away=Member(game.Result,"awayStats");
        if(home.ValueKind==JsonValueKind.Object&&away.ValueKind==JsonValueKind.Object&&(Txt("GameBoxShotsAway")!=Val(Int(away,"shots"))||Txt("GameBoxShotsHome")!=Val(Int(home,"shots"))))throw new Exception("Report shots differ");
        var scorers=Member(game.Result,"scorers");
        if(scorers.ValueKind==JsonValueKind.Array&&scorers.GetArrayLength()>0){var scorer=scorers[0];string id=GetText(scorer,"scorer","");string name=GetText(Member(_players,id),"name",id.Length>0?id:"—");if(!report.FindChildren("*GameBoxGoal*","HBoxContainer",true,false).Any(row=>{var t=string.Join(" ",row.FindChildren("*","Label",true,false).OfType<Label>().Select(x=>x.Text));return t.Contains(name)&&t.Contains(GetText(scorer,"time",""));}))throw new Exception("Report scoring play differs");}
    }
    // Every played game opens its own full-screen report window (kept by game id).
    /// <summary>The opened report window of a game, or null.</summary>
    internal Control? ReportOf(long gameId)=>_reportWindows.TryGetValue(gameId,out var w)&&GodotObject.IsInstanceValid(w)&&w.IsInsideTree()?w:null;
    internal bool OpenReport(long gameId)
    {
        var game=_days.SelectMany(d=>d).FirstOrDefault(g=>g.Played&&g.Result.ValueKind==JsonValueKind.Object&&g.Id==gameId);if(game==null)return false;
        ShowGameForSmoke(game);
        if(ReportOf(gameId)==null)
        {
            if(FindChild("CalendarReport_"+game.Id,true,false) is not Button button)return false;
            button.EmitSignal(Godot.Button.SignalName.Pressed);
        }
        return ReportOf(gameId)!=null;
    }
    private void OpenReportWindow(Game g)
    {
        if (g.Id is not int gameId) return;
        if (ReportOf(gameId) is not null) return; // already open
        CloseReportWindows(); // one full-screen report at a time
        var w = new CareerSurfaceWindow($"Матч · {ShortOf(g.Away)} {Score(g)} {ShortOf(g.Home)}");
        w.Name = "CalendarReportWindow";
        var detail = new VBoxContainer { Name = "CalendarReportDetail", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        detail.AddThemeConstantOverride("separation", 10);
        w.Body.AddChild(detail);
        DrawReport(detail, g);
        _reportWindows[gameId] = w;
        w.Closed += () => _reportWindows.Remove(gameId);
        SurfaceRequested?.Invoke(w);
    }
    /// <summary>Close every open report window (e.g. when navigating away from the calendar).</summary>
    internal void CloseOpenReportWindows() => CloseReportWindows();
    private void CloseReportWindows()
    {
        foreach (var w in _reportWindows.Values.ToArray()) if (GodotObject.IsInstanceValid(w) && w.IsInsideTree()) w.Close();
        _reportWindows.Clear();
    }
    /// <summary>Search from the hub root, so report windows (children of the root, not of this panel) are found.</summary>
    private Node? RootSearch(string name)
    {
        Node? n = this;
        while (n is not null && n.GetParent() is not null) n = n.GetParent();
        return n is not null ? n.FindChild(name, true, false) : null;
    }
    private void ShowGameForSmoke(Game game)
    {
        _view="grid";_selected=game.Day;var date=Date(game.Day);_month=Math.Max(0,_months.FindIndex(m=>m.Year==date.Year&&m.Month==date.Month));Refresh();
    }
    internal void ShowArchivedReplayForSmoke()
    {
        var game=_days.SelectMany(d=>d).FirstOrDefault(g=>g.Played&&g.Id.HasValue&&g.Replays.ValueKind==JsonValueKind.Array&&g.Replays.GetArrayLength()>0)??throw new Exception("No saved goal replay");
        ShowGameForSmoke(game);if(RootSearch("CalendarReport_"+game.Id) is not Button report)throw new Exception("Archived report missing");report.EmitSignal(Godot.Button.SignalName.Pressed);
        if(RootSearch("ArchivedReplayButton") is not Button button)throw new Exception("Archived replay button missing");button.EmitSignal(Godot.Button.SignalName.Pressed);
        if(RootSearch("CareerGoalReplay") is not CareerGoalReplay replay)throw new Exception("Archived replay failed to open");replay.Smoke();
    }
    internal void ShowArchivedShootoutReplayForSmoke()
    {
        var game=_days.SelectMany(d=>d).FirstOrDefault(g=>g.Played&&g.Id.HasValue&&g.ShootoutReplays.ValueKind==JsonValueKind.Array&&g.ShootoutReplays.GetArrayLength()>0)??throw new Exception("No saved shootout replay");
        ShowGameForSmoke(game);if(RootSearch("CalendarReport_"+game.Id) is not Button report)throw new Exception("Archived shootout report missing");report.EmitSignal(Godot.Button.SignalName.Pressed);
        if(RootSearch("ArchivedShootoutReplayButton") is not Button button)throw new Exception("Archived shootout replay button missing");button.EmitSignal(Godot.Button.SignalName.Pressed);
        if(RootSearch("ArchivedShootoutReplayHost") is not VBoxContainer host||host.FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay)throw new Exception("Archived shootout replay failed to open");replay.Smoke();
        if(host.FindChild("ArchivedShootoutReplayClose",true,false) is not Button close)throw new Exception("Archived shootout close missing");close.EmitSignal(Godot.Button.SignalName.Pressed);if(host.GetChildCount()!=0)throw new Exception("Archived shootout replay did not close");
    }
    private void DrawList()
    {
        var filters = new HFlowContainer(); _body.AddChild(filters);
        foreach (var (id, text) in new[] { ("all", "Все матчи"), ("mine", "Моя команда"), ("po", "Плей-офф") })
        {
            var b = Button(text, _filter == id); b.Name = "CalendarFilter_" + id; filters.AddChild(b);
            b.Pressed += () => { _filter = id; _listPage = 0; Refresh(); };
        }
        var games = _days.SelectMany(x => x).Where(g => _filter == "all" || (_filter == "mine" ? IsMine(g) : g.Kind == "playoff")).ToList();
        const int pageSize = 60; int pages = Math.Max(1, (games.Count + pageSize - 1) / pageSize); _listPage = Math.Clamp(_listPage, 0, pages - 1);
        var nav = new HBoxContainer(); _body.AddChild(nav);
        var prev = Button("←"); prev.Name = "ListPrev"; prev.Disabled = _listPage == 0; nav.AddChild(prev); prev.Pressed += () => { _listPage--; Refresh(); };
        var count = Label($"Матчи: {games.Count} · страница {_listPage + 1}/{pages}", 12, Muted); nav.AddChild(count);
        var next = Button("→"); next.Name = "ListNext"; next.Disabled = _listPage + 1 >= pages; nav.AddChild(next); next.Pressed += () => { _listPage++; Refresh(); };
        int lastDay = -1; VBoxContainer? panel = null;
        foreach (var g in games.Skip(_listPage * pageSize).Take(pageSize))
        {
            if (lastDay != g.Day) { lastDay = g.Day; panel = PanelBox(_body, DateText(g.Day)); }
            AddGame(panel!, g);
        }
        if (games.Count == 0) _body.AddChild(Label("Матчи не найдены", 12, Muted));
    }
    internal int Days => _days.Count;
    internal int Games => _days.Sum(d => d.Count);
    internal void VerifyReference(JsonElement expected)
    {
        foreach (var entry in expected.GetProperty("dates").EnumerateArray())
        {
            var values = entry.EnumerateArray().Select(x => x.GetInt32()).ToArray(); var d = Date(values[0]);
            if (d.Year != values[1] || d.Month != values[2] || d.Day != values[3]) throw new Exception("Calendar date differs from original");
        }
        foreach (var entry in expected.GetProperty("playoffDates").EnumerateArray())
        {
            var values = entry.EnumerateArray().Select(x => x.GetInt32()).ToArray(); var d = SeasonDate(values[0], 2, _year);
            if (d.Year != values[1] || d.Month != values[2] || d.Day != values[3]) throw new Exception("Playoff calendar date differs from original");
        }
        var played = _days.SelectMany(x => x).FirstOrDefault(g => g.Played && g.HomeScore.HasValue && g.AwayScore.HasValue);
        var reference = expected.GetProperty("firstPlayed");
        if (played == null || played.Day != reference.GetProperty("day").GetInt32() || played.Home != reference.GetProperty("home").GetString() || played.Away != reference.GetProperty("away").GetString() || played.HomeScore != reference.GetProperty("homeScore").GetInt32() || played.AwayScore != reference.GetProperty("awayScore").GetInt32()) throw new Exception("Calendar result differs from original");
    }
    internal void Smoke()
    {
        if (_days.Count == 0) return;
        if (FindChild("CalendarView_list", true, false) is not Button list) throw new Exception("Calendar view control missing");
        list.EmitSignal(Godot.Button.SignalName.Pressed);
        if (FindChild("CalendarFilter_mine", true, false) is not Button mine) throw new Exception("Calendar filters missing");
        mine.EmitSignal(Godot.Button.SignalName.Pressed);
        if (_view != "list" || _filter != "mine") throw new Exception("Calendar filter navigation failed");
        if (FindChild("CalendarView_grid", true, false) is not Button grid) throw new Exception("Calendar back control missing");
        grid.EmitSignal(Godot.Button.SignalName.Pressed);
        if (FindChild("CalendarGrid", true, false) == null) throw new Exception("Calendar grid missing");
    }
}
