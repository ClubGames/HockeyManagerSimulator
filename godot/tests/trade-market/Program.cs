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
