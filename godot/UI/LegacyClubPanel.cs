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
    private readonly CapManagement.Summary? _cap;
    private readonly JsonElement _players;
    internal LegacyClubPanel(JsonElement state)
    {
        var teams=Member(state,"teams");_team=Member(teams,GetText(state,"userTeamId",""));_season=GetText(Member(state,"league"),"season","");_phase=GetText(state,"phase","");_day=Int(state,"day");_budget=Long(_team,"budget");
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
        AddChild(Label("Только просмотр сохранения. Улучшения, перевод в ДСБТ и игровое время пока недоступны.",12,Ice));
        var summary=PanelBox(this,"Состояние клуба");summary.Name="ClubSummary";
        summary.AddChild(Label($"Бюджет: {Money(_budget)} · касса за сезон: {Money(Long(_team,"seasonGateRevenue"))}",13));
        summary.AddChild(Label($"Лазарет и ДСБТ: {_patients.Count} игроков"+(_missingHealth?" · данные неполны":""),12,Muted));
        var cap=PanelBox(this,"Потолок зарплат");cap.Name="CapPanel";
        if(_cap==null)cap.AddChild(Label("Недостаточно данных для расчёта ФОТ",12,Muted));
        else
        {
            string Amount(double n)=>n.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
            cap.AddChild(Label($"ФОТ: {Amount(_cap.TotalPayroll)} · потолок: {Amount(_cap.Cap)} · запас: {Amount(_cap.Space)}",13));
            cap.AddChild(Label($"База: {Amount(_cap.BasePayroll)} · льгота фарма: {Amount(_cap.VhlRelief)} · ДСБТ: {Amount(_cap.LtirRelief)} · мёртвые деньги: {Amount(_cap.DeadCap)}",12,Muted));
            cap.AddChild(Label(_cap.Over?$"Превышение: {Amount(_cap.Excess)} · потенциальный штраф: {Amount(_cap.DailyFine)} / день":"Превышения нет",12,_cap.Over?Ice:Muted));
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
            var label=Label(text,12,p.Injury!=null?Ice:Muted);label.Name="Patient_"+p.Id;medical.AddChild(label);
        }
    }
    private static void Facility(VBoxContainer parent,string title,int level,string effect)
    {
        var row=new VBoxContainer();parent.AddChild(row);row.AddChild(Label($"{title} · ур. {level}/{MedicalRules.FacilityMaxLevel}",14,Text,true));
        row.AddChild(Label(effect,12,Muted));int? cost=MedicalRules.FacilityUpgradeCost(level);
        row.AddChild(Label(cost.HasValue?$"Стоимость следующего уровня: {Money(cost.Value)}":"Максимальный уровень",12,Ice));row.AddChild(new HSeparator());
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
