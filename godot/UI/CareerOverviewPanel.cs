using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Console-grade NHL 27-inspired franchise hub dashboard with our own original hockey-manager flair:
/// frosted slate-ice matchup hero card with large crisp SVG logos, responsive 2-column layout (action tiles +
/// recent results on the left, live conference standings sidebar + team leaders on the right), and clean
/// mobile stacking on narrow portrait screens.
/// </summary>
internal partial class CareerOverviewPanel : VBoxContainer
{
    private readonly JsonElement state;
    internal event Action<string>? Navigate;
    /// <summary>Simulation controls of the screen go here, right inside the hub.</summary>
    internal readonly VBoxContainer Actions = new() { Name = "OverviewActions", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private BoxContainer _hubCols = null!;
    private VBoxContainer _leftCol = null!, _rightCol = null!;
    internal CareerOverviewPanel(JsonElement state) { this.state = state; SizeFlagsHorizontal = SizeFlags.ExpandFill; }

    private static StyleBoxFlat FrostPanel(Color? border = null, int radius = 10, int padX = 14, int padY = 12, Color? tint = null)
    {
        return UiTheme.Flat(tint ?? new Color(Color.FromHtml("#0e1a2b"), .78f), radius, padX, padY, border ?? new Color(1, 1, 1, .12f), 1);
    }

    private Button TileButton(string name, string icon, string title, string subtitle, Color accent, bool featured = false, int badge = 0)
    {
        var b = new Button { Name = name, FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 74), TooltipText = title };
        var nStyle = FrostPanel(featured ? new Color(Ice, .85f) : new Color(1, 1, 1, .11f), 9, 12, 10, featured ? new Color(Color.FromHtml("#142840"), .88f) : new Color(Color.FromHtml("#101e31"), .78f));
        var hStyle = FrostPanel(accent, 9, 12, 10, new Color(accent, .16f));
        var pStyle = FrostPanel(accent, 9, 12, 10, new Color(accent, .24f));
        var fStyle = FrostPanel(Ice, 9, 12, 10, new Color(Ice, .12f)); fStyle.SetBorderWidthAll(2);
        b.AddThemeStyleboxOverride("normal", nStyle);
        b.AddThemeStyleboxOverride("hover", hStyle);
        b.AddThemeStyleboxOverride("pressed", pStyle);
        b.AddThemeStyleboxOverride("focus", fStyle);
        var inner = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        inner.AddThemeConstantOverride("separation", 4); b.AddChild(inner);
        inner.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        inner.OffsetLeft = 12; inner.OffsetRight = -12; inner.OffsetTop = 8; inner.OffsetBottom = -8;
        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; top.AddThemeConstantOverride("separation", 8); inner.AddChild(top);
        if (Icon(icon) is { } tex)
        {
            var ic = new TextureRect { Texture = tex, CustomMinimumSize = new Vector2(18, 18), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = accent, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            top.AddChild(ic);
        }
        var tLbl = Label(title.ToUpperInvariant(), 13, Text, true); tLbl.AutowrapMode = TextServer.AutowrapMode.Off; tLbl.ClipText = true; tLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; tLbl.SizeFlagsHorizontal = SizeFlags.ExpandFill; tLbl.MouseFilter = MouseFilterEnum.Ignore; top.AddChild(tLbl);
        if (badge > 0)
        {
            var ch = Chip(badge.ToString(), Gold, 10); ch.AddThemeStyleboxOverride("normal", UiTheme.Flat(Gold, 3, 5, 0)); ch.AddThemeColorOverride("font_color", Bg); ch.SizeFlagsVertical = SizeFlags.ShrinkCenter; top.AddChild(ch);
        }
        var sub = Label(subtitle, 11, Muted); sub.AutowrapMode = TextServer.AutowrapMode.Off; sub.ClipText = true; sub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; sub.MouseFilter = MouseFilterEnum.Ignore; inner.AddChild(sub);
        return b;
    }

    private void Link(Control parent, string label, string page)
    {
        var b = Button(label); b.Name = "Overview_" + page; b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        b.SizeFlagsHorizontal = SizeFlags.ExpandFill; b.CustomMinimumSize = new Vector2(0, 42);
        parent.AddChild(b); b.Pressed += () => Navigate?.Invoke(page);
    }

    private static PanelContainer RowStrip(int index, bool highlight = false)
    {
        var p = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        var s = UiTheme.Flat(highlight ? new Color(Ice, .16f) : index % 2 == 0 ? new Color(1, 1, 1, .035f) : new Color(0, 0, 0, .06f), 4, 10, 6, highlight ? new Color(Ice, .55f) : new Color(0, 0, 0, 0), 0);
        if (highlight) s.BorderWidthLeft = 3;
        p.AddThemeStyleboxOverride("panel", s);
        return p;
    }

    private void UpdateColumns()
    {
        if (_hubCols == null) return;
        bool wide = Size.X >= 740;
        _hubCols.Vertical = !wide;
        _leftCol.SizeFlagsStretchRatio = wide ? 1.55f : 1f;
        _rightCol.SizeFlagsStretchRatio = 1f;
        _rightCol.CustomMinimumSize = wide ? new Vector2(280, 0) : Vector2.Zero;
    }

    public override void _Ready()
    {
        Name = "CareerOverview"; AddThemeConstantOverride("separation", 12);
        var teams = Member(state, "teams"); string user = GetText(state, "userTeamId", ""); var club = Member(teams, user); int day = Int(state, "day") ?? 0;
        string Team(string id) => GetText(Member(teams, id), "name", id);
        string Short(string id) => GetText(Member(teams, id), "short", id);
        string Player(string id) => GetText(Member(Member(state, "players"), id), "name", id);
        string Rec(string id)
        {
            var rr = Member(Member(teams, id), "record");
            int w = (Int(rr, "w") ?? 0) + (Int(rr, "otw") ?? 0) + (Int(rr, "sow") ?? 0);
            int l = Int(rr, "l") ?? 0;
            int ot = (Int(rr, "otl") ?? 0) + (Int(rr, "sol") ?? 0);
            return $"{w}-{l}-{ot}";
        }
        var clubColor = Color.FromString(GetText(club, "primaryColor", ""), Ice);
        if (clubColor.Luminance < 0.08f) clubColor = Ice;

        var order = Member(state, "teamOrder"); var rankTeams = new Dictionary<string, Standings.Team>(); var ids = new List<string>();
        if (order.ValueKind == JsonValueKind.Array)
            foreach (var entry in order.EnumerateArray())
                if (entry.ValueKind == JsonValueKind.String)
                {
                    string id = entry.GetString() ?? ""; var t = Member(teams, id); var tr = Member(t, "record"); ids.Add(id);
                    rankTeams[id] = new Standings.Team(id, GetText(t, "conference", ""), new Standings.Record(Int(tr, "points") ?? 0, Int(tr, "w") ?? 0, Int(tr, "otw") ?? 0, Int(tr, "gf") ?? 0, Int(tr, "ga") ?? 0));
                }
        string conference = GetText(club, "conference", "");
        var confRanked = rankTeams.ContainsKey(user) ? Standings.Rank(ids, rankTeams, conference) : new List<Standings.Team>();
        int place = confRanked.FindIndex(x => x.Id == user) + 1;

        var schedule = Member(state, "schedule"); JsonElement upcoming = default; int upcomingDay = -1;
        var played = new List<(int Day, JsonElement Game)>();
        if (schedule.ValueKind == JsonValueKind.Array)
            for (int d = 0; d < schedule.GetArrayLength(); d++)
            {
                if (schedule[d].ValueKind != JsonValueKind.Array) continue;
                foreach (var g in schedule[d].EnumerateArray())
                    if (GetText(g, "home", "") == user || GetText(g, "away", "") == user)
                    {
                        if (Bool(g, "played")) played.Add((d, g));
                        else if (d >= day && upcomingDay < 0) { upcoming = g; upcomingDay = d; }
                    }
            }

        // ---- 1. HERO MATCHUP BANNER (inspired directly by NHL 27 Connected Franchise Play screen) ----
        var hero = new PanelContainer { Name = "OverviewHeroMatchup", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var hs = FrostPanel(new Color(clubColor, .50f), 12, 16, 14, new Color(Color.FromHtml("#0d1a2c"), .82f));
        hs.BorderWidthTop = 3;
        hero.AddThemeStyleboxOverride("panel", hs); AddChild(hero);
        if (upcomingDay < 0)
        {
            var emptyCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; emptyCol.AddThemeConstantOverride("separation", 6); hero.AddChild(emptyCol);
            var hRow = new HBoxContainer(); hRow.AddThemeConstantOverride("separation", 12); emptyCol.AddChild(hRow);
            var myLogo = CareerChrome.TeamLogo(club, 52); myLogo.SizeFlagsVertical = SizeFlags.ShrinkCenter; hRow.AddChild(myLogo);
            var myInfo = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; hRow.AddChild(myInfo);
            var mn = Label(Team(user).ToUpperInvariant(), 22, Text, true); mn.AutowrapMode = TextServer.AutowrapMode.Off; myInfo.AddChild(mn);
            myInfo.AddChild(Label(GetText(state, "phase", "") == "offseason" ? "Сезон завершён — перейдите к межсезонью." : "Предстоящих матчей клуба пока нет.", 12, Muted));
        }
        else
        {
            string home = GetText(upcoming, "home", ""), away = GetText(upcoming, "away", "");
            bool isToday = upcomingDay == day;
            var matchRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; matchRow.AddThemeConstantOverride("separation", 12); hero.AddChild(matchRow);

            var awayBox = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; awayBox.AddThemeConstantOverride("separation", 12); matchRow.AddChild(awayBox);
            var al = CareerChrome.TeamLogo(Member(teams, away), 58); al.SizeFlagsVertical = SizeFlags.ShrinkCenter; awayBox.AddChild(al);
            var at = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; at.AddThemeConstantOverride("separation", 0); awayBox.AddChild(at);
            var aEyebrow = Label(away == user ? "ВАШ КЛУБ · В ГОСТЯХ" : "В ГОСТЯХ", 9, away == user ? Ice : Muted, true); aEyebrow.AutowrapMode = TextServer.AutowrapMode.Off; at.AddChild(aEyebrow);
            var an = Label(Short(away).ToUpperInvariant(), 24, Text, true); an.AutowrapMode = TextServer.AutowrapMode.Off; at.AddChild(an);
            var asub = Label($"{Team(away)} · {Rec(away)}", 11, Muted); asub.AutowrapMode = TextServer.AutowrapMode.Off; asub.ClipText = true; asub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; at.AddChild(asub);

            var center = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, Alignment = BoxContainer.AlignmentMode.Center }; center.AddThemeConstantOverride("separation", 4); matchRow.AddChild(center);
            var vs = Label("VS", 22, Colors.White, true); vs.HorizontalAlignment = HorizontalAlignment.Center; vs.AutowrapMode = TextServer.AutowrapMode.Off; center.AddChild(vs);
            var whenChip = Chip(isToday ? "СЕГОДНЯ" : upcomingDay == day + 1 ? "ЗАВТРА" : $"ЧЕРЕЗ {upcomingDay - day} ДН.", isToday ? Accent : Ice, 10);
            whenChip.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(isToday ? Accent : Ice, .20f), 4, 8, 2, isToday ? Accent : Ice, 1));
            center.AddChild(whenChip);

            var homeBox = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; homeBox.AddThemeConstantOverride("separation", 12); matchRow.AddChild(homeBox);
            var ht = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; ht.AddThemeConstantOverride("separation", 0); homeBox.AddChild(ht);
            var hEyebrow = Label(home == user ? "ВАШ КЛУБ · ДОМА" : "ДОМА", 9, home == user ? Ice : Muted, true); hEyebrow.HorizontalAlignment = HorizontalAlignment.Right; hEyebrow.AutowrapMode = TextServer.AutowrapMode.Off; ht.AddChild(hEyebrow);
            var hn = Label(Short(home).ToUpperInvariant(), 24, Text, true); hn.HorizontalAlignment = HorizontalAlignment.Right; hn.AutowrapMode = TextServer.AutowrapMode.Off; ht.AddChild(hn);
            var hsub = Label($"{Team(home)} · {Rec(home)}", 11, Muted); hsub.HorizontalAlignment = HorizontalAlignment.Right; hsub.AutowrapMode = TextServer.AutowrapMode.Off; hsub.ClipText = true; hsub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; ht.AddChild(hsub);
            var hl = CareerChrome.TeamLogo(Member(teams, home), 58); hl.SizeFlagsVertical = SizeFlags.ShrinkCenter; homeBox.AddChild(hl);

            void FitHero()
            {
                if (!IsInstanceValid(al) || !IsInstanceValid(hl)) return;
                bool narrow = Size.X < 480;
                float ls = narrow ? 40 : 58;
                al.CustomMinimumSize = new Vector2(ls, ls); hl.CustomMinimumSize = new Vector2(ls, ls);
                asub.Visible = !narrow; hsub.Visible = !narrow;
                an.AddThemeFontSizeOverride("font_size", narrow ? 18 : 24);
                hn.AddThemeFontSizeOverride("font_size", narrow ? 18 : 24);
                vs.AddThemeFontSizeOverride("font_size", narrow ? 16 : 22);
            }
            Resized += FitHero;
            Callable.From(FitHero).CallDeferred();
        }

        // ---- 2. COMPACT METRIC GRID ----
        AddChild(CareerChrome.StatGrid(state, place, conference));

        // ---- 3. RESPONSIVE 2-COLUMN BROADCAST HUB (left = sim + tiles + results | right = live standings + leaders) ----
        _hubCols = new BoxContainer { Name = "OverviewHubColumns", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _hubCols.AddThemeConstantOverride("separation", 12); AddChild(_hubCols);
        _leftCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _leftCol.AddThemeConstantOverride("separation", 12); _hubCols.AddChild(_leftCol);
        _rightCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _rightCol.AddThemeConstantOverride("separation", 12); _hubCols.AddChild(_rightCol);

        // Simulation actions live in the left main column right above the quick-access tiles
        Actions.AddThemeConstantOverride("separation", 10); _leftCol.AddChild(Actions);

        int pending = Member(state, "press").ValueKind == JsonValueKind.Object ? 1 : 0;
        foreach (string key in new[] { "roomEvents", "offers", "rfaOffers" }) { var v = Member(state, key); if (v.ValueKind == JsonValueKind.Array) pending += v.GetArrayLength(); }
        var secBadges = CareerChrome.SectionBadges(state);

        // Frosted console hub tile grid (NHL 27 Connected Franchise tile grammar!)
        var tileGrid = new GridContainer { Name = "OverviewHubTiles", Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        tileGrid.AddThemeConstantOverride("h_separation", 8); tileGrid.AddThemeConstantOverride("v_separation", 8); _leftCol.AddChild(tileGrid);
        var tileDefs = new (string Page, string Icon, string Title, string Sub, Color Tone, bool Featured, int Badge)[]
        {
            ("inbox", "nav-bell", "Входящие", pending > 0 ? $"Ожидают решения: {pending}" : "Всё разобрано", pending > 0 ? Gold : Ice, pending > 0, pending),
            ("lineup", "nav-lines", "Звенья", "Сочетания и спецбригады", Ice, false, 0),
            ("manage", "nav-roster", "Управление", "Тактика, штаб, роли", Ice, false, 0),
            ("trades", "nav-trade", "Обмены", secBadges.Offers > 0 ? $"Предложений: {secBadges.Offers}" : "Торговый стол лиги", secBadges.Offers > 0 ? Accent : Ice, false, secBadges.Offers),
            ("schedule", "nav-calendar", "Календарь", $"День {day + 1} · матчи и протоколы", Ice, false, 0),
            ("club", "trophy", "Клуб", secBadges.Ltir > 0 ? $"Выход из ДСБТ: {secBadges.Ltir}" : "Инфраструктура и ФОТ", Gold, false, secBadges.Ltir),
        };
        foreach (var td in tileDefs)
        {
            var tile = TileButton("Overview_" + td.Page, td.Icon, td.Title, td.Sub, td.Tone, td.Featured, td.Badge);
            string target = td.Page; tile.Pressed += () => Navigate?.Invoke(target);
            tileGrid.AddChild(tile);
        }

        // Recent games strip
        var results = PanelBox(_leftCol, "Последние матчи");
        if (played.Count == 0) results.AddChild(Label("Сыгранных матчей пока нет.", 12, Muted));
        else
        {
            var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 3); results.AddChild(list);
            int idx = 0;
            foreach (var item in played.TakeLast(5).Reverse())
            {
                var g = item.Game; var result = Member(g, "result"); string home = GetText(g, "home", ""), away = GetText(g, "away", "");
                var h = Int(result, "homeScore"); var a = Int(result, "awayScore");
                bool isHome = home == user; int mine = (isHome ? h : a) ?? 0, theirs = (isHome ? a : h) ?? 0;
                bool won = h.HasValue && a.HasValue && mine > theirs;
                bool ot = Bool(result, "ot"), so = Bool(result, "so");
                string code = !h.HasValue || !a.HasValue ? "—" : won ? (so ? "ВБ" : ot ? "ВО" : "В") : (so ? "ПБ" : ot ? "ПО" : "П");
                string score = h.HasValue && a.HasValue ? $"{a}:{h}" + (so ? " Б" : ot ? " ОТ" : "") : "—";
                var strip = RowStrip(idx++); list.AddChild(strip);
                var r = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; r.AddThemeConstantOverride("separation", 8); strip.AddChild(r);
                var pill = CareerChrome.ResultPill(code); pill.SizeFlagsVertical = SizeFlags.ShrinkCenter; r.AddChild(pill);
                var dayLbl = Label($"Д{item.Day + 1}", 11, Muted); dayLbl.AutowrapMode = TextServer.AutowrapMode.Off; dayLbl.CustomMinimumSize = new Vector2(30, 0); dayLbl.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; dayLbl.VerticalAlignment = VerticalAlignment.Center; r.AddChild(dayLbl);
                var teamsLbl = Label($"{Short(away)} — {Short(home)}", 12, Text); teamsLbl.AutowrapMode = TextServer.AutowrapMode.Off; teamsLbl.ClipText = true; teamsLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; teamsLbl.VerticalAlignment = VerticalAlignment.Center; r.AddChild(teamsLbl);
                var scoreLbl = Label(score, 13, won ? CareerChrome.StatGood : Text, true); scoreLbl.AutowrapMode = TextServer.AutowrapMode.Off; scoreLbl.CustomMinimumSize = new Vector2(54, 0); scoreLbl.HorizontalAlignment = HorizontalAlignment.Right; scoreLbl.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; scoreLbl.VerticalAlignment = VerticalAlignment.Center; r.AddChild(scoreLbl);
            }
        }

        // ---- RIGHT SIDEBAR: LIVE CONFERENCE STANDINGS (directly inspired by NHL 27 Screenshot #1!) ----
        var standCard = new PanelContainer { Name = "OverviewStandings", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        standCard.AddThemeStyleboxOverride("panel", FrostPanel(new Color(1, 1, 1, .11f), 10, 12, 12, new Color(Color.FromHtml("#0d1a2c"), .78f)));
        _rightCol.AddChild(standCard);
        var standBody = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; standBody.AddThemeConstantOverride("separation", 6); standCard.AddChild(standBody);
        var sHead = new HBoxContainer(); sHead.AddThemeConstantOverride("separation", 8); standBody.AddChild(sHead);
        var sTitle = Label($"ТАБЛИЦА · {conference.ToUpperInvariant()}", 14, Text, true); sTitle.AutowrapMode = TextServer.AutowrapMode.Off; sTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill; sHead.AddChild(sTitle);
        var sOpen = Button("Вся"); sOpen.Name = "Overview_standings"; sOpen.CustomMinimumSize = new Vector2(52, 32); sOpen.Pressed += () => Navigate?.Invoke("standings"); sHead.AddChild(sOpen);

        var colHdr = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; colHdr.AddThemeConstantOverride("separation", 6); standBody.AddChild(colHdr);
        void ColH(string t, float w = 0, bool left = false) { var l = Label(t, 10, Muted, true); l.AutowrapMode = TextServer.AutowrapMode.Off; if (w > 0) { l.CustomMinimumSize = new Vector2(w, 0); l.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; l.HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right; } else { l.SizeFlagsHorizontal = SizeFlags.ExpandFill; } colHdr.AddChild(l); }
        ColH("#", 18, false); ColH("КЛУБ", 0, true); ColH("И", 22); ColH("О", 28);

        var topSlice = confRanked.Take(8).ToList();
        if (place > 8 && confRanked.Count >= place) { topSlice[7] = confRanked[place - 1]; }
        for (int i = 0; i < topSlice.Count; i++)
        {
            var st = topSlice[i]; int rk = confRanked.FindIndex(x => x.Id == st.Id) + 1;
            bool mine = st.Id == user;
            var rr = Member(Member(teams, st.Id), "record");
            var rowStrip = RowStrip(i, mine); standBody.AddChild(rowStrip);
            var r = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; r.AddThemeConstantOverride("separation", 6); rowStrip.AddChild(r);
            var rl = Label(rk.ToString(), 11, mine ? Ice : rk <= 8 ? Text : Muted, mine); rl.AutowrapMode = TextServer.AutowrapMode.Off; rl.CustomMinimumSize = new Vector2(18, 0); rl.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; rl.HorizontalAlignment = HorizontalAlignment.Right; rl.VerticalAlignment = VerticalAlignment.Center; r.AddChild(rl);
            var lg = CareerChrome.TeamLogo(Member(teams, st.Id), 18); lg.SizeFlagsVertical = SizeFlags.ShrinkCenter; r.AddChild(lg);
            var nl = Label(Short(st.Id), 12, mine ? Colors.White : Text, mine); nl.AutowrapMode = TextServer.AutowrapMode.Off; nl.ClipText = true; nl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; nl.VerticalAlignment = VerticalAlignment.Center; r.AddChild(nl);
            var gpl = Label((Int(rr, "gp") ?? 0).ToString(), 11, Muted); gpl.AutowrapMode = TextServer.AutowrapMode.Off; gpl.CustomMinimumSize = new Vector2(22, 0); gpl.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; gpl.HorizontalAlignment = HorizontalAlignment.Right; gpl.VerticalAlignment = VerticalAlignment.Center; r.AddChild(gpl);
            var ptl = Label((Int(rr, "points") ?? 0).ToString(), 12, mine ? Ice : Text, true); ptl.AutowrapMode = TextServer.AutowrapMode.Off; ptl.CustomMinimumSize = new Vector2(28, 0); ptl.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; ptl.HorizontalAlignment = HorizontalAlignment.Right; ptl.VerticalAlignment = VerticalAlignment.Center; r.AddChild(ptl);
        }

        // Team leaders card
        var leaders = PanelBox(_rightCol, "Лидеры клуба");
        var rows = LeagueLeaders.Rank(state, "skaters", "mine", "ALL", "points", 5);
        if (rows.Count == 0) leaders.AddChild(Label("Статистика появится после первых матчей.", 12, Muted));
        else
        {
            var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 3); leaders.AddChild(list);
            for (int i = 0; i < rows.Count; i++)
            {
                var p = rows[i]; var strip = RowStrip(i); list.AddChild(strip);
                var r = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; r.AddThemeConstantOverride("separation", 8); strip.AddChild(r);
                var rank = Label($"#{i + 1}", 12, i == 0 ? Gold : Muted, true); rank.AutowrapMode = TextServer.AutowrapMode.Off; rank.CustomMinimumSize = new Vector2(22, 0); rank.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; rank.VerticalAlignment = VerticalAlignment.Center; r.AddChild(rank);
                var name = Label(Player(p.Id), 12, Text); name.AutowrapMode = TextServer.AutowrapMode.Off; name.ClipText = true; name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; name.VerticalAlignment = VerticalAlignment.Center; r.AddChild(name);
                var ga = Label($"{LeagueLeaders.N(p.Stats, "goals"):0}+{LeagueLeaders.N(p.Stats, "assists"):0}", 11, Muted); ga.AutowrapMode = TextServer.AutowrapMode.Off; ga.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; ga.VerticalAlignment = VerticalAlignment.Center; r.AddChild(ga);
                var pts = Label($"{LeagueLeaders.Points(p):0}", 13, Ice, true); pts.AutowrapMode = TextServer.AutowrapMode.Off; pts.CustomMinimumSize = new Vector2(26, 0); pts.HorizontalAlignment = HorizontalAlignment.Right; pts.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; pts.VerticalAlignment = VerticalAlignment.Center; r.AddChild(pts);
            }
        }
        Link(leaders, "Лидеры лиги", "leaders");

        // Board & offseason footer card
        var board = Member(state, "board");
        var summary = PanelBox(_rightCol, "Правление");
        var boardRow = RowStrip(0); summary.AddChild(boardRow);
        var boardInner = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; boardInner.AddThemeConstantOverride("separation", 4); boardRow.AddChild(boardInner);
        boardInner.AddChild(Label($"Задача: {GetText(board, "text")}", 12, Text));
        var confChip = Chip($"ДОВЕРИЕ {Val(Int(board, "confidence"))}", Ice, 10); confChip.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; boardInner.AddChild(confChip);
        Link(summary, "Сезон и межсезонье", "offseason");

        Resized += UpdateColumns;
        Callable.From(UpdateColumns).CallDeferred();
    }
}
