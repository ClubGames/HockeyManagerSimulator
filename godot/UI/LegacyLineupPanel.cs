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
    private CareerSurfaceWindow? _editorWindow;
    private Control? _editorWrap;
    private HBoxContainer? _swapBar;
    private Godot.Label? _swapText;
    private Godot.Button? _swapClearBtn, _swapCancelBtn;
    private Godot.Label? _inlineHint;
    private readonly List<(SlotRef Ref, PanelContainer Card, bool IsReserve, bool IsGoalieSlot, bool IsSpecial)> _cardRefs = new();
    private SlotRef? _picked;
    private CanvasLayer? _pickerLayer;
    private string _activeSection = "5v5";

    internal event Action<string, JsonObject>? ActionRequested;
    internal event Action<CareerSurfaceWindow>? SurfaceRequested;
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
        AddChild(Label(_careerSlot ? "Нажмите любого игрока или пустое место — откроется плашка замены или обмена." : "Только просмотр записанных звеньев. Изменения недоступны.", 12, Ice));

        if (_lineup.ValueKind != JsonValueKind.Object) { AddChild(Label("В файле нет данных о звеньях", 13, Muted)); return; }

        if (_careerSlot)
        {
            BuildSwapBar();
            _inlineHint = Label("", 12, Gold); _inlineHint.Name = "LineupHint"; _inlineHint.Visible = false; AddChild(_inlineHint);
        }

        // 5x5 lines
        var even = PanelBox(this, "Равные составы"); even.Name = "EvenStrength";
        if (Member(_team, "chemGP").ValueKind is JsonValueKind.Undefined or JsonValueKind.Null || Member(_team, "chemPractice").ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            even.AddChild(Label("Если статистика игр или тренировок отсутствует, она считается нулевой.", 12, Muted));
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
            int need = key.StartsWith("pp") ? 5 : 4;
            var padded = _slots[key].ToList();
            while (padded.Count < need) padded.Add(null);
            var refs = padded.Select((id, col) => new SlotRef(k, 0, col, id, $"{title} · {col + 1}")).ToList();
            AddLine(special, title, refs, isGoalie: false, isSpecial: true);
        }

        // Manual fallback editor: the page keeps the NHL board; the manual picker lives behind a window
        // («Ручной выбор по списку») so the hub never carries a hidden interactive panel.
        if (_careerSlot)
        {
            var toggle = Button("Ручной выбор по списку ▸"); toggle.Name = "LineupManualToggle"; toggle.CustomMinimumSize = new Vector2(0, 34);
            MakeGhost(toggle); AddChild(toggle);
            _editorWrap = new VBoxContainer { Visible = false, SizeFlagsHorizontal = SizeFlags.ExpandFill }; AddChild(_editorWrap);
            _editor = new CareerLineupEditor(_state); _editorWrap.AddChild(_editor);
            _editor.ActionRequested += (action, args) => ActionRequested?.Invoke(action, args);
            toggle.Pressed += () => OpenEditorWindow();
            AddSections(even, special, goalies, leaders);
        }
    }

    /// <summary>The hidden editor doubles as the window body; on close it re-enters the hidden wrap.</summary>
    private void OpenEditorWindow()
    {
        if (_editor == null || _editorWrap == null) return;
        if (_editorWindow != null && IsInstanceValid(_editorWindow) && _editorWindow.IsInsideTree()) return; // already open
        var w = new CareerSurfaceWindow("Ручной выбор звеньев");
        w.Name = "LineupEditorWindow";
        _editorWindow = w;
        w.Body.AddChild(_editor);
        w.Closed += () => { _editorWindow = null; var wrap = _editorWrap; if (wrap != null && IsInstanceValid(wrap) && IsInstanceValid(_editor)) wrap.AddChild(_editor!); };
        SurfaceRequested?.Invoke(w);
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

    private void ClosePicker()
    {
        if (_pickerLayer != null && GodotObject.IsInstanceValid(_pickerLayer)) { _pickerLayer.QueueFree(); _pickerLayer = null; }
    }

    public override void _ExitTree() => ClosePicker();

    private void OpenPicker(SlotRef target, bool isReserve, bool isGoalieSlot, bool isSpecial)
    {
        ClosePicker();
        var layer = new CanvasLayer { Name = "LineupPickerLayer", Layer = 90 };
        _pickerLayer = layer;
        (GetTree()?.Root ?? (Node)this).AddChild(layer);

        var dim = new ColorRect { Name = "LineupPickerOverlay", Color = new Color(.01f, .02f, .05f, .76f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        layer.AddChild(dim);
        dim.GuiInput += ev => { if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left) ClosePicker(); };

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Pass };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        dim.AddChild(center);

        float vpW = GetViewportRect().Size.X, vpH = GetViewportRect().Size.Y;
        float sheetW = Math.Clamp(vpW - 28, 300, 520), sheetH = Math.Clamp(vpH - 64, 300, 620);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(sheetW, 0), MouseFilter = MouseFilterEnum.Stop };
        var pStyle = UiTheme.Flat(Color.FromHtml("#0d1a2c"), 12, 14, 12, new Color(Ice, .35f), 1);
        pStyle.ShadowColor = new Color(0, 0, 0, .65f); pStyle.ShadowSize = 24;
        panel.AddThemeStyleboxOverride("panel", pStyle);
        center.AddChild(panel);

        var outer = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; outer.AddThemeConstantOverride("separation", 8);
        panel.AddChild(outer);

        // Header
        var hdr = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; hdr.AddThemeConstantOverride("separation", 8);
        outer.AddChild(hdr);
        string titleTxt = isReserve
            ? $"КУДА ПОСТАВИТЬ: {PlayerName(target.PlayerId)}"
            : string.IsNullOrEmpty(target.PlayerId)
                ? $"ПОСТАВИТЬ В {target.Label.ToUpperInvariant()}"
                : $"ЗАМЕНИТЬ: {PlayerName(target.PlayerId)}";
        var titleLbl = Label(titleTxt, 14, Colors.White, true); titleLbl.SizeFlagsHorizontal = SizeFlags.ExpandFill; titleLbl.ClipText = true; titleLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        hdr.AddChild(titleLbl);
        var closeBtn = Button("✕"); closeBtn.Name = "LineupPickerClose"; closeBtn.CustomMinimumSize = new Vector2(36, 32); MakeGhost(closeBtn);
        closeBtn.Pressed += ClosePicker; hdr.AddChild(closeBtn);

        if (!isReserve && !string.IsNullOrEmpty(target.PlayerId))
        {
            var pCur = Member(_players, target.PlayerId);
            string curPos = Position(GetText(pCur, "position", "")); int? curOvr = Int(pCur, "overall");
            outer.AddChild(Label($"{target.Label} · {curPos}{(curOvr.HasValue ? $" · OVR {curOvr}" : "")}", 11, Ice));
            var clearBtn = Button("Снять игрока с этого места"); clearBtn.Name = "LineupPickerClear"; clearBtn.CustomMinimumSize = new Vector2(0, 34); MakeGhost(clearBtn);
            clearBtn.Pressed += () => { _savedSection = _activeSection; ClosePicker(); ActionRequested?.Invoke("lineupSlot", new JsonObject { ["slot"] = target.Key, ["row"] = target.Row, ["col"] = target.Col, ["id"] = null }); };
            outer.AddChild(clearBtn);
        }

        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, Math.Min(sheetH - 120, 400)), SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        outer.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; list.AddThemeConstantOverride("separation", 5);
        scroll.AddChild(list);

        void AddOptionRow(string heading, string sub, int? ovr, string pos, bool warn, Action pick)
        {
            var b = new Godot.Button { FocusMode = FocusModeEnum.All, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 46) };
            b.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(Color.FromHtml("#14263d"), .92f), 7, 10, 6, new Color(1, 1, 1, .09f), 1));
            b.AddThemeStyleboxOverride("hover", UiTheme.Flat(new Color(Ice, .16f), 7, 10, 6, Ice, 1));
            b.AddThemeStyleboxOverride("pressed", UiTheme.Flat(new Color(Gold, .20f), 7, 10, 6, Gold, 1));
            var r = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; r.AddThemeConstantOverride("separation", 8);
            r.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); r.OffsetLeft = 10; r.OffsetRight = -10;
            var ov = Label(ovr.HasValue ? ovr.Value.ToString() : "—", 16, ovr >= 84 ? Gold : ovr >= 76 ? Colors.White : Muted, true);
            ov.CustomMinimumSize = new Vector2(28, 0); ov.AutowrapMode = TextServer.AutowrapMode.Off; ov.VerticalAlignment = VerticalAlignment.Center; ov.MouseFilter = MouseFilterEnum.Ignore; r.AddChild(ov);
            var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }; info.AddThemeConstantOverride("separation", 0);
            var n = Label(heading, 13, Colors.White, true); n.AutowrapMode = TextServer.AutowrapMode.Off; n.ClipText = true; n.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; n.MouseFilter = MouseFilterEnum.Ignore; info.AddChild(n);
            var s = Label(sub, 11, warn ? Accent : Muted); s.AutowrapMode = TextServer.AutowrapMode.Off; s.ClipText = true; s.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; s.MouseFilter = MouseFilterEnum.Ignore; info.AddChild(s);
            r.AddChild(info);
            if (pos.Length > 0)
            {
                var pCol = pos is "ЛЗ" or "ПЗ" or "З" ? Gold : pos is "В" ? Good : Ice;
                var pc = Chip(pos, pCol, 10); pc.SizeFlagsVertical = SizeFlags.ShrinkCenter; pc.MouseFilter = MouseFilterEnum.Ignore; r.AddChild(pc);
            }
            b.AddChild(r);
            b.Pressed += () => { _savedSection = _activeSection; ClosePicker(); pick(); };
            list.AddChild(b);
        }

        if (isReserve && !string.IsNullOrEmpty(target.PlayerId))
        {
            // Reserve player tapped: pick which lineup slot to dress them into
            bool srcG = IsGoalieId(target.PlayerId);
            list.AddChild(Label("ВЫБЕРИТЕ МЕСТО В СОСТАВЕ", 11, Gold, true));
            foreach (var (sRef, _, sRes, sG, sSpec) in _cardRefs)
            {
                if (sRes || sG != srcG || (sSpec && !_dressed5v5.Contains(target.PlayerId))) continue;
                var curP = string.IsNullOrEmpty(sRef.PlayerId) ? default : Member(_players, sRef.PlayerId);
                string curDesc = string.IsNullOrEmpty(sRef.PlayerId) ? "Пустой слот" : $"Сейчас: {PlayerName(sRef.PlayerId)} ({Position(GetText(curP, "position", ""))})";
                var captured = sRef;
                AddOptionRow(sRef.Label, curDesc, string.IsNullOrEmpty(sRef.PlayerId) ? null : Int(curP, "overall"), "", false,
                    () => ActionRequested?.Invoke("lineupSlot", new JsonObject { ["slot"] = captured.Key, ["row"] = captured.Row, ["col"] = captured.Col, ["id"] = target.PlayerId }));
            }
            return;
        }

        // Lineup slot tapped: Section 1 = Reserve players, Section 2 = Swap with another line!
        string targetPos = string.IsNullOrEmpty(target.PlayerId) ? "" : GetText(Member(_players, target.PlayerId), "position", "");
        var reserveRows = new List<(string Id, string Name, int Ovr, string Pos, string Sub, bool Warn, int Rank)>();
        var ids = Member(_team, "players");
        if (ids.ValueKind == JsonValueKind.Array)
        {
            var seenIds = new HashSet<string>();
            foreach (var e in ids.EnumerateArray())
            {
                string? pid = Id(e); if (string.IsNullOrEmpty(pid) || !seenIds.Add(pid) || pid == target.PlayerId) continue;
                var p = Member(_players, pid); if (p.ValueKind != JsonValueKind.Object) continue;
                if (Member(p, "inVhl").ValueKind == JsonValueKind.True) continue;
                bool g = GetText(p, "position", "") == "G";
                if (g != isGoalieSlot) continue;
                if (isSpecial && !_dressed5v5.Contains(pid)) continue;
                bool alreadyDressed = g ? (_slots["starterG"][0] == pid || _slots["backupG"][0] == pid) : _dressed5v5.Contains(pid);
                if (alreadyDressed) continue;
                bool inj = Member(p, "injury").ValueKind == JsonValueKind.Object, ltir = Member(p, "inLtir").ValueKind == JsonValueKind.True;
                bool leg = NationalityRules.IsLegionnaire(GetText(p, "country", ""));
                string pos = Position(GetText(p, "position", "")); int ovr = Int(p, "overall") ?? 0;
                int? fresh = Member(p, "fatigue") is var fat && fat.ValueKind == JsonValueKind.Number && fat.TryGetDouble(out var fv) && double.IsFinite(fv) ? (int)Math.Clamp(Math.Floor(100 - fv + .5), 0, 100) : null;
                string sub = $"Резерв · {Int(p, "age")} л." + (fresh.HasValue ? $" · свеж. {fresh}" : "") + (ltir ? " · ДСБТ" : inj ? " · Травма" : "") + (leg ? " · Л" : "");
                int rank = (targetPos.Length > 0 && GetText(p, "position", "") == targetPos ? 0 : 1);
                reserveRows.Add((pid, PlayerName(pid), ovr, pos, sub, inj || ltir, rank));
            }
        }
        if (reserveRows.Count > 0)
        {
            list.AddChild(Label("ИЗ РЕЗЕРВА (НЕ В СОСТАВЕ)", 11, Good, true));
            foreach (var r in reserveRows.OrderBy(x => x.Rank).ThenByDescending(x => x.Ovr))
            {
                string pickId = r.Id;
                AddOptionRow(r.Name, r.Sub, r.Ovr, r.Pos, r.Warn,
                    () => ActionRequested?.Invoke("lineupSlot", new JsonObject { ["slot"] = target.Key, ["row"] = target.Row, ["col"] = target.Col, ["id"] = pickId }));
            }
        }

        // Section 2: swap with another slot/line
        var swapRows = new List<(string Id, string Name, int Ovr, string Pos, string Sub, bool Warn)>();
        var addedSwap = new HashSet<string>();
        foreach (var (sRef, _, sRes, sG, sSpec) in _cardRefs)
        {
            if (sRes || string.IsNullOrEmpty(sRef.PlayerId) || sRef.PlayerId == target.PlayerId) continue;
            if (sSpec && !isSpecial) continue; // avoid duplicating PP/PK entries when picking 5v5
            if (sG != isGoalieSlot) continue;
            if (isSpecial && !_dressed5v5.Contains(sRef.PlayerId)) continue;
            if (!addedSwap.Add(sRef.PlayerId)) continue;
            var p = Member(_players, sRef.PlayerId);
            bool inj = Member(p, "injury").ValueKind == JsonValueKind.Object, ltir = Member(p, "inLtir").ValueKind == JsonValueKind.True;
            bool leg = NationalityRules.IsLegionnaire(GetText(p, "country", ""));
            int? fresh = Member(p, "fatigue") is var fat && fat.ValueKind == JsonValueKind.Number && fat.TryGetDouble(out var fv) && double.IsFinite(fv) ? (int)Math.Clamp(Math.Floor(100 - fv + .5), 0, 100) : null;
            string sub = $"Из: {sRef.Label}" + (fresh.HasValue ? $" · свеж. {fresh}" : "") + (ltir ? " · ДСБТ" : inj ? " · Травма" : "") + (leg ? " · Л" : "");
            swapRows.Add((sRef.PlayerId, PlayerName(sRef.PlayerId), Int(p, "overall") ?? 0, Position(GetText(p, "position", "")), sub, inj || ltir));
        }
        if (swapRows.Count > 0)
        {
            list.AddChild(Label("ОБМЕНЯТЬ ИЗ ДРУГОГО ЗВЕНА", 11, Ice, true));
            foreach (var r in swapRows)
            {
                string pickId = r.Id;
                AddOptionRow(r.Name, r.Sub, r.Ovr, r.Pos, r.Warn,
                    () => ActionRequested?.Invoke("lineupSlot", new JsonObject { ["slot"] = target.Key, ["row"] = target.Row, ["col"] = target.Col, ["id"] = pickId }));
            }
        }
        if (reserveRows.Count == 0 && swapRows.Count == 0)
            list.AddChild(Label("Нет подходящих игроков для замены.", 12, Muted));
    }

    private void OnSlotTapped(SlotRef target, bool isReserve, bool isGoalieSlot, bool isSpecial)
    {
        if (!_careerSlot) return;
        if (_inlineHint != null) _inlineHint.Visible = false;
        OpenPicker(target, isReserve, isGoalieSlot, isSpecial);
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
            var ss = UiTheme.Flat(bg, 7, 6, 7, border, selected ? 2 : 1);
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
        var cs = UiTheme.Flat(new Color(Color.FromHtml("#0d1a2c"), isReserve ? .50f : .76f), 8, 8, 8, new Color(chemTone, .32f), 1); cs.BorderWidthLeft = 3;
        card.AddThemeStyleboxOverride("panel", cs); parent.AddChild(card);
        var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; col.AddThemeConstantOverride("separation", 6); card.AddChild(col);
        var head = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; head.AddThemeConstantOverride("h_separation", 6); head.AddThemeConstantOverride("v_separation", 3); col.AddChild(head);
        var tLbl = Label(title.ToUpperInvariant(), 11, chemTone, true); tLbl.AutowrapMode = TextServer.AutowrapMode.Off; head.AddChild(tLbl);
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
        int cols = isReserve ? 2 : list.Count >= 4 ? 2 : Math.Max(1, list.Count);
        var grid = new GridContainer { Columns = cols, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 5); grid.AddThemeConstantOverride("v_separation", 6); col.AddChild(grid);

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
            var slot = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, _careerSlot ? 78 : 74) };
            var cardBg = hasP ? new Color(Color.FromHtml("#132338"), .92f) : new Color(0, 0, 0, .22f);
            var ss = UiTheme.Flat(cardBg, 7, 6, 7, hasP ? new Color(tierCol, .45f) : new Color(1, 1, 1, .06f), 1);
            ss.BorderWidthTop = hasP ? 3 : 1;
            slot.AddThemeStyleboxOverride("panel", ss);
            grid.AddChild(slot);
            _cardRefs.Add((sRef, slot, isReserve, isGoalie, isSpecial));

            var cardCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            cardCol.AddThemeConstantOverride("separation", 3); slot.AddChild(cardCol);
            var topRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            topRow.AddThemeConstantOverride("separation", 3); cardCol.AddChild(topRow);

            var oLbl = Label(ovr.HasValue ? ovr.Value.ToString() : "—", 17, ovr.HasValue ? (ovr.Value >= 84 ? Gold : ovr.Value >= 76 ? Colors.White : Muted) : Muted, true);
            oLbl.AutowrapMode = TextServer.AutowrapMode.Off; oLbl.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; oLbl.MouseFilter = MouseFilterEnum.Ignore; topRow.AddChild(oLbl);
            topRow.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

            if (isC || isA)
            {
                var rBadge = Chip(isC ? "К" : "А", isC ? Gold : Ice, 9); rBadge.CustomMinimumSize = new Vector2(15, 16); rBadge.MouseFilter = MouseFilterEnum.Ignore;
                rBadge.AddThemeStyleboxOverride("normal", UiTheme.Flat(isC ? Gold : Ice, 3, 2, 0)); rBadge.AddThemeColorOverride("font_color", Bg);
                rBadge.SizeFlagsVertical = SizeFlags.ShrinkCenter; topRow.AddChild(rBadge);
            }
            if (pos.Length > 0)
            {
                var pCol = pos is "ЛЗ" or "ПЗ" or "З" ? Gold : pos is "В" ? Good : Ice;
                var pChip = Chip(pos, pCol, 9); pChip.CustomMinimumSize = new Vector2(20, 16); pChip.MouseFilter = MouseFilterEnum.Ignore;
                pChip.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(pCol, .18f), 3, 2, 0, new Color(pCol, .40f), 1));
                pChip.SizeFlagsVertical = SizeFlags.ShrinkCenter; topRow.AddChild(pChip);
            }

            var nLbl = Label(PlayerName(id), 11, string.IsNullOrEmpty(id) ? Muted : Colors.White);
            if (UiTheme.Semibold != null) nLbl.AddThemeFontOverride("font", UiTheme.Semibold);
            nLbl.AutowrapMode = TextServer.AutowrapMode.Off; nLbl.ClipText = true; nLbl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            nLbl.SizeFlagsHorizontal = SizeFlags.ExpandFill; nLbl.MouseFilter = MouseFilterEnum.Ignore; cardCol.AddChild(nLbl);

            string flags = (ltir ? " · ДСБТ" : injured ? " · Т" : "") + (leg ? " · Л" : "");
            string metaStr = hasP ? $"#{Val(num)} · {Val(age)}л{flags}" : "пусто";
            var mLbl = Label(metaStr, 10, injured || ltir ? Accent : Muted); mLbl.AutowrapMode = TextServer.AutowrapMode.Off; mLbl.ClipText = true;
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
        var fixture=expected.GetProperty("lineup");
        foreach(var (key,values) in _slots)
        {
            var e=fixture.GetProperty(key).EnumerateArray().Select(Id);
            if(!values.SequenceEqual(e))throw new Exception("Saved lineup differs: "+key);
        }
        var expectedChem=expected.GetProperty("chemistry");
        foreach(var (key,count) in new[]{("F",4),("D",3)})for(int i=0;i<count;i++)
        {
            string? text=expectedChem.GetProperty(key)[i].GetString();
            if(ChemistryText(key,i)!=text || FindChild("Chem"+key+i,true,false) is not Label label || label.Text!=text)throw new Exception("Line chemistry differs: "+key+i);
        }
        foreach(var (name,key) in new[]{("SavedCaptain","captain"),("SavedAssistants","assistants"),("Freshness_starterG","starterFresh"),("Freshness_backupG","backupFresh")})
            if(FindChild(name,true,false) is not Label label || label.Text!=expected.GetProperty("leadership").GetProperty(key).GetString())throw new Exception("Leadership or freshness differs: "+key);
        if(FindChild("LineupLeadership",true,false)==null||FindChild("EvenStrength",true,false)==null||FindChild("LineupGoalies",true,false)==null||FindChild("SpecialUnits",true,false)==null)throw new Exception("Lineup panels missing");
    }
}
