using System;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Applies one complete original game-day transaction to a private Godot slot.</summary>
public sealed class CareerSimulationService
{
    private readonly CareerSaveRepository saves;
    private readonly CareerSimulationKernel kernel;
    public sealed record Step(CareerSaveRepository.Loaded Slot,bool UserPlayed,string? Message);
    public CareerSimulationService(CareerSaveRepository saves,CareerSimulationKernel kernel){this.saves=saves;this.kernel=kernel;}
    public Step Advance(string id,long revision,string action,long now,JsonObject? args=null)
    {
        // Load before starting, and compare again under the repository lock when committing. If the
        // engine throws or another writer wins, no partial simulation is ever saved.
        var loaded=saves.Load(id);if(loaded.Revision!=revision)throw new InvalidOperationException("Карьера уже изменена; откройте её заново.");
        if(loaded.State["godotMatch"]!=null)throw new InvalidOperationException("Сначала завершите или отмените текущий матч.");
        uint seed=loaded.State["godotSimulationRandom"] is JsonValue v&&v.TryGetValue<uint>(out uint n)?n:CareerSimulationKernel.NewSeed();
        var result=kernel.Apply(loaded.State,action,seed,now,args);
        var snapshot=CareerSnapshot.Create(result.State);snapshot["godotSimulationRandom"]=result.RandomState;
        var saved=saves.Save(id,revision,snapshot);return new Step(saved,result.UserPlayed,result.Message);
    }
}
