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
    internal LegacyRosterPanel(JsonElement state, bool careerSlot = false)
    {
        _careerSlot = careerSlot;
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
        AddChild(Label(_careerSlot ? "Карточки состава. Роли, переходы и контракты доступны на вкладке «Управление»." : "Просмотр данных файла. Изменение состава недоступно.", 12, Ice));
        var tabs = new HFlowContainer(); AddChild(tabs);
        foreach (var (id, title) in new[] { ("F", "Нападающие"), ("D", "Защитники"), ("G", "Вратари"), ("U23", "U23"), ("VHL", "Фарм") })
        {
            var button = Button(title); button.Name = "RosterTab_" + id; _tabs[id] = button; tabs.AddChild(button);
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
        foreach (var (id, button) in _tabs) button.AddThemeStyleboxOverride("normal", Box(id == _group ? new Color(Ice.R, Ice.G, Ice.B, .15f) : Panel2, id == _group ? Ice : Line));
        foreach (Node child in _list.GetChildren()) { _list.RemoveChild(child); child.QueueFree(); }
        bool Match(Player p) => _group switch { "F" => p.Position is "C" or "LW" or "RW" or "Ц" or "ЛК" or "ПК", "D" => p.Position is "D" or "З", "G" => p.Position is "G" or "В", "U23" => p.Age <= 23, "VHL" => p.Farm, _ => false };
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
            var b = Button($"#{Val(player.Number)}  {player.Name}\n{Position(player.Position)} · {Val(player.Age)} лет · ОБЩ {Val(player.Overall)}{(player.Farm ? " · ВЛ" : "")}{(Member(player.Raw, "injury").ValueKind == JsonValueKind.Object ? " · травма" : "")}{(Bool(player.Raw,"inLtir") ? " · ДСБТ" : "")}");
            b.Name = "RosterPlayer_" + player.Id; b.Alignment = HorizontalAlignment.Left; b.ClipText = true; b.TooltipText = b.Text; b.CustomMinimumSize = new Vector2(0, 50); _list.AddChild(b);
            b.Pressed += () => ShowPlayer(player);
        }
    }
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
