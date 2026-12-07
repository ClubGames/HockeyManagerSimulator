using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0;
foreach(var item in doc.RootElement.EnumerateArray())
{
 var result=CareerTradeMarket.Suggestions(item.GetProperty("state"));
 var actual=JsonSerializer.SerializeToNode(result.Select(r=>new {id=r.Id,team=r.Team,name=r.Name,position=r.Position,age=r.Age,salary=r.Salary,rating=new{value=r.Rating.Value,err=r.Rating.Error,exact=r.Rating.Exact,knowledge=r.Rating.Knowledge}}));
 var expected=JsonNode.Parse(item.GetProperty("expected").GetRawText());
 if(!JsonNode.DeepEquals(actual,expected))throw new Exception($"Trade market case {count}: {actual} expected {expected}");count++;
}
Console.WriteLine($"Scouted trade market: {count} original projection cases passed.");

var offer=JsonNode.Parse("""{"partner":"away","give":["a"],"get":["b"]}""")!.AsObject();
var unchanged=JsonNode.Parse("""{"userTeamId":"home","players":{"a":{"teamId":"home"},"b":{"teamId":"away"}}}""")!.AsObject();
var moved=JsonNode.Parse("""{"userTeamId":"home","players":{"a":{"teamId":"away"},"b":{"teamId":"home"}}}""")!.AsObject();
if(CareerTradeDraft.WasExecuted(unchanged,offer)||!CareerTradeDraft.WasExecuted(moved,offer))throw new Exception("Trade draft acceptance detection failed");
var partial=JsonNode.Parse(moved.ToJsonString())!.AsObject();partial["players"]!["b"]!["teamId"]="away";if(CareerTradeDraft.WasExecuted(partial,offer))throw new Exception("Partial trade considered complete");
offer["give"]=new JsonArray();offer["get"]=new JsonArray();if(CareerTradeDraft.WasExecuted(moved,offer))throw new Exception("Empty trade considered complete");
Console.WriteLine("Trade draft completion checks passed.");
