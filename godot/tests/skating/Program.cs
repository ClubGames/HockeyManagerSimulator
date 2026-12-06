using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HockeyManagerSimulator.Game;

if (args.Length != 1) throw new ArgumentException("Expected reference JSON path");
using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
var root = doc.RootElement;
int steeringCount = 0;
foreach (var v in root.GetProperty("steer").EnumerateArray()) {
    var o = v.GetProperty("o");
    var options = new Skating.Options(o.GetProperty("acc").GetDouble(), Num(o,"brake"), Num(o,"grip"), Bool(o,"plain"), Num(o,"scrub"), Num(o,"burst"));
    double vx=Get(v,"vx"), vy=Get(v,"vy"), wx=Get(v,"wx"), wy=Get(v,"wy"), dt=Get(v,"dt");
    var result=Skating.Steer(vx,vy,wx,wy,dt,options);
    var e=v.GetProperty("result");
    Near(Get(e,"dvx"),result.Dvx,$"steer {steeringCount}.dvx");
    Near(Get(e,"dvy"),result.Dvy,$"steer {steeringCount}.dvy");
    Equal(e.GetProperty("stop").GetBoolean(),result.Stop,$"steer {steeringCount}.stop");
    var co=Skating.Coast(vx,vy,dt); var ce=v.GetProperty("coast");
    Near(Get(ce,"dvx"),co.Dvx,$"coast {steeringCount}.dvx"); Near(Get(ce,"dvy"),co.Dvy,$"coast {steeringCount}.dvy");
    steeringCount++;
}
int styles=0;
foreach (var v in root.GetProperty("styles").EnumerateArray()) {
    var jp=v.GetProperty("p"); PlayStyle.Player? player=null;
    if(jp.ValueKind!=JsonValueKind.Null) {
        var skills=new Dictionary<string,double?>();
        foreach(var s in jp.GetProperty("skills").EnumerateObject()) skills[s.Name]=s.Value.ValueKind==JsonValueKind.Null?null:s.Value.GetDouble();
        player=new PlayStyle.Player(jp.GetProperty("position").GetString()!,skills,Num(jp,"height"),Num(jp,"weight"),Num(jp,"overall"));
    }
    Equal(v.GetProperty("archetype").GetString(),PlayStyle.Archetype(player),$"archetype {styles}");
    Near(Get(v,"star"),PlayStyle.Star(player),$"star {styles}");
    var actual=SkateGait.StyleOf(v.GetProperty("id").GetString()!,player); var e=v.GetProperty("style");
    Near(Get(e,"wide"),actual.Wide,"wide"); Near(Get(e,"low"),actual.Low,"low"); Near(Get(e,"swing"),actual.Swing,"swing");
    Equal(e.GetProperty("stopSide").GetInt32(),actual.StopSide,"stop side"); Near(Get(e,"carry"),actual.Carry,"carry");
    Near(Get(e,"blade"),actual.Blade,"blade"); Near(Get(e,"lean"),actual.Lean,"lean");
    Equal(e.GetProperty("arch").GetString(),actual.Archetype,"style archetype"); Near(Get(e,"star"),actual.Star,"style star");
    styles++;
}
int frameCount=0;
foreach (var sequence in root.GetProperty("sequences").EnumerateArray()) {
    var state=SkateGait.New(); state.StopSide=sequence.GetProperty("side").GetInt32();
    foreach(var frame in sequence.GetProperty("frames").EnumerateArray()) {
        var m=frame.GetProperty("m");
        var motion=new SkateGait.Motion(Get(m,"speed"),Get(m,"prevSpeed"),Get(m,"fwd"),Get(m,"lat"),Get(m,"turn"),Bool(m,"carrier"),Bool(m,"busy"));
        SkateGait.Step(state,motion,Get(frame,"dt")); var e=frame.GetProperty("expected");
        Near(Get(e,"burst"),state.Burst,"burst"); Near(Get(e,"stop"),state.Stop,"stop"); Equal(e.GetProperty("stopSide").GetInt32(),state.StopSide,"stopSide");
        Near(Get(e,"back"),state.Back,"back"); Near(Get(e,"shuffle"),state.Shuffle,"shuffle"); Near(Get(e,"cross"),state.Cross,"cross");
        Near(Get(e,"oneHand"),state.OneHand,"oneHand"); Near(Get(e,"acc"),state.Acc,"acc"); Near(Get(e,"hold"),state.Hold,"hold");
        Near(Get(frame,"stride"),SkateGait.StrideRate(state),"stride"); frameCount++;
    }
}
Console.WriteLine($"Skating parity: {steeringCount} steering cases, {styles} styles, {frameCount} animation frames passed.");
static double Get(JsonElement e,string name)=>e.GetProperty(name).GetDouble();
static double? Num(JsonElement e,string name)=>e.TryGetProperty(name,out var v) && v.ValueKind!=JsonValueKind.Null?v.GetDouble():null;
static bool Bool(JsonElement e,string name)=>e.TryGetProperty(name,out var v) && v.GetBoolean();
static void Near(double expected,double actual,string label) {if(double.IsNaN(actual)||Math.Abs(expected-actual)>1e-9)throw new Exception($"{label}: expected {expected:R}, got {actual:R}");}
static void Equal<T>(T expected,T actual,string label) {if(!Equals(expected,actual))throw new Exception($"{label}: expected {expected}, got {actual}");}
