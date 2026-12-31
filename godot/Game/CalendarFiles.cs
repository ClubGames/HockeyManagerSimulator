using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace HockeyManagerSimulator.Game;

/// <summary>Dates, mod calendar events, and schedule-file validation from game/schedule.ts.</summary>
public static class CalendarFiles
{
    public sealed record CalendarEvent(string Type, string Title, string? Note, string From, string To, string Date, bool? Enabled = null, JsonObject? Config = null);
    public sealed record SeasonEvent(string Type, string Title, string? Note, int From, int To, int Day, int Index, bool? Enabled = null, JsonObject? Config = null);
    public sealed record EventsResult(List<CalendarEvent>? Events, List<string> Warnings);
    public sealed record ParsedSchedule(List<List<SeasonSchedule.Game>> Days, int NextId, int? GamesPerTeam, List<string> Warnings);
    private static JsonElement Prop(JsonElement e,string key)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)?v:default;
    private static string? Str(JsonElement e)=>e.ValueKind==JsonValueKind.String?e.GetString():null;
    private static string JsString(JsonElement e) => e.ValueKind switch {
        JsonValueKind.Undefined => "undefined", JsonValueKind.Null => "null", JsonValueKind.String => e.GetString()??"",
        JsonValueKind.True=>"true", JsonValueKind.False=>"false", JsonValueKind.Object=>"[object Object]", JsonValueKind.Array=>string.Join(",",e.EnumerateArray().Select(x=>x.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined?"":JsString(x))), _=>e.ToString()
    };
    private static string OrEmpty(JsonElement e)=>e.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null?"":JsString(e);
    private static int Round(double n)=>(int)Math.Floor(n+.5);
    public static int? DateToDay(string? value,string season="2025/26")
    {
        var m=Regex.Match((value??"").Trim(),@"^(\d{4})-(\d{1,2})-(\d{1,2})$");
        if(!m.Success)return null;
        int y=int.Parse(m.Groups[1].Value),mo=int.Parse(m.Groups[2].Value),d=int.Parse(m.Groups[3].Value);
        if(mo<1||mo>12||d<1)return null;
        y=SeasonSchedule.CalendarYear(y);
        if(d>DateTime.DaysInMonth(y,mo))return null;
        var date=new DateTime(y,mo,d); var start=new DateTime(SeasonSchedule.CalendarYear(SeasonSchedule.StartYear(season)),9,1);
        return (int)(date-start).TotalDays;
    }
    public static string DayToDate(int day,string season="2025/26") => new DateTime(SeasonSchedule.CalendarYear(SeasonSchedule.StartYear(season)),9,1).AddDays(day).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
    private static readonly Dictionary<string,string> Types=new(StringComparer.Ordinal) {
        ["break"]="break",["pause"]="break",["пауза"]="break",["allstar"]="allstar",["all-star"]="allstar",["asg"]="allstar",["матч звёзд"]="allstar",["матч звезд"]="allstar",
        ["deadline"]="deadline",["дедлайн"]="deadline",["freeze"]="freeze",["moratorium"]="freeze",["мораторий"]="freeze",["custom"]="custom",["event"]="custom",["событие"]="custom"
    };
    private static readonly Dictionary<string,string> Titles=new() { ["break"]="Пауза",["allstar"]="Матч звёзд",["deadline"]="Дедлайн обменов",["freeze"]="Мораторий на обмены",["custom"]="Событие" };
    public static EventsResult ParseEvents(JsonElement root,string season)
    {
        var warnings=new List<string>();var list=Prop(root,"events");
        if(list.ValueKind!=JsonValueKind.Array)return new EventsResult(null,warnings);
        string fileSeason=(Str(Prop(root,"season"))??"").Trim();
        if(fileSeason.Length>0&&SeasonSchedule.StartYear(fileSeason)!=SeasonSchedule.StartYear(season))
        { warnings.Add($"Календарь: события составлены на сезон {fileSeason}, а ростер — на {season}; используются даты игры");return new EventsResult(null,warnings); }
        var events=new List<CalendarEvent>(); int i=0;
        foreach(var e in list.EnumerateArray())
        {
            i++;string where=$"Календарь, событие №{i}";var rawType=Prop(e,"type");string typeName=OrEmpty(rawType).Trim().ToLowerInvariant();
            if(!Types.TryGetValue(typeName,out var type)) {warnings.Add($"{where}: неизвестный тип «{JsString(rawType)}» (break, allstar, deadline, freeze, custom)");continue;}
            var date=Prop(e,"date");var from=Prop(e,"from");if(from.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null) from=date;
            var to=Prop(e,"to");if(to.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null) to=from;
            bool bad=false;
            foreach(var value in new[]{date,from,to}) if(value.ValueKind!=JsonValueKind.Undefined && (value.ValueKind!=JsonValueKind.String||DateToDay(Str(value),"2000/01")==null))
            { warnings.Add($"{where}: дата «{JsString(value)}» не в формате ГГГГ-ММ-ДД");bad=true;break; }
            if(bad)continue;
            if(from.ValueKind==JsonValueKind.Undefined) {warnings.Add($"{where}: нет даты (date или from/to)");continue;}
            string fs=Str(from)!,ts=Str(to)!;int a=DateToDay(fs,season)!.Value,b=DateToDay(ts,season)!.Value;
            if(b<a) {warnings.Add($"{where}: конец {ts} раньше начала {fs}");continue;}
            if(a<0||b>400) {warnings.Add($"{where}: даты {fs}–{ts} вне сезона {season}");continue;}
            string ds=Str(date)??(type=="deadline"?ts:fs);
            if(type=="allstar"&&date.ValueKind==JsonValueKind.Undefined)ds=DayToDate(Round((a+b)/2.0),season);
            int day=DateToDay(ds,season)!.Value;
            if(day<a||day>b) {warnings.Add($"{where}: день {ds} вне промежутка {fs}–{ts}");continue;}
            string title=Str(Prop(e,"title"))?.Trim()??"";if(title.Length==0)title=Titles[type];string? note=Str(Prop(e,"note"))?.Trim();if(note=="")note=null;
            // Explicit null differs from absent: null is validated above, as in the source.
            if(type=="allstar"&&Prop(e,"from").ValueKind==JsonValueKind.Undefined&&Prop(e,"to").ValueKind==JsonValueKind.Undefined) {fs=DayToDate(day-1,season);ts=DayToDate(day+1,season);}
            var enabledEl=Prop(e,"enabled"); bool? enabled=enabledEl.ValueKind==JsonValueKind.True?true:enabledEl.ValueKind==JsonValueKind.False?false:null;
            var rawCfg=Prop(e,"config");
            JsonElement CfgPick(string k)=>rawCfg.ValueKind==JsonValueKind.Object&&rawCfg.TryGetProperty(k,out var cv)?cv:Prop(e,k);
            var cfg=new JsonObject();
            void StrCfg(string k){var v=CfgPick(k);if(v.ValueKind==JsonValueKind.String){var s=v.GetString()?.Trim();if(!string.IsNullOrEmpty(s))cfg[k]=s;}}
            void BoolCfg(string k){var v=CfgPick(k);if(v.ValueKind is JsonValueKind.True or JsonValueKind.False)cfg[k]=v.GetBoolean();}
            void IntCfg(string k,double? min=null,double? max=null){var v=CfgPick(k);if(v.ValueKind==JsonValueKind.Number&&v.TryGetDouble(out var n)&&double.IsFinite(n)&&(!min.HasValue||n>=min.Value)&&(!max.HasValue||n<=max.Value))cfg[k]=Round(n);}
            StrCfg("city");StrCfg("arena");
            var fmt=CfgPick("format");if(fmt.ValueKind==JsonValueKind.String&&(fmt.GetString()=="classic"||fmt.GetString()=="fourTeams"))cfg["format"]=fmt.GetString();
            var teamsEl=CfgPick("teams");if(teamsEl.ValueKind==JsonValueKind.Array){var tl=new JsonArray();foreach(var x in teamsEl.EnumerateArray())if(x.ValueKind==JsonValueKind.String){var xs=x.GetString()?.Trim();if(!string.IsNullOrEmpty(xs))tl.Add(xs);}if(tl.Count>0)cfg["teams"]=tl;}
            IntCfg("rosterSize",4,30);BoolCfg("skillsContest");BoolCfg("playable");
            IntCfg("mediaBonusPerPlayer",0);IntCfg("mvpBonus",0);IntCfg("budgetBonus");
            IntCfg("moraleBoost");IntCfg("fanBoost");IntCfg("fatigueRelief",0);IntCfg("injuryRecoveryDays",0);
            BoolCfg("tradeFreeze");
            var pm=CfgPick("playMode");if(pm.ValueKind==JsonValueKind.String&&pm.GetString() is "exhibition" or "miniTournament" or "classic" or "info")cfg["playMode"]=pm.GetString();
            events.Add(new CalendarEvent(type,title,note,fs,ts,ds,enabled,cfg.Count>0?cfg:null));
        }
        foreach(string t in new[]{"allstar","deadline","freeze"}) if(events.Count(e=>e.Type==t)>1)warnings.Add($"Календарь: событий «{t}» несколько — используется первое");
        return new EventsResult(events,warnings);
    }
    public static List<SeasonEvent>? EventsForSeason(IReadOnlyList<CalendarEvent>? events,string eventSeason,string season)
    {
        if(events==null)return null;int years=SeasonSchedule.StartYear(season)-SeasonSchedule.StartYear(eventSeason);
        int Shift(string iso) {
            var bits=iso.Split('-');int y=int.Parse(bits[0])+years,month=int.Parse(bits[1]),day=int.Parse(bits[2]);
            y=SeasonSchedule.CalendarYear(y);day=Math.Min(day,DateTime.DaysInMonth(y,month));
            return (int)(new DateTime(y,month,day)-new DateTime(SeasonSchedule.CalendarYear(SeasonSchedule.StartYear(season)),9,1)).TotalDays;
        }
        return events.Select((e,i)=>new SeasonEvent(e.Type,e.Title,e.Note,Shift(e.From),Shift(e.To),Shift(e.Date),i,e.Enabled,e.Config)).ToList();
    }
    public static List<(int From,int To)>? EventBreaks(IReadOnlyList<SeasonEvent>? events)=>events?.Where(e=>e.Type is "break" or "allstar").Select(e=>(e.From,e.To)).ToList();
    public static ParsedSchedule ParseSchedule(JsonElement root,IReadOnlyList<string> teamIds,string season,int firstId=1)
    {
        var list=root.ValueKind==JsonValueKind.Array?root:Prop(root,"games");
        if(list.ValueKind!=JsonValueKind.Array||list.GetArrayLength()==0)throw new FormatException("в календаре нет матчей (ожидается массив games)");
        string fileSeason=root.ValueKind==JsonValueKind.Array?"":(Str(Prop(root,"season"))??"").Trim();
        if(fileSeason.Length>0&&SeasonSchedule.StartYear(fileSeason)!=SeasonSchedule.StartYear(season))throw new FormatException($"календарь составлен на сезон {fileSeason}, а ростер — на {season}");
        var known=teamIds.ToHashSet();var byDay=new Dictionary<int,List<(string Home,string Away)>>();var counts=teamIds.ToDictionary(x=>x,_=>0);
        int index=0;
        foreach(var g in list.EnumerateArray())
        {
            index++;string where=$"матч №{index}",home=OrEmpty(Prop(g,"home")).Trim(),away=OrEmpty(Prop(g,"away")).Trim();
            if(!known.Contains(home))throw new FormatException($"{where}: неизвестный клуб «{home}»");
            if(!known.Contains(away))throw new FormatException($"{where}: неизвестный клуб «{away}»");
            if(home==away)throw new FormatException($"{where}: клуб «{home}» не может играть сам с собой");
            var date=Prop(g,"date");var day=DateToDay(OrEmpty(date),season);
            if(day==null)throw new FormatException($"{where}: дата «{JsString(date)}» не в формате ГГГГ-ММ-ДД");
            if(day<0)throw new FormatException($"{where}: дата {JsString(date)} раньше начала сезона (1 сентября)");
            if(day>400)throw new FormatException($"{where}: дата {JsString(date)} слишком далеко от начала сезона");
            if(!byDay.TryGetValue(day.Value,out var slate))byDay[day.Value]=slate=new();
            foreach(var other in slate)foreach(var t in new[]{home,away})if(other.Home==t||other.Away==t)throw new FormatException($"{where}: клуб «{t}» уже играет {JsString(date)}");
            slate.Add((home,away));counts[home]++;counts[away]++;
        }
        var declared=Prop(root,"days");double decl=double.NaN;
        if(declared.ValueKind==JsonValueKind.Number)decl=declared.GetDouble();else if(declared.ValueKind==JsonValueKind.Null)decl=0;else if(declared.ValueKind==JsonValueKind.String) { var str=Str(declared)!.Trim();decl=str.Length==0?0:double.TryParse(str,NumberStyles.Float,CultureInfo.InvariantCulture,out var n)?n:double.NaN; }
        else if(declared.ValueKind==JsonValueKind.True)decl=1;else if(declared.ValueKind==JsonValueKind.False)decl=0;
        int D=Math.Max(byDay.Keys.Max()+1,double.IsFinite(decl)?(int)Math.Min(400,Math.Floor(decl+.5)):0);int id=firstId;
        var days=new List<List<SeasonSchedule.Game>>();for(int d=0;d<D;d++)days.Add(byDay.GetValueOrDefault(d,new()).Select(g=>new SeasonSchedule.Game(id++,d,g.Home,g.Away)).ToList());
        var warnings=new List<string>();var idle=teamIds.Where(t=>counts[t]==0).ToArray();if(idle.Length>0)warnings.Add($"Календарь: нет матчей у клубов {string.Join(", ",idle)}");
        int? gp=counts.Values.Distinct().Count()==1?counts.Values.First():null;
        if(gp==null)warnings.Add($"Календарь: у клубов разное число матчей (от {counts.Values.Min()} до {counts.Values.Max()})");
        return new ParsedSchedule(days,id,gp,warnings);
    }
}
