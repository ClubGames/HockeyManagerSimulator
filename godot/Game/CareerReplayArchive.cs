using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Optional Godot-only, bounded presentation data. Never changes the score, simulation or RNG.</summary>
public static class CareerReplayArchive
{
    public const int MaxGames=12,MaxGoals=30,MaxShootoutAttempts=30,MaxRinkGames=4;
    private static string S(JsonNode? n)=>n is JsonValue v&&v.TryGetValue<string>(out var s)?s:"";
    private static bool Id(JsonNode? node,long wanted)=>node is JsonValue v&&((v.TryGetValue<long>(out long l)&&l==wanted)||(v.TryGetValue<int>(out int i)&&i==wanted));
    private static IEnumerable<JsonObject> Games(JsonObject state)
    {
        if(state["schedule"] is not JsonArray schedule)yield break;
        foreach(var day in schedule)if(day is JsonArray games)foreach(var game in games)if(game is JsonObject o)yield return o;
    }
    private static void AttachShootout(JsonObject before,JsonObject source,JsonObject target)
    {
        // Shootout reconstruction is independent of the JS goal-replay bundle. For a very
        // long series keep the first 29 and last valid attempt, preserving the decider.
        try
        {
            if(source["result"]?["events"] is not JsonArray events)return;
            using var players=JsonDocument.Parse(before["players"]?.ToJsonString()??"null");var clips=new JsonArray();string home=S(source["home"]),away=S(source["away"]);
            foreach(var node in events)
            {
                if(node is not JsonObject attempt||S(attempt["type"]) is not ("so_goal" or "so_miss"))continue;
                try{using var e=JsonDocument.Parse(attempt.ToJsonString());var clip=ShootoutReplay.Create(e.RootElement,players.RootElement,home,away);if(clip!=null){var entry=new JsonObject{["event"]=attempt.DeepClone(),["clip"]=clip};if(clips.Count<MaxShootoutAttempts)clips.Add(entry);else clips[MaxShootoutAttempts-1]=entry;}}catch(Exception){/* skip malformed attempt */}
            }
            if(clips.Count>0)target["godotShootoutReplays"]=clips;
        }
        catch(Exception){/* do not discard a valid match */}
    }
    private static void Prune(JsonObject snapshot,string user)
    {
        var archived=Games(snapshot).Where(g=>(S(g["home"])==user||S(g["away"])==user)&&(g["godotGoalReplays"] is JsonArray||g["godotShootoutReplays"] is JsonArray)).ToList();
        foreach(var old in archived.Take(Math.Max(0,archived.Count-MaxGames))){old.Remove("godotGoalReplays");old.Remove("godotShootoutReplays");}
        // Recordings of matches played on the ice are much larger than reconstructions: keep the newest few.
        var recorded=Games(snapshot).Where(g=>(S(g["home"])==user||S(g["away"])==user)&&S(g["godotGoalReplaySource"])=="rink").ToList();
        foreach(var old in recorded.Take(Math.Max(0,recorded.Count-MaxRinkGames))){old.Remove("godotGoalReplays");old.Remove("godotGoalReplaySource");}
    }
    /// <summary>
    /// A match the manager played on the ice: the actual PlayRink recordings (already thinned by
    /// career-play.js) in goal-event order instead of reconstructions. A count mismatch or a
    /// malformed clip only drops the recordings; the result is never affected.
    /// </summary>
    public static void AttachPlayed(JsonObject before,JsonObject raw,JsonObject snapshot,long gameId,JsonArray? clips)
    {
        string user=S(before["userTeamId"]);JsonObject? target=null,source=null;
        foreach(var g in Games(snapshot))if(Id(g["id"],gameId)){target=g;break;}
        foreach(var g in Games(raw))if(Id(g["id"],gameId)){source=g;break;}
        if(target!=null&&source!=null&&(S(source["home"])==user||S(source["away"])==user)&&source["result"]?["events"] is JsonArray events)
        {
            try
            {
                var goals=events.OfType<JsonObject>().Where(e=>S(e["type"])=="goal").ToList();var list=new JsonArray();
                if(clips!=null&&clips.Count==goals.Count)
                    for(int i=0;i<goals.Count&&list.Count<MaxGoals;i++)
                    {
                        if(clips[i] is not JsonObject clip)continue;
                        using(var check=JsonDocument.Parse(clip.ToJsonString())){var c=check.RootElement;if(c.GetProperty("tracks").GetArrayLength()>32)continue;foreach(var t in c.GetProperty("tracks").EnumerateArray())ReplayPaths.Read(t.GetProperty("keys"));ReplayPaths.Read(c.GetProperty("puck"));}
                        list.Add(new JsonObject{["event"]=goals[i].DeepClone(),["clip"]=clip.DeepClone()});
                    }
                if(list.Count>0){target["godotGoalReplays"]=list;target["godotGoalReplaySource"]="rink";}
            }
            catch(Exception){target.Remove("godotGoalReplays");target.Remove("godotGoalReplaySource");}
            AttachShootout(before,source,target);
        }
        Prune(snapshot,user);
    }
    /// <summary>Attach clips from the still-unsnapshotted user result, then prune oldest archives. On reconstruction failure the match remains valid. An already-built kernel may be reused across games.</summary>
    public static void Attach(JsonObject before,JsonObject raw,JsonObject snapshot,long gameId,string script,CareerReplayKernel? kernel=null)
    {
        string user=S(before["userTeamId"]);JsonObject? target=null,source=null;
        foreach(var g in Games(snapshot))if(Id(g["id"],gameId)){target=g;break;}
        foreach(var g in Games(raw))if(Id(g["id"],gameId)){source=g;break;}
        if(target!=null&&source!=null&&(S(source["home"])==user||S(source["away"])==user)&&source["result"]?["events"] is JsonArray events&&!string.IsNullOrWhiteSpace(script))
        {
            // Isolated presentation failures cannot roll back an otherwise valid played match.
            try
            {
                var replay=kernel ?? new CareerReplayKernel(script);var clips=new JsonArray();string input=before.ToJsonString(),home=S(source["home"]),away=S(source["away"]);
                foreach(var node in events)
                {
                    if(clips.Count>=MaxGoals)break;if(node is not JsonObject goal||S(goal["type"])!="goal")continue;
                    try {var clip=replay.Build(input,goal.ToJsonString(),home,away);if(clip!=null)clips.Add(new JsonObject{["event"]=goal.DeepClone(),["clip"]=clip});}catch(Exception){/* skip malformed or unavailable event */}
                }
                if(clips.Count>0)target["godotGoalReplays"]=clips;
            }
            catch(Exception){/* presentation is optional and must not discard the match */}
            AttachShootout(before,source,target);
        }
        Prune(snapshot,user);
    }
}
