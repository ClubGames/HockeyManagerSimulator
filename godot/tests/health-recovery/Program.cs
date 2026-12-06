using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var cases=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();int count=0;
var options=new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
foreach(var c in cases)
{
    var state=c!["state"]!.AsObject();int step=HealthRecovery.CalendarStep(state["day"]!.GetValue<int>(),c["regularDays"]!.GetValue<int>());
    if(step!=c["step"]!.GetValue<int>())throw new Exception($"calendar step mismatch {count}");
    var notices=HealthRecovery.Apply(state,step);
    var actual=new JsonObject { ["players"]=state["players"]!.DeepClone(),["notices"]=JsonSerializer.SerializeToNode(notices,options) };
    if(!JsonNode.DeepEquals(actual,c["expected"]))throw new Exception($"health recovery mismatch {count}: {actual} vs {c["expected"]}");count++;
}
Console.WriteLine($"Post-day health recovery parity: {count} real-source scenarios passed.");
