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
// States may also be built in C#, not just parsed from JSON: int-valued JsonValues must work too.
var direct = new JsonObject {
    ["day"] = 1, ["userTeamId"] = "a", ["schedule"] = new JsonArray { new JsonArray() },
    ["teams"] = new JsonObject { ["a"] = new JsonObject { ["facilities"] = new JsonObject { ["medical"] = 2 } } },
    ["players"] = new JsonObject { ["g"] = new JsonObject { ["id"] = "g", ["name"] = "G", ["teamId"] = "a", ["position"] = "G", ["fatigue"] = 20, ["injury"] = new JsonObject { ["days"] = 2, ["daySustained"] = 0 } } }
};
HealthRecovery.Apply(direct, 1);
if (direct["players"]!["g"]!["fatigue"]!.GetValue<double>() != 8 || direct["players"]!["g"]!["injury"]!["days"]!.GetValue<int>() != 2) throw new Exception("C#-constructed numeric values failed");
Console.WriteLine($"Post-day health recovery parity: {count} real-source scenarios and constructed state passed.");
