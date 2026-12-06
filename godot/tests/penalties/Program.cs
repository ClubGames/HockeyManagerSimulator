using System;
using System.IO;
using System.Text.Json;
using HockeyManagerSimulator.Game;

if (args.Length != 1) throw new ArgumentException("Expected reference JSON path");
using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
var root = doc.RootElement;
Check(root.GetProperty("ejectEnd").GetDouble(), Penalties.EjectEnd, "ejection end");
Check(root.GetProperty("shotGoal").GetDouble(), Penalties.PenaltyShotGoal, "penalty shot goal chance");
Check(root.GetProperty("gmShort").GetString(), Penalties.GameMisconductShort, "game misconduct abbreviation");
int count = 0;
foreach (var item in root.GetProperty("calls").EnumerateArray()) {
    string kind = item.GetProperty("kind").GetString()!;
    string? plus = item.GetProperty("plus").GetString();
    var call = new Penalties.Call(kind, "проверка", plus);
    string label = $"{kind}/{plus}";
    Check(item.GetProperty("label").GetString(), Penalties.KindLabel(kind), label + " label");
    Check(item.GetProperty("shortMinutes").GetInt32(), Penalties.ShortMinutes(kind), label + " short minutes");
    Check(item.GetProperty("pim").GetInt32(), Penalties.Pim(call), label + " PIM");
    Check(item.GetProperty("ejects").GetBoolean(), Penalties.Ejects(call), label + " ejects");
    Check(item.GetProperty("length").GetString(), Penalties.Length(call), label + " length");
    Check(item.GetProperty("headline").GetString(), Penalties.Headline(call), label + " headline");
    count++;
}
int drawCount = 0;
foreach (var item in root.GetProperty("draws").EnumerateArray()) {
    double[] values = { item.GetProperty("a").GetDouble(), item.GetProperty("b").GetDouble() };
    int used = 0;
    var result = Penalties.Draw(() => values[used++]);
    string label = $"draw {drawCount} ({values[0]:R}, {values[1]:R})";
    Check(item.GetProperty("kind").GetString(), result.Kind, label + " kind");
    Check(item.GetProperty("reason").GetString(), result.Reason, label + " reason");
    Check(item.GetProperty("plus").GetString(), result.Plus, label + " plus");
    Check(item.GetProperty("breakaway").GetBoolean(), result.Breakaway, label + " breakaway");
    Check(item.GetProperty("consumed").GetInt32(), used, label + " random samples");
    drawCount++;
}
Console.WriteLine($"Penalty parity: {count} calls and {drawCount} weighted draws passed.");

static void Check<T>(T expected, T actual, string label) {
    if (!Equals(expected, actual)) throw new Exception($"{label}: expected {expected}, got {actual}");
}
