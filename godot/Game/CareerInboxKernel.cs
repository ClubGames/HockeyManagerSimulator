using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Original derived inbox, isolated from simulation and RNG. List never writes to the slot.</summary>
public sealed class CareerInboxKernel
{
    private readonly Engine engine;
    public CareerInboxKernel(string script)
    {
        if(string.IsNullOrWhiteSpace(script))throw new ArgumentException("Не найден движок входящих.");
        engine=new Engine(o=>o.TimeoutInterval(TimeSpan.FromSeconds(20)));engine.Execute(script);
    }
    public JsonArray List(string state)
    {
        engine.SetValue("__state",state);
        return JsonNode.Parse(engine.Evaluate("HockeyInboxKernel.list(__state)").AsString()) as JsonArray??throw new FormatException("Нет списка задач.");
    }
    public JsonObject Dismiss(string state,string id)
    {
        engine.SetValue("__state",state);engine.SetValue("__id",id);
        return JsonNode.Parse(engine.Evaluate("HockeyInboxKernel.dismiss(__state,__id)").AsString()) as JsonObject??throw new FormatException("Нет состояния карьеры.");
    }
    public CareerSaveRepository.Loaded Dismiss(CareerSaveRepository saves,string id,long revision,string task)
    {
        var slot=saves.Load(id);if(slot.Revision!=revision)throw new InvalidOperationException("Карьера уже изменена; откройте её заново.");
        if(slot.State["godotMatch"]!=null)throw new InvalidOperationException("Сначала завершите или отмените текущий матч.");
        var state=Dismiss(slot.State.ToJsonString(),task);
        return saves.Save(id,revision,CareerSnapshot.Create(state));
    }
}
