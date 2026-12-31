using System;
using System.Collections.Generic;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Review only (layout capture): the player rig in a row of fixed poses, rendered by Godot itself — a left and a
/// right shot with the puck, skating, a full windup, a slap shot's follow-through, a poke check, a shot block, a goal
/// celebration, a slash, a fight, a goalie, a goalie with the puck
/// caught in his glove, one laid out after a loose puck and a man seated on the bench — from the front three-quarter and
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
        _world.AddChild(Rink3DView.Mesh(new PlaneMesh { Size = new Vector2(19, 6) }, Color.FromHtml("#f4f8fb"), Vector3.Zero));
        if (PlayerFigure3D.Template() is not PackedScene template) throw new Exception("rig studio: model missing: " + PlayerFigure3D.LoadError);
        var home = Kit3D.From(null, RinkPainter.DefaultHome); var away = Kit3D.From(null, RinkPainter.DefaultAway);
        Node3D Add(float x, Kit3D kit, bool goalie, char hand, string number, Action<PlayerFigure3D> pose, Vector3? puck = null, float pitch = 0)
        {
            var holder = new Node3D { Position = new Vector3(x, 0, 0) }; _world.AddChild(holder); _holders.Add(holder);
            var rig = new PlayerFigure3D(template, kit, goalie, false, hand, number);
            // (laid out: tipped forward over his skates, as Rink3DView does with a fall)
            var tilt = new Node3D { Basis = new Basis(Vector3.Back, -pitch) }; holder.AddChild(tilt); // (he faces +x)
            tilt.AddChild(rig.Model);
            pose(rig);
            if (puck is Vector3 p) holder.AddChild(Rink3DView.Mesh(new CylinderMesh { TopRadius = .038f, BottomRadius = .038f, Height = .025f }, Colors.Black, new Vector3(p.Z, .0125f, -p.X)));
            return holder;
        }
        static void Hold(PlayerFigure3D r, int frames, Vector3? puck, float windup, float speed = 0)
        {
            for (int i = 0; i < frames; i++) r.Update(1 / 60.0, new Vector3(i * speed / 60, 0, 0), 0, puck, windup, false);
        }
        var puckL = new Vector3(.35f, .0125f, .95f);
        static void Act(PlayerFigure3D r, PlayerFigure3D.Action act) { for (int i = 0; i < 40; i++) r.Update(1 / 60.0, Vector3.Zero, 0, null, 0, false, act); }
        float X(int i) => -7.7f + 1.4f * i;
        Add(X(0), home, false, 'L', "17", r => Hold(r, 40, puckL, 0), puckL);
        Add(X(1), away, true, 'R', "30", r => Act(r, new PlayerFigure3D.Action { Move = "glove", MoveT = 1 }));
        Add(X(2), home, false, 'L', "91", r => Hold(r, 80, null, 0, 6));
        Add(X(3), away, false, 'R', "44", r => Hold(r, 40, null, 1));
        Add(X(4), home, false, 'L', "29", r => { Hold(r, 30, null, 1); r.Release(40f); Hold(r, 9, null, 0); });
        Add(X(5), away, false, 'R', "5", r => Act(r, new PlayerFigure3D.Action { Poke = 1 }));
        Add(X(6), home, false, 'L', "3", r => Act(r, new PlayerFigure3D.Action { Stance = "block", StanceT = 1 }));
        Add(X(7), away, false, 'R', "97", r => Act(r, new PlayerFigure3D.Action { Move = "cel1", MoveT = .5f }));
        Add(X(8), home, false, 'L', "22", r => Act(r, new PlayerFigure3D.Action { Move = "fSlash", MoveT = .3f }));
        // (the fight's choreography: the winner's last punch, an instant before it lands)
        var fWin = FightMotion.PlanFor("28", "17", true); var fLose = FightMotion.PlanFor("17", "28", false); float fT = fWin.Punches[^1].T - .03f;
        Add(X(9), away, false, 'R', "28", r => Act(r, new PlayerFigure3D.Action { Move = "fight", MoveT = fT / FightMotion.Dur, Fight = FightMotion.PoseAt(fWin, fLose, fT, true), FoeAhead = 1 }));
        Add(X(10), away, true, 'L', "1", r => Hold(r, 40, null, 0));
        // (last: laid out he reaches well past his spot)
        Add(X(11) - .5f, home, true, 'L', "31", r => Act(r, new PlayerFigure3D.Action { Move = "gdown", MoveT = .3f }), null, 1.3f);
        // on the bench: seated, looking to his left at the play, a seat block under him
        var bench = Add(X(12) - .4f, away, false, 'R', "13", r => Act(r, new PlayerFigure3D.Action { Sit = true, Look = .7f }));
        bench.AddChild(Rink3DView.Mesh(new BoxMesh { Size = new Vector3(.44f, PlayerFigure3D.SeatHeight, .6f) }, Color.FromHtml("#3a4c66"), new Vector3(-.3f, PlayerFigure3D.SeatHeight / 2, 0)));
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
