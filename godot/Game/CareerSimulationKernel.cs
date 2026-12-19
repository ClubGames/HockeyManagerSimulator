using System;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Executes the actual TypeScript game rules bundled as JavaScript in an isolated Jint engine.
/// This is a migration bridge, not a C# rewrite. It has no filesystem or CLR access.
/// </summary>
public sealed class CareerSimulationKernel
{
    private readonly Engine engine;
    private readonly object gate=new();
    private bool invalid;
    public sealed record Result(JsonObject State,uint RandomState,bool UserPlayed,string? Message=null,JsonObject? Match=null);
    public CareerSimulationKernel(string source,TimeSpan? timeout=null)
    {
        if(string.IsNullOrWhiteSpace(source))throw new ArgumentException("Career simulation script is missing",nameof(source));
        engine=new Engine(options=>options.TimeoutInterval(timeout??TimeSpan.FromMinutes(5)));
        V8Math.Install(engine);
        engine.Execute(source);
    }
    /// <summary>Works on a serialized copy; the supplied state is never modified on failure.</summary>
    public Result Apply(JsonObject state,string action,uint randomState,long now,JsonObject? args=null)
    {
        if(string.IsNullOrEmpty(action))throw new ArgumentException("Unknown career action",nameof(action));
        lock(gate)
        {
            if(invalid)throw new InvalidOperationException("Simulation engine must be recreated after an error.");
            try
            {
                engine.SetValue("__hmsInput",state.ToJsonString());engine.SetValue("__hmsAction",action);engine.SetValue("__hmsSeed",(double)randomState);engine.SetValue("__hmsNow",(double)now);engine.SetValue("__hmsArgs",args?.ToJsonString()??"{}");
                string text=engine.Evaluate("HockeyCareerKernel.apply(__hmsInput, __hmsAction, __hmsSeed, __hmsNow, __hmsArgs)").AsString();
                var output=JsonNode.Parse(text) as JsonObject??throw new FormatException("Invalid simulation result");
                var updated=output["state"] as JsonObject??throw new FormatException("Missing simulation state");output.Remove("state");
                uint seed=output["randomState"]!.GetValue<uint>();bool played=output["userPlayed"]!.GetValue<bool>();return new Result(updated,seed,played,output["message"]?.GetValue<string>(),output["match"] as JsonObject);
            }
            catch { invalid=true; throw; }
        }
    }
    /// <summary>Market.tsx quotes (career-kernel.ts quotes): asking salary, interest and talks left for the manager's club; read-only.</summary>
    public JsonObject Quotes(string stateJson,string[] ids)
    {
        lock(gate)
        {
            if(invalid)throw new InvalidOperationException("Simulation engine must be recreated after an error.");
            engine.SetValue("__hmsInput",stateJson);engine.SetValue("__hmsArgs",System.Text.Json.JsonSerializer.Serialize(ids));
            string text=engine.Evaluate("HockeyCareerKernel.quotes(__hmsInput, __hmsArgs)").AsString();
            return JsonNode.Parse(text) as JsonObject??throw new FormatException("Invalid quotes result");
        }
    }
    /// <summary>SeasonDesk.tsx data (career-kernel.ts desk): opponent brief, plans, training week, chemistry, decision review; read-only.</summary>
    public JsonObject Desk(string stateJson,int index)
    {
        lock(gate)
        {
            if(invalid)throw new InvalidOperationException("Simulation engine must be recreated after an error.");
            engine.SetValue("__hmsInput",stateJson);engine.SetValue("__hmsArgs",new JsonObject{["index"]=index}.ToJsonString());
            string text=engine.Evaluate("HockeyCareerKernel.desk(__hmsInput, __hmsArgs)").AsString();
            return JsonNode.Parse(text) as JsonObject??throw new FormatException("Invalid desk result");
        }
    }
    public static uint NewSeed()=>BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4),0);
}
