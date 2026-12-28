using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The bowl round the rink, ported from replayArena.ts (buildArena): the floor ring, glass stanchions and the end
/// netting, the stands (a dark wall with the scrolling LED ribbon, the lower crowd tier, VIP boxes, the upper tier,
/// the back wall), the roof with two lighting rigs and glowing lamps, advertising on the boards and the scoreboard
/// cube over centre ice that steps aside when it would hide the play. Every ring is one swept mesh around the rounded
/// rink outline, like the original; the crowd is painted in the home club's colours.
/// </summary>
internal partial class Arena3D : Node3D
{
    /// <summary>The club look the arena is dressed in (metadata home / away).</summary>
    internal readonly record struct Club(string Name, string Short, Color Primary, Color Secondary);
    internal static readonly Club DefaultHome = new("Хозяева", "ХОЗ", Color.FromHtml("#1f4e8c"), Color.FromHtml("#f4f7fb"));
    internal static readonly Club DefaultAway = new("Гости", "ГОС", Color.FromHtml("#c8323f"), Color.FromHtml("#f4f7fb"));
    internal const string League = "ХЛ";

    private const float HalfL = (float)RinkGeometry.Length / 2, HalfW = (float)RinkGeometry.Width / 2, CornerR = (float)RinkGeometry.Corner;
    private StandardMaterial3D? _ribbon, _led;
    private readonly List<Node3D> _scoreboard = new();
    // the roof and the lighting rigs face down only in the original: from the cameras above them they are not drawn
    private readonly List<Node3D> _roof = new(), _rigs = new();
    // Dynamic near-wall cutaway lists so low/broadcast cameras always see the puck & battles along the near boards.
    private readonly List<Node3D> _wallNear = new(), _wallFar = new(), _wallLeft = new(), _wallRight = new();
    private bool _cutNear, _cutFar, _cutLeft, _cutRight;
    internal event Action<bool, bool, bool, bool>? WallCutawayChanged;
    private MeshInstance3D Rig(MeshInstance3D m) { _rigs.Add(m); return m; }
    private static readonly Aabb BoardBox = new(new Vector3(-3.35f, 12.2f, -2.35f), new Vector3(6.7f, 10.1f, 4.7f));
    internal int BoardAdCount { get; private set; }
    internal int CrowdTiers { get; private set; }
    internal bool ScoreboardShown => _scoreboard.Count > 0 && _scoreboard[0].Visible;
    /// <summary>When true, renders the completely new open-air Winter Classic outdoor rink (snow, pines, sky, floodlights, string lights).</summary>
    internal bool Outdoor { get; set; }

    internal static Club ClubFrom(JsonNode? team, Club fallback)
    {
        if (team is not JsonObject t) return fallback;
        static string S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";
        static Color C(string s, Color f) => s.Length > 0 && Color.HtmlIsValid(s) ? Color.FromHtml(s) : f;
        string name = S(t["name"]), shortName = S(t["short"]);
        return new Club(name.Length > 0 ? name : fallback.Name, shortName.Length > 0 ? shortName : name.Length > 0 ? name : fallback.Short,
            C(S(t["primaryColor"]), fallback.Primary), C(S(t["secondaryColor"]), fallback.Secondary));
    }

    /// <summary>(Re)builds everything for these two clubs.</summary>
    internal void Dress(Club home, Club away)
    {
        foreach (var child in GetChildren()) { RemoveChild(child); child.QueueFree(); }
        _scoreHome.Clear(); _scoreAway.Clear(); _clock.Clear();
        _scoreboard.Clear(); _roof.Clear(); _rigs.Clear();
        _wallNear.Clear(); _wallFar.Clear(); _wallLeft.Clear(); _wallRight.Clear();
        _cutNear = _cutFar = _cutLeft = _cutRight = false;
        _ribbon = _led = null; BoardAdCount = 0; CrowdTiers = 0;
        if (Outdoor) BuildOutdoor(home, away);
        else Build(home, away);
    }

    /* ---------------- geometry ---------------- */

    private readonly record struct Ring(float X, float Z, float Nx, float Nz, float U);

    /// <summary>Points round the rounded rink outline pushed out by <paramref name="offset"/> (replayArena outline()).</summary>
    private static List<Ring> Outline(float offset, int seg = 14)
    {
        var pts = new List<Ring>(); float cx = HalfL - CornerR, cz = HalfW - CornerR, r = CornerR + offset;
        foreach (var (x0, z0, a0) in new[] { (cx, cz, 0f), (-cx, cz, Mathf.Pi / 2), (-cx, -cz, Mathf.Pi), (cx, -cz, Mathf.Pi * 1.5f) })
            for (int i = 0; i <= seg; i++)
            {
                float a = a0 + i / (float)seg * Mathf.Pi / 2, nx = Mathf.Cos(a), nz = Mathf.Sin(a);
                pts.Add(new Ring(x0 + nx * r, z0 + nz * r, nx, nz, 0));
            }
        pts.Add(pts[0]);
        for (int i = 1; i < pts.Count; i++) pts[i] = pts[i] with { U = pts[i - 1].U + new Vector2(pts[i].X - pts[i - 1].X, pts[i].Z - pts[i - 1].Z).Length() };
        return pts;
    }

    /// <summary>A profile point: offset from the boards, height (may depend on where round the rink), texture v.</summary>
    private readonly record struct P(float O, Func<float, float, float> Y, float V)
    {
        internal P(float o, float y, float v) : this(o, (_, _) => y, v) { }
    }

    /// <summary>Sweeps profile segments round the rink into one mesh; u = metres along the outline / uMetres.</summary>
    private static ArrayMesh Sweep(IEnumerable<(P A, P B)> segments, float uMetres, int seg = 14) => SweepFiltered(segments, uMetres, seg, null);
    private static ArrayMesh SweepFiltered(IEnumerable<(P A, P B)> segments, float uMetres, int seg, Func<float, float, bool>? acceptMid)
    {
        var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var index = new List<int>();
        foreach (var (a, b) in segments)
        {
            var ra = Outline(a.O, seg); var rb = Outline(b.O, seg); int start = verts.Count;
            for (int i = 0; i < ra.Count; i++)
            {
                var p = ra[i]; var q = rb[i]; float ya = a.Y(p.X, p.Z), yb = b.Y(q.X, q.Z);
                float dO = b.O - a.O, dY = yb - ya, len = Mathf.Max(1e-5f, Mathf.Sqrt(dO * dO + dY * dY)), no = -dY / len, ny = dO / len;
                var n = new Vector3(p.Nx * no, ny, p.Nz * no);
                verts.Add(new Vector3(p.X, ya, p.Z)); verts.Add(new Vector3(q.X, yb, q.Z)); normals.Add(n); normals.Add(n);
                uvs.Add(new Vector2(p.U / uMetres, a.V)); uvs.Add(new Vector2(p.U / uMetres, b.V));
                if (i > 0)
                {
                    if (acceptMid != null)
                    {
                        float mx = (ra[i - 1].X + p.X) * 0.5f, mz = (ra[i - 1].Z + p.Z) * 0.5f;
                        if (!acceptMid(mx, mz)) continue;
                    }
                    int k = start + i * 2; index.AddRange(new[] { k - 2, k - 1, k, k - 1, k + 1, k });
                }
            }
        }
        var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = verts.ToArray(); arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray(); arrays[(int)Mesh.ArrayType.Index] = index.ToArray();
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays); return mesh;
    }

    private static StandardMaterial3D Mat(Color c, Texture2D? tex = null, bool unshaded = false, float roughness = .85f, bool transparent = false) => new()
    {
        AlbedoColor = c, AlbedoTexture = tex, Roughness = roughness, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        ShadingMode = unshaded ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
        Transparency = transparent || c.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
        TextureFilter = OS.HasFeature("mobile") ? BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps : BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic, TextureRepeat = true,
    };
    private MeshInstance3D Add(Mesh mesh, Material mat, string name = "")
    {
        var m = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        if (name.Length > 0) m.Name = name;
        AddChild(m); return m;
    }

    private static MeshInstance3D BoxPart(Node3D parent, Vector3 size, Vector3 pos, Material mat, Vector3 rot = default, string name = "")
    {
        var m = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat, Position = pos, Rotation = rot, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        if (name.Length > 0) m.Name = name;
        parent.AddChild(m); return m;
    }

    /// <summary>A framed double- or single-sided sign board with crisp club-coloured trim and centered Label3D.</summary>
    private static Node3D SignBoard(Node3D parent, string text, Vector3 pos, float rotY, Vector2 size, Color bg, Color accent, Color fg, int fontSize = 36, bool doubleSided = true)
    {
        var root = new Node3D { Position = pos, Rotation = new Vector3(0, rotY, 0) };
        parent.AddChild(root);
        var bgMat = Mat(bg, unshaded: true, roughness: .75f);
        var acMat = Mat(accent, unshaded: true, roughness: .6f);
        BoxPart(root, new Vector3(size.X, size.Y, .09f), Vector3.Zero, bgMat);
        BoxPart(root, new Vector3(size.X + .06f, .07f, .11f), new Vector3(0, size.Y * .5f, 0), acMat);
        BoxPart(root, new Vector3(size.X + .06f, .07f, .11f), new Vector3(0, -size.Y * .5f, 0), acMat);
        float maxW = size.X * .90f;
        float px = .012f;
        float est = text.Length * fontSize * .58f * px;
        if (est > maxW && est > 1e-4f) px *= maxW / est;
        void Face(float zSign, float ry) => root.AddChild(new Label3D
        {
            Text = text, Font = UiTheme.Bold, FontSize = fontSize, PixelSize = px,
            Modulate = fg, OutlineSize = 0, Shaded = false, DoubleSided = false,
            Position = new Vector3(0, 0, zSign * .055f), Rotation = new Vector3(0, ry, 0),
        });
        Face(1, 0);
        if (doubleSided) Face(-1, Mathf.Pi);
        return root;
    }

    /* ---------------- painted textures (canvas painting of the original into a byte buffer) ---------------- */

    internal sealed class Canvas
    {
        internal readonly int W, H; private readonly byte[] _px;
        internal Canvas(int w, int h, Color fill) { W = w; H = h; _px = new byte[w * h * 4]; Rect(0, 0, w, h, fill); }
        internal void Rect(float x, float y, float w, float h, Color c)
        {
            int x0 = Math.Max(0, (int)MathF.Round(x)), y0 = Math.Max(0, (int)MathF.Round(y)), x1 = Math.Min(W, (int)MathF.Round(x + w)), y1 = Math.Min(H, (int)MathF.Round(y + h));
            if (x1 <= x0 && w > 0 && x0 < W) x1 = x0 + 1; if (y1 <= y0 && h > 0 && y0 < H) y1 = y0 + 1;
            byte r = (byte)MathF.Round(Math.Clamp(c.R, 0, 1) * 255), g = (byte)MathF.Round(Math.Clamp(c.G, 0, 1) * 255), b = (byte)MathF.Round(Math.Clamp(c.B, 0, 1) * 255); float a = c.A;
            for (int yy = y0; yy < y1; yy++)
                for (int xx = x0; xx < x1; xx++)
                {
                    int i = (yy * W + xx) * 4;
                    if (a >= .999f) { _px[i] = r; _px[i + 1] = g; _px[i + 2] = b; _px[i + 3] = 255; }
                    else
                    {
                        _px[i] = (byte)(_px[i] + (r - _px[i]) * a); _px[i + 1] = (byte)(_px[i + 1] + (g - _px[i + 1]) * a);
                        _px[i + 2] = (byte)(_px[i + 2] + (b - _px[i + 2]) * a); _px[i + 3] = (byte)Math.Min(255, _px[i + 3] + 255 * a);
                    }
                }
        }
        /// <summary>A vertical gradient (top → bottom) over a rectangle.</summary>
        internal void VGradient(float x, float y, float w, float h, Color top, Color bottom)
        {
            int rows = Math.Max(1, (int)MathF.Round(h));
            for (int k = 0; k < rows; k++) Rect(x, y + k, w, 1, top.Lerp(bottom, rows == 1 ? 0 : k / (float)(rows - 1)));
        }
        internal Image Image() => Godot.Image.CreateFromData(W, H, false, Godot.Image.Format.Rgba8, _px);
        internal ImageTexture Texture(bool mipmaps = true) { var img = Image(); if (mipmaps) img.GenerateMipmaps(); return ImageTexture.CreateFromImage(img); }
        internal Color At(int x, int y) { int i = (y * W + x) * 4; return Color.Color8(_px[i], _px[i + 1], _px[i + 2], _px[i + 3]); }
    }

    /// <summary>mulberry32, the original's rng(): the same seed paints the same crowd.</summary>
    private static Func<double> Rng(int seed)
    {
        uint a = (uint)seed;
        return () =>
        {
            a = unchecked(a + 0x6d2b79f5); uint t = a;
            t = unchecked((uint)((int)(t ^ (t >> 15)) * (int)(1 | t)));
            t = unchecked((t + (uint)((int)(t ^ (t >> 7)) * (int)(61 | t))) ^ t);
            return ((t ^ (t >> 14)) & 0xffffffff) / 4294967296.0;
        };
    }
    private static Color Mix(Color a, Color b, float t) => a.Lerp(b, t);

    /// <summary>paintCrowd: calm, moody arena stands so the ice, players and top HUD read crisply without barcode moiré.</summary>
    internal static Canvas Crowd(int w, int h, Club home, int seed, int rows, double empty)
    {
        var c = new Canvas(w, h, Color.FromHtml("#0e1622")); var rand = Rng(seed); float rh = h / (float)rows, u = w / 1024f;
        var darkTone = Color.FromHtml("#0f1722");
        var palette = new[]
        {
            home.Primary, home.Primary, Mix(home.Secondary, darkTone, .62f),
            Color.FromHtml("#4b5563"), Color.FromHtml("#222d3b"), Color.FromHtml("#374151"),
            Color.FromHtml("#4a3f38"), Color.FromHtml("#5c4f44")
        };
        Color dark = Color.FromHtml("#080d14"), seat = Mix(home.Primary, dark, .68f), seatBack = Mix(home.Primary, dark, .56f);
        const int sectors = 3; float aisle = 14 * u;
        for (int r = 0; r < rows; r++)
        {
            float y0 = r * rh;
            c.Rect(0, y0, w, rh, Color.FromHtml(r % 2 == 1 ? "#131c28" : "#101824"));
            c.Rect(0, y0 + rh * .92f, w, rh * .08f, Color.FromHtml("#1c2633"));
            for (float x = 0; x < w; x += (float)(6 + rand() * 1.6) * u)
            {
                if ((x + aisle) % (w / (float)sectors) < aisle * 2) continue; // stairs
                c.Rect(x, y0 + rh * .28f, 5.2f * u, rh * .5f, seatBack);
                c.Rect(x, y0 + rh * .72f, 5.2f * u, rh * .16f, seat);
                if (rand() < empty) continue;
                c.Rect(x + .3f * u, y0 + rh * .34f, 4.6f * u, rh * .52f, palette[(int)(rand() * palette.Length) % palette.Length]);
                c.Rect(x + 1.2f * u, y0 + rh * .15f, 2.8f * u, rh * .22f, Color.FromHtml(rand() < .5 ? "#7a6454" : "#665346"));
            }
        }
        for (int k = 0; k < sectors; k++)
        {
            float x0 = (k + 1) * w / (float)sectors - aisle;
            for (int r = 0; r < rows * 2; r++)
            {
                float y0 = r * rh / 2;
                c.Rect(x0, y0, aisle * 2, rh / 2, Color.FromHtml(r % 2 == 1 ? "#1f2936" : "#263140"));
                c.Rect(x0, y0 + rh / 2 - rh * .06f, aisle * 2, rh * .06f, Color.FromHtml("#4b4534"));
            }
            c.Rect(x0 + aisle - u, 0, 2 * u, h, Color.FromHtml("#424e5c"));
        }
        return c;
    }

    /// <summary>paintSuites: the VIP ring — lit glass fronts with silhouettes and the club colour stripe.</summary>
    private static Canvas Suites(int w, int h, Club home)
    {
        var c = new Canvas(w, h, Color.FromHtml("#0c131c")); var rand = Rng(11); const int n = 16; float bw = w / (float)n;
        for (int i = 0; i < n; i++)
        {
            float x = i * bw; double lit = rand();
            c.VGradient(x + bw * .06f, h * .18f, bw * .88f, h * .6f, Color.FromHtml(lit > .25 ? "#e8d3a2" : "#2a3442"), Color.FromHtml(lit > .25 ? "#8a7350" : "#18202b"));
            c.Rect(x + bw * .06f, h * .18f, bw * .88f, h * .08f, new Color(10 / 255f, 16 / 255f, 24 / 255f, .55f));
            if (lit > .25) for (int k = 0; k < 4; k++)
            {
                float px = x + bw * (float)(.15 + k * .2 + rand() * .05);
                c.Rect(px, h * .45f, bw * .07f, h * .33f, new Color(20 / 255f, 24 / 255f, 30 / 255f, .7f));
                c.Rect(px + bw * .01f, h * .36f, bw * .05f, h * .09f, new Color(20 / 255f, 24 / 255f, 30 / 255f, .7f));
            }
        }
        c.Rect(0, h * .84f, w, h * .1f, home.Primary); c.Rect(0, h * .8f, w, h * .04f, Color.FromHtml("#d9dee4"));
        return c;
    }

    /// <summary>The LED ribbon: the club colour fading darker mid-way, the LED pitch, bright blocks that scroll round the bowl.</summary>
    private static Canvas Ribbon(Club home, Club away)
    {
        const int w = 1024, h = 48; var c = new Canvas(w, h, home.Primary);
        var dark = Mix(home.Primary, Colors.Black, .35f);
        for (int x = 0; x < w; x++) { float t = Math.Abs(x / (float)w - .5f) * 2; c.Rect(x, 0, 1, h, dark.Lerp(home.Primary, t)); }
        // chevrons in the clubs' colours (the words of the original are drawn by Label3D at the scoreboard instead)
        for (int k = 0; k < 8; k++)
        {
            var col = k % 4 == 1 ? away.Primary : k % 2 == 1 ? home.Secondary : Colors.White;
            float x0 = k * w / 8f + 30;
            for (int s = 0; s < 3; s++) for (int y = 0; y < h - 16; y++) { float dx = Math.Abs(y - (h - 16) / 2f) * .6f; c.Rect(x0 + s * 22 + dx, 8 + y, 8, 1, new Color(col, .85f)); }
        }
        for (int x = 0; x < w; x += 4) c.Rect(x, 0, 1, h, new Color(1, 1, 1, .12f)); // the LED pitch
        return c;
    }

    /// <summary>paintBoards: white dasher, yellow kick plate, dark top rail; panels in the league and club colours, 12 m per repeat.</summary>
    private static Canvas Boards(Club home, Club away)
    {
        const int w = 1536, h = 136; var c = new Canvas(w, h, Color.FromHtml("#f6f8fa"));
        c.Rect(0, h * .83f, w, h * .17f, Color.FromHtml("#e8b52f")); c.Rect(0, 0, w, h * .07f, Color.FromHtml("#16304d"));
        float pw = w / 5f, gap = 4;
        var tones = new[] { Color.FromHtml("#c8243a"), home.Primary, Color.FromHtml("#229ed9"), away.Primary, Color.FromHtml("#ff0033") };
        for (int i = 0; i < 5; i++)
        {
            float x0 = i * pw;
            c.Rect(x0 + gap, h * .12f, pw - 2 * gap, h * .66f, Color.FromHtml(i % 2 == 1 ? "#ffffff" : "#eef3f7"));
            c.Rect(x0 + gap, h * .12f, pw - 2 * gap, h * .07f, tones[i]); c.Rect(x0 + gap, h * .71f, pw - 2 * gap, h * .07f, tones[i]);
        }
        return c;
    }

    private static ImageTexture Glow()
    {
        var c = new Canvas(64, 64, new Color(0, 0, 0, 0));
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            float d = new Vector2(x - 31.5f, y - 31.5f).Length() / 32f; if (d >= 1) continue;
            float a = d < .25f ? 1 - d / .25f * .55f : .45f * (1 - (d - .25f) / .75f);
            c.Rect(x, y, 1, 1, new Color(1, .96f, .88f, a));
        }
        return c.Texture();
    }

    /* ---------------- the build ---------------- */

    private void BuildOutdoor(Club home, Club away)
    {
        bool lightSky = UiTheme.IsLight;
        bool mobile = OS.HasFeature("mobile");
        float GlassTop(float x, float z) => (float)RinkGeometry.GlassTop(x, z);

        // Wide snowy field surrounding the rink
        var snowMat = Mat(lightSky ? Color.FromHtml("#eef5fb") : Color.FromHtml("#c2d3e3"), roughness: .92f);
        var field = new MeshInstance3D { Name = "SnowField", Mesh = new PlaneMesh { Size = new Vector2(220, 180) }, MaterialOverride = snowMat, Position = new Vector3(0, -.045f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(field);

        // Cleared wooden/slate promenade apron around the rink so benches, tunnels, penalty boxes & officials desk sit on solid ground
        var deckMat = Mat(Color.FromHtml("#26303c"), roughness: .88f);
        var trimDeckMat = Mat(Color.FromHtml("#4b3826"), roughness: .9f);
        Add(Sweep(new[] { (new P(.08f, -.02f, 0), new P(5.5f, -.02f, 1)) }, 10), deckMat, "OutdoorDeck");
        Add(Sweep(new[] { (new P(5.45f, -.02f, 0), new P(5.78f, .16f, 1)) }, 10), trimDeckMat, "OutdoorDeckCurb");

        // Low winter snowbanks pushed OUTSIDE the walkway & tunnels (offset 5.8..13.5 m) so they never clip benches or corridors
        var bankMat = Mat(lightSky ? Color.FromHtml("#f6faff") : Color.FromHtml("#cfe0ee"), roughness: .95f);
        Add(Sweep(new[] { (new P(5.78f, -.02f, 0), new P(8.6f, .28f, 1)), (new P(8.6f, .28f, 0), new P(13.8f, 1.05f, 1)) }, 12), bankMat, "SnowBanks");

        // Crisp sky dome (daytime alpine blue for Light New Year, twilight winter blue for Dark New Year)
        var skyTop = lightSky ? Color.FromHtml("#4b86c6") : Color.FromHtml("#0a1c36");
        var skyMid = lightSky ? Color.FromHtml("#a5ccef") : Color.FromHtml("#1a385d");
        var skyHor = lightSky ? Color.FromHtml("#f0e8df") : Color.FromHtml("#6a5149");
        var skyShader = new Shader
        {
            Code = @"shader_type spatial;
render_mode unshaded, cull_front, depth_draw_never;
uniform vec3 top_col;
uniform vec3 mid_col;
uniform vec3 hor_col;
void fragment() {
  vec3 d = normalize(VERTEX);
  float h = clamp(d.y * 1.4, 0.0, 1.0);
  vec3 col = mix(hor_col, mid_col, smoothstep(0.0, 0.38, h));
  col = mix(col, top_col, smoothstep(0.32, 0.95, h));
  ALBEDO = col;
}"
        };
        var skyMat = new ShaderMaterial { Shader = skyShader };
        skyMat.SetShaderParameter("top_col", skyTop);
        skyMat.SetShaderParameter("mid_col", skyMid);
        skyMat.SetShaderParameter("hor_col", skyHor);
        AddChild(new MeshInstance3D { Name = "WinterSkyDome", Mesh = new SphereMesh { Radius = 115f, Height = 160f, RadialSegments = 28, Rings = 14 }, MaterialOverride = skyMat, Position = new Vector3(0, -10, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });

        // Shared outdoor architectural materials
        var woodMat = Mat(Color.FromHtml("#5a3f28"), roughness: .88f);
        var darkWoodMat = Mat(Color.FromHtml("#382618"), roughness: .9f);
        var beamMat = Mat(Color.FromHtml("#2a1e14"), roughness: .92f);
        var snowCapMat = Mat(lightSky ? Color.FromHtml("#f9fcff") : Color.FromHtml("#e0ebf5"), roughness: .9f);
        var poleMat = Mat(Color.FromHtml("#2a323b"), roughness: .6f);
        var warmWinMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#ffd480"), EmissionEnabled = true, Emission = Color.FromHtml("#ffb84d"), EmissionEnergyMultiplier = 1.75f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var lanternMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#fff3cf"), EmissionEnabled = true, Emission = Color.FromHtml("#ffcf70"), EmissionEnergyMultiplier = 2.6f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var glowTex = mobile ? null : Glow();

        // Zone predicates (matches cutaway zones so cameras along boards stay crystal clear!)
        static bool IsNear(float x, float z) => z > HalfW - 2.2f && Math.Abs(x) < HalfL - CornerR + 1.0f;
        static bool IsFar(float x, float z) => z < -(HalfW - 2.2f) && Math.Abs(x) < HalfL - CornerR + 1.0f;
        static bool IsLeft(float x, float z) => x < -(HalfL - 2.5f) && Math.Abs(z) < HalfW - CornerR + 2.0f;
        static bool IsRight(float x, float z) => x > HalfL - 2.5f && Math.Abs(z) < HalfW - CornerR + 2.0f;
        static bool IsOtherWall(float x, float z) => !IsNear(x, z) && !IsFar(x, z) && !IsLeft(x, z) && !IsRight(x, z);

        // Festive boards, top aluminum rail, glass stanchions & end protective netting
        var boardsTex = Boards(home, away).Texture();
        var boardsMat = Mat(Colors.White, boardsTex, unshaded: true);
        float bh = (float)RinkGeometry.BoardsHeight;
        var bSegs = new[] { (new P(.01f, 0, 1), new P(.01f, bh, 0)) };
        _wallNear.Add(Add(SweepFiltered(bSegs, 12, 14, IsNear), boardsMat, "OutBoardsNear"));
        _wallFar.Add(Add(SweepFiltered(bSegs, 12, 14, IsFar), boardsMat, "OutBoardsFar"));
        _wallLeft.Add(Add(SweepFiltered(bSegs, 12, 14, IsLeft), boardsMat, "OutBoardsLeft"));
        _wallRight.Add(Add(SweepFiltered(bSegs, 12, 14, IsRight), boardsMat, "OutBoardsRight"));
        Add(SweepFiltered(bSegs, 12, 14, IsOtherWall), boardsMat, "OutBoardsCorner");
        BoardLabels(home, away);

        var railMat = Mat(Color.FromHtml("#c3ced6"), roughness: .35f);
        var railSegs = new[] { (new P(.07f, GlassTop, 0), new P(.13f, GlassTop, 1)) };
        _wallNear.Add(Add(SweepFiltered(railSegs, 10, 20, IsNear), railMat, "OutGlassRailNear"));
        _wallFar.Add(Add(SweepFiltered(railSegs, 10, 20, IsFar), railMat, "OutGlassRailFar"));
        _wallLeft.Add(Add(SweepFiltered(railSegs, 10, 20, IsLeft), railMat, "OutGlassRailLeft"));
        _wallRight.Add(Add(SweepFiltered(railSegs, 10, 20, IsRight), railMat, "OutGlassRailRight"));
        Add(SweepFiltered(railSegs, 10, 20, IsOtherWall), railMat, "OutGlassRail");

        var postsNear = new List<Transform3D>(); var postsFar = new List<Transform3D>(); var postsLeft = new List<Transform3D>(); var postsRight = new List<Transform3D>(); var postsOther = new List<Transform3D>();
        var ring = Outline(.1f, 20); float acc = 0;
        for (int i = 1; i < ring.Count; i++)
        {
            acc += ring[i].U - ring[i - 1].U; if (acc <= 2.4f) continue; acc = 0;
            if (RinkGeometry.InBenchFront(ring[i].X, ring[i].Z)) continue;
            float top = GlassTop(ring[i].X, ring[i].Z), hgt = top - bh; if (hgt < .05f) continue;
            var xf = new Transform3D(Basis.Identity.Scaled(new Vector3(1, hgt, 1)), new Vector3(ring[i].X, bh + hgt / 2, ring[i].Z));
            if (IsNear(ring[i].X, ring[i].Z)) postsNear.Add(xf);
            else if (IsFar(ring[i].X, ring[i].Z)) postsFar.Add(xf);
            else if (IsLeft(ring[i].X, ring[i].Z)) postsLeft.Add(xf);
            else if (IsRight(ring[i].X, ring[i].Z)) postsRight.Add(xf);
            else postsOther.Add(xf);
        }
        var postMat = Mat(Color.FromHtml("#b7c4cc"), roughness: .4f);
        MultiMeshInstance3D BuildOutPosts(string name, List<Transform3D> list)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = new Vector3(.05f, 1, .05f) }, InstanceCount = list.Count };
            for (int i = 0; i < list.Count; i++) mm.SetInstanceTransform(i, list[i]);
            var inst = new MultiMeshInstance3D { Name = name, Multimesh = mm, MaterialOverride = postMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(inst); return inst;
        }
        _wallNear.Add(BuildOutPosts("OutGlassStanchionsNear", postsNear));
        _wallFar.Add(BuildOutPosts("OutGlassStanchionsFar", postsFar));
        _wallLeft.Add(BuildOutPosts("OutGlassStanchionsLeft", postsLeft));
        _wallRight.Add(BuildOutPosts("OutGlassStanchionsRight", postsRight));
        BuildOutPosts("OutGlassStanchions", postsOther);

        var netC = new Canvas(64, 64, new Color(0, 0, 0, 0));
        for (int i = 0; i < 64; i += 8) { netC.Rect(i, 0, 2, 64, new Color(.08f, .09f, .12f, .48f)); netC.Rect(0, i, 64, 2, new Color(.08f, .09f, .12f, .48f)); }
        float NetTop(float x, float z) => GlassTop(x, z) + 4.4f * Mathf.SmoothStep(HalfL - CornerR * 1.2f, HalfL - CornerR * .5f, Math.Abs(x));
        var netMat = Mat(new Color(1, 1, 1, .42f), netC.Texture(), unshaded: true, transparent: true); netMat.Uv1Scale = new Vector3(1, 20, 1);
        var netSegs = new[] { (new P(.1f, GlassTop, 0), new P(.1f, NetTop, 1)) };
        _wallLeft.Add(Add(SweepFiltered(netSegs, 10 / 160f, 20, (x, _) => x < 0), netMat, "OutEndNettingLeft"));
        _wallRight.Add(Add(SweepFiltered(netSegs, 10 / 160f, 20, (x, _) => x >= 0), netMat, "OutEndNettingRight"));

        // --- PLAYER BENCHES, COVERED TUNNELS & LOCKER ROOM CHALET PAVILIONS (-Z) ---
        // Now it is immediately obvious where players come from: warm lit timber locker cabins right behind each covered tunnel!
        for (int side = 0; side < 2; side++)
        {
            var club = side == 0 ? home : away;
            string role = side == 0 ? "ХОЗЯЕВА" : "ГОСТИ";
            float cx = (float)MatchIntro.BenchX[side];
            float gx = (float)MatchIntro.TunnelGapX(side);
            BuildOutdoorBenchAndTunnel(club, role, cx, gx, woodMat, darkWoodMat, beamMat, snowCapMat, lanternMat);
            BuildOutdoorLockerPavilion(club, role, gx, -(HalfW + 5.02f), woodMat, darkWoodMat, beamMat, snowCapMat, warmWinMat, lanternMat, poleMat);
        }

        // --- PENALTY BOXES, TIMEKEEPER BOOTH & OFFICIALS PAVILION (+Z, cutaway-safe!) ---
        BuildOutdoorPenaltyAndOfficials(home, away, woodMat, darkWoodMat, beamMat, snowCapMat, warmWinMat, lanternMat);

        // --- 3-SECTION AMPHITHEATER TIMBER BLEACHERS WITH CLEAR TUNNEL CORRIDORS ---
        // Gaps sit directly behind both team pavilions so locker chalets stand framed between the stands!
        var crowdTex = Crowd(512, 160, home, 2027, 7, .12).Texture();
        var outCrowdMat = Mat(new Color(.82f, .86f, .92f), crowdTex, unshaded: true);
        void StandSection(string name, float x0, float x1, float zFront, bool hasCrowd)
        {
            float w = x1 - x0, xm = (x0 + x1) * .5f;
            var sec = new Node3D { Name = name };
            AddChild(sec);
            // Solid timber backing + under-frame
            BoxPart(sec, new Vector3(w, 3.6f, .45f), new Vector3(xm, 1.8f, zFront - 6.1f), darkWoodMat);
            BoxPart(sec, new Vector3(w, .35f, 6.2f), new Vector3(xm, .15f, zFront - 3.1f), beamMat);
            // 4 stepped bench tiers with subtle snow caps
            for (int tier = 0; tier < 4; tier++)
            {
                float ty = .72f + tier * .82f;
                float tz = zFront - .65f - tier * 1.45f;
                BoxPart(sec, new Vector3(w - .1f, .72f + tier * .82f, 1.42f), new Vector3(xm, (.72f + tier * .82f) * .5f, tz), tier % 2 == 0 ? woodMat : darkWoodMat);
                BoxPart(sec, new Vector3(w, .11f, 1.48f), new Vector3(xm, ty + .06f, tz), snowCapMat);
            }
            // Sloped crowd card resting cleanly over the 4 stepped tiers (dz ≈ 5.8 m, dy ≈ 2.5 m -> ~24°)
            if (hasCrowd)
            {
                var cMesh = new PlaneMesh { Size = new Vector2(w - .4f, 6.2f) };
                var cm = new MeshInstance3D { Mesh = cMesh, MaterialOverride = outCrowdMat, Position = new Vector3(xm, 2.22f, zFront - 2.95f), Rotation = new Vector3(Mathf.DegToRad(24f), 0, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                sec.AddChild(cm);
            }
            // Front club-coloured fascia & safety rail
            BoxPart(sec, new Vector3(w, .58f, .16f), new Vector3(xm, .78f, zFront + .04f), Mat(clubAccent(home, away, xm), roughness: .75f));
            BoxPart(sec, new Vector3(w, .08f, .12f), new Vector3(xm, 1.15f, zFront + .05f), railMat);
            // Back top handrail with snow trim
            BoxPart(sec, new Vector3(w, .10f, .24f), new Vector3(xm, 4.15f, zFront - 6.1f), snowCapMat);
            BoxPart(sec, new Vector3(w, .60f, .08f), new Vector3(xm, 3.82f, zFront - 6.1f), woodMat);
            // Timber end walls
            foreach (float ex in new[] { x0, x1 })
                BoxPart(sec, new Vector3(.22f, 3.6f, 6.2f), new Vector3(ex, 1.8f, zFront - 3.1f), darkWoodMat);
        }
        static Color clubAccent(Club h, Club a, float x) => x < 0 ? h.Primary.Darkened(.15f) : a.Primary.Darkened(.15f);
        float zStand = -(HalfW + 6.45f);
        StandSection("OutdoorStandWest", -25.8f, -10.35f, zStand, true);
        StandSection("OutdoorStandCenter", -2.35f, 1.95f, zStand, true);
        StandSection("OutdoorStandEast", 9.85f, 25.8f, zStand, true);
        CrowdTiers = 1;

        // Festive banners/pennants & flagpoles flanking the outdoor arena
        BuildOutdoorFlagpole(new Vector3(-10.1f, 0, -(HalfW + 5.7f)), home.Primary, home.Secondary, poleMat);
        BuildOutdoorFlagpole(new Vector3(-2.6f, 0, -(HalfW + 5.7f)), home.Primary, Colors.White, poleMat);
        BuildOutdoorFlagpole(new Vector3(2.25f, 0, -(HalfW + 5.7f)), away.Primary, Colors.White, poleMat);
        BuildOutdoorFlagpole(new Vector3(9.6f, 0, -(HalfW + 5.7f)), away.Primary, away.Secondary, poleMat);

        // Warm walkway bollard lanterns around the cleared apron corners (low & subtle)
        Vector3[] bollardPos =
        {
            new(-15.5f, 0, -(HalfW + 5.2f)), new(15.5f, 0, -(HalfW + 5.2f)),
            new(-(HalfL + 4.4f), 0, -6.5f), new(HalfL + 4.4f, 0, -6.5f),
            new(-(HalfL + 4.4f), 0, 6.5f),  new(HalfL + 4.4f, 0, 6.5f),
        };
        foreach (var bp in bollardPos)
        {
            var post = new Node3D { Position = bp };
            AddChild(post);
            BoxPart(post, new Vector3(.18f, 2.25f, .18f), new Vector3(0, 1.125f, 0), beamMat);
            BoxPart(post, new Vector3(.30f, .10f, .30f), new Vector3(0, 2.55f, 0), snowCapMat);
            BoxPart(post, new Vector3(.22f, .28f, .22f), new Vector3(0, 2.38f, 0), lanternMat);
        }

        // Decorated New Year fir trees framing the far left & right corners (well clear of all cameras)
        BuildFestiveTree(new Vector3(-28.4f, 0, -(HalfW + 9.2f)), 1.35f, snowCapMat, lanternMat);
        BuildFestiveTree(new Vector3(28.4f, 0, -(HalfW + 9.2f)), 1.30f, snowCapMat, lanternMat);

        // Snow-dusted pine forest ringing the outdoor stadium
        var pineDark = Mat(Color.FromHtml("#1c3f30"), roughness: .9f);
        var pineMid = Mat(Color.FromHtml("#24523d"), roughness: .9f);
        var trunkMat = Mat(Color.FromHtml("#4b3222"), roughness: .92f);
        var rng = Rng(20261225);
        int treeCount = mobile ? 28 : 44;
        for (int i = 0; i < treeCount; i++)
        {
            double ang = i / (double)treeCount * Math.Tau + (rng() - .5) * .08;
            float rx = HalfL + 16.5f + (float)rng() * 19f;
            float rz = HalfW + 17.0f + (float)rng() * 15f;
            float tx = (float)Math.Cos(ang) * rx, tz = (float)Math.Sin(ang) * rz;
            // Keep the main broadcast camera corridor on +Z clear
            if (tz > HalfW + 11f && Math.Abs(tx) < 28f) continue;
            float scale = .85f + (float)rng() * 1.0f;
            var tree = new Node3D { Position = new Vector3(tx, 0, tz) };
            tree.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .18f * scale, BottomRadius = .32f * scale, Height = 2.0f * scale, RadialSegments = 6 }, MaterialOverride = trunkMat, Position = new Vector3(0, 1.0f * scale, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            for (int c = 0; c < 3; c++)
            {
                float r = (2.4f - c * .58f) * scale, h = (3.4f - c * .4f) * scale, y = (2.9f + c * 1.95f) * scale;
                tree.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .08f, BottomRadius = r, Height = h, RadialSegments = 7 }, MaterialOverride = c % 2 == 0 ? pineDark : pineMid, Position = new Vector3(0, y, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                tree.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .12f, BottomRadius = r * .76f, Height = h * .38f, RadialSegments = 7 }, MaterialOverride = snowCapMat, Position = new Vector3(0, y + h * .34f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            }
            AddChild(tree);
        }

        // 4 corner stadium floodlight towers with cross-arm banks & soft halo glows on desktop
        var glowMat = glowTex == null ? null : new StandardMaterial3D { AlbedoTexture = glowTex, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, AlbedoColor = new Color(1, .94f, .82f, .48f) };
        var towerPos = new[]
        {
            new Vector3(-(HalfL + 5.8f), 0, -(HalfW + 5.8f)),
            new Vector3(HalfL + 5.8f, 0, -(HalfW + 5.8f)),
            new Vector3(-(HalfL + 5.8f), 0, HalfW + 5.8f),
            new Vector3(HalfL + 5.8f, 0, HalfW + 5.8f),
        };
        foreach (var tp in towerPos)
        {
            var tower = new Node3D { Position = tp };
            tower.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .20f, BottomRadius = .36f, Height = 16.8f, RadialSegments = 8 }, MaterialOverride = poleMat, Position = new Vector3(0, 8.4f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            BoxPart(tower, new Vector3(1.1f, .45f, 1.1f), new Vector3(0, .22f, 0), darkWoodMat);
            float yaw = Mathf.Atan2(-tp.X, -tp.Z);
            var head = new Node3D { Position = new Vector3(0, 16.4f, 0), Rotation = new Vector3(-.28f, yaw, 0) };
            tower.AddChild(head);
            BoxPart(head, new Vector3(3.8f, 1.55f, .42f), Vector3.Zero, poleMat);
            BoxPart(head, new Vector3(3.35f, .52f, .09f), new Vector3(0, .33f, .22f), lanternMat);
            BoxPart(head, new Vector3(3.35f, .52f, .09f), new Vector3(0, -.33f, .22f), lanternMat);
            if (glowMat != null)
                head.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(8.5f, 6.5f) }, MaterialOverride = glowMat, Position = new Vector3(0, 0, .45f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            AddChild(tower);
        }

        // Festive garland string lights draped along the far-side bleachers & above the pavilions
        Color[] bulbColors = { Color.FromHtml("#ffd166"), Color.FromHtml("#ef476f"), Color.FromHtml("#06d6a0"), Color.FromHtml("#73d2de") };
        for (int i = 0; i < 24; i++)
        {
            float u = i / 23f;
            float gx = Mathf.Lerp(-25.5f, 25.5f, u);
            float gy = 6.4f - MathF.Abs(MathF.Sin(u * MathF.PI * 4f)) * 1.15f;
            var col = bulbColors[i % bulbColors.Length];
            var bm = new StandardMaterial3D { AlbedoColor = col, EmissionEnabled = true, Emission = col, EmissionEnergyMultiplier = 2.2f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .17f, Height = .34f, RadialSegments = 8, Rings = 4 }, MaterialOverride = bm, Position = new Vector3(gx, gy, -(HalfW + 6.2f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }

        // Outdoor classic scoreboard tower framed behind the center stand (never obstructs center ice or tunnel entrances!)
        var sbRoot = new Node3D { Name = "OutdoorScoreboard", Position = new Vector3(0, 9.5f, -(HalfW + 13.0f)) };
        AddChild(sbRoot);
        BoxPart(sbRoot, new Vector3(12.2f, 4.9f, .68f), Vector3.Zero, darkWoodMat);
        BoxPart(sbRoot, new Vector3(11.4f, 4.2f, .18f), new Vector3(0, 0, .30f), Mat(Color.FromHtml("#0e1620"), unshaded: true));
        BoxPart(sbRoot, new Vector3(12.8f, .38f, .92f), new Vector3(0, 2.60f, 0), snowCapMat);
        BoxPart(sbRoot, new Vector3(.38f, 4.2f, .22f), new Vector3(-5.55f, 0, .30f), Mat(home.Primary, unshaded: true));
        BoxPart(sbRoot, new Vector3(.38f, 4.2f, .22f), new Vector3(5.55f, 0, .30f), Mat(away.Primary, unshaded: true));
        foreach (float sx in new[] { -4.6f, 4.6f })
            sbRoot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .24f, BottomRadius = .32f, Height = 9.6f, RadialSegments = 8 }, MaterialOverride = poleMat, Position = new Vector3(sx, -4.8f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Label3D SText(string s, Vector3 at, int size, Color col)
        {
            var l = new Label3D { Text = s, Font = UiTheme.Bold, FontSize = size, PixelSize = .018f, Modulate = col, OutlineSize = 0, Shaded = false, Position = at };
            sbRoot.AddChild(l); return l;
        }
        SText("ЗИМНЯЯ КЛАССИКА", new(0, 1.55f, .42f), 32, Color.FromHtml("#ffd166"));
        SText(home.Short.ToUpperInvariant(), new(-3.1f, .45f, .42f), 42, home.Secondary);
        SText(away.Short.ToUpperInvariant(), new(3.1f, .45f, .42f), 42, away.Secondary);
        _scoreHome.Add(SText(Goals(_score.H), new(-3.1f, -.75f, .42f), 68, Colors.White));
        _scoreAway.Add(SText(Goals(_score.A), new(3.1f, -.75f, .42f), 68, Colors.White));
        _clock.Add(SText(_score.Clock, new(0, -1.55f, .42f), 32, Color.FromHtml("#ffd166")));

        // Gentle falling 3D snow flurries over the rink
        var flakeMesh = new BoxMesh { Size = new Vector3(.085f, .085f, .085f) };
        var flakeMat = new StandardMaterial3D { AlbedoColor = new Color(1, 1, 1, .85f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        flakeMesh.Material = flakeMat;
        var snow = new CpuParticles3D
        {
            Name = "OutdoorSnow",
            Amount = mobile ? 95 : 180,
            Lifetime = 6.5,
            Preprocess = 4.0,
            Position = new Vector3(0, 18f, 0),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(HalfL + 8f, 1.5f, HalfW + 8f),
            Direction = new Vector3(.18f, -1f, .08f),
            Spread = 14f,
            InitialVelocityMin = 1.8f,
            InitialVelocityMax = 3.2f,
            Gravity = new Vector3(0, -.35f, 0),
            Mesh = flakeMesh,
        };
        AddChild(snow);
    }

    /// <summary>Clads the player bench back wall, side rails, and covered tunnel with rustic timber, club stripe & clear team sign.</summary>
    private void BuildOutdoorBenchAndTunnel(Club club, string role, float cx, float gx, Material woodMat, Material darkWoodMat, Material beamMat, Material snowCapMat, Material lanternMat)
    {
        var root = new Node3D { Name = "OutBenchDress_" + role };
        AddChild(root);
        float blen = (float)(RinkGeometry.BenchFrontMax - RinkGeometry.BenchFrontMin);
        var accentMat = Mat(club.Primary, roughness: .65f);
        float zWall = -(HalfW + 2.66f);
        float left = cx - blen * .5f, right = cx + blen * .5f;
        float doorL = gx - .65f, doorR = gx + .65f;

        // Wood cladding + club stripe on both sides of the bench doorway (never narrows the player walk-through!)
        if (doorL > left + .05f)
        {
            float w = doorL - left, m = (left + doorL) * .5f;
            BoxPart(root, new Vector3(w, 1.30f, .08f), new Vector3(m, .70f, zWall - .06f), woodMat);
            BoxPart(root, new Vector3(w, .22f, .12f), new Vector3(m, 1.24f, zWall - .04f), accentMat);
        }
        if (right > doorR + .05f)
        {
            float w = right - doorR, m = (doorR + right) * .5f;
            BoxPart(root, new Vector3(w, 1.30f, .08f), new Vector3(m, .70f, zWall - .06f), woodMat);
            BoxPart(root, new Vector3(w, .22f, .12f), new Vector3(m, 1.24f, zWall - .04f), accentMat);
        }
        // Timber side dividers framing the bench box clearly
        foreach (float ex in new[] { left - .06f, right + .06f })
        {
            BoxPart(root, new Vector3(.12f, 1.32f, 3.05f), new Vector3(ex, .66f, -(HalfW + 1.58f)), darkWoodMat);
            BoxPart(root, new Vector3(.16f, .12f, 3.12f), new Vector3(ex, 1.36f, -(HalfW + 1.58f)), accentMat);
        }
        // Outer tunnel cladding & pitched snowy cap over the existing tunnel (keeps inner 1.3 x 2.3 m passage completely open!)
        float tz0 = HalfW + 2.67f, tz1 = HalfW + 5.04f, tl = tz1 - tz0, tm = -(tz0 + tl * .5f);
        foreach (int sx in new[] { -1, 1 })
            BoxPart(root, new Vector3(.14f, 2.38f, tl), new Vector3(gx + sx * .83f, 1.19f, tm), woodMat);
        BoxPart(root, new Vector3(1.88f, .16f, tl + .1f), new Vector3(gx, 2.48f, tm), beamMat);
        BoxPart(root, new Vector3(1.96f, .18f, tl + .14f), new Vector3(gx, 2.64f, tm), snowCapMat);
        // Club archway sign right above the tunnel entrance facing the rink & broadcast camera
        SignBoard(root, $"{role} · {club.Short.ToUpperInvariant()}", new Vector3(gx, 2.98f, -(tz0 - .02f)), 0, new Vector2(3.15f, .52f), Color.FromHtml("#101720"), club.Primary, club.Secondary, 34);
        // Subtle small warm lamp under the tunnel lintel so the entrance clearly glows
        BoxPart(root, new Vector3(.90f, .07f, .10f), new Vector3(gx, 2.31f, -(tz0 + .12f)), lanternMat);
        // Support posts holding the sign cleanly on either side of the bench tunnel gap
        foreach (int sx in new[] { -1, 1 })
            BoxPart(root, new Vector3(.14f, 1.65f, .14f), new Vector3(gx + sx * .78f, 2.15f, -(tz0 - .02f)), beamMat);
    }

    /// <summary>A warm timber locker-room chalet directly behind each team's tunnel mouth so players exit a real building.</summary>
    private void BuildOutdoorLockerPavilion(Club club, string role, float gx, float portalZ, Material woodMat, Material darkWoodMat, Material beamMat, Material snowCapMat, Material warmWinMat, Material lanternMat, Material poleMat)
    {
        var pav = new Node3D { Name = "LockerPavilion_" + role };
        AddChild(pav);
        // Main cabin body sits cleanly BEHIND the tunnel mouth (never blocks any skater path!)
        float w = 6.2f, h = 3.55f, d = 3.6f;
        float cz = portalZ - d * .5f - .08f;
        var accentMat = Mat(club.Primary, roughness: .65f);

        // Foundation plinth + log-style main walls
        BoxPart(pav, new Vector3(w + .4f, .24f, d + .5f), new Vector3(gx, .10f, cz), beamMat);
        BoxPart(pav, new Vector3(w, h, d), new Vector3(gx, h * .5f + .1f, cz), woodMat);
        // Corner vertical timber trims
        foreach (float sx in new[] { -1, 1 })
            foreach (float sz in new[] { -1, 1 })
                BoxPart(pav, new Vector3(.26f, h + .1f, .26f), new Vector3(gx + sx * (w * .5f), h * .5f + .1f, cz + sz * (d * .5f)), darkWoodMat);
        // Club colour fascia band around the chalet
        BoxPart(pav, new Vector3(w + .16f, .36f, d + .16f), new Vector3(gx, 2.95f, cz), accentMat);

        // Pitched snow-covered gable roof with overhang over the tunnel doorway
        float roofZ = cz + .15f, roofW = w + 1.0f, roofD = d + 1.4f;
        float slopeLen = roofD * .58f;
        float slopeAng = Mathf.DegToRad(26f);
        BoxPart(pav, new Vector3(roofW, .18f, slopeLen), new Vector3(gx, h + .70f, roofZ + roofD * .24f), darkWoodMat, new Vector3(slopeAng, 0, 0));
        BoxPart(pav, new Vector3(roofW + .1f, .16f, slopeLen + .08f), new Vector3(gx, h + .85f, roofZ + roofD * .24f), snowCapMat, new Vector3(slopeAng, 0, 0));
        BoxPart(pav, new Vector3(roofW, .18f, slopeLen), new Vector3(gx, h + .70f, roofZ - roofD * .24f), darkWoodMat, new Vector3(-slopeAng, 0, 0));
        BoxPart(pav, new Vector3(roofW + .1f, .16f, slopeLen + .08f), new Vector3(gx, h + .85f, roofZ - roofD * .24f), snowCapMat, new Vector3(-slopeAng, 0, 0));
        // Roof ridge beam & snow crest
        BoxPart(pav, new Vector3(roofW + .18f, .24f, .26f), new Vector3(gx, h + 1.38f, roofZ), beamMat);
        BoxPart(pav, new Vector3(roofW + .20f, .16f, .30f), new Vector3(gx, h + 1.54f, roofZ), snowCapMat);
        // Gable infill triangles approximated cleanly with a stepped wall header
        BoxPart(pav, new Vector3(w * .98f, .95f, d * .56f), new Vector3(gx, h + .42f, cz), darkWoodMat);

        // Warm lit cabin windows flanking the doorway on the ice-facing facade
        float frontZ = portalZ - .06f;
        foreach (float sx in new[] { -1, 1 })
        {
            float wx = gx + sx * 1.95f;
            BoxPart(pav, new Vector3(1.12f, 1.02f, .14f), new Vector3(wx, 1.75f, frontZ), beamMat);
            BoxPart(pav, new Vector3(.94f, .84f, .06f), new Vector3(wx, 1.75f, frontZ + .06f), warmWinMat);
            // Cross muntin bars
            BoxPart(pav, new Vector3(.96f, .06f, .09f), new Vector3(wx, 1.75f, frontZ + .07f), beamMat);
            BoxPart(pav, new Vector3(.06f, .86f, .09f), new Vector3(wx, 1.75f, frontZ + .07f), beamMat);
            // Little snow sill
            BoxPart(pav, new Vector3(1.22f, .10f, .24f), new Vector3(wx, 1.24f, frontZ + .10f), snowCapMat);
            // Warm glowing wall sconce flanking the portal
            BoxPart(pav, new Vector3(.18f, .26f, .18f), new Vector3(gx + sx * .96f, 2.02f, frontZ + .12f), lanternMat);
        }

        // Prominent framed facade sign identifying the locker room building
        SignBoard(pav, $"РАЗДЕВАЛКА · {club.Name.ToUpperInvariant()}", new Vector3(gx, 3.36f, frontZ + .22f), 0, new Vector2(5.1f, .58f), Color.FromHtml("#0d1520"), club.Primary, Colors.White, 34, doubleSided: false);

        // Tiny decorative chimney with a gentle snow cap on the far roof corner
        BoxPart(pav, new Vector3(.56f, 1.1f, .56f), new Vector3(gx + 1.8f, h + 1.55f, cz - .7f), poleMat);
        BoxPart(pav, new Vector3(.68f, .12f, .68f), new Vector3(gx + 1.8f, h + 2.12f, cz - .7f), snowCapMat);
    }

    /// <summary>Labels and clads the near-side penalty boxes, timekeeper's desk, and officials' corridor + cabin (all cutaway-safe).</summary>
    private void BuildOutdoorPenaltyAndOfficials(Club home, Club away, Material woodMat, Material darkWoodMat, Material beamMat, Material snowCapMat, Material warmWinMat, Material lanternMat)
    {
        var root = new Node3D { Name = "OutPenaltyOfficials" };
        AddChild(root);
        _wallNear.Add(root); // hides cleanly whenever the broadcast camera looks from behind +Z

        // Two penalty boxes (x = -4.75 & +4.75, z = +HalfW..+HalfW+1.95)
        for (int i = 0; i < 2; i++)
        {
            float bx = (i == 0 ? -1 : 1) * 4.75f;
            var club = i == 0 ? home : away;
            var accentMat = Mat(Color.FromHtml("#d97706"), roughness: .6f);
            BoxPart(root, new Vector3(3.62f, 1.32f, .10f), new Vector3(bx, .68f, HalfW + 2.02f), woodMat);
            BoxPart(root, new Vector3(3.66f, .18f, .14f), new Vector3(bx, 1.28f, HalfW + 2.00f), accentMat);
            BoxPart(root, new Vector3(3.68f, .10f, .18f), new Vector3(bx, 1.40f, HalfW + 2.02f), snowCapMat);
            SignBoard(root, "ШТРАФНОЙ БОКС", new Vector3(bx, 1.72f, HalfW + 2.00f), Mathf.Pi, new Vector2(2.65f, .38f), Color.FromHtml("#141920"), club.Primary, Color.FromHtml("#ffd166"), 28);
            foreach (float ex in new[] { bx - 1.78f, bx + 1.78f })
                BoxPart(root, new Vector3(.09f, .52f, .09f), new Vector3(ex, 1.56f, HalfW + 2.00f), beamMat);
        }

        // Timekeeper's desk at x = 0, z = +HalfW + 1.0
        BoxPart(root, new Vector3(2.36f, .92f, .68f), new Vector3(0, .46f, HalfW + 1.02f), woodMat);
        BoxPart(root, new Vector3(2.44f, .10f, .76f), new Vector3(0, .94f, HalfW + 1.02f), darkWoodMat);
        SignBoard(root, "ВРЕМЯ · СЕКРЕТАРЬ", new Vector3(0, 1.26f, HalfW + 1.32f), Mathf.Pi, new Vector2(2.35f, .34f), Color.FromHtml("#0f1722"), Color.FromHtml("#229ed9"), Colors.White, 26);

        // Officials' corridor cladding + cozy striped referee cabin behind OfficialsDoorX (keeps inner 1.3 x 2.3 m path open!)
        float ox = (float)MatchIntro.OfficialsDoorX;
        float oz0 = HalfW + .15f, oz1 = HalfW + 5.04f, ol = oz1 - oz0, om = oz0 + ol * .5f;
        foreach (int sx in new[] { -1, 1 })
            BoxPart(root, new Vector3(.12f, 1.32f, ol), new Vector3(ox + sx * .81f, .66f, om), woodMat);
        var cabin = new Node3D { Position = new Vector3(ox, 0, oz1 + 1.45f) };
        root.AddChild(cabin);
        BoxPart(cabin, new Vector3(3.4f, 2.75f, 2.7f), new Vector3(0, 1.38f, 0), woodMat);
        // Referee black & white horizontal accent stripe
        BoxPart(cabin, new Vector3(3.5f, .20f, 2.8f), new Vector3(0, 2.32f, 0), Mat(Color.FromHtml("#11151b"), unshaded: true));
        BoxPart(cabin, new Vector3(3.5f, .14f, 2.8f), new Vector3(0, 2.15f, 0), Mat(Color.FromHtml("#f3f5f8"), unshaded: true));
        // Snowy cabin roof
        float sl = 1.85f, ang = Mathf.DegToRad(24f);
        BoxPart(cabin, new Vector3(3.9f, .15f, sl), new Vector3(0, 3.12f, .72f), darkWoodMat, new Vector3(ang, 0, 0));
        BoxPart(cabin, new Vector3(3.96f, .14f, sl + .08f), new Vector3(0, 3.25f, .72f), snowCapMat, new Vector3(ang, 0, 0));
        BoxPart(cabin, new Vector3(3.9f, .15f, sl), new Vector3(0, 3.12f, -.72f), darkWoodMat, new Vector3(-ang, 0, 0));
        BoxPart(cabin, new Vector3(3.96f, .14f, sl + .08f), new Vector3(0, 3.25f, -.72f), snowCapMat, new Vector3(-ang, 0, 0));
        // Lit side window & entrance lantern
        BoxPart(cabin, new Vector3(.82f, .72f, .08f), new Vector3(.92f, 1.55f, -1.36f), warmWinMat);
        BoxPart(cabin, new Vector3(.70f, .08f, .10f), new Vector3(0, 2.28f, -1.42f), lanternMat);
        SignBoard(root, "СУДЬИ", new Vector3(ox, 2.66f, oz1 - .04f), Mathf.Pi, new Vector2(1.95f, .44f), Color.FromHtml("#10141a"), Color.FromHtml("#f3f5f8"), Color.FromHtml("#ffd166"), 32);
    }

    private void BuildOutdoorFlagpole(Vector3 pos, Color primary, Color secondary, Material poleMat)
    {
        var fp = new Node3D { Position = pos };
        AddChild(fp);
        fp.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .05f, BottomRadius = .08f, Height = 8.4f, RadialSegments = 6 }, MaterialOverride = poleMat, Position = new Vector3(0, 4.2f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        fp.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .11f, Height = .22f, RadialSegments = 8, Rings = 4 }, MaterialOverride = Mat(Color.FromHtml("#ffd166"), unshaded: true), Position = new Vector3(0, 8.45f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        BoxPart(fp, new Vector3(1.45f, .92f, .04f), new Vector3(.76f, 7.82f, 0), Mat(primary, unshaded: true));
        BoxPart(fp, new Vector3(1.45f, .24f, .045f), new Vector3(.76f, 7.82f, 0), Mat(secondary, unshaded: true));
    }

    private void BuildFestiveTree(Vector3 pos, float scale, Material snowCapMat, Material lanternMat)
    {
        var tree = new Node3D { Position = pos };
        AddChild(tree);
        var pineA = Mat(Color.FromHtml("#194534"), roughness: .9f);
        var pineB = Mat(Color.FromHtml("#205a42"), roughness: .9f);
        tree.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .20f * scale, BottomRadius = .36f * scale, Height = 2.2f * scale, RadialSegments = 7 }, MaterialOverride = Mat(Color.FromHtml("#4b3222")), Position = new Vector3(0, 1.1f * scale, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        for (int c = 0; c < 4; c++)
        {
            float r = (2.7f - c * .52f) * scale, h = (3.4f - c * .35f) * scale, y = (2.9f + c * 1.9f) * scale;
            tree.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .10f, BottomRadius = r, Height = h, RadialSegments = 8 }, MaterialOverride = c % 2 == 0 ? pineA : pineB, Position = new Vector3(0, y, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            tree.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .14f, BottomRadius = r * .76f, Height = h * .34f, RadialSegments = 8 }, MaterialOverride = snowCapMat, Position = new Vector3(0, y + h * .34f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        Color[] ornaments = { Color.FromHtml("#ef476f"), Color.FromHtml("#ffd166"), Color.FromHtml("#06d6a0"), Color.FromHtml("#73d2de") };
        for (int i = 0; i < 16; i++)
        {
            float t = i / 15f;
            float ang = t * MathF.Tau * 2.5f;
            float r = (2.35f - t * 1.75f) * scale;
            float y = (2.4f + t * 6.9f) * scale;
            var cm = new StandardMaterial3D { AlbedoColor = ornaments[i % ornaments.Length], EmissionEnabled = true, Emission = ornaments[i % ornaments.Length], EmissionEnergyMultiplier = 2.0f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            tree.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .16f * scale, Height = .32f * scale, RadialSegments = 6, Rings = 4 }, MaterialOverride = cm, Position = new Vector3(MathF.Cos(ang) * r, y, MathF.Sin(ang) * r), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        tree.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .32f * scale, Height = .64f * scale, RadialSegments = 8, Rings = 6 }, MaterialOverride = lanternMat, Position = new Vector3(0, 10.6f * scale, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    private void Build(Club home, Club away)
    {
        float GlassTop(float x, float z) => (float)RinkGeometry.GlassTop(x, z);
        // the rubber floor ring between the boards and the stands
        Add(Sweep(new[] { (new P(.2f, -.02f, 0), new P(5, -.02f, 1)) }, 10), Mat(Color.FromHtml("#2a3542"), unshaded: true), "ArenaFloor");
        // Zone predicates for dynamic near-wall cutaway (keep corners/far wall solid so broadcast views stay rich).
        static bool IsNear(float x, float z) => z > HalfW - 2.2f && Math.Abs(x) < HalfL - CornerR + 1.0f;
        static bool IsFar(float x, float z) => z < -(HalfW - 2.2f) && Math.Abs(x) < HalfL - CornerR + 1.0f;
        static bool IsLeft(float x, float z) => x < -(HalfL - 2.5f) && Math.Abs(z) < HalfW - CornerR + 2.0f;
        static bool IsRight(float x, float z) => x > HalfL - 2.5f && Math.Abs(z) < HalfW - CornerR + 2.0f;
        static bool IsOtherWall(float x, float z) => !IsNear(x, z) && !IsFar(x, z) && !IsLeft(x, z) && !IsRight(x, z);
        // advertising on the inner face of the boards, split by wall side so near boards cleanly cut away from low cameras
        var boardTex = Boards(home, away).Texture();
        var adMat = Mat(Colors.White, boardTex, roughness: .5f);
        var adSegs = new[] { (new P(-.004f, .0f, 1), new P(-.004f, 1.07f, 0)) };
        _wallNear.Add(Add(SweepFiltered(adSegs, 12, 10, IsNear), adMat, "ArenaBoardAdsNear"));
        _wallFar.Add(Add(SweepFiltered(adSegs, 12, 10, IsFar), adMat, "ArenaBoardAdsFar"));
        _wallLeft.Add(Add(SweepFiltered(adSegs, 12, 10, IsLeft), adMat, "ArenaBoardAdsLeft"));
        _wallRight.Add(Add(SweepFiltered(adSegs, 12, 10, IsRight), adMat, "ArenaBoardAdsRight"));
        Add(SweepFiltered(adSegs, 12, 10, IsOtherWall), adMat, "ArenaBoardAds");
        BoardLabels(home, away);
        // the aluminium rail along the glass top and the stanchions every ~2.4 m (split by side for cutaway)
        var railMat = Mat(Color.FromHtml("#c3ced6"), roughness: .35f);
        var railSegs = new[] { (new P(.07f, GlassTop, 0), new P(.13f, GlassTop, 1)) };
        _wallNear.Add(Add(SweepFiltered(railSegs, 10, 20, IsNear), railMat, "GlassRailNear"));
        _wallFar.Add(Add(SweepFiltered(railSegs, 10, 20, IsFar), railMat, "GlassRailFar"));
        _wallLeft.Add(Add(SweepFiltered(railSegs, 10, 20, IsLeft), railMat, "GlassRailLeft"));
        _wallRight.Add(Add(SweepFiltered(railSegs, 10, 20, IsRight), railMat, "GlassRailRight"));
        Add(SweepFiltered(railSegs, 10, 20, IsOtherWall), railMat, "GlassRail");
        var postsNear = new List<Transform3D>(); var postsFar = new List<Transform3D>(); var postsLeft = new List<Transform3D>(); var postsRight = new List<Transform3D>(); var postsOther = new List<Transform3D>();
        var ring = Outline(.1f, 20); float acc = 0;
        for (int i = 1; i < ring.Count; i++)
        {
            acc += ring[i].U - ring[i - 1].U; if (acc <= 2.4f) continue; acc = 0;
            if (RinkGeometry.InBenchFront(ring[i].X, ring[i].Z)) continue;
            float top = GlassTop(ring[i].X, ring[i].Z), hgt = top - 1.07f; if (hgt < .05f) continue;
            var xf = new Transform3D(Basis.Identity.Scaled(new Vector3(1, hgt, 1)), new Vector3(ring[i].X, 1.07f + hgt / 2, ring[i].Z));
            if (IsNear(ring[i].X, ring[i].Z)) postsNear.Add(xf);
            else if (IsFar(ring[i].X, ring[i].Z)) postsFar.Add(xf);
            else if (IsLeft(ring[i].X, ring[i].Z)) postsLeft.Add(xf);
            else if (IsRight(ring[i].X, ring[i].Z)) postsRight.Add(xf);
            else postsOther.Add(xf);
        }
        var postMat = Mat(Color.FromHtml("#b7c4cc"), roughness: .4f);
        MultiMeshInstance3D BuildPosts(string name, List<Transform3D> list)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = new Vector3(.05f, 1, .05f) }, InstanceCount = list.Count };
            for (int i = 0; i < list.Count; i++) mm.SetInstanceTransform(i, list[i]);
            var inst = new MultiMeshInstance3D { Name = name, Multimesh = mm, MaterialOverride = postMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(inst); return inst;
        }
        _wallNear.Add(BuildPosts("GlassStanchionsNear", postsNear));
        _wallFar.Add(BuildPosts("GlassStanchionsFar", postsFar));
        _wallLeft.Add(BuildPosts("GlassStanchionsLeft", postsLeft));
        _wallRight.Add(BuildPosts("GlassStanchionsRight", postsRight));
        BuildPosts("GlassStanchions", postsOther);
        // protective netting above the end glass: split left/right so behind-the-net cameras stay clean
        var netC = new Canvas(64, 64, new Color(0, 0, 0, 0));
        for (int i = 0; i < 64; i += 8) { netC.Rect(i, 0, 2, 64, new Color(.08f, .09f, .12f, .55f)); netC.Rect(0, i, 64, 2, new Color(.08f, .09f, .12f, .55f)); }
        float NetTop(float x, float z) => GlassTop(x, z) + 4.9f * Mathf.SmoothStep(HalfL - CornerR * 1.2f, HalfL - CornerR * .5f, Math.Abs(x));
        var netMat = Mat(new Color(1, 1, 1, .5f), netC.Texture(), unshaded: true, transparent: true); netMat.Uv1Scale = new Vector3(1, 22, 1);
        var netSegs = new[] { (new P(.1f, GlassTop, 0), new P(.1f, NetTop, 1)) };
        _wallLeft.Add(Add(SweepFiltered(netSegs, 10 / 160f, 20, (x, _) => x < 0), netMat, "EndNettingLeft"));
        _wallRight.Add(Add(SweepFiltered(netSegs, 10 / 160f, 20, (x, _) => x >= 0), netMat, "EndNettingRight"));
        // the stands: wall, LED ribbon, lower crowd, rail, VIP boxes, ledge, upper crowd, back wall, roof
        Add(Sweep(new[] { (new P(5, -.02f, 0), new P(5, 1.4f, 1)) }, 20), Mat(Color.FromHtml("#0d1620"), unshaded: true), "StandsWall");
        _ribbon = Mat(Colors.White, Ribbon(home, away).Texture(), unshaded: true);
        Add(Sweep(new[] { (new P(5, 1.4f, 0), new P(5.2f, 1.9f, 1)) }, 20), _ribbon, "LedRibbon");
        var lower = Crowd(1024, 256, home, 5, 11, .08).Texture(); var upper = Crowd(1024, 256, home, 9, 11, .18).Texture(); CrowdTiers = 2;
        Add(Sweep(new[] { (new P(5.2f, 1.9f, 1), new P(12.6f, 6.9f, 0)) }, 20, 20), Mat(new Color(.60f, .64f, .72f), lower, unshaded: true), "CrowdLower");
        Add(Sweep(new[] { (new P(12.6f, 6.9f, 0), new P(12.6f, 7.25f, 0)), (new P(12.6f, 7.25f, 0), new P(12.9f, 7.25f, 0)) }, 20, 20), Mat(Color.FromHtml("#223040"), unshaded: true), "TierRail");
        Add(Sweep(new[] { (new P(12.9f, 7.25f, 0), new P(12.9f, 8.75f, 1)) }, 10, 20), Mat(new Color(.82f, .82f, .84f), Suites(1024, 64, home).Texture(), unshaded: true), "VipBoxes");
        Add(Sweep(new[] { (new P(12.9f, 8.75f, 0), new P(13.5f, 8.75f, 1)) }, 20, 20), Mat(Color.FromHtml("#141e2a"), unshaded: true), "TierLedge");
        Add(Sweep(new[] { (new P(13.5f, 8.75f, 1), new P(21, 13.6f, 0)) }, 20, 20), Mat(new Color(.46f, .50f, .58f), upper, unshaded: true), "CrowdUpper");
        Add(Sweep(new[] { (new P(21, 13.6f, 0), new P(21, 22, 1)) }, 20, 20), Mat(Color.FromHtml("#0a121c"), unshaded: true), "BackWall");
        var roof = Mat(Color.FromHtml("#05090f"), unshaded: true); roof.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        _roof.Add(Add(Sweep(new[] { (new P(21, 22, 0), new P(-CornerR + .5f, 23.5f, 1)) }, 20, 20), roof, "Roof"));

        // Framed tunnel entrance portals & clear bench/penalty/officials signage inside the indoor bowl
        BuildIndoorPortalsAndSigns(home, away);

        // Championship / club rafters banners hanging high under the roof (hidden with roof/rigs on overhead cameras)
        BuildIndoorBanners(home, away);
        // two lighting rigs (catwalks and rows of lamps) and the glow round every lamp
        var rigMat = Mat(Color.FromHtml("#141b24"), unshaded: true); var lampMat = Mat(Color.FromHtml("#fff6e0"), unshaded: true);
        bool mobile = OS.HasFeature("mobile");
        var glowMat = mobile ? null : new StandardMaterial3D { AlbedoTexture = Glow(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = false, AlbedoColor = new Color(1, 1, 1, .8f) };
        var lampMesh = new BoxMesh { Size = new Vector3(.7f, .04f, .42f) }; var glowMesh = mobile ? null : new QuadMesh { Size = new Vector2(3.2f, 3.2f) };
        foreach (float z in new[] { -7.5f, 7.5f })
        {
            Rig(Add(new BoxMesh { Size = new Vector3(HalfL * 1.8f, .06f, 1) }, rigMat)).Position = new Vector3(0, 19.2f, z);
            for (float x = -HalfL * .85f; x <= HalfL * .85f + .01f; x += HalfL * .85f / 5)
            {
                foreach (float dz in new[] { -.26f, .26f }) Rig(Add(lampMesh, lampMat)).Position = new Vector3(x, 19.13f, z + dz);
                if (glowMesh != null && glowMat != null) Rig(Add(glowMesh, glowMat)).Position = new Vector3(x, 19.05f, z);
            }
        }
        foreach (float x in new[] { -HalfL * .55f, 0, HalfL * .55f }) Rig(Add(new BoxMesh { Size = new Vector3(.5f, .06f, 15.9f) }, rigMat)).Position = new Vector3(x, 19.25f, 0);
        BuildScoreboard(home, away);
    }

    /// <summary>Lit framed portals over both team tunnels + clear signage for penalty boxes, timekeeper desk & officials.</summary>
    private void BuildIndoorPortalsAndSigns(Club home, Club away)
    {
        var frameMat = Mat(Color.FromHtml("#151c26"), roughness: .55f);
        var warmLed = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#fff3cf"), EmissionEnabled = true, Emission = Color.FromHtml("#ffdc96"), EmissionEnergyMultiplier = 1.9f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };

        // Team tunnel portals (-Z)
        for (int side = 0; side < 2; side++)
        {
            var club = side == 0 ? home : away;
            string role = side == 0 ? "ХОЗЯЕВА" : "ГОСТИ";
            float gx = (float)MatchIntro.TunnelGapX(side);
            float pz = -(HalfW + 5.02f);
            var accentMat = Mat(club.Primary, unshaded: true);
            var portal = new Node3D { Name = "TunnelPortal_" + role };
            AddChild(portal);
            foreach (int sx in new[] { -1, 1 })
            {
                BoxPart(portal, new Vector3(.22f, 2.50f, .24f), new Vector3(gx + sx * .78f, 1.25f, pz + .06f), frameMat);
                BoxPart(portal, new Vector3(.08f, 2.38f, .28f), new Vector3(gx + sx * .72f, 1.19f, pz + .08f), accentMat);
            }
            BoxPart(portal, new Vector3(1.92f, .24f, .30f), new Vector3(gx, 2.48f, pz + .08f), frameMat);
            BoxPart(portal, new Vector3(1.36f, .06f, .10f), new Vector3(gx, 2.32f, pz + .14f), warmLed);
            SignBoard(portal, $"{role} · {club.Short.ToUpperInvariant()}", new Vector3(gx, 2.86f, pz + .14f), 0, new Vector2(3.1f, .48f), Color.FromHtml("#0c131d"), club.Primary, club.Secondary, 32, doubleSided: false);
        }

        // Near-side penalty boxes, timekeeper desk & officials portal (+Z, cutaway-safe!)
        var near = new Node3D { Name = "IndoorNearSignage" };
        AddChild(near);
        _wallNear.Add(near);
        for (int i = 0; i < 2; i++)
        {
            float bx = (i == 0 ? -1 : 1) * 4.75f;
            var club = i == 0 ? home : away;
            SignBoard(near, "ШТРАФ", new Vector3(bx, 1.62f, HalfW + 1.98f), Mathf.Pi, new Vector2(2.0f, .36f), Color.FromHtml("#121820"), club.Primary, Color.FromHtml("#ffd166"), 28);
        }
        SignBoard(near, "ВРЕМЯ · СЕКРЕТАРЬ", new Vector3(0, 1.24f, HalfW + 1.30f), Mathf.Pi, new Vector2(2.25f, .32f), Color.FromHtml("#0f1722"), Color.FromHtml("#229ed9"), Colors.White, 24);
        float ox = (float)MatchIntro.OfficialsDoorX;
        float oz = HalfW + 5.00f;
        foreach (int sx in new[] { -1, 1 })
            BoxPart(near, new Vector3(.18f, 2.42f, .20f), new Vector3(ox + sx * .76f, 1.21f, oz - .04f), frameMat);
        BoxPart(near, new Vector3(1.78f, .22f, .24f), new Vector3(ox, 2.40f, oz - .04f), frameMat);
        BoxPart(near, new Vector3(1.22f, .06f, .10f), new Vector3(ox, 2.26f, oz - .10f), warmLed);
        SignBoard(near, "СУДЬИ", new Vector3(ox, 2.74f, oz - .08f), Mathf.Pi, new Vector2(1.85f, .40f), Color.FromHtml("#0f141a"), Color.FromHtml("#f3f5f8"), Color.FromHtml("#ffd166"), 30, doubleSided: false);
    }

    /// <summary>Vertical club & league banners hanging from the rafters high above the stands.</summary>
    private void BuildIndoorBanners(Club home, Club away)
    {
        float[] xs = { -18f, -9f, 0f, 9f, 18f };
        var rodMat = Mat(Color.FromHtml("#3c4654"), roughness: .5f);
        foreach (float zSign in new[] { -1f, 1f })
        {
            float z = zSign * (HalfW + 12.2f);
            float rotY = zSign < 0 ? 0f : Mathf.Pi;
            for (int i = 0; i < xs.Length; i++)
            {
                Color bg = i == 2 ? Color.FromHtml("#182230") : (i % 2 == 0 ? home.Primary : home.Primary.Darkened(.32f));
                Color ac = i == 2 ? Color.FromHtml("#f5b942") : home.Secondary;
                string txt = i == 2 ? League : (i == 0 || i == 4 ? home.Short.ToUpperInvariant() : "★");
                var root = new Node3D { Position = new Vector3(xs[i], 16.4f, z), Rotation = new Vector3(0, rotY, 0) };
                AddChild(root);
                _rigs.Add(root);
                BoxPart(root, new Vector3(1.75f, .10f, .10f), new Vector3(0, 1.55f, 0), rodMat);
                BoxPart(root, new Vector3(1.55f, 3.0f, .04f), Vector3.Zero, Mat(bg, unshaded: true));
                BoxPart(root, new Vector3(1.55f, .24f, .05f), new Vector3(0, -1.25f, 0), Mat(ac, unshaded: true));
                root.AddChild(new Label3D { Text = txt, Font = UiTheme.Bold, FontSize = i == 2 ? 48 : 38, PixelSize = .012f, Modulate = ac, OutlineSize = 0, Shaded = false, Position = new Vector3(0, .15f, .04f) });
            }
        }
        _ = away; // reserved for future rivalry banner sets
    }

    /// <summary>The words of the board panels (league, home club, the author's Telegram, away club, YouTube), 2.4 m each, facing the ice.</summary>
    private void BoardLabels(Club home, Club away)
    {
        var ring = Outline(-.05f, 20); float total = ring[^1].U;
        var words = new (string Text, Color Tone)[] { (League, Color.FromHtml("#c8243a")), (home.Name.ToUpperInvariant(), home.Primary), ("t.me/kokochuna", Color.FromHtml("#229ed9")), (away.Name.ToUpperInvariant(), away.Primary), ("@kokochuna", Color.FromHtml("#ff0033")) };
        for (float uc = 1.2f; uc < total; uc += 2.4f)
        {
            int k = (int)MathF.Round((uc - 1.2f) / 2.4f) % 5; var (text, tone) = words[k];
            int i = 1; while (i < ring.Count - 1 && ring[i].U < uc) i++;
            var a = ring[i - 1]; var b = ring[i]; float t = (uc - a.U) / Math.Max(1e-4f, b.U - a.U);
            float x = Mathf.Lerp(a.X, b.X, t), z = Mathf.Lerp(a.Z, b.Z, t), nx = Mathf.Lerp(a.Nx, b.Nx, t), nz = Mathf.Lerp(a.Nz, b.Nz, t);
            var label = new Label3D { Text = text, Font = UiTheme.Bold, FontSize = 72, PixelSize = .0056f, Modulate = tone, OutlineSize = 0, Shaded = false, DoubleSided = false,
                Width = 520, AutowrapMode = TextServer.AutowrapMode.Off, Position = new Vector3(x, .6f, z), FixedSize = false };
            // Label3D faces +z; turn it to face the ice (−normal)
            label.Rotation = new Vector3(0, Mathf.Atan2(-nx, -nz), 0);
            // a long name shrinks to fit the 2.4 m panel
            float est = text.Length * 72 * .62f * label.PixelSize; if (est > 2.1f) label.PixelSize *= 2.1f / est;
            AddChild(label); BoardAdCount++;
            if (z > HalfW - 2.2f && Math.Abs(x) < HalfL - CornerR + 1.0f) _wallNear.Add(label);
            else if (z < -(HalfW - 2.2f) && Math.Abs(x) < HalfL - CornerR + 1.0f) _wallFar.Add(label);
            else if (x < -(HalfL - 2.5f) && Math.Abs(z) < HalfW - CornerR + 2.0f) _wallLeft.Add(label);
            else if (x > HalfL - 2.5f && Math.Abs(z) < HalfW - CornerR + 2.0f) _wallRight.Add(label);
        }
    }

    /// <summary>The scoreboard cube over centre ice: four screens with the clubs, LED rings, the lower drum, the hoist.</summary>
    private void BuildScoreboard(Club home, Club away)
    {
        var frame = Mat(Color.FromHtml("#1a1f27"), roughness: .6f);
        var root = new Node3D { Name = "Scoreboard" }; AddChild(root); _scoreboard.Add(root);
        var cube = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(6.4f, 3.4f, 4.4f) }, MaterialOverride = frame, Position = new Vector3(0, 15.5f, 0) }; root.AddChild(cube);
        var screen = new Canvas(512, 256, Color.FromHtml("#05080d"));
        screen.Rect(16, 60, 230, 120, home.Primary); screen.Rect(266, 60, 230, 120, away.Primary);
        var screenMat = Mat(Colors.White, screen.Texture(), unshaded: true);
        // the four screens: ±x faces 4.4 m wide, ±z faces 6.4 m wide
        foreach (var (pos, rotY, width) in new (Vector3, float, float)[] { (new(0, 15.5f, 2.205f), 0, 6.3f), (new(0, 15.5f, -2.205f), Mathf.Pi, 6.3f), (new(3.205f, 15.5f, 0), Mathf.Pi / 2, 4.3f), (new(-3.205f, 15.5f, 0), -Mathf.Pi / 2, 4.3f) })
        {
            var face = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(width, 3.25f) }, MaterialOverride = screenMat, Position = pos, Rotation = new Vector3(0, rotY, 0) }; root.AddChild(face);
            var dir = new Vector3(Mathf.Sin(rotY), 0, Mathf.Cos(rotY)); var side = new Vector3(Mathf.Cos(rotY), 0, -Mathf.Sin(rotY));
            Label3D Text(string s, Vector3 at, int size, Color col)
            {
                var l = new Label3D { Text = s, Font = UiTheme.Bold, FontSize = size, PixelSize = .01f * width / 6.3f, Modulate = col, OutlineSize = 0, Shaded = false,
                    Position = at + dir * .02f, Rotation = new Vector3(0, rotY, 0) };
                root.AddChild(l); return l;
            }
            // each club's block: its short name over its goals; the league over them, the period and clock under them
            Text(home.Short.ToUpperInvariant(), pos - side * width * .25f + Vector3.Up * .55f, 38, Colors.White);
            Text(away.Short.ToUpperInvariant(), pos + side * width * .25f + Vector3.Up * .55f, 38, Colors.White);
            _scoreHome.Add(Text(Goals(_score.H), pos - side * width * .25f - Vector3.Up * .2f, 70, Colors.White));
            _scoreAway.Add(Text(Goals(_score.A), pos + side * width * .25f - Vector3.Up * .2f, 70, Colors.White));
            Text(League, pos + Vector3.Up * 1.25f, 36, Color.FromHtml("#9fb6c4"));
            _clock.Add(Text(_score.Clock, pos - Vector3.Up * 1.25f, 30, Color.FromHtml("#f5b942")));
        }
        var ledC = new Canvas(512, 32, home.Primary);
        for (int x = 0; x < 512; x += 4) ledC.Rect(x, 0, 1, 32, new Color(1, 1, 1, .14f));
        for (int k = 0; k < 6; k++) ledC.Rect(k * 85 + 20, 10, 40, 12, k % 2 == 0 ? Colors.White : home.Secondary);
        _led = Mat(Colors.White, ledC.Texture(), unshaded: true); _led.Uv1Scale = new Vector3(2, 1, 1);
        foreach (float y in new[] { 17.45f, 13.55f }) root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(6.6f, .42f, 4.6f) }, MaterialOverride = _led, Position = new Vector3(0, y, 0) });
        var drum = new Canvas(256, 64, Color.FromHtml("#05080d")); drum.Rect(0, 0, 256, 6, home.Primary); drum.Rect(0, 58, 256, 6, home.Primary);
        root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 2.1f, BottomRadius = 2.1f, Height = 1, RadialSegments = 8, CapTop = false, CapBottom = false }, MaterialOverride = Mat(Colors.White, drum.Texture(), unshaded: true), Position = new Vector3(0, 12.75f, 0) });
        root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .06f, BottomRadius = .06f, Height = 4.6f, RadialSegments = 6 }, MaterialOverride = frame, Position = new Vector3(0, 19.9f, 0) });
    }

    private (int H, int A, string Clock) _score = (-1, -1, "ХОККЕЙ"); // no score until a live match sets one (replays keep the clubs only)
    private static string Goals(int n) => n < 0 ? "" : n.ToString();
    private readonly List<Label3D> _scoreHome = new(), _scoreAway = new(), _clock = new();
    /// <summary>The live score on the four screens (kept over a re-dress).</summary>
    internal void SetScore(int home, int away, string clock)
    {
        if (_score == (home, away, clock)) return;
        _score = (home, away, clock);
        foreach (var l in _scoreHome) l.Text = Goals(home);
        foreach (var l in _scoreAway) l.Text = Goals(away);
        foreach (var l in _clock) l.Text = clock;
    }
    internal string ScoreText => _scoreHome.Count > 0 ? $"{_scoreHome[0].Text}:{_scoreAway[0].Text} {_clock[0].Text}" : "";

    /// <summary>tick(): the ribbon and the LED rings scroll.</summary>
    internal void Tick(double seconds)
    {
        if (_ribbon != null) _ribbon.Uv1Offset = new Vector3((float)(seconds * .045 % 1), 0, 0);
        if (_led != null) _led.Uv1Offset = new Vector3((float)(seconds * .06 % 1), 0, 0);
    }

    private bool _showRoof = true, _showRigs = true, _showScoreboard = true, _viewInit;
    private int _viewFrame;
    /// <summary>view(): hides roof/rigs/scoreboard and cuts away whichever boards/glass sit between the camera and the ice.</summary>
    internal void View(Camera3D camera)
    {
        if (!camera.IsInsideTree()) return;
        var pos = camera.GlobalPosition;
        float y = pos.Y;
        if (_scoreboard.Count > 0)
        {
            bool wantRoof = y < 21.5f, wantRigs = y < 19f;
            if (!_viewInit || wantRoof != _showRoof) { _showRoof = wantRoof; foreach (var n in _roof) n.Visible = wantRoof; }
            if (!_viewInit || wantRigs != _showRigs) { _showRigs = wantRigs; foreach (var n in _rigs) n.Visible = wantRigs; }
            if (!_viewInit || !OS.HasFeature("mobile") || (++_viewFrame & 3) == 0)
            {
                bool show = wantRigs && !Blocks(camera);
                if (!_viewInit || show != _showScoreboard) { _showScoreboard = show; foreach (var n in _scoreboard) n.Visible = show; }
            }
            _viewInit = true;
        }
        // Only cut away a wall when the camera is actually outside/behind it; keep all four boards & glass
        // completely visible during inside-the-rink animations, intros, goal celebrations, and close-up replays.
        bool near = pos.Z > HalfW - 0.5f && y < 30f;
        bool far = pos.Z < -(HalfW - 0.5f) && y < 30f;
        bool left = pos.X < -(HalfL - 0.5f) && y < 26f;
        bool right = pos.X > HalfL - 0.5f && y < 26f;
        if (near != _cutNear || far != _cutFar || left != _cutLeft || right != _cutRight)
        {
            _cutNear = near; _cutFar = far; _cutLeft = left; _cutRight = right;
            foreach (var n in _wallNear) n.Visible = !near;
            foreach (var n in _wallFar) n.Visible = !far;
            foreach (var n in _wallLeft) n.Visible = !left;
            foreach (var n in _wallRight) n.Visible = !right;
            WallCutawayChanged?.Invoke(near, far, left, right);
        }
    }
    internal static bool Blocks(Camera3D camera)
    {
        var origin = camera.GlobalPosition;
        if (origin.Y < BoardBox.Position.Y - 6) return false; // from below it hides nothing but the roof
        for (int i = 0; i <= 20; i++)
            for (int j = 0; j <= 10; j++)
            {
                var pt = new Vector3(-HalfL + i * HalfL * 2 / 20, 0, -HalfW + j * HalfW * 2 / 10);
                if (!camera.IsPositionInFrustum(pt)) continue;
                if (RayHitsBox(origin, (pt - origin).Normalized(), BoardBox)) return true;
            }
        return false;
    }
    internal static bool RayHitsBox(Vector3 o, Vector3 d, Aabb box)
    {
        float tmin = 0, tmax = float.MaxValue; var min = box.Position; var max = box.End;
        for (int a = 0; a < 3; a++)
        {
            float oa = o[a], da = d[a], lo = min[a], hi = max[a];
            if (Math.Abs(da) < 1e-8f) { if (oa < lo || oa > hi) return false; continue; }
            float t1 = (lo - oa) / da, t2 = (hi - oa) / da; if (t1 > t2) (t1, t2) = (t2, t1);
            tmin = Math.Max(tmin, t1); tmax = Math.Min(tmax, t2); if (tmin > tmax) return false;
        }
        return true;
    }

    /// <summary>Checks for the smoke run: the ring geometry closes, the crowd is painted, the ray test agrees with geometry.</summary>
    internal static void SelfCheck()
    {
        var ring = Outline(0); if (Math.Abs(ring[0].X - ring[^1].X) > 1e-4 || Math.Abs(ring[^1].U - (2 * (RinkGeometry.Length + RinkGeometry.Width) - 8 * RinkGeometry.Corner + 2 * Math.PI * RinkGeometry.Corner)) > .05)
            throw new Exception("Arena outline does not close round the rink");
        var crowd = Crowd(256, 64, DefaultHome, 5, 11, .08); int shirts = 0;
        for (int y = 0; y < 64; y += 2) for (int x = 0; x < 256; x += 2) if (crowd.At(x, y).IsEqualApprox(DefaultHome.Primary)) shirts++;
        if (shirts < 20) throw new Exception("Crowd texture is empty");
        if (!RayHitsBox(new Vector3(0, 30, 0), Vector3.Down, BoardBox) || RayHitsBox(new Vector3(0, 30, 10), Vector3.Down, BoardBox)) throw new Exception("Scoreboard ray test");
        var mesh = Sweep(new[] { (new P(5, 0, 0), new P(5, 1, 1)) }, 10);
        if (mesh.GetSurfaceCount() != 1 || mesh.SurfaceGetArrayLen(0) != Outline(5).Count * 2) throw new Exception("Arena sweep mesh");
    }
}
