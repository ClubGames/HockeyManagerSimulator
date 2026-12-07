using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Fixture required");
var root=JsonNode.Parse(File.ReadAllText(args[0]))!.AsObject();string state=root["state"]!.ToJsonString(),script=File.ReadAllText("godot/assets/runtime/replay-kernel.js"),home=root["home"]!.GetValue<string>(),away=root["away"]!.GetValue<string>();int count=0,samples=0;
foreach(var c in root["cases"]!.AsArray())
{
 var got=CareerReplayKernel.Create(script,state,c!["event"]!.ToJsonString(),home,away);var expected=c["clip"];
 if(!JsonNode.DeepEquals(got,expected))throw new Exception("Clip differs from original case "+count);
 if(got!=null)
 {
  using var clip=JsonDocument.Parse(got.ToJsonString());var puck=ReplayPaths.Read(clip.RootElement.GetProperty("puck"));
  foreach(var s in c["samples"]!.AsArray())
  {
   var p=ReplayPaths.Sample(puck,s!["time"]!.GetValue<double>(),s["smooth"]!.GetValue<bool>());
   foreach(var (name,value) in new[]{("x",p.X),("y",p.Y),("h",p.H)})if(Math.Abs(value-s[name]!.GetValue<double>())>1e-10)throw new Exception("Clip sampling differs "+count+" "+name);samples++;
  }
 }
 count++;
}
if(CareerReplayKernel.Create(script,state,"{\"type\":\"shot\"}",home,away)!=null)throw new Exception("Non-goal accepted");
using(var empty=JsonDocument.Parse("[]")){var p=ReplayPaths.Sample(ReplayPaths.Read(empty.RootElement),.5);if(p.X!=50||p.Y!=50||p.H!=0)throw new Exception("Empty path fallback");}
Console.WriteLine($"Replay bridge: {count} original goal reconstructions and {samples} path samples passed.");
