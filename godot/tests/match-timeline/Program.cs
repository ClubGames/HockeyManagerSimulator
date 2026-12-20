using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Expected fixture");var root=JsonNode.Parse(File.ReadAllText(args[0]))!.AsObject();string script=File.ReadAllText("godot/assets/runtime/match-timeline.js"),career=File.ReadAllText("godot/assets/runtime/career-kernel.js");int count=0,frames=0;
foreach(var item in root["cases"]!.AsArray())
{
 var state=item!["state"]!.AsObject();var before=state.ToJsonString();var data=CareerTimelineKernel.Prepare(script,career,before);
 if(state.ToJsonString()!=before)throw new Exception("Presentation changed state");
 if(!JsonNode.DeepEquals(data,item["expected"]))throw new Exception("Period data differs at "+count);
 var summary=CareerTimelineKernel.Prepare(script,career,before,statsOnly:true);if(!JsonNode.DeepEquals(summary,item["expectedStats"])||state.ToJsonString()!=before)throw new Exception("Revealed statistics differ at "+count);
 var hiddenStats=(JsonObject)state.DeepClone();hiddenStats["godotMatch"]!["revealPending"]=true;try{CareerTimelineKernel.Prepare(script,career,hiddenStats.ToJsonString(),statsOnly:true);throw new Exception("Unrevealed statistics accepted");}catch(InvalidOperationException){}
 if(item["expectedAdvice"] is JsonObject expectedAdvice)
 {
  var advice=CareerTimelineKernel.Prepare(script,career,before,adviceOnly:true);if(!JsonNode.DeepEquals(advice,expectedAdvice)||state.ToJsonString()!=before)throw new Exception("Intermission advice differs at "+count);
  var hidden=(JsonObject)state.DeepClone();hidden["godotMatch"]!["revealPending"]=true;try{CareerTimelineKernel.Prepare(script,career,hidden.ToJsonString(),adviceOnly:true);throw new Exception("Unrevealed advice accepted");}catch(InvalidOperationException){}
 }
 else {try{CareerTimelineKernel.Prepare(script,career,before,adviceOnly:true);throw new Exception("Advice accepted outside intermission");}catch(InvalidOperationException){}}
 using var doc=JsonDocument.Parse(data.ToJsonString());var timeline=new RinkTimeline(doc.RootElement.GetProperty("timeline"));
 foreach(var e in item["frames"]!.AsArray())
 {
  var actual=timeline.Sample(e!["sec"]!.GetValue<double>());var expected=e["frame"];if(actual==null||expected==null){if(actual!=null||expected!=null)throw new Exception("Missing frame");continue;}
  void Close(double x,JsonNode? y){if(y==null||Math.Abs(x-y.GetValue<double>())>1e-8)throw new Exception("Frame differs at "+count);}
  Close(actual.Puck.X,expected["puck"]!["x"]);Close(actual.Puck.Y,expected["puck"]!["y"]);Close(actual.Puck.H,expected["puck"]!["h"]);
  var sk=expected["skaters"]!.AsArray();if(actual.Skaters.Count!=sk.Count)throw new Exception("Skater count differs");for(int i=0;i<sk.Count;i++){var a=actual.Skaters[i];var b=sk[i]!;if(a.Id!=b["id"]!.GetValue<string>()||a.Side!=b["side"]!.GetValue<int>()||a.Goalie!=(b["goalie"]?.GetValue<bool>()??false))throw new Exception("Skater identity differs");Close(a.Pos.X,b["pos"]!["x"]);Close(a.Pos.Y,b["pos"]!["y"]);Close(a.Pos.H,b["pos"]!["h"]);}frames++;
 }
 foreach(var a in item["advances"]!.AsArray())if(Math.Abs(timeline.Advance(a!["sec"]!.GetValue<double>(),a["dt"]!.GetValue<double>(),a["speed"]!.GetValue<double>())-a["expected"]!.GetValue<double>())>1e-8)throw new Exception("Timeline clock differs");
 if(count==0){
  void Reject(JsonObject copy){try{CareerTimelineKernel.Prepare(script,career,copy.ToJsonString());throw new Exception("Altered match accepted");}catch(InvalidOperationException){}try{CareerTimelineKernel.Prepare(script,career,copy.ToJsonString(),statsOnly:true);throw new Exception("Altered match statistics accepted");}catch(InvalidOperationException){}}
  var changed=(JsonObject)state.DeepClone();changed["godotMatch"]!["view"]!["score"]![0]=999;Reject(changed);
  changed=(JsonObject)state.DeepClone();changed["godotMatch"]!["randomAfter"]=0;Reject(changed);
  changed=(JsonObject)state.DeepClone();changed["godotMatch"]!["engine"]="wrong";Reject(changed);
 }
 count++;
}
Console.WriteLine($"Match timeline: {count} journal replays and {frames} rink frames passed.");
