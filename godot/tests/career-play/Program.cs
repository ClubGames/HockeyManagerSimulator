// Jint side of the career played match: the same session, played with neutral input in the
// Godot engine, must commit the very state Node produced, and CareerPlayedMatch must save it
// once under the slot revision with the real rink recordings attached.
using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;

const string Neutral = "{\"mx\":0,\"my\":0,\"sprint\":false,\"shoot\":false,\"deke\":false,\"pass\":false,\"swap\":false,\"faceoff\":false}";
try
{
    string source = File.ReadAllText(args[0]);
    var cases = JsonNode.Parse(File.ReadAllText(args[1]))!.AsArray();
    string temp = Path.Combine(Path.GetTempPath(), "hms-career-play-" + Guid.NewGuid().ToString("N"));
    int n = 0;
    try
    {
        Directory.CreateDirectory(temp); var saves = new CareerSaveRepository(temp);
        foreach (var c in cases)
        {
            string state = c!["state"]!.GetValue<string>(), request = c["request"]!.ToJsonString();
            uint seed = c["seed"]!.GetValue<uint>(), random = c["randomState"]!.GetValue<uint>(); long now = c["now"]!.GetValue<long>();
            InteractiveShootoutKernel Play()
            {
                var kernel = InteractiveShootoutKernel.Career(source, state, request, seed);
                var snap = kernel.Snapshot(); int ticks = 0, played = 0, simAfter = c["simAfter"]?.GetValue<int>() ?? -1;
                while (snap["ended"]?.GetValue<bool>() != true)
                {
                    if (snap["phase"]?.GetValue<string>() == "break") snap = kernel.Next();
                    else if (played == simAfter) snap = kernel.SimRest(); // «Досимулировать», as in Node
                    else { snap = kernel.Tick(Neutral); played++; }
                    if (++ticks > 400000) throw new Exception("match did not end");
                }
                if (snap["score"]!.ToJsonString() != c["score"]!.ToJsonString()) throw new Exception($"case {n}: score {snap["score"]!.ToJsonString()} != Node {c["score"]!.ToJsonString()}");
                return kernel;
            }
            var first = Play();
            var output = first.Commit(random, now);
            var expected = JsonNode.Parse(c["expected"]!.GetValue<string>())!;
            if (!JsonNode.DeepEquals(output, expected))
            {
                var diffs = new System.Collections.Generic.List<string>(); Diff(output, expected, "$", diffs);
                foreach (var d in diffs) Console.WriteLine("::error title=Career play diff::" + d);
                throw new Exception($"case {n}: Jint commit differs from Node ({diffs.Count} shown): " + string.Join(" | ", diffs.Take(3)));
            }
            bool again = false; try { first.Commit(random, now); } catch (Exception) { again = true; }
            if (!again) throw new Exception("commit ran twice");
            // Through the repository: wrong revision and a coach match are refused without a write.
            var slot = saves.Create(JsonNode.Parse(state)!.AsObject());
            slot.State["godotSimulationRandom"] = random; slot = saves.Save(slot.Id, slot.Revision, slot.State);
            bool stale = false; try { CareerPlayedMatch.Commit(saves, slot.Id, slot.Revision - 1, InteractiveShootoutKernel.Career(source, state, request, seed), now); } catch (InvalidOperationException) { stale = true; }
            if (!stale || saves.Load(slot.Id).Revision != slot.Revision) throw new Exception("stale revision was saved");
            var saved = CareerPlayedMatch.Commit(saves, slot.Id, slot.Revision, Play(), now);
            var loaded = saves.Load(slot.Id);
            long gameId = c["gameId"]!.GetValue<long>();
            var game = loaded.State["schedule"]!.AsArray().SelectMany(d => d!.AsArray()).First(g => g!["id"]!.GetValue<long>() == gameId)!;
            // The saved snapshot is slimmed like the original save (result.events emptied), so goals
            // are counted on the raw committed state; each attached recording carries its goal event.
            var raw = expected["state"]!["schedule"]!.AsArray().SelectMany(d => d!.AsArray()).First(g => g!["id"]!.GetValue<long>() == gameId)!;
            int goals = (raw["result"]!["events"] as JsonArray)!.Count(e => e?["type"]?.GetValue<string>() == "goal");
            if (game["godotGoalReplays"] is JsonArray replays && (replays.Count > goals || replays.Any(r => r?["event"]?["type"]?.GetValue<string>() != "goal" || r?["clip"] is not JsonObject)))
                throw new Exception($"case {n}: recording without its goal event");
            int clips = expected["clips"]!.AsArray().Count(x => x != null);
            if (loaded.Revision != slot.Revision + 1 || saved.GameId != gameId || game["played"]?.GetValue<bool>() != true || loaded.State["godotSimulationRandom"]!.GetValue<uint>() != expected["randomState"]!.GetValue<uint>())
                throw new Exception($"case {n}: repository commit wrong");
            if (clips == goals && goals > 0 && (saved.Recordings == 0 || game["godotGoalReplaySource"]?.GetValue<string>() != "rink")) throw new Exception($"case {n}: rink recordings not attached");
            if (goals == 0 && game["godotGoalReplays"] != null) throw new Exception($"case {n}: recordings without goals");
            Console.WriteLine($"Jint career played match {n}: {c["score"]!.ToJsonString()} committed identically, goals {goals}, recordings {saved.Recordings}");
            n++;
        }
    }
    finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    Console.WriteLine($"::notice title=Career played match (Jint)::{n} career matches played in Jint equal Node's commitUserResult and saved once with rink recordings");
}
catch (Exception e) { Console.WriteLine("::error title=Career played match::" + e.Message); Environment.Exit(1); }

static string Short(JsonNode? n) { var t = n?.ToJsonString() ?? "null"; return t.Length > 160 ? t[..160] + "…" : t; }
static void Diff(JsonNode? a, JsonNode? b, string path, System.Collections.Generic.List<string> output)
{
    if (output.Count >= 12 || JsonNode.DeepEquals(a, b)) return;
    if (a is JsonObject oa && b is JsonObject ob)
    {
        foreach (var (k, v) in oa) if (!ob.ContainsKey(k)) output.Add($"{path}.{k}: only in Jint = {Short(v)}"); else Diff(v, ob[k], path + "." + k, output);
        foreach (var (k, v) in ob) if (!oa.ContainsKey(k) && output.Count < 12) output.Add($"{path}.{k}: only in Node = {Short(v)}");
        return;
    }
    if (a is JsonArray xa && b is JsonArray xb)
    {
        if (xa.Count != xb.Count) output.Add($"{path}: length Jint {xa.Count} vs Node {xb.Count}");
        for (int i = 0; i < Math.Min(xa.Count, xb.Count); i++) Diff(xa[i], xb[i], $"{path}[{i}]", output);
        return;
    }
    output.Add($"{path}: Jint {Short(a)} vs Node {Short(b)}");
}
