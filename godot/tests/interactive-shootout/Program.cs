using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
using Jint;

try
{
// Input edges are never lost when a complete tap arrives between simulation steps.
var controls = new InteractiveInput();
controls.SetKeyboardDirection(1, 1);
controls.SetAction(1,true); controls.SetAction(1,false);
using (var p=JsonDocument.Parse(controls.NextPad())) { if (!p.RootElement.GetProperty("shoot").GetBoolean() || Math.Abs(p.RootElement.GetProperty("mx").GetDouble()-Math.Sqrt(.5))>1e-12) throw new Exception("Shot press or diagonal movement lost"); }
using (var p=JsonDocument.Parse(controls.NextPad())) if (p.RootElement.GetProperty("shoot").GetBoolean()) throw new Exception("Shot release lost");
controls.SetAction(1,true); controls.SetAction(1,true,true); controls.SetAction(1,false); controls.SetTouchDirection(-.5,0,true);
using (var p=JsonDocument.Parse(controls.NextPad())) if (!p.RootElement.GetProperty("shoot").GetBoolean() || p.RootElement.GetProperty("mx").GetDouble()!=-.5) throw new Exception("Combined touch input lost");
controls.SetAction(1,false,true); using (var p=JsonDocument.Parse(controls.NextPad())) if (p.RootElement.GetProperty("shoot").GetBoolean()) throw new Exception("Touch release lost");
controls.SetAction(2,true,true); controls.Clear(); using (var p=JsonDocument.Parse(controls.NextPad())) if (p.RootElement.GetProperty("deke").GetBoolean() || p.RootElement.GetProperty("mx").GetDouble()!=0) throw new Exception("Clear did not release input");
controls.SetKeyboardDirection(-1,0);controls.SetGamepadDirection(.1,0);
using (var p=JsonDocument.Parse(controls.NextPad())) if(p.RootElement.GetProperty("mx").GetDouble()!=-1)throw new Exception("Gamepad dead zone failed");
controls.SetGamepadDirection(.59,0);controls.SetGamepadAction(1,true);controls.SetGamepadAction(1,false);
using (var p=JsonDocument.Parse(controls.NextPad())) if(!p.RootElement.GetProperty("shoot").GetBoolean() || Math.Abs(p.RootElement.GetProperty("mx").GetDouble()-.5)>1e-9)throw new Exception("Gamepad stick or press failed");
using (var p=JsonDocument.Parse(controls.NextPad())) if(p.RootElement.GetProperty("shoot").GetBoolean())throw new Exception("Gamepad release failed");
controls.SetGamepadAction(1,true);controls.SetAction(1,true);controls.ClearGamepad();
using (var p=JsonDocument.Parse(controls.NextPad())) if(!p.RootElement.GetProperty("shoot").GetBoolean()||p.RootElement.GetProperty("mx").GetDouble()!=-1)throw new Exception("Gamepad disconnect released another input");
controls.SetAction(1,false);using (var p=JsonDocument.Parse(controls.NextPad())) if(p.RootElement.GetProperty("shoot").GetBoolean())throw new Exception("Keyboard release lost after disconnect");
controls.Clear();controls.SetGamepadAction(1,true);controls.SetAction(2,true,true);controls.SetAction(2,false,true);controls.ClearGamepad();
using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("shoot").GetBoolean()||!p.RootElement.GetProperty("deke").GetBoolean())throw new Exception("Disconnect retained stale shot or erased touch press");
using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("shoot").GetBoolean()||p.RootElement.GetProperty("deke").GetBoolean())throw new Exception("Touch release lost after disconnect");
controls.SetKeyboardDirection(-1,0);
controls.SetGamepadDirection(double.NaN,1);using (var p=JsonDocument.Parse(controls.NextPad())) if(p.RootElement.GetProperty("mx").GetDouble()!=-1)throw new Exception("Non-finite stick accepted");
controls.Clear();controls.SetGamepadSkill(0,1);controls.SetGamepadSkill(0,0);controls.SetGamepadSkill(0,-1);controls.SetGamepadSkill(0,0);
foreach(double expected in new[]{1.0,0.0,-1.0,0.0})using(var p=JsonDocument.Parse(controls.NextPad()))if(Math.Abs(p.RootElement.GetProperty("sy").GetDouble()-expected)>1e-9)throw new Exception("Skill-stick transition lost");
controls.SetGamepadSkill(.1,0);using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sx").GetDouble()!=0)throw new Exception("Skill-stick dead zone failed");
controls.SetGamepadSkill(0,-1);controls.ClearGamepad();using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=0)throw new Exception("Disconnect kept skill stick active");
controls.Clear();for(int i=0;i<1000;i++)controls.SetGamepadSkill(0,i%2==0?1:-1);
for(int i=0;i<125;i++)controls.NextPad();using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=-1)throw new Exception("Skill input backlog did not settle");
controls.Clear();
controls.SetAction(3,true);controls.SetAction(3,false);controls.SetGamepadAction(4,true);controls.SetGamepadAction(4,false);controls.SetAction(5,true,true);controls.SetAction(5,false,true);
using(var p=JsonDocument.Parse(controls.NextPad()))if(!p.RootElement.GetProperty("pass").GetBoolean()||!p.RootElement.GetProperty("swap").GetBoolean()||!p.RootElement.GetProperty("faceoff").GetBoolean())throw new Exception("Period action presses lost");
using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("pass").GetBoolean()||p.RootElement.GetProperty("swap").GetBoolean()||p.RootElement.GetProperty("faceoff").GetBoolean())throw new Exception("Period action releases lost");
controls.Clear();
// Touch begins at rest, preserves a fast swipe and release, and wins over a held pad.
controls.SetGamepadSkill(0,1);using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=1)throw new Exception("Gamepad skill setup failed");
controls.SetTouchSkill(0,0,true);controls.SetTouchSkill(0,-1,true);controls.SetTouchSkill(0,0,false);
foreach(double expected in new[]{0.0,-1.0,1.0})using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=expected)throw new Exception("Touch flick or priority lost");
controls.SetTouchSkill(1,0,true);controls.ClearGamepad();using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sx").GetDouble()!=1)throw new Exception("Disconnect erased touch flick");
controls.SetTouchSkill(0,0,false);using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sx").GetDouble()!=0)throw new Exception("Touch release stuck");
controls.SetTouchSkill(double.NaN,double.PositiveInfinity,true);using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sx").GetDouble()!=0||p.RootElement.GetProperty("sy").GetDouble()!=0)throw new Exception("Invalid touch vector accepted");
controls.SetTouchSkill(4,3,true);using(var p=JsonDocument.Parse(controls.NextPad()))if(Math.Abs(p.RootElement.GetProperty("sx").GetDouble()-.8)>1e-9||Math.Abs(p.RootElement.GetProperty("sy").GetDouble()-.6)>1e-9)throw new Exception("Touch vector not clamped");
controls.Clear();using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sx").GetDouble()!=0||p.RootElement.GetProperty("sy").GetDouble()!=0)throw new Exception("Clear left skill input active");
// The original's extra actions (the gamepad's NHL buttons) reach the rink only while held; the pad sets the NHL flag.
controls.Clear();
if(InteractiveInput.Names.Length!=InteractiveInput.Count||InteractiveInput.IndexOf("fight")!=InteractiveInput.Fight)throw new Exception("Action names out of order");
controls.SetAction(InteractiveInput.Lift,true);controls.SetMouseAction(InteractiveInput.Vision,true);
using(var p=JsonDocument.Parse(controls.NextPad())){var r=p.RootElement;if(!r.TryGetProperty("lift",out _)||r.TryGetProperty("nhl",out _))throw new Exception("Extra keyboard action or NHL flag wrong");}
using(var p=JsonDocument.Parse(controls.NextPad()))if(!p.RootElement.TryGetProperty("vision",out _)||!p.RootElement.TryGetProperty("lift",out _))throw new Exception("Mouse extra action lost");
controls.SetAction(InteractiveInput.Lift,false);controls.SetMouseAction(InteractiveInput.Vision,false);controls.NextPad();controls.NextPad();
using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.TryGetProperty("lift",out _)||p.RootElement.TryGetProperty("vision",out _))throw new Exception("Extra action stuck");
// A 3D camera looking along the rink turns the move stick (screenToRink): screen right is the rink's +y toward +x.
controls.Clear();controls.ScreenToward=1;controls.SetTouchDirection(1,0,true);
using(var p=JsonDocument.Parse(controls.NextPad())){var r=p.RootElement;if(Math.Abs(r.GetProperty("mx").GetDouble())>1e-9||r.GetProperty("my").GetDouble()<.99)throw new Exception("Camera turn of the move stick wrong");}
controls.ScreenToward=-1;using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("my").GetDouble()>-.99)throw new Exception("Camera turn toward -x wrong");
controls.ScreenToward=2;using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("mx").GetDouble()>-.99)throw new Exception("Far-side camera turn wrong");
controls.ScreenToward=0;controls.Clear();
controls.SetGamepadAction(InteractiveInput.Poke,true);
using(var p=JsonDocument.Parse(controls.NextPad()))if(!p.RootElement.TryGetProperty("poke",out _)||!p.RootElement.TryGetProperty("nhl",out _))throw new Exception("Pad poke or NHL flag lost");
controls.ClearGamepad();controls.NextPad();using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.TryGetProperty("nhl",out _)||p.RootElement.TryGetProperty("poke",out _))throw new Exception("Pad disconnect kept the NHL scheme");
controls.Clear();controls.SetGamepadActions(new[]{InteractiveInput.Poke,InteractiveInput.Faceoff},true);
using(var p=JsonDocument.Parse(controls.NextPad()))if(!p.RootElement.TryGetProperty("poke",out _)||!p.RootElement.GetProperty("faceoff").GetBoolean())throw new Exception("One button's actions split across steps");
// A right-stick flick wins the draw on the pad (gamepadPad).
controls.Clear();controls.SetGamepadSkill(0,-1);using(var p=JsonDocument.Parse(controls.NextPad()))if(!p.RootElement.GetProperty("faceoff").GetBoolean())throw new Exception("Right-stick faceoff lost");
// A swiped deke travels with its press and is gone with its release.
controls.Clear();controls.SetTouchDeke("toe",-3);controls.SetAction(InteractiveInput.Deke,true,true);controls.SetAction(InteractiveInput.Deke,false,true);
using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("dekeKind").GetString()!="toe"||p.RootElement.GetProperty("dekeSide").GetInt32()!=-1)throw new Exception("Swiped deke kind lost");
using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.TryGetProperty("dekeKind",out _))throw new Exception("Deke kind outlived the press");
// The mouse's aim (rink percent, clamped), its drag skill stick, and both cleared.
controls.Clear();controls.SetAim(120,-5);controls.SetMouseSkill(0,.5,true);
using(var p=JsonDocument.Parse(controls.NextPad())){var r=p.RootElement;if(r.GetProperty("aimPct").GetProperty("x").GetDouble()!=100||r.GetProperty("aimPct").GetProperty("y").GetDouble()!=0||Math.Abs(r.GetProperty("sy").GetDouble()-.5)>1e-9)throw new Exception("Mouse aim or drag lost");}
controls.SetAim(double.NaN,1);using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.TryGetProperty("aimPct",out _))throw new Exception("Invalid aim accepted");
controls.SetTouchSkill(0,-1,true);using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=-1)throw new Exception("Touch skill did not win over the mouse drag");
controls.Clear();using(var p=JsonDocument.Parse(controls.NextPad()))if(p.RootElement.GetProperty("sy").GetDouble()!=0||p.RootElement.TryGetProperty("aimPct",out _))throw new Exception("Clear left mouse input");
controls.Clear();

// Only completed attempts become available; keep a bounded copy, never live/future frames.
var recording = new InteractiveReplayBuffer();
JsonObject ReplayState(double t, bool live, int attempts, double x)
{
    var a=new JsonArray();for(int i=0;i<attempts;i++)a.Add(new JsonObject{["side"]=i%2,["shooter"]="p"+i,["goal"]=false,["round"]=i+1});
    return new JsonObject{["tau"]=t,["shootout"]=new JsonObject{["live"]=live?new JsonObject{["side"]=0}:null},["attempts"]=a,["frame"]=new JsonObject{["puck"]=new JsonObject{["x"]=x}}};
}
if(recording.Observe(ReplayState(0,false,0,1))||recording.Frames.Count!=0)throw new Exception("Premature replay");
var first=ReplayState(1,true,0,10);recording.Observe(first);first["frame"]!["puck"]!["x"]=99;
recording.Observe(ReplayState(1.02,true,0,11));recording.Observe(ReplayState(1.04,true,0,12));
if(recording.Frames.Count!=0||!recording.Observe(ReplayState(1.05,false,1,13)))throw new Exception("Replay completion failed");
if(recording.Frames.Count!=3||recording.Frames[0].Frame["puck"]!["x"]!.GetValue<double>()!=10||recording.Attempt?["shooter"]?.GetValue<string>()!="p0")throw new Exception("Replay not copied or sampled correctly");
recording.Observe(ReplayState(2,true,1,20));if(recording.Frames[0].Frame["puck"]!["x"]!.GetValue<double>()!=10)throw new Exception("New attempt overwrote last completed replay");
for(int i=1;i<=520;i++)recording.Observe(ReplayState(2+i*.04,true,1,20+i));
if(!recording.Observe(ReplayState(24,false,2,999))||recording.Frames.Count!=InteractiveReplayBuffer.MaxFrames||!recording.Truncated||recording.Attempt?["shooter"]?.GetValue<string>()!="p1")throw new Exception("Replay bound or replacement failed");
if(recording.History.Count!=2||recording.History[0].Attempt?["shooter"]?.GetValue<string>()!="p0"||recording.History[1].Attempt?["shooter"]?.GetValue<string>()!="p1")throw new Exception("Replay history order wrong");
// Repeated short attempts keep only the newest five; selecting a recording never touches live data.
var history=new InteractiveReplayBuffer();
for(int n=0;n<8;n++){history.Observe(ReplayState(n*2,true,n,n));history.Observe(ReplayState(n*2+.04,true,n,n+.5));history.Observe(ReplayState(n*2+.08,false,n+1,n+1));}
if(history.History.Count!=InteractiveReplayBuffer.MaxAttempts||history.History[0].Attempt?["shooter"]?.GetValue<string>()!="p3"||history.Attempt?["shooter"]?.GetValue<string>()!="p7")throw new Exception("Replay attempt count bound failed");
var bounded=new InteractiveReplayBuffer();
for(int n=0;n<3;n++){for(int i=0;i<479;i++)bounded.Observe(ReplayState(n*20+i*.04,true,n,i));bounded.Observe(ReplayState(n*20+19.2,false,n+1,999));}
int totalFrames=0;foreach(var entry in bounded.History)totalFrames+=entry.Frames.Count;
if(totalFrames>InteractiveReplayBuffer.MaxStoredFrames||bounded.History.Count!=2||bounded.History[0].Attempt?["shooter"]?.GetValue<string>()!="p1"||bounded.Attempt?["shooter"]?.GetValue<string>()!="p2")throw new Exception("Replay total memory bound failed");
// Degenerate same-time frames cannot replace a usable recording.
var previous=history.Attempt?["shooter"]?.GetValue<string>();history.Observe(ReplayState(100,true,8,1));history.Observe(ReplayState(100,false,9,2));
if(history.Attempt?["shooter"]?.GetValue<string>()!=previous)throw new Exception("Zero-duration replay displaced usable history");

if (args.Length != 2) throw new ArgumentException("Fixture and original rink bundle required");
var root = JsonNode.Parse(File.ReadAllText(args[0]))!.AsObject();
string source = File.ReadAllText("godot/assets/runtime/interactive-shootout.js"), roster = root["roster"]!.ToJsonString();
// Math vectors recorded from Node 22 (real PlayRink arguments plus edge cases) must
// come back bit-identical through JavaScript in Jint once V8Math is installed.
{
    const string check="(function(v){var bad=0,first=null,total=0;for(var f in v){var rows=v[f];for(var i=0;i<rows.length;i++){var r=rows[i],a=r[0].map(Number),want=r[1],got=Math[f].apply(Math,a);" +
        "var text=Object.is(got,-0)?'-0':String(got);total++;if(text!==want){bad++;if(first===null)first=f+'('+r[0].join(',')+') = '+text+', V8 '+want;}}}return JSON.stringify({bad:bad,total:total,first:first});})(JSON.parse(__mathVectors))";
    string vectors=root["math"]!.ToJsonString();
    var ported=new Engine();V8Math.Install(ported);ported.SetValue("__mathVectors",vectors);
    var portedResult=JsonNode.Parse(ported.Evaluate(check).AsString())!;
    var stock=new Engine();stock.SetValue("__mathVectors",vectors);
    var stockResult=JsonNode.Parse(stock.Evaluate(check).AsString())!;
    string mathLine=$"V8 Math vectors: {portedResult["total"]} calls; ported mismatches {portedResult["bad"]}; stock Jint on {Environment.OSVersion.Platform} mismatches {stockResult["bad"]}.";
    Console.WriteLine(mathLine);if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true")Console.WriteLine("::notice title=V8 Math vectors::"+mathLine);
    if(portedResult["bad"]!.GetValue<int>()!=0||portedResult["total"]!.GetValue<int>()<1000)throw new Exception("V8Math differs from Node: "+portedResult["first"]);
}
// Minor, coincidental, misconduct and ejection display preserve original absolute box times.
var carryEngine=new Jint.Engine();carryEngine.Execute(source);
var carry=JsonNode.Parse(carryEngine.Evaluate("JSON.stringify(HockeyInteractiveShootout.playedCarryReport([[['minor',1250],['coincidental',1300,true]],[['misconduct',1600,true],['ejected',10000000,true]]],1200))").AsString());
Compare(carry,JsonNode.Parse("[[{\"id\":\"minor\",\"left\":50,\"fullStrength\":false,\"ejected\":false},{\"id\":\"coincidental\",\"left\":100,\"fullStrength\":true,\"ejected\":false}],[{\"id\":\"misconduct\",\"left\":400,\"fullStrength\":true,\"ejected\":false},{\"id\":\"ejected\",\"left\":9998800,\"fullStrength\":true,\"ejected\":true}]]"),"penalty carry report",0);
int steps = 0, checkedFrames = 0, liveRecordings = 0, exactFrames = 0;
var watch = Stopwatch.StartNew();
foreach (var item in root["cases"]!.AsArray())
{
    var game = new InteractiveShootoutKernel(source, roster, item!["request"]!.ToJsonString(), item["seed"]!.GetValue<uint>(), item["mode"]?.GetValue<string>() == "period", item["mode"]?.GetValue<string>() == "match");
    var pads = item["pads"]!.AsArray(); var samples = item["samples"]!.AsArray(); var liveReplay=new InteractiveReplayBuffer(); int n = 0;
    if(item["mode"]?.GetValue<string>() is "period" or "match"){
        Compare(game.LastGoalReplay(),JsonNode.Parse("{\"goal\":null}"),"premature live goal",0);
        Compare(game.LiveGoalCount(),JsonNode.Parse("{\"count\":0,\"omitted\":0}"),"premature live history",0);
        Compare(game.LiveGoalList(),JsonNode.Parse("{\"omitted\":0,\"goals\":[]}"),"premature live goal list",0);
        try{game.LiveGoalReplay(0);throw new Exception("Empty history accepted");}catch(Jint.Runtime.JavaScriptException){}
    }
    if(item["mode"]?.GetValue<string>()=="match")
    {
        var initialMatch=game.Snapshot();
        try { game.Report(); throw new Exception("Live match report accepted"); } catch(Jint.Runtime.JavaScriptException) { }
        try { game.GoalReplays(); throw new Exception("Live goal list accepted"); } catch(Jint.Runtime.JavaScriptException) { }
        try { game.GoalReplay(0); throw new Exception("Live goal replay accepted"); } catch(Jint.Runtime.JavaScriptException) { }
        try { game.Next(); throw new Exception("Premature match transition accepted"); } catch(Jint.Runtime.JavaScriptException) { }
        Compare(game.Shooters(),JsonNode.Parse("{\"available\":false}"),"shooters visible during play",0);
        try { game.SetShooters("[]"); throw new Exception("Premature selection accepted"); } catch(Jint.Runtime.JavaScriptException) { }
        Compare(game.Snapshot(),initialMatch,"initial match state",0);
    }
    // Invalid or phase-inappropriate commands must not mutate a session, including under Jint.
    var invalidBefore=game.Snapshot();
    try { game.Command("unknown"); throw new Exception("Unknown bench command accepted"); } catch(Jint.Runtime.JavaScriptException) { }
    Compare(game.Snapshot(),invalidBefore,"invalid bench command changed state",0);
    bool checkedShootoutBench=false;
    for (int i = 0; i < pads.Count; i++)
    {
        if(pads[i]?["next"]?.GetValue<bool>()==true){
            var atBreak=game.Snapshot();
            if(game.Shooters()["available"]?.GetValue<bool>()!=true){
                try { game.SetShooters("[]"); throw new Exception("Selection accepted before shootout break"); } catch(Jint.Runtime.JavaScriptException) { }
            }
            foreach(string forbidden in new[]{"timeout","pull","forecheck","breakout"})
                try { game.Command(forbidden); throw new Exception("Bench command accepted at intermission"); } catch(Jint.Runtime.JavaScriptException) { }
            try{game.LastGoalReplay();throw new Exception("Live replay accepted at break");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveReport();throw new Exception("Live report accepted at break");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveGoalCount();throw new Exception("Live history accepted at break");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveGoalList();throw new Exception("Live goal list accepted at break");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveGoalReplay(0);throw new Exception("Live history clip accepted at break");}catch(Jint.Runtime.JavaScriptException){}
            Compare(game.Snapshot(),atBreak,"bench changed break state",0);
        }
        bool liveReportAction=pads[i]?["liveReport"]?.GetValue<bool>() == true;
        bool reportAction=pads[i]?["report"]?.GetValue<bool>() == true, shootersAction=pads[i]?["shooters"]?.GetValue<bool>()==true, setShootersAction=pads[i]?["setShooters"] is JsonArray;
        bool replayListAction=pads[i]?["goalReplays"]?.GetValue<bool>()==true, replayAction=pads[i]?["goalReplay"] is JsonValue, liveGoalAction=pads[i]?["lastGoalReplay"]?.GetValue<bool>()==true;
        bool historyListAction=pads[i]?["liveGoalList"]?.GetValue<bool>()==true, historyCountAction=pads[i]?["liveGoalCount"]?.GetValue<bool>()==true, historyClipAction=pads[i]?["liveGoalReplay"] is JsonValue;
        var beforeReport=liveReportAction||reportAction||shootersAction||setShootersAction||replayListAction||replayAction||liveGoalAction||historyListAction||historyCountAction||historyClipAction?game.Snapshot():null;
        if(shootersAction){
            var beforeSelection=game.Shooters();
            foreach(string invalid in new[]{"null","{}","[1]","[\"missing\"]","{"}){
                try{game.SetShooters(invalid);throw new Exception("Invalid shooter selection accepted");}catch(Jint.Runtime.JavaScriptException){}
            }
            Compare(game.Shooters(),beforeSelection,"invalid selection changed order",0);
        }
        var actual = pads[i]?["next"]?.GetValue<bool>() == true ? game.Next() : liveReportAction ? game.LiveReport() : reportAction ? game.Report() : replayListAction ? game.GoalReplays() : replayAction ? game.GoalReplay(pads[i]!["goalReplay"]!.GetValue<int>()) : liveGoalAction ? game.LastGoalReplay() : historyListAction ? game.LiveGoalList() : historyCountAction ? game.LiveGoalCount() : historyClipAction ? game.LiveGoalReplay(pads[i]!["liveGoalReplay"]!.GetValue<int>()) : shootersAction ? game.Shooters() : setShootersAction ? game.SetShooters(pads[i]!["setShooters"]!.ToJsonString()) : pads[i]?["command"] is JsonValue command ? game.Command(command.GetValue<string>()) : game.Tick(pads[i]!.ToJsonString()); steps++;
        if(liveReportAction||reportAction||shootersAction||setShootersAction||replayListAction||replayAction||liveGoalAction||historyListAction||historyCountAction||historyClipAction)Compare(game.Snapshot(),beforeReport,"read or selection changed rink",0);
        if(liveGoalAction)Compare(game.LastGoalReplay(),actual,"live goal replay not stable",0);
        if(historyCountAction){
            try{game.LiveGoalReplay(-1);throw new Exception("Negative live goal accepted");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveGoalReplay(actual["count"]!.GetValue<int>());throw new Exception("Out-of-range live goal accepted");}catch(Jint.Runtime.JavaScriptException){}
            Compare(game.LiveGoalCount(),actual,"live history count not stable",0);
        }
        if(historyListAction)Compare(game.LiveGoalList(),actual,"live goal list not stable",0);
        if(historyClipAction)Compare(game.LiveGoalReplay(pads[i]!["liveGoalReplay"]!.GetValue<int>()),actual,"live history clip not stable",0);
        if(replayListAction){
            try{game.GoalReplay(-1);throw new Exception("Negative replay index accepted");}catch(Jint.Runtime.JavaScriptException){}
            try{game.GoalReplay(actual["goals"]!.AsArray().Count);throw new Exception("Out-of-range replay index accepted");}catch(Jint.Runtime.JavaScriptException){}
            Compare(game.GoalReplays(),actual,"replay list not stable",0);
        }
        if(replayAction)Compare(game.GoalReplay(pads[i]!["goalReplay"]!.GetValue<int>()),actual,"replay not stable",0);
        if(reportAction)Compare(game.Report(),actual,"report not stable",0);
        if(liveReportAction)Compare(game.LiveReport(),actual,"live report not stable",0);
        if(i%600==0){var stable=game.Snapshot();for(int read=0;read<5;read++)Compare(game.Snapshot(),stable,"snapshot changed state",0);}
        if(!checkedShootoutBench&&actual["kind"]?.GetValue<string>()=="so"&&actual["phase"]?.GetValue<string>()=="playing"){
            var beforeSo=game.Snapshot();
            foreach(string forbidden in new[]{"change","pull","forecheck","breakout"})
                try { game.Command(forbidden); throw new Exception("Bench command accepted during shootout"); } catch(Jint.Runtime.JavaScriptException) { }
            try{game.LastGoalReplay();throw new Exception("Live goal replay accepted during shootout");}catch(Jint.Runtime.JavaScriptException){}
            // The live protocol is available during a shootout too; parity samples compare its series row.
            game.LiveReport();
            try{game.LiveGoalCount();throw new Exception("Live history accepted during shootout");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveGoalList();throw new Exception("Live goal list accepted during shootout");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveGoalReplay(0);throw new Exception("Live history clip accepted during shootout");}catch(Jint.Runtime.JavaScriptException){}
            Compare(game.Snapshot(),beforeSo,"bench changed shootout state",0);checkedShootoutBench=true;
        }
        if(liveReplay.Observe(actual)){
            if(liveReplay.Frames.Count<2||liveReplay.Attempt==null||liveReplay.Frames[0].Time>=liveReplay.Frames[^1].Time||liveReplay.Frames[^1].Time!=actual["tau"]!.GetValue<double>())throw new Exception("Real PlayRink recording missing frames");
            Compare(liveReplay.Frames[^1].Frame,actual["frame"],"recorded frame",0);liveRecordings++;
        }
        if (n < samples.Count && samples[n]!["step"]!.GetValue<int>() == i)
        {
            // V8Math makes Jint's arithmetic identical to Node's, so sampled frames must match exactly.
            try{Compare(actual, samples[n]!["expected"]!, "$", 0);exactFrames++;}
            catch(Exception e){throw new Exception($"Fixture mode={item["mode"]} seed={item["seed"]} step={i} action={pads[i]}: {e.Message}",e);}
            n++; checkedFrames++;
        }
    }
    if (n != samples.Count) throw new Exception("Missing sampled frames");
    var before = game.Snapshot();
    if(before["ended"]?.GetValue<bool>()==true){
        if(item["mode"]?.GetValue<string>()=="match"){
            Compare(game.Shooters(),JsonNode.Parse("{\"available\":false}"),"shooters visible after final",0);
            try { game.SetShooters("[]"); throw new Exception("Selection accepted after final"); } catch(Jint.Runtime.JavaScriptException) { }
        }
        foreach(string command in new[]{"timeout","pull","forecheck","breakout"})
            try { game.Command(command); throw new Exception("Bench command accepted after finish"); } catch(Jint.Runtime.JavaScriptException) { }
        if(item["mode"]?.GetValue<string>()=="match"){
            try{game.LastGoalReplay();throw new Exception("Live replay accepted after match finish");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveGoalCount();throw new Exception("Live history accepted after match finish");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveGoalList();throw new Exception("Live goal list accepted after match finish");}catch(Jint.Runtime.JavaScriptException){}
            try{game.LiveGoalReplay(0);throw new Exception("Live history clip accepted after match finish");}catch(Jint.Runtime.JavaScriptException){}
        }
        if(item["mode"]?.GetValue<string>()=="period"){var finalReplay=game.LastGoalReplay();Compare(game.LastGoalReplay(),finalReplay,"finished period replay not stable",0);var count=game.LiveGoalCount();Compare(game.LiveGoalCount(),count,"finished history not stable",0);var finalGoalList=game.LiveGoalList();Compare(game.LiveGoalList(),finalGoalList,"finished goal list not stable",0);}
        Compare(game.Snapshot(),before,"bench changed finished state",0);
    }
    try { game.Tick("{\"mx\":2,\"my\":0,\"sprint\":false,\"shoot\":false,\"deke\":false}"); throw new Exception("Invalid pad accepted"); }
    catch (Jint.Runtime.JavaScriptException) { }
    Compare(game.Snapshot(), before, "$", 0);
}
// A second independent PlayRink runs in Jint, not in Node, for a seed whose
// trajectories drift between JS runtimes. Compare ice/events and original
// goalClip directly, without relaxing the cross-runtime tolerances above.
JsonNode? referenceRequest=null;
foreach(var item in root["cases"]!.AsArray())if(item?["mode"]?.GetValue<string>()=="match"&&item["seed"]?.GetValue<int>()==200){referenceRequest=item["request"];break;}
if(referenceRequest==null)throw new Exception("Original rink fixture request missing");
var played=new InteractiveShootoutKernel(source,roster,referenceRequest.ToJsonString(),1,match:true);
var original=new Engine(options=>options.TimeoutInterval(TimeSpan.FromMinutes(2)));V8Math.Install(original);original.Execute(File.ReadAllText(args[1]));
original.SetValue("__meta",played.Metadata().ToJsonString());original.Execute("var __original = HockeyOriginal.make(__meta, 1);");
const string neutralPad="{\"mx\":0,\"my\":0,\"sprint\":false,\"shoot\":false,\"deke\":false,\"pass\":false,\"swap\":false,\"faceoff\":false}";
original.SetValue("__neutral",neutralPad);JsonObject current=played.Snapshot();int referenceSteps=0,firstGoalStep=-1;double earlyDuration=0;bool checkedLater=false;
if(played.LastGoalReplay()["goal"]!=null)throw new Exception("Live replay exposed before a goal");
while(current["phase"]?.GetValue<string>()=="playing"&&referenceSteps<40000){
    current=played.Tick(neutralPad);
    var expected=JsonNode.Parse(original.Evaluate("__original.tick(__neutral)").AsString())!.AsObject();
    if(referenceSteps%60==0||expected["events"]!.AsArray().Count>0||current["phase"]?.GetValue<string>()!="playing")
        foreach(string key in new[]{"frame","hud","score","events"})Compare(current[key],expected[key],"same-engine "+key,0);
    if(firstGoalStep<0&&expected["events"]!.AsArray().Any(e=>e?["type"]?.GetValue<string>()=="shot"&&e?["outcome"]?.GetValue<string>()=="goal"))firstGoalStep=referenceSteps;
    if(firstGoalStep>=0&&(referenceSteps==firstGoalStep||referenceSteps==firstGoalStep+270)){
        var beforeLive=played.Snapshot();var live=played.LastGoalReplay();var goal=live["goal"];
        var window=played.LiveGoalCount();if(window["count"]?.GetValue<int>()!=1||window["omitted"]?.GetValue<int>()!=0)throw new Exception("Live original history count wrong");
        Compare(played.LiveGoalReplay(0),live,"same-engine live history goal",0);
        if(goal?["available"]?.GetValue<bool>()!=true)throw new Exception("Live original goal missing");
        original.SetValue("__index",0);var direct=JsonNode.Parse(original.Evaluate("__original.clip(__index)").AsString());
        Compare(goal!["clip"],direct!["clip"],"same-engine live goal clip",0);
        Compare(played.LastGoalReplay(),live,"live replay changed between reads",0);Compare(played.Snapshot(),beforeLive,"live replay changed rink",0);
        double length=goal["clip"]!["duration"]!.GetValue<double>();
        if(referenceSteps==firstGoalStep){earlyDuration=length;if(goal["shortEnd"]?.GetValue<bool>()!=true)throw new Exception("Early replay not marked short");}
        else {if(length<=earlyDuration||goal["shortEnd"]?.GetValue<bool>()==true)throw new Exception("Early replay froze or failed to extend");checkedLater=true;}
    }
    referenceSteps++;
}
if(current["phase"]?.GetValue<string>()!="break"||!checkedLater)throw new Exception("Original rink fixture did not reach break or extend live replay");
try{played.LastGoalReplay();throw new Exception("Live replay accepted at intermission");}catch(Jint.Runtime.JavaScriptException){}
var goals=JsonNode.Parse(original.Evaluate("__original.goals()").AsString())!["goals"]!.AsArray();
var list=played.GoalReplays()["goals"]!.AsArray();if(goals.Count==0||goals.Count!=list.Count)throw new Exception("Original goal list missing");
var replayStable=played.Snapshot();
for(int i=0;i<goals.Count;i++){
    if(list[i]?["available"]?.GetValue<bool>()!=true)throw new Exception("Original recorded goal unavailable");
    original.SetValue("__index",i);var expected=JsonNode.Parse(original.Evaluate("__original.clip(__index)").AsString());
    Compare(played.GoalReplay(i),expected,"same-engine original goal clip",0);
    Compare(played.GoalReplay(i),expected,"same-engine repeated goal clip",0);
}
Compare(played.Snapshot(),replayStable,"same-engine clip read changed state",0);
Console.WriteLine($"Jint vs original rink: {referenceSteps} ticks, {goals.Count} direct goal clips.");
watch.Stop();
if(liveRecordings==0)throw new Exception("No real PlayRink attempt recorded");
string exactLine=$"Node/Jint bit-exact sampled frames on {Environment.OSVersion.Platform}: {exactFrames} of {checkedFrames}.";
Console.WriteLine(exactLine);if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true")Console.WriteLine("::notice title=Node/Jint bit-exact frames::"+exactLine.Replace("\n"," ").Replace("\r"," "));
Console.WriteLine($"Jint interactive: {steps} steps, {checkedFrames} frames; {watch.Elapsed.TotalSeconds:F2} s ({steps / watch.Elapsed.TotalSeconds:F1} steps/s, includes JSON and comparisons). Not a device benchmark.");
if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true") Console.WriteLine($"::notice title=Interactive bridge timing::{steps} steps in {watch.Elapsed.TotalSeconds:F2}s ({steps / watch.Elapsed.TotalSeconds:F1} steps/s); includes setup, JSON and comparisons; not Godot FPS or a device benchmark.");

}
catch(Exception e)
{
    Console.Error.WriteLine(e);
    if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true")
        Console.WriteLine("::error title=Interactive parity failed::"+e.ToString().Replace("%","%25").Replace("\r","%0D").Replace("\n","%0A"));
    Environment.ExitCode=1;
}

static void Compare(JsonNode? a, JsonNode? b, string path, double tolerance)
{
    if (a is null || b is null) { if (a is not null || b is not null) throw new Exception($"Null mismatch {path}"); return; }
    if (a is JsonObject ao && b is JsonObject bo)
    {
        if (ao.Count != bo.Count) throw new Exception($"Object size mismatch {path}");
        foreach (var (key, value) in ao) { if (!bo.ContainsKey(key)) throw new Exception($"Missing {path}.{key}"); Compare(value, bo[key], path+"."+key, tolerance); }
    }
    else if (a is JsonArray aa && b is JsonArray ba)
    {
        if (aa.Count != ba.Count) throw new Exception($"Array size mismatch {path}");
        for (int i=0; i<aa.Count; i++) Compare(aa[i],ba[i],path+"["+i+"]",tolerance);
    }
    else if (a is JsonValue && b is JsonValue)
    {
        using var da=JsonDocument.Parse(a.ToJsonString()); using var db=JsonDocument.Parse(b.ToJsonString());
        var va=da.RootElement; var vb=db.RootElement;
        if (va.ValueKind == JsonValueKind.Number && vb.ValueKind == JsonValueKind.Number)
        {
            double x=va.GetDouble(), y=vb.GetDouble();
            if (Math.Abs(x-y)>tolerance*Math.Max(1, Math.Max(Math.Abs(x),Math.Abs(y)))) throw new Exception($"Number mismatch {path}: {x} vs {y}");
        }
        else if (va.ToString()!=vb.ToString() || va.ValueKind!=vb.ValueKind) throw new Exception($"Value mismatch {path}: {va} vs {vb}");
    }
    else throw new Exception($"Type mismatch {path}");
}
