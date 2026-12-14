using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

// A read-only subset of Roster and PlayerCareer, backed only by the selected save.
internal partial class LegacyRosterPanel : VBoxContainer
{
    private sealed record Player(string Id, string Name, string Position, int? Number, int? Age, int? Overall, int? Potential, bool Farm, JsonElement Raw);
    private readonly List<Player> _players = new();
    private readonly string _teamName, _season;
    private readonly int? _day;
    private readonly int _regularDays;
    private readonly Dictionary<string, string> _teamNames = new();
    private string _group = "F", _sort = "overall", _query = "";
    private bool _ascending;
    private VBoxContainer _list = null!, _detail = null!;
    private Label _count = null!;
    private readonly Dictionary<string, Button> _tabs = new();
    private readonly bool _careerSlot;
    private readonly JsonElement _state;
    internal event Action<string, JsonObject>? ActionRequested;
    private bool _hofLeague;
    internal LegacyRosterPanel(JsonElement state, bool careerSlot = false)
    {
        _careerSlot = careerSlot; _state = state;
        var teams = Member(state, "teams");
        var team = Member(teams, GetText(state, "userTeamId", ""));
        _teamName = GetText(team, "name"); _season = GetText(Member(state, "league"), "season", "2025/26"); _day = Int(state, "day");
        var schedule=Member(state,"schedule"); int regular=0;
        if(schedule.ValueKind==JsonValueKind.Array) foreach(var day in schedule.EnumerateArray()) { if(day.ValueKind==JsonValueKind.Array && day.EnumerateArray().Any(g=>GetText(g,"kind","")=="playoff"))break; regular++;if(regular>=5000)break; }
        _regularDays=regular;
        if (teams.ValueKind == JsonValueKind.Object) foreach (var t in teams.EnumerateObject()) _teamNames[t.Name] = GetText(t.Value, "short", t.Name);
        var ids = Member(team, "players"); var players = Member(state, "players");
        if (ids.ValueKind != JsonValueKind.Array || players.ValueKind != JsonValueKind.Object) return;
        var seen = new HashSet<string>();
        foreach (var element in ids.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.String) continue;
            var id = element.GetString() ?? ""; var p = Member(players, id);
            if (!seen.Add(id) || p.ValueKind != JsonValueKind.Object) continue;
            _players.Add(new Player(id, GetText(p, "name", id), GetText(p, "position", ""), Int(p, "number"), Int(p, "age"), Int(p, "overall"), Int(p, "potential"), Bool(p, "inVhl"), p));
            if (_players.Count >= 2000) break;
        }
    }
    public override void _Ready()
    {
        Name = "RosterView"; SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 10);
        AddChild(Label($"СОСТАВ · {_teamName}", 20, Text, true));
        if (_careerSlot) { AddStaff(); AddLimits(); }
        else AddChild(Label("Просмотр данных файла. Изменение состава недоступно.", 12, Ice));
        var tabs = new HFlowContainer(); AddChild(tabs);
        // Roster.tsx on a phone: «Нап (16) · Защ (6) · Вр (3)», then U23 (gold) and the farm (ice).
        int Count(string g) => _players.Count(p => Matches(p, g));
        var groups = new List<(string, string)> { ("F", $"Нап ({Count("F")})"), ("D", $"Защ ({Count("D")})"), ("G", $"Вр ({Count("G")})"), ("U23", $"U23 ({Count("U23")})"), ("VHL", $"ВЛ ({Count("VHL")})") };
        // Roster.tsx keeps the waiver draft next to the farm and the Hall of Fame (gold) after it
        if (_careerSlot) { groups.Add(("WAIVERS", $"Отказы ({ActiveWaivers().Count})")); groups.Add(("HOF", $"Зал славы ({Hall().Count})")); }
        foreach (var (id, title) in groups)
        {
            var button = Button(title); button.CustomMinimumSize = new Vector2(0, 34); button.Name = "RosterTab_" + id; _tabs[id] = button; tabs.AddChild(button);
            button.Pressed += () => { _group = id; ClearDetail(); Refresh(); };
        }
        var tools = new HFlowContainer(); AddChild(tools);
        var search = new LineEdit { Name = "RosterSearch", PlaceholderText = "Поиск игрока", ClearButtonEnabled = true, CustomMinimumSize = new Vector2(150, 32), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        search.TextChanged += value => { _query = value.Trim(); ClearDetail(); Refresh(); }; tools.AddChild(search);
        var sort = new OptionButton { Name = "RosterSort", FitToLongestItem = false, ClipText = true, CustomMinimumSize = new Vector2(130, 32) };
        foreach (var title in new[] { "По рейтингу", "По имени", "По возрасту", "По номеру", "По потенциалу" }) sort.AddItem(title);
        sort.ItemSelected += i => { _sort = new[] { "overall", "name", "age", "number", "potential" }[(int)i]; _ascending = _sort == "name"; Refresh(); }; tools.AddChild(sort);
        var direction = Button("↑↓"); direction.TooltipText = "Изменить направление сортировки"; direction.Pressed += () => { _ascending = !_ascending; Refresh(); }; tools.AddChild(direction);
        _count = Label("", 12, Muted); AddChild(_count);
        _detail = new VBoxContainer { Name = "PlayerDetails" }; AddChild(_detail);
        _list = PanelBox(this, "Игроки"); _list.Name = "RosterList"; Refresh();
    }
    private void Refresh()
    {
        foreach (var (id, button) in _tabs)
        {
            bool on = id == _group; var tone = id is "U23" or "HOF" ? Gold : id is "VHL" or "WAIVERS" ? Ice : Accent; bool tinted = id is "U23" or "VHL" or "WAIVERS" or "HOF";
            button.AddThemeStyleboxOverride("normal", UiTheme.Flat(on ? tone : PreviewUi.Panel, UiTheme.RadiusSmall, 12, 4, on ? tone : tinted ? new Color(tone, .4f) : Line, 1));
            button.AddThemeStyleboxOverride("hover", UiTheme.Flat(on ? tone.Lightened(.1f) : Panel2, UiTheme.RadiusSmall, 12, 4, tone, 1));
            var fg = on ? (id == "F" || id == "D" || id == "G" ? Colors.White : Bg) : tinted ? tone : Muted;
            foreach (string k in new[] { "font_color", "font_focus_color", "font_hover_color" }) button.AddThemeColorOverride(k, k == "font_hover_color" && !on ? Text : fg);
        }
        foreach (Node child in _list.GetChildren()) { _list.RemoveChild(child); child.QueueFree(); }
        if (_group == "WAIVERS") { ShowWaivers(); return; }
        if (_group == "HOF") { ShowHall(); return; }
        bool Match(Player p) => Matches(p, _group);
        var selected = _players.Where(p => Match(p) && (_query.Length == 0 || p.Name.Contains(_query, StringComparison.OrdinalIgnoreCase))).ToList();
        selected.Sort((a, b) =>
        {
            int? av = _sort switch { "overall" => a.Overall, "age" => a.Age, "number" => a.Number, "potential" => a.Potential, _ => 0 };
            int? bv = _sort switch { "overall" => b.Overall, "age" => b.Age, "number" => b.Number, "potential" => b.Potential, _ => 0 };
            if (_group == "U23")
            {
                int youth = Nullable.Compare(b.Potential, a.Potential);
                if (youth == 0) youth = Nullable.Compare(b.Overall, a.Overall);
                return youth != 0 ? youth : _players.IndexOf(a).CompareTo(_players.IndexOf(b));
            }
            int c = _sort == "name" ? StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("ru-RU"), false).Compare(a.Name, b.Name) : Nullable.Compare(av, bv);
            if (!_ascending) c = -c;
            return c != 0 ? c : _players.IndexOf(a).CompareTo(_players.IndexOf(b));
        });
        _count.Text = $"Показано {selected.Count} из {_players.Count} игроков";
        if (selected.Count == 0) _list.AddChild(Label("Нет игроков для отображения", 12, Muted));
        foreach (var player in selected)
        {
            string flags = $"{(player.Farm ? " · ВЛ" : "")}{(Member(player.Raw, "injury").ValueKind == JsonValueKind.Object ? " · травма" : "")}{(Bool(player.Raw,"inLtir") ? " · ДСБТ" : "")}";
            var b = Button(""); b.TooltipText = $"#{Val(player.Number)}  {player.Name} · {Position(player.Position)} · {Val(player.Age)} лет · ОБЩ {Val(player.Overall)}{flags}";
            b.Name = "RosterPlayer_" + player.Id; b.CustomMinimumSize = new Vector2(0, 52); _list.AddChild(b);
            // Roster.tsx row: number, position badge, name with age · country, contract, the rating in a red frame.
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; row.AddThemeConstantOverride("separation", 8); b.AddChild(row); row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); row.OffsetLeft = 8; row.OffsetRight = -8;
            Label Cell(string text, int size, Color color, float width = 0) { var l = Label(text, size, color); l.AutowrapMode = TextServer.AutowrapMode.Off; l.SizeFlagsVertical = SizeFlags.ShrinkCenter; l.MouseFilter = MouseFilterEnum.Ignore; if (width > 0) { l.CustomMinimumSize = new Vector2(width, 0); l.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; } return l; }
            var number = Cell(Val(player.Number), 12, Muted, 22); number.HorizontalAlignment = HorizontalAlignment.Right; row.AddChild(number);
            var posColor = player.Position is "D" or "З" ? Color.FromHtml("#F2B544") : player.Position is "G" or "В" ? Color.FromHtml("#3FCF8E") : Color.FromHtml("#8FD8F0");
            var badge = Chip(Position(player.Position), posColor, 11); badge.CustomMinimumSize = new Vector2(26, 20); badge.SizeFlagsVertical = SizeFlags.ShrinkCenter; badge.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(posColor, .14f), 3, 2, 0)); row.AddChild(badge);
            var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }; info.AddThemeConstantOverride("separation", -1); row.AddChild(info);
            var name = Cell(player.Name, 14, Text); name.SizeFlagsHorizontal = SizeFlags.ExpandFill; name.ClipText = true; name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; info.AddChild(name);
            var contract = Member(player.Raw, "contract"); long? salary = Long(contract, "salary"); int? years = Int(contract, "years");
            string deal = salary.HasValue ? $" · {CareerChrome.Money(salary.Value)}{(years.HasValue ? $" × {years} г." : "")}" : "";
            var meta = Cell($"{Val(player.Age)} л. · {GetText(player.Raw, "country", "—")}{deal}{flags}", 11, flags.Length > 0 ? Gold : Muted); meta.SizeFlagsHorizontal = SizeFlags.ExpandFill; meta.ClipText = true; meta.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; info.AddChild(meta);
            var rating = Cell(Val(player.Overall), 14, Text, 36); rating.HorizontalAlignment = HorizontalAlignment.Center; rating.VerticalAlignment = VerticalAlignment.Center; rating.CustomMinimumSize = new Vector2(36, 28);
            rating.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(Accent, .08f), 4, 0, 0, new Color(Accent, .75f), 1)); if (PreviewUi.HeadingFont != null) rating.AddThemeFontOverride("font", PreviewUi.HeadingFont); row.AddChild(rating);
            b.Pressed += () => ShowPlayer(player);
        }
    }
    /// <summary>StaffSummary (Coaching.tsx): «Тренерский штаб» — role, name and the coach's profile.</summary>
    private void AddStaff()
    {
        var team = Member(Member(_state, "teams"), GetText(_state, "userTeamId", "")); var coaches = Member(team, "coaches");
        if (coaches.ValueKind != JsonValueKind.Array || coaches.GetArrayLength() == 0) return;
        var box = PanelBox(this, "Тренерский штаб"); box.Name = "StaffSummary";
        var flow = new HFlowContainer(); flow.AddThemeConstantOverride("h_separation", 18); flow.AddThemeConstantOverride("v_separation", 4); box.AddChild(flow);
        foreach (var c in coaches.EnumerateArray())
        {
            string role = Bool(c, "acting") ? "И. о. главного тренера" : GetText(c, "role", "") == "head" ? "Главный тренер" : "Ассистент";
            string profile = GetText(c, "label", "") is { Length: > 0 } label ? label : GetText(c, "profile", "") switch { "attack" => "Атакующий", "defense" => "Оборонительный", "development" => "Наставник", "motivator" => "Мотиватор", _ => "Системный" };
            var line = new HBoxContainer(); line.AddThemeConstantOverride("separation", 5); flow.AddChild(line);
            foreach (var (text, size, color) in new[] { (role + ":", 11, Muted), (GetText(c, "name", "—"), 13, Text), (profile, 11, Ice) })
            { var l = Label(text, size, color); l.AutowrapMode = TextServer.AutowrapMode.Off; l.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; l.SizeFlagsVertical = SizeFlags.ShrinkCenter; line.AddChild(l); }
        }
    }
    /// <summary>The limits strip of Roster.tsx: the main roster of 30, the farm, the legionnaire limit, the cap, captains.</summary>
    private void AddLimits()
    {
        var team = Member(Member(_state, "teams"), GetText(_state, "userTeamId", ""));
        var strip = new PanelContainer { Name = "RosterLimits", SizeFlagsHorizontal = SizeFlags.ExpandFill }; strip.AddThemeStyleboxOverride("panel", UiTheme.Flat(PreviewUi.Panel, UiTheme.Radius, 12, 9, Line, 1)); AddChild(strip);
        var flow = new HFlowContainer(); flow.AddThemeConstantOverride("h_separation", 8); flow.AddThemeConstantOverride("v_separation", 6); strip.AddChild(flow);
        void Item(string caption, string value, Color tone)
        {
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 6); flow.AddChild(row);
            var l = Label(caption, 11, Muted); l.AutowrapMode = TextServer.AutowrapMode.Off; l.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; l.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(l);
            var chip = Chip(value, tone, 11); chip.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(chip);
        }
        var active = _players.Where(p => !p.Farm && !Bool(p.Raw, "inLtir")).ToList(); int farm = _players.Count(p => p.Farm);
        Item("Заявка:", $"{active.Count} / 30{(farm > 0 ? $" · ВЛ {farm}/10" : "")}", active.Count >= 30 ? Gold : Good);
        int leagueLimit = Int(Member(_state, "league"), "foreignLimit") ?? NationalityRules.DefaultForeignLimit;
        int? limit = NationalityRules.TeamForeignLimit(GetText(team, "id", ""), GetText(team, "city", ""), GetText(team, "name", ""), leagueLimit);
        int legs = active.Count(p => NationalityRules.IsLegionnaire(GetText(p.Raw, "country", "")));
        if (limit is int fl) Item("Лимит легионеров:", $"{legs} / {fl}{(legs > fl ? " (лишние вне заявки)" : "")}", legs > fl ? Accent : legs == fl ? Gold : Ice);
        else Item("Легионеры:", $"иностранный клуб · без лимита ({legs})", Good);
        if (LegacyCapData.Read(_state) is { } cap) Item("ФОТ под потолком:", $"{CareerChrome.Money(cap.TotalPayroll)} / {CareerChrome.Money(cap.Cap)}", cap.Over ? Accent : Good);
        string WhoIs(JsonElement id) => id.ValueKind == JsonValueKind.String ? _players.FirstOrDefault(p => p.Id == id.GetString())?.Name ?? "" : "";
        string captain = WhoIs(Member(team, "captainId")); var alts = Member(team, "assistantIds");
        var altNames = alts.ValueKind == JsonValueKind.Array ? alts.EnumerateArray().Select(WhoIs).Where(n => n.Length > 0).ToList() : new List<string>();
        if (captain.Length > 0) { var c = Label($"К: {captain}{(altNames.Count > 0 ? " · А: " + string.Join(", ", altNames) : "")}", 11, Gold); c.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; flow.AddChild(c); }
    }
    private List<JsonElement> ActiveWaivers()
    {
        var list = new List<JsonElement>(); var waivers = Member(_state, "waivers"); var players = Member(_state, "players"); int day = Int(_state, "day") ?? 0;
        if (waivers.ValueKind == JsonValueKind.Array)
            foreach (var w in waivers.EnumerateArray())
                if ((Int(w, "expiresDay") ?? -1) > day && Member(players, GetText(w, "playerId", "")).ValueKind == JsonValueKind.Object) list.Add(w);
        return list;
    }
    private List<JsonElement> Hall()
    {
        var hall = Member(_state, "hallOfFame"); return hall.ValueKind == JsonValueKind.Array ? hall.EnumerateArray().ToList() : new List<JsonElement>();
    }
    /// <summary>Roster.tsx: «Драфт отказов (48 часов)» — lots of other clubs can be claimed, our own are marked.</summary>
    private void ShowWaivers()
    {
        var waivers = ActiveWaivers(); var players = Member(_state, "players"); var teams = Member(_state, "teams"); string user = GetText(_state, "userTeamId", "");
        _count.Text = $"Драфт отказов: {waivers.Count} лотов";
        var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 8); _list.AddChild(head);
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; head.AddChild(text);
        text.AddChild(Label("ДРАФТ ОТКАЗОВ (48 ЧАСОВ)", 13, Gold, true));
        text.AddChild(Label("Любой клуб с местом под потолком может бесплатно забрать выставленного игрока.", 11, Muted));
        var lots = Chip($"{waivers.Count} лотов", Gold, 11); lots.SizeFlagsVertical = SizeFlags.ShrinkCenter; head.AddChild(lots);
        if (waivers.Count == 0) { _list.AddChild(Label("На драфте отказов сейчас никого нет.", 12, Muted)); return; }
        foreach (var w in waivers)
        {
            string id = GetText(w, "playerId", ""), from = GetText(w, "fromTeamId", ""); var p = Member(players, id); var fromTeam = Member(teams, from);
            var row = new PanelContainer { Name = "Waiver_" + id, SizeFlagsHorizontal = SizeFlags.ExpandFill }; row.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Panel2, .6f), UiTheme.RadiusSmall, 10, 8, Line, 1)); _list.AddChild(row);
            var line = new HBoxContainer(); line.AddThemeConstantOverride("separation", 8); row.AddChild(line);
            var who = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; who.AddThemeConstantOverride("separation", 0); line.AddChild(who);
            var name = new HBoxContainer(); name.AddThemeConstantOverride("separation", 6); who.AddChild(name);
            var badge = Chip(Position(GetText(p, "position", "")), Ice, 10); badge.SizeFlagsVertical = SizeFlags.ShrinkCenter; name.AddChild(badge);
            var n = Label($"{GetText(p, "name", id)}  {Int(p, "overall")?.ToString() ?? ""}", 13, Text); n.AutowrapMode = TextServer.AutowrapMode.Off; n.ClipText = true; n.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; n.SizeFlagsHorizontal = SizeFlags.ExpandFill; name.AddChild(n);
            var contract = Member(p, "contract");
            who.AddChild(Label($"Из {GetText(fromTeam, "short", from)} · {Int(p, "age")?.ToString() ?? "—"} л. · {CareerChrome.Money(Long(contract, "salary") ?? 0)} ({Int(contract, "years") ?? 0} г.) · до дня {(Int(w, "expiresDay") ?? 0) + 1}", 11, Muted));
            if (from != user)
            {
                var claim = Button("Забрать"); claim.Name = "WaiverClaim_" + id; claim.SizeFlagsVertical = SizeFlags.ShrinkCenter; line.AddChild(claim);
                claim.Pressed += () => ActionRequested?.Invoke("claim", new JsonObject { ["id"] = id });
            }
            else { var own = Chip("Ваш лот", Muted, 11); own.SizeFlagsVertical = SizeFlags.ShrinkCenter; line.AddChild(own); }
        }
    }
    /// <summary>Roster.tsx «Зал славы»: retired numbers and dynasty legends, club or the whole league.</summary>
    private void ShowHall()
    {
        var all = Hall(); string user = GetText(_state, "userTeamId", ""); var teams = Member(_state, "teams");
        var list = _hofLeague ? all : all.Where(e => GetText(e, "teamId", "") == user).ToList();
        _count.Text = $"Зал славы: {list.Count}";
        _list.AddChild(Label("Выведенные номера и легенды династии (ветераны 35+ лет с выдающейся статистикой, завершившие карьеру по итогам сезона).", 11, Muted));
        var scope = new HBoxContainer(); scope.AddThemeConstantOverride("separation", 6); _list.AddChild(scope);
        foreach (var (league, title) in new[] { (false, "Клуб " + GetText(Member(teams, user), "short", user)), (true, $"Вся лига ({all.Count})") })
        {
            var b = Button(title); b.Name = league ? "HallLeague" : "HallClub"; b.CustomMinimumSize = new Vector2(0, 30); bool on = league == _hofLeague;
            b.AddThemeStyleboxOverride("normal", UiTheme.Flat(on ? Gold : Panel2, UiTheme.RadiusSmall, 10, 3)); b.AddThemeColorOverride("font_color", on ? Bg : Muted);
            bool target = league; b.Pressed += () => { _hofLeague = target; Refresh(); }; scope.AddChild(b);
        }
        if (list.Count == 0) { _list.AddChild(Label("Зал славы пока пуст — первые легенды появятся после завершения карьеры заслуженных ветеранов в межсезонье.", 12, Muted)); return; }
        foreach (var e in list)
        {
            string id = GetText(e, "id", ""); bool retired = Bool(e, "jerseyRetired"), mine = GetText(e, "teamId", "") == user;
            var card = new PanelContainer { Name = "Hall_" + id, SizeFlagsHorizontal = SizeFlags.ExpandFill }; card.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Panel2, .7f), UiTheme.RadiusSmall, 10, 8, new Color(Gold, .4f), 1)); _list.AddChild(card);
            var line = new HBoxContainer(); line.AddThemeConstantOverride("separation", 10); card.AddChild(line);
            var jersey = new Godot.Button { Name = "HallJersey_" + id, CustomMinimumSize = new Vector2(48, 56), FocusMode = mine ? FocusModeEnum.All : FocusModeEnum.None, Disabled = !mine, TooltipText = mine ? "Нажмите, чтобы вывести или вернуть номер из обращения" : "" };
            var jStyle = UiTheme.Flat(Bg, UiTheme.RadiusSmall - 3, 2, 2, retired ? Gold : Line, 1);
            foreach (var st in new[] { "normal", "hover", "pressed", "disabled", "focus" }) jersey.AddThemeStyleboxOverride(st, st == "hover" && mine ? UiTheme.Flat(Bg, UiTheme.RadiusSmall - 3, 2, 2, Gold, 1) : jStyle);
            line.AddChild(jersey);
            var jBox = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center }; jBox.AddThemeConstantOverride("separation", -2); jersey.AddChild(jBox); jBox.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            string teamShort = GetText(Member(teams, GetText(e, "teamId", "")), "short", GetText(e, "teamName", ""));
            foreach (var (t, size, color) in new[] { (teamShort.ToUpperInvariant(), 9, Muted), ("#" + (Int(e, "number")?.ToString() ?? "—"), 19, retired ? Gold : Ice) })
            { var l = Label(t, size, color, size > 10); l.HorizontalAlignment = HorizontalAlignment.Center; l.AutowrapMode = TextServer.AutowrapMode.Off; l.MouseFilter = MouseFilterEnum.Ignore; jBox.AddChild(l); }
            if (mine) jersey.Pressed += () => ActionRequested?.Invoke("hallJersey", new JsonObject { ["id"] = id });
            var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; info.AddThemeConstantOverride("separation", 0); line.AddChild(info);
            var title = new HBoxContainer(); title.AddThemeConstantOverride("separation", 6); info.AddChild(title);
            string pos = GetText(e, "position", ""); var badge = Chip(Position(pos), Gold, 10); badge.SizeFlagsVertical = SizeFlags.ShrinkCenter; title.AddChild(badge);
            var name = Label(GetText(e, "name", id), 15, Text, true); name.AutowrapMode = TextServer.AutowrapMode.Off; name.ClipText = true; name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; name.SizeFlagsHorizontal = SizeFlags.ExpandFill; title.AddChild(name);
            info.AddChild(Label($"Пик OVR {Int(e, "peakOverall") ?? 0} · Ушёл в {Int(e, "age") ?? 0} л. · Сезон {GetText(e, "retiredSeason", "—")}", 11, Muted));
            int gp = Int(e, "gp") ?? 0, goals = Int(e, "goals") ?? 0, assists = Int(e, "assists") ?? 0;
            info.AddChild(Label(pos == "G" ? $"{gp} И · {Int(e, "wins") ?? 0} побед ({Int(e, "shutouts") ?? 0} СО)" : $"{gp} И · {goals} Ш + {assists} П = {goals + assists} О", 12, Ice));
            info.AddChild(Label(retired ? "★ Номер выведен из обращения" : "Член Зала славы", 11, Gold));
        }
    }
    private static bool Matches(Player p, string group) => group switch { "F" => p.Position is "C" or "LW" or "RW" or "Ц" or "ЛК" or "ПК", "D" => p.Position is "D" or "З", "G" => p.Position is "G" or "В", "U23" => p.Age <= 23, "VHL" => p.Farm, _ => false };
    private void ClearDetail() { foreach (Node child in _detail.GetChildren()) { _detail.RemoveChild(child); child.QueueFree(); } }
    private void ShowPlayer(Player player)
    {
        ClearDetail(); var p = player.Raw; var body = PanelBox(_detail, player.Name);
        var close = Button("Закрыть карточку"); close.Name = "PlayerClose"; close.Pressed += ClearDetail; body.AddChild(close);
        body.AddChild(Label($"№{Val(player.Number)} · {Position(player.Position)} · {Val(player.Age)} лет · {GetText(p, "country")} · рейтинг {Val(player.Overall)} · потенциал {Val(player.Potential)}", 13, Ice));
        var rawInjury = Member(p, "injury");
        var injuryDays = Int(rawInjury, "days");
        if (rawInjury.ValueKind == JsonValueKind.Object && injuryDays is >= 1 and <= 5000)
        {
            string date="";int year=SeasonSchedule.StartYear(_season);
            if (_day is >= 0 and <= 5000 && year is >= 100 and <= 9900) date=" · возвращение ~"+MedicalRules.InjuryReturnDate(_day.Value,injuryDays.Value,_regularDays,_season);
            var health=Label($"Травма: {GetText(rawInjury,"name")} · {MedicalRules.FormatInjuryDays(injuryDays.Value)}{date}"+(Bool(p,"inLtir")?" · ДСБТ":"")+(Bool(p,"playingThroughInjury")?" · на уколах":""),12,Accent);
            health.Name="PlayerInjury";body.AddChild(health);
        }
        else if (Bool(p,"inLtir")) {var health=Label("Игрок в ДСБТ",12,Accent);health.Name="PlayerInjury";body.AddChild(health);}
        var contract = Member(p, "contract");
        body.AddChild(Label($"Контракт: {Money(Long(contract, "salary"))} · лет: {Val(Int(contract, "years"))}", 12, Muted));
        var stats = Member(p, "stats");
        if (stats.ValueKind == JsonValueKind.Object)
            body.AddChild(Label($"Сезон: игр {Val(Int(stats, "gp"))} · голы {Val(Int(stats, "goals"))} · передачи {Val(Int(stats, "assists"))} · штраф {Val(Int(stats, "pim"))}", 12));
        if (Member(p, "history").ValueKind == JsonValueKind.Array && Member(p, "stats").ValueKind == JsonValueKind.Object)
        {
            try
            {
                var minimalState = new JsonObject { ["league"] = new JsonObject { ["season"] = _season } };
                var playerNode = JsonNode.Parse(p.GetRawText())!.AsObject();
                var rows = CareerStatistics.CareerRows(minimalState, playerNode);
                var history = new VBoxContainer { Name = "PlayerHistory" }; body.AddChild(history);
                history.AddChild(Label("КАРЬЕРА · СЕЗОНЫ И КЛУБЫ", 14, Text, true));
                if (rows.Count == 0) history.AddChild(Label("Нет данных о сезонах", 12, Muted));
                foreach (var node in rows)
                {
                    var row = node!.AsObject(); string id = row["teamId"]?.GetValue<string>() ?? "";
                    string club = _teamNames.TryGetValue(id, out var teamName) ? teamName : id.Length == 0 ? "—" : id;
                    string stage = row["kind"]?.GetValue<string>() == "playoff" ? "ПО" : "РЧ";
                    string current = row["current"]?.GetValue<bool>() == true ? " · текущий" : "";
                    history.AddChild(Label($"{row["season"]?.GetValue<string>() ?? "—"} · {club} · {stage}{current} | И {row["gp"]} · Г {row["goals"]} · П {row["assists"]} · В {row["wins"]} · СМ {row["shutouts"]}", 12, Muted));
                }
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or OverflowException)
            { body.AddChild(Label("История карьеры недоступна: неполные данные игрока.", 12, Muted)); }
        }
        var skills = Member(p, "skills");
        if (skills.ValueKind == JsonValueKind.Object)
        {
            body.AddChild(Label("НАВЫКИ", 14, Text, true));
            foreach (var (key, title) in new[] { ("skating", "Катание"), ("shooting", "Бросок"), ("passing", "Пас"), ("puckControl", "Владение шайбой"), ("checking", "Силовая игра"), ("defense", "Оборона"), ("reflexes", "Рефлексы"), ("positioning", "Позиционная игра"), ("reboundControl", "Контроль отскоков"), ("puckHandling", "Игра клюшкой"), ("endurance", "Выносливость") })
                if (Int(skills, key) is int value) body.AddChild(Label($"{title}  {value}", 12));
        }
    }
    internal int PlayerCount => _players.Count;
    internal void VerifyReference(JsonElement expected)
    {
        foreach (var (tab, key) in new[] { ("F", "forwards"), ("VHL", "farm"), ("U23", "youth") })
        {
            _tabs[tab].EmitSignal(Godot.Button.SignalName.Pressed);
            var actual = _list.GetChildren().OfType<Button>().Select(b => b.Name.ToString().Replace("RosterPlayer_", "")).ToArray();
            var reference = expected.GetProperty(key).EnumerateArray().Select(x => x.GetString()).ToArray();
            if (!actual.SequenceEqual(reference)) throw new Exception("Roster ordering differs: " + key);
        }
    }
    internal void Smoke()
    {
        if (FindChild("RosterTab_VHL", true, false) is not Button farm || FindChild("RosterSearch", true, false) is not LineEdit search) throw new Exception("Roster controls missing");
        farm.EmitSignal(Godot.Button.SignalName.Pressed); if (_group != "VHL") throw new Exception("Roster tab failed");
        search.Text = "unlikely-player-xxx"; if (!_count.Text.StartsWith("Показано 0")) throw new Exception("Roster search failed");
        search.Text = "";
        if (_players.Count > 0) { ShowPlayer(_players[0]); if (_detail.GetChildCount() == 0) throw new Exception("Player details failed");
            if ((Int(Member(_players[0].Raw,"injury"),"days") is >= 1 and <= 5000 || Bool(_players[0].Raw,"inLtir")) && _detail.FindChild("PlayerInjury", true, false)==null) throw new Exception("Player injury details missing");
            if (Member(_players[0].Raw, "history").ValueKind == JsonValueKind.Array && _detail.FindChild("PlayerHistory", true, false) == null) throw new Exception("Player career history missing"); ClearDetail(); }
    }
}
