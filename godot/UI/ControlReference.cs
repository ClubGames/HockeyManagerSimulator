using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// What every control does, as the original's in-match help (PlayMatch.tsx KEY_HELP and PAD_HELP) with the player's
/// own keys and buttons filled in («{shoot}» → the shot's keys now, «{p:pass}» → the pass's buttons). Lines of a
/// binding left without keys drop out. Used by the settings and by the match and shootout help.
/// </summary>
internal static class ControlReference
{
    private static readonly (string Keys, string What)[] KeyHelp =
    {
        ("{move}", "катиться"),
        ("{sprint}", "рывок (тратит силы)"),
        ("{shoot}", "бросок: держать — сильнее (щелчок), отпустить — бросок; без шайбы в обороне — силовой приём"),
        ("{pass}", "пас в сторону стика; держать — пас верхом; в обороне — смена игрока; в атаке без шайбы — «дай пас»"),
        ("{deke}", "финт (с рывком — вертушка, стик назад — протяжка, дважды — между ног); в замахе — ложный замах; в обороне — отбор клюшкой (сзади — подбить клюшку)"),
        ("{mod}", "модификатор (как LB): в обороне — блокировать бросок (держать); с шайбой: + {pass} — пас верхом, + {deke} — особые финты"),
        ("{lift}", "в обороне — подбить клюшку; с шайбой (держать) — прикрыть шайбу корпусом"),
        ("{pin}", "в обороне — прижать к борту; с шайбой у борта (держать) — игра в коньках; дважды — драка"),
        ("{push}", "в обороне — толчок ({shoot} — силовой приём плечом)"),
        ("{vision}", "контроль обзора (держать): лицом к шайбе, отход спиной; с шайбой — лицо в одну сторону, коротко — вертушка"),
        ("{r3}", "R3: с шайбой — пнуть шайбу коньком, под пас — принять на конёк; в обороне — силовой бедром"),
        ("{fight}", "драка с ближайшим соперником (в игре — сразу свисток; пять минут обоим)"),
        ("{o} · {sq}", "после гола (с {lift}, {pin}, {vision}, {pass}, {r3}) — празднование: ○ и □"),
        ("{hustle}", "ускорение (держится, пока катитесь; ещё раз — выкл.)"),
        ("{faceoff}", "вбрасывание: нажмите, когда судья бросает шайбу ({shoot} и {pass} тоже работают, но окно уже)"),
        ("{swap}", "сменить игрока (к шайбе или в сторону стика)"),
        ("{change}", "смена звена — сразу, без паузы"),
        ("{changeF} · {changeD}", "смена звена нападения · пары защитников"),
        ("{forecheck} · {breakout}", "тактика: форчекинг / выход из зоны (переключение)"),
        ("{pull}", "снять / вернуть вратаря"),
        ("{timeout}", "тайм-аут (30 с, один на матч)"),
        ("{replay}", "повторы голов"),
        ("Esc · {pause}", "пауза; F1 — эта справка"),
    };
    private static readonly (string Keys, string What)[] MouseHelp =
    {
        ("Курсор", "прицел: бросок идёт туда, где курсор (метка на воротах), пас — партнёру у курсора; 3 с после движения"),
        ("ЛКМ", "бросок (держать — сильнее); в обороне — силовой приём"),
        ("ЛКМ + провести", "клюшка, как правый стик: вниз и вверх — щелчок, рывок вверх — кистевой, вбок — финт"),
        ("ПКМ", "пас к курсору (держать — верхом); в обороне — смена на игрока у курсора"),
        ("Средняя кнопка", "финт, в обороне — отбор клюшкой"),
        ("Боковые кнопки", "«назад» — финт, «вперёд» — сменить игрока; остальное — клавишами (мышь + клавиатура)"),
    };
    private static readonly (string Keys, string What)[] PadHelp =
    {
        ("Атака", ""),
        ("Левый стик", "катиться и целиться: куда наклонён в момент броска или паса — туда и летит"),
        ("Правый стик влево / вправо", "ведение шайбы, прикрыть шайбу"),
        ("Правый стик: вбок и вверх", "кистевой / с неудобной руки"),
        ("Правый стик: вниз и вверх", "щелчок (дольше вниз — сильнее)"),
        ("Правый стик: рывки и круги", "финты: рывок вбок — финт, вбок туда-обратно — между ног, круг — вертушка, вниз и отпустить — ложный замах"),
        ("{p:mod} + правый стик", "особые финты: вбок — протяжка, вниз — между ног, вверх — ложный бросок"),
        ("{p:pass}", "пас: коротко — мягкий, держать — сильнее; {p:mod} + {p:pass} — пас верхом"),
        ("{p:poke} + правый стик вверх", "вброс шайбы в зону"),
        ("{p:lift} (держать)", "прикрыть шайбу корпусом"),
        ("{p:pin} (держать) у борта", "игра в коньках у борта"),
        ("{p:vision}", "держать — лицо в одну сторону, катиться в любую; коротко — вертушка"),
        ("{p:r3}", "пнуть шайбу коньком; без шайбы, когда летит пас, — принять на конёк"),
        ("{p:hustle}", "ускорение (пока катитесь)"),
        ("{p:changeF}", "смена звена нападения"),
        ("Оборона", ""),
        ("{p:vision}", "контроль обзора: игрок смотрит на шайбу, отходит спиной"),
        ("{p:mod}", "блокировать бросок (держать)"),
        ("{p:poke}", "отбор клюшкой; держать — клюшкой по льду из стороны в сторону"),
        ("{p:mod} + {p:poke}", "бросок под шайбу"),
        ("{p:pass}", "сменить игрока"),
        ("{p:pin}", "прижать к борту"),
        ("{p:lift}", "подбить клюшку"),
        ("Правый стик вверх", "толчок"),
        ("Правый стик вниз и вверх", "силовой приём плечом"),
        ("{p:r3}", "силовой приём бедром"),
        ("{p:forecheck} · {p:breakout}", "форчекинг / выход из зоны (переключение тактики)"),
        ("{p:changeD}", "смена пары защитников"),
        ("Прочее", ""),
        ("{p:faceoff} / правый стик", "вбрасывание: в момент, когда судья бросает шайбу"),
        ("{p:pin} дважды", "драка с ближайшим соперником"),
        ("После гола", "празднование: {p:lift}, {p:o}, {p:sq}, {p:pin}; {p:vision} — верхом на клюшке, {p:pass} — на колене, {p:r3} — кулак"),
        ("{p:pull}", "снять / вернуть вратаря"),
        ("Start", "пауза"),
        ("{p:fight}", "драка"), ("{p:push}", "толчок"), ("{p:shoot}", "бросок кнопкой"), ("{p:change}", "смена звена"),
        ("{p:timeout}", "тайм-аут"), ("{p:replay}", "повторы голов"),
    };
    /// <summary>The phone controls (TouchControls).</summary>
    internal const string TouchHelp =
        "Сенсор, как в оригинале: левая часть льда — плавающий стик (где коснулись, там центр), справа под большим пальцем — «Бросок», над ним дугой «Пас», «Финт» и «Рывок», ещё выше — кнопки по ситуации: с шайбой «Смена», «Верхом», «Прикрыть», «У борта», «Конёк», «Ускор.»; в обороне «Блок», «Подбить», «К борту», «Толчок», «Бедро», «Обзор»; после гола — празднования; на остановке — «Драка». " +
        "Финт с шайбой — свайп по кнопке: вверх — вертушка, вниз — между ног, вбок — протяжка, тап — обычный. На вбрасывании слева от кнопок появляется большая «Вбрасывание». Сверху справа — «Смена звена», «Снять вратаря» и «Тайм-аут». " +
        "Клюшку (правый стик на экране: назад и вперёд — щелчок, рывок вперёд — кистевой, вбок — финт), руку, размер, прозрачность и сдвиг кнопок можно выбрать в настройках.";

    private static string Keys(string id)
    {
        if (id == "move")
        {
            var d = new[] { "up", "left", "down", "right" }.Select(KeyBindings.Get).ToArray();
            string Row(int i) => d.All(l => l.Length > i) ? string.Join(" ", d.Select(l => KeyBindings.Name(l[i]))) : "";
            var rows = new[] { Row(0), Row(1) }.Where(r => r.Length > 0).ToArray();
            return rows.Length > 0 ? string.Join(" / ", rows) : "—";
        }
        if (id == "pause") return KeyBindings.Get("pause") is { Length: > 0 } p ? string.Join(" / ", p.Select(KeyBindings.Name)) : "—";
        return KeyBindings.Actions.Any(a => a.Id == id) && KeyBindings.Get(id) is { Length: > 0 } keys ? string.Join(" / ", keys.Select(KeyBindings.Name)) : "—";
    }
    private static string Buttons(string id) => PadBindings.Actions.Any(a => a.Id == id) && PadBindings.Get(id) is { Length: > 0 } list ? string.Join(" / ", list.Select(PadBindings.Name)) : "—";
    private static string FillKeys(string t) => Regex.Replace(t, @"\{(\w+)\}", m => Keys(m.Groups[1].Value));
    private static string FillButtons(string t) => Regex.Replace(t, @"\{p:(\w+)\}", m => Buttons(m.Groups[1].Value));
    /// <summary>The lines with the bindings filled in; a line whose keys are all unbound drops out.</summary>
    internal static IEnumerable<(string Keys, string What)> Lines(string device)
    {
        var (rows, fill) = device switch { "gamepad" => (PadHelp, (Func<string, string>)FillButtons), "mouse" => (MouseHelp, (Func<string, string>)(t => t)), _ => (KeyHelp, (Func<string, string>)FillKeys) };
        foreach (var (k, v) in rows)
        {
            string keys = fill(k), what = fill(v);
            if (what.Length > 0 && Regex.IsMatch(keys, @"^—( · —)?$")) continue;
            if (what.Length > 0 && keys.StartsWith("Esc · —", StringComparison.Ordinal)) keys = "Esc";
            yield return (keys, what);
        }
    }
    /// <summary>The help text: keyboard, mouse, gamepad and touch (the shootout shows only its own buttons).</summary>
    internal static string HelpText(bool shootout)
    {
        string[] shootoutKeys = { "{move}", "{sprint}", "{shoot}", "{deke}", "{replay}", "Esc · {pause}" };
        string Block(string device) => string.Join("\n", Lines(device).Where(l => !shootout || device != "keyboard" || shootoutKeys.Select(FillKeys).Contains(l.Keys) || l.Keys == "Esc")
            .Select(l => l.What.Length == 0 ? l.Keys.ToUpperInvariant() + ":" : $"{l.Keys} — {l.What}"));
        if (shootout)
            return "Клавиатура:\n" + Block("keyboard") + "\n\nМышь: курсор — прицел, ЛКМ — бросок (держать — сильнее), ЛКМ + провести — клюшка, средняя или «назад» — финт." +
                $"\n\nГеймпад: левый стик — катиться и целиться, правый стик — бросок (вниз и вверх — щелчок, рывком вверх — кистевой) и финты (рывок вбок, круг — вертушка), Start — пауза." +
                "\n\nСенсор: слева — стик, справа — «Бросок», «Финт» (свайп: вверх — вертушка, вниз — между ног, вбок — протяжка) и «Рывок».";
        return "Клавиатура:\n" + Block("keyboard") + "\n\nМышь:\n" + Block("mouse") + "\n\nГеймпад (схема NHL 25/26):\n" + Block("gamepad") + "\n\n" + TouchHelp;
    }

    /// <summary>The settings' reference: every line with the player's keys or buttons now.</summary>
    internal static void Add(VBoxContainer parent, bool pad)
    {
        var body = PanelBox(parent, pad ? "Геймпад" : "Клавиатура и мышь");
        body.AddChild(Label(pad
            ? "Что делает каждая кнопка в матче и буллитах (схема NHL 25/26, как в оригинале). Кнопки задаются в разделе выше; стики не переназначаются."
            : "Что делает каждая клавиша в матче и буллитах, как в оригинале. Клавиши задаются в разделе выше. Мышь работает вместе с клавиатурой.", 11, Muted));
        if (pad) body.AddChild(Label("Меню и окна: крестовина или левый стик — выбор, A — нажать, B — назад или закрыть. Если ничего не выбрано, первое нажатие крестовины выбирает первую кнопку экрана.", 12, Muted));
        void Rows(string device)
        {
            foreach (var (keys, what) in Lines(device))
            {
                if (what.Length == 0) { body.AddChild(Label(keys.ToUpperInvariant(), 14, Text, true)); continue; }
                var line = new HBoxContainer(); line.AddThemeConstantOverride("separation", 10); body.AddChild(line);
                var k = Label(keys, 12, Ice); k.CustomMinimumSize = new Vector2(120, 0); k.SizeFlagsHorizontal = Control.SizeFlags.Fill; line.AddChild(k);
                var w = Label(what, 12); w.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; line.AddChild(w);
            }
        }
        if (pad) Rows("gamepad");
        else { Rows("keyboard"); body.AddChild(Label("МЫШЬ", 14, Text, true)); Rows("mouse"); }
    }
}
