using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Keyboard layout of the played match and the shootout: the original's (playInput.ts DEFAULT_KEYS,
/// DEFAULT_MOVE_KEYS, DEFAULT_COMMAND_KEYS), two keys per binding, read by the physical key so a Russian layout works
/// the same. Device-local, stored apart from the career. Esc and F1 stay fixed so the menus can always be reached.
/// A key belongs to one binding at a time: assigning it elsewhere moves it.
/// </summary>
internal static class KeyBindings
{
    internal const int Slots = 2;
    internal static readonly (string Id, string Label, Key[] Defaults)[] Actions =
    {
        ("up", "Вперёд / вверх", new[] { Key.W, Key.Up }), ("down", "Назад / вниз", new[] { Key.S, Key.Down }),
        ("left", "Влево", new[] { Key.A, Key.Left }), ("right", "Вправо", new[] { Key.D, Key.Right }),
        ("shoot", "Бросок", new[] { Key.Space, Key.J }), ("pass", "Пас", new[] { Key.K, Key.E }),
        ("deke", "Финт", new[] { Key.L, Key.Q }), ("sprint", "Рывок", new[] { Key.Shift }),
        ("swap", "Сменить игрока", new[] { Key.C, Key.Tab }), ("faceoff", "Вбрасывание", new[] { Key.F }),
        ("mod", "Модификатор (LB)", new[] { Key.U, Key.Z }), ("lift", "Подбить клюшку", new[] { Key.I, Key.X }),
        ("pin", "К борту", new[] { Key.O, Key.Y }), ("push", "Толчок", new[] { Key.H, Key.Key1 }),
        ("vision", "Контроль обзора", new[] { Key.M, Key.Key3 }), ("hustle", "Ускорение", new[] { Key.N, Key.Key2 }),
        ("r3", "Конёк / бедро (R3)", new[] { Key.Semicolon, Key.Key5 }), ("fight", "Драка", new[] { Key.Key6 }),
        ("o", "Празднование ○", new[] { Key.Comma }), ("sq", "Празднование □", new[] { Key.Period }),
        ("change", "Смена звена", new[] { Key.V }), ("changeF", "Смена звена нападения", Array.Empty<Key>()),
        ("changeD", "Смена пары защитников", Array.Empty<Key>()), ("pull", "Снять / вернуть вратаря", new[] { Key.G }),
        ("timeout", "Тайм-аут", new[] { Key.Key4 }), ("forecheck", "Форчекинг", new[] { Key.T }),
        ("breakout", "Выход из зоны", new[] { Key.B }), ("replay", "Повтор последнего гола", new[] { Key.R }),
        ("pause", "Пауза (Esc работает всегда)", new[] { Key.P }),
    };
    /// <summary>The settings' groups (ControlsSettings.tsx KEY_GROUPS).</summary>
    internal static readonly (string Title, string[] Ids)[] Groups =
    {
        ("Движение", new[] { "up", "down", "left", "right" }),
        ("Основное", new[] { "shoot", "pass", "deke", "sprint", "swap", "faceoff" }),
        ("Как кнопки геймпада", new[] { "mod", "lift", "pin", "push", "vision", "hustle", "r3", "fight", "o", "sq" }),
        ("Команды скамейки", new[] { "change", "changeF", "changeD", "pull", "timeout", "forecheck", "breakout", "replay", "pause" }),
    };
    internal static readonly string[] Moves = { "up", "down", "left", "right" };
    /// <summary>Bindings held on the ice and their InteractiveInput action.</summary>
    internal static readonly (string Id, int Action)[] HeldActions =
    {
        ("sprint", InteractiveInput.Sprint), ("shoot", InteractiveInput.Shoot), ("deke", InteractiveInput.Deke), ("pass", InteractiveInput.Pass),
        ("swap", InteractiveInput.Swap), ("faceoff", InteractiveInput.Faceoff), ("mod", InteractiveInput.Lb), ("lift", InteractiveInput.Lift),
        ("pin", InteractiveInput.Pin), ("push", InteractiveInput.Push), ("vision", InteractiveInput.Vision), ("hustle", InteractiveInput.Hustle),
        ("r3", InteractiveInput.R3), ("fight", InteractiveInput.Fight), ("o", InteractiveInput.O), ("sq", InteractiveInput.Sq),
    };
    /// <summary>Bindings that fire once on a press (the bench's calls; replay and pause are handled by the screens).</summary>
    internal static readonly string[] Commands = { "change", "changeF", "changeD", "pull", "timeout", "forecheck", "breakout" };
    internal static readonly Key[] Reserved = { Key.Escape, Key.F1 };
    // v2: the original layout (the first Godot layout differed: deke on Q/E/L, a bench key on B).
    internal static string FilePath { get; set; } = "user://key-bindings-v2.cfg";
    private static Dictionary<string, Key[]>? _cache;

    private static Dictionary<string, Key[]> Load()
    {
        if (_cache != null) return _cache;
        var map = Actions.ToDictionary(a => a.Id, a => a.Defaults);
        var config = new ConfigFile();
        if (config.Load(FilePath) == Error.Ok)
            foreach (var (id, _, _) in Actions)
            {
                var raw = config.GetValue("keys", id, "");
                if (raw.VariantType != Variant.Type.String || !config.HasSectionKey("keys", id)) continue;
                var keys = new List<Key>();
                foreach (var part in raw.AsString().Split(',', StringSplitOptions.RemoveEmptyEntries))
                    if (Enum.TryParse<Key>(part.Trim(), out var key) && key != Key.None && !Reserved.Contains(key) && !keys.Contains(key)) keys.Add(key);
                map[id] = keys.Take(Slots).ToArray();
            }
        // A key read twice (an edited file) keeps only its first binding.
        var seen = new HashSet<Key>();
        foreach (var (id, _, _) in Actions) map[id] = map[id].Where(seen.Add).ToArray();
        return _cache = map;
    }
    private static void Save(Dictionary<string, Key[]> map)
    {
        var config = new ConfigFile();
        foreach (var (id, keys) in map) config.SetValue("keys", id, string.Join(",", keys.Select(k => k.ToString())));
        config.Save(FilePath); _cache = map;
    }
    internal static Key[] Get(string id) => Load().TryGetValue(id, out var keys) ? keys : Array.Empty<Key>();
    internal static bool Is(string id, Key key) => key != Key.None && Get(id).Contains(key);
    internal static bool Held(string id, ICollection<Key> held) => Get(id).Any(held.Contains);
    /// <summary>A key that moves or acts on the ice (held keys are tracked for it).</summary>
    internal static bool IsGameplay(Key key) => Moves.Any(id => Is(id, key)) || HeldActions.Any(h => Is(h.Id, key));
    /// <summary>The bench call bound to <paramref name="key"/>, or null.</summary>
    internal static string? CommandOf(Key key) => Commands.FirstOrDefault(id => Is(id, key));
    internal static bool IsDefault => Actions.All(a => Get(a.Id).SequenceEqual(a.Defaults));
    /// <summary>Puts <paramref name="key"/> into a slot of the binding; false for Esc/F1. Returns the binding it was taken from.</summary>
    internal static bool Assign(string id, int slot, Key key, out string? movedFrom)
    {
        movedFrom = null;
        if (key == Key.None || Reserved.Contains(key) || slot < 0 || slot >= Slots || Actions.All(a => a.Id != id)) return false;
        var map = new Dictionary<string, Key[]>(Load());
        foreach (var (other, keys) in map.ToArray()) if (other != id && keys.Contains(key)) { movedFrom = other; map[other] = keys.Where(k => k != key).ToArray(); }
        var list = map[id].Where(k => k != key).ToList();
        if (slot < list.Count) list[slot] = key; else list.Add(key);
        map[id] = list.Distinct().Take(Slots).ToArray(); Save(map); return true;
    }
    internal static void Clear(string id, int slot)
    {
        var map = new Dictionary<string, Key[]>(Load());
        if (!map.TryGetValue(id, out var keys) || slot < 0 || slot >= keys.Length) return;
        map[id] = keys.Where((_, i) => i != slot).ToArray(); Save(map);
    }
    internal static void Reset() => Save(Actions.ToDictionary(a => a.Id, a => a.Defaults));
    internal static string Label(string id) => Actions.First(a => a.Id == id).Label;
    internal static string Name(Key key) => key switch
    {
        Key.Space => "Пробел", Key.Up => "↑", Key.Down => "↓", Key.Left => "←", Key.Right => "→", Key.Shift => "Shift", Key.Tab => "Tab",
        Key.Enter => "Enter", Key.Ctrl => "Ctrl", Key.Alt => "Alt", Key.Backspace => "Backspace", Key.Semicolon => ";", Key.Comma => ",", Key.Period => ".",
        >= Key.Key0 and <= Key.Key9 => ((int)(key - Key.Key0)).ToString(),
        _ => OS.GetKeycodeString(key) is { Length: > 0 } text ? text : key.ToString(),
    };
    internal static string Describe(string id) => Get(id) is { Length: > 0 } keys ? string.Join(" / ", keys.Select(Name)) : "не назначено";

    /// <summary>Smoke: the original defaults, assign, move between bindings, refuse Esc, persist, reset.</summary>
    internal static void Smoke()
    {
        string old = FilePath; FilePath = "user://key-bindings-smoke.cfg"; _cache = null;
        try
        {
            Reset();
            if (!IsDefault || !Is("shoot", Key.Space) || !Is("deke", Key.L) || !Is("pass", Key.E) || !IsGameplay(Key.W) || !IsGameplay(Key.I) || IsGameplay(Key.B) || CommandOf(Key.B) != "breakout" || CommandOf(Key.G) != "pull")
                throw new Exception("Default key bindings differ from the original");
            if (Assign("shoot", 0, Key.Escape, out _)) throw new Exception("Esc was bindable");
            if (!Assign("pass", 1, Key.Space, out var from) || from != "shoot" || Is("shoot", Key.Space) || !Is("pass", Key.Space)) throw new Exception("Key did not move between actions");
            _cache = null; if (!Is("pass", Key.Space) || Get("shoot").Length != 1) throw new Exception("Key bindings not persisted");
            Clear("pass", 0); if (Is("pass", Key.K)) throw new Exception("Clear failed");
            Reset(); if (!IsDefault) throw new Exception("Reset failed");
        }
        finally { DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(FilePath)); FilePath = old; _cache = null; }
    }
}

/// <summary>The keyboard tab of the settings: every binding with its keys, in the original's groups; a slot listens for the next key.</summary>
internal partial class KeyBindingPanel : VBoxContainer
{
    private string? _listenId; private int _listenSlot; private Label _status = null!; private VBoxContainer _rows = null!;
    public KeyBindingPanel() { Name = "KeyBindingPanel"; }
    public override void _Ready()
    {
        Name = "KeyBindingPanel"; AddThemeConstantOverride("separation", 6);
        AddChild(PreviewUi.Label("РАСКЛАДКА КЛАВИАТУРЫ", 14, PreviewUi.Text, true));
        AddChild(PreviewUi.Label("Как в оригинале: каждую клавишу матча и буллитов можно переназначить. Нажмите на ячейку и затем новую клавишу; Esc — отмена, правая кнопка мыши — убрать. Esc и F1 не переназначаются. Клавиша, уже занятая другим действием, переходит сюда. Клавиши читаются по положению, поэтому русская раскладка работает так же.", 11, PreviewUi.Muted));
        _status = PreviewUi.Label("", 11, PreviewUi.Muted); _status.Name = "KeyBindingStatus"; AddChild(_status);
        _rows = new VBoxContainer(); AddChild(_rows);
        var reset = PreviewUi.Button("Раскладка по умолчанию"); reset.Name = "KeyBindingsReset"; AddChild(reset);
        reset.Pressed += () => { KeyBindings.Reset(); _listenId = null; _status.Text = "Раскладка возвращена по умолчанию."; Refresh(); };
        Refresh();
    }
    private void Refresh()
    {
        foreach (Node child in _rows.GetChildren()) { _rows.RemoveChild(child); child.QueueFree(); }
        foreach (var (title, ids) in KeyBindings.Groups)
        {
            _rows.AddChild(PreviewUi.Label(title.ToUpperInvariant(), 11, PreviewUi.Muted, true));
            foreach (var id in ids)
            {
                string label = KeyBindings.Label(id);
                var row = new HBoxContainer { Name = "Keys_" + id }; _rows.AddChild(row);
                var name = PreviewUi.Label(label, 12); name.SizeFlagsHorizontal = SizeFlags.ExpandFill; row.AddChild(name);
                var keys = KeyBindings.Get(id);
                for (int slot = 0; slot < KeyBindings.Slots; slot++)
                {
                    int s = slot; bool listening = _listenId == id && _listenSlot == slot;
                    string text = listening ? "…" : slot < keys.Length ? KeyBindings.Name(keys[slot]) : "+";
                    if (slot > keys.Length) continue;
                    var b = PreviewUi.Button(text); b.Name = $"Key_{id}_{slot}"; b.CustomMinimumSize = new Vector2(64, 0);
                    b.TooltipText = slot < keys.Length ? "Нажмите, чтобы заменить; правая кнопка мыши — убрать" : "Добавить клавишу";
                    b.Pressed += () => { _listenId = id; _listenSlot = s; _status.Text = $"«{label}»: нажмите клавишу (Esc — отмена)"; Refresh(); };
                    b.GuiInput += e => { if (e is InputEventMouseButton m && m.Pressed && m.ButtonIndex == MouseButton.Right && s < KeyBindings.Get(id).Length) { KeyBindings.Clear(id, s); _status.Text = $"«{label}»: клавиша убрана."; Refresh(); } };
                    row.AddChild(b);
                }
            }
        }
    }
    public override void _Input(InputEvent e)
    {
        if (_listenId == null || e is not InputEventKey key || !key.Pressed || key.Echo) return;
        GetViewport().SetInputAsHandled();
        Key k = key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode;
        string id = _listenId; _listenId = null;
        if (k == Key.Escape) { _status.Text = "Отменено."; Refresh(); return; }
        if (!KeyBindings.Assign(id, _listenSlot, k, out var from)) { _status.Text = $"{KeyBindings.Name(k)} не переназначается."; Refresh(); return; }
        _status.Text = $"«{KeyBindings.Label(id)}»: {KeyBindings.Name(k)}" + (from != null ? $" (снята с «{KeyBindings.Label(from)}»)" : "");
        Refresh();
    }
}

/// <summary>
/// Gamepad buttons of the played match: the original's NHL 25/26 scheme (playInput.ts DEFAULT_PAD_BUTTONS and
/// DEFAULT_PAD_COMMANDS). The sticks keep their roles (left — skate and aim, right — the skill stick: shots, dekes,
/// checks); a button may serve several bindings (RB pokes and wins the draw). The triggers are axes in Godot: LT and RT
/// are read as buttons past half travel. Start always pauses.
/// </summary>
internal static class PadBindings
{
    internal const int Slots = 2;
    /// <summary>The triggers as buttons (Godot reports them as axes).</summary>
    internal const JoyButton LT = (JoyButton)200, RT = (JoyButton)201;
    internal static readonly (string Id, string Label, JoyButton[] Defaults)[] Actions =
    {
        ("pass", "Пас (в обороне — смена игрока)", new[] { RT }), ("poke", "Отбор клюшкой (RB)", new[] { JoyButton.RightShoulder }),
        ("shoot", "Бросок кнопкой", Array.Empty<JoyButton>()), ("faceoff", "Вбрасывание", new[] { JoyButton.RightShoulder, JoyButton.RightStick }),
        ("mod", "Модификатор (LB)", new[] { JoyButton.LeftShoulder }), ("lift", "Подбить клюшку / прикрыть", new[] { JoyButton.A }),
        ("pin", "К борту (дважды — драка)", new[] { JoyButton.Y }), ("vision", "Контроль обзора", new[] { LT }),
        ("hustle", "Ускорение", new[] { JoyButton.LeftStick }), ("r3", "Конёк / бедро (R3)", new[] { JoyButton.RightStick }),
        ("push", "Толчок", Array.Empty<JoyButton>()), ("fight", "Драка", Array.Empty<JoyButton>()),
        ("o", "Празднование ○", new[] { JoyButton.B }), ("sq", "Празднование □", new[] { JoyButton.X }),
        ("change", "Смена звена", Array.Empty<JoyButton>()), ("changeF", "Смена звена нападения", new[] { JoyButton.DpadRight }),
        ("changeD", "Смена пары защитников", new[] { JoyButton.DpadLeft }), ("pull", "Снять / вернуть вратаря", new[] { JoyButton.Back }),
        ("timeout", "Тайм-аут", Array.Empty<JoyButton>()), ("forecheck", "Форчекинг", new[] { JoyButton.DpadUp }),
        ("breakout", "Выход из зоны", new[] { JoyButton.DpadDown }), ("replay", "Повтор последнего гола", Array.Empty<JoyButton>()),
    };
    internal static readonly (string Title, string[] Ids)[] Groups =
    {
        ("Основное", new[] { "pass", "poke", "shoot", "faceoff" }),
        ("Дополнительно", new[] { "mod", "lift", "pin", "vision", "hustle", "r3", "push", "fight", "o", "sq" }),
        ("Команды скамейки", new[] { "change", "changeF", "changeD", "pull", "timeout", "forecheck", "breakout", "replay" }),
    };
    internal static readonly (string Id, int Action)[] HeldActions =
    {
        ("pass", InteractiveInput.Pass), ("poke", InteractiveInput.Poke), ("shoot", InteractiveInput.Shoot), ("faceoff", InteractiveInput.Faceoff),
        ("mod", InteractiveInput.Lb), ("lift", InteractiveInput.Lift), ("pin", InteractiveInput.Pin), ("vision", InteractiveInput.Vision),
        ("hustle", InteractiveInput.Hustle), ("r3", InteractiveInput.R3), ("push", InteractiveInput.Push), ("fight", InteractiveInput.Fight),
        ("o", InteractiveInput.O), ("sq", InteractiveInput.Sq),
    };
    internal static readonly JoyButton[] Reserved = { JoyButton.Start, JoyButton.Guide };
    internal static string FilePath { get; set; } = "user://pad-bindings-v2.cfg";
    private static Dictionary<string, JoyButton[]>? _cache;
    private static Dictionary<string, JoyButton[]> Load()
    {
        if (_cache != null) return _cache;
        var map = Actions.ToDictionary(a => a.Id, a => a.Defaults);
        var config = new ConfigFile();
        if (config.Load(FilePath) == Error.Ok)
            foreach (var (id, _, _) in Actions)
            {
                if (!config.HasSectionKey("pad", id)) continue;
                var raw = config.GetValue("pad", id, "");
                if (raw.VariantType != Variant.Type.String) continue;
                var list = new List<JoyButton>();
                foreach (var part in raw.AsString().Split(',', StringSplitOptions.RemoveEmptyEntries))
                    if (int.TryParse(part.Trim(), out int n) && Allowed((JoyButton)n) && !list.Contains((JoyButton)n)) list.Add((JoyButton)n);
                map[id] = list.Take(Slots).ToArray();
            }
        return _cache = map;
    }
    internal static bool Allowed(JoyButton b) => (b > JoyButton.Invalid && b < JoyButton.SdlMax && !Reserved.Contains(b)) || b == LT || b == RT;
    private static void Save(Dictionary<string, JoyButton[]> map)
    {
        var config = new ConfigFile();
        foreach (var (id, list) in map) config.SetValue("pad", id, string.Join(",", list.Select(b => ((int)b).ToString())));
        config.Save(FilePath); _cache = map;
    }
    internal static JoyButton[] Get(string id) => Load().TryGetValue(id, out var b) ? b : Array.Empty<JoyButton>();
    internal static bool Is(string id, JoyButton b) => Get(id).Contains(b);
    /// <summary>InteractiveInput actions a button holds (several when it serves several bindings).</summary>
    internal static IEnumerable<int> ActionsOf(JoyButton b) => HeldActions.Where(h => Get(h.Id).Contains(b)).Select(h => h.Action);
    /// <summary>The bench calls a button makes.</summary>
    internal static IEnumerable<string> CommandsOf(JoyButton b) => KeyBindings.Commands.Append("replay").Where(id => Get(id).Contains(b));
    internal static bool IsDefault => Actions.All(a => Get(a.Id).SequenceEqual(a.Defaults));
    /// <summary>A button into a slot (ControlsSettings bindButton): it may serve several bindings; the others on it are returned.</summary>
    internal static bool Assign(string id, int slot, JoyButton b, out string[] shared)
    {
        shared = Array.Empty<string>();
        if (!Allowed(b) || slot < 0 || slot >= Slots || Actions.All(a => a.Id != id)) return false;
        var map = new Dictionary<string, JoyButton[]>(Load());
        var mine = map[id].ToList();
        int j = mine.IndexOf(b); if (j >= 0 && j != slot) mine.RemoveAt(j);
        if (slot < mine.Count) mine[slot] = b; else mine.Add(b);
        map[id] = mine.Distinct().Take(Slots).ToArray(); Save(map);
        shared = Actions.Where(a => a.Id != id && Get(a.Id).Contains(b)).Select(a => a.Id).ToArray();
        return true;
    }
    internal static void Clear(string id, int slot)
    {
        var map = new Dictionary<string, JoyButton[]>(Load());
        if (!map.TryGetValue(id, out var list) || slot < 0 || slot >= list.Length) return;
        map[id] = list.Where((_, i) => i != slot).ToArray(); Save(map);
    }
    internal static void Reset() => Save(Actions.ToDictionary(a => a.Id, a => a.Defaults));
    internal static string Label(string id) => Actions.First(a => a.Id == id).Label;
    internal static string Name(JoyButton b) => b switch
    {
        LT => "LT", RT => "RT",
        JoyButton.A => "A", JoyButton.B => "B", JoyButton.X => "X", JoyButton.Y => "Y", JoyButton.LeftShoulder => "LB", JoyButton.RightShoulder => "RB",
        JoyButton.LeftStick => "L3", JoyButton.RightStick => "R3", JoyButton.Back => "Back", JoyButton.DpadUp => "D-pad ↑", JoyButton.DpadDown => "D-pad ↓",
        JoyButton.DpadLeft => "D-pad ←", JoyButton.DpadRight => "D-pad →",
        JoyButton.Misc1 => "Share", JoyButton.Paddle1 => "P1", JoyButton.Paddle2 => "P2", JoyButton.Paddle3 => "P3", JoyButton.Paddle4 => "P4", JoyButton.Touchpad => "Тачпад",
        _ => b.ToString(),
    };
    internal static string Describe(string id) => Get(id) is { Length: > 0 } list ? string.Join(" / ", list.Select(Name)) : "—";
    internal static void Smoke()
    {
        string old = FilePath; FilePath = "user://pad-bindings-smoke.cfg"; _cache = null;
        try
        {
            Reset();
            if (!IsDefault || !ActionsOf(RT).SequenceEqual(new[] { InteractiveInput.Pass }) || !ActionsOf(JoyButton.RightShoulder).OrderBy(x => x).SequenceEqual(new[] { InteractiveInput.Faceoff, InteractiveInput.Poke })
                || !ActionsOf(JoyButton.A).SequenceEqual(new[] { InteractiveInput.Lift }) || !CommandsOf(JoyButton.Back).SequenceEqual(new[] { "pull" }) || !CommandsOf(JoyButton.DpadUp).SequenceEqual(new[] { "forecheck" }))
                throw new Exception("Default pad bindings differ from the original");
            if (Assign("shoot", 0, JoyButton.Start, out _)) throw new Exception("Start was bindable");
            if (!Assign("shoot", 0, JoyButton.RightShoulder, out var shared) || !shared.Contains("poke") || !ActionsOf(JoyButton.RightShoulder).Contains(InteractiveInput.Shoot)) throw new Exception("Pad button not shared");
            _cache = null; if (!ActionsOf(JoyButton.RightShoulder).Contains(InteractiveInput.Shoot)) throw new Exception("Pad bindings not persisted");
            Reset(); if (!IsDefault) throw new Exception("Pad reset failed");
        }
        finally { DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(FilePath)); FilePath = old; _cache = null; }
    }
}

/// <summary>The gamepad tab of the settings: the NHL scheme's buttons; a slot listens for the next button (or trigger).</summary>
internal partial class PadBindingPanel : VBoxContainer
{
    private string? _listenId; private int _listenSlot; private Label _status = null!; private VBoxContainer _rows = null!;
    public PadBindingPanel() { Name = "PadBindingPanel"; }
    private JoyButton _swallow = JoyButton.Invalid;
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        AddChild(PreviewUi.Label("КНОПКИ ГЕЙМПАДА", 14, PreviewUi.Text, true));
        AddChild(PreviewUi.Label("Схема NHL 25/26, как в оригинале: левый стик — катиться и целиться, правый — клюшка (броски, финты, силовые). Выберите ячейку и нажмите кнопку или курок; одна кнопка может делать несколько дел (RB — отбор и вбрасывание). Start всегда ставит паузу.", 11, PreviewUi.Muted));
        _status = PreviewUi.Label("", 11, PreviewUi.Muted); _status.Name = "PadBindingStatus"; AddChild(_status);
        _rows = new VBoxContainer(); AddChild(_rows);
        var reset = PreviewUi.Button("Кнопки по умолчанию"); reset.Name = "PadBindingsReset"; AddChild(reset);
        reset.Pressed += () => { PadBindings.Reset(); _listenId = null; _status.Text = "Кнопки возвращены по умолчанию."; Refresh(); };
        Refresh();
    }
    private void Refresh()
    {
        foreach (Node child in _rows.GetChildren()) { _rows.RemoveChild(child); child.QueueFree(); }
        foreach (var (title, ids) in PadBindings.Groups)
        {
            _rows.AddChild(PreviewUi.Label(title.ToUpperInvariant(), 11, PreviewUi.Muted, true));
            foreach (var id in ids)
            {
                string label = PadBindings.Label(id);
                var row = new HBoxContainer { Name = "Pad_" + id }; _rows.AddChild(row);
                var name = PreviewUi.Label(label, 12); name.SizeFlagsHorizontal = SizeFlags.ExpandFill; row.AddChild(name);
                var list = PadBindings.Get(id);
                for (int slot = 0; slot < PadBindings.Slots; slot++)
                {
                    if (slot > list.Length) continue;
                    int s = slot; bool listening = _listenId == id && _listenSlot == slot;
                    var b = PreviewUi.Button(listening ? "…" : slot < list.Length ? PadBindings.Name(list[slot]) : "+"); b.Name = $"PadKey_{id}_{slot}"; b.CustomMinimumSize = new Vector2(64, 0);
                    b.TooltipText = slot < list.Length ? "Нажмите, чтобы заменить; правая кнопка мыши — убрать" : "Добавить кнопку";
                    b.Pressed += () => { _listenId = id; _listenSlot = s; _status.Text = $"«{label}»: нажмите кнопку геймпада (Esc — отмена)"; Refresh(); };
                    b.GuiInput += e => { if (e is InputEventMouseButton m && m.Pressed && m.ButtonIndex == MouseButton.Right && s < PadBindings.Get(id).Length) { PadBindings.Clear(id, s); _status.Text = $"«{label}»: кнопка убрана."; Refresh(); } };
                    row.AddChild(b);
                }
            }
        }
    }
    private void Bind(JoyButton button)
    {
        string id = _listenId!; _listenId = null;
        if (!PadBindings.Assign(id, _listenSlot, button, out var shared)) { _status.Text = $"{PadBindings.Name(button)} закреплена за паузой и не назначается."; Refresh(); return; }
        _status.Text = $"«{PadBindings.Label(id)}»: {PadBindings.Name(button)}" + (shared.Length > 0 ? $" (эта кнопка также: «{string.Join("», «", shared.Select(PadBindings.Label))}»)" : "");
        Refresh();
    }
    public override void _Input(InputEvent e)
    {
        if (_listenId == null && !(e is InputEventJoypadButton { Pressed: false } r && r.ButtonIndex == _swallow)) return;
        if (_listenId != null && e is InputEventKey { Pressed: true, Echo: false } key && (key.Keycode == Key.Escape || key.PhysicalKeycode == Key.Escape)) { GetViewport().SetInputAsHandled(); _listenId = null; _status.Text = "Отменено."; Refresh(); return; }
        if (e is InputEventJoypadButton { Pressed: false } up && up.ButtonIndex == _swallow) { _swallow = JoyButton.Invalid; GetViewport().SetInputAsHandled(); return; }
        if (_listenId != null && e is InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft or JoyAxis.TriggerRight } trigger && trigger.AxisValue > .6f)
        { GetViewport().SetInputAsHandled(); Bind(trigger.Axis == JoyAxis.TriggerLeft ? PadBindings.LT : PadBindings.RT); return; }
        if (e is not InputEventJoypadButton { Pressed: true } pad) return;
        // Taken before the GUI bridge turns A/B into accept/cancel; its release is swallowed too.
        _swallow = pad.ButtonIndex;
        GetViewport().SetInputAsHandled();
        Bind(pad.ButtonIndex);
    }
}
