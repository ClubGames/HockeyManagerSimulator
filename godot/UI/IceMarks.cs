using System;
using System.Collections.Generic;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Skate cuts on the ice (skateTracks.ts): a bounded, shared buffer of line segments between the posed steel's
/// successive contacts — one draw call for all of them, the oldest overwritten. The mesh is rebuilt at most ten times a
/// second (not every drawn frame).
/// </summary>
internal sealed partial class SkateTracks : MeshInstance3D
{
    private readonly int _capacity;
    private readonly Vector3[] _verts;
    private readonly Dictionary<string, (float X, float Z, double T)> _prev = new();
    private readonly ArrayMesh _mesh = new();
    private int _next, _count; private bool _dirty; private double _since;
    internal int Count => _count;

    public SkateTracks()
    {
        const int capacity = 3000; _capacity = capacity; _verts = new Vector3[capacity * 2];
        Name = "SkateTracks"; Mesh = _mesh; CastShadow = ShadowCastingSetting.Off;
        MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(Color.FromHtml("#7591a1"), .23f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = false };
    }

    /// <summary>One blade's contact (world) at `time` s: off the ice, in the air or out of the rink the cut breaks.</summary>
    internal void Sample(string id, Vector3 foot, double time)
    {
        float L = (float)RinkGeometry.Length, W = (float)RinkGeometry.Width, C = (float)RinkGeometry.Corner;
        float ax = Math.Abs(foot.X), az = Math.Abs(foot.Z), cx = Math.Max(0, ax - (L / 2 - C)), cz = Math.Max(0, az - (W / 2 - C));
        if (foot.Y > .055f || foot.Y < -.035f || ax > L / 2 || az > W / 2 || cx * cx + cz * cz > C * C) { _prev.Remove(id); return; }
        if (_prev.TryGetValue(id, out var p))
        {
            double dt = time - p.T; float d = new Vector2(foot.X - p.X, foot.Z - p.Z).Length();
            if (dt == 0) return; // (a pause neither adds nor moves an end)
            if (dt > 0 && dt < .18 && d < 1.2f)
            {
                if (d < .045f) return; // (gather sub-pixel moves, not geometry)
                _verts[_next * 2] = new Vector3(p.X, .006f, p.Z); _verts[_next * 2 + 1] = new Vector3(foot.X, .006f, foot.Z);
                _next = (_next + 1) % _capacity; _count = Math.Min(_capacity, _count + 1); _dirty = true;
            }
        }
        _prev[id] = (foot.X, foot.Z, time);
    }

    internal void Flush(double dt)
    {
        _since += dt;
        if (!_dirty || _since < .1) return;
        _since = 0; _dirty = false; _mesh.ClearSurfaces();
        if (_count == 0) return;
        var used = _count == _capacity ? _verts : _verts[..(_count * 2)];
        var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = used;
        _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, arrays);
    }

    internal void Clear() { _prev.Clear(); _count = _next = 0; _dirty = false; _mesh.ClearSurfaces(); }
}

/// <summary>
/// Snow off the blades (iceSpray.ts): a hard stop throws a fan of shavings out ahead of the skates — the way he slides,
/// a little up and to the sides — which fall back, slide a little and fade on the ice. One pool for the whole rink, drawn
/// as one multimesh of tiny flakes.
/// </summary>
internal sealed partial class IceSpray : MultiMeshInstance3D
{
    private readonly int _max;
    private readonly Vector3[] _pos, _vel; private readonly float[] _life;
    private int _next; private double _owed;
    private readonly Random _rng = new(7);
    internal int Alive { get; private set; }

    public IceSpray()
    {
        const int max = 360; _max = max; _pos = new Vector3[max]; _vel = new Vector3[max]; _life = new float[max];
        Name = "IceSpray"; CastShadow = ShadowCastingSetting.Off;
        var flake = new SphereMesh { Radius = .03f, Height = .06f, RadialSegments = 4, Rings = 2 };
        flake.Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, InstanceCount = max, Mesh = flake };
        for (int i = 0; i < max; i++) Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.Zero), new Vector3(0, -50, 0)));
    }

    /// <summary>A stop at (x, z) going (dx, dz) (unit) at `speed` m/s for `dt` s: shavings in proportion.</summary>
    internal void Emit(float x, float z, float dx, float dz, float speed, double dt)
    {
        _owed += dt * (40 + speed * 22);
        while (_owed >= 1)
        {
            _owed -= 1;
            int i = _next; _next = (_next + 1) % _max;
            float side = (float)_rng.NextDouble() - .5f, sp = speed * (.35f + (float)_rng.NextDouble() * .45f);
            float ax = dx - dz * side * 1.6f, az = dz + dx * side * 1.6f, n = MathF.Sqrt(ax * ax + az * az); if (n < 1e-6f) n = 1;
            _pos[i] = new Vector3(x + dx * .35f + ((float)_rng.NextDouble() - .5f) * .3f, .03f, z + dz * .35f + ((float)_rng.NextDouble() - .5f) * .3f);
            _vel[i] = new Vector3(ax / n * sp, .8f + (float)_rng.NextDouble() * 1.6f, az / n * sp);
            _life[i] = .55f + (float)_rng.NextDouble() * .45f;
        }
    }

    internal void Step(double delta)
    {
        float dt = (float)delta; if (dt <= 0) return;
        int alive = 0;
        for (int i = 0; i < _max; i++)
        {
            if (_life[i] <= 0) continue;
            _life[i] -= dt;
            if (_life[i] <= 0) { Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.Zero), new Vector3(0, -50, 0))); continue; }
            alive++;
            float k = MathF.Exp(-dt * 3.2f); var v = _vel[i];
            v.X *= k; v.Z *= k; v.Y -= 9.8f * dt; var p = _pos[i] + v * dt;
            if (p.Y < .015f) { p.Y = .015f; v.Y = 0; v.X *= .6f; v.Z *= .6f; }
            _pos[i] = p; _vel[i] = v;
            // a snowy blue-white against the white ice, darker while it flies; faded out at the end
            float t = 1 - Math.Min(1, _life[i] / .5f);
            Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, p));
            Multimesh.SetInstanceColor(i, new Color(.62f + .3f * t, .72f + .24f * t, .86f + .12f * t, Math.Min(1, _life[i] / .25f) * .95f));
        }
        Alive = alive;
    }
}
