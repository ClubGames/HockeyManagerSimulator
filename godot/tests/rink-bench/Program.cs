// How long a step of the played match costs in Jint (the 60 Hz rink on the session's thread), on this machine and
// runtime: the CI runs it on CoreCLR (the desktop) and on Mono (what runs Godot's C# on Android).
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;

string root = args.Length > 0 ? args[0] : "godot";
string source = File.ReadAllText(Path.Combine(root, "assets/runtime/interactive-shootout.js"));
var roster = JsonNode.Parse(File.ReadAllText(Path.Combine(root, "assets/reference/builtin-career-roster.json")))!.AsObject();
var teams = roster["teams"]!.AsArray();
string mine = teams[0]!["id"]!.GetValue<string>(), theirs = teams[1]!["id"]!.GetValue<string>();
string runtime = RuntimeInformation.FrameworkDescription + (Type.GetType("Mono.Runtime") != null ? " (Mono)" : "");
var request = new JsonObject { ["mine"] = mine, ["theirs"] = theirs, ["side"] = 0, ["difficulty"] = "pro", ["periodMinutes"] = 5, ["penaltyClock"] = "period", ["autoSwitch"] = true };
var sw = Stopwatch.StartNew();
var game = new InteractiveShootoutKernel(source, roster.ToJsonString(), request.ToJsonString(), 7, match: true);
game.Snapshot(); double create = sw.Elapsed.TotalMilliseconds;
string idle = "{\"mx\":0,\"my\":0,\"sprint\":false,\"shoot\":false,\"deke\":false,\"pass\":false,\"swap\":false,\"faceoff\":false}";
string busy = "{\"mx\":0.7,\"my\":-0.3,\"sprint\":true,\"shoot\":false,\"deke\":false,\"pass\":false,\"swap\":false,\"faceoff\":false}";
for (int i = 0; i < 600; i++) game.Tick(i % 2 == 0 ? idle : busy);
InteractiveShootoutKernel.Stats.Take();
const int N = 1800; var each = new double[N]; long gc0 = GC.CollectionCount(0), gc2 = GC.CollectionCount(2);
sw.Restart();
for (int i = 0; i < N; i++) { long t = Stopwatch.GetTimestamp(); game.Tick(i % 3 == 0 ? busy : idle); each[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds; }
double total = sw.Elapsed.TotalMilliseconds; var (ticks, js, parse, _) = InteractiveShootoutKernel.Stats.Take();
Array.Sort(each);
// the background path: 2 steps per batch, as a 30 fps frame asks
sw.Restart();
for (int i = 0; i < 300; i++) { game.BeginTicks(new[] { idle, idle }); game.Collect(); }
double batched = sw.Elapsed.TotalMilliseconds / 600;
string line = FormattableString.Invariant($"{runtime}: session {create:0} ms; step {total / N:0.00} ms (JS {js:0.00}, state {parse:0.00}; median {each[N / 2]:0.00}, p95 {each[N * 95 / 100]:0.00}, max {each[^1]:0.0}), batched {batched:0.00} ms; GC gen0 {GC.CollectionCount(0) - gc0}, gen2 {GC.CollectionCount(2) - gc2} over {N} steps; {Environment.ProcessorCount} cores");
Console.WriteLine(line);
if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true") Console.WriteLine("::notice title=Rink step cost::" + line);
