using System;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Rink coordinates in metres. Port of src/game/rinkGeometry.ts; X runs from
/// 0 to 60 along the ice and Y from 0 to 30 across it. Board functions use
/// centred world coordinates X and Z, with the benches on negative Z.
/// </summary>
public static class RinkGeometry
{
    public const double Length = 60;
    public const double Width = 30;
    public const double Corner = 8.5;
    public const double GoalLine = 4;
    public const double BlueLine = 22.86 - 0.15;
    public const double BlueWidth = 0.3;
    public const double RedWidth = 0.3;
    public const double LineWidth = 0.05;
    public const double CircleRadius = 4.5;
    public const double EndDot = 4 + 6;
    public const double NeutralDot = 22.86 + 1.5;
    public const double DotOffset = 7;
    public const double DotRadius = 0.3;
    public const double Crease = 1.83;
    public const double GoalWidth = 1.83;
    public const double GoalHeight = 1.22;
    public const double GoalDepth = 1.12;
    public const double TrapezoidAtGoalLine = 0.915 + 2.44;
    public const double TrapezoidAtBoards = 0.915 + 3.35;
    public const double BoardsHeight = 1.07;
    public const double BenchFrontMin = 1.5;
    public const double BenchFrontMax = 10.5;

    public readonly record struct Spot(double X, double Y);

    public static Spot CenterSpot => new(Length / 2, Width / 2);

    // Keep source ordering: left end top/bottom, then right end top/bottom.
    public static Spot[] EndSpots() => MakeSpots(EndDot);
    public static Spot[] NeutralSpots() => MakeSpots(NeutralDot);
    private static Spot[] MakeSpots(double x) => new[]
    {
        new Spot(x, Width / 2 - DotOffset), new Spot(x, Width / 2 + DotOffset),
        new Spot(Length - x, Width / 2 - DotOffset), new Spot(Length - x, Width / 2 + DotOffset),
    };

    public static bool InTrapezoid(double behind, double across)
    {
        if (behind <= 0) return true;
        double u = Math.Min(1, behind / GoalLine);
        return Math.Abs(across) <= TrapezoidAtGoalLine + (TrapezoidAtBoards - TrapezoidAtGoalLine) * u;
    }

    public static double PctX(double metres) => metres / Length * 100;
    public static double PctY(double metres) => metres / Width * 100;
    public static bool EndsSwitched(int period) => period % 2 == 0;
    public static bool InBenchFront(double x, double z) => z < 0 && Math.Abs(x) > BenchFrontMin && Math.Abs(x) < BenchFrontMax;

    public static double GlassTop(double x, double z)
    {
        if (InBenchFront(x, z)) return BoardsHeight;
        double t = Math.Max(0, Math.Min(1, (Math.Abs(x) - (Length / 2 - Corner - 1)) / ((Length / 2 - Corner * 0.35) - (Length / 2 - Corner - 1))));
        return BoardsHeight + 1.8 + 0.6 * (t * t * (3 - 2 * t));
    }

    public static bool NettingAt(double x) => Math.Abs(x) > Length / 2 - Corner;
}
