using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Applies one complete original game-day transaction to a private Godot slot.</summary>
public sealed class CareerSimulationService
{
    private readonly CareerSaveRepository saves;
    private readonly CareerSimulationKernel kernel;
    public sealed record Step(CareerSaveRepository.Loaded Slot,bool UserPlayed,string? Message);
    public CareerSimulationService(CareerSaveRepository saves,CareerSimulationKernel kernel){this.saves=saves;this.kernel=kernel;}
    public Step Advance(string id,long revision,string action,long now,JsonObject? args=null,string replaySource="")
    {
        // Load before starting, and compare again under the repository lock when committing. If the
        // engine throws or another writer wins, no partial simulation is ever saved.
        var loaded=saves.Load(id);if(loaded.Revision!=revision)throw new InvalidOperationException("Карьера уже изменена; откройте её заново.");
        if(loaded.State["godotMatch"]!=null)throw new InvalidOperationException("Сначала завершите или отмените текущий матч.");
        uint seed=loaded.State["godotSimulationRandom"] is JsonValue v&&v.TryGetValue<uint>(out uint n)?n:CareerSimulationKernel.NewSeed();
        var result=kernel.Apply(loaded.State,action,seed,now,args);
        var snapshot=CareerSnapshot.Create(result.State);snapshot["godotSimulationRandom"]=result.RandomState;
        // Reconstruct goal replay clips for the user's games this step played (presentation-only: it
        // never changes the score, simulation or RNG; a failure simply leaves the match without replays).
        if(!string.IsNullOrWhiteSpace(replaySource)) AttachNewReplays(loaded.State,result.State,snapshot,replaySource);
        var saved=saves.Save(id,revision,snapshot);return new Step(saved,result.UserPlayed,result.Message);
    }
    private static void AttachNewReplays(JsonObject before,JsonObject raw,JsonObject snapshot,string replaySource)
    {
        string user=before["userTeamId"] is JsonValue u&&u.TryGetValue<string>(out var id)?id:"";
        if(string.IsNullOrEmpty(user))return;
        var beforePlayed=new HashSet<long>();
        foreach(var day in before["schedule"] as JsonArray ?? new JsonArray())
            if(day is JsonArray games) foreach(var node in games)
                if(node is JsonObject g&&g["id"] is JsonValue beforeId&&beforeId.TryGetValue<long>(out long beforeGid)&&Truth(g["played"]))beforePlayed.Add(beforeGid);
        CareerReplayKernel? kernel=null;
        foreach(var day in raw["schedule"] as JsonArray ?? new JsonArray())
            if(day is JsonArray games) foreach(var node in games)
                if(node is JsonObject g&&g["id"] is JsonValue played&&played.TryGetValue<long>(out long gid)&&!beforePlayed.Contains(gid)&&Truth(g["played"])&&(String(g["home"])==user||String(g["away"])==user))
                {
                    try{kernel??=new CareerReplayKernel(replaySource);}catch(Exception){return;}
                    CareerReplayArchive.Attach(before,raw,snapshot,gid,replaySource,kernel);
                }
    }
    // JSON arrays and objects, including empty ones, are truthy in JavaScript.
    private static bool Truth(JsonNode? node)
    {
        if(node==null)return false;
        if(node is not JsonValue value)return true;
        if(value.TryGetValue<bool>(out var b))return b;
        if(value.TryGetValue<string>(out var s))return s.Length>0;
        if(value.TryGetValue<double>(out var n))return n!=0&&!double.IsNaN(n);
        return true;
    }
    private static string? String(JsonNode? n)=>n is JsonValue v&&v.TryGetValue<string>(out var s)?s:null;
}
