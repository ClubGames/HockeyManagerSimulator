using System;
using System.IO;
using System.Text.Json;
using HockeyManagerSimulator.Game;

if (args.Length != 1) throw new ArgumentException("Expected reference JSON path");
using var document = JsonDocument.Parse(File.ReadAllText(args[0]));
var root = document.RootElement;
double[] constants = {
    RinkGeometry.Length, RinkGeometry.Width, RinkGeometry.Corner, RinkGeometry.GoalLine,
    RinkGeometry.BlueLine, RinkGeometry.BlueWidth, RinkGeometry.RedWidth, RinkGeometry.LineWidth,
    RinkGeometry.CircleRadius, RinkGeometry.EndDot, RinkGeometry.NeutralDot, RinkGeometry.DotOffset,
    RinkGeometry.DotRadius, RinkGeometry.Crease, RinkGeometry.GoalWidth, RinkGeometry.GoalHeight,
    RinkGeometry.GoalDepth, RinkGeometry.TrapezoidAtGoalLine, RinkGeometry.TrapezoidAtBoards,
    RinkGeometry.BoardsHeight, RinkGeometry.BenchFrontMin, RinkGeometry.BenchFrontMax
};
var expectedConstants = root.GetProperty("constants");
if (expectedConstants.GetArrayLength() != constants.Length) throw new Exception("Constant count differs");
for (int i = 0; i < constants.Length; i++) CheckNumber(expectedConstants[i].GetDouble(), constants[i], $"constant {i}");
var spots = new RinkGeometry.Spot[9];
spots[0] = RinkGeometry.CenterSpot;
RinkGeometry.EndSpots().CopyTo(spots, 1);
RinkGeometry.NeutralSpots().CopyTo(spots, 5);
var expectedSpots = root.GetProperty("spots");
if (expectedSpots.GetArrayLength() != spots.Length) throw new Exception("Spot count differs");
for (int i = 0; i < spots.Length; i++) {
    CheckNumber(expectedSpots[i].GetProperty("x").GetDouble(), spots[i].X, $"spot {i}.x");
    CheckNumber(expectedSpots[i].GetProperty("y").GetDouble(), spots[i].Y, $"spot {i}.y");
}
int count = 0;
foreach (var item in root.GetProperty("cases").EnumerateArray()) {
    string op = item.GetProperty("op").GetString()!;
    double a = item.GetProperty("a").GetDouble(), b = item.GetProperty("b").GetDouble();
    var expected = item.GetProperty("expected");
    string label = $"{op}({a}, {b})";
    switch (op) {
        case "bench": CheckBool(expected.GetBoolean(), RinkGeometry.InBenchFront(a, b), label); break;
        case "glass": CheckNumber(expected.GetDouble(), RinkGeometry.GlassTop(a, b), label); break;
        case "netting": CheckBool(expected.GetBoolean(), RinkGeometry.NettingAt(a), label); break;
        case "pctX": CheckNumber(expected.GetDouble(), RinkGeometry.PctX(a), label); break;
        case "pctY": CheckNumber(expected.GetDouble(), RinkGeometry.PctY(a), label); break;
        case "trapezoid": CheckBool(expected.GetBoolean(), RinkGeometry.InTrapezoid(a, b), label); break;
        case "ends": CheckBool(expected.GetBoolean(), RinkGeometry.EndsSwitched((int)a), label); break;
        default: throw new Exception($"Unknown operation {op}");
    }
    count++;
}
Console.WriteLine($"Geometry parity: {constants.Length} constants, {spots.Length} spots, {count} cases passed.");

static void CheckNumber(double expected, double actual, string label) {
    if (Math.Abs(expected - actual) > 1e-10 || double.IsNaN(actual))
        throw new Exception($"{label}: expected {expected:R}, got {actual:R}");
}
static void CheckBool(bool expected, bool actual, string label) {
    if (expected != actual) throw new Exception($"{label}: expected {expected}, got {actual}");
}
