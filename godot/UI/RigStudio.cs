using System;
using System.Collections.Generic;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Review only (layout capture): the player rig in a row of fixed poses, rendered by Godot itself — a left and a
/// right shot with the puck, skating, a full windup, a slap shot's follow-through, a poke check, a shot block, a goal
/// celebration, a goalie — from the front three-quarter and
/// from the side, so the grip on the stick can be judged on the real renderer.
/// </summary>
internal sealed partial class RigStudio : Node
{
    private readonly SubViewport _vp = new() { Size = new Vector2I(1280, 420), OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Viewport.Msaa.Msaa4X };
    private readonly Camera3D _cam = new() { Fov = 22, Current = true };
    private readonly Node3D _world = new();
    private readonly List<Node3D> _holders = new();

    public override void _Ready()
    {
        AddChild(_vp); _vp.AddChild(_world); _vp.AddChild(_cam);
        var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Color.FromHtml("#e8eef4"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = .55f };
        _world.AddChild(new WorldEnvironment { Environment = env });
        _world.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 30, 0), LightEnergy = 1.1f });
        _world.AddChild(Rink3DView.Mesh(new PlaneMesh { Size = new Vector2(16, 6) }, Color.FromHtml("#f4f8fb"), Vector3.Zero));
        if (PlayerFigure3D.Template() is not PackedScene template) throw new Exception("rig studio: model missing: " + PlayerFigure3D.LoadError);
        var home = Kit3D.From(null, RinkPainter.DefaultHome); var away = Kit3D.From(null, RinkPainter.DefaultAway);
        void Add(float x, Kit3D kit, bool goalie, char hand, string number, Action<PlayerFigure3D> pose, Vector3? puck = null)
        {
            var holder = new Node3D { Position = new Vector3(x, 0, 0) }; _world.AddChild(holder); _holders.Add(holder);
            var rig = new PlayerFigure3D(template, kit, goalie, false, hand, number);
            holder.AddChild(rig.Model);
            pose(rig);
            if (puck is Vector3 p) holder.AddChild(Rink3DView.Mesh(new CylinderMesh { TopRadius = .038f, BottomRadius = .038f, Height = .025f }, Colors.Black, new Vector3(p.Z, .0125f, -p.X)));
        }
        static void Hold(PlayerFigure3D r, int frames, Vector3? puck, float windup, float speed = 0)
        {
            for (int i = 0; i < frames; i++) r.Update(1 / 60.0, new Vector3(i * speed / 60, 0, 0), 0, puck, windup, false);
        }
        var puckL = new Vector3(.35f, .0125f, .95f); var puckR = new Vector3(-.35f, .0125f, .95f);
        static void Act(PlayerFigure3D r, PlayerFigure3D.Action act) { for (int i = 0; i < 40; i++) r.Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, act); }
        Add(-6.2f, home, false, 'L', "17", r => Hold(r, 40, puckL, 0), puckL);
        Add(-4.65f, away, false, 'R', "8", r => Hold(r, 40, puckR, 0), puckR);
        Add(-3.1f, home, false, 'L', "91", r => Hold(r, 80, null, 0, 6));
        Add(-1.55f, away, false, 'R', "44", r => Hold(r, 40, null, 1));
        Add(0, home, false, 'L', "29", r => { Hold(r, 30, null, 1); r.Release(40f); Hold(r, 9, null, 0); });
        Add(1.55f, away, false, 'R', "5", r => Act(r, new PlayerFigure3D.Action { Poke = 1 }));
        Add(3.1f, home, false, 'L', "3", r => Act(r, new PlayerFigure3D.Action { Stance = "block", StanceT = 1 }));
        Add(4.65f, away, false, 'R', "97", r => Act(r, new PlayerFigure3D.Action { Move = "cel1", MoveT = .5f }));
        Add(6.2f, away, true, 'L', "1", r => Hold(r, 40, null, 0));
        View(false);
    }
    /// <summary>The front three-quarter view, or (side) from the players' right.</summary>
    internal void View(bool side)
    {
        // side: each player turned to face screen right (the camera sees his left side), the same camera
        foreach (var h in _holders) h.Rotation = new Vector3(0, side ? 0 : -Mathf.Pi / 2 + .45f, 0);
        _cam.Position = new Vector3(0, 2.0f, 17); _cam.LookAt(new Vector3(0, .75f, 0));
    }
    internal Image Snapshot() => _vp.GetTexture().GetImage();
}
