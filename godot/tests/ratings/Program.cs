using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HockeyManagerSimulator.Game;

if (args.Length != 1) throw new ArgumentException("Expected reference JSON path");
using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
var root = doc.RootElement;
var players = new Dictionary<string, Ratings.Player>();
foreach (var entry in root.GetProperty("players").EnumerateObject()) {
    var p = entry.Value;
    var skills = new Dictionary<string, double?>();
    foreach (var s in p.GetProperty("skills").EnumerateObject())
        skills[s.Name] = s.Value.ValueKind == JsonValueKind.Null ? null : s.Value.GetDouble();
    bool injured = p.TryGetProperty("injury", out var injury) && injury.ValueKind != JsonValueKind.Null;
    bool playing = p.TryGetProperty("playingThroughInjury", out var pt) && pt.GetBoolean();
    bool ltir = p.TryGetProperty("inLtir", out var l) && l.GetBoolean();
    players[entry.Name] = new Ratings.Player(p.GetProperty("position").GetString()!, skills, injured, playing, ltir);
}
int count = 0;
foreach (var item in root.GetProperty("calculated").EnumerateArray()) {
    var p = players[item.GetProperty("id").GetString()!];
    CheckNum(item.GetProperty("overall").GetDouble(), Ratings.ComputeOverall(p), "overall");
    CheckNum(item.GetProperty("attack").GetDouble(), Ratings.Attack(p), "attack");
    CheckNum(item.GetProperty("defense").GetDouble(), Ratings.Defense(p), "defense");
    Check(item.GetProperty("forward").GetBoolean(), Ratings.IsForward(p), "forward");
    Check(item.GetProperty("defenseman").GetBoolean(), Ratings.IsDefense(p), "defenseman");
    Check(item.GetProperty("goalie").GetBoolean(), Ratings.IsGoalie(p), "goalie");
    Check(item.GetProperty("skater").GetBoolean(), Ratings.IsSkater(p), "skater");
    count++;
}
CheckNum(20, Ratings.Attack(null), "null attack");
CheckNum(20, Ratings.Defense(null), "null defense");
int units = 0;
foreach (var item in root.GetProperty("units").EnumerateArray()) {
    var ids = new List<string?>();
    foreach (var id in item.GetProperty("ids").EnumerateArray()) ids.Add(id.GetString());
    int n = item.GetProperty("n").GetInt32();
    CheckNum(item.GetProperty("attack").GetDouble(), Ratings.UnitRating(ids, n, players, true), "unit attack");
    CheckNum(item.GetProperty("defense").GetDouble(), Ratings.UnitRating(ids, n, players, false), "unit defense");
    units++;
}
int values = 0;
foreach (var item in root.GetProperty("values").EnumerateArray()) {
    double ovr = item.GetProperty("overall").GetDouble(), age = item.GetProperty("age").GetDouble(), pot = item.GetProperty("potential").GetDouble();
    CheckNum(item.GetProperty("salary").GetDouble(), Ratings.FairSalary(ovr), $"salary {ovr}");
    CheckNum(item.GetProperty("demand").GetDouble(), Ratings.SalaryDemand(ovr, age, pot), $"demand {ovr}/{age}/{pot}");
    CheckNum(item.GetProperty("savePct").GetDouble(), Ratings.GoalieSavePct(ovr), "save percentage");
    Check(item.GetProperty("color").GetString(), Ratings.OverallColor(ovr), "color");
    Check(item.GetProperty("tier").GetString(), Ratings.OverallTier(ovr), "tier");
    values++;
}
Console.WriteLine($"Ratings parity: {count} players, {units} units and {values} salary/rating cases passed.");

static void CheckNum(double expected, double actual, string label) {
    if (double.IsNaN(actual) || Math.Abs(expected - actual) > 1e-9)
        throw new Exception($"{label}: expected {expected:R}, got {actual:R}");
}
static void Check<T>(T expected, T actual, string label) {
    if (!Equals(expected, actual)) throw new Exception($"{label}: expected {expected}, got {actual}");
}
