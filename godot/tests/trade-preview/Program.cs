using System;
using System.IO;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var cases=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();var engine=new CareerTradePreview(File.ReadAllText("godot/assets/runtime/trade-preview.js"));
foreach(var c in cases){var state=c!["state"]!.ToJsonString();var offer=c["offer"]!.ToJsonString();var result=engine.Evaluate(state,offer);if(!JsonNode.DeepEquals(result,c["expected"]))throw new Exception("Trade preview mismatch: "+result+" expected "+c["expected"]);var details=engine.Details(state,offer);if(!JsonNode.DeepEquals(details,c["expectedDetails"]))throw new Exception("Trade details mismatch: "+details+" expected "+c["expectedDetails"]);}
Console.WriteLine($"Trade preview C#/Jint parity: {cases.Count} offers passed.");
