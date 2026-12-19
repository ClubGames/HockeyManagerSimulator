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
/// SeasonDesk.tsx in «Подготовка»: «Подготовка к сопернику» (seasonAssistant.ts opponentBrief and the four coach plans),
/// «Тренировочная неделя» (the presets, seven days with the focus descriptions, readiness and planned recovery),
/// «Химия сочетаний» (the current units) and «Помощник · проверка решений» (decisionReview at a checkpoint).
/// The figures come from the original code through the read-only career kernel; the buttons send the existing actions.
/// </summary>
internal sealed partial class CareerSeasonDesk : VBoxContainer
{
    private readonly JsonElement _state;
    private readonly Action<string, JsonObject?> _send;
    private int _index;
    private JsonObject? _data;
    private string[]? _draft;

    internal CareerSeasonDesk(JsonElement state, Action<string, JsonObject?> send)
    {
        _state = state; _send = send; Name = "SeasonDesk"; SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 14);
    }

    public override void _Ready() => Request();

    private void Request()
    {
        Clear(); var wait = Label("Помощник считает показатели по протоколам…", 12, Muted); wait.Name = "SeasonDeskWait"; AddChild(wait);
        int index = _index;
        CareerQuotes.Desk(_state, index).ContinueWith(t => Callable.From(() =>
        {
            if (!IsInstanceValid(this) || !IsInsideTree() || index != _index) return;
            if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) { _data = t.Result; Build(); }
            else { Clear(); AddChild(Label("Помощник недоступен: " + (t.Exception?.InnerException?.Message ?? "ошибка движка"), 12, Accent)); }
        }).CallDeferred());
    }

    private void Clear() { foreach (Node c in GetChildren()) { RemoveChild(c); c.QueueFree(); } }

    private static string S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";
    private static double D(JsonNode? n) => n is JsonValue v && v.TryGetValue<double>(out var d) && double.IsFinite(d) ? d : 0;
    private static bool B(JsonNode? n) => n is JsonValue v && v.TryGetValue<bool>(out var b) && b;
    private static IEnumerable<JsonObject> Arr(JsonNode? n) => n is JsonArray a ? a.OfType<JsonObject>() : Enumerable.Empty<JsonObject>();
    private static string F2(double v) => v.ToString("0.00", CultureInfo.InvariantCulture);

    private VBoxContainer Card(string title, string name)
    {
        var card = new PanelContainer { Name = name, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Bg, .45f), UiTheme.RadiusSmall, 12, 10, new Color(Line, .8f), 1)); AddChild(card);
        var box = new VBoxContainer(); box.AddThemeConstantOverride("separation", 7); card.AddChild(box);
        var head = Label(title, 14, Text, true); head.Name = name + "Title"; box.AddChild(head); return box;
    }
    private static Label Para(Control parent, string text, Color? tone = null, int size = 12) { var l = Label(text, size, tone ?? Text); parent.AddChild(l); return l; }

    private void Build()
    {
        Clear(); var d = _data!;
        Opponent(d); Week(d); Chemistry(d); Review(d);
    }

    private void Opponent(JsonObject d)
    {
        if (d["game"] is not JsonObject game) return;
        var box = Card($"Подготовка к сопернику · {S(game["short"])}", "DeskOpponent");
        var r = d["brief"] as JsonObject ?? new JsonObject();
        double located = D(r["located"]), systems = D(r["systems"]);
        Para(box, $"Последние протоколы: {D(r["games"]):0}/8 матчей · попыток {D(r["attempts"]):0}. " + (located > 0 ? $"Из слота и с пятака: {D(r["slot"]):0}/{located:0} попыток с известной зоной." : "Зоны бросков пока не записаны."));
        Para(box, systems > 0 ? $"Высокий прессинг: {D(r["aggressive"]):0}/{systems:0} записанных установок на собственных попытках." : "Нет записанных установок соперника.");
        foreach (var th in Arr(r["threats"])) Para(box, $"• {S(th["name"])} · {F2(D(th["xg"]))} xG собственных попыток");
        if (D(r["missingXg"]) > 0) Para(box, $"Без записанного xG: {D(r["missingXg"]):0} попыток; в лидерах учтены только доступные значения.", Gold);
        Para(box, S(r["reason"]), Ice); Para(box, S(r["caveat"]), Muted, 11);
        var plans = new HFlowContainer { Name = "DeskPlans" }; plans.AddThemeConstantOverride("h_separation", 8); plans.AddThemeConstantOverride("v_separation", 8); box.AddChild(plans);
        bool played = B(game["played"]); long id = (long)D(game["id"]); string recommended = S(r["plan"]);
        foreach (var p in Arr(d["plans"]))
        {
            bool selected = B(p["selected"]); string pid = S(p["id"]);
            var b = new Button { Name = "DeskPlan_" + pid, CustomMinimumSize = new Vector2(230, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = played, FocusMode = FocusModeEnum.All, ClipContents = true };
            var tone = selected ? Ice : Line;
            b.AddThemeStyleboxOverride("normal", UiTheme.Flat(selected ? new Color(Ice, .1f) : new Color(0, 0, 0, 0), UiTheme.RadiusSmall, 10, 8, tone, 1));
            b.AddThemeStyleboxOverride("hover", UiTheme.Flat(UiTheme.Raised, UiTheme.RadiusSmall, 10, 8, Ice, 1));
            b.AddThemeStyleboxOverride("pressed", UiTheme.Flat(new Color(Ice, .16f), UiTheme.RadiusSmall, 10, 8, Ice, 1));
            b.AddThemeStyleboxOverride("disabled", UiTheme.Flat(new Color(0, 0, 0, 0), UiTheme.RadiusSmall, 10, 8, new Color(Line, .5f), 1));
            b.AddThemeStyleboxOverride("focus", UiTheme.Flat(new Color(0, 0, 0, 0), UiTheme.RadiusSmall, 10, 8, Colors.White, 2));
            var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; col.AddThemeConstantOverride("separation", 2); col.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); col.OffsetLeft = 10; col.OffsetRight = -10; col.OffsetTop = 8; col.OffsetBottom = -8; b.AddChild(col);
            foreach (var (text, color, bold) in new[] { (S(p["label"]) + (recommended == pid ? " · рекомендация" : ""), selected ? Ice : Text, true), (S(p["benefit"]), Text, false), ("Риск: " + S(p["risk"]), Gold, false) })
            { var l = Label(text, 12, color, bold); l.MouseFilter = MouseFilterEnum.Ignore; col.AddChild(l); }
            // the button grows with its text (a Button does not size to child labels by itself)
            col.Resized += () => { if (IsInstanceValid(b) && IsInstanceValid(col)) b.CustomMinimumSize = new Vector2(230, col.GetCombinedMinimumSize().Y + 16); };
            b.Pressed += () => _send("prepare", new JsonObject { ["id"] = id, ["plan"] = pid });
            plans.AddChild(b);
            Callable.From(() => { if (IsInstanceValid(b) && IsInstanceValid(col)) b.CustomMinimumSize = new Vector2(230, col.GetCombinedMinimumSize().Y + 16); }).CallDeferred();
        }
        Para(box, "Меняет действующий форчекинг и стиль атаки, не даёт скрытого бонуса против клуба. План сохраняется и после матча, пока вы его не измените.", Muted, 11);
    }

    private void Week(JsonObject d)
    {
        var box = Card("Тренировочная неделя · 7 календарных дней", "DeskWeek");
        Para(box, "Повторяющийся цикл начиная с ближайшего календарного шага. Это расписание существующей подготовки, а не второй набор бонусов.");
        var focus = Arr(d["focus"]).ToList();
        var weekly = d["weekly"] as JsonObject;
        var defaults = Arr(d["weeks"]).FirstOrDefault()?["days"] as JsonArray;
        _draft ??= ((weekly?["days"] as JsonArray) ?? defaults)?.Select(x => S(x)).ToArray() ?? Enumerable.Repeat("balanced", 7).ToArray();
        if (_draft.Length != 7) _draft = Enumerable.Repeat("balanced", 7).ToArray();
        var presets = new HFlowContainer(); presets.AddThemeConstantOverride("h_separation", 6); presets.AddThemeConstantOverride("v_separation", 6); box.AddChild(presets);
        var grid = new HFlowContainer { Name = "DeskWeekDays" }; grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 8); box.AddChild(grid);
        var recovery = Label("", 12, Text);
        string Desc(string id) => S(focus.FirstOrDefault(f => S(f["id"]) == id)?["description"]);
        double Recovery() => _draft!.Sum(id => D(focus.FirstOrDefault(f => S(f["id"]) == id)?["recovery"]));
        void ShowRecovery() => recovery.Text = $"Плановое снижение нагрузки за цикл: до {Recovery():0} ед., без учёта матчей (+8 за матч) и нижней границы 0. Чем больше занятий, тем меньше отдыха.";
        var pickers = new List<(OptionButton Pick, Label Desc)>();
        for (int i = 0; i < 7; i++)
        {
            var cell = new VBoxContainer { CustomMinimumSize = new Vector2(220, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill }; cell.AddThemeConstantOverride("separation", 3); grid.AddChild(cell);
            cell.AddChild(Label($"День {i + 1}", 11, Muted));
            var pick = new OptionButton { Name = $"DeskDay_{i}", FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 34) }; cell.AddChild(pick);
            foreach (var f in focus) { pick.AddItem(S(f["label"])); pick.SetItemMetadata(pick.ItemCount - 1, S(f["id"])); }
            var desc = Label("", 11, Muted); cell.AddChild(desc);
            int day = i;
            void Choose(string id) { for (int k = 0; k < pick.ItemCount; k++) if (pick.GetItemMetadata(k).AsString() == id) pick.Select(k); desc.Text = Desc(id); }
            Choose(_draft[i]);
            pick.ItemSelected += k => { _draft![day] = pick.GetItemMetadata((int)k).AsString(); desc.Text = Desc(_draft[day]); ShowRecovery(); };
            pickers.Add((pick, desc));
        }
        foreach (var w in Arr(d["weeks"]))
        {
            var days = (w["days"] as JsonArray)?.Select(x => S(x)).ToArray(); if (days == null || days.Length != 7) continue;
            var b = Button(S(w["label"])); b.Name = "DeskWeekPreset"; presets.AddChild(b);
            b.Pressed += () =>
            {
                _draft = (string[])days.Clone();
                for (int i = 0; i < 7; i++) { var (pick, desc) = pickers[i]; for (int k = 0; k < pick.ItemCount; k++) if (pick.GetItemMetadata(k).AsString() == _draft[i]) pick.Select(k); desc.Text = Desc(_draft[i]); }
                ShowRecovery();
            };
        }
        Para(box, $"Свежесть полевых на игровом льду: до {Math.Round(D(d["readiness"]) * 100):0}%. При нагрузке выше 50 снижается потолок восстановления сил; максимум −12% при нагрузке 100.");
        ShowRecovery(); box.AddChild(recovery);
        Para(box, "Атака, оборона и спецбригады набирают полный эффект за 3 дня подряд. Смена направления сбрасывает подготовку. XP навыков U23 реализуется существующим недельным шагом индивидуального развития (профиль выбирается в составе); взрослые не получают бесплатных очков навыков.", Muted, 11);
        var actions = new HFlowContainer(); actions.AddThemeConstantOverride("h_separation", 8); box.AddChild(actions);
        var save = Button("Сохранить неделю"); save.Name = "DeskWeekSave"; save.Disabled = S(d["phase"]) == "offseason"; MakePrimary(save); actions.AddChild(save);
        save.Pressed += () => { var days = new JsonArray(); foreach (var x in _draft!) days.Add(x); _send("week", new JsonObject { ["days"] = days }); };
        var manual = Button("Ручной режим"); manual.Name = "DeskWeekManual"; manual.Disabled = weekly == null; actions.AddChild(manual);
        manual.Pressed += () => _send("week", new JsonObject { ["days"] = null });
        var active = Para(box, weekly != null ? $"Цикл включён · следующий день {D(weekly["cursor"]) + 1:0}" : "Ручная подготовка · недельный цикл выключен", weekly != null ? Good : Muted);
        active.Name = "DeskWeekActive";
        if (d["report"] is JsonObject rep)
            Para(box, $"Последний календарный шаг: {D(rep["sessions"]):0} дн. · нагрузка {D(rep["loadBefore"]):0} → {D(rep["loadAfter"]):0} · занятий сыгранности {D(rep["chemistrySessions"]):0} · суммарно U23 +{D(rep["youthXp"]).ToString("0.0", CultureInfo.InvariantCulture)} XP.", Muted, 11);
    }

    private void Chemistry(JsonObject d)
    {
        var box = Card("Химия сочетаний · привычки и сыгранность", "DeskChemistry");
        Para(box, "Диспетчер чаще ищет снайпера; силовик занимает пятак. Сыгранность немного улучшает выбор партнёра и точность паса на игровом льду, но не отменяет перекрытые линии и решения контроллера.");
        foreach (var u in Arr(d["units"]))
        {
            var sep = new HSeparator(); box.AddChild(sep);
            var names = (u["names"] as JsonArray)?.Select(x => S(x)) ?? Enumerable.Empty<string>();
            Para(box, (S(u["kind"]) == "F" ? "Тройка" : "Пара") + ": " + string.Join(" / ", names), Text, 12).Name = "DeskUnit";
            var roles = (u["roles"] as JsonArray)?.Select(x => S(x)) ?? Enumerable.Empty<string>();
            Para(box, string.Join(" · ", roles), Muted, 11);
            double score = D(u["score"]);
            Para(box, $"Химия {(score > 0 ? "+" : "")}{score:0} · игр вместе {D(u["games"]):0} · {S(u["summary"])}", score > 0 ? Good : score < 0 ? Accent : Text, 12);
        }
        Para(box, "Новые сочетания осваиваются отдельно: сыгранность прежней тройки не переносится на нового партнёра. Тренировки не записываются как сыгранные матчи. Бонус ограничен; точный состав важнее суммы рейтингов.", Muted, 11);
    }

    private static string Fmt(JsonNode? m) => m is JsonObject o
        ? $"{D(o["games"]):0} матч. (с xG: {D(o["coveredGames"]):0}) · xG {F2(D(o["xf"]))} / {F2(D(o["xa"]))} · событий {D(o["samples"]):0} · без xG {D(o["missing"]):0}" : "—";

    private void Review(JsonObject d)
    {
        var box = Card("Помощник · проверка решений", "DeskReview");
        Para(box, "После перестановки состава отметьте точку сравнения. Новая подготовка и применение предматчевого плана отмечаются автоматически. Сравниваем до пяти матчей до и после выбранной точки.");
        var mark = Button("Отметить решение сейчас"); mark.Name = "DeskCheckpoint"; box.AddChild(mark);
        mark.Pressed += () => { _index = 0; _send("checkpoint", null); };
        var history = Arr(d["history"]).ToList();
        if (history.Count > 0)
        {
            box.AddChild(Label("Контрольная точка", 11, Muted));
            var pick = new OptionButton { Name = "DeskCheckpointPick", FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 34) }; box.AddChild(pick);
            for (int i = 0; i < history.Count; i++) pick.AddItem($"День {D(history[i]["day"]) + 1:0}: {S(history[i]["label"])}");
            pick.Select(Math.Clamp(_index, 0, history.Count - 1));
            pick.ItemSelected += k => { _index = (int)k; Request(); };
        }
        if (d["review"] is JsonObject r)
        {
            Para(box, $"{S(r["label"])} · день {D(r["day"]) + 1:0}", Text).Name = "DeskReviewLabel";
            Para(box, $"Снимок: {S(r["snapshot"])}.");
            if (r["week"] is JsonArray week) Para(box, "Неделя в точке: " + string.Join(" → ", week.Select(x => S(x))) + ".");
            Para(box, "До: " + Fmt(r["before"])); Para(box, "После: " + Fmt(r["after"]));
            double delta = D(r["delta"]);
            var verdict = Para(box, B(r["ready"]) ? $"Изменение баланса xG за матч: {(delta >= 0 ? "+" : "")}{F2(delta)}. {(Math.Abs(delta) < .15 ? "Выраженного сдвига нет." : "Это повод просмотреть эпизоды, а не окончательный вердикт.")}"
                : "Недостаточно данных: нужно минимум 3 матча и 20 событий с xG с каждой стороны сравнения, без пробелов в xG и пустых протоколов.", B(r["ready"]) ? Ice : Gold);
            verdict.Name = "DeskVerdict";
            var units = Arr(r["units"]).ToList();
            if (units.Count > 0)
            {
                var toggle = Button("Сочетания из контрольной точки ▸"); toggle.Name = "DeskReviewUnitsToggle"; MakeGhost(toggle); box.AddChild(toggle);
                var list = new VBoxContainer { Name = "DeskReviewUnits", Visible = false }; list.AddThemeConstantOverride("separation", 6); box.AddChild(list);
                toggle.Pressed += () => { list.Visible = !list.Visible; toggle.Text = "Сочетания из контрольной точки " + (list.Visible ? "▾" : "▸"); };
                foreach (var u in units)
                {
                    var names = (u["names"] as JsonArray)?.Select(x => S(x)) ?? Enumerable.Empty<string>();
                    double small = Math.Min(D((u["before"] as JsonObject)?["samples"]), D((u["after"] as JsonObject)?["samples"]));
                    Para(list, string.Join(" / ", names), Text);
                    Para(list, "До: " + Fmt(u["before"]), Muted, 11); Para(list, "После: " + Fmt(u["after"]) + (small < 10 ? " · малая выборка" : ""), Muted, 11);
                }
            }
            Para(box, S(r["caution"]) + " Для сочетаний показаны только события при всех отмеченных партнёрах на льду; число матчей — окно наблюдения, не матчи участия.", Muted, 11);
        }
        else Para(box, "Контрольных точек пока нет. Старые решения не восстанавливаются задним числом.", Muted);
    }

    /// <summary>Smoke: the kernel answered and the four blocks are there (the opponent block only with a next game).</summary>
    internal bool Loaded => _data != null && FindChild("DeskWeek", false, false) != null;
    internal void Smoke()
    {
        if (!Loaded) throw new Exception("Season desk did not load");
        foreach (string n in new[] { "DeskWeek", "DeskChemistry", "DeskReview" }) if (FindChild(n, false, false) == null) throw new Exception("Season desk block missing: " + n);
        if (_data!["game"] is JsonObject && FindChildren("DeskPlan_*", "Button", true, false).Count != 4) throw new Exception("Season desk plans missing");
        if (FindChildren("DeskDay_*", "OptionButton", true, false).Count != 7) throw new Exception("Season desk week days missing");
        if (FindChild("DeskWeekPreset", true, false) is Button preset) { preset.EmitSignal(BaseButton.SignalName.Pressed); if (_draft == null || _draft.Length != 7) throw new Exception("Season desk preset failed"); }
    }
}
