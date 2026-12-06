using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Invented junior prospects and draft setup from dynasty.ts.</summary>
public static class DraftClassGenerator
{
    /// <summary>Names and schools generated from the original fictionalNames.ts.</summary>
    public sealed class NamePools
    {
        internal readonly JsonObject Data;
        public NamePools(JsonObject data) {Data=(JsonObject)data.DeepClone();}
        internal string[] List(string key)=>A(Data[key]).Select(x=>x!.GetValue<string>()).ToArray();
        internal string Text(string key)=>Data[key]!.GetValue<string>();
    }
    private static JsonObject O(JsonNode? n)=>n as JsonObject??throw new FormatException("Expected object");
    private static JsonArray A(JsonNode? n)=>n as JsonArray??throw new FormatException("Expected array");
    private static string? S(JsonObject o,string k)=>o[k]?.GetValue<string>();
    private static double N(JsonObject o,string k,double fallback=0){if(o[k] is not JsonValue v)return fallback;if(v.TryGetValue<double>(out var d))return d;if(v.TryGetValue<int>(out var i))return i;if(v.TryGetValue<long>(out var l))return l;throw new FormatException("Expected number "+k);}
    private static double Overall(JsonObject p)
    {
        var skills=O(p["skills"]);var values=new Dictionary<string,double?>();foreach(var entry in skills)values[entry.Key]=N(skills,entry.Key);return Ratings.ComputeOverall(new Ratings.Player(S(p,"position")!,values));
    }
    /// <summary>
    /// Base-36 fractional prefix for opaque prospect IDs. This matches ordinary random values,
    /// but JavaScript's Number.toString(36) may round differently near base-36 boundaries.
    /// Supply a compatible formatter when exact legacy IDs for a given random stream are required.
    /// </summary>
    public static string Base36Prefix(double value)
    {
        if(value<0||value>=1||double.IsNaN(value))throw new ArgumentOutOfRangeException(nameof(value));
        const string alphabet="0123456789abcdefghijklmnopqrstuvwxyz";string result="";
        for(int i=0;i<4&&value>0;i++){value*=36;int digit=(int)value;result+=alphabet[digit];value-=digit;}return result;
    }
    private static JsonObject Skills(string pos,int basis,double archetype,Func<double> random)
    {
        int J()=>-4+(int)Math.Floor(random()*9);double C(double x,int lo,int hi)=>Math.Clamp(x,lo,hi);
        if(pos=="G")return new JsonObject{["reflexes"]=C(basis+J()+(archetype<.5?3:0),48,88),["positioning"]=C(basis+J()+(archetype>=.5?3:0),48,88),["reboundControl"]=C(basis+J(),48,86),["puckHandling"]=C(basis-5+J(),42,82),["endurance"]=C(basis-2+J(),48,85)};
        if(pos=="D")
        {
            bool off=archetype<.38;return new JsonObject{["skating"]=C(basis+J()+(off?4:0),50,88),["shooting"]=C(basis-5+J()+(off?5:-3),45,85),["passing"]=C(basis+J()+(off?4:-2),48,88),["puckControl"]=C(basis+J()+(off?4:-3),48,88),["checking"]=C(basis+J()+(off?-2:5),48,88),["defense"]=C(basis+2+J()+(off?-2:5),50,90)};
        }
        bool sniper=archetype<.34,playmaker=!sniper&&archetype<.68;
        return new JsonObject{["skating"]=C(basis+2+J(),52,90),["shooting"]=C(basis+J()+(sniper?6:playmaker?-2:0),48,90),["passing"]=C(basis+J()+(playmaker?6:sniper?-1:1),48,90),["puckControl"]=C(basis+J()+(sniper||playmaker?4:0),48,90),["checking"]=C(basis-3+J()+(!sniper&&!playmaker?5:0),44,86),["defense"]=C(basis-3+J()+(!sniper&&!playmaker?6:-2),44,86)};
    }
    /// <summary>Creates players, two-round draft and automatically advances AI picks to the user.</summary>
    public static JsonObject Create(JsonObject state,IReadOnlyList<string> worstFirst,NamePools names,Func<double> random,Func<double,string>? idSuffix=null)
    {
        idSuffix??=Base36Prefix;int count=Math.Max(48,worstFirst.Count*2+8);var players=O(state["players"]);var teams=O(state["teams"]);var user=teams[S(state,"userTeamId")!] as JsonObject;
        int scouting=(int)Math.Clamp(user?["facilities"] is JsonObject sf?N(sf,"scouting",1):1,1,5),academy=(int)(user?["facilities"] is JsonObject af?N(af,"academy",1):1);int spread=new[]{5,4,3,2,1}[scouting-1];
        var used=players.Select(e=>e.Value).OfType<JsonObject>().Select(p=>S(p,"name")).ToHashSet();var prospects=new List<JsonObject>();var positions=new[]{"C","LW","RW","D","D","C","LW","RW","D","G"};
        int Rand(int lo,int hi)=>lo+(int)Math.Floor(random()*(hi-lo+1));string Pick(string[] list)=>list[(int)Math.Floor(random()*list.Length)];
        var intl=O(names.Data["INTL"]).ToArray();
        for(int i=0;i<count;i++)
        {
            string pos=positions[i%positions.Length],country="Россия",school=Pick(names.List("JUNIOR_SCHOOLS"));string[] first=names.List("RU_FIRST"),last=names.List("RU_LAST");double nation=random();
            if(nation<.86&&nation>=.77){country="Беларусь";school=names.Text("JUNIOR_SCHOOL_BY");first=names.List("BY_FIRST");last=names.List("BY_LAST");}
            else if(nation>=.86&&nation<.94){country="Казахстан";school=names.Text("JUNIOR_SCHOOL_KZ");first=names.List("KZ_FIRST");last=names.List("KZ_LAST");}
            else if(nation>=.94){var entry=intl[(int)Math.Floor(random()*intl.Length)];country=entry.Key;var pool=O(entry.Value);first=A(pool["first"]).Select(x=>x!.GetValue<string>()).ToArray();last=A(pool["last"]).Select(x=>x!.GetValue<string>()).ToArray();school=names.Text("JUNIOR_SCHOOL_ABROAD");}
            string MakeName()=>Pick(first)+" "+Pick(last);string name=MakeName();for(int tries=0;used.Contains(name)&&tries<30;tries++)name=MakeName();if(used.Contains(name))name+=" мл.";used.Add(name);
            int age=i<10?Rand(17,18):Rand(17,19),basis,potential;string tag;
            if(i<5){basis=Rand(67,73);potential=Rand(85,92);tag="Топ-проспект";}
            else if(i<16){basis=Rand(64,70);potential=Rand(80,87);tag=basis>=68?"Готов к Лиге":"Топ-проспект";}
            else if(i%7==0){basis=Rand(59,64);potential=Rand(81,88);tag="Тёмная лошадка";}
            else{basis=Rand(60,67);potential=Rand(74,83);tag=basis>=66?"Готов к Лиге":"Выпускник МХЛ";}
            potential=Math.Max(potential,basis+4);var skills=Skills(pos,basis,random(),random);string id=$"jr-s{(int)N(state,"seasonNumber")+1}-{i+1}-{idSuffix(random())}";
            var p=new JsonObject{["id"]=id,["name"]=name,["position"]=pos,["age"]=age,["height"]=pos=="D"?Rand(183,196):pos=="G"?Rand(184,195):Rand(176,192),["weight"]=pos=="D"?Rand(82,96):Rand(75,91),["number"]=Rand(11,97),["country"]=country,["hand"]=random()<.68?"L":"R",["overall"]=60,["potential"]=potential,["skills"]=skills,["contract"]=new JsonObject{["salary"]=0,["years"]=0},["injury"]=null,["morale"]=Rand(74,86),["teamId"]=null,["stats"]=CareerStatistics.EmptyStats(),["history"]=new JsonArray()};
            if(user!=null&&academy>=2&&(i==6||i==18)){school=$"Академия «{S(user,"name")}»";potential=Math.Clamp(potential+(academy-1),72,94);}
            double overall=Overall(p);p["overall"]=overall;p["potential"]=Math.Max(potential,overall+3);p["trainingPlan"]=YouthDevelopment.Recommend(p);players[id]=p;
            int lo=Rand(Math.Min(1,spread),spread),hi=Rand(Math.Min(1,spread),spread);double fuzzLo=Math.Clamp(N(p,"potential")-lo,overall,95),fuzzHi=Math.Clamp(N(p,"potential")+hi,fuzzLo+Math.Min(2,spread),96),score=overall*.55+N(p,"potential")*.45;
            string grade=score>=78?"A+":score>=74?"A":score>=70?"B+":score>=67?"B":"C+";
            prospects.Add(new JsonObject{["id"]=id,["tag"]=tag,["grade"]=grade,["potRange"]=new JsonArray(fuzzLo,fuzzHi),["school"]=school});
        }
        var sorted=prospects.OrderByDescending(x=>{var p=O(players[S(x,"id")!]);return N(p,"overall")*.52+N(p,"potential")*.48;});var arr=new JsonArray();foreach(var meta in sorted)arr.Add(meta);
        var order=new JsonArray();foreach(string id in worstFirst)order.Add(id);var draft=new JsonObject{["rounds"]=2,["pickIndex"]=0,["order"]=order,["prospects"]=arr,["picks"]=new JsonArray(),["completed"]=false};
        JuniorDraft.AdvanceAiToUser(state,draft);return draft;
    }
}
