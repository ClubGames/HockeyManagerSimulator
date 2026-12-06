using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using HockeyManagerSimulator.Game;

if (args.Length != 1) throw new ArgumentException("Expected reference JSON path");
using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
var root = doc.RootElement;
var constants = root.GetProperty("constants");
double[] actualConstants = {ContractRules.UfaMinAge, ContractRules.MaxFarmReliefPerPlayer, ContractRules.FarmReliefShare,
    ContractRules.MaxFarmPlayers, ContractRules.WaiverExemptMaxAge, ContractRules.WaiverDays, SalaryCap.GraceDays,
    SalaryCap.BuyoutDeadCapShare, SalaryCap.GamesPerPointDeduction};
for (int i = 0; i < actualConstants.Length; i++) Check(constants[i].GetDouble(), actualConstants[i], "constant " + i);
var players = new Dictionary<string, ContractRules.Player>();
foreach (var item in root.GetProperty("players").EnumerateObject()) {
    var p = item.Value;
    var contract = p.GetProperty("contract");
    bool? twoWay = contract.TryGetProperty("twoWay", out var tw) ? tw.GetBoolean() : null;
    players[item.Name] = new ContractRules.Player(p.GetProperty("age").GetDouble(), p.GetProperty("overall").GetDouble(),
        contract.GetProperty("salary").GetDouble(), contract.GetProperty("years").GetDouble(), twoWay,
        p.GetProperty("inVhl").GetBoolean(), p.GetProperty("inLtir").GetBoolean());
}
int count = 0;
foreach (var item in root.GetProperty("calculated").EnumerateArray()) {
    string id = item.GetProperty("id").GetString()!;
    var p = players[id];
    Check(item.GetProperty("rfa").GetBoolean(), ContractRules.IsRfaEligibleAge(p.Age), id + " rfa");
    Check(item.GetProperty("tag").GetString(), ContractRules.PlayerStatusTag(p), id + " tag");
    Check(item.GetProperty("qualify").GetDouble(), ContractRules.QualifyingOfferSalary(p), id + " qualify");
    Check(item.GetProperty("compensation").GetDouble(), ContractRules.OfferSheetCompensation(p.Salary, p.Overall), id + " compensation");
    Check(item.GetProperty("nmc").GetBoolean(), ContractRules.CanHaveNoMoveClause(p), id + " nmc");
    Check(item.GetProperty("signTwoWay").GetBoolean(), ContractRules.CanSignTwoWay(p), id + " sign two way");
    Check(item.GetProperty("hasTwoWay").GetBoolean(), ContractRules.HasTwoWayContract(p), id + " two way");
    Check(item.GetProperty("exempt").GetBoolean(), ContractRules.IsWaiverExempt(p), id + " waiver exempt");
    Check(item.GetProperty("farmRelief").GetDouble(), ContractRules.FarmPlayerCapRelief(p), id + " farm relief");
    count++;
}
Check(false, ContractRules.HasTwoWayContract(null), "missing two way");
Check(0d, ContractRules.FarmPlayerCapRelief(null), "missing farm relief");
int teams = 0;
foreach (var item in root.GetProperty("teams").EnumerateArray()) {
    var ids = new List<string>();
    foreach (var id in item.GetProperty("ids").EnumerateArray()) ids.Add(id.GetString()!);
    double deadCap = item.GetProperty("deadCap").GetDouble();
    Check(item.GetProperty("active").GetInt32(), ContractRules.ActiveCount(ids, players), "active count");
    Check(item.GetProperty("farmCount").GetInt32(), ContractRules.FarmCount(ids, players), "farm count");
    Check(item.GetProperty("farmRelief").GetDouble(), ContractRules.TeamFarmCapRelief(ids, players), "team farm relief");
    Check(item.GetProperty("ltir").GetDouble(), SalaryCap.TeamLtirRelief(ids, players), "team ltir relief");
    Check(item.GetProperty("base").GetDouble(), SalaryCap.BasePayroll(ids, players), "base payroll");
    Check(item.GetProperty("baseOff").GetDouble(), SalaryCap.BasePayroll(ids, players, true), "offseason base");
    Check(item.GetProperty("effective").GetDouble(), SalaryCap.EffectivePayroll(ids, players, deadCap), "effective payroll");
    Check(item.GetProperty("effectiveOff").GetDouble(), SalaryCap.EffectivePayroll(ids, players, deadCap, true), "offseason effective");
    teams++;
}
int finance = 0;
foreach (var item in root.GetProperty("finances").EnumerateArray()) {
    var record = item.GetProperty("record");
    Check(item.GetProperty("buyout").GetDouble(), SalaryCap.BuyoutDeadCap(item.GetProperty("salary").GetDouble()), "buyout");
    Check(item.GetProperty("fine").GetDouble(), SalaryCap.DailyFine(item.GetProperty("excess").GetDouble()), "fine");
    Check(item.GetProperty("points").GetDouble(), SalaryCap.RecomputePoints(record.GetProperty("w").GetDouble(), record.GetProperty("otw").GetDouble(),
        record.GetProperty("sow").GetDouble(), record.GetProperty("otl").GetDouble(), record.GetProperty("sol").GetDouble(), record.GetProperty("capPenaltyPoints").GetDouble()), "points");
    finance++;
}
Console.WriteLine($"Contract/cap parity: {count} players, {teams} teams, {finance} finance cases passed.");

static void Check<T>(T expected, T actual, string label) {
    if (!Equals(expected, actual)) throw new Exception($"{label}: expected {expected}, got {actual}");
}
