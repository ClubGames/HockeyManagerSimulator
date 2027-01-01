using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Runs an isolated, unsaved exhibition using the original JavaScript rules.</summary>
public static class QuickSimulationKernel
{
    /// <summary>Derives one presentation block from an unsaved result without resimulating it.</summary>
    public static JsonObject PreparePlayback(string source,string result,int index)
    {
        if(string.IsNullOrWhiteSpace(source))throw new ArgumentException("Нет движка просмотра.");
        var ts = TimeSpan.FromMinutes(2);
        return EngineCache.Run(EngineCache.Key(source, ts, 0, true), source, ts, 0, true, engine =>
        {
            engine.SetValue("__result", result); engine.SetValue("__index", index);
            string text = engine.Evaluate("HockeyQuickPlayback.prepare(__result, __index)").AsString();
            return JsonNode.Parse(text) as JsonObject??throw new FormatException("Некорректные данные просмотра.");
        });
    }
    public static JsonObject Run(string source,string roster,string request,uint seed)
    {
        if(string.IsNullOrWhiteSpace(source)||string.IsNullOrWhiteSpace(roster))throw new ArgumentException("Нет данных встроенной лиги или движка.");
        var ts = TimeSpan.FromMinutes(2);
        return EngineCache.Run(EngineCache.Key(source, ts, 0, true), source, ts, 0, true, engine =>
        {
            engine.SetValue("__roster", roster); engine.SetValue("__request", request); engine.SetValue("__seed", (double)seed);
            string text = engine.Evaluate("HockeyQuickSimulation.simulate(__roster, __request, __seed)").AsString();
            return JsonNode.Parse(text) as JsonObject??throw new FormatException("Некорректный результат быстрого матча.");
        });
    }
}
