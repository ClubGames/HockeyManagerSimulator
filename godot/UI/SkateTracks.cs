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
        // A driven paused frame must publish the contacts just sampled by its seek/pre-roll.  Waiting for
        // another 100 ms would leave the visible mesh one pre-roll step behind the displayed bodies.
        if (!_dirty || (_since < .1 && dt > 0)) return;
        _since = 0; _dirty = false; _mesh.ClearSurfaces();
        if (_count == 0) return;
        var used = _count == _capacity ? _verts : _verts[..(_count * 2)];
        var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = used;
        _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, arrays);
    }

    internal void Clear() { _prev.Clear(); _count = _next = 0; _dirty = false; _since = 0; _mesh.ClearSurfaces(); }
}
