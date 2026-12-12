using System;
using System.IO;
using System.Text.Json.Nodes;
using System.Linq;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Expected fixture");
var fixtures=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();var kernel=new CareerSimulationKernel(File.ReadAllText("godot/assets/runtime/career-kernel.js"),TimeSpan.FromMinutes(5));int count=0;
foreach(var item in fixtures)
{
    var c=item!.AsObject();var input=c["input"]!.AsObject();var before=input.DeepClone();
    var action=c["action"]!.GetValue<string>();uint seed=c["seed"]!.GetValue<uint>();long now=c["now"]!.GetValue<long>();
    if(c["invalid"]?.GetValue<bool>()==true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"hms-invalid-lineup-"+Guid.NewGuid().ToString("N"));
        try
        {
            var repo=new CareerSaveRepository(dir);var initial=(JsonObject)input.DeepClone();initial["godotSimulationRandom"]=seed;var slot=repo.Create(initial);var service=new CareerSimulationService(repo,kernel);
            try{service.Advance(slot.Id,slot.Revision,action,now,c["args"] as JsonObject);throw new Exception("Invalid lineup edit accepted");}catch(Jint.Runtime.JavaScriptException){}
            if(repo.Load(slot.Id).Revision!=slot.Revision||!JsonNode.DeepEquals(repo.Load(slot.Id).State,slot.State))throw new Exception("Invalid lineup edit changed save");
        }
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        kernel=new CareerSimulationKernel(File.ReadAllText("godot/assets/runtime/career-kernel.js"),TimeSpan.FromMinutes(5));count++;continue;
    }
    CareerSimulationKernel.Result actual;
    if(action=="cycle")
    {
        var state=(JsonObject)input.DeepClone();int days=0;
        while(state["phase"]!.GetValue<string>()!="offseason"&&days<100){var step=kernel.Apply(state,"day",seed,now);state=CareerSnapshot.Create(step.State);seed=step.RandomState;days++;}
        if(state["phase"]!.GetValue<string>()!="offseason")throw new Exception("Cycle did not reach offseason");
        actual=kernel.Apply(state,"nextSeason",seed,now);Console.WriteLine($"Full short season: {days} days, playoffs, offseason and new season.");
    }
    else if(action=="managedCycle")
    {
        string dir=Path.Combine(Path.GetTempPath(),"hms-managed-season-"+Guid.NewGuid().ToString("N"));
        try
        {
            var repo=new CareerSaveRepository(dir);var initial=(JsonObject)input.DeepClone();initial["godotSimulationRandom"]=seed;var slot=repo.Create(initial);var service=new CareerSimulationService(repo,kernel);
            foreach(var command in c["steps"]!.AsArray())
            {
                slot=service.Advance(slot.Id,slot.Revision,command!["action"]!.GetValue<string>(),now,command["args"] as JsonObject).Slot;
                var reopened=repo.Load(slot.Id);if(reopened.Revision!=slot.Revision||!JsonNode.DeepEquals(slot.State,reopened.State))throw new Exception("Managed career failed to reopen");slot=reopened;
            }
            seed=slot.State["godotSimulationRandom"]!.GetValue<uint>();slot.State.Remove("godotSimulationRandom");actual=new CareerSimulationKernel.Result(slot.State,seed,false);
            Console.WriteLine($"Managed season: {c["steps"]!.AsArray().Count} transactions with reload, decisions and next season.");
        }
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    else actual=kernel.Apply(input,action,seed,now,c["args"] as JsonObject);
    if(!JsonNode.DeepEquals(input,before))throw new Exception("Input mutated");
    var output=new JsonObject{["state"]=actual.State,["randomState"]=actual.RandomState,["userPlayed"]=actual.UserPlayed};
    if(actual.Message!=null)output["message"]=actual.Message;
    if(actual.Match!=null)output["match"]=actual.Match.DeepClone();
    if(!JsonNode.DeepEquals(output,c["expected"]))throw new Exception($"Career simulation case {count}: "+Diff(output,c["expected"],"$"));
    if(c["persistAction"]?.GetValue<bool>()==true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"hms-offseason-"+Guid.NewGuid().ToString("N"));
        try {
            var repo=new CareerSaveRepository(dir);var initial=(JsonObject)input.DeepClone();initial["godotSimulationRandom"]=seed;var slot=repo.Create(initial);
            var saved=new CareerSimulationService(repo,kernel).Advance(slot.Id,slot.Revision,action,now,c["args"] as JsonObject);var expected=CareerSnapshot.Create(actual.State);expected["godotSimulationRandom"]=actual.RandomState;
            if(saved.Message!=actual.Message||!JsonNode.DeepEquals(repo.Load(slot.Id).State,expected))throw new Exception("Decision did not survive reload: "+action);
            if(c["tradeExecuted"] is JsonValue executed && CareerTradeDraft.WasExecuted(repo.Load(slot.Id).State,c["args"]!.AsObject())!=executed.GetValue<bool>())throw new Exception("Trade draft outcome differs after reload");
            try {new CareerSimulationService(repo,kernel).Advance(slot.Id,slot.Revision,action,now,c["args"] as JsonObject);throw new Exception("Stale offseason decision accepted");}catch(InvalidOperationException){}
        } finally {if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    if(c["matchSession"]?.GetValue<bool>()==true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"hms-match-"+Guid.NewGuid().ToString("N"));
        try {
            string source=File.ReadAllText("godot/assets/runtime/career-kernel.js");string replaySource=File.ReadAllText("godot/assets/runtime/replay-kernel.js");var repo=new CareerSaveRepository(dir);var start=(JsonObject)input.DeepClone();start["godotSimulationRandom"]=seed;
            var slot=repo.Create(start);var session=new CareerMatchSession(repo,kernel,source,replaySource);long id=c["args"]!["gameId"]!.GetValue<long>();
            slot=session.Start(slot.Id,slot.Revision,id,now);var initialRevision=slot.Revision;
            try { new CareerSimulationService(repo,kernel).Advance(slot.Id,slot.Revision,"day",now);throw new Exception("Concurrent day accepted"); } catch(InvalidOperationException) {}
            foreach(var command in c["args"]!["steps"]!.AsArray()) {
                slot=session.Advance(slot.Id,slot.Revision,command!.AsObject());slot=repo.Load(slot.Id);session=new CareerMatchSession(repo,new CareerSimulationKernel(source,TimeSpan.FromMinutes(5)),source,replaySource);
                var pending=(JsonObject)slot.State.DeepClone();
                try{session.Advance(slot.Id,slot.Revision,command.AsObject());throw new Exception("Pending period advanced");}catch(InvalidOperationException){}
                try{session.Commit(slot.Id,slot.Revision);throw new Exception("Pending period committed");}catch(InvalidOperationException){}
                try{session.Checkpoint(slot.Id,slot.Revision,-1);throw new Exception("Invalid cursor accepted");}catch(ArgumentOutOfRangeException){}
                slot=session.Checkpoint(slot.Id,slot.Revision,17.5);slot=repo.Load(slot.Id);if(slot.State["godotMatch"]!["revealCursor"]!.GetValue<double>()!=17.5)throw new Exception("Cursor did not survive reload");
                slot=session.Reveal(slot.Id,slot.Revision);if(slot.State["godotMatch"]!["revealCursor"]!=null)throw new Exception("Completed cursor retained");if(!JsonNode.DeepEquals(pending["godotMatch"]!["view"],slot.State["godotMatch"]!["view"])||pending["godotMatch"]!["randomAfter"]!.GetValue<uint>()!=slot.State["godotMatch"]!["randomAfter"]!.GetValue<uint>())throw new Exception("Reveal changed simulation");
                try{session.Reveal(slot.Id,slot.Revision);throw new Exception("Duplicate reveal accepted");}catch(InvalidOperationException){}
            }
            try {session.Commit(slot.Id,initialRevision);throw new Exception("Stale commit accepted");}catch(InvalidOperationException){}
            var beforeReplay=(JsonObject)slot.State.DeepClone();var complete=session.Commit(slot.Id,slot.Revision);var wanted=CareerSnapshot.Create(actual.State);wanted["godotSimulationRandom"]=actual.RandomState;
            var actualGame=complete.State["schedule"]!.AsArray().SelectMany(d=>d!.AsArray()).First(g=>g!["id"]!.GetValue<long>()==id)!;
            var rawGame=actual.State["schedule"]!.AsArray().SelectMany(d=>d!.AsArray()).First(g=>g!["id"]!.GetValue<long>()==id)!;
            var rawGoals=rawGame["result"]!["events"]!.AsArray().Where(e=>e?["type"]?.GetValue<string>()=="goal"&&e?["player"]!=null).ToArray();
            if(rawGoals.Length>0)
            {
                var clips=actualGame["godotGoalReplays"] as JsonArray??throw new Exception("Goal replays were not archived");
                if(clips.Count==0||clips.Count>CareerReplayArchive.MaxGoals)throw new Exception("Incorrect archived replay count");
                var first=clips[0]!.AsObject();var expectedClip=CareerReplayKernel.Create(replaySource,beforeReplay.ToJsonString(),first["event"]!.ToJsonString(),rawGame["home"]!.GetValue<string>(),rawGame["away"]!.GetValue<string>());
                if(!JsonNode.DeepEquals(first["clip"],expectedClip))throw new Exception("Archived clip differs from original replay");
                var loaded=repo.Load(complete.Id);var savedGame=loaded.State["schedule"]!.AsArray().SelectMany(d=>d!.AsArray()).First(g=>g!["id"]!.GetValue<long>()==id)!;
                if(!JsonNode.DeepEquals(savedGame["godotGoalReplays"],clips))throw new Exception("Goal replay archive did not survive reload");
            }
            var rawAttempts=rawGame["result"]!["events"]!.AsArray().Where(e=>e?["type"]?.GetValue<string>() is "so_goal" or "so_miss").ToArray();
            if(c["expectShootoutArchive"]?.GetValue<bool>()==true&&rawAttempts.Length==0)throw new Exception("Shootout fixture contains no actual attempts");
            if(rawAttempts.Length>0)
            {
                var clips=actualGame["godotShootoutReplays"] as JsonArray??throw new Exception("Shootout replays were not archived");
                if(clips.Count!=Math.Min(rawAttempts.Length,CareerReplayArchive.MaxShootoutAttempts))throw new Exception("Incorrect shootout replay count");
                using var players=System.Text.Json.JsonDocument.Parse(beforeReplay["players"]!.ToJsonString());
                for(int i=0;i<clips.Count;i++){
                    int sourceIndex=i==CareerReplayArchive.MaxShootoutAttempts-1&&rawAttempts.Length>CareerReplayArchive.MaxShootoutAttempts?rawAttempts.Length-1:i;
                    var entry=clips[i]!.AsObject();if(!JsonNode.DeepEquals(entry["event"],rawAttempts[sourceIndex]))throw new Exception("Archived attempt changed");
                    using var attempt=System.Text.Json.JsonDocument.Parse(rawAttempts[sourceIndex]!.ToJsonString());var expectedClip=ShootoutReplay.Create(attempt.RootElement,players.RootElement,rawGame["home"]!.GetValue<string>(),rawGame["away"]!.GetValue<string>());
                    if(!JsonNode.DeepEquals(entry["clip"],expectedClip))throw new Exception("Archived attempt differs from reconstruction");
                }
                var loaded=repo.Load(complete.Id);var savedGame=loaded.State["schedule"]!.AsArray().SelectMany(d=>d!.AsArray()).First(g=>g!["id"]!.GetValue<long>()==id)!;
                if(!JsonNode.DeepEquals(savedGame["godotShootoutReplays"],clips))throw new Exception("Shootout archive did not survive reload");
            }
            var comparison=(JsonObject)complete.State.DeepClone();var comparableGame=comparison["schedule"]!.AsArray().SelectMany(d=>d!.AsArray()).First(g=>g!["id"]!.GetValue<long>()==id)!.AsObject();comparableGame.Remove("godotGoalReplays");comparableGame.Remove("godotShootoutReplays");
            if(!JsonNode.DeepEquals(comparison,wanted))throw new Exception("Coach match commit differs: "+Diff(comparison,wanted,"$"));
            var sampleGames=new JsonArray();for(int i=0;i<15;i++){var game=new JsonObject{["id"]=i,["home"]="u",["away"]="v"};game[i%2==0?"godotGoalReplays":"godotShootoutReplays"]=new JsonArray(new JsonObject{["clip"]=new JsonObject()});sampleGames.Add(new JsonArray(game));}
            var sample=new JsonObject{["schedule"]=sampleGames};CareerReplayArchive.Attach(new JsonObject{["userTeamId"]="u"},new JsonObject(),sample,-1,"");
            if(sampleGames.SelectMany(d=>d!.AsArray()).Count(g=>g!["godotGoalReplays"]!=null||g["godotShootoutReplays"]!=null)!=12||sampleGames[0]![0]!["godotGoalReplays"]!=null||sampleGames[1]![0]!["godotShootoutReplays"]!=null||sampleGames[14]![0]!["godotGoalReplays"]==null)throw new Exception("Replay archive limit failed");
            try { session.Commit(slot.Id,slot.Revision);throw new Exception("Duplicate commit accepted"); } catch(InvalidOperationException) {}
            var another=repo.Create(start);another=session.Start(another.Id,another.Revision,id,now);another=session.Advance(another.Id,another.Revision,c["args"]!["steps"]![0]!.AsObject());
            var legacy=repo.Create(start);legacy=session.Start(legacy.Id,legacy.Revision,id,now);legacy=session.Advance(legacy.Id,legacy.Revision,c["args"]!["steps"]![0]!.AsObject());legacy.State["godotMatch"]!.AsObject().Remove("revealPending");legacy=repo.Save(legacy.Id,legacy.Revision,legacy.State);
            legacy=session.Advance(legacy.Id,legacy.Revision,c["args"]!["steps"]![1]!.AsObject());if(legacy.State["godotMatch"]!["revealPending"]?.GetValue<bool>()!=true)throw new Exception("Legacy match did not continue into playback");legacy=session.Cancel(legacy.Id,legacy.Revision);
            var consumed=another.State["godotMatch"]!["randomAfter"]!.GetValue<uint>();another=session.Cancel(another.Id,another.Revision);
            if(another.State["godotMatch"]!=null||another.State["godotSimulationRandom"]!.GetValue<uint>()!=consumed||another.State["day"]!.GetValue<int>()!=input["day"]!.GetValue<int>())throw new Exception("Match cancellation lost RNG or advanced the day");
            var corrupt=repo.Create(start);corrupt=session.Start(corrupt.Id,corrupt.Revision,id,now);corrupt=session.Advance(corrupt.Id,corrupt.Revision,c["args"]!["steps"]![0]!.AsObject());
            corrupt.State["godotMatch"]!["view"]!["score"]![0]=999;corrupt=repo.Save(corrupt.Id,corrupt.Revision,corrupt.State);
            try {session.Reveal(corrupt.Id,corrupt.Revision);throw new Exception("Altered journal accepted");}catch(InvalidOperationException){}
            if(repo.Load(corrupt.Id).Revision!=corrupt.Revision)throw new Exception("Altered journal changed slot");
            var wrongVersion=new CareerMatchSession(repo,kernel,source+" // different version");
            try {wrongVersion.Advance(corrupt.Id,corrupt.Revision,c["args"]!["steps"]![1]!.AsObject());throw new Exception("Changed engine accepted");}catch(InvalidOperationException){}
            corrupt=wrongVersion.Cancel(corrupt.Id,corrupt.Revision);if(corrupt.State["godotMatch"]!=null)throw new Exception("Could not cancel incompatible journal");
            Console.WriteLine("Coached match journal, reload each block, stale/duplicate commit, tampering, engine version, cancellation and RNG passed.");
        } finally {if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    if(c["rejected"]?.GetValue<bool>()==true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"hms-management-"+Guid.NewGuid().ToString("N"));
        try
        {
            var repo=new CareerSaveRepository(dir); var original=(JsonObject)input.DeepClone();original["godotSimulationRandom"]=seed;var slot=repo.Create(original);var service=new CareerSimulationService(repo,kernel);
            var saved=service.Advance(slot.Id,slot.Revision,action,now,c["args"] as JsonObject);var reloaded=repo.Load(slot.Id);
            string id=c["args"]!["id"]!.GetValue<string>();
            if(reloaded.State["players"]![id]!["talks"] == null || saved.Message != actual.Message || reloaded.Revision!=slot.Revision+1)throw new Exception("Rejected offer or feedback was not persisted");
            var expected=CareerSnapshot.Create(actual.State);expected["godotSimulationRandom"]=actual.RandomState;
            if(!JsonNode.DeepEquals(reloaded.State,expected))throw new Exception("Management reload mismatch: "+Diff(reloaded.State,expected,"$"));
            try { service.Advance(slot.Id,reloaded.Revision,"contract",now,new JsonObject { ["id"]=id,["salary"]=-10,["years"]=1 }); throw new Exception("Invalid contract accepted"); } catch(Jint.Runtime.JavaScriptException) {}
            if(!JsonNode.DeepEquals(repo.Load(slot.Id).State,expected) || repo.Load(slot.Id).Revision!=reloaded.Revision)throw new Exception("Invalid action changed slot");
            kernel=new CareerSimulationKernel(File.ReadAllText("godot/assets/runtime/career-kernel.js"),TimeSpan.FromMinutes(5)); service=new CareerSimulationService(repo,kernel);
            var dayExpected=kernel.Apply(reloaded.State,"day",actual.RandomState,now); var day=service.Advance(slot.Id,reloaded.Revision,"day",now);
            var daySnapshot=CareerSnapshot.Create(dayExpected.State);daySnapshot["godotSimulationRandom"]=dayExpected.RandomState;
            if(!JsonNode.DeepEquals(repo.Load(slot.Id).State,daySnapshot))throw new Exception("Management followed by day differs");
            Console.WriteLine("Rejected offer, attempts, feedback, reload and subsequent game day passed.");
        }
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    if(count==0)
    {
        string dir=Path.Combine(Path.GetTempPath(),"hms-day-"+Guid.NewGuid().ToString("N"));
        try
        {
            var repo=new CareerSaveRepository(dir);var state=(JsonObject)input.DeepClone();state["godotSimulationRandom"]=seed;var slot=repo.Create(state);var service=new CareerSimulationService(repo,kernel);
            var saved=service.Advance(slot.Id,slot.Revision,"day",now);var expected=CareerSnapshot.Create(c["expected"]!["state"]!.AsObject());expected["godotSimulationRandom"]=c["expected"]!["randomState"]!.DeepClone();
            if(!JsonNode.DeepEquals(saved.Slot.State,expected)||saved.Slot.Revision!=2)throw new Exception("Persisted simulation differs: "+Diff(saved.Slot.State,expected,"$"));
            try{service.Advance(slot.Id,slot.Revision,"day",now);throw new Exception("Stale simulation was accepted");}catch(InvalidOperationException){}
            try{service.Advance(slot.Id,2,"nextSeason",now);throw new Exception("Invalid season transition accepted");}catch(Jint.Runtime.JavaScriptException){}
            if(repo.Load(slot.Id).Revision!=2||repo.LoadBackup(slot.Id).Revision!=1)throw new Exception("Failed transaction changed slot");
            try{kernel.Apply(input,"day",seed,now);throw new Exception("Failed engine was reused");}catch(InvalidOperationException){}
            kernel=new CareerSimulationKernel(File.ReadAllText("godot/assets/runtime/career-kernel.js"),TimeSpan.FromMinutes(5));
            Console.WriteLine("Career day transaction, reload, backup, stale/invalid actions and engine reset passed.");
        }
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    count++;
}
// Bounded optional shootout presentation; malformed events and missing optional script
// must not affect the simulated result, input, RNG, or the other club's games.
{
    var attempts=new JsonArray(new JsonObject{["type"]="so_goal",["team"]="u",["player"]="missing"});
    for(int i=0;i<40;i++)attempts.Add(new JsonObject{["type"]=i%2==0?"so_goal":"so_miss",["team"]=i%2==0?"u":"v",["player"]=i%2==0?"u1":"v1",["goalie"]=i%2==0?"vg":"ug",["round"]=i/2+1});
    var before=new JsonObject{["userTeamId"]="u",["godotSimulationRandom"]=123,["players"]=new JsonObject{["u1"]=new JsonObject(),["v1"]=new JsonObject(),["ug"]=new JsonObject(),["vg"]=new JsonObject()}};
    var raw=new JsonObject{["schedule"]=new JsonArray(new JsonArray(new JsonObject{["id"]=42,["home"]="u",["away"]="v",["result"]=new JsonObject{["events"]=attempts}}))};
    var snapshot=new JsonObject{["schedule"]=new JsonArray(new JsonArray(new JsonObject{["id"]=42,["home"]="u",["away"]="v",["result"]=new JsonObject{["homeScore"]=2,["awayScore"]=1}}))};
    var beforeCopy=before.DeepClone();var rawCopy=raw.DeepClone();var unmodified=snapshot.DeepClone();string replay=File.ReadAllText("godot/assets/runtime/replay-kernel.js");
    CareerReplayArchive.Attach(before,raw,snapshot,42,replay);var target=snapshot["schedule"]![0]![0]!.AsObject();
    if(target["godotShootoutReplays"] is not JsonArray clips||clips.Count!=CareerReplayArchive.MaxShootoutAttempts||clips[0]!["event"]!["player"]!.GetValue<string>()!="u1"||clips[^1]!["event"]!["round"]!.GetValue<int>()!=20||clips[^1]!["event"]!["player"]!.GetValue<string>()!="v1")throw new Exception("Shootout archive did not skip invalid data, respect cap or preserve final attempt");
    target.Remove("godotShootoutReplays");if(!JsonNode.DeepEquals(before,beforeCopy)||!JsonNode.DeepEquals(raw,rawCopy)||!JsonNode.DeepEquals(snapshot,unmodified))throw new Exception("Archive changed simulation or inputs");
    CareerReplayArchive.Attach(before,raw,snapshot,42,"");if(!JsonNode.DeepEquals(snapshot,unmodified))throw new Exception("Disabled archive unexpectedly changed match");
    CareerReplayArchive.Attach(before,raw,snapshot,42,"this is not valid javascript !!");
    if(target["godotShootoutReplays"] is not JsonArray fallback||fallback.Count!=CareerReplayArchive.MaxShootoutAttempts)throw new Exception("Broken goal-replay engine blocked shootout archive");
    target.Remove("godotShootoutReplays");if(!JsonNode.DeepEquals(snapshot,unmodified))throw new Exception("Failed goal replay changed match");
    var other=(JsonObject)before.DeepClone();other["userTeamId"]="other";CareerReplayArchive.Attach(other,raw,snapshot,42,replay);if(!JsonNode.DeepEquals(snapshot,unmodified))throw new Exception("Non-user game received an archive");
    Console.WriteLine("Shootout archive cap, invalid data, opt-out and immutability passed.");
}
Console.WriteLine($"Original match/day bridge: {count} seeded scenarios passed.");
static string Diff(JsonNode? a,JsonNode? b,string path){
 if(JsonNode.DeepEquals(a,b))return "";
 if(a is JsonObject ao&&b is JsonObject bo){foreach(var kv in ao){if(!bo.ContainsKey(kv.Key))return path+"."+kv.Key+" unexpected";var d=Diff(kv.Value,bo[kv.Key],path+"."+kv.Key);if(d!="")return d;}foreach(var kv in bo)if(!ao.ContainsKey(kv.Key))return path+"."+kv.Key+" missing";}
 if(a is JsonArray aa&&b is JsonArray ba){if(aa.Count!=ba.Count)return path+" count "+aa.Count+" != "+ba.Count;for(int i=0;i<aa.Count;i++){var d=Diff(aa[i],ba[i],path+"["+i+"]");if(d!="")return d;}}
 return path+" "+a+" != "+b;
}
