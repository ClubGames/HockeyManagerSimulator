using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// «Сохранения» from App.tsx / Saves.tsx for Godot career slots: the open career saves itself after every action,
/// «Сделать копию» stores a checkpoint in a new slot, another slot can be loaded, and the footer leaves to the menu.
/// </summary>
public partial class CareerSavesSheet : Control
{
    private readonly CareerSaveRepository _repository;
    private readonly string _currentId;
    private VBoxContainer _list = null!;
    private Label _status = null!;
    public event Action? Closed;
    public event Action<string>? LoadRequested;
    public event Action? ExitRequested;

    public CareerSavesSheet(CareerSaveRepository repository, string currentId)
    {
        _repository = repository; _currentId = currentId; Name = "CareerSavesSheet";
    }

    /// <summary>copyName (state.ts): «X (копия)», then «X (копия 2)», «X (копия 3)»…</summary>
    internal static string CopyName(string name)
    {
        var m = Regex.Match(name, @"^(.*) \(копия(?: (\d+))?\)$");
        string result = m.Success ? $"{m.Groups[1].Value} (копия {(m.Groups[2].Success ? int.Parse(m.Groups[2].Value) + 1 : 2)})" : $"{name} (копия)";
        return result.Length > 48 ? result[..48] : result;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Stop;
        var dim = new ColorRect { Color = new Color(0, 0, 0, .62f), MouseFilter = MouseFilterEnum.Stop }; AddChild(dim); dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        dim.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) Close(); };
        var panel = new PanelContainer { Name = "SavesPanel" }; AddChild(panel);
        var panelStyle = UiTheme.Flat(new Color(Color.FromHtml("#0c1828"), .97f), 12, 18, 16, new Color(1, 1, 1, .15f), 1); panelStyle.BorderWidthTop = 3; panelStyle.BorderColor = Ice;
        panel.AddThemeStyleboxOverride("panel", panelStyle);
        var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 10); panel.AddChild(col);
        var head = new HBoxContainer(); col.AddChild(head);
        var title = Label("СОХРАНЕНИЯ", 20, Text, true); title.SizeFlagsHorizontal = SizeFlags.ExpandFill; head.AddChild(title);
        var close = IconButton("close", "Закрыть"); close.Name = "SavesClose"; MakeGhost(close); head.AddChild(close); close.Pressed += Close;
        col.AddChild(Label("Открытая карьера сохраняется автоматически после каждого действия. «Сделать копию» создаёт отдельное сохранение текущего момента, к которому можно вернуться позже.", 12, Muted));
        var scroll = new ScrollContainer { Name = "SavesScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill }; col.AddChild(scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _list.AddThemeConstantOverride("separation", 8); scroll.AddChild(_list);
        _status = Label("", 12, Ice); _status.Name = "SavesStatus"; col.AddChild(_status);
        var foot = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; foot.AddThemeConstantOverride("separation", 8); col.AddChild(foot);
        var exit = Button("В главное меню"); exit.Name = "SavesExit"; exit.Icon = Icon("back"); MakeGhost(exit); foot.AddChild(exit);
        exit.Pressed += () => { Close(); ExitRequested?.Invoke(); };
        foot.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var done = Button("ГОТОВО"); done.Name = "SavesDone"; MakePrimary(done, Ice); foot.AddChild(done); done.Pressed += Close;
        Refresh();
        Resized += Place; Place();
        CallDeferred(nameof(FocusFirst));
    }

    private void FocusFirst() { if (FindChild("SavesClose", true, false) is Control c) c.GrabFocus(); }

    private void Place()
    {
        if (GetNodeOrNull<PanelContainer>("SavesPanel") is not { } panel) return;
        float w = Math.Min(720, Size.X - 16), h = Math.Min(Size.Y - 32, 640);
        panel.Size = new Vector2(w, h); panel.Position = new Vector2((Size.X - w) / 2, (Size.Y - h) / 2);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel")) { GetViewport().SetInputAsHandled(); Close(); }
    }

    private void Close()
    {
        if (!IsInsideTree()) return;
        GetParent()?.RemoveChild(this); QueueFree(); Closed?.Invoke();
    }

    private void Refresh()
    {
        foreach (var child in _list.GetChildren()) { _list.RemoveChild(child); child.QueueFree(); }
        System.Collections.Generic.IReadOnlyList<CareerSaveRepository.Slot> slots;
        try { slots = _repository.List(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _status.Text = "Не удалось прочитать сохранения: " + e.Message; return; }
        foreach (var slot in slots) _list.AddChild(Row(slot));
        if (slots.Count == 0) _list.AddChild(Label("Сохранений пока нет.", 12, Muted));
    }

    private Control Row(CareerSaveRepository.Slot slot)
    {
        bool current = slot.Id == _currentId;
        var card = new PanelContainer { Name = "SaveRow_" + slot.Id, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var rs = UiTheme.Flat(current ? new Color(Ice, .08f) : new Color(1, 1, 1, .03f), 3, 12, 10, current ? Ice : new Color(1, 1, 1, .08f), 1);
        if (current) rs.BorderWidthLeft = 3;
        card.AddThemeStyleboxOverride("panel", rs);
        var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 6); card.AddChild(col);
        var top = new HBoxContainer(); top.AddThemeConstantOverride("separation", 8); col.AddChild(top);
        var name = Label(slot.Name, 15, slot.Damaged ? Muted : Text, true); name.SizeFlagsHorizontal = SizeFlags.ExpandFill; name.AutowrapMode = TextServer.AutowrapMode.Off; name.ClipText = true; name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; top.AddChild(name);
        if (current) top.AddChild(Chip("Открыта", Accent, 10));
        string created = slot.Created > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(slot.Created).ToLocalTime().ToString("dd.MM.yyyy HH:mm") : "—";
        col.AddChild(Label(slot.Damaged ? "Файл повреждён — восстановите его из списка карьер в меню." : $"Создана {created} · правок {slot.Revision}", 11, Muted));
        if (slot.Damaged) return card;
        var actions = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; actions.AddThemeConstantOverride("separation", 8); col.AddChild(actions);
        if (!current)
        {
            var load = PrimaryButton("Загрузить"); load.Name = "SaveLoad_" + slot.Id; actions.AddChild(load);
            string id = slot.Id; load.Pressed += () => { Close(); LoadRequested?.Invoke(id); };
        }
        var copy = Button("Сделать копию"); copy.Name = current ? "SaveCopyCurrent" : "SaveCopy_" + slot.Id; copy.TooltipText = "Создать отдельную копию этого сохранения — контрольную точку, к которой можно вернуться"; actions.AddChild(copy);
        string source = slot.Id; copy.Pressed += () => Copy(source);
        return card;
    }

    private void Copy(string id)
    {
        try
        {
            var src = _repository.Load(id).State.DeepClone().AsObject();
            string name = src["saveName"] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "Карьера";
            src["saveId"] = Guid.NewGuid().ToString("N"); src["saveName"] = CopyName(name); src["createdAt"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            _repository.Create(src); _status.Text = $"Создана копия «{CopyName(name)}»."; Refresh();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException or JsonException or ArgumentException)
        { _status.Text = "Не удалось сделать копию: " + e.Message; }
    }
}
