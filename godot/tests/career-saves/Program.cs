using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
string path=Path.Combine(Path.GetTempPath(),"hms-career-slots-"+Guid.NewGuid().ToString("N"));
try
{
    JsonObject State(string id)=>new(){["saveId"]=id,["saveName"]="Карьера 🏒",["createdAt"]=123456,["userTeamId"]="a",["teams"]=new JsonObject{["a"]=new JsonObject{["id"]="a"}},["players"]=new JsonObject(),["schedule"]=new JsonArray(),["teamOrder"]=new JsonArray("a"),["league"]=new JsonObject(),["unknown"]=new JsonObject{["future"]=17}};
    var repo=new CareerSaveRepository(path);if(repo.List().Count!=0)throw new Exception("initial list");MustFail(()=>repo.Create(new JsonObject()));
    var one=repo.Create(State("save-one"));var two=repo.Create(State("save-two"));if(one.Id==two.Id||one.Revision!=1||repo.List().Count!=2)throw new Exception("create");
    var second=new CareerSaveRepository(path);var old=second.Load(one.Id);if(!JsonNode.DeepEquals(old.State,State("save-one")))throw new Exception("round trip");
    one.State["day"]=42;one.State["unknown"]!["future"]=19;var updated=repo.Save(one.Id,one.Revision,one.State);
    if(updated.Revision!=2||updated.State["day"]!.GetValue<int>()!=42||updated.State["unknown"]!["future"]!.GetValue<int>()!=19)throw new Exception("save");
    MustFail(()=>second.Save(one.Id,old.Revision,old.State));MustFail(()=>second.Delete(one.Id,old.Revision));MustFail(()=>repo.Save(one.Id,updated.Revision,State("other")));MustFail(()=>repo.Load("../escape"));
    if(repo.LoadBackup(one.Id).Revision!=1||repo.Load(one.Id).Revision!=2)throw new Exception("backup");
    string file=Path.Combine(path,one.Id+".hmsg");byte[] bytes=File.ReadAllBytes(file);bytes[^1]^=1;File.WriteAllBytes(file,bytes);
    if(!repo.List().Single(x=>x.Id==one.Id).Damaged||!repo.List().Single(x=>x.Id==one.Id).HasBackup)throw new Exception("corruption listing");MustFail(()=>repo.Load(one.Id));MustFail(()=>repo.Save(one.Id,2,updated.State));
    if(repo.LoadBackup(one.Id).State["unknown"]!["future"]!.GetValue<int>()!=17)throw new Exception("backup recovery");
    MustFail(()=>repo.RestoreDamaged(two.Id));MustFail(()=>repo.DeleteDamaged(two.Id));
    var recovered=repo.RestoreDamaged(one.Id);if(recovered.Revision<=2||repo.Load(one.Id).State["unknown"]!["future"]!.GetValue<int>()!=17)throw new Exception("restore");
    MustFail(()=>repo.Save(one.Id,2,updated.State));repo.Delete(one.Id,recovered.Revision);
    File.WriteAllText(Path.Combine(path,two.Id+".hmsg"),"corrupted");repo.DeleteDamaged(two.Id);
    if(repo.List().Count!=0||Directory.EnumerateFiles(path,"*.tmp").Any())throw new Exception("delete");
    Console.WriteLine("Career slots: isolation, reopen, revisions, stale writes, checksum, previous backup and invalid paths passed.");
}finally{if(Directory.Exists(path))Directory.Delete(path,true);}
static void MustFail(Action action){try{action();}catch(Exception e)when(e is ArgumentException or IOException or FormatException or InvalidOperationException or System.Text.Json.JsonException){return;}throw new Exception("Operation unexpectedly succeeded");}
