using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Isolated read-only view of the original trade verdict; no slot or random state is changed.</summary>
public sealed class CareerTradePreview
{
    private readonly Engine engine;
    public CareerTradePreview(string script)
    {
        if(string.IsNullOrWhiteSpace(script))throw new ArgumentException("Не найден движок оценки обменов.");
        engine=new Engine(o=>o.TimeoutInterval(TimeSpan.FromSeconds(30)));V8Math.Install(engine);engine.Execute(script);
    }
    private JsonObject Query(string state,string offer,string method)
    {
        engine.SetValue("__state",state);engine.SetValue("__offer",offer);
        return JsonNode.Parse(engine.Evaluate("HockeyTradePreview."+method+"(__state,__offer)").AsString()) as JsonObject??throw new FormatException("Нет оценки обмена.");
    }
    public JsonObject Evaluate(string state,string offer)=>Query(state,offer,"preview");
    public JsonObject Details(string state,string offer)=>Query(state,offer,"details");
}
