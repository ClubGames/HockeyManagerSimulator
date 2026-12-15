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

    private static Label PosBadge(string pos)
    {
        var l = Chip(pos.Length == 0 ? "—" : pos, PosTone(pos), 10); l.CustomMinimumSize = new Vector2(30, 0);
        l.HorizontalAlignment = HorizontalAlignment.Center; l.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; return l;
    }

    private static string Rating(JsonElement state, string id, JsonElement p, bool own)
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
        card.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Bg, .45f), UiTheme.RadiusSmall, 10, 8, new Color(Line, .7f), 1));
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
        var b = Button(text, primary); b.Name = name; b.CustomMinimumSize = new Vector2(0, 34); b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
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
        if (cap != null) { stats.Add(("ФОТ:", $"{CareerChrome.Money(cap.TotalPayroll)} / {CareerChrome.Money(cap.Cap)}", cap.Over ? Accent : Text)); stats.Add(("Свободно:", CareerChrome.Money(Math.Max(0, cap.Space)), Good)); }
        stats.Add(("Легионеры:", limit is int l ? $"{legs} / {l}" : $"{legs} (без лим.)", limit is int l2 && legs >= l2 ? Gold : Ice));
        stats.Add(("Бюджет:", CareerChrome.Money(Num(team, "budget")), Text));
        Stats(body, stats);

        string pos = "ALL", rights = "ALL";
        var filters = new HFlowContainer(); filters.AddThemeConstantOverride("h_separation", 6); filters.AddThemeConstantOverride("v_separation", 6); body.AddChild(filters);
        var list = new VBoxContainer { Name = "MarketRows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 6); body.AddChild(list);
        var posButtons = new Dictionary<string, Button>(); var rightButtons = new Dictionary<string, Button>();
        void Paint()
        {
            foreach (var (k, b) in posButtons) Tab(b, k == pos, Accent);
            foreach (var (k, b) in rightButtons) Tab(b, k == rights, Gold);
        }
        void Fill()
        {
            foreach (Node c in list.GetChildren()) { list.RemoveChild(c); c.QueueFree(); }
            var rows = free.Where(x => pos == "ALL" || PosGroup(Str(x.p, "position")) == pos)
                .Where(x => { bool rfa = Str(x.p, "rightsTeamId").Length > 0 && Num(x.p, "age") < 28; return rights == "ALL" || (rights == "RFA") == rfa; })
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
                string holder = rightsTeam.Length > 0 ? Str(Get(teams, rightsTeam), "short") : ""; if (holder.Length == 0) holder = "КХЛ";
                if (rightsTeam.Length > 0 && Num(p, "age") < 28) meta.AddChild(Chip("ОСА (" + holder + ")", rightsTeam == user ? Good : Accent, 10));
                else meta.AddChild(Chip("НСА", Muted, 10));
                if (NationalityRules.IsLegionnaire(Str(p, "country"))) meta.AddChild(Chip("ЛЕГ", limit is int lim && legs >= lim ? Accent : Gold, 10));
                var talks = Get(p, "talks"); bool refused = Get(talks, "left").ValueKind == JsonValueKind.Number && Num(talks, "left") <= 0;
                string pid = id;
                var go = ActButton(refused ? "Отказ" : "Переговоры", !refused, () => negotiate(pid), "MarketNegotiate_" + id); go.Disabled = refused; line.AddChild(go);
            }
        }
        foreach (var (k, label) in new[] { ("ALL", "Все"), ("F", "Нападающие"), ("D", "Защитники"), ("G", "Вратари") })
        { var b = Button(label); b.Name = "MarketPos_" + k; string key = k; b.Pressed += () => { pos = key; Paint(); Fill(); }; filters.AddChild(b); posButtons[k] = b; }
        foreach (var (k, label) in new[] { ("ALL", "НСА + ОСА"), ("UFA", "НСА"), ("RFA", "ОСА") })
        { var b = Button(label); b.Name = "MarketRights_" + k; string key = k; b.Pressed += () => { rights = key; Paint(); Fill(); }; filters.AddChild(b); rightButtons[k] = b; }
        Paint(); Fill();
    }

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
            stats.Add(("ФОТ:", CareerChrome.Money(cap.TotalPayroll), cap.Over ? Accent : Text));
            stats.Add(("Потолок:", CareerChrome.Money(cap.Cap), Text));
            stats.Add(("Свободно:", CareerChrome.Money(cap.Space), cap.Space < 0 ? Accent : Good));
        }
        stats.Add(("Истекают:", ending.ToString(), ending > 0 ? Gold : Text));
        stats.Add(("Бюджет:", CareerChrome.Money(Num(team, "budget")), Text));
        Stats(body, stats);
        if (cap != null)
        {
            // the cap bar of «Обязательства по сезонам»: ice, gold past 90 %, red over the cap
            double share = cap.Cap > 0 ? cap.TotalPayroll / cap.Cap : 0;
            var bar = new ProgressBar { Name = "ContractsCapBar", MinValue = 0, MaxValue = 1, Value = Math.Min(1, share), ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            bar.AddThemeStyleboxOverride("background", UiTheme.Flat(Line, 4, 0, 0));
            bar.AddThemeStyleboxOverride("fill", UiTheme.Flat(share > 1 ? Accent : share > .9 ? Gold : Ice, 4, 0, 0));
            body.AddChild(bar);
        }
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
            if (Get(p, "inVhl").ValueKind == JsonValueKind.True) meta.AddChild(Chip("ВХЛ", Ice, 10));
            string pid = id;
            line.AddChild(ActButton(years <= 1 && !extended ? "Продлить" : "Условия", years <= 1 && !extended, () => negotiate(pid), "ContractOpen_" + id));
        }
    }

    private static void Tab(Button b, bool on, Color tone)
    {
        b.CustomMinimumSize = new Vector2(0, 30);
        b.AddThemeStyleboxOverride("normal", UiTheme.Flat(on ? tone : new Color(Bg, .6f), UiTheme.RadiusSmall, 10, 4, on ? tone : Line, 1));
        b.AddThemeStyleboxOverride("hover", UiTheme.Flat(on ? tone.Lightened(.1f) : UiTheme.Raised, UiTheme.RadiusSmall, 10, 4, tone, 1));
        foreach (string k in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(k, on ? (tone == Gold ? Bg : Colors.White) : Muted);
        b.AddThemeFontSizeOverride("font_size", 12);
    }
}
