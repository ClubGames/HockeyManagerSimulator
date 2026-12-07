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
        engine=new Engine(o=>o.TimeoutInterval(TimeSpan.FromSeconds(30)));engine.Execute(script);
    }
    public JsonObject Evaluate(string state,string offer)
    {
        engine.SetValue("__state",state);engine.SetValue("__offer",offer);
        return JsonNode.Parse(engine.Evaluate("HockeyTradePreview.preview(__state,__offer)").AsString()) as JsonObject??throw new FormatException("Нет оценки обмена.");
    }
}
