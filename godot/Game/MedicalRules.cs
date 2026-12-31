using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace HockeyManagerSimulator.Game;

/// <summary>Injury, LTIR and facility rules from medical.ts. Match integration is separate.</summary>
public static class MedicalRules
{
    public const int LtirMinDays=14, PlayThroughMaxDays=6, FacilityMaxLevel=5;
    public sealed record Injury(string Name,int Days,int TotalDays,string Severity,int? DaySustained=null);
    public sealed record Health(Injury? Injury,bool InLtir=false,bool PlayingThroughInjury=false);
    public sealed record Facilities(int Medical,int Academy,int Arena,int Scouting);
    private sealed record Template(string Name,string Severity,int Min,int Max,bool GoalieOnly=false,bool SkaterOnly=false);
    private static readonly Template[] Templates={
        new("Ушиб верхней части тела","minor",3,6),new("Микротравма паха","minor",4,7),new("Ушиб голеностопа","minor",3,6,SkaterOnly:true),new("ОРВИ / вирусная инфекция","minor",3,5),new("Спазм мышц спины","minor",4,7),
        new("Растяжение связок колена","moderate",10,20),new("Растяжение приводящей мышцы","moderate",9,17),new("Сотрясение мозга","moderate",10,18,SkaterOnly:true),new("Травма кисти","moderate",11,21,SkaterOnly:true),new("Растяжение паховых колец","moderate",10,19,GoalieOnly:true),new("Подвывих плеча","moderate",12,21),
        new("Надрыв боковой связки колена","severe",25,46),new("Перелом пальца / кисти","severe",24,42,SkaterOnly:true),new("Травма мениска","severe",28,50),new("Разрыв мышцы задней поверхности бедра","severe",24,44)
    };
    private static int Round(double n)=>(int)Math.Floor(n+.5);
    private static JsonElement Member(JsonElement e,string k)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(k,out var x)?x:default;
    private static double Number(JsonElement e) => e.ValueKind switch {
        JsonValueKind.Number=>e.GetDouble(),JsonValueKind.Null=>0,JsonValueKind.True=>1,JsonValueKind.False=>0,
        JsonValueKind.String=>string.IsNullOrWhiteSpace(e.GetString())?0:double.TryParse(e.GetString(),NumberStyles.Float,CultureInfo.InvariantCulture,out double n)?n:double.NaN,
        _=>double.NaN
    };
    private static string JsString(JsonElement e)=>e.ValueKind switch {JsonValueKind.String=>e.GetString()??"",JsonValueKind.Number=>e.ToString(),JsonValueKind.True=>"true",JsonValueKind.False=>"false",JsonValueKind.Object=>"[object Object]",JsonValueKind.Array=>string.Join(",",e.EnumerateArray().Select(JsString)),_=>""};
    public static string SeverityOfDays(double days)=>days>=22?"severe":days>=8?"moderate":"minor";
    public static Injury? NormalizeInjury(JsonElement raw)
    {
        if(raw.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))return null;
        double rawDays=Number(Member(raw,"days")),rawGames=Number(Member(raw,"games"));int days;
        if(double.IsFinite(rawDays)&&rawDays>0)days=Math.Max(1,Round(rawDays));else if(double.IsFinite(rawGames)&&rawGames>0)days=Math.Max(1,Round(rawGames*2.5));else return null;
        double totalRaw=Number(Member(raw,"totalDays"));int total=double.IsFinite(totalRaw)&&totalRaw>=days?Round(totalRaw):days;
        var sev=Member(raw,"severity");string severity=sev.ValueKind==JsonValueKind.String&&(sev.GetString() is "minor" or "moderate" or "severe")?sev.GetString()!:SeverityOfDays(total);
        double day=Number(Member(raw,"daySustained"));int? sustained=double.IsFinite(day)?Round(day):null;
        var name=Member(raw,"name");string text=JsString(name);if(name.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined or JsonValueKind.False || text=="" || (name.ValueKind==JsonValueKind.Number&&Number(name)==0))text="Травма";
        return new Injury(text,days,total,severity,sustained);
    }
    public static string DaysWord(double days)
    {
        int abs=Math.Abs(Round(days)),mod100=abs%100,mod10=abs%10;
        return mod100 is >=11 and <=19?"дней":mod10==1?"день":mod10 is >=2 and <=4?"дня":"дней";
    }
    public static string FormatInjuryDays(double days,bool shortForm=false) {int d=Math.Max(1,Round(days));return shortForm?$"{d} дн.":$"{d} {DaysWord(d)}";}
    public static string InjuryReturnDate(int dayNow,double daysLeft,int regularSeasonDays,string season)
    {
        int count=Math.Max(1,regularSeasonDays),day=Math.Max(0,dayNow),offset=day<count?day:count+1+(day-count)*2;
        return new DateTime(SeasonSchedule.CalendarYear(SeasonSchedule.StartYear(season)),9,1).AddDays(offset+Math.Max(1,Round(daysLeft))).ToString("d MMM",CultureInfo.GetCultureInfo("ru-RU")).TrimEnd('.');
    }
    public static string SeverityLabel(string? s)=>s=="severe"?"тяжёлая":s=="moderate"?"средняя":"лёгкая";
    public static bool IsUnavailable(Health? p,string? phase=null)=>p==null||p.InLtir||(p.Injury!=null&&!(phase=="playoffs"&&p.PlayingThroughInjury&&p.Injury.Days<=PlayThroughMaxDays));
    public static bool IsPlayingHurt(Health? p,string? phase=null)=>p!=null&&phase=="playoffs"&&p.Injury!=null&&!p.InLtir&&p.PlayingThroughInjury&&p.Injury.Days<=PlayThroughMaxDays;
    public static bool CanPlaceInLtir(Health? p)=>p!=null&&p.Injury!=null&&!p.InLtir&&(p.Injury.Days>=LtirMinDays||p.Injury.TotalDays>=LtirMinDays);
    public static bool IsLtirCapExempt(Health? p)=>p?.InLtir??false;
    public static bool CanPlayThroughInjury(Health? p,string phase)=>p!=null&&phase=="playoffs"&&p.Injury!=null&&!p.InLtir&&p.Injury.Days<=PlayThroughMaxDays;
    public static int? FacilityUpgradeCost(double currentLevel)=>currentLevel>=5?null:new[]{80_000_000,145_000_000,230_000_000,340_000_000}[Math.Clamp(Round(currentLevel),1,4)-1];
    public static Facilities DefaultFacilities(double budget)
    {bool rich=budget>=1_750_000_000,mid=budget>=1_400_000_000;return new(rich?2:1,mid?2:1,rich?2:1,mid?2:1);}
    public static Facilities EnsureFacilities(JsonElement team)
    {
        var f=Member(team,"facilities");if(f.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined or JsonValueKind.False)return DefaultFacilities(Number(Member(team,"budget")));
        int Level(string k){double n=Number(Member(f,k));return Math.Clamp(Round(double.IsFinite(n)&&n!=0?n:1),1,5);}
        return new(Level("medical"),Level("academy"),Level("arena"),Level("scouting"));
    }
    private static int Level(int level)=>Math.Clamp(level,1,5)-1;
    public static double MedicalDurationMult(int level=1)=>new[]{1.0,.92,.85,.78,.72}[Level(level)];
    public static double MedicalRiskMult(int level=1)=>new[]{1.0,.94,.88,.83,.78}[Level(level)];
    public static int MedicalGoalieRestRecovery(int level=1)=>new[]{11,12,14,15,17}[Level(level)];
    public static double AcademyXpMult(int level=1)=>new[]{1.0,1.08,1.16,1.24,1.32}[Level(level)];
    public static int ScoutingMaxSpread(int level=1)=>new[]{5,4,3,2,1}[Level(level)];
    public static double ScoutingDemandMult(int level=1)=>new[]{1.0,.99,.98,.97,.955}[Level(level)];
    public static int ComputeHomeGateRevenue(int arenaLevel=1,bool playoff=false,bool weekend=false,double awayPoints=0)
    {
        int basis=new[]{4_200_000,5_400_000,6_800_000,8_300_000,10_000_000}[Level(arenaLevel)];
        return Round((basis+(awayPoints>=60?600_000:0))*(weekend?1.15:1.0)*(playoff?1.55:1.0)/100_000)*100_000;
    }
    public static Injury RollInjury(bool goalie,int medicalLevel,int currentDay,Func<double> random)
    {
        double r=random();string severity=r<.54?"minor":r<.88?"moderate":"severe";
        var pool=Templates.Where(t=>t.Severity==severity&&(goalie?!t.SkaterOnly:!t.GoalieOnly)).ToArray();
        int index=(int)Math.Floor(random()*pool.Length);var template=index>=0&&index<pool.Length?pool[index]:Templates[0];
        int raw=template.Min+(int)Math.Floor(random()*(template.Max-template.Min+1));
        int days=Math.Max(2,Round(raw*MedicalDurationMult(medicalLevel)));
        return new Injury(template.Name,days,days,SeverityOfDays(days),currentDay);
    }
    public static int AllStarTargetDay(int regularDays)=>Math.Max(12,Math.Min(Math.Max(12,regularDays-8),Round(regularDays*.62)));
    public static int AllStarDay(IReadOnlyList<CalendarFiles.SeasonEvent>? events,int regularDays)=>events?.FirstOrDefault(e=>e.Type=="allstar")?.Day??AllStarTargetDay(regularDays);
}
