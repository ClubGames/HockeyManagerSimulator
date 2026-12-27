using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

// Read-only subset of Club: no roster, LTIR or upgrade mutations.
internal partial class LegacyClubPanel : VBoxContainer
{
    private sealed record Patient(string Id,string Name,MedicalRules.Injury? Injury,bool InLtir,bool Playing);
    private readonly JsonElement _team;
    private readonly string _season,_phase;
    private readonly int? _day;
    private readonly int _regularDays;
    private readonly List<Patient> _patients=new();
    private readonly bool _missingHealth;
    private readonly MedicalRules.Facilities? _facilities;
    private readonly long? _budget;
    private readonly double? _clubCap, _leagueCap;
    private readonly CapManagement.Summary? _cap;
    private readonly JsonElement _players;
    internal event Action<string>? PlayerRequested;
    internal LegacyClubPanel(JsonElement state)
    {
        var teams=Member(state,"teams");_team=Member(teams,GetText(state,"userTeamId",""));_season=GetText(Member(state,"league"),"season","");_phase=GetText(state,"phase","");_day=Int(state,"day");_budget=Long(_team,"budget");_clubCap=LegacyCapData.ClubCap(state);_leagueCap=LegacyCapData.LeagueCap(state);
        var fac=Member(_team,"facilities");
        if(fac.ValueKind==JsonValueKind.Object || (_budget.HasValue && fac.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined))
            _facilities=MedicalRules.EnsureFacilities(_team);
        var schedule=Member(state,"schedule");int regular=0;
        if(schedule.ValueKind==JsonValueKind.Array)foreach(var day in schedule.EnumerateArray())
        {
            if(day.ValueKind==JsonValueKind.Array && day.EnumerateArray().Any(g=>GetText(g,"kind","")=="playoff")) {break;}
            regular++;if(regular>=5000)break;
        }
        _regularDays=regular;
        var players=Member(state,"players");_players=players;_cap=LegacyCapData.Read(state);var ids=Member(_team,"players");bool missing=false;
        if(ids.ValueKind==JsonValueKind.Array&&players.ValueKind==JsonValueKind.Object)
        {
            foreach(var idNode in ids.EnumerateArray().Take(2000))
            {
                if(idNode.ValueKind!=JsonValueKind.String){missing=true;continue;}
                string id=idNode.GetString()??"";var p=Member(players,id);
                if(p.ValueKind!=JsonValueKind.Object){missing=true;continue;}
                var raw=Member(p,"injury");if(raw.ValueKind==JsonValueKind.Undefined)missing=true;
                bool inLtir=Bool(p,"inLtir"),playing=Bool(p,"playingThroughInjury");
                MedicalRules.Injury? injury=null;
                if(raw.ValueKind==JsonValueKind.Object)
                {
                    // A pathological date/number must not crash a read-only preview of an untrusted file.
                    double? n=raw.TryGetProperty("days",out var d)&&d.ValueKind==JsonValueKind.Number&&d.TryGetDouble(out var x)?x:null;
                    double? games=raw.TryGetProperty("games",out var ga)&&ga.ValueKind==JsonValueKind.Number&&ga.TryGetDouble(out var gx)?gx:null;
                    if((n.HasValue&&Math.Abs(n.Value)>5000)||(games.HasValue&&Math.Abs(games.Value)>2000))missing=true;
                    else { injury=MedicalRules.NormalizeInjury(raw);if(injury==null)missing=true; }
                }
                else if(raw.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined))missing=true;
                if(injury!=null||inLtir)_patients.Add(new Patient(id,GetText(p,"name",id),injury,inLtir,playing));
            }
        }
        else missing=true;
        _missingHealth=missing;
        // Stable ordering matches Club.tsx for equal remaining days.
        _patients=_patients.OrderByDescending(p=>p.Injury?.Days??0).ToList();
    }
    public override void _Ready()
    {
        Name="ClubView";SizeFlagsHorizontal=SizeFlags.ExpandFill;AddThemeConstantOverride("separation",10);
        AddChild(Label("КЛУБ · "+GetText(_team,"name"),20,Text,true));
        AddChild(Label("Финансы, бюджет зарплат игроков (превышение уходит в долг), инфраструктура и лазарет клуба.",12,Ice));
        int metricCols=DisplayServer.WindowGetSize().X>=760?3:2;
        var summary=PanelBox(this,"Состояние клуба");summary.Name="ClubSummary";
        var sGrid=new GridContainer{Columns=metricCols,SizeFlagsHorizontal=SizeFlags.ExpandFill};sGrid.AddThemeConstantOverride("h_separation",8);sGrid.AddThemeConstantOverride("v_separation",8);summary.AddChild(sGrid);
        sGrid.AddChild(CareerChrome.Stat("Бюджет",CareerChrome.StatValue(Money(_budget),Good),""));
        sGrid.AddChild(CareerChrome.Stat("Касса сезона",CareerChrome.StatValue(Money(Long(_team,"seasonGateRevenue")),Ice),""));
        sGrid.AddChild(CareerChrome.Stat("Лазарет / ДСБТ",CareerChrome.StatValue($"{_patients.Count}",_patients.Count>0?Gold:Text),_missingHealth?"неполные данные":""));
        var cap=PanelBox(this,"Потолок зарплат");cap.Name="CapPanel";
        if(_cap==null)cap.AddChild(Label("Недостаточно данных для расчёта ФОТ",12,Muted));
        else
        {
            string Amount(double n)=>n.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
            var bar=new ProgressBar{MinValue=0,MaxValue=Math.Max(1,_cap.Cap),Value=Math.Clamp(_cap.TotalPayroll,0,_cap.Cap),ShowPercentage=false,CustomMinimumSize=new Vector2(0,8),SizeFlagsHorizontal=SizeFlags.ExpandFill};
            bar.AddThemeStyleboxOverride("background",UiTheme.Flat(new Color(1,1,1,.08f),2,0,0));
            bar.AddThemeStyleboxOverride("fill",UiTheme.Flat(_cap.Over?Accent:_cap.TotalPayroll>_cap.Cap*0.9?Gold:Good,2,0,0));
            cap.AddChild(bar);
            var cGrid=new GridContainer{Columns=metricCols,SizeFlagsHorizontal=SizeFlags.ExpandFill};cGrid.AddThemeConstantOverride("h_separation",8);cGrid.AddThemeConstantOverride("v_separation",6);cap.AddChild(cGrid);
            cGrid.AddChild(CareerChrome.Stat("ФОТ",CareerChrome.StatValue(Amount(_cap.TotalPayroll),_cap.Over?Accent:Text),""));
            bool hasClubCap=_clubCap is double;
            double shownLimit=_clubCap??_cap.Cap;
            double diff=shownLimit-_cap.TotalPayroll;
            bool over=diff<0;
            cGrid.AddChild(CareerChrome.Stat(hasClubCap?"Бюджет на игроков":"Потолок лиги",CareerChrome.StatValue(Amount(shownLimit),Muted),hasClubCap&&_leagueCap is double lc&&lc>0&&Math.Abs(lc-shownLimit)>=1?$"лига {Amount(lc)}":""));
            cGrid.AddChild(CareerChrome.Stat(over?(hasClubCap?"Долг по з/п":"Превышение"):"Свободно",CareerChrome.StatValue((over&&hasClubCap?"−":"")+Amount(Math.Abs(diff)),over?Accent:Good),""));
            cap.AddChild(Label($"База: {Amount(_cap.BasePayroll)} · льгота фарма: {Amount(_cap.VhlRelief)} · ДСБТ: {Amount(_cap.LtirRelief)} · мёртвые деньги: {Amount(_cap.DeadCap)}",12,Muted));
            if(_cap.Over)cap.AddChild(Label($"Потенциальный штраф: {Amount(_cap.DailyFine)} / день",12,Accent));
            string blocked=string.Join(", ",_cap.SuspendedIds.Select(id=>GetText(Member(_players,id),"name",id)));
            cap.AddChild(Label($"Блокировка: {(_cap.SanctionsActive?"действует":"нет")} · льготных дней: {_cap.GraceDaysLeft} · отстранены: {(blocked.Length>0?blocked:"—")}",12,Muted));
            cap.AddChild(Label($"Дней нарушения: {_cap.ViolationDays} · матчей: {_cap.ViolationGames} · снято очков: {_cap.PointsDeducted} · уплачено штрафов: {Amount(_cap.FinesTotal)}",12,Muted));
        }
        var facility=PanelBox(this,"Инфраструктура клуба");facility.Name="FacilityPanel";
        if(_facilities==null)facility.AddChild(Label("Нет данных об инфраструктуре или бюджете",12,Muted));
        else
        {
            if(Member(_team,"facilities").ValueKind!=JsonValueKind.Object)facility.AddChild(Label("Уровни рассчитаны из бюджета по правилу оригинала; файл не изменён.",12,Muted));
            Facility(facility,"Медицинский центр и реабилитация",_facilities.Medical,$"Срок травм −{Math.Floor((1-MedicalRules.MedicalDurationMult(_facilities.Medical))*100+.5)}%, риск −{Math.Floor((1-MedicalRules.MedicalRiskMult(_facilities.Medical))*100+.5)}%, отдых вратарей +{MedicalRules.MedicalGoalieRestRecovery(_facilities.Medical)}/день");
            Facility(facility,"Академия и штаб развития",_facilities.Academy,$"Прогресс U23 ×{MedicalRules.AcademyXpMult(_facilities.Academy):F2} · потенциал +{_facilities.Academy-1}");
            Facility(facility,"Домашняя арена и коммерция",_facilities.Arena,$"Пример кассы домашнего матча: {Money(MedicalRules.ComputeHomeGateRevenue(_facilities.Arena,_phase=="playoffs",false,50))}");
            Facility(facility,"Скаутское бюро и видеоаналитика",_facilities.Scouting,$"Разброс потенциала ±{MedicalRules.ScoutingMaxSpread(_facilities.Scouting)} · множитель запросов {MedicalRules.ScoutingDemandMult(_facilities.Scouting):0.000}");
        }
        var medical=PanelBox(this,"Медицинский бюллетень и список ДСБТ");medical.Name="MedicalPanel";
        if(_patients.Count==0)medical.AddChild(Label(_missingHealth?"Нет доступных данных о травмах":"В лазарете клуба пусто",12,Muted));
        foreach(var p in _patients)
        {
            string text=p.Name+(p.InLtir?" · ДСБТ":"")+(p.Playing?" · на уколах":"");
            if(p.Injury!=null)
            {
                string until="";int year=SeasonSchedule.StartYear(_season);
                if(_day is >=0 and <=5000 && p.Injury.Days is >=1 and <=5000 && year is >=100 and <=9900)
                    until=" · возвращение ~"+MedicalRules.InjuryReturnDate(_day.Value,p.Injury.Days,_regularDays,_season);
                text+=$"\n{p.Injury.Name} · {MedicalRules.SeverityLabel(p.Injury.Severity)} · {MedicalRules.FormatInjuryDays(p.Injury.Days)}{until}";
            }
            else text+="\nТекущая травма не указана";
            var label=Label(text,12,p.Injury!=null?Ice:Muted);label.Name="Patient_"+p.Id;label.SizeFlagsHorizontal=SizeFlags.ExpandFill;
            if(PlayerRequested!=null)
            {
                var pRow=new HBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};pRow.AddThemeConstantOverride("separation",8);medical.AddChild(pRow);
                pRow.AddChild(label);
                string pid=p.Id;var cardBtn=Button("Карточка");cardBtn.Name="PatientCard_"+p.Id;cardBtn.CustomMinimumSize=new Vector2(0,32);cardBtn.SizeFlagsVertical=SizeFlags.ShrinkCenter;cardBtn.Pressed+=()=>PlayerRequested?.Invoke(pid);pRow.AddChild(cardBtn);
            }
            else medical.AddChild(label);
        }
    }
    private static void Facility(VBoxContainer parent,string title,int level,string effect)
    {
        var card=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};
        card.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(1,1,1,.028f),3,11,9,new Color(1,1,1,.06f),1));parent.AddChild(card);
        var row=new VBoxContainer();row.AddThemeConstantOverride("separation",5);card.AddChild(row);
        var head=new HBoxContainer();head.AddThemeConstantOverride("separation",8);row.AddChild(head);
        head.AddChild(Label(title.ToUpperInvariant(),13,Text,true));
        var dots=new HBoxContainer{SizeFlagsVertical=SizeFlags.ShrinkCenter};dots.AddThemeConstantOverride("separation",3);head.AddChild(dots);
        for(int i=0;i<MedicalRules.FacilityMaxLevel;i++)
        {
            var d=new Panel{CustomMinimumSize=new Vector2(10,6),MouseFilter=Control.MouseFilterEnum.Ignore};
            d.AddThemeStyleboxOverride("panel",UiTheme.Flat(i<level?Ice:new Color(1,1,1,.14f),1,0,0));dots.AddChild(d);
        }
        row.AddChild(Label(effect,12,Muted));
        int? cost=MedicalRules.FacilityUpgradeCost(level);
        var foot=new HBoxContainer();row.AddChild(foot);
        foot.AddChild(Chip($"УР. {level}/{MedicalRules.FacilityMaxLevel}",Ice,10));
        foot.AddChild(new Control{SizeFlagsHorizontal=SizeFlags.ExpandFill});
        foot.AddChild(Chip(cost.HasValue?$"Апгрейд: {Money(cost.Value)}":"МАКСИМУМ",cost.HasValue?Gold:Good,10));
    }
    internal void VerifyReference(JsonElement expected)
    {
        var cap=expected.GetProperty("cap");
        if(_cap==null||_cap.TotalPayroll!=cap.GetProperty("totalPayroll").GetDouble()||_cap.Excess!=cap.GetProperty("excess").GetDouble()||_cap.SanctionsActive!=cap.GetProperty("sanctionsActive").GetBoolean()||!_cap.SuspendedIds.SequenceEqual(cap.GetProperty("suspendedIds").EnumerateArray().Select(x=>x.GetString()))||FindChild("CapPanel",true,false)==null)throw new Exception("Club cap differs");
        var fac=expected.GetProperty("facility");
        if(_facilities==null||_facilities.Medical!=fac.GetProperty("medical").GetInt32()||_facilities.Academy!=fac.GetProperty("academy").GetInt32()||_facilities.Arena!=fac.GetProperty("arena").GetInt32()||_facilities.Scouting!=fac.GetProperty("scouting").GetInt32())throw new Exception("Club facility levels differ");
        if(MedicalRules.ComputeHomeGateRevenue(_facilities.Arena,_phase=="playoffs",false,50)!=expected.GetProperty("gate").GetInt32())throw new Exception("Club revenue estimate differs");
        if(!_patients.Select(p=>p.Id).SequenceEqual(expected.GetProperty("patients").EnumerateArray().Select(x=>x.GetString())))throw new Exception("Club medical list differs");
        if(FindChild("FacilityPanel",true,false)==null||FindChild("MedicalPanel",true,false)==null)throw new Exception("Club panels missing");
    }
}
