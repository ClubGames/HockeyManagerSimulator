using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Presentation-only bridge to the original deterministic box-score reconstruction; never changes career state or RNG.</summary>
public static class CareerReplayKernel
{
    public static JsonObject? Create(string script,string state,string goal,string home,string away)
    {
        if(string.IsNullOrWhiteSpace(script))throw new ArgumentException("Не найден движок повторов.");
        var js=new Engine(o=>o.TimeoutInterval(TimeSpan.FromSeconds(10)));js.Execute(script);
        js.SetValue("__state",state);js.SetValue("__event",goal);js.SetValue("__home",home);js.SetValue("__away",away);
        string json=js.Evaluate("HockeyReplayKernel.create(__state,__event,__home,__away)").AsString();
        return JsonNode.Parse(json) as JsonObject;
    }
}
