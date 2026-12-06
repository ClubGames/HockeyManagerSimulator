using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace HockeyManagerSimulator.Game;

/// <summary>Coach and team-management normalization from coaching.ts.</summary>
public static class CoachingManagement
{
    public sealed class Resources
    {
        internal readonly JsonObject Data;
        public Resources(JsonObject data){Data=(JsonObject)data.DeepClone();}
    }
    private static readonly HashSet<string> Focus=new(){"balanced","attack","defense","special","chemistry","skills","recovery"};
    private static readonly Dictionary<string,string> Aliases=new(){["motivation"]="motivator",["мотиватор"]="motivator",["mentor"]="development",["наставник"]="development",["развитие"]="development",["offense"]="attack",["offensive"]="attack",["атакующий"]="attack",["defensive"]="defense",["оборонительный"]="defense",["system"]="balanced",["системный"]="balanced"};
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k] is JsonValue v&&v.TryGetValue<string>(out var s)?s:null;
    private static bool? Bool(JsonObject o,string k)=>o[k] is JsonValue v&&v.TryGetValue<bool>(out var b)?b:null;
    private static bool Truthy(JsonNode? n)
    {
        if(n==null)return false;if(n is JsonObject or JsonArray)return true;
        if(n is JsonValue v){if(v.TryGetValue<bool>(out bool b))return b;if(v.TryGetValue<string>(out string? text))return !string.IsNullOrEmpty(text);if(Number(n) is double d)return d!=0&&!double.IsNaN(d);}return false;
    }
    private static double? Number(JsonNode? n){if(n is not JsonValue v)return null;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;return null;}
    private static double Finite(JsonNode? n,double fallback,double lo,double hi){double? d=Number(n);return d.HasValue&&double.IsFinite(d.Value)?Math.Clamp(d.Value,lo,hi):fallback;}
    private static string Limit(string s,int length)=>s.Length>length?s[..length]:s;
    private static string Norm(string? s)=>Regex.Replace((s??"").Trim().ToLowerInvariant().Replace('ё','е'),@"\s+"," ");
    private static string StaffKey(JsonObject team,Resources res)
    {
        var data=res.Data;var aliases=O(data["aliases"]);var known=A(data["palettes"]).Select(x=>x!.GetValue<string>()).ToHashSet();
        string? Alias(string key)=>S(aliases,key);string id=Norm(S(team,"id")),name=Norm(S(team,"name")),shortName=Norm(S(team,"short"));
        return (known.Contains(id)?id:Alias(id))??Alias(name)??(known.Contains(shortName)?shortName:Alias(shortName))??S(team,"id")!;
    }
    private static JsonArray DefaultStaff(string key,Resources res)
    {
        var staff=O(res.Data["staff"]);if(staff[key] is JsonArray found)return (JsonArray)found.DeepClone();var profiles=O(res.Data["profiles"]);var result=new JsonArray();
        foreach(var (role,profile) in new[]{("head","balanced"),("assistant","defense")})
        {
            var p=O(profiles[profile]);var c=new JsonObject{["id"]=key+"-"+role,["name"]=role=="head"?"Клубный тренер":"Клубный ассистент",["role"]=role,["profile"]=profile};foreach(var entry in p)c[entry.Key]=entry.Value?.DeepClone();c["salary"]=role=="head"?18_000_000:8_000_000;c["fictional"]=true;result.Add(c);
        }
        return result;
    }
    public static JsonObject NormalizeCoach(JsonNode? raw,JsonObject fallback,Resources res)
    {
        if(raw is not JsonObject && raw is not JsonArray)return (JsonObject)fallback.DeepClone();var r=raw as JsonObject??new JsonObject();var profiles=O(res.Data["profiles"]);string fallbackProfile=S(fallback,"profile")!,p=S(r,"profile")??fallbackProfile;
        if(profiles[p] is not JsonObject){string norm=p.Trim().ToLowerInvariant();p=Aliases.TryGetValue(norm,out var alias)?alias:fallbackProfile;}
        var c=(JsonObject)fallback.DeepClone();foreach(var kv in O(profiles[p]))c[kv.Key]=kv.Value?.DeepClone();c["profile"]=p;
        foreach(string key in new[]{"source","snapshot","acting","actingFromAssistant","label"})c.Remove(key);
        string? id=S(r,"id"),name=S(r,"name");c["id"]=string.IsNullOrWhiteSpace(id)?S(fallback,"id"):Limit(id.Trim(),120);c["name"]=string.IsNullOrWhiteSpace(name)?S(fallback,"name"):Limit(name.Trim(),100);
        foreach(string key in new[]{"attack","defense","special","development","motivation"})c[key]=Finite(r[key],Number(c[key])??0,40,95);
        c["salary"]=Finite(r["salary"],Number(fallback["salary"])??0,0,100_000_000);c["fictional"]=Bool(r,"fictional")??!Truthy(r["source"]);
        string? source=S(r,"source"),snapshot=S(r,"snapshot"),label=S(r,"label"),face=S(r,"face");
        if(source!=null&&source.StartsWith("https://",StringComparison.Ordinal))c["source"]=Limit(source,800);
        if(snapshot!=null)c["snapshot"]=Limit(snapshot,40);if(!string.IsNullOrWhiteSpace(label))c["label"]=Limit(label.Trim(),30);
        c.Remove("face");if(face!=null&&face.Length<2000&&Regex.IsMatch(face.Trim(),@"^(https?://|data:image/|\.{0,2}/)",RegexOptions.IgnoreCase))c["face"]=face.Trim();
        c.Remove("contract");if(r["contract"] is JsonObject contract&&Number(contract["years"]) is double years&&double.IsFinite(years))
        {
            var result=new JsonObject{["years"]=Math.Clamp(Math.Floor(years+.5),0,5)};
            if(contract["bonuses"]!=null){using var doc=JsonDocument.Parse(contract["bonuses"]!.ToJsonString());var bonuses=ContractBonuses.Sanitize(doc.RootElement);if(bonuses.Length>0){var arr=new JsonArray();foreach(var b in bonuses)arr.Add(new JsonObject{["kind"]=b.Kind,["target"]=b.Target,["amount"]=b.Amount});result["bonuses"]=arr;}}
            if(Number(contract["signingBonus"]) is double signing&&signing>0)result["signingBonus"]=Math.Min(signing,1e9);if(Bool(contract,"guarantee")==true)result["guarantee"]=true;c["contract"]=result;
        }
        if(Bool(r,"acting") is bool acting)c["acting"]=acting&&S(c,"role")=="head";
        if(Bool(r,"actingFromAssistant") is bool from)c["actingFromAssistant"]=from&&(Bool(c,"acting")??false);return c;
    }
    public static JsonObject Ensure(JsonObject team,Resources res)
    {
        var defaults=DefaultStaff(StaffKey(team,res),res);var saved=team["coaches"] as JsonArray;var old=team["management"] as JsonObject;var output=new JsonArray();
        foreach(var entry in defaults)
        {
            var fallback=O(entry);JsonObject? raw=saved?.OfType<JsonObject>().FirstOrDefault(x=>S(x,"role")==S(fallback,"role"));
            if(raw==null&&Number(old?["staffVersion"])==2)continue;output.Add(NormalizeCoach(raw,fallback,res));
        }
        team["coaches"]=output;var focus=old==null?null:S(old,"focus");var cooldown=old?["staffCooldown"] as JsonObject;
        var m=new JsonObject{["staffVersion"]=2,["focus"]=focus!=null&&Focus.Contains(focus)?focus:"balanced",["focusDays"]=Finite(old?["focusDays"],0,0,30),["load"]=Finite(old?["load"],20,0,100),
            ["cohesion"]=Finite(old?["cohesion"],65,0,100),["trust"]=Finite(old?["trust"],65,0,100),["familiarity"]=Finite(old?["familiarity"],100,0,100),["meetingCooldown"]=Finite(old?["meetingCooldown"],0,0,14),
            ["staffCooldown"]=new JsonObject{["head"]=Finite(cooldown?["head"],0,0,30),["assistant"]=Finite(cooldown?["assistant"],0,0,30)},["disciplineDays"]=Finite(old?["disciplineDays"],0,0,7)};
        if(old!=null&&S(old,"lastAction") is string action)m["lastAction"]=Limit(action,300);team["management"]=m;return m;
    }
}
