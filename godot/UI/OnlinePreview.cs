using System;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Network landing screen only; no LAN traffic or saved online identity.</summary>
public partial class OnlinePreview : Control
{
    private ScrollContainer _scroll = null!;
    public event Action? Closed;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bg = Background(); AddChild(bg); bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }; AddChild(_scroll);
        var page = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; page.AddThemeConstantOverride("separation", 12); _scroll.AddChild(page);
        var header = new HBoxContainer(); page.AddChild(header);
        var back = IconButton("back", "Назад"); back.SizeFlagsVertical = SizeFlags.ShrinkCenter; back.Pressed += () => Closed?.Invoke(); header.AddChild(back);
        var title = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; header.AddChild(title);
        title.AddChild(Label("ВНЕ КАРЬЕРЫ", 11, Ice, true)); title.AddChild(Label("СЕТЕВАЯ ИГРА", 27, Text, true));
        var full = Button("⛶"); full.Pressed += () => { bool isFull = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen; DisplayServer.WindowSetMode(isFull ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen); }; header.AddChild(full);
        page.AddChild(Label("ПРОТОТИП GODOT: сетевая игра, поиск и подключение ещё не перенесены", 13, Ice));
        var me = PanelBox(page, "Вы"); me.AddChild(Label("Имя в сети", 12, Muted));
        var name = new LineEdit { Text = OS.HasFeature("mobile") ? "Игрок с телефона" : "Игрок с ПК", MaxLength = 24, Editable = false }; me.AddChild(name);
        var create = Button("＋ Создать игру"); create.Disabled = true; me.AddChild(create);
        me.AddChild(Label("Матч идёт на устройстве того, кто создал игру; второе показывает его и передаёт управление. Карьера и сохранения не затрагиваются.", 11, Muted));
        var find = PanelBox(page, "Найти игру");
        find.AddChild(Label("Поиск игр в локальной сети пока недоступен.", 13, Muted));
        var connect = new HBoxContainer(); find.AddChild(connect);
        connect.AddChild(new LineEdit { PlaceholderText = "Адрес вручную: 192.168.1.5", Editable = false, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var button = Button("Подключиться"); button.Disabled = true; connect.AddChild(button);
        var tips = PanelBox(page, "Как сыграть по сети: советы");
        tips.AddChild(Label("Оба устройства — в одной сети Wi-Fi (или одно раздаёт точку доступа, а второе к ней подключено). Телефон с компьютером играть могут.", 12, Muted));
        tips.AddChild(Label("Игра не видна в списке? Роутеры с изоляцией клиентов блокируют поиск — введите адрес хозяина вручную. Windows при первом запуске спросит разрешение брандмауэра.", 12, Muted));
        tips.AddChild(Label("Обе копии игры должны быть одной версии сетевого протокола.", 12, Muted));
        Resized += LayoutPage; LayoutPage(); back.GrabFocus();
        Modulate = new Color(1, 1, 1, 0); CreateTween().TweenProperty(this, "modulate:a", 1.0, .25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }
    private void LayoutPage() { float width = Math.Max(1, Math.Min(1024, Size.X - 24)); _scroll.Position = new Vector2((Size.X - width) / 2, 16); _scroll.Size = new Vector2(width, Math.Max(1, Size.Y - 32)); }
    public override void _UnhandledInput(InputEvent e) { if (e.IsActionPressed("ui_cancel")) { GetViewport()?.SetInputAsHandled(); Closed?.Invoke(); } }
}
