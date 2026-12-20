using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// PlayerCareer.tsx: «Статистика по сезонам» — the regular season / playoffs switch, the clubs of the career
/// (careerStats.ts careerClubs), the table by season and club (skaters И Ш П О +/− Штр Бр, goalies И В П ПО СО %ОБ КН) and the totals.
/// A column is summed only when every row has it, as in the original; rows of old saves (no kind) are marked with *.
/// </summary>
internal sealed partial class PlayerCareerTable : VBoxContainer
{
    private readonly JsonArray _rows;
    private readonly bool _goalie;
    private readonly JsonElement _teams;
    private string _stage = "regular";
    private VBoxContainer _host = null!;
    private readonly Dictionary<string, Button> _stages = new();

    /// <summary>A club chip clicked (TeamInfo.tsx TeamLink): the team id.</summary>
    internal event Action<string>? TeamRequested;

    internal PlayerCareerTable(JsonArray rows, bool goalie, JsonElement teams)
    {
        _rows = rows; _goalie = goalie; _teams = teams; Name = "PlayerHistory"; SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 8);
    }

    private static string? Kind(JsonObject r) => r["kind"] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    private static string Text(JsonObject r, string k) => r[k] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";
    private static double? Num(JsonObject r, string k) => r[k] is JsonValue v && v.TryGetValue<double>(out var d) && double.IsFinite(d) ? d : null;
    private static string N(double? v) => v is double d ? d.ToString("0", CultureInfo.InvariantCulture) : "—";
    private string Short(string id) { if (_teams.ValueKind == JsonValueKind.Object && _teams.TryGetProperty(id, out var t) && t.ValueKind == JsonValueKind.Object) { var s = t.TryGetProperty("short", out var x) && x.ValueKind == JsonValueKind.String ? x.GetString() ?? "" : ""; return s.Length > 0 ? s : id; } return id.Length > 0 ? id : "—"; }
    private JsonElement Team(string id) => _teams.ValueKind == JsonValueKind.Object && _teams.TryGetProperty(id, out var t) ? t : default;
    private List<JsonObject> All => _rows.OfType<JsonObject>().ToList();

    public override void _Ready()
    {
        var head = new HFlowContainer(); head.AddThemeConstantOverride("h_separation", 8); head.AddThemeConstantOverride("v_separation", 6); AddChild(head);
        var title = Label("СТАТИСТИКА ПО СЕЗОНАМ", 11, Muted); title.AutowrapMode = TextServer.AutowrapMode.Off; title.SizeFlagsHorizontal = SizeFlags.ExpandFill; title.SizeFlagsVertical = SizeFlags.ShrinkCenter; head.AddChild(title);
        bool playoffGames = All.Any(r => Kind(r) == "playoff" && (Num(r, "gp") ?? 0) > 0);
        foreach (var (k, l) in new[] { ("regular", "Регулярка"), ("playoff", "Плей-офф") })
        {
            var b = Button(l); b.Name = "CareerStage_" + k; string key = k; b.Disabled = k == "playoff" && !playoffGames;
            b.Pressed += () => { _stage = key; Paint(); Fill(); }; head.AddChild(b); _stages[k] = b;
        }
        Clubs();
        _host = new VBoxContainer(); _host.AddThemeConstantOverride("separation", 4); AddChild(_host);
        Paint(); Fill();
        if (All.Any(r => Kind(r) == null)) AddChild(Small("* Сезон из старого сохранения: регулярный чемпионат и плей-офф вместе, клуб — на конец сезона."));
    }
    private static Label Small(string text) { var l = Label(text, 10, Muted); return l; }
    private void Paint() { foreach (var (k, b) in _stages) CareerPlayerList.Tab(b, k == _stage, Ice); }

    private void Clubs()
    {
        var clubs = new List<(string Team, string From, string To, double Gp)>();
        foreach (var r in All)
        {
            string team = Text(r, "teamId"); if (team.Length == 0) continue;
            if (clubs.Count > 0 && clubs[^1].Team == team) clubs[^1] = (team, clubs[^1].From, Text(r, "season"), clubs[^1].Gp + (Num(r, "gp") ?? 0));
            else clubs.Add((team, Text(r, "season"), Text(r, "season"), Num(r, "gp") ?? 0));
        }
        if (clubs.Count == 0) return;
        var flow = new HFlowContainer { Name = "CareerClubs" }; flow.AddThemeConstantOverride("h_separation", 6); flow.AddThemeConstantOverride("v_separation", 4); AddChild(flow);
        flow.AddChild(Small("Клубы:"));
        for (int i = 0; i < clubs.Count; i++)
        {
            var c = clubs[i]; if (i > 0) flow.AddChild(Small("→"));
        var cs = UiTheme.Flat(new Color("090e17", .86f), 2, 6, 2, new Color(1, 1, 1, .12f), 1); var chip = new PanelContainer { Name = "CareerClub_" + c.Team, TooltipText = $"{Short(c.Team)}: {c.Gp:0} матчей · о клубе", MouseDefaultCursorShape = CursorShape.PointingHand }; chip.AddThemeStyleboxOverride("panel", cs); flow.AddChild(chip);
            string teamId = c.Team;
            chip.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) TeamRequested?.Invoke(teamId); };
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 4); chip.AddChild(row);
            var logo = CareerChrome.TeamLogo(Team(c.Team), 14); logo.SizeFlagsVertical = SizeFlags.ShrinkCenter; logo.MouseFilter = MouseFilterEnum.Ignore; row.AddChild(logo);
            var name = Label(Short(c.Team), 11, PreviewUi.Text, true); name.AutowrapMode = TextServer.AutowrapMode.Off; row.AddChild(name);
            var years = Label(c.From == c.To ? c.From : $"{c.From}–{c.To}", 11, Muted); years.AutowrapMode = TextServer.AutowrapMode.Off; row.AddChild(years);
        }
    }

    private string[] Cells(Func<string, double?> v)
    {
        string Pct() => v("saves") is double s && v("shotsAgainst") is double sa && sa > 0 ? (s / sa * 100).ToString("0.0", CultureInfo.InvariantCulture) : "—";
        string Gaa() => v("saves") is double s && v("shotsAgainst") is double sa && v("minutes") is double m && m > 0 ? ((sa - s) * 60 / m).ToString("0.00", CultureInfo.InvariantCulture) : "—";
        string Signed() => v("plusMinus") is double d ? (d > 0 ? "+" : "") + d.ToString("0", CultureInfo.InvariantCulture) : "—";
        return _goalie ? new[] { N(v("gp")), N(v("wins")), N(v("losses")), N(v("otl")), N(v("shutouts")), Pct(), Gaa() }
            : new[] { N(v("gp")), N(v("goals")), N(v("assists")), N((v("goals") ?? 0) + (v("assists") ?? 0)), Signed(), N(v("pim")), N(v("shots")) };
    }

    private void Fill()
    {
        foreach (Node c in _host.GetChildren()) { _host.RemoveChild(c); c.QueueFree(); }
        var rows = All.Where(r => _stage == "playoff" ? Kind(r) == "playoff" : Kind(r) != "playoff").ToList();
        string[] heads = _goalie ? new[] { "И", "В", "П", "ПО", "СО", "%ОБ", "КН" } : new[] { "И", "Ш", "П", "О", "+/−", "Штр", "Бр" };
        var scroll = new ScrollContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled }; _host.AddChild(scroll);
        var grid = new GridContainer { Name = "CareerTable", Columns = 3 + heads.Length, SizeFlagsHorizontal = SizeFlags.ExpandFill }; grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 4); scroll.AddChild(grid);
        Label Cell(string text, Color tone, bool left = false, bool bold = false)
        {
            var l = Label(text, 12, tone, bold); l.AutowrapMode = TextServer.AutowrapMode.Off; l.HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right; grid.AddChild(l); return l;
        }
        Cell("Сезон", Muted, true); Cell("Клуб", Muted, true); Cell("ОВР", Muted).TooltipText = "Рейтинг в конце сезона"; foreach (string h in heads) Cell(h, Muted);
        int strong = _goalie ? 1 : 3;
        foreach (var r in rows)
        {
            bool current = r["current"] is JsonValue cv && cv.TryGetValue<bool>(out var b) && b; var tone = current ? Ice : PreviewUi.Text;
            var season = Cell(Text(r, "season") + (Kind(r) == null ? " *" : "") + (current ? " · идёт" : ""), tone, true); season.Name = current ? "CareerRowCurrent" : "CareerRow";
            string team = Text(r, "teamId");
            var club = new HBoxContainer(); club.AddThemeConstantOverride("separation", 4); grid.AddChild(club);
            if (team.Length > 0) { var logo = CareerChrome.TeamLogo(Team(team), 16); logo.SizeFlagsVertical = SizeFlags.ShrinkCenter; club.AddChild(logo); }
            var cn = Label(team.Length > 0 ? Short(team) : "—", 12, team.Length > 0 ? tone : Muted); cn.AutowrapMode = TextServer.AutowrapMode.Off; club.AddChild(cn);
            Cell(N(Num(r, "overall")), Muted);
            var cells = Cells(k => Num(r, k)); for (int i = 0; i < cells.Length; i++) Cell(cells[i], tone, false, i == strong);
        }
        if (rows.Count == 0) { _host.AddChild(Small(_stage == "playoff" ? "Игр в плей-офф пока нет" : "Матчей пока нет")); return; }
        if (rows.Count > 1)
        {
            var total = Cell("Всего" + (_stage == "playoff" ? " в плей-офф" : ""), PreviewUi.Text, true, true); total.Name = "CareerTotal"; Cell("", Muted); Cell("", Muted);
            double? Sum(string k) => rows.All(r => Num(r, k) != null) || k is "gp" or "goals" or "assists" or "wins" or "shutouts" ? rows.Sum(r => Num(r, k) ?? 0) : null;
            foreach (string c in Cells(Sum)) Cell(c, PreviewUi.Text, false, true);
        }
    }

    /// <summary>Smoke: the rows of the regular season and the playoffs (when there are any) are shown.</summary>
    internal void Smoke()
    {
        int regular = All.Count(r => Kind(r) != "playoff");
        if (FindChildren("*CareerRow*", "Label", true, false).Count != regular) throw new Exception("Career table rows differ");
        if (_stages.TryGetValue("playoff", out var po) && !po.Disabled)
        {
            po.EmitSignal(BaseButton.SignalName.Pressed);
            if (FindChildren("*CareerRow*", "Label", true, false).Count(n => n.IsInsideTree()) == 0) throw new Exception("Career playoff rows missing");
            _stages["regular"].EmitSignal(BaseButton.SignalName.Pressed);
        }
    }
}
