using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;

using var players=JsonDocument.Parse("""{"h1":{"name":"H"},"a1":{"name":"A"},"hg":{"name":"HG"},"ag":{"name":"AG"}}""");
var clips=0;
foreach(var (team,shooter,goalie) in new[]{("h","h1","ag"),("a","a1","hg")})
foreach(var type in new[]{"so_goal","so_miss"})
foreach(string text in new[]{"вратарь берёт бросок","мимо ворот","штанга!","неизвестный исход"})
{
    var obj=new JsonObject{["type"]=type,["team"]=team,["player"]=shooter,["goalie"]=goalie,["text"]=text,["round"]=1,["so"]=new JsonArray(1,0)};
    string before=obj.ToJsonString();using var attempt=JsonDocument.Parse(before);var clip=ShootoutReplay.Create(attempt.RootElement,players.RootElement,"h","a")??throw new Exception("Valid attempt rejected");
    if(!JsonNode.DeepEquals(clip,ShootoutReplay.Create(attempt.RootElement,players.RootElement,"h","a"))||before!=obj.ToJsonString())throw new Exception("Replay changed inputs or was not deterministic");
    var changed=obj.DeepClone().AsObject();changed["text"]="arbitrary different text";using var changedEvent=JsonDocument.Parse(changed.ToJsonString());if(!JsonNode.DeepEquals(clip,ShootoutReplay.Create(changedEvent.RootElement,players.RootElement,"h","a")))throw new Exception("Replay guessed miss type from text");
    using var parsed=JsonDocument.Parse(clip.ToJsonString());var c=parsed.RootElement;int side=team=="h"?0:1;
    if(c.GetProperty("attacking").GetInt32()!=side||c.GetProperty("scorer").GetString()!=shooter||c.GetProperty("duration").GetDouble()!=7)throw new Exception("Replay identity incorrect");
    var tracks=c.GetProperty("tracks");if(tracks.GetArrayLength()!=2||tracks[0].GetProperty("id").GetString()!=shooter||tracks[0].GetProperty("side").GetInt32()!=side||tracks[1].GetProperty("id").GetString()!=goalie||tracks[1].GetProperty("side").GetInt32()!=1-side||!tracks[1].GetProperty("goalie").GetBoolean())throw new Exception("Wrong shooter or goalie");
    foreach(var keys in tracks.EnumerateArray().Select(t=>t.GetProperty("keys")).Append(c.GetProperty("puck")))
    {
        var path=ReplayPaths.Read(keys);if(path.Count<2||path[0].T!=0||path[^1].T!=1||path.Any(k=>k.T<0||k.T>1||k.X<0||k.X>100||k.Y<0||k.Y>100))throw new Exception("Invalid trajectory");
        foreach(var time in new[]{0.0,.2,.5,.7,.78,1.0}){var p=ReplayPaths.Sample(path,time);if(!double.IsFinite(p.X)||p.X<0||p.X>100||p.Y<0||p.Y>100)throw new Exception("Invalid sampled position");}
    }
    var puck=ReplayPaths.Read(c.GetProperty("puck"));var atEnd=ReplayPaths.Sample(puck,1);double forward=side==0?atEnd.X:100-atEnd.X;
    if(type=="so_goal"?forward<=93.35:forward>=93.35)throw new Exception("Attempt outcome disagrees with puck trajectory");
    obj["goalie"]=null;using var missing=JsonDocument.Parse(obj.ToJsonString());var noGoalie=ShootoutReplay.Create(missing.RootElement,players.RootElement,"h","a")!;
    if(noGoalie["tracks"]!.AsArray().Count!=1)throw new Exception("A goalie was fabricated");
    obj["goalie"]="unknown";using var unknown=JsonDocument.Parse(obj.ToJsonString());if(ShootoutReplay.Create(unknown.RootElement,players.RootElement,"h","a")!["tracks"]!.AsArray().Count!=1)throw new Exception("Unknown goalie fabricated");
    clips++;
}
foreach(string json in new[]{"{}","{\"type\":\"goal\",\"team\":\"h\",\"player\":\"h1\"}","{\"type\":\"so_goal\",\"team\":\"bad\",\"player\":\"h1\"}","{\"type\":\"so_goal\",\"team\":\"h\",\"player\":\"missing\"}"})
{
    using var invalid=JsonDocument.Parse(json);if(ShootoutReplay.Create(invalid.RootElement,players.RootElement,"h","a")!=null)throw new Exception("Invalid attempt accepted");
}
using(var valid=JsonDocument.Parse("""{"type":"so_goal","team":"h","player":"h1"}"""))if(ShootoutReplay.Create(valid.RootElement,players.RootElement,"h","h")!=null)throw new Exception("Ambiguous teams accepted");
Console.WriteLine($"Shootout reconstructions: {clips} identity, outcome, path, immutability and missing-data cases passed.");
