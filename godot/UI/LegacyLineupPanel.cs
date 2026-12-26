using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using HockeyManagerSimulator.Game;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

// NHL-style interactive lineup board: tap any player card (on lines, special teams, goalies or reserve)
// and tap any destination slot to swap/move in one tap. Legacy dropdown editor stays collapsed below for fallback/smoke.
internal partial class LegacyLineupPanel : VBoxContainer
{
    private sealed record SlotRef(string Key, int Row, int Col, string? PlayerId, string Label);
    private static string _savedSection = "5v5";

    private readonly JsonElement _lineup, _players, _team, _state;
    private readonly bool _careerSlot;
    private CareerLineupEditor? _editor;
    private Control? _editorWrap;
    private HBoxContainer? _swapBar;
    private Godot.Label? _swapText;
    private Godot.Button? _swapClearBtn, _swapCancelBtn;
    private Godot.Label? _inlineHint;
    private readonly List<(SlotRef Ref, PanelContainer Card, bool IsReserve, bool IsGoalieSlot, bool IsSpecial)> _cardRefs = new();
    private SlotRef? _picked;
    private string _activeSection = "5v5";

    internal event Action<string, JsonObject>? ActionRequested;
    private readonly Dictionary<string, double>? _games, _practice;
    private readonly Dictionary<string, List<string?>> _slots = new();
    private readonly HashSet<string> _dressed5v5 = new();
    private string _captainId = "";
    private readonly HashSet<string> _assistantIds = new();

    internal LegacyLineupPanel(JsonElement state, bool careerSlot = false)
    {
        _state = state; _careerSlot = careerSlot;
        var team = Member(Member(state, "teams"), GetText(state, "userTeamId", ""));
        _team = team; _lineup = Member(team, "lineup"); _players = Member(state, "players");
        _games = ReadMap(Member(team, "chemGP")); _practice = ReadMap(Member(team, "chemPractice"));
        _captainId = Id(Member(_team, "captainId")) ?? "";
        var rawAs = Member(_team, "assistantIds");
        if (rawAs.ValueKind == JsonValueKind.Array)
            foreach (var x in rawAs.EnumerateArray()) if (Id(x) is string aid) _assistantIds.Add(aid);

        foreach (var (key, count) in new[] { ("F", 4), ("D", 3) })
        {
            var lines = Member(_lineup, key); var values = new List<string?>();
            if (lines.ValueKind == JsonValueKind.Array)
                foreach (var line in lines.EnumerateArray().Take(count))
                {
                    int size = key == "F" ? 3 : 2; var row = new List<string?>();
                    if (line.ValueKind == JsonValueKind.Array) row.AddRange(line.EnumerateArray().Take(size).Select(Id));
                    while (row.Count < size) row.Add(null);
                    values.AddRange(row);
                    foreach (var pid in row) if (!string.IsNullOrEmpty(pid)) _dressed5v5.Add(pid);
                }
            _slots[key] = values;
        }
        foreach (string key in new[] { "pp1", "pp2", "pk1", "pk2" })
        {
            var raw = Member(_lineup, key);
            _slots[key] = raw.ValueKind == JsonValueKind.Array
                ? raw.EnumerateArray().Take(key.StartsWith("pp") ? 5 : 4).Select(Id).ToList()
                : new List<string?>();
            int need = key.StartsWith("pp") ? 5 : 4;
            while (_slots[key].Count < need) _slots[key].Add(null);
        }
        foreach (string key in new[] { "starterG", "backupG", "u20F", "u20D" })
            _slots[key] = new List<string?> { Id(Member(_lineup, key)) };
    }

    internal void SetStatus(string message)
    {
        _editor?.SetStatus(message);
        if (_inlineHint != null) { _inlineHint.Text = message; _inlineHint.Visible = !string.IsNullOrWhiteSpace(message); }
    }
    internal int SelectedSlot => _editor?.SelectedSlot ?? 0;
    internal void RestoreSlot(int slot) => _editor?.RestoreSlot(slot);

    private static Dictionary<string, double>? ReadMap(JsonElement raw)
    {
        var map = new Dictionary<string, double>();
        if (raw.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return map;
        if (raw.ValueKind != JsonValueKind.Object) return null;
        foreach (var p in raw.EnumerateObject())
        {
            if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetDouble(out double n) || !double.IsFinite(n)) return null;
            map[p.Name] = n;
        }
        return map;
    }

    private bool TryPlayers(IEnumerable<string?> ids, out Dictionary<string, Chemistry.Player> players)
    {
        players = new Dictionary<string, Chemistry.Player>();
        foreach (string id in ids.Where(x => !string.IsNullOrEmpty(x)).Select(x => x!).Distinct())
        {
            var p = Member(_players, id); var skills = Member(p, "skills"); var hand = Member(p, "hand");
            var weight = Member(p, "weight"); var pos = Member(p, "position");
            if (p.ValueKind != JsonValueKind.Object || skills.ValueKind != JsonValueKind.Object || hand.ValueKind != JsonValueKind.String
                || weight.ValueKind != JsonValueKind.Number || !weight.TryGetDouble(out double w) || !double.IsFinite(w) || pos.ValueKind != JsonValueKind.String)
                return false;
            var dict = new Dictionary<string, double?>();
            foreach (var sk in skills.EnumerateObject())
            {
                if (sk.Value.ValueKind == JsonValueKind.Null) dict[sk.Name] = null;
                else if (sk.Value.ValueKind == JsonValueKind.Number && sk.Value.TryGetDouble(out double n) && double.IsFinite(n)) dict[sk.Name] = n;
                else return false;
            }
            players[id] = new Chemistry.Player(id, pos.GetString() ?? "", Int(p, "age") ?? 0, Int(p, "overall") ?? 0, Int(p, "morale") ?? 0, w, hand.GetString(), dict);
        }
        return true;
    }

    private string? ChemistryText(string key, int index)
    {
        int size = key == "F" ? 3 : 2; var ids = _slots[key].Skip(index * size).Take(size).ToArray();
        if (ids.Length == 0) return null;
        if (_games == null || _practice == null || !TryPlayers(ids, out var players)) return "Сыгранность: недостаточно данных";
        var result = key == "F" ? Chemistry.ForwardChemistry(ids, players, _games, _practice) : Chemistry.DefenseChemistry(ids, players, _games, _practice);
        string score = result.Score > 0 ? "+" + result.Score.ToString(CultureInfo.InvariantCulture) : result.Score.ToString(CultureInfo.InvariantCulture);
        return $"Сыгранность {score} · {result.Summary}";
    }

    private int? LineAvgOvr(IEnumerable<string?> ids)
    {
        int sum = 0, n = 0;
        foreach (var id in ids)
        {
            if (string.IsNullOrEmpty(id)) continue;
            var o = Int(Member(_players, id), "overall");
            if (o.HasValue) { sum += o.Value; n++; }
        }
        return n > 0 ? (int)Math.Round(sum / (double)n) : null;
    }

    private static string? Id(JsonElement value) => value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    private string PlayerName(string? id)
    {
        if (string.IsNullOrEmpty(id)) return "—";
        var p = Member(_players, id); return p.ValueKind == JsonValueKind.Object ? GetText(p, "name", id) : id + " · нет данных";
    }
    private bool IsGoalieId(string? id) => !string.IsNullOrEmpty(id) && GetText(Member(_players, id), "position", "") == "G";

    public override void _Ready()
    {
        Name = "LineupView"; SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 10);
        AddChild(Label(_careerSlot ? "ЗВЕНЬЯ" : "ЗВЕНЬЯ · СОХРАНЕНИЕ", 20, Text, true));
        AddChild(Label(_careerSlot ? "Нажмите игрока, затем любое место или другого игрока — мгновенный обмен как в NHL." : "Только просмотр записанных звеньев. Изменения недоступны.", 12, Ice));

        if (_lineup.ValueKind != JsonValueKind.Object) { AddChild(Label("В файле нет данных о звеньях", 13, Muted)); return; }

        if (_careerSlot)
        {
            BuildSwapBar();
            _inlineHint = Label("", 12, Gold); _inlineHint.Name = "LineupHint"; _inlineHint.Visible = false; AddChild(_inlineHint);
        }

        // 5x5 lines
        var even = PanelBox(this, "Равные составы"); even.Name = "EvenStrength";
        if (Member(_team, "chemGP").ValueKind is JsonValueKind.Undefined or JsonValueKind.Null || Member(_team, "chemPractice").ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            even.AddChild(Label("Отсутствующая история игр или тренировок считается нулевой, как в оригинале.", 12, Muted));
        for (int i = 0; i < 4; i++)
        {
            int row = i;
            var refs = _slots["F"].Skip(i * 3).Take(3).Select((id, col) => new SlotRef("F", row, col, id, $"{row + 1}-е звено · {col + 1}")).ToList();
            AddLine(even, $"{i + 1}-е звено", refs, ChemistryText("F", i), "ChemF" + i, isGoalie: false, isSpecial: false);
        }
        for (int i = 0; i < 3; i++)
        {
            int row = i;
            var refs = _slots["D"].Skip(i * 2).Take(2).Select((id, col) => new SlotRef("D", row, col, id, $"{row + 1}-я пара · {col + 1}")).ToList();
            AddLine(even, $"{i + 1}-я пара", refs, ChemistryText("D", i), "ChemD" + i, isGoalie: false, isSpecial: false);
        }
        if (_careerSlot) AddReserveBench(even, goaliesOnly: false, title: "Резерв (запасные полевые)");

        // Goalies and U20
        var goalies = PanelBox(this, "Вратари и U20"); goalies.Name = "LineupGoalies";
        foreach (var (key, title, gOnly) in new[] { ("starterG", "Основной", true), ("backupG", "Запасной", true), ("u20F", "U20 нападающий", false), ("u20D", "U20 защитник", false) })
            AddLine(goalies, title, new[] { new SlotRef(key, 0, 0, _slots[key][0], title) }, isGoalie: gOnly, isSpecial: false);
        foreach (string key in new[] { "starterG", "backupG" })
        {
            string? id = _slots[key][0]; if (string.IsNullOrEmpty(id)) continue; var p = Member(_players, id); var fatigue = Member(p, "fatigue");
            if (fatigue.ValueKind == JsonValueKind.Number && fatigue.TryGetDouble(out var f) && double.IsFinite(f))
            {
                int fresh = (int)Math.Clamp(Math.Floor(100 - f + .5), 0, 100); var tone = Chemistry.FreshnessTone(fresh);
                var label = Label($"{PlayerName(id)}: свежесть {fresh} · {tone.Label}", 12, Muted); label.Name = "Freshness_" + key; goalies.AddChild(label);
            }
        }
        if (_careerSlot) AddReserveBench(goalies, goaliesOnly: true, title: "Другие вратари клуба");

        // Leaders and tactics
        var leaders = PanelBox(this, "Лидеры и тактика"); leaders.Name = "LineupLeadership";
        var captain = Member(_team, "captainId"); var assistants = Member(_team, "assistantIds");
        var captainLabel = Label(captain.ValueKind == JsonValueKind.Undefined ? "Капитан: нет данных" : "Капитан: " + PlayerName(Id(captain)), 13); captainLabel.Name = "SavedCaptain"; leaders.AddChild(captainLabel);
        var assistantsLabel = Label(assistants.ValueKind == JsonValueKind.Array ? "Ассистенты: " + string.Join("  ·  ", assistants.EnumerateArray().Take(2).Select(x => PlayerName(Id(x)))) : "Ассистенты: нет данных", 13); assistantsLabel.Name = "SavedAssistants"; leaders.AddChild(assistantsLabel);
        var tactics = Member(_team, "tactics");
        if (tactics.ValueKind == JsonValueKind.Object)
            leaders.AddChild(Label($"Форчекинг: {GetText(tactics, "forecheck", "по умолчанию")} · атака: {GetText(tactics, "style", "по умолчанию")} · снятие вратаря: {GetText(tactics, "pullGoalie", "по умолчанию")}", 12, Muted));
        else leaders.AddChild(Label("Тактика: нет данных", 12, Muted));

        // Special units
        var special = PanelBox(this, "Спецбригады"); special.Name = "SpecialUnits";
        if (_careerSlot)
        {
            var specAuto = new GridContainer { Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            specAuto.AddThemeConstantOverride("h_separation", 6); specAuto.AddThemeConstantOverride("v_separation", 6);
            special.AddChild(specAuto);
            foreach (var (title, kind) in new[] { ("Авто ЧБ", "pp"), ("Авто ЧМ", "pk"), ("Все спец.", "all") })
            {
                string k = kind; var b = Button(title); b.CustomMinimumSize = new Vector2(0, 34);
                b.SizeFlagsHorizontal = SizeFlags.ExpandFill; b.ClipText = true; b.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                specAuto.AddChild(b); b.Pressed += () => ActionRequested?.Invoke("specialAuto", new JsonObject { ["kind"] = k });
            }
        }
        foreach (var (key, title) in new[] { ("pp1", "Большинство 1"), ("pp2", "Большинство 2"), ("pk1", "Меньшинство 1"), ("pk2", "Меньшинство 2") })
        {
            string k = key;
            var refs = _slots[key].Select((id, col) => new SlotRef(k, 0, col, id, $"{title} · {col + 1}")).ToList();
            AddLine(special, title, refs, isGoalie: false, isSpecial: true);
        }

        // Legacy fallback editor (collapsed by default so NHL-style board stays clean; keeps LineupPlayer/LineupApply nodes for smoke checks)
        if (_careerSlot)
        {
            var toggle = Button("Ручной выбор по списку ▸"); toggle.Name = "LineupManualToggle"; toggle.CustomMinimumSize = new Vector2(0, 34);
            MakeGhost(toggle); AddChild(toggle);
            _editorWrap = new VBoxContainer { Visible = false, SizeFlagsHorizontal = SizeFlags.ExpandFill }; AddChild(_editorWrap);
            _editor = new CareerLineupEditor(_state); _editorWrap.AddChild(_editor);
            _editor.ActionRequested += (action, args) => ActionRequested?.Invoke(action, args);
            toggle.Pressed += () => { _editorWrap.Visible = !_editorWrap.Visible; toggle.Text = _editorWrap.Visible ? "Скрыть выбор по списку ▾" : "Ручной выбор по списку ▸"; };
            AddSections(even, special, goalies, leaders);
        }
    }

    private void BuildSwapBar()
    {
        var bar = new PanelContainer { Name = "LineupSwapBar", Visible = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var bs = UiTheme.Flat(new Color(Gold, .14f), 8, 12, 8, Gold, 1); bs.BorderWidthLeft = 4;
        bar.AddThemeStyleboxOverride("panel", bs);
        _swapBar = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _swapBar.AddThemeConstantOverride("separation", 8);
        bar.AddChild(_swapBar);
        _swapText = Label("", 12, Colors.White, true); _swapText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _swapBar.AddChild(_swapText);
        _swapClearBtn = Button("Снять"); _swapClearBtn.Name = "LineupSwapClear"; _swapClearBtn.CustomMinimumSize = new Vector2(0, 30); MakeGhost(_swapClearBtn);
        _swapClearBtn.Pressed += () =>
        {
            if (_picked == null || _picked.Key == "RESERVE") return;
            var s = _picked; ClearPick();
            ActionRequested?.Invoke("lineupSlot", new JsonObject { ["slot"] = s.Key, ["row"] = s.Row, ["col"] = s.Col, ["id"] = null });
        };
        _swapBar.AddChild(_swapClearBtn);
        _swapCancelBtn = Button("Отмена"); _swapCancelBtn.Name = "LineupSwapCancel"; _swapCancelBtn.CustomMinimumSize = new Vector2(0, 30); MakeGhost(_swapCancelBtn);
        _swapCancelBtn.Pressed += ClearPick;
        _swapBar.AddChild(_swapCancelBtn);
        AddChild(bar);
    }

    private void ClearPick()
    {
        _picked = null;
        if (_swapBar?.GetParent() is Control p) p.Visible = false;
        RefreshCardHighlights();
    }

    private void OnSlotTapped(SlotRef target, bool isReserve, bool isGoalieSlot, bool isSpecial)
    {
        if (!_careerSlot) return;
        if (_inlineHint != null) _inlineHint.Visible = false;

        // First tap: select source player (ignore empty slots when nothing is picked)
        if (_picked == null)
        {
            if (string.IsNullOrEmpty(target.PlayerId))
            {
                SetStatus("Выберите игрока (на льду или в резерве), чтобы поставить его на это место.");
                return;
            }
            _picked = target;
            var p = Member(_players, target.PlayerId);
            string pos = Position(GetText(p, "position", ""));
            int? ovr = Int(p, "overall");
            if (_swapText != null)
                _swapText.Text = $"Выбран: {PlayerName(target.PlayerId)} ({pos}{(ovr.HasValue ? $" · {ovr}" : "")}) — нажмите место для обмена";
            if (_swapClearBtn != null) _swapClearBtn.Visible = target.Key != "RESERVE";
            if (_swapBar?.GetParent() is Control pBar) pBar.Visible = true;
            RefreshCardHighlights();
            return;
        }

        // Same card tapped twice: cancel
        if (_picked.Key == target.Key && _picked.Row == target.Row && _picked.Col == target.Col && _picked.PlayerId == target.PlayerId)
        {
            ClearPick();
            return;
        }

        // Determine which is the lineup slot and which player is going in
        bool srcReserve = _picked.Key == "RESERVE";
        bool dstReserve = isReserve;
        if (srcReserve && dstReserve)
        {
            // Switching selected reserve player to the newly tapped reserve player
            _picked = null;
            OnSlotTapped(target, isReserve, isGoalieSlot, isSpecial);
            return;
        }

        SlotRef dest = dstReserve ? _picked : target;
        string? putId = dstReserve ? target.PlayerId : _picked.PlayerId;
        bool destGoalie = dstReserve ? (_picked.Key is "starterG" or "backupG") : isGoalieSlot;
        bool destSpecial = dstReserve ? (_picked.Key.StartsWith("pp") || _picked.Key.StartsWith("pk")) : isSpecial;

        // Validate goalie vs skater
        if (!string.IsNullOrEmpty(putId))
        {
            bool g = IsGoalieId(putId);
            if (destGoalie != g)
            {
                SetStatus(destGoalie ? "В ворота можно поставить только вратаря." : "Вратаря нельзя поставить на позицию полевого игрока.");
                return;
            }
            if (destSpecial && !_dressed5v5.Contains(putId))
            {
                SetStatus("В спецбригады можно ставить только игроков из звеньев 5×5.");
                return;
            }
        }

        _savedSection = _activeSection;
        ClearPick();
        ActionRequested?.Invoke("lineupSlot", new JsonObject { ["slot"] = dest.Key, ["row"] = dest.Row, ["col"] = dest.Col, ["id"] = string.IsNullOrEmpty(putId) ? null : putId });
    }

    private void RefreshCardHighlights()
    {
        foreach (var (sRef, card, isRes, isG, isSpec) in _cardRefs)
        {
            bool selected = _picked != null && _picked.Key == sRef.Key && _picked.Row == sRef.Row && _picked.Col == sRef.Col && _picked.PlayerId == sRef.PlayerId;
            bool validTarget = false;
            if (_picked != null && !selected)
            {
                bool srcG = IsGoalieId(_picked.PlayerId);
                if (isRes && _picked.Key != "RESERVE")
                {
                    bool pGoalie = _picked.Key is "starterG" or "backupG";
                    bool pSpec = _picked.Key.StartsWith("pp") || _picked.Key.StartsWith("pk");
                    validTarget = IsGoalieId(sRef.PlayerId) == pGoalie && (!pSpec || (sRef.PlayerId != null && _dressed5v5.Contains(sRef.PlayerId)));
                }
                else if (!isRes)
                {
                    validTarget = srcG == isG && (!isSpec || string.IsNullOrEmpty(_picked.PlayerId) || _dressed5v5.Contains(_picked.PlayerId));
                }
            }
            var p = string.IsNullOrEmpty(sRef.PlayerId) ? default : Member(_players, sRef.PlayerId);
            bool hasP = p.ValueKind == JsonValueKind.Object;
            int? ovr = hasP ? Int(p, "overall") : null;
            var tierCol = ovr >= 84 ? Gold : ovr >= 76 ? Ice : new Color(1, 1, 1, .22f);
            var bg = selected ? new Color(Gold, .22f) : validTarget ? new Color(Ice, .10f) : hasP ? new Color(Color.FromHtml("#132338"), .92f) : new Color(0, 0, 0, .22f);
            var border = selected ? Gold : validTarget ? Ice : hasP ? new Color(tierCol, .45f) : new Color(1, 1, 1, .06f);
            var ss = UiTheme.Flat(bg, 7, 9, 8, border, selected ? 2 : 1);
            ss.BorderWidthTop = selected ? 3 : hasP ? 3 : 1;
            card.AddThemeStyleboxOverride("panel", ss);
        }
    }

    private void AddReserveBench(VBoxContainer parent, bool goaliesOnly, string title)
    {
        var ids = Member(_team, "players"); if (ids.ValueKind != JsonValueKind.Array) return;
        var dressedGoalies = new HashSet<string>();
        foreach (var k in new[] { "starterG", "backupG" }) if (_slots[k][0] is string gid) dressedGoalies.Add(gid);

        var reserve = new List<SlotRef>();
        foreach (var e in ids.EnumerateArray())
        {
            string? pid = Id(e); if (string.IsNullOrEmpty(pid)) continue;
            var p = Member(_players, pid); if (p.ValueKind != JsonValueKind.Object) continue;
            if (GetText(p, "inVhl", "") == "true" || Member(p, "inVhl").ValueKind == JsonValueKind.True) continue;
            bool g = GetText(p, "position", "") == "G";
            if (g != goaliesOnly) continue;
            if (goaliesOnly ? dressedGoalies.Contains(pid) : _dressed5v5.Contains(pid)) continue;
            reserve.Add(new SlotRef("RESERVE", 0, reserve.Count, pid, title));
        }
        reserve = reserve.OrderByDescending(r => Int(Member(_players, r.PlayerId!), "overall") ?? 0).ToList();
        if (reserve.Count == 0) return;

        AddLine(parent, $"{title} ({reserve.Count})", reserve, isGoalie: goaliesOnly, isSpecial: false, isReserve: true);
    }

    private void AddSections(Control even, Control special, Control goalies, Control leaders)
    {
        var head = new HFlowContainer { Name = "LineupHead" };
        head.AddThemeConstantOverride("h_separation", 8); head.AddThemeConstantOverride("v_separation", 6);
        AddChild(head); MoveChild(head, 2);
        var team = _team; int leagueLimit = Int(Member(_state, "league"), "foreignLimit") ?? NationalityRules.DefaultForeignLimit;
        int? limit = NationalityRules.TeamForeignLimit(GetText(team, "id", ""), GetText(team, "city", ""), GetText(team, "name", ""), leagueLimit);
        int legs = new[] { "F", "D", "starterG", "backupG", "u20F", "u20D" }.SelectMany(k => _slots[k]).Where(id => !string.IsNullOrEmpty(id)).Distinct().Count(id => NationalityRules.IsLegionnaire(GetText(Member(_players, id!), "country", "")));
        var tag = limit is int fl ? Chip($"Легионеры: {legs} / {fl}", legs > fl ? Accent : legs == fl ? Gold : Ice, 11) : Chip($"Без лимита легионеров ({legs})", Good, 11);
        tag.Name = "LineupLegionnaires"; tag.SizeFlagsVertical = SizeFlags.ShrinkCenter; head.AddChild(tag);
        var auto = Button("Автосостав"); auto.Name = "LineupAuto"; auto.CustomMinimumSize = new Vector2(0, 32); head.AddChild(auto); auto.Pressed += () => ActionRequested?.Invoke("autoLineupBest", new JsonObject());
        var reset = Button("Сбросить"); reset.Name = "LineupReset"; reset.CustomMinimumSize = new Vector2(0, 32); MakeGhost(reset); head.AddChild(reset); reset.Pressed += () => ActionRequested?.Invoke("autoLineup", new JsonObject());
        var tabs = new GridContainer { Name = "LineupSections", Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill }; tabs.AddThemeConstantOverride("h_separation", 2);
        var tabsBox = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; tabsBox.AddThemeStyleboxOverride("panel", UiTheme.Flat(Color.FromHtml("#090e17"), 0, 0, 0, new Color(1, 1, 1, .09f), 0));
        ((StyleBoxFlat)tabsBox.GetThemeStylebox("panel")).BorderWidthBottom = 1;
        tabsBox.AddChild(tabs); AddChild(tabsBox); MoveChild(tabsBox, 3);
        var sections = new (string Id, string Title, Control Box)[] { ("5v5", "5×5 Звенья", even), ("special", "ЧБ и ЧМ", special), ("goalies", "Вратари U20", goalies), ("tactics", "Тактика", leaders) };
        var buttons = new List<Godot.Button>();
        void Show(string id)
        {
            _activeSection = id; _savedSection = id;
            foreach (var (sid, _, box) in sections) if (box.GetParent() is Control card) card.Visible = sid == id;
            for (int i = 0; i < buttons.Count; i++)
            {
                bool on = sections[i].Id == id; var b = buttons[i];
                var nStyle = UiTheme.Flat(on ? new Color(Accent, .14f) : new Color(0, 0, 0, 0), 0, 6, 8, on ? Accent : new Color(0, 0, 0, 0), 0); nStyle.BorderWidthBottom = on ? 3 : 0;
                var hStyle = UiTheme.Flat(on ? new Color(Accent, .20f) : new Color(1, 1, 1, .05f), 0, 6, 8, on ? Accent : new Color(1, 1, 1, .25f), 0); hStyle.BorderWidthBottom = on ? 3 : 2;
                b.AddThemeStyleboxOverride("normal", nStyle);
                b.AddThemeStyleboxOverride("hover", hStyle);
                b.AddThemeColorOverride("font_color", on ? Colors.White : Muted); b.AddThemeColorOverride("font_hover_color", Colors.White);
            }
        }
        foreach (var (id, title, _) in sections)
        {
            var b = new Godot.Button { Name = "LineupSection_" + id, Text = title, FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 38), ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
            b.AddThemeFontSizeOverride("font_size", 12); if (UiTheme.Semibold != null) b.AddThemeFontOverride("font", UiTheme.Semibold);
            var pStyle = UiTheme.Flat(new Color(Accent, .24f), 0, 6, 8, Accent, 0); pStyle.BorderWidthBottom = 3;
            b.AddThemeStyleboxOverride("pressed", pStyle); b.AddThemeStyleboxOverride("focus", UiTheme.Flat(new Color(0, 0, 0, 0), 0, 6, 8, Ice, 2));
            string sid = id; b.Pressed += () => Show(sid); tabs.AddChild(b); buttons.Add(b);
        }
        Show(sections.Any(s => s.Id == _savedSection) ? _savedSection : "5v5");
    }

    private void AddLine(VBoxContainer parent, string title, IEnumerable<SlotRef> slots, string? chemistry = null, string? labelName = null, bool isGoalie = false, bool isSpecial = false, bool isReserve = false)
    {
        var list = slots.ToList();
        var chemTone = isReserve ? Muted : chemistry != null && chemistry.Contains("+") ? Good : chemistry != null && chemistry.Contains("−") ? Accent : Ice;
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var cs = UiTheme.Flat(new Color(Color.FromHtml("#0d1a2c"), isReserve ? .50f : .76f), 8, 10, 9, new Color(chemTone, .32f), 1); cs.BorderWidthLeft = 3;
        card.AddThemeStyleboxOverride("panel", cs); parent.AddChild(card);
        var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; col.AddThemeConstantOverride("separation", 8); card.AddChild(col);
        var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 8); col.AddChild(head);
        var tLbl = Label(title.ToUpperInvariant(), 12, chemTone, true); tLbl.AutowrapMode = TextServer.AutowrapMode.Off; head.AddChild(tLbl);
        if (!isReserve && LineAvgOvr(list.Select(s => s.PlayerId)) is int avg)
        {
            var avgCol = avg >= 84 ? Gold : avg >= 76 ? Ice : Muted;
            var avgChip = Chip($"СР {avg}", avgCol, 10); avgChip.SizeFlagsVertical = SizeFlags.ShrinkCenter; head.AddChild(avgChip);
        }
        if (chemistry != null)
        {
            var cLbl = Label(chemistry, 11, Muted); cLbl.HorizontalAlignment = HorizontalAlignment.Right; cLbl.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            cLbl.AutowrapMode = TextServer.AutowrapMode.Off; cLbl.ClipText = true; cLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            if (labelName != null) cLbl.Name = labelName; head.AddChild(cLbl);
        }
        if (list.Count == 0) { col.AddChild(Label("Нет данных", 12, Muted)); return; }
        int cols = isReserve ? 3 : list.Count >= 4 ? Math.Min(3, list.Count) : Math.Max(1, list.Count);
        var grid = new GridContainer { Columns = cols, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8); col.AddChild(grid);

        foreach (var sRef in list)
        {
            var id = sRef.PlayerId;
            var p = string.IsNullOrEmpty(id) ? default : Member(_players, id);
            bool hasP = p.ValueKind == JsonValueKind.Object;
            string pos = hasP ? Position(GetText(p, "position", "")) : "";
            int? ovr = hasP ? Int(p, "overall") : null;
            int? num = hasP ? Int(p, "number") : null;
            int? age = hasP ? Int(p, "age") : null;
            bool injured = hasP && Member(p, "injury").ValueKind == JsonValueKind.Object;
            bool ltir = hasP && Member(p, "inLtir").ValueKind == JsonValueKind.True;
            bool leg = hasP && NationalityRules.IsLegionnaire(GetText(p, "country", ""));
            bool isC = !string.IsNullOrEmpty(id) && id == _captainId;
            bool isA = !string.IsNullOrEmpty(id) && _assistantIds.Contains(id);
            var tierCol = ovr >= 84 ? Gold : ovr >= 76 ? Ice : new Color(1, 1, 1, .22f);

            int? fresh = null;
            if (hasP && Member(p, "fatigue") is var fat && fat.ValueKind == JsonValueKind.Number && fat.TryGetDouble(out var fv) && double.IsFinite(fv))
                fresh = (int)Math.Clamp(Math.Floor(100 - fv + .5), 0, 100);

            // NHL-style interactive vertical player card
            var slot = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, _careerSlot ? 84 : 78) };
            var cardBg = hasP ? new Color(Color.FromHtml("#132338"), .92f) : new Color(0, 0, 0, .22f);
            var ss = UiTheme.Flat(cardBg, 7, 9, 8, hasP ? new Color(tierCol, .45f) : new Color(1, 1, 1, .06f), 1);
            ss.BorderWidthTop = hasP ? 3 : 1;
            slot.AddThemeStyleboxOverride("panel", ss);
            grid.AddChild(slot);
            _cardRefs.Add((sRef, slot, isReserve, isGoalie, isSpecial));

            var cardCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            cardCol.AddThemeConstantOverride("separation", 3); slot.AddChild(cardCol);
            var topRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            topRow.AddThemeConstantOverride("separation", 4); cardCol.AddChild(topRow);

            var oLbl = Label(ovr.HasValue ? ovr.Value.ToString() : "—", 20, ovr.HasValue ? (ovr.Value >= 84 ? Gold : ovr.Value >= 76 ? Colors.White : Muted) : Muted, true);
            oLbl.AutowrapMode = TextServer.AutowrapMode.Off; oLbl.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; oLbl.MouseFilter = MouseFilterEnum.Ignore; topRow.AddChild(oLbl);
            topRow.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

            if (isC || isA)
            {
                var rBadge = Chip(isC ? "К" : "А", isC ? Gold : Ice, 9); rBadge.CustomMinimumSize = new Vector2(18, 18); rBadge.MouseFilter = MouseFilterEnum.Ignore;
                rBadge.AddThemeStyleboxOverride("normal", UiTheme.Flat(isC ? Gold : Ice, 3, 3, 0)); rBadge.AddThemeColorOverride("font_color", Bg);
                rBadge.SizeFlagsVertical = SizeFlags.ShrinkCenter; topRow.AddChild(rBadge);
            }
            if (injured || ltir)
            {
                var injDot = Chip(ltir ? "ДСБТ" : "Т", Accent, 9); injDot.CustomMinimumSize = new Vector2(18, 18); injDot.MouseFilter = MouseFilterEnum.Ignore;
                injDot.AddThemeStyleboxOverride("normal", UiTheme.Flat(Accent, 3, 3, 0)); injDot.AddThemeColorOverride("font_color", Colors.White);
                injDot.SizeFlagsVertical = SizeFlags.ShrinkCenter; topRow.AddChild(injDot);
            }
            if (leg)
            {
                var lBadge = Chip("Л", Gold, 9); lBadge.CustomMinimumSize = new Vector2(16, 18); lBadge.MouseFilter = MouseFilterEnum.Ignore;
                lBadge.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(Gold, .20f), 3, 3, 0, new Color(Gold, .45f), 1));
                lBadge.SizeFlagsVertical = SizeFlags.ShrinkCenter; topRow.AddChild(lBadge);
            }
            if (pos.Length > 0)
            {
                var pCol = pos is "ЛЗ" or "ПЗ" or "З" ? Gold : pos is "В" ? Good : Ice;
                var pChip = Chip(pos, pCol, 9); pChip.CustomMinimumSize = new Vector2(24, 18); pChip.MouseFilter = MouseFilterEnum.Ignore;
                pChip.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(pCol, .18f), 3, 3, 0, new Color(pCol, .40f), 1));
                pChip.SizeFlagsVertical = SizeFlags.ShrinkCenter; topRow.AddChild(pChip);
            }

            var nLbl = Label(PlayerName(id), 12, string.IsNullOrEmpty(id) ? Muted : Colors.White);
            if (UiTheme.Semibold != null) nLbl.AddThemeFontOverride("font", UiTheme.Semibold);
            nLbl.AutowrapMode = TextServer.AutowrapMode.Off; nLbl.ClipText = true; nLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            nLbl.SizeFlagsHorizontal = SizeFlags.ExpandFill; nLbl.MouseFilter = MouseFilterEnum.Ignore; cardCol.AddChild(nLbl);

            string metaStr = hasP ? $"#{Val(num)} · {Val(age)} л. · {GetText(p, "country", "—")}" : "свободный слот";
            var mLbl = Label(metaStr, 10, Muted); mLbl.AutowrapMode = TextServer.AutowrapMode.Off; mLbl.ClipText = true;
            mLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; mLbl.MouseFilter = MouseFilterEnum.Ignore; cardCol.AddChild(mLbl);

            if (fresh is int fr)
            {
                var eBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = fr, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 3), SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
                eBar.AddThemeStyleboxOverride("background", UiTheme.Flat(new Color(1, 1, 1, .08f), 1, 0, 0));
                eBar.AddThemeStyleboxOverride("fill", UiTheme.Flat(fr >= 75 ? Good : fr >= 50 ? Gold : Accent, 1, 0, 0));
                cardCol.AddChild(eBar);
            }

            if (_careerSlot)
            {
                var hit = new Godot.Button { Flat = true, FocusMode = FocusModeEnum.All, MouseDefaultCursorShape = CursorShape.PointingHand };
                hit.Name = isReserve ? $"ReserveCard_{sRef.PlayerId}" : $"LineSlot_{sRef.Key}_{sRef.Row}_{sRef.Col}";
                hit.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(0, 0, 0, 0), 7, 0, 0));
                hit.AddThemeStyleboxOverride("hover", UiTheme.Flat(new Color(Ice, .08f), 7, 0, 0));
                hit.AddThemeStyleboxOverride("pressed", UiTheme.Flat(new Color(Gold, .12f), 7, 0, 0));
                hit.AddThemeStyleboxOverride("focus", UiTheme.Flat(new Color(0, 0, 0, 0), 7, 0, 0, Ice, 2));
                var captured = sRef;
                hit.Pressed += () => OnSlotTapped(captured, isReserve, isGoalie, isSpecial);
                slot.AddChild(hit);
            }
        }
    }

    internal void VerifyReference(JsonElement expected)
    {
        var fixture = expected.GetProperty("lineup");
        foreach (var (key, values) in _slots)
        {
            var raw = Member(fixture, key);
            var want = new List<string?>();
            if (key is "F" or "D")
            {
                int size = key == "F" ? 3 : 2;
                if (raw.ValueKind == JsonValueKind.Array)
                    foreach (var line in raw.EnumerateArray().Take(key == "F" ? 4 : 3))
                    {
                        var row = new List<string?>();
                        if (line.ValueKind == JsonValueKind.Array) row.AddRange(line.EnumerateArray().Take(size).Select(Id));
                        while (row.Count < size) row.Add(null); want.AddRange(row);
                    }
            }
            else if (raw.ValueKind == JsonValueKind.Array) want.AddRange(raw.EnumerateArray().Select(Id));
            else want.Add(Id(raw));
            if (want.Count > 0 && !values.Take(want.Count).SequenceEqual(want))
                throw new Exception($"Lineup slot mismatch for {key}");
        }
        foreach (var (name, key) in new[] { ("SavedCaptain", "captain"), ("SavedAssistants", "assistants"), ("Freshness_starterG", "starterFresh"), ("Freshness_backupG", "backupFresh") })
            if (expected.TryGetProperty(key, out var val) && val.ValueKind == JsonValueKind.String && FindChild(name, true, false) is Godot.Label lbl && !lbl.Text.Contains(val.GetString() ?? ""))
                throw new Exception($"Lineup check failed: {name}");
    }
}
