using System;
using System.IO;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Fixture required");
var root=JsonNode.Parse(File.ReadAllText(args[0]))!.AsObject();
string career=File.ReadAllText("godot/assets/runtime/career-kernel.js"),live=File.ReadAllText("godot/assets/runtime/live-career-kernel.js"),live3=File.ReadAllText("godot/assets/runtime/live-career-v3.js"),live4=File.ReadAllText("godot/assets/runtime/live-career-v4.js"),live5=File.ReadAllText("godot/assets/runtime/live-career-v5.js"),timeline=File.ReadAllText("godot/assets/runtime/match-timeline.js");
int tested=0;
foreach(var c in root["cases"]!.AsArray())
{
 string dir=Path.Combine(Path.GetTempPath(),"hms-live-coaching-"+Guid.NewGuid().ToString("N"));
 try
 {
  var input=(JsonObject)c!["input"]!.DeepClone();uint seed=c["seed"]!.GetValue<uint>();input["godotSimulationRandom"]=seed;
  var repo=new CareerSaveRepository(dir);var slot=repo.Create(input);CareerMatchSession Session()=>new(repo,new CareerSimulationKernel(career),career,"",live,live3,live4,live5);
  var session=Session();slot=session.Start(slot.Id,slot.Revision,c["gameId"]!.GetValue<long>(),c["now"]!.GetValue<long>());
  if(slot.State["godotMatch"]!["version"]!.GetValue<int>()!=5)throw new Exception("Live journal not selected");
  var steps=c["steps"]!.AsArray();var first=(JsonObject)steps[0]!.DeepClone();var actions=(JsonArray)first["interventions"]!.DeepClone();first.Remove("interventions");
  slot=session.Advance(slot.Id,slot.Revision,first);slot=repo.Load(slot.Id);
  try{CareerTimelineKernel.Prepare(timeline,career,slot.State.ToJsonString(),live,live3,live4,live5,adviceOnly:true);throw new Exception("Unrevealed advice accepted");}catch(InvalidOperationException){}
  try{CareerTimelineKernel.Prepare(timeline,career,slot.State.ToJsonString(),live,live3,live4,live5+" changed");throw new Exception("Wrong timeline engine accepted");}catch(InvalidOperationException){}
  try{CareerTimelineKernel.Prepare(timeline,career,slot.State.ToJsonString(),live,live3,live4);throw new Exception("Missing v5 engine accepted");}catch(InvalidOperationException){}
  foreach(var action in actions)
  {
   session=Session();double elapsed=action!["elapsed"]!.GetValue<double>();string name=action["kind"]!.GetValue<string>();
   var before=CareerTimelineKernel.Prepare(timeline,career,slot.State.ToJsonString(),live,live3,live4,live5);var originalEvents=before["events"]!.AsArray();double at=before["start"]!.GetValue<double>()+elapsed;
   int count=0;while(count<originalEvents.Count&&originalEvents[count]!["sec"]!.GetValue<double>()<=at)count++;
   long revision=slot.Revision;slot=session.Intervene(slot.Id,revision,elapsed,name);
   if(slot.Revision!=revision+1||slot.State["godotMatch"]!["revealCursor"]!.GetValue<double>()!=elapsed)throw new Exception("Intervention not saved atomically");
   slot=repo.Load(slot.Id);var after=CareerTimelineKernel.Prepare(timeline,career,slot.State.ToJsonString(),live,live3,live4,live5);var updated=after["events"]!.AsArray();
   for(int i=0;i<count;i++)if(!JsonNode.DeepEquals(originalEvents[i],updated[i]))throw new Exception("Replan changed revealed event "+i);
   if(name.StartsWith("swap_",StringComparison.Ordinal))
   {
    int left=name[5]-'1',right=name[6]-'1';var oldLineup=before["benchLineup"]!;var newLineup=after["benchLineup"]!;
    for(int k=0;k<4;k++)if(!JsonNode.DeepEquals(newLineup["F"]![k],oldLineup["F"]![k==left?right:k==right?left:k]))throw new Exception("Forward exchange failed");
    int a=left%3,b=right%3;for(int k=0;k<3;k++)if(!JsonNode.DeepEquals(newLineup["D"]![k],oldLineup["D"]![k==a?b:k==b?a:k]))throw new Exception("Defence exchange failed");
   }
   try{Session().Intervene(slot.Id,revision,elapsed,name);throw new Exception("Stale intervention accepted");}catch(InvalidOperationException){}
  }
  try{Session().Intervene(slot.Id,slot.Revision,1,"press");throw new Exception("Rewind intervention accepted");}catch(InvalidOperationException){}
  try{Session().Checkpoint(slot.Id,slot.Revision,1);throw new Exception("Rewind checkpoint accepted");}catch(InvalidOperationException){}
  var wrong=new CareerMatchSession(repo,new CareerSimulationKernel(career),career,"",live,live3,live4,live5+" // changed");
  try{wrong.Reveal(slot.Id,slot.Revision);throw new Exception("Wrong live engine accepted");}catch(InvalidOperationException){}
  slot=Session().Reveal(slot.Id,slot.Revision);
  var saved=slot.State.ToJsonString();long savedRevision=slot.Revision;var advice=CareerTimelineKernel.Prepare(timeline,career,saved,live,live3,live4,live5,adviceOnly:true);
  if(!JsonNode.DeepEquals(advice,c["expectedAdvice"])||repo.Load(slot.Id).Revision!=savedRevision||slot.State.ToJsonString()!=saved)throw new Exception("Advice differs or changed the save");
  var damaged=(JsonObject)slot.State.DeepClone();damaged["godotMatch"]!["view"]!["score"]![0]=999;
  try{CareerTimelineKernel.Prepare(timeline,career,damaged.ToJsonString(),live,live3,live4,live5,adviceOnly:true);throw new Exception("Altered advice journal accepted");}catch(InvalidOperationException){}
  for(int i=1;i<steps.Count;i++){session=Session();slot=session.Advance(slot.Id,slot.Revision,steps[i]!.AsObject());slot=repo.Load(slot.Id);slot=Session().Reveal(slot.Id,slot.Revision);}
  var final=Session().Commit(slot.Id,slot.Revision);var wanted=CareerSnapshot.Create(c["expected"]!["state"]!.AsObject());wanted["godotSimulationRandom"]=c["expected"]!["randomState"]!.DeepClone();
  if(!JsonNode.DeepEquals(final.State,wanted))throw new Exception("Committed live match differs from original");
  if(!JsonNode.DeepEquals(repo.Load(final.Id).State,final.State))throw new Exception("Committed match failed reload");
  tested++;
 }
 finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
}
Console.WriteLine($"Live coaching v5: {tested} C# persisted matches, original prefix, tamper guard, reload and commit passed.");
