using System;
using System.IO;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Fixture required");
var cases=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();var kernel=new CareerInboxKernel(File.ReadAllText("godot/assets/runtime/inbox-kernel.js"));int count=0;
foreach(var item in cases)
{
    var c=item!.AsObject();var state=c["state"]!.AsObject();string before=state.ToJsonString();var tasks=kernel.List(before);
    if(!JsonNode.DeepEquals(tasks,c["tasks"])||state.ToJsonString()!=before)throw new Exception("Inbox list differs or mutates input");
    foreach(var check in c["dismiss"]!.AsArray())
    {
        string id=check!["id"]!.GetValue<string>();var result=kernel.Dismiss(before,id);
        if(!JsonNode.DeepEquals(result,check["state"]))throw new Exception("Dismiss differs from original");
        if(!JsonNode.DeepEquals(kernel.List(result.ToJsonString()),check["tasks"]))throw new Exception("Dismissed task remains visible");count++;
    }
}
var first=cases[0]!;string dir=Path.Combine(Path.GetTempPath(),"hms-inbox-"+Guid.NewGuid().ToString("N"));
try
{
    var repo=new CareerSaveRepository(dir);var slot=repo.Create(first["state"]!.AsObject());string id=first["dismiss"]![0]!["id"]!.GetValue<string>();uint rng=slot.State["godotSimulationRandom"]!.GetValue<uint>();
    var saved=kernel.Dismiss(repo,slot.Id,slot.Revision,id);var expected=CareerSnapshot.Create(first["dismiss"]![0]!["state"]!.AsObject());
    if(saved.Revision!=slot.Revision+1||!JsonNode.DeepEquals(saved.State,expected)||saved.State["godotSimulationRandom"]!.GetValue<uint>()!=rng||!JsonNode.DeepEquals(repo.Load(slot.Id).State,saved.State))throw new Exception("Dismiss not saved or RNG changed");
    try{kernel.Dismiss(repo,slot.Id,slot.Revision,id);throw new Exception("Stale revision accepted");}catch(InvalidOperationException){}
    var active=repo.Load(slot.Id);active.State["godotMatch"]=new JsonObject();active=repo.Save(active.Id,active.Revision,active.State);
    try{kernel.Dismiss(repo,active.Id,active.Revision,id);throw new Exception("Dismiss accepted in active match");}catch(InvalidOperationException){}
    if(repo.Load(active.Id).Revision!=active.Revision)throw new Exception("Failed dismissal saved a revision");
}
finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
Console.WriteLine($"Inbox: {cases.Count} C# lists and {count} original dismissals, persistence, RNG and revision guards passed.");
