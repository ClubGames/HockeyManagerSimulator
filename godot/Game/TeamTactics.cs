using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Tactical coefficients and defaults from chemistry.ts/defaults.ts.</summary>
public static class TeamTactics
{
    public sealed record Forecheck(double ShotMult,double OppShotMult,double PenMult,double HitMult,double XgMult,double OppXgMult);
    public sealed record Attack(double ShotMult,double XgMult);
    public static readonly IReadOnlyDictionary<string,Forecheck> Forechecks=new Dictionary<string,Forecheck> {
        ["aggressive"]=new(1.1,1.04,1.14,1.25,1.05,1.07),["balanced"]=new(1,1,1,1,1,1),["trap"]=new(.9,.87,.88,.85,.96,.87)};
    public static readonly IReadOnlyDictionary<string,Attack> Attacks=new Dictionary<string,Attack> { ["shoot"]=new(1.1,.93),["balanced"]=new(1,1),["cycle"]=new(.9,1.11) };
    public static readonly IReadOnlyDictionary<string,int> PullGoalieSeconds=new Dictionary<string,int> { ["early"]=180,["normal"]=135,["never"]=0 };
    // Returns a copy; missing defaults are filled exactly as object spread in getTeamTactics.
    public static JsonObject Get(JsonObject? tactics)
    {
        var result=new JsonObject { ["forecheck"]="balanced",["style"]="balanced",["pullGoalie"]="normal" };
        if(tactics!=null)foreach(var (key,value) in tactics)result[key]=value?.DeepClone();
        return result;
    }
}
