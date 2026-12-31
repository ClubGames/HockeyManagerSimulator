using System;
using System.Collections.Generic;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// arenaShow.ts — the arena show of the 3D match: laser beams from the lighting rigs and the corners of the bowl sweeping
/// over the ice (and their dots on it), a projection on the ice (rings and rays in the clubs' colours, as arenas do
/// before the game), two follow spots, and the crowd's phone lights and camera flashes twinkling in the stands.
/// Everything additive, unlit and cheap (a handful of draw calls): on for the teams' entrance (MatchIntro.Show).
/// World metres, origin at centre ice, +y up.
/// </summary>
internal sealed partial class ArenaShow : Node3D
{
    private static readonly float HL = (float)RinkGeometry.Length / 2, HW = (float)RinkGeometry.Width / 2, CR = (float)RinkGeometry.Corner;
    private sealed class Beam { internal Node3D Pivot = null!; internal ShaderMaterial Mat = null!; internal MeshInstance3D Dot = null!; internal ShaderMaterial DotMat = null!; internal Vector3 Head; internal float Seed; }
    private readonly List<Beam> _beams = new();
    private readonly List<Node3D> _cones = new();
    private ShaderMaterial _coneMat = null!, _projMat = null!, _flashMat = null!;
    private MeshInstance3D _proj = null!; private MultiMeshInstance3D _flashes = null!;
    internal float Level { get; private set; }
    internal int BeamCount => _beams.Count;

    private const string BeamShader = @"shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform vec3 color = vec3(1.0);
uniform float opacity = 0.0;
void fragment() { float a = opacity * (1.0 - UV.y * 0.55); ALBEDO = color * a; ALPHA = a; }";
    private const string DotShader = @"shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform vec3 color = vec3(1.0);
uniform float opacity = 0.0;
void fragment() { float a = opacity * smoothstep(0.5, 0.15, length(UV - vec2(0.5))); ALBEDO = color * a; ALPHA = a; }";
    private static string ProjShader => @"shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform float time = 0.0;
uniform float level = 0.0;
uniform vec3 home_c = vec3(1.0);
uniform vec3 away_c = vec3(1.0);
uniform float team = -1.0;
uniform vec2 focus = vec2(0.0);
varying vec2 p;
void vertex() { p = VERTEX.xz; }
void fragment() {
  vec2 q = abs(p) - vec2(" + F(HL - CR) + ", " + F(HW - CR) + @");
  float inside = 1.0 - smoothstep(-0.4, 0.0, length(max(q, 0.0)) - " + F(CR) + @");
  float r = length(p), ang = atan(p.y, p.x);
  float rings = smoothstep(0.75, 1.0, sin(r * 1.1 - time * 5.0)) * smoothstep(34.0, 4.0, r);
  float rays = smoothstep(0.85, 1.0, sin(ang * 10.0 + time * 1.3 + r * 0.05)) * smoothstep(2.0, 10.0, r);
  float sweep = smoothstep(0.92, 1.0, sin(p.x * 0.35 - time * 3.0));
  vec3 colA = team < -0.5 ? mix(home_c, away_c, step(0.0, p.x)) : (team < 0.5 ? home_c : away_c);
  vec3 col = colA * (rings * 0.9 + rays * 0.55) + vec3(0.75, 0.9, 1.0) * sweep * 0.35;
  float spot = smoothstep(7.0, 1.5, length(p - focus)) * step(-0.5, team);
  col += vec3(1.0, 0.97, 0.9) * spot * 0.55;
  float a = level * inside * 0.8;
  ALBEDO = col * a; ALPHA = 1.0;
}";
    private const string FlashShader = @"shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform float time = 0.0;
uniform float level = 0.3;
uniform float burst = 0.0;
varying float v_a;
varying float v_phone;
void vertex() {
  float seed = fract(sin(float(INSTANCE_ID) * 12.9898) * 43758.5453);
  v_phone = step(0.6, fract(seed * 7.13));
  float pop = pow(max(0.0, sin(time * (1.3 + seed * 2.1) + seed * 40.0)), 60.0) * (1.0 + burst * 2.0);
  float phone = v_phone * level * (0.55 + 0.45 * sin(time * 1.7 + seed * 30.0));
  v_a = clamp(max(pop * (0.35 + level), phone), 0.0, 1.0);
  float size = (v_phone > 0.5 ? 0.22 : 0.5) * (0.4 + v_a);
  MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
  VERTEX *= size;
}
void fragment() {
  float a = v_a * smoothstep(0.5, 0.0, length(UV - vec2(0.5)));
  if (a < 0.01) discard;
  ALBEDO = mix(vec3(1.0, 0.98, 0.92), vec3(0.85, 0.93, 1.0), v_phone) * a; ALPHA = a;
}";
    private static string F(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    private static ShaderMaterial Material(string code, Color? color = null)
    {
        var m = new ShaderMaterial { Shader = new Shader { Code = code } };
        if (color is Color c) m.SetShaderParameter("color", new Vector3(c.R, c.G, c.B));
        return m;
    }
    /// <summary>A club colour too dark for a laser is lifted (a laser is light).</summary>
    internal static Color Lift(Color c) => Color.FromHsv(c.H, Math.Max(.75f, c.S), Math.Max(.85f, c.V));

    internal ArenaShow() { Name = "ArenaShow"; Visible = false; }

    internal void Dress(Color home, Color away)
    {
        foreach (var child in GetChildren()) child.QueueFree();
        _beams.Clear(); _cones.Clear();
        Color[] palette = { Lift(home), Lift(away), Color.FromHtml("#38e8ff"), Colors.White, Color.FromHtml("#b84dff") };
        // the lasers: thin cones from fixed heads, each sweeping its own figure (the tip at the head, a unit long down −y)
        var beamMesh = new CylinderMesh { TopRadius = .035f, BottomRadius = .32f, Height = 1, RadialSegments = 6, Rings = 1, CapTop = false, CapBottom = false };
        var dotMesh = new PlaneMesh { Size = new Vector2(.7f, .7f) };
        var heads = new List<Vector3>();
        foreach (float x in new[] { -HL * .7f, -HL * .25f, HL * .25f, HL * .7f }) foreach (float z in new[] { -7.5f, 7.5f }) heads.Add(new Vector3(x, 19, z));
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) heads.Add(new Vector3(sx * (HL + 6), 13.5f, sz * (HW + 6)));
        for (int i = 0; i < heads.Count; i++)
        {
            var color = palette[i % palette.Length];
            var pivot = new Node3D { Name = "Laser" + i, Position = heads[i] }; AddChild(pivot);
            var mat = Material(BeamShader, color);
            pivot.AddChild(new MeshInstance3D { Mesh = beamMesh, MaterialOverride = mat, Position = new Vector3(0, -.5f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 40 });
            var dotMat = Material(DotShader, color);
            var dot = new MeshInstance3D { Name = "LaserDot" + i, Mesh = dotMesh, MaterialOverride = dotMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(dot);
            _beams.Add(new Beam { Pivot = pivot, Mat = mat, Dot = dot, DotMat = dotMat, Head = heads[i], Seed = i * 1.7f + .3f });
        }
        // the ice projection: rings and rays in the clubs' colours, clipped to the rink
        _projMat = Material(ProjShader);
        var lh = Lift(home); var la = Lift(away);
        _projMat.SetShaderParameter("home_c", new Vector3(lh.R, lh.G, lh.B)); _projMat.SetShaderParameter("away_c", new Vector3(la.R, la.G, la.B));
        _proj = new MeshInstance3D { Name = "IceProjection", Mesh = new PlaneMesh { Size = new Vector2(HL * 2, HW * 2) }, MaterialOverride = _projMat, Position = new Vector3(0, .025f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_proj);
        // the follow spots' beams: two soft cones from the roof onto the focus
        var coneMesh = new CylinderMesh { TopRadius = .4f, BottomRadius = 4.2f, Height = 1, RadialSegments = 20, Rings = 1, CapTop = false, CapBottom = false };
        _coneMat = Material(BeamShader, Color.FromHtml("#fff4dc"));
        foreach (int sx in new[] { -1, 1 })
        {
            var pivot = new Node3D { Name = "FollowSpot" + (sx < 0 ? "L" : "R"), Position = new Vector3(sx * 14, 19.5f, 6) }; AddChild(pivot);
            pivot.AddChild(new MeshInstance3D { Mesh = coneMesh, MaterialOverride = _coneMat, Position = new Vector3(0, -.5f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 40 });
            _cones.Add(pivot);
        }
        // the crowd: phone lights and camera flashes on the stands (lower tier 5.2…12.6 m out, upper 13.5…21 m)
        const int count = 900; var rng = new Random(12345);
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = count };
        float cx = HL - CR, cz = HW - CR;
        for (int i = 0; i < count; i++)
        {
            bool upper = rng.NextDouble() < .45; float o = upper ? 13.5f + (float)rng.NextDouble() * 7.5f : 5.2f + (float)rng.NextDouble() * 7.4f;
            float y = upper ? 8.75f + (o - 13.5f) / 7.5f * 4.85f : 1.9f + (o - 5.2f) / 7.4f * 5;
            float a = (float)rng.NextDouble() * Mathf.Tau, R = CR + o;
            float x = Mathf.Cos(a) * (cx + R), z = Mathf.Sin(a) * (cz + R), ex = Math.Abs(x) - cx, ez = Math.Abs(z) - cz;
            if (ex > 0 && ez > 0) { float d = Mathf.Sqrt(ex * ex + ez * ez); x = Math.Sign(x) * (cx + ex / d * R); z = Math.Sign(z) * (cz + ez / d * R); }
            else if (ex > 0) x = Math.Sign(x) * (cx + R); else z = Math.Sign(z) * (cz + R);
            mm.SetInstanceTransform(i, new Transform3D(Basis.Identity, new Vector3(x, y + .9f, z)));
        }
        _flashMat = Material(FlashShader);
        _flashes = new MultiMeshInstance3D { Name = "CrowdFlashes", Multimesh = mm, MaterialOverride = _flashMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 60 };
        AddChild(_flashes);
    }

    /// <summary>The show at time `t` (s): level 0…1 (lasers, projection, spots), whose colours (0 home, 1 away, −1 both),
    /// the spots' focus (world x, z), a burst of flashes.</summary>
    internal void Update(float t, float level, int team, Vector2 focus, float burst)
    {
        Level = level; Visible = level > .005f || burst > 0;
        if (!Visible || _proj == null) return;
        _flashMat.SetShaderParameter("time", t); _flashMat.SetShaderParameter("level", level); _flashMat.SetShaderParameter("burst", burst);
        bool show = level > .01f;
        _proj.Visible = show; foreach (var c in _cones) c.Visible = show && team >= 0;
        foreach (var b in _beams) { b.Pivot.Visible = b.Dot.Visible = show; }
        if (!show) return;
        _projMat.SetShaderParameter("time", t); _projMat.SetShaderParameter("level", level); _projMat.SetShaderParameter("team", (float)team);
        _projMat.SetShaderParameter("focus", focus);
        for (int i = 0; i < _beams.Count; i++)
        {
            var b = _beams[i];
            // each head draws its own sweeping figure over the ice; the beams of one team's colour flare for its entrance
            float ph = t * (.55f + (i % 3) * .17f) + b.Seed;
            var target = new Vector3(Mathf.Sin(ph) * 22 + Mathf.Sin(ph * .37f) * 6, 0, Mathf.Cos(ph * 1.3f) * 11);
            if (team >= 0 && i % 2 == 0) target = target.Lerp(new Vector3(focus.X, 0, focus.Y), .6f);
            Aim(b.Pivot, target);
            float strong = team < 0 || i % 5 == team || i % 5 > 1 ? 1 : .35f;
            b.Mat.SetShaderParameter("opacity", level * .85f * strong * (.75f + .25f * Mathf.Sin(t * 9 + i)));
            b.Dot.Position = new Vector3(target.X, .03f, target.Z); b.DotMat.SetShaderParameter("opacity", level * strong);
        }
        foreach (var c in _cones) Aim(c, new Vector3(focus.X, 0, focus.Y));
        _coneMat.SetShaderParameter("opacity", level * .16f);
    }
    /// <summary>A beam from its head down onto `target`: its −y along the way, stretched to reach it.</summary>
    private static void Aim(Node3D pivot, Vector3 target)
    {
        var d = target - pivot.Position; float len = d.Length(); if (len < 1e-3f) return;
        var down = -d / len; // the pivot's +y points back up the beam
        var side = Math.Abs(down.Dot(Vector3.Right)) > .95f ? Vector3.Forward : Vector3.Right;
        var z = side.Cross(down).Normalized(); var x = down.Cross(z).Normalized();
        pivot.Basis = new Basis(x, down * len, z);
    }
}
