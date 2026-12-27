using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// TeamInfo.tsx TeamModal: the in-game club card opened by clicking a club. The header (emblem, city, conference, place,
/// points, last five games, И/В/П/Ш), the «Обзор» tab (teamInfo.ts clubProfile: strength by unit and its league rank, the staff,
/// squad facts and facilities, the five best players; clubLeaders; the next game and the games with your club) and the «Состав» tab.
/// Ratings of other clubs are shown as the scouts see them. Read-only.
/// </summary>
internal sealed partial class CareerTeamCard : Control
{
    private readonly JsonElement _state, _team, _teams, _players;
    private readonly string _id, _userId;
    private readonly Action<string>? _navigate;
    private readonly Action<string>? _openPlayer;
    private PanelContainer _panel = null!;
    private VBoxContainer _body = null!;
    private string _tab = "overview";
    private readonly Dictionary<string, Button> _tabs = new();

    internal CareerTeamCard(JsonElement state, string teamId, Action<string>? navigate, Action<string>? openPlayer = null)
    {
        _state = state; _id = teamId; _navigate = navigate; _openPlayer = openPlayer; _userId = GetText(state, "userTeamId", "");
        _teams = Member(state, "teams"); _players = Member(state, "players"); _team = Member(_teams, teamId);
        Name = "TeamCard"; MouseFilter = MouseFilterEnum.Stop;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private static string S(JsonElement o, string k) => GetText(o, k, "");
    private static double N(JsonElement o, string k) => Member(o, k) is { ValueKind: JsonValueKind.Number } v ? v.GetDouble() : 0;
    private static IEnumerable<string> Ids(JsonElement a) => a.ValueKind == JsonValueKind.Array ? a.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "") : Enumerable.Empty<string>();
    private static bool IsGoalie(JsonElement p) => S(p, "position") == "G";
    private static bool IsDefense(JsonElement p) => S(p, "position") == "D";
    private static bool IsForward(JsonElement p) => S(p, "position") is "C" or "LW" or "RW" or "F";
    private static bool Farm(JsonElement p) => Member(p, "inVhl").ValueKind == JsonValueKind.True;
    private List<(string Id, JsonElement P)> Roster(JsonElement team) => Ids(Member(team, "players")).Select(id => (id, p: Member(_players, id))).Where(x => x.p.ValueKind == JsonValueKind.Object).ToList();

    /// <summary>teamInfo.ts clubStrength: best 12 skaters + best goalie of the main roster.</summary>
    private int Strength(JsonElement team)
    {
        var main = Roster(team).Where(x => !Farm(x.P)).ToList();
        var all = main.Where(x => !IsGoalie(x.P)).Select(x => N(x.P, "overall")).OrderByDescending(v => v).Take(12).ToList();
        var g = main.Where(x => IsGoalie(x.P)).Select(x => N(x.P, "overall")).OrderByDescending(v => v).Take(1);
        all.AddRange(g);
        return all.Count > 0 ? (int)Math.Round(all.Sum() / all.Count, MidpointRounding.AwayFromZero) : 0;
    }

    public override void _Ready()
    {
        var dim = new ColorRect { Color = new Color(0, 0, 0, .62f), MouseFilter = MouseFilterEnum.Stop }; dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(dim);
        dim.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Close(); };
        _panel = new PanelContainer { Name = "TeamCardPanel" };
        var cardClubColor = Color.FromString(S(_team, "primaryColor"), Ice); if (cardClubColor.Luminance < 0.08f) cardClubColor = Ice;
        var cardStyle = UiTheme.Flat(new Color(Color.FromHtml("#0c1828"), .97f), 12, 0, 0, new Color(1, 1, 1, .14f), 1); cardStyle.BorderWidthTop = 3; cardStyle.BorderColor = cardClubColor;
        _panel.AddThemeStyleboxOverride("panel", cardStyle); AddChild(_panel);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; _panel.AddChild(scroll);
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, 16);
        scroll.AddChild(margin);
        _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _body.AddThemeConstantOverride("separation", 12); margin.AddChild(_body);
        Resized += Place; Place(); Build();
        Callable.From(GrabFirst).CallDeferred();
    }
    private void GrabFirst() { if (FindChild("TeamCardClose", true, false) is Button b && IsInsideTree()) b.GrabFocus(); }
    private void Place()
    {
        float w = Math.Min(760, Size.X - 16), h = Math.Max(200, Size.Y - (Size.Y > 600 ? 64 : 16));
        _panel.Size = new Vector2(w, h); _panel.Position = new Vector2((Size.X - w) / 2, (Size.Y - h) / 2);
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel")) { GetViewport()?.SetInputAsHandled(); Close(); }
    }
    internal void Close() { if (IsInstanceValid(this)) QueueFree(); }

    private void Build()
    {
        foreach (Node c in _body.GetChildren()) { _body.RemoveChild(c); c.QueueFree(); }
        if (_team.ValueKind != JsonValueKind.Object) { _body.AddChild(Label("Клуб не найден в сохранении", 13, Muted)); Footer(); return; }
        Header(); Tabs();
        if (_tab == "overview") Overview(); else RosterTab();
        Footer();
    }

    private void Header()
    {
        var head = new HFlowContainer { Name = "TeamCardHead" }; head.AddThemeConstantOverride("h_separation", 14); head.AddThemeConstantOverride("v_separation", 10); _body.AddChild(head);
        var logo = CareerChrome.TeamLogo(_team, 64); logo.SizeFlagsVertical = SizeFlags.ShrinkBegin; head.AddChild(logo);
        var info = new VBoxContainer { CustomMinimumSize = new Vector2(180, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill }; info.AddThemeConstantOverride("separation", 4); head.AddChild(info);
        var name = Label(S(_team, "name").ToUpperInvariant(), 24, Text, true); name.Name = "TeamCardName"; info.AddChild(name);
        string division = S(_team, "division");
        info.AddChild(Label($"{S(_team, "city")} · конференция «{S(_team, "conference")}»" + (division.Length > 0 ? $" · дивизион {division}" : ""), 12, Muted));
        var tags = new HFlowContainer(); tags.AddThemeConstantOverride("h_separation", 6); tags.AddThemeConstantOverride("v_separation", 4); info.AddChild(tags);
        if (_id == _userId) tags.AddChild(Chip("Ваш клуб", Good, 11));
        var r = Member(_team, "record");
        tags.AddChild(Chip($"{ConferencePlace()}-е место · {N(r, "points"):0} очк.", Ice, 11));
        var last = Member(r, "last");
        if (N(r, "gp") > 0 && last.ValueKind == JsonValueKind.Array)
        {
            var form = new HBoxContainer { Name = "TeamCardForm", TooltipText = "Последние матчи" }; form.AddThemeConstantOverride("separation", 3);
            foreach (var x in last.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString() ?? "").TakeLast(5))
            {
                var tone = x.StartsWith("В") ? Good : x == "П" ? Accent : Gold;
                var sq = new Godot.Panel { CustomMinimumSize = new Vector2(11, 11), SizeFlagsVertical = SizeFlags.ShrinkCenter, TooltipText = x };
                sq.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(tone, .85f), 2, 0, 0)); form.AddChild(sq);
            }
            tags.AddChild(form);
        }
        var boxes = new HBoxContainer { Name = "TeamCardRecord" }; boxes.AddThemeConstantOverride("separation", 6); head.AddChild(boxes);
        foreach (var (l, v) in new[] { ("И", $"{N(r, "gp"):0}"), ("В", $"{N(r, "w") + N(r, "otw") + N(r, "sow"):0}"), ("П", $"{N(r, "l") + N(r, "otl") + N(r, "sol"):0}"), ("Ш", $"{N(r, "gf"):0}:{N(r, "ga"):0}") })
        {
            var cell = new PanelContainer { CustomMinimumSize = new Vector2(48, 0) }; cell.AddThemeStyleboxOverride("panel", UiTheme.Flat(UiTheme.Surface2, UiTheme.RadiusSmall, 8, 4, Line, 1)); boxes.AddChild(cell);
            var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 0); cell.AddChild(col);
            var value = Label(v, 16, Text, true); value.HorizontalAlignment = HorizontalAlignment.Center; value.AutowrapMode = TextServer.AutowrapMode.Off; col.AddChild(value);
            var cap = Label(l, 10, Muted); cap.HorizontalAlignment = HorizontalAlignment.Center; col.AddChild(cap);
        }
    }

    /// <summary>The place in the conference (state.ts rankConference with the Standings comparer).</summary>
    private int ConferencePlace()
    {
        string conf = S(_team, "conference"); var rows = new Dictionary<string, Standings.Team>();
        var order = Ids(Member(_state, "teamOrder")).ToList();
        foreach (string id in order)
        {
            var t = Member(_teams, id); var r = Member(t, "record");
            rows[id] = new Standings.Team(id, S(t, "conference"), new Standings.Record(N(r, "points"), N(r, "w"), N(r, "otw"), N(r, "gf"), N(r, "ga")));
        }
        try { return Standings.Rank(order, rows, conf).FindIndex(t => t.Id == _id) + 1; } catch { return 0; }
    }

    private void Tabs()
    {
        var bar = new HBoxContainer { Name = "TeamCardTabs" }; bar.AddThemeConstantOverride("separation", 6); _body.AddChild(bar); _tabs.Clear();
        foreach (var (k, l) in new[] { ("overview", "Обзор"), ("roster", $"Состав ({Ids(Member(_team, "players")).Count()})") })
        {
            var b = Button(l); b.Name = "TeamCardTab_" + k; string key = k; b.Pressed += () => { _tab = key; Build(); }; bar.AddChild(b); _tabs[k] = b;
            CareerPlayerList.Tab(b, k == _tab, Accent);
        }
    }

    private VBoxContainer Section(Control parent, string title, string name)
    {
        var box = new VBoxContainer { Name = name, SizeFlagsHorizontal = SizeFlags.ExpandFill }; box.AddThemeConstantOverride("separation", 6); parent.AddChild(box);
        var cap = Label(title.ToUpperInvariant(), 11, Muted); cap.AutowrapMode = TextServer.AutowrapMode.Off; box.AddChild(cap); return box;
    }
    private HFlowContainer Columns(string name)
    {
        // two columns on a wide card, one on a phone (each section asks for 300 px)
        var flow = new HFlowContainer { Name = name, SizeFlagsHorizontal = SizeFlags.ExpandFill }; flow.AddThemeConstantOverride("h_separation", 18); flow.AddThemeConstantOverride("v_separation", 14); _body.AddChild(flow); return flow;
    }
    private VBoxContainer Column(HFlowContainer flow)
    {
        var col = new VBoxContainer { CustomMinimumSize = new Vector2(Math.Min(320, Math.Max(240, _panel.Size.X - 48)), 0), SizeFlagsHorizontal = SizeFlags.ExpandFill }; col.AddThemeConstantOverride("separation", 14); flow.AddChild(col); return col;
    }

    private string RatingOf(string id, JsonElement p) => CareerPlayerList.Rating(_state, id, p, _id == _userId);
    private static Label Cell(string text, int size, Color color, bool right = false)
    {
        var l = Label(text, size, color); l.AutowrapMode = TextServer.AutowrapMode.Off; if (right) l.HorizontalAlignment = HorizontalAlignment.Right; return l;
    }
    private static Label Fill(string text, int size, Color color)
    {
        var l = Cell(text, size, color); l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.SizeFlagsHorizontal = SizeFlags.ExpandFill; return l;
    }

    private void Overview()
    {
        var roster = Roster(_team); var main = roster.Where(x => !Farm(x.P)).ToList();
        int strength = Strength(_team);
        int rank = 1 + Ids(Member(_state, "teamOrder")).Count(t => t != _id && Strength(Member(_teams, t)) > strength);
        int Avg(Func<JsonElement, bool> f, int n) { var xs = main.Where(x => f(x.P)).Select(x => N(x.P, "overall")).OrderByDescending(v => v).Take(n).ToList(); return xs.Count > 0 ? (int)Math.Round(xs.Average(), MidpointRounding.AwayFromZero) : 0; }
        int attack = Avg(IsForward, 9), defense = Avg(IsDefense, 6), goalie = (int)main.Where(x => IsGoalie(x.P)).Select(x => N(x.P, "overall")).DefaultIfEmpty(0).Max();

        var flow = Columns("TeamCardOverview"); var left = Column(flow); var right = Column(flow);
        var units = Section(left, $"Сила состава · №{rank} в лиге", "TeamCardStrength");
        foreach (var (l, v) in new[] { ("Атака", attack), ("Оборона", defense), ("Вратарь", goalie) })
        {
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8); units.AddChild(row);
            var name = Cell(l, 12, Muted); name.CustomMinimumSize = new Vector2(64, 0); row.AddChild(name);
            var bar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = Math.Clamp((v - 55) * 2.5, 0, 100), ShowPercentage = false, CustomMinimumSize = new Vector2(0, 7), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var tone = v >= 80 ? Color.FromHtml("#E5323E") : v >= 76 ? Color.FromHtml("#8FD8F0") : Color.FromHtml("#93A4BC");
            bar.AddThemeStyleboxOverride("background", UiTheme.Flat(UiTheme.Surface2, 3, 0, 0)); bar.AddThemeStyleboxOverride("fill", UiTheme.Flat(tone, 3, 0, 0)); row.AddChild(bar);
            var value = Cell(v > 0 ? v.ToString() : "—", 12, Text, true); value.CustomMinimumSize = new Vector2(28, 0); row.AddChild(value);
        }

        var staff = Section(left, "Тренерский штаб", "TeamCardStaff");
        var coaches = Member(_team, "coaches");
        var list = coaches.ValueKind == JsonValueKind.Array ? coaches.EnumerateArray().Where(c => c.ValueKind == JsonValueKind.Object).OrderByDescending(c => S(c, "role") == "head").ToList() : new List<JsonElement>();
        if (list.Count == 0) staff.AddChild(Label("Вакансия", 12, Muted));
        foreach (var c in list)
        {
            string role = S(c, "role") == "head" ? (Member(c, "acting").ValueKind == JsonValueKind.True ? "И.о. главного тренера" : "Главный тренер") : "Ассистент";
            string profile = S(c, "label"); if (profile.Length == 0) profile = S(c, "profile") switch { "balanced" => "Системный", "attack" => "Атакующий", "defense" => "Оборонительный", "development" => "Наставник", "motivator" => "Мотиватор", var x => x };
            var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 0); staff.AddChild(col);
            col.AddChild(Fill(S(c, "name"), 13, Text)); col.AddChild(Fill(role + " · " + profile, 11, Muted));
        }

        var club = Section(left, "Клуб", "TeamCardClub");
        var facts = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill }; facts.AddThemeConstantOverride("h_separation", 16); facts.AddThemeConstantOverride("v_separation", 3); club.AddChild(facts);
        void Fact(string k, string v, Color? tone = null) { facts.AddChild(Fill(k, 12, Muted)); facts.AddChild(Cell(v, 12, tone ?? Text, true)); }
        int farm = roster.Count - main.Count; string farmName = S(Member(_state, "league"), "farmName"); if (farmName.Length == 0) farmName = "ВХЛ";
        Fact("Игроков", main.Count + (farm > 0 ? $" + {farm} {farmName}" : ""));
        Fact("Средний возраст", main.Count > 0 ? (Math.Round(main.Average(x => N(x.P, "age")) * 10, MidpointRounding.AwayFromZero) / 10).ToString("0.#", CultureInfo.InvariantCulture) : "0");
        Fact("Молодёжь U23", main.Count(x => N(x.P, "age") <= 23).ToString());
        Fact("Легионеры", main.Count(x => NationalityRules.IsLegionnaire(S(x.P, "country"))).ToString());
        var cap = LegacyCapData.Read(_state, _id);
        double? clubCapVal = LegacyCapData.ClubCap(_state, _id);
        double clubOrLeagueCap = cap?.Cap ?? N(Member(_state, "league"), "salaryCap");
        if (cap != null)
        {
            double shownCap = clubCapVal ?? (clubOrLeagueCap > 0 ? clubOrLeagueCap : cap.Cap);
            double diff = shownCap - cap.TotalPayroll;
            bool over = diff < 0;
            Fact(clubCapVal != null ? "Бюджет на игроков" : "ФОТ", CareerChrome.Money(cap.TotalPayroll) + (shownCap > 0 ? " / " + CareerChrome.Money(shownCap) : ""), shownCap > 0 && over ? Accent : Text);
            if (clubCapVal != null)
                Fact(over ? "Долг по з/п" : "Свободно (з/п)", (over ? "−" : "") + CareerChrome.Money(Math.Abs(diff)), over ? Accent : Good);
        }
        Fact("Бюджет", CareerChrome.Money(N(_team, "budget")));
        string captain = S(_team, "captainId"); if (captain.Length > 0 && Member(_players, captain).ValueKind == JsonValueKind.Object) Fact("Капитан", S(Member(_players, captain), "name"));
        var fac = Member(_team, "facilities");
        if (fac.ValueKind == JsonValueKind.Object)
        {
            var chips = new HFlowContainer(); chips.AddThemeConstantOverride("h_separation", 4); chips.AddThemeConstantOverride("v_separation", 4); club.AddChild(chips);
            foreach (var (k, l) in new[] { ("arena", "Арена"), ("medical", "Медцентр"), ("academy", "Академия"), ("scouting", "Скаутинг") }) chips.AddChild(Chip($"{l} {N(fac, k):0}/5", Muted, 10));
        }

        var stars = Section(right, "Лучшие игроки", "TeamCardStars");
        foreach (var (id, p) in main.OrderByDescending(x => N(x.P, "overall")).Take(5)) stars.AddChild(PlayerLine(id, p, $"№{N(p, "number"):0} · {N(p, "age"):0} л. · {S(p, "country")}"));

        // clubLeaders: points among skaters, the two goalies with most games
        var leaders = Section(right, "Лидеры сезона", "TeamCardLeaders");
        JsonElement St(JsonElement p) => Member(p, "stats");
        var scorers = roster.Where(x => !IsGoalie(x.P) && N(St(x.P), "gp") > 0).OrderByDescending(x => N(St(x.P), "goals") + N(St(x.P), "assists")).ThenByDescending(x => N(St(x.P), "goals")).Take(5).ToList();
        var goalies = roster.Where(x => IsGoalie(x.P) && N(St(x.P), "gp") > 0 && N(St(x.P), "shotsAgainst") > 0).OrderByDescending(x => N(St(x.P), "gp")).Take(2).ToList();
        if (scorers.Count == 0) leaders.AddChild(Label("Сезон ещё не начался.", 12, Muted));
        else
        {
            foreach (var (id, p) in scorers) leaders.AddChild(StatLine(S(p, "name"), $"{N(St(p), "goals"):0}+{N(St(p), "assists"):0}", $"{N(St(p), "goals") + N(St(p), "assists"):0}"));
            foreach (var (id, p) in goalies) leaders.AddChild(StatLine(S(p, "name"), $"{N(St(p), "gp"):0} и.", (N(St(p), "saves") / N(St(p), "shotsAgainst") * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%"));
        }

        Calendar(right);
    }

    private Control StatLine(string name, string mid, string value)
    {
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8);
        row.AddChild(Fill(name, 12, Text)); row.AddChild(Cell(mid, 12, Muted, true));
        var v = Cell(value, 12, Text, true); v.CustomMinimumSize = new Vector2(48, 0); row.AddChild(v); return row;
    }

    private Control PlayerLine(string id, JsonElement p, string sub)
    {
        var row = new HBoxContainer { Name = "TeamCardPlayer" }; row.AddThemeConstantOverride("separation", 8);
        var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore }; info.AddThemeConstantOverride("separation", 0);
        info.AddChild(Fill(S(p, "name"), 13, Farm(p) ? Muted : Text)); info.AddChild(Fill(sub, 11, Muted));
        if (_openPlayer != null)
        {
            var hit = new Godot.Button { Flat = true, FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 38) };
            hit.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(0, 0, 0, 0), 4, 2, 2));
            hit.AddThemeStyleboxOverride("hover", UiTheme.Flat(new Color(1, 1, 1, .06f), 4, 2, 2));
            hit.AddThemeStyleboxOverride("pressed", UiTheme.Flat(new Color(Ice, .14f), 4, 2, 2));
            hit.AddChild(info); info.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            string pid = id; hit.Pressed += () => { var open = _openPlayer; Close(); open(pid); };
            row.AddChild(hit);
        }
        else row.AddChild(info);
        row.AddChild(CareerPlayerList.PosBadge(S(p, "position")));
        var ov = Cell(RatingOf(id, p), 13, Ice, true); ov.CustomMinimumSize = new Vector2(48, 0); ov.VerticalAlignment = VerticalAlignment.Center; row.AddChild(ov);
        return row;
    }

    /// <summary>The next game, and for another club every game with yours (played ones with the score from your side).</summary>
    private void Calendar(VBoxContainer parent)
    {
        bool user = _id == _userId;
        var box = Section(parent, user ? "Календарь" : "Встречи с вашим клубом", "TeamCardCalendar");
        var schedule = Member(_state, "schedule"); int today = (int)N(_state, "day");
        var days = schedule.ValueKind == JsonValueKind.Array ? schedule.EnumerateArray().ToList() : new List<JsonElement>();
        int firstPlayoff = days.FindIndex(d => d.ValueKind == JsonValueKind.Array && d.EnumerateArray().Any(g => S(g, "kind") == "playoff"));
        int regular = firstPlayoff < 0 ? days.Count : firstPlayoff;
        string season = S(Member(_state, "league"), "season"); int year = season.Length >= 4 && int.TryParse(season[..4], out int y) && y is >= 1 and <= 9900 ? y : 2025;
        string Date(int day) => LegacySchedulePanel.SeasonDate(day, regular, year).ToString("d MMM", CultureInfo.GetCultureInfo("ru-RU"));
        string Short(string id) { var t = Member(_teams, id); var s = S(t, "short"); return s.Length > 0 ? s : S(t, "name"); }
        var games = new List<(int Day, JsonElement G)>();
        for (int d = 0; d < days.Count; d++) if (days[d].ValueKind == JsonValueKind.Array) foreach (var g in days[d].EnumerateArray()) if (S(g, "home") == _id || S(g, "away") == _id) games.Add((d, g));
        bool Played(JsonElement g) => Member(g, "played").ValueKind == JsonValueKind.True;
        var next = games.FirstOrDefault(x => !Played(x.G) && x.Day >= today);
        int shown = 0;
        if (next.G.ValueKind == JsonValueKind.Object)
        {
            string opp = S(next.G, "home") == _id ? S(next.G, "away") : S(next.G, "home");
            var row = new HBoxContainer { Name = "TeamCardNext" }; row.AddThemeConstantOverride("separation", 8); box.AddChild(row);
            var k = Cell("След. матч", 12, Muted); k.CustomMinimumSize = new Vector2(84, 0); row.AddChild(k);
            var logo = CareerChrome.TeamLogo(Member(_teams, opp), 18); logo.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(logo);
            row.AddChild(Fill((S(next.G, "home") == _id ? "дома" : "в гостях") + " · " + Short(opp), 12, Text)); row.AddChild(Cell(Date(next.Day), 12, Muted, true)); shown++;
        }
        if (!user)
            foreach (var (day, g) in games.Where(x => S(x.G, "home") == _userId || S(x.G, "away") == _userId))
            {
                var row = new HBoxContainer { Name = "TeamCardVsUser" }; row.AddThemeConstantOverride("separation", 8); box.AddChild(row); shown++;
                var d = Cell(Date(day), 12, Muted); d.CustomMinimumSize = new Vector2(84, 0); row.AddChild(d);
                row.AddChild(Fill($"{Short(S(g, "home"))} — {Short(S(g, "away"))}", 12, Text));
                var res = Member(g, "result");
                if (Played(g) && res.ValueKind == JsonValueKind.Object)
                {
                    bool home = S(g, "home") == _userId; int hs = (int)N(res, "homeScore"), aw = (int)N(res, "awayScore");
                    int us = home ? hs : aw, them = home ? aw : hs;
                    string extra = Member(res, "so").ValueKind == JsonValueKind.True ? " Б" : Member(res, "ot").ValueKind == JsonValueKind.True ? " ОТ" : "";
                    row.AddChild(Cell($"{us}:{them}{extra}", 12, us > them ? Good : Accent, true));
                }
                else row.AddChild(Cell("—", 12, Muted, true));
            }
        if (shown == 0) box.AddChild(Label("Матчей нет.", 12, Muted));
    }

    private void RosterTab()
    {
        var roster = Roster(_team); string farmName = S(Member(_state, "league"), "farmName"); if (farmName.Length == 0) farmName = "ВХЛ";
        var host = new VBoxContainer { Name = "TeamCardRoster" }; host.AddThemeConstantOverride("separation", 14); _body.AddChild(host);
        foreach (var (title, f) in new (string, Func<JsonElement, bool>)[] { ("Нападающие", IsForward), ("Защитники", IsDefense), ("Вратари", IsGoalie) })
        {
            var group = roster.Where(x => f(x.P)).OrderBy(x => Farm(x.P)).ThenByDescending(x => N(x.P, "overall")).ToList();
            if (group.Count == 0) continue;
            var box = Section(host, title, "TeamCardGroup");
            foreach (var (id, p) in group)
                box.AddChild(PlayerLine(id, p, $"№{N(p, "number"):0} · {N(p, "age"):0} л." + (Farm(p) ? " · " + farmName : "") + (Member(p, "injury").ValueKind == JsonValueKind.Object ? " · травма" : "")));
        }
    }

    private void Footer()
    {
        var bar = new HFlowContainer { Name = "TeamCardActions" }; bar.AddThemeConstantOverride("h_separation", 8); bar.AddThemeConstantOverride("v_separation", 8); _body.AddChild(bar);
        if (_id != _userId && _navigate != null)
        {
            var trade = Button("⇄ Обмен с клубом"); trade.Name = "TeamCardTrade"; MakePrimary(trade); bar.AddChild(trade);
            trade.Pressed += () => { var go = _navigate; Close(); go("trades"); };
        }
        if (_navigate != null) { var table = Button("Таблица"); table.Name = "TeamCardStandings"; bar.AddChild(table); table.Pressed += () => { var go = _navigate; Close(); go("standings"); }; }
        var close = Button("Закрыть"); close.Name = "TeamCardClose"; MakeGhost(close); bar.AddChild(close); close.Pressed += Close;
    }

    /// <summary>Smoke: the header, both tabs and the closing.</summary>
    internal void Smoke()
    {
        if (FindChild("TeamCardName", true, false) is not Label name || name.Text != S(_team, "name").ToUpperInvariant()) throw new Exception("Team card name differs");
        if (FindChild("TeamCardStrength", true, false) == null || FindChild("TeamCardStars", true, false) == null) throw new Exception("Team card overview missing");
        if (FindChild("TeamCardTab_roster", true, false) is not Button roster) throw new Exception("Team card roster tab missing");
        roster.EmitSignal(BaseButton.SignalName.Pressed);
        int players = FindChildren("*TeamCardPlayer*", "HBoxContainer", true, false).Count;
        if (players != Roster(_team).Count(x => IsForward(x.P) || IsDefense(x.P) || IsGoalie(x.P))) throw new Exception($"Team card roster shows {players} players");
        if (FindChild("TeamCardTab_overview", true, false) is Button back) back.EmitSignal(BaseButton.SignalName.Pressed);
    }
}
