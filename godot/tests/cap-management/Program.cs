using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var options=new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.CamelCase,PropertyNameCaseInsensitive=true};using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0;
foreach(var c in doc.RootElement.EnumerateArray())
{
    var capPlayers=new Dictionary<string,CapManagement.Player>();var lineupPlayers=new Dictionary<string,Lineups.Player>();
    foreach(var e in c.GetProperty("players").EnumerateObject())
    {
        var p=e.Value;string? str(string key)=>p.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString():null;
        double num(string key,double fallback=0)=>p.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetDouble():fallback;
        bool flag(string key)=>p.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.True;
        var contract=p.GetProperty("contract");double salary=contract.GetProperty("salary").GetDouble(),years=contract.GetProperty("years").GetDouble();bool? tw=contract.TryGetProperty("twoWay",out var two)&&two.ValueKind is JsonValueKind.True or JsonValueKind.False?two.GetBoolean():null;
        var inj=p.TryGetProperty("injury",out var vInj)&&vInj.ValueKind==JsonValueKind.Object;int? days=inj&&vInj.TryGetProperty("days",out var x)&&x.ValueKind==JsonValueKind.Number?x.GetInt32():null;
        var id=str("id")??e.Name;var pos=str("position")??"";var overall=num("overall");var age=num("age");var farm=flag("inVhl");var ltir=flag("inLtir");var playing=flag("playingThroughInjury");
        capPlayers[e.Name]=new(id,pos,overall,new ContractRules.Player(age,overall,salary,years,tw,farm,ltir),inj,days,playing);
        var skills=new Dictionary<string,double?>();foreach(var s in p.GetProperty("skills").EnumerateObject())skills[s.Name]=s.Value.ValueKind==JsonValueKind.Number?s.Value.GetDouble():null;
        lineupPlayers[e.Name]=new(id,pos,(int)overall,(int)age,str("country"),skills,inj,days,ltir,playing,farm,num("fatigue"));
    }
    var team=c.GetProperty("team");string? text(string key)=>team.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString():null;
    double number(string key)=>team.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetDouble():0;
    var ids=team.GetProperty("players").EnumerateArray().Select(x=>x.GetString()!).ToArray();var record=team.GetProperty("record");double points=record.TryGetProperty("capPenaltyPoints",out var pp)&&pp.ValueKind==JsonValueKind.Number?pp.GetDouble():0;
    var t=new CapManagement.Team(text("id")!,text("city"),text("name"),ids,number("deadCap"),(int)number("capViolationDays"),(int)number("capViolationGames"),points,number("capFinesTotal"));
    var phase=c.GetProperty("phase").GetString()!;int day=c.GetProperty("day").GetInt32(),foreign=c.GetProperty("foreignLimit").GetInt32();double cap=c.GetProperty("cap").GetDouble();
    var summary=CapManagement.GetSummary(t,capPlayers,phase,day,cap,cap);var opts=CapManagement.LineupConstraints(t,capPlayers,phase,day,cap,foreign);
    var input=JsonSerializer.Deserialize<Lineups.Lineup>(team.GetProperty("lineup").GetRawText(),options)!;
    int calls=0;var prepared=Lineups.Prepare(input,ids,lineupPlayers,opts,c.GetProperty("user").GetBoolean(),c.GetProperty("autoGoalie").GetBoolean(),()=>{calls++;return c.GetProperty("random").GetDouble();});
    var actual=JsonSerializer.SerializeToNode(new {summary,foreignLimit=opts.ForeignLimit,excluded=opts.Excluded!.OrderBy(x=>x,StringComparer.Ordinal).ToArray(),prepared,randomCalls=calls},options);var expected=JsonNode.Parse(c.GetProperty("expected").GetRawText());
    if(!JsonNode.DeepEquals(actual,expected))throw new Exception($"cap management case {count}:\n{actual}\nvs\n{expected}");count++;
}
Console.WriteLine($"Cap summary and integrated lineup constraints: {count} original-source scenarios passed.");
