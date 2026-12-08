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
    private readonly string liveSource,liveHash,live3Source,live3Hash,live4Source,live4Hash,live5Source,live5Hash,live6Source,live6Hash,live7Source,live7Hash;
    private CareerSimulationKernel? liveKernel,live3Kernel,live4Kernel,live5Kernel,live6Kernel,live7Kernel;
    public CareerMatchSession(CareerSaveRepository saves,CareerSimulationKernel kernel,string source,string replaySource="",string liveSource="",string live3Source="",string live4Source="",string live5Source="",string live6Source="",string live7Source="")
    { this.saves=saves;this.kernel=kernel;this.replaySource=replaySource;this.liveSource=liveSource;this.live3Source=live3Source;this.live4Source=live4Source;this.live5Source=live5Source;this.live6Source=live6Source;this.live7Source=live7Source;live7Hash=Hash(live7Source);live6Hash=Hash(live6Source);live5Hash=Hash(live5Source);live4Hash=Hash(live4Source);engineHash=Hash(source);liveHash=Hash(liveSource);live3Hash=Hash(live3Source); }
    private static string Hash(string source)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
    private CareerSaveRepository.Loaded Load(string id,long revision)
    { var slot=saves.Load(id);if(slot.Revision!=revision)throw new InvalidOperationException("Карьера уже изменена; откройте её заново.");return slot; }
    private static uint Seed(JsonObject state)=>state["godotSimulationRandom"] is JsonValue v&&v.TryGetValue<uint>(out uint n)?n:CareerSimulationKernel.NewSeed();
    private static JsonObject Arguments(JsonObject journal,bool commit)=>new(){["gameId"]=journal["gameId"]!.DeepClone(),["steps"]=journal["steps"]!.DeepClone(),["commit"]=commit};
    private CareerSimulationKernel.Result Replay(JsonObject state,JsonObject journal,bool commit)
    {
        int version=journal["version"]?.GetValue<int>()??0;
        var engine=version==7?(live7Kernel??=new CareerSimulationKernel(live7Source)):version==6?(live6Kernel??=new CareerSimulationKernel(live6Source)):version==5?(live5Kernel??=new CareerSimulationKernel(live5Source)):version==4?(live4Kernel??=new CareerSimulationKernel(live4Source)):version==3?(live3Kernel??=new CareerSimulationKernel(live3Source)):version==2?(liveKernel??=new CareerSimulationKernel(liveSource)):kernel;
        return engine.Apply(state,"coachMatch",journal["seed"]!.GetValue<uint>(),journal["now"]!.GetValue<long>(),Arguments(journal,commit));
    }
    private JsonObject Journal(JsonObject state)
    {
        var j=state["godotMatch"] as JsonObject??throw new InvalidOperationException("Матч не начат.");
        int version=j["version"]?.GetValue<int>()??0;
        if((version!=1&&version!=2&&version!=3&&version!=4&&version!=5&&version!=6&&version!=7)||j["engine"]?.GetValue<string>()!=engineHash||(version==2&&(string.IsNullOrWhiteSpace(liveSource)||j["liveEngine"]?.GetValue<string>()!=liveHash))||(version==3&&(string.IsNullOrWhiteSpace(live3Source)||j["liveEngine"]?.GetValue<string>()!=live3Hash))||(version==4&&(string.IsNullOrWhiteSpace(live4Source)||j["liveEngine"]?.GetValue<string>()!=live4Hash))||(version==5&&(string.IsNullOrWhiteSpace(live5Source)||j["liveEngine"]?.GetValue<string>()!=live5Hash))||(version==6&&(string.IsNullOrWhiteSpace(live6Source)||j["liveEngine"]?.GetValue<string>()!=live6Hash))||(version==7&&(string.IsNullOrWhiteSpace(live7Source)||j["liveEngine"]?.GetValue<string>()!=live7Hash)))throw new InvalidOperationException("Версия движка матча изменилась. Отмените матч, чтобы продолжить карьеру.");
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
        uint seed=Seed(slot.State);int version=!string.IsNullOrWhiteSpace(live7Source)?7:!string.IsNullOrWhiteSpace(live6Source)?6:!string.IsNullOrWhiteSpace(live5Source)?5:!string.IsNullOrWhiteSpace(live4Source)?4:!string.IsNullOrWhiteSpace(live3Source)?3:string.IsNullOrWhiteSpace(liveSource)?1:2;var j=new JsonObject{["version"]=version,["engine"]=engineHash,["gameId"]=gameId,["seed"]=seed,["now"]=now,["steps"]=new JsonArray()};
        if(version==2)j["liveEngine"]=liveHash;else if(version==3)j["liveEngine"]=live3Hash;else if(version==4)j["liveEngine"]=live4Hash;else if(version==5)j["liveEngine"]=live5Hash;else if(version==6)j["liveEngine"]=live6Hash;else if(version==7)j["liveEngine"]=live7Hash;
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
        if(j["version"]?.GetValue<int>()>=2&&j["steps"] is JsonArray steps&&steps.Count>0&&steps[^1]?["interventions"] is JsonArray actions&&actions.Count>0&&position+1e-6<actions[^1]!["elapsed"]!.GetValue<double>())throw new InvalidOperationException("Нельзя вернуться до сохранённого решения тренера.");
        Verify(slot.State,j);j["revealCursor"]=position;return saves.Save(id,revision,slot.State);
    }
    /// <summary>Replan only unseen events and persist the action, result, random state and playback cursor atomically.</summary>
    public CareerSaveRepository.Loaded Intervene(string id,long revision,double elapsed,string kind)
    {
        if(!double.IsFinite(elapsed)||elapsed<0||elapsed>1200||kind is not ("press" or "protect" or "timeout" or "fore_balanced" or "fore_aggressive" or "fore_trap" or "style_balanced" or "style_shoot" or "style_cycle" or "bench_short" or "bench_full" or "pull" or "return" or "goalie" or "swap_12" or "swap_13" or "swap_14" or "swap_23" or "swap_24" or "swap_34"))throw new ArgumentException("Недопустимое тренерское вмешательство.");
        var slot=Load(id,revision);var j=Journal(slot.State);
        int version=j["version"]?.GetValue<int>()??0;
        if((version!=2&&version!=3&&version!=4&&version!=5&&version!=6&&version!=7)||!Pending(j)||j["steps"] is not JsonArray steps||steps.Count==0||(version==2&&kind is not ("press" or "protect" or "timeout"))||(version<4&&kind.StartsWith("swap_",StringComparison.Ordinal)))throw new InvalidOperationException("Вмешательство в этом матче недоступно.");
        if(j["revealCursor"] is JsonValue cursor&&cursor.TryGetValue<double>(out double saved)&&elapsed+1e-6<saved)throw new InvalidOperationException("Нельзя изменить уже просмотренный отрезок.");
        Verify(slot.State,j);
        var step=steps[^1]!.AsObject();if(step["interventions"]==null)step["interventions"]=new JsonArray();
        step["interventions"]!.AsArray().Add(new JsonObject{["elapsed"]=elapsed,["kind"]=kind});
        var result=Replay(slot.State,j,false);j["view"]=result.Match!.DeepClone();j["randomAfter"]=result.RandomState;j["revealCursor"]=elapsed;
        return saves.Save(id,revision,slot.State);
    }
    public CareerSaveRepository.Loaded Advance(string id,long revision,JsonObject step)
    {
        var slot=Load(id,revision);var j=Journal(slot.State);var previous=Verify(slot.State,j);
        if(Pending(j))throw new InvalidOperationException("Сначала завершите или пропустите просмотр периода.");
        if(previous.Match!["status"]!.GetValue<string>()=="done")throw new InvalidOperationException("Матч завершён.");
        if(step.ContainsKey("ppChange")&&j["version"]?.GetValue<int>() is not (6 or 7))throw new InvalidOperationException("Перестановка большинства недоступна в этой версии матча.");
        if(step.ContainsKey("swapChange")&&j["version"]?.GetValue<int>()!=7)throw new InvalidOperationException("Перестановка игроков недоступна в этой версии матча.");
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
