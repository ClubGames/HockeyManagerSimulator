using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Isolated read-only view of the original trade verdict; no slot or random state is changed.</summary>
public sealed class CareerTradePreview
{
    private readonly string _script; private readonly string _key; private readonly TimeSpan _ts = TimeSpan.FromSeconds(30);
    public CareerTradePreview(string script)
    {
        if(string.IsNullOrWhiteSpace(script))throw new ArgumentException("Не найден движок оценки обменов.");
        _script = script; _key = EngineCache.Key(script, _ts, 0, true);
    }
    private JsonObject Query(string state,string offer,string method)
    {
        return EngineCache.Run(_key, _script, _ts, 0, true, engine =>
        {
            engine.SetValue("__state", state); engine.SetValue("__offer", offer);
            return JsonNode.Parse(engine.Evaluate("HockeyTradePreview." + method + "(__state,__offer)").AsString()) as JsonObject??throw new FormatException("Нет оценки обмена.");
        });
    }
    public JsonObject Evaluate(string state,string offer)=>Query(state,offer,"preview");
    public JsonObject Details(string state,string offer)=>Query(state,offer,"details");
}
