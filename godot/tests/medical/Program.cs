using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using HockeyManagerSimulator.Game;
var options=new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase,DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull};
using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));int count=0;
foreach(var c in doc.RootElement.EnumerateArray())
{
    string kind=c.GetProperty("kind").GetString()!;object? value;
    if(kind=="normalize")value=MedicalRules.NormalizeInjury(c.GetProperty("input"));
    else if(kind=="health")
    {
        var p=c.GetProperty("player"); MedicalRules.Health? health=null;
        if(p.ValueKind==JsonValueKind.Object)
        {
            MedicalRules.Injury? injury=null;
            if(p.TryGetProperty("injury",out var x)&&x.ValueKind==JsonValueKind.Object) injury=new("x",x.GetProperty("days").GetInt32(),x.TryGetProperty("totalDays",out var total)?total.GetInt32():0,"minor");
            health=new(injury,p.TryGetProperty("inLtir",out var l)&&l.GetBoolean(),p.TryGetProperty("playingThroughInjury",out var ph)&&ph.GetBoolean());
        }
        string phase=c.GetProperty("phase").GetString()!;
        value=new {unavailable=MedicalRules.IsUnavailable(health,phase),hurt=MedicalRules.IsPlayingHurt(health,phase),ltir=MedicalRules.CanPlaceInLtir(health),exempt=MedicalRules.IsLtirCapExempt(health),through=MedicalRules.CanPlayThroughInjury(health,phase)};
    }
    else if(kind=="facility")
    {
        int level=c.GetProperty("level").GetInt32(); bool playoff=c.GetProperty("playoff").GetBoolean(),weekend=c.GetProperty("weekend").GetBoolean();int points=c.GetProperty("points").GetInt32();
        value=new {cost=MedicalRules.FacilityUpgradeCost(level),fac=MedicalRules.EnsureFacilities(c.GetProperty("team")),duration=MedicalRules.MedicalDurationMult(level),risk=MedicalRules.MedicalRiskMult(level),rest=MedicalRules.MedicalGoalieRestRecovery(level),academy=MedicalRules.AcademyXpMult(level),spread=MedicalRules.ScoutingMaxSpread(level),demand=MedicalRules.ScoutingDemandMult(level),gate=MedicalRules.ComputeHomeGateRevenue(level,playoff,weekend,points)};
    }
    else if(kind=="roll")
    {
        var samples=c.GetProperty("random").EnumerateArray().Select(x=>x.GetDouble()).ToArray();int i=0;
        value=MedicalRules.RollInjury(c.GetProperty("goalie").GetBoolean(),c.GetProperty("level").GetInt32(),c.GetProperty("day").GetInt32(),()=>samples[i++]);
        if(i!=3)throw new Exception("random call count differs");
    }
    else
    {
        int days=c.GetProperty("days").GetInt32(),day=c.GetProperty("day").GetInt32(),reg=c.GetProperty("reg").GetInt32();string season=c.GetProperty("season").GetString()!;
        value=new {severity=MedicalRules.SeverityOfDays(days),label=MedicalRules.SeverityLabel(MedicalRules.SeverityOfDays(days)),word=MedicalRules.DaysWord(days),format=MedicalRules.FormatInjuryDays(days),shortText=MedicalRules.FormatInjuryDays(days,true),date=MedicalRules.InjuryReturnDate(day,days,reg,season),allStar=MedicalRules.AllStarTargetDay(reg)};
    }
    var serializerOptions=kind=="facility"?new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase}:options;
    var actual=JsonSerializer.SerializeToNode(value,serializerOptions);var expected=JsonNode.Parse(c.GetProperty("expected").GetRawText());
    if(!JsonNode.DeepEquals(actual,expected))throw new Exception($"medical case {count} {kind}: {actual} vs {expected}");count++;
}
Console.WriteLine($"Medical/facility parity: {count} cases passed.");
