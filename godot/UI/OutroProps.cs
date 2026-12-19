using System;
using System.Collections.Generic;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// outroProps.ts — the props of the scene after the final siren (the plan is MatchOutro's): the Cup (a silver bowl on a
/// stepped base), the table it stands on and the red carpet rolled out to it from the boards, confetti falling from the
/// roof, the sticks and gloves thrown into the air at the final siren.
/// </summary>
internal sealed partial class OutroProps : Node3D
{
    internal readonly record struct Flying(double T, Vector2 From, Vector2 To, double Seed, bool Glove, Color Color);
    /// <summary>The Cup's profile (radius, height) from the foot up: a stepped base, the stem, the wide bowl with its rim.</summary>
    private static readonly (float R, float H)[] CupProfile =
    {
        (0, 0), (.17f, 0), (.17f, .05f), (.15f, .06f), (.15f, .12f), (.13f, .13f), (.13f, .2f), (.1f, .22f), (.07f, .25f), (.055f, .3f),
        (.05f, .36f), (.06f, .4f), (.09f, .43f), (.14f, .46f), (.22f, .5f), (.29f, .55f), (.32f, .6f), (.33f, .64f), (.34f, .66f), (.335f, .68f), (.3f, .67f), (0, .62f),
    };
    /// <summary>The grip point's height above the Cup's foot (the hands hold it at the waist under the bowl).</summary>
    internal const float CupGrip = .42f;

    /// <summary>The Cup: its origin is where the hands hold it (the bowl's waist).</summary>
    internal readonly Node3D Cup = new() { Name = "Cup", Visible = false };
    /// <summary>The Cup on the table: where its grip point is then.</summary>
    internal static Vector3 TableGrip => new((float)MatchOutro.CupTable.X, (float)MatchOutro.CupTable.H + CupGrip, (float)MatchOutro.CupTable.Z);
    private readonly MeshInstance3D _carpet; private readonly Node3D _table = new() { Name = "CupTable", Visible = false };
    private readonly MultiMeshInstance3D? _confetti; private readonly int _nConf;
    private readonly List<(double X, double Z, double Ph, double V, double Spin)> _seeds = new();
    private readonly List<(Flying Th, Node3D Node)> _flying = new();
    private static readonly float CarpetLen = (float)(MatchOutro.Carpet.Z0 - MatchOutro.Carpet.Z1);

    internal OutroProps(Color home, Color away, IReadOnlyList<Flying> throws, bool cup)
    {
        Name = "OutroProps";
        // ---- the Cup: a lathe of the profile, a gold band round the base, the handles on the bowl ----
        var silver = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#dfe3e8"), Metallic = .85f, Roughness = .22f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var gold = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#d8b04a"), Metallic = .85f, Roughness = .28f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var body = new MeshInstance3D { Name = "CupBody", Mesh = Lathe(CupProfile, 32), MaterialOverride = silver, Position = new Vector3(0, -CupGrip, 0) };
        Cup.AddChild(body);
        Cup.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .152f, BottomRadius = .152f, Height = .03f, RadialSegments = 24, CapTop = false, CapBottom = false }, MaterialOverride = gold, Position = new Vector3(0, .09f - CupGrip, 0) });
        foreach (int s in new[] { -1, 1 })
            Cup.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = .048f, OuterRadius = .072f, Rings = 14, RingSegments = 6 }, MaterialOverride = silver, Position = new Vector3(s * .31f, .57f - CupGrip, 0), Rotation = new Vector3(Mathf.Pi / 2, 0, 0) });
        AddChild(Cup);
        // ---- the carpet and the table ----
        _carpet = new MeshInstance3D { Name = "Carpet", Mesh = new PlaneMesh { Size = new Vector2((float)MatchOutro.Carpet.Width, 1) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#a3121e"), Roughness = .85f }, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _carpet.Position = new Vector3((float)MatchOutro.Carpet.X, .012f, (float)MatchOutro.Carpet.Z0);
        AddChild(_carpet);
        float h = (float)MatchOutro.CupTable.H;
        _table.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.5f, .06f, .8f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#f4f6f8"), Roughness = .6f }, Position = new Vector3(0, h - .03f, 0) });
        _table.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.48f, h - .06f, .78f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#0f2a5c"), Roughness = .7f }, Position = new Vector3(0, (h - .06f) / 2, 0) });
        _table.Position = new Vector3((float)MatchOutro.CupTable.X, 0, (float)MatchOutro.CupTable.Z);
        AddChild(_table);
        // ---- confetti: little squares in the teams' colours, gold and silver, fluttering down over the ice ----
        // (the original: 900 with the high detail preset, else 420; here: 420 on a phone)
        _nConf = cup ? (OS.HasFeature("mobile") ? 420 : 900) : 0;
        if (_nConf > 0)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new QuadMesh { Size = new Vector2(.09f, .06f) }, InstanceCount = _nConf };
            var palette = new[] { home, away, Color.FromHtml("#ffd23f"), Color.FromHtml("#e8edf2"), Colors.White };
            long r = 7; double Rnd() { r = r * 16807 % 2147483647; return r / 2147483647.0; }
            for (int i = 0; i < _nConf; i++)
            {
                _seeds.Add(((Rnd() - .5) * 46, (Rnd() - .5) * 26, Rnd() * 30, .9 + Rnd() * .7, Rnd() * 6));
                mm.SetInstanceColor(i, palette[i % palette.Length]);
            }
            mm.VisibleInstanceCount = 0;
            _confetti = new MultiMeshInstance3D { Name = "Confetti", Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 40,
                MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled } };
            AddChild(_confetti);
        }
        // ---- the thrown sticks and gloves ----
        var black = new StandardMaterial3D { AlbedoColor = Color.FromHtml("#15181d"), Roughness = .5f };
        foreach (var th in throws)
        {
            var g = new Node3D { Visible = false };
            if (th.Glove) g.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.2f, .12f, .14f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = th.Color, Roughness = .6f } });
            else
            {
                g.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .016f, BottomRadius = .016f, Height = 1.48f, RadialSegments = 6 }, MaterialOverride = black });
                g.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.31f, .065f, .018f) }, MaterialOverride = black, Position = new Vector3(.13f, -.72f, 0) });
            }
            AddChild(g); _flying.Add((th, g));
        }
    }

    /// <summary>A surface of revolution about +y from a (radius, height) profile (three.js LatheGeometry).</summary>
    private static ArrayMesh Lathe((float R, float H)[] profile, int segments)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < profile.Length - 1; i++)
            for (int k = 0; k < segments; k++)
            {
                float a0 = Mathf.Tau * k / segments, a1 = Mathf.Tau * (k + 1) / segments;
                Vector3 P(float r, float y, float a) => new(r * Mathf.Sin(a), y, r * Mathf.Cos(a));
                var (r0, y0) = profile[i]; var (r1, y1) = profile[i + 1];
                Vector3 p00 = P(r0, y0, a0), p01 = P(r0, y0, a1), p10 = P(r1, y1, a0), p11 = P(r1, y1, a1);
                st.AddVertex(p00); st.AddVertex(p10); st.AddVertex(p11);
                st.AddVertex(p00); st.AddVertex(p11); st.AddVertex(p01);
            }
        st.GenerateNormals();
        var mesh = st.Commit();
        return mesh;
    }

    /// <summary>The carpet rolled out 0…1, the table set 0…1.</summary>
    internal void Set(double carpet, double table)
    {
        _carpet.Visible = carpet > .01;
        if (_carpet.Visible) { float len = CarpetLen * (float)carpet; _carpet.Scale = new Vector3(1, 1, len); _carpet.Position = new Vector3(_carpet.Position.X, .012f, (float)MatchOutro.Carpet.Z0 - len / 2); }
        _table.Visible = table > .01;
        if (_table.Visible) _table.Scale = new Vector3(1, Math.Max(.01f, (float)table), 1);
    }
    /// <summary>Confetti: how much is falling 0…1 at `t` seconds.</summary>
    internal void Confetti(double level, double t)
    {
        if (_confetti?.Multimesh is not MultiMesh mm) return;
        int n = (int)Math.Round(_nConf * Math.Min(1, level));
        mm.VisibleInstanceCount = n;
        for (int i = 0; i < n; i++)
        {
            var s = _seeds[i]; double fall = (t * s.V + s.Ph) % 15;
            var p = new Vector3((float)(s.X + Math.Sin(t * 1.3 + s.Ph) * .5), (float)(15 - fall), (float)(s.Z + Math.Cos(t * 1.1 + s.Ph) * .4));
            var b = Basis.FromEuler(new Vector3((float)(t * s.Spin), (float)(t * s.Spin * .7), (float)s.Ph));
            mm.SetInstanceTransform(i, new Transform3D(b, p));
        }
    }
    internal int ConfettiShown => _confetti?.Multimesh?.VisibleInstanceCount ?? 0;
    /// <summary>The thrown sticks and gloves posed at `t`: up out of his hands, spinning, down onto the ice where it then lies flat.</summary>
    internal void Throws(double t)
    {
        foreach (var (th, g) in _flying)
        {
            double u = (t - th.T) / 1.15;
            g.Visible = u > 0;
            if (!g.Visible) continue;
            double k = Math.Min(1, u);
            double floor = th.Glove ? .06 : .03;
            double hh = k < 1 ? 1.3 + Math.Sin(Math.PI * k) * (th.Glove ? 2.6 : 3.4) - 1.3 * k : floor;
            g.Position = new Vector3((float)(th.From.X + (th.To.X - th.From.X) * k), (float)Math.Max(floor, hh), (float)(th.From.Y + (th.To.Y - th.From.Y) * k));
            g.Rotation = k < 1 ? new Vector3((float)(t * (4 + th.Seed * 5)), (float)(th.Seed * 6), (float)(t * (3 + th.Seed * 3))) : new Vector3(th.Glove ? 0 : Mathf.Pi / 2, (float)(th.Seed * 6), 0);
        }
    }
    internal int ThrowsUp { get { int n = 0; foreach (var (_, g) in _flying) if (g.Visible) n++; return n; } }
}
