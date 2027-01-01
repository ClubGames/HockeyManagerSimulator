using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Original derived inbox, isolated from simulation and RNG. List never writes to the slot.</summary>
public sealed class CareerInboxKernel
{
    private readonly string _script; private readonly string _key; private readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);
    public CareerInboxKernel(string script)
    {
        if(string.IsNullOrWhiteSpace(script))throw new ArgumentException("Не найден движок входящих.");
        _script = script; _key = EngineCache.Key(script, _timeout, 0, false);
    }
    /// <summary>Shared engine (see <see cref="EngineCache"/>); the wrapper stays per-instance.</summary>
    public JsonArray List(string state)
    {
        return EngineCache.Run(_key, _script, _timeout, 0, false, engine =>
        {
            engine.SetValue("__state", state);
            return JsonNode.Parse(engine.Evaluate("HockeyInboxKernel.list(__state)").AsString()) as JsonArray??throw new FormatException("Нет списка задач.");
        });
    }
    public JsonObject Dismiss(string state,string id)
    {
        return EngineCache.Run(_key, _script, _timeout, 0, false, engine =>
        {
            engine.SetValue("__state", state); engine.SetValue("__id", id);
            return JsonNode.Parse(engine.Evaluate("HockeyInboxKernel.dismiss(__state,__id)").AsString()) as JsonObject??throw new FormatException("Нет состояния карьеры.");
        });
    }
    public CareerSaveRepository.Loaded Dismiss(CareerSaveRepository saves,string id,long revision,string task)
    {
        var slot=saves.Load(id);if(slot.Revision!=revision)throw new InvalidOperationException("Карьера уже изменена; откройте её заново.");
        if(slot.State["godotMatch"]!=null)throw new InvalidOperationException("Сначала завершите или отмените текущий матч.");
        var state=Dismiss(slot.State.ToJsonString(),task);
        return saves.Save(id,revision,CareerSnapshot.Create(state));
    }
}
