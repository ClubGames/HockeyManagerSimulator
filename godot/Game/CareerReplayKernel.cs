using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Presentation-only bridge to the original deterministic box-score reconstruction; never changes career state or RNG.</summary>
public sealed class CareerReplayKernel
{
    private readonly Engine engine;
    public CareerReplayKernel(string script)
    {
        if(string.IsNullOrWhiteSpace(script))throw new ArgumentException("Не найден движок повторов.");
        engine=new Engine(o=>o.TimeoutInterval(TimeSpan.FromSeconds(10)));engine.Execute(script);
    }
    public JsonObject? Build(string state,string goal,string home,string away)
    {
        engine.SetValue("__state",state);engine.SetValue("__event",goal);engine.SetValue("__home",home);engine.SetValue("__away",away);
        string json=engine.Evaluate("HockeyReplayKernel.create(__state,__event,__home,__away)").AsString();
        return JsonNode.Parse(json) as JsonObject;
    }
    public static JsonObject? Create(string script,string state,string goal,string home,string away)=>new CareerReplayKernel(script).Build(state,goal,home,away);
}
