using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Season splits and career history from careerStats.ts. Input must be normalized career data.</summary>
public static class CareerStatistics
{
    public static readonly string[] Keys={"gp","goals","assists","plusMinus","pim","shots","wins","losses","otl","shutouts","saves","shotsAgainst","minutes"};
    private static readonly HashSet<string> Counted=new(){"gp","goals","assists","wins","losses","otl","shutouts"};
    private static int N(JsonObject o,string k) => o[k]?.GetValue<int>() ?? 0;
    private static string? S(JsonObject o,string k) => o[k]?.GetValue<string>();
    private static bool B(JsonObject o,string k) => o[k]?.GetValue<bool>() ?? false;
    private static JsonObject Obj(JsonNode? n) => n as JsonObject ?? throw new FormatException("Expected object");
    private static JsonArray Arr(JsonNode? n) => n as JsonArray ?? throw new FormatException("Expected array");
    private static JsonObject Copy(JsonObject o)=>(JsonObject)o.DeepClone();
    public static JsonObject EmptyStats() {var x=new JsonObject();foreach(string k in Keys)x[k]=0;return x;}
    public static void AddGame(JsonObject stats, JsonObject line, bool goalie, bool won, bool beyond)
    {
        stats["gp"]=N(stats,"gp")+1;
        foreach(string k in new[]{"goals","assists","plusMinus","pim","shots"}) stats[k]=N(stats,k)+N(line,k);
        if(!goalie)return;
        foreach(string k in new[]{"minutes","saves","shotsAgainst"})stats[k]=N(stats,k)+N(line,k);
        string result=won?"wins":beyond?"otl":"losses";stats[result]=N(stats,result)+1;
        if(won&&N(line,"goalsAgainst")==0&&N(line,"minutes")>=55)stats["shutouts"]=N(stats,"shutouts")+1;
    }
    public static void CreditGame(JsonObject player,string teamId,string kind,JsonObject line,bool goalie,bool won,bool beyond)
    {
        AddGame(Obj(player["stats"]),line,goalie,won,beyond);
        var splits=player["seasonSplits"] as JsonArray;
        if(splits==null){splits=new JsonArray();player["seasonSplits"]=splits;}
        var sp=splits.OfType<JsonObject>().FirstOrDefault(x=>S(x,"teamId")==teamId&&S(x,"kind")==kind);
        if(sp==null){sp=EmptyStats();sp["teamId"]=teamId;sp["kind"]=kind;splits.Add(sp);}
        AddGame(sp,line,goalie,won,beyond);
    }
    private static IEnumerable<JsonObject> Ordered(IEnumerable<JsonObject> splits)=>splits.Where(x=>S(x,"kind")=="regular").Concat(splits.Where(x=>S(x,"kind")=="playoff"));
    private static JsonObject Row(string season,int overall,JsonObject sp)
    {
        var r=new JsonObject { ["season"]=season,["teamId"]=sp["teamId"]?.DeepClone(),["kind"]=sp["kind"]?.DeepClone(),["overall"]=overall };
        foreach(string k in Keys)r[k]=N(sp,k);return r;
    }
    public static JsonArray SeasonRows(JsonObject state,JsonObject player)
    {
        string season=S(Obj(state["league"]),"season")!;var rows=new JsonArray();
        var splits=player["seasonSplits"] is JsonArray ss?Ordered(ss.OfType<JsonObject>()).Where(x=>N(x,"gp")>0).ToArray():Array.Empty<JsonObject>();
        if(splits.Length>0) {foreach(var sp in splits)rows.Add(Row(season,N(player,"overall"),sp));return rows;}
        var stats=Obj(player["stats"]);if(N(stats,"gp")==0&&Arr(player["history"]).Count==0)return rows;
        var current=Copy(stats);current["teamId"]=player["teamId"]?.DeepClone();current["kind"]="regular";rows.Add(Row(season,N(player,"overall"),current));return rows;
    }
    public static void RecordSeasonHistory(JsonObject state)
    {
        string season=S(Obj(state["league"]),"season")!;
        foreach(var entry in Obj(state["players"]))
        {
            if(entry.Value is not JsonObject p)continue;var history=Arr(p["history"]);
            if(history.Count>0&&S(Obj(history[^1]),"season")==season)continue;
            foreach(var row in SeasonRows(state,p))history.Add(row?.DeepClone());
        }
    }
    public static void ResetSeasonSplits(JsonObject state)
    {foreach(var entry in Obj(state["players"])) Obj(entry.Value).Remove("seasonSplits");state["splitsSeason"]=S(Obj(state["league"]),"season");}
    private sealed record Recon(string TeamId,string Kind,JsonObject Stats);
    private static Dictionary<string,List<Recon>> Reconstruct(JsonObject state)
    {
        var output=new Dictionary<string,List<Recon>>();var players=Obj(state["players"]);
        JsonObject RowOf(string id,string team,string kind)
        {
            if(!output.TryGetValue(id,out var rows))output[id]=rows=new();
            var row=rows.FirstOrDefault(r=>r.TeamId==team&&r.Kind==kind);
            if(row==null){row=new Recon(team,kind,EmptyStats());rows.Add(row);}return row.Stats;
        }
        void Inc(JsonObject o,string k,int n=1)=>o[k]=N(o,k)+n;
        foreach(var day in Arr(state["schedule"]))foreach(var item in Arr(day))
        {
            var g=Obj(item);if(!B(g,"played")||g["result"] is not JsonObject res)continue;
            string kind=S(g,"kind")=="playoff"?"playoff":"regular";bool beyond=B(res,"ot")||B(res,"so"),homeWon=N(res,"homeScore")>N(res,"awayScore");int mins=beyond?65:60;
            for(int side=0;side<2;side++)
            {
                string team=S(g,side==0?"home":"away")!, dressedKey=side==0?"homeDressed":"awayDressed";string? goalie=S(res,side==0?"homeGoalie":"awayGoalie");bool won=side==0?homeWon:!homeWon;
                int oppShots=res[side==0?"awayStats":"homeStats"] is JsonObject ost?N(ost,"shots"):0;
                int oppGoals=N(res,side==0?"awayScore":"homeScore")-(B(res,"so")&&!won?1:0);
                if(res[dressedKey] is JsonArray dressed)foreach(var value in dressed)
                {
                    string pid=value!.GetValue<string>();if(players[pid] is not JsonObject p)continue;
                    if(S(p,"position")=="G")
                    {
                        if(pid!=goalie)continue;var st=RowOf(pid,team,kind);Inc(st,"gp");Inc(st,"minutes",mins);Inc(st,"shotsAgainst",oppShots);Inc(st,"saves",Math.Max(0,oppShots-oppGoals));
                        Inc(st,won?"wins":beyond?"otl":"losses");if(won&&oppGoals==0)Inc(st,"shutouts");
                    }
                    else Inc(RowOf(pid,team,kind),"gp");
                }
            }
            if(res["scorers"] is JsonArray scorers)foreach(var v in scorers)
            {
                var sc=Obj(v);string scorer=S(sc,"scorer")!,team=S(sc,"team")!;
                if(players[scorer]!=null)Inc(RowOf(scorer,team,kind),"goals");
                foreach(var a in Arr(sc["assists"])) {string pid=a!.GetValue<string>();if(players[pid]!=null)Inc(RowOf(pid,team,kind),"assists");}
            }
        }
        return output;
    }
    private static int[] Share(int total,int[] weights)
    {
        if(weights.Length==0)return Array.Empty<int>();int sum=weights.Sum(),heavy=Array.IndexOf(weights,weights.Max());
        if(sum<=0)return weights.Select((_,i)=>i==heavy?total:0).ToArray();
        var res=weights.Select(w=>(int)Math.Floor(total*(double)w/sum+.5)).ToArray();res[heavy]+=total-res.Sum();return res;
    }
    private static int[] Fit(int total,int[] recon,int[] weights)
    {
        var result=(int[])recon.Clone();int diff=total-result.Sum();
        foreach(var i in Enumerable.Range(0,weights.Length).OrderByDescending(i=>weights[i])) {if(diff==0)break;int delta=diff>0?diff:Math.Max(diff,-result[i]);result[i]+=delta;diff-=delta;}
        return result;
    }
    private static List<JsonObject> SplitsFrom(JsonObject p,List<Recon> rows,string? fallbackTeam,string fallbackKind)
    {
        var stats=Obj(p["stats"]);
        if(rows.Count==0)
        {
            if(N(stats,"gp")==0||string.IsNullOrEmpty(fallbackTeam))return new();
            var sp=Copy(stats);sp["teamId"]=fallbackTeam;sp["kind"]=fallbackKind;return new(){sp};
        }
        var gp=rows.Select(x=>N(x.Stats,"gp")).ToArray();var fitted=Fit(N(stats,"gp"),gp,gp);var weights=fitted.Select((g,i)=>g!=0?g:gp[i]).ToArray();
        var columns=new Dictionary<string,int[]> { ["gp"]=fitted };
        foreach(string k in Keys)
        {
            if(k=="gp")continue;var recon=rows.Select(r=>N(r.Stats,k)).ToArray();bool counted=Counted.Contains(k);
            bool known=counted||(S(p,"position")=="G"&&(k is "saves" or "shotsAgainst" or "minutes"));
            columns[k]=known&&recon.Any(v=>v>0)?counted?Fit(N(stats,k),recon,weights):Share(N(stats,k),recon):Share(N(stats,k),weights);
        }
        return rows.Select((r,i)=> {var sp=EmptyStats();sp["teamId"]=r.TeamId;sp["kind"]=r.Kind;foreach(string k in Keys)sp[k]=columns[k][i];return sp;}).ToList();
    }
    public static void EnsureSeasonSplits(JsonObject state)
    {
        string season=S(Obj(state["league"]),"season")!;if(S(state,"splitsSeason")==season)return;
        var recon=Reconstruct(state);string fallback=S(state,"phase")=="playoffs"?"playoff":"regular";
        foreach(var entry in Obj(state["players"]))
        {
            if(entry.Value is not JsonObject p)continue;var history=Arr(p["history"]);var last=history.Count>0?Obj(history[^1]):null;
            if(last!=null&&S(last,"season")==season)
            {
                if(!string.IsNullOrEmpty(S(last,"kind"))||!recon.TryGetValue(entry.Key,out var rows))continue;
                var splits=SplitsFrom(p,rows,S(last,"teamId"),"regular");if(splits.Count==0)continue;
                history.RemoveAt(history.Count-1);foreach(var sp in Ordered(splits).Where(x=>N(x,"gp")>0))history.Add(Row(season,N(last,"overall"),sp));continue;
            }
            var newSplits=SplitsFrom(p,recon.GetValueOrDefault(entry.Key)??new(),S(p,"teamId"),fallback);
            if(newSplits.Count==0)p.Remove("seasonSplits");else {var ar=new JsonArray();foreach(var sp in Ordered(newSplits))ar.Add(sp);p["seasonSplits"]=ar;}
        }
        state["splitsSeason"]=season;
    }
    public static JsonArray CareerRows(JsonObject state,JsonObject player)
    {
        var rows=(JsonArray)Arr(player["history"]).DeepClone();string season=S(Obj(state["league"]),"season")!;
        if(rows.Count==0||S(Obj(rows[^1]),"season")!=season) foreach(var node in SeasonRows(state,player)) {var row=Copy(Obj(node));row["current"]=true;rows.Add(row);}
        return rows;
    }
    public static JsonObject SumRows(JsonArray rows) {var sum=EmptyStats();foreach(var row in rows)foreach(string k in Keys)sum[k]=N(sum,k)+N(Obj(row),k);return sum;}
    public static JsonArray PastSeasonTotals(JsonObject player)
    {
        var totals=new Dictionary<string,JsonObject>();
        foreach(var node in Arr(player["history"]))
        {
            var row=Obj(node);if(S(row,"kind")=="playoff")continue;string season=S(row,"season")!;
            if(!totals.TryGetValue(season,out var t))totals[season]=t=new JsonObject { ["season"]=season,["gp"]=0,["goals"]=0,["assists"]=0 };
            foreach(string key in new[]{"gp","goals","assists"})t[key]=N(t,key)+N(row,key);
        }
        var list=new JsonArray();foreach(var t in totals.Values)list.Add(t);return list;
    }
    public static JsonArray CareerClubs(JsonObject state,JsonObject player)
    {
        var output=new JsonArray();foreach(var node in CareerRows(state,player))
        {
            var row=Obj(node);string? team=S(row,"teamId");if(string.IsNullOrEmpty(team))continue;
            var prev=output.Count>0?Obj(output[^1]):null;
            if(prev!=null&&S(prev,"teamId")==team){prev["to"]=S(row,"season");prev["gp"]=N(prev,"gp")+N(row,"gp");}
            else output.Add(new JsonObject { ["teamId"]=team,["from"]=S(row,"season"),["to"]=S(row,"season"),["gp"]=N(row,"gp") });
        }
        return output;
    }
}
