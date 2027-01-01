using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The career frame of the original (App.tsx): the header with the club, the date and the next game,
/// the stat cards of the overview (Dashboard.tsx) and the bottom bar / landscape rail of sections.
/// </summary>
internal static class CareerChrome
{
    internal static readonly Color StatIce = Color.FromHtml("#8FD8F0"), StatGood = Color.FromHtml("#3FCF8E"), Loss = Color.FromHtml("#E5323E"), Draw = Color.FromHtml("#F2B544");
    private static readonly string[] Months = { "января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря" };
    private static readonly string[] Weekdays = { "вс", "пн", "вт", "ср", "чт", "пт", "сб" };

    /// <summary>regularSeasonLength (schedule.ts): the first playoff day, or the whole schedule.</summary>
    internal static int RegularSeasonLength(JsonElement state)
    {
        var schedule = Member(state, "schedule"); if (schedule.ValueKind != JsonValueKind.Array) return 1;
        int n = schedule.GetArrayLength();
        for (int d = 0; d < n; d++) if (schedule[d].ValueKind == JsonValueKind.Array && schedule[d].EnumerateArray().Any(g => GetText(g, "kind", "") == "playoff")) return d;
        return n;
    }
    /// <summary>seasonDateObj: day 0 is September 1 of the season's first year; playoff days go every other day.</summary>
    internal static DateTime SeasonDate(JsonElement state)
    {
        int day = Math.Max(0, Int(state, "day") ?? 0), count = Math.Max(1, RegularSeasonLength(state));
        string season = GetText(Member(state, "league"), "season", "2025/26");
        int year = season.Length >= 4 && int.TryParse(season[..4], out int y) ? y : 2025;
        var start = new DateTime(year, 9, 1);
        return day < count ? start.AddDays(day) : start.AddDays(count + 1 + (day - count) * 2);
    }
    /// <summary>seasonDate: «1 сентября, вт».</summary>
    internal static string SeasonDateText(JsonElement state) { var d = SeasonDate(state); return $"{d.Day} {Months[d.Month - 1]}, {Weekdays[(int)d.DayOfWeek]}"; }
    /// <summary>money (ui.tsx): «1,35 млрд ₽», «12,5 млн ₽».</summary>
    internal static string Money(double v)
    {
        string sign = v < 0 ? "−" : ""; double a = Math.Abs(v); var ru = CultureInfo.InvariantCulture;
        if (a >= 1e9) return sign + (a / 1e9).ToString("0.00", ru).Replace('.', ',') + " млрд ₽";
        if (a >= 1e6) return sign + (a / 1e6).ToString("0.0", ru).Replace('.', ',') + " млн ₽";
        if (a >= 1e3) return sign + Math.Round(a / 1e3, MidpointRounding.AwayFromZero).ToString(ru) + " тыс. ₽";
        return sign + a.ToString(ru) + " ₽";
    }
    /// <summary>The club as a catalog team, only for its emblem (Logo falls back to the short name on the club colour).</summary>
    internal static Control TeamLogo(JsonElement team, int size)
    {
        var t = new LeagueCatalog.Team(GetText(team, "id", ""), GetText(team, "name", ""), GetText(team, "short", "?"), GetText(team, "city", ""), GetText(team, "conference", ""), "",
            GetText(team, "logo", ""), 0, GetText(team, "primaryColor", "#16223a"), Array.Empty<LeagueCatalog.Player>(), Array.Empty<LeagueCatalog.Coach>());
        try
        {
            // A missing res:// emblem would only log an import error: show the short-name badge instead.
            if (LeagueCatalog.AssetPath(t.Logo) is string path && path.StartsWith("res://", StringComparison.Ordinal) && !ResourceLoader.Exists(path)) t = t with { Logo = "" };
            return Logo(t, size);
        }
        catch (Exception) { return Logo(t with { Logo = "" }, size); }
    }
    /// <summary>Open decisions, the badge of «Входящие» (press, dressing-room events, offers).</summary>
    internal static int Pending(JsonElement state)
    {
        int n = Member(state, "press").ValueKind == JsonValueKind.Object ? 1 : 0;
        foreach (string key in new[] { "roomEvents", "offers", "rfaOffers" }) { var v = Member(state, key); if (v.ValueKind == JsonValueKind.Array) n += v.GetArrayLength(); }
        return n;
    }
    /// <summary>App.tsx badges of «Ещё»: trade offers (Обмены), RFA offer sheets (Контракты), players back from LTIR (Инфраструктура).</summary>
    internal static (int Offers, int Rfa, int Ltir) SectionBadges(JsonElement state)
    {
        int Count(string key) { var v = Member(state, key); return v.ValueKind == JsonValueKind.Array ? v.GetArrayLength() : 0; }
        var team = Member(Member(state, "teams"), GetText(state, "userTeamId", "")); var players = Member(state, "players"); int ltir = 0;
        var ids = Member(team, "players");
        if (ids.ValueKind == JsonValueKind.Array)
            foreach (var id in ids.EnumerateArray())
            {
                if (id.ValueKind != JsonValueKind.String) continue; var p = Member(players, id.GetString()!);
                bool inLtir = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("inLtir", out var l) && l.ValueKind == JsonValueKind.True;
                bool hurt = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("injury", out var inj) && inj.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined or JsonValueKind.False);
                if (inLtir && !hurt) ltir++;
            }
        return (Count("offers"), Count("rfaOffers"), ltir);
    }
    /// <summary>The amber count in a nav button's top right corner (App.tsx: absolute -top-1.5 -right-2 bg-amber).</summary>
    internal static void NavBadge(Godot.Button b, int count)
    {
        if (b.GetNodeOrNull("NavBadge") is Node old) { b.RemoveChild(old); old.QueueFree(); }
        if (count <= 0) return;
        var chip = Chip(count.ToString(), Draw, 9); chip.Name = "NavBadge"; chip.MouseFilter = Control.MouseFilterEnum.Ignore;
        chip.AddThemeStyleboxOverride("normal", UiTheme.Flat(Draw, 2, 4, 0)); chip.AddThemeColorOverride("font_color", Bg);
        b.AddChild(chip); chip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop); chip.OffsetLeft = 8; chip.OffsetRight = 24; chip.OffsetTop = 3; chip.OffsetBottom = 16;
    }
    /// <summary>The next unplayed game of the user's club from today on (none in the offseason).</summary>
    internal static (JsonElement Game, int Day)? NextGame(JsonElement state, string user)
    {
        if (GetText(state, "phase", "") == "offseason") return null;
        var schedule = Member(state, "schedule"); int day = Int(state, "day") ?? 0;
        if (schedule.ValueKind != JsonValueKind.Array) return null;
        for (int d = Math.Max(0, day); d < schedule.GetArrayLength(); d++)
        {
            if (schedule[d].ValueKind != JsonValueKind.Array) continue;
            foreach (var g in schedule[d].EnumerateArray())
                if ((GetText(g, "home", "") == user || GetText(g, "away", "") == user) && !(g.TryGetProperty("played", out var p) && p.ValueKind == JsonValueKind.True)) return (g, d);
        }
        return null;
    }

    /// <summary>
    /// Header of the career (App.tsx): back, the club emblem with its points, the date and the next opponent;
    /// the bell opens «Входящие». Returns the bell so the screen can wire it.
    /// </summary>
    internal static Button TopBar(Control parent, JsonElement state, Button back, Action<string> navigate, Action? saves = null)
    {
        var teams = Member(state, "teams"); string user = GetText(state, "userTeamId", ""); var club = Member(teams, user);
        var clubColor = Color.FromString(GetText(club, "primaryColor", ""), Accent);
        if (clubColor.Luminance < 0.08f) clubColor = Accent;
        var bar = new PanelContainer { Name = "CareerTopBar", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var style = UiTheme.Flat(new Color(Color.FromHtml("#0d1a2c"), .86f), 10, 12, 8, new Color(1, 1, 1, .12f), 1);
        style.BorderWidthTop = 2;
        bar.AddThemeStyleboxOverride("panel", style);
        parent.AddChild(bar);
        // Subtle club-color accent line along the top edge inside the bar
        var rows = new VBoxContainer(); rows.AddThemeConstantOverride("separation", 6); bar.AddChild(rows);
        var accentStrip = new Panel { CustomMinimumSize = new Vector2(0, 2), MouseFilter = Control.MouseFilterEnum.Ignore };
        accentStrip.AddThemeStyleboxOverride("panel", UiTheme.Flat(clubColor, 0, 0, 0)); rows.AddChild(accentStrip);

        // Row 1: back | club logo + short/points | date (centered) | saves status
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10); rows.AddChild(row);
        back.GetParent()?.RemoveChild(back); row.AddChild(back); back.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; back.CustomMinimumSize = new Vector2(36, 34);
        var logo = TeamLogo(club, 30); logo.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; row.AddChild(logo);
        var clubBox = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }; clubBox.AddThemeConstantOverride("separation", -2); row.AddChild(clubBox);
        var shortLabel = Label(GetText(club, "short", user).ToUpperInvariant(), 16, Text, true); shortLabel.AutowrapMode = TextServer.AutowrapMode.Off; shortLabel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; clubBox.AddChild(shortLabel);
        var points = Label($"{Int(Member(club, "record"), "points") ?? 0} оч.", 11, StatIce); points.AutowrapMode = TextServer.AutowrapMode.Off; clubBox.AddChild(points);
        var date = Label(SeasonDateText(state).ToUpperInvariant(), 14, Text, true); date.Name = "CareerDate"; date.AutowrapMode = TextServer.AutowrapMode.Off; date.ClipText = true;
        date.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; date.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; date.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; date.HorizontalAlignment = HorizontalAlignment.Center; row.AddChild(date);

        // SaveIndicator: neat right-aligned tool button with green dot pinned inside bounds
        if (saves != null)
        {
            var save = IconButton("nav-save", "Сохранения · сохранено автоматически"); save.Name = "CareerSavesButton"; save.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; save.CustomMinimumSize = new Vector2(38, 34); MakeGhost(save); row.AddChild(save);
            var dot = new Panel { Name = "CareerSaveDot", MouseFilter = Control.MouseFilterEnum.Ignore, Size = new Vector2(7, 7) };
            dot.AddThemeStyleboxOverride("panel", UiTheme.Flat(StatGood, 4, 0, 0)); save.AddChild(dot);
            dot.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight); dot.OffsetLeft = -10; dot.OffsetRight = -3; dot.OffsetTop = 3; dot.OffsetBottom = 10;
            save.Pressed += () => saves();
        }

        // Hairline divider separating identity row from status & utility toolbar
        var sep = new Panel { CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore };
        sep.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(1, 1, 1, .06f), 0, 0, 0)); rows.AddChild(sep);

        // Row 2: phase · day | next game matchup chip (natural sizing, zero hack math) | bell, settings, fullscreen
        var tools = new HBoxContainer(); tools.AddThemeConstantOverride("separation", 6); rows.AddChild(tools);
        string phase = GetText(state, "phase", "");
        var phaseLabel = Label(phase == "playoffs" ? "ПЛЕЙ-ОФФ" : phase == "offseason" ? "МЕЖСЕЗОНЬЕ" : "ЧЕМПИОНАТ · ДЕНЬ " + ((Int(state, "day") ?? 0) + 1), 11, Muted, true);
        phaseLabel.AutowrapMode = TextServer.AutowrapMode.Off; phaseLabel.ClipText = true; phaseLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        phaseLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; phaseLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; tools.AddChild(phaseLabel);
        if (NextGame(state, user) is { } next)
        {
            int today = Int(state, "day") ?? 0; bool isToday = next.Day == today;
            string opp = GetText(next.Game, "home", "") == user ? GetText(next.Game, "away", "") : GetText(next.Game, "home", "");
            var tone = isToday ? Accent : new Color(1, 1, 1, .16f);
            var chip = new Godot.Button { Name = "CareerNextGame", Flat = false, FocusMode = Control.FocusModeEnum.All, CustomMinimumSize = new Vector2(0, 32), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                TooltipText = isToday ? "Матч сегодня — на обзоре" : "Следующий матч — на обзоре" };
            chip.AddThemeStyleboxOverride("normal", UiTheme.Flat(isToday ? new Color(Accent, .16f) : new Color(1, 1, 1, .04f), UiTheme.RadiusSmall, 0, 0, tone, 1));
            chip.AddThemeStyleboxOverride("hover", UiTheme.Flat(isToday ? new Color(Accent, .26f) : Panel2, UiTheme.RadiusSmall, 0, 0, isToday ? Accent : Ice, 1));
            chip.AddThemeStyleboxOverride("pressed", UiTheme.Flat(new Color(Accent, .32f), UiTheme.RadiusSmall, 0, 0, Accent, 1));
            chip.AddThemeStyleboxOverride("focus", UiTheme.Flat(new Color(0, 0, 0, 0), UiTheme.RadiusSmall, 0, 0, Ice, 2));
            tools.AddChild(chip);
            var inner = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            inner.AddThemeConstantOverride("margin_left", 8); inner.AddThemeConstantOverride("margin_right", 8);
            var inRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; inRow.AddThemeConstantOverride("separation", 6); inner.AddChild(inRow);
            var oppLogo = TeamLogo(Member(teams, opp), 18); oppLogo.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; inRow.AddChild(oppLogo);
            var oppShort = Label(GetText(Member(teams, opp), "short", opp), 12, Text); oppShort.AutowrapMode = TextServer.AutowrapMode.Off; oppShort.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; oppShort.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; oppShort.MouseFilter = Control.MouseFilterEnum.Ignore; inRow.AddChild(oppShort);
            var when = Label(isToday ? "СЕГОДНЯ" : next.Day == today + 1 ? "ЗАВТРА" : $"{next.Day - today} ДН.", 10, isToday ? Accent : Ice, true); when.AutowrapMode = TextServer.AutowrapMode.Off; when.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; when.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; when.MouseFilter = Control.MouseFilterEnum.Ignore; inRow.AddChild(when);
            // Measure natural container size cleanly (no magic char multipliers)
            chip.AddChild(inner); inner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var min = inner.GetCombinedMinimumSize();
            chip.CustomMinimumSize = new Vector2(Math.Max(88, min.X + 18), 32);
            chip.Pressed += () => navigate("overview");
        }
        int pending = Pending(state);
        var bell = IconButton("nav-bell", pending > 0 ? $"Входящие: {pending}" : "Входящие"); bell.Name = "CareerBell"; bell.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; bell.CustomMinimumSize = new Vector2(36, 32); MakeGhost(bell); tools.AddChild(bell);
        if (pending > 0)
        {
            var badge = Chip(pending.ToString(), Draw, 9); badge.MouseFilter = Control.MouseFilterEnum.Ignore; bell.AddChild(badge);
            badge.AddThemeStyleboxOverride("normal", UiTheme.Flat(Draw, 2, 4, 0)); badge.AddThemeColorOverride("font_color", Bg);
            badge.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight); badge.OffsetLeft = -16; badge.OffsetRight = -2; badge.OffsetTop = 2; badge.OffsetBottom = 15;
        }
        bell.Pressed += () => navigate("inbox");
        var gear = IconButton("settings", "Настройки"); gear.Name = "CareerSettings"; gear.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; gear.CustomMinimumSize = new Vector2(36, 32); MakeGhost(gear); tools.AddChild(gear);
        gear.Pressed += () => OpenSettings(gear);
        if (OS.HasFeature("pc"))
        {
            var full = IconButton("fullscreen", "Во весь экран"); full.Name = "CareerFullscreen"; full.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; full.CustomMinimumSize = new Vector2(36, 32); MakeGhost(full); tools.AddChild(full);
            full.TooltipText = "Во весь экран · F11"; full.Pressed += AppWindow.Toggle;
        }
        // Compact always-visible finance bar: club budget, payroll / limit, free space or debt.
        if (LegacyCapData.Read(state) is { } hdrCap)
        {
            double bud = Member(club, "budget").ValueKind == JsonValueKind.Number ? Member(club, "budget").GetDouble() : 0;
            double? clubCapVal = LegacyCapData.ClubCap(state);
            double? leagueCapVal = LegacyCapData.LeagueCap(state);
            bool hasClubCap = clubCapVal is double;
            double shownLimit = clubCapVal ?? hdrCap.Cap;
            double diff = shownLimit - hdrCap.TotalPayroll;
            bool over = diff < 0;
            var finSep = new Panel { CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore };
            finSep.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(1, 1, 1, .06f), 0, 0, 0)); rows.AddChild(finSep);
            var fin = new HFlowContainer { Name = "CareerFinanceBar" };
            fin.AddThemeConstantOverride("h_separation", 12); fin.AddThemeConstantOverride("v_separation", 2);
            rows.AddChild(fin);
            var bLbl = Label($"Бюджет клуба: {Money(bud)}", 11, StatIce, true); bLbl.AutowrapMode = TextServer.AutowrapMode.Off; fin.AddChild(bLbl);
            string limitText = hasClubCap
                ? $"Бюджет на игроков: {Money(hdrCap.TotalPayroll)} / {Money(shownLimit)}" + (leagueCapVal is double lc && lc > 0 && Math.Abs(lc - shownLimit) >= 1 ? $" (потолок лиги: {Money(lc)})" : "")
                : $"ФОТ / потолок лиги: {Money(hdrCap.TotalPayroll)} / {Money(hdrCap.Cap)}";
            var pLbl = Label(limitText, 11, over ? Loss : Text, true); pLbl.AutowrapMode = TextServer.AutowrapMode.Off; fin.AddChild(pLbl);
            string spTxt = over ? (hasClubCap ? $"ДОЛГ: −{Money(-diff)}" : $"Превыш.: +{Money(-diff)}") : $"Свободно: {Money(Math.Max(0, diff))}";
            var sLbl = Label(spTxt, 11, over ? Loss : StatGood, true); sLbl.AutowrapMode = TextServer.AutowrapMode.Off; fin.AddChild(sLbl);
        }
        return bell;
    }

    /// <summary>Stat (NHL 27 frosted metric tile): smooth 8 px radius, translucent slate-ice surface, subtle cyan top accent, uppercase micro-label, bold display figure.</summary>
    internal static PanelContainer Stat(string label, Control value, string sub, bool wrapSub = false)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        var boxStyle = UiTheme.Flat(new Color(Color.FromHtml("#101f33"), .82f), 8, 12, 9, new Color(1, 1, 1, .10f), 1);
        boxStyle.BorderWidthTop = 2; boxStyle.BorderColor = new Color(StatIce, .35f);
        card.AddThemeStyleboxOverride("panel", boxStyle);
        var box = new VBoxContainer(); box.AddThemeConstantOverride("separation", 2); card.AddChild(box);
        var top = Label(label.ToUpperInvariant(), 10, Muted); top.AutowrapMode = TextServer.AutowrapMode.Off; top.ClipText = true;
        if (UiTheme.Semibold != null) top.AddThemeFontOverride("font", UiTheme.Semibold);
        box.AddChild(top);
        box.AddChild(value);
        if (sub.Length > 0) { var note = Label(sub, 11, Muted); if (!wrapSub) { note.AutowrapMode = TextServer.AutowrapMode.Off; note.ClipText = true; note.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; } box.AddChild(note); }
        return card;
    }
    internal static Label StatValue(string text, Color? color = null)
    {
        var l = Label(text, 20, color ?? Text, true); l.AutowrapMode = TextServer.AutowrapMode.Off; l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; return l;
    }
    /// <summary>ResultPill: В… green, П red, the rest (ОТ/Б losses) amber.</summary>
    internal static Label ResultPill(string code)
    {
        var c = code.StartsWith("В", StringComparison.Ordinal) ? StatGood : code == "П" ? Loss : Draw;
        var pill = Chip(code, c, 10); pill.CustomMinimumSize = new Vector2(28, 20);
        pill.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(c, .16f), 2, 3, 0, new Color(c, .40f), 1));
        return pill;
    }
    /// <summary>The six cards on top of Dashboard.tsx: date, games, points, balance, form, budget.</summary>
    internal static GridContainer StatGrid(JsonElement state, int place, string conference)
    {
        int cols = DisplayServer.WindowGetSize().X >= 860 ? 3 : 2;
        var grid = new GridContainer { Name = "OverviewStats", Columns = cols, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8);
        string user = GetText(state, "userTeamId", ""); var club = Member(Member(state, "teams"), user); var r = Member(club, "record"); var league = Member(state, "league");
        int N(string k) => Int(r, k) ?? 0;
        string phase = GetText(state, "phase", ""); int day = Int(state, "day") ?? 0;
        grid.AddChild(Stat("Дата", StatValue(SeasonDateText(state)), phase == "playoffs" ? "Плей-офф" : phase == "offseason" ? "Межсезонье" : $"День {day + 1}"));
        grid.AddChild(Stat("Матчи", StatValue($"{N("gp")} / {Int(league, "gamesPerTeam") ?? 0}"), $"сезон {GetText(league, "season", "—")}"));
        grid.AddChild(Stat("Очки", StatValue(N("points").ToString(), StatIce), place > 0 ? $"{place}-е место, {conference}" : conference));
        grid.AddChild(Stat("Баланс", StatValue($"{N("w") + N("otw") + N("sow")}−{N("otl") + N("sol") + N("l")}"), $"ВО {N("otw")} · ВБ {N("sow")} · ПО {N("otl")}"));
        var form = new HBoxContainer { CustomMinimumSize = new Vector2(0, 27) }; form.AddThemeConstantOverride("separation", 4);
        var last = Member(r, "last"); var codes = last.ValueKind == JsonValueKind.Array ? last.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "").TakeLast(5).ToList() : new List<string>();
        foreach (var code in codes) { var pill = ResultPill(code); pill.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; form.AddChild(pill); }
        if (codes.Count == 0) form.AddChild(StatValue("—", Muted));
        string streakType = GetText(r, "streakType", ""); int streak = N("streak");
        grid.AddChild(Stat("Форма", form, streakType == "W" ? $"Победная серия: {streak}" : streakType.Length > 0 ? $"Серия поражений: {streak}" : "—"));
        var cap = LegacyCapData.Read(state);
        double? clubCapVal = LegacyCapData.ClubCap(state);
        bool hasClubCap = clubCapVal is double;
        double shownCap = clubCapVal ?? (cap?.Cap ?? 0);
        double diff = cap != null ? shownCap - cap.TotalPayroll : 0;
        bool over = cap != null && diff < 0;
        string budgetSub = cap == null ? "" : hasClubCap
            ? (over ? $"Бюджет на игроков · ДОЛГ −{Money(-diff)}" : $"Бюджет на игроков: {Money(cap.TotalPayroll)} / {Money(shownCap)}")
            : $"ФОТ {Money(cap.TotalPayroll)} / {Money(cap.Cap)}";
        grid.AddChild(Stat("Бюджет клуба", StatValue(Money(Long(club, "budget") ?? 0), over ? Loss : StatGood), budgetSub));
        return grid;
    }

    /// <summary>The settings sheet of the main menu over the current screen (App.tsx/Startup.tsx «Настройки»).</summary>
    internal static void OpenSettings(Control from)
    {
        var root = from.GetTree().Root; if (root.GetNodeOrNull("CareerSettingsSheet") != null) return;
        var sheet = new SettingsPreview { Name = "CareerSettingsSheet" }; root.AddChild(sheet);
        sheet.Closed += () => { if (GodotObject.IsInstanceValid(sheet)) { sheet.GetParent()?.RemoveChild(sheet); sheet.QueueFree(); } if (GodotObject.IsInstanceValid(from)) from.GrabFocus(); };
    }
    /// <summary>recentTeamForm (coaching.ts): the club's last eight played games.</summary>
    internal static (int Played, int Wins, int Gf, int Ga, bool Crisis) RecentForm(JsonElement state, string tid)
    {
        var games = new List<(int Day, int Id, JsonElement Game)>(); var schedule = Member(state, "schedule");
        if (schedule.ValueKind == JsonValueKind.Array)
            for (int d = 0; d < schedule.GetArrayLength(); d++)
                if (schedule[d].ValueKind == JsonValueKind.Array)
                    foreach (var g in schedule[d].EnumerateArray())
                        if (g.TryGetProperty("played", out var pl) && pl.ValueKind == JsonValueKind.True && Member(g, "result").ValueKind == JsonValueKind.Object && (GetText(g, "home", "") == tid || GetText(g, "away", "") == tid))
                            games.Add((Int(g, "day") ?? d, Int(g, "id") ?? 0, g));
        int wins = 0, gf = 0, ga = 0; var last = games.OrderBy(x => x.Day).ThenBy(x => x.Id).TakeLast(8).ToList();
        foreach (var (_, _, g) in last)
        {
            var r = Member(g, "result"); bool home = GetText(g, "home", "") == tid;
            int scored = Int(r, home ? "homeScore" : "awayScore") ?? 0, allowed = Int(r, home ? "awayScore" : "homeScore") ?? 0;
            gf += scored; ga += allowed; if (scored > allowed) wins++;
        }
        return (last.Count, wins, gf, ga, last.Count >= 5 && wins <= 1);
    }
    /// <summary>
    /// The head of Coaching.tsx: «Управление командой» with the form tag, the four cards (morale / trust, load,
    /// cohesion, system familiarity) and the staff's diagnosis of the last eight games.
    /// </summary>
    internal static Control ManagementSummary(JsonElement state)
    {
        string user = GetText(state, "userTeamId", ""); var team = Member(Member(state, "teams"), user); var m = Member(team, "management");
        var panel = new PanelContainer { Name = "ManagementSummary", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; panel.AddThemeStyleboxOverride("panel", Card());
        var body = new VBoxContainer(); body.AddThemeConstantOverride("separation", 10); panel.AddChild(body);
        var form = RecentForm(state, user);
        var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 10); body.AddChild(head);
        var pill = new Godot.Panel { CustomMinimumSize = new Vector2(4, 18), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        pill.AddThemeStyleboxOverride("panel", UiTheme.Flat(Accent, 2, 0, 0)); head.AddChild(pill);
        var titleLbl = Label("УПРАВЛЕНИЕ КОМАНДОЙ", 17, Text, true); titleLbl.AutowrapMode = TextServer.AutowrapMode.Off; titleLbl.ClipText = true; titleLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; titleLbl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; head.AddChild(titleLbl);
        var tag = Chip(form.Played > 0 ? $"{form.Wins} побед / {form.Played} матчей" : "Начало сезона", form.Crisis ? Loss : StatGood, 11); tag.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; head.AddChild(tag);
        double Num(string k) { var v = Member(m, k); return v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0; }
        var players = Member(state, "players"); var ids = Member(team, "players"); var morales = new List<double>();
        if (ids.ValueKind == JsonValueKind.Array)
            foreach (var id in ids.EnumerateArray())
            {
                var p = Member(players, id.ValueKind == JsonValueKind.String ? id.GetString() ?? "" : "");
                if (p.ValueKind != JsonValueKind.Object || (p.TryGetProperty("inVhl", out var vhl) && vhl.ValueKind == JsonValueKind.True)) continue;
                if (p.TryGetProperty("morale", out var mo) && mo.ValueKind == JsonValueKind.Number) morales.Add(mo.GetDouble());
            }
        double morale = morales.Count > 0 ? morales.Average() : 0, load = Num("load");
        int mCols = DisplayServer.WindowGetSize().X >= 860 ? 4 : 2;
        var grid = new GridContainer { Name = "ManagementStats", Columns = mCols, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Visible = m.ValueKind == JsonValueKind.Object };
        grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8); body.AddChild(grid);
        static string R(double v) => Math.Round(v, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);
        grid.AddChild(Stat("Мораль / доверие штабу", StatValue($"{R(morale)} / {R(Num("trust"))}"), "Влияют на атаку и оборону", true));
        grid.AddChild(Stat("Нагрузка команды", StatValue($"{R(load)} / 100", load > 60 ? Loss : StatGood), "Каждый матч +8; штраф выше 50", true));
        grid.AddChild(Stat("Сплочённость", StatValue($"{R(Num("cohesion"))} / 100"), "Победы и мероприятия укрепляют связи", true));
        grid.AddChild(Stat("Освоение системы", StatValue($"{R(Num("familiarity"))}%"), "+3 в календарный день после смены штаба", true));
        var hints = new List<string>();
        if (load > 60) hints.Add("Высокая нагрузка снижает игровые рейтинги. Дайте восстановление и ротируйте вратаря.");
        if (m.ValueKind == JsonValueKind.Object && (morale < 55 || Num("trust") < 45)) hints.Add("Команде не хватает уверенности: поддержка сейчас полезнее жёсткого разбора.");
        if (form.Played >= 5 && form.Gf < form.Played * 2) hints.Add("Меньше двух заброшенных за матч: попробуйте атакующий цикл или специалиста по атаке.");
        if (form.Played >= 5 && form.Ga > form.Played * 3) hints.Add("Больше трёх пропущенных за матч: оборонительная подготовка и разбор помогут сократить риск.");
        if (m.ValueKind == JsonValueKind.Object && Num("familiarity") < 80) hints.Add("Новый штаб ещё адаптируется. Частые перестановки снова замедлят освоение системы.");
        var note = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; note.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Panel2, .5f), UiTheme.RadiusSmall, 12, 10, Line, 1)); body.AddChild(note);
        var lines = new VBoxContainer(); lines.AddThemeConstantOverride("separation", 4); note.AddChild(lines);
        lines.AddChild(Label((form.Crisis ? "Кризис результатов. " : "Последние восемь матчей. ") + (form.Played > 0 ? $"{form.Wins} побед, {form.Played - form.Wins} поражений; шайбы {form.Gf}:{form.Ga}." : "Для диагностики сначала сыграйте несколько матчей."), 12, Text));
        foreach (var hint in hints) lines.AddChild(Label("• " + hint, 12, Muted));
        // coachingEffects (coaching.ts): staff 65% head / 35% assistant, the dressing room, load, adaptation, preparation
        var coaches = Member(team, "coaches");
        double attack = 0, defense = 0, special = 0, development = 1, goalie = 0;
        if (m.ValueKind == JsonValueKind.Object && coaches.ValueKind == JsonValueKind.Array && coaches.GetArrayLength() > 0)
        {
            double Skill(string key)
            {
                double Of(string role) { foreach (var c in coaches.EnumerateArray()) if (GetText(c, "role", "") == role) { var v = Member(c, key); return v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 65; } return 65; }
                return Of("head") * .65 + Of("assistant") * .35;
            }
            double mood = morales.Count > 0 ? morale : 65;
            double mental = (mood - 65) * .055 + (Num("cohesion") - 65) * .025 + (Num("trust") - 65) * .025;
            double overload = Math.Max(0, load - 50) * .07, adaptation = (100 - Num("familiarity")) * .035, prepared = Math.Min(1, Num("focusDays") / 3);
            var (fa, fd, fs) = GetText(m, "focus", "balanced") switch { "attack" => (3.0, -1.0, 0.0), "defense" => (-1.0, 3.0, 0.0), "special" => (-1.0, 0.0, .07), "recovery" => (-2.0, -1.0, 0.0), _ => (0.0, 0.0, 0.0) };
            attack = Math.Clamp((Skill("attack") - 65) * .09 + mental - overload - adaptation + fa * prepared, -8, 8);
            defense = Math.Clamp((Skill("defense") - 65) * .09 + mental - overload - adaptation + fd * prepared + (Num("disciplineDays") > 0 ? 2 : 0), -8, 8);
            special = Math.Clamp((Skill("special") - 65) * .002 + fs * prepared, -.08, .13);
            development = Math.Clamp(1 + (Skill("development") - 65) * .006, .85, 1.18);
            goalie = Math.Clamp((Skill("defense") - 65) * .025 - overload * .3, -1.5, 1);
        }
        static string Signed(double n) => (n >= 0 ? "+" : "") + n.ToString("0.0", CultureInfo.InvariantCulture);
        var effects = new HFlowContainer { Name = "CoachingEffects" }; effects.AddThemeConstantOverride("h_separation", 6); effects.AddThemeConstantOverride("v_separation", 6); body.AddChild(effects);
        foreach (var text in new[] { "Атака " + Signed(attack), "Оборона " + Signed(defense), "Спецбригады " + Signed(special * 100) + "%", "Развитие U23 ×" + development.ToString("0.00", CultureInfo.InvariantCulture), "Вратарь " + Signed(goalie) })
            effects.AddChild(Chip(text, Ice, 11));
        return panel;
    }
    /// <summary>One section button of the bottom bar / rail: icon over a short caption, ice when active.</summary>
    internal static Godot.Button NavButton(string id, string icon, string label)
    {
        var b = new Godot.Button { Name = "CareerPage_" + id, Text = label, Icon = Icon(icon), IconAlignment = HorizontalAlignment.Center, VerticalIconAlignment = VerticalAlignment.Top,
            ExpandIcon = false, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, FocusMode = Control.FocusModeEnum.All,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 58), TooltipText = label };
        b.AddThemeConstantOverride("icon_max_width", 20); b.AddThemeConstantOverride("h_separation", 2);
        b.AddThemeFontSizeOverride("font_size", 11); if (UiTheme.Semibold != null) b.AddThemeFontOverride("font", UiTheme.Semibold);
        SetNavActive(b, false);
        return b;
    }
    internal static void SetNavActive(Godot.Button b, bool on, bool gold = false)
    {
        var fg = on ? Colors.White : gold ? Gold : Muted;
        foreach (string k in new[] { "font_color", "font_focus_color", "icon_normal_color", "icon_focus_color" }) b.AddThemeColorOverride(k, fg);
        foreach (string k in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color" }) b.AddThemeColorOverride(k, on ? Colors.White : Text);
        // NHL 27 flat navigation tab: sharp 3 px electric cyan indicator bar along top edge, zero puffy rounded pills
        StyleBoxFlat Tab(Color fill, Color barColor, int barH)
        {
            var s = UiTheme.Flat(fill, 0, 4, 6, barColor, 0);
            s.BorderWidthTop = barH;
            return s;
        }
        b.AddThemeStyleboxOverride("normal", Tab(on ? new Color(Ice, .12f) : new Color(0, 0, 0, 0), on ? Ice : new Color(0, 0, 0, 0), on ? 3 : 0));
        b.AddThemeStyleboxOverride("hover", Tab(on ? new Color(Ice, .18f) : new Color(1, 1, 1, .05f), on ? Ice : new Color(1, 1, 1, .22f), on ? 3 : 2));
        b.AddThemeStyleboxOverride("pressed", Tab(new Color(Ice, .20f), Ice, 3));
        b.AddThemeStyleboxOverride("hover_pressed", Tab(new Color(Ice, .22f), Ice, 3));
        var focus = UiTheme.Flat(new Color(0, 0, 0, 0), 2, 4, 6, Ice, 2); b.AddThemeStyleboxOverride("focus", focus);
    }
}
