using System;
using System.IO;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;

if (args.Length != 1) throw new ArgumentException("Expected fixture path");
var fixture = JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();
int count = 0;
foreach (var item in fixture)
{
    var input = item!["state"]!.AsObject(); var before = input.DeepClone();
    var actual = CareerSnapshot.Create(input);
    if (!JsonNode.DeepEquals(before, input)) throw new Exception($"snapshot mutated source: {count}");
    if (!JsonNode.DeepEquals(item["expected"], actual)) throw new Exception($"snapshot differs from original: {count}");
    count++;
}
Console.WriteLine($"Career snapshot parity: {count} real and generated scenarios passed.");
