using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Universal modal player card opened from Roster, TeamCard, Leaders, Club medical list, or Management.
/// Matches the visual design of CareerTeamCard: club-colored top accent, dimmed backdrop, Escape close,
/// scrollable mobile-safe sheet, scout-accurate ratings for other clubs, contract &amp; injury info,
/// season stats, career history table, and 2-column skill bars.
/// </summary>
internal sealed partial class CareerPlayerCard : Control
{
    private readonly JsonElement _state, _player, _team, _teams;
    private readonly string _id, _userId, _teamId, _season;
    private readonly bool _own;
    private readonly Action<string, string>? _action;
    private readonly Action<string>? _openTeam;
    private PanelContainer _panel = null!;
    private VBoxContainer _body = null!;

    internal CareerPlayerCard(JsonElement state, string playerId, Action<string, string>? action = null, Action<string>? openTeam = null)
    {
        _state = state;
        _id = playerId;
        _action = action;
        _openTeam = openTeam;
        _userId = GetText(state, "userTeamId", "");
        _teams = Member(state, "teams");
        _player = Member(Member(state, "players"), playerId);
        _teamId = GetText(_player, "teamId", "");
        _team = _teamId.Length > 0 ? Member(_teams, _teamId) : default;
        _own = _teamId.Length > 0 && _teamId == _userId;
        _season = GetText(Member(state, "league"), "season", "2025/26");
        Name = "PlayerCard";
        MouseFilter = MouseFilterEnum.Stop;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private static string S(JsonElement o, string k) => GetText(o, k, "");
    private static double N(JsonElement o, string k) => Member(o, k) is { ValueKind: JsonValueKind.Number } v ? v.GetDouble() : 0;

    public override void _Ready()
    {
        var dim = new ColorRect { Color = new Color(0, 0, 0, .66f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);
        dim.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Close(); };

        _panel = new PanelContainer { Name = "PlayerCardPanel" };
        var accent = _team.ValueKind == JsonValueKind.Object ? Color.FromString(S(_team, "primaryColor"), Ice) : Ice;
        if (accent.Luminance < 0.08f) accent = Ice;
        var style = UiTheme.Flat(new Color(Color.FromHtml("#0c1828"), .97f), 12, 0, 0, new Color(1, 1, 1, .14f), 1);
        style.BorderWidthTop = 3;
        style.BorderColor = accent;
        _panel.AddThemeStyleboxOverride("panel", style);
        AddChild(_panel);

        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _panel.AddChild(scroll);
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, 16);
        scroll.AddChild(margin);

        _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _body.AddThemeConstantOverride("separation", 12);
        margin.AddChild(_body);

        Resized += Place;
        Place();
        Build();
        Callable.From(GrabClose).CallDeferred();
    }

    private void GrabClose() { if (FindChild("PlayerCardClose", true, false) is Button b && IsInsideTree()) b.GrabFocus(); }

    private void Place()
    {
        float w = Math.Min(680, Size.X - 16);
        float h = Math.Max(200, Size.Y - (Size.Y > 600 ? 64 : 16));
        _panel.Size = new Vector2(w, h);
        _panel.Position = new Vector2((Size.X - w) / 2, (Size.Y - h) / 2);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel")) { GetViewport()?.SetInputAsHandled(); Close(); }
    }

    internal void Close() { if (IsInstanceValid(this)) QueueFree(); }

    private void Build()
    {
        foreach (Node c in _body.GetChildren()) { _body.RemoveChild(c); c.QueueFree(); }
        if (_player.ValueKind != JsonValueKind.Object)
        {
            _body.AddChild(Label("Игрок не найден в сохранении", 13, Muted));
            Footer();
            return;
        }
        Header();
        InfoTiles();
        InjuryBanner();
        StatsBlock();
        CareerHistory();
        SkillsBlock();
        Footer();
    }

    private void Header()
    {
        var head = new HFlowContainer { Name = "PlayerCardHead" };
        head.AddThemeConstantOverride("h_separation", 12);
        head.AddThemeConstantOverride("v_separation", 8);
        _body.AddChild(head);

        if (_team.ValueKind == JsonValueKind.Object)
        {
            var logo = CareerChrome.TeamLogo(_team, 54);
            logo.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.AddChild(logo);
        }

        var info = new VBoxContainer { CustomMinimumSize = new Vector2(180, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        info.AddThemeConstantOverride("separation", 3);
        head.AddChild(info);

        string nameText = S(_player, "name");
        int? num = Int(_player, "number");
        var name = Label((num.HasValue ? $"#{num.Value} " : "") + nameText.ToUpperInvariant(), 21, Text, true);
        name.Name = "PlayerCardName";
        info.AddChild(name);

        string clubName = _team.ValueKind == JsonValueKind.Object ? S(_team, "name") : "Свободный агент";
        string country = S(_player, "country");
        int? age = Int(_player, "age");
        info.AddChild(Label($"{clubName}" + (age.HasValue ? $" · {age.Value} лет" : "") + (country.Length > 0 ? $" · {country}" : ""), 12, Muted));

        var tags = new HFlowContainer();
        tags.AddThemeConstantOverride("h_separation", 5);
        tags.AddThemeConstantOverride("v_separation", 4);
        info.AddChild(tags);

        string pos = S(_player, "position");
        tags.AddChild(CareerPlayerList.PosBadge(pos));

        if (_team.ValueKind == JsonValueKind.Object)
        {
            if (S(_team, "captainId") == _id) tags.AddChild(Chip("Капитан", Gold, 10));
            else if (Member(_team, "assistantIds").ValueKind == JsonValueKind.Array && Member(_team, "assistantIds").EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String && x.GetString() == _id))
                tags.AddChild(Chip("Ассистент", Ice, 10));
        }
        else
        {
            string rights = S(_player, "rightsTeamId");
            if (rights.Length > 0 && age is < 28) tags.AddChild(Chip("ОСА (" + S(Member(_teams, rights), "short") + ")", rights == _userId ? Good : Accent, 10));
            else tags.AddChild(Chip("НСА", Muted, 10));
        }
        if (Bool(_player, "inVhl"))
        {
            string farmName = S(Member(_state, "league"), "farmName");
            tags.AddChild(Chip(farmName.Length > 0 ? farmName : "ВХЛ", Ice, 10));
        }
        if (Bool(_player, "inLtir")) tags.AddChild(Chip("ДСБТ", Accent, 10));
        if (NationalityRules.IsLegionnaire(country)) tags.AddChild(Chip("ЛЕГ", Gold, 10));
        if (Bool(_player, "playingThroughInjury")) tags.AddChild(Chip("На уколах", Accent, 10));

        // Rating badge box
        var boxes = new HBoxContainer();
        boxes.AddThemeConstantOverride("separation", 6);
        head.AddChild(boxes);

        var ovrRaw = Int(_player, "overall");
        var potRaw = Int(_player, "potential");
        double knowledge = N(Member(Member(_state, "scouting"), "knowledge"), _id);
        double scoutLvl = Member(Member(Member(_teams, _userId), "facilities"), "scouting").ValueKind == JsonValueKind.Number
            ? N(Member(Member(_teams, _userId), "facilities"), "scouting")
            : 1;

        string ovrText = "—", potText = "—";
        int ovrValue = 0;
        if (ovrRaw.HasValue)
        {
            var est = CareerScouting.Overall(_id, _season, ovrRaw.Value, knowledge, scoutLvl, _own);
            ovrValue = est.Value;
            ovrText = est.Exact ? est.Value.ToString() : $"{est.Value}±{est.Error}";
            if (potRaw.HasValue)
            {
                var pEst = CareerScouting.Potential(_id, _season, ovrRaw.Value, potRaw.Value, age ?? 24, knowledge, scoutLvl, _own);
                potText = pEst.Exact ? pEst.Value.ToString() : $"{pEst.Value}±{pEst.Error}";
            }
        }
        var ovrTone = ovrValue >= 84 ? Gold : ovrValue >= 76 ? Ice : Text;
        boxes.AddChild(MetricBadge("ОБЩ", ovrText, ovrTone));
        boxes.AddChild(MetricBadge("ПОТ", potText, potRaw is >= 82 ? Good : Muted));
    }

    private static PanelContainer MetricBadge(string cap, string val, Color tone)
    {
        var cell = new PanelContainer { CustomMinimumSize = new Vector2(58, 0) };
        cell.AddThemeStyleboxOverride("panel", UiTheme.Flat(UiTheme.Surface2, UiTheme.RadiusSmall, 8, 5, new Color(tone, .35f), 1));
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 0);
        cell.AddChild(col);
        var v = Label(val, 18, tone, true);
        v.HorizontalAlignment = HorizontalAlignment.Center;
        v.AutowrapMode = TextServer.AutowrapMode.Off;
        col.AddChild(v);
        var c = Label(cap, 9, Muted);
        c.HorizontalAlignment = HorizontalAlignment.Center;
        col.AddChild(c);
        return cell;
    }

    private void InfoTiles()
    {
        var c = Member(_player, "contract");
        var grid = new GridContainer { Columns = Size.X >= 520 ? 4 : 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        _body.AddChild(grid);

        long? sal = Long(c, "salary");
        int? yrs = Int(c, "years");
        var next = Member(c, "next");
        bool extended = next.ValueKind == JsonValueKind.Object;
        string flags = "";
        if (Bool(c, "nmc")) flags += "НМК";
        if (Bool(c, "twoWay")) flags += (flags.Length > 0 ? " · " : "") + "2-ст.";

        grid.AddChild(CareerChrome.Stat("Зарплата", CareerChrome.StatValue(sal.HasValue ? CareerChrome.Money(sal.Value) : "—", Text), sal.HasValue ? "за сезон" : "нет контракта"));
        grid.AddChild(CareerChrome.Stat("Срок", CareerChrome.StatValue(yrs.HasValue ? $"{yrs.Value} г." : "—", extended ? Good : yrs is <= 1 ? Gold : Text), extended ? $"продлён ({CareerChrome.Money(N(next, "salary"))})" : flags.Length > 0 ? flags : "действующий"));

        var morale = Int(_player, "morale");
        double? rawFatigue = Member(_player, "fatigue") is { ValueKind: JsonValueKind.Number } fv && fv.TryGetDouble(out double fd) && double.IsFinite(fd) ? fd : null;
        int? fresh = rawFatigue.HasValue ? (int)Math.Clamp(Math.Floor(100 - rawFatigue.Value + .5), 0, 100) : null;
        grid.AddChild(CareerChrome.Stat("Мораль", CareerChrome.StatValue(morale.HasValue ? $"{morale.Value}" : "—", morale is >= 70 ? Good : morale is < 45 ? Accent : Ice), morale.HasValue ? "из 100" : ""));
        grid.AddChild(CareerChrome.Stat("Свежесть", CareerChrome.StatValue(fresh.HasValue ? $"{fresh.Value}%" : "—", fresh is >= 75 ? Good : fresh is < 50 ? Accent : Text), _own ? "готовность" : "оценка"));
    }

    private void InjuryBanner()
    {
        var rawInjury = Member(_player, "injury");
        int? injuryDays = Int(rawInjury, "days");
        if (rawInjury.ValueKind == JsonValueKind.Object && injuryDays is >= 1 and <= 5000)
        {
            var schedule = Member(_state, "schedule");
            int regular = 0;
            if (schedule.ValueKind == JsonValueKind.Array)
                foreach (var day in schedule.EnumerateArray())
                {
                    if (day.ValueKind == JsonValueKind.Array && day.EnumerateArray().Any(g => GetText(g, "kind", "") == "playoff")) break;
                    regular++;
                    if (regular >= 5000) break;
                }
            int? curDay = Int(_state, "day");
            int year = SeasonSchedule.StartYear(_season);
            string date = curDay is >= 0 and <= 5000 && year is >= 100 and <= 9900
                ? " · возвращение ~" + MedicalRules.InjuryReturnDate(curDay.Value, injuryDays.Value, regular, _season)
                : "";
            var box = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            box.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Accent, .14f), UiTheme.RadiusSmall, 12, 8, Accent, 1));
            box.AddChild(Label($"Травма: {GetText(rawInjury, "name")} · {MedicalRules.FormatInjuryDays(injuryDays.Value)}{date}" + (Bool(_player, "inLtir") ? " · ДСБТ" : ""), 12, Accent, true));
            _body.AddChild(box);
        }
        else if (Bool(_player, "inLtir"))
        {
            var box = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            box.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Accent, .12f), UiTheme.RadiusSmall, 12, 8, new Color(Accent, .6f), 1));
            box.AddChild(Label("Игрок находится в списке долгосрочно травмированных (ДСБТ).", 12, Accent));
            _body.AddChild(box);
        }
    }

    private void StatsBlock()
    {
        var st = Member(_player, "stats");
        if (st.ValueKind != JsonValueKind.Object) return;
        bool goalie = S(_player, "position") == "G";
        var box = PanelBox(_body, "Текущий сезон");
        var gp = (int)N(st, "gp");
        if (goalie)
        {
            double sa = N(st, "shotsAgainst"), sv = N(st, "saves"), min = N(st, "minutes");
            string svPct = sa > 0 ? (sv / sa * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%" : "—";
            string gaa = min > 0 ? ((sa - sv) * 60 / min).ToString("0.00", CultureInfo.InvariantCulture) : "—";
            box.AddChild(Label($"Игры: {gp} · Победы: {N(st, "wins"):0} · Сухие: {N(st, "shutouts"):0} · %ОБ: {svPct} · КН: {gaa}", 13, Ice));
        }
        else
        {
            int g = (int)N(st, "goals"), a = (int)N(st, "assists"), pm = (int)N(st, "plusMinus");
            string pmTxt = pm > 0 ? $"+{pm}" : pm.ToString();
            box.AddChild(Label($"Игры: {gp} · Голы: {g} · Передачи: {a} · Очки: {g + a} · +/−: {pmTxt} · Броски: {N(st, "shots"):0} · Штраф: {N(st, "pim"):0}", 13, Ice));
        }
    }

    private void CareerHistory()
    {
        if (Member(_player, "history").ValueKind != JsonValueKind.Array || Member(_player, "stats").ValueKind != JsonValueKind.Object) return;
        try
        {
            var minimalState = new JsonObject { ["league"] = new JsonObject { ["season"] = _season } };
            var playerNode = JsonNode.Parse(_player.GetRawText())!.AsObject();
            var rows = CareerStatistics.CareerRows(minimalState, playerNode);
            var table = new PlayerCareerTable(rows, S(_player, "position") == "G", _teams);
            if (_openTeam != null) table.TeamRequested += id => { var open = _openTeam; Close(); open(id); };
            _body.AddChild(table);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or OverflowException)
        {
            _body.AddChild(Label("История карьеры недоступна: неполные данные игрока.", 12, Muted));
        }
    }

    private void SkillsBlock()
    {
        var skills = Member(_player, "skills");
        if (skills.ValueKind != JsonValueKind.Object) return;
        var box = PanelBox(_body, _own ? "Навыки" : "Навыки (по данным скаутов)");
        var grid = new GridContainer { Columns = Size.X >= 520 ? 2 : 1, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 18);
        grid.AddThemeConstantOverride("v_separation", 6);
        box.AddChild(grid);

        bool hideExact = !_own;
        foreach (var (key, title) in new[] {
            ("skating", "Катание"), ("shooting", "Бросок"), ("passing", "Пас"),
            ("puckControl", "Владение шайбой"), ("checking", "Силовая игра"), ("defense", "Оборона"),
            ("reflexes", "Рефлексы"), ("positioning", "Позиционная игра"),
            ("reboundControl", "Контроль отскоков"), ("puckHandling", "Игра клюшкой"), ("endurance", "Выносливость")
        })
        {
            if (Int(skills, key) is not int raw) continue;
            var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 8);
            var lbl = Label(title, 12, Muted);
            lbl.CustomMinimumSize = new Vector2(124, 0);
            lbl.AutowrapMode = TextServer.AutowrapMode.Off;
            row.AddChild(lbl);

            var bar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = hideExact ? Math.Clamp(raw, 40, 99) : raw, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 7), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var tone = raw >= 82 ? Good : raw >= 74 ? Ice : raw >= 65 ? Gold : Muted;
            bar.AddThemeStyleboxOverride("background", UiTheme.Flat(UiTheme.Surface2, 3, 0, 0));
            bar.AddThemeStyleboxOverride("fill", UiTheme.Flat(tone, 3, 0, 0));
            row.AddChild(bar);

            var valLbl = Label(hideExact ? (raw >= 82 ? "выс." : raw >= 72 ? "хор." : "сред.") : raw.ToString(), 12, hideExact ? Muted : Text, !hideExact);
            valLbl.CustomMinimumSize = new Vector2(36, 0);
            valLbl.HorizontalAlignment = HorizontalAlignment.Right;
            valLbl.AutowrapMode = TextServer.AutowrapMode.Off;
            row.AddChild(valLbl);
            grid.AddChild(row);
        }
    }

    private void Footer()
    {
        var bar = new HFlowContainer { Name = "PlayerCardActions" };
        bar.AddThemeConstantOverride("h_separation", 8);
        bar.AddThemeConstantOverride("v_separation", 8);
        _body.AddChild(bar);

        if (_action != null && _player.ValueKind == JsonValueKind.Object)
        {
            if (_own)
            {
                var mgmt = Button("Роли и состав");
                mgmt.Name = "PlayerCardManage";
                MakePrimary(mgmt);
                bar.AddChild(mgmt);
                mgmt.Pressed += () => { var act = _action; string pid = _id; Close(); act("manage", pid); };

                var deal = Button("Контракт");
                deal.Name = "PlayerCardContract";
                bar.AddChild(deal);
                deal.Pressed += () => { var act = _action; string pid = _id; Close(); act("contracts", pid); };
            }
            else if (_teamId.Length == 0)
            {
                var deal = Button("Переговоры");
                deal.Name = "PlayerCardNegotiate";
                MakePrimary(deal);
                bar.AddChild(deal);
                deal.Pressed += () => { var act = _action; string pid = _id; Close(); act("market", pid); };
            }
            else
            {
                var trade = Button("⇄ Обмен");
                trade.Name = "PlayerCardTrade";
                MakePrimary(trade);
                bar.AddChild(trade);
                trade.Pressed += () => { var act = _action; string pid = _id; Close(); act("trades", pid); };
            }
        }
        if (_openTeam != null && _teamId.Length > 0)
        {
            var club = Button("Клуб");
            club.Name = "PlayerCardTeam";
            bar.AddChild(club);
            club.Pressed += () => { var open = _openTeam; string tid = _teamId; Close(); open(tid); };
        }
        var close = Button("Закрыть");
        close.Name = "PlayerCardClose";
        MakeGhost(close);
        bar.AddChild(close);
        close.Pressed += Close;
    }
}
