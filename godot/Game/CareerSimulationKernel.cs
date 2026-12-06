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
    public sealed record Result(JsonObject State,uint RandomState,bool UserPlayed);
    public CareerSimulationKernel(string source,TimeSpan? timeout=null)
    {
        if(string.IsNullOrWhiteSpace(source))throw new ArgumentException("Career simulation script is missing",nameof(source));
        engine=new Engine(options=>options.TimeoutInterval(timeout??TimeSpan.FromMinutes(2)));
        engine.Execute(source);
    }
    /// <summary>Works on a serialized copy; the supplied state is never modified on failure.</summary>
    public Result Apply(JsonObject state,string action,uint randomState,long now)
    {
        if(action is not ("day" or "nextSeason"))throw new ArgumentException("Unknown career action",nameof(action));
        lock(gate)
        {
            engine.SetValue("__hmsInput",state.ToJsonString());engine.SetValue("__hmsAction",action);engine.SetValue("__hmsSeed",(double)randomState);engine.SetValue("__hmsNow",(double)now);
            string text=engine.Evaluate("HockeyCareerKernel.apply(__hmsInput, __hmsAction, __hmsSeed, __hmsNow)").AsString();
            var output=JsonNode.Parse(text) as JsonObject??throw new FormatException("Invalid simulation result");
            var updated=output["state"] as JsonObject??throw new FormatException("Missing simulation state");output.Remove("state");
            uint seed=output["randomState"]!.GetValue<uint>();bool played=output["userPlayed"]!.GetValue<bool>();return new Result(updated,seed,played);
        }
    }
    public static uint NewSeed()=>BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4),0);
}
