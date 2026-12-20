using System;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Port of <c>liveCameraPose</c> (src/components/replayCameras.ts): the cameras of the played 3D match around the
/// smoothed point of play. World metres: x along the rink (±30), y up, z across (±15, the benches on −z).
/// Pure, compared with the original in godot/tests/live-camera.
/// </summary>
public static class LiveCameras
{
    public readonly record struct V3(double X, double Y, double Z);
    public readonly record struct Pose(V3 Pos, V3 Look, double Fov);

    public static readonly string[] Modes = { "broadcast", "dynamic", "high", "zone", "overhead", "vertical", "ice", "end" };
    public const double ZoomMin = .45, ZoomMax = 1.8;
    private const double RinkWidth = 30;

    private static double Clamp(double x, double a, double b) => Math.Max(a, Math.Min(b, x));
    private static double Smooth01(double v) { double t = Clamp(v, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>Replay/frame coordinates (0…100 percent, h in metres) → world metres around centre ice.</summary>
    public static V3 ToWorld(double x, double y, double h) => new((x - 50) * 60 / 100, h, (y - 50) * RinkWidth / 100);

    /// <param name="attack">The way the manager's team attacks (+1 toward +x).</param>
    /// <param name="speed">Puck speed, m/s (the dynamic camera pulls back with it).</param>
    public static Pose Of(string mode, double focusX, double focusZ, double zoom, double aspect, int attack = 1, double speed = 0)
    {
        double wide = Clamp(1.65 / Math.Max(.4, aspect), 1, 2.1);
        double z = Clamp(zoom, ZoomMin, ZoomMax);
        double fx = Clamp(focusX, -21, 21), fz = Clamp(focusZ * .55, -6, 6);
        switch (mode)
        {
            case "high":
            {
                double k = wide * z, h = 27 * Math.Min(k, 1.5);
                return new(new(fx * .7, h, fz + h * .42), new(fx * .7, 0, fz * .5), Clamp(42 * Math.Max(1, k / 1.5), 30, 75));
            }
            case "ice":
                return new(new(Clamp(fx * .85, -24, 24), 2.6, RinkWidth / 2 - .35), new(fx, .6, fz - 1.5), Clamp(48 * z * Math.Min(1.3, wide), 18, 80));
            case "end":
            {
                double dir = focusX >= 0 ? 1 : -1;
                var look = new V3(dir * 12 + (fx - dir * 12) * .35, 0, fz * .6); var b = new V3(dir * 35, 12.5, 0);
                double k = Math.Min(z, 1.15);
                return new(new(look.X + (b.X - look.X) * k, b.Y * Math.Sqrt(k), look.Z + (b.Z - look.Z) * k), look, Clamp(44 * Math.Max(1, z / 1.15) * Math.Min(1.3, wide), 30, 72));
            }
            case "overhead":
            {
                double k = wide * z, h = 30 * Math.Min(k, 1.4);
                return new(new(fx, h, fz + h * .12), new(fx, 0, fz), Clamp(44 * Math.Max(1, k / 1.4), 30, 78));
            }
            case "dynamic":
            {
                double k = wide * z, sp = Clamp(speed, 0, 30), d = (13.5 + sp * .3) * Math.Min(k, 1.5), lz = fz * .5;
                return new(new(fx * .95, d * (.4 + sp * .004), lz + d * .9), new(fx, .5, lz - .6), Clamp(40 * Math.Max(1, k / 1.5), 28, 72));
            }
            case "zone":
            {
                double k = wide * z, zx = Math.Sign(fx) * 17 * Smooth01((Math.Abs(fx) - 5) / 8), d = 23 * Math.Min(k, 1.5), lz = fz * .3;
                return new(new(zx * .9, d * .52, lz + d * .85), new(zx, .3, lz - 1), Clamp(40 * Math.Max(1, k / 1.5), 28, 74));
            }
            case "vertical":
            {
                double att = attack < 0 ? -1 : 1, k = Math.Min(wide * z, 1.35), d = 12.5 * k, h = 8.5 * k;
                return new(new(fx - att * d, h, fz * .45), new(Clamp(fx + att * 6, -30, 30), 0, fz * .65), Clamp(50 * Math.Max(1, wide * z / 1.35), 30, 78));
            }
            default: // broadcast
            {
                double k = wide * z, d = 25 * Math.Min(k, 1.5), lz = fz * .45;
                return new(new(fx * .9, d * .5, lz + d * .86), new(fx, .3, lz - 1.2), Clamp(38 * Math.Max(1, k / 1.5), 28, 72));
            }
        }
    }
}
