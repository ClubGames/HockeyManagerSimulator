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
/// NHL 27-style franchise hub dashboard: sharp athletic metric grid, broadcast matchup card with logos &amp; VS,
/// structured recent-games strip with ResultPills and aligned tabular scores, leaderboard table with ranks,
/// and uniform equal-width action grids.
/// </summary>
internal partial class CareerOverviewPanel : VBoxContainer
{
    private readonly JsonElement state;
    internal event Action<string>? Navigate;
    /// <summary>Simulation controls of the screen go here, right under the stat cards (as on Dashboard.tsx).</summary>
    internal readonly VBoxContainer Actions = new() { Name = "OverviewActions", SizeFlagsHorizontal = SizeFlags.ExpandFill };
    internal CareerOverviewPanel(JsonElement state) { this.state = state; SizeFlagsHorizontal = SizeFlags.ExpandFill; }
    private void Link(Control parent, string label, string page)
    {
        var b = Button(label); b.Name = "Overview_" + page; b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        b.SizeFlagsHorizontal = SizeFlags.ExpandFill; b.CustomMinimumSize = new Vector2(0, 44);
        parent.AddChild(b); b.Pressed += () => Navigate?.Invoke(page);
    }
    private static PanelContainer RowStrip(int index)
    {
        var p = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        p.AddThemeStyleboxOverride("panel", UiTheme.Flat(index % 2 == 0 ? new Color(1, 1, 1, .032f) : new Color(0, 0, 0, .06f), 2, 10, 6));
        return p;
    }
    public override void _Ready()
    {
        Name = "CareerOverview"; AddThemeConstantOverride("separation", 10);
        var teams = Member(state, "teams"); string user = GetText(state, "userTeamId", ""); var club = Member(teams, user); int day = Int(state, "day") ?? 0;
        string Team(string id) => GetText(Member(teams, id), "name", id);
        string Short(string id) => GetText(Member(teams, id), "short", id);
        string Player(string id) => GetText(Member(Member(state, "players"), id), "name", id);

        var order = Member(state, "teamOrder"); var rankTeams = new Dictionary<string, Standings.Team>(); var ids = new List<string>();
        if (order.ValueKind == JsonValueKind.Array)
            foreach (var entry in order.EnumerateArray())
                if (entry.ValueKind == JsonValueKind.String)
                {
                    string id = entry.GetString() ?? ""; var t = Member(teams, id); var tr = Member(t, "record"); ids.Add(id);
                    rankTeams[id] = new Standings.Team(id, GetText(t, "conference", ""), new Standings.Record(Int(tr, "points") ?? 0, Int(tr, "w") ?? 0, Int(tr, "otw") ?? 0, Int(tr, "gf") ?? 0, Int(tr, "ga") ?? 0));
                }
        string conference = GetText(club, "conference", ""); int place = rankTeams.ContainsKey(user) ? Standings.Rank(ids, rankTeams, conference).FindIndex(x => x.Id == user) + 1 : 0;
        AddChild(CareerChrome.StatGrid(state, place, conference));
        Actions.AddThemeConstantOverride("separation", 10); AddChild(Actions);

        // Next game broadcast matchup card
        var today = PanelBox(this, "Ближайший матч"); var schedule = Member(state, "schedule"); JsonElement upcoming = default; int upcomingDay = -1;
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
        if (upcomingDay < 0)
            today.AddChild(Label(GetText(state, "phase", "") == "offseason" ? "Сезон завершён." : "Предстоящих матчей клуба пока нет.", 13, Muted));
        else
        {
            string home = GetText(upcoming, "home", ""), away = GetText(upcoming, "away", "");
            bool isToday = upcomingDay == day;
            var banner = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            var bs = UiTheme.Flat(new Color(isToday ? Accent : Ice, .08f), UiTheme.RadiusSmall, 12, 10, isToday ? Accent : Ice, 1);
            bs.BorderWidthLeft = 3;
            banner.AddThemeStyleboxOverride("panel", bs); today.AddChild(banner);
            var matchRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; matchRow.AddThemeConstantOverride("separation", 12); banner.AddChild(matchRow);

            var awayBox = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; awayBox.AddThemeConstantOverride("separation", 8); matchRow.AddChild(awayBox);
            var al = CareerChrome.TeamLogo(Member(teams, away), 34); al.SizeFlagsVertical = SizeFlags.ShrinkCenter; awayBox.AddChild(al);
            var at = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; at.AddThemeConstantOverride("separation", -2); awayBox.AddChild(at);
            var an = Label(Short(away).ToUpperInvariant(), 16, Text, true); an.AutowrapMode = TextServer.AutowrapMode.Off; at.AddChild(an);
            var asub = Label(Team(away), 11, Muted); asub.AutowrapMode = TextServer.AutowrapMode.Off; asub.ClipText = true; asub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; at.AddChild(asub);

            var center = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter }; center.AddThemeConstantOverride("separation", 2); matchRow.AddChild(center);
            var whenChip = Chip(isToday ? "СЕГОДНЯ" : $"ЧЕРЕЗ {upcomingDay - day} ДН.", isToday ? Accent : Ice, 10); center.AddChild(whenChip);
            var vs = Label("VS", 14, Muted, true); vs.HorizontalAlignment = HorizontalAlignment.Center; vs.AutowrapMode = TextServer.AutowrapMode.Off; center.AddChild(vs);

            var homeBox = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; homeBox.AddThemeConstantOverride("separation", 8); matchRow.AddChild(homeBox);
            var ht = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; ht.AddThemeConstantOverride("separation", -2); homeBox.AddChild(ht);
            var hn = Label(Short(home).ToUpperInvariant(), 16, Text, true); hn.HorizontalAlignment = HorizontalAlignment.Right; hn.AutowrapMode = TextServer.AutowrapMode.Off; ht.AddChild(hn);
            var hsub = Label(Team(home), 11, Muted); hsub.HorizontalAlignment = HorizontalAlignment.Right; hsub.AutowrapMode = TextServer.AutowrapMode.Off; hsub.ClipText = true; hsub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; ht.AddChild(hsub);
            var hl = CareerChrome.TeamLogo(Member(teams, home), 34); hl.SizeFlagsVertical = SizeFlags.ShrinkCenter; homeBox.AddChild(hl);

            today.AddChild(Label(isToday ? "Доступно управление скамейкой над вкладками или быстрая симуляция дня." : "Подготовьте состав и перейдите к матчу через симуляцию.", 12, Muted));
        }
        var links = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        links.AddThemeConstantOverride("h_separation", 8); links.AddThemeConstantOverride("v_separation", 8); today.AddChild(links);
        Link(links, "Календарь", "schedule"); Link(links, "Звенья", "lineup");

        // Season & board card
        var summary = PanelBox(this, "Сезон и правление");
        var cap = LegacyCapData.Read(state);
        var capRow = RowStrip(0); summary.AddChild(capRow);
        var capInner = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; capInner.AddThemeConstantOverride("separation", 8); capRow.AddChild(capInner);
        capInner.AddChild(Label("БЮДЖЕТ / ФОТ", 10, Muted, true));
        var capVal = Label($"{Money(Long(club, "budget"))}" + (cap != null ? $"  ·  {cap.TotalPayroll / 1e6:0.##} / {cap.Cap / 1e6:0.##} млн" + (cap.Over ? " · ПРЕВЫШЕНИЕ" : "") : ""), 12, cap?.Over == true ? Accent : Text);
        capVal.HorizontalAlignment = HorizontalAlignment.Right; capVal.AutowrapMode = TextServer.AutowrapMode.Off; capVal.ClipText = true; capVal.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; capInner.AddChild(capVal);
        var board = Member(state, "board");
        var boardRow = RowStrip(1); summary.AddChild(boardRow);
        var boardInner = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; boardInner.AddThemeConstantOverride("separation", 8); boardRow.AddChild(boardInner);
        boardInner.AddChild(Label($"Задача: {GetText(board, "text")}", 12, Muted));
        var confChip = Chip($"ДОВЕРИЕ {Val(Int(board, "confidence"))}", Ice, 10); confChip.SizeFlagsVertical = SizeFlags.ShrinkCenter; boardInner.AddChild(confChip);

        // Recent games table with ResultPills and aligned tabular scores
        var results = PanelBox(this, "Последние матчи клуба");
        if (played.Count == 0) results.AddChild(Label("Сыгранных матчей пока нет.", 12, Muted));
        else
        {
            var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 3); results.AddChild(list);
            int idx = 0;
            foreach (var item in played.TakeLast(6).Reverse())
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
                var teamsLbl = Label($"{Team(away)} — {Team(home)}", 12, Text); teamsLbl.AutowrapMode = TextServer.AutowrapMode.Off; teamsLbl.ClipText = true; teamsLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; teamsLbl.VerticalAlignment = VerticalAlignment.Center; r.AddChild(teamsLbl);
                var scoreLbl = Label(score, 13, won ? CareerChrome.StatGood : Text, true); scoreLbl.AutowrapMode = TextServer.AutowrapMode.Off; scoreLbl.CustomMinimumSize = new Vector2(54, 0); scoreLbl.HorizontalAlignment = HorizontalAlignment.Right; scoreLbl.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; scoreLbl.VerticalAlignment = VerticalAlignment.Center; r.AddChild(scoreLbl);
            }
        }
        Link(results, "Открыть календарь и протоколы", "schedule");

        // Team leaders leaderboard table
        var leaders = PanelBox(this, "Лидеры клуба");
        var rows = LeagueLeaders.Rank(state, "skaters", "mine", "ALL", "points", 5);
        if (rows.Count == 0) leaders.AddChild(Label("Статистика появится после первых матчей.", 12, Muted));
        else
        {
            var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 3); leaders.AddChild(list);
            for (int i = 0; i < rows.Count; i++)
            {
                var p = rows[i]; var strip = RowStrip(i); list.AddChild(strip);
                var r = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; r.AddThemeConstantOverride("separation", 10); strip.AddChild(r);
                var rank = Label($"#{i + 1}", 12, i == 0 ? Gold : Muted, true); rank.AutowrapMode = TextServer.AutowrapMode.Off; rank.CustomMinimumSize = new Vector2(24, 0); rank.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; rank.VerticalAlignment = VerticalAlignment.Center; r.AddChild(rank);
                var name = Label(Player(p.Id), 13, Text); name.AutowrapMode = TextServer.AutowrapMode.Off; name.ClipText = true; name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; name.VerticalAlignment = VerticalAlignment.Center; r.AddChild(name);
                var ga = Label($"{LeagueLeaders.N(p.Stats, "goals"):0}+{LeagueLeaders.N(p.Stats, "assists"):0}", 11, Muted); ga.AutowrapMode = TextServer.AutowrapMode.Off; ga.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; ga.VerticalAlignment = VerticalAlignment.Center; r.AddChild(ga);
                var pts = Label($"{LeagueLeaders.Points(p):0}", 14, Ice, true); pts.AutowrapMode = TextServer.AutowrapMode.Off; pts.CustomMinimumSize = new Vector2(28, 0); pts.HorizontalAlignment = HorizontalAlignment.Right; pts.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; pts.VerticalAlignment = VerticalAlignment.Center; r.AddChild(pts);
            }
        }
        Link(leaders, "Лидеры лиги", "leaders");

        // Tasks & quick management links in uniform 2×2 grid
        int pending = Member(state, "press").ValueKind == JsonValueKind.Object ? 1 : 0;
        foreach (string key in new[] { "roomEvents", "offers", "rfaOffers" }) { var v = Member(state, key); if (v.ValueKind == JsonValueKind.Array) pending += v.GetArrayLength(); }
        var tasks = PanelBox(this, "Решения и управление");
        tasks.AddChild(Label($"Пресс-конференция, предложения и раздевалка: {pending} ожидают решения.", 12, pending > 0 ? Ice : Muted));
        var nav = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        nav.AddThemeConstantOverride("h_separation", 8); nav.AddThemeConstantOverride("v_separation", 8); tasks.AddChild(nav);
        Link(nav, "Входящие", "inbox"); Link(nav, "Управление", "manage"); Link(nav, "Клуб и ФОТ", "club"); Link(nav, "Межсезонье", "offseason");
    }
}
