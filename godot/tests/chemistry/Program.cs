using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;
var options=new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.CamelCase,PropertyNameCaseInsensitive=true};
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0;
foreach(var c in doc.RootElement.EnumerateArray())
{
    if(c.GetProperty("action").GetString()=="tactics")
    {
        var input=JsonNode.Parse(c.GetProperty("tactics").GetRawText()) as JsonObject;
        var gotT=JsonSerializer.SerializeToNode(new {tactics=TeamTactics.Get(input),forechecks=TeamTactics.Forechecks,attacks=TeamTactics.Attacks,pull=TeamTactics.PullGoalieSeconds},options);
        var expT=JsonNode.Parse(c.GetProperty("expected").GetRawText());
        if(!JsonNode.DeepEquals(gotT,expT))throw new Exception($"tactics {count}: {gotT} vs {expT}");count++;continue;
    }
    var players=new Dictionary<string,Chemistry.Player>();
    foreach(var prop in c.GetProperty("players").EnumerateObject())
    {
        var p=prop.Value;string? str(string k)=>p.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString():null;
        double num(string k,double fallback=0)=>p.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetDouble():fallback;
        bool flag(string k)=>p.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.True;
        var skills=new Dictionary<string,double?>();if(p.TryGetProperty("skills",out var sk)&&sk.ValueKind==JsonValueKind.Object)foreach(var kv in sk.EnumerateObject())skills[kv.Name]=kv.Value.ValueKind==JsonValueKind.Number?kv.Value.GetDouble():null;
        players[prop.Name]=new(str("id")??prop.Name,str("position")??"",(int)num("age"),num("overall"),num("morale"),num("weight"),str("hand"),skills,p.TryGetProperty("injury",out var inj)&&inj.ValueKind==JsonValueKind.Object,flag("inVhl"),flag("playingThroughInjury"),num("fatigue"));
    }
    var team=JsonSerializer.Deserialize<Chemistry.Team>(c.GetProperty("team").GetRawText(),options)!;
    var ids=c.GetProperty("ids").EnumerateArray().Select(x=>x.ValueKind==JsonValueKind.String?x.GetString():null).ToArray();
    string query=c.GetProperty("query").GetString()!;string action=c.GetProperty("action").GetString()!;int road=c.GetProperty("road").GetInt32();
    object actual;
    if(action=="calculate")
    {
        players.TryGetValue(query,out var player);
        actual=new {key=Chemistry.UnitKey(ids),forward=Chemistry.ForwardChemistry(ids,players,team.ChemGP,team.ChemPractice),defense=Chemistry.DefenseChemistry(ids,players,team.ChemGP,team.ChemPractice),understanding=Chemistry.UnitUnderstanding(ids.Select(x=>x!).ToArray(),team.ChemGP,team.ChemPractice),archetype=player==null?null:Chemistry.GetArchetype(player),leader=player==null?(double?)null:Chemistry.LeaderScore(player),fresh=Chemistry.GoalieFreshness(player),effective=Chemistry.EffectiveGoalieOverall(player,road),tone=Chemistry.FreshnessTone(c.GetProperty("tone").GetDouble()),bonus=Chemistry.LeadershipBonus(team,players),mentor=Chemistry.HasMentor(team,players,query),role=Chemistry.PlayerRole(team,query)};
    }
    else
    {
        if(action=="record")Chemistry.RecordLineupGames(team,team.Lineup);
        else if(action=="practice")Chemistry.PracticeLineup(team,players);
        else if(action=="ensure")Chemistry.EnsureCaptains(team,players);
        else if(action=="assign")Chemistry.AssignTeamRole(team,players,query,c.GetProperty("role").ValueKind==JsonValueKind.String?c.GetProperty("role").GetString():null);
        actual=new {team.ChemGP,team.ChemPractice,team.CaptainId,team.AssistantIds};
    }
    var got=JsonSerializer.SerializeToNode(actual,options);var expected=JsonNode.Parse(c.GetProperty("expected").GetRawText());
    if(!JsonNode.DeepEquals(got,expected))throw new Exception($"chemistry {action} case {count}:\n{got}\nvs\n{expected}");count++;
}
Console.WriteLine($"Chemistry, leadership and goalie parity: {count} original-source scenarios passed.");
