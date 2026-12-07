using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Persistent, deterministic match journal. Each revealed block is saved before display.</summary>
public sealed class CareerMatchSession
{
    private readonly CareerSaveRepository saves;
    private readonly CareerSimulationKernel kernel;
    private readonly string engineHash;
    private readonly string replaySource;
    public CareerMatchSession(CareerSaveRepository saves,CareerSimulationKernel kernel,string source,string replaySource="")
    { this.saves=saves;this.kernel=kernel;this.replaySource=replaySource;engineHash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source))); }
    private CareerSaveRepository.Loaded Load(string id,long revision)
    { var slot=saves.Load(id);if(slot.Revision!=revision)throw new InvalidOperationException("Карьера уже изменена; откройте её заново.");return slot; }
    private static uint Seed(JsonObject state)=>state["godotSimulationRandom"] is JsonValue v&&v.TryGetValue<uint>(out uint n)?n:CareerSimulationKernel.NewSeed();
    private static JsonObject Arguments(JsonObject journal,bool commit)=>new(){["gameId"]=journal["gameId"]!.DeepClone(),["steps"]=journal["steps"]!.DeepClone(),["commit"]=commit};
    private CareerSimulationKernel.Result Replay(JsonObject state,JsonObject journal,bool commit)
    { return kernel.Apply(state,"coachMatch",journal["seed"]!.GetValue<uint>(),journal["now"]!.GetValue<long>(),Arguments(journal,commit)); }
    private JsonObject Journal(JsonObject state)
    {
        var j=state["godotMatch"] as JsonObject??throw new InvalidOperationException("Матч не начат.");
        if(j["version"]?.GetValue<int>()!=1||j["engine"]?.GetValue<string>()!=engineHash)throw new InvalidOperationException("Версия движка матча изменилась. Отмените матч, чтобы продолжить карьеру.");
        return j;
    }
    private CareerSimulationKernel.Result Verify(JsonObject state,JsonObject j)
    {
        var r=Replay(state,j,false);
        if(!JsonNode.DeepEquals(r.Match,j["view"])||r.RandomState!=j["randomAfter"]!.GetValue<uint>())throw new InvalidOperationException("Матч не воспроизводится. Отмените матч, чтобы продолжить карьеру.");
        return r;
    }
    public CareerSaveRepository.Loaded Start(string id,long revision,long gameId,long now)
    {
        var slot=Load(id,revision);if(slot.State["godotMatch"]!=null)throw new InvalidOperationException("Матч уже начат.");
        uint seed=Seed(slot.State);var j=new JsonObject{["version"]=1,["engine"]=engineHash,["gameId"]=gameId,["seed"]=seed,["now"]=now,["steps"]=new JsonArray()};
        var r=Replay(slot.State,j,false);j["view"]=r.Match!.DeepClone();j["randomAfter"]=r.RandomState;
        slot.State["godotMatch"]=j;slot.State["godotSimulationRandom"]=seed;return saves.Save(id,revision,slot.State);
    }
    private static bool Pending(JsonObject j)=>j["revealPending"] is JsonValue v && v.TryGetValue<bool>(out bool pending) && pending;
    public CareerSaveRepository.Loaded Reveal(string id,long revision)
    {
        var slot=Load(id,revision);var j=Journal(slot.State);
        if(!Pending(j))throw new InvalidOperationException("Нет ожидающего просмотра периода.");
        Verify(slot.State,j);j["revealPending"]=false;j.Remove("revealCursor");return saves.Save(id,revision,slot.State);
    }
    /// <summary>Save a presentation position, never touching the match result or random stream.</summary>
    public CareerSaveRepository.Loaded Checkpoint(string id,long revision,double position)
    {
        if(!double.IsFinite(position)||position<0||position>50000)throw new ArgumentOutOfRangeException(nameof(position));
        var slot=Load(id,revision);var j=Journal(slot.State);if(!Pending(j))throw new InvalidOperationException("Нет ожидающего просмотра периода.");
        Verify(slot.State,j);j["revealCursor"]=position;return saves.Save(id,revision,slot.State);
    }
    public CareerSaveRepository.Loaded Advance(string id,long revision,JsonObject step)
    {
        var slot=Load(id,revision);var j=Journal(slot.State);var previous=Verify(slot.State,j);
        if(Pending(j))throw new InvalidOperationException("Сначала завершите или пропустите просмотр периода.");
        if(previous.Match!["status"]!.GetValue<string>()=="done")throw new InvalidOperationException("Матч завершён.");
        j["steps"]!.AsArray().Add(step.DeepClone());var r=Replay(slot.State,j,false);
        j["view"]=r.Match!.DeepClone();j["randomAfter"]=r.RandomState;j.Remove("revealCursor");j["revealPending"]=true;return saves.Save(id,revision,slot.State);
    }
    public CareerSaveRepository.Loaded Commit(string id,long revision)
    {
        var slot=Load(id,revision);var j=Journal(slot.State);var previous=Verify(slot.State,j);
        if(Pending(j))throw new InvalidOperationException("Сначала завершите или пропустите просмотр периода.");
        if(previous.Match!["status"]!.GetValue<string>()!="done")throw new InvalidOperationException("Матч ещё не завершён.");
        var r=Replay(slot.State,j,true);var state=CareerSnapshot.Create(r.State);
        CareerReplayArchive.Attach(slot.State,r.State,state,j["gameId"]!.GetValue<long>(),replaySource);
        state.Remove("godotMatch");state["godotSimulationRandom"]=r.RandomState;return saves.Save(id,revision,state);
    }
    public CareerSaveRepository.Loaded Cancel(string id,long revision)
    {
        var slot=Load(id,revision);var j=slot.State["godotMatch"] as JsonObject??throw new InvalidOperationException("Матч не начат.");
        // Even after a version change consume the random stream already revealed; never reroll by cancellation.
        slot.State["godotSimulationRandom"]=j["randomAfter"]!.DeepClone();slot.State.Remove("godotMatch");return saves.Save(id,revision,slot.State);
    }
}
