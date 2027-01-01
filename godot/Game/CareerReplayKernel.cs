using System;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Presentation-only bridge to the original deterministic box-score reconstruction; never changes career state or RNG.</summary>
public sealed class CareerReplayKernel
{
    private readonly string _script; private readonly string _key; private readonly TimeSpan _ts = TimeSpan.FromSeconds(10);
    public CareerReplayKernel(string script)
    {
        if(string.IsNullOrWhiteSpace(script))throw new ArgumentException("Не найден движок повторов.");
        _script = script; _key = EngineCache.Key(script, _ts, 0, false);
    }
    public JsonObject? Build(string state,string goal,string home,string away)
    {
        return EngineCache.Run(_key, _script, _ts, 0, false, engine =>
        {
            engine.SetValue("__state", state); engine.SetValue("__event", goal); engine.SetValue("__home", home); engine.SetValue("__away", away);
            string json = engine.Evaluate("HockeyReplayKernel.create(__state,__event,__home,__away)").AsString();
            return JsonNode.Parse(json) as JsonObject;
        });
    }
    public static JsonObject? Create(string script,string state,string goal,string home,string away)=>new CareerReplayKernel(script).Build(state,goal,home,away);
    private static readonly object MicroLock = new();
    private static Engine? MicroEngine;
    private static string? MicroScript;
    /// <summary>Generates a real PlayRink (bots-vs-bots physics) micro-episode clip from interactive-shootout.js; returns null when unavailable.</summary>
    public static JsonObject? SimulateMicro(string microScript,string state,string goal,string home,string away,uint seed)
    {
        if(string.IsNullOrWhiteSpace(microScript))return null;
        lock(MicroLock)
        {
            if(MicroEngine==null||MicroScript!=microScript)
            {
                var created=new Engine(o=>o.TimeoutInterval(TimeSpan.FromSeconds(15)).LimitRecursion(4000));
                created.Execute(microScript);
                MicroEngine=created;MicroScript=microScript;
            }
            var e=MicroEngine;
            e.SetValue("__state",state);e.SetValue("__event",goal);e.SetValue("__home",home);e.SetValue("__away",away);e.SetValue("__seed",(double)seed);
            try
            {
                string json=e.Evaluate("typeof HockeyInteractiveShootout?.simulateGoalReplay==='function'?HockeyInteractiveShootout.simulateGoalReplay(__state,__event,__home,__away,__seed):'null'").AsString();
                return json=="null"?null:JsonNode.Parse(json) as JsonObject;
            }
            catch { MicroEngine=null; MicroScript=null; throw; }
        }
    }
    public static JsonObject? CreateOrMicro(string microScript,string fallbackScript,string state,string goal,string home,string away,uint seed)
    {
        try{if(SimulateMicro(microScript,state,goal,home,away,seed) is JsonObject micro)return micro;}
        catch{ /* fall back to deterministic reconstruction */ }
        return Create(fallbackScript,state,goal,home,away);
    }
}
