using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Season objectives and owner evaluation from board.ts. Requires normalized career state.</summary>
public static class BoardGoals
{
    private static readonly IReadOnlyDictionary<string,string> Texts=new Dictionary<string,string> { ["semis"]="Дойти до финала конференции",["round2"]="Пройти первый раунд плей-офф",["playoffs"]="Выйти в плей-офф",["top10"]="Занять место не ниже 10-го в конференции" };
    private static readonly IReadOnlyDictionary<string,int> Levels=new Dictionary<string,int> { ["top10"]=1,["playoffs"]=2,["round2"]=3,["semis"]=4 };
    public sealed record Evaluation(string Verdict,string Text,double Bonus);
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string key)=>o[key]?.GetValue<string>();
    private static bool B(JsonObject o,string key)=>o[key]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string key,double fallback=0)
    {
        if(o[key] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+key);
    }
    private static IEnumerable<string> Ids(JsonNode? n)=>A(n).Select(x=>x!.GetValue<string>());
    public static void SetGoal(JsonObject state)
    {
        var teams=O(state["teams"]);string id=S(state,"userTeamId")!;double mine=ContractBonuses.TeamStrength(state,O(teams[id]));var order=Ids(state["teamOrder"]).ToArray();
        int rank=1+order.Count(t=>t!=id&&ContractBonuses.TeamStrength(state,O(teams[t]))>mine);double frac=(double)rank/Math.Max(1,order.Length);
        string goal=frac<=.16?"semis":frac<=.36?"round2":frac<=.68?"playoffs":"top10";
        var previous=state["board"] as JsonObject;var board=new JsonObject{["goal"]=goal,["text"]=Texts[goal],["rank"]=rank,["confidence"]=previous==null?60:N(previous,"confidence",60)};
        // The source writes an undefined last field when absent; JSON serialization omits it.
        if(previous?.ContainsKey("last")==true)board["last"]=previous["last"]?.DeepClone();state["board"]=board;
    }
    public static int ConferencePlace(JsonObject state)
    {
        var teams=O(state["teams"]);var team=O(teams[S(state,"userTeamId")!]);double points=N(O(team["record"]),"points");string id=S(team,"id")!,conf=S(team,"conference")!;
        return 1+Ids(state["teamOrder"]).Count(t=>t!=id&&S(O(teams[t]),"conference")==conf&&N(O(O(teams[t])["record"]),"points")>points);
    }
    public static bool? OnTrack(JsonObject state)
    {
        var team=O(O(state["teams"])[S(state,"userTeamId")!]);var board=O(state["board"]);string phase=S(state,"phase")??"";
        if(phase=="season"){if(N(O(team["record"]),"gp")<8)return null;return ConferencePlace(state)<=(S(board,"goal")=="top10"?10:8);}
        if(phase=="playoffs"&&state["playoffs"] is JsonObject playoffs)
        {
            string id=S(team,"id")!;var mine=A(playoffs["series"]).OfType<JsonObject>().Where(x=>S(x,"high")==id||S(x,"low")==id).ToArray();
            int won=mine.Count(x=>S(x,"winner")==id);bool alive=mine.Any(x=>!B(x,"done"));int level=mine.Length==0?(N(team,"seed",99)<=10?1:0):2+won;
            return level>=Levels[S(board,"goal")!]||alive;
        }
        return null;
    }
    public static Evaluation Evaluate(JsonObject state,int place,bool madePlayoffs,int roundsWon)
    {
        var board=O(state["board"]);int level=madePlayoffs?2+roundsWon:place<=10?1:0,need=Levels[S(board,"goal")!];
        string verdict=level>need?"exceeded":level==need?"met":"failed";
        double confidence=Math.Clamp(N(board,"confidence")+(verdict=="exceeded"?15:verdict=="met"?8:-20),0,100);board["confidence"]=confidence;
        double bonus=verdict=="exceeded"?120_000_000:verdict=="met"?60_000_000:0;string goalText=S(board,"text")!;
        string text=verdict=="exceeded"?$"Руководство в восторге: задача «{goalText}» перевыполнена.":verdict=="met"?$"Руководство довольно: задача «{goalText}» выполнена.":$"Руководство недовольно: задача «{goalText}» не выполнена.";
        if(confidence<25){bonus=-100_000_000;text+=" Доверие к менеджеру на минимуме — бюджет урезан.";}
        board["last"]=new JsonObject{["season"]=S(O(state["league"]),"season"),["verdict"]=verdict,["text"]=text,["bonus"]=bonus};return new(verdict,text,bonus);
    }
}
