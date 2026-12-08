using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;

if (args.Length != 1) throw new ArgumentException("Fixture required");
var root = JsonNode.Parse(File.ReadAllText(args[0]))!.AsObject();
string source = File.ReadAllText("godot/assets/runtime/interactive-shootout.js"), roster = root["roster"]!.ToJsonString();
int steps = 0, checkedFrames = 0;
var watch = Stopwatch.StartNew();
foreach (var item in root["cases"]!.AsArray())
{
    var game = new InteractiveShootoutKernel(source, roster, item!["request"]!.ToJsonString(), item["seed"]!.GetValue<uint>());
    var pads = item["pads"]!.AsArray(); var samples = item["samples"]!.AsArray(); int n = 0;
    for (int i = 0; i < pads.Count; i++)
    {
        var actual = game.Tick(pads[i]!.ToJsonString()); steps++;
        if (n < samples.Count && samples[n]!["step"]!.GetValue<int>() == i)
        {
            Compare(actual, samples[n]!["expected"]!, "$", 1e-5); n++; checkedFrames++;
        }
    }
    if (n != samples.Count) throw new Exception("Missing sampled frames");
    var before = game.Snapshot();
    try { game.Tick("{\"mx\":2,\"my\":0,\"sprint\":false,\"shoot\":false,\"deke\":false}"); throw new Exception("Invalid pad accepted"); }
    catch (Jint.Runtime.JavaScriptException) { }
    Compare(game.Snapshot(), before, "$", 0);
}
watch.Stop();
Console.WriteLine($"Jint interactive: {steps} steps, {checkedFrames} frames; {watch.Elapsed.TotalSeconds:F2} s ({steps / watch.Elapsed.TotalSeconds:F1} steps/s, includes JSON and comparisons). Not a device benchmark.");

static void Compare(JsonNode? a, JsonNode? b, string path, double tolerance)
{
    if (a is null || b is null) { if (a is not null || b is not null) throw new Exception($"Null mismatch {path}"); return; }
    if (a is JsonObject ao && b is JsonObject bo)
    {
        if (ao.Count != bo.Count) throw new Exception($"Object size mismatch {path}");
        foreach (var (key, value) in ao) { if (!bo.ContainsKey(key)) throw new Exception($"Missing {path}.{key}"); Compare(value, bo[key], path+"."+key, tolerance); }
    }
    else if (a is JsonArray aa && b is JsonArray ba)
    {
        if (aa.Count != ba.Count) throw new Exception($"Array size mismatch {path}");
        for (int i=0; i<aa.Count; i++) Compare(aa[i],ba[i],path+"["+i+"]",tolerance);
    }
    else if (a is JsonValue && b is JsonValue)
    {
        using var da=JsonDocument.Parse(a.ToJsonString()); using var db=JsonDocument.Parse(b.ToJsonString());
        var va=da.RootElement; var vb=db.RootElement;
        if (va.ValueKind == JsonValueKind.Number && vb.ValueKind == JsonValueKind.Number)
        {
            double x=va.GetDouble(), y=vb.GetDouble();
            if (Math.Abs(x-y)>tolerance*Math.Max(1, Math.Max(Math.Abs(x),Math.Abs(y)))) throw new Exception($"Number mismatch {path}: {x} vs {y}");
        }
        else if (va.ToString()!=vb.ToString() || va.ValueKind!=vb.ValueKind) throw new Exception($"Value mismatch {path}: {va} vs {vb}");
    }
    else throw new Exception($"Type mismatch {path}");
}
