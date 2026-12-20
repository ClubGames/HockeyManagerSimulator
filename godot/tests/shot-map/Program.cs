using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using HockeyManagerSimulator.Game;
if(args.Length!=1)throw new ArgumentException("Expected fixture");using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0,heatCount=0;
foreach(var item in doc.RootElement.EnumerateArray())
{
 var parsed=ShotMapData.Read(item.GetProperty("shots"));if(parsed.Invalid!=item.GetProperty("invalid").GetInt32())throw new Exception("Invalid point count");
 int team=item.GetProperty("team").GetInt32(),period=item.GetProperty("period").GetInt32();bool danger=item.GetProperty("danger").GetBoolean();
 var actual=ShotMapData.Filter(parsed.Shots,team,period,danger);if(!actual.Select(s=>s.Index).SequenceEqual(item.GetProperty("ids").EnumerateArray().Select(v=>v.GetInt32())))throw new Exception("Filter mismatch case "+count);
 if(item.TryGetProperty("strength",out var strength))
 {
  var filtered=ShotMapData.Filter(parsed.Shots,team,period,danger,strength.GetString()??"");
  if(!filtered.Select(s=>s.Index).SequenceEqual(item.GetProperty("strengthIds").EnumerateArray().Select(v=>v.GetInt32())))throw new Exception("Situation filter mismatch case "+count);
  foreach(var shot in parsed.Shots){var raw=item.GetProperty("shots")[shot.Index];string expected=raw.TryGetProperty("strength",out var rawStrength)&&rawStrength.ValueKind==JsonValueKind.String?rawStrength.GetString()??"":"";if(expected is not ("EV" or "4v4" or "PP" or "SH" or "EN" or "SO"))expected="";if(shot.Strength!=expected)throw new Exception("Shot strength was not preserved");}
 }
 var total=ShotMapData.Sum(parsed.Shots,period);var refTotal=item.GetProperty("totals");
 void D(double value,string k){if(Math.Abs(value-refTotal.GetProperty(k).GetDouble())>1e-10)throw new Exception("Total "+k+" case "+count);}
 D(total.HomeXg,"hxg");D(total.AwayXg,"axg");D(total.HomeDanger,"hd");D(total.AwayDanger,"ad");D(total.HomeShots,"hs");D(total.AwayShots,"as");
 foreach(var (arr,key) in new[]{(total.SlotCrease,"slotCrease"),(total.Circles,"circles"),(total.Point,"point")})if(!arr.SequenceEqual(refTotal.GetProperty("zones").GetProperty(key).EnumerateArray().Select(x=>x.GetInt32())))throw new Exception("Zone mismatch");
 for(int i=0;i<actual.Count;i++)if(Math.Abs(ShotMapData.Radius(actual[i].Xg)-item.GetProperty("radii")[i].GetDouble())>1e-10)throw new Exception("Radius mismatch");
 if(item.TryGetProperty("heat",out var expectedHeat))
 {
  var cells=ShotMapData.Heat(actual);if(cells.Count!=expectedHeat.GetArrayLength())throw new Exception($"Heat cell count mismatch at {count}: {cells.Count} != {expectedHeat.GetArrayLength()}");
  for(int i=0;i<cells.Count;i++) {var c=cells[i];var e=expectedHeat[i];if(c.Column*6.25!=e.GetProperty("x").GetDouble()||c.Row*6.25!=e.GetProperty("y").GetDouble()||c.Fill!=e.GetProperty("fill").GetString()||Math.Abs(c.Opacity-e.GetProperty("opacity").GetDouble())>1e-10||e.GetProperty("w").GetDouble()!=6.65||e.GetProperty("h").GetDouble()!=6.65)throw new Exception($"Heat cell mismatch at {count}:{i}");}heatCount++;
 }
 count++;
}
Console.WriteLine($"Shot map: {count} filter, period totals and marker radius cases passed; {heatCount} Gaussian heat grids matched.");
