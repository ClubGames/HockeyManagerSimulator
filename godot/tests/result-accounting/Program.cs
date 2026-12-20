using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var cases=JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray();var options=new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.CamelCase};int count=0;
foreach(var c in cases)
{
    var state=c!["state"]!.AsObject();var game=c["game"]!.AsObject();var result=c["result"]!.AsObject();
    var notices=ResultAccounting.Apply(state,game,result,c["farEast"]!.GetValue<bool>(),c["derbyMult"]!.GetValue<double>());
    var got=new JsonObject{["state"]=state.DeepClone(),["game"]=game.DeepClone(),["notices"]=JsonSerializer.SerializeToNode(notices,options)};
    if(!JsonNode.DeepEquals(got,c["expected"]))throw new Exception($"result accounting case {count}:\n{got}\nvs\n{c["expected"]}");count++;
}
Console.WriteLine($"Integrated match accounting parity: {count} original-source scenarios passed.");
