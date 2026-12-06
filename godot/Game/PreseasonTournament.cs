using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Summer tournament selection, schedule and table from preseason.ts; matches are not simulated.</summary>
public static class PreseasonTournament
{
    private sealed record Tournament(string Name,string Host,string City);
    private static readonly Tournament[] Tournaments={
        new("Мемориал Ромазана","metallurg-mg","Магнитогорск"),new("Кубок Республики Башкортостан","salavat","Уфа"),new("Кубок Минска","dinamo-mn","Минск"),new("Кубок Губернатора Нижегородской области","torpedo","Нижний Новгород"),new("Турнир памяти Николая Пучкова","ska","Санкт-Петербург"),new("Кубок Мэра Москвы","cska","Москва"),new("Sochi Hockey Open","sochi","Сочи"),new("Кубок Блинова","avangard","Омск"),new("Кубок Татнефти","akbars","Казань"),new("Кубок Президента Республики Казахстан","barys","Астана")};
    private static readonly string[] Moscow={"cska","spartak","dinamo-msk"};
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static bool B(JsonObject o,string k)=>o[k]?.GetValue<bool>()??false;
    private static double N(JsonObject o,string k,double fallback=0){if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);}
    private static List<T> Shuffle<T>(IEnumerable<T> values,Func<double> random)
    {
        var result=values.ToList();for(int i=result.Count-1;i>0;i--){int j=(int)Math.Floor(random()*(i+1));(result[i],result[j])=(result[j],result[i]);}return result;
    }
    public static JsonObject? Create(JsonObject state,Func<double> random)
    {
        var clubs=O(state["teams"]);if(clubs[S(state,"userTeamId")!] is not JsonObject user)return null;string uid=S(user,"id")!;
        var valid=Tournaments.Where(t=>clubs[t.Host]!=null).ToList();var def=valid.FirstOrDefault(x=>x.Host==uid)??(Moscow.Contains(uid)?valid.FirstOrDefault(x=>x.Host=="cska"):null);
        if(def==null){var same=valid.Where(x=>S(O(clubs[x.Host]),"conference")==S(user,"conference")).ToList();def=Shuffle(same.Count>0?same:valid,random).FirstOrDefault();}
        string host=def?.Host??uid,city=def?.City??S(user,"city")!,name=def?.Name??$"Кубок города {city}";if(host=="cska"&&Moscow.Contains(uid))host=uid;
        var pool=Shuffle(A(state["teamOrder"]).Select(x=>x!.GetValue<string>()).Where(id=>id!=uid&&id!=host),random);string? conf=S(O(clubs[host]),"conference");var near=pool.Where(id=>S(O(clubs[id]),"conference")==conf).ToList();
        var teams=new List<string>{host};if(host!=uid)teams.Add(uid);teams.AddRange(near);teams.AddRange(pool.Where(id=>!near.Contains(id)));teams=teams.Take(4).ToList();
        string season=S(O(state["league"]),"season")!;int year=SeasonSchedule.StartYear(season);var dates=new[]{$"16 авг {year}",$"18 авг {year}",$"20 авг {year}"};
        string? Get(int i)=>i<teams.Count?teams[i]:null;var pairs=new[]{(0,1),(2,3),(0,2),(1,3),(0,3),(1,2)};var games=new JsonArray();
        for(int i=0;i<pairs.Length;i++){var g=new JsonObject{["date"]=dates[i/2]};string? home=Get(pairs[i].Item1),away=Get(pairs[i].Item2);if(home!=null)g["home"]=home;if(away!=null)g["away"]=away;games.Add(g);}
        var ids=new JsonArray();foreach(var id in teams)ids.Add(id);return new JsonObject{["season"]=season,["name"]=name,["host"]=host,["city"]=city,["teams"]=ids,["games"]=games,["done"]=false,["tested"]=new JsonArray()};
    }
    public static JsonArray Table(JsonObject preseason)
    {
        var order=A(preseason["teams"]).Select(x=>x!.GetValue<string>()).ToArray();var rows=new Dictionary<string,JsonObject>();foreach(string id in order)rows[id]=new JsonObject{["id"]=id,["gp"]=0,["pts"]=0,["gf"]=0,["ga"]=0};
        foreach(var node in A(preseason["games"]))
        {
            var game=O(node);if(game["result"] is not JsonObject result)continue;var home=rows[S(game,"home")!];var away=rows[S(game,"away")!];double hg=N(result,"home"),ag=N(result,"away");
            home["gp"]=N(home,"gp")+1;away["gp"]=N(away,"gp")+1;home["gf"]=N(home,"gf")+hg;home["ga"]=N(home,"ga")+ag;away["gf"]=N(away,"gf")+ag;away["ga"]=N(away,"ga")+hg;
            bool beyond=B(result,"ot")||B(result,"so"),homeWin=hg>ag;var winner=homeWin?home:away;var loser=homeWin?away:home;winner["pts"]=N(winner,"pts")+(beyond?2:3);if(beyond)loser["pts"]=N(loser,"pts")+1;
        }
        var resultRows=new JsonArray();foreach(var row in rows.Values.OrderByDescending(r=>N(r,"pts")).ThenByDescending(r=>N(r,"gf")-N(r,"ga")).ThenByDescending(r=>N(r,"gf")))resultRows.Add(row);return resultRows;
    }
    public static int NextRound(JsonObject preseason)
    {
        var games=A(preseason["games"]);for(int i=0;i<games.Count;i++)if(O(games[i])["result"]==null)return i/2;return -1;
    }
}
