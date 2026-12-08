using System;
using System.IO;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Fixture required");
var root=JsonNode.Parse(File.ReadAllText(args[0]))!.AsObject();string source=File.ReadAllText("godot/assets/runtime/quick-simulation.js"),replay=File.ReadAllText("godot/assets/runtime/replay-kernel.js"),playback=File.ReadAllText("godot/assets/runtime/quick-playback.js"),roster=root["roster"]!.ToJsonString();int count=0;
foreach(var item in root["cases"]!.AsArray()){
 var request=item!["request"]!.ToJsonString();uint seed=item["seed"]!.GetValue<uint>();
 var result=QuickSimulationKernel.Run(source,roster,request,seed);
 if(!JsonNode.DeepEquals(result,item["expected"]))throw new Exception("Jint quick match differs from original");
 if(!JsonNode.DeepEquals(result,QuickSimulationKernel.Run(source,roster,request,seed)))throw new Exception("Quick match is not deterministic");
 var blocks=item["blocks"]!.AsArray();for(int i=0;i<blocks.Count;i++){
  var actual=QuickSimulationKernel.PreparePlayback(playback,result.ToJsonString(),i);
  if(!JsonNode.DeepEquals(actual,blocks[i]))throw new Exception($"Jint quick playback block {i} differs from original timeline");
 }
 try{QuickSimulationKernel.PreparePlayback(playback,result.ToJsonString(),blocks.Count);throw new Exception("Invalid playback block accepted");}catch(Jint.Runtime.JavaScriptException){}
 if(item["goal"] is JsonObject goal){string home=result["home"]!["id"]!.GetValue<string>(),away=result["away"]!["id"]!.GetValue<string>();var state=new JsonObject{["teams"]=new JsonObject{[home]=result["home"]!.DeepClone(),[away]=result["away"]!.DeepClone()},["players"]=result["players"]!.DeepClone()};var clip=CareerReplayKernel.Create(replay,state.ToJsonString(),goal.ToJsonString(),home,away);if(!JsonNode.DeepEquals(clip,item["clip"]))throw new Exception("Quick goal replay differs from original");}
 count++;
}
try{QuickSimulationKernel.Run(source,roster,"{\"mine\":\"bad\",\"theirs\":\"bad\",\"side\":0,\"kind\":\"match\"}",1);throw new Exception("Invalid club accepted");}catch(Jint.Runtime.JavaScriptException){}
Console.WriteLine($"Quick simulation: {count} Jint fixtures passed.");
