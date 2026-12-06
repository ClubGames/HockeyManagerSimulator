using System;
using System.IO;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Expected fixture");
var fixtures=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();var kernel=new CareerSimulationKernel(File.ReadAllText("godot/assets/runtime/career-kernel.js"),TimeSpan.FromMinutes(5));int count=0;
foreach(var item in fixtures)
{
    var c=item!.AsObject();var input=c["input"]!.AsObject();var before=input.DeepClone();
    var actual=kernel.Apply(input,c["action"]!.GetValue<string>(),c["seed"]!.GetValue<uint>(),c["now"]!.GetValue<long>());
    if(!JsonNode.DeepEquals(input,before))throw new Exception("Input mutated");
    var output=new JsonObject{["state"]=actual.State,["randomState"]=actual.RandomState,["userPlayed"]=actual.UserPlayed};
    if(!JsonNode.DeepEquals(output,c["expected"]))throw new Exception($"Career simulation case {count}: "+Diff(output,c["expected"],"$"));count++;
}
Console.WriteLine($"Original match/day bridge: {count} seeded scenarios passed.");
static string Diff(JsonNode? a,JsonNode? b,string path){
 if(JsonNode.DeepEquals(a,b))return "";
 if(a is JsonObject ao&&b is JsonObject bo){foreach(var kv in ao){if(!bo.ContainsKey(kv.Key))return path+"."+kv.Key+" unexpected";var d=Diff(kv.Value,bo[kv.Key],path+"."+kv.Key);if(d!="")return d;}foreach(var kv in bo)if(!ao.ContainsKey(kv.Key))return path+"."+kv.Key+" missing";}
 if(a is JsonArray aa&&b is JsonArray ba){if(aa.Count!=ba.Count)return path+" count "+aa.Count+" != "+ba.Count;for(int i=0;i<aa.Count;i++){var d=Diff(aa[i],ba[i],path+"["+i+"]");if(d!="")return d;}}
 return path+" "+a+" != "+b;
}
