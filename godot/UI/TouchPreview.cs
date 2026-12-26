using System;
using System.Globalization;
using Godot;

namespace HockeyManagerSimulator.UI;

// The touch layout on an 844×390 rink (touchLayout.ts reference size): the real match control layer (ShootoutTouch)
// with the current settings, scaled into the box — what is shown is exactly what the match draws.
internal partial class TouchPreview : Control
{
    private readonly PreviewSettingsStore _settings;
    private readonly Action _changed;
    private bool _dragging;
    internal TouchPreview(PreviewSettingsStore settings, Action changed)
    {
        _settings = settings; _changed = changed; CustomMinimumSize = new Vector2(0, 200);
        SizeFlagsHorizontal = SizeFlags.ExpandFill; FocusMode = FocusModeEnum.All;
        TooltipText = "Перетащите кнопки или используйте стрелки";
    }
    private readonly ShootoutTouch _touch = new() { Name = "TouchLayer", MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(844, 390) };
    private string _synced = "";
    public override void _Ready() { AddChild(_touch); _touch.SetPassEnabled(true); _touch.SetSituation("carry", null, null, null, false, true, false, true); Sync(); }
    public override void _Process(double delta) => Sync();
    private void Sync()
    {
        string key = string.Join("|", _settings.Get("touchSize"), _settings.Get("touchAlpha"), _settings.Get("touchStick"), _settings.Get("touchShiftX"), _settings.Get("touchShiftY"), _settings.Get("touchLefty"), _settings.Get("touchSimple"), _settings.Get("touchSkill"), Size.X, Size.Y);
        if (key == _synced) return; _synced = key;
        _touch.ApplySettings(_settings, 390); _touch.SetLefty(Left); _touch.SetSimple(_settings.Get("touchSimple") == "true"); _touch.SetSkillEnabled(_settings.Get("touchSkill") == "true");
        _touch.Size = new Vector2(844, 390); _touch.Scale = Vector2.One * ScaleFactor; _touch.Position = Offset;
        QueueRedraw();
    }
    internal ShootoutTouch Layer => _touch;
    private float ScaleFactor => Math.Min(Size.X / 844f, Size.Y / 390f);
    private float K => float.Parse(_settings.Get("touchSize"), CultureInfo.InvariantCulture);
    private bool Left => _settings.Get("touchLefty") == "true";
    private int X => int.Parse(_settings.Get("touchShiftX"));
    private int Y => int.Parse(_settings.Get("touchShiftY"));
    private int MaxY => Math.Max(0, (int)Math.Floor(390 - 104 - (65 * K + Math.Max(180, 155 * K + 6) + 8)));
    private int DisplayY => Math.Min(Y, MaxY);
    private Vector2 Offset => new((Size.X - 844 * ScaleFactor) / 2, (Size.Y - 390 * ScaleFactor) / 2);
    private void Put(float x, float y)
    {
        int nx = Mathf.Clamp(Mathf.RoundToInt(x), 0, 160), ny = Mathf.Clamp(Mathf.RoundToInt(y), 0, Math.Min(140, MaxY));
        if (nx == X && ny == Y) return;
        _settings.SetMany(new System.Collections.Generic.Dictionary<string, string> { ["touchShiftX"] = nx.ToString(), ["touchShiftY"] = ny.ToString() });
        QueueRedraw(); _changed();
    }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton mouse && mouse.ButtonIndex == MouseButton.Left) { _dragging = mouse.Pressed; AcceptEvent(); }
        else if (e is InputEventScreenTouch touch) { _dragging = touch.Pressed; AcceptEvent(); }
        else if (_dragging && e is InputEventMouseMotion motion) { Move(motion.Relative); AcceptEvent(); }
        else if (_dragging && e is InputEventScreenDrag drag) { Move(drag.Relative); AcceptEvent(); }
        else if (e is InputEventKey key && key.Pressed && !key.Echo)
        {
            int step = key.ShiftPressed ? 20 : 6;
            if (key.Keycode == Key.Left) Put(X + (Left ? -step : step), Y);
            else if (key.Keycode == Key.Right) Put(X + (Left ? step : -step), Y);
            else if (key.Keycode == Key.Up) Put(X, Y + step);
            else if (key.Keycode == Key.Down) Put(X, Y - step);
            else return;
            AcceptEvent();
        }
    }
    private void Move(Vector2 delta) { if (ScaleFactor > 0) Put(X + delta.X / ScaleFactor * (Left ? 1 : -1), Y - delta.Y / ScaleFactor); }
    public override void _Draw()
    {
        float scale = ScaleFactor; var off = Offset;
        Vector2 P(float x, float y) => off + new Vector2(x, y) * scale;
        DrawRect(new Rect2(off, new Vector2(844,390) * scale), Color.FromHtml("#dfe9f1"));
        foreach (var (x, color) in new[] { (281f, "#8fd8f0"), (422f, "#e5323e"), (563f, "#8fd8f0") })
            DrawLine(P(x,117), P(x,273), Color.FromHtml(color), 3 * scale);
    }
}
