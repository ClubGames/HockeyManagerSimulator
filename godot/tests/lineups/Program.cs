using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var options=new JsonSerializerOptions { PropertyNamingPolicy=JsonNamingPolicy.CamelCase,PropertyNameCaseInsensitive=true };
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0;
foreach(var c in doc.RootElement.EnumerateArray())
{
    string action=c.GetProperty("action").GetString()!;
    if(action=="nationality")
    {
        var team=c.GetProperty("team");string? id=team.GetProperty("id").GetString(),city=team.GetProperty("city").GetString(),name=team.GetProperty("name").GetString();
        var result=new {leg=NationalityRules.IsLegionnaire(c.GetProperty("country").GetString()),limit=NationalityRules.TeamForeignLimit(id,city,name,c.GetProperty("leagueLimit").GetInt32())};
        var got=JsonSerializer.SerializeToNode(result,options);var expected=JsonNode.Parse(c.GetProperty("expected").GetRawText());if(!JsonNode.DeepEquals(got,expected))throw new Exception($"nationality case {count}: {got} vs {expected}");count++;continue;
    }
    var ps=new Dictionary<string,Lineups.Player>();
    foreach(var entry in c.GetProperty("players").EnumerateObject())
    {
        var p=entry.Value;string str(string key,string fallback="")=>p.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??fallback:fallback;
        int num(string key,int fallback=0)=>p.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetInt32():fallback;
        bool flag(string key)=>p.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.True;
        var skills=new Dictionary<string,double?>();if(p.TryGetProperty("skills",out var sk)&&sk.ValueKind==JsonValueKind.Object)foreach(var skill in sk.EnumerateObject())skills[skill.Name]=skill.Value.ValueKind==JsonValueKind.Number?skill.Value.GetDouble():null;
        bool injured=p.TryGetProperty("injury",out var inj)&&inj.ValueKind==JsonValueKind.Object;
        int? days=injured&&inj.TryGetProperty("days",out var day)&&day.ValueKind==JsonValueKind.Number?day.GetInt32():null;
        ps[entry.Name]=new Lineups.Player(str("id"),str("position"),num("overall"),num("age"),str("country"),skills,injured,days,flag("inLtir"),flag("playingThroughInjury"),flag("inVhl"),num("fatigue"));
    }
    var ids=c.GetProperty("ids").EnumerateArray().Select(x=>x.GetString()!).ToArray();var opts=c.GetProperty("options");
    int? limit=opts.TryGetProperty("foreignLimit",out var lim)&&lim.ValueKind==JsonValueKind.Number?lim.GetInt32():null;
    var excluded=opts.GetProperty("excluded").EnumerateArray().Select(x=>x.GetString()!).ToHashSet();
    var constraints=new Lineups.Constraints(limit,excluded,opts.GetProperty("phase").GetString());
    var input=JsonSerializer.Deserialize<Lineups.Lineup>(c.GetProperty("lineup").GetRawText(),options)!;
    Lineups.Lineup resultLine;
    if(action=="edit")
    {
        string operation=c.GetProperty("operation").GetString()!;
        if(operation=="dedupe")
        {
            var prev=c.GetProperty("prev");var previous=prev.ValueKind==JsonValueKind.Null?null:JsonSerializer.Deserialize<Lineups.Lineup>(prev.GetRawText(),options);
            LineupEditing.Dedupe(input,previous);
        }
        else if(operation=="assign") LineupEditing.AssignSpecial(input,c.GetProperty("unit").GetString()!,c.GetProperty("index").GetInt32(),c.GetProperty("player").ValueKind==JsonValueKind.Null?null:c.GetProperty("player").GetString());
        else if(operation=="autoSpecial")LineupEditing.AutoSpecialTeams(input,ps,c.GetProperty("kind").ValueKind==JsonValueKind.Null?null:c.GetProperty("kind").GetString());
        var id=c.GetProperty("query").GetString()!;
        var actualEdit=JsonSerializer.SerializeToNode(new {lineup=input,spot=LineupEditing.EvenStrengthSpot(input,id),special=LineupEditing.FindSpecial(input,"pp",id),dressed=LineupEditing.DressedSkaters(input).OrderBy(x=>x,StringComparer.Ordinal).ToArray()},options);
        var expectedEdit=JsonNode.Parse(c.GetProperty("expected").GetRawText());
        if(!JsonNode.DeepEquals(actualEdit,expectedEdit))throw new Exception($"lineup edit case {count}:\n{actualEdit}\nvs\n{expectedEdit}");count++;continue;
    }
    if(action=="auto")resultLine=Lineups.Auto(ids,ps,constraints);
    else if(action=="sanitize")resultLine=Lineups.Sanitize(input,ids,ps,constraints);
    else if(action=="special") { resultLine=input;Lineups.BuildSpecialUnits(resultLine,ps); }
    else
    {
        int used=0;double random=c.GetProperty("random").GetDouble();
        resultLine=Lineups.Prepare(input,ids,ps,constraints,c.GetProperty("user").GetBoolean(),c.GetProperty("autoGoalie").GetBoolean(),()=>{used++;return random;});
        if(used!=c.GetProperty("randomCalls").GetInt32())throw new Exception($"random calls differ case {count}");
    }
    var actual=JsonSerializer.SerializeToNode(resultLine,options);var exp=JsonNode.Parse(c.GetProperty("expected").GetRawText());
    if(!JsonNode.DeepEquals(actual,exp))throw new Exception($"lineup {action} case {count}:\n{actual}\nvs\n{exp}");count++;
}
Console.WriteLine($"Lineups and nationality parity: {count} real-roster and varied scenarios passed.");
