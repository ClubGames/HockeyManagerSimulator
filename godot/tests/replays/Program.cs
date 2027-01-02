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
int paths=0,pathSamples=0;
foreach(var fixture in root["paths"]!.AsArray()){
 using var document=JsonDocument.Parse(fixture!["keys"]!.ToJsonString());var path=ReplayPaths.Read(document.RootElement);
 foreach(var sample in fixture["samples"]!.AsArray()){
  var p=ReplayPaths.Sample(path,sample!["time"]!.GetValue<double>(),sample["smooth"]!.GetValue<bool>());
  foreach(var (name,value) in new[]{("x",p.X),("y",p.Y),("h",p.H)})if(Math.Abs(value-sample[name]!.GetValue<double>())>1e-10)throw new Exception($"Random path differs: fixture {paths} {name}");
  pathSamples++;
 }
 paths++;
}
foreach(string malformed in new[]{"null","{}","[{}]","[{\"t\":1,\"x\":0,\"y\":0,\"h\":0},{\"t\":0,\"x\":0,\"y\":0,\"h\":0}]"}){
 using var document=JsonDocument.Parse(malformed);bool rejected=false;
 try{ReplayPaths.Read(document.RootElement);}catch(FormatException){rejected=true;}
 if(!rejected)throw new Exception("Malformed replay path accepted: "+malformed);
}
using(var oversized=JsonDocument.Parse("["+string.Join(",",Enumerable.Repeat("{\"t\":0,\"x\":0,\"y\":0,\"h\":0}",1001))+"]")){
 bool rejected=false;try{ReplayPaths.Read(oversized.RootElement);}catch(FormatException){rejected=true;}if(!rejected)throw new Exception("Oversized path accepted");
}
int annotations=0, annotationSamples=0;
foreach(var fixture in root["annotations"]!.AsArray())
{
 using var document=JsonDocument.Parse(fixture!["clip"]!.ToJsonString());var clip=document.RootElement;
 string before=clip.GetRawText();var info=RecordedReplayAnnotations.Read(clip);
 if(info.Scorer!=clip.GetProperty("scorer").GetString()||info.Attacking!=clip.GetProperty("attacking").GetInt32()||info.Direction!=clip.GetProperty("dir").GetInt32())throw new Exception("Recorded replay identity incorrect");
 foreach(var sample in fixture["samples"]!.AsArray())
 {
  double time=sample!["time"]!.GetValue<double>();string? carrier=sample["carrier"]?.GetValue<string>(),celebration=sample["celebration"]?.GetValue<string>();
  if(info.CarrierAt(time)!=carrier||info.CelebrationAt(time)!=celebration)throw new Exception($"Recorded annotations differ: fixture {annotations} time {time:R}, carrier {info.CarrierAt(time)}/{carrier}, celebration {info.CelebrationAt(time)}/{celebration}");annotationSamples++;
 }
 if(clip.GetRawText()!=before||info.CarrierAt(double.NaN)!=null||info.CelebrationAt(double.NaN)!=null)throw new Exception("Recorded annotations mutated clip or accepted NaN");
 annotations++;
}
using(var missing=JsonDocument.Parse("{\"scorer\":\"ghost\",\"attacking\":0,\"dir\":1,\"tracks\":[],\"touches\":[{\"id\":\"ghost\",\"t0\":0,\"t1\":1}],\"celebrations\":[{\"id\":\"ghost\",\"kind\":\"cel1\",\"t0\":0,\"t1\":1}]}"))
{
 var info=RecordedReplayAnnotations.Read(missing.RootElement);if(info.Scorer!=null||info.Attacking!=0||info.Direction!=1||info.HasTouches||info.HasCelebrations||info.CarrierAt(.5)!=null||info.CelebrationAt(.5)!=null)throw new Exception("Missing tracked player was fabricated or recorded direction lost");
}
using(var invalid=JsonDocument.Parse("{\"scorer\":\"p\",\"attacking\":1,\"dir\":0,\"tracks\":[{\"id\":\"p\",\"side\":0}],\"touches\":[{\"id\":\"p\",\"t0\":-1,\"t1\":1},{\"id\":\"p\",\"t0\":0.8,\"t1\":0.1}],\"celebrations\":\"broken\"}"))
{
 var info=RecordedReplayAnnotations.Read(invalid.RootElement);if(info.Scorer!=null||info.Direction!=null||info.HasTouches||info.HasCelebrations)throw new Exception("Invalid metadata accepted");
}
foreach(var entry in root["celebrationNames"]!.AsObject())if(RecordedReplayAnnotations.CelebrationName(entry.Key)!=entry.Value!.GetValue<string>())throw new Exception("Recorded celebration name differs from PlayRink: "+entry.Key);
if(RecordedReplayAnnotations.CelebrationName("future")!=null)throw new Exception("Unknown celebration was guessed");
using(var future=JsonDocument.Parse("{\"scorer\":\"p\",\"attacking\":0,\"tracks\":[{\"id\":\"p\",\"side\":0}],\"celebrations\":[{\"id\":\"p\",\"kind\":\"cel1\",\"t0\":0.1,\"t1\":0.9},{\"id\":\"p\",\"kind\":\"future\",\"t0\":0.3,\"t1\":0.6}]}"))
{
 var info=RecordedReplayAnnotations.Read(future.RootElement);
 if(info.CelebrationAt(.2)!="cel1"||info.CelebrationAt(.4)!="future"||RecordedReplayAnnotations.CelebrationName(info.CelebrationAt(.4)!)!=null||info.CelebrationAt(.6)!="cel1")throw new Exception("Unknown gesture did not mask overlapping known gesture");
}
using(var goalkeeperGoal=JsonDocument.Parse("{\"scorer\":\"g\",\"attacking\":0,\"tracks\":[{\"id\":\"g\",\"side\":0,\"goalie\":true}],\"touches\":[{\"id\":\"g\",\"t0\":0,\"t1\":1}],\"celebrations\":[{\"id\":\"g\",\"kind\":\"cel1\",\"t0\":0.4,\"t1\":0.7}]}"))
{
 var info=RecordedReplayAnnotations.Read(goalkeeperGoal.RootElement);if(info.Scorer!="g"||info.Direction!=null||info.CarrierAt(.5)!=null||info.CelebrationAt(.5)!="cel1")throw new Exception("Goalie scorer or absent direction handled incorrectly");
}
// Resource limits are fail-closed per optional metadata array, not partial truncation.
foreach(int size in new[]{1000,1001}){
 var touches=new JsonArray();var celebrations=new JsonArray();
 for(int i=0;i<size;i++){
  touches.Add(new JsonObject{["id"]="p",["t0"]=0,["t1"]=1});
  celebrations.Add(new JsonObject{["id"]="p",["kind"]="cel1",["t0"]=0,["t1"]=1});
 }
 var clip=new JsonObject{["scorer"]="p",["attacking"]=0,["tracks"]=new JsonArray(new JsonObject{["id"]="p",["side"]=0}),["touches"]=touches,["celebrations"]=celebrations};
 using var document=JsonDocument.Parse(clip.ToJsonString());var info=RecordedReplayAnnotations.Read(document.RootElement);bool accepted=size==1000;
 if(info.Scorer!="p"||info.HasTouches!=accepted||info.HasCelebrations!=accepted||(info.CarrierAt(.5)!=null)!=accepted||(info.CelebrationAt(.5)!=null)!=accepted)throw new Exception("Recorded interval size limit failed: "+size);
}
foreach(int size in new[]{32,33}){
 var tracks=new JsonArray();for(int i=0;i<size;i++)tracks.Add(new JsonObject{["id"]=i==0?"p":"p"+i,["side"]=0});
 var clip=new JsonObject{["scorer"]="p",["attacking"]=0,["tracks"]=tracks,["touches"]=new JsonArray(new JsonObject{["id"]="p",["t0"]=0,["t1"]=1})};
 using var document=JsonDocument.Parse(clip.ToJsonString());var info=RecordedReplayAnnotations.Read(document.RootElement);bool accepted=size==32;
 if((info.Scorer!=null)!=accepted||info.HasTouches!=accepted)throw new Exception("Recorded track size limit failed: "+size);
}
// Recorded body facing is angular data. In particular, opposite directions must not be
// linearly blended through (0,0): the midpoint is a quarter turn, not a frozen player.
using(var headingDocument=JsonDocument.Parse("""
[
 {"t":0,"x":50,"y":50,"h":0,"dir":{"x":1,"y":0}},
 {"t":1,"x":50,"y":50,"h":0,"dir":{"x":-1,"y":0}}
]
"""))
{
 var path=ReplayPaths.Read(headingDocument.RootElement);var mid=ReplayPaths.HeadingAt(path,.5);
 if(mid==null)throw new Exception("Opposite replay headings collapsed");
 var h=mid.Value;if(Math.Abs(h.X*h.X+h.Y*h.Y-1)>1e-9||Math.Abs(h.Y)<.9)throw new Exception("Opposite replay headings collapsed");
 var start=ReplayPaths.HeadingAt(path,0);var end=ReplayPaths.HeadingAt(path,1);
 if(start==null||end==null)throw new Exception("Replay heading endpoints missing");
 var s=start.Value;var e=end.Value;if(Math.Abs(s.X-1)>1e-9||Math.Abs(e.X+1)>1e-9)throw new Exception("Replay heading endpoints changed");
}
Console.WriteLine($"Replay bridge: {count} original goal reconstructions, {samples} path samples, {paths} randomized paths with {pathSamples} samples, {annotations} recorded annotation fixtures and {annotationSamples} original interval comparisons passed.");
