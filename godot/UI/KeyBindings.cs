using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Keyboard layout of the 2D match and shootout (the original keeps its own in settings.ts Controls.keys).
/// Device-local, stored apart from the career. Esc and F1 stay fixed so the menus can always be reached.
/// A key belongs to one action at a time: assigning it elsewhere moves it.
/// </summary>
internal static class KeyBindings
{
    internal const int Slots = 3;
    internal static readonly (string Id, string Label, Key[] Defaults)[] Actions =
    {
        ("up", "Вперёд / вверх", new[] { Key.W, Key.Up }), ("down", "Назад / вниз", new[] { Key.S, Key.Down }),
        ("left", "Влево", new[] { Key.A, Key.Left }), ("right", "Вправо", new[] { Key.D, Key.Right }),
        ("sprint", "Рывок", new[] { Key.Shift }), ("shoot", "Бросок", new[] { Key.Space, Key.J }),
        ("deke", "Финт / отбор", new[] { Key.Q, Key.E, Key.L }), ("pass", "Пас", new[] { Key.K }),
        ("swap", "Сменить игрока", new[] { Key.Tab }), ("faceoff", "Вбрасывание", new[] { Key.F }),
        ("bench", "Скамейка", new[] { Key.B }), ("replay", "Повтор гола / протокол в перерыве", new[] { Key.R }),
        ("pause", "Пауза (Esc работает всегда)", new[] { Key.P }),
    };
    private static readonly string[] Gameplay = { "up", "down", "left", "right", "sprint", "shoot", "deke", "pass", "swap", "faceoff" };
    internal static readonly Key[] Reserved = { Key.Escape, Key.F1 };
    internal static string FilePath { get; set; } = "user://key-bindings.cfg";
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
                if (raw.VariantType != Variant.Type.String) continue;
                var keys = new List<Key>();
                foreach (var part in raw.AsString().Split(',', StringSplitOptions.RemoveEmptyEntries))
                    if (Enum.TryParse<Key>(part.Trim(), out var key) && key != Key.None && !Reserved.Contains(key) && !keys.Contains(key)) keys.Add(key);
                map[id] = keys.Take(Slots).ToArray();
            }
        // A key read twice (an edited file) keeps only its first action.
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
    internal static bool IsGameplay(Key key) => Gameplay.Any(id => Is(id, key));
    internal static bool IsDefault => Actions.All(a => Get(a.Id).SequenceEqual(a.Defaults));
    /// <summary>Puts <paramref name="key"/> into a slot of the action; false for Esc/F1. Returns the action it was taken from.</summary>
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
        Key.Enter => "Enter", Key.Ctrl => "Ctrl", Key.Alt => "Alt", Key.Backspace => "Backspace",
        _ => OS.GetKeycodeString(key) is { Length: > 0 } text ? text : key.ToString(),
    };
    internal static string Describe(string id) => Get(id) is { Length: > 0 } keys ? string.Join(" / ", keys.Select(Name)) : "не назначено";

    /// <summary>Smoke: assign, move between actions, refuse Esc, persist, reset.</summary>
    internal static void Smoke()
    {
        string old = FilePath; FilePath = "user://key-bindings-smoke.cfg"; _cache = null;
        try
        {
            Reset();
            if (!IsDefault || !Is("shoot", Key.Space) || !IsGameplay(Key.W) || IsGameplay(Key.B)) throw new Exception("Default key bindings differ");
            if (Assign("shoot", 0, Key.Escape, out _)) throw new Exception("Esc was bindable");
            if (!Assign("pass", 1, Key.Space, out var from) || from != "shoot" || Is("shoot", Key.Space) || !Is("pass", Key.Space)) throw new Exception("Key did not move between actions");
            _cache = null; if (!Is("pass", Key.Space) || Get("shoot").Length != 1) throw new Exception("Key bindings not persisted");
            Clear("pass", 0); if (Is("pass", Key.K)) throw new Exception("Clear failed");
            Reset(); if (!IsDefault) throw new Exception("Reset failed");
        }
        finally { DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(FilePath)); FilePath = old; _cache = null; }
    }
}

/// <summary>The keyboard tab of the settings: every action with its keys; a slot listens for the next key.</summary>
internal partial class KeyBindingPanel : VBoxContainer
{
    private string? _listenId; private int _listenSlot; private Label _status = null!; private VBoxContainer _rows = null!;
    public KeyBindingPanel() { Name = "KeyBindingPanel"; }
    public override void _Ready()
    {
        Name = "KeyBindingPanel"; AddThemeConstantOverride("separation", 6);
        AddChild(PreviewUi.Label("РАСКЛАДКА 2D-МАТЧА И БУЛЛИТОВ", 14, PreviewUi.Text, true));
        AddChild(PreviewUi.Label("Нажмите на клавишу в строке и затем новую клавишу. Esc — отмена; Esc и F1 не переназначаются. Клавиша, уже занятая другим действием, переходит сюда. Действует сразу и хранится на этом устройстве.", 11, PreviewUi.Muted));
        _status = PreviewUi.Label("", 11, PreviewUi.Ice); _status.Name = "KeyBindingStatus"; AddChild(_status);
        _rows = new VBoxContainer(); AddChild(_rows);
        var reset = PreviewUi.Button("Раскладка по умолчанию"); reset.Name = "KeyBindingsReset"; AddChild(reset);
        reset.Pressed += () => { KeyBindings.Reset(); _listenId = null; _status.Text = "Раскладка возвращена по умолчанию."; Refresh(); };
        Refresh();
    }
    private void Refresh()
    {
        foreach (Node child in _rows.GetChildren()) { _rows.RemoveChild(child); child.QueueFree(); }
        foreach (var (id, label, _) in KeyBindings.Actions)
        {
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
/// Gamepad buttons of the six on-ice actions (the original keeps them in Controls.pad). Start, Back and the
/// d-pad up/down stay fixed (pause, help, bench, goal replay); triggers are axes in Godot and are not offered.
/// </summary>
internal static class PadBindings
{
    internal const int Slots = 2;
    internal static readonly (string Id, string Label, JoyButton[] Defaults)[] Actions =
    {
        ("sprint", "Рывок", new[] { JoyButton.LeftShoulder }), ("shoot", "Бросок", new[] { JoyButton.A }),
        ("deke", "Финт / отбор", new[] { JoyButton.X }), ("pass", "Пас", new[] { JoyButton.B }),
        ("swap", "Сменить игрока", new[] { JoyButton.Y }), ("faceoff", "Вбрасывание", new[] { JoyButton.RightShoulder }),
    };
    internal static readonly JoyButton[] Reserved = { JoyButton.Start, JoyButton.Back, JoyButton.Guide, JoyButton.DpadUp, JoyButton.DpadDown };
    internal static string FilePath { get; set; } = "user://pad-bindings.cfg";
    private static Dictionary<string, JoyButton[]>? _cache;
    private static Dictionary<string, JoyButton[]> Load()
    {
        if (_cache != null) return _cache;
        var map = Actions.ToDictionary(a => a.Id, a => a.Defaults);
        var config = new ConfigFile();
        if (config.Load(FilePath) == Error.Ok)
            foreach (var (id, _, _) in Actions)
            {
                var raw = config.GetValue("pad", id, "");
                if (raw.VariantType != Variant.Type.String) continue;
                var list = new List<JoyButton>();
                foreach (var part in raw.AsString().Split(',', StringSplitOptions.RemoveEmptyEntries))
                    if (Enum.TryParse<JoyButton>(part.Trim(), out var b) && Allowed(b) && !list.Contains(b)) list.Add(b);
                map[id] = list.Take(Slots).ToArray();
            }
        var seen = new HashSet<JoyButton>();
        foreach (var (id, _, _) in Actions) map[id] = map[id].Where(seen.Add).ToArray();
        return _cache = map;
    }
    private static bool Allowed(JoyButton b) => b > JoyButton.Invalid && b < JoyButton.SdlMax && !Reserved.Contains(b);
    private static void Save(Dictionary<string, JoyButton[]> map)
    {
        var config = new ConfigFile();
        foreach (var (id, list) in map) config.SetValue("pad", id, string.Join(",", list.Select(b => b.ToString())));
        config.Save(FilePath); _cache = map;
    }
    internal static JoyButton[] Get(string id) => Load().TryGetValue(id, out var b) ? b : Array.Empty<JoyButton>();
    /// <summary>InteractiveInput action index (0 Sprint … 5 Faceoff) of a button, −1 when it acts on nothing.</summary>
    internal static int ActionOf(JoyButton b)
    {
        for (int i = 0; i < Actions.Length; i++) if (Get(Actions[i].Id).Contains(b)) return i;
        return -1;
    }
    internal static bool IsDefault => Actions.All(a => Get(a.Id).SequenceEqual(a.Defaults));
    internal static bool Assign(string id, int slot, JoyButton b, out string? movedFrom)
    {
        movedFrom = null;
        if (!Allowed(b) || slot < 0 || slot >= Slots || Actions.All(a => a.Id != id)) return false;
        var map = new Dictionary<string, JoyButton[]>(Load());
        foreach (var (other, list) in map.ToArray()) if (other != id && list.Contains(b)) { movedFrom = other; map[other] = list.Where(x => x != b).ToArray(); }
        var mine = map[id].Where(x => x != b).ToList();
        if (slot < mine.Count) mine[slot] = b; else mine.Add(b);
        map[id] = mine.Distinct().Take(Slots).ToArray(); Save(map); return true;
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
        JoyButton.A => "A", JoyButton.B => "B", JoyButton.X => "X", JoyButton.Y => "Y", JoyButton.LeftShoulder => "LB", JoyButton.RightShoulder => "RB",
        JoyButton.LeftStick => "L3", JoyButton.RightStick => "R3", JoyButton.DpadLeft => "← крестовины", JoyButton.DpadRight => "→ крестовины",
        JoyButton.Misc1 => "Share", JoyButton.Paddle1 => "P1", JoyButton.Paddle2 => "P2", JoyButton.Paddle3 => "P3", JoyButton.Paddle4 => "P4", JoyButton.Touchpad => "Тачпад",
        _ => b.ToString(),
    };
    internal static string Describe(string id) => Get(id) is { Length: > 0 } list ? string.Join(" / ", list.Select(Name)) : "не назначено";
    internal static void Smoke()
    {
        string old = FilePath; FilePath = "user://pad-bindings-smoke.cfg"; _cache = null;
        try
        {
            Reset();
            if (!IsDefault || ActionOf(JoyButton.A) != 1 || ActionOf(JoyButton.RightShoulder) != 5 || ActionOf(JoyButton.LeftStick) != -1) throw new Exception("Default pad bindings differ");
            if (Assign("shoot", 0, JoyButton.Start, out _) || Assign("shoot", 0, JoyButton.DpadUp, out _)) throw new Exception("Reserved pad button was bindable");
            if (!Assign("shoot", 1, JoyButton.RightShoulder, out var from) || from != "faceoff" || ActionOf(JoyButton.RightShoulder) != 1 || Get("faceoff").Length != 0) throw new Exception("Pad button did not move");
            _cache = null; if (ActionOf(JoyButton.RightShoulder) != 1) throw new Exception("Pad bindings not persisted");
            Reset(); if (!IsDefault) throw new Exception("Pad reset failed");
        }
        finally { DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(FilePath)); FilePath = old; _cache = null; }
    }
}

/// <summary>The gamepad tab of the settings: six on-ice actions; a slot listens for the next button.</summary>
internal partial class PadBindingPanel : VBoxContainer
{
    private string? _listenId; private int _listenSlot; private Label _status = null!; private VBoxContainer _rows = null!;
    public PadBindingPanel() { Name = "PadBindingPanel"; }
    private JoyButton _swallow = JoyButton.Invalid;
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        AddChild(PreviewUi.Label("КНОПКИ 2D-МАТЧА И БУЛЛИТОВ", 14, PreviewUi.Text, true));
        AddChild(PreviewUi.Label("Выберите ячейку и нажмите кнопку геймпада. Start, Back и крестовина вверх/вниз закреплены (пауза, справка, скамейка, повтор); курки в Godot — оси, их назначить нельзя. Движение — левый стик. Действует сразу и хранится на этом устройстве.", 11, PreviewUi.Muted));
        _status = PreviewUi.Label("", 11, PreviewUi.Ice); _status.Name = "PadBindingStatus"; AddChild(_status);
        _rows = new VBoxContainer(); AddChild(_rows);
        var reset = PreviewUi.Button("Кнопки по умолчанию"); reset.Name = "PadBindingsReset"; AddChild(reset);
        reset.Pressed += () => { PadBindings.Reset(); _listenId = null; _status.Text = "Кнопки возвращены по умолчанию."; Refresh(); };
        Refresh();
    }
    private void Refresh()
    {
        foreach (Node child in _rows.GetChildren()) { _rows.RemoveChild(child); child.QueueFree(); }
        foreach (var (id, label, _) in PadBindings.Actions)
        {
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
    public override void _Input(InputEvent e)
    {
        if (_listenId == null && !(e is InputEventJoypadButton { Pressed: false } r && r.ButtonIndex == _swallow)) return;
        if (_listenId != null && e is InputEventKey { Pressed: true, Echo: false } key && (key.Keycode == Key.Escape || key.PhysicalKeycode == Key.Escape)) { GetViewport().SetInputAsHandled(); _listenId = null; _status.Text = "Отменено."; Refresh(); return; }
        if (e is InputEventJoypadButton { Pressed: false } up && up.ButtonIndex == _swallow) { _swallow = JoyButton.Invalid; GetViewport().SetInputAsHandled(); return; }
        if (e is not InputEventJoypadButton { Pressed: true } pad) return;
        // Taken before the GUI bridge turns A/B into accept/cancel; its release is swallowed too.
        _swallow = pad.ButtonIndex;
        GetViewport().SetInputAsHandled();
        string id = _listenId!; _listenId = null;
        if (!PadBindings.Assign(id, _listenSlot, pad.ButtonIndex, out var from)) { _status.Text = $"{PadBindings.Name(pad.ButtonIndex)} закреплена за меню и не назначается."; Refresh(); return; }
        _status.Text = $"«{PadBindings.Label(id)}»: {PadBindings.Name(pad.ButtonIndex)}" + (from != null ? $" (снята с «{PadBindings.Label(from)}»)" : "");
        Refresh();
    }
}
