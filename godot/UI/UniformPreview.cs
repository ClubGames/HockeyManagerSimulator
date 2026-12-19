using Godot;

namespace HockeyManagerSimulator.UI;

// Same jersey silhouette and colours as UniformPicker's SVG. No game state is changed.
internal partial class UniformPreview : Control
{
    private LeagueCatalog.Uniform _kit;
    internal UniformPreview(LeagueCatalog.Uniform kit) { _kit = kit; CustomMinimumSize = new Vector2(100, 100); MouseFilter = MouseFilterEnum.Ignore; }
    internal void SetKit(LeagueCatalog.Uniform kit) { _kit = kit; QueueRedraw(); }
    public override void _Draw()
    {
        float scale = Mathf.Min(Size.X / 100f, Size.Y / 85f);
        var offset = new Vector2((Size.X - 100 * scale) / 2, (Size.Y - 85 * scale) / 2);
        Vector2 P(float x, float y) => offset + new Vector2(x, y) * scale;
        var points = new[] { P(28,8),P(40,3),P(45,9),P(50,11),P(55,9),P(60,3),P(72,8),P(94,28),P(80,42),P(72,34),P(72,79),P(28,79),P(28,34),P(20,42),P(6,28) };
        DrawColoredPolygon(points, Color.FromHtml(_kit.Jersey));
        for (int i = 0; i < points.Length; i++) DrawLine(points[i], points[(i + 1) % points.Length], Color.FromHtml(_kit.Trim2), 2 * scale, true);
        DrawLine(P(29,64), P(71,64), Color.FromHtml(_kit.Trim), 7 * scale);
        DrawLine(P(12,27), P(25,38), Color.FromHtml(_kit.Trim), 7 * scale);
        DrawLine(P(75,38), P(88,27), Color.FromHtml(_kit.Trim), 7 * scale);
        var font = ThemeDB.FallbackFont;
        int fontSize = Mathf.Max(1, Mathf.RoundToInt(23 * scale));
        var textSize = font.GetStringSize("17", fontSize: fontSize);
        var at = P(50,48) - new Vector2(textSize.X / 2, 0);
        DrawStringOutline(font, at, "17", fontSize: fontSize, size: Mathf.Max(1, Mathf.RoundToInt(scale)), modulate: Color.FromHtml(_kit.NumberStroke));
        DrawString(font, at, "17", fontSize: fontSize, modulate: Color.FromHtml(_kit.NumberFill));
    }
}
