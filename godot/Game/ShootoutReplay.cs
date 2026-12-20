using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Illustrates an already revealed shootout attempt; the engine stores only the shooter,
/// goalie and outcome, not a path. No RNG, score, save data or inferred save/miss type is used.
/// </summary>
public static class ShootoutReplay
{
    private static string S(JsonElement e,string key)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    public static JsonObject? Create(JsonElement attempt,JsonElement players,string homeId,string awayId)
    {
        string type=S(attempt,"type"),team=S(attempt,"team"),shooter=S(attempt,"player");
        if(type is not ("so_goal" or "so_miss")||string.IsNullOrEmpty(homeId)||string.IsNullOrEmpty(awayId)||homeId==awayId||
            (team!=homeId&&team!=awayId)||string.IsNullOrEmpty(shooter)||players.ValueKind!=JsonValueKind.Object||!players.TryGetProperty(shooter,out _))return null;
        int side=team==homeId?0:1;bool goal=type=="so_goal";
        // Deterministic generic approach and shot. Mirror across centre for the other side.
        // The non-goal path stops short of the line; it does not claim a save or miss location.
        double X(double x)=>side==0?x:100-x;
        JsonObject Key(double t,double x,double y,double h=0)=>new(){["t"]=t,["x"]=X(x),["y"]=y,["h"]=h};
        var skater=new JsonObject{["id"]=shooter,["side"]=side,["keys"]=new JsonArray(Key(0,50,50),Key(.3,64,47),Key(.55,76,51),Key(.7,82,50),Key(1,88,52))};
        var tracks=new JsonArray(skater);string goalie=S(attempt,"goalie");
        if(goalie.Length>0&&goalie!=shooter&&players.TryGetProperty(goalie,out _))tracks.Add(new JsonObject{["id"]=goalie,["side"]=1-side,["goalie"]=true,["keys"]=new JsonArray(Key(0,90,50),Key(.55,90,50),Key(.72,90,49),Key(1,90,49))});
        var puck=new JsonArray(Key(0,50,50),Key(.3,64,47),Key(.55,76,51),Key(.7,82,50),Key(.78,goal?94:88.5,goal?51.5:49.5,.25),Key(1,goal?96:88.5,goal?51.5:49.5));
        return new JsonObject{["label"]=goal?"Буллит забит":"Буллит не забит",["duration"]=7.0,["release"]=.7,["goal"]=.78,["tracks"]=tracks,["puck"]=puck,["scorer"]=shooter,["attacking"]=side};
    }
}
