using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

// Default bindings from ControlsSettings.tsx / playInput.ts, for reference; the 2D match keyboard is rebindable (KeyBindings).
internal static class ControlReference
{
    private static readonly (string Group, string Action, string Keys, string Pad)[] Rows = {
        ("Движение", "Вперёд / вверх", "W / ↑", "Левый стик"), ("Движение", "Назад / вниз", "S / ↓", "Левый стик"),
        ("Движение", "Влево", "A / ←", "Левый стик"), ("Движение", "Вправо", "D / →", "Левый стик"),
        ("Основное", "Бросок", "Пробел / J", "Правый стик"), ("Основное", "Пас", "K / E", "RT"),
        ("Основное", "Финт", "L / Q", "Правый стик"), ("Основное", "Рывок", "Shift / Правый Shift", "L3"),
        ("Основное", "Сменить игрока", "C / Tab", "RT"), ("Основное", "Вбрасывание", "F", "RB / R3"),
        ("Основное", "Отбор клюшкой", "L / Q", "RB"),
        ("Дополнительно", "Модификатор", "U / Z", "LB"), ("Дополнительно", "Подбить клюшку", "I / X", "A"),
        ("Дополнительно", "К борту", "O / Y", "Y"), ("Дополнительно", "Толчок", "H / 1", "Правый стик"),
        ("Дополнительно", "Контроль обзора", "M / 3", "LT"), ("Дополнительно", "Ускорение", "N / 2", "L3"),
        ("Дополнительно", "Конёк / бедро", "; / 5", "R3"), ("Дополнительно", "Драка", "6", "—"),
        ("Дополнительно", "Празднование ○", ",", "B"), ("Дополнительно", "Празднование □", ".", "X"),
        ("Команды скамейки", "Смена звена", "V", "—"), ("Команды скамейки", "Смена звена нападения", "—", "D-pad →"),
        ("Команды скамейки", "Смена пары защитников", "—", "D-pad ←"), ("Команды скамейки", "Снять / вернуть вратаря", "G", "Back"),
        ("Команды скамейки", "Тайм-аут", "4", "—"), ("Команды скамейки", "Форчекинг", "T", "D-pad ↑"),
        ("Команды скамейки", "Выход из зоны", "B", "D-pad ↓"), ("Команды скамейки", "Повтор последнего гола", "R", "—"),
        ("Команды скамейки", "Пауза", "Esc / P", "Start"),
    };
    internal static void Add(VBoxContainer parent, bool pad)
    {
        var body = PanelBox(parent, pad ? "Геймпад" : "Клавиатура");
        if (!pad) body.AddChild(Label("Полная раскладка оригинальной игры для справки. В 2D-матче и буллитах действуют клавиши из раздела «Раскладка» выше; остальные действия оригинала в 2D-версии не используются.", 11, Muted));
        else body.AddChild(Label("Полная раскладка оригинальной игры для справки. Кнопки шести игровых действий 2D-матча и буллитов задаются в разделе выше; движение — левый стик, Start — пауза, Back — справка, крестовина вверх — скамейка, вниз — повтор гола.", 11, Muted));
        if (pad) body.AddChild(Label("Меню и окна: крестовина или левый стик — выбор, A — нажать, B — назад или закрыть. Если ничего не выбрано, первое нажатие крестовины выбирает первую кнопку экрана.", 12, Muted));
        string group = "";
        foreach (var row in Rows)
        {
            if (row.Group != group) { group = row.Group; body.AddChild(Label(group.ToUpperInvariant(), 14, Text, true)); }
            var line = new HBoxContainer(); body.AddChild(line);
            line.AddChild(Label(row.Action, 12));
            var value = Label(pad ? row.Pad : row.Keys, 12, Ice); value.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd; line.AddChild(value);
        }
    }
}
