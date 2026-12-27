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
        // Wide snowy field surrounding the rink
        var snowMat = Mat(lightSky ? Color.FromHtml("#eef5fb") : Color.FromHtml("#bfd0e0"), roughness: .92f);
        var field = new MeshInstance3D { Name = "SnowField", Mesh = new PlaneMesh { Size = new Vector2(210, 170) }, MaterialOverride = snowMat, Position = new Vector3(0, -.04f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(field);

        // Low winter snowbanks hugging the outer perimeter outside the boards
        var bankMat = Mat(lightSky ? Color.FromHtml("#f6faff") : Color.FromHtml("#cbd9e7"), roughness: .95f);
        Add(Sweep(new[] { (new P(.25f, -.03f, 0), new P(5.2f, .05f, 1)), (new P(5.2f, .05f, 0), new P(11.5f, .95f, 1)) }, 12), bankMat, "SnowBanks");

        // Crisp sky dome (daytime alpine blue for Light New Year, twilight winter blue for Dark New Year)
        var skyTop = lightSky ? Color.FromHtml("#4b86c6") : Color.FromHtml("#0b1d38");
        var skyMid = lightSky ? Color.FromHtml("#a5ccef") : Color.FromHtml("#1c3a60");
        var skyHor = lightSky ? Color.FromHtml("#f0e8df") : Color.FromHtml("#6c524a");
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

        // Far-side rustic wooden outdoor bleachers (low so they frame the pine forest & sky cleanly)
        var woodMat = Mat(Color.FromHtml("#4d3826"), roughness: .88f);
        var snowCapMat = Mat(lightSky ? Color.FromHtml("#f8fbff") : Color.FromHtml("#dbe6f2"), roughness: .9f);
        var farStand = new MeshInstance3D { Name = "OutdoorStandsFar", Mesh = new BoxMesh { Size = new Vector3(44, 3.2f, 6.5f) }, MaterialOverride = woodMat, Position = new Vector3(0, 1.5f, -(HalfW + 8.6f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(farStand);
        for (int tier = 0; tier < 3; tier++)
        {
            var bench = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(42, .45f, 1.5f) }, MaterialOverride = Mat(tier % 2 == 0 ? home.Primary.Darkened(.45f) : Color.FromHtml("#3c2b1c")), Position = new Vector3(0, .8f + tier * .95f, -(HalfW + 6.4f + tier * 1.9f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(bench);
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(42, .12f, 1.55f) }, MaterialOverride = snowCapMat, Position = new Vector3(0, 1.06f + tier * .95f, -(HalfW + 6.4f + tier * 1.9f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        CrowdTiers = 1;

        // Festive boards & low glass trim (matches cutaway zones so cameras along boards stay crystal clear!)
        static bool IsNear(float x, float z) => z > HalfW - 2.2f && Math.Abs(x) < HalfL - CornerR + 1.0f;
        static bool IsFar(float x, float z) => z < -(HalfW - 2.2f) && Math.Abs(x) < HalfL - CornerR + 1.0f;
        static bool IsLeft(float x, float z) => x < -(HalfL - 2.5f) && Math.Abs(z) < HalfW - CornerR + 2.0f;
        static bool IsRight(float x, float z) => x > HalfL - 2.5f && Math.Abs(z) < HalfW - CornerR + 2.0f;
        static bool IsOtherWall(float x, float z) => !IsNear(x, z) && !IsFar(x, z) && !IsLeft(x, z) && !IsRight(x, z);
        var boardsTex = Boards(home, away).Texture();
        var boardsMat = Mat(Colors.White, boardsTex, unshaded: true);
        float bh = (float)RinkGeometry.BoardsHeight;
        var bSegs = new[] { (new P(.01f, 0, 1), new P(.01f, bh, 0)) };
        var bNear = Add(SweepFiltered(bSegs, 12, 14, IsNear), boardsMat, "OutBoardsNear"); _wallNear.Add(bNear);
        var bFar = Add(SweepFiltered(bSegs, 12, 14, IsFar), boardsMat, "OutBoardsFar"); _wallFar.Add(bFar);
        var bLeft = Add(SweepFiltered(bSegs, 12, 14, IsLeft), boardsMat, "OutBoardsLeft"); _wallLeft.Add(bLeft);
        var bRight = Add(SweepFiltered(bSegs, 12, 14, IsRight), boardsMat, "OutBoardsRight"); _wallRight.Add(bRight);
        Add(SweepFiltered(bSegs, 12, 14, IsOtherWall), boardsMat, "OutBoardsCorner");
        BoardLabels(home, away);

        // Snow-dusted pine forest ringing the outdoor stadium
        var pineDark = Mat(Color.FromHtml("#1c3f30"), roughness: .9f);
        var pineMid = Mat(Color.FromHtml("#24523d"), roughness: .9f);
        var trunkMat = Mat(Color.FromHtml("#4b3222"), roughness: .92f);
        var rng = Rng(20261225);
        int treeCount = mobile ? 26 : 38;
        for (int i = 0; i < treeCount; i++)
        {
            double ang = i / (double)treeCount * Math.Tau + (rng() - .5) * .08;
            float rx = HalfL + 16f + (float)rng() * 18f;
            float rz = HalfW + 16f + (float)rng() * 14f;
            float tx = (float)Math.Cos(ang) * rx, tz = (float)Math.Sin(ang) * rz;
            // Keep the main broadcast camera corridor on +Z clear
            if (tz > HalfW + 12f && Math.Abs(tx) < 28f) continue;
            float scale = .85f + (float)rng() * .95f;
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

        // 4 corner stadium floodlight towers + glowing warm lamp banks
        var poleMat = Mat(Color.FromHtml("#2a323b"), roughness: .65f);
        var lampMat = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#fff3cf"), EmissionEnabled = true, Emission = Color.FromHtml("#ffdc96"), EmissionEnergyMultiplier = 2.6f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var towerPos = new[]
        {
            new Vector3(-(HalfL + 5.5f), 0, -(HalfW + 5.5f)),
            new Vector3(HalfL + 5.5f, 0, -(HalfW + 5.5f)),
            new Vector3(-(HalfL + 5.5f), 0, HalfW + 5.5f),
            new Vector3(HalfL + 5.5f, 0, HalfW + 5.5f),
        };
        foreach (var tp in towerPos)
        {
            var tower = new Node3D { Position = tp };
            tower.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .20f, BottomRadius = .32f, Height = 16.5f, RadialSegments = 8 }, MaterialOverride = poleMat, Position = new Vector3(0, 8.25f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            var head = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(3.4f, 1.35f, .4f) }, MaterialOverride = poleMat, Position = new Vector3(0, 16.2f, 0), Rotation = new Vector3(-.25f, Mathf.Atan2(-tp.X, -tp.Z), 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            tower.AddChild(head);
            head.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(3.0f, 1.0f, .08f) }, MaterialOverride = lampMat, Position = new Vector3(0, 0, .21f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            AddChild(tower);
        }

        // Festive twinkling garland lights strung along the far-side pine line above the bleachers
        Color[] bulbColors = { Color.FromHtml("#ffd166"), Color.FromHtml("#ef476f"), Color.FromHtml("#06d6a0"), Color.FromHtml("#73d2de") };
        for (int i = 0; i < 18; i++)
        {
            float u = i / 17f;
            float gx = Mathf.Lerp(-(HalfL - 2f), HalfL - 2f, u);
            float gy = 6.2f - MathF.Abs(MathF.Sin(u * MathF.PI * 3f)) * 1.15f;
            var col = bulbColors[i % bulbColors.Length];
            var bm = new StandardMaterial3D { AlbedoColor = col, EmissionEnabled = true, Emission = col, EmissionEnergyMultiplier = 2.2f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .19f, Height = .38f, RadialSegments = 8, Rings = 4 }, MaterialOverride = bm, Position = new Vector3(gx, gy, -(HalfW + 5.6f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }

        // Outdoor classic scoreboard tower positioned behind the far boards (never obstructs center ice!)
        var sbRoot = new Node3D { Name = "OutdoorScoreboard", Position = new Vector3(0, 8.8f, -(HalfW + 12.2f)) };
        AddChild(sbRoot);
        sbRoot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(11.4f, 4.4f, .6f) }, MaterialOverride = Mat(Color.FromHtml("#121a22"), roughness: .7f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        sbRoot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(11.8f, .35f, .75f) }, MaterialOverride = snowCapMat, Position = new Vector3(0, 2.3f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        foreach (float sx in new[] { -4.4f, 4.4f })
            sbRoot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .22f, BottomRadius = .28f, Height = 9.0f, RadialSegments = 8 }, MaterialOverride = poleMat, Position = new Vector3(sx, -4.5f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Label3D SText(string s, Vector3 at, int size, Color col)
        {
            var l = new Label3D { Text = s, Font = UiTheme.Bold, FontSize = size, PixelSize = .018f, Modulate = col, OutlineSize = 0, Shaded = false, Position = at };
            sbRoot.AddChild(l); return l;
        }
        SText("ЗИМНЯЯ КЛАССИКА", new(0, 1.55f, .34f), 32, Color.FromHtml("#ffd166"));
        SText(home.Short.ToUpperInvariant(), new(-3.1f, .45f, .34f), 42, home.Secondary);
        SText(away.Short.ToUpperInvariant(), new(3.1f, .45f, .34f), 42, away.Secondary);
        _scoreHome.Add(SText(Goals(_score.H), new(-3.1f, -.75f, .34f), 68, Colors.White));
        _scoreAway.Add(SText(Goals(_score.A), new(3.1f, -.75f, .34f), 68, Colors.White));
        _clock.Add(SText(_score.Clock, new(0, -1.55f, .34f), 32, Color.FromHtml("#ffd166")));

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
        Add(Sweep(new[] { (new P(5.2f, 1.9f, 1), new P(12.6f, 6.9f, 0)) }, 20, 20), Mat(new Color(.52f, .56f, .64f), lower, unshaded: true), "CrowdLower");
        Add(Sweep(new[] { (new P(12.6f, 6.9f, 0), new P(12.6f, 7.25f, 0)), (new P(12.6f, 7.25f, 0), new P(12.9f, 7.25f, 0)) }, 20, 20), Mat(Color.FromHtml("#1a2430"), unshaded: true), "TierRail");
        Add(Sweep(new[] { (new P(12.9f, 7.25f, 0), new P(12.9f, 8.75f, 1)) }, 10, 20), Mat(new Color(.72f, .74f, .78f), Suites(1024, 64, home).Texture(), unshaded: true), "VipBoxes");
        Add(Sweep(new[] { (new P(12.9f, 8.75f, 0), new P(13.5f, 8.75f, 1)) }, 20, 20), Mat(Color.FromHtml("#101822"), unshaded: true), "TierLedge");
        Add(Sweep(new[] { (new P(13.5f, 8.75f, 1), new P(21, 13.6f, 0)) }, 20, 20), Mat(new Color(.38f, .42f, .50f), upper, unshaded: true), "CrowdUpper");
        Add(Sweep(new[] { (new P(21, 13.6f, 0), new P(21, 22, 1)) }, 20, 20), Mat(Color.FromHtml("#070d15"), unshaded: true), "BackWall");
        var roof = Mat(Color.FromHtml("#05090f"), unshaded: true); roof.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        _roof.Add(Add(Sweep(new[] { (new P(21, 22, 0), new P(-CornerR + .5f, 23.5f, 1)) }, 20, 20), roof, "Roof"));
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
