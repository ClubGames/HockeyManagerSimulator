using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The 2D ice of the original RinkView (RinkSvg) for every Godot rink: the live match and
/// shootout, coach playback and goal replays. Same viewBox (100 × 50 for 60 × 30 m), markings,
/// colours, kits, numbers and puck height cue. Coordinates are rink percent on both axes.
/// </summary>
internal static class RinkPainter
{
    /// <summary>The colours of resolveUniform used on the top view.</summary>
    internal readonly record struct Kit(Color Jersey, Color Trim, Color NumberFill, Color NumberStroke);
    internal static readonly Kit DefaultHome = new(Color.FromHtml("#1f4e8c"), Color.FromHtml("#f4f7fb"), Color.FromHtml("#ffffff"), Color.FromHtml("#0b1d33"));
    internal static readonly Kit DefaultAway = new(Color.FromHtml("#f4f7fb"), Color.FromHtml("#c8323f"), Color.FromHtml("#c8323f"), Color.FromHtml("#ffffff"));

    private const double U = 100 / RinkGeometry.Length;
    private static readonly Color Ice = Color.FromHtml("#e5f0f4"), IceEdge = Color.FromHtml("#d3e5ec"), Boards = Color.FromHtml("#95b1c3"), Red = Color.FromHtml("#db5066"),
        Blue = Color.FromHtml("#4076b7"), Circle = Color.FromHtml("#dc6070"), Crease = Color.FromHtml("#6db9df66"), Net = Color.FromHtml("#beced9"), NetFrame = Color.FromHtml("#ce3d51"),
        Shadow = Color.FromHtml("#233a4b30"), Carrier = Color.FromHtml("#2ee6ff"), Control = Color.FromHtml("#ffd23f"), Fall = Color.FromHtml("#e5323e");
    private static Font? font;
    private static Font Bold => font ??= GD.Load<Font>("res://assets/reference/fonts/oswald-cyrillic-500-normal.woff2") ?? ThemeDB.FallbackFont;

    internal static Kit KitFrom(JsonNode? node, int side)
    {
        var fallback = side == 0 ? DefaultHome : DefaultAway;
        if (node is not JsonObject k) return fallback;
        Color C(string key, Color d) => k[key] is JsonValue v && v.TryGetValue<string>(out var s) && Color.HtmlIsValid(s) ? Color.FromHtml(s) : d;
        return new Kit(C("jersey", fallback.Jersey), C("trim", fallback.Trim), C("numberFill", fallback.NumberFill), C("numberStroke", fallback.NumberStroke));
    }
    /// <summary>Kits from a played-match metadata (kits[2]), otherwise from the clubs' primary/secondary colours.</summary>
    internal static Kit[] KitsFrom(JsonObject? metadata)
    {
        if (metadata?["kits"] is JsonArray kits && kits.Count == 2) return new[] { KitFrom(kits[0], 0), KitFrom(kits[1], 1) };
        return new[] { ClubKit(metadata?["home"], 0), ClubKit(metadata?["away"], 1) };
    }
    internal static Kit ClubKit(JsonNode? team, int side) =>
        ClubKit(team?["primaryColor"] is JsonValue p && p.TryGetValue<string>(out var a) ? a : null, team?["secondaryColor"] is JsonValue q && q.TryGetValue<string>(out var b) ? b : null, side);
    internal static Kit ClubKit(string? primary, string? secondary, int side)
    {
        var d = side == 0 ? DefaultHome : DefaultAway;
        if (primary == null || !Color.HtmlIsValid(primary)) return d;
        var main = Color.FromHtml(primary); var second = secondary != null && Color.HtmlIsValid(secondary) ? Color.FromHtml(secondary) : Colors.White;
        // Home wears the club colour, away the white kit trimmed with it (defaultUniform).
        return side == 0 ? new Kit(main, second, Readable(main), main.Darkened(.55f)) : new Kit(Color.FromHtml("#f4f7fb"), main, main, Colors.White);
    }
    private static Color Readable(Color c) => c.Luminance > .55f ? Color.FromHtml("#0b1d33") : Colors.White;

    /// <summary>The ice rectangle (2:1) centred in a control.</summary>
    internal static Rect2 Fit(Vector2 size, float margin = 2)
    {
        float w = Math.Max(0, Math.Min(size.X - margin * 2, (size.Y - margin * 2) * 2)), h = w / 2;
        return new Rect2((size.X - w) / 2, (size.Y - h) / 2, w, h);
    }
    /// <summary>Rink percent → pixels.</summary>
    internal static Vector2 At(Rect2 r, double x, double y) => r.Position + new Vector2((float)(x / 100 * r.Size.X), (float)(y / 100 * r.Size.Y));
    // viewBox units (0–100 × 0–50) → pixels
    private static Vector2 V(Rect2 r, double x, double y) => r.Position + new Vector2((float)(x / 100 * r.Size.X), (float)(y / 50 * r.Size.Y));
    private static float S(Rect2 r, double units) => (float)(units / 100 * r.Size.X);

    private static Vector2[] RoundedRect(Rect2 r, double inset, double radius, int arc = 10)
    {
        var points = new List<Vector2>();
        double x0 = inset, y0 = inset, x1 = 100 - inset, y1 = 50 - inset;
        void Corner(double cx, double cy, double from)
        {
            for (int i = 0; i <= arc; i++) { double a = from + i * Math.PI / 2 / arc; points.Add(V(r, cx + Math.Cos(a) * radius, cy + Math.Sin(a) * radius)); }
        }
        Corner(x1 - radius, y0 + radius, -Math.PI / 2); Corner(x1 - radius, y1 - radius, 0); Corner(x0 + radius, y1 - radius, Math.PI / 2); Corner(x0 + radius, y0 + radius, Math.PI);
        return points.ToArray();
    }
    // Vertical extent of the rounded ice at viewBox x (the SVG clips the lines to it).
    private static (double, double) Span(double x)
    {
        const double inset = .7; double radius = RinkGeometry.Corner * U, dx = Math.Max(0, Math.Max(inset + radius - x, x - (100 - inset - radius)));
        double off = dx > 0 ? radius - Math.Sqrt(Math.Max(0, radius * radius - dx * dx)) : 0;
        return (inset + off, 50 - inset - off);
    }

    /// <summary>Ice, boards and the IIHF markings of RinkMarkings.</summary>
    internal static void Markings(CanvasItem c, Rect2 r, string? centre = null)
    {
        if (r.Size.X < 4) return;
        float px = Math.Max(1, S(r, .2));
        double radius = RinkGeometry.Corner * U;
        // Boards: a dark outer frame, then the ice with a faint edge sheen.
        c.DrawColoredPolygon(RoundedRect(r, -.6, radius + 1.3), Color.FromHtml("#0e2236"));
        c.DrawColoredPolygon(RoundedRect(r, .7, radius), Ice);
        c.DrawPolyline(Close(RoundedRect(r, 1.6, radius - .9)), IceEdge, Math.Max(1, S(r, 1.4)), true);
        c.DrawPolyline(Close(RoundedRect(r, .7, radius)), Boards, Math.Max(1.5f, S(r, 1.2)), true);
        double[] goal = { RinkGeometry.GoalLine * U, 100 - RinkGeometry.GoalLine * U }, blue = { RinkGeometry.BlueLine * U, 100 - RinkGeometry.BlueLine * U };
        foreach (double x in goal) { var (a, b) = Span(x); c.DrawLine(V(r, x, a), V(r, x, b), Red, Math.Max(1, S(r, RinkGeometry.LineWidth * U * 2))); }
        foreach (double x in blue) { var (a, b) = Span(x); c.DrawLine(V(r, x, a), V(r, x, b), Blue, Math.Max(1.5f, S(r, RinkGeometry.BlueWidth * U))); }
        { var (a, b) = Span(50); for (double y = a; y < b; y += 1.9) c.DrawLine(V(r, 50, y), V(r, 50, Math.Min(b, y + 1.4)), Red, Math.Max(1.5f, S(r, RinkGeometry.RedWidth * U))); }
        double circleR = RinkGeometry.CircleRadius * U, dotR = RinkGeometry.DotRadius * U;
        c.DrawArc(V(r, 50, 25), S(r, circleR), 0, Mathf.Tau, 48, Blue, px, true);
        c.DrawCircle(V(r, 50, 25), Math.Max(1.5f, S(r, dotR * .5)), Blue);
        foreach (var d in RinkGeometry.EndSpots())
        {
            double x = d.X * U, y = d.Y * U;
            c.DrawArc(V(r, x, y), S(r, circleR), 0, Mathf.Tau, 48, Circle, px, true);
            c.DrawCircle(V(r, x, y), Math.Max(1.5f, S(r, dotR)), Circle);
            foreach (int sy in new[] { -1, 1 }) foreach (int sx in new[] { -1, 1 })
                    c.DrawLine(V(r, x + sx * .95, y + sy * (circleR - .1)), V(r, x + sx * .95, y + sy * (circleR + 1)), Circle, px);
            foreach (int sx in new[] { -1, 1 }) foreach (double sy in new[] { -.5, .5 })
                    c.DrawLine(V(r, x + sx * 1.1, y + sy), V(r, x + sx * 2.1, y + sy), Circle, px);
        }
        foreach (var d in RinkGeometry.NeutralSpots()) c.DrawCircle(V(r, d.X * U, d.Y * U), Math.Max(1.5f, S(r, dotR)), Circle);
        double creaseR = RinkGeometry.Crease * U, netW = RinkGeometry.GoalWidth * U, netD = RinkGeometry.GoalDepth * U;
        for (int i = 0; i < 2; i++)
        {
            double x = goal[i]; int s = i == 0 ? 1 : -1;
            foreach (int sy in new[] { -1, 1 })
                c.DrawLine(V(r, x, 25 + sy * RinkGeometry.TrapezoidAtGoalLine * U), V(r, s > 0 ? .7 : 99.3, 25 + sy * RinkGeometry.TrapezoidAtBoards * U), Red, Math.Max(1, S(r, RinkGeometry.LineWidth * U * 2)));
            var crease = new List<Vector2>();
            for (int k = 0; k <= 16; k++) { double a = -Math.PI / 2 + k * Math.PI / 16; crease.Add(V(r, x + s * Math.Cos(a) * creaseR, 25 + Math.Sin(a) * creaseR)); }
            c.DrawColoredPolygon(crease.ToArray(), Crease);
            crease.Add(crease[0]); c.DrawPolyline(crease.ToArray(), Red, Math.Max(1, S(r, .12)));
            var net = new Rect2(V(r, s > 0 ? x - netD : x, 25 - netW / 2), new Vector2(S(r, netD), S(r, netW)));
            c.DrawRect(net, Net); c.DrawRect(net, NetFrame, false, Math.Max(1, S(r, .3)));
        }
        if (!string.IsNullOrEmpty(centre) && S(r, 2) >= 8)
            c.DrawString(Bold, V(r, 0, 26.6), centre, HorizontalAlignment.Center, r.Size.X, (int)S(r, 2), Color.FromHtml("#7c9cac"));
    }
    private static Vector2[] Close(Vector2[] p) { var a = new Vector2[p.Length + 1]; p.CopyTo(a, 0); a[^1] = p[0]; return a; }

    /// <summary>Modern translucent dark-ice tactical radar rink for the 3D overlay minimap.</summary>
    internal static void MarkingsDark(CanvasItem c, Rect2 r)
    {
        if (r.Size.X < 4) return;
        double radius = RinkGeometry.Corner * U;
        var ice = Color.FromHtml("#0c1c30");
        var rim = new Color(.55f, .78f, .96f, .32f);
        var red = new Color(.94f, .30f, .38f, .52f);
        var blue = new Color(.28f, .64f, .98f, .58f);
        var crease = new Color(.28f, .64f, .98f, .24f);
        c.DrawColoredPolygon(RoundedRect(r, .6, radius), new Color(ice, .88f));
        c.DrawPolyline(Close(RoundedRect(r, .6, radius)), rim, Math.Max(1.2f, S(r, .7)), true);
        double[] goal = { RinkGeometry.GoalLine * U, 100 - RinkGeometry.GoalLine * U }, blueL = { RinkGeometry.BlueLine * U, 100 - RinkGeometry.BlueLine * U };
        foreach (double x in goal) { var (a, b) = Span(x); c.DrawLine(V(r, x, a), V(r, x, b), red, 1f); }
        foreach (double x in blueL) { var (a, b) = Span(x); c.DrawLine(V(r, x, a), V(r, x, b), blue, 1.4f); }
        { var (a, b) = Span(50); for (double y = a; y < b; y += 2.6) c.DrawLine(V(r, 50, y), V(r, 50, Math.Min(b, y + 1.5)), red, 1.1f); }
        double circleR = RinkGeometry.CircleRadius * U, dotR = RinkGeometry.DotRadius * U;
        c.DrawArc(V(r, 50, 25), S(r, circleR), 0, Mathf.Tau, 24, blue, 1f, true);
        foreach (var d in RinkGeometry.EndSpots())
        {
            double x = d.X * U, y = d.Y * U;
            c.DrawArc(V(r, x, y), S(r, circleR), 0, Mathf.Tau, 24, red, 1f, true);
            c.DrawCircle(V(r, x, y), Math.Max(1.1f, S(r, dotR * .8)), red);
        }
        double creaseR = RinkGeometry.Crease * U, netW = RinkGeometry.GoalWidth * U, netD = RinkGeometry.GoalDepth * U;
        for (int i = 0; i < 2; i++)
        {
            double x = goal[i]; int s = i == 0 ? 1 : -1;
            var pts = new List<Vector2>();
            for (int k = 0; k <= 12; k++) { double a = -Math.PI / 2 + k * Math.PI / 12; pts.Add(V(r, x + s * Math.Cos(a) * creaseR, 25 + Math.Sin(a) * creaseR)); }
            c.DrawColoredPolygon(pts.ToArray(), crease);
            pts.Add(pts[0]); c.DrawPolyline(pts.ToArray(), red, 1f);
            var net = new Rect2(V(r, s > 0 ? x - netD : x, 25 - netW / 2), new Vector2(S(r, netD), S(r, netW)));
            c.DrawRect(net, new Color(1, 1, 1, .20f)); c.DrawRect(net, new Color(1, 1, 1, .75f), false, 1f);
        }
    }

    /// <summary>Compact player marker for the corner minimap: crisp, small, fast, and readable even in crowded board battles.</summary>
    internal static void SkaterCompact(CanvasItem c, Rect2 r, double x, double y, Kit kit, int side, bool goalie, bool carrier = false, bool control = false, double fall = 0)
    {
        var at = At(r, x, y);
        float body = Math.Clamp(S(r, 1.35), 2.4f, 4.0f);
        if (carrier && !goalie)
        {
            c.DrawCircle(at, body + 2.3f, new Color(Carrier, .26f));
            c.DrawArc(at, body + 2.3f, 0, Mathf.Tau, 16, Carrier, 1.3f, true);
        }
        if (control)
        {
            c.DrawCircle(at, body + 1.8f, new Color(Control, .24f));
            c.DrawArc(at, body + 1.8f, 0, Mathf.Tau, 16, Control, 1.3f, true);
        }
        if (goalie)
        {
            var box = new Rect2(at - new Vector2(body * 1.15f, body * .85f), new Vector2(body * 2.3f, body * 1.7f));
            c.DrawRect(box, kit.Jersey); c.DrawRect(box, kit.Trim, false, 1f);
        }
        else
        {
            c.DrawCircle(at, body, kit.Jersey);
            c.DrawArc(at, body, 0, Mathf.Tau, 14, side == 1 ? kit.Trim : new Color(kit.Trim, .85f), 1.1f, true);
        }
        if (fall > .35)
        {
            float f = body * .9f; var col = new Color(Fall, (float)Math.Min(1, fall));
            c.DrawLine(at + new Vector2(-f, -f), at + new Vector2(f, f), col, 1.1f);
            c.DrawLine(at + new Vector2(f, -f), at + new Vector2(-f, f), col, 1.1f);
        }
    }
    /// <summary>Compact puck marker for the corner minimap: high contrast so it always stands out inside a scrum.</summary>
    internal static void PuckCompact(CanvasItem c, Rect2 r, double x, double y)
    {
        var at = At(r, x, y);
        c.DrawCircle(at, 3.2f, new Color(0, 0, 0, .55f));
        c.DrawCircle(at, 2.3f, Colors.White);
        c.DrawCircle(at, 1.5f, Color.FromHtml("#0a1321"));
    }
    /// <summary>One player as RinkSvg draws him: shadow, carrier/control rings, fall cross, kit body and number.</summary>
    internal static void Skater(CanvasItem c, Rect2 r, double x, double y, Kit kit, int side, bool goalie, string? number = null, bool carrier = false, bool control = false,
        double fall = 0, Vector2? heading = null, Color? highlight = null)
    {
        var at = At(r, x, y); float one = S(r, 1), minBody = 4.5f;
        float body = Math.Max(minBody, S(r, 1.3)), k = body / Math.Max(.001f, S(r, 1.3));
        c.DrawSetTransform(at + new Vector2(0, S(r, .5) * k), 0, new Vector2(1, .6f));
        c.DrawCircle(Vector2.Zero, S(r, 1.65) * k, Shadow);
        c.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        if (highlight is Color h) { c.DrawCircle(at, S(r, 3.4) * k, new Color(h, .18f)); c.DrawArc(at, S(r, 3.4) * k, 0, Mathf.Tau, 32, h, Math.Max(1.5f, S(r, .45) * k), true); }
        if (carrier && !goalie)
        {
            c.DrawCircle(at, S(r, 3.1) * k, Color.FromHtml("#2ee6ff2e"));
            c.DrawArc(at, S(r, 3.1) * k, 0, Mathf.Tau, 36, Carrier, Math.Max(1.5f, S(r, .55) * k), true);
        }
        if (control)
        {
            c.DrawCircle(at, S(r, 2.5) * k, Color.FromHtml("#ffd23f33"));
            c.DrawArc(at, S(r, 2.5) * k, 0, Mathf.Tau, 32, Control, Math.Max(1.5f, S(r, .45) * k), true);
            float t = S(r, 1) * k; c.DrawColoredPolygon(new[] { at + new Vector2(-t, -4.2f * t), at + new Vector2(t, -4.2f * t), at + new Vector2(0, -2.9f * t) }, Control);
        }
        if (heading is Vector2 d && d.LengthSquared() > .01f && !goalie)
        {
            var dir = d.Normalized(); var hand = new Vector2(-dir.Y, dir.X);
            c.DrawLine(at + dir * body * .6f + hand * body * .5f, at + dir * body * 2.1f + hand * body * .25f, Color.FromHtml("#3a2a1c"), Math.Max(1.2f, one * .28f * k));
        }
        if (goalie)
        {
            var box = new Rect2(at - new Vector2(1.4f, 1f) * S(r, 1) * k, new Vector2(2.8f, 2f) * S(r, 1) * k);
            c.DrawRect(box, kit.Jersey); c.DrawRect(box, kit.Trim, false, Math.Max(1.2f, S(r, .35) * k));
        }
        else
        {
            c.DrawCircle(at, body, kit.Jersey);
            c.DrawArc(at, body, 0, Mathf.Tau, 28, kit.Trim, Math.Max(1.2f, S(r, side == 1 ? .5 : .35) * k), true);
        }
        if (fall > .3) { float f = S(r, 1.6) * k; var col = new Color(Fall, (float)Math.Min(1, fall)); c.DrawLine(at + new Vector2(-f, -f), at + new Vector2(f, f), col, Math.Max(1.5f, S(r, .3) * k)); c.DrawLine(at + new Vector2(f, -f), at + new Vector2(-f, f), col, Math.Max(1.5f, S(r, .3) * k)); }
        int size = (int)Math.Round(S(r, 1.2) * k);
        if (!string.IsNullOrEmpty(number) && size >= 7)
        {
            var pos = at + new Vector2(-body * 2, size * .36f);
            c.DrawStringOutline(Bold, pos, number, HorizontalAlignment.Center, body * 4, size, Math.Max(2, size / 5), kit.NumberStroke);
            c.DrawString(Bold, pos, number, HorizontalAlignment.Center, body * 4, size, kit.NumberFill);
        }
    }
    /// <summary>An official: white with stripes; the referee wears the orange armband.</summary>
    internal static void Official(CanvasItem c, Rect2 r, double x, double y, bool referee = true)
    {
        var at = At(r, x, y); float k = Math.Max(1, 4 / Math.Max(.001f, S(r, 1))), rad = S(r, 1) * k;
        c.DrawCircle(at, rad, Color.FromHtml("#f4f6f8"));
        c.DrawArc(at, rad, 0, Mathf.Tau, 20, referee ? Color.FromHtml("#ff6a1a") : Color.FromHtml("#202a34"), Math.Max(1.2f, S(r, .32) * k), true);
        foreach (float sx in new[] { -.5f, 0, .5f }) c.DrawLine(at + new Vector2(sx * rad, -.8f * rad), at + new Vector2(sx * rad, .8f * rad), Color.FromHtml("#202a34"), Math.Max(1, S(r, .22) * k));
    }
    /// <summary>The puck: a ground ring where it is, the disc lifted by its height (y − h·1.5).</summary>
    internal static void Puck(CanvasItem c, Rect2 r, double x, double y, double h = 0)
    {
        var ground = At(r, x, y); float k = Math.Max(1, 2.4f / Math.Max(.001f, S(r, .5)));
        c.DrawArc(ground, S(r, 1.2) * k, 0, Mathf.Tau, 24, new Color(Color.FromHtml("#e68c22"), .7f), Math.Max(1, S(r, .25) * k), true);
        var lifted = V(r, x, y / 2 - Math.Max(0, h) * 1.5);
        if (h > .05) c.DrawLine(ground, lifted, new Color(0, 0, 0, .18f), 1);
        c.DrawCircle(lifted, S(r, .5) * k + 1, Colors.White); c.DrawCircle(lifted, S(r, .5) * k, Color.FromHtml("#0a1321"));
    }
    /// <summary>The shot aim on the net (rink percent).</summary>
    internal static void Aim(CanvasItem c, Rect2 r, Vector2 target, double charge)
    {
        var at = At(r, target.X, target.Y); var col = charge > .6 ? Color.FromHtml("#ff3b30") : Color.FromHtml("#ffd23f"); float k = Math.Max(1, 3 / Math.Max(.001f, S(r, .8)));
        c.DrawArc(at, S(r, .8 + charge * .5) * k, 0, Mathf.Tau, 24, col, Math.Max(1.5f, S(r, .3) * k), true); c.DrawCircle(at, Math.Max(1.5f, S(r, .22) * k), col);
    }
}

/// <summary>A small jersey disc in a club kit (scoreboards and legends).</summary>
internal partial class KitSwatch : Control
{
    private RinkPainter.Kit kit; private readonly int side;
    internal KitSwatch(RinkPainter.Kit kit, int side) { this.kit = kit; this.side = side; CustomMinimumSize = new Vector2(22, 22); MouseFilter = MouseFilterEnum.Ignore; SizeFlagsVertical = SizeFlags.ShrinkCenter; }
    internal void SetKit(RinkPainter.Kit value) { kit = value; QueueRedraw(); }
    public override void _Draw()
    {
        var c = Size / 2; float r = Math.Min(Size.X, Size.Y) / 2 - 2;
        DrawCircle(c + new Vector2(0, 1.5f), r, new Color(0, 0, 0, .35f));
        DrawCircle(c, r, kit.Jersey); DrawArc(c, r, 0, Mathf.Tau, 28, kit.Trim, side == 1 ? 3 : 2, true);
    }
}
