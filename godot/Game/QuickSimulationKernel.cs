using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Runs an isolated, unsaved exhibition using the original JavaScript rules.</summary>
public static class QuickSimulationKernel
{
    public static JsonObject Run(string source,string roster,string request,uint seed)
    {
        if(string.IsNullOrWhiteSpace(source)||string.IsNullOrWhiteSpace(roster))throw new ArgumentException("Нет данных встроенной лиги или движка.");
        var engine=new Engine(options=>options.TimeoutInterval(TimeSpan.FromMinutes(2)));
        engine.Execute(source);
        engine.SetValue("__roster",roster);engine.SetValue("__request",request);engine.SetValue("__seed",(double)seed);
        string text=engine.Evaluate("HockeyQuickSimulation.simulate(__roster, __request, __seed)").AsString();
        return JsonNode.Parse(text) as JsonObject??throw new FormatException("Некорректный результат быстрого матча.");
    }
}
