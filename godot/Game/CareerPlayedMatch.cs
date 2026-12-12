using System;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Saves a career match the manager played on the ice. The session (career-play.js) has already
/// played the match; this is the same one-transaction contract as a simulated day: the slot is
/// re-read under its revision, the original commitUserResult runs on the career random stream,
/// and the snapshot replaces the slot atomically. Nothing is written if anything fails.
/// </summary>
public static class CareerPlayedMatch
{
    public sealed record Saved(CareerSaveRepository.Loaded Slot, long GameId, int Recordings);

    public static Saved Commit(CareerSaveRepository saves, string id, long revision, InteractiveShootoutKernel session, long now)
    {
        var slot = saves.Load(id);
        if (slot.Revision != revision) throw new InvalidOperationException("Карьера уже изменена; откройте её заново.");
        if (slot.State["godotMatch"] != null) throw new InvalidOperationException("Сначала завершите или отмените тренерский матч.");
        uint seed = slot.State["godotSimulationRandom"] is JsonValue v && v.TryGetValue<uint>(out uint n) ? n : CareerSimulationKernel.NewSeed();
        var output = session.Commit(seed, now);
        var raw = output["state"] as JsonObject ?? throw new FormatException("Движок не вернул карьеру.");
        long gameId = output["gameId"]!.GetValue<long>();
        uint random = output["randomState"]!.GetValue<uint>();
        var snapshot = CareerSnapshot.Create(raw);
        CareerReplayArchive.AttachPlayed(slot.State, raw, snapshot, gameId, output["clips"] as JsonArray);
        snapshot["godotSimulationRandom"] = random;
        int recordings = 0;
        foreach (var day in snapshot["schedule"]!.AsArray())
            foreach (var game in day!.AsArray())
                if (game is JsonObject g && g["id"] is JsonValue gid && gid.TryGetValue<long>(out long gv) && gv == gameId && g["godotGoalReplays"] is JsonArray clips) recordings = clips.Count;
        return new Saved(saves.Save(id, revision, snapshot), gameId, recordings);
    }
}
