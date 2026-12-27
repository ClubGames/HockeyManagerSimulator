using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The phone cards of Market.tsx (free agents) and Contracts.tsx (the club's contracts): a position badge, the name
/// with the scout's rating, the age, the rights and passport tags, the money and one action that opens the
/// negotiation form below with the player chosen. Ratings of other clubs' players are the scout's estimates.
/// </summary>
internal static class CareerPlayerList
{
    private static JsonElement Get(JsonElement o, string k) => o.ValueKind == JsonValueKind.Object && o.TryGetProperty(k, out var v) ? v : default;
    private static string Str(JsonElement o, string k) { var v = Get(o, k); return v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : ""; }
    private static double Num(JsonElement o, string k) { var v = Get(o, k); return v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0; }
    private static IEnumerable<string> Ids(JsonElement a) => a.ValueKind == JsonValueKind.Array ? a.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "") : Enumerable.Empty<string>();

    private static Color PosTone(string pos) => pos == "G" ? Gold : pos == "D" ? Ice : Good;
    private static string PosGroup(string pos) => pos == "G" ? "G" : pos == "D" ? "D" : "F";

    internal static Label PosBadge(string pos)
    {
        var l = Chip(pos.Length == 0 ? "—" : pos, PosTone(pos), 10); l.CustomMinimumSize = new Vector2(30, 0);
        l.HorizontalAlignment = HorizontalAlignment.Center; l.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; return l;
    }

    internal static string Rating(JsonElement state, string id, JsonElement p, bool own)
    {
        if (Get(p, "overall").ValueKind != JsonValueKind.Number) return "—";
        int ov = (int)Num(p, "overall");
        string user = Str(state, "userTeamId");
        double raw = Num(Get(Get(state, "scouting"), "knowledge"), id);
        var level = Get(Get(Get(Get(state, "teams"), user), "facilities"), "scouting");
        var e = CareerScouting.Overall(id, Str(Get(state, "league"), "season"), ov, raw, level.ValueKind == JsonValueKind.Number ? level.GetDouble() : 1, own);
        return e.Value + (e.Exact ? "" : $"±{e.Error}");
    }

    private static PanelContainer Row(Control parent, string name)
    {
        var card = new PanelContainer { Name = name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color("090e17", .82f), 3, 12, 8, new Color(1, 1, 1, .08f), 1));
        parent.AddChild(card); return card;
    }

    private static Label Plain(string text, int size, Color color, bool heading = false)
    {
        var l = Label(text, size, color, heading); l.AutowrapMode = TextServer.AutowrapMode.Off; return l;
    }

    private static Label One(string text, int size, Color color, bool heading = false)
    {
        var l = Label(text, size, color, heading); l.AutowrapMode = TextServer.AutowrapMode.Off; l.ClipText = true;
        l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; return l;
    }

    private static void Stats(Control parent, IEnumerable<(string Label, string Value, Color Tone)> items)
    {
        var flow = new HFlowContainer { Name = "PlayerListStats" }; flow.AddThemeConstantOverride("h_separation", 12); flow.AddThemeConstantOverride("v_separation", 2);
        parent.AddChild(flow);
        foreach (var (label, value, tone) in items)
        {
            var pair = new HBoxContainer(); pair.AddThemeConstantOverride("separation", 4); flow.AddChild(pair);
            pair.AddChild(Plain(label, 11, Muted)); pair.AddChild(Plain(value, 11, tone, true));
        }
    }

    private static Button ActButton(string text, bool primary, System.Action pressed, string name)
    {
        // Compact: the row's player name must not lose space to its action.
        var b = Button(text, primary); b.Name = name; b.CustomMinimumSize = new Vector2(0, 34); b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        b.AddThemeFontSizeOverride("font_size", 13);
        foreach (string k in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            if (b.HasThemeStyleboxOverride(k) && b.GetThemeStylebox(k) is StyleBoxFlat box) { var copy = (StyleBoxFlat)box.Duplicate(); copy.ContentMarginLeft = copy.ContentMarginRight = 9; b.AddThemeStyleboxOverride(k, copy); }
        b.Pressed += pressed; return b;
    }

    /// <summary>Market.tsx: the free agents with position and rights filters, best first.</summary>
    internal static void BuildMarket(VBoxContainer body, JsonElement state, Action<string> negotiate)
    {
        string user = Str(state, "userTeamId"); var teams = Get(state, "teams"); var team = Get(teams, user); var players = Get(state, "players");
        var free = Ids(Get(state, "freeAgents")).Select(id => (id, p: Get(players, id))).Where(x => x.p.ValueKind == JsonValueKind.Object).ToList();
        var cap = LegacyCapData.Read(state);
        int legs = Ids(Get(team, "players")).Count(id => { var p = Get(players, id); return p.ValueKind == JsonValueKind.Object && !(Get(p, "inVhl").ValueKind == JsonValueKind.True) && NationalityRules.IsLegionnaire(Str(p, "country")); });
        int? limit = NationalityRules.TeamForeignLimit(user, Str(team, "city"), Str(team, "name"), (int)(Get(Get(state, "league"), "foreignLimit").ValueKind == JsonValueKind.Number ? Num(Get(state, "league"), "foreignLimit") : NationalityRules.DefaultForeignLimit));
        var stats = new List<(string, string, Color)> { ("На рынке:", free.Count.ToString(), Text) };
        if (cap != null)
        {
            double? clubCap = LegacyCapData.ClubCap(state);
            double? leagueCap = LegacyCapData.LeagueCap(state);
            double shownCap = clubCap ?? cap.Cap;
            double diff = shownCap - cap.TotalPayroll;
            bool over = diff < 0;
            stats.Add((clubCap != null ? "Бюджет на игроков:" : "ФОТ / потолок:", $"{CareerChrome.Money(cap.TotalPayroll)} / {CareerChrome.Money(shownCap)}", over ? Accent : Text));
            stats.Add((over && clubCap != null ? "Долг:" : "Свободно:", over && clubCap != null ? "−" + CareerChrome.Money(-diff) : CareerChrome.Money(Math.Max(0, diff)), over ? Accent : Good));
            if (clubCap != null && leagueCap is double lc && lc > 0 && Math.Abs(lc - shownCap) >= 1)
                stats.Add(("Потолок лиги:", CareerChrome.Money(lc), Muted));
        }
        stats.Add(("Легионеры:", limit is int l ? $"{legs} / {l}" : $"{legs} (без лим.)", limit is int l2 && legs >= l2 ? Gold : Ice));
        stats.Add(("Бюджет:", CareerChrome.Money(Num(team, "budget")), Text));
        // khlRules activeKhlCount / vhlCount: the league roster is 30 at most
        int top = Ids(Get(team, "players")).Count(id => { var p = Get(players, id); return p.ValueKind == JsonValueKind.Object && Get(p, "inVhl").ValueKind != JsonValueKind.True && Get(p, "inLtir").ValueKind != JsonValueKind.True; });
        int farm = Ids(Get(team, "players")).Count(id => Get(Get(players, id), "inVhl").ValueKind == JsonValueKind.True);
        stats.Add(("Заявка:", $"{top} / 30" + (farm > 0 ? $" (+{farm} в фарме)" : ""), top >= 30 ? Accent : Text));
        Stats(body, stats);
        var quotes = new Dictionary<string, CareerQuotes.Quote>(); bool quotesFailed = false;

        string pos = "ALL", rights = "ALL", nat = "ALL";
        var filters = new HFlowContainer(); filters.AddThemeConstantOverride("h_separation", 6); filters.AddThemeConstantOverride("v_separation", 6); body.AddChild(filters);
        var list = new VBoxContainer { Name = "MarketRows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 6); body.AddChild(list);
        var posButtons = new Dictionary<string, Button>(); var rightButtons = new Dictionary<string, Button>(); var natButtons = new Dictionary<string, Button>();
        void Paint()
        {
            foreach (var (k, b) in posButtons) Tab(b, k == pos, Accent);
            foreach (var (k, b) in rightButtons) Tab(b, k == rights, Gold);
            foreach (var (k, b) in natButtons) Tab(b, k == nat, Ice);
        }
        void Fill()
        {
            foreach (Node c in list.GetChildren()) { list.RemoveChild(c); c.QueueFree(); }
            var rows = free.Where(x => pos == "ALL" || PosGroup(Str(x.p, "position")) == pos)
                .Where(x => { bool rfa = Str(x.p, "rightsTeamId").Length > 0 && Num(x.p, "age") < 28; return rights == "ALL" || (rights == "RFA") == rfa; })
                .Where(x => nat == "ALL" || (nat == "LEG") == NationalityRules.IsLegionnaire(Str(x.p, "country")))
                .OrderByDescending(x => Num(x.p, "overall")).Take(40).ToList();
            if (rows.Count == 0) { var none = Label("Свободных агентов по этому фильтру нет", 13, Muted); none.HorizontalAlignment = HorizontalAlignment.Center; list.AddChild(none); }
            foreach (var (id, p) in rows)
            {
                var card = Row(list, "MarketRow_" + id);
                var line = new HBoxContainer(); line.AddThemeConstantOverride("separation", 8); card.AddChild(line);
                line.AddChild(PosBadge(Str(p, "position")));
                var info = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; info.AddThemeConstantOverride("separation", 2); line.AddChild(info);
                var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 6); info.AddChild(head);
                head.AddChild(One(Str(p, "name"), 14, Text, true));
                var ovr = Label(Rating(state, id, p, false), 13, Ice, true); ovr.AutowrapMode = TextServer.AutowrapMode.Off; head.AddChild(ovr);
                var meta = new HFlowContainer(); meta.AddThemeConstantOverride("h_separation", 5); meta.AddThemeConstantOverride("v_separation", 3); info.AddChild(meta);
                meta.AddChild(Plain($"{(int)Num(p, "age")} л. · {Str(p, "country").ToUpperInvariant()}", 11, Muted));
                string rightsTeam = Str(p, "rightsTeamId");
                string holder = rightsTeam.Length > 0 ? Str(Get(teams, rightsTeam), "short") : ""; if (holder.Length == 0) holder = Str(Get(state, "league"), "name") is { Length: > 0 } lg ? lg : "ХЛ";
                if (rightsTeam.Length > 0 && Num(p, "age") < 28) meta.AddChild(Chip("ОСА (" + holder + ")", rightsTeam == user ? Good : Accent, 10));
                else meta.AddChild(Chip("НСА", Muted, 10));
                if (NationalityRules.IsLegionnaire(Str(p, "country"))) meta.AddChild(Chip("ЛЕГ", limit is int lim && legs >= lim ? Accent : Gold, 10));
                // the one-season ask (muted when it does not fit under the cap) and the interest badge of the original
                bool refused;
                if (quotes.TryGetValue(id, out var q))
                {
                    bool noRoom = cap != null && cap.TotalPayroll + q.Ask * 0.87 > cap.Cap;
                    var ask = Plain($"{CareerChrome.Money(q.Ask)}/г.", 11, noRoom ? Muted : Text, true); ask.Name = "MarketAsk_" + id; ask.TooltipText = noRoom ? "Не помещается под потолок зарплат" : "Запрос за сезон"; ask.MouseFilter = Control.MouseFilterEnum.Pass; meta.AddChild(ask);
                    var (text, tone) = CareerQuotes.Interest(q.Interest); var chip = Chip(text, tone, 10); chip.Name = "MarketInterest_" + id; chip.TooltipText = $"Интерес к вашему клубу: {q.Interest} / 100"; chip.MouseFilter = Control.MouseFilterEnum.Pass; meta.AddChild(chip);
                    refused = q.Left <= 0;
                }
                else
                {
                    meta.AddChild(Plain(quotesFailed ? "запрос недоступен" : "запрос…", 11, Muted));
                    var talks = Get(p, "talks"); refused = Get(talks, "left").ValueKind == JsonValueKind.Number && Num(talks, "left") <= 0;
                }
                string pid = id;
                var go = ActButton(refused ? "Отказ" : "Переговоры", !refused, () => negotiate(pid), "MarketNegotiate_" + id); go.Disabled = refused || top >= 30;
                if (top >= 30) go.TooltipText = "В основе 30/30 игроков — отправьте игрока в фарм-клуб или освободите место";
                line.AddChild(go);
            }
        }
        foreach (var (k, label) in new[] { ("ALL", "Все"), ("F", "Нападающие"), ("D", "Защитники"), ("G", "Вратари") })
        { var b = Button(label); b.Name = "MarketPos_" + k; string key = k; b.Pressed += () => { pos = key; Paint(); Fill(); }; filters.AddChild(b); posButtons[k] = b; }
        foreach (var (k, label) in new[] { ("ALL", "НСА + ОСА"), ("UFA", "НСА"), ("RFA", "ОСА") })
        { var b = Button(label); b.Name = "MarketRights_" + k; string key = k; b.Pressed += () => { rights = key; Paint(); Fill(); }; filters.AddChild(b); rightButtons[k] = b; }
        foreach (var (k, label) in new[] { ("ALL", "Все паспорта"), ("EAEU", "ЕАЭС"), ("LEG", "Легионеры") })
        { var b = Button(label); b.Name = "MarketNat_" + k; string key = k; b.Pressed += () => { nat = key; Paint(); Fill(); }; filters.AddChild(b); natButtons[k] = b; }
        Paint(); Fill();
        if (free.Count > 0)
            CareerQuotes.For(state, free.Select(x => x.id)).ContinueWith(t =>
            {
                Callable.From(() =>
                {
                    if (!GodotObject.IsInstanceValid(list) || !list.IsInsideTree()) return;
                    if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) foreach (var (k, v) in t.Result) quotes[k] = v; else quotesFailed = true;
                    Fill();
                }).CallDeferred();
            });
    }
    /// <summary>For the smokes: the quotes have arrived and are shown on the rows.</summary>
    internal static bool MarketQuotesShown(Control root) => root.FindChildren("MarketInterest_*", "Label", true, false).Count > 0;

    /// <summary>Contracts.tsx: the cap strip and the club's contracts, the ones ending this season first.</summary>
    internal static void BuildContracts(VBoxContainer body, JsonElement state, Action<string> negotiate)
    {
        string user = Str(state, "userTeamId"); var team = Get(Get(state, "teams"), user); var players = Get(state, "players");
        var cap = LegacyCapData.Read(state);
        var roster = Ids(Get(team, "players")).Select(id => (id, p: Get(players, id))).Where(x => x.p.ValueKind == JsonValueKind.Object).ToList();
        int ending = roster.Count(x => Num(Get(x.p, "contract"), "years") <= 1 && Get(Get(x.p, "contract"), "next").ValueKind != JsonValueKind.Object);
        var stats = new List<(string, string, Color)>();
        if (cap != null)
        {
            double? clubCap = LegacyCapData.ClubCap(state);
            double? leagueCap = LegacyCapData.LeagueCap(state);
            double shownCap = clubCap ?? cap.Cap;
            double diff = shownCap - cap.TotalPayroll;
            bool over = diff < 0;
            stats.Add(("ФОТ:", CareerChrome.Money(cap.TotalPayroll), over ? Accent : Text));
            stats.Add((clubCap != null ? "Бюджет на игроков:" : "Потолок лиги:", CareerChrome.Money(shownCap), Text));
            if (clubCap != null && leagueCap is double lc && lc > 0 && Math.Abs(lc - shownCap) >= 1)
                stats.Add(("Потолок лиги:", CareerChrome.Money(lc), Muted));
            if (over && clubCap != null) stats.Add(("Долг:", "−" + CareerChrome.Money(-diff), Accent));
            else stats.Add(("Свободно:", CareerChrome.Money(diff), diff < 0 ? Accent : Good));
        }
        stats.Add(("Истекают:", ending.ToString(), ending > 0 ? Gold : Text));
        stats.Add(("Бюджет:", CareerChrome.Money(Num(team, "budget")), Text));
        Stats(body, stats);
        // the original's order: the sanctions banner, then «Обязательства по сезонам»
        if (cap != null && cap.Over) Sanctions(body, state, cap);
        if (cap != null) Commitments(body, state, roster.Select(x => x.p), cap);
        var list = new VBoxContainer { Name = "ContractRows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 6); body.AddChild(list);
        foreach (var (id, p) in roster.OrderBy(x => Get(Get(x.p, "contract"), "next").ValueKind == JsonValueKind.Object ? 9 : Num(Get(x.p, "contract"), "years")).ThenByDescending(x => Num(Get(x.p, "contract"), "salary")))
        {
            var c = Get(p, "contract"); int years = (int)Num(c, "years"); bool extended = Get(c, "next").ValueKind == JsonValueKind.Object;
            var card = Row(list, "ContractRow_" + id);
            var line = new HBoxContainer(); line.AddThemeConstantOverride("separation", 8); card.AddChild(line);
            line.AddChild(PosBadge(Str(p, "position")));
            var info = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; info.AddThemeConstantOverride("separation", 2); line.AddChild(info);
            var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 6); info.AddChild(head);
            head.AddChild(One(Str(p, "name"), 14, Text, true));
            var ovr = Label(Rating(state, id, p, true), 13, Ice, true); ovr.AutowrapMode = TextServer.AutowrapMode.Off; head.AddChild(ovr);
            var meta = new HFlowContainer(); meta.AddThemeConstantOverride("h_separation", 5); meta.AddThemeConstantOverride("v_separation", 3); info.AddChild(meta);
            meta.AddChild(Plain($"{(int)Num(p, "age")} л. · {CareerChrome.Money(Num(c, "salary"))}/г.", 11, Text));
            meta.AddChild(Chip(extended ? "продлён" : years <= 1 ? "последний год" : $"{years} г.", extended ? Good : years <= 1 ? Gold : Muted, 10));
            if (Get(c, "twoWay").ValueKind == JsonValueKind.True) meta.AddChild(Chip("2-ст.", Ice, 10));
            if (Get(p, "inVhl").ValueKind == JsonValueKind.True) meta.AddChild(Chip(Str(Get(state, "league"), "farmName") is { Length: > 0 } fl ? fl : "ВХЛ", Ice, 10));
            string pid = id;
            line.AddChild(ActButton(years <= 1 && !extended ? "Продлить" : "Условия", years <= 1 && !extended, () => negotiate(pid), "ContractOpen_" + id));
        }
    }

    /// <summary>
    /// Contracts.tsx «Обязательства по сезонам»: the payroll of this season and the next three (contracts in force plus
    /// the extensions already signed), each with its bar against the cap — ice, gold past 90 %, red over the cap.
    /// The first bar keeps the name ContractsCapBar (the smoke checks it).
    /// </summary>
    private static void Commitments(VBoxContainer body, JsonElement state, IEnumerable<JsonElement> roster, CapManagement.Summary cap)
    {
        var plan = new double[4];
        foreach (var p in roster)
        {
            var c = Get(p, "contract"); if (c.ValueKind != JsonValueKind.Object) continue;
            int years = (int)Num(c, "years"); var next = Get(c, "next");
            for (int y = 0; y < plan.Length; y++)
                if (y < years) plan[y] += Num(c, "salary");
                else if (next.ValueKind == JsonValueKind.Object && y < years + (int)Num(next, "years")) plan[y] += Num(next, "salary");
        }
        plan[0] = cap.TotalPayroll;
        string season = Str(Get(state, "league"), "season");
        var box = new PanelContainer { Name = "ContractsCommitments", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        box.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Bg, .45f), UiTheme.RadiusSmall, 12, 10, new Color(Line, .7f), 1)); body.AddChild(box);
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 8); box.AddChild(v);
        v.AddChild(Plain("ОБЯЗАТЕЛЬСТВА ПО СЕЗОНАМ", 12, Muted, true));
        var grid = new GridContainer { Columns = DisplayServer.WindowGetSize().X >= 900 ? 4 : 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 14); grid.AddThemeConstantOverride("v_separation", 8); v.AddChild(grid);
        for (int i = 0; i < plan.Length; i++)
        {
            double val = plan[i], share = cap.Cap > 0 ? val / cap.Cap : 0;
            var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; cell.AddThemeConstantOverride("separation", 3); grid.AddChild(cell);
            var head = new HBoxContainer(); cell.AddChild(head);
            head.AddChild(One(SeasonLabel(season, i), 11, Muted)); head.AddChild(Plain(CareerChrome.Money(val), 11, Text));
            var bar = new ProgressBar { Name = i == 0 ? "ContractsCapBar" : "ContractsPlan_" + i, MinValue = 0, MaxValue = 1, Value = Math.Min(1, share), ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            bar.AddThemeStyleboxOverride("background", UiTheme.Flat(Line, 4, 0, 0));
            bar.AddThemeStyleboxOverride("fill", UiTheme.Flat(share > 1 ? Accent : share > .9 ? Gold : Ice, 4, 0, 0));
            cell.AddChild(bar);
        }
        v.AddChild(Label("Учтены действующие контракты и уже подписанные продления. Свободное место в будущих сезонах — это деньги на новых игроков.", 11, Muted));
    }

    /// <summary>«2025/26» + n seasons → «2027/28»; anything else — the season as it is, then «+n».</summary>
    private static string SeasonLabel(string season, int plus)
    {
        var m = System.Text.RegularExpressions.Regex.Match(season ?? "", @"^(\d{4})/(\d{2})$");
        if (!m.Success) return plus == 0 ? season ?? "" : $"+{plus}";
        int y = int.Parse(m.Groups[1].Value) + plus;
        return $"{y}/{(y + 1) % 100:00}";
    }

    /// <summary>
    /// Contracts.tsx data-cap-sanctions: over the cap — a gold warning with the grace days left and the fine to come, or,
    /// once the grace is over, the red banner with the suspended players, the daily fine, the fines paid and the games played under sanctions.
    /// </summary>
    private static void Sanctions(VBoxContainer body, JsonElement state, CapManagement.Summary cap)
    {
        string league = Str(Get(state, "league"), "name"); if (league.Length == 0) league = "ХЛ";
        bool hard = cap.SanctionsActive; var tone = hard ? Accent : Gold;
        var panel = new PanelContainer { Name = "ContractsSanctions", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var ss = UiTheme.Flat(new Color(tone, .10f), 3, 12, 10, new Color(tone, hard ? .9f : .6f), 1); ss.BorderWidthLeft = 4;
        panel.AddThemeStyleboxOverride("panel", ss); body.AddChild(panel);
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 5); panel.AddChild(v);
        var head = new HFlowContainer(); head.AddThemeConstantOverride("h_separation", 8); head.AddThemeConstantOverride("v_separation", 4); v.AddChild(head);
        var title = Label(hard ? $"⛔ Жёсткие санкции {league} за превышение потолка зарплат активны!" : $"⚠ Превышение потолка зарплат на {CareerChrome.Money(cap.Excess)} — льготный срок: ещё {cap.GraceDaysLeft} дн.", 13, tone, true);
        title.Name = "ContractsSanctionsTitle"; head.AddChild(title);
        if (cap.PointsDeducted > 0) head.AddChild(Chip($"Снято очков: −{cap.PointsDeducted:0.#}", Accent, 11));
        if (hard)
        {
            var players = Get(state, "players");
            string names = string.Join(", ", cap.SuspendedIds.Select(id => Str(Get(players, id), "name")).Where(n => n.Length > 0)); if (names.Length == 0) names = "—";
            v.AddChild(Label("• Заблокированы контракты и отстранены от матчей: " + names, 12, Text));
            v.AddChild(Label($"• Ежедневный штраф лиги (300%): {CareerChrome.Money(cap.DailyFine)} / день · выплачено штрафов: {CareerChrome.Money(cap.FinesTotal)}", 12, Text));
            v.AddChild(Label($"• Турнирные санкции: сыграно {cap.ViolationGames} штрафных матчей (−2 очка за каждые 5 игр) · регистрация новичков закрыта.", 12, Text));
        }
        else v.AddChild(Label($"Разгрузите платёжную ведомость через обмен (клубу с превышением разрешены сделки со сбросом зарплаты от 5 млн ₽) или расторжение контракта. Иначе через {cap.GraceDaysLeft} дн. лига отстранит самых высокооплачиваемых игроков, введёт штраф {CareerChrome.Money(SalaryCap.DailyFine(cap.Excess))}/день и начнёт снимать очки!", 12, new Color(Text, .88f)));
    }

    internal static void Tab(Button b, bool on, Color tone)
    {
        b.CustomMinimumSize = new Vector2(0, 32);
        var n = UiTheme.Flat(on ? new Color(tone, .16f) : new Color(0, 0, 0, 0), 0, 12, 5, on ? tone : new Color(1, 1, 1, .12f), 0); n.BorderWidthBottom = on ? 3 : 1;
        var h = UiTheme.Flat(on ? new Color(tone, .22f) : new Color(1, 1, 1, .06f), 0, 12, 5, on ? tone : new Color(1, 1, 1, .28f), 0); h.BorderWidthBottom = on ? 3 : 2;
        b.AddThemeStyleboxOverride("normal", n);
        b.AddThemeStyleboxOverride("hover", h);
        b.AddThemeStyleboxOverride("pressed", h);
        foreach (string k in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(k, on ? Colors.White : k == "font_hover_color" ? Colors.White : Muted);
        b.AddThemeFontSizeOverride("font_size", 12);
    }
}
