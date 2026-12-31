using System;
using System.IO;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;

if(args.Length!=1)throw new ArgumentException("Fixture required");
var root=JsonNode.Parse(File.ReadAllText(args[0]))!.AsObject();
string career=File.ReadAllText("godot/assets/runtime/career-kernel.js"),live=File.ReadAllText("godot/assets/runtime/live-career-kernel.js"),live3=File.ReadAllText("godot/assets/runtime/live-career-v3.js"),live4=File.ReadAllText("godot/assets/runtime/live-career-v4.js"),live5=File.ReadAllText("godot/assets/runtime/live-career-v5.js"),live6=File.ReadAllText("godot/assets/runtime/live-career-v6.js"),live7=File.ReadAllText("godot/assets/runtime/live-career-v7.js"),timeline=File.ReadAllText("godot/assets/runtime/match-timeline.js");
int tested=0;
foreach(var c in root["cases"]!.AsArray())
{
 string dir=Path.Combine(Path.GetTempPath(),"hms-live-pp-"+Guid.NewGuid().ToString("N"));
 try
 {
  var input=(JsonObject)c!["input"]!.DeepClone();input["godotSimulationRandom"]=c["seed"]!.DeepClone();
  var repo=new CareerSaveRepository(dir);var slot=repo.Create(input);
  CareerMatchSession Session()=>new(repo,new CareerSimulationKernel(career),career,"",live,live3,live4,live5,live6,live7);
  JsonObject Present(JsonObject state,bool advice=false)=>CareerTimelineKernel.Prepare(timeline,career,state.ToJsonString(),live,live3,live4,live5,advice,live6,live7Source:live7);
  var session=Session();slot=session.Start(slot.Id,slot.Revision,c["gameId"]!.GetValue<long>(),c["now"]!.GetValue<long>());
  if(slot.State["godotMatch"]!["version"]!.GetValue<int>()!=7)throw new Exception("New match did not select version 7");
  var steps=c["steps"]!.AsArray();var first=(JsonObject)steps[0]!.DeepClone();slot=session.Advance(slot.Id,slot.Revision,first);slot=repo.Load(slot.Id);
  try{CareerTimelineKernel.Prepare(timeline,career,slot.State.ToJsonString(),live,live3,live4,live5,live6Source:live6,live7Source:live7+" bad");throw new Exception("Incorrect v7 hash accepted");}catch(InvalidOperationException){}
  try{CareerTimelineKernel.Prepare(timeline,career,slot.State.ToJsonString(),live,live3,live4,live5);throw new Exception("Missing v7 source accepted");}catch(InvalidOperationException){}
  var firstFrame=Present(slot.State);if(!JsonNode.DeepEquals(firstFrame["benchLineup"],c["before"]))throw new Exception("Wrong first period lineup");
  slot=Session().Reveal(slot.Id,slot.Revision);long beforeRevision=slot.Revision;uint beforeRandom=slot.State["godotMatch"]!["randomAfter"]!.GetValue<uint>();
  var advice=Present(slot.State,true);if(advice["advice"] is not JsonArray||repo.Load(slot.Id).Revision!=beforeRevision)throw new Exception("Advice changed the save");
  var invalid=(JsonObject)steps[1]!.DeepClone();invalid.Remove("interventions");invalid["swapChange"]!["a"]="unknown-player";
  bool rejected=false;try{Session().Advance(slot.Id,beforeRevision,invalid);}catch(Exception){rejected=true;}
  var unchanged=repo.Load(slot.Id);if(!rejected||unchanged.Revision!=beforeRevision||unchanged.State["godotMatch"]!["randomAfter"]!.GetValue<uint>()!=beforeRandom)throw new Exception("Invalid change was not rejected atomically");
  var second=(JsonObject)steps[1]!.DeepClone();var actions=(JsonArray)second["interventions"]!.DeepClone();second.Remove("interventions");
  slot=Session().Advance(slot.Id,beforeRevision,second);slot=repo.Load(slot.Id);var frame=Present(slot.State);
  if(!JsonNode.DeepEquals(frame["benchBefore"]!["lineup"],c["after"])||!JsonNode.DeepEquals(frame["benchLineup"],c["after"]))throw new Exception("Changed power play missing from next period");
  foreach(var action in actions)
  {
   long revision=slot.Revision;slot=Session().Intervene(slot.Id,revision,action!["elapsed"]!.GetValue<double>(),action["kind"]!.GetValue<string>());slot=repo.Load(slot.Id);
   if(!JsonNode.DeepEquals(Present(slot.State)["benchLineup"],c["after"]))throw new Exception("Live replan lost power play");
   try{Session().Intervene(slot.Id,revision,action["elapsed"]!.GetValue<double>(),action["kind"]!.GetValue<string>());throw new Exception("Stale revision accepted");}catch(InvalidOperationException){}
  }
  slot=Session().Reveal(slot.Id,slot.Revision);
  for(int i=2;i<steps.Count;i++){slot=Session().Advance(slot.Id,slot.Revision,steps[i]!.AsObject());slot=repo.Load(slot.Id);if(!JsonNode.DeepEquals(Present(slot.State)["benchBefore"]!["lineup"],c["after"]))throw new Exception("Power play did not persist");slot=Session().Reveal(slot.Id,slot.Revision);}
  var final=Session().Commit(slot.Id,slot.Revision);var wanted=CareerSnapshot.Create(c["expected"]!["state"]!.AsObject());wanted["godotSimulationRandom"]=c["expected"]!["randomState"]!.DeepClone();
  if(!JsonNode.DeepEquals(final.State,wanted)||!JsonNode.DeepEquals(repo.Load(final.Id).State,final.State))throw new Exception("Committed match or reload differs from original");
  // A v6 journal remains v6, rejects v7 swaps and still accepts its own PP changes.
  var old=repo.Create((JsonObject)input.DeepClone());var oldSession=new CareerMatchSession(repo,new CareerSimulationKernel(career),career,"",live,live3,live4,live5,live6);
  old=oldSession.Start(old.Id,old.Revision,c["gameId"]!.GetValue<long>(),c["now"]!.GetValue<long>());old=oldSession.Advance(old.Id,old.Revision,first);old=oldSession.Reveal(old.Id,old.Revision);
  if(old.State["godotMatch"]!["version"]!.GetValue<int>()!=6)throw new Exception("Legacy v6 journal changed version");
  try{Session().Advance(old.Id,old.Revision,second);throw new Exception("v6 accepted a v7 skater swap");}catch(InvalidOperationException){}
  var legacyStep=(JsonObject)second.DeepClone();legacyStep.Remove("swapChange");old=Session().Advance(old.Id,old.Revision,legacyStep);if(old.State["godotMatch"]!["version"]!.GetValue<int>()!=6)throw new Exception("Legacy v6 replay changed version");
  tested++;
 }
 finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
}
Console.WriteLine($"Live coaching v7: {tested} C# power-play changes, replay, compatibility and atomic saves passed.");
