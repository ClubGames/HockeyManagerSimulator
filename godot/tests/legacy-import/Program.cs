using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;

static void Assert(bool ok, string message)
{
    if (!ok) throw new Exception("ASSERT FAILED: " + message);
}

string root = Path.Combine(Path.GetTempPath(), "hms-legacy-import-" + Guid.NewGuid().ToString("N"));
string slotsDir = Path.Combine(root, "careers");
string handoffDir = Path.Combine(root, "handoff");
string indexPath = Path.Combine(root, "index.json");

try
{
    Directory.CreateDirectory(handoffDir);
    var repo = new CareerSaveRepository(slotsDir);
    const long now = 1_790_000_000_000;

    // 1. Wrapped khl-gm-save with old 3-point score, missing arrays, old club short, injury & fatigue defaults.
    string wrapped = """
    {
      "format": "khl-gm-save",
      "version": 1,
      "state": {
        "version": 1,
        "userTeamId": "avangard",
        "phase": "offseason",
        "league": { "season": "2026/27" },
        "teamOrder": ["avangard", "shanghai-dragons"],
        "teams": {
          "avangard": {
            "id": "avangard",
            "name": "Авангард",
            "conference": "Восток",
            "budget": 1800000000,
            "record": { "gp": 5, "w": 3, "otw": 1, "sow": 0, "l": 0, "otl": 1, "sol": 0, "gf": 18, "ga": 10, "points": 99 }
          },
          "shanghai-dragons": {
            "id": "shanghai-dragons",
            "name": "Шанхай Дрэгонс",
            "short": "ШАН",
            "conference": "Запад",
            "budget": 1200000000,
            "record": { "gp": 5, "w": 2, "otw": 0, "sow": 1, "l": 2, "otl": 0, "sol": 0, "gf": 12, "ga": 11, "points": 9, "capPenaltyPoints": 1 }
          }
        },
        "players": {
          "p1": { "id": "p1", "name": "Игрок", "teamId": "avangard", "inLtir": true, "injury": { "days": 0 } }
        },
        "schedule": [
          [ { "id": 1, "home": "avangard", "away": "shanghai-dragons", "played": true, "result": { "home": 3, "away": 2 } } ]
        ]
      }
    }
    """;

    var loaded = LegacySaveImporter.ImportText(repo, wrapped, now);
    var st = loaded.State;
    Assert(st["version"]!.GetValue<int>() == 2, "version must be normalized to 2");
    Assert(!string.IsNullOrEmpty(st["saveId"]!.GetValue<string>()), "saveId must be generated");
    Assert(st["saveName"]!.GetValue<string>() == "Авангард", "saveName defaults to user team name");
    Assert(st["createdAt"]!.GetValue<long>() == now, "createdAt defaults to now");
    Assert(st["news"] is JsonArray && st["offers"] is JsonArray && st["trophies"] is JsonArray, "missing arrays initialized");
    Assert(st["scouting"]?["knowledge"] is JsonObject && st["scouting"]?["assignments"] is JsonArray, "scouting initialized");
    Assert(st["tradeBlock"]?["wants"]?["positions"] is JsonArray, "tradeBlock initialized");
    Assert(st["league"]?["foreignLimit"]!.GetValue<int>() == NationalityRules.DefaultForeignLimit, "foreignLimit defaulted");

    // 2-point rule recompute: avangard (3+1)*2 + 1 = 9; shanghai-dragons (2+1)*2 - 1 = 5.
    var avRecord = st["teams"]!["avangard"]!["record"]!.AsObject();
    var shTeam = st["teams"]!["shanghai-dragons"]!.AsObject();
    Assert(avRecord["points"]!.GetValue<int>() == 9, "avangard points recomputed to 9");
    Assert(shTeam["record"]!["points"]!.GetValue<int>() == 5, "shanghai-dragons points recomputed to 5 with cap penalty");
    Assert(shTeam["short"]!.GetValue<string>() == "ШХД", "shanghai-dragons short migrated");
    Assert(st["teams"]!["avangard"]!["tactics"]?["forecheck"]!.GetValue<string>() == "balanced", "tactics defaulted");
    Assert(st["teams"]!["avangard"]!["facilities"]?["medical"]!.GetValue<int>() == 2, "rich club facilities defaulted");

    // Player cleanup in offseason with expired/invalid injury.
    var p1 = st["players"]!["p1"]!.AsObject();
    Assert(p1["fatigue"]!.GetValue<int>() == 0, "fatigue defaulted");
    Assert(p1["injury"] == null, "zero-day injury cleared");
    Assert(p1["inLtir"]!.GetValue<bool>() == false, "inLtir cleared in offseason without injury");

    // Played game result arrays defaulted.
    var res = st["schedule"]![0]![0]!["result"]!.AsObject();
    Assert(res["events"] is JsonArray && res["lines"] is JsonObject && res["homeDressed"] is JsonArray && res["awayDressed"] is JsonArray, "game result defaults");

    // 2. Bare (unwrapped) JSON import works too.
    string bare = """
    {"saveId":"old-bare-1","saveName":"Bare Career","createdAt":1700000000000,"userTeamId":"a","league":{"season":"2026/27"},"teamOrder":["a"],"teams":{"a":{"id":"a","name":"Club A","conference":"Запад","record":{"gp":0,"w":0,"otw":0,"sow":0,"l":0,"otl":0,"sol":0,"gf":0,"ga":0,"points":0}}},"players":{},"schedule":[]}
    """;
    var bareLoaded = LegacySaveImporter.ImportText(repo, bare, now);
    Assert(bareLoaded.State["legacySourceId"]!.GetValue<string>() == "old-bare-1", "legacySourceId preserved");
    Assert(bareLoaded.State["saveId"]!.GetValue<string>() != "old-bare-1", "fresh slot saveId assigned");
    Assert(bareLoaded.State["createdAt"]!.GetValue<long>() == 1700000000000, "existing createdAt preserved");

    // 3. Auto-import scanner imports new files once, skips duplicates & invalid files, never modifies originals.
    string autoFile = Path.Combine(handoffDir, "auto-test.json");
    string badFile = Path.Combine(handoffDir, "corrupt.json");
    File.WriteAllText(autoFile, wrapped);
    File.WriteAllText(badFile, "{not json");
    var beforeSlots = repo.List().Count;

    var firstScan = LegacySaveImporter.ScanAndImport(repo, new[] { handoffDir }, indexPath, now);
    Assert(firstScan.Imported == 1, $"expected 1 auto-imported save, got {firstScan.Imported}");
    Assert(firstScan.Skipped == 1, $"expected 1 skipped corrupt file, got {firstScan.Skipped}");
    Assert(repo.List().Count == beforeSlots + 1, "slot count incremented by 1");
    Assert(File.ReadAllText(autoFile) == wrapped, "original file must never be mutated");

    var secondScan = LegacySaveImporter.ScanAndImport(repo, new[] { handoffDir }, indexPath, now);
    Assert(secondScan.Imported == 0, "second scan must not duplicate saves");
    Assert(repo.List().Count == beforeSlots + 1, "slot count unchanged on second scan");

    // Re-writing identical state with a wrapper timestamp change should still be deduplicated by state hash.
    string wrappedAgain = wrapped.Replace("\"format\": \"khl-gm-save\",", "\"format\": \"khl-gm-save\", \"exportedAt\": \"2026-12-22T00:00:00Z\",");
    File.WriteAllText(Path.Combine(handoffDir, "auto-test-copy.json"), wrappedAgain);
    var thirdScan = LegacySaveImporter.ScanAndImport(repo, new[] { handoffDir }, indexPath, now);
    Assert(thirdScan.Imported == 0, "identical state exported again must not duplicate");

    // 4. Reloaded slot passes LegacySaveEnvelope check cleanly.
    var reloaded = repo.Load(loaded.Id);
    Assert(LegacySaveEnvelope.TryRead(reloaded.State.ToJsonString(), out var env) && env?.StateVersion == 2, "reloaded slot is valid envelope v2");

    Console.WriteLine("Legacy save import tests passed (4/4)");
}
finally
{
    if (Directory.Exists(root)) Directory.Delete(root, true);
}
