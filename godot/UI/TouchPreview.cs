using System;
using System.Globalization;
using Godot;

namespace HockeyManagerSimulator.UI;

// Preview geometry follows src/components/touchLayout.ts at its 844×390 reference size.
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
        float opacity = _settings.Get("touchAlpha") == "faint" ? .45f : 1f;
        void Spot(string text, float x, float y, float size, bool shot = false)
        {
            float cx = Left ? 8 + x + size/2 : 844 - 8 - x - size/2;
            var center = P(cx, 390 - 8 - y - size/2);
            var color = shot ? new Color(.9f,.2f,.24f,.65f * opacity) : new Color(.04f,.1f,.16f,.52f * opacity);
            DrawCircle(center, size / 2 * scale, color);
            var font = ThemeDB.FallbackFont; int fs = Mathf.Max(5, Mathf.RoundToInt(13 * scale));
            float tw = font.GetStringSize(text, fontSize: fs).X;
            DrawString(font, center + new Vector2(-tw / 2, fs * .35f), text, fontSize: fs, modulate: Colors.White);
        }
        Spot("стик", 844-28-112, 24, 112);
        if (_settings.Get("touchSkill") == "true")
        {
            float zoneStart = Left ? 8 + 250 * K + X : 844 * .44f;
            float zoneEnd = Left ? 844 * .56f : 844 - 8 - 250 * K - X;
            if (zoneEnd > zoneStart) DrawRect(new Rect2(P(zoneStart, 62), new Vector2((zoneEnd - zoneStart) * scale, 320 * scale)), new Color(.56f,.85f,.94f,.14f));
        }
        float fx = 232 * K + X, fy = 10 * K + DisplayY, fw = 136 * K, fh = 64 * K;
        float faceX = Left ? 8 + fx : 844 - 8 - fx - fw;
        DrawRect(new Rect2(P(faceX, 390 - 8 - fy - fh), new Vector2(fw * scale, fh * scale)), new Color(.2f,.55f,.7f,.35f * opacity));
        void Arc(string text, float angle, float radius, float size)
        {
            float x = Math.Max(2, 40 * K - Mathf.Cos(angle) * radius - size * K / 2) + X;
            float y = 40 * K + Mathf.Sin(angle) * radius - size * K / 2 + DisplayY;
            Spot(text, x, y, size * K);
        }
        Spot("Бросок", X, DisplayY, 80 * K, true);
        Arc("Пас", Mathf.Pi, 100 * K, 64); Arc("Финт", Mathf.Pi * .75f, 100 * K, 54); Arc("Рывок", Mathf.Pi * .5f, 100 * K, 54);
        string[] outer = { "Смена", "Верхом", "Прикрыть", "У борта", "Конёк", "Ускор." };
        for (int i = 0; i < outer.Length; i++) Arc(outer[i], Mathf.Pi - Mathf.Pi * .5f * i / (outer.Length - 1), Math.Max(180, 155 * K + 6), 50);
    }
}
