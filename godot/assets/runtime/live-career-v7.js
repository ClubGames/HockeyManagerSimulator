"use strict";
var HockeyCareerKernel = (() => {
  var __defProp = Object.defineProperty;
  var __getOwnPropDesc = Object.getOwnPropertyDescriptor;
  var __getOwnPropNames = Object.getOwnPropertyNames;
  var __hasOwnProp = Object.prototype.hasOwnProperty;
  var __defNormalProp = (obj, key, value) => key in obj ? __defProp(obj, key, { enumerable: true, configurable: true, writable: true, value }) : obj[key] = value;
  var __export = (target, all) => {
    for (var name in all)
      __defProp(target, name, { get: all[name], enumerable: true });
  };
  var __copyProps = (to, from, except, desc) => {
    if (from && typeof from === "object" || typeof from === "function") {
      for (let key of __getOwnPropNames(from))
        if (!__hasOwnProp.call(to, key) && key !== except)
          __defProp(to, key, { get: () => from[key], enumerable: !(desc = __getOwnPropDesc(from, key)) || desc.enumerable });
    }
    return to;
  };
  var __toCommonJS = (mod) => __copyProps(__defProp({}, "__esModule", { value: true }), mod);
  var __publicField = (obj, key, value) => __defNormalProp(obj, typeof key !== "symbol" ? key + "" : key, value);

  // godot/runtime/career-kernel.ts
  var career_kernel_exports = {};
  __export(career_kernel_exports, {
    apply: () => apply,
    desk: () => desk,
    quotes: () => quotes
  });

  // src/game/ratings.ts
  var clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
  var mean = (xs) => xs.length ? xs.reduce((a, b) => a + b, 0) / xs.length : 0;
  var isForward = (p) => p.position === "C" || p.position === "LW" || p.position === "RW";
  var isDefense = (p) => p.position === "D";
  var isGoalie = (p) => p.position === "G";
  var isSkater = (p) => p.position !== "G";
  var points = (p) => p.stats.goals + p.stats.assists;
  var POS_RU = { C: "\u0426", LW: "\u041B\u041A", RW: "\u041F\u041A", D: "\u0417", G: "\u0412" };
  var SKATER_KEYS = ["skating", "shooting", "passing", "puckControl", "checking", "defense"];
  var GOALIE_KEYS = ["reflexes", "positioning", "reboundControl", "puckHandling", "endurance"];
  var SKILL_LABELS = {
    skating: "\u041A\u0430\u0442\u0430\u043D\u0438\u0435",
    shooting: "\u0411\u0440\u043E\u0441\u043E\u043A",
    passing: "\u041F\u0430\u0441",
    puckControl: "\u0412\u043B\u0430\u0434\u0435\u043D\u0438\u0435 \u0448\u0430\u0439\u0431\u043E\u0439",
    checking: "\u0421\u0438\u043B\u043E\u0432\u0430\u044F \u0438\u0433\u0440\u0430",
    defense: "\u041E\u0431\u043E\u0440\u043E\u043D\u0430",
    reflexes: "\u0420\u0435\u0444\u043B\u0435\u043A\u0441\u044B",
    positioning: "\u041F\u043E\u0437\u0438\u0446\u0438\u043E\u043D\u043D\u0430\u044F \u0438\u0433\u0440\u0430",
    reboundControl: "\u041A\u043E\u043D\u0442\u0440\u043E\u043B\u044C \u043E\u0442\u0441\u043A\u043E\u043A\u043E\u0432",
    puckHandling: "\u0418\u0433\u0440\u0430 \u043A\u043B\u044E\u0448\u043A\u043E\u0439",
    endurance: "\u0412\u044B\u043D\u043E\u0441\u043B\u0438\u0432\u043E\u0441\u0442\u044C"
  };
  var F_W = { skating: 0.2, shooting: 0.25, passing: 0.2, puckControl: 0.2, checking: 0.07, defense: 0.08 };
  var D_W = { skating: 0.15, shooting: 0.1, passing: 0.15, puckControl: 0.15, checking: 0.2, defense: 0.25 };
  var G_W = { reflexes: 0.3, positioning: 0.3, reboundControl: 0.2, puckHandling: 0.1, endurance: 0.1 };
  function computeOverall(p) {
    const w = isGoalie(p) ? G_W : isDefense(p) ? D_W : F_W;
    let s = 0;
    const sk = p.skills;
    for (const k in w) s += (sk[k] ?? 65) * w[k];
    return clamp(Math.round(s), 1, 99);
  }
  function attackRating(p) {
    if (!p || isGoalie(p)) return 20;
    const s = p.skills;
    const pen = p.injury && p.playingThroughInjury ? 3 : 0;
    return Math.max(20, 0.25 * (s.skating ?? 65) + 0.3 * (s.shooting ?? 65) + 0.25 * (s.passing ?? 65) + 0.2 * (s.puckControl ?? 65) - pen);
  }
  function defenseRating(p) {
    if (!p || isGoalie(p)) return 20;
    const s = p.skills;
    const pen = p.injury && p.playingThroughInjury ? 3 : 0;
    return Math.max(20, 0.35 * (s.defense ?? 65) + 0.3 * (s.checking ?? 65) + 0.2 * (s.skating ?? 65) + 0.15 * (s.passing ?? 65) - pen);
  }
  var REPL = 50;
  function fill(ids, n, P, skatersOnly = true) {
    const out = [];
    for (let i = 0; i < n; i++) {
      const id = ids && ids[i];
      const p = id ? P[id] : void 0;
      out.push(p && (!skatersOnly || isSkater(p)) && !p.inLtir && (!p.injury || p.playingThroughInjury) ? p : null);
    }
    return out;
  }
  function lineAttack(ids, P) {
    return mean(fill(ids, 3, P).map((p) => p ? attackRating(p) : REPL));
  }
  function lineDefense(ids, P) {
    return mean(fill(ids, 3, P).map((p) => p ? defenseRating(p) : REPL));
  }
  function pairAttack(ids, P) {
    return mean(fill(ids, 2, P).map((p) => p ? attackRating(p) : REPL));
  }
  function pairDefense(ids, P) {
    return mean(fill(ids, 2, P).map((p) => p ? defenseRating(p) : REPL));
  }
  function unitAttack(ids, n, P) {
    return mean(fill(ids, n, P).map((p) => p ? attackRating(p) : REPL));
  }
  function unitDefense(ids, n, P) {
    return mean(fill(ids, n, P).map((p) => p ? defenseRating(p) : REPL));
  }
  function goalieSavePct(ovr) {
    return 0.925 + (ovr - 75) * 16e-4;
  }
  function fairSalary(ovr) {
    return Math.max(1, Math.round(Math.pow(Math.max(1, ovr - 62), 1.9) * 0.15)) * 1e6;
  }
  function salaryDemand(ovr, age, potential) {
    if (age <= 20) {
      const f2 = ovr >= 70 ? 0.42 : 0.65;
      const raw = Math.min(6e6, Math.round(fairSalary(ovr) * f2 / 5e5) * 5e5);
      return Math.max(ovr <= 65 ? 2e6 : 3e6, raw);
    }
    let f = 1;
    if (age <= 22) f = potential >= ovr + 8 ? 0.65 : 0.58;
    else if (age <= 24) f = potential >= ovr + 6 ? 0.8 : 0.74;
    else if (age <= 29) f = 0.96;
    else f = 1.12;
    return Math.max(3e6, Math.min(105e6, Math.round(fairSalary(ovr) * f / 5e5) * 5e5));
  }
  function formatMoney(v) {
    const sign = v < 0 ? "\u2212" : "";
    const a = Math.abs(v);
    if (a >= 1e9) return `${sign}${(a / 1e9).toFixed(2).replace(".", ",")} \u043C\u043B\u0440\u0434 \u20BD`;
    if (a >= 1e6) return `${sign}${(a / 1e6).toFixed(1).replace(".", ",")} \u043C\u043B\u043D \u20BD`;
    if (a >= 1e3) return `${sign}${Math.round(a / 1e3)} \u0442\u044B\u0441. \u20BD`;
    return `${sign}${a} \u20BD`;
  }
  function payroll(team, P) {
    return team.reduce((s, id) => s + (P[id]?.contract.salary ?? 0), 0);
  }

  // src/game/defaults.ts
  var emptyStats = () => ({
    gp: 0,
    goals: 0,
    assists: 0,
    plusMinus: 0,
    pim: 0,
    shots: 0,
    wins: 0,
    losses: 0,
    otl: 0,
    shutouts: 0,
    saves: 0,
    shotsAgainst: 0,
    minutes: 0
  });
  var emptyRecord = () => ({
    gp: 0,
    w: 0,
    otw: 0,
    sow: 0,
    otl: 0,
    sol: 0,
    l: 0,
    gf: 0,
    ga: 0,
    points: 0,
    streak: 0,
    streakType: null,
    last: []
  });
  var emptyLineup = () => ({
    F: [[null, null, null], [null, null, null], [null, null, null], [null, null, null]],
    D: [[null, null], [null, null], [null, null]],
    pp1: [],
    pp2: [],
    pk1: [],
    pk2: [],
    starterG: null,
    backupG: null,
    u20F: null,
    u20D: null
  });
  var defaultTactics = () => ({
    forecheck: "balanced",
    style: "balanced",
    pullGoalie: "normal"
  });

  // src/game/legionnaires.ts
  var DEFAULT_FOREIGN_LIMIT = 5;
  var EAEU_COUNTRIES = /* @__PURE__ */ new Set([
    "",
    "-",
    "\u2014",
    "\u0440\u043E\u0441\u0441\u0438\u044F",
    "\u0440\u0444",
    "rus",
    "russia",
    "\u0431\u0435\u043B\u0430\u0440\u0443\u0441\u044C",
    "\u0431\u0435\u043B\u043E\u0440\u0443\u0441\u0441\u0438\u044F",
    "blr",
    "belarus",
    "\u043A\u0430\u0437\u0430\u0445\u0441\u0442\u0430\u043D",
    "kaz",
    "kazakhstan",
    "\u0430\u0440\u043C\u0435\u043D\u0438\u044F",
    "arm",
    "armenia",
    "\u043A\u044B\u0440\u0433\u044B\u0437\u0441\u0442\u0430\u043D",
    "\u043A\u0438\u0440\u0433\u0438\u0437\u0438\u044F",
    "kgz",
    "kyrgyzstan"
  ]);
  var FOREIGN_CLUB_CITIES = [
    "\u043C\u0438\u043D\u0441\u043A",
    "minsk",
    "\u0430\u0441\u0442\u0430\u043D\u0430",
    "astana",
    "\u043D\u0443\u0440-\u0441\u0443\u043B\u0442\u0430\u043D",
    "\u0430\u043B\u043C\u0430\u0442\u044B",
    "\u0448\u0430\u043D\u0445\u0430\u0439",
    "shanghai",
    "\u043F\u0435\u043A\u0438\u043D",
    "beijing",
    "\u0440\u0438\u0433\u0430",
    "riga",
    "\u0445\u0435\u043B\u044C\u0441\u0438\u043D\u043A\u0438",
    "helsinki",
    "\u0431\u0440\u0430\u0442\u0438\u0441\u043B\u0430\u0432\u0430",
    "\u043F\u0440\u0430\u0433\u0430",
    "\u0437\u0430\u0433\u0440\u0435\u0431",
    "\u0442\u0430\u043B\u043B\u0438\u043D",
    "\u0442\u0430\u0448\u043A\u0435\u043D\u0442"
  ];
  var FOREIGN_CLUB_IDS = /* @__PURE__ */ new Set([
    "barys",
    "dinamo-mn",
    "dynamo-minsk",
    "dynamo-riga",
    "kunlun",
    "shanghai-dragons",
    "zubry"
  ]);
  function isLegionnaire(p) {
    if (!p) return false;
    const c = String(p.country ?? "").trim().toLowerCase();
    return !EAEU_COUNTRIES.has(c);
  }
  function teamForeignLimit(team, leagueLimit = DEFAULT_FOREIGN_LIMIT) {
    if (!team) return leagueLimit;
    if (FOREIGN_CLUB_IDS.has(team.id.toLowerCase())) return null;
    const city = String(team.city ?? "").trim().toLowerCase();
    const name = String(team.name ?? "").trim().toLowerCase();
    if (FOREIGN_CLUB_CITIES.some((x) => city.includes(x) || name.includes(x))) return null;
    return leagueLimit;
  }
  function countRosterLegionnaires(ids, P) {
    let n = 0;
    for (const id of ids) {
      const p = P[id];
      if (p && !p.inVhl && !p.inLtir && isLegionnaire(p)) n++;
    }
    return n;
  }
  function dressedPlayerIds(L) {
    const seen = /* @__PURE__ */ new Set();
    for (const id of [...L.F.flat(), ...L.D.flat(), L.starterG, L.backupG]) {
      if (id) seen.add(id);
    }
    return [...seen];
  }
  function countLineupLegionnaires(L, P) {
    return countRosterLegionnaires(dressedPlayerIds(L), P);
  }

  // src/brand.ts
  var GAME_NAME_RU = "\u0425\u043E\u043A\u043A\u0435\u0439\u043D\u044B\u0439 \u0421\u0438\u043C\u0443\u043B\u044F\u0442\u043E\u0440 \u041C\u0435\u043D\u0435\u0434\u0436\u0435\u0440\u0430";
  var GAME_NAME_EN = "Hockey Simulator Manager";
  var GAME_NAME = `${GAME_NAME_RU} \u2013 ${GAME_NAME_EN}`;
  var DEFAULT_LEAGUE_NAME = "\u0425\u041B";
  var DEFAULT_FARM_NAME = "\u0412\u0425\u041B";
  var currentLeague = null;
  var currentFarm = null;
  function setCurrentLeague(name, farm) {
    currentLeague = typeof name === "string" && name.trim() || null;
    currentFarm = typeof farm === "string" && farm.trim() || null;
  }
  function FL() {
    return currentFarm || DEFAULT_FARM_NAME;
  }
  function LG() {
    return currentLeague || DEFAULT_LEAGUE_NAME;
  }

  // src/game/khlRules.ts
  var UFA_MIN_AGE = 28;
  var clubCapOf = (t, leagueCap) => typeof t.salaryCap === "number" && Number.isFinite(t.salaryCap) && t.salaryCap > 0 ? leagueCap > 0 ? Math.min(leagueCap, t.salaryCap) : t.salaryCap : leagueCap;
  var MAX_VHL_RELIEF_PER_PLAYER = 35e6;
  var VHL_RELIEF_SHARE = 0.6;
  var MAX_VHL_PLAYERS = 10;
  var WAIVER_EXEMPT_MAX_AGE = 22;
  var WAIVER_DAYS = 2;
  function isRfaEligibleAge(age) {
    return age < UFA_MIN_AGE;
  }
  function offerSheetCompensation(salary, overall) {
    const tier = overall >= 83 ? 0.45 : overall >= 78 ? 0.32 : overall >= 74 ? 0.22 : 0.14;
    return Math.max(3e6, Math.round(salary * tier / 5e5) * 5e5);
  }
  function canHaveNmc(p) {
    return p.age >= UFA_MIN_AGE && p.overall >= 79;
  }
  function canSignTwoWay(p) {
    return p.age <= 23 || p.overall <= 76;
  }
  function hasTwoWayContract(p) {
    if (!p) return false;
    if (typeof p.contract.twoWay === "boolean") return p.contract.twoWay;
    return p.age <= WAIVER_EXEMPT_MAX_AGE;
  }
  function vhlPlayerCapRelief(p) {
    if (!p || !p.inVhl || p.contract.salary <= 0) return 0;
    if (hasTwoWayContract(p)) return p.contract.salary;
    return Math.min(MAX_VHL_RELIEF_PER_PLAYER, Math.round(p.contract.salary * VHL_RELIEF_SHARE / 1e5) * 1e5);
  }
  function teamVhlCapRelief(ids, P) {
    let relief = 0;
    for (const id of ids) {
      relief += vhlPlayerCapRelief(P[id]);
    }
    return relief;
  }
  function activeKhlCount(ids, P) {
    let n = 0;
    for (const id of ids) {
      const p = P[id];
      if (p && !p.inVhl && !p.inLtir) n++;
    }
    return n;
  }
  function vhlCount(ids, P) {
    let n = 0;
    for (const id of ids) {
      if (P[id]?.inVhl) n++;
    }
    return n;
  }
  function isWaiverExempt(p) {
    return hasTwoWayContract(p);
  }
  function isOnWaivers(state, playerId) {
    return (state.waivers ?? []).some((w) => w.playerId === playerId);
  }
  function aiShouldMatchOfferSheet(state, rightsTeam, p, salary, currentTeamPayroll) {
    if (activeKhlCount(rightsTeam.players, state.players) >= 30) return false;
    if (rightsTeam.budget < salary) return false;
    if (currentTeamPayroll + salary > clubCapOf(rightsTeam, state.league.salaryCap)) return false;
    const fl = teamForeignLimit(rightsTeam, state.league.foreignLimit);
    if (fl !== null && isLegionnaire(p) && countRosterLegionnaires(rightsTeam.players, state.players) >= fl) return false;
    const fair = fairSalary(p.overall);
    if (salary > fair * 1.32) return false;
    if (p.overall >= 79 || p.potential >= 84) return true;
    if (p.overall >= 74 && salary <= fair * 1.12) return Math.random() < 0.65;
    return false;
  }
  function maybeGenerateAiRfaOffer(state, nextOfferId) {
    const U = state.userTeamId;
    const P = state.players;
    const existing = new Set((state.rfaOffers ?? []).map((o) => o.playerId));
    const userRfas = state.freeAgents.map((id) => P[id]).filter((p) => !!p && p.rightsTeamId === U && !existing.has(p.id) && p.overall >= 72);
    if (!userRfas.length) return null;
    const target = userRfas.sort((a, b) => b.overall - a.overall)[0];
    const salary = clamp(Math.round(fairSalary(target.overall) * (1.06 + Math.random() * 0.14) / 5e5) * 5e5, 8e6, 11e7);
    const years = target.age <= 24 ? 2 : 3;
    const suitors = state.teamOrder.filter((tid) => tid !== U).map((tid) => state.teams[tid]).filter((t) => {
      if (t.players.length >= 28 || t.budget < salary * 1.5) return false;
      const pay = t.players.reduce((s, id) => s + ((P[id]?.contract.years ?? 0) > 0 ? P[id].contract.salary : 0), 0);
      if (pay + salary > clubCapOf(t, state.league.salaryCap) - 15e6) return false;
      const fl = teamForeignLimit(t, state.league.foreignLimit);
      if (fl !== null && isLegionnaire(target) && countRosterLegionnaires(t.players, P) >= fl) return false;
      return true;
    });
    if (!suitors.length) return null;
    const from = suitors[Math.floor(Math.random() * suitors.length)];
    const comp = offerSheetCompensation(salary, target.overall);
    return {
      id: nextOfferId,
      playerId: target.id,
      fromTeamId: from.id,
      rightsTeamId: U,
      salary,
      years,
      compensation: comp,
      day: state.day
    };
  }
  function processDailyWaivers(state, rankedTeamsWorstFirst, effectivePayrollFn, onNews) {
    if (!state.waivers?.length) return;
    const P = state.players;
    const remaining = [];
    for (const w of state.waivers) {
      const p = P[w.playerId];
      const fromTeam = state.teams[w.fromTeamId];
      if (!p || !fromTeam || p.teamId !== w.fromTeamId) continue;
      if (state.day < w.expiresDay) {
        remaining.push(w);
        continue;
      }
      let claimedBy = null;
      for (const cand2 of rankedTeamsWorstFirst) {
        if (cand2.id === w.fromTeamId || cand2.id === state.userTeamId) continue;
        if (cand2.players.length >= 29) continue;
        if (p.overall < 73) continue;
        const candCap = clubCapOf(cand2, state.league.salaryCap);
        if (effectivePayrollFn(cand2) + p.contract.salary > candCap) continue;
        const rawPay = cand2.players.reduce((s, id) => s + ((P[id]?.contract.years ?? 0) > 0 ? P[id].contract.salary : 0), 0);
        if (rawPay + p.contract.salary > candCap) continue;
        const fl = teamForeignLimit(cand2, state.league.foreignLimit);
        if (fl !== null && isLegionnaire(p) && countRosterLegionnaires(cand2.players, P) >= fl) continue;
        const fair = fairSalary(p.overall);
        if (p.contract.salary <= fair * 1.18 && Math.random() < 0.55) {
          claimedBy = cand2;
          break;
        }
      }
      if (claimedBy) {
        fromTeam.players = fromTeam.players.filter((id) => id !== p.id);
        p.teamId = claimedBy.id;
        p.inVhl = false;
        claimedBy.players.push(p.id);
        onNews(
          `\u0414\u0440\u0430\u0444\u0442 \u043E\u0442\u043A\u0430\u0437\u043E\u0432 ${LG()}: \xAB${claimedBy.name}\xBB \u0437\u0430\u0431\u0440\u0430\u043B ${p.name} (${formatMoney(p.contract.salary)}) \u0438\u0437 \xAB${fromTeam.name}\xBB!`,
          w.fromTeamId === state.userTeamId ? state.userTeamId : claimedBy.id
        );
      } else {
        p.inVhl = true;
        if (w.fromTeamId === state.userTeamId) {
          onNews(
            `${p.name} \u043F\u0440\u043E\u0448\u0451\u043B \u0434\u0440\u0430\u0444\u0442 \u043E\u0442\u043A\u0430\u0437\u043E\u0432 ${LG()} \u0431\u0435\u0437 \u043F\u0440\u0435\u0442\u0435\u043D\u0437\u0438\u0439 \u0438 \u043A\u043E\u043C\u0430\u043D\u0434\u0438\u0440\u043E\u0432\u0430\u043D \u0432 \u0444\u0430\u0440\u043C-\u043A\u043B\u0443\u0431 ${FL()} (\u0440\u0430\u0437\u0433\u0440\u0443\u0437\u043A\u0430 \u0424\u041E\u0422: ${formatMoney(vhlPlayerCapRelief(p))}).`,
            state.userTeamId
          );
        }
      }
    }
    state.waivers = remaining;
  }

  // src/game/schedule.ts
  function seasonStartYear(season = "2025/26") {
    return Number(season.match(/^\d{4}/)?.[0]) || 2025;
  }
  function seasonRng(seed) {
    let n = seed >>> 0 || 1;
    return () => {
      n = Math.imul(n, 1664525) + 1013904223 >>> 0;
      return n / 4294967296;
    };
  }
  function seasonLayout(gamesPerTeam, season = "2025/26") {
    const year = seasonStartYear(season);
    if (gamesPerTeam < 40) return { days: Math.max(1, Math.round(gamesPerTeam * 2.6)), start: 0, breaks: [] };
    let start = 2;
    while (new Date(year, 8, 1 + start).getDay() !== 6) start++;
    const days = start + Math.round(gamesPerTeam * 2.9);
    const at = (f) => Math.round(days * f);
    const nov = Math.floor(days * 0.39);
    const asg = Math.max(12, Math.min(Math.max(12, days - 8), at(0.62)));
    return { days, start, breaks: [[nov, nov + 5], [at(0.525), at(0.525) + 4], [asg - 1, asg + 1], [at(0.8), at(0.8) + 5]] };
  }
  function buildMatchups(teams, gamesPerTeam, rand = Math.random) {
    const n = teams.length;
    const ids = teams.map((t) => t.id);
    const need = new Array(n).fill(gamesPerTeam);
    const count = ids.map(() => new Array(n).fill(0));
    const add = (a, b, k) => {
      count[a][b] += k;
      count[b][a] += k;
      need[a] -= k;
      need[b] -= k;
    };
    const confs = [...new Set(teams.map((t) => t.conference ?? ""))].filter(Boolean);
    const hasConf = confs.length === 2 && teams.every((t) => t.conference) && confs.every((c) => teams.filter((t) => t.conference === c).length >= 2);
    const same = (a, b) => hasConf && teams[a].conference === teams[b].conference;
    const sameDiv = (a, b) => same(a, b) && !!teams[a].division && teams[a].division === teams[b].division;
    if (n < 2) return [];
    while (need.every((x) => x >= 2 * (n - 1))) for (let a = 0; a < n; a++) for (let b = a + 1; b < n; b++) add(a, b, 2);
    if (hasConf) {
      const size = (i) => teams.filter((t) => t.conference === teams[i].conference).length;
      while (need.every((x, i) => x >= 2 * (size(i) - 1))) for (let a = 0; a < n; a++) for (let b = a + 1; b < n; b++) if (same(a, b)) add(a, b, 2);
    }
    const extra = [];
    const fill2 = (pool) => {
      const used = /* @__PURE__ */ new Set();
      for (let guard = 0; guard < 1e4; guard++) {
        const open = pool.filter((i) => need[i] > 0).sort((x, y) => need[y] - need[x] || x - y);
        if (open.length < 2) return;
        const a = open[0];
        const cands = open.slice(1).filter((b) => !used.has(`${Math.min(a, b)}|${Math.max(a, b)}`));
        const list = (cands.length ? cands : open.slice(1)).map((b) => ({ b, k: need[b] * 10 + (sameDiv(a, b) ? 3 : same(a, b) ? 1.5 : 0) - count[a][b] * 0.1 + rand() * 0.2 })).sort((x, y) => y.k - x.k);
        const take = list.slice(0, need[a]);
        if (!take.length) return;
        for (const { b } of take) {
          add(a, b, 1);
          extra.push([a, b]);
          used.add(`${Math.min(a, b)}|${Math.max(a, b)}`);
        }
      }
    };
    if (hasConf) for (const c of confs) fill2(ids.map((_, i) => i).filter((i) => teams[i].conference === c));
    fill2(ids.map((_, i) => i));
    const homes = new Array(n).fill(0), away = new Array(n).fill(0);
    const out = [];
    for (let a = 0; a < n; a++) for (let b = a + 1; b < n; b++) {
      const base = count[a][b] - extra.filter(([x, y]) => x === a && y === b || x === b && y === a).length;
      for (let k = 0; k < base; k++) {
        const h = k % 2 ? b : a, v = k % 2 ? a : b;
        out.push([h, v]);
        homes[h]++;
        away[v]++;
      }
    }
    const ext = extra.map(([a, b]) => homes[a] - away[a] <= homes[b] - away[b] ? [a, b] : [b, a]);
    for (const [h, v] of ext) {
      homes[h]++;
      away[v]++;
    }
    for (let pass = 0; pass < 20; pass++) {
      let changed = false;
      for (const e of ext) {
        const [h, v] = e, dh = homes[h] - away[h], dv = homes[v] - away[v];
        if (dh - dv >= 2 + 1e-9 && dh > 0 && dv < 0 || dh - dv > 2) {
          e[0] = v;
          e[1] = h;
          homes[h]--;
          away[h]++;
          homes[v]++;
          away[v]--;
          changed = true;
        }
      }
      if (!changed) break;
    }
    return [...out, ...ext].map(([h, v]) => [ids[h], ids[v]]);
  }
  function buildSchedule(teamsIn, gamesPerTeam, firstId = 1, season = "2025/26", breaks) {
    const teams = teamsIn.map((t) => typeof t === "string" ? { id: t } : t);
    const n = teams.length;
    if (n < 2) return { days: [], nextId: firstId };
    const year = seasonStartYear(season);
    const rand = seasonRng(year * 7919 + n * 131 + gamesPerTeam);
    const pool = buildMatchups(teams, gamesPerTeam, rand).map(([home, away]) => ({ home, away, r: rand() }));
    const total = pool.length;
    if (!total) return { days: [], nextId: firstId };
    const conf = new Map(teams.map((t) => [t.id, t.conference ?? ""]));
    const div = new Map(teams.map((t) => [t.id, t.division ?? ""]));
    const lay = seasonLayout(gamesPerTeam, season);
    const D = Math.max(lay.days, Math.ceil(total / Math.max(1, Math.floor(n / 2)) * 1.6) + lay.start);
    const off = new Array(D).fill(false);
    for (const [a, b] of breaks ?? lay.breaks) for (let d2 = a; d2 <= b && d2 < D; d2++) if (d2 >= 0) off[d2] = true;
    for (let d2 = 0; d2 < lay.start; d2++) off[d2] = true;
    const playable = [];
    for (let d2 = 0; d2 < D; d2++) if (!off[d2]) playable.push(d2);
    const maxPerDay = Math.floor(n / 2);
    const w = playable.map((d2) => {
      const wd = new Date(year, 8, 1 + d2).getDay();
      return wd === 0 || wd === 2 || wd === 4 || wd === 6 ? 1.25 : 0.8;
    });
    const wSum = w.reduce((a, b) => a + b, 0);
    const quota = /* @__PURE__ */ new Map();
    let acc = 0, given = 0;
    playable.forEach((d2, i) => {
      acc += total * w[i] / wSum;
      const q = Math.min(maxPerDay, Math.round(acc) - given);
      quota.set(d2, Math.max(0, q));
      given += Math.max(0, q);
    });
    const st = new Map(teams.map((t) => [t.id, { played: 0, last: -99, venue: "", streak: 0, host: "", target: 0, remH: 0, remA: 0 }]));
    for (const g of pool) {
      st.get(g.home).target++;
      st.get(g.away).target++;
      st.get(g.home).remH++;
      st.get(g.away).remA++;
    }
    const pairTotal = /* @__PURE__ */ new Map(), pairMet = /* @__PURE__ */ new Map(), pairLast = /* @__PURE__ */ new Map();
    const pk = (a, b) => a < b ? `${a}|${b}` : `${b}|${a}`;
    for (const g of pool) pairTotal.set(pk(g.home, g.away), (pairTotal.get(pk(g.home, g.away)) ?? 0) + 1);
    const first = playable[0] ?? 0, span = Math.max(1, (playable[playable.length - 1] ?? D - 1) - first);
    const scoreSide = (t, venue, d2) => {
      const progress = (d2 - first) / span;
      let sc = (t.target * progress - t.played) * 1.6;
      const rem = t.remH + t.remA, lean = venue === "H" ? t.remH - t.remA : t.remA - t.remH;
      sc += lean * (rem < 16 ? 0.6 : 0.25);
      const rest = d2 - t.last;
      sc += rest >= 5 ? 2 : rest >= 4 ? 1.2 : rest === 3 ? 0.5 : 0;
      if (t.venue === venue) sc += t.streak === 1 ? 0.6 : t.streak === 2 ? 0.1 : t.streak === 3 ? -1.4 : -4;
      else if (t.venue) sc += t.streak >= 4 ? 1.6 : t.streak === 3 ? 0.9 : t.streak === 1 ? -0.25 : 0;
      return sc;
    };
    const days = [];
    let gid = firstId;
    const place = (d2, g) => {
      const h = st.get(g.home), a = st.get(g.away);
      for (const [t, v] of [[h, "H"], [a, "A"]]) {
        t.streak = t.venue === v ? t.streak + 1 : 1;
        t.venue = v;
        t.last = d2;
        t.played++;
      }
      a.host = g.home;
      h.host = g.home;
      h.remH--;
      a.remA--;
      const k = pk(g.home, g.away);
      pairMet.set(k, (pairMet.get(k) ?? 0) + 1);
      pairLast.set(k, d2);
      while (days.length <= d2) days.push([]);
      days[d2].push({ id: gid++, day: d2, home: g.home, away: g.away, played: false, result: null, kind: "regular", seriesId: null });
    };
    const runDay = (d2, want, strict) => {
      const busy = /* @__PURE__ */ new Set();
      const progress = (d2 - first) / span;
      const scored = [];
      for (let i = 0; i < pool.length; i++) {
        const g = pool[i], h = st.get(g.home), a = st.get(g.away);
        if (h.last >= d2 - 1 || a.last >= d2 - 1) {
          if (strict || h.last === d2 || a.last === d2) continue;
        }
        if (strict && (h.venue === "H" && h.streak >= 5 || a.venue === "A" && a.streak >= 5)) continue;
        const k = pk(g.home, g.away);
        let sc = scoreSide(h, "H", d2) + scoreSide(a, "A", d2) + (g.r * 7.3 + d2 * 0.618) % 1 * 1.2;
        if (h.last >= d2 - 1 || a.last >= d2 - 1) sc -= 6;
        if (a.venue === "A" && a.host) sc += conf.get(a.host) === conf.get(g.home) ? div.get(a.host) && div.get(a.host) === div.get(g.home) ? 0.9 : 0.5 : -0.4;
        const met = pairMet.get(k) ?? 0, tot = pairTotal.get(k) ?? 1;
        if ((met + 0.5) / tot > progress + 0.25) sc -= 2.5;
        else if ((met + 0.5) / tot < progress - 0.2) sc += 1.5 + (progress - 0.2 - (met + 0.5) / tot) * 6;
        const lastMeet = pairLast.get(k);
        if (lastMeet !== void 0 && d2 - lastMeet < 20) sc -= (20 - (d2 - lastMeet)) * 0.2;
        scored.push({ i, sc });
      }
      scored.sort((x, y) => y.sc - x.sc);
      const take = [];
      for (const { i } of scored) {
        if (take.length >= want) break;
        const g = pool[i];
        if (busy.has(g.home) || busy.has(g.away)) continue;
        busy.add(g.home);
        busy.add(g.away);
        take.push(i);
      }
      take.sort((x, y) => y - x);
      for (const i of take) {
        const [g] = pool.splice(i, 1);
        place(d2, g);
      }
      return take.length;
    };
    const suffix = new Array(playable.length + 1).fill(0);
    for (let i = playable.length - 1; i >= 0; i--) suffix[i] = suffix[i + 1] + (quota.get(playable[i]) ?? 0);
    playable.forEach((d2, idx) => {
      if (!pool.length) return;
      const left = playable.length - idx;
      const behind = pool.length - suffix[idx];
      const want = Math.min(maxPerDay, (quota.get(d2) ?? 0) + Math.max(0, Math.ceil(behind / Math.max(1, Math.min(left, 10)))), pool.length);
      const got = runDay(d2, want, true);
      if (got < want) runDay(d2, want - got, false);
    });
    let d = D;
    while (pool.length) {
      if (!runDay(d, maxPerDay, false)) runDay(d, maxPerDay, false);
      d++;
      if (d > D + 400) break;
    }
    while (days.length < D) days.push([]);
    return { days, nextId: gid };
  }
  function nextUserGame(state, teamId) {
    for (let d = state.day; d < state.schedule.length; d++) {
      const g = state.schedule[d].find((x) => !x.played && (x.home === teamId || x.away === teamId));
      if (g) return g;
    }
    return null;
  }
  function regularSeasonLength(schedule) {
    const firstPlayoffDay = schedule.findIndex((games) => games.some((g) => g.kind === "playoff"));
    return firstPlayoffDay < 0 ? schedule.length : firstPlayoffDay;
  }
  function seasonDateObj(day, regularSeasonDays, season = "2025/26") {
    const seasonYear = seasonStartYear(season);
    const count = Math.max(1, regularSeasonDays);
    const safeDay = Math.max(0, day);
    if (safeDay < count) {
      return new Date(seasonYear, 8, 1 + safeDay);
    }
    const playoffIdx = safeDay - count;
    return new Date(seasonYear, 8, 1 + count + 1 + playoffIdx * 2);
  }
  function isWeekendDay(day, regularSeasonDays, season = "2025/26") {
    const wd = seasonDateObj(day, regularSeasonDays, season).getDay();
    return wd === 0 || wd === 6;
  }
  function seasonDateOnly(day, regularSeasonDays, season = "2025/26") {
    const d = seasonDateObj(day, regularSeasonDays, season);
    return d.toLocaleDateString("ru-RU", { day: "numeric", month: "long" });
  }
  var DAY_MS = 864e5;
  function shiftedDay(iso, years, season) {
    const [y, m, d] = iso.split("-").map(Number);
    const t = Date.UTC(y + years, m - 1, Math.min(d, new Date(Date.UTC(y + years, m, 0)).getUTCDate()));
    return Math.round((t - Date.UTC(seasonStartYear(season), 8, 1)) / DAY_MS);
  }
  var eventsCache = /* @__PURE__ */ new WeakMap();
  function seasonEvents(state) {
    const list = state.calendarEvents;
    if (!list) return null;
    const season = state.league.season;
    const key = `${season}|${state.calendarEventsSeason ?? ""}`;
    const hit = eventsCache.get(list);
    if (hit && hit.key === key) return hit.out;
    const years = seasonStartYear(season) - seasonStartYear(state.calendarEventsSeason ?? season);
    const out = list.map((e, index) => ({
      type: e.type,
      title: e.title,
      ...e.note ? { note: e.note } : {},
      from: shiftedDay(e.from, years, season),
      to: shiftedDay(e.to, years, season),
      day: shiftedDay(e.date, years, season),
      index,
      ...e.enabled !== void 0 ? { enabled: e.enabled } : {},
      ...e.config ? { config: e.config } : {}
    }));
    eventsCache.set(list, { key, out });
    return out;
  }
  function eventBreaks(events) {
    return events ? events.filter((e) => e.type === "break" || e.type === "allstar").map((e) => [e.from, e.to]) : void 0;
  }

  // src/game/medical.ts
  var LTIR_MIN_DAYS = 14;
  var PLAY_THROUGH_MAX_DAYS = 6;
  var FACILITY_MAX_LEVEL = 5;
  var INJURY_TEMPLATES = [
    // Minor (3–7 days, ~54%)
    { name: "\u0423\u0448\u0438\u0431 \u0432\u0435\u0440\u0445\u043D\u0435\u0439 \u0447\u0430\u0441\u0442\u0438 \u0442\u0435\u043B\u0430", severity: "minor", minDays: 3, maxDays: 6 },
    { name: "\u041C\u0438\u043A\u0440\u043E\u0442\u0440\u0430\u0432\u043C\u0430 \u043F\u0430\u0445\u0430", severity: "minor", minDays: 4, maxDays: 7 },
    { name: "\u0423\u0448\u0438\u0431 \u0433\u043E\u043B\u0435\u043D\u043E\u0441\u0442\u043E\u043F\u0430", severity: "minor", minDays: 3, maxDays: 6, skaterOnly: true },
    { name: "\u041E\u0420\u0412\u0418 / \u0432\u0438\u0440\u0443\u0441\u043D\u0430\u044F \u0438\u043D\u0444\u0435\u043A\u0446\u0438\u044F", severity: "minor", minDays: 3, maxDays: 5 },
    { name: "\u0421\u043F\u0430\u0437\u043C \u043C\u044B\u0448\u0446 \u0441\u043F\u0438\u043D\u044B", severity: "minor", minDays: 4, maxDays: 7 },
    // Moderate (9–21 days, ~34%)
    { name: "\u0420\u0430\u0441\u0442\u044F\u0436\u0435\u043D\u0438\u0435 \u0441\u0432\u044F\u0437\u043E\u043A \u043A\u043E\u043B\u0435\u043D\u0430", severity: "moderate", minDays: 10, maxDays: 20 },
    { name: "\u0420\u0430\u0441\u0442\u044F\u0436\u0435\u043D\u0438\u0435 \u043F\u0440\u0438\u0432\u043E\u0434\u044F\u0449\u0435\u0439 \u043C\u044B\u0448\u0446\u044B", severity: "moderate", minDays: 9, maxDays: 17 },
    { name: "\u0421\u043E\u0442\u0440\u044F\u0441\u0435\u043D\u0438\u0435 \u043C\u043E\u0437\u0433\u0430", severity: "moderate", minDays: 10, maxDays: 18, skaterOnly: true },
    { name: "\u0422\u0440\u0430\u0432\u043C\u0430 \u043A\u0438\u0441\u0442\u0438", severity: "moderate", minDays: 11, maxDays: 21, skaterOnly: true },
    { name: "\u0420\u0430\u0441\u0442\u044F\u0436\u0435\u043D\u0438\u0435 \u043F\u0430\u0445\u043E\u0432\u044B\u0445 \u043A\u043E\u043B\u0435\u0446", severity: "moderate", minDays: 10, maxDays: 19, goalieOnly: true },
    { name: "\u041F\u043E\u0434\u0432\u044B\u0432\u0438\u0445 \u043F\u043B\u0435\u0447\u0430", severity: "moderate", minDays: 12, maxDays: 21 },
    // Severe (24–50 days, ~12% — eligible for LTIR / ДСБТ)
    { name: "\u041D\u0430\u0434\u0440\u044B\u0432 \u0431\u043E\u043A\u043E\u0432\u043E\u0439 \u0441\u0432\u044F\u0437\u043A\u0438 \u043A\u043E\u043B\u0435\u043D\u0430", severity: "severe", minDays: 25, maxDays: 46 },
    { name: "\u041F\u0435\u0440\u0435\u043B\u043E\u043C \u043F\u0430\u043B\u044C\u0446\u0430 / \u043A\u0438\u0441\u0442\u0438", severity: "severe", minDays: 24, maxDays: 42, skaterOnly: true },
    { name: "\u0422\u0440\u0430\u0432\u043C\u0430 \u043C\u0435\u043D\u0438\u0441\u043A\u0430", severity: "severe", minDays: 28, maxDays: 50 },
    { name: "\u0420\u0430\u0437\u0440\u044B\u0432 \u043C\u044B\u0448\u0446\u044B \u0437\u0430\u0434\u043D\u0435\u0439 \u043F\u043E\u0432\u0435\u0440\u0445\u043D\u043E\u0441\u0442\u0438 \u0431\u0435\u0434\u0440\u0430", severity: "severe", minDays: 24, maxDays: 44 }
  ];
  function severityOfDays(days) {
    if (days >= 22) return "severe";
    if (days >= 8) return "moderate";
    return "minor";
  }
  function daysWord(n) {
    const abs = Math.abs(Math.round(n));
    const mod100 = abs % 100;
    const mod10 = abs % 10;
    if (mod100 >= 11 && mod100 <= 19) return "\u0434\u043D\u0435\u0439";
    if (mod10 === 1) return "\u0434\u0435\u043D\u044C";
    if (mod10 >= 2 && mod10 <= 4) return "\u0434\u043D\u044F";
    return "\u0434\u043D\u0435\u0439";
  }
  function formatInjuryDays(days, short = false) {
    const d = Math.max(1, Math.round(days));
    return short ? `${d} \u0434\u043D.` : `${d} ${daysWord(d)}`;
  }
  function injuryReturnDate(dayNow, daysLeft, regularSeasonDays, season) {
    const base = seasonDateObj(dayNow, regularSeasonDays, season);
    const ret = new Date(base.getFullYear(), base.getMonth(), base.getDate() + Math.max(1, Math.round(daysLeft)));
    return ret.toLocaleDateString("ru-RU", { day: "numeric", month: "short" }).replace(/\.$/, "");
  }
  function isUnavailable(p, phase) {
    if (!p) return true;
    if (p.inLtir) return true;
    if (!p.injury) return false;
    if (phase === "playoffs" && p.playingThroughInjury && p.injury.days <= PLAY_THROUGH_MAX_DAYS) return false;
    return true;
  }
  function canPlaceInLtir(p) {
    if (!p || !p.injury || p.inLtir) return false;
    return p.injury.days >= LTIR_MIN_DAYS || (p.injury.totalDays ?? 0) >= LTIR_MIN_DAYS;
  }
  function isLtirCapExempt(p) {
    return !!(p && p.inLtir);
  }
  function canPlayThroughInjury(p, phase) {
    return !!(p && phase === "playoffs" && p.injury && !p.inLtir && p.injury.days <= PLAY_THROUGH_MAX_DAYS);
  }
  var FACILITY_UPGRADE_COSTS = {
    1: 8e7,
    // 1 -> 2: 80 млн ₽
    2: 145e6,
    // 2 -> 3: 145 млн ₽
    3: 23e7,
    // 3 -> 4: 230 млн ₽
    4: 34e7
    // 4 -> 5: 340 млн ₽
  };
  function facilityUpgradeCost(currentLevel) {
    if (currentLevel >= FACILITY_MAX_LEVEL) return null;
    return FACILITY_UPGRADE_COSTS[Math.max(1, Math.min(4, Math.round(currentLevel)))] ?? null;
  }
  function defaultFacilities(budget) {
    const rich = budget >= 175e7;
    const mid = budget >= 14e8;
    return {
      medical: rich ? 2 : 1,
      academy: mid ? 2 : 1,
      arena: rich ? 2 : 1,
      scouting: mid ? 2 : 1
    };
  }
  function ensureFacilities(t) {
    if (!t.facilities) {
      t.facilities = defaultFacilities(t.budget);
    } else {
      t.facilities.medical = Math.max(1, Math.min(FACILITY_MAX_LEVEL, Math.round(t.facilities.medical || 1)));
      t.facilities.academy = Math.max(1, Math.min(FACILITY_MAX_LEVEL, Math.round(t.facilities.academy || 1)));
      t.facilities.arena = Math.max(1, Math.min(FACILITY_MAX_LEVEL, Math.round(t.facilities.arena || 1)));
      t.facilities.scouting = Math.max(1, Math.min(FACILITY_MAX_LEVEL, Math.round(t.facilities.scouting || 1)));
    }
    return t.facilities;
  }
  function medicalDurationMult(level2 = 1) {
    const lv = Math.max(1, Math.min(5, level2));
    return [1, 0.92, 0.85, 0.78, 0.72][lv - 1];
  }
  function medicalRiskMult(level2 = 1) {
    const lv = Math.max(1, Math.min(5, level2));
    return [1, 0.94, 0.88, 0.83, 0.78][lv - 1];
  }
  function medicalGoalieRestRecovery(level2 = 1) {
    const lv = Math.max(1, Math.min(5, level2));
    return [11, 12, 14, 15, 17][lv - 1];
  }
  function academyXpMult(level2 = 1) {
    const lv = Math.max(1, Math.min(5, level2));
    return [1, 1.08, 1.16, 1.24, 1.32][lv - 1];
  }
  function scoutingMaxSpread(level2 = 1) {
    const lv = Math.max(1, Math.min(5, level2));
    return [5, 4, 3, 2, 1][lv - 1];
  }
  function scoutingDemandMult(level2 = 1) {
    const lv = Math.max(1, Math.min(5, level2));
    return [1, 0.99, 0.98, 0.97, 0.955][lv - 1];
  }
  function computeHomeGateRevenue(arenaLevel = 1, isPlayoff = false, isWeekend = false, awayPoints = 0) {
    const lv = Math.max(1, Math.min(5, arenaLevel));
    const base = [42e5, 54e5, 68e5, 83e5, 1e7][lv - 1];
    const wkMult = isWeekend ? 1.15 : 1;
    const poMult = isPlayoff ? 1.55 : 1;
    const marquee = awayPoints >= 60 ? 6e5 : 0;
    return Math.round((base + marquee) * wkMult * poMult / 1e5) * 1e5;
  }
  var FACILITY_META = [
    {
      key: "medical",
      title: "\u041C\u0435\u0434\u0438\u0446\u0438\u043D\u0441\u043A\u0438\u0439 \u0446\u0435\u043D\u0442\u0440 \u0438 \u0440\u0435\u0430\u0431\u0438\u043B\u0438\u0442\u0430\u0446\u0438\u044F",
      subtitle: "\u041A\u0440\u0438\u043E\u0441\u0430\u0443\u043D\u044B, \u041C\u0420\u0422-\u0434\u0438\u0430\u0433\u043D\u043E\u0441\u0442\u0438\u043A\u0430 \u0438 \u0444\u0438\u0437\u0438\u043E\u0442\u0435\u0440\u0430\u043F\u0435\u0432\u0442\u044B \u043F\u0435\u0440\u0432\u043E\u0439 \u043A\u043E\u043C\u0430\u043D\u0434\u044B",
      effectLabel: (lv) => `\u0421\u0440\u043E\u043A \u0442\u0440\u0430\u0432\u043C \u2212${Math.round((1 - medicalDurationMult(lv)) * 100)}%, \u0440\u0438\u0441\u043A \u0442\u0440\u0430\u0432\u043C \u2212${Math.round((1 - medicalRiskMult(lv)) * 100)}%, \u043E\u0442\u0434\u044B\u0445 \u0432\u0440\u0430\u0442\u0430\u0440\u0435\u0439 +${medicalGoalieRestRecovery(lv)}/\u0434\u0435\u043D\u044C`
    },
    {
      key: "academy",
      title: "\u0410\u043A\u0430\u0434\u0435\u043C\u0438\u044F \u041C\u0425\u041B \u0438 \u0448\u0442\u0430\u0431 \u0440\u0430\u0437\u0432\u0438\u0442\u0438\u044F",
      subtitle: "\u0418\u043D\u0434\u0438\u0432\u0438\u0434\u0443\u0430\u043B\u044C\u043D\u044B\u0435 \u0442\u0440\u0435\u043D\u0435\u0440\u044B \u043F\u043E \u043A\u0430\u0442\u0430\u043D\u0438\u044E \u0438 \u0431\u0440\u043E\u0441\u043A\u0443 \u0434\u043B\u044F \u043C\u043E\u043B\u043E\u0434\u0451\u0436\u0438 U23",
      effectLabel: (lv) => `\u041F\u0440\u043E\u0433\u0440\u0435\u0441\u0441 U23 \xD7${academyXpMult(lv).toFixed(2)}, \u0431\u043E\u043D\u0443\u0441 \u043F\u043E\u0442\u0435\u043D\u0446\u0438\u0430\u043B\u0430 \u0432\u043E\u0441\u043F\u0438\u0442\u0430\u043D\u043D\u0438\u043A\u043E\u0432 \u043D\u0430 \u0414\u0440\u0430\u0444\u0442\u0435 \u044E\u043D\u0438\u043E\u0440\u043E\u0432 +${lv - 1}`
    },
    {
      key: "arena",
      title: "\u0414\u043E\u043C\u0430\u0448\u043D\u044F\u044F \u0430\u0440\u0435\u043D\u0430 \u0438 \u043A\u043E\u043C\u043C\u0435\u0440\u0446\u0438\u044F",
      subtitle: "VIP-\u043B\u043E\u0436\u0438, \u043C\u0430\u0442\u0447\u0434\u044D\u0439-\u0448\u043E\u0443, \u0444\u0443\u0434\u043A\u043E\u0440\u0442\u044B \u0438 \u043A\u043B\u0443\u0431\u043D\u044B\u0439 \u0440\u0438\u0442\u0435\u0439\u043B \u043D\u0430 \u0434\u043E\u043C\u0430\u0448\u043D\u0438\u0445 \u0438\u0433\u0440\u0430\u0445",
      effectLabel: (lv) => `\u0411\u0430\u0437\u043E\u0432\u0430\u044F \u043A\u0430\u0441\u0441\u0430 \u0434\u043E\u043C\u0430\u0448\u043D\u0435\u0433\u043E \u043C\u0430\u0442\u0447\u0430 ~${(computeHomeGateRevenue(lv, false, false) / 1e6).toFixed(1)} \u043C\u043B\u043D \u20BD (\u0432 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444 \xD71.55)`
    },
    {
      key: "scouting",
      title: "\u0421\u043A\u0430\u0443\u0442\u0441\u043A\u043E\u0435 \u0431\u044E\u0440\u043E \u0438 \u0432\u0438\u0434\u0435\u043E\u0430\u043D\u0430\u043B\u0438\u0442\u0438\u043A\u0430",
      // (read when shown: the farm league of the open career)
      get subtitle() {
        return `\u0420\u0435\u0433\u0438\u043E\u043D\u0430\u043B\u044C\u043D\u0430\u044F \u0441\u0435\u0442\u044C \u0441\u043A\u0430\u0443\u0442\u043E\u0432 \u041C\u0425\u041B/${FL()} \u0438 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u043D\u0430\u044F \u0430\u043D\u0430\u043B\u0438\u0442\u0438\u043A\u0430 \u0440\u044B\u043D\u043A\u0430`;
      },
      effectLabel: (lv) => `\u0420\u0430\u0437\u0431\u0440\u043E\u0441 \u043F\u043E\u0442\u0435\u043D\u0446\u0438\u0430\u043B\u0430 \u043D\u0430 \u0434\u0440\u0430\u0444\u0442\u0435 \xB1${scoutingMaxSpread(lv)}, \u0437\u0430\u043F\u0440\u043E\u0441\u044B \u0430\u0433\u0435\u043D\u0442\u043E\u0432 \u2212${((1 - scoutingDemandMult(lv)) * 100).toFixed(1)}%`
    }
  ];
  function rollInjury(isG, medicalLevel, currentDay) {
    const r = Math.random();
    const targetSev = r < 0.54 ? "minor" : r < 0.88 ? "moderate" : "severe";
    const pool = INJURY_TEMPLATES.filter(
      (t) => t.severity === targetSev && (isG ? !t.skaterOnly : !t.goalieOnly)
    );
    const tpl = pool[Math.floor(Math.random() * pool.length)] ?? INJURY_TEMPLATES[0];
    const rawDays = tpl.minDays + Math.floor(Math.random() * (tpl.maxDays - tpl.minDays + 1));
    const scaled = Math.max(2, Math.round(rawDays * medicalDurationMult(medicalLevel)));
    const finalSev = severityOfDays(scaled);
    return {
      name: tpl.name,
      days: scaled,
      totalDays: scaled,
      severity: finalSev,
      daySustained: currentDay
    };
  }
  function allStarTargetDay(regularSeasonDays) {
    return Math.max(12, Math.min(Math.max(12, regularSeasonDays - 8), Math.round(regularSeasonDays * 0.62)));
  }
  function allStarDay(state, regularSeasonDays) {
    const ev = seasonEvents(state)?.find((e) => e.type === "allstar" && e.enabled !== false);
    return ev ? ev.day : allStarTargetDay(regularSeasonDays);
  }
  function allStarEvent(state) {
    return seasonEvents(state)?.find((e) => e.type === "allstar" && e.enabled !== false) ?? null;
  }
  function simulateAllStarWeekend(state, event) {
    const P = state.players;
    const ev = event ?? allStarEvent(state);
    const cfg = ev?.config;
    const format = cfg?.format ?? "classic";
    const rosterTarget = Math.max(8, Math.min(20, cfg?.rosterSize ?? (format === "fourTeams" ? 14 : 12)));
    const skillsContest = cfg?.skillsContest !== false;
    const mediaBonusPerPlayer = cfg?.mediaBonusPerPlayer ?? 15e6;
    const mvpBonus = cfg?.mvpBonus ?? 0;
    const scoreSkater = (p) => p.stats.goals * 2.2 + p.stats.assists * 1.6 + p.stats.plusMinus * 0.4 + p.overall * 0.65;
    const scoreGoalie = (p) => {
      const svPct = p.stats.shotsAgainst > 20 ? p.stats.saves / p.stats.shotsAgainst : 0.91;
      return p.stats.wins * 2.4 + p.stats.shutouts * 4 + svPct * 60 + p.overall * 0.5;
    };
    const activePool = state.teamOrder.flatMap((tid) => state.teams[tid]?.players ?? []).map((pid) => P[pid]).filter((p) => !!p && !p.inVhl && !p.injury && !p.inLtir);
    const pickRosterFrom = (pool, size, used) => {
      const avail = used ? pool.filter((p) => !used.has(p.id)) : pool;
      const gNeed = Math.max(1, Math.min(2, Math.round(size / 7)));
      const dNeed = Math.max(2, Math.round(size * 0.32));
      const fNeed = Math.max(3, size - gNeed - dNeed);
      const forwards = avail.filter((p) => isForward(p)).sort((a, b) => scoreSkater(b) - scoreSkater(a)).slice(0, fNeed);
      const defenders = avail.filter((p) => isDefense(p)).sort((a, b) => scoreSkater(b) - scoreSkater(a)).slice(0, dNeed);
      const goalies = avail.filter((p) => isGoalie(p)).sort((a, b) => scoreGoalie(b) - scoreGoalie(a)).slice(0, gNeed);
      const picked = [...forwards, ...defenders, ...goalies].map((p) => p.id);
      if (picked.length < size) {
        const pickedSet = new Set(picked);
        for (const extra of avail.sort((a, b) => scoreSkater(b) - scoreSkater(a))) {
          if (picked.length >= size) break;
          if (!pickedSet.has(extra.id)) {
            picked.push(extra.id);
            pickedSet.add(extra.id);
          }
        }
      }
      if (used) picked.forEach((id) => used.add(id));
      return picked;
    };
    const avgOvr = (ids) => ids.reduce((s, id) => s + (P[id]?.overall ?? 75), 0) / Math.max(1, ids.length);
    const playMini = (a, b, baseGoals) => {
      const adv = (avgOvr(a.roster) - avgOvr(b.roster)) * 0.25;
      let sa = Math.max(2, Math.round(baseGoals + adv + (Math.random() - 0.5) * 4.5));
      let sb = Math.max(2, Math.round(baseGoals - adv + (Math.random() - 0.5) * 4.5));
      if (sa === sb) {
        if (Math.random() < 0.5) sa += 1;
        else sb += 1;
      }
      return { a: a.name, b: b.name, scoreA: sa, scoreB: sb };
    };
    const isRus = (c) => /рос|rus/i.test(c);
    const isBlr = (c) => /бел|blr|bel/i.test(c);
    const isMinskClub = (tid) => !!tid && /минск|minsk/i.test(state.teams[tid]?.city ?? state.teams[tid]?.name ?? "");
    if (format === "fourTeams") {
      const names2 = cfg?.teams && cfg.teams.length >= 4 ? cfg.teams.slice(0, 4) : ["KHL BLR Stars", "KHL RUS Stars", "KHL World Stars", "KHL U23 Stars"];
      const used = /* @__PURE__ */ new Set();
      const blrPool = activePool.filter((p) => isBlr(p.country) || isMinskClub(p.teamId));
      const u23Pool = activePool.filter((p) => p.age <= 23);
      const worldPool = activePool.filter((p) => !isRus(p.country) && !isBlr(p.country));
      const rusPool = activePool.filter((p) => isRus(p.country));
      const matchPool = (name) => {
        if (/blr|бел|minsk|минск/i.test(name)) return blrPool.length >= 6 ? blrPool : activePool;
        if (/u23|молод|next/i.test(name)) return u23Pool.length >= 6 ? u23Pool : activePool;
        if (/world|мир|лег|import/i.test(name)) return worldPool.length >= 6 ? worldPool : activePool;
        if (/rus|рос/i.test(name)) return rusPool.length >= 6 ? rusPool : activePool;
        return activePool;
      };
      const teams = names2.map((name) => {
        let roster = pickRosterFrom(matchPool(name), rosterTarget, used);
        if (roster.length < 4) roster = pickRosterFrom(activePool, rosterTarget, used);
        return { name, score: 0, roster };
      });
      if (teams.some((t) => t.roster.length < 4)) return null;
      const sf1 = playMini(teams[0], teams[2], 6);
      const sf2 = playMini(teams[1], teams[3], 6);
      const sf1Win = sf1.scoreA > sf1.scoreB ? teams[0] : teams[2];
      const sf1Lose = sf1.scoreA > sf1.scoreB ? teams[2] : teams[0];
      const sf2Win = sf2.scoreA > sf2.scoreB ? teams[1] : teams[3];
      const sf2Lose = sf2.scoreA > sf2.scoreB ? teams[3] : teams[1];
      const thirdPlace = playMini(sf1Lose, sf2Lose, 5);
      const finalMatch = playMini(sf1Win, sf2Win, 6);
      const champion = finalMatch.scoreA > finalMatch.scoreB ? sf1Win : sf2Win;
      for (const m of [sf1, sf2, thirdPlace, finalMatch]) {
        const ta = teams.find((x) => x.name === m.a);
        const tb = teams.find((x) => x.name === m.b);
        if (ta) ta.score += m.scoreA;
        if (tb) tb.score += m.scoreB;
      }
      const allIds = [...new Set(teams.flatMap((t) => t.roster))];
      const allParticipants2 = allIds.map((id) => P[id]).filter((p) => !!p);
      const allSkaters2 = allParticipants2.filter((p) => !isGoalie(p));
      const champSkaters = champion.roster.map((id) => P[id]).filter((p) => !!p && !isGoalie(p));
      const mvp2 = champSkaters.sort((a, b) => b.overall + Math.random() * 8 - (a.overall + Math.random() * 8))[0] ?? allParticipants2[0];
      const fastest2 = [...allSkaters2].sort((a, b) => (b.skills.skating ?? b.overall) - (a.skills.skating ?? a.overall))[0] ?? mvp2;
      const hardest2 = [...allSkaters2].sort((a, b) => (b.skills.shooting ?? b.overall) - (a.skills.shooting ?? a.overall))[0] ?? mvp2;
      const userSelectedIds2 = allIds.filter((id) => P[id]?.teamId === state.userTeamId);
      return {
        season: state.league.season,
        day: state.day,
        westScore: finalMatch.scoreA,
        eastScore: finalMatch.scoreB,
        mvpId: mvp2.id,
        fastestSkaterId: fastest2.id,
        hardestShotId: hardest2.id,
        westRoster: sf1Win.roster,
        eastRoster: sf2Win.roster,
        userSelectedIds: userSelectedIds2,
        ...ev?.title ? { title: ev.title } : {},
        ...cfg?.city ? { city: cfg.city } : {},
        ...cfg?.arena ? { arena: cfg.arena } : {},
        format: "fourTeams",
        teams,
        semifinals: [sf1, sf2],
        thirdPlace,
        final: finalMatch,
        mediaBonusPerPlayer,
        ...mvpBonus > 0 ? { mvpBonus } : {},
        skillsContest
      };
    }
    const pickConfRoster = (conf) => {
      const clubIds = state.teamOrder.filter((id) => state.teams[id]?.conference === conf);
      const pool = clubIds.flatMap((tid) => state.teams[tid].players).map((pid) => P[pid]).filter((p) => !!p && !p.inVhl && !p.injury && !p.inLtir);
      return pickRosterFrom(pool, rosterTarget);
    };
    const westRoster = pickConfRoster("\u0417\u0430\u043F\u0430\u0434");
    const eastRoster = pickConfRoster("\u0412\u043E\u0441\u0442\u043E\u043A");
    if (westRoster.length < 4 || eastRoster.length < 4) return null;
    const wAdv = (avgOvr(westRoster) - avgOvr(eastRoster)) * 0.25;
    let westScore = Math.max(4, Math.round(7 + wAdv + (Math.random() - 0.5) * 5));
    let eastScore = Math.max(4, Math.round(7 - wAdv + (Math.random() - 0.5) * 5));
    if (westScore === eastScore) {
      if (Math.random() < 0.5) westScore += 1;
      else eastScore += 1;
    }
    const winningRoster = westScore > eastScore ? westRoster : eastRoster;
    const winningSkaters = winningRoster.map((id) => P[id]).filter((p) => !!p && !isGoalie(p));
    const allParticipants = [...westRoster, ...eastRoster].map((id) => P[id]).filter((p) => !!p);
    const allSkaters = allParticipants.filter((p) => !isGoalie(p));
    const mvp = winningSkaters.sort((a, b) => b.overall + Math.random() * 8 - (a.overall + Math.random() * 8))[0] ?? allParticipants[0];
    const fastest = [...allSkaters].sort((a, b) => (b.skills.skating ?? b.overall) - (a.skills.skating ?? a.overall))[0] ?? mvp;
    const hardest = [...allSkaters].sort((a, b) => (b.skills.shooting ?? b.overall) - (a.skills.shooting ?? a.overall))[0] ?? mvp;
    const userSelectedIds = [...westRoster, ...eastRoster].filter((id) => P[id]?.teamId === state.userTeamId);
    return {
      season: state.league.season,
      day: state.day,
      westScore,
      eastScore,
      mvpId: mvp.id,
      fastestSkaterId: fastest.id,
      hardestShotId: hardest.id,
      westRoster,
      eastRoster,
      userSelectedIds,
      ...ev?.title ? { title: ev.title } : {},
      ...cfg?.city ? { city: cfg.city } : {},
      ...cfg?.arena ? { arena: cfg.arena } : {},
      format: "classic",
      mediaBonusPerPlayer,
      ...mvpBonus > 0 ? { mvpBonus } : {},
      skillsContest
    };
  }

  // src/game/cap.ts
  var CAP_GRACE_DAYS = 7;
  var BUYOUT_DEAD_CAP_SHARE = 0.2;
  var CAP_GAMES_PER_POINT_DEDUCTION = 5;
  function teamLtirCapRelief(ids, P) {
    let relief = 0;
    for (const id of ids) {
      const p = P[id];
      if (p && !p.inVhl && isLtirCapExempt(p)) {
        relief += p.contract.salary;
      }
    }
    return relief;
  }
  function teamBasePayroll(ids, P, phase = "season") {
    if (phase === "offseason") {
      return ids.reduce((s, id) => s + ((P[id]?.contract.years ?? 0) > 0 ? P[id].contract.salary : 0), 0);
    }
    return payroll(ids, P);
  }
  function effectivePayroll(team, P, phase = "season") {
    const base = teamBasePayroll(team.players, P, phase);
    const vhlRelief = phase === "offseason" ? 0 : teamVhlCapRelief(team.players, P);
    const ltirRelief = phase === "offseason" ? 0 : teamLtirCapRelief(team.players, P);
    return Math.max(0, base - vhlRelief - ltirRelief + (phase === "offseason" ? 0 : team.deadCap ?? 0));
  }
  function buyoutDeadCap(salary) {
    return Math.round(salary * BUYOUT_DEAD_CAP_SHARE / 1e5) * 1e5;
  }
  function clubPayrollBudget(state, teamId) {
    const clubCap = state.teams[teamId]?.salaryCap;
    return typeof clubCap === "number" && Number.isFinite(clubCap) && clubCap > 0 ? clubCap : null;
  }
  function signingHardCap(state, teamId) {
    const leagueCap = state.league.salaryCap;
    if (clubPayrollBudget(state, teamId) !== null) return leagueCap > 0 ? leagueCap : Number.POSITIVE_INFINITY;
    return leagueCap;
  }
  function teamSalaryCap(state, teamId) {
    const leagueCap = state.league.salaryCap;
    const clubCap = clubPayrollBudget(state, teamId);
    if (clubCap !== null) {
      return leagueCap > 0 ? Math.min(leagueCap, clubCap) : clubCap;
    }
    return leagueCap;
  }
  function capExcess(state, teamId) {
    const t = state.teams[teamId];
    if (!t) return 0;
    return Math.max(0, effectivePayroll(t, state.players, state.phase) - teamSalaryCap(state, teamId));
  }
  function dailyCapFine(excess) {
    if (excess <= 0) return 0;
    return Math.max(5e5, Math.round(excess / 170 * 3 / 1e5) * 1e5);
  }
  function recomputePoints(r) {
    const earned = 2 * (r.w + r.otw + r.sow) + r.otl + r.sol;
    return Math.max(0, earned - (r.capPenaltyPoints ?? 0));
  }
  function capSuspendedPlayers(state, teamId) {
    if (state.phase === "offseason" || state.day < CAP_GRACE_DAYS) return [];
    const excess = capExcess(state, teamId);
    if (excess <= 0) return [];
    const t = state.teams[teamId];
    const P = state.players;
    const healthyGoalies = t.players.filter((id) => P[id] && isGoalie(P[id]) && !isUnavailable(P[id], state.phase) && !P[id].inVhl);
    const candidates = t.players.map((id) => P[id]).filter((p) => !!p && !isUnavailable(p, state.phase) && !p.inVhl && p.contract.salary > 0).sort((a, b) => b.contract.salary - a.contract.salary || a.overall - b.overall);
    const suspended = [];
    let covered = 0;
    let goaliesLeft = healthyGoalies.length;
    for (const p of candidates) {
      if (covered >= excess) break;
      if (isGoalie(p) && goaliesLeft <= 1) continue;
      if (isGoalie(p)) goaliesLeft--;
      suspended.push(p.id);
      covered += p.contract.salary;
    }
    return suspended;
  }
  function getCapSummary(state, teamId) {
    const t = state.teams[teamId];
    const leagueCap = state.league.salaryCap;
    const clubCap = typeof t.salaryCap === "number" && Number.isFinite(t.salaryCap) && t.salaryCap > 0 ? t.salaryCap : void 0;
    const cap = teamSalaryCap(state, teamId);
    const basePayroll = teamBasePayroll(t.players, state.players, state.phase);
    const vhlRelief = state.phase === "offseason" ? 0 : teamVhlCapRelief(t.players, state.players);
    const ltirRelief = state.phase === "offseason" ? 0 : teamLtirCapRelief(t.players, state.players);
    const deadCap = state.phase === "offseason" ? 0 : t.deadCap ?? 0;
    const totalPayroll = Math.max(0, basePayroll - vhlRelief - ltirRelief + deadCap);
    const excess = Math.max(0, totalPayroll - cap);
    const over = excess > 0;
    const graceDaysLeft = state.phase === "season" ? Math.max(0, CAP_GRACE_DAYS - state.day) : 0;
    const sanctionsActive = over && state.phase !== "offseason" && state.day >= CAP_GRACE_DAYS;
    const suspendedIds = sanctionsActive ? capSuspendedPlayers(state, teamId) : [];
    return {
      basePayroll,
      vhlRelief,
      ltirRelief,
      deadCap,
      totalPayroll,
      cap,
      leagueCap: leagueCap ?? 0,
      clubCap: clubCap ?? null,
      debt: clubCap !== void 0 ? Math.max(0, totalPayroll - clubCap) : 0,
      space: cap - totalPayroll,
      excess,
      over,
      sanctionsActive,
      graceDaysLeft,
      suspendedIds,
      dailyFine: over && state.phase !== "offseason" ? dailyCapFine(excess) : 0,
      violationDays: t.capViolationDays ?? 0,
      violationGames: t.capViolationGames ?? 0,
      pointsDeducted: t.record.capPenaltyPoints ?? 0,
      finesTotal: t.capFinesTotal ?? 0
    };
  }

  // src/game/chemistry.ts
  var ARCHETYPES = {
    sniper: { id: "sniper", short: "\u0421\u041D\u041F", label: "\u0421\u043D\u0430\u0439\u043F\u0435\u0440", color: "#E5323E" },
    playmaker: { id: "playmaker", short: "\u0414\u0418\u0421", label: "\u0414\u0438\u0441\u043F\u0435\u0442\u0447\u0435\u0440", color: "#8FD8F0" },
    twoway: { id: "twoway", short: "\u0414\u0412\u0423", label: "\u0414\u0432\u0443\u0441\u0442\u043E\u0440\u043E\u043D\u043D\u0438\u0439", color: "#3FCF8E" },
    power: { id: "power", short: "\u0421\u0418\u041B", label: "\u0421\u0438\u043B\u043E\u0432\u0438\u043A", color: "#F2B544" },
    universal: { id: "universal", short: "\u0423\u041D\u0418", label: "\u0423\u043D\u0438\u0432\u0435\u0440\u0441\u0430\u043B", color: "#B9C7DA" },
    offensive_d: { id: "offensive_d", short: "\u0410\u0422\u0417", label: "\u0410\u0442\u0430\u043A\u0443\u044E\u0449\u0438\u0439 \u0437\u0430\u0449.", color: "#8FD8F0" },
    stayhome_d: { id: "stayhome_d", short: "\u0414\u041E\u041C", label: "\u0414\u043E\u043C\u043E\u0441\u0435\u0434", color: "#F2B544" },
    twoway_d: { id: "twoway_d", short: "\u0414\u0412\u0417", label: "\u0414\u0432\u0443\u0441\u0442\u043E\u0440\u043E\u043D\u043D\u0438\u0439 \u0437\u0430\u0449.", color: "#3FCF8E" },
    butterfly_g: { id: "butterfly_g", short: "\u0420\u0424\u041B", label: "\u0412\u0440\u0430\u0442\u0430\u0440\u044C-\u0440\u0435\u0430\u043A\u0446\u0438\u044F", color: "#8FD8F0" },
    positional_g: { id: "positional_g", short: "\u041F\u041E\u0417", label: "\u041F\u043E\u0437\u0438\u0446\u0438\u043E\u043D\u043D\u044B\u0439 \u0412\u0420", color: "#3FCF8E" }
  };
  function getArchetype(p) {
    const s = p.skills;
    if (isGoalie(p)) {
      return (s.reflexes ?? 65) >= (s.positioning ?? 65) + 2 ? ARCHETYPES.butterfly_g : ARCHETYPES.positional_g;
    }
    if (isDefense(p)) {
      const off = ((s.passing ?? 65) + (s.puckControl ?? 65) + (s.shooting ?? 60)) / 3;
      const def = ((s.defense ?? 65) + (s.checking ?? 65)) / 2;
      if (off >= def + 2.5) return ARCHETYPES.offensive_d;
      if (def >= off + 6.5) return ARCHETYPES.stayhome_d;
      return ARCHETYPES.twoway_d;
    }
    const sh = s.shooting ?? 65;
    const pa = (s.passing ?? 65) * 0.65 + (s.puckControl ?? 65) * 0.35;
    const df = s.defense ?? 62;
    const ch = s.checking ?? 62;
    if (sh >= pa + 3 && sh >= df + 4) return ARCHETYPES.sniper;
    if (pa >= sh + 2.5 && pa >= df + 3) return ARCHETYPES.playmaker;
    if (ch >= 73 && (p.weight >= 89 || ch >= sh + 4)) return ARCHETYPES.power;
    if (df >= 71 && df >= sh - 2) return ARCHETYPES.twoway;
    return ARCHETYPES.universal;
  }
  function unitChemKey(ids) {
    const valid = ids.filter((x) => !!x).sort();
    return valid.length >= 2 ? valid.join("|") : null;
  }
  function calcForwardChemistry(ids, P, chemGP, practice) {
    const ps = (ids ?? []).map((id) => id ? P[id] : null).filter((p) => !!p && isForward(p));
    if (ps.length < 3) {
      return { score: ps.length === 0 ? 0 : -2, gamesTogether: 0, summary: "\u041D\u0435\u043F\u043E\u043B\u043D\u0430\u044F \u0442\u0440\u043E\u0439\u043A\u0430", roles: ps.map(getArchetype) };
    }
    const roles = ps.map(getArchetype);
    const rIds = roles.map((r) => r.id);
    let pts = 0;
    const notes = [];
    const hasSnp = rIds.includes("sniper");
    const hasPlay = rIds.includes("playmaker");
    const hasGlue = rIds.includes("twoway") || rIds.includes("power") || rIds.includes("universal");
    if (hasSnp && hasPlay && hasGlue) {
      pts += 2.5;
      notes.push("\u0438\u0434\u0435\u0430\u043B\u044C\u043D\u044B\u0439 \u0431\u0430\u043B\u0430\u043D\u0441 \u0440\u043E\u043B\u0435\u0439");
    } else if (hasSnp && hasPlay || hasPlay && hasGlue || hasSnp && hasGlue) {
      pts += 1.2;
      notes.push("\u0434\u043E\u043F\u043E\u043B\u043D\u044F\u044E\u0449\u0438\u0435 \u0440\u043E\u043B\u0438");
    } else if (rIds[0] === rIds[1] && rIds[1] === rIds[2] && rIds[0] !== "universal" && rIds[0] !== "twoway") {
      pts -= 2.2;
      notes.push("\u0442\u0440\u0438 \u043E\u0434\u043D\u043E\u0442\u0438\u043F\u043D\u044B\u0445 \u0438\u0433\u0440\u043E\u043A\u0430");
    }
    const cPlayer = ids?.[0] ? P[ids[0]] : null;
    if (cPlayer) {
      if (cPlayer.position === "C") pts += 0.5;
      else {
        pts -= 1;
        notes.push("\u043A\u0440\u0430\u0439\u043D\u0438\u0439 \u043D\u0430 \u0442\u043E\u0447\u043A\u0435 \u0432\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u043D\u0438\u044F");
      }
    }
    if (ps.some((p) => p.hand === "L") && ps.some((p) => p.hand === "R")) {
      pts += 0.5;
    }
    const key = unitChemKey(ids ?? []);
    const gp = key && chemGP ? chemGP[key] ?? 0 : 0;
    if (gp >= 12) {
      pts += 2;
      notes.push(`\u0441\u044B\u0433\u0440\u0430\u043D\u044B (${gp} \u0438\u0433\u0440)`);
    } else if (gp >= 4) {
      pts += 1;
      notes.push(`${gp} \u0438\u0433\u0440 \u0432\u043C\u0435\u0441\u0442\u0435`);
    }
    const sessions = key ? Math.max(0, Math.min(12, practice?.[key] ?? 0)) : 0;
    if (sessions >= 3) {
      pts += Math.min(1, sessions / 6);
      notes.push(`\u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043E\u043A \u0432\u043C\u0435\u0441\u0442\u0435: ${sessions}`);
    }
    const score = clamp(Math.round(pts), -5, 5);
    return {
      score,
      gamesTogether: gp,
      summary: notes.join(" \xB7 ") || "\u0441\u0442\u0430\u043D\u0434\u0430\u0440\u0442\u043D\u043E\u0435 \u0441\u043E\u0447\u0435\u0442\u0430\u043D\u0438\u0435",
      roles
    };
  }
  function calcDefenseChemistry(ids, P, chemGP, practice) {
    const ps = (ids ?? []).map((id) => id ? P[id] : null).filter((p) => !!p && isDefense(p));
    if (ps.length < 2) {
      return { score: ps.length === 0 ? 0 : -2, gamesTogether: 0, summary: "\u041D\u0435\u043F\u043E\u043B\u043D\u0430\u044F \u043F\u0430\u0440\u0430", roles: ps.map(getArchetype) };
    }
    const roles = ps.map(getArchetype);
    const [a, b] = roles.map((r) => r.id);
    let pts = 0;
    const notes = [];
    if (a === "offensive_d" && b === "stayhome_d" || b === "offensive_d" && a === "stayhome_d") {
      pts += 2.5;
      notes.push("\u043F\u0430\u043A\u043C\u0443\u0432\u0435\u0440 + \u0434\u043E\u043C\u043E\u0441\u0435\u0434");
    } else if (a === "twoway_d" || b === "twoway_d") {
      pts += 1.2;
      notes.push("\u043D\u0430\u0434\u0451\u0436\u043D\u0430\u044F \u043F\u0430\u0440\u0430");
    } else if (a === "offensive_d" && b === "offensive_d") {
      pts -= 2;
      notes.push("\u0434\u0432\u0430 \u0430\u0442\u0430\u043A\u0443\u044E\u0449\u0438\u0445 \u0431\u0435\u0437 \u0441\u0442\u0440\u0430\u0445\u043E\u0432\u043A\u0438");
    }
    if (ps[0].hand !== ps[1].hand) {
      pts += 1;
      notes.push("\u043B\u0435\u0432\u044B\u0439 + \u043F\u0440\u0430\u0432\u044B\u0439 \u0445\u0432\u0430\u0442");
    }
    const key = unitChemKey(ids ?? []);
    const gp = key && chemGP ? chemGP[key] ?? 0 : 0;
    if (gp >= 12) {
      pts += 1.5;
      notes.push(`\u0441\u044B\u0433\u0440\u0430\u043D\u044B (${gp} \u0438\u0433\u0440)`);
    } else if (gp >= 4) {
      pts += 0.8;
      notes.push(`${gp} \u0438\u0433\u0440 \u0432\u043C\u0435\u0441\u0442\u0435`);
    }
    const sessions = key ? Math.max(0, Math.min(12, practice?.[key] ?? 0)) : 0;
    if (sessions >= 3) {
      pts += Math.min(1, sessions / 6);
      notes.push(`\u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043E\u043A \u0432\u043C\u0435\u0441\u0442\u0435: ${sessions}`);
    }
    const score = clamp(Math.round(pts), -5, 5);
    return {
      score,
      gamesTogether: gp,
      summary: notes.join(" \xB7 ") || "\u0441\u0442\u0430\u043D\u0434\u0430\u0440\u0442\u043D\u0430\u044F \u043F\u0430\u0440\u0430",
      roles
    };
  }
  function recordLineupChemistryGP(team, lineup) {
    const map = { ...team.chemGP ?? {} };
    const active = /* @__PURE__ */ new Set();
    for (const f of lineup.F) {
      const k = unitChemKey(f);
      if (k) {
        map[k] = (map[k] ?? 0) + 1;
        active.add(k);
      }
    }
    for (const d of lineup.D) {
      const k = unitChemKey(d);
      if (k) {
        map[k] = (map[k] ?? 0) + 1;
        active.add(k);
      }
    }
    const entries = Object.entries(map);
    if (entries.length > 16) {
      entries.sort((a, b) => (active.has(b[0]) ? 1e3 : 0) + b[1] - ((active.has(a[0]) ? 1e3 : 0) + a[1]));
      const pruned = {};
      for (const [k, v] of entries.slice(0, 14)) pruned[k] = v;
      team.chemGP = pruned;
    } else {
      team.chemGP = map;
    }
  }
  function leaderScore(p) {
    if (isGoalie(p)) return -999;
    const ageBonus = p.age >= 28 ? 14 : p.age >= 25 ? 9 : p.age >= 23 ? 3 : -8;
    return p.overall * 1.15 + ageBonus + (p.morale - 65) * 0.25 + ((p.skills.defense ?? 65) - 65) * 0.15;
  }
  function ensureCaptains(team, P) {
    const valid = new Set(team.players.filter((id) => P[id] && !isGoalie(P[id]) && !P[id].inVhl));
    let cap = team.captainId && valid.has(team.captainId) ? team.captainId : null;
    const assts = (team.assistantIds ?? []).filter((id) => valid.has(id) && id !== cap);
    const candidates = [...valid].map((id) => P[id]).sort((a, b) => leaderScore(b) - leaderScore(a));
    if (!cap && candidates.length > 0) {
      cap = candidates[0].id;
    }
    for (const c of candidates) {
      if (assts.length >= 2) break;
      if (c.id !== cap && !assts.includes(c.id)) assts.push(c.id);
    }
    team.captainId = cap;
    team.assistantIds = assts.slice(0, 2);
  }
  function assignTeamRole(t, P, playerId, role) {
    t.assistantIds ?? (t.assistantIds = []);
    if (role === "C") {
      const oldCap = t.captainId;
      t.captainId = playerId;
      t.assistantIds = t.assistantIds.filter((id) => id !== playerId);
      if (oldCap && oldCap !== playerId && t.assistantIds.length < 2) t.assistantIds.push(oldCap);
    } else if (role === "A") {
      if (t.captainId === playerId) t.captainId = null;
      if (!t.assistantIds.includes(playerId)) {
        if (t.assistantIds.length >= 2) t.assistantIds.shift();
        t.assistantIds.push(playerId);
      }
      ensureCaptains(t, P);
    } else {
      if (t.captainId === playerId) t.captainId = null;
      t.assistantIds = t.assistantIds.filter((id) => id !== playerId);
      ensureCaptains(t, P);
    }
  }
  function teamLeadershipBonus(team, P) {
    if (!team) return 0;
    let b = 0;
    const c = team.captainId ? P[team.captainId] : null;
    if (c && !c.injury && !c.inVhl) {
      b += c.age >= 26 && c.morale >= 70 ? 0.9 : 0.4;
    }
    for (const aid of team.assistantIds ?? []) {
      const a = P[aid];
      if (a && !a.injury && !a.inVhl && a.age >= 25) b += 0.3;
    }
    return clamp(b, 0, 1.5);
  }
  function hasCaptainMentorOnLine(team, P, youthId) {
    const leaders = new Set(
      [team.captainId, ...team.assistantIds ?? []].filter(
        (id) => !!id && !!P[id] && P[id].age >= 26 && !P[id].injury
      )
    );
    if (!leaders.size) return false;
    for (const line of team.lineup.F) {
      if (line.includes(youthId) && line.some((id) => id && leaders.has(id))) return true;
    }
    for (const pair2 of team.lineup.D) {
      if (pair2.includes(youthId) && pair2.some((id) => id && leaders.has(id))) return true;
    }
    return false;
  }
  function goalieFreshness(p) {
    if (!p) return 100;
    return clamp(Math.round(100 - (p.fatigue ?? 0)), 0, 100);
  }
  function effectiveGoalieOvr(p, roadStreak = 0) {
    if (!p) return 55;
    const fresh2 = goalieFreshness(p);
    let pen = 0;
    if (fresh2 < 45) pen = 6 + Math.round((45 - fresh2) * 0.15);
    else if (fresh2 < 65) pen = Math.round((65 - fresh2) * 0.18);
    if (roadStreak >= 4) pen += 1;
    if (p.injury && p.playingThroughInjury) pen += 3;
    return clamp(p.overall - pen, 45, 99);
  }
  var FORECHECK_INFO = {
    aggressive: {
      label: "\u0410\u043A\u0442\u0438\u0432\u043D\u044B\u0439 \u0444\u043E\u0440\u0447\u0435\u043A\u0438\u043D\u0433 2-1-2",
      short: "2-1-2 \u041F\u0440\u0435\u0441\u0441\u0438\u043D\u0433",
      desc: "\u0412\u044B\u0441\u043E\u043A\u043E\u0435 \u0434\u0430\u0432\u043B\u0435\u043D\u0438\u0435 \u0432 \u0447\u0443\u0436\u043E\u0439 \u0437\u043E\u043D\u0435: +10% \u043A \u0431\u0440\u043E\u0441\u043A\u0430\u043C \u0438 \u043E\u0441\u0442\u0440\u043E\u0442\u0435 \u0430\u0442\u0430\u043A, \u0431\u043E\u043B\u044C\u0448\u0435 \u0441\u0438\u043B\u043E\u0432\u044B\u0445, \u043D\u043E \u0432\u044B\u0448\u0435 \u0440\u0438\u0441\u043A \u043A\u043E\u043D\u0442\u0440\u0430\u0442\u0430\u043A \u0438 \u0443\u0434\u0430\u043B\u0435\u043D\u0438\u0439.",
      shotMult: 1.1,
      oppShotMult: 1.04,
      penMult: 1.14,
      hitMult: 1.25,
      xgMult: 1.05,
      oppXgMult: 1.07
    },
    balanced: {
      label: "\u0421\u0431\u0430\u043B\u0430\u043D\u0441\u0438\u0440\u043E\u0432\u0430\u043D\u043D\u044B\u0439 1-2-2",
      short: "1-2-2 \u0411\u0430\u043B\u0430\u043D\u0441",
      desc: `\u041A\u043B\u0430\u0441\u0441\u0438\u0447\u0435\u0441\u043A\u0430\u044F \u0441\u0438\u0441\u0442\u0435\u043C\u0430 ${LG()} \u0431\u0435\u0437 \u043F\u0435\u0440\u0435\u043A\u043E\u0441\u043E\u0432 \u043C\u0435\u0436\u0434\u0443 \u0434\u0430\u0432\u043B\u0435\u043D\u0438\u0435\u043C \u0438 \u043F\u043B\u043E\u0442\u043D\u043E\u0441\u0442\u044C\u044E \u0441\u0440\u0435\u0434\u043D\u0435\u0439 \u0437\u043E\u043D\u044B.`,
      shotMult: 1,
      oppShotMult: 1,
      penMult: 1,
      hitMult: 1,
      xgMult: 1,
      oppXgMult: 1
    },
    trap: {
      label: "\u041E\u0442\u043A\u0430\u0442 / \u041A\u0430\u043F\u043A\u0430\u043D 1-3-1",
      short: "1-3-1 \u041A\u0430\u043F\u043A\u0430\u043D",
      desc: "\u041F\u043B\u043E\u0442\u043D\u044B\u0439 \u0437\u0430\u0441\u043B\u043E\u043D \u043D\u0430 \u0441\u0438\u043D\u0435\u0439 \u043B\u0438\u043D\u0438\u0438: \u0441\u043D\u0438\u0436\u0430\u0435\u0442 \u0442\u0435\u043C\u043F \u043C\u0430\u0442\u0447\u0430, \u0440\u0435\u0436\u0435\u0442 \u043C\u043E\u043C\u0435\u043D\u0442\u044B \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430 (\u221213% xG), \u0438\u0434\u0435\u0430\u043B\u044C\u043D\u043E \u0434\u043B\u044F \u0443\u0434\u0435\u0440\u0436\u0430\u043D\u0438\u044F \u0441\u0447\u0451\u0442\u0430.",
      shotMult: 0.9,
      oppShotMult: 0.87,
      penMult: 0.88,
      hitMult: 0.85,
      xgMult: 0.96,
      oppXgMult: 0.87
    }
  };
  var ATTACK_STYLE_INFO = {
    shoot: {
      label: "\u041D\u0430\u0431\u0440\u043E\u0441\u044B \u0438 \u0442\u0440\u0430\u0444\u0438\u043A \u043D\u0430 \u043F\u044F\u0442\u0430\u043A\u0435",
      short: "\u0411\u0440\u043E\u0441\u043A\u0438 \u043E\u0442 \u0441\u0438\u043D\u0435\u0439",
      desc: "\u0411\u0440\u043E\u0441\u0430\u0442\u044C \u043F\u0440\u0438 \u043B\u044E\u0431\u043E\u0439 \u0432\u043E\u0437\u043C\u043E\u0436\u043D\u043E\u0441\u0442\u0438 \u0438 \u0437\u0430\u043A\u0440\u044B\u0432\u0430\u0442\u044C \u043E\u0431\u0437\u043E\u0440 \u0432\u0440\u0430\u0442\u0430\u0440\u044E: \u0431\u043E\u043B\u044C\u0448\u0435 \u0431\u0440\u043E\u0441\u043A\u043E\u0432 \u0438 \u0434\u043E\u0431\u0438\u0432\u0430\u043D\u0438\u0439.",
      shotMult: 1.1,
      xgMult: 0.93
    },
    balanced: {
      label: "\u041A\u043E\u043C\u0431\u0438\u043D\u0430\u0446\u0438\u043E\u043D\u043D\u0430\u044F \u0430\u0442\u0430\u043A\u0430",
      short: "\u041A\u043E\u043C\u0431\u0438\u043D\u0430\u0446\u0438\u0438",
      desc: "\u0421\u043E\u0447\u0435\u0442\u0430\u043D\u0438\u0435 \u0431\u0440\u043E\u0441\u043A\u043E\u0432 \u0441\u0445\u043E\u0434\u0443 \u0438 \u043F\u043E\u0437\u0438\u0446\u0438\u043E\u043D\u043D\u043E\u0433\u043E \u0440\u043E\u0437\u044B\u0433\u0440\u044B\u0448\u0430.",
      shotMult: 1,
      xgMult: 1
    },
    cycle: {
      label: "\u0420\u043E\u0437\u044B\u0433\u0440\u044B\u0448 \u0434\u043E \u0432\u0435\u0440\u043D\u043E\u0433\u043E",
      short: "\u0414\u043E \u0432\u0435\u0440\u043D\u043E\u0433\u043E",
      desc: "\u041C\u0435\u043D\u044C\u0448\u0435 \u0431\u0440\u043E\u0441\u043A\u043E\u0432 \u0441 \u043F\u0435\u0440\u0438\u043C\u0435\u0442\u0440\u0430, \u043D\u043E \u043D\u0430\u043C\u043D\u043E\u0433\u043E \u043E\u043F\u0430\u0441\u043D\u0435\u0435 \u043C\u043E\u043C\u0435\u043D\u0442\u044B \u0438\u0437 \u0441\u043B\u043E\u0442\u0430 \u0438 \u043D\u0430 \u0434\u0430\u043B\u044C\u043D\u0435\u0439 \u0448\u0442\u0430\u043D\u0433\u0435 (+11% \u043A xG \u0431\u0440\u043E\u0441\u043A\u0430).",
      shotMult: 0.9,
      xgMult: 1.11
    }
  };
  var PULL_GOALIE_INFO = {
    early: { label: "\u0420\u0430\u043D\u043D\u0438\u0439 \u0440\u0438\u0441\u043A (\u0437\u0430 3:00)", short: "\u0417\u0430 3:00", secondsLeft: 180 },
    normal: { label: "\u0421\u0442\u0430\u043D\u0434\u0430\u0440\u0442 (\u0437\u0430 2:15)", short: "\u0417\u0430 2:15", secondsLeft: 135 },
    never: { label: "\u041D\u0435 \u0441\u043D\u0438\u043C\u0430\u0442\u044C \u0430\u0432\u0442\u043E", short: "\u041D\u0435 \u0441\u043D\u0438\u043C\u0430\u0442\u044C", secondsLeft: 0 }
  };
  function getTeamTactics(team) {
    return team?.tactics ? { ...defaultTactics(), ...team.tactics } : defaultTactics();
  }
  function practiceLineup(team, P) {
    const map = { ...team.chemPractice ?? {} };
    const active = [];
    for (const [units, size] of [[team.lineup.F, 3], [team.lineup.D, 2]]) for (const ids of units) {
      const valid = ids.filter((id) => !!id && !!P[id] && team.players.includes(id) && !P[id].injury);
      if (valid.length !== size || new Set(valid).size !== size) continue;
      const key = unitChemKey(valid);
      active.push(key);
      map[key] = Math.min(12, (map[key] ?? 0) + 1);
    }
    team.chemPractice = Object.fromEntries(Object.entries(map).sort((a, b) => Number(active.includes(b[0])) - Number(active.includes(a[0])) || b[1] - a[1]).slice(0, 24));
  }

  // src/game/fictionalNames.ts
  var RU_FIRST = [
    "\u0410\u043B\u0435\u043A\u0441\u0430\u043D\u0434\u0440",
    "\u0410\u043B\u0435\u043A\u0441\u0435\u0439",
    "\u0410\u043D\u0430\u0442\u043E\u043B\u0438\u0439",
    "\u0410\u043D\u0434\u0440\u0435\u0439",
    "\u0410\u043D\u0442\u043E\u043D",
    "\u0410\u0440\u043A\u0430\u0434\u0438\u0439",
    "\u0410\u0440\u0441\u0435\u043D\u0438\u0439",
    "\u0410\u0440\u0442\u0451\u043C",
    "\u0411\u043E\u0433\u0434\u0430\u043D",
    "\u0411\u043E\u0440\u0438\u0441",
    "\u0412\u0430\u0434\u0438\u043C",
    "\u0412\u0430\u043B\u0435\u0440\u0438\u0439",
    "\u0412\u0430\u0441\u0438\u043B\u0438\u0439",
    "\u0412\u0438\u043A\u0442\u043E\u0440",
    "\u0412\u0438\u0442\u0430\u043B\u0438\u0439",
    "\u0412\u043B\u0430\u0434\u0438\u043C\u0438\u0440",
    "\u0412\u043B\u0430\u0434\u0438\u0441\u043B\u0430\u0432",
    "\u0412\u0441\u0435\u0432\u043E\u043B\u043E\u0434",
    "\u0412\u044F\u0447\u0435\u0441\u043B\u0430\u0432",
    "\u0413\u0430\u0432\u0440\u0438\u0438\u043B",
    "\u0413\u0435\u043D\u043D\u0430\u0434\u0438\u0439",
    "\u0413\u0435\u043E\u0440\u0433\u0438\u0439",
    "\u0413\u043B\u0435\u0431",
    "\u0413\u0440\u0438\u0433\u043E\u0440\u0438\u0439",
    "\u0414\u0430\u043D\u0438\u0438\u043B",
    "\u0414\u0435\u043D\u0438\u0441",
    "\u0414\u043C\u0438\u0442\u0440\u0438\u0439",
    "\u0415\u0432\u0433\u0435\u043D\u0438\u0439",
    "\u0415\u0433\u043E\u0440",
    "\u0415\u043B\u0438\u0441\u0435\u0439",
    "\u0417\u0430\u0445\u0430\u0440",
    "\u0418\u0432\u0430\u043D",
    "\u0418\u0433\u043D\u0430\u0442",
    "\u0418\u0433\u043E\u0440\u044C",
    "\u0418\u043B\u044C\u044F",
    "\u041A\u0438\u0440\u0438\u043B\u043B",
    "\u041A\u043E\u043D\u0441\u0442\u0430\u043D\u0442\u0438\u043D",
    "\u041B\u0435\u0432",
    "\u041B\u0435\u043E\u043D\u0438\u0434",
    "\u041C\u0430\u043A\u0430\u0440",
    "\u041C\u0430\u043A\u0441\u0438\u043C",
    "\u041C\u0430\u0440\u043A",
    "\u041C\u0430\u0442\u0432\u0435\u0439",
    "\u041C\u0438\u0440\u043E\u043D",
    "\u041C\u0438\u0445\u0430\u0438\u043B",
    "\u041D\u0438\u043A\u0438\u0442\u0430",
    "\u041D\u0438\u043A\u043E\u043B\u0430\u0439",
    "\u041E\u043B\u0435\u0433",
    "\u041F\u0430\u0432\u0435\u043B",
    "\u041F\u043B\u0430\u0442\u043E\u043D",
    "\u041F\u0440\u043E\u0445\u043E\u0440",
    "\u0420\u043E\u043C\u0430\u043D",
    "\u0420\u043E\u0441\u0442\u0438\u0441\u043B\u0430\u0432",
    "\u0420\u0443\u0441\u043B\u0430\u043D",
    "\u0421\u0430\u0432\u0435\u043B\u0438\u0439",
    "\u0421\u0432\u044F\u0442\u043E\u0441\u043B\u0430\u0432",
    "\u0421\u0435\u043C\u0451\u043D",
    "\u0421\u0435\u0440\u0433\u0435\u0439",
    "\u0421\u0442\u0435\u043F\u0430\u043D",
    "\u0422\u0438\u043C\u043E\u0444\u0435\u0439",
    "\u0422\u0438\u043C\u0443\u0440",
    "\u0422\u0440\u043E\u0444\u0438\u043C",
    "\u0424\u0451\u0434\u043E\u0440",
    "\u0424\u0438\u043B\u0438\u043F\u043F",
    "\u042D\u0434\u0443\u0430\u0440\u0434",
    "\u042E\u0440\u0438\u0439",
    "\u042F\u0440\u043E\u0441\u043B\u0430\u0432"
  ];
  var RU_LAST = [
    "\u0410\u0432\u0435\u0440\u043A\u0438\u043D",
    "\u0411\u0443\u0440\u043E\u0432\u0446\u0435\u0432",
    "\u0410\u043B\u0442\u044B\u043D\u043E\u0432",
    "\u0410\u0440\u0442\u044E\u0445\u043E\u0432",
    "\u0411\u0430\u0440\u0445\u0430\u0442\u043E\u0432",
    "\u0411\u0430\u0442\u0443\u0440\u0438\u043D",
    "\u0411\u0435\u043B\u043E\u0433\u0443\u0440\u043E\u0432",
    "\u0411\u0435\u0440\u0434\u043D\u0438\u043A\u043E\u0432",
    "\u0411\u0435\u0440\u0435\u0437\u0438\u043D",
    "\u0411\u043B\u0438\u043D\u043E\u0432",
    "\u0411\u043E\u0431\u044B\u043B\u0451\u0432",
    "\u0411\u043E\u0433\u043E\u043B\u044E\u0431\u043E\u0432",
    "\u0411\u043E\u0440\u043E\u0434\u0443\u043B\u0438\u043D",
    "\u0411\u043E\u0447\u043A\u0430\u0440\u0451\u0432",
    "\u0411\u0440\u0430\u0433\u0438\u043D",
    "\u0411\u0443\u0440\u043C\u0438\u0441\u0442\u0440\u043E\u0432",
    "\u0412\u0430\u0440\u0444\u043E\u043B\u043E\u043C\u0435\u0435\u0432",
    "\u0412\u0435\u0434\u0435\u0440\u043D\u0438\u043A\u043E\u0432",
    "\u0412\u0435\u0440\u0448\u0438\u043D\u0438\u043D",
    "\u0412\u0435\u0441\u0435\u043B\u043E\u0432",
    "\u0412\u0435\u0442\u043B\u0443\u0433\u0438\u043D",
    "\u0412\u0438\u0445\u043E\u0440\u0435\u0432",
    "\u0412\u043E\u0434\u043E\u043F\u044C\u044F\u043D\u043E\u0432",
    "\u0412\u043E\u043B\u043E\u043A\u0438\u0442\u0438\u043D",
    "\u0412\u043E\u0440\u043E\u0442\u043D\u0438\u043A\u043E\u0432",
    "\u0412\u044C\u044E\u0433\u0438\u043D",
    "\u0413\u043B\u0430\u0434\u044B\u0448\u0435\u0432",
    "\u0413\u043B\u0443\u0445\u0430\u0440\u0451\u0432",
    "\u0413\u043E\u043B\u043E\u0432\u0430\u043D\u043E\u0432",
    "\u0413\u043E\u043D\u0447\u0430\u0440\u0435\u043D\u043A\u043E",
    "\u0413\u043E\u0440\u0431\u0430\u0447\u0435\u0432\u0441\u043A\u0438\u0439",
    "\u0413\u043E\u0441\u0442\u0435\u0432",
    "\u0413\u0440\u0430\u043D\u0438\u0442\u043E\u0432",
    "\u0413\u0440\u0438\u0431\u0430\u043D\u043E\u0432",
    "\u0412\u044F\u0437\u0438\u0433\u0438\u043D",
    "\u0414\u0430\u0432\u044B\u0434\u043A\u0438\u043D",
    "\u0414\u0435\u0433\u0442\u044F\u0440\u0451\u0432",
    "\u0414\u043E\u043B\u0433\u043E\u043F\u043E\u043B\u043E\u0432",
    "\u0414\u043E\u0440\u043E\u0444\u0435\u0435\u0432",
    "\u0414\u0443\u0431\u0440\u043E\u0432\u0438\u043D",
    "\u0415\u043B\u0430\u0433\u0438\u043D",
    "\u0415\u0440\u0451\u043C\u0438\u043D",
    "\u0415\u0440\u0448\u043E\u0432",
    "\u0416\u0430\u0432\u043E\u0440\u043E\u043D\u043A\u043E\u0432",
    "\u0416\u0435\u0440\u0435\u0431\u0446\u043E\u0432",
    "\u0413\u0440\u0430\u0447\u0435\u0432\u0441\u043A\u0438\u0439",
    "\u0417\u0430\u0431\u0435\u043B\u0438\u043D",
    "\u0417\u0430\u0432\u044C\u044F\u043B\u043A\u0438\u043D",
    "\u0417\u0430\u0440\u0435\u0447\u043D\u044B\u0439",
    "\u0417\u0432\u043E\u043D\u0430\u0440\u0451\u0432",
    "\u0417\u0438\u043C\u0438\u043D",
    "\u0417\u043E\u0442\u043E\u0432",
    "\u0418\u0432\u0430\u0448\u043A\u0438\u043D",
    "\u0418\u0433\u043D\u0430\u0442\u044C\u0435\u0432",
    "\u0418\u0437\u043C\u0430\u0439\u043B\u043E\u0432",
    "\u041A\u0430\u043C\u044B\u0448\u0435\u0432",
    "\u041A\u0430\u043F\u0443\u0441\u0442\u0438\u043D",
    "\u041A\u0430\u0440\u0430\u0441\u0451\u0432",
    "\u041A\u0435\u0434\u0440\u043E\u0432",
    "\u041A\u043B\u0451\u043D\u043E\u0432",
    "\u041A\u043B\u044E\u0447\u0430\u0440\u0451\u0432",
    "\u0414\u044B\u043C\u043E\u0432",
    "\u041A\u043E\u043B\u043E\u043A\u043E\u043B\u044C\u0446\u0435\u0432",
    "\u0416\u0438\u043B\u044C\u0446\u043E\u0432",
    "\u041A\u043E\u043F\u044B\u043B\u043E\u0432",
    "\u041A\u043E\u0440\u0436\u0430\u0432\u0438\u043D",
    "\u041A\u043E\u0441\u0430\u0440\u0435\u0432",
    "\u041A\u043E\u0442\u0435\u043B\u044C\u043D\u0438\u043A\u043E\u0432",
    "\u041A\u043E\u0447\u0435\u0440\u0433\u0438\u043D",
    "\u041B\u0435\u0449\u0451\u0432",
    "\u041A\u0440\u0443\u0442\u0438\u043A\u043E\u0432",
    "\u041C\u043E\u0440\u043E\u0448\u043A\u0438\u043D",
    "\u041A\u0443\u043B\u0430\u0433\u0438\u043D",
    "\u041A\u0443\u043F\u0440\u0438\u044F\u043D\u043E\u0432",
    "\u041B\u0430\u043F\u0442\u0435\u0432",
    "\u041B\u0430\u0441\u0442\u043E\u0447\u043A\u0438\u043D",
    "\u041B\u0435\u0431\u0435\u0434\u044F\u043D\u0441\u043A\u0438\u0439",
    "\u041B\u0435\u0432\u0430\u0448\u043E\u0432",
    "\u041B\u0435\u0434\u043E\u0432\u0441\u043A\u043E\u0439",
    "\u041B\u0438\u043F\u0430\u0442\u043E\u0432",
    "\u041B\u0438\u0441\u0438\u0446\u044B\u043D",
    "\u041B\u043E\u0431\u0430\u043D\u043E\u0432",
    "\u041B\u0443\u043A\u0430\u0448\u0438\u043D",
    "\u041B\u044B\u043A\u043E\u0432",
    "\u041D\u0430\u0441\u0435\u0434\u043A\u0438\u043D",
    "\u041C\u0430\u0441\u043B\u0435\u043D\u043D\u0438\u043A\u043E\u0432",
    "\u041C\u0435\u0434\u0432\u0435\u0434\u043A\u043E\u0432",
    "\u041C\u0435\u043B\u0435\u043D\u0442\u044C\u0435\u0432",
    "\u041C\u0435\u0442\u0435\u043B\u0438\u0446\u044B\u043D",
    "\u041C\u0435\u0449\u0435\u0440\u044F\u043A\u043E\u0432",
    "\u041E\u043B\u0435\u043D\u0435\u0432",
    "\u041C\u043E\u0445\u043E\u0432",
    "\u041C\u0443\u0440\u0430\u0432\u044C\u0451\u0432",
    "\u041D\u0430\u0433\u043E\u0440\u043D\u044B\u0439",
    "\u041D\u0435\u0432\u0435\u0440\u043E\u0432",
    "\u041F\u0430\u0448\u0443\u0442\u0438\u043D",
    "\u041D\u0438\u043A\u0438\u0444\u043E\u0440\u043E\u0432",
    "\u041D\u043E\u0432\u043E\u0441\u0451\u043B\u043E\u0432",
    "\u041E\u0432\u0441\u044F\u043D\u043D\u0438\u043A\u043E\u0432",
    "\u041E\u0437\u0435\u0440\u043E\u0432",
    "\u0420\u043E\u043A\u043E\u0442\u043E\u0432",
    "\u041E\u043B\u044C\u0445\u043E\u0432\u0441\u043A\u0438\u0439",
    "\u041E\u043D\u043E\u0448\u043A\u0438\u043D",
    "\u041E\u0441\u0442\u0440\u043E\u0443\u043C\u043E\u0432",
    "\u041F\u0430\u0445\u043E\u043C\u043E\u0432",
    "\u041F\u0435\u0440\u0435\u043F\u0451\u043B\u043A\u0438\u043D",
    "\u041F\u0435\u0441\u0442\u043E\u0432",
    "\u041F\u043B\u0435\u0442\u043D\u0451\u0432",
    "\u041F\u043E\u0434\u0433\u043E\u0440\u043D\u044B\u0439",
    "\u041F\u043E\u043B\u043E\u0437\u043E\u0432",
    "\u041F\u043E\u0440\u043E\u0448\u0438\u043D",
    "\u041F\u0440\u043E\u043D\u0438\u043D",
    "\u041F\u0442\u0430\u0448\u043A\u0438\u043D",
    "\u041F\u0443\u0441\u0442\u043E\u0432\u0430\u043B\u043E\u0432",
    "\u041F\u0447\u0451\u043B\u043A\u0438\u043D",
    "\u0420\u0430\u043A\u0438\u0442\u0438\u043D",
    "\u0420\u0435\u043F\u043D\u0438\u043D",
    "\u0420\u043E\u0433\u043E\u0436\u0438\u043D",
    "\u0420\u043E\u0436\u0434\u0435\u0441\u0442\u0432\u0435\u043D\u0441\u043A\u0438\u0439",
    "\u0421\u0432\u0435\u0448\u043D\u0438\u043A\u043E\u0432",
    "\u0420\u044B\u0436\u0438\u043A\u043E\u0432",
    "\u0420\u044F\u0431\u0438\u043D\u0438\u043D",
    "\u0421\u0430\u0432\u043E\u0441\u0442\u044C\u044F\u043D\u043E\u0432",
    "\u0422\u0443\u043C\u0430\u043D\u043E\u0432",
    "\u0421\u0430\u0445\u0430\u0440\u043E\u0432",
    "\u0421\u0432\u0438\u0440\u0438\u0434\u043E\u0432",
    "\u0421\u0435\u0432\u0435\u0440\u0446\u0435\u0432",
    "\u0425\u0432\u043E\u0441\u0442\u043E\u0432",
    "\u0421\u0438\u043D\u0438\u0446\u044B\u043D",
    "\u0412\u0435\u0448\u043D\u044F\u043A\u043E\u0432",
    "\u0428\u0443\u0432\u0430\u0435\u0432",
    "\u0421\u043D\u0435\u0433\u0438\u0440\u0451\u0432",
    "\u0421\u043E\u0431\u043E\u043B\u0435\u0432\u0441\u043A\u0438\u0439",
    "\u0421\u043E\u0440\u043E\u043A\u0438\u043D",
    "\u0421\u0442\u0430\u0432\u0438\u0446\u043A\u0438\u0439",
    "\u0421\u0442\u0430\u0440\u043E\u0441\u0442\u0438\u043D",
    "\u0421\u0442\u0440\u0438\u0436\u043E\u0432",
    "\u0421\u0442\u0443\u0434\u0451\u043D\u043E\u0432",
    "\u0421\u0443\u0431\u0431\u043E\u0442\u0438\u043D",
    "\u0421\u0443\u0433\u0440\u043E\u0431\u043E\u0432",
    "\u0421\u0443\u0445\u043E\u043C\u043B\u0438\u043D\u043E\u0432",
    "\u0422\u0430\u0440\u0430\u043D\u043E\u0432",
    "\u0422\u0435\u0442\u0435\u0440\u0438\u043D",
    "\u0422\u0438\u0445\u043E\u043C\u0438\u0440\u043E\u0432",
    "\u0422\u043E\u043B\u043E\u043A\u043E\u043D\u043D\u0438\u043A\u043E\u0432",
    "\u0422\u0440\u0435\u0433\u0443\u0431\u043E\u0432",
    "\u0422\u0440\u043E\u0435\u043F\u043E\u043B\u044C\u0441\u043A\u0438\u0439",
    "\u0422\u0443\u0440\u0447\u0430\u043D\u0438\u043D\u043E\u0432",
    "\u0422\u0443\u0447\u043A\u043E\u0432",
    "\u0423\u0432\u0430\u0440\u043E\u0432",
    "\u0423\u043B\u044C\u044F\u043D\u043A\u0438\u043D",
    "\u0423\u0441\u043E\u043B\u044C\u0446\u0435\u0432",
    "\u0423\u0441\u0442\u0438\u043D\u043E\u0432",
    "\u0424\u0430\u0434\u0435\u0438\u0447\u0435\u0432",
    "\u0424\u0438\u043B\u0430\u0442\u043E\u0432",
    "\u0424\u043E\u043C\u0438\u0447\u0451\u0432",
    "\u0425\u0430\u0440\u0438\u0442\u043E\u043D\u043E\u0432",
    "\u0425\u043B\u0435\u0431\u043D\u0438\u043A\u043E\u0432",
    "\u0425\u043E\u043B\u043E\u0434\u043E\u0432",
    "\u0425\u043E\u0440\u043E\u0448\u0438\u043B\u043E\u0432",
    "\u0426\u0432\u0435\u0442\u043A\u043E\u0432",
    "\u0426\u044B\u043F\u043B\u0430\u043A\u043E\u0432",
    "\u0427\u0430\u0439\u043A\u0438\u043D",
    "\u0427\u0435\u0440\u0451\u043C\u0443\u0445\u0438\u043D",
    "\u0427\u0435\u0440\u043D\u043E\u044F\u0440\u043E\u0432",
    "\u0427\u0438\u0436\u043E\u0432",
    "\u0428\u0430\u043C\u043E\u0432",
    "\u0428\u0430\u043F\u043E\u0448\u043D\u0438\u043A\u043E\u0432",
    "\u0428\u0435\u0431\u0430\u043B\u0438\u043D",
    "\u0428\u0435\u043B\u0435\u0441\u0442\u043E\u0432",
    "\u0428\u0438\u043B\u043E\u0432",
    "\u0428\u0438\u0440\u044F\u0435\u0432",
    "\u0428\u043C\u0435\u043B\u0451\u0432",
    "\u0429\u0435\u0433\u043B\u043E\u0432",
    "\u0429\u0435\u0440\u0431\u0438\u043D\u0438\u043D",
    "\u042F\u0440\u0446\u0435\u0432",
    "\u042F\u0431\u043B\u043E\u043A\u043E\u0432",
    "\u042F\u0433\u043E\u0434\u0438\u043D",
    "\u042F\u043C\u0449\u0438\u043A\u043E\u0432",
    "\u042F\u0441\u0442\u0440\u0435\u0431\u043E\u0432"
  ];
  var BY_FIRST = ["\u0410\u043B\u0435\u0441\u044C", "\u0410\u043D\u0434\u0440\u0435\u0439", "\u0410\u0440\u0442\u0451\u043C", "\u0412\u0430\u0434\u0438\u043C", "\u0412\u0438\u0442\u0430\u043B\u0438\u0439", "\u0414\u0430\u043D\u0438\u0438\u043B", "\u0415\u0433\u043E\u0440", "\u0418\u0432\u0430\u043D", "\u041A\u0438\u0440\u0438\u043B\u043B", "\u041C\u0430\u043A\u0441\u0438\u043C", "\u041F\u0430\u0432\u0435\u043B", "\u042F\u043D\u043A\u0430"];
  var BY_LAST = [
    "\u0411\u0430\u0431\u043A\u0435\u0432\u0438\u0447",
    "\u0411\u0435\u043B\u044C\u043A\u0435\u0432\u0438\u0447",
    "\u0412\u0430\u0441\u0438\u043B\u0435\u0432\u0438\u0447",
    "\u0413\u0430\u0439\u0434\u0443\u043A\u0435\u0432\u0438\u0447",
    "\u0414\u0430\u0448\u043A\u0435\u0432\u0438\u0447",
    "\u0416\u0438\u043B\u0438\u043D\u0441\u043A\u0438\u0439",
    "\u0416\u0443\u0440\u0430\u0432\u0441\u043A\u0438\u0439",
    "\u041A\u0430\u0437\u0430\u043A\u0435\u0432\u0438\u0447",
    "\u041A\u0430\u043B\u0438\u043D\u043E\u0432\u0438\u0447",
    "\u041A\u043E\u0440\u0437\u0443\u043D",
    "\u041B\u0430\u0441\u0442\u043E\u0432\u0441\u043A\u0438\u0439",
    "\u041B\u0443\u043A\u0430\u0448\u0435\u0432\u0438\u0447",
    "\u041C\u0438\u0446\u043A\u0435\u0432\u0438\u0447",
    "\u041C\u043E\u0440\u043E\u0437",
    "\u041F\u0430\u0448\u043A\u0435\u0432\u0438\u0447",
    "\u0420\u0430\u0447\u043A\u043E\u0432\u0441\u043A\u0438\u0439",
    "\u0421\u0430\u0432\u0447\u0438\u0446",
    "\u0421\u043A\u0430\u0447\u043A\u043E",
    "\u0422\u0430\u0440\u0430\u0448\u043A\u0435\u0432\u0438\u0447",
    "\u0428\u0443\u043C\u0441\u043A\u0438\u0439"
  ];
  var KZ_FIRST = ["\u0410\u0434\u0438\u043B\u044C", "\u0410\u0439\u0431\u0435\u043A", "\u0410\u043B\u0438\u0445\u0430\u043D", "\u0410\u0440\u043C\u0430\u043D", "\u0410\u0441\u0445\u0430\u0442", "\u0411\u0430\u0442\u044B\u0440\u043B\u0430\u043D", "\u0414\u0430\u043C\u0438\u0440", "\u0415\u0440\u043B\u0430\u043D", "\u041D\u0443\u0440\u043B\u0430\u043D", "\u0420\u0443\u0441\u043B\u0430\u043D", "\u0421\u0430\u043D\u0436\u0430\u0440", "\u0422\u0438\u043C\u0443\u0440"];
  var KZ_LAST = [
    "\u0410\u0431\u0434\u0440\u0430\u0445\u043C\u0430\u043D\u043E\u0432",
    "\u0410\u0439\u0442\u0431\u0430\u0435\u0432",
    "\u0411\u0435\u043A\u043C\u0443\u0445\u0430\u043D\u043E\u0432",
    "\u0414\u0430\u0443\u043B\u0435\u0442\u043E\u0432",
    "\u0415\u0441\u0435\u043D\u0431\u0430\u0435\u0432",
    "\u0416\u0430\u043A\u0441\u044B\u043B\u044B\u043A\u043E\u0432",
    "\u0416\u0443\u043C\u0430\u0433\u0443\u043B\u043E\u0432",
    "\u0418\u0431\u0440\u0430\u0435\u0432",
    "\u041A\u0435\u043D\u0436\u0435\u0431\u0430\u0435\u0432",
    "\u041A\u0443\u0430\u043D\u044B\u0448\u0435\u0432",
    "\u041C\u0443\u0445\u0430\u043C\u0435\u0434\u0436\u0430\u043D\u043E\u0432",
    "\u041D\u0443\u0440\u043F\u0435\u0438\u0441\u043E\u0432",
    "\u041E\u0441\u043F\u0430\u043D\u043E\u0432",
    "\u0421\u0430\u0433\u044B\u043D\u0434\u044B\u043A\u043E\u0432",
    "\u0421\u0435\u0439\u0442\u043A\u0430\u0437\u0438\u043D",
    "\u0422\u0443\u043B\u0435\u0433\u0435\u043D\u043E\u0432",
    "\u0423\u0430\u043B\u0438\u0435\u0432",
    "\u0428\u0430\u0439\u0445\u0443\u0442\u0434\u0438\u043D\u043E\u0432"
  ];
  var INTL = {
    "\u041A\u0430\u043D\u0430\u0434\u0430": {
      first: ["\u0411\u0440\u044D\u0439\u0434\u0435\u043D", "\u0413\u044D\u0432\u0438\u043D", "\u0414\u0438\u043B\u0430\u043D", "\u041B\u043E\u0433\u0430\u043D", "\u041D\u043E\u043B\u0430\u043D", "\u041E\u0443\u044D\u043D", "\u0420\u0430\u0439\u043B\u0438", "\u0422\u0430\u0439\u043B\u0435\u0440", "\u0423\u044D\u0439\u0434", "\u0427\u0435\u0439\u0437", "\u042D\u0448\u0442\u043E\u043D", "\u0414\u0436\u0430\u0440\u0435\u0434"],
      last: ["\u0411\u043E\u043C\u043E\u043D\u0442", "\u0411\u043E\u0442\u0440\u0435\u043B\u043B", "\u0413\u0440\u0438\u0444\u0444\u043E\u0440\u0434", "\u0414\u0435\u043B\u0430\u0440\u043E\u0448", "\u041A\u0438\u043D\u0433\u0441\u043B\u0438", "\u041B\u0430\u0432\u0435\u0440\u043D", "\u041C\u0430\u043A\u043A\u0430\u043B\u043B\u0438\u0441\u0442\u0435\u0440", "\u041F\u0435\u043B\u043B\u0435\u0442\u044C\u0435", "\u0420\u0438\u0448\u0430\u0440", "\u0421\u0442\u044D\u043D\u0444\u0438\u043B\u0434", "\u0422\u0440\u0435\u043C\u0431\u043B\u044D\u0439\u043D", "\u0423\u0438\u0442\u043A\u043E\u043C\u0431"]
    },
    "\u0421\u0428\u0410": {
      first: ["\u0411\u0440\u0435\u0442\u0442", "\u0414\u0436\u043E\u0448", "\u041A\u0430\u0439\u043B", "\u041A\u0443\u043F\u0435\u0440", "\u041C\u044D\u0439\u0441\u043E\u043D", "\u041F\u0430\u0440\u043A\u0435\u0440", "\u0422\u0440\u044D\u0432\u0438\u0441", "\u0425\u0430\u043D\u0442\u0435\u0440", "\u0428\u0435\u0439\u043D", "\u042D\u0432\u0430\u043D"],
      last: ["\u0411\u0440\u044D\u0434\u0448\u043E\u0443", "\u0413\u044D\u043B\u043B\u043E\u0443\u044D\u0439", "\u0414\u0436\u0435\u043D\u043A\u0438\u043D\u0441\u043E\u043D", "\u041A\u0430\u0432\u0430\u043D\u043E", "\u041B\u043E\u043A\u0432\u0443\u0434", "\u041F\u0440\u0438\u0442\u0447\u0435\u0442\u0442", "\u0420\u0435\u043D\u0444\u0440\u043E\u0443", "\u0421\u0430\u0437\u0435\u0440\u043B\u0435\u043D\u0434", "\u0423\u0438\u043D\u0441\u043B\u043E\u0443", "\u0425\u043E\u043B\u043B\u043E\u0443\u044D\u0439"]
    },
    "\u0428\u0432\u0435\u0446\u0438\u044F": { first: ["\u041B\u0438\u043D\u0443\u0441", "\u041E\u0441\u043A\u0430\u0440", "\u0425\u0430\u043C\u043F\u0443\u0441", "\u042D\u043C\u0438\u043B\u044C"], last: ["\u041E\u043A\u0435\u0440\u043B\u0443\u043D\u0434", "\u0421\u0430\u043D\u0434\u0431\u0435\u0440\u0433-\u041B\u0438\u043B\u044C", "\u0425\u043E\u043B\u044C\u043C\u043A\u0432\u0438\u0441\u0442-\u0411\u0435\u0440\u0433", "\u042E\u043D\u0433\u0441\u0442\u0435\u0434\u0442"] },
    "\u0424\u0438\u043D\u043B\u044F\u043D\u0434\u0438\u044F": { first: ["\u042D\u044D\u0440\u043E", "\u0422\u0443\u0443\u043A\u043A\u0430", "\u042E\u0441\u0441\u0438", "\u041C\u0438\u043A\u043A\u043E"], last: ["\u0410\u0445\u0432\u0435\u043D\u0430\u0439\u043D\u0435\u043D", "\u041A\u044E\u043B\u043C\u044F\u043B\u044F", "\u0421\u0430\u0430\u0440\u0438\u043D\u0435\u0432\u0430\u0430\u0440\u0430", "\u0425\u044F\u0440\u043A\u0451\u043D\u0435\u043D"] },
    "\u0427\u0435\u0445\u0438\u044F": { first: ["\u041E\u043D\u0434\u0440\u0436\u0435\u0439", "\u0412\u0438\u0442", "\u041B\u0443\u043A\u0430\u0448", "\u0422\u043E\u043C\u0430\u0448"], last: ["\u0411\u0440\u0430\u0431\u0435\u0446", "\u0414\u0432\u043E\u0440\u0436\u0430\u0447\u0435\u043A", "\u041A\u0432\u0430\u043F\u0438\u043B", "\u0428\u0438\u043C\u0443\u043D\u0435\u043A"] },
    "\u0421\u043B\u043E\u0432\u0430\u043A\u0438\u044F": { first: ["\u041C\u0430\u0442\u0443\u0448", "\u041F\u0430\u0442\u0440\u0438\u043A", "\u0421\u0430\u043C\u0443\u044D\u043B\u044C", "\u0410\u0434\u0430\u043C"], last: ["\u0413\u0443\u0434\u0430\u0447\u0435\u043A", "\u041A\u043E\u0432\u0430\u043B\u0447\u0438\u043A", "\u041E\u043D\u0434\u0440\u0435\u0439\u043A\u0430", "\u0428\u0442\u0435\u0444\u0430\u043D\u043E\u0432\u0438\u0447"] },
    "\u041B\u0430\u0442\u0432\u0438\u044F": { first: ["\u0420\u0438\u0445\u0430\u0440\u0434\u0441", "\u041A\u0440\u0438\u0441\u0442\u0430\u043F\u0441", "\u042D\u0434\u0433\u0430\u0440\u0441"], last: ["\u0411\u0438\u0440\u0437\u043D\u0438\u0435\u043A\u0441", "\u041B\u0438\u0435\u043F\u0438\u043D\u044C\u0448", "\u041E\u0437\u043E\u043B\u0438\u043D\u044C\u0448-\u041A\u0430\u043B\u0432\u0435"] }
  };
  var COUNTRY_NAMES = {
    "\u0420\u043E\u0441\u0441\u0438\u044F": { first: RU_FIRST, last: RU_LAST },
    "\u0411\u0435\u043B\u0430\u0440\u0443\u0441\u044C": { first: BY_FIRST, last: BY_LAST },
    "\u041A\u0430\u0437\u0430\u0445\u0441\u0442\u0430\u043D": { first: KZ_FIRST, last: KZ_LAST },
    ...INTL
  };
  var JUNIOR_SCHOOLS = [
    "\u0421\u0435\u0432\u0435\u0440\u043D\u044B\u0435 \u041E\u0433\u043D\u0438 (\u044E\u043D\u0438\u043E\u0440\u044B)",
    "\u041B\u0435\u0434\u043E\u0432\u0430\u044F \u0410\u043A\u0430\u0434\u0435\u043C\u0438\u044F \xAB\u041C\u0435\u0442\u0435\u043B\u044C\xBB",
    "\u0421\u0414\u042E\u0428\u041E\u0420 \xAB\u0421\u043D\u0435\u0436\u0438\u043D\u043A\u0430\xBB",
    "\u042E\u043D\u0438\u043E\u0440\u044B \xAB\u041F\u043E\u043B\u044F\u0440\u043D\u043E\u0439 \u0417\u0432\u0435\u0437\u0434\u044B\xBB",
    "\u0410\u043A\u0430\u0434\u0435\u043C\u0438\u044F \xAB\u0420\u0435\u0447\u043D\u043E\u0439 \u041B\u0451\u0434\xBB",
    "\u041C\u0425\u041A \xAB\u0412\u0435\u0442\u0435\u0440\xBB",
    "\u0428\u043A\u043E\u043B\u0430 \xAB\u0411\u0435\u043B\u044B\u0439 \u041A\u0435\u0434\u0440\xBB",
    "\u041C\u0425\u041A \xAB\u0417\u0432\u043E\u043D\u043A\u0438\u0439 \u041B\u0451\u0434\xBB",
    "\u042E\u043D\u0438\u043E\u0440\u044B \xAB\u0421\u0438\u043D\u0435\u0439 \u0420\u0435\u043A\u0438\xBB",
    "\u0410\u043A\u0430\u0434\u0435\u043C\u0438\u044F \xAB\u0421\u0435\u0432\u0435\u0440\u043D\u044B\u0439 \u0412\u0435\u0442\u0435\u0440\xBB",
    "\u0421\u0414\u042E\u0428\u041E\u0420 \xAB\u0418\u043D\u0435\u0439\xBB",
    "\u041C\u0425\u041A \xAB\u041C\u043E\u0440\u043E\u0437\u043A\u043E\xBB",
    "\u0428\u043A\u043E\u043B\u0430 \xAB\u0413\u043E\u0440\u043D\u044B\u0439 \u041B\u0451\u0434\xBB",
    "\u041C\u0425\u041A \xAB\u0411\u0430\u0433\u0443\u043B\u044C\u043D\u0438\u043A\xBB"
  ];
  var JUNIOR_SCHOOL_BY = "\u0410\u043A\u0430\u0434\u0435\u043C\u0438\u044F \xAB\u0411\u0435\u043B\u043E\u0432\u0435\u0436\u044C\u0435\xBB";
  var JUNIOR_SCHOOL_KZ = "\u041C\u0425\u041A \xAB\u0421\u0442\u0435\u043F\u043D\u043E\u0439 \u0411\u0435\u0440\u043A\u0443\u0442\xBB";
  var JUNIOR_SCHOOL_ABROAD = "\u0417\u0430\u0440\u0443\u0431\u0435\u0436\u043D\u0430\u044F \u044E\u043D\u0438\u043E\u0440\u0441\u043A\u0430\u044F \u043B\u0438\u0433\u0430";

  // src/game/coachData.ts
  var STAFF_SNAPSHOT = "2026/27 \xB7 23.11.2026";
  var COACH_PROFILES = {
    balanced: { label: "\u0421\u0438\u0441\u0442\u0435\u043C\u043D\u044B\u0439", attack: 72, defense: 72, special: 72, development: 72, motivation: 72 },
    attack: { label: "\u0410\u0442\u0430\u043A\u0443\u044E\u0449\u0438\u0439", attack: 88, defense: 60, special: 80, development: 65, motivation: 67 },
    defense: { label: "\u041E\u0431\u043E\u0440\u043E\u043D\u0438\u0442\u0435\u043B\u044C\u043D\u044B\u0439", attack: 60, defense: 88, special: 80, development: 65, motivation: 67 },
    development: { label: "\u041D\u0430\u0441\u0442\u0430\u0432\u043D\u0438\u043A", attack: 66, defense: 66, special: 65, development: 92, motivation: 78 },
    motivator: { label: "\u041C\u043E\u0442\u0438\u0432\u0430\u0442\u043E\u0440", attack: 68, defense: 68, special: 65, development: 68, motivation: 92 }
  };
  var REAL_STAFF = {
    "avangard": ["\u0413\u0438 \u0411\u0443\u0448\u0435", "\u0414\u044D\u0439\u0432 \u0411\u0430\u0440\u0440", "https://www.hawk.ru/news/55558/"],
    "avtomobilist": ["\u0410\u043B\u0435\u043A\u0441\u0435\u0439 \u041A\u0443\u0434\u0430\u0448\u043E\u0432", "\u0410\u043D\u0434\u0440\u0435\u0439 \u0421\u043A\u043E\u043F\u0438\u043D\u0446\u0435\u0432", "https://sport24.ru/hockey/news-866089-obyavlen-trenerskiy-shtab-kudashova-v-avtomobiliste"],
    "admiral": ["\u041E\u043B\u0435\u0433 \u0411\u0440\u0430\u0442\u0430\u0448", "\u0414\u043C\u0438\u0442\u0440\u0438\u0439 \u041A\u043E\u043A\u043E\u0440\u0435\u0432", "https://www.championat.com/hockey/news-6502256-admiral-predstavil-trenerskij-shtab-na-sezon-2026-2027.html"],
    "akbars": ["\u0410\u043D\u0432\u0430\u0440 \u0413\u0430\u0442\u0438\u044F\u0442\u0443\u043B\u0438\u043D", "\u0410\u043B\u0435\u043A\u0441\u0430\u043D\u0434\u0440 \u041C\u0430\u043A\u0440\u0438\u0446\u043A\u0438\u0439", "https://www.ak-bars.ru/uploads/843/programs/pdf/19be8d85d0d301b7b7326dfeb5e33386.pdf"],
    "amur": ["\u0410\u043B\u0435\u043A\u0441\u0430\u043D\u0434\u0440 \u0410\u043D\u0434\u0440\u0438\u0435\u0432\u0441\u043A\u0438\u0439", "\u041F\u0430\u0432\u0435\u043B \u0414\u0435\u0441\u044F\u0442\u043A\u043E\u0432", "https://hcamur.ru/coaches/amur/"],
    "barys": ["\u041C\u0438\u0445\u0430\u0438\u043B \u041A\u0440\u0430\u0432\u0435\u0446", "\u0422\u0430\u043B\u0433\u0430\u0442 \u0416\u0430\u0439\u043B\u0430\u0443\u043E\u0432", "https://ru.hcbarys.kz/team/trainers/"],
    "dinamo-mn": ["\u0421\u0435\u0440\u0433\u0435\u0439 \u0411\u0440\u044B\u043B\u0438\u043D", "\u0410\u043D\u0434\u0440\u0435\u0439 \u041A\u043E\u0432\u0430\u043B\u0451\u0432", "https://hcdinamo.by/team/staff/"],
    "dinamo-msk": ["\u041E\u043B\u0435\u0433 \u041E\u0440\u0435\u0445\u043E\u0432\u0441\u043A\u0438\u0439", "\u0413\u0435\u043D\u043D\u0430\u0434\u0438\u0439 \u0421\u0442\u043E\u043B\u044F\u0440\u043E\u0432", "https://dynamo.ru/coach"],
    "lada": ["\u0418\u0433\u043E\u0440\u044C \u0413\u043E\u0440\u0431\u0435\u043D\u043A\u043E", "\u0412\u043B\u0430\u0434\u0438\u043C\u0438\u0440 \u0427\u0435\u0431\u0430\u0442\u0443\u0440\u043A\u0438\u043D", "https://belarushockey.com/news/2026/06/08/dva-byvshih-trenera-minskogo-dinamo-voshli-v-trenerskij-shtab-lady/", "https://www.sport-interfax.ru/1126573"],
    "lokomotiv": ["\u0414\u043C\u0438\u0442\u0440\u0438\u0439 \u041A\u0432\u0430\u0440\u0442\u0430\u043B\u044C\u043D\u043E\u0432", "\u042E\u0440\u0438\u0439 \u0411\u0430\u0431\u0435\u043D\u043A\u043E", "https://metaratings.ru/news/lokomotiv-predstavil-trenerskij-shtab-na-sezon-2026-27-vo-glave-s-kvartalnovym-640908/"],
    "metallurg-mg": ["\u041A\u043E\u043D\u0441\u0442\u0430\u043D\u0442\u0438\u043D \u0428\u0430\u0444\u0440\u0430\u043D\u043E\u0432", "\u0410\u043B\u0435\u043A\u0441\u0430\u043D\u0434\u0440 \u0417\u0430\u0432\u044C\u044F\u043B\u043E\u0432", "https://metaratings.ru/news/zavyalov-voshel-v-trenerskiy-shtab-metallurga-665460/"],
    "neftekhimik": ["\u0418\u0433\u043E\u0440\u044C \u0413\u0440\u0438\u0448\u0438\u043D", "\u0410\u043B\u0435\u043A\u0441\u0435\u0439 \u041F\u0435\u043F\u0435\u043B\u044F\u0435\u0432", "https://metaratings.ru/news/stal-izvesten-trenerskii-shtab-neftekhimika-na-sezon-kkhl-2026-2027-636003/"],
    "salavat": ["\u0412\u0438\u043A\u0442\u043E\u0440 \u041A\u043E\u0437\u043B\u043E\u0432", "\u041D\u0438\u043A\u043E\u043B\u0430\u0439 \u0426\u0443\u043B\u044B\u0433\u0438\u043D", "https://www.tatar-inform.ru/news/salavat-yulaev-obyavil-trenerskii-stab-na-sezon20262027-6035783"],
    "ska": ["\u0410\u043D\u0434\u0440\u0435\u0439 \u0420\u0430\u0437\u0438\u043D", "\u0412\u043B\u0430\u0434\u0438\u043C\u0438\u0440 \u0412\u043E\u0440\u043E\u0431\u044C\u0451\u0432", "https://saint-petersburg.ru/news/2026/11/21/53269"],
    "severstal": ["\u0410\u043D\u0434\u0440\u0435\u0439 \u041A\u043E\u0437\u044B\u0440\u0435\u0432", "\u0415\u0432\u0433\u0435\u043D\u0438\u0439 \u0421\u0442\u0430\u0432\u0440\u043E\u0432\u0441\u043A\u0438\u0439", "https://severstalclub.ru/coaches-staff/"],
    "sibir": ["\u042F\u0440\u043E\u0441\u043B\u0430\u0432 \u041B\u044E\u0437\u0435\u043D\u043A\u043E\u0432", "\u0410\u043B\u0435\u043A\u0441\u0435\u0439 \u041A\u0440\u0438\u0432\u0447\u0435\u043D\u043A\u043E\u0432", "https://www.championat.com/hockey/news-6500794-sibir-predstavila-trenerskij-shtab-na-sezon-2026-2027.html"],
    "sochi": ["\u0410\u043D\u0434\u0440\u0435\u0439 \u041C\u0438\u0440\u043E\u043D\u043E\u0432", "\u0410\u043B\u0435\u043A\u0441\u0435\u0439 \u041A\u043E\u0432\u0430\u043B\u0451\u0432", "https://metaratings.ru/news/sformirovan-novyi-trenerskii-shtab-kluba-kkhl-sochi-na-sezon-2026-2027-639578/"],
    "spartak": ["\u0410\u043B\u0435\u043A\u0441\u0435\u0439 \u0416\u0430\u043C\u043D\u043E\u0432", "\u0415\u0432\u0433\u0435\u043D\u0438\u0439 \u041A\u043E\u0440\u0435\u0448\u043A\u043E\u0432", "https://www.championat.com/hockey/news-6500148-hk-spartak-predstavil-trenerskij-shtab-na-sezon-2026-2027-khl.html"],
    "torpedo": ["\u0410\u043B\u0435\u043A\u0441\u0435\u0439 \u0418\u0441\u0430\u043A\u043E\u0432", "\u0414\u043C\u0438\u0442\u0440\u0438\u0439 \u0413\u043E\u0433\u043E\u043B\u0435\u0432", "https://hctorpedo.ru/coaches/"],
    "traktor": ["\u0421\u043A\u043E\u0442\u0442 \u0413\u043E\u0440\u0434\u043E\u043D", "\u0411\u0440\u044D\u043D\u0434\u043E\u043D \u0414\u0435\u043D\u043D\u0438\u0441", "https://hctraktor.org/media/news/90983-trenerskiy-shtab-traktora-2026-2027/"],
    "cska": ["\u0418\u0433\u043E\u0440\u044C \u041D\u0438\u043A\u0438\u0442\u0438\u043D", "\u0414\u043C\u0438\u0442\u0440\u0438\u0439 \u042E\u0448\u043A\u0435\u0432\u0438\u0447", "https://cska-hockey.ru/news/general/predstavlyaem_trenerskiy_shtab/"],
    "shanghai-dragons": ["\u041C\u0438\u0442\u0447 \u041B\u0430\u0432", "\u0412\u044F\u0447\u0435\u0441\u043B\u0430\u0432 \u041A\u043E\u0437\u043B\u043E\u0432", "https://www.championat.com/hockey/news-6562158-shanhajskie-drakony-predstavili-trenerskij-shtab-na-sezon-2026-2027.html"]
  };
  function makeCoach(id, name, role, profile, source) {
    return { id, name, role, profile, ...COACH_PROFILES[profile], salary: role === "head" ? 18e6 : 8e6, fictional: !source, ...source ? { source, snapshot: STAFF_SNAPSHOT } : {} };
  }
  function defaultStaff(clubId) {
    const real = REAL_STAFF[clubId];
    const profiles = Object.keys(COACH_PROFILES);
    const index = Math.max(0, Object.keys(REAL_STAFF).indexOf(clubId));
    return ["head", "assistant"].map((role, i) => makeCoach(
      `${clubId}-${role}`,
      real?.[i] ?? (i ? "\u041A\u043B\u0443\u0431\u043D\u044B\u0439 \u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442" : "\u041A\u043B\u0443\u0431\u043D\u044B\u0439 \u0442\u0440\u0435\u043D\u0435\u0440"),
      role,
      profiles[(index + i * 2) % profiles.length],
      role === "head" ? real?.[3] ?? real?.[2] : real?.[2]
    )).map((c) => clubId === "dinamo-msk" && c.role === "head" ? { ...c, acting: true } : c);
  }

  // src/game/clubColors.ts
  var OFFICIAL_KHL_PALETTES = {
    // === Current 22 clubs ===
    avangard: {
      primaryColor: "#C41E24",
      secondaryColor: "#FFE066",
      accentColor: "#141414",
      logo: "./mods/KHL_2627/logos/avangard.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/34/200.png?u=2026"
    },
    avtomobilist: {
      primaryColor: "#CE1126",
      secondaryColor: "#FFFFFF",
      accentColor: "#141414",
      logo: "./mods/KHL_2627/logos/avtomobilist.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/190/200.png?u=2026"
    },
    admiral: {
      primaryColor: "#0C2340",
      secondaryColor: "#E0B85C",
      accentColor: "#FFFFFF",
      logo: "./mods/KHL_2627/logos/admiral.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/418/200.png?u=2026"
    },
    akbars: {
      primaryColor: "#00693E",
      secondaryColor: "#FFFFFF",
      accentColor: "#DA291C",
      logo: "./mods/KHL_2627/logos/akbars.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/53/200.png?u=2026"
    },
    amur: {
      primaryColor: "#F37021",
      secondaryColor: "#14181F",
      accentColor: "#FFFFFF",
      logo: "./mods/KHL_2627/logos/amur.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/54/200.png?u=2026"
    },
    barys: {
      primaryColor: "#0055A4",
      secondaryColor: "#FFD100",
      accentColor: "#00AEEF",
      logo: "./mods/KHL_2627/logos/barys.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/198/200.png?u=2026"
    },
    "dinamo-mn": {
      primaryColor: "#141B24",
      secondaryColor: "#00B5E2",
      accentColor: "#FFFFFF",
      logo: "./mods/KHL_2627/logos/dinamo-mn.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/207/200.png?u=2026"
    },
    "dinamo-msk": {
      primaryColor: "#004B9B",
      secondaryColor: "#FFFFFF",
      accentColor: "#8BB8E8",
      logo: "./mods/KHL_2627/logos/dinamo-msk.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/719/200.png?u=2026"
    },
    lada: {
      primaryColor: "#003366",
      secondaryColor: "#FFFFFF",
      accentColor: "#6CA6CD",
      logo: "./mods/KHL_2627/logos/lada.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/66/200.png?u=2026"
    },
    lokomotiv: {
      primaryColor: "#B5121B",
      secondaryColor: "#FFFFFF",
      accentColor: "#002F6C",
      logo: "./mods/KHL_2627/logos/lokomotiv.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/1/200.png?u=2026"
    },
    "metallurg-mg": {
      primaryColor: "#003087",
      secondaryColor: "#FFFFFF",
      accentColor: "#E31E24",
      logo: "./mods/KHL_2627/logos/metallurg-mg.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/37/200.png?u=2026"
    },
    neftekhimik: {
      primaryColor: "#0A2240",
      secondaryColor: "#FFFFFF",
      accentColor: "#E31E24",
      logo: "./mods/KHL_2627/logos/neftekhimik.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/71/200.png?u=2026"
    },
    salavat: {
      primaryColor: "#00873E",
      secondaryColor: "#FFFFFF",
      accentColor: "#005BBB",
      logo: "./mods/KHL_2627/logos/salavat.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/38/200.png?u=2026"
    },
    ska: {
      primaryColor: "#00468B",
      secondaryColor: "#FFFFFF",
      accentColor: "#E30613",
      logo: "./mods/KHL_2627/logos/ska.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/24/200.png?u=2026"
    },
    severstal: {
      primaryColor: "#FFD100",
      secondaryColor: "#141414",
      accentColor: "#FFFFFF",
      logo: "./mods/KHL_2627/logos/severstal.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/56/200.png?u=2026"
    },
    sibir: {
      primaryColor: "#0B2D5C",
      secondaryColor: "#FFFFFF",
      accentColor: "#4AC1E8",
      logo: "./mods/KHL_2627/logos/sibir.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/29/200.png?u=2026"
    },
    sochi: {
      primaryColor: "#092C5C",
      secondaryColor: "#FFD100",
      accentColor: "#00B2A9",
      logo: "./mods/KHL_2627/logos/sochi.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/451/200.png?u=2026"
    },
    spartak: {
      primaryColor: "#D50032",
      secondaryColor: "#FFFFFF",
      accentColor: "#FFFFFF",
      logo: "./mods/KHL_2627/logos/spartak.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/7/200.png?u=2026"
    },
    torpedo: {
      primaryColor: "#003882",
      secondaryColor: "#FFFFFF",
      accentColor: "#D52B1E",
      logo: "./mods/KHL_2627/logos/torpedo.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/26/200.png?u=2026"
    },
    traktor: {
      primaryColor: "#181B20",
      secondaryColor: "#FFFFFF",
      accentColor: "#E31E24",
      logo: "./mods/KHL_2627/logos/traktor.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/25/200.png?u=2026"
    },
    cska: {
      primaryColor: "#CE1126",
      secondaryColor: "#FFFFFF",
      accentColor: "#0033A0",
      logo: "./mods/KHL_2627/logos/cska.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/2/200.png?u=2026"
    },
    "shanghai-dragons": {
      primaryColor: "#B80F28",
      secondaryColor: "#FFD100",
      accentColor: "#00A39B",
      logo: "./mods/KHL_2627/logos/shanghai-dragons.png",
      khlCdnLogo: "https://img.khl.ru/teams/ru/1436/568/200.png?u=2026"
    },
    // === Additional / historical clubs & alternate IDs ===
    vityaz: {
      primaryColor: "#D50032",
      secondaryColor: "#FFFFFF",
      accentColor: "#D4AF37",
      logo: "./mods/KHL_2627/logos/vityaz.png",
      khlCdnLogo: "https://img.khl.ru/clubs/ru/19/200.png?u=2026"
    },
    kunlun: {
      primaryColor: "#C8102E",
      secondaryColor: "#FFD100",
      accentColor: "#141414",
      logo: "./mods/KHL_2627/logos/kunlun.png"
    },
    "dynamo-riga": {
      primaryColor: "#7A1C24",
      secondaryColor: "#FFFFFF",
      accentColor: "#C5B358",
      logo: "./mods/KHL_2627/logos/dynamo-riga.png",
      khlCdnLogo: "https://img.khl.ru/clubs/ru/208/200.png?u=2026"
    }
  };
  var ALIAS_TO_KEY = {
    // Alternate slugs
    loko: "lokomotiv",
    "dynamo-m": "dinamo-msk",
    "dynamo-msk": "dinamo-msk",
    "dynamo-minsk": "dinamo-mn",
    metallurg: "metallurg-mg",
    "ak-bars": "akbars",
    shanghai: "shanghai-dragons",
    "kunlun-red-star": "kunlun",
    // Normalized Russian club names
    \u0430\u0432\u0430\u043D\u0433\u0430\u0440\u0434: "avangard",
    \u0430\u0432\u0442\u043E\u043C\u043E\u0431\u0438\u043B\u0438\u0441\u0442: "avtomobilist",
    \u0430\u0434\u043C\u0438\u0440\u0430\u043B: "admiral",
    "\u0430\u043A \u0431\u0430\u0440\u0441": "akbars",
    \u0430\u043C\u0443\u0440: "amur",
    \u0431\u0430\u0440\u044B\u0441: "barys",
    "\u0434\u0438\u043D\u0430\u043C\u043E \u043C\u0438\u043D\u0441\u043A": "dinamo-mn",
    "\u0434\u0438\u043D\u0430\u043C\u043E \u043C\u043D": "dinamo-mn",
    "\u0434\u0438\u043D\u0430\u043C\u043E \u043C\u043E\u0441\u043A\u0432\u0430": "dinamo-msk",
    "\u0434\u0438\u043D\u0430\u043C\u043E \u043C": "dinamo-msk",
    \u043B\u0430\u0434\u0430: "lada",
    \u043B\u043E\u043A\u043E\u043C\u043E\u0442\u0438\u0432: "lokomotiv",
    "\u043C\u0435\u0442\u0430\u043B\u043B\u0443\u0440\u0433 \u043C\u0433": "metallurg-mg",
    "\u043C\u0435\u0442\u0430\u043B\u043B\u0443\u0440\u0433 \u043C\u0430\u0433\u043D\u0438\u0442\u043E\u0433\u043E\u0440\u0441\u043A": "metallurg-mg",
    \u043C\u0435\u0442\u0430\u043B\u043B\u0443\u0440\u0433: "metallurg-mg",
    \u043D\u0435\u0444\u0442\u0435\u0445\u0438\u043C\u0438\u043A: "neftekhimik",
    "\u0441\u0430\u043B\u0430\u0432\u0430\u0442 \u044E\u043B\u0430\u0435\u0432": "salavat",
    \u0441\u043A\u0430: "ska",
    \u0441\u0435\u0432\u0435\u0440\u0441\u0442\u0430\u043B\u044C: "severstal",
    \u0441\u0438\u0431\u0438\u0440\u044C: "sibir",
    \u0441\u043E\u0447\u0438: "sochi",
    "\u0445\u043A \u0441\u043E\u0447\u0438": "sochi",
    \u0441\u043F\u0430\u0440\u0442\u0430\u043A: "spartak",
    "\u0441\u043F\u0430\u0440\u0442\u0430\u043A \u043C\u043E\u0441\u043A\u0432\u0430": "spartak",
    \u0442\u043E\u0440\u043F\u0435\u0434\u043E: "torpedo",
    "\u0442\u043E\u0440\u043F\u0435\u0434\u043E \u043D\u043D": "torpedo",
    \u0442\u0440\u0430\u043A\u0442\u043E\u0440: "traktor",
    \u0446\u0441\u043A\u0430: "cska",
    "\u0448\u0430\u043D\u0445\u0430\u0439\u0441\u043A\u0438\u0435 \u0434\u0440\u0430\u043A\u043E\u043D\u044B": "shanghai-dragons",
    \u0434\u0440\u0430\u043A\u043E\u043D\u044B: "shanghai-dragons",
    \u0432\u0438\u0442\u044F\u0437\u044C: "vityaz",
    "\u043A\u0443\u043D\u044C\u043B\u0443\u043D\u044C \u0440\u0435\u0434 \u0441\u0442\u0430\u0440": "kunlun",
    "\u0434\u0438\u043D\u0430\u043C\u043E \u0440\u0438\u0433\u0430": "dynamo-riga",
    // Short codes
    \u0430\u0432\u0430: "avangard",
    \u0430\u0432\u0442: "avtomobilist",
    \u0430\u0434\u043C: "admiral",
    \u0430\u043A\u0431: "akbars",
    \u0430\u043C\u0443: "amur",
    \u0431\u0430\u0440: "barys",
    \u0434\u043C\u043D: "dinamo-mn",
    \u0434\u043C: "dinamo-msk",
    \u043B\u0430\u0434: "lada",
    \u043B\u043E\u043A: "lokomotiv",
    \u043C\u043C\u0433: "metallurg-mg",
    \u043D\u0435\u0444: "neftekhimik",
    \u0441\u0430\u043B: "salavat",
    \u0441\u0435\u0432: "severstal",
    \u0441\u0438\u0431: "sibir",
    \u0441\u043E\u0447: "sochi",
    \u0441\u043F\u0430: "spartak",
    \u0442\u043E\u0440: "torpedo",
    \u0442\u0440\u0430: "traktor",
    \u0448\u0445\u0434: "shanghai-dragons",
    \u0448\u0430\u043D: "shanghai-dragons",
    \u0432\u0438\u0442: "vityaz",
    \u043A\u0440\u0441: "kunlun",
    \u0434\u0440\u0438: "dynamo-riga"
  };
  function norm(s) {
    return String(s ?? "").trim().toLowerCase().replace(/ё/g, "\u0435").replace(/\s+/g, " ");
  }
  function getOfficialClubPalette(ref) {
    const byId = norm(ref.id);
    if (byId && OFFICIAL_KHL_PALETTES[byId]) return OFFICIAL_KHL_PALETTES[byId];
    if (byId && ALIAS_TO_KEY[byId]) return OFFICIAL_KHL_PALETTES[ALIAS_TO_KEY[byId]];
    const byName = norm(ref.name);
    if (byName && ALIAS_TO_KEY[byName]) return OFFICIAL_KHL_PALETTES[ALIAS_TO_KEY[byName]];
    const byShort = norm(ref.short);
    if (byShort && OFFICIAL_KHL_PALETTES[byShort]) return OFFICIAL_KHL_PALETTES[byShort];
    if (byShort && ALIAS_TO_KEY[byShort]) return OFFICIAL_KHL_PALETTES[ALIAS_TO_KEY[byShort]];
    return null;
  }

  // src/game/careerStats.ts
  function addGame(st, c) {
    const l = c.line;
    st.gp++;
    st.goals += l.goals;
    st.assists += l.assists;
    st.plusMinus += l.plusMinus;
    st.pim += l.pim;
    st.shots += l.shots;
    if (!c.goalie) return;
    st.minutes += l.minutes;
    st.saves += l.saves;
    st.shotsAgainst += l.shotsAgainst;
    if (c.won) st.wins++;
    else if (c.beyond) st.otl++;
    else st.losses++;
    if (c.won && l.goalsAgainst === 0 && l.minutes >= 55) st.shutouts++;
  }
  function splitFor(p, teamId, kind) {
    p.seasonSplits ?? (p.seasonSplits = []);
    let sp = p.seasonSplits.find((x) => x.teamId === teamId && x.kind === kind);
    if (!sp) {
      sp = { ...emptyStats(), teamId, kind };
      p.seasonSplits.push(sp);
    }
    return sp;
  }
  function creditGame(p, teamId, kind, c) {
    addGame(p.stats, c);
    addGame(splitFor(p, teamId, kind), c);
  }
  function rowFrom(season, overall, sp) {
    return {
      season,
      teamId: sp.teamId,
      kind: sp.kind,
      overall,
      gp: sp.gp,
      goals: sp.goals,
      assists: sp.assists,
      wins: sp.wins,
      shutouts: sp.shutouts,
      plusMinus: sp.plusMinus,
      pim: sp.pim,
      shots: sp.shots,
      losses: sp.losses,
      otl: sp.otl,
      saves: sp.saves,
      shotsAgainst: sp.shotsAgainst,
      minutes: sp.minutes
    };
  }
  var ordered = (splits) => [...splits.filter((x) => x.kind === "regular"), ...splits.filter((x) => x.kind === "playoff")];
  function seasonRowsOf(state, p) {
    const season = state.league.season;
    const splits = ordered(p.seasonSplits ?? []).filter((x) => x.gp > 0);
    if (splits.length) return splits.map((sp) => rowFrom(season, p.overall, sp));
    if (!p.stats.gp && !p.history.length) return [];
    return [{
      season,
      teamId: p.teamId,
      kind: "regular",
      overall: p.overall,
      gp: p.stats.gp,
      goals: p.stats.goals,
      assists: p.stats.assists,
      wins: p.stats.wins,
      shutouts: p.stats.shutouts,
      plusMinus: p.stats.plusMinus,
      pim: p.stats.pim,
      shots: p.stats.shots,
      losses: p.stats.losses,
      otl: p.stats.otl,
      saves: p.stats.saves,
      shotsAgainst: p.stats.shotsAgainst,
      minutes: p.stats.minutes
    }];
  }
  function recordSeasonHistory(state) {
    const season = state.league.season;
    for (const id in state.players) {
      const p = state.players[id];
      if (!p) continue;
      if (p.history[p.history.length - 1]?.season === season) continue;
      p.history.push(...seasonRowsOf(state, p));
    }
  }
  function resetSeasonSplits(state) {
    for (const id in state.players) delete state.players[id].seasonSplits;
    state.splitsSeason = state.league.season;
  }
  function pastSeasonTotals(p) {
    const by = /* @__PURE__ */ new Map();
    for (const h of p.history) {
      if (h.kind === "playoff") continue;
      const t = by.get(h.season) ?? { season: h.season, gp: 0, goals: 0, assists: 0 };
      t.gp += h.gp;
      t.goals += h.goals;
      t.assists += h.assists;
      by.set(h.season, t);
    }
    return [...by.values()];
  }

  // src/game/board.ts
  var GOAL_TEXT = {
    semis: "\u0414\u043E\u0439\u0442\u0438 \u0434\u043E \u0444\u0438\u043D\u0430\u043B\u0430 \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438",
    round2: "\u041F\u0440\u043E\u0439\u0442\u0438 \u043F\u0435\u0440\u0432\u044B\u0439 \u0440\u0430\u0443\u043D\u0434 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444",
    playoffs: "\u0412\u044B\u0439\u0442\u0438 \u0432 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444",
    top10: "\u0417\u0430\u043D\u044F\u0442\u044C \u043C\u0435\u0441\u0442\u043E \u043D\u0435 \u043D\u0438\u0436\u0435 10-\u0433\u043E \u0432 \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438"
  };
  var GOAL_LEVEL = { top10: 1, playoffs: 2, round2: 3, semis: 4 };
  function teamStrength(state, t) {
    const ps = t.players.map((id) => state.players[id]).filter(Boolean);
    const sk = ps.filter((p) => p.position !== "G").map((p) => p.overall).sort((a, b) => b - a).slice(0, 18);
    const g = Math.max(50, ...ps.filter((p) => p.position === "G").map((p) => p.overall));
    return sk.length ? sk.reduce((a, b) => a + b, 0) / sk.length * 0.85 + g * 0.15 : 0;
  }
  function setBoardGoal(state) {
    const mine = teamStrength(state, state.teams[state.userTeamId]);
    const rank2 = 1 + state.teamOrder.filter((id) => id !== state.userTeamId && teamStrength(state, state.teams[id]) > mine).length;
    const frac = rank2 / Math.max(1, state.teamOrder.length);
    const goal = frac <= 0.16 ? "semis" : frac <= 0.36 ? "round2" : frac <= 0.68 ? "playoffs" : "top10";
    const prev = state.board;
    state.board = { goal, text: GOAL_TEXT[goal], rank: rank2, confidence: prev?.confidence ?? 60, last: prev?.last };
  }
  function evaluateBoard(state, r) {
    const b = state.board;
    const level2 = r.madePlayoffs ? 2 + r.roundsWon : r.place <= 10 ? 1 : 0;
    const need = GOAL_LEVEL[b.goal];
    const verdict = level2 > need ? "exceeded" : level2 === need ? "met" : "failed";
    b.confidence = Math.max(0, Math.min(100, b.confidence + (verdict === "exceeded" ? 15 : verdict === "met" ? 8 : -20)));
    let bonus = verdict === "exceeded" ? 12e7 : verdict === "met" ? 6e7 : 0;
    let text = verdict === "exceeded" ? `\u0420\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u043E \u0432 \u0432\u043E\u0441\u0442\u043E\u0440\u0433\u0435: \u0437\u0430\u0434\u0430\u0447\u0430 \xAB${b.text}\xBB \u043F\u0435\u0440\u0435\u0432\u044B\u043F\u043E\u043B\u043D\u0435\u043D\u0430.` : verdict === "met" ? `\u0420\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u043E \u0434\u043E\u0432\u043E\u043B\u044C\u043D\u043E: \u0437\u0430\u0434\u0430\u0447\u0430 \xAB${b.text}\xBB \u0432\u044B\u043F\u043E\u043B\u043D\u0435\u043D\u0430.` : `\u0420\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u043E \u043D\u0435\u0434\u043E\u0432\u043E\u043B\u044C\u043D\u043E: \u0437\u0430\u0434\u0430\u0447\u0430 \xAB${b.text}\xBB \u043D\u0435 \u0432\u044B\u043F\u043E\u043B\u043D\u0435\u043D\u0430.`;
    if (b.confidence < 25) {
      bonus = -1e8;
      text += " \u0414\u043E\u0432\u0435\u0440\u0438\u0435 \u043A \u043C\u0435\u043D\u0435\u0434\u0436\u0435\u0440\u0443 \u043D\u0430 \u043C\u0438\u043D\u0438\u043C\u0443\u043C\u0435 \u2014 \u0431\u044E\u0434\u0436\u0435\u0442 \u0443\u0440\u0435\u0437\u0430\u043D.";
    }
    b.last = { season: state.league.season, verdict, text, bonus };
    return { verdict, text, bonus };
  }

  // src/game/bonuses.ts
  var BONUS_DEFS = {
    goals: { label: "\u0417\u0430\u0431\u0440\u043E\u0448\u0435\u043D\u043D\u044B\u0435 \u0448\u0430\u0439\u0431\u044B", group: "skater", targets: [10, 15, 20, 25, 30, 35], per68: true },
    points: { label: "\u041E\u0447\u043A\u0438 (\u0433\u043E\u043B\u044B + \u043F\u0435\u0440\u0435\u0434\u0430\u0447\u0438)", group: "skater", targets: [20, 30, 40, 50, 60, 70], per68: true },
    games: { label: "\u0421\u044B\u0433\u0440\u0430\u043D\u043D\u044B\u0435 \u043C\u0430\u0442\u0447\u0438", group: "any", targets: [20, 30, 40, 50, 60], per68: true },
    wins: { label: "\u041F\u043E\u0431\u0435\u0434\u044B \u0432\u0440\u0430\u0442\u0430\u0440\u044F", group: "goalie", targets: [10, 15, 20, 25, 30], per68: true },
    svpct: { label: "\u041E\u0442\u0440\u0430\u0436\u0451\u043D\u043D\u044B\u0435 \u0431\u0440\u043E\u0441\u043A\u0438 (\u043E\u0442 20 \u043C\u0430\u0442\u0447\u0435\u0439)", group: "goalie", targets: [910, 915, 920, 925, 930] },
    shutouts: { label: "\u0421\u0443\u0445\u0438\u0435 \u043C\u0430\u0442\u0447\u0438", group: "goalie", targets: [2, 3, 5, 7], per68: true },
    playoffs: { label: "\u0412\u044B\u0445\u043E\u0434 \u0432 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444", group: "team", targets: [0] },
    round2: { label: "\u041F\u0440\u043E\u0445\u043E\u0434 \u043F\u0435\u0440\u0432\u043E\u0433\u043E \u0440\u0430\u0443\u043D\u0434\u0430 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444", group: "team", targets: [0] },
    confFinal: { label: "\u0412\u044B\u0445\u043E\u0434 \u0432 \u0444\u0438\u043D\u0430\u043B \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438", group: "team", targets: [0] },
    final: { label: "\u0412\u044B\u0445\u043E\u0434 \u0432 \u0444\u0438\u043D\u0430\u043B \u041A\u0443\u0431\u043A\u0430 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430", group: "team", targets: [0] },
    cup: { label: "\u041F\u043E\u0431\u0435\u0434\u0430 \u0432 \u041A\u0443\u0431\u043A\u0435 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430", group: "team", targets: [0] }
  };
  var BONUS_KINDS = Object.keys(BONUS_DEFS);
  var STAT_KINDS = ["goals", "points", "games", "wins", "svpct", "shutouts"];
  var REGULAR_KINDS = [...STAT_KINDS, "playoffs"];
  function bonusKindsFor(p) {
    if (!p) return BONUS_KINDS.filter((k) => BONUS_DEFS[k].group === "team");
    const g = p.position === "G";
    return BONUS_KINDS.filter((k) => {
      const grp = BONUS_DEFS[k].group;
      return grp === "team" || grp === "any" || grp === "goalie" === g;
    });
  }
  function bonusText(b) {
    switch (b.kind) {
      case "goals":
        return `${b.target}+ \u0448\u0430\u0439\u0431`;
      case "points":
        return `${b.target}+ \u043E\u0447\u043A\u043E\u0432`;
      case "games":
        return `${b.target}+ \u043C\u0430\u0442\u0447\u0435\u0439`;
      case "wins":
        return `${b.target}+ \u043F\u043E\u0431\u0435\u0434`;
      case "svpct":
        return `${(b.target / 1e3).toFixed(3).replace(/^0/, "")}+ \u041E\u0411`;
      case "shutouts":
        return `${b.target}+ \u0441\u0443\u0445\u0438\u0445 \u043C\u0430\u0442\u0447\u0435\u0439`;
      default:
        return BONUS_DEFS[b.kind].label;
    }
  }
  function sanitizeBonuses(raw) {
    if (!Array.isArray(raw)) return [];
    const out = [];
    for (const b of raw) {
      if (!b || typeof b !== "object") continue;
      const { kind, target, amount } = b;
      if (typeof kind !== "string" || !Object.prototype.hasOwnProperty.call(BONUS_DEFS, kind) || out.some((x) => x.kind === kind)) continue;
      if (typeof amount !== "number" || !(amount > 0) || !Number.isFinite(amount)) continue;
      out.push({ kind, target: typeof target === "number" && Number.isFinite(target) ? Math.max(0, Math.round(target)) : 0, amount: Math.min(Math.round(amount), 1e9) });
    }
    return out;
  }
  function strengthFraction(state, teamId) {
    const t = state.teams[teamId];
    if (!t) return 0.5;
    const mine = teamStrength(state, t);
    const better = state.teamOrder.filter((id) => id !== teamId && teamStrength(state, state.teams[id]) > mine).length;
    return better / Math.max(1, state.teamOrder.length - 1);
  }
  var erf = (x) => {
    const s = Math.sign(x), a = Math.abs(x), t = 1 / (1 + 0.3275911 * a);
    return s * (1 - ((((1.061405429 * t - 1.453152027) * t + 1.421413741) * t - 0.284496736) * t + 0.254829592) * t * Math.exp(-a * a));
  };
  var atLeast = (mean2, sd, target) => Math.min(0.99, Math.max(0.01, 0.5 * (1 - erf((target - mean2) / (Math.max(1e-6, sd) * Math.SQRT2)))));
  function depthRank(state, p, teamId) {
    const g = (x) => x.position === "G" ? "G" : x.position === "D" ? "D" : "F";
    const t = state.teams[teamId];
    if (!t) return 0;
    return t.players.filter((id) => id !== p.id).map((id) => state.players[id]).filter((x) => x && !x.inVhl && g(x) === g(p) && x.overall > p.overall).length;
  }
  function bonusChance(state, b, teamId, p) {
    const r = strengthFraction(state, teamId);
    const playoffs = Math.min(0.97, Math.max(0.05, 0.97 - 0.85 * r));
    const round2 = playoffs * (0.75 - 0.5 * r), confFinal = round2 * (0.7 - 0.45 * r), final = confFinal * (0.65 - 0.35 * r), cup = final * (0.6 - 0.2 * r);
    switch (b.kind) {
      case "playoffs":
        return playoffs;
      case "round2":
        return round2;
      case "confFinal":
        return confFinal;
      case "final":
        return final;
      case "cup":
        return cup;
      default:
        break;
    }
    if (!p) return 0;
    const G = state.league.gamesPerTeam || 68;
    const rank2 = depthRank(state, p, teamId);
    if (p.position === "G") {
      const share = rank2 === 0 ? 0.82 : rank2 === 1 ? 0.25 : 0.06;
      const games2 = G * share;
      if (b.kind === "games") return atLeast(games2, G * 0.1, b.target - 0.5);
      if (b.kind === "wins") return atLeast(games2 * (0.5 + (0.5 - r) * 0.3), Math.sqrt(games2 * 0.5) + 1, b.target - 0.5);
      if (b.kind === "shutouts") {
        const m2 = games2 * Math.max(0.02, Math.min(0.12, 0.05 + (p.overall - 72) * 4e-3));
        return atLeast(m2, Math.sqrt(m2 * 1.3) + 0.7, b.target - 0.5);
      }
      if (b.kind === "svpct") return atLeast(goalieSavePct(p.overall) * 1e3 - 14, 8, b.target) * (games2 >= 24 ? 1 : 0.3);
      return 0;
    }
    const top = p.position === "D" ? 4 : 6, dressed = p.position === "D" ? 6 : 12;
    const games = G * (rank2 < top ? 0.93 : rank2 < dressed ? 0.82 : 0.45);
    if (b.kind === "games") return atLeast(games, G * 0.12, b.target - 0.5);
    const d = p.position === "D";
    let goals = d ? 2e-3 * (p.overall - 60) + 0.01 : 0.0125 * (p.overall - 60) + 0.047;
    let pts = d ? 0.021 * (p.overall - 60) + 0.095 : 0.0235 * (p.overall - 60) + 0.1;
    const last = pastSeasonTotals(p).reverse().find((h) => h.gp >= 20);
    if (last) {
      goals = (goals + last.goals / last.gp) / 2;
      pts = (pts + (last.goals + last.assists) / last.gp) / 2;
    }
    const role = rank2 < top / 2 ? 1.12 : rank2 < top ? 1 : 0.8;
    const m = Math.max(0.2, (b.kind === "goals" ? goals : pts) * role * games);
    return atLeast(m, Math.sqrt(m * 1.4) + 1, b.target - 0.5);
  }
  function bonusEarned(state, b, teamId, p) {
    const s = p?.stats;
    const series = state.playoffs?.series ?? [];
    const inSeries = (round2) => series.some((x) => x.round === round2 && (x.high === teamId || x.low === teamId));
    switch (b.kind) {
      case "goals":
        return !!s && s.goals >= b.target;
      case "points":
        return !!s && s.goals + s.assists >= b.target;
      case "games":
        return !!s && s.gp >= b.target;
      case "wins":
        return !!s && s.wins >= b.target;
      case "shutouts":
        return !!s && s.shutouts >= b.target;
      case "svpct":
        return !!s && s.gp >= 20 && s.shotsAgainst > 0 && s.saves / s.shotsAgainst * 1e3 >= b.target;
      case "playoffs":
        return inSeries(0);
      case "round2":
        return inSeries(1);
      case "confFinal":
        return inSeries(2);
      case "final":
        return inSeries(3);
      case "cup":
        return state.playoffs?.champion === teamId;
    }
  }
  function settleBonuses(state, stage) {
    const t = state.teams[state.userTeamId];
    const lines = [];
    let total = 0;
    if (!t) return { lines, total };
    const due = (b) => stage === "regular" === REGULAR_KINDS.includes(b.kind);
    const pay = (who, list, p) => {
      for (const b of list ?? []) {
        if (!due(b) || !bonusEarned(state, b, t.id, p)) continue;
        total += b.amount;
        lines.push(`${who} \u2014 \xAB${bonusText(b)}\xBB`);
      }
    };
    for (const id of t.players) {
      const p = state.players[id];
      if (p) pay(p.name, p.contract.bonuses, p);
    }
    for (const c of t.coaches ?? []) pay(c.name, c.contract?.bonuses, null);
    t.budget -= total;
    return { lines, total };
  }

  // src/game/contracts.ts
  function hashStr(s) {
    let h = 2166136261;
    for (let i = 0; i < s.length; i++) {
      h ^= s.charCodeAt(i);
      h = Math.imul(h, 16777619);
    }
    return h >>> 0;
  }
  function seeded(seed) {
    let a = hashStr(seed) || 1;
    return () => {
      a |= 0;
      a = a + 1831565813 | 0;
      let t = Math.imul(a ^ a >>> 15, 1 | a);
      t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t;
      return ((t ^ t >>> 14) >>> 0) / 4294967296;
    };
  }
  var round = (v) => Math.max(1e6, Math.round(v / 5e5) * 5e5);
  function playerSalaryBounds(state, p) {
    const lg = state.league;
    const configuredMin = p.age <= 21 && lg.minSalaryU21 !== void 0 ? lg.minSalaryU21 : lg.minSalary !== void 0 ? lg.minSalary : null;
    const min = configuredMin ?? 1e6;
    const max = lg.maxSalary !== void 0 && lg.maxSalary > 0 ? Math.max(min, lg.maxSalary) : null;
    return { min, max, configuredMin };
  }
  var maxYears = (age) => age >= 35 ? 1 : age >= 32 ? 2 : age >= 30 ? 3 : 5;
  function confPlace(state, teamId) {
    const t = state.teams[teamId];
    let place = 1;
    for (const id of state.teamOrder) {
      const o = state.teams[id];
      if (o.id !== teamId && o.conference === t.conference && o.record.points > t.record.points) place++;
    }
    return { place, gp: t.record.gp };
  }
  function askingSalary(state, p, years, teamId, withNmc = false, twoWay = false) {
    let v = salaryDemand(p.overall, p.age, p.potential);
    if (p.position === "C") v *= 1.05;
    else if (p.position === "G") v *= p.overall >= 78 ? 1.06 : 0.9;
    else if (p.position === "D") v *= p.overall >= 78 ? 1.03 : 0.97;
    const st = p.stats;
    if (st && st.gp >= 12) {
      if (p.position === "G") {
        if (st.shotsAgainst >= 200) {
          const svPct = st.saves / st.shotsAgainst;
          v *= Math.max(0.85, Math.min(1.18, 1 + (svPct - 0.916) * 3.8));
        }
      } else {
        const ppg = (st.goals + st.assists) / st.gp;
        const expPpg = Math.max(0.12, Math.min(1.05, (p.overall - 58) * 0.025));
        v *= Math.max(0.84, Math.min(1.24, 1 + (ppg - expPpg) * 0.55));
      }
    }
    if (p.teamId === teamId && p.contract && p.contract.salary >= 1e6) {
      const blended = v * 0.7 + p.contract.salary * 0.3;
      v = Math.max(v * 0.78, Math.min(v * 1.32, blended));
    }
    v *= p.age <= 26 ? 1 + 0.05 * (years - 1) : p.age <= 30 ? 1 + 0.01 * (years - 1) : 1 - 0.04 * (years - 1);
    if (teamId === state.userTeamId) {
      v *= interestDemandMult(playerInterest(state, p, teamId).score);
    } else {
      if (p.teamId === teamId) v *= p.morale >= 75 ? 0.95 : p.morale < 50 ? 1.1 : 1;
      const { place, gp } = confPlace(state, teamId);
      if (gp >= 10) v *= place <= 4 ? 0.97 : place >= 10 ? 1.05 : 1;
    }
    if (withNmc && canHaveNmc(p) && years >= 2) v *= 0.92;
    if (twoWay && canSignTwoWay(p) && p.age > 22) v *= 1.06;
    if (isLegionnaire(p)) v *= 1.1;
    if (typeof p.preferences?.demandMult === "number" && Number.isFinite(p.preferences.demandMult)) {
      v *= Math.max(0.7, Math.min(1.4, p.preferences.demandMult));
    }
    v *= scoutingDemandMult(state.teams[teamId]?.facilities?.scouting ?? 1);
    let out = round(v);
    const bounds = playerSalaryBounds(state, p);
    if (bounds.configuredMin !== null) out = Math.max(bounds.configuredMin, out);
    if (bounds.max !== null) out = Math.min(bounds.max, out);
    return out;
  }
  var talksKey = (state) => `${state.seasonNumber}-${state.phase === "offseason" ? "off" : "reg"}`;
  var TALKS = 3;
  function talksLeft(state, p) {
    return p.talks && p.talks.key === talksKey(state) ? p.talks.left : TALKS;
  }
  function floorSalary(state, p, years, teamId, withNmc = false, twoWay = false) {
    const flex = 0.87 + 0.1 * seeded(`${p.id}|${talksKey(state)}`)();
    return Math.round(askingSalary(state, p, years, teamId, withNmc, twoWay) * flex);
  }
  function offerWorth(state, p, salary, years, teamId, extras) {
    const x = extrasValue(state, p, teamId, years, extras, priorityOf(p));
    return { total: salary + x.signing + x.bonuses, signing: x.signing, bonuses: x.bonuses };
  }
  function negotiate(state, p, salary, years, teamId, withNmc = false, twoWay = false, extras) {
    const key = talksKey(state);
    let left = talksLeft(state, p);
    if (left <= 0) return { accept: false, left: 0, tone: "closed", text: `${p.name} \u043F\u0440\u0435\u0440\u0432\u0430\u043B \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B. \u0412\u0435\u0440\u043D\u0443\u0442\u044C\u0441\u044F \u043A \u043D\u0438\u043C \u043C\u043E\u0436\u043D\u043E ${state.phase === "offseason" ? "\u0432 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u043C \u0441\u0435\u0437\u043E\u043D\u0435" : "\u0432 \u043C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u044C\u0435"}.` };
    if (teamId === state.userTeamId) {
      const interest = playerInterest(state, p, teamId);
      if (interest.refuses) {
        const why = interest.factors.filter((f) => f.value < 0).sort((a, b) => a.value - b.value).slice(0, 2).map((f) => f.label.toLowerCase());
        return { accept: false, left, tone: "refuse", text: `${p.name} \u043E\u0442\u043A\u0430\u0437\u044B\u0432\u0430\u0435\u0442\u0441\u044F \u043E\u0442 \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u043E\u0432 \u0441 \xAB${state.teams[teamId].name}\xBB${why.length ? `: ${why.join(", ")}` : ""}. \u041F\u043E\u043F\u0440\u043E\u0431\u0443\u0439\u0442\u0435 \u0435\u0433\u043E \u0437\u0430\u0438\u043D\u0442\u0435\u0440\u0435\u0441\u043E\u0432\u0430\u0442\u044C.` };
      }
    }
    const my = maxYears(p.age);
    if (years > my) return { accept: false, left, tone: "low", text: `${p.name} (\u0432\u043E\u0437\u0440\u0430\u0441\u0442 ${p.age}) \u043D\u0435 \u043F\u043E\u0434\u043F\u0438\u0448\u0435\u0442 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u0434\u043E\u043B\u044C\u0448\u0435 ${my} ${my === 1 ? "\u0433\u043E\u0434\u0430" : "\u043B\u0435\u0442"}.` };
    if (twoWay && !canSignTwoWay(p)) {
      return { accept: false, left, tone: "low", text: `${p.name} (\u041E\u0412\u0420 ${p.overall}) \u0441\u043E\u0433\u043B\u0430\u0441\u0435\u043D \u0442\u043E\u043B\u044C\u043A\u043E \u043D\u0430 \u043E\u0434\u043D\u043E\u0441\u0442\u043E\u0440\u043E\u043D\u043D\u0438\u0439 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 ${LG()}.` };
    }
    const err = extrasError(salary, extras, state.league);
    if (err) return { accept: false, left, tone: "low", text: err };
    const floor = floorSalary(state, p, years, teamId, withNmc, twoWay);
    const worth = offerWorth(state, p, salary, years, teamId, extras);
    const ratio = worth.total / floor;
    if (ratio >= 1) return { accept: true, left, tone: "ok", text: ratio >= 1.15 ? `${p.name} \u0441 \u0440\u0430\u0434\u043E\u0441\u0442\u044C\u044E \u0441\u043E\u0433\u043B\u0430\u0441\u0435\u043D (\u0449\u0435\u0434\u0440\u043E\u0435 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435, \u043C\u043E\u0440\u0430\u043B\u044C +6).` : `${p.name} \u0441\u043E\u0433\u043B\u0430\u0441\u0435\u043D \u043D\u0430 \u0432\u0430\u0448\u0438 \u0443\u0441\u043B\u043E\u0432\u0438\u044F.`, generous: ratio >= 1.15 };
    const insult = ratio < 0.8;
    left = Math.max(0, left - (insult ? 2 : 1));
    const prev = p.talks && p.talks.key === key ? p.talks : void 0;
    p.talks = { ...prev, key, left, ...insult ? { boost: (prev?.boost ?? 0) - 4 } : {} };
    const counter = left > 0 ? roundUp(floor - worth.signing - worth.bonuses) : void 0;
    const gapPct = Math.max(1, Math.round((1 - ratio) * 100));
    const offerParts = [`\u043E\u043A\u043B\u0430\u0434 ${formatMoney(salary)}`];
    if (worth.signing > 0) offerParts.push(`\u043F\u043E\u0434\u044A\u0451\u043C\u043D\u044B\u0435 ${formatMoney(worth.signing)}/\u0433.`);
    if (worth.bonuses > 0) offerParts.push(`\u0431\u043E\u043D\u0443\u0441\u044B ${formatMoney(worth.bonuses)}/\u0433.`);
    const offerSummary = `\u0426\u0435\u043D\u043D\u043E\u0441\u0442\u044C \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u044F: ${formatMoney(worth.total)}/\u0433. (${offerParts.join(", ")}) \u2014 \u043D\u0435 \u0445\u0432\u0430\u0442\u0430\u0435\u0442 ~${gapPct}% (~${formatMoney(roundUp(floor - worth.total))}).`;
    let whyStr = "";
    if (teamId === state.userTeamId) {
      const interest = playerInterest(state, p, teamId);
      const neg = interest.factors.filter((f) => f.value < 0 && f.label).sort((a, b) => a.value - b.value).slice(0, 2).map((f) => f.label.toLowerCase());
      if (neg.length) whyStr = ` \u0424\u0430\u043A\u0442\u043E\u0440\u044B, \u043F\u043E\u0432\u044B\u0441\u0438\u0432\u0448\u0438\u0435 \u0437\u0430\u043F\u0440\u043E\u0441: ${neg.join(", ")}.`;
    }
    const offerTail = counter ? ` \u0413\u043E\u0442\u043E\u0432 \u043F\u043E\u0434\u043F\u0438\u0441\u0430\u0442\u044C \u0437\u0430 ${formatMoney(counter)} \u0437\u0430 \u0441\u0435\u0437\u043E\u043D.` : "";
    const tail = left > 0 ? ` \u041E\u0441\u0442\u0430\u043B\u043E\u0441\u044C \u043F\u043E\u043F\u044B\u0442\u043E\u043A: ${left}.` : " \u0418\u0433\u0440\u043E\u043A \u043F\u0440\u0435\u0440\u0432\u0430\u043B \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B.";
    if (insult) return { accept: false, left, tone: "insult", text: `${p.name} \u0441\u0447\u0438\u0442\u0430\u0435\u0442 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u043D\u0435\u0443\u0432\u0430\u0436\u0438\u0442\u0435\u043B\u044C\u043D\u044B\u043C. ${offerSummary}${whyStr}${offerTail}${tail}`, counter };
    if (ratio >= 0.95) return { accept: false, left, tone: "close", text: `${p.name} \u043E\u0442\u043A\u0430\u0437\u0430\u043B, \u043D\u043E \u0441\u0442\u043E\u0440\u043E\u043D\u044B \u043E\u0447\u0435\u043D\u044C \u0431\u043B\u0438\u0437\u043A\u0438. ${offerSummary}${whyStr}${offerTail}${tail}`, counter };
    return { accept: false, left, tone: "low", text: `${p.name} \u043E\u0442\u043A\u0430\u0437\u0430\u043B: \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u0437\u0430\u043C\u0435\u0442\u043D\u043E \u043D\u0438\u0436\u0435 \u043E\u0436\u0438\u0434\u0430\u043D\u0438\u0439. ${offerSummary}${whyStr}${offerTail}${tail}`, counter };
  }
  function buyoutCost(state, p) {
    const c = p.contract;
    if (!c || c.years <= 0) return 0;
    const twoWay = !!c.twoWay;
    if (state.phase === "offseason") {
      if (twoWay) return 0;
      const firstYear = c.salary * 0.25;
      const futureYears = Math.max(0, c.years - 1) * c.salary * 0.2 + (c.next ? c.next.salary * c.next.years * 0.2 : 0);
      return Math.round((firstYear + futureYears) / 1e5) * 1e5;
    }
    const reg = state.schedule.findIndex((d) => d.length > 0 && d[0].kind === "playoff");
    const total = Math.max(1, reg < 0 ? state.schedule.length : reg);
    const frac = state.phase === "season" ? Math.max(0, 1 - state.day / total) : 0;
    const afterDec1 = state.phase !== "season" || state.day >= Math.floor(total * 0.5);
    const curRate = twoWay ? 0.25 : afterDec1 ? 0.5 : 0.25;
    const curPart = c.salary * frac * curRate;
    const futurePart = twoWay ? 0 : Math.max(0, c.years - 1) * c.salary * 0.2 + (c.next ? c.next.salary * c.next.years * 0.2 : 0);
    return Math.round((curPart + futurePart) / 1e5) * 1e5;
  }
  function commitments(ids, P, seasons = 4) {
    const out = new Array(seasons).fill(0);
    for (const id of ids) {
      const c = P[id]?.contract;
      if (!c) continue;
      for (let y = 0; y < seasons; y++) {
        if (y < c.years) out[y] += c.salary;
        else if (c.next && y < c.years + c.next.years) out[y] += c.next.salary;
      }
    }
    return out;
  }

  // src/game/negotiation.ts
  var REFUSE_BELOW = 25;
  var MAX_BONUS_SHARE = 0.5;
  var MAX_SIGNING_SHARE = 0.5;
  var level = (score) => score < REFUSE_BELOW ? "none" : score < 45 ? "low" : score < 70 ? "mid" : "high";
  function priorityOf(p) {
    const explicit = p.preferences?.priority;
    if (explicit === "money" || explicit === "winning" || explicit === "role") return explicit;
    const x = seeded(`${p.id}|priority`)();
    if (p.age >= 31) return x < 0.5 ? "winning" : x < 0.8 ? "money" : "role";
    if (p.age <= 24) return x < 0.5 ? "role" : x < 0.8 ? "money" : "winning";
    return x < 0.45 ? "money" : x < 0.75 ? "winning" : "role";
  }
  var weight = (pr, k) => pr === k ? 1.5 : 0.8;
  var groupOf = (p) => p.position === "G" ? "G" : p.position === "D" ? "D" : "F";
  var TOP = { F: 6, D: 4, G: 1 };
  var DRESSED = { F: 12, D: 6, G: 2 };
  function confPlace2(state, teamId) {
    const t = state.teams[teamId];
    let place = 1;
    for (const id of state.teamOrder) {
      const o = state.teams[id];
      if (o.id !== teamId && o.conference === t.conference && o.record.points > t.record.points) place++;
    }
    return { place, gp: t.record.gp };
  }
  function playerTalks(state, p) {
    return p.talks && p.talks.key === talksKey(state) ? p.talks : { key: talksKey(state), left: TALKS };
  }
  function openTalks(state, p) {
    if (!p.talks || p.talks.key !== talksKey(state)) p.talks = { key: talksKey(state), left: TALKS };
    return p.talks;
  }
  function playerInterest(state, p, teamId) {
    const t = state.teams[teamId];
    const priority = priorityOf(p);
    const factors = [];
    const add = (label, v) => {
      const value = Math.round(v);
      if (value) factors.push({ label, value });
    };
    if (!t) return { score: 50, level: "mid", refuses: false, priority, factors };
    const own = p.teamId === teamId;
    const r = strengthFraction(state, teamId);
    add(r <= 0.25 ? "\u041E\u0434\u0438\u043D \u0438\u0437 \u0441\u0438\u043B\u044C\u043D\u0435\u0439\u0448\u0438\u0445 \u0441\u043E\u0441\u0442\u0430\u0432\u043E\u0432 \u043B\u0438\u0433\u0438" : r >= 0.75 ? "\u0421\u043B\u0430\u0431\u044B\u0439 \u0441\u043E\u0441\u0442\u0430\u0432" : "\u0421\u043E\u0441\u0442\u0430\u0432 \u0441\u0435\u0440\u0435\u0434\u0438\u043D\u044B \u0442\u0430\u0431\u043B\u0438\u0446\u044B", (0.5 - r) * 24 * weight(priority, "winning"));
    const { place, gp } = confPlace2(state, teamId);
    if (gp >= 10) add(place <= 4 ? `${place}-\u0435 \u043C\u0435\u0441\u0442\u043E \u0432 \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438` : place >= 10 ? `${place}-\u0435 \u043C\u0435\u0441\u0442\u043E \u0432 \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438` : "", (place <= 4 ? 5 : place >= 10 ? -5 : 0) * weight(priority, "winning"));
    const g = groupOf(p), rank2 = depthRank(state, p, teamId);
    const role = rank2 < TOP[g] ? 10 : rank2 < DRESSED[g] - (g === "F" ? 3 : g === "D" ? 1 : 0) ? 3 : rank2 < DRESSED[g] ? -3 : -12;
    add(role >= 10 ? g === "G" ? "\u0411\u0443\u0434\u0435\u0442 \u043E\u0441\u043D\u043E\u0432\u043D\u044B\u043C \u0432\u0440\u0430\u0442\u0430\u0440\u0451\u043C" : "\u041C\u0435\u0441\u0442\u043E \u0432 \u0432\u0435\u0434\u0443\u0449\u0438\u0445 \u0437\u0432\u0435\u043D\u044C\u044F\u0445" : role > 0 ? "\u0421\u0442\u0430\u0431\u0438\u043B\u044C\u043D\u043E\u0435 \u043C\u0435\u0441\u0442\u043E \u0432 \u0441\u043E\u0441\u0442\u0430\u0432\u0435" : role > -10 ? "\u0420\u043E\u043B\u044C \u0432 \u043D\u0438\u0436\u043D\u0438\u0445 \u0437\u0432\u0435\u043D\u044C\u044F\u0445" : "\u0420\u0438\u0441\u043A\u0443\u0435\u0442 \u043D\u0435 \u043F\u043E\u043F\u0430\u0434\u0430\u0442\u044C \u0432 \u0441\u043E\u0441\u0442\u0430\u0432", role * weight(priority, "role"));
    const head = t.coaches?.find((c) => c.role === "head");
    if (head) add(p.age <= 24 ? `\u0413\u043B\u0430\u0432\u043D\u044B\u0439 \u0442\u0440\u0435\u043D\u0435\u0440 \u0443\u043C\u0435\u0435\u0442 \u0440\u0430\u0437\u0432\u0438\u0432\u0430\u0442\u044C \u043C\u043E\u043B\u043E\u0434\u044B\u0445 (${head.development})` : `\u0410\u0432\u0442\u043E\u0440\u0438\u0442\u0435\u0442 \u0433\u043B\u0430\u0432\u043D\u043E\u0433\u043E \u0442\u0440\u0435\u043D\u0435\u0440\u0430 (${head.motivation})`, ((p.age <= 24 ? head.development : head.motivation) - 65) / 3);
    if (own) {
      add("\u041F\u0440\u0438\u0432\u044F\u0437\u0430\u043D\u043D\u043E\u0441\u0442\u044C \u043A \u043A\u043B\u0443\u0431\u0443", 8);
      add(`\u041C\u043E\u0440\u0430\u043B\u044C ${p.morale}`, (p.morale - 65) / 3);
    }
    const prefs = p.preferences;
    if (prefs) {
      if (prefs.preferredTeams?.includes(teamId)) add("\u0416\u0435\u043B\u0430\u0435\u043C\u044B\u0439 \u043A\u043B\u0443\u0431 \u0434\u043B\u044F \u043F\u0440\u043E\u0434\u043E\u043B\u0436\u0435\u043D\u0438\u044F \u043A\u0430\u0440\u044C\u0435\u0440\u044B", 12);
      else if (prefs.avoidTeams?.includes(teamId)) add("\u041D\u0435 \u0440\u0430\u0441\u0441\u043C\u0430\u0442\u0440\u0438\u0432\u0430\u0435\u0442 \u043F\u0435\u0440\u0435\u0435\u0437\u0434 \u0432 \u044D\u0442\u043E\u0442 \u043A\u043B\u0443\u0431", -12);
      if (prefs.prefersContender) {
        if (r <= 0.35) add("\u0428\u0430\u043D\u0441 \u0431\u043E\u0440\u043E\u0442\u044C\u0441\u044F \u0437\u0430 \u041A\u0443\u0431\u043E\u043A", 7);
        else if (r >= 0.7) add("\u0421\u043B\u0430\u0431\u044B\u0435 \u0448\u0430\u043D\u0441\u044B \u043D\u0430 \u0442\u0440\u043E\u0444\u0435\u0439", -6);
      }
      if (prefs.prefersBigMarket) {
        const city = `${t.city ?? ""} ${t.name ?? ""}`.toLowerCase();
        if (/москв|петербург|спб|казан|омск|екатеринбург|уфа|ярославл|минск|магнитогорск/.test(city)) {
          add("\u041A\u0440\u0443\u043F\u043D\u044B\u0439 \u0445\u043E\u043A\u043A\u0435\u0439\u043D\u044B\u0439 \u0440\u044B\u043D\u043E\u043A \u0438 \u0433\u043E\u0440\u043E\u0434", 6);
        }
      }
    }
    add("\u041B\u0438\u0447\u043D\u044B\u0435 \u043E\u0431\u0441\u0442\u043E\u044F\u0442\u0435\u043B\u044C\u0441\u0442\u0432\u0430", (seeded(`${p.id}|${teamId}|fit`)() - 0.5) * 12);
    const talks = playerTalks(state, p);
    if (talks.boost) add("\u0418\u0442\u043E\u0433\u0438 \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u043E\u0432", talks.boost);
    const score = clamp(Math.round(50 + factors.reduce((s, f) => s + f.value, 0)), 0, 100);
    return { score, level: level(score), refuses: score < REFUSE_BELOW, priority, factors: factors.filter((f) => f.label) };
  }
  var interestDemandMult = (score) => 1 + (50 - score) * 4e-3;
  var PLAYER_PITCHES = {
    role: { label: "\u041F\u043E\u043E\u0431\u0435\u0449\u0430\u0442\u044C \u0432\u0435\u0434\u0443\u0449\u0443\u044E \u0440\u043E\u043B\u044C", hint: "\u041F\u0435\u0440\u0432\u044B\u0435 \u0434\u0432\u0430 \u0437\u0432\u0435\u043D\u0430 / \u043F\u0430\u0440\u044B \u0438\u043B\u0438 \u043C\u0435\u0441\u0442\u043E \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u0433\u043E \u0432\u0440\u0430\u0442\u0430\u0440\u044F. \u041E\u0431\u0435\u0449\u0430\u043D\u0438\u0435 \u043F\u0440\u043E\u0432\u0435\u0440\u044F\u0442 \u0432 \u043A\u043E\u043D\u0446\u0435 \u0440\u0435\u0433\u0443\u043B\u044F\u0440\u043A\u0438." },
    ambition: { label: "\u0420\u0430\u0441\u0441\u043A\u0430\u0437\u0430\u0442\u044C \u043E \u0446\u0435\u043B\u044F\u0445 \u043A\u043B\u0443\u0431\u0430", hint: "\u0421\u0438\u043B\u044C\u043D\u0435\u0435 \u0432\u0441\u0435\u0433\u043E \u0434\u0435\u0439\u0441\u0442\u0432\u0443\u0435\u0442 \u043D\u0430 \u0442\u0435\u0445, \u043A\u0442\u043E \u0445\u043E\u0447\u0435\u0442 \u0431\u043E\u0440\u043E\u0442\u044C\u0441\u044F \u0437\u0430 \u0442\u0440\u043E\u0444\u0435\u0438; \u0441\u043B\u0430\u0431\u043E\u043C\u0443 \u043A\u043B\u0443\u0431\u0443 \u043D\u0435 \u043F\u043E\u0432\u0435\u0440\u044F\u0442." },
    coach: { label: "\u0417\u0432\u043E\u043D\u043E\u043A \u0433\u043B\u0430\u0432\u043D\u043E\u0433\u043E \u0442\u0440\u0435\u043D\u0435\u0440\u0430", hint: "\u0417\u0430\u0432\u0438\u0441\u0438\u0442 \u043E\u0442 \u0430\u0432\u0442\u043E\u0440\u0438\u0442\u0435\u0442\u0430 \u0433\u043B\u0430\u0432\u043D\u043E\u0433\u043E \u0442\u0440\u0435\u043D\u0435\u0440\u0430." },
    development: { label: "\u0418\u043D\u0434\u0438\u0432\u0438\u0434\u0443\u0430\u043B\u044C\u043D\u044B\u0439 \u043F\u043B\u0430\u043D \u0440\u0430\u0437\u0432\u0438\u0442\u0438\u044F", hint: "\u0414\u043B\u044F \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0434\u043E 24 \u043B\u0435\u0442: \u0430\u043A\u0430\u0434\u0435\u043C\u0438\u044F \u0438 \u0442\u0440\u0435\u043D\u0435\u0440 \u043F\u043E \u0440\u0430\u0437\u0432\u0438\u0442\u0438\u044E." },
    relocation: { label: "\u041F\u043E\u043C\u043E\u0449\u044C \u0441 \u043F\u0435\u0440\u0435\u0435\u0437\u0434\u043E\u043C", hint: "\u0416\u0438\u043B\u044C\u0451, \u0448\u043A\u043E\u043B\u0430, \u043F\u0435\u0440\u0435\u043B\u0451\u0442\u044B \u0441\u0435\u043C\u044C\u0438 \u2014 \u043E\u043F\u043B\u0430\u0447\u0438\u0432\u0430\u0435\u0442\u0441\u044F \u0441\u0440\u0430\u0437\u0443 \u0438\u0437 \u0431\u044E\u0434\u0436\u0435\u0442\u0430.", cost: 2e6 }
  };
  function pitchAvailable(state, p, pitch, teamId) {
    if (playerTalks(state, p).pitched?.includes(pitch)) return "\u0423\u0436\u0435 \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u043E\u0432\u0430\u043D\u043E \u0432 \u044D\u0442\u0438\u0445 \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u0430\u0445";
    if (pitch === "development" && p.age > 24) return "\u0422\u043E\u043B\u044C\u043A\u043E \u0434\u043B\u044F \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0434\u043E 24 \u043B\u0435\u0442";
    if (pitch === "relocation" && p.teamId === teamId) return "\u0418\u0433\u0440\u043E\u043A \u0443\u0436\u0435 \u0436\u0438\u0432\u0451\u0442 \u0432 \u0433\u043E\u0440\u043E\u0434\u0435 \u043A\u043B\u0443\u0431\u0430";
    if (pitch === "relocation" && (state.teams[teamId]?.budget ?? 0) < (PLAYER_PITCHES.relocation.cost ?? 0)) return "\u041D\u0435\u0434\u043E\u0441\u0442\u0430\u0442\u043E\u0447\u043D\u043E \u0441\u0440\u0435\u0434\u0441\u0442\u0432";
    return null;
  }
  function pitchPlayer(state, p, teamId, pitch) {
    const why = pitchAvailable(state, p, pitch, teamId);
    if (why) return { ok: false, delta: 0, text: why };
    const t = state.teams[teamId];
    const pr = priorityOf(p);
    const talks = openTalks(state, p);
    let delta = 0, text = "";
    if (pitch === "role") {
      const g = groupOf(p), rank2 = depthRank(state, p, teamId);
      if (rank2 <= TOP[g] - (g === "G" ? 1 : 0)) {
        delta = Math.round(7 * weight(pr, "role"));
        talks.promise = true;
        text = `${p.name} \u0432\u0435\u0440\u0438\u0442 \u043E\u0431\u0435\u0449\u0430\u043D\u0438\u044E: ${g === "G" ? "\u043C\u0435\u0441\u0442\u043E \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u0433\u043E \u0432\u0440\u0430\u0442\u0430\u0440\u044F" : "\u0440\u043E\u043B\u044C \u0432 \u0432\u0435\u0434\u0443\u0449\u0438\u0445 \u0437\u0432\u0435\u043D\u044C\u044F\u0445"} \u2014 \u0441\u0435\u0440\u044C\u0451\u0437\u043D\u044B\u0439 \u0430\u0440\u0433\u0443\u043C\u0435\u043D\u0442.`;
      } else {
        delta = -5;
        text = `${p.name} \u043D\u0435 \u043F\u043E\u0432\u0435\u0440\u0438\u043B: \u0432 \u0441\u043E\u0441\u0442\u0430\u0432\u0435 \u0441\u043B\u0438\u0448\u043A\u043E\u043C \u043C\u043D\u043E\u0433\u043E \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0441\u0438\u043B\u044C\u043D\u0435\u0435 \u043D\u0435\u0433\u043E.`;
      }
    } else if (pitch === "ambition") {
      const r = strengthFraction(state, teamId);
      delta = r <= 0.33 ? Math.round(7 * weight(pr, "winning")) : r <= 0.66 ? Math.round(3 * weight(pr, "winning")) : -4;
      text = delta > 0 ? `${p.name} \u043E\u0446\u0435\u043D\u0438\u043B \u0430\u043C\u0431\u0438\u0446\u0438\u0438 \u043A\u043B\u0443\u0431\u0430.` : `${p.name} \u0441\u043E\u043C\u043D\u0435\u0432\u0430\u0435\u0442\u0441\u044F, \u0447\u0442\u043E \u0441 \u044D\u0442\u0438\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u043E\u043C \u043C\u043E\u0436\u043D\u043E \u0431\u043E\u0440\u043E\u0442\u044C\u0441\u044F \u0437\u0430 \u041A\u0443\u0431\u043E\u043A.`;
    } else if (pitch === "coach") {
      const head = t.coaches?.find((c) => c.role === "head");
      delta = head ? clamp(Math.round((head.motivation - 58) / 3), -3, 9) : -2;
      text = delta > 0 ? `\u0420\u0430\u0437\u0433\u043E\u0432\u043E\u0440 \u0441 ${head?.name ?? "\u0442\u0440\u0435\u043D\u0435\u0440\u043E\u043C"} \u043F\u0440\u043E\u0438\u0437\u0432\u0451\u043B \u0432\u043F\u0435\u0447\u0430\u0442\u043B\u0435\u043D\u0438\u0435.` : "\u0420\u0430\u0437\u0433\u043E\u0432\u043E\u0440 \u0441 \u0442\u0440\u0435\u043D\u0435\u0440\u043E\u043C \u043D\u0435 \u043F\u043E\u043C\u043E\u0433.";
    } else if (pitch === "development") {
      const head = t.coaches?.find((c) => c.role === "head");
      const academy = t.facilities?.academy ?? 1;
      delta = clamp(Math.round(academy * 1.5 + ((head?.development ?? 65) - 62) / 4), 0, 11);
      if (pr === "role") delta += 2;
      text = delta >= 5 ? `${p.name} \u0432\u043F\u0435\u0447\u0430\u0442\u043B\u0451\u043D \u043F\u0440\u043E\u0433\u0440\u0430\u043C\u043C\u043E\u0439 \u0440\u0430\u0437\u0432\u0438\u0442\u0438\u044F.` : `\u041F\u0440\u043E\u0433\u0440\u0430\u043C\u043C\u0430 \u0440\u0430\u0437\u0432\u0438\u0442\u0438\u044F \u043D\u0435 \u0443\u0431\u0435\u0434\u0438\u043B\u0430 ${p.name}.`;
    } else {
      t.budget -= PLAYER_PITCHES.relocation.cost ?? 0;
      delta = 5;
      text = `\u0421\u0435\u043C\u044C\u044F ${p.name} \u0431\u043B\u0430\u0433\u043E\u0434\u0430\u0440\u043D\u0430 \u0437\u0430 \u043F\u043E\u043C\u043E\u0449\u044C \u0441 \u043F\u0435\u0440\u0435\u0435\u0437\u0434\u043E\u043C.`;
    }
    talks.boost = (talks.boost ?? 0) + delta;
    talks.pitched = [...talks.pitched ?? [], pitch];
    talks.notes = [...talks.notes ?? [], text];
    return { ok: true, delta, text };
  }
  function extrasError(salary, extras, limits) {
    const maxBonus = limits?.maxBonusShare !== void 0 && limits.maxBonusShare > 0 ? limits.maxBonusShare : MAX_BONUS_SHARE;
    const maxSigning = limits?.maxSigningShare !== void 0 && limits.maxSigningShare > 0 ? limits.maxSigningShare : MAX_SIGNING_SHARE;
    const bonus = (extras?.bonuses ?? []).reduce((s, b) => s + Math.max(0, b.amount), 0);
    if (bonus > salary * maxBonus + 1) return `\u0421\u0443\u043C\u043C\u0430 \u0431\u043E\u043D\u0443\u0441\u043E\u0432 \u0437\u0430 \u0434\u043E\u0441\u0442\u0438\u0436\u0435\u043D\u0438\u044F \u043D\u0435 \u043C\u043E\u0436\u0435\u0442 \u043F\u0440\u0435\u0432\u044B\u0448\u0430\u0442\u044C ${Math.round(maxBonus * 100)}% \u043E\u043A\u043B\u0430\u0434\u0430 (${formatMoney(salary * maxBonus)})`;
    if ((extras?.signingBonus ?? 0) > salary * maxSigning + 1) return `\u041F\u043E\u0434\u044A\u0451\u043C\u043D\u044B\u0435 \u043D\u0435 \u043C\u043E\u0433\u0443\u0442 \u043F\u0440\u0435\u0432\u044B\u0448\u0430\u0442\u044C ${Math.round(maxSigning * 100)}% \u0433\u043E\u0434\u043E\u0432\u043E\u0433\u043E \u043E\u043A\u043B\u0430\u0434\u0430 (${formatMoney(salary * maxSigning)})`;
    if ((extras?.signingBonus ?? 0) < 0 || (extras?.bonuses ?? []).some((b) => b.amount < 0)) return "\u0421\u0443\u043C\u043C\u044B \u0431\u043E\u043D\u0443\u0441\u043E\u0432 \u043D\u0435 \u043C\u043E\u0433\u0443\u0442 \u0431\u044B\u0442\u044C \u043E\u0442\u0440\u0438\u0446\u0430\u0442\u0435\u043B\u044C\u043D\u044B\u043C\u0438";
    return null;
  }
  function extrasValue(state, p, teamId, years, extras, priority) {
    const signing = (extras?.signingBonus ?? 0) / Math.max(1, years) * (priority === "money" ? 1.1 : 1);
    const bonuses = (extras?.bonuses ?? []).reduce((s, b) => s + b.amount * Math.min(0.98, bonusChance(state, b, teamId, p) * 1.15) * (priority === "money" ? 0.95 : 0.85), 0);
    return { signing: Math.round(signing), bonuses: Math.round(bonuses) };
  }
  var COACH_MAX_YEARS = 3;
  var COACH_PITCHES = {
    ambition: { label: "\u0420\u0430\u0441\u0441\u043A\u0430\u0437\u0430\u0442\u044C \u043E \u0446\u0435\u043B\u044F\u0445 \u043A\u043B\u0443\u0431\u0430", hint: "\u0420\u0430\u0431\u043E\u0442\u0430\u0435\u0442, \u0435\u0441\u043B\u0438 \u0441\u043E\u0441\u0442\u0430\u0432 \u0434\u0435\u0439\u0441\u0442\u0432\u0438\u0442\u0435\u043B\u044C\u043D\u043E \u0441\u0438\u043B\u044C\u043D\u044B\u0439." },
    authority: { label: "\u0413\u0430\u0440\u0430\u043D\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u043F\u043E\u043B\u043D\u043E\u043C\u043E\u0447\u0438\u044F", hint: "\u041F\u043E\u043B\u043D\u044B\u0439 \u043A\u043E\u043D\u0442\u0440\u043E\u043B\u044C \u043D\u0430\u0434 \u0441\u043E\u0441\u0442\u0430\u0432\u043E\u043C. \u0423\u0432\u043E\u043B\u044C\u043D\u0435\u043D\u0438\u0435 \u043E\u0431\u043E\u0439\u0434\u0451\u0442\u0441\u044F \u0432 1,5 \u0440\u0430\u0437\u0430 \u0434\u043E\u0440\u043E\u0436\u0435." },
    project: { label: "\u0414\u043E\u043B\u0433\u043E\u0441\u0440\u043E\u0447\u043D\u044B\u0439 \u043F\u0440\u043E\u0435\u043A\u0442", hint: "\u0423\u0431\u0435\u0434\u0438\u0442\u0435\u043B\u044C\u043D\u043E \u0442\u043E\u043B\u044C\u043A\u043E \u043F\u0440\u0438 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u0435 \u043E\u0442 2 \u043B\u0435\u0442." },
    staff: { label: "\u0411\u044E\u0434\u0436\u0435\u0442 \u043D\u0430 \u0448\u0442\u0430\u0431", hint: "\u0412\u0438\u0434\u0435\u043E\u0430\u043D\u0430\u043B\u0438\u0442\u0438\u043A\u0438 \u0438 \u0441\u043F\u0435\u0446\u0438\u0430\u043B\u0438\u0441\u0442\u044B \u043F\u043E \u0432\u044B\u0431\u043E\u0440\u0443 \u0442\u0440\u0435\u043D\u0435\u0440\u0430 \u2014 \u0441\u0440\u0430\u0437\u0443 \u0438\u0437 \u0431\u044E\u0434\u0436\u0435\u0442\u0430.", cost: 3e6 }
  };
  function coachTalks(state, c) {
    const t = state.coachTalks?.[c.id];
    return t && t.key === talksKey(state) ? t : { key: talksKey(state), left: TALKS };
  }
  function openCoachTalks(state, c) {
    state.coachTalks ?? (state.coachTalks = {});
    const cur = state.coachTalks[c.id];
    if (!cur || cur.key !== talksKey(state)) state.coachTalks[c.id] = { key: talksKey(state), left: TALKS };
    return state.coachTalks[c.id];
  }
  function coachInterest(state, c, teamId, role) {
    const factors = [];
    const add = (label, v) => {
      const value = Math.round(v);
      if (value) factors.push({ label, value });
    };
    const t = state.teams[teamId];
    const r = strengthFraction(state, teamId);
    add(r <= 0.25 ? "\u041E\u0434\u0438\u043D \u0438\u0437 \u0441\u0438\u043B\u044C\u043D\u0435\u0439\u0448\u0438\u0445 \u0441\u043E\u0441\u0442\u0430\u0432\u043E\u0432 \u043B\u0438\u0433\u0438" : r >= 0.75 ? "\u0421\u043B\u0430\u0431\u044B\u0439 \u0441\u043E\u0441\u0442\u0430\u0432" : "\u0421\u043E\u0441\u0442\u0430\u0432 \u0441\u0435\u0440\u0435\u0434\u0438\u043D\u044B \u0442\u0430\u0431\u043B\u0438\u0446\u044B", (0.5 - r) * 24);
    const { place, gp } = confPlace2(state, teamId);
    if (gp >= 10 && (place <= 4 || place >= 10)) add(`${place}-\u0435 \u043C\u0435\u0441\u0442\u043E \u0432 \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438`, place <= 4 ? 5 : -5);
    if (c.role === "head" && role === "assistant") add("\u041F\u0440\u0435\u0434\u043B\u0430\u0433\u0430\u0435\u0442\u0435 \u0434\u043E\u043B\u0436\u043D\u043E\u0441\u0442\u044C \u043D\u0438\u0436\u0435 \u0435\u0433\u043E \u0443\u0440\u043E\u0432\u043D\u044F", -22);
    if (c.role === "assistant" && role === "head") add("\u0428\u0430\u043D\u0441 \u0441\u0442\u0430\u0442\u044C \u0433\u043B\u0430\u0432\u043D\u044B\u043C \u0442\u0440\u0435\u043D\u0435\u0440\u043E\u043C", 10);
    if (t) add(t.budget >= 15e8 ? "\u0411\u043E\u0433\u0430\u0442\u044B\u0439 \u043A\u043B\u0443\u0431" : t.budget < 3e8 ? "\u041A\u043B\u0443\u0431 \u0441 \u0444\u0438\u043D\u0430\u043D\u0441\u043E\u0432\u044B\u043C\u0438 \u043F\u0440\u043E\u0431\u043B\u0435\u043C\u0430\u043C\u0438" : "", t.budget >= 15e8 ? 4 : t.budget < 3e8 ? -6 : 0);
    add("\u041B\u0438\u0447\u043D\u044B\u0435 \u043E\u0431\u0441\u0442\u043E\u044F\u0442\u0435\u043B\u044C\u0441\u0442\u0432\u0430", (seeded(`${c.id}|${teamId}|fit`)() - 0.5) * 12);
    const talks = coachTalks(state, c);
    if (talks.boost) add("\u0418\u0442\u043E\u0433\u0438 \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u043E\u0432", talks.boost);
    const score = clamp(Math.round(50 + factors.reduce((s, f) => s + f.value, 0)), 0, 100);
    return { score, level: level(score), refuses: score < REFUSE_BELOW, priority: "winning", factors: factors.filter((f) => f.label) };
  }
  var roundMoney = (v) => Math.max(5e5, Math.round(v / 1e5) * 1e5);
  function coachAsk(state, c, role, years, teamId = state.userTeamId) {
    let v = c.salary * (c.role === "assistant" && role === "head" ? 1.25 : 1) * (1 - 0.04 * (clamp(years, 1, COACH_MAX_YEARS) - 1));
    v *= interestDemandMult(coachInterest(state, c, teamId, role).score);
    return roundMoney(v);
  }
  function coachFloor(state, c, role, years, teamId = state.userTeamId) {
    return Math.round(coachAsk(state, c, role, years, teamId) * (0.86 + 0.1 * seeded(`${c.id}|${talksKey(state)}`)()));
  }
  function coachPitchAvailable(state, c, pitch, teamId) {
    if (coachTalks(state, c).pitched?.includes(pitch)) return "\u0423\u0436\u0435 \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u043E\u0432\u0430\u043D\u043E \u0432 \u044D\u0442\u0438\u0445 \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u0430\u0445";
    if (pitch === "staff" && (state.teams[teamId]?.budget ?? 0) < (COACH_PITCHES.staff.cost ?? 0)) return "\u041D\u0435\u0434\u043E\u0441\u0442\u0430\u0442\u043E\u0447\u043D\u043E \u0441\u0440\u0435\u0434\u0441\u0442\u0432";
    return null;
  }
  function pitchCoach(state, c, teamId, pitch, years) {
    const why = coachPitchAvailable(state, c, pitch, teamId);
    if (why) return { ok: false, delta: 0, text: why };
    const talks = openCoachTalks(state, c);
    let delta = 0, text = "";
    if (pitch === "ambition") {
      const r = strengthFraction(state, teamId);
      delta = r <= 0.33 ? 8 : r <= 0.66 ? 3 : -4;
      text = delta > 0 ? `${c.name} \u0432\u0438\u0434\u0438\u0442, \u0447\u0442\u043E \u0441 \u044D\u0442\u0438\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u043E\u043C \u043C\u043E\u0436\u043D\u043E \u043F\u043E\u0431\u0435\u0436\u0434\u0430\u0442\u044C.` : `${c.name} \u043D\u0435 \u0432\u0435\u0440\u0438\u0442 \u0432 \u0430\u043C\u0431\u0438\u0446\u0438\u0438 \u043F\u0440\u0438 \u0442\u0430\u043A\u043E\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u0435.`;
    } else if (pitch === "authority") {
      delta = 7;
      text = `${c.name} \u0446\u0435\u043D\u0438\u0442 \u043F\u043E\u043B\u043D\u044B\u0439 \u043A\u043E\u043D\u0442\u0440\u043E\u043B\u044C \u043D\u0430\u0434 \u0441\u043E\u0441\u0442\u0430\u0432\u043E\u043C. \u041A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044F \u043F\u0440\u0438 \u0443\u0432\u043E\u043B\u044C\u043D\u0435\u043D\u0438\u0438 \u0432\u044B\u0440\u0430\u0441\u0442\u0435\u0442 \u0432 1,5 \u0440\u0430\u0437\u0430.`;
    } else if (pitch === "project") {
      delta = years >= 2 ? 6 : -2;
      text = years >= 2 ? `${c.name} \u0433\u043E\u0442\u043E\u0432 \u0441\u0442\u0440\u043E\u0438\u0442\u044C \u043A\u043E\u043C\u0430\u043D\u0434\u0443 \u043D\u0430 \u0433\u043E\u0434\u044B.` : "\u0414\u043E\u043B\u0433\u043E\u0441\u0440\u043E\u0447\u043D\u044B\u0439 \u043F\u0440\u043E\u0435\u043A\u0442 \u0441 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u043E\u043C \u043D\u0430 \u0433\u043E\u0434 \u0437\u0432\u0443\u0447\u0438\u0442 \u043D\u0435\u0443\u0431\u0435\u0434\u0438\u0442\u0435\u043B\u044C\u043D\u043E.";
    } else {
      state.teams[teamId].budget -= COACH_PITCHES.staff.cost ?? 0;
      delta = 5;
      text = `${c.name} \u043F\u043E\u043B\u0443\u0447\u0438\u0442 \u0441\u0432\u043E\u0438\u0445 \u0441\u043F\u0435\u0446\u0438\u0430\u043B\u0438\u0441\u0442\u043E\u0432 \u0432 \u0448\u0442\u0430\u0431.`;
    }
    talks.boost = (talks.boost ?? 0) + delta;
    talks.pitched = [...talks.pitched ?? [], pitch];
    talks.notes = [...talks.notes ?? [], text];
    return { ok: true, delta, text };
  }
  function evaluateCoachOffer(state, c, role, terms, teamId = state.userTeamId) {
    const cur = coachTalks(state, c);
    if (cur.left <= 0) return { accept: false, left: 0, tone: "closed", text: `${c.name} \u043F\u0440\u0435\u0440\u0432\u0430\u043B \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B. \u0412\u0435\u0440\u043D\u0443\u0442\u044C\u0441\u044F \u043A \u043D\u0438\u043C \u043C\u043E\u0436\u043D\u043E ${state.phase === "offseason" ? "\u0432 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u043C \u0441\u0435\u0437\u043E\u043D\u0435" : "\u0432 \u043C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u044C\u0435"}.` };
    const interest = coachInterest(state, c, teamId, role);
    if (interest.refuses) return { accept: false, left: cur.left, tone: "refuse", text: `${c.name} \u043D\u0435 \u0440\u0430\u0441\u0441\u043C\u0430\u0442\u0440\u0438\u0432\u0430\u0435\u0442 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435: ${interest.factors.filter((f) => f.value < 0).map((f) => f.label.toLowerCase()).join(", ") || "\u043D\u0435\u0442 \u0438\u043D\u0442\u0435\u0440\u0435\u0441\u0430 \u043A \u043A\u043B\u0443\u0431\u0443"}.` };
    if (terms.years < 1 || terms.years > COACH_MAX_YEARS) return { accept: false, left: cur.left, tone: "low", text: `\u0421\u0440\u043E\u043A \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u0430 \u0442\u0440\u0435\u043D\u0435\u0440\u0430 \u2014 \u043E\u0442 1 \u0434\u043E ${COACH_MAX_YEARS} \u043B\u0435\u0442.` };
    const err = extrasError(terms.salary, terms);
    if (err) return { accept: false, left: cur.left, tone: "low", text: err };
    const extra = extrasValue(state, null, teamId, terms.years, terms, "winning");
    const floor = coachFloor(state, c, role, terms.years, teamId);
    const value = terms.salary + extra.signing + extra.bonuses;
    if (value >= floor) return { accept: true, left: cur.left, tone: "ok", text: `${c.name} \u0441\u043E\u0433\u043B\u0430\u0441\u0435\u043D.` };
    const ratio = value / floor;
    const talks = openCoachTalks(state, c);
    talks.left = Math.max(0, talks.left - (ratio < 0.8 ? 2 : 1));
    if (ratio < 0.8) talks.boost = (talks.boost ?? 0) - 4;
    const counter = talks.left > 0 ? roundUp(floor - extra.signing - extra.bonuses) : void 0;
    const tail = talks.left > 0 ? ` \u041E\u0441\u0442\u0430\u043B\u043E\u0441\u044C \u043F\u043E\u043F\u044B\u0442\u043E\u043A: ${talks.left}.` : " \u0422\u0440\u0435\u043D\u0435\u0440 \u043F\u0440\u0435\u0440\u0432\u0430\u043B \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B.";
    if (ratio < 0.8) return { accept: false, left: talks.left, tone: "insult", text: `${c.name} \u0441\u0447\u0438\u0442\u0430\u0435\u0442 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u043D\u0435\u0441\u0435\u0440\u044C\u0451\u0437\u043D\u044B\u043C.${tail}`, counter };
    return { accept: false, left: talks.left, tone: ratio >= 0.95 ? "close" : "low", text: `${c.name} \u043E\u0442\u043A\u0430\u0437\u0430\u043B${ratio >= 0.95 ? ", \u043D\u043E \u0441\u0442\u043E\u0440\u043E\u043D\u044B \u0431\u043B\u0438\u0437\u043A\u0438" : ""}.${counter ? ` \u0412\u0441\u0442\u0440\u0435\u0447\u043D\u043E\u0435 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435: ${formatMoney(counter)} \u0437\u0430 \u0441\u0435\u0437\u043E\u043D.` : ""}${tail}`, counter };
  }
  var roundUp = (v) => Math.max(5e5, Math.ceil(v / 1e5) * 1e5);
  function coachSeverance(c) {
    if (!c) return 0;
    const years = Math.max(1, c.contract?.years ?? 1);
    return Math.round(c.salary * 0.5 * years * (c.contract?.guarantee ? 1.5 : 1));
  }
  function coachContractFrom(terms, guarantee) {
    return { years: terms.years, ...terms.bonuses.length ? { bonuses: terms.bonuses } : {}, ...terms.signingBonus > 0 ? { signingBonus: terms.signingBonus } : {}, ...guarantee ? { guarantee: true } : {} };
  }
  function checkPromises(state) {
    const t = state.teams[state.userTeamId];
    const out = [];
    if (!t) return out;
    const L = t.lineup;
    const top = new Set([...L.F[0] ?? [], ...L.F[1] ?? [], ...L.D[0] ?? [], ...L.D[1] ?? [], L.starterG].filter((x) => !!x));
    for (const id of t.players) {
      const p = state.players[id];
      if (!p?.promise) continue;
      if (p.promise.season > state.seasonNumber) continue;
      if (p.promise.season === state.seasonNumber) {
        if (top.has(id)) {
          p.morale = clamp(p.morale + 5, 30, 99);
          out.push(`${p.name}: \u043E\u0431\u0435\u0449\u0430\u043D\u0438\u0435 \u0432\u0435\u0434\u0443\u0449\u0435\u0439 \u0440\u043E\u043B\u0438 \u0432\u044B\u043F\u043E\u043B\u043D\u0435\u043D\u043E (+5 \u043A \u043C\u043E\u0440\u0430\u043B\u0438)`);
        } else {
          p.morale = clamp(p.morale - 15, 30, 99);
          out.push(`${p.name} \u043D\u0435\u0434\u043E\u0432\u043E\u043B\u0435\u043D: \u0435\u043C\u0443 \u043E\u0431\u0435\u0449\u0430\u043B\u0438 \u043C\u0435\u0441\u0442\u043E \u0432 \u0432\u0435\u0434\u0443\u0449\u0438\u0445 \u0437\u0432\u0435\u043D\u044C\u044F\u0445 (\u221215 \u043A \u043C\u043E\u0440\u0430\u043B\u0438)`);
        }
      }
      delete p.promise;
    }
    return out;
  }

  // src/game/coaching.ts
  var TEAM_FOCUS = {
    balanced: { label: "\u0411\u0430\u043B\u0430\u043D\u0441", description: "\u0411\u0435\u0437 \u043F\u0440\u043E\u0444\u0438\u043B\u044C\u043D\u043E\u0433\u043E \u0431\u043E\u043D\u0443\u0441\u0430. \u041D\u0430\u0433\u0440\u0443\u0437\u043A\u0430 \u22124/\u0434\u0435\u043D\u044C.", attack: 0, defense: 0, special: 0, recovery: 4 },
    attack: { label: "\u0410\u0442\u0430\u043A\u0430", description: "\u041F\u043E\u0441\u043B\u0435 3 \u0434\u043D\u0435\u0439: +3 \u0430\u0442\u0430\u043A\u0430, \u22121 \u043E\u0431\u043E\u0440\u043E\u043D\u0430. \u041D\u0430\u0433\u0440\u0443\u0437\u043A\u0430 \u22121/\u0434\u0435\u043D\u044C.", attack: 3, defense: -1, special: 0, recovery: 1 },
    defense: { label: "\u041E\u0431\u043E\u0440\u043E\u043D\u0430", description: "\u041F\u043E\u0441\u043B\u0435 3 \u0434\u043D\u0435\u0439: +3 \u043E\u0431\u043E\u0440\u043E\u043D\u0430, \u22121 \u0430\u0442\u0430\u043A\u0430. \u041D\u0430\u0433\u0440\u0443\u0437\u043A\u0430 \u22122/\u0434\u0435\u043D\u044C.", attack: -1, defense: 3, special: 0, recovery: 2 },
    special: { label: "\u0421\u043F\u0435\u0446\u0431\u0440\u0438\u0433\u0430\u0434\u044B", description: "\u041F\u043E\u0441\u043B\u0435 3 \u0434\u043D\u0435\u0439: +7% \u043A \u043A\u0430\u0447\u0435\u0441\u0442\u0432\u0443 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0430 \u0438 \u0437\u0430\u0449\u0438\u0442\u0435 \u043C\u0435\u043D\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0430; \u22121 \u0430\u0442\u0430\u043A\u0430. \u041D\u0430\u0433\u0440\u0443\u0437\u043A\u0430 \u22122/\u0434\u0435\u043D\u044C.", attack: -1, defense: 0, special: 0.07, recovery: 2 },
    chemistry: { label: "\u0421\u044B\u0433\u0440\u0430\u043D\u043D\u043E\u0441\u0442\u044C", description: "\u0422\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0430 \u0442\u0435\u043A\u0443\u0449\u0438\u0445 \u0442\u0440\u043E\u0435\u043A \u0438 \u043F\u0430\u0440: +1 \u0441\u043E\u0432\u043C\u0435\u0441\u0442\u043D\u0430\u044F \u0441\u0435\u0441\u0441\u0438\u044F/\u0434\u0435\u043D\u044C (\u0434\u043E 12). \u041D\u0430\u0433\u0440\u0443\u0437\u043A\u0430 \u043D\u0435 \u0441\u043D\u0438\u0436\u0430\u0435\u0442\u0441\u044F; \u043F\u0440\u043E\u0444\u0438\u043B\u044C\u043D\u043E\u0433\u043E \u0431\u043E\u043D\u0443\u0441\u0430 \u043D\u0435\u0442.", attack: 0, defense: 0, special: 0, recovery: 0 },
    skills: { label: "\u041D\u0430\u0432\u044B\u043A\u0438 U23", description: "+1,5 XP \u0437\u0434\u043E\u0440\u043E\u0432\u044B\u043C \u0438\u0433\u0440\u043E\u043A\u0430\u043C U23 \u0437\u0430 \u0434\u0435\u043D\u044C \u043A \u0438\u043D\u0434\u0438\u0432\u0438\u0434\u0443\u0430\u043B\u044C\u043D\u043E\u0439 \u043F\u0440\u043E\u0433\u0440\u0430\u043C\u043C\u0435. \u041D\u0430\u0432\u044B\u043A\u0438 \u0440\u0430\u0441\u0442\u0443\u0442 \u043D\u0430 \u043D\u0435\u0434\u0435\u043B\u044C\u043D\u043E\u043C \u0448\u0430\u0433\u0435; \u043D\u0430\u0433\u0440\u0443\u0437\u043A\u0430 \u043D\u0435 \u0441\u043D\u0438\u0436\u0430\u0435\u0442\u0441\u044F.", attack: 0, defense: 0, special: 0, recovery: 0 },
    recovery: { label: "\u0412\u043E\u0441\u0441\u0442\u0430\u043D\u043E\u0432\u043B\u0435\u043D\u0438\u0435", description: "\u041D\u0430\u0433\u0440\u0443\u0437\u043A\u0430 \u22129/\u0434\u0435\u043D\u044C, \u0434\u043E\u043F\u043E\u043B\u043D\u0438\u0442\u0435\u043B\u044C\u043D\u044B\u0439 \u043E\u0442\u0434\u044B\u0445 \u0432\u0440\u0430\u0442\u0430\u0440\u044F\u043C. \u041F\u043E\u0441\u043B\u0435 3 \u0434\u043D\u0435\u0439: \u22122 \u0430\u0442\u0430\u043A\u0430, \u22121 \u043E\u0431\u043E\u0440\u043E\u043D\u0430.", attack: -2, defense: -1, special: 0, recovery: 9 }
  };
  var INTERVENTIONS = {
    support: { label: "\u041F\u043E\u0434\u0434\u0435\u0440\u0436\u0430\u0442\u044C \u043A\u043E\u043C\u0430\u043D\u0434\u0443", description: "+5 \u043C\u043E\u0440\u0430\u043B\u044C, +4 \u0434\u043E\u0432\u0435\u0440\u0438\u0435. \u041E\u0431\u0449\u0438\u0439 \u043F\u0435\u0440\u0435\u0440\u044B\u0432 \u043C\u0435\u0436\u0434\u0443 \u0441\u043E\u0431\u0440\u0430\u043D\u0438\u044F\u043C\u0438 \u2014 14 \u0434\u043D\u0435\u0439.", cost: 0 },
    demand: { label: "\u0416\u0451\u0441\u0442\u043A\u0438\u0439 \u0432\u0438\u0434\u0435\u043E\u0440\u0430\u0437\u0431\u043E\u0440", description: "7 \u0434\u043D\u0435\u0439: +2 \u043E\u0431\u043E\u0440\u043E\u043D\u0430. \u22124 \u043C\u043E\u0440\u0430\u043B\u044C, \u22123 \u0434\u043E\u0432\u0435\u0440\u0438\u0435; \u043F\u0440\u0438 \u0434\u043E\u0432\u0435\u0440\u0438\u0438 <45 \u043A\u043E\u043C\u0430\u043D\u0434\u0430 \u043D\u0435 \u043F\u0440\u0438\u043C\u0435\u0442 \u0440\u0430\u0437\u0431\u043E\u0440.", cost: 0 },
    bonding: { label: "\u041A\u043E\u043C\u0430\u043D\u0434\u043D\u043E\u0435 \u043C\u0435\u0440\u043E\u043F\u0440\u0438\u044F\u0442\u0438\u0435", description: "+6 \u0441\u043F\u043B\u043E\u0447\u0451\u043D\u043D\u043E\u0441\u0442\u044C, +3 \u043C\u043E\u0440\u0430\u043B\u044C, \u22124 \u043D\u0430\u0433\u0440\u0443\u0437\u043A\u0430. \u041F\u0435\u0440\u0435\u0440\u044B\u0432 \u2014 14 \u0434\u043D\u0435\u0439.", cost: 3e6 }
  };
  function finite(v, fallback, lo, hi) {
    return typeof v === "number" && Number.isFinite(v) ? clamp(v, lo, hi) : fallback;
  }
  var PROFILE_ALIASES = {
    motivation: "motivator",
    "\u043C\u043E\u0442\u0438\u0432\u0430\u0442\u043E\u0440": "motivator",
    mentor: "development",
    "\u043D\u0430\u0441\u0442\u0430\u0432\u043D\u0438\u043A": "development",
    "\u0440\u0430\u0437\u0432\u0438\u0442\u0438\u0435": "development",
    offense: "attack",
    offensive: "attack",
    "\u0430\u0442\u0430\u043A\u0443\u044E\u0449\u0438\u0439": "attack",
    defensive: "defense",
    "\u043E\u0431\u043E\u0440\u043E\u043D\u0438\u0442\u0435\u043B\u044C\u043D\u044B\u0439": "defense",
    system: "balanced",
    "\u0441\u0438\u0441\u0442\u0435\u043C\u043D\u044B\u0439": "balanced"
  };
  function coachProfile(v, fallback) {
    if (typeof v !== "string") return fallback;
    if (Object.prototype.hasOwnProperty.call(COACH_PROFILES, v)) return v;
    return PROFILE_ALIASES[v.trim().toLowerCase()] ?? fallback;
  }
  function normalizeCoach(raw, fallback) {
    if (!raw || typeof raw !== "object") return { ...fallback };
    const r = raw;
    const profile = coachProfile(r.profile, fallback.profile);
    const c = { ...fallback, ...COACH_PROFILES[profile], profile };
    delete c.source;
    delete c.snapshot;
    delete c.acting;
    delete c.actingFromAssistant;
    delete c.label;
    c.id = typeof r.id === "string" && r.id.trim() ? r.id.trim().slice(0, 120) : fallback.id;
    c.name = typeof r.name === "string" && r.name.trim() ? r.name.trim().slice(0, 100) : fallback.name;
    for (const k2 of ["attack", "defense", "special", "development", "motivation"]) c[k2] = finite(r[k2], c[k2], 40, 95);
    c.salary = finite(r.salary, fallback.salary, 0, 1e8);
    c.fictional = typeof r.fictional === "boolean" ? r.fictional : !r.source;
    if (typeof r.source === "string" && /^https:\/\//.test(r.source)) c.source = r.source.slice(0, 800);
    if (typeof r.snapshot === "string") c.snapshot = r.snapshot.slice(0, 40);
    if (typeof r.label === "string" && r.label.trim()) c.label = r.label.trim().slice(0, 30);
    delete c.face;
    const face = r.face;
    if (typeof face === "string" && /^(https?:\/\/|data:image\/|\.{0,2}\/)/i.test(face.trim()) && face.length < 2e3) c.face = face.trim();
    delete c.contract;
    const k = r.contract;
    if (k && typeof k === "object" && typeof k.years === "number" && Number.isFinite(k.years)) {
      c.contract = { years: clamp(Math.round(k.years), 0, 5) };
      const bonuses = sanitizeBonuses(k.bonuses);
      if (bonuses.length) c.contract.bonuses = bonuses;
      if (typeof k.signingBonus === "number" && k.signingBonus > 0) c.contract.signingBonus = Math.min(k.signingBonus, 1e9);
      if (k.guarantee === true) c.contract.guarantee = true;
    }
    if (typeof r.acting === "boolean") c.acting = r.acting && c.role === "head";
    if (typeof r.actingFromAssistant === "boolean") c.actingFromAssistant = r.actingFromAssistant && !!c.acting;
    return c;
  }
  function ensureTeamManagement(t) {
    const palette = getOfficialClubPalette(t);
    const key = Object.keys(OFFICIAL_KHL_PALETTES).find((id) => OFFICIAL_KHL_PALETTES[id] === palette) ?? t.id;
    const defaults = defaultStaff(key);
    const saved = Array.isArray(t.coaches) ? t.coaches : [];
    t.coaches = defaults.flatMap((fallback) => {
      const raw = saved.find((c) => c?.role === fallback.role);
      return !raw && t.management?.staffVersion === 2 ? [] : [normalizeCoach(raw, fallback)];
    });
    const r = t.management;
    t.management = {
      staffVersion: 2,
      focus: typeof r?.focus === "string" && Object.prototype.hasOwnProperty.call(TEAM_FOCUS, r.focus) ? r.focus : "balanced",
      focusDays: finite(r?.focusDays, 0, 0, 30),
      load: finite(r?.load, 20, 0, 100),
      cohesion: finite(r?.cohesion, 65, 0, 100),
      trust: finite(r?.trust, 65, 0, 100),
      familiarity: finite(r?.familiarity, 100, 0, 100),
      meetingCooldown: finite(r?.meetingCooldown, 0, 0, 14),
      staffCooldown: { head: finite(r?.staffCooldown?.head, 0, 0, 30), assistant: finite(r?.staffCooldown?.assistant, 0, 0, 30) },
      disciplineDays: finite(r?.disciplineDays, 0, 0, 7),
      lastAction: typeof r?.lastAction === "string" ? r.lastAction.slice(0, 300) : void 0
    };
    return t.management;
  }
  function coachingEffects(t, players) {
    const m = t.management;
    if (!m || !t.coaches?.length) return { attack: 0, defense: 0, special: 0, development: 1, goalie: 0 };
    const skill = (key) => {
      const h = t.coaches.find((c) => c.role === "head")?.[key] ?? 65;
      const a = t.coaches.find((c) => c.role === "assistant")?.[key] ?? 65;
      return h * 0.65 + a * 0.35;
    };
    const roster = t.players.map((id) => players[id]).filter((p) => p && !p.inVhl);
    const morale = roster.length ? mean(roster.map((p) => p.morale)) : 65;
    const mental = (morale - 65) * 0.055 + (m.cohesion - 65) * 0.025 + (m.trust - 65) * 0.025;
    const overload = Math.max(0, m.load - 50) * 0.07;
    const adaptation = (100 - m.familiarity) * 0.035;
    const focus = TEAM_FOCUS[m.focus];
    const prepared = Math.min(1, m.focusDays / 3);
    return {
      attack: clamp((skill("attack") - 65) * 0.09 + mental - overload - adaptation + focus.attack * prepared, -8, 8),
      defense: clamp((skill("defense") - 65) * 0.09 + mental - overload - adaptation + focus.defense * prepared + (m.disciplineDays > 0 ? 2 : 0), -8, 8),
      special: clamp((skill("special") - 65) * 2e-3 + focus.special * prepared, -0.08, 0.13),
      development: clamp(1 + (skill("development") - 65) * 6e-3, 0.85, 1.18),
      goalie: clamp((skill("defense") - 65) * 0.025 - overload * 0.3, -1.5, 1)
    };
  }
  function recentTeamForm(s, tid) {
    const games = s.schedule.flat().filter((g) => g.played && g.result && (g.home === tid || g.away === tid)).sort((a, b) => a.day - b.day || a.id - b.id).slice(-8);
    let wins = 0, gf = 0, ga = 0;
    for (const g of games) {
      const r = g.result;
      const home = g.home === tid;
      const scored = home ? r.homeScore : r.awayScore;
      const allowed = home ? r.awayScore : r.homeScore;
      gf += scored;
      ga += allowed;
      if (scored > allowed) wins++;
    }
    return { played: games.length, wins, losses: games.length - wins, gf, ga, crisis: games.length >= 5 && wins <= 1 };
  }
  function outgoingSeverance(t, role) {
    const outgoing = t.coaches?.find((c) => c.role === role);
    return outgoing?.actingFromAssistant ? 0 : coachSeverance(outgoing);
  }
  function coachHireCost(t, candidate, role = candidate.role, signingBonus = candidate.salary * 0.25) {
    return Math.round(outgoingSeverance(t, role) + signingBonus);
  }
  function hireCoach(s, candidateId, chosenRole, terms) {
    const t = s.teams[s.userTeamId];
    const m = ensureTeamManagement(t);
    const candidate = s.coachMarket?.find((c) => c.id === candidateId);
    if (!candidate) return "\u042D\u0442\u043E\u0442 \u0442\u0440\u0435\u043D\u0435\u0440 \u0443\u0436\u0435 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D.";
    const role = chosenRole ?? candidate.role;
    if (role !== "head" && role !== "assistant") return "\u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u0434\u043E\u043B\u0436\u043D\u043E\u0441\u0442\u044C.";
    const old = t.coaches.find((c) => c.role === role);
    if (old && !old.acting && m.staffCooldown[role] > 0) return `\u0421\u043B\u0435\u0434\u0443\u044E\u0449\u0430\u044F \u0441\u043C\u0435\u043D\u0430 \u043D\u0430 \u044D\u0442\u043E\u0439 \u0434\u043E\u043B\u0436\u043D\u043E\u0441\u0442\u0438 \u0447\u0435\u0440\u0435\u0437 ${Math.ceil(m.staffCooldown[role])} \u0434\u043D.`;
    const cost = coachHireCost(t, candidate, role, terms ? terms.contract.signingBonus ?? 0 : void 0);
    if (t.budget < cost) return "\u041D\u0435\u0434\u043E\u0441\u0442\u0430\u0442\u043E\u0447\u043D\u043E \u0441\u0440\u0435\u0434\u0441\u0442\u0432 \u043D\u0430 \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044E \u0438 \u043F\u043E\u0434\u043F\u0438\u0441\u043D\u043E\u0439 \u0431\u043E\u043D\u0443\u0441.";
    if (Object.values(s.teams).some((team) => team.coaches?.some((c) => c.id === candidateId || c.name === candidate.name))) return "\u0423 \u0442\u0440\u0435\u043D\u0435\u0440\u0430 \u0443\u0436\u0435 \u0435\u0441\u0442\u044C \u043A\u043B\u0443\u0431.";
    s.coachMarket = s.coachMarket.filter((c) => c.id !== candidateId);
    t.coaches = t.coaches.filter((c) => c.role !== role);
    if (old?.actingFromAssistant) {
      if (!t.coaches.some((c) => c.role === "assistant")) t.coaches.push({ ...old, role: "assistant", acting: false, actingFromAssistant: false });
      else s.coachMarket.push({ ...old, role: "assistant", acting: false, actingFromAssistant: false });
    } else if (old) s.coachMarket.push({ ...old, acting: false, actingFromAssistant: false });
    const hired = { ...candidate, role, acting: false, actingFromAssistant: false };
    if (terms) {
      hired.salary = terms.salary;
      hired.contract = terms.contract;
    } else delete hired.contract;
    t.coaches.push(hired);
    t.coaches.sort((a, b) => Number(b.role === "head") - Number(a.role === "head"));
    t.budget -= cost;
    m.familiarity = role === "head" ? 40 : Math.min(m.familiarity, 70);
    if (role === "head") m.trust = 60;
    m.staffCooldown[role] = 30;
    m.lastAction = `${candidate.name}: ${role === "head" ? "\u0433\u043B\u0430\u0432\u043D\u044B\u0439 \u0442\u0440\u0435\u043D\u0435\u0440" : "\u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442"}. \u0428\u0442\u0430\u0431\u0443 \u043D\u0443\u0436\u043D\u043E \u0432\u0440\u0435\u043C\u044F \u043D\u0430 \u0430\u0434\u0430\u043F\u0442\u0430\u0446\u0438\u044E.`;
    return null;
  }
  function fireCoach(s, role) {
    const t = s.teams[s.userTeamId];
    const m = ensureTeamManagement(t);
    const old = t.coaches.find((c) => c.role === role);
    if (!old) return "\u0414\u043E\u043B\u0436\u043D\u043E\u0441\u0442\u044C \u0443\u0436\u0435 \u0441\u0432\u043E\u0431\u043E\u0434\u043D\u0430.";
    const assistant = t.coaches.find((c) => c.role === "assistant");
    if (role === "head" && !assistant) return "\u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u043D\u0430\u0439\u043C\u0438\u0442\u0435 \u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442\u0430 \u0438\u043B\u0438 \u043D\u0430\u0437\u043D\u0430\u0447\u044C\u0442\u0435 \u043D\u043E\u0432\u043E\u0433\u043E \u0433\u043B\u0430\u0432\u043D\u043E\u0433\u043E: \u043D\u0435\u043B\u044C\u0437\u044F \u043E\u0441\u0442\u0430\u0432\u0438\u0442\u044C \u043A\u043E\u043C\u0430\u043D\u0434\u0443 \u0431\u0435\u0437 \u0440\u0443\u043A\u043E\u0432\u043E\u0434\u0438\u0442\u0435\u043B\u044F.";
    const cost = coachSeverance(old);
    if (t.budget < cost) return "\u041D\u0435\u0434\u043E\u0441\u0442\u0430\u0442\u043E\u0447\u043D\u043E \u0441\u0440\u0435\u0434\u0441\u0442\u0432 \u043D\u0430 \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044E.";
    t.budget -= cost;
    t.coaches = t.coaches.filter((c) => c.id !== old.id && !(role === "head" && c.id === assistant.id));
    s.coachMarket ?? (s.coachMarket = []);
    const released = { ...old, acting: false, actingFromAssistant: false };
    delete released.contract;
    s.coachMarket.push(released);
    if (role === "head") {
      t.coaches.push({ ...assistant, role: "head", acting: true, actingFromAssistant: true });
      m.familiarity = Math.min(m.familiarity, 70);
      m.trust = 60;
    }
    m.staffCooldown[role] = 30;
    m.lastAction = `${old.name} \u0443\u0432\u043E\u043B\u0435\u043D.${role === "head" ? ` ${assistant.name} \u2014 \u0438. \u043E. \u0433\u043B\u0430\u0432\u043D\u043E\u0433\u043E \u0434\u043E \u043D\u0430\u0437\u043D\u0430\u0447\u0435\u043D\u0438\u044F \u043D\u043E\u0432\u043E\u0433\u043E \u0442\u0440\u0435\u043D\u0435\u0440\u0430.` : " \u0412\u0430\u043A\u0430\u043D\u0441\u0438\u044F \u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442\u0430 \u043E\u0442\u043A\u0440\u044B\u0442\u0430."}`;
    return null;
  }
  function changeTeamFocus(s, focus) {
    if (!Object.prototype.hasOwnProperty.call(TEAM_FOCUS, focus)) return "\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B\u0439 \u043F\u043B\u0430\u043D \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u043A\u0438.";
    const m = ensureTeamManagement(s.teams[s.userTeamId]);
    delete s.teams[s.userTeamId].weeklyTraining;
    if (m.focus === focus) return null;
    m.focus = focus;
    m.focusDays = 0;
    m.lastAction = `\u041D\u043E\u0432\u044B\u0439 \u043F\u043B\u0430\u043D: ${TEAM_FOCUS[focus].label}. \u041F\u043E\u043B\u043D\u044B\u0439 \u044D\u0444\u0444\u0435\u043A\u0442 \u0447\u0435\u0440\u0435\u0437 3 \u043A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u043D\u044B\u0445 \u0434\u043D\u044F.`;
    return null;
  }
  function interveneTeam(s, action) {
    if (!Object.prototype.hasOwnProperty.call(INTERVENTIONS, action)) return "\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u043E\u0435 \u0440\u0435\u0448\u0435\u043D\u0438\u0435.";
    if (s.phase === "offseason") return "\u0421\u043E\u0431\u0440\u0430\u043D\u0438\u044F \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B \u0432\u043E \u0432\u0440\u0435\u043C\u044F \u0441\u0435\u0437\u043E\u043D\u0430 \u0438 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444.";
    const t = s.teams[s.userTeamId];
    const m = ensureTeamManagement(t);
    const def = INTERVENTIONS[action];
    if (m.meetingCooldown > 0) return `\u041A\u043E\u043C\u0430\u043D\u0434\u0435 \u043D\u0443\u0436\u043D\u043E \u0432\u0440\u0435\u043C\u044F: \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u0435 \u0441\u043E\u0431\u0440\u0430\u043D\u0438\u0435 \u0447\u0435\u0440\u0435\u0437 ${Math.ceil(m.meetingCooldown)} \u0434\u043D.`;
    if (t.budget < def.cost) return "\u041D\u0435\u0434\u043E\u0441\u0442\u0430\u0442\u043E\u0447\u043D\u043E \u0441\u0440\u0435\u0434\u0441\u0442\u0432.";
    if (action === "demand" && m.trust < 45) return "\u0414\u043E\u0432\u0435\u0440\u0438\u0435 \u043D\u0438\u0436\u0435 45: \u0441\u043D\u0430\u0447\u0430\u043B\u0430 \u043F\u043E\u0434\u0434\u0435\u0440\u0436\u0438\u0442\u0435 \u043A\u043E\u043C\u0430\u043D\u0434\u0443, \u0438\u043D\u0430\u0447\u0435 \u0440\u0430\u0437\u0431\u043E\u0440 \u043D\u0435 \u0431\u0443\u0434\u0435\u0442 \u043F\u0440\u0438\u043D\u044F\u0442.";
    t.budget -= def.cost;
    m.meetingCooldown = 14;
    const morale = action === "support" ? 5 : action === "demand" ? -4 : 3;
    for (const id of t.players) {
      const p = s.players[id];
      if (p && !p.inVhl) p.morale = clamp(p.morale + morale, 30, 99);
    }
    if (action === "support") m.trust = clamp(m.trust + 4, 0, 100);
    if (action === "demand") {
      m.disciplineDays = 7;
      m.trust = clamp(m.trust - 3, 0, 100);
    }
    if (action === "bonding") {
      m.cohesion = clamp(m.cohesion + 6, 0, 100);
      m.load = Math.max(0, m.load - 4);
    }
    m.lastAction = def.label;
    return null;
  }
  function stepTeamManagement(s, calendarDays) {
    const days = Number.isFinite(calendarDays) ? Math.max(0, Math.floor(calendarDays)) : 0;
    if (!days) return;
    for (const t of Object.values(s.teams)) {
      const m = ensureTeamManagement(t);
      if (t.id !== s.userTeamId && s.day % 7 === 0) {
        const form = recentTeamForm(s, t.id);
        const next = m.load > 65 ? "recovery" : form.played >= 5 && form.gf < form.played * 2 ? "attack" : form.ga > form.played * 3 && form.played >= 5 ? "defense" : "balanced";
        if (next !== m.focus) {
          m.focus = next;
          m.focusDays = 0;
        }
      }
      const report = { sessions: days, loadBefore: m.load, loadAfter: m.load, chemistrySessions: 0, youthXp: 0 };
      const week = t.weeklyTraining;
      const scheduled = week && week.days.length === 7 && week.days.every((f) => Object.prototype.hasOwnProperty.call(TEAM_FOCUS, f)) && Number.isInteger(week.cursor) && week.cursor >= 0 && week.cursor < 7;
      if (week && !scheduled) delete t.weeklyTraining;
      for (let day = 0; day < days; day++) {
        if (scheduled) {
          const next = week.days[week.cursor];
          if (next !== m.focus) {
            m.focus = next;
            m.focusDays = 0;
          }
          week.cursor = (week.cursor + 1) % 7;
        }
        m.focusDays = Math.min(30, m.focusDays + 1);
        m.load = Math.max(0, m.load - TEAM_FOCUS[m.focus].recovery);
        if (m.focus === "chemistry") {
          practiceLineup(t, s.players);
          report.chemistrySessions++;
        }
        if (m.focus === "skills") for (const id of t.players) {
          const p = s.players[id];
          if (!p || p.age > 23 || p.injury) continue;
          p.trainingXp = Math.max(0, p.trainingXp ?? 0) + 1.5;
          report.youthXp += 1.5;
        }
        if (m.focus === "recovery") for (const id of t.players) {
          const p = s.players[id];
          if (p?.position === "G") p.fatigue = Math.max(0, (p.fatigue ?? 0) - 2);
        }
      }
      report.loadAfter = m.load;
      t.trainingReport = report;
      m.familiarity = Math.min(100, m.familiarity + 3 * days);
      m.meetingCooldown = Math.max(0, m.meetingCooldown - days);
      m.disciplineDays = Math.max(0, m.disciplineDays - days);
      for (const role of ["head", "assistant"]) m.staffCooldown[role] = Math.max(0, m.staffCooldown[role] - days);
      t.budget -= Math.round(t.coaches.reduce((sum, c) => sum + c.salary, 0) / 365 * days);
    }
  }
  function recordCoachingResult(t, won) {
    const m = ensureTeamManagement(t);
    m.load = clamp(m.load + 8, 0, 100);
    const motivation = mean(t.coaches.map((c) => c.motivation));
    m.trust = clamp(m.trust + (won ? 2 : -2 + (motivation - 65) * 0.035), 20, 95);
    m.cohesion = clamp(m.cohesion + (won ? 1 : -0.5), 30, 95);
  }

  // src/game/training.ts
  var YOUTH_MAX_AGE = 23;
  var TRAINING_PLANS = {
    balanced: {
      id: "balanced",
      label: "\u0421\u0431\u0430\u043B\u0430\u043D\u0441\u0438\u0440\u043E\u0432\u0430\u043D\u043D\u044B\u0439",
      short: "\u0411\u0430\u0437\u0430",
      forGoalie: "both",
      focus: [],
      description: "\u0420\u0430\u0432\u043D\u043E\u043C\u0435\u0440\u043D\u043E\u0435 \u0440\u0430\u0437\u0432\u0438\u0442\u0438\u0435 \u0432\u0441\u0435\u0445 \u043F\u0440\u043E\u0444\u0438\u043B\u044C\u043D\u044B\u0445 \u043D\u0430\u0432\u044B\u043A\u043E\u0432 \u0431\u0435\u0437 \u043F\u043E\u0432\u044B\u0448\u0435\u043D\u043D\u043E\u0433\u043E \u0440\u0438\u0441\u043A\u0430 \u043F\u0435\u0440\u0435\u0433\u0440\u0443\u0437\u043E\u043A.",
      speedMult: 1,
      injuryBonus: 0,
      weights: { skating: 1, shooting: 1, passing: 1, puckControl: 1, checking: 1, defense: 1, reflexes: 1, positioning: 1, reboundControl: 1, puckHandling: 1, endurance: 1 }
    },
    sniper: {
      id: "sniper",
      label: "\u0421\u043D\u0430\u0439\u043F\u0435\u0440 (\u0411\u0440\u043E\u0441\u043E\u043A)",
      short: "\u0421\u043D\u0430\u0439\u043F\u0435\u0440",
      forGoalie: false,
      focus: ["shooting", "puckControl"],
      description: "\u0410\u043A\u0446\u0435\u043D\u0442 \u043D\u0430 \u0431\u0440\u043E\u0441\u043E\u043A \u0441\u0445\u043E\u0434\u0443, \u043A\u0438\u0441\u0442\u0435\u0432\u043E\u0439 \u0438 \u0442\u0435\u0445\u043D\u0438\u043A\u0443 \u0440\u0443\u043A \u0432 \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043D\u0438\u0438 \u0430\u0442\u0430\u043A.",
      speedMult: 1.12,
      injuryBonus: 0,
      weights: { skating: 1, shooting: 2.6, passing: 0.9, puckControl: 1.8, checking: 0.5, defense: 0.5 }
    },
    playmaker: {
      id: "playmaker",
      label: "\u0414\u0438\u0441\u043F\u0435\u0442\u0447\u0435\u0440 (\u041F\u0430\u0441 \u0438 \u043A\u0430\u0442\u0430\u043D\u0438\u0435)",
      short: "\u0414\u0438\u0441\u043F\u0435\u0442\u0447\u0435\u0440",
      forGoalie: false,
      focus: ["passing", "skating", "puckControl"],
      description: "\u0420\u0430\u0437\u0432\u0438\u0442\u0438\u0435 \u043F\u0435\u0440\u0432\u043E\u0433\u043E \u043F\u0430\u0441\u0430, \u0432\u0438\u0434\u0435\u043D\u0438\u044F \u043F\u043B\u043E\u0449\u0430\u0434\u043A\u0438, \u043C\u0430\u043D\u0451\u0432\u0440\u0435\u043D\u043D\u043E\u0441\u0442\u0438 \u0438 \u043A\u043E\u043D\u0442\u0440\u043E\u043B\u044F \u0448\u0430\u0439\u0431\u044B.",
      speedMult: 1.12,
      injuryBonus: 0,
      weights: { skating: 2, shooting: 0.8, passing: 2.5, puckControl: 1.7, checking: 0.5, defense: 0.7 }
    },
    twoway: {
      id: "twoway",
      label: "\u0414\u0432\u0443\u0441\u0442\u043E\u0440\u043E\u043D\u043D\u0438\u0439 (\u041E\u0431\u043E\u0440\u043E\u043D\u0430)",
      short: "\u041E\u0431\u043E\u0440\u043E\u043D\u0430",
      forGoalie: false,
      focus: ["defense", "checking", "skating"],
      description: "\u041F\u043E\u0437\u0438\u0446\u0438\u043E\u043D\u043D\u0430\u044F \u043E\u0431\u043E\u0440\u043E\u043D\u0430, \u0441\u0438\u043B\u043E\u0432\u0430\u044F \u0431\u043E\u0440\u044C\u0431\u0430 \u0443 \u0431\u043E\u0440\u0442\u043E\u0432 \u0438 \u0438\u0433\u0440\u0430 \u0432 \u043C\u0435\u043D\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435.",
      speedMult: 1.12,
      injuryBonus: 1e-3,
      weights: { skating: 1.4, shooting: 0.6, passing: 1, puckControl: 0.8, checking: 2.1, defense: 2.5 }
    },
    intensive: {
      id: "intensive",
      label: "\u0418\u043D\u0442\u0435\u043D\u0441\u0438\u0432 (\u041F\u0440\u043E\u0440\u044B\u0432)",
      short: "\u0418\u043D\u0442\u0435\u043D\u0441\u0438\u0432",
      forGoalie: "both",
      focus: ["skating", "shooting", "passing", "reflexes", "positioning"],
      description: "+40% \u043A \u0441\u043A\u043E\u0440\u043E\u0441\u0442\u0438 \u043F\u0440\u043E\u0433\u0440\u0435\u0441\u0441\u0430 \u0438 \u0448\u0430\u043D\u0441 \u043F\u043E\u0434\u043D\u044F\u0442\u044C \u043F\u043E\u0442\u043E\u043B\u043E\u043A \u043F\u043E\u0442\u0435\u043D\u0446\u0438\u0430\u043B\u0430, \u043D\u043E \u0432\u044B\u0448\u0435 \u0440\u0438\u0441\u043A \u043C\u0438\u043A\u0440\u043E\u0442\u0440\u0430\u0432\u043C \u0438 \u043D\u0443\u0436\u043D\u0430 \u0438\u0433\u0440\u043E\u0432\u0430\u044F \u043F\u0440\u0430\u043A\u0442\u0438\u043A\u0430.",
      speedMult: 1.4,
      injuryBonus: 4e-3,
      weights: { skating: 1.5, shooting: 1.5, passing: 1.5, puckControl: 1.4, checking: 1.1, defense: 1.2, reflexes: 1.6, positioning: 1.6, reboundControl: 1.4, puckHandling: 1, endurance: 1.4 }
    },
    goalie_reflex: {
      id: "goalie_reflex",
      label: "\u0420\u0435\u0430\u043A\u0446\u0438\u044F \u0438 \u043E\u0442\u0441\u043A\u043E\u043A\u0438",
      short: "\u0420\u0435\u0444\u043B\u0435\u043A\u0441\u044B",
      forGoalie: true,
      focus: ["reflexes", "reboundControl"],
      description: "\u0412\u0440\u0430\u0442\u0430\u0440\u0441\u043A\u0430\u044F \u0448\u043A\u043E\u043B\u0430 \u0438\u0433\u0440\u044B \u043D\u0430 \u043B\u0438\u043D\u0438\u0438 \u0432\u043E\u0440\u043E\u0442, \u0441\u043F\u0430\u0441\u0435\u043D\u0438\u0439 \u0432 \u0448\u043F\u0430\u0433\u0430\u0442\u0435 \u0438 \u0433\u0430\u0448\u0435\u043D\u0438\u044F \u043E\u0442\u0441\u043A\u043E\u043A\u043E\u0432.",
      speedMult: 1.14,
      injuryBonus: 0,
      weights: { reflexes: 2.6, positioning: 1.1, reboundControl: 2.1, puckHandling: 0.6, endurance: 0.9 }
    },
    goalie_pos: {
      id: "goalie_pos",
      label: "\u041F\u043E\u0437\u0438\u0446\u0438\u044F \u0438 \u0432\u044B\u043D\u043E\u0441\u043B\u0438\u0432\u043E\u0441\u0442\u044C",
      short: "\u041F\u043E\u0437\u0438\u0446\u0438\u044F",
      forGoalie: true,
      focus: ["positioning", "endurance", "puckHandling"],
      description: "\u0427\u0442\u0435\u043D\u0438\u0435 \u0431\u0440\u043E\u0441\u043A\u043E\u0432, \u0432\u044B\u0431\u043E\u0440 \u0443\u0433\u043B\u0430 \u043E\u0431\u0441\u0442\u0440\u0435\u043B\u0430, \u0444\u0443\u043D\u043A\u0446\u0438\u043E\u043D\u0430\u043B\u044C\u043D\u0430\u044F \u0433\u043E\u0442\u043E\u0432\u043D\u043E\u0441\u0442\u044C \u0438 \u0438\u0433\u0440\u0430 \u043A\u043B\u044E\u0448\u043A\u043E\u0439.",
      speedMult: 1.14,
      injuryBonus: 0,
      weights: { reflexes: 1, positioning: 2.5, reboundControl: 1.1, puckHandling: 1.6, endurance: 2 }
    }
  };
  function isYouthPlayer(p) {
    return !!p && p.age <= YOUTH_MAX_AGE;
  }
  function getPlayerPlan(p) {
    const id = p.trainingPlan ?? "balanced";
    const def = TRAINING_PLANS[id];
    if (!def) return TRAINING_PLANS.balanced;
    if (def.forGoalie !== "both" && def.forGoalie !== isGoalie(p)) return TRAINING_PLANS.balanced;
    return def;
  }
  function recommendYouthPlan(p) {
    if (p.potential - p.overall >= 8 && p.age <= 20) return "intensive";
    if (isGoalie(p)) {
      return (p.skills.reflexes ?? 65) <= (p.skills.positioning ?? 65) ? "goalie_reflex" : "goalie_pos";
    }
    if (isDefense(p)) return "twoway";
    if (p.position === "C") return "playmaker";
    return (p.skills.shooting ?? 65) >= (p.skills.passing ?? 65) ? "sniper" : "playmaker";
  }
  function playerIceRole(L, id, inVhl = false) {
    if (inVhl) return "vhl";
    if (L.starterG === id) return "top";
    if ((L.F[0] ?? []).includes(id) || (L.F[1] ?? []).includes(id) || (L.D[0] ?? []).includes(id) || (L.D[1] ?? []).includes(id) || L.pp1.includes(id)) {
      return "top";
    }
    if ((L.F[2] ?? []).includes(id) || (L.F[3] ?? []).includes(id) || (L.D[2] ?? []).includes(id) || L.backupG === id || L.u20F === id || L.u20D === id) {
      return "depth";
    }
    return "bench";
  }
  function pickWeightedSkill(p, weights) {
    const keys = isGoalie(p) ? GOALIE_KEYS : SKATER_KEYS;
    const items = keys.map((k) => {
      const cur = p.skills[k] ?? 65;
      const room = Math.max(0.15, (95 - cur) / 30);
      return { k, w: (weights[k] ?? 1) * room };
    });
    const total = items.reduce((a, x) => a + x.w, 0);
    let r = Math.random() * total;
    for (const it of items) {
      r -= it.w;
      if (r <= 0) return it.k;
    }
    return items[0].k;
  }
  function stepYouthTrainingWeek(state, onUserBreakthrough) {
    const P = state.players;
    for (const tid of state.teamOrder) {
      const team = state.teams[tid];
      const staffDevelopment = coachingEffects(team, P).development;
      for (const pid of team.players) {
        const p = P[pid];
        if (!p || !isYouthPlayer(p) || p.injury) continue;
        const plan = getPlayerPlan(p);
        const role = playerIceRole(team.lineup, pid, !!p.inVhl);
        const gap = Math.max(1, p.potential - p.overall);
        const roleMult = role === "top" ? 1.45 : role === "depth" ? 1.15 : role === "vhl" ? 1.05 : 0.65;
        const mentorMult = hasCaptainMentorOnLine(team, P, pid) ? 1.2 : 1;
        const ageMult = p.age <= 20 ? 1.25 : p.age <= 22 ? 1.08 : 0.92;
        const moraleMult = p.morale >= 75 ? 1.1 : p.morale < 50 ? 0.82 : 1;
        if (plan.id === "intensive" && role === "bench") {
          p.morale = clamp(p.morale - 2, 30, 99);
        }
        const acadMult = academyXpMult(team.facilities?.academy ?? 1);
        const gain2 = (4.2 + gap * 1.45) * roleMult * mentorMult * ageMult * moraleMult * plan.speedMult * acadMult * staffDevelopment;
        p.trainingXp = (p.trainingXp ?? 0) + gain2;
        if (p.trainingXp >= 100) {
          p.trainingXp -= 100;
          const fromOvr = p.overall;
          const sk = p.skills;
          const k1 = pickWeightedSkill(p, plan.weights);
          const capSkill = Math.min(99, Math.max(p.potential + 3, (sk[k1] ?? 65) + 1));
          sk[k1] = clamp((sk[k1] ?? 65) + 1, 30, capSkill);
          p.seasonGrowth ?? (p.seasonGrowth = {});
          p.seasonGrowth[k1] = (p.seasonGrowth[k1] ?? 0) + 1;
          if (gap >= 4 || plan.id === "intensive") {
            const k2 = pickWeightedSkill(p, plan.weights);
            sk[k2] = clamp((sk[k2] ?? 65) + 1, 30, Math.min(99, p.potential + 4));
            p.seasonGrowth[k2] = (p.seasonGrowth[k2] ?? 0) + 1;
          }
          if (plan.id === "intensive" && role !== "bench" && p.potential < 94 && Math.random() < 0.22) {
            p.potential += 1;
          }
          p.overall = computeOverall(p);
          if (p.age <= 24) p.potential = Math.max(p.potential, p.overall);
          if (tid === state.userTeamId && p.overall > fromOvr) {
            onUserBreakthrough?.(p, fromOvr, p.overall, SKILL_LABELS[k1] ?? k1, plan.label);
          }
        }
      }
    }
  }
  function progressPlayerWithTraining(p) {
    const wasYouth = p.age <= YOUTH_MAX_AGE;
    const plan = getPlayerPlan(p);
    p.age += 1;
    let d = 0;
    if (p.age <= 23) {
      d = Math.max(0, p.potential - p.overall) * (0.25 + Math.random() * 0.35) * plan.speedMult - (Math.random() < 0.12 ? 1 : 0);
    } else if (p.age <= 25) {
      d = Math.max(0, p.potential - p.overall) * (0.15 + Math.random() * 0.3) * (wasYouth ? plan.speedMult : 1) + Math.random() * 1.5 - 0.5;
    } else if (p.age <= 29) {
      d = Math.random() * 3 - 1;
    } else if (p.age <= 32) {
      d = -(Math.random() * 2.5);
    } else {
      d = -(1 + Math.random() * 3.5);
    }
    const sk = p.skills;
    const keys = isGoalie(p) ? GOALIE_KEYS : SKATER_KEYS;
    const avgWeight = keys.reduce((s, k) => s + (plan.weights[k] ?? 1), 0) / keys.length;
    for (const k of keys) {
      const v = sk[k];
      if (v === void 0) continue;
      const wRatio = wasYouth && d > 0 ? (plan.weights[k] ?? 1) / Math.max(0.1, avgWeight) : 1;
      const delta = Math.round(d * wRatio + (Math.random() * 2 - 1));
      sk[k] = clamp(v + delta, 30, 99);
    }
    if (wasYouth && plan.id === "intensive" && p.stats.gp >= 20 && p.potential < 95 && Math.random() < 0.28) {
      p.potential += 1;
    }
    p.overall = computeOverall(p);
    if (p.age > 28) p.potential = Math.max(p.overall, p.potential - 1);
    if (p.age <= 27) p.potential = Math.max(p.potential, p.overall);
    p.trainingXp = 0;
    delete p.seasonGrowth;
    if (p.age > YOUTH_MAX_AGE) delete p.trainingPlan;
  }

  // src/game/dynasty.ts
  var U20_MAX_AGE = 20;
  function isU20Limiter(p) {
    return !!p && p.age <= U20_MAX_AGE && !isGoalie(p) && !isLegionnaire(p) && !p.inVhl;
  }
  function isU20ForwardLimiter(p) {
    return isU20Limiter(p) && isForward(p);
  }
  function isU20DefenseLimiter(p) {
    return isU20Limiter(p) && isDefense(p);
  }
  function careerTotals(p, season) {
    const live = p.history[p.history.length - 1]?.season === season ? null : p.stats;
    let gp = live?.gp ?? 0;
    let goals = live?.goals ?? 0;
    let assists = live?.assists ?? 0;
    let wins = live?.wins ?? 0;
    let shutouts = live?.shutouts ?? 0;
    let peakOvr = p.overall;
    for (const h of p.history) {
      gp += h.gp;
      goals += h.goals;
      assists += h.assists;
      wins += h.wins;
      shutouts += h.shutouts;
      if (h.overall > peakOvr) peakOvr = h.overall;
    }
    return { gp, goals, assists, wins, shutouts, peakOvr };
  }
  function shouldVeteranRetire(p) {
    if (p.age < 35) return false;
    if (p.age >= 42) return true;
    let chance = p.age === 35 ? 0.11 : p.age === 36 ? 0.22 : p.age === 37 ? 0.36 : p.age === 38 ? 0.52 : p.age === 39 ? 0.68 : p.age === 40 ? 0.82 : 0.92;
    if (p.overall >= 82 && p.age <= 37) chance *= 0.4;
    else if (p.overall <= 67) chance += 0.2;
    if (!p.teamId) chance += 0.22;
    return Math.random() < clamp(chance, 0.03, 0.98);
  }
  function buildHallOfFameEntry(state, p, forceJersey = false) {
    const tot = careerTotals(p, state.league.season);
    const lastTeamId = p.teamId ?? ([...p.history].reverse().find((h) => h.teamId)?.teamId ?? null);
    const teamName = lastTeamId && state.teams[lastTeamId] ? state.teams[lastTeamId].name : LG();
    const jerseyRetired = forceJersey || tot.peakOvr >= 82 || lastTeamId === state.userTeamId && tot.peakOvr >= 78 || tot.goals + tot.assists >= 120 || tot.wins >= 60;
    return {
      id: p.id,
      name: p.name,
      position: p.position,
      number: p.number,
      teamId: lastTeamId,
      teamName,
      retiredSeason: state.league.season,
      age: p.age,
      peakOverall: tot.peakOvr,
      gp: tot.gp,
      goals: tot.goals,
      assists: tot.assists,
      wins: tot.wins,
      shutouts: tot.shutouts,
      jerseyRetired
    };
  }
  function processVeteranRetirements(state, onNews) {
    state.hallOfFame ?? (state.hallOfFame = []);
    const retiredThisYear = [];
    const P = state.players;
    for (const id of Object.keys(P)) {
      const p = P[id];
      if (!p) continue;
      if (!p.teamId && p.age >= 33 && p.overall <= 66 && Math.random() < 0.65) {
        state.freeAgents = state.freeAgents.filter((x) => x !== id);
        delete P[id];
        continue;
      }
      if (!shouldVeteranRetire(p)) continue;
      const tot = careerTotals(p, state.league.season);
      const isUserPlayer = p.teamId === state.userTeamId;
      const notable = isUserPlayer || tot.peakOvr >= 77 || tot.gp >= 90 || tot.goals + tot.assists >= 65 || tot.wins >= 35;
      const entry = buildHallOfFameEntry(state, p);
      if (notable) {
        state.hallOfFame.unshift(entry);
        retiredThisYear.push(entry);
        if (isUserPlayer || tot.peakOvr >= 81) {
          const banner = entry.jerseyRetired ? ` \u0421\u0432\u0438\u0442\u0435\u0440 \u2116${p.number} \u043F\u043E\u0434\u043D\u044F\u0442 \u043F\u043E\u0434 \u0441\u0432\u043E\u0434\u044B \u0430\u0440\u0435\u043D\u044B!` : "";
          onNews(
            `\u0417\u0430\u0432\u0435\u0440\u0448\u0435\u043D\u0438\u0435 \u043A\u0430\u0440\u044C\u0435\u0440\u044B: ${p.name} (${p.age} \u043B., \xAB${entry.teamName}\xBB) \u043F\u043E\u0432\u0435\u0441\u0438\u043B \u043A\u043E\u043D\u044C\u043A\u0438 \u043D\u0430 \u0433\u0432\u043E\u0437\u0434\u044C.${banner}`,
            isUserPlayer ? state.userTeamId : entry.teamId ?? void 0
          );
        }
      }
      if (p.teamId && state.teams[p.teamId]) {
        const t = state.teams[p.teamId];
        t.players = t.players.filter((x) => x !== id);
        if (t.captainId === id) t.captainId = null;
        if (t.assistantIds) t.assistantIds = t.assistantIds.filter((x) => x !== id);
      }
      state.freeAgents = state.freeAgents.filter((x) => x !== id);
      delete P[id];
    }
    if (state.hallOfFame.length > 80) state.hallOfFame.length = 80;
    return retiredThisYear;
  }
  var INT_NAMES = Object.entries(INTL);
  function randInt(lo, hi) {
    return lo + Math.floor(Math.random() * (hi - lo + 1));
  }
  function pickArr(arr) {
    return arr[Math.floor(Math.random() * arr.length)];
  }
  function makeYouthSkills(pos, baseOvr, archetypeRoll) {
    const j = () => randInt(-4, 4);
    if (pos === "G") {
      return {
        reflexes: clamp(baseOvr + j() + (archetypeRoll < 0.5 ? 3 : 0), 48, 88),
        positioning: clamp(baseOvr + j() + (archetypeRoll >= 0.5 ? 3 : 0), 48, 88),
        reboundControl: clamp(baseOvr + j(), 48, 86),
        puckHandling: clamp(baseOvr - 5 + j(), 42, 82),
        endurance: clamp(baseOvr - 2 + j(), 48, 85)
      };
    }
    if (pos === "D") {
      const offD = archetypeRoll < 0.38;
      return {
        skating: clamp(baseOvr + j() + (offD ? 4 : 0), 50, 88),
        shooting: clamp(baseOvr - 5 + j() + (offD ? 5 : -3), 45, 85),
        passing: clamp(baseOvr + j() + (offD ? 4 : -2), 48, 88),
        puckControl: clamp(baseOvr + j() + (offD ? 4 : -3), 48, 88),
        checking: clamp(baseOvr + j() + (offD ? -2 : 5), 48, 88),
        defense: clamp(baseOvr + 2 + j() + (offD ? -2 : 5), 50, 90)
      };
    }
    const sniper = archetypeRoll < 0.34;
    const playmaker = !sniper && archetypeRoll < 0.68;
    return {
      skating: clamp(baseOvr + 2 + j(), 52, 90),
      shooting: clamp(baseOvr + j() + (sniper ? 6 : playmaker ? -2 : 0), 48, 90),
      passing: clamp(baseOvr + j() + (playmaker ? 6 : sniper ? -1 : 1), 48, 90),
      puckControl: clamp(baseOvr + j() + (sniper || playmaker ? 4 : 0), 48, 90),
      checking: clamp(baseOvr - 3 + j() + (!sniper && !playmaker ? 5 : 0), 44, 86),
      defense: clamp(baseOvr - 3 + j() + (!sniper && !playmaker ? 6 : -2), 44, 86)
    };
  }
  function rookieSalary(ovr, pot) {
    const raw = ovr >= 70 ? 12e6 : ovr >= 66 ? 75e5 : pot >= 85 ? 6e6 : 35e5;
    return Math.round(raw / 5e5) * 5e5;
  }
  function createJuniorDraft(state, orderWorstFirst) {
    const count = Math.max(48, orderWorstFirst.length * 2 + 8);
    const usedNames = new Set(Object.values(state.players).map((p) => p.name));
    const prospects = [];
    const positions = ["C", "LW", "RW", "D", "D", "C", "LW", "RW", "D", "G"];
    const userClub = state.teams[state.userTeamId];
    const userScouting = userClub?.facilities?.scouting ?? 1;
    const userAcademy = userClub?.facilities?.academy ?? 1;
    const maxSpread = scoutingMaxSpread(userScouting);
    for (let i = 0; i < count; i++) {
      const pos = positions[i % positions.length];
      let country = "\u0420\u043E\u0441\u0441\u0438\u044F";
      let school = pickArr(JUNIOR_SCHOOLS);
      let first = RU_FIRST, last = RU_LAST;
      const natRoll = Math.random();
      if (natRoll < 0.86 && natRoll >= 0.77) {
        country = "\u0411\u0435\u043B\u0430\u0440\u0443\u0441\u044C";
        school = JUNIOR_SCHOOL_BY;
        [first, last] = [BY_FIRST, BY_LAST];
      } else if (natRoll >= 0.86 && natRoll < 0.94) {
        country = "\u041A\u0430\u0437\u0430\u0445\u0441\u0442\u0430\u043D";
        school = JUNIOR_SCHOOL_KZ;
        [first, last] = [KZ_FIRST, KZ_LAST];
      } else if (natRoll >= 0.94) {
        const [land, pool] = pickArr(INT_NAMES);
        country = land;
        [first, last] = [pool.first, pool.last];
        school = JUNIOR_SCHOOL_ABROAD;
      }
      let name = `${pickArr(first)} ${pickArr(last)}`;
      for (let t = 0; usedNames.has(name) && t < 30; t++) name = `${pickArr(first)} ${pickArr(last)}`;
      if (usedNames.has(name)) name = `${name} \u043C\u043B.`;
      usedNames.add(name);
      const age = i < 10 ? randInt(17, 18) : randInt(17, 19);
      let baseOvr;
      let pot;
      let tag;
      if (i < 5) {
        baseOvr = randInt(67, 73);
        pot = randInt(85, 92);
        tag = "\u0422\u043E\u043F-\u043F\u0440\u043E\u0441\u043F\u0435\u043A\u0442";
      } else if (i < 16) {
        baseOvr = randInt(64, 70);
        pot = randInt(80, 87);
        tag = baseOvr >= 68 ? "\u0413\u043E\u0442\u043E\u0432 \u043A \u041B\u0438\u0433\u0435" : "\u0422\u043E\u043F-\u043F\u0440\u043E\u0441\u043F\u0435\u043A\u0442";
      } else if (i % 7 === 0) {
        baseOvr = randInt(59, 64);
        pot = randInt(81, 88);
        tag = "\u0422\u0451\u043C\u043D\u0430\u044F \u043B\u043E\u0448\u0430\u0434\u043A\u0430";
      } else {
        baseOvr = randInt(60, 67);
        pot = randInt(74, 83);
        tag = baseOvr >= 66 ? "\u0413\u043E\u0442\u043E\u0432 \u043A \u041B\u0438\u0433\u0435" : "\u0412\u044B\u043F\u0443\u0441\u043A\u043D\u0438\u043A \u041C\u0425\u041B";
      }
      pot = Math.max(pot, baseOvr + 4);
      const skills = makeYouthSkills(pos, baseOvr, Math.random());
      const id = `jr-s${state.seasonNumber + 1}-${i + 1}-${Math.random().toString(36).slice(2, 6)}`;
      const player = {
        id,
        name,
        position: pos,
        age,
        height: pos === "D" ? randInt(183, 196) : pos === "G" ? randInt(184, 195) : randInt(176, 192),
        weight: pos === "D" ? randInt(82, 96) : randInt(75, 91),
        number: randInt(11, 97),
        country,
        hand: Math.random() < 0.68 ? "L" : "R",
        overall: 60,
        potential: pot,
        skills,
        contract: { salary: 0, years: 0 },
        injury: null,
        morale: randInt(74, 86),
        teamId: null,
        stats: emptyStats(),
        history: []
      };
      if (userClub && userAcademy >= 2 && (i === 6 || i === 18)) {
        school = `\u0410\u043A\u0430\u0434\u0435\u043C\u0438\u044F \xAB${userClub.name}\xBB`;
        pot = clamp(pot + (userAcademy - 1), 72, 94);
      }
      player.overall = computeOverall(player);
      player.potential = Math.max(pot, player.overall + 3);
      player.trainingPlan = recommendYouthPlan(player);
      state.players[id] = player;
      const loDelta = randInt(Math.min(1, maxSpread), maxSpread);
      const hiDelta = randInt(Math.min(1, maxSpread), maxSpread);
      const fuzzLo = clamp(player.potential - loDelta, player.overall, 95);
      const fuzzHi = clamp(player.potential + hiDelta, fuzzLo + Math.min(2, maxSpread), 96);
      const score = player.overall * 0.55 + player.potential * 0.45;
      const grade = score >= 78 ? "A+" : score >= 74 ? "A" : score >= 70 ? "B+" : score >= 67 ? "B" : "C+";
      prospects.push({
        id,
        tag,
        grade,
        potRange: [fuzzLo, fuzzHi],
        school
      });
    }
    prospects.sort((a, b) => {
      const pa = state.players[a.id];
      const pb = state.players[b.id];
      const va = pa.overall * 0.52 + pa.potential * 0.48;
      const vb = pb.overall * 0.52 + pb.potential * 0.48;
      return vb - va;
    });
    const draft = {
      rounds: 2,
      pickIndex: 0,
      order: orderWorstFirst,
      prospects,
      picks: [],
      completed: false
    };
    advanceAiDraftToUser(state, draft);
    return draft;
  }
  function currentDraftTeamId(draft) {
    const totalPicks = draft.rounds * draft.order.length;
    if (draft.completed || draft.pickIndex >= totalPicks || draft.prospects.length === 0) return null;
    return draft.order[draft.pickIndex % draft.order.length];
  }
  function chooseProspectForClub(state, team, draft) {
    if (!draft.prospects.length) return null;
    const P = state.players;
    const gCount = team.players.filter((id) => P[id] && isGoalie(P[id])).length;
    const dCount = team.players.filter((id) => P[id] && isDefense(P[id])).length;
    const needG = gCount < 2;
    const needD = dCount < 6;
    const russianClub = !["barys", "dinamo-mn", "shanghai-dragons", "kunlun", "dynamo-riga"].includes(team.id);
    let best = draft.prospects[0];
    let bestScore = -1e9;
    for (let i = 0; i < Math.min(12, draft.prospects.length); i++) {
      const pr = draft.prospects[i];
      const p = P[pr.id];
      if (!p) continue;
      let sc = p.overall * 0.55 + p.potential * 0.48;
      if (isGoalie(p) && !needG && gCount >= 3) sc -= 8;
      if (isGoalie(p) && needG) sc += 5;
      if (isDefense(p) && needD) sc += 3;
      if (russianClub && isLegionnaire(p)) sc -= 4;
      if (sc > bestScore) {
        bestScore = sc;
        best = pr;
      }
    }
    return best;
  }
  function executeSingleDraftPick(state, draft, prospectId) {
    const teamId = currentDraftTeamId(draft);
    if (!teamId) {
      draft.completed = true;
      return null;
    }
    const team = state.teams[teamId];
    const meta = (prospectId ? draft.prospects.find((x) => x.id === prospectId) : null) ?? chooseProspectForClub(state, team, draft);
    if (!meta) {
      draft.completed = true;
      return null;
    }
    const p = state.players[meta.id];
    const round2 = Math.floor(draft.pickIndex / draft.order.length) + 1;
    const overallPick = draft.pickIndex + 1;
    draft.prospects = draft.prospects.filter((x) => x.id !== meta.id);
    draft.pickIndex += 1;
    if (p && team) {
      const sal = rookieSalary(p.overall, p.potential);
      p.contract = { salary: sal, years: 3, twoWay: true };
      p.rightsTeamId = team.id;
      const curKhl = activeKhlCount(team.players, state.players);
      const curVhl = vhlCount(team.players, state.players);
      if (curKhl < 30) {
        p.teamId = team.id;
        p.inVhl = curKhl >= 23 && p.overall < 67 && curVhl < MAX_VHL_PLAYERS;
        team.players.push(p.id);
      } else if (curVhl < MAX_VHL_PLAYERS) {
        p.teamId = team.id;
        p.inVhl = true;
        team.players.push(p.id);
      } else {
        p.teamId = null;
        if (!state.freeAgents.includes(p.id)) state.freeAgents.push(p.id);
      }
    }
    const rec = { overallPick, round: round2, teamId, playerId: meta.id };
    draft.picks.push(rec);
    if (draft.pickIndex >= draft.rounds * draft.order.length || draft.prospects.length === 0) {
      finalizeRemainingDraftProspects(state, draft);
    }
    return rec;
  }
  function advanceAiDraftToUser(state, draft) {
    let guard = 0;
    while (!draft.completed && guard++ < 200) {
      const tid = currentDraftTeamId(draft);
      if (!tid || tid === state.userTeamId) break;
      executeSingleDraftPick(state, draft);
    }
  }
  function finalizeRemainingDraftProspects(state, draft) {
    draft.completed = true;
    const rest = draft.prospects.splice(0, draft.prospects.length);
    for (let i = 0; i < rest.length; i++) {
      const id = rest[i].id;
      const p = state.players[id];
      if (!p) continue;
      if (i < 6) {
        if (!state.freeAgents.includes(id)) state.freeAgents.push(id);
      } else if (!p.teamId) {
        delete state.players[id];
      }
    }
  }
  function autoCompleteDraft(state, draft) {
    if (!draft || draft.completed) return;
    let guard = 0;
    while (!draft.completed && guard++ < 200) {
      executeSingleDraftPick(state, draft);
    }
    if (!draft.completed) finalizeRemainingDraftProspects(state, draft);
  }

  // src/game/ai.ts
  var byOvr = (a, b) => b.overall - a.overall || a.age - b.age;
  var groupOf2 = (p) => isGoalie(p) ? "G" : isDefense(p) ? "D" : "F";
  function buildSpecialUnits(L, P) {
    const dressed = [...L.F.flat(), ...L.D.flat()].filter((x) => !!x && !!P[x] && !isGoalie(P[x]));
    const dressedF = dressed.filter((id) => !isDefense(P[id]));
    const dressedD = dressed.filter((id) => isDefense(P[id]));
    const fAtt = [...dressedF].sort((a, b) => attackRating(P[b]) - attackRating(P[a]));
    const dAtt = [...dressedD].sort((a, b) => attackRating(P[b]) - attackRating(P[a]));
    const fDef = [...dressedF].sort((a, b) => defenseRating(P[b]) - defenseRating(P[a]));
    const dDef = [...dressedD].sort((a, b) => defenseRating(P[b]) - defenseRating(P[a]));
    const pad2 = (ids, n) => [...ids, ...Array(Math.max(0, n - ids.length)).fill(null)].slice(0, n);
    return {
      pp1: pad2([...fAtt.slice(0, 3), ...dAtt.slice(0, 2)], 5),
      pp2: pad2([...fAtt.slice(3, 6), ...dAtt.slice(2, 4)], 5),
      pk1: pad2([...fDef.slice(0, 2), ...dDef.slice(0, 2)], 4),
      pk2: pad2([...fDef.slice(2, 4), ...dDef.slice(2, 4)], 4)
    };
  }
  function autoLineup(ids, P, opts) {
    const excluded = opts?.excluded;
    const foreignLimit = opts?.foreignLimit ?? null;
    let avail = ids.map((id) => P[id]).filter((p) => !!p && !isUnavailable(p, opts?.phase) && !p.inVhl && !excluded?.has(p.id));
    if (foreignLimit !== null) {
      const legs = avail.filter((p) => isLegionnaire(p)).sort(byOvr);
      if (legs.length > foreignLimit) {
        const hasDomGoalie = avail.some((p) => isGoalie(p) && !isLegionnaire(p));
        const allowedLegs = /* @__PURE__ */ new Set();
        if (!hasDomGoalie) {
          const topLegG = legs.find(isGoalie);
          if (topLegG && foreignLimit > 0) allowedLegs.add(topLegG.id);
        }
        for (const p of legs) {
          if (allowedLegs.size >= foreignLimit) break;
          allowedLegs.add(p.id);
        }
        avail = avail.filter((p) => !isLegionnaire(p) || allowedLegs.has(p.id));
      }
    }
    const F = avail.filter(isForward);
    const D = avail.filter(isDefense).sort(byOvr);
    const G = avail.filter(isGoalie).sort(byOvr);
    const pool = [...F];
    const used = /* @__PURE__ */ new Set();
    const take = (pref) => {
      let best = null;
      let bv = -1e9;
      for (const p of pool) {
        if (used.has(p.id)) continue;
        const pen = p.position === pref ? 0 : p.position === "C" ? 5 : 3;
        const v = p.overall - pen;
        if (v > bv) {
          bv = v;
          best = p;
        }
      }
      if (best) used.add(best.id);
      return best ? best.id : null;
    };
    const L = emptyLineup();
    for (let i = 0; i < 4; i++) L.F[i] = [take("C"), take("LW"), take("RW")];
    for (let i = 0; i < 3; i++) {
      const d0 = D[2 * i]?.id ?? null;
      const d1 = D[2 * i + 1]?.id ?? null;
      if (d0) used.add(d0);
      if (d1) used.add(d1);
      L.D[i] = [d0, d1];
    }
    Object.assign(L, buildSpecialUnits(L, P));
    L.starterG = G[0]?.id ?? null;
    L.backupG = G[1]?.id ?? null;
    L.u20F = F.filter((p) => !used.has(p.id) && isU20ForwardLimiter(p)).sort(byOvr)[0]?.id ?? null;
    L.u20D = D.filter((p) => !used.has(p.id) && isU20DefenseLimiter(p)).sort(byOvr)[0]?.id ?? null;
    return L;
  }
  function sanitizeLineup(L, ids, P, opts) {
    const excluded = opts?.excluded;
    const foreignLimit = opts?.foreignLimit ?? null;
    let legCount = 0;
    const canTakeLeg = (id) => foreignLimit === null || !isLegionnaire(P[id]) || legCount < foreignLimit;
    const markUsed = (id, set) => {
      set.add(id);
      if (isLegionnaire(P[id])) legCount++;
    };
    const ok = (id) => !!id && !!P[id] && !isUnavailable(P[id], opts?.phase) && !P[id].inVhl && !excluded?.has(id) && ids.includes(id) && isSkater(P[id]);
    const used = /* @__PURE__ */ new Set();
    const avail = ids.map((id) => P[id]).filter((p) => !!p && !isUnavailable(p, opts?.phase) && !p.inVhl && !excluded?.has(p.id));
    const F = avail.filter(isForward).sort(byOvr);
    const D = avail.filter(isDefense).sort(byOvr);
    const G = avail.filter(isGoalie).sort(byOvr);
    const out = emptyLineup();
    const gokBase = (id) => !!id && !!P[id] && isGoalie(P[id]) && !isUnavailable(P[id], opts?.phase) && !P[id].inVhl && !excluded?.has(id) && ids.includes(id);
    const pickGoalie = (preferred) => {
      for (const id of preferred) {
        if (id && gokBase(id) && !used.has(id) && canTakeLeg(id)) {
          markUsed(id, used);
          return id;
        }
      }
      const g = G.find((x) => !used.has(x.id) && canTakeLeg(x.id)) ?? G.find((x) => !used.has(x.id));
      if (g) {
        markUsed(g.id, used);
        return g.id;
      }
      return null;
    };
    out.starterG = pickGoalie([L.starterG, L.backupG]);
    const slot = (id, pref) => {
      if (id && ok(id) && !used.has(id) && canTakeLeg(id)) {
        markUsed(id, used);
        return id;
      }
      const list = pref === "D" ? D : F;
      let best = null;
      let bv = -1e9;
      for (const p of list) {
        if (used.has(p.id) || !canTakeLeg(p.id)) continue;
        const pen = pref === "D" ? 0 : p.position === pref ? 0 : p.position === "C" ? 5 : 3;
        const v = p.overall - pen;
        if (v > bv) {
          bv = v;
          best = p;
        }
      }
      if (best) markUsed(best.id, used);
      return best ? best.id : null;
    };
    for (let i = 0; i < 4; i++) out.F[i] = [slot(L.F[i]?.[0], "C"), slot(L.F[i]?.[1], "LW"), slot(L.F[i]?.[2], "RW")];
    for (let i = 0; i < 3; i++) out.D[i] = [slot(L.D[i]?.[0], "D"), slot(L.D[i]?.[1], "D")];
    out.backupG = pickGoalie([L.backupG]);
    const dressed = new Set([...out.F.flat(), ...out.D.flat()].filter((x) => !!x));
    const df = [...dressed].filter((id) => isForward(P[id]));
    const dd = [...dressed].filter((id) => isDefense(P[id]));
    const fAtt = [...df].sort((a, b) => attackRating(P[b]) - attackRating(P[a]));
    const dAtt = [...dd].sort((a, b) => attackRating(P[b]) - attackRating(P[a]));
    const fDef = [...dressed].filter((id) => isForward(P[id])).sort((a, b) => defenseRating(P[b]) - defenseRating(P[a]));
    const dDef = [...dressed].filter((id) => isDefense(P[id])).sort((a, b) => defenseRating(P[b]) - defenseRating(P[a]));
    const unit = (u, n, fb, reserved = /* @__PURE__ */ new Set()) => {
      const res = [];
      for (const id of u ?? []) {
        if (res.length >= n) break;
        if (id && dressed.has(id) && !reserved.has(id) && !res.includes(id)) res.push(id);
      }
      for (const id of fb) {
        if (res.length >= n) break;
        if (!reserved.has(id) && !res.includes(id)) res.push(id);
      }
      return res;
    };
    out.pp1 = unit(L.pp1, 5, [...fAtt, ...dAtt]);
    const ppUsed = new Set(out.pp1.filter((x) => !!x));
    out.pp2 = unit(L.pp2, 5, [...fAtt.slice(3), ...dAtt.slice(2), ...fAtt, ...dAtt], ppUsed);
    out.pk1 = unit(L.pk1, 4, [...fDef, ...dDef]);
    const pkUsed = new Set(out.pk1.filter((x) => !!x));
    out.pk2 = unit(L.pk2, 4, [...fDef.slice(2), ...dDef.slice(2), ...fDef, ...dDef], pkUsed);
    if (L.u20F && ok(L.u20F) && !used.has(L.u20F) && isU20ForwardLimiter(P[L.u20F])) {
      out.u20F = L.u20F;
      used.add(L.u20F);
    } else {
      out.u20F = F.find((p) => !used.has(p.id) && isU20ForwardLimiter(p))?.id ?? null;
      if (out.u20F) used.add(out.u20F);
    }
    if (L.u20D && ok(L.u20D) && !used.has(L.u20D) && isU20DefenseLimiter(P[L.u20D])) {
      out.u20D = L.u20D;
      used.add(L.u20D);
    } else {
      out.u20D = D.find((p) => !used.has(p.id) && isU20DefenseLimiter(p))?.id ?? null;
      if (out.u20D) used.add(out.u20D);
    }
    return out;
  }
  function lineupConstraintsFor(state, teamId) {
    const t = state.teams[teamId];
    return {
      foreignLimit: teamForeignLimit(t, state.league.foreignLimit),
      excluded: new Set(capSuspendedPlayers(state, teamId)),
      phase: state.phase
    };
  }
  function restTiredStarter(L, P) {
    if (!L.starterG || !L.backupG) return false;
    const s = P[L.starterG], b = P[L.backupG];
    if (!s || !b || b.injury) return false;
    const sf = goalieFreshness(s), bf = goalieFreshness(b);
    return sf < 60 && bf >= sf + 15 && b.overall >= s.overall - 12;
  }
  function prepareLineup(state, teamId) {
    const t = state.teams[teamId];
    const opts = lineupConstraintsFor(state, teamId);
    if (teamId === state.userTeamId) {
      const L2 = sanitizeLineup(t.lineup, t.players, state.players, opts);
      if (t.tactics?.autoGoalie !== false && restTiredStarter(L2, state.players)) return { ...L2, starterG: L2.backupG, backupG: L2.starterG };
      return L2;
    }
    const L = autoLineup(t.players, state.players, opts);
    if (L.starterG && L.backupG) {
      const s = state.players[L.starterG];
      const b = state.players[L.backupG];
      const sFresh = goalieFreshness(s);
      const bFresh = goalieFreshness(b);
      if (sFresh < 64 && bFresh >= sFresh + 12 || b.overall >= s.overall - 7 && Math.random() < 0.24) {
        L.starterG = L.backupG;
        L.backupG = s.id;
      }
    }
    t.lineup = L;
    return L;
  }
  var GROUPS = ["F", "D", "G"];
  var GROUP_ACC = { F: "\u043D\u0430\u043F\u0430\u0434\u0435\u043D\u0438\u0435", D: "\u043E\u0431\u043E\u0440\u043E\u043D\u0443", G: "\u0432\u0440\u0430\u0442\u0430\u0440\u0441\u043A\u0443\u044E \u043B\u0438\u043D\u0438\u044E" };
  var GROUP_ONE = { F: "\u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0435\u0433\u043E", D: "\u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A\u0430", G: "\u0432\u0440\u0430\u0442\u0430\u0440\u044F" };
  var GROUP_MANY = { F: "\u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u0445", D: "\u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A\u043E\u0432", G: "\u0432\u0440\u0430\u0442\u0430\u0440\u0435\u0439" };
  var MIN_ROSTER = { F: 12, D: 6, G: 2 };
  var USER_MIN = { F: 8, D: 4, G: 2 };
  var DRESSED2 = { F: 12, D: 6, G: 1 };
  var MAX_ROSTER = 30;
  function tradeValue(p) {
    const v = Math.pow(Math.max(1, p.overall - 50), 2) * 0.02;
    const af = p.age <= 22 ? 1.3 : p.age <= 25 ? 1.2 : p.age <= 29 ? 1.1 : p.age <= 32 ? 0.9 : p.age <= 35 ? 0.7 : 0.5;
    const pf = p.age <= 24 ? 1 + Math.max(0, p.potential - p.overall) * 0.012 : 1;
    const cf = p.contract.years <= 0 ? 0.75 : p.contract.years === 1 ? 0.9 : p.contract.years === 2 ? 1 : 1.05;
    const ratio = p.contract.salary / Math.max(1, fairSalary(p.overall));
    const sf = ratio > 1.3 ? 0.85 : ratio < 0.7 ? 1.1 : 1;
    return v * af * pf * cf * sf;
  }
  function regularDays(state) {
    const i = state.schedule.findIndex((d) => d.length > 0 && d[0].kind === "playoff");
    return i < 0 ? state.schedule.length : i;
  }
  function tradeDeadline(state) {
    const reg = regularDays(state);
    const ev = seasonEvents(state)?.find((e) => e.type === "deadline");
    if (ev) return Math.max(1, Math.min(reg, ev.day + 1));
    return Math.floor(reg * 0.66);
  }
  function novemberTradeFreeze(state) {
    const reg = regularDays(state);
    const events = seasonEvents(state);
    if (events) {
      const ev = events.find((e) => e.enabled !== false && (e.type === "freeze" || e.config?.tradeFreeze === true));
      if (!ev) return null;
      const a = Math.max(1, ev.from), b = Math.min(ev.to + 1, tradeDeadline(state));
      return b > a ? [a, b] : null;
    }
    if (reg < 80) return null;
    const start = Math.floor(reg * 0.39);
    return [start, Math.min(start + 5, tradeDeadline(state) - 10)];
  }
  function tradeFreezeTitle(state) {
    return seasonEvents(state)?.find((e) => e.enabled !== false && (e.type === "freeze" || e.config?.tradeFreeze === true))?.title ?? "\u041F\u0430\u0443\u0437\u0430 \u0441\u0431\u043E\u0440\u043D\u044B\u0445 (\u043C\u043E\u0440\u0430\u0442\u043E\u0440\u0438\u0439)";
  }
  function tradeWindow(state) {
    if (state.phase === "offseason") {
      return { open: true, daysLeft: Infinity, windowId: "offseason", windowTitle: "\u041C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u043D\u043E\u0435 \u043E\u043A\u043D\u043E", text: "\u041C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u044C\u0435: \u043E\u043A\u043D\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u0432 \u043E\u0442\u043A\u0440\u044B\u0442\u043E \u0431\u0435\u0437 \u043E\u0433\u0440\u0430\u043D\u0438\u0447\u0435\u043D\u0438\u0439." };
    }
    if (state.phase === "season") {
      const deadline = tradeDeadline(state);
      const freeze = novemberTradeFreeze(state);
      if (freeze && state.day >= freeze[0] && state.day < freeze[1]) {
        const freezeLeft = freeze[1] - state.day;
        return {
          open: false,
          daysLeft: Math.max(0, deadline - state.day),
          windowId: "freeze",
          windowTitle: tradeFreezeTitle(state),
          text: `${seasonEvents(state) ? `${tradeFreezeTitle(state)}: \u043E\u0431\u043C\u0435\u043D\u044B \u0437\u0430\u043F\u0440\u0435\u0449\u0435\u043D\u044B` : "\u041C\u043E\u0440\u0430\u0442\u043E\u0440\u0438\u0439 \u043D\u0430 \u043E\u0431\u043C\u0435\u043D\u044B \u043D\u0430 \u0432\u0440\u0435\u043C\u044F \u043F\u0430\u0443\u0437\u044B \u0441\u0431\u043E\u0440\u043D\u044B\u0445"} (\u0435\u0449\u0451 ${freezeLeft} \u0434\u043D.). \u0414\u043E \u0434\u0435\u0434\u043B\u0430\u0439\u043D\u0430 \u043E\u0431\u043C\u0435\u043D\u043E\u0432: ${deadline - state.day} \u0434\u043D.`
        };
      }
      const left = deadline - state.day;
      if (left > 0) {
        const isWinter = freeze ? state.day >= freeze[1] : state.day >= Math.floor(deadline * 0.6);
        const title = isWinter ? "\u0417\u0438\u043C\u043D\u0435\u0435 \u043E\u043A\u043D\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u0432" : "\u041E\u0441\u0435\u043D\u043D\u0435\u0435 \u043E\u043A\u043D\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u0432";
        return {
          open: true,
          daysLeft: left,
          windowId: isWinter ? "winter" : "autumn",
          windowTitle: title,
          text: `${title} \xB7 \u0414\u043E \u0434\u0435\u0434\u043B\u0430\u0439\u043D\u0430 \u043E\u0431\u043C\u0435\u043D\u043E\u0432: ${left} \u0438\u0433\u0440\u043E\u0432\u044B\u0445 \u0434\u043D.`
        };
      }
    }
    return { open: false, daysLeft: 0, windowId: "closed", windowTitle: "\u041E\u043A\u043D\u043E \u0437\u0430\u043A\u0440\u044B\u0442\u043E", text: "\u0414\u0435\u0434\u043B\u0430\u0439\u043D \u043E\u0431\u043C\u0435\u043D\u043E\u0432 \u043F\u0440\u043E\u0448\u0451\u043B. \u041E\u043A\u043D\u043E \u043E\u0442\u043A\u0440\u043E\u0435\u0442\u0441\u044F \u0432 \u043C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u044C\u0435; \u0441\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0445 \u0430\u0433\u0435\u043D\u0442\u043E\u0432 \u043F\u043E\u0434\u043F\u0438\u0441\u044B\u0432\u0430\u0442\u044C \u043C\u043E\u0436\u043D\u043E." };
  }
  var leagueCache = null;
  function clearTradeCache() {
    leagueCache = null;
  }
  function dressedOvr(state, teamId, g) {
    const list = state.teams[teamId].players.map((id) => state.players[id]).filter((p) => p && groupOf2(p) === g).map((p) => p.overall).sort((a, b) => b - a).slice(0, DRESSED2[g]);
    while (list.length < DRESSED2[g]) list.push(55);
    return list;
  }
  var avgOf = (xs) => xs.reduce((a, b) => a + b, 0) / Math.max(1, xs.length);
  function league(state) {
    const key = `${state.saveId}|${state.seasonNumber}|${state.phase}|${state.day}`;
    if (leagueCache && leagueCache.key === key) return leagueCache;
    const avg = { F: 0, D: 0, G: 0 };
    const str = [];
    for (const id of state.teamOrder) {
      const a = { F: avgOf(dressedOvr(state, id, "F")), D: avgOf(dressedOvr(state, id, "D")), G: avgOf(dressedOvr(state, id, "G")) };
      for (const g of GROUPS) avg[g] += a[g] / state.teamOrder.length;
      str.push([id, a.F * 0.5 + a.D * 0.3 + a.G * 0.2]);
    }
    str.sort((a, b) => b[1] - a[1]);
    const strengthRank = {};
    str.forEach(([id], i) => strengthRank[id] = i + 1);
    leagueCache = { key, avg, strengthRank, teams: {} };
    return leagueCache;
  }
  function teamContext(state, teamId) {
    const L = league(state);
    if (L.teams[teamId]) return L.teams[teamId];
    const t = state.teams[teamId];
    const P = state.players;
    const need = {};
    const counts = {};
    const worst = {};
    for (const g of GROUPS) {
      const d = dressedOvr(state, teamId, g);
      need[g] = L.avg[g] - avgOf(d);
      worst[g] = d[d.length - 1];
      counts[g] = t.players.filter((id) => groupOf2(P[id]) === g).length;
    }
    const sk = t.players.map((id) => P[id]).filter(isSkater).sort(byOvr);
    const go = t.players.map((id) => P[id]).filter(isGoalie).sort(byOvr);
    const franchise = /* @__PURE__ */ new Set([...sk.slice(0, 2).map((p) => p.id), ...go.slice(0, 1).map((p) => p.id)]);
    const n = state.teamOrder.length;
    const progress = state.phase === "season" ? state.day / Math.max(1, regularDays(state)) : 0;
    let mode;
    if (state.phase !== "season" || progress < 0.15) {
      const r = L.strengthRank[teamId] / n;
      mode = r <= 0.34 ? "contend" : r >= 0.7 ? "rebuild" : "middle";
    } else {
      const conf = state.teamOrder.filter((id) => state.teams[id].conference === t.conference);
      const place = 1 + conf.filter((id) => id !== teamId && state.teams[id].record.points > t.record.points).length;
      mode = place <= 5 ? "contend" : place >= Math.min(10, conf.length - 2) ? "rebuild" : "middle";
    }
    return L.teams[teamId] = { mode, need, counts, worst, franchise };
  }
  function valueFor(ctx, p) {
    let v = tradeValue(p);
    if (ctx.mode === "contend") {
      if (p.age >= 30) v *= 1.2;
      else if (p.age <= 22 && p.overall < 72) v *= 0.85;
    } else if (ctx.mode === "rebuild") {
      if (p.age >= 30) v *= 0.65;
      else if (p.age <= 24) v *= 1.15;
    }
    v *= 1 + 0.12 * clamp(ctx.need[groupOf2(p)] / 4, -1, 1);
    if (p.injury && p.injury.days > 12) v *= 0.8;
    return v;
  }
  function sideProblem(state, teamId, gives, gets, min) {
    const P = state.players;
    const t = state.teams[teamId];
    for (const id of gives) {
      const p = P[id];
      if (p?.nmc && p.morale >= 52) {
        return `\u0443 \u0438\u0433\u0440\u043E\u043A\u0430 ${p.name} (\xAB${t.name}\xBB) \u0434\u0435\u0439\u0441\u0442\u0432\u0443\u0435\u0442 \u0437\u0430\u043F\u0440\u0435\u0442 \u043D\u0430 \u043E\u0431\u043C\u0435\u043D (\u0417\u041D\u041E)`;
      }
    }
    const after = t.players.filter((id) => !gives.includes(id)).concat(gets);
    for (const g of GROUPS) {
      const n = after.filter((id) => groupOf2(P[id]) === g).length;
      if (n < min[g]) return `\u0443 \u043A\u043B\u0443\u0431\u0430 \xAB${t.name}\xBB \u043E\u0441\u0442\u0430\u043D\u0435\u0442\u0441\u044F \u0441\u043B\u0438\u0448\u043A\u043E\u043C \u043C\u0430\u043B\u043E ${GROUP_MANY[g]} (${n}, \u043D\u0443\u0436\u043D\u043E \u043C\u0438\u043D\u0438\u043C\u0443\u043C ${min[g]})`;
    }
    if (activeKhlCount(after, P) > MAX_ROSTER) return `\u0432 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u0435 ${LG()} \xAB${t.name}\xBB \u043E\u043A\u0430\u0436\u0435\u0442\u0441\u044F \u0431\u043E\u043B\u044C\u0448\u0435 ${MAX_ROSTER} \u0438\u0433\u0440\u043E\u043A\u043E\u0432`;
    const fl = teamForeignLimit(t, state.league.foreignLimit);
    if (fl !== null) {
      const beforeLeg = countRosterLegionnaires(t.players, P);
      const afterLeg = countRosterLegionnaires(after, P);
      if (afterLeg > fl && (afterLeg > beforeLeg || gets.some((id) => isLegionnaire(P[id])))) {
        return `\xAB${t.name}\xBB \u043F\u0440\u0435\u0432\u044B\u0448\u0430\u0435\u0442 \u043B\u0438\u043C\u0438\u0442 \u043B\u0435\u0433\u0438\u043E\u043D\u0435\u0440\u043E\u0432 (${afterLeg} \u0438\u0437 ${fl})`;
      }
    }
    const dead = state.phase === "offseason" ? 0 : t.deadCap ?? 0;
    const beforeRelief = state.phase === "offseason" ? 0 : teamVhlCapRelief(t.players, P);
    const afterRelief = state.phase === "offseason" ? 0 : teamVhlCapRelief(after, P);
    const beforePay = Math.max(0, payroll(t.players, P) - beforeRelief + dead);
    const afterPay = Math.max(0, payroll(after, P) - afterRelief + dead);
    const cap = teamSalaryCap(state, teamId);
    if (afterPay > cap) {
      const isUserDump = teamId === state.userTeamId && beforePay > cap && afterPay <= beforePay - 5e6;
      if (!isUserDump) return `\xAB${t.name}\xBB \u043D\u0435 \u0443\u043A\u043B\u0430\u0434\u044B\u0432\u0430\u0435\u0442\u0441\u044F \u0432 \u043F\u043E\u0442\u043E\u043B\u043E\u043A \u0437\u0430\u0440\u043F\u043B\u0430\u0442`;
    }
    return null;
  }
  var userSideProblem = (state, gives, gets) => sideProblem(state, state.userTeamId, gives, gets, USER_MIN);
  var clubSideProblem = (state, teamId, gives, gets) => sideProblem(state, teamId, gives, gets, MIN_ROSTER);
  var CASH_PER_VALUE = 6e6;
  var MAX_TRADE_CASH = 2e8;
  var CASH_RESERVE = 1e8;
  function cashFactor(state, teamId) {
    const ctx = teamContext(state, teamId);
    const t = state.teams[teamId];
    const mode = ctx.mode === "rebuild" ? 1.15 : ctx.mode === "contend" ? 0.85 : 1;
    const purse = t.budget < 6e8 ? 1.15 : t.budget > 2e9 ? 0.9 : 1;
    return mode * purse;
  }
  var cashValueFor = (state, teamId, rub) => Math.max(0, rub) / CASH_PER_VALUE * cashFactor(state, teamId);
  function clubAccepts(state, teamId, out, inc, margin, cashIn = 0) {
    const P = state.players;
    const ctx = teamContext(state, teamId);
    const problem = sideProblem(state, teamId, out, inc, MIN_ROSTER);
    let franchise = false;
    let vOut = 0;
    for (const id of out) {
      const f = ctx.franchise.has(id);
      franchise = franchise || f;
      vOut += valueFor(ctx, P[id]) * (f ? 1.3 : 1);
    }
    const vInc = inc.reduce((a, id) => a + valueFor(ctx, P[id]), 0) + cashValueFor(state, teamId, cashIn);
    vOut += cashValueFor(state, teamId, -cashIn);
    const ratio = vInc / Math.max(0.01, vOut);
    const broke = cashIn < 0 && state.teams[teamId].budget - -cashIn < CASH_RESERVE ? `\u0443 \u043A\u043B\u0443\u0431\u0430 \xAB${state.teams[teamId].name}\xBB \u043D\u0435\u0442 \u0442\u0430\u043A\u0438\u0445 \u0434\u0435\u043D\u0435\u0433 \u043D\u0430 \u0434\u043E\u043F\u043B\u0430\u0442\u0443` : null;
    return { ok: !problem && !broke && ratio >= margin, ratio, franchise, problem: problem ?? broke };
  }
  function formatTradeCash(cash) {
    const m = Math.round(Math.abs(cash) / 1e6);
    return `${m} \u043C\u043B\u043D \u20BD`;
  }
  function evaluateTrade(state, partnerId, give, get, cash = 0) {
    const partner = state.teams[partnerId];
    const bad = tradeShapeProblem(give, get, cash);
    if (bad) return { ok: false, reason: bad, ratio: 0 };
    const margin = give.length === 0 || get.length === 0 ? 1.1 : 1.03;
    const r = clubAccepts(state, partnerId, get, give, margin, cash);
    if (r.ok) return { ok: true, reason: `${partner.name} \u043F\u0440\u0438\u043D\u0438\u043C\u0430\u0435\u0442 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435`, ratio: r.ratio };
    if (r.problem) return { ok: false, reason: `${partner.name} \u043E\u0442\u043A\u043B\u043E\u043D\u044F\u0435\u0442: ${r.problem}`, ratio: r.ratio };
    const ctx = teamContext(state, partnerId);
    const P = state.players;
    const gap = Math.round((margin / Math.max(0.01, r.ratio) - 1) * 100);
    const notes = [];
    {
      const ctx0 = teamContext(state, partnerId);
      let vOut = 0;
      for (const id of get) vOut += valueFor(ctx0, P[id]) * (ctx0.franchise.has(id) ? 1.3 : 1);
      vOut += cashValueFor(state, partnerId, -cash);
      const vInc = give.reduce((a, id) => a + valueFor(ctx0, P[id]), 0) + cashValueFor(state, partnerId, cash);
      const extra = Math.ceil((margin * vOut - vInc) / cashFactor(state, partnerId) * CASH_PER_VALUE / 5e6) * 5e6;
      if (extra > 0 && extra + Math.max(0, cash) <= MAX_TRADE_CASH && cash >= 0) notes.push(`\u0441\u0434\u0435\u043B\u043A\u0443 \u0437\u0430\u043A\u0440\u044B\u043B\u0430 \u0431\u044B \u0434\u043E\u043F\u043B\u0430\u0442\u0430 \u2248 ${formatTradeCash(extra + cash)}`);
      else if (extra > 0 && cash < 0 && extra <= -cash) notes.push(`\u0437\u0430\u043F\u0440\u043E\u0441\u0438\u0442\u0435 \u043D\u0435 \u0431\u043E\u043B\u044C\u0448\u0435 ${formatTradeCash(-cash - extra)}`);
    }
    if (r.franchise) notes.push("\u043B\u0438\u0434\u0435\u0440\u043E\u0432 \u043A\u043E\u043C\u0430\u043D\u0434\u044B \u043E\u0442\u0434\u0430\u044E\u0442 \u0442\u043E\u043B\u044C\u043A\u043E \u0441 \u0441\u0435\u0440\u044C\u0451\u0437\u043D\u043E\u0439 \u0434\u043E\u043F\u043B\u0430\u0442\u043E\u0439");
    if (ctx.mode === "rebuild" && give.some((id) => P[id].age >= 30)) notes.push("\u043A\u043B\u0443\u0431 \u043F\u0435\u0440\u0435\u0441\u0442\u0440\u0430\u0438\u0432\u0430\u0435\u0442\u0441\u044F \u0438 \u043D\u0435 \u0446\u0435\u043D\u0438\u0442 \u0432\u043E\u0437\u0440\u0430\u0441\u0442\u043D\u044B\u0445 \u0438\u0433\u0440\u043E\u043A\u043E\u0432");
    if (ctx.mode === "contend" && give.some((id) => P[id].age <= 22 && P[id].overall < 72)) notes.push("\u043A\u043B\u0443\u0431 \u0431\u043E\u0440\u0435\u0442\u0441\u044F \u0437\u0430 \u043A\u0443\u0431\u043E\u043A, \u043F\u0440\u043E\u0441\u043F\u0435\u043A\u0442\u044B \u0435\u043C\u0443 \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435 \u043D\u0443\u0436\u043D\u044B");
    const unwanted = give.map((id) => groupOf2(P[id])).find((g) => ctx.need[g] < -1.5);
    if (unwanted) notes.push(`\u0443 \u043D\u0438\u0445 \u0438 \u0442\u0430\u043A \u0445\u0432\u0430\u0442\u0430\u0435\u0442 ${GROUP_MANY[unwanted]}`);
    return { ok: false, reason: `${partner.name} \u043E\u0442\u043A\u043B\u043E\u043D\u044F\u0435\u0442: \u043F\u043E \u0438\u0445 \u043E\u0446\u0435\u043D\u043A\u0435 \u043D\u0435 \u0445\u0432\u0430\u0442\u0430\u0435\u0442 ~${gap}% \u0446\u0435\u043D\u043D\u043E\u0441\u0442\u0438${notes.length ? " (" + notes.join("; ") + ")" : ""}`, ratio: r.ratio };
  }
  function tradeShapeProblem(give, get, cash) {
    if (Math.abs(cash) > MAX_TRADE_CASH) return `\u0414\u043E\u043F\u043B\u0430\u0442\u0430 \u043D\u0435 \u043C\u043E\u0436\u0435\u0442 \u043F\u0440\u0435\u0432\u044B\u0448\u0430\u0442\u044C ${formatTradeCash(MAX_TRADE_CASH)}`;
    if (!give.length && !get.length) return "\u0414\u043E\u0431\u0430\u0432\u044C\u0442\u0435 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0432 \u043E\u0431\u043C\u0435\u043D";
    if (!get.length && cash >= 0) return "\u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u0438\u0433\u0440\u043E\u043A\u0430 \u043F\u0430\u0440\u0442\u043D\u0451\u0440\u0430 \u0438\u043B\u0438 \u043F\u043E\u043F\u0440\u043E\u0441\u0438\u0442\u0435 \u0437\u0430 \u0441\u0432\u043E\u0438\u0445 \u0434\u0435\u043D\u044C\u0433\u0438";
    if (!give.length && cash <= 0) return "\u0414\u043E\u0431\u0430\u0432\u044C\u0442\u0435 \u0441\u0432\u043E\u0438\u0445 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0438\u043B\u0438 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0438\u0442\u0435 \u0434\u0435\u043D\u044C\u0433\u0438";
    return null;
  }
  function executeTrade(state, aId, bId, aGives, bGives, aPays = 0) {
    const P = state.players;
    const A = state.teams[aId];
    const B = state.teams[bId];
    if (aPays) {
      A.budget -= aPays;
      B.budget += aPays;
    }
    const move = (id, from, to) => {
      const p = P[id];
      if (!p || p.teamId !== from.id) return;
      p.teamId = to.id;
      p.inVhl = false;
      if (p.age < 28) p.rightsTeamId = to.id;
      delete p.tradeFlag;
      delete p.talks;
      from.players = from.players.filter((x) => x !== id);
      to.players.push(id);
    };
    for (const id of aGives) move(id, A, B);
    for (const id of bGives) move(id, B, A);
    state.offers = state.offers.filter((o) => ![...o.give, ...o.get].some((id) => aGives.includes(id) || bGives.includes(id)));
    for (const t of [A, B]) {
      ensureCaptains(t, P);
      const opts = lineupConstraintsFor(state, t.id);
      if (t.id === state.userTeamId) t.lineup = sanitizeLineup(t.lineup, t.players, P, opts);
      else t.lineup = autoLineup(t.players, P, opts);
    }
    clearTradeCache();
  }
  function weightedPick(items, w) {
    let total = 0;
    const ws = items.map((it) => {
      const x = Math.max(0, w(it));
      total += x;
      return x;
    });
    if (total <= 0) return null;
    let r = Math.random() * total;
    for (let i = 0; i < items.length; i++) {
      r -= ws[i];
      if (r <= 0) return items[i];
    }
    return items[items.length - 1];
  }
  function generateProposal(state, fromId, toId) {
    const P = state.players;
    const F = state.teams[fromId];
    const T = state.teams[toId];
    const cf = teamContext(state, fromId);
    const ct = teamContext(state, toId);
    const toUser = toId === state.userTeamId;
    const wanted = GROUPS.filter((g2) => cf.need[g2] > 0.4 || cf.counts[g2] < MIN_ROSTER[g2] + (g2 === "G" ? 0 : 1)).sort((a, b) => cf.need[b] - cf.need[a]);
    if (!wanted.length) {
      if (Math.random() < 0.6) return null;
      wanted.push(cf.need.F >= cf.need.D ? "F" : "D");
    }
    const g = wanted[0];
    const targets = T.players.map((id) => P[id]).filter((p) => {
      if (groupOf2(p) !== g || p.injury || p.contract.years <= 0 || p.tradeFlag === "keep" || p.nmc && p.morale >= 52) return false;
      if (ct.franchise.has(p.id) && p.tradeFlag !== "block") return false;
      if (p.overall < cf.worst[g] + 2) return false;
      if (cf.mode === "rebuild" && p.age > 27) return false;
      if (cf.mode === "contend" && p.age <= 21 && p.overall < cf.worst[g] + 4) return false;
      return true;
    });
    const X = weightedPick(targets, (p) => (p.tradeFlag === "block" ? 5 : 1) * (1 + (p.overall - cf.worst[g]) / 8));
    if (!X) return null;
    const vx = tradeValue(X);
    const spare = F.players.map((id) => P[id]).filter((p) => !p.injury && !(p.nmc && p.morale >= 52) && p.contract.years > 0 && !cf.franchise.has(p.id) && groupOf2(p) !== g && cf.counts[groupOf2(p)] > MIN_ROSTER[groupOf2(p)]);
    const fit = (p) => {
      let s = clamp(ct.need[groupOf2(p)] / 4, -1, 1) * 0.06;
      s += Math.min(3, cf.counts[groupOf2(p)] - MIN_ROSTER[groupOf2(p)]) * 0.01;
      if (cf.mode === "contend") s += p.age <= 24 ? 0.04 : 0;
      if (cf.mode === "rebuild") s += p.age >= 29 ? 0.05 : -0.03;
      return s;
    };
    const opts = [];
    for (const p of spare) {
      const r = tradeValue(p) / vx;
      if (r >= 0.93 && r <= 1.15 && p.overall >= X.overall - 7) opts.push({ ids: [p], score: Math.abs(r - 1.04) - fit(p) });
    }
    if (!opts.length) {
      const pool = spare.filter((p) => tradeValue(p) < vx * 0.9 && p.overall >= 64).sort((a, b) => tradeValue(b) - tradeValue(a)).slice(0, 14);
      for (let i = 0; i < pool.length; i++)
        for (let j = i + 1; j < pool.length; j++) {
          const r = (tradeValue(pool[i]) + tradeValue(pool[j])) / vx;
          if (r >= 0.97 && r <= 1.2 && Math.max(pool[i].overall, pool[j].overall) >= X.overall - 6) opts.push({ ids: [pool[i], pool[j]], score: Math.abs(r - 1.08) - fit(pool[i]) - fit(pool[j]) + 0.02 });
        }
    }
    opts.sort((a, b) => a.score - b.score);
    for (const o of opts.slice(0, 8)) {
      const give = o.ids.map((p) => p.id);
      const own = clubAccepts(state, fromId, give, [X.id], 0.97);
      if (!own.ok) continue;
      if (toUser ? userSideProblem(state, [X.id], give) : sideProblem(state, toId, [X.id], give, MIN_ROSTER)) continue;
      let reason = cf.mode === "contend" ? `${F.name} \u0431\u043E\u0440\u0435\u0442\u0441\u044F \u0437\u0430 \u0432\u044B\u0441\u043E\u043A\u0438\u0435 \u043C\u0435\u0441\u0442\u0430 \u0438 \u0445\u043E\u0447\u0435\u0442 \u0443\u0441\u0438\u043B\u0438\u0442\u044C ${GROUP_ACC[g]}` : cf.mode === "rebuild" ? `${F.name} \u043F\u0435\u0440\u0435\u0441\u0442\u0440\u0430\u0438\u0432\u0430\u0435\u0442 \u0441\u043E\u0441\u0442\u0430\u0432 \u0438 \u0438\u0449\u0435\u0442 \u043C\u043E\u043B\u043E\u0434\u043E\u0433\u043E ${GROUP_ONE[g]}` : `${F.name} \u043D\u0435 \u0445\u0432\u0430\u0442\u0430\u0435\u0442 \u0433\u043B\u0443\u0431\u0438\u043D\u044B: \u043A\u043B\u0443\u0431 \u0438\u0449\u0435\u0442 ${GROUP_ONE[g]}`;
      if (X.tradeFlag === "block") reason += " \u2014 \u0438\u0433\u0440\u043E\u043A \u0432\u044B\u0441\u0442\u0430\u0432\u043B\u0435\u043D \u043D\u0430 \u043E\u0431\u043C\u0435\u043D";
      return { give, get: [X.id], reason };
    }
    return null;
  }
  var shuffled = (xs) => {
    const a = [...xs];
    for (let i = a.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [a[i], a[j]] = [a[j], a[i]];
    }
    return a;
  };
  var deadlineHeat = (state) => {
    const w = tradeWindow(state);
    if (!w.open) return 0;
    if (w.daysLeft <= 8) return 2.2;
    return w.windowId === "winter" ? 1.15 : 0.9;
  };
  var POS_LONG = { C: "\u0446\u0435\u043D\u0442\u0440\u0430\u043B\u044C\u043D\u044B\u0439", LW: "\u043B\u0435\u0432\u044B\u0439 \u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u0439", RW: "\u043F\u0440\u0430\u0432\u044B\u0439 \u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u0439", D: "\u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A", G: "\u0432\u0440\u0430\u0442\u0430\u0440\u044C" };
  var defaultTradeBlock = () => ({ wants: { positions: [], minOvr: 0, maxAge: 40, maxSalary: 0 } });
  function ensureTradeBlock(state) {
    state.tradeBlock ?? (state.tradeBlock = defaultTradeBlock());
    const w = state.tradeBlock.wants;
    w.positions ?? (w.positions = []);
    w.minOvr ?? (w.minOvr = 0);
    w.maxAge ?? (w.maxAge = 40);
    w.maxSalary ?? (w.maxSalary = 0);
    return state.tradeBlock;
  }
  var hasWants = (w) => !!w && (w.positions.length > 0 || w.minOvr > 0 || w.maxAge < 40 || w.maxSalary > 0);
  function matchesWants(w, p) {
    if (w.positions.length && !w.positions.includes(p.position)) return false;
    if (w.minOvr && p.overall < w.minOvr) return false;
    if (w.maxAge < 40 && p.age > w.maxAge) return false;
    if (w.maxSalary && p.contract.salary > w.maxSalary) return false;
    return true;
  }
  var userBlockPlayers = (state) => state.teams[state.userTeamId].players.map((id) => state.players[id]).filter((p) => p && p.tradeFlag === "block");
  function generateBlockProposal(state, fromId) {
    const P = state.players;
    const F = state.teams[fromId];
    const U = state.teams[state.userTeamId];
    const cf = teamContext(state, fromId);
    const cu = teamContext(state, U.id);
    const wants = ensureTradeBlock(state).wants;
    const available = (p) => !p.injury && !(p.nmc && p.morale >= 52) && p.contract.years > 0;
    const block = userBlockPlayers(state).filter(available);
    let targets;
    if (block.length) targets = block.filter((p) => cf.need[groupOf2(p)] > -2.5 || p.overall >= cf.worst[groupOf2(p)] + 2);
    else {
      if (!hasWants(wants)) return null;
      targets = U.players.map((id) => P[id]).filter((p) => p && available(p) && p.tradeFlag !== "keep" && !cu.franchise.has(p.id) && cf.need[groupOf2(p)] > 0.3 && p.overall >= cf.worst[groupOf2(p)] + 2);
    }
    const X = weightedPick(targets, (p) => valueFor(cf, p) * (1 + Math.max(0, cf.need[groupOf2(p)]) / 3));
    if (!X) return null;
    const vx = valueFor(cf, X);
    const spare = F.players.map((id) => P[id]).filter((p) => p && available(p) && !cf.franchise.has(p.id) && cf.counts[groupOf2(p)] - (groupOf2(p) === groupOf2(X) ? 0 : 1) >= MIN_ROSTER[groupOf2(p)]);
    const fit = hasWants(wants) ? spare.filter((p) => matchesWants(wants, p)) : spare.filter((p) => groupOf2(p) !== groupOf2(X) || cu.need[groupOf2(p)] > 0);
    if (!fit.length) return null;
    const opts = [];
    const sorted = [...fit].sort((a, b) => b.overall - a.overall).slice(0, 12);
    for (const p of sorted) {
      const r = valueFor(cf, p) / vx;
      if (r >= 0.8 && r <= 1.05) opts.push({ ids: [p], score: Math.abs(r - 0.97) - p.overall / 400 });
    }
    const filler = spare.filter((p) => p.overall >= 62).sort((a, b) => tradeValue(a) - tradeValue(b)).slice(0, 8);
    for (const p of sorted)
      for (const q of filler) {
        if (q.id === p.id) continue;
        const r = (valueFor(cf, p) + valueFor(cf, q)) / vx;
        if (r >= 0.85 && r <= 1.05) opts.push({ ids: [p, q], score: Math.abs(r - 0.97) + 0.05 - p.overall / 400 });
      }
    opts.sort((a, b) => a.score - b.score);
    for (const o of opts.slice(0, 10)) {
      const give = o.ids.map((p) => p.id);
      if (!clubAccepts(state, fromId, give, [X.id], 0.95).ok) continue;
      if (userSideProblem(state, [X.id], give)) continue;
      const main = o.ids[0];
      const why = block.length ? `${F.name} \u043E\u0442\u043A\u043B\u0438\u043A\u0430\u0435\u0442\u0441\u044F \u043D\u0430 \u0432\u0430\u0448 \u0431\u043B\u043E\u043A \u043E\u0431\u043C\u0435\u043D\u043E\u0432: \u0438\u043D\u0442\u0435\u0440\u0435\u0441\u0435\u043D ${X.name}` : `${F.name} \u0432\u0438\u0434\u0438\u0442 \u0432\u0430\u0448 \u0437\u0430\u043F\u0440\u043E\u0441 \u0438 \u0438\u0449\u0435\u0442 ${GROUP_ONE[groupOf2(X)]}`;
      return { give, get: [X.id], reason: `${why}; \u0432\u0437\u0430\u043C\u0435\u043D \u2014 ${POS_LONG[main.position]} ${main.name} (${main.age} \u043B.)${hasWants(wants) ? ", \u043A\u0430\u043A \u0432\u044B \u0438 \u043F\u0440\u043E\u0441\u0438\u043B\u0438" : ""}` };
    }
    return null;
  }
  function shopTradeBlock(state) {
    const w = tradeWindow(state);
    if (!w.open) return { offers: [], error: "\u041E\u043A\u043D\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u0432 \u0437\u0430\u043A\u0440\u044B\u0442\u043E" };
    const tb = ensureTradeBlock(state);
    if (!userBlockPlayers(state).length && !hasWants(tb.wants)) return { offers: [], error: "\u0412\u044B\u0441\u0442\u0430\u0432\u044C\u0442\u0435 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u043D\u0430 \u043E\u0431\u043C\u0435\u043D \u0438\u043B\u0438 \u0443\u043A\u0430\u0436\u0438\u0442\u0435, \u043A\u043E\u0433\u043E \u0432\u044B \u0438\u0449\u0435\u0442\u0435" };
    if (tb.lastShopDay != null && state.day - tb.lastShopDay < 7 && state.phase !== "offseason") return { offers: [], error: `\u041A\u043B\u0443\u0431\u044B \u0443\u0436\u0435 \u0438\u0437\u0443\u0447\u0438\u043B\u0438 \u0432\u0430\u0448 \u0431\u043B\u043E\u043A. \u041F\u043E\u0432\u0442\u043E\u0440\u043D\u044B\u0439 \u0437\u0430\u043F\u0440\u043E\u0441 \u2014 \u0447\u0435\u0440\u0435\u0437 ${7 - (state.day - tb.lastShopDay)} \u0434\u043D.` };
    tb.lastShopDay = state.day;
    const freeze = novemberTradeFreeze(state);
    const maxDay = state.phase !== "season" ? state.day + 5 : freeze && state.day < freeze[0] ? freeze[0] - 1 : tradeDeadline(state) - 1;
    const out = [];
    for (const id of shuffled(state.teamOrder.filter((x) => x !== state.userTeamId))) {
      if (out.length >= 3 || state.offers.length + out.length >= 6) break;
      const p = generateBlockProposal(state, id);
      if (!p) continue;
      const clash = [...state.offers, ...out].some((o) => o.get.some((x) => p.get.includes(x)) || o.give.some((x) => p.give.includes(x)));
      if (clash) continue;
      out.push({ id: Date.now() + Math.floor(Math.random() * 1e5), from: id, give: p.give, get: p.get, expires: Math.max(state.day, Math.min(state.day + 5, maxDay)), day: state.day, reason: p.reason });
    }
    return { offers: out, error: out.length ? null : "\u041D\u0438 \u043E\u0434\u0438\u043D \u043A\u043B\u0443\u0431 \u043F\u043E\u043A\u0430 \u043D\u0435 \u0433\u043E\u0442\u043E\u0432 \u043A \u0441\u0434\u0435\u043B\u043A\u0435 \u043D\u0430 \u0432\u0430\u0448\u0438\u0445 \u0443\u0441\u043B\u043E\u0432\u0438\u044F\u0445. \u041E\u0441\u043B\u0430\u0431\u044C\u0442\u0435 \u0442\u0440\u0435\u0431\u043E\u0432\u0430\u043D\u0438\u044F \u0438\u043B\u0438 \u0434\u043E\u0431\u0430\u0432\u044C\u0442\u0435 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0432 \u0431\u043B\u043E\u043A." };
  }
  function maybeIncomingOffer(state) {
    const w = tradeWindow(state);
    if (state.phase !== "season" || !w.open || state.offers.length >= 3) return null;
    const user = state.teams[state.userTeamId];
    const onBlock = user.players.some((id) => state.players[id].tradeFlag === "block");
    const wants = hasWants(state.tradeBlock?.wants);
    if (Math.random() > 0.09 * deadlineHeat(state) * (onBlock ? 1.6 : 1) * (wants ? 1.25 : 1)) return null;
    const freeze = novemberTradeFreeze(state);
    const maxDay = freeze && state.day < freeze[0] ? freeze[0] - 1 : tradeDeadline(state) - 1;
    if (maxDay < state.day) return null;
    for (const id of shuffled(state.teamOrder.filter((x) => x !== user.id)).slice(0, 6)) {
      const p = (onBlock || wants) && Math.random() < 0.65 ? generateBlockProposal(state, id) ?? generateProposal(state, id, user.id) : generateProposal(state, id, user.id);
      if (!p) continue;
      if (state.offers.some((o) => o.get.some((x) => p.get.includes(x)) || o.give.some((x) => p.give.includes(x)))) continue;
      return { id: Date.now() + Math.floor(Math.random() * 1e3), from: id, give: p.give, get: p.get, expires: Math.min(state.day + 5, maxDay), day: state.day, reason: p.reason };
    }
    return null;
  }
  var describe = (p) => `${p.name} (${POS_RU[p.position]}, ${p.age} \u043B., ${p.overall})`;
  function maybeAiTrade(state) {
    if (state.phase !== "season" || !tradeWindow(state).open || Math.random() > 0.2 * deadlineHeat(state)) return null;
    const others = shuffled(state.teamOrder.filter((id) => id !== state.userTeamId));
    if (others.length < 2) return null;
    const aId = others[0];
    for (const bId of others.slice(1, 5)) {
      const p = generateProposal(state, aId, bId);
      if (!p) continue;
      if (!clubAccepts(state, bId, p.get, p.give, 1).ok) continue;
      const P = state.players;
      const text = `\u041E\u0431\u043C\u0435\u043D: ${state.teams[aId].name} \u043F\u043E\u043B\u0443\u0447\u0430\u0435\u0442 ${p.get.map((id) => describe(P[id])).join(", ")} \u0438\u0437 \u043A\u043B\u0443\u0431\u0430 ${state.teams[bId].name} \u0437\u0430 ${p.give.map((id) => describe(P[id])).join(" \u0438 ")}. ${p.reason}.`;
      executeTrade(state, aId, bId, p.give, p.get);
      return { id: 0, day: state.day, type: "trade", text };
    }
    return null;
  }

  // src/game/lineupEdit.ts
  var SPECIAL_SIZE = { pp: 5, pk: 4 };
  var unitsOf = (kind) => kind === "pp" ? ["pp1", "pp2"] : ["pk1", "pk2"];
  function cloneLineup(L) {
    return {
      F: L.F.map((l) => [...l]),
      D: L.D.map((l) => [...l]),
      pp1: [...L.pp1],
      pp2: [...L.pp2],
      pk1: [...L.pk1],
      pk2: [...L.pk2],
      starterG: L.starterG,
      backupG: L.backupG,
      u20F: L.u20F ?? null,
      u20D: L.u20D ?? null
    };
  }
  var pad = (ids, n) => [...ids, ...Array(Math.max(0, n - ids.length)).fill(null)].slice(0, n);
  var dressedSkaters = (L) => new Set([...L.F.flat(), ...L.D.flat()].filter((x) => !!x));
  function dedupeLineup(L, prev) {
    const seen = /* @__PURE__ */ new Set();
    const unique = (ids) => ids.map((id) => {
      if (!id || seen.has(id)) return null;
      seen.add(id);
      return id;
    });
    const even = unique([...L.F.flat(), ...L.D.flat(), L.starterG, L.backupG]);
    let n = 0;
    L.F = L.F.map((line) => line.map(() => even[n++] ?? null));
    L.D = L.D.map((line) => line.map(() => even[n++] ?? null));
    L.starterG = even[n++] ?? null;
    L.backupG = even[n++] ?? null;
    if (L.u20F && seen.has(L.u20F)) L.u20F = null;
    else if (L.u20F) seen.add(L.u20F);
    if (L.u20D && seen.has(L.u20D)) L.u20D = null;
    else if (L.u20D) seen.add(L.u20D);
    const dressed = dressedSkaters(L);
    const successor = (id) => {
      if (!prev) return null;
      for (const k of ["F", "D"])
        for (let i = 0; i < prev[k].length; i++) {
          const j = prev[k][i].indexOf(id);
          if (j >= 0) return L[k][i]?.[j] ?? null;
        }
      return null;
    };
    for (const kind of ["pp", "pk"]) {
      const all = unitsOf(kind).flatMap((u) => L[u]);
      const sp = /* @__PURE__ */ new Set();
      for (const u of unitsOf(kind)) {
        L[u] = pad(L[u], SPECIAL_SIZE[kind]).map((id) => {
          if (id && !dressed.has(id)) {
            const next = successor(id);
            id = next && dressed.has(next) && !all.includes(next) ? next : null;
          }
          if (!id || sp.has(id)) return null;
          sp.add(id);
          return id;
        });
      }
    }
  }
  function findSpecial(L, kind, id) {
    for (const unit of unitsOf(kind)) {
      const idx = L[unit].indexOf(id);
      if (idx >= 0) return { unit, idx };
    }
    return null;
  }
  function assignSpecial(L, unit, idx, id) {
    const kind = unit.startsWith("pp") ? "pp" : "pk";
    for (const u of unitsOf(kind)) L[u] = pad(L[u], SPECIAL_SIZE[kind]);
    const cur = L[unit][idx] ?? null;
    if (id) {
      const at = findSpecial(L, kind, id);
      if (at && !(at.unit === unit && at.idx === idx)) L[at.unit][at.idx] = cur;
    }
    L[unit][idx] = id;
  }
  function autoSpecialTeams(L, P, kind) {
    const u = buildSpecialUnits(L, P);
    if (kind !== "pk") {
      L.pp1 = u.pp1;
      L.pp2 = u.pp2;
    }
    if (kind !== "pp") {
      L.pk1 = u.pk1;
      L.pk2 = u.pk2;
    }
  }

  // godot/runtime/live-coaching-v4.ts
  var pullNote = (team) => `\u26A1 \u041F\u0423\u0421\u0422\u042B\u0415 \u0412\u041E\u0420\u041E\u0422\u0410! \xAB${team.short}\xBB \u043C\u0435\u043D\u044F\u0435\u0442 \u0432\u0440\u0430\u0442\u0430\u0440\u044F \u043D\u0430 \u0448\u0435\u0441\u0442\u043E\u0433\u043E \u043F\u043E\u043B\u0435\u0432\u043E\u0433\u043E \u0438\u0433\u0440\u043E\u043A\u0430!`;
  var returnNote = (team) => `\u0412\u0440\u0430\u0442\u0430\u0440\u044C \xAB${team.short}\xBB \u0432\u043E\u0437\u0432\u0440\u0430\u0449\u0430\u0435\u0442\u0441\u044F \u0432 \u0432\u043E\u0440\u043E\u0442\u0430.`;
  function manualEmptyStates(step, events, state, game) {
    let empty = !!step.emptyNet;
    const team = state.teams[state.userTeamId], side = game.home === state.userTeamId ? 0 : 1;
    return events.map((e) => {
      if (empty && e.type === "goal" && e.team === state.userTeamId && e.score && e.score[side] >= e.score[1 - side]) empty = false;
      if (e.type === "info" && e.team === state.userTeamId && e.text === pullNote(team)) empty = true;
      else if (e.type === "info" && e.team === state.userTeamId && e.text === returnNote(team)) empty = false;
      return empty;
    });
  }
  function applyLiveInterventions(sim, step, state, game, initial, start, kind) {
    const actions = step.interventions ?? [];
    if (!Array.isArray(actions) || actions.length > 32) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0439 \u0436\u0443\u0440\u043D\u0430\u043B \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0445 \u0432\u043C\u0435\u0448\u0430\u0442\u0435\u043B\u044C\u0441\u0442\u0432");
    if (actions.length && kind === "so") throw new Error("\u0412\u043C\u0435\u0448\u0430\u0442\u0435\u043B\u044C\u0441\u0442\u0432\u043E \u0432\u043E \u0432\u0440\u0435\u043C\u044F \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u043E");
    let events = initial, previous = -1;
    const side = game.home === state.userTeamId ? 0 : 1, team = state.teams[state.userTeamId];
    for (const action of actions) {
      if (!action || typeof action !== "object" || !Number.isFinite(action.elapsed) || action.elapsed < 0 || action.elapsed < previous || !["press", "protect", "timeout", "fore_balanced", "fore_aggressive", "fore_trap", "style_balanced", "style_shoot", "style_cycle", "bench_short", "bench_full", "pull", "return", "goalie", "swap_12", "swap_13", "swap_14", "swap_23", "swap_24", "swap_34"].includes(action.kind)) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u043E\u0435 \u0432\u043C\u0435\u0448\u0430\u0442\u0435\u043B\u044C\u0441\u0442\u0432\u043E");
      const at = start + action.elapsed;
      if (at >= sim.sec) throw new Error("\u041E\u0442\u0440\u0435\u0437\u043E\u043A \u0443\u0436\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D");
      let count = 0;
      while (count < events.length && events[count].sec <= at) count++;
      if (count === 0) throw new Error("\u0414\u043E\u0436\u0434\u0438\u0442\u0435\u0441\u044C \u043D\u0430\u0447\u0430\u043B\u0430 \u043E\u0442\u0440\u0435\u0437\u043A\u0430");
      if (kind === "ot" && events.slice(0, count).some((e) => e.type === "goal")) throw new Error("\u041E\u0432\u0435\u0440\u0442\u0430\u0439\u043C \u0443\u0436\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D \u0433\u043E\u043B\u043E\u043C");
      const revealed = events.slice(0, count), states = manualEmptyStates(step, revealed, state, game), empty = states.length ? states[states.length - 1] : !!step.emptyNet;
      const updated = sim.replanLivePeriod(revealed, at, state.userTeamId, () => {
        sim.setForceEmptyNet(side, empty);
        if (action.kind === "timeout") {
          if (!sim.useTeamTimeout(side, at)) throw new Error("\u0422\u0430\u0439\u043C-\u0430\u0443\u0442 \u0443\u0436\u0435 \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u043E\u0432\u0430\u043D");
          return `\u23F1 \u0422\u0410\u0419\u041C-\u0410\u0423\u0422 (30 \u0441\u0435\u043A) \xAB${team.name}\xBB \u2014 \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u0448\u0442\u0430\u0431 \u0441\u0431\u0438\u0432\u0430\u0435\u0442 \u043A\u0443\u0440\u0430\u0436 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430 \u0438 \u0432\u044B\u043F\u0443\u0441\u043A\u0430\u0435\u0442 \u043B\u0438\u0434\u0435\u0440\u043E\u0432!`;
        }
        if (action.kind === "press") {
          if (sim.tactics[side].forecheck === "aggressive" && sim.tactics[side].style === "shoot") throw new Error("\u041A\u043E\u043C\u0430\u043D\u0434\u0430 \u0443\u0436\u0435 \u0438\u0433\u0440\u0430\u0435\u0442 \u0432 \u0430\u0442\u0430\u043A\u0443");
          sim.setForecheck(side, "aggressive");
          sim.setAttackStyle(side, "shoot");
          return `\u0422\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u043C\u043E\u0441\u0442\u0438\u043A \xAB${team.short}\xBB: \u0412\u0421\u0415 \u0412\u041F\u0415\u0420\u0401\u0414! \u0410\u0433\u0440\u0435\u0441\u0441\u0438\u0432\u043D\u044B\u0439 \u043F\u0440\u0435\u0441\u0441\u0438\u043D\u0433 \u0438 \u0431\u0440\u043E\u0441\u043A\u0438 \u0441 \u043B\u044E\u0431\u044B\u0445 \u043F\u043E\u0437\u0438\u0446\u0438\u0439.`;
        }
        if (action.kind.startsWith("fore_")) {
          const value = action.kind.slice(5);
          if (sim.tactics[side].forecheck === value) throw new Error("\u0424\u043E\u0440\u0447\u0435\u043A \u0443\u0436\u0435 \u0432\u044B\u0431\u0440\u0430\u043D");
          sim.setForecheck(side, value);
          return `\u0422\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u043C\u043E\u0441\u0442\u0438\u043A \xAB${team.short}\xBB: \u0441\u0438\u0441\u0442\u0435\u043C\u0430 \u0444\u043E\u0440\u0447\u0435\u043A\u0438\u043D\u0433\u0430 \u2192 ${FORECHECK_INFO[value].label}`;
        }
        if (action.kind.startsWith("style_")) {
          const value = action.kind.slice(6);
          if (sim.tactics[side].style === value) throw new Error("\u0421\u0442\u0438\u043B\u044C \u0430\u0442\u0430\u043A\u0438 \u0443\u0436\u0435 \u0432\u044B\u0431\u0440\u0430\u043D");
          sim.setAttackStyle(side, value);
          return `\u0422\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u043C\u043E\u0441\u0442\u0438\u043A \xAB${team.short}\xBB: \u0430\u043A\u0446\u0435\u043D\u0442 \u0432 \u0430\u0442\u0430\u043A\u0435 \u2192 ${ATTACK_STYLE_INFO[value].label}`;
        }
        if (action.kind === "bench_short" || action.kind === "bench_full") {
          const on = action.kind === "bench_short";
          if (sim.shortBench[side] === on) throw new Error("\u0420\u0435\u0436\u0438\u043C \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0438 \u0443\u0436\u0435 \u0432\u044B\u0431\u0440\u0430\u043D");
          sim.setShortBench(side, on);
          return on ? `\u0422\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u043C\u043E\u0441\u0442\u0438\u043A \xAB${team.short}\xBB: \u0438\u0433\u0440\u0430 \u0432 \u0442\u0440\u0438 \u0437\u0432\u0435\u043D\u0430 \u2014 \u0447\u0435\u0442\u0432\u0451\u0440\u0442\u043E\u0435 \u0441\u0430\u0434\u0438\u0442\u0441\u044F \u043D\u0430 \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0443.` : `\u0422\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u043C\u043E\u0441\u0442\u0438\u043A \xAB${team.short}\xBB: \u0441\u043D\u043E\u0432\u0430 \u0432 \u0447\u0435\u0442\u044B\u0440\u0435 \u0437\u0432\u0435\u043D\u0430.`;
        }
        if (action.kind === "pull" || action.kind === "return") {
          const on = action.kind === "pull";
          if (empty === on) throw new Error(on ? "\u0412\u0440\u0430\u0442\u0430\u0440\u044C \u0443\u0436\u0435 \u0441\u043D\u044F\u0442" : "\u0412\u0440\u0430\u0442\u0430\u0440\u044C \u0443\u0436\u0435 \u0432 \u0432\u043E\u0440\u043E\u0442\u0430\u0445");
          sim.setForceEmptyNet(side, on);
          return on ? pullNote(team) : returnNote(team);
        }
        if (action.kind.startsWith("swap_")) {
          const i = Number(action.kind[5]) - 1, j = Number(action.kind[6]) - 1, L = cloneLineup(sim.team(side).lineup);
          if (!L.F[i] || !L.F[j] || !L.D[i % 3] || !L.D[j % 3]) throw new Error("\u0417\u0432\u0435\u043D\u044C\u044F \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B");
          [L.F[i], L.F[j]] = [L.F[j], L.F[i]];
          [L.D[i % 3], L.D[j % 3]] = [L.D[j % 3], L.D[i % 3]];
          sim.setLineup(side, L);
          return `\u0422\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u043C\u043E\u0441\u0442\u0438\u043A \xAB${team.short}\xBB: \u0437\u0432\u0435\u043D\u044C\u044F ${i + 1} \u0438 ${j + 1} \u043F\u043E\u043C\u0435\u043D\u044F\u043B\u0438\u0441\u044C \u043C\u0435\u0441\u0442\u0430\u043C\u0438.`;
        }
        if (action.kind === "goalie") {
          const L = cloneLineup(sim.team(side).lineup);
          if (!L.backupG || !state.players[L.backupG] || isUnavailable(state.players[L.backupG], state.phase)) throw new Error("\u0417\u0430\u043F\u0430\u0441\u043D\u043E\u0439 \u0432\u0440\u0430\u0442\u0430\u0440\u044C \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
          const old = L.starterG;
          L.starterG = L.backupG;
          L.backupG = old;
          sim.setLineup(side, L);
          sim.setGoalie(side, L.starterG);
          const name = state.players[L.starterG]?.name ?? "\u0431\u044D\u043A\u0430\u043F";
          return `\u{1F504} \u0417\u0430\u043C\u0435\u043D\u0430 \u0432\u0440\u0430\u0442\u0430\u0440\u044F \xAB${team.short}\xBB: \u0432 \u0438\u0433\u0440\u0443 \u0432\u0441\u0442\u0443\u043F\u0430\u0435\u0442 ${name}!`;
        }
        if (sim.tactics[side].forecheck === "trap" && sim.tactics[side].style === "cycle" && sim.shortBench[side]) throw new Error("\u041A\u043E\u043C\u0430\u043D\u0434\u0430 \u0443\u0436\u0435 \u0443\u0434\u0435\u0440\u0436\u0438\u0432\u0430\u0435\u0442 \u0441\u0447\u0451\u0442");
        sim.setForecheck(side, "trap");
        sim.setAttackStyle(side, "cycle");
        sim.setShortBench(side, true);
        return `\u0422\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u043C\u043E\u0441\u0442\u0438\u043A \xAB${team.short}\xBB: \u0437\u0430\u043A\u0440\u044B\u0432\u0430\u0435\u043C\u0441\u044F \u2014 \u043B\u043E\u0432\u0443\u0448\u043A\u0430 \u0432 \u0441\u0440\u0435\u0434\u043D\u0435\u0439 \u0437\u043E\u043D\u0435, \u0434\u0435\u0440\u0436\u0438\u043C \u0448\u0430\u0439\u0431\u0443, \u0442\u0440\u0438 \u0437\u0432\u0435\u043D\u0430.`;
      });
      if (!updated) throw new Error("\u041D\u0435\u0432\u043E\u0437\u043C\u043E\u0436\u043D\u043E \u043F\u0435\u0440\u0435\u0441\u0447\u0438\u0442\u0430\u0442\u044C \u043E\u0442\u0440\u0435\u0437\u043E\u043A");
      if (revealed.some((e, i) => updated[i] !== e)) throw new Error("\u0423\u0436\u0435 \u043F\u043E\u043A\u0430\u0437\u0430\u043D\u043D\u044B\u0435 \u0441\u043E\u0431\u044B\u0442\u0438\u044F \u0438\u0437\u043C\u0435\u043D\u0438\u043B\u0438\u0441\u044C");
      events = updated;
      previous = action.elapsed;
    }
    return events;
  }

  // godot/runtime/live-snapshot-v5.ts
  function installLiveSnapshots(sim) {
    const s = sim;
    if (typeof s.captureSnap !== "function" || typeof s.restoreSnap !== "function" || !Array.isArray(s.goalies) || !Array.isArray(s.gOn) || !s.gMin || !s.teamOf || !Array.isArray(s.forceEmptyNet)) throw new Error("\u041D\u0435\u043F\u043E\u0434\u0434\u0435\u0440\u0436\u0438\u0432\u0430\u0435\u043C\u0430\u044F \u0432\u0435\u0440\u0441\u0438\u044F \u0441\u043D\u0438\u043C\u043A\u0430 \u043C\u0430\u0442\u0447\u0430");
    const capture = s.captureSnap, restore = s.restoreSnap;
    s.captureSnap = function() {
      const snap = capture.call(this);
      snap.godotV5 = { status: this.status, goalies: [...this.goalies], gOn: [...this.gOn], gMin: { ...this.gMin }, teamOf: { ...this.teamOf }, forceEmptyNet: [...this.forceEmptyNet], home: cloneLineup(this.home.lineup), away: cloneLineup(this.away.lineup) };
      return snap;
    };
    s.restoreSnap = function(snap) {
      const extra = snap?.godotV5;
      if (!extra) throw new Error("\u0421\u043D\u0438\u043C\u043E\u043A \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u043E\u0433\u043E \u043C\u0430\u0442\u0447\u0430 \u043D\u0435\u043F\u043E\u043B\u043E\u043D");
      restore.call(this, snap);
      this.status = extra.status;
      this.goalies = [...extra.goalies];
      this.gOn = [...extra.gOn];
      this.gMin = { ...extra.gMin };
      this.teamOf = { ...extra.teamOf };
      this.forceEmptyNet = [...extra.forceEmptyNet];
      this.tactics = [{ ...snap.tactics[0] }, { ...snap.tactics[1] }];
      this.setLineup(0, cloneLineup(extra.home));
      this.setLineup(1, cloneLineup(extra.away));
    };
  }

  // src/game/assistant.ts
  function swapInLineup(L, a, b) {
    const sw = (id) => id === a ? b : id === b ? a : id;
    return {
      ...L,
      F: L.F.map((l) => l.map(sw)),
      D: L.D.map((l) => l.map(sw)),
      pp1: L.pp1.map(sw),
      pp2: L.pp2.map(sw),
      pk1: L.pk1.map(sw),
      pk2: L.pk2.map(sw),
      u20F: L.u20F != null ? sw(L.u20F) : L.u20F,
      u20D: L.u20D != null ? sw(L.u20D) : L.u20D
    };
  }
  function promoteToPP1(L, a, b) {
    const pp1 = L.pp1.map((id) => id === b ? a : id);
    const pp2 = L.pp2.map((id) => id === a ? b : id);
    return { ...L, pp1, pp2 };
  }

  // godot/runtime/intermission-pp-v6.ts
  function validIntermissionPP(sim, change, state, side) {
    if (!change || typeof change !== "object" || Array.isArray(change) || Object.keys(change).some((k) => !["a", "b"].includes(k)) || typeof change.a !== "string" || typeof change.b !== "string" || !change.a || !change.b || change.a === change.b || sim.period < 1 || !["playing", "ot"].includes(sim.status)) return false;
    const { a, b } = change, L = sim.team(side).lineup, team = state.teams[state.userTeamId], dressed = dressedSkaters(L);
    return !!team && Array.isArray(team.players) && L.pp2.includes(a) && L.pp1.includes(b) && !L.pp1.includes(a) && !L.pp2.includes(b) && [a, b].every((id) => dressed.has(id) && team.players.includes(id) && state.players[id]?.teamId === state.userTeamId && !isUnavailable(state.players[id], state.phase));
  }
  function applyIntermissionPP(sim, step, state, side) {
    if (step.ppChange === void 0) return;
    if (!validIntermissionPP(sim, step.ppChange, state, side)) throw new Error("\u0418\u0433\u0440\u043E\u043A\u0438 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0430 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B \u0438\u043B\u0438 \u043F\u0435\u0440\u0435\u0441\u0442\u0430\u043D\u043E\u0432\u043A\u0430 \u043D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u0430");
    const { a, b } = step.ppChange;
    sim.setLineup(side, promoteToPP1(sim.team(side).lineup, a, b));
  }

  // godot/runtime/intermission-swap-v7.ts
  function validIntermissionSwap(sim, change, state, side) {
    if (!change || typeof change !== "object" || Array.isArray(change) || Object.keys(change).some((k) => !["a", "b"].includes(k)) || typeof change.a !== "string" || typeof change.b !== "string" || !change.a || !change.b || change.a === change.b || sim.period < 1 || !["playing", "ot"].includes(sim.status)) return false;
    const L = sim.team(side).lineup, team = state.teams[state.userTeamId];
    const skaters = [...L.F.flat(), ...L.D.flat(), L.u20F, L.u20D].filter((id) => !!id);
    return !!team && Array.isArray(team.players) && [change.a, change.b].every((id) => skaters.filter((x) => x === id).length === 1 && team.players.includes(id) && state.players[id]?.teamId === state.userTeamId && !isUnavailable(state.players[id], state.phase));
  }
  function applyIntermissionSwap(sim, step, state, side) {
    if (step.swapChange === void 0) return;
    if (!validIntermissionSwap(sim, step.swapChange, state, side)) throw new Error("\u0418\u0433\u0440\u043E\u043A\u0438 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B \u0438\u043B\u0438 \u043F\u0435\u0440\u0435\u0441\u0442\u0430\u043D\u043E\u0432\u043A\u0430 \u043D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u0430");
    const { a, b } = step.swapChange;
    sim.setLineup(side, swapInLineup(sim.team(side).lineup, a, b));
  }

  // src/game/hockeyIQ.ts
  function roleDecisions(role) {
    return {
      shot: role === "sniper" ? 1.22 : role === "dangler" ? 0.9 : role === "stayHome" ? 0.78 : 1,
      pass: role === "dangler" || role === "twoWay" ? 0.85 : role === "sniper" ? 1.12 : 1,
      netFront: role === "power" ? -3 : role === "sniper" ? -0.8 : 0,
      slot: role === "sniper" ? -2.5 : role === "dangler" ? -0.8 : 0
    };
  }
  var COACH_PLANS = {
    balance: { label: "\u0411\u0430\u043B\u0430\u043D\u0441", benefit: "\u041F\u043E\u0434\u0434\u0435\u0440\u0436\u043A\u0430 \u0430\u0442\u0430\u043A\u0438 \u0431\u0435\u0437 \u043F\u043E\u0441\u0442\u043E\u044F\u043D\u043D\u043E\u0433\u043E \u0440\u0438\u0441\u043A\u0430.", risk: "\u041C\u0435\u043D\u044C\u0448\u0435 \u0434\u0430\u0432\u043B\u0435\u043D\u0438\u044F \u043D\u0430 \u043F\u0435\u0440\u0432\u044B\u0439 \u043F\u0430\u0441 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430.", forecheck: "balanced", style: "balanced", breakout: 0 },
    pressure: { label: "\u0412\u044B\u0441\u043E\u043A\u0438\u0439 \u043F\u0440\u0435\u0441\u0441\u0438\u043D\u0433", benefit: "\u0411\u043E\u043B\u044C\u0448\u0435 \u0434\u0430\u0432\u043B\u0435\u043D\u0438\u044F \u0438 \u0431\u044B\u0441\u0442\u0440\u044B\u0445 \u0431\u0440\u043E\u0441\u043A\u043E\u0432 \u043F\u043E\u0441\u043B\u0435 \u043E\u0442\u0431\u043E\u0440\u0430.", risk: "\u041F\u0440\u043E\u0432\u0430\u043B \u043F\u0435\u0440\u0432\u043E\u0439 \u043B\u0438\u043D\u0438\u0438 \u043E\u0442\u043A\u0440\u044B\u0432\u0430\u0435\u0442 \u043F\u0440\u043E\u0441\u0442\u0440\u0430\u043D\u0441\u0442\u0432\u043E \u0437\u0430 \u0441\u043F\u0438\u043D\u043E\u0439.", forecheck: "aggressive", style: "shoot", breakout: 1 },
    control: { label: "\u041A\u043E\u043D\u0442\u0440\u043E\u043B\u044C \u0448\u0430\u0439\u0431\u044B", benefit: "\u041F\u043E\u0434\u0434\u0435\u0440\u0436\u043A\u0430 \u043A\u043E\u0440\u043E\u0442\u043A\u043E\u0433\u043E \u043F\u0430\u0441\u0430 \u0438 \u043F\u043E\u0438\u0441\u043A \u043F\u043E\u0437\u0438\u0446\u0438\u0438 \u0432 \u0437\u043E\u043D\u0435.", risk: "\u041F\u0435\u0440\u0435\u0434\u0435\u0440\u0436\u043A\u0430 \u043F\u043E\u0437\u0432\u043E\u043B\u044F\u0435\u0442 \u043E\u0431\u043E\u0440\u043E\u043D\u0435 \u0437\u0430\u043A\u0440\u044B\u0442\u044C \u0431\u0440\u043E\u0441\u043E\u043A.", forecheck: "balanced", style: "cycle", breakout: 2 },
    safe: { label: "\u0417\u0430\u043A\u0440\u044B\u0442\u044C \u0446\u0435\u043D\u0442\u0440", benefit: "\u041A\u043E\u043C\u043F\u0430\u043A\u0442\u043D\u0430\u044F \u0441\u0440\u0435\u0434\u043D\u044F\u044F \u0437\u043E\u043D\u0430 \u0438 \u043D\u0430\u0434\u0451\u0436\u043D\u044B\u0439 \u0432\u044B\u0445\u043E\u0434.", risk: "\u041C\u0435\u043D\u044C\u0448\u0435 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0432 \u0433\u043B\u0443\u0431\u0438\u043D\u0435 \u0430\u0442\u0430\u043A\u0438.", forecheck: "trap", style: "balanced", breakout: 2 }
  };
  function trainingReadiness(load = 0) {
    const safe = Number.isFinite(load) ? load : 0;
    return 1 - 0.12 * Math.max(0, Math.min(1, (safe - 50) / 50));
  }

  // src/game/seasonAssistant.ts
  function recordedGames(s, team) {
    return s.schedule.flat().filter((g) => g.played && g.result && (g.home === team || g.away === team)).sort((a, b) => a.day - b.day || a.id - b.id);
  }
  var attempts = (g) => (g.result?.events ?? []).filter((e) => ["shot", "goal", "miss"].includes(e.type) && e.strength !== "SO");
  function opponentBrief(s, opponent) {
    const games = recordedGames(s, opponent).slice(-8);
    const shots = games.flatMap(attempts).filter((e) => e.team === opponent);
    const located = shots.filter((e) => e.zone);
    const slot = located.filter((e) => e.zone === "slot" || e.zone === "crease").length;
    const missingXg = shots.filter((e) => !Number.isFinite(e.xg)).length;
    const creators = /* @__PURE__ */ new Map();
    for (const e of shots) if (e.player && Number.isFinite(e.xg)) creators.set(e.player, (creators.get(e.player) ?? 0) + e.xg);
    const systems = games.flatMap((g) => attempts(g).filter((e) => e.team === opponent).map((e) => e.systems?.[g.home === opponent ? 0 : 1]).filter((t) => !!t));
    const aggressive = systems.filter((t) => t.forecheck === "aggressive").length;
    const plan = located.length >= 12 && slot / located.length >= 0.4 ? "safe" : systems.length >= 12 && aggressive / systems.length >= 0.5 ? "control" : "balance";
    return {
      games: games.length,
      missingXg,
      attempts: shots.length,
      located: located.length,
      slot,
      systems: systems.length,
      aggressive,
      plan,
      reason: plan === "safe" ? "\u0427\u0430\u0441\u0442\u043E \u0431\u0440\u043E\u0441\u0430\u044E\u0442 \u0438\u0437 \u0441\u043B\u043E\u0442\u0430 \u0438 \u0441 \u043F\u044F\u0442\u0430\u043A\u0430: \u043F\u043E\u043F\u0440\u043E\u0431\u0443\u0439\u0442\u0435 \u0437\u0430\u043A\u0440\u044B\u0442\u044C \u0446\u0435\u043D\u0442\u0440." : plan === "control" ? "\u0412 \u0437\u0430\u043F\u0438\u0441\u0430\u043D\u043D\u044B\u0445 \u0430\u0442\u0430\u043A\u0430\u0445 \u0447\u0430\u0441\u0442\u043E \u0432\u043A\u043B\u044E\u0447\u0430\u043B\u0438 \u0432\u044B\u0441\u043E\u043A\u0438\u0439 \u043F\u0440\u0435\u0441\u0441\u0438\u043D\u0433: \u043F\u043E\u043F\u0440\u043E\u0431\u0443\u0439\u0442\u0435 \u043A\u043E\u0440\u043E\u0442\u043A\u0443\u044E \u043F\u043E\u0434\u0434\u0435\u0440\u0436\u043A\u0443 \u043F\u0430\u0441\u0430." : "\u0423\u0431\u0435\u0434\u0438\u0442\u0435\u043B\u044C\u043D\u043E\u0433\u043E \u0441\u0438\u0433\u043D\u0430\u043B\u0430 \u0434\u043B\u044F \u0441\u043F\u0435\u0446\u0438\u0430\u043B\u044C\u043D\u043E\u0433\u043E \u043F\u043B\u0430\u043D\u0430 \u043D\u0435\u0442. \u041D\u0430\u0447\u043D\u0438\u0442\u0435 \u0441 \u0431\u0430\u043B\u0430\u043D\u0441\u0430.",
      threats: [...creators].sort((a, b) => b[1] - a[1]).slice(0, 3),
      caveat: "\u0412\u044B\u0445\u043E\u0434\u044B \u0438\u0437 \u0437\u043E\u043D\u044B \u0438 \u043F\u043E\u0442\u0435\u0440\u0438 \u043F\u0440\u043E\u0442\u043E\u043A\u043E\u043B \u043D\u0435 \u0444\u0438\u043A\u0441\u0438\u0440\u0443\u0435\u0442: \u043F\u043E \u043D\u0438\u043C \u0441\u043E\u0432\u0435\u0442\u043E\u0432 \u043D\u0435\u0442. \u0423\u0441\u0442\u0430\u043D\u043E\u0432\u043A\u0438 \u043F\u043E\u043A\u0430\u0437\u0430\u043D\u044B \u043D\u0430 \u0431\u0440\u043E\u0441\u043A\u043E\u0432\u044B\u0445 \u0441\u043E\u0431\u044B\u0442\u0438\u044F\u0445, \u0430 \u043D\u0435 \u043F\u043E \u0432\u0440\u0435\u043C\u0435\u043D\u0438 \u0432\u043B\u0430\u0434\u0435\u043D\u0438\u044F."
    };
  }
  function checkpointDecision(s, label) {
    const t = s.teams[s.userTeamId];
    t.decisionLog = [...t.decisionLog ?? [], { season: s.league.season, day: s.day, label: label.slice(0, 150), playedIds: recordedGames(s, t.id).map((g) => g.id), tactics: { ...getTeamTactics(t) }, focus: t.management?.focus ?? "balanced", trainingWeek: t.weeklyTraining ? [...t.weeklyTraining.days] : void 0, units: [...t.lineup.F, ...t.lineup.D].map((ids) => ids.filter((id) => !!id).sort()) }].slice(-12);
  }
  function prepareForOpponent(s, gameId, plan) {
    const g = s.schedule.flat().find((g2) => g2.id === gameId);
    if (!g || g.played || g.day < s.day || g.home !== s.userTeamId && g.away !== s.userTeamId) return "\u042D\u0442\u043E\u0442 \u043C\u0430\u0442\u0447 \u0443\u0436\u0435 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0434\u043B\u044F \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u043A\u0438.";
    if (!Object.prototype.hasOwnProperty.call(COACH_PLANS, plan)) return "\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B\u0439 \u043F\u043B\u0430\u043D.";
    const t = s.teams[s.userTeamId], p = COACH_PLANS[plan];
    const current = getTeamTactics(t);
    if (current.forecheck === p.forecheck && current.style === p.style) return null;
    t.tactics = { ...current, forecheck: p.forecheck, style: p.style };
    if (t.management) t.management.lastAction = `\u041F\u043B\u0430\u043D \u043F\u0440\u043E\u0442\u0438\u0432 ${s.teams[g.home === t.id ? g.away : g.home].short}: ${p.label}. ${p.risk}`;
    checkpointDecision(s, `\u041F\u0440\u043E\u0442\u0438\u0432 ${s.teams[g.home === t.id ? g.away : g.home].short}: ${p.label}`);
    return null;
  }
  function metrics(games, team, unit) {
    let xf = 0, xa = 0, samples = 0, missing = 0;
    const covered = /* @__PURE__ */ new Set();
    for (const g of games) for (const e of attempts(g)) {
      if (e.strength !== "EV") continue;
      if (unit) {
        const ice = e.ice?.[g.home === team ? 0 : 1] ?? [];
        if (!unit.every((id) => ice.includes(id))) continue;
      }
      if (!Number.isFinite(e.xg)) {
        missing++;
        continue;
      }
      if (e.team !== g.home && e.team !== g.away) continue;
      if (e.team === team) xf += e.xg;
      else xa += e.xg;
      samples++;
      covered.add(g.id);
    }
    return { xf, xa, samples, missing, games: games.length, coveredGames: covered.size };
  }
  function decisionReview(s, index = 0) {
    const t = s.teams[s.userTeamId], decision = [...t.decisionLog ?? []].reverse().filter((d) => d.season === s.league.season)[index];
    if (!decision) return null;
    const games = recordedGames(s, t.id);
    const before = games.filter((g) => decision.playedIds.includes(g.id)).slice(-5);
    const after = games.filter((g) => !decision.playedIds.includes(g.id)).slice(0, 5);
    const a = metrics(before, t.id), b = metrics(after, t.id);
    const ready = a.coveredGames >= 3 && b.coveredGames >= 3 && a.coveredGames === a.games && b.coveredGames === b.games && a.missing === 0 && b.missing === 0 && a.samples >= 20 && b.samples >= 20;
    const unitRows = decision.units.filter((u) => u.length === 2 || u.length === 3).map((ids) => ({ ids, before: metrics(before, t.id, ids), after: metrics(after, t.id, ids) }));
    return {
      decision,
      before: a,
      after: b,
      ready,
      units: unitRows,
      delta: ready ? (b.xf - b.xa) / b.games - (a.xf - a.xa) / a.games : null,
      caution: "\u041D\u0430\u0431\u043B\u044E\u0434\u0435\u043D\u0438\u0435, \u043D\u0435 \u043F\u0440\u0438\u0447\u0438\u043D\u043D\u044B\u0439 \u044D\u0444\u0444\u0435\u043A\u0442. \u0420\u0430\u0437\u043D\u044B\u0435 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0438, \u0441\u043E\u0441\u0442\u0430\u0432\u044B \u0438 \u0434\u0440\u0443\u0433\u0438\u0435 \u0440\u0435\u0448\u0435\u043D\u0438\u044F \u0432\u043B\u0438\u044F\u044E\u0442 \u043D\u0430 \u0440\u0435\u0437\u0443\u043B\u044C\u0442\u0430\u0442. \u0422\u043E\u043B\u044C\u043A\u043E EV \u0438 \u0437\u0430\u043F\u0438\u0441\u0430\u043D\u043D\u044B\u0439 xG; \u043D\u0435 \u043D\u0430 60 \u043C\u0438\u043D\u0443\u0442. \u041F\u043E\u0442\u0435\u0440\u0438 \u043D\u0435 \u0441\u0440\u0430\u0432\u043D\u0438\u0432\u0430\u044E\u0442\u0441\u044F: \u0438\u0445 \u043D\u0435\u0442 \u0432 \u043F\u0440\u043E\u0442\u043E\u043A\u043E\u043B\u0435."
    };
  }

  // src/game/weeklyTraining.ts
  var TRAINING_WEEKS = [
    { label: "\u0412\u043E\u0441\u0441\u0442\u0430\u043D\u043E\u0432\u0438\u0442\u0435\u043B\u044C\u043D\u0430\u044F \u043D\u0435\u0434\u0435\u043B\u044F", days: ["recovery", "recovery", "recovery", "balanced", "balanced", "recovery", "recovery"] },
    { label: "\u0421\u044B\u0433\u0440\u0430\u0442\u044C \u0441\u043E\u0447\u0435\u0442\u0430\u043D\u0438\u044F", days: ["chemistry", "chemistry", "chemistry", "recovery", "chemistry", "balanced", "recovery"] },
    { label: "\u0411\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u043E \u043A \u043C\u0430\u0442\u0447\u0443", days: ["special", "special", "special", "recovery", "balanced", "balanced", "recovery"] },
    { label: "\u0420\u0430\u0437\u0432\u0438\u0442\u0438\u0435 \u043C\u043E\u043B\u043E\u0434\u0451\u0436\u0438", days: ["skills", "skills", "skills", "recovery", "skills", "balanced", "recovery"] }
  ];
  function setTrainingWeek(s, days) {
    if (s.phase === "offseason") return "\u041D\u0435\u0434\u0435\u043B\u044C\u043D\u044B\u0439 \u0446\u0438\u043A\u043B \u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0432 \u0441\u0435\u0437\u043E\u043D\u0435 \u0438 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444.";
    const t = s.teams[s.userTeamId];
    if (days === null) {
      delete t.weeklyTraining;
      if (t.management) t.management.lastAction = "\u041D\u0435\u0434\u0435\u043B\u044C\u043D\u044B\u0439 \u0446\u0438\u043A\u043B \u0432\u044B\u043A\u043B\u044E\u0447\u0435\u043D. \u0422\u0435\u043A\u0443\u0449\u0438\u0439 \u0444\u043E\u043A\u0443\u0441 \u0441\u043E\u0445\u0440\u0430\u043D\u0451\u043D.";
      return null;
    }
    if (days.length !== 7 || days.some((f) => !Object.prototype.hasOwnProperty.call(TEAM_FOCUS, f))) return "\u041D\u0443\u0436\u043D\u044B \u0441\u0435\u043C\u044C \u043A\u043E\u0440\u0440\u0435\u043A\u0442\u043D\u044B\u0445 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043E\u0447\u043D\u044B\u0445 \u0434\u043D\u0435\u0439.";
    const m = ensureTeamManagement(t);
    t.weeklyTraining = { days: [...days], cursor: 0 };
    m.lastAction = "\u0421\u043E\u0445\u0440\u0430\u043D\u0451\u043D \u043F\u043E\u0432\u0442\u043E\u0440\u044F\u044E\u0449\u0438\u0439\u0441\u044F \u0446\u0438\u043A\u043B \u043D\u0430 7 \u043A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u043D\u044B\u0445 \u0434\u043D\u0435\u0439.";
    if (m.focus !== days[0]) {
      m.focus = days[0];
      m.focusDays = 0;
    }
    return null;
  }

  // src/game/playStyle.ts
  function archetypeOf(p) {
    if (!p || p.position === "G") return "twoWay";
    const s = p.skills ?? {}, v = (x, d = 62) => x ?? d;
    const skate = v(s.skating), shoot = v(s.shooting), hands = v(s.puckControl, v(s.puckHandling)), check = v(s.checking), def = v(s.defense), pass = v(s.passing);
    const size = Math.max(0, Math.min(4, ((p.height ?? 185) - 185) * 0.2 + ((p.weight ?? 88) - 88) * 0.12));
    if (p.position === "D") {
      const lean = (skate + hands + shoot + pass) / 4 - (def + check + size) / 2 + 8;
      return lean > 3.5 ? "offD" : lean < -2.5 ? "stayHome" : "twoWay";
    }
    const mean2 = (skate + shoot + hands + check + def + pass) / 6;
    const cand2 = [["sniper", shoot - mean2 - 3], ["dangler", hands - mean2 - 0.5], ["speed", skate - mean2 - 0.5], ["power", check + size - mean2 + 3.5]];
    const best = cand2.reduce((b, c) => c[1] > b[1] ? c : b);
    return best[1] > 2 ? best[0] : "twoWay";
  }

  // src/game/shootout.ts
  function soTally(att) {
    const t = [0, 0];
    for (const a of att) if (a.goal) t[a.side]++;
    return t;
  }
  function soNext(att, first = 0, rounds = 3) {
    const taken = [0, 0];
    for (const a of att) taken[a.side]++;
    const [g0, g1] = soTally(att);
    const second = 1 - first;
    const n = taken[0] + taken[1];
    if (n < 2 * rounds) {
      if (g0 > g1 + (rounds - taken[1]) || g1 > g0 + (rounds - taken[0])) return null;
      return { side: n % 2 === 0 ? first : second, round: Math.floor(n / 2) + 1 };
    }
    if (taken[0] === taken[1]) return g0 !== g1 ? null : { side: first, round: taken[0] + 1 };
    return { side: taken[first] > taken[second] ? second : first, round: Math.max(taken[0], taken[1]) };
  }
  function soShooter(order, round2) {
    return order.length ? order[(round2 - 1) % order.length] : null;
  }

  // src/game/penalties.ts
  var PEN_KIND_LABEL = {
    minor: "\u043C\u0430\u043B\u044B\u0439 \u0448\u0442\u0440\u0430\u0444",
    bench: "\u043C\u0430\u043B\u044B\u0439 \u0441\u043A\u0430\u043C\u0435\u0435\u0447\u043D\u044B\u0439 \u0448\u0442\u0440\u0430\u0444",
    double: "\u0434\u0432\u043E\u0439\u043D\u043E\u0439 \u043C\u0430\u043B\u044B\u0439 \u0448\u0442\u0440\u0430\u0444",
    major: "\u0431\u043E\u043B\u044C\u0448\u043E\u0439 \u0448\u0442\u0440\u0430\u0444",
    misconduct: "\u0434\u0438\u0441\u0446\u0438\u043F\u043B\u0438\u043D\u0430\u0440\u043D\u044B\u0439 \u0448\u0442\u0440\u0430\u0444",
    game: "\u0434\u0438\u0441\u0446\u0438\u043F\u043B\u0438\u043D\u0430\u0440\u043D\u044B\u0439 \u0448\u0442\u0440\u0430\u0444 \u0434\u043E \u043A\u043E\u043D\u0446\u0430 \u043C\u0430\u0442\u0447\u0430",
    match: "\u043C\u0430\u0442\u0447-\u0448\u0442\u0440\u0430\u0444"
  };
  var SHORT_MIN = { minor: 2, bench: 2, double: 4, major: 5, misconduct: 0, game: 0, match: 5 };
  var PIM = { minor: 2, bench: 2, double: 4, major: 5, misconduct: 10, game: 20, match: 25 };
  var GM_SHORT = "\u0414\u0434\u041A\u041C";
  var EJECT_END = 1e7;
  function pimOf(c) {
    return PIM[c.kind] + (c.plus === "misconduct" ? 10 : c.plus === "game" ? 20 : 0);
  }
  function ejects(c) {
    return c.kind === "game" || c.kind === "match" || c.plus === "game";
  }
  function penLength(c) {
    const base = c.kind === "double" ? "2+2" : c.kind === "misconduct" ? "10" : String(SHORT_MIN[c.kind]);
    if (c.kind === "game") return GM_SHORT;
    if (c.kind === "match") return "\u043C\u0430\u0442\u0447-\u0448\u0442\u0440\u0430\u0444";
    if (c.plus === "game") return `${base} \u043C\u0438\u043D + ${GM_SHORT}`;
    if (c.plus === "misconduct") return `${base}+10 \u043C\u0438\u043D`;
    return `${base} \u043C\u0438\u043D`;
  }
  function penHeadline(c) {
    const head = c.kind === "game" || c.kind === "match" ? PEN_KIND_LABEL[c.kind] : `${PEN_KIND_LABEL[c.kind]} (${penLength(c)})`;
    return head[0].toUpperCase() + head.slice(1);
  }
  var INFRACTIONS = [
    { reason: "\u043F\u043E\u0434\u043D\u043E\u0436\u043A\u0430", w: 14, kinds: [["minor", void 0, 1]], breakaway: true },
    { reason: "\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430 \u043A\u043B\u044E\u0448\u043A\u043E\u0439", w: 13, kinds: [["minor", void 0, 1]], breakaway: true },
    { reason: "\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430", w: 9, kinds: [["minor", void 0, 1]], breakaway: true },
    { reason: "\u0443\u0434\u0430\u0440 \u043A\u043B\u044E\u0448\u043A\u043E\u0439", w: 8, kinds: [["minor", void 0, 0.93], ["major", "game", 0.07]], breakaway: true },
    { reason: "\u0438\u0433\u0440\u0430 \u0432\u044B\u0441\u043E\u043A\u043E \u043F\u043E\u0434\u043D\u044F\u0442\u043E\u0439 \u043A\u043B\u044E\u0448\u043A\u043E\u0439", w: 8, kinds: [["minor", void 0, 0.8], ["double", void 0, 0.18], ["major", "game", 0.02]] },
    { reason: "\u0430\u0442\u0430\u043A\u0430 \u0438\u0433\u0440\u043E\u043A\u0430, \u043D\u0435 \u0432\u043B\u0430\u0434\u0435\u044E\u0449\u0435\u0433\u043E \u0448\u0430\u0439\u0431\u043E\u0439", w: 7, kinds: [["minor", void 0, 1]] },
    { reason: "\u0433\u0440\u0443\u0431\u043E\u0441\u0442\u044C", w: 7, kinds: [["minor", void 0, 0.82], ["double", void 0, 0.08], ["minor", "misconduct", 0.1]] },
    { reason: "\u0442\u043E\u043B\u0447\u043E\u043A \u043A\u043B\u044E\u0448\u043A\u043E\u0439", w: 4, kinds: [["minor", void 0, 0.92], ["major", "game", 0.08]] },
    { reason: "\u0432\u044B\u0431\u0440\u043E\u0441 \u0448\u0430\u0439\u0431\u044B \u0437\u0430 \u043F\u0440\u0435\u0434\u0435\u043B\u044B \u043F\u043B\u043E\u0449\u0430\u0434\u043A\u0438", w: 3, kinds: [["minor", void 0, 1]] },
    { reason: "\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430 \u0438\u0433\u0440\u044B", w: 1.5, kinds: [["minor", void 0, 1]] },
    { reason: "\u043F\u043E\u043C\u0435\u0445\u0430 \u0432\u0440\u0430\u0442\u0430\u0440\u044E", w: 2.5, kinds: [["minor", void 0, 1]] },
    { reason: "\u043D\u0435\u043F\u0440\u0430\u0432\u0438\u043B\u044C\u043D\u0430\u044F \u0430\u0442\u0430\u043A\u0430", w: 2.5, kinds: [["minor", void 0, 0.85], ["major", "game", 0.15]] },
    { reason: "\u0430\u0442\u0430\u043A\u0430 \u0441 \u0440\u0430\u0437\u0431\u0435\u0433\u0430", w: 1.2, kinds: [["minor", void 0, 0.8], ["major", "game", 0.2]] },
    { reason: "\u0442\u043E\u043B\u0447\u043E\u043A \u043D\u0430 \u0431\u043E\u0440\u0442", w: 2.5, kinds: [["minor", void 0, 0.75], ["major", "game", 0.25]] },
    { reason: "\u0430\u0442\u0430\u043A\u0430 \u0441\u0437\u0430\u0434\u0438", w: 1.2, kinds: [["minor", "misconduct", 0.45], ["major", "game", 0.5], ["match", void 0, 0.05]] },
    { reason: "\u0430\u0442\u0430\u043A\u0430 \u0432 \u0433\u043E\u043B\u043E\u0432\u0443 \u0438\u043B\u0438 \u0448\u0435\u044E", w: 1.5, kinds: [["minor", void 0, 0.4], ["major", "game", 0.55], ["match", void 0, 0.05]] },
    { reason: "\u0443\u0434\u0430\u0440 \u043B\u043E\u043A\u0442\u0435\u043C", w: 1.2, kinds: [["minor", void 0, 0.8], ["major", "game", 0.2]] },
    { reason: "\u0443\u0434\u0430\u0440 \u043A\u043E\u043B\u0435\u043D\u043E\u043C", w: 0.6, kinds: [["minor", void 0, 0.8], ["major", "game", 0.2]] },
    { reason: "\u0441\u0438\u043C\u0443\u043B\u044F\u0446\u0438\u044F", w: 1.2, kinds: [["minor", void 0, 1]] },
    { reason: "\u043D\u0435\u0441\u043F\u043E\u0440\u0442\u0438\u0432\u043D\u043E\u0435 \u043F\u043E\u0432\u0435\u0434\u0435\u043D\u0438\u0435", w: 1.6, kinds: [["minor", void 0, 0.45], ["misconduct", void 0, 0.45], ["game", void 0, 0.1]] },
    { reason: "\u043E\u0441\u043A\u043E\u0440\u0431\u043B\u0435\u043D\u0438\u0435 \u0441\u0443\u0434\u0435\u0439", w: 0.4, kinds: [["misconduct", void 0, 0.7], ["game", void 0, 0.3]] },
    { reason: "\u043A\u043E\u043B\u044E\u0449\u0438\u0439 \u0443\u0434\u0430\u0440", w: 0.2, kinds: [["double", "misconduct", 0.7], ["major", "game", 0.3]] },
    { reason: "\u0443\u0434\u0430\u0440 \u043A\u043E\u043D\u0446\u043E\u043C \u043A\u043B\u044E\u0448\u043A\u0438", w: 0.15, kinds: [["double", "misconduct", 0.7], ["major", "game", 0.3]] },
    { reason: "\u0443\u0434\u0430\u0440 \u0433\u043E\u043B\u043E\u0432\u043E\u0439", w: 0.08, kinds: [["double", "misconduct", 0.6], ["match", void 0, 0.4]] },
    { reason: "\u0443\u0434\u0430\u0440 \u043D\u043E\u0433\u043E\u0439", w: 0.05, kinds: [["major", "game", 0.5], ["match", void 0, 0.5]] },
    { reason: "\u0431\u0440\u043E\u0441\u043E\u043A \u043A\u043B\u044E\u0448\u043A\u0438", w: 0.25, kinds: [["minor", void 0, 1]] },
    { reason: "\u043E\u0442\u0441\u0435\u0447\u0435\u043D\u0438\u0435", w: 0.3, kinds: [["minor", void 0, 0.8], ["major", "game", 0.2]] },
    { reason: "\u0438\u0433\u0440\u0430 \u0441\u043B\u043E\u043C\u0430\u043D\u043D\u043E\u0439 \u043A\u043B\u044E\u0448\u043A\u043E\u0439", w: 0.5, kinds: [["minor", void 0, 1]] },
    // bench minors: served by a player the coach names
    { reason: "\u043D\u0430\u0440\u0443\u0448\u0435\u043D\u0438\u0435 \u0447\u0438\u0441\u043B\u0435\u043D\u043D\u043E\u0433\u043E \u0441\u043E\u0441\u0442\u0430\u0432\u0430", w: 2.6, kinds: [["bench", void 0, 1]] },
    { reason: "\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430 \u0438\u0433\u0440\u044B (\u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0430)", w: 0.3, kinds: [["bench", void 0, 1]] },
    { reason: "\u043D\u0435\u0441\u043F\u043E\u0440\u0442\u0438\u0432\u043D\u043E\u0435 \u043F\u043E\u0432\u0435\u0434\u0435\u043D\u0438\u0435 (\u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0430)", w: 0.3, kinds: [["bench", void 0, 1]] }
  ];
  function drawCall(rnd = Math.random) {
    const total = INFRACTIONS.reduce((s, x) => s + x.w, 0);
    let r = rnd() * total, inf = INFRACTIONS[0];
    for (const x of INFRACTIONS) {
      r -= x.w;
      if (r <= 0) {
        inf = x;
        break;
      }
    }
    let q = rnd(), opt3 = inf.kinds[0];
    for (const o of inf.kinds) {
      q -= o[2];
      if (q <= 0) {
        opt3 = o;
        break;
      }
    }
    return { kind: opt3[0], reason: inf.reason, ...opt3[1] ? { plus: opt3[1] } : {}, breakaway: !!inf.breakaway };
  }
  var PENALTY_SHOT_GOAL = 0.33;

  // src/game/engine.ts
  var skatersFor = (running) => 5 - Math.min(2, running);
  var SHIFT = 40;
  var F_SHARE = [0.33, 0.27, 0.22, 0.18];
  function extraShift(li) {
    const f = li === 3 ? 0.5 : li === 2 ? 0.12 : 0;
    const d = li === 2 ? 0.4 : li === 1 ? 0.06 : 0;
    let code = 0;
    if (Math.random() < f) code |= 1 | (Math.random() < 0.2 ? 0 : Math.random() < 0.5 ? 1 : 2) << 2;
    if (Math.random() < d) code |= 2 | (Math.random() < 0.5 ? 0 : 1) << 4;
    return code;
  }
  var PENALTY_RATE = 0.062;
  var PP_SHOT = 1.6;
  var PP_QUALITY = 1.8;
  var HOME_EDGE = 1.035;
  function pick(arr) {
    return arr[Math.floor(Math.random() * arr.length)];
  }
  function pickWeighted(items, w) {
    if (!items.length) return null;
    let total = 0;
    const ws = items.map((it) => {
      const x = Math.max(0, w(it));
      total += x;
      return x;
    });
    if (total <= 0) return pick(items);
    let r = Math.random() * total;
    for (let i = 0; i < items.length; i++) {
      r -= ws[i];
      if (r <= 0) return items[i];
    }
    return items[items.length - 1];
  }
  var blockLen = (k) => k === "ot3" ? 300 : k === "so" ? 0 : 1200;
  var fmtClock = (s) => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, "0")}`;
  function periodName(period, kind) {
    if (kind === "so") return "\u0411\u0443\u043B\u043B\u0438\u0442\u044B";
    if (period <= 3) return `${period}-\u0439 \u043F\u0435\u0440\u0438\u043E\u0434`;
    if (kind === "ot3") return "\u041E\u0432\u0435\u0440\u0442\u0430\u0439\u043C";
    return period === 4 ? "\u041E\u0432\u0435\u0440\u0442\u0430\u0439\u043C" : `${period - 3}-\u0439 \u043E\u0432\u0435\u0440\u0442\u0430\u0439\u043C`;
  }
  var shootoutSkill = (p) => (p.skills.shooting ?? 65) * 0.55 + (p.skills.puckControl ?? p.skills.puckHandling ?? 65) * 0.3 + (p.skills.skating ?? 65) * 0.15;
  var skatersOf = (ids, P) => ids.filter((id) => !!id && !!P[id] && !isGoalie(P[id]));
  var ZONE_MULT = {
    crease: 2.04,
    slot: 1.46,
    circles: 0.9,
    point: 0.33,
    perimeter: 0.26
  };
  function generateShotGeometry(ti, sp, onPP, mode, emptyNetOpp, style) {
    if (emptyNetOpp) {
      const depth2 = Math.random() < 0.45 ? 48 + Math.random() * 20 : 72 + Math.random() * 15;
      const x2 = ti === 0 ? depth2 : 100 - depth2;
      const y2 = 26 + Math.random() * 48;
      return { x: Math.round(x2 * 10) / 10, y: Math.round(y2 * 10) / 10, zone: "slot", zMult: 1, shotType: "wrist" };
    }
    let zone;
    const r = Math.random();
    const cycleShift = style === "cycle" ? 0.06 : style === "shoot" ? -0.04 : 0;
    if (sp.position === "D") {
      if (r < 0.03 + (style === "cycle" ? 0.02 : 0)) zone = "crease";
      else if (r < 0.15 + cycleShift) zone = "slot";
      else if (r < 0.37) zone = "circles";
      else if (r < 0.92) zone = "point";
      else zone = "perimeter";
    } else if (onPP || mode === "ot3") {
      if (r < 0.21 + cycleShift * 0.5) zone = "crease";
      else if (r < 0.52 + cycleShift) zone = "slot";
      else if (r < 0.85) zone = "circles";
      else if (r < 0.91) zone = "point";
      else zone = "perimeter";
    } else {
      if (r < 0.13 + cycleShift * 0.6) zone = "crease";
      else if (r < 0.38 + cycleShift) zone = "slot";
      else if (r < 0.76) zone = "circles";
      else if (r < 0.84) zone = "point";
      else zone = "perimeter";
    }
    let depth = 80;
    let y = 50;
    const wingSign = sp.position === "LW" ? Math.random() < 0.72 ? -1 : 1 : sp.position === "RW" ? Math.random() < 0.72 ? 1 : -1 : Math.random() < 0.5 ? -1 : 1;
    switch (zone) {
      case "crease":
        depth = 86.5 + Math.random() * 4.5;
        y = 50 + (Math.random() - 0.5) * 18;
        break;
      case "slot":
        depth = 77.5 + Math.random() * 8.5;
        y = 50 + (Math.random() - 0.5) * 24;
        break;
      case "circles":
        depth = 74 + Math.random() * 11.5;
        y = 50 + wingSign * (14 + Math.random() * 19);
        break;
      case "point":
        depth = 63.2 + Math.random() * 4.6;
        y = 50 + (Math.random() - 0.5) * 64;
        break;
      case "perimeter":
        depth = 74 + Math.random() * 15;
        y = 50 + wingSign * (34 + Math.random() * 11);
        break;
    }
    const x = ti === 0 ? depth : 100 - depth;
    const rs = Math.random();
    let shotType = "wrist";
    if (zone === "point") shotType = rs < 0.65 ? "slap" : "wrist";
    else if (zone === "crease") shotType = rs < 0.36 ? "tip" : rs < 0.74 ? "rebound" : "backhand";
    else if (zone === "slot") shotType = rs < 0.44 ? "snap" : rs < 0.86 ? "wrist" : "backhand";
    else shotType = rs < 0.22 ? "slap" : rs < 0.56 ? "snap" : "wrist";
    return {
      x: Math.round(clamp(x, 4, 96) * 10) / 10,
      y: Math.round(clamp(y, 6, 94) * 10) / 10,
      zone,
      zMult: ZONE_MULT[zone],
      shotType
    };
  }
  function cloneLines(src) {
    const out = {};
    for (const k in src) out[k] = { ...src[k] };
    return out;
  }
  var GameSim = class {
    constructor(home, away, P, playoff = false, derby = null) {
      __publicField(this, "home", home);
      __publicField(this, "away", away);
      __publicField(this, "P", P);
      __publicField(this, "playoff", playoff);
      __publicField(this, "derby", derby);
      __publicField(this, "score", [0, 0]);
      __publicField(this, "shots", [0, 0]);
      __publicField(this, "stats", [this.blank(), this.blank()]);
      __publicField(this, "events", []);
      __publicField(this, "scorers", []);
      __publicField(this, "shotMap", []);
      __publicField(this, "periodScores", []);
      __publicField(this, "lines", {});
      __publicField(this, "goalies", [null, null]);
      __publicField(this, "tactics");
      __publicField(this, "timeoutUsed", [false, false]);
      __publicField(this, "focusUntil", [0, 0]);
      __publicField(this, "unansweredGoals", [0, 0]);
      __publicField(this, "forceEmptyNet", [false, false]);
      /** side controlled by the manager (its bench decisions come from the UI); null = both benches are AI */
      __publicField(this, "userSide", null);
      /** playing three forward lines only: leaders get more ice time and tire later in the game */
      __publicField(this, "shortBench", [false, false]);
      __publicField(this, "shortSince", [0, 0]);
      /** AI bench decisions already taken this game (so each happens once) */
      __publicField(this, "aiDone", /* @__PURE__ */ new Set());
      /** an automatic empty net has been announced in the play-by-play */
      __publicField(this, "enShown", [false, false]);
      /**
       * Penalties of each team, each with its own clock (IIHF): two at once make it 3-on-5, a third waits
       * until one of them ends; a power-play goal frees one minor.
       */
      __publicField(this, "pens", [[], []]);
      /** 10-minute misconducts: the player sits, the team stays at full strength */
      __publicField(this, "misconducts", [[], []]);
      /** the last event carried the penalty box (so an empty box is reported once when it clears) */
      __publicField(this, "boxShown", false);
      __publicField(this, "period", 0);
      __publicField(this, "sec", 0);
      __publicField(this, "status", "playing");
      __publicField(this, "hadSO", false);
      /** the manager's first three shootout shooters per side (null = the bench picks the best shooters) */
      __publicField(this, "soOrder", [null, null]);
      __publicField(this, "unitIdx", [0, 0]);
      __publicField(this, "blockKind", "reg");
      __publicField(this, "blockStart", 0);
      __publicField(this, "teamOf", {});
      __publicField(this, "snaps", /* @__PURE__ */ new WeakMap());
      __publicField(this, "curBlockMeta", null);
      /** When true no play-by-play is produced (nobody watches the game): only the box score. */
      __publicField(this, "quiet", false);
      /** Keep shot coordinates even when quiet=true (used for user team's simulated games). */
      __publicField(this, "keepShotMap", false);
      __publicField(this, "units", /* @__PURE__ */ new Map());
      /** Minutes of goalies already replaced this game, and the second the goalie now in net came in. */
      __publicField(this, "gMin", {});
      __publicField(this, "gOn", [0, 0]);
      __publicField(this, "playedS0", [0, 0]);
      this.goalies = [home.lineup.starterG || null, away.lineup.starterG || null];
      this.tactics = [
        home.tactics ? { ...defaultTactics(), ...home.tactics } : defaultTactics(),
        away.tactics ? { ...defaultTactics(), ...away.tactics } : defaultTactics()
      ];
    }
    team(i) {
      return i === 0 ? this.home : this.away;
    }
    setLineup(i, lineup) {
      if (i === 0) this.home = { ...this.home, lineup };
      else this.away = { ...this.away, lineup };
      this.units.clear();
    }
    setTactics(i, patch) {
      this.tactics[i] = { ...this.tactics[i], ...patch };
    }
    setForecheck(i, forecheck) {
      this.tactics[i] = { ...this.tactics[i], forecheck };
    }
    setAttackStyle(i, style) {
      this.tactics[i] = { ...this.tactics[i], style };
    }
    setPullGoaliePolicy(i, pullGoalie) {
      this.tactics[i] = { ...this.tactics[i], pullGoalie };
    }
    setForceEmptyNet(i, active) {
      this.forceEmptyNet[i] = active;
    }
    /** Shorten the bench to three forward lines (true) or roll all four again. */
    setShortBench(i, on) {
      if (this.shortBench[i] === on) return;
      this.shortBench[i] = on;
      this.shortSince[i] = this.sec;
    }
    useTeamTimeout(i, atSec) {
      if (this.timeoutUsed[i]) return false;
      this.timeoutUsed[i] = true;
      this.unansweredGoals[1 - i] = 0;
      this.focusUntil[i] = atSec + 300;
      return true;
    }
    captureSnap() {
      return {
        score: [this.score[0], this.score[1]],
        shots: [this.shots[0], this.shots[1]],
        stats: [{ ...this.stats[0] }, { ...this.stats[1] }],
        scorersLen: this.scorers.length,
        shotMapLen: this.shotMap.length,
        lines: cloneLines(this.lines),
        pens: [this.pens[0].map((x) => ({ ...x })), this.pens[1].map((x) => ({ ...x }))],
        misconducts: [this.misconducts[0].map((x) => ({ ...x })), this.misconducts[1].map((x) => ({ ...x }))],
        boxShown: this.boxShown,
        unitIdx: [this.unitIdx[0], this.unitIdx[1]],
        unansweredGoals: [this.unansweredGoals[0], this.unansweredGoals[1]],
        timeoutUsed: [this.timeoutUsed[0], this.timeoutUsed[1]],
        focusUntil: [this.focusUntil[0], this.focusUntil[1]],
        tactics: [{ ...this.tactics[0] }, { ...this.tactics[1] }],
        shortBench: [this.shortBench[0], this.shortBench[1]],
        shortSince: [this.shortSince[0], this.shortSince[1]],
        aiDone: [...this.aiDone],
        enShown: [this.enShown[0], this.enShown[1]]
      };
    }
    restoreSnap(s) {
      this.score = [s.score[0], s.score[1]];
      this.shots = [s.shots[0], s.shots[1]];
      this.stats = [{ ...s.stats[0] }, { ...s.stats[1] }];
      this.scorers.length = s.scorersLen;
      this.shotMap.length = s.shotMapLen;
      this.lines = cloneLines(s.lines);
      this.pens = [s.pens[0].map((x) => ({ ...x })), s.pens[1].map((x) => ({ ...x }))];
      this.misconducts = [s.misconducts[0].map((x) => ({ ...x })), s.misconducts[1].map((x) => ({ ...x }))];
      this.boxShown = s.boxShown;
      this.unitIdx = [s.unitIdx[0], s.unitIdx[1]];
      this.unansweredGoals = [s.unansweredGoals[0], s.unansweredGoals[1]];
      this.timeoutUsed = [s.timeoutUsed[0], s.timeoutUsed[1]];
      this.focusUntil = [s.focusUntil[0], s.focusUntil[1]];
      this.tactics = [this.userSide === 0 ? this.tactics[0] : { ...s.tactics[0] }, this.userSide === 1 ? this.tactics[1] : { ...s.tactics[1] }];
      this.shortBench = [s.shortBench[0], s.shortBench[1]];
      this.shortSince = [s.shortSince[0], s.shortSince[1]];
      this.aiDone = new Set(s.aiDone);
      this.enShown = [s.enShown[0], s.enShown[1]];
    }
    /** The five (four, three) on the ice for a line and manpower situation, with its ratings. */
    unit(i, li, mode, useU20 = 0, n = 5) {
      const special = mode === "pp" || mode === "pk";
      const u20Tag = useU20 && mode === "ev" ? `|u20:${useU20}` : "";
      const key = `${i}|${mode}|${special ? `${this.unitIdx[i] % 2}|${n}` : mode === "ot3" ? 0 : li}${u20Tag}`;
      let u = this.units.get(key);
      if (!u) {
        const ids = this.onIce(i, li, mode, useU20, n);
        const skaters = skatersOf(ids, this.P);
        for (const id of skaters) this.teamOf[id] = i;
        u = { ids, skaters, att: this.attackOf(i, li, mode, ids) + (this.team(i).coaching?.attack ?? 0), def: this.defenseOf(i, li, mode, ids) + (this.team(i).coaching?.defense ?? 0) };
        this.units.set(key, u);
      }
      return u;
    }
    label(i) {
      const t = this.team(i);
      return t.name ?? t.id;
    }
    /** Absolute second at which each team is back at full strength (queued penalties included). */
    penUntil() {
      const last = (i) => this.pens[i].reduce((m, x) => x.coin ? m : Math.max(m, x.end), 0);
      return [last(0), last(1)];
    }
    /** Penalties running at second `t`. */
    running(i, t = this.sec) {
      return this.pens[i].filter((x) => !x.coin && x.start <= t && t < x.end);
    }
    /** Skaters on the ice for each team right now (5, 4 or 3). */
    men(t = this.sec) {
      return [skatersFor(this.running(0, t).length), skatersFor(this.running(1, t).length)];
    }
    /** Earliest moment ≥ now with fewer than two penalties running: a third penalty waits for it. */
    penSlot(i) {
      const list = this.pens[i];
      const cands = [this.sec, ...list.map((x) => x.end).filter((t) => t > this.sec)].sort((a, b) => a - b);
      for (const t of cands) if (list.filter((x) => !x.coin && x.start <= t && t < x.end).length < 2) return t;
      return cands[cands.length - 1];
    }
    /** Queued penalties move up when a running one ends early. */
    reschedule(i) {
      const waiting = this.pens[i].filter((x) => x.start > this.sec && !x.coin).sort((a, b) => a.start - b.start);
      this.pens[i] = this.pens[i].filter((x) => x.start <= this.sec || x.coin);
      for (const w of waiting) {
        const start = this.penSlot(i);
        this.pens[i].push({ ...w, start, end: start + w.min * 60 });
      }
    }
    /**
     * A power-play goal ends one minor of the short-handed team — the one closest to its end. A double minor in its
     * first half restarts as a fresh two minutes; majors are served in full.
     */
    releaseOnPPGoal(o) {
      const run = this.running(o).filter((x) => x.min === 2 || x.min === 4).sort((a, b) => a.end - b.end)[0];
      if (!run) return;
      run.end = run.min === 4 && run.end - this.sec > 120 ? this.sec + 120 : this.sec;
      if (run.end > this.sec) run.min = 2;
      this.pens[o] = this.pens[o].filter((x) => x.end > this.sec);
      this.reschedule(o);
    }
    /** The penalty box as [start, end] pairs per team, for the live scoreboard and the rink. */
    boxNow() {
      return [this.pens[0].filter((x) => !x.coin).map((x) => [x.start, x.end]), this.pens[1].filter((x) => !x.coin).map((x) => [x.start, x.end])];
    }
    setGoalie(i, id) {
      const prev = this.goalies[i];
      if (prev && prev !== id) this.gMin[prev] = (this.gMin[prev] ?? 0) + Math.max(0, Math.round((this.sec - this.gOn[i]) / 60));
      if (prev !== id) this.gOn[i] = this.sec;
      this.goalies[i] = id;
    }
    get tied() {
      return this.score[0] === this.score[1];
    }
    blank() {
      return { shots: 0, ppGoals: 0, ppChances: 0, pim: 0, hits: 0, xg: 0, dangerShots: 0 };
    }
    line(id) {
      if (!this.lines[id])
        this.lines[id] = { id, goals: 0, assists: 0, plusMinus: 0, pim: 0, shots: 0, saves: 0, shotsAgainst: 0, goalsAgainst: 0, minutes: 0 };
      return this.lines[id];
    }
    clock() {
      const rem = blockLen(this.blockKind) - (this.sec - this.blockStart);
      return fmtClock(Math.max(0, rem));
    }
    /** `always`: recorded even in a quiet game (the shootout series is shown in every match report). */
    push(e, always = false) {
      if (this.quiet && !always) return;
      const ev = { sec: this.sec, period: this.period, time: this.clock(), team: null, ...e };
      if (["goal", "shot", "miss"].includes(ev.type)) {
        ev.systems = (ev.systems ?? this.tactics).map((t) => ({ forecheck: t.forecheck, style: t.style }));
      }
      for (const i of [0, 1]) this.pens[i] = this.pens[i].filter((x) => x.end > this.sec);
      if (this.pens[0].length || this.pens[1].length) {
        ev.box = this.boxNow();
        this.boxShown = true;
      } else if (this.boxShown) {
        ev.box = [[], []];
        this.boxShown = false;
      }
      this.events.push(ev);
      this.snaps.set(ev, this.captureSnap());
    }
    unitIds(i, kind) {
      const L = this.team(i).lineup;
      const n = kind === "pp" ? 5 : 4;
      const primary = kind === "pp" ? L.pp1 : L.pk1;
      const secondary = kind === "pp" ? L.pp2 : L.pk2;
      const chosen = this.unitIdx[i] % 2 === 1 && secondary.length >= n ? secondary : primary;
      const out = [];
      for (const id of chosen) if (id && this.P[id] && !isGoalie(this.P[id]) && !out.includes(id)) out.push(id);
      const fb = [...L.F[0] ?? [], ...L.F[1] ?? [], ...L.D[0] ?? [], ...L.D[1] ?? [], ...L.F[2] ?? []];
      for (const id of fb) {
        if (out.length >= n) break;
        if (id && this.P[id] && !isGoalie(this.P[id]) && !out.includes(id)) out.push(id);
      }
      while (out.length < n) out.push(null);
      return out;
    }
    onIce(i, li, mode, useU20 = 0, n = 5) {
      const L = this.team(i).lineup;
      const F = L.F[li] ?? [null, null, null];
      const D = L.D[li % 3] ?? [null, null];
      switch (mode) {
        case "pp": {
          const u = this.unitIds(i, "pp");
          return n >= 5 ? u : u.slice(0, n);
        }
        case "pk": {
          const u = this.unitIds(i, "pk");
          return n >= 4 ? u : [u[0], u[2], u[3]];
        }
        case "4v4":
          return [F[0] ?? null, F[1] ?? null, D[0] ?? null, D[1] ?? null];
        case "ot3": {
          const f0 = L.F[0] ?? [];
          const d0 = L.D[0] ?? [];
          return [f0[0] ?? null, f0[1] ?? null, d0[0] ?? null];
        }
        default: {
          const out = [F[0] ?? null, F[1] ?? null, F[2] ?? null, D[0] ?? null, D[1] ?? null];
          if (mode === "ev" && useU20 & 1 && L.u20F && this.P[L.u20F] && !out.includes(L.u20F)) out[useU20 >> 2 & 3] = L.u20F;
          if (mode === "ev" && useU20 & 2 && L.u20D && this.P[L.u20D] && !out.includes(L.u20D)) out[3 + (useU20 >> 4 & 1)] = L.u20D;
          return out;
        }
      }
    }
    /** Players of team i sitting in the penalty box right now (waiting penalties and misconducts included). */
    inBox(i, t = this.sec) {
      const out = /* @__PURE__ */ new Set();
      for (const x of this.pens[i]) if (x.end > t) out.add(x.player);
      for (const x of this.misconducts[i]) if (x.end > t) out.add(x.player);
      return out;
    }
    /**
     * The unit as it can actually take the ice: a man in the penalty box (or an empty lineup slot) is replaced
     * by a dressed skater of the same kind — a defenceman for a defenceman — who is not out there already.
     */
    seat(i, ids) {
      const box = this.inBox(i);
      const ok = (id) => !!id && !!this.P[id] && !isGoalie(this.P[id]) && !box.has(id);
      if (ids.every((id) => ok(id))) return ids;
      const L = this.team(i).lineup;
      const out = ids.map((id) => ok(id) ? id : null);
      const used = new Set(out.filter((id) => !!id));
      const dPool = [...L.D.flat(), L.u20D ?? null];
      const fPool = [...L.F.flat(), L.u20F ?? null];
      const n = ids.length;
      ids.forEach((id, k) => {
        if (out[k]) return;
        const wasD = id && this.P[id] ? this.P[id].position === "D" : n >= 4 ? k >= n - 2 : k === n - 1;
        const pool = wasD ? [...dPool, ...fPool] : [...fPool, ...dPool];
        const sub = pool.find((c) => ok(c) && !used.has(c));
        if (sub) {
          out[k] = sub;
          used.add(sub);
        }
      });
      return out;
    }
    lineChemBonus(i, li) {
      const T = this.team(i);
      const L = T.lineup;
      const cf = calcForwardChemistry(L.F[li], this.P, T.chemGP, T.chemPractice).score;
      const cd = calcDefenseChemistry(L.D[li % 3], this.P, T.chemGP, T.chemPractice).score;
      return (0.6 * cf + 0.4 * cd - 0.5) * 0.55;
    }
    attackOf(i, li, mode, ids) {
      const P = this.P;
      if (mode === "ot3") return unitAttack(ids, 3, P);
      if (mode === "pp") return unitAttack(ids, ids.length, P);
      if (mode === "pk") return unitAttack(ids, ids.length, P) + 3;
      return 0.6 * lineAttack(ids.slice(0, 3), P) + 0.4 * pairAttack(ids.slice(3, 5), P) + this.lineChemBonus(i, li);
    }
    defenseOf(o, lo, modeO, ids) {
      const P = this.P;
      if (modeO === "ot3") return unitDefense(ids, 3, P);
      if (modeO === "pk") return unitDefense(ids, ids.length, P) + 4;
      if (modeO === "pp") return unitDefense(ids, ids.length, P) - 10;
      return 0.5 * lineDefense(ids.slice(0, 3), P) + 0.5 * pairDefense(ids.slice(3, 5), P) + this.lineChemBonus(o, lo) * 0.35;
    }
    pickLine(i, kind) {
      if (kind !== "reg") return 0;
      const w = [...F_SHARE];
      if (this.focusUntil[i] > this.sec) {
        w[0] *= 1.35;
        w[1] *= 1.15;
      }
      if (this.period === 3) {
        const diff = this.score[i] - this.score[1 - i];
        if (diff < 0 && diff >= -2) {
          w[0] *= 1.5;
          w[1] *= 1.2;
          w[3] *= 0.5;
        } else if (diff > 0) {
          w[0] *= 0.85;
          w[2] *= 1.1;
          w[3] *= 1.15;
        }
      }
      if (this.shortBench[i]) {
        w[3] = 0;
        w[0] *= 1.12;
        w[1] *= 1.06;
      }
      return pickWeighted([0, 1, 2, 3], (x) => w[x]) ?? 0;
    }
    benchTired(i) {
      return this.shortBench[i] && this.sec - this.shortSince[i] > 600;
    }
    /**
     * Bench decisions of the AI coach(es): a timeout to stop the opponent's run or to set up the
     * six-on-five, and the late-game switch to pressing (trailing) or to a protective shell (leading).
     */
    aiBench(dur, t) {
      const left = dur - t;
      for (const i of [0, 1]) {
        if (this.userSide === i) continue;
        const o = 1 - i;
        const diff = this.score[i] - this.score[o];
        const tag = (k) => `${i}:${k}`;
        const note = (text) => this.push({ type: "info", team: this.team(i).id, penUntil: this.penUntil(), score: [this.score[0], this.score[1]], text });
        const run = tag(`run${this.score[o]}`);
        if (!this.timeoutUsed[i] && this.unansweredGoals[o] >= 2 && (diff <= -2 || this.period >= 2 && diff <= -1) && !this.aiDone.has(run)) {
          this.aiDone.add(run);
          if (Math.random() < 0.5 && this.useTeamTimeout(i, this.sec)) {
            note(`\u23F1 \u0422\u0430\u0439\u043C-\u0430\u0443\u0442 \xAB${this.label(i)}\xBB: \u0442\u0440\u0435\u043D\u0435\u0440 \u043E\u0441\u0442\u0430\u043D\u0430\u0432\u043B\u0438\u0432\u0430\u0435\u0442 \u0438\u0433\u0440\u0443, \u0447\u0442\u043E\u0431\u044B \u0441\u0431\u0438\u0442\u044C \u043D\u0430\u0442\u0438\u0441\u043A \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430.`);
            continue;
          }
        }
        if (t === 0 && this.period >= 2 && !this.aiDone.has(tag("goalie"))) {
          const gid = this.goalies[i], backup = this.team(i).lineup.backupG;
          if (gid && backup && backup !== gid && this.P[backup] && !this.P[backup].injury) {
            const gl = this.line(gid), sv = gl.shotsAgainst ? gl.saves / gl.shotsAgainst : 1;
            const bad = gl.goalsAgainst >= 5 || gl.goalsAgainst >= 4 && sv < 0.87 || gl.goalsAgainst >= 3 && sv < 0.8;
            const spent = this.period === 3 && goalieFreshness(this.P[gid]) < 40 && goalieFreshness(this.P[backup]) >= 70 && gl.shotsAgainst >= 18 && diff <= 0;
            if (bad || spent) {
              this.aiDone.add(tag("goalie"));
              this.setGoalie(i, backup);
              note(`\u{1F504} \xAB${this.label(i)}\xBB \u043C\u0435\u043D\u044F\u0435\u0442 \u0432\u0440\u0430\u0442\u0430\u0440\u044F: \u0432 \u0432\u043E\u0440\u043E\u0442\u0430\u0445 ${this.P[backup].name} \u0432\u043C\u0435\u0441\u0442\u043E ${this.P[gid]?.name ?? "\u0441\u0442\u0430\u0440\u0442\u043E\u0432\u043E\u0433\u043E"} (${bad ? `${gl.goalsAgainst} \u0448\u0430\u0439\u0431 \u043F\u043E\u0441\u043B\u0435 ${gl.shotsAgainst} \u0431\u0440\u043E\u0441\u043A\u043E\u0432` : "\u0441\u0442\u0430\u0440\u0442\u043E\u0432\u044B\u0439 \u0432\u0440\u0430\u0442\u0430\u0440\u044C \u0432\u044B\u0434\u043E\u0445\u0441\u044F"}).`);
              continue;
            }
          }
        }
        if (this.period !== 3) continue;
        const pullSec = PULL_GOALIE_INFO[this.tactics[i].pullGoalie].secondsLeft;
        if (!this.timeoutUsed[i] && diff < 0 && diff >= -2 && pullSec > 0 && left <= pullSec + 40 && left > pullSec - 40) {
          this.useTeamTimeout(i, this.sec);
          note(`\u23F1 \u0422\u0430\u0439\u043C-\u0430\u0443\u0442 \xAB${this.label(i)}\xBB \u043F\u0435\u0440\u0435\u0434 \u043A\u043E\u043D\u0446\u043E\u0432\u043A\u043E\u0439 \u2014 \u0442\u0440\u0435\u043D\u0435\u0440 \u0433\u043E\u0442\u043E\u0432\u0438\u0442 \u0438\u0433\u0440\u0443 \u0432 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435 \u0441 \u0448\u0435\u0441\u0442\u044B\u043C \u043F\u043E\u043B\u0435\u0432\u044B\u043C.`);
          continue;
        }
        if (left <= 420 && diff < 0 && diff >= -2 && !this.aiDone.has(tag("press"))) {
          this.aiDone.add(tag("press"));
          this.tactics[i] = { ...this.tactics[i], forecheck: "aggressive", style: "shoot" };
          note(`\xAB${this.label(i)}\xBB \u0431\u0440\u043E\u0441\u0430\u0435\u0442\u0441\u044F \u0432 \u0430\u0442\u0430\u043A\u0443: \u0430\u0433\u0440\u0435\u0441\u0441\u0438\u0432\u043D\u044B\u0439 \u0444\u043E\u0440\u0447\u0435\u043A \u0438 \u0431\u0440\u043E\u0441\u043A\u0438 \u0441 \u043B\u044E\u0431\u044B\u0445 \u043F\u043E\u0437\u0438\u0446\u0438\u0439.`);
        } else if (left <= 360 && diff === 1 && !this.aiDone.has(tag("protect"))) {
          this.aiDone.add(tag("protect"));
          this.tactics[i] = { ...this.tactics[i], forecheck: "trap" };
          this.setShortBench(i, true);
          note(`\xAB${this.label(i)}\xBB \u0437\u0430\u043A\u0440\u044B\u0432\u0430\u0435\u0442\u0441\u044F: \u043B\u043E\u0432\u0443\u0448\u043A\u0430 \u0432 \u0441\u0440\u0435\u0434\u043D\u0435\u0439 \u0437\u043E\u043D\u0435 \u0438 \u0442\u0440\u0438 \u0437\u0432\u0435\u043D\u0430 \u043D\u0430 \u043A\u043E\u043D\u0446\u043E\u0432\u043A\u0443.`);
        }
      }
    }
    simPeriod() {
      const ev = this.simBlock("reg");
      if (this.period >= 3) this.status = this.tied ? "ot" : "done";
      return ev;
    }
    simOT() {
      const ev = this.playoff ? this.simBlock("ot5") : this.simBlock("ot3");
      this.status = this.tied ? this.playoff ? "ot" : "so" : "done";
      return ev;
    }
    simShootout() {
      this.hadSO = true;
      const ev = this.simSO();
      this.status = "done";
      return ev;
    }
    runAll() {
      this.simPeriod();
      this.simPeriod();
      this.simPeriod();
      let guard = 0;
      while (this.status !== "done" && guard++ < 30) {
        if (this.status === "ot") this.simOT();
        else this.simShootout();
      }
      if (this.status !== "done") {
        this.score[Math.random() < 0.5 ? 0 : 1]++;
        this.status = "done";
      }
      return this.result();
    }
    /**
     * Live mid-period coaching intervention: keeps all revealed events of the active period untouched,
     * applies the manager's tactical / goalie / timeout action at `currentClockSec`, and re-simulates
     * only the remaining shifts of the period.
     */
    replanLivePeriod(revealedPeriodEvents, currentClockSec, teamId, applyAction) {
      const meta = this.curBlockMeta;
      if (this.quiet || !meta || meta.kind === "so" || revealedPeriodEvents.length === 0) return null;
      const lastEv = revealedPeriodEvents[revealedPeriodEvents.length - 1];
      const snap = this.snaps.get(lastEv);
      if (!snap) return null;
      this.restoreSnap(snap);
      this.events.length = meta.startEventIdx + revealedPeriodEvents.length;
      this.periodScores.length = Math.max(0, this.period - 1);
      this.blockKind = meta.kind;
      this.blockStart = meta.blockStart;
      const clampedSec = clamp(Math.floor(currentClockSec), meta.blockStart, meta.blockStart + meta.dur - 1);
      this.sec = Math.max(lastEv.sec, clampedSec);
      const note = applyAction();
      if (note) {
        this.push({
          type: "info",
          team: teamId,
          penUntil: this.penUntil(),
          score: [this.score[0], this.score[1]],
          text: note
        });
      }
      const nextT = (Math.floor(Math.max(0, this.sec - meta.blockStart) / SHIFT) + 1) * SHIFT;
      this.runShiftsFrom(meta.kind, meta.dur, nextT, meta.s0);
      if (meta.kind === "reg") {
        if (this.period >= 3) this.status = this.tied ? "ot" : "done";
        else this.status = "playing";
      } else {
        this.status = this.tied ? this.playoff ? "ot" : "so" : "done";
      }
      return this.events.slice(meta.startEventIdx);
    }
    simBlock(kind) {
      const start = this.events.length;
      const period = ++this.period;
      const dur = blockLen(kind);
      const s0 = [this.score[0], this.score[1]];
      this.blockKind = kind;
      this.blockStart = this.sec;
      if (!this.quiet) {
        this.curBlockMeta = { kind, dur, startEventIdx: start, s0, blockStart: this.blockStart };
      }
      if (period === 1 && this.derby && !this.quiet) {
        this.push({
          type: "info",
          text: `\u{1F525} ${this.derby.title}! ${this.derby.subtitle} \u2014 \u0430\u043D\u0448\u043B\u0430\u0433 \u043D\u0430 \u0442\u0440\u0438\u0431\u0443\u043D\u0430\u0445!`
        });
      }
      this.push({ type: "period_start", text: `${periodName(period, kind)} \u043D\u0430\u0447\u0430\u043B\u0441\u044F` });
      this.runShiftsFrom(kind, dur, 0, s0);
      return this.events.slice(start);
    }
    runShiftsFrom(kind, dur, startT, s0) {
      const period = this.period;
      let ended = false;
      for (let t = startT; t < dur && !ended; t += SHIFT) {
        const sec = this.blockStart + t;
        this.sec = sec;
        if (kind === "reg") this.aiBench(dur, t);
        const li = [this.pickLine(0, kind), this.pickLine(1, kind)];
        const u20Shift = [kind === "reg" ? extraShift(li[0]) : 0, kind === "reg" ? extraShift(li[1]) : 0];
        const situation = () => {
          const men2 = kind === "ot3" ? [3, 3] : this.men();
          const modeOf = (i) => {
            if (kind === "ot3") return "ot3";
            const me = men2[i], them = men2[1 - i];
            if (me > them) return "pp";
            if (me < them) return "pk";
            return me === 5 ? kind === "ot5" ? "ot5" : "ev" : me === 4 ? "4v4" : "ot3";
          };
          const modes2 = [modeOf(0), modeOf(1)];
          const ice2 = [
            this.seat(0, this.unit(0, li[0], modes2[0], u20Shift[0], men2[0]).ids),
            this.seat(1, this.unit(1, li[1], modes2[1], u20Shift[1], men2[1]).ids)
          ];
          return { modes: modes2, ice: ice2, men: men2 };
        };
        let { modes, ice, men } = situation();
        let emptyNet = -1;
        if (this.forceEmptyNet[0]) emptyNet = 0;
        else if (this.forceEmptyNet[1]) emptyNet = 1;
        else if (kind === "reg" && period === 3) {
          const diff = Math.abs(this.score[0] - this.score[1]);
          if (diff >= 1 && diff <= 2) {
            const trailing = this.score[0] < this.score[1] ? 0 : 1;
            const pullSec = PULL_GOALIE_INFO[this.tactics[trailing].pullGoalie].secondsLeft;
            if (pullSec > 0 && dur - t <= pullSec) emptyNet = trailing;
          }
        }
        for (const side of [0, 1]) {
          const auto = emptyNet === side && !this.forceEmptyNet[side];
          if (auto && !this.enShown[side]) {
            this.enShown[side] = true;
            this.push({ type: "info", team: this.team(side).id, penUntil: this.penUntil(), score: [this.score[0], this.score[1]], text: `\u26A1 \xAB${this.label(side)}\xBB \u0441\u043D\u0438\u043C\u0430\u0435\u0442 \u0432\u0440\u0430\u0442\u0430\u0440\u044F \u2014 \u0448\u0435\u0441\u0442\u043E\u0439 \u043F\u043E\u043B\u0435\u0432\u043E\u0439 \u0438\u0433\u0440\u043E\u043A!` });
          } else if (!auto && this.enShown[side] && !this.forceEmptyNet[side]) {
            this.enShown[side] = false;
            if (this.status !== "done") this.push({ type: "info", team: this.team(side).id, penUntil: this.penUntil(), score: [this.score[0], this.score[1]], text: `\u0412\u0440\u0430\u0442\u0430\u0440\u044C \xAB${this.label(side)}\xBB \u0432\u043E\u0437\u0432\u0440\u0430\u0449\u0430\u0435\u0442\u0441\u044F \u0432 \u0432\u043E\u0440\u043E\u0442\u0430.` });
          }
        }
        const order = Math.random() < 0.5 ? [0, 1] : [1, 0];
        for (let k = 0; k < order.length; k++) {
          const i = order[k];
          this.sec = sec + (k === 0 ? 1 + Math.floor(Math.random() * 14) : 16 + Math.floor(Math.random() * 12));
          ({ modes, ice, men } = situation());
          const r = this.tryShot(i, 1 - i, kind, ice, modes, emptyNet, li, u20Shift, men);
          if (kind !== "reg" && r === "goal") {
            ended = true;
            break;
          }
        }
        if (ended) {
          this.sec += 4;
          break;
        }
        const fc0 = FORECHECK_INFO[this.tactics[0].forecheck];
        const fc1 = FORECHECK_INFO[this.tactics[1].forecheck];
        const penChance = PENALTY_RATE * 0.5 * (fc0.penMult + fc1.penMult) * (this.derby?.penMult ?? 1);
        if (kind === "reg" && Math.random() < penChance) {
          const pi = Math.random() < 0.5 * (fc0.penMult / ((fc0.penMult + fc1.penMult) * 0.5)) ? 0 : 1;
          this.sec = sec + 29 + Math.floor(Math.random() * 5);
          ({ modes, ice, men } = situation());
          this.takePenalty(pi, ice[pi], ice[1 - pi]);
        }
        const hitChance = 0.14 * 0.5 * (fc0.hitMult + fc1.hitMult) * (this.derby?.hitMult ?? 1);
        if (Math.random() < hitChance) {
          const hi = Math.random() < 0.5 ? 0 : 1;
          this.sec = sec + 35 + Math.floor(Math.random() * 5);
          this.takeHit(hi, ice[hi], ice[1 - hi]);
        }
      }
      if (!ended) this.sec = this.blockStart + dur;
      else this.sec = Math.min(this.blockStart + dur, this.sec);
      this.periodScores.push([this.score[0] - s0[0], this.score[1] - s0[1]]);
      this.push({
        type: "period_end",
        text: `${periodName(period, kind)} \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D. \u0421\u0447\u0451\u0442 ${this.score[0]}:${this.score[1]}`,
        score: [this.score[0], this.score[1]]
      });
    }
    tryShot(i, o, kind, ice, modes, emptyNet, li, u20Shift, men = [5, 5]) {
      const mine = this.unit(i, li[i], modes[i], u20Shift[i], men[i]);
      const theirs = this.unit(o, li[o], modes[o], u20Shift[o], men[o]);
      const adv = men[i] - men[o];
      const skaters = mine.skaters;
      const oppSkaters = theirs.skaters;
      if (!skaters.length) return "none";
      const mode = modes[i];
      const onPP = mode === "pp";
      const onSH = mode === "pk";
      const clutch = kind !== "reg" || this.playoff || !!this.derby || this.period === 3 && Math.abs(this.score[0] - this.score[1]) <= 1;
      const att = mine.att + (clutch ? this.team(i).leadershipBonus ?? 0 : 0);
      const def = theirs.def + (clutch ? (this.team(o).leadershipBonus ?? 0) * 0.6 : 0);
      const fcI = FORECHECK_INFO[this.tactics[i].forecheck];
      const fcO = FORECHECK_INFO[this.tactics[o].forecheck];
      const stI = ATTACK_STYLE_INFO[this.tactics[i].style];
      let pShot = 0.33 + (att - def) * 35e-4;
      pShot *= i === 0 ? HOME_EDGE : 2 - HOME_EDGE;
      pShot *= fcI.shotMult * fcO.oppShotMult * stI.shotMult;
      if (this.focusUntil[i] > this.sec) pShot *= 1.07;
      if (this.unansweredGoals[i] >= 2) pShot *= 1.04;
      if (onPP) pShot *= PP_SHOT * (adv >= 2 ? 1.22 : 1);
      if (onSH) pShot *= adv <= -2 ? 0.42 : 0.6;
      if (mode === "4v4") pShot *= 1.1;
      if (mode === "ot3") pShot *= 1.3;
      if (emptyNet === i) pShot *= 1.18;
      if (emptyNet === o) pShot *= 1.1;
      if (this.benchTired(i)) pShot *= 0.96;
      if (this.benchTired(o)) pShot *= 1.04;
      pShot = clamp(pShot, 0.1, 0.64);
      if (Math.random() > pShot) return "none";
      const shooter = pickWeighted(skaters, (id) => {
        const p = this.P[id];
        const sh = p.skills.shooting ?? 60;
        return (p.position === "D" ? Math.pow(sh / 60, 3) * 0.45 : Math.pow(sh / 55, 3.2)) * roleDecisions(archetypeOf(p)).shot;
      });
      if (!shooter) return "none";
      const sp = this.P[shooter];
      this.shots[i]++;
      this.stats[i].shots++;
      this.line(shooter).shots++;
      const goalieId = emptyNet === o ? null : this.goalies[o];
      const g = goalieId ? this.P[goalieId] : null;
      const gEffOvr = g ? effectiveGoalieOvr(g, this.team(o).roadStreak ?? 0) + (this.team(o).coaching?.goalie ?? 0) : 55;
      let sv = goalieSavePct(gEffOvr) + ((g?.skills.endurance ?? 70) - 70) * 3e-4;
      const sa = goalieId ? this.line(goalieId).shotsAgainst : this.shots[i];
      if (sa > 22) sv -= Math.min(0.012, (sa - 22) * 5e-4);
      let q = 1 + ((sp.skills.shooting ?? 65) - 70) * 6e-3;
      q *= fcI.xgMult * fcO.oppXgMult * stI.xgMult;
      if (this.focusUntil[i] > this.sec) q *= 1.05;
      if (onPP) q *= PP_QUALITY * (adv >= 2 ? 1.3 : 1) * (1 + (this.team(i).coaching?.special ?? 0)) / (1 + (this.team(o).coaching?.special ?? 0));
      if (onSH) q *= adv <= -2 ? 0.7 : 0.75;
      if (mode === "4v4" || mode === "ot3") q *= 1.1;
      const geo = generateShotGeometry(i, sp, onPP, mode, emptyNet === o, this.tactics[i].style);
      const avgSv = goalieSavePct(77);
      const rawXg = emptyNet === o ? 0.32 : clamp((1 - avgSv) * q * geo.zMult, 6e-3, 0.42);
      const xg = Math.round(rawXg * 1e3) / 1e3;
      const pGoal = emptyNet === o ? 0.32 : clamp((1 - sv) * q * geo.zMult, 6e-3, 0.42);
      const goal = Math.random() < pGoal;
      const strength = emptyNet === o ? "EN" : onPP ? "PP" : onSH ? "SH" : mode === "4v4" || mode === "ot3" && kind !== "ot3" ? "4v4" : "EV";
      const teamId = this.team(i).id;
      const liTuple = [li[0], li[1]];
      const time = this.clock();
      this.stats[i].xg = Math.round(((this.stats[i].xg ?? 0) + xg) * 1e3) / 1e3;
      if (xg >= 0.12) this.stats[i].dangerShots = (this.stats[i].dangerShots ?? 0) + 1;
      if (!this.quiet || this.keepShotMap) {
        const outcome = goal ? "goal" : goalieId ? "save" : "miss";
        this.shotMap.push({
          t: i,
          player: shooter,
          period: this.period,
          time,
          x: geo.x,
          y: geo.y,
          xg,
          outcome,
          zone: geo.zone,
          strength,
          shotType: geo.shotType
        });
      }
      if (goal) {
        this.score[i]++;
        this.unansweredGoals[i]++;
        this.unansweredGoals[o] = 0;
        if (this.forceEmptyNet[i] && this.score[i] >= this.score[o]) this.forceEmptyNet[i] = false;
        if (onPP) {
          this.stats[i].ppGoals++;
          this.releaseOnPPGoal(o);
        }
        this.line(shooter).goals++;
        const others = skaters.filter((id) => id !== shooter);
        const assists = [];
        const a1 = Math.random() < 0.93 ? pickWeighted(others, (id) => 0.3 + (this.P[id].skills.passing ?? 60) / 60) : null;
        if (a1) {
          assists.push(a1);
          const rest = others.filter((id) => id !== a1);
          const a2 = Math.random() < 0.72 ? pickWeighted(rest, (id) => 0.3 + (this.P[id].skills.passing ?? 60) / 60) : null;
          if (a2) assists.push(a2);
        }
        if (strength === "EV" || strength === "4v4") {
          for (const id of skaters) this.line(id).plusMinus++;
          for (const id of oppSkaters) this.line(id).plusMinus--;
        } else if (strength === "SH") {
          for (const id of skaters) this.line(id).plusMinus++;
        }
        for (const a of assists) this.line(a).assists++;
        if (goalieId) {
          const gl = this.line(goalieId);
          gl.shotsAgainst++;
          gl.goalsAgainst++;
        }
        this.scorers.push({ period: this.period, time, team: teamId, scorer: shooter, assists, strength });
        const shotType = geo.shotType;
        const label = onPP ? " \u2014 \u0432 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435" : onSH ? " \u2014 \u0432 \u043C\u0435\u043D\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435" : emptyNet === o ? " \u2014 \u043F\u0443\u0441\u0442\u044B\u0435 \u0432\u043E\u0440\u043E\u0442\u0430!" : "";
        this.push({
          type: "goal",
          team: teamId,
          player: shooter,
          players: assists,
          strength,
          shotType,
          x: geo.x,
          y: geo.y,
          xg,
          zone: geo.zone,
          score: [this.score[0], this.score[1]],
          lines: liTuple,
          goalie: goalieId,
          pp: onPP,
          penUntil: this.penUntil(),
          ice: [ice[0], ice[1]],
          text: `\u0413\u041E\u041B! ${sp.name}${assists.length ? ` (${assists.map((a) => this.P[a]?.name).join(", ")})` : ""}${label}`
        });
        return "goal";
      }
      if (goalieId) {
        const gl = this.line(goalieId);
        gl.shotsAgainst++;
        gl.saves++;
        if (!this.quiet)
          this.push({
            type: "shot",
            team: teamId,
            player: shooter,
            shotType: geo.shotType,
            strength,
            x: geo.x,
            y: geo.y,
            xg,
            zone: geo.zone,
            lines: liTuple,
            goalie: goalieId,
            ice: [ice[0], ice[1]],
            text: `\u0411\u0440\u043E\u0441\u043E\u043A ${sp.name} \u2014 \u0441\u0435\u0439\u0432 ${g?.name ?? ""}`
          });
      } else {
        this.push({
          type: "miss",
          team: teamId,
          player: shooter,
          shotType: geo.shotType,
          strength,
          x: geo.x,
          y: geo.y,
          xg,
          zone: geo.zone,
          lines: liTuple,
          goalie: null,
          ice: [ice[0], ice[1]],
          text: `\u0411\u0440\u043E\u0441\u043E\u043A ${sp.name} \u2014 \u043C\u0438\u043C\u043E \u043F\u0443\u0441\u0442\u044B\u0445 \u0432\u043E\u0440\u043E\u0442 (${this.label(o)})`
        });
      }
      return "shot";
    }
    takePenalty(i, ice, oppIce = []) {
      const skaters = skatersOf(ice, this.P);
      const p = pickWeighted(skaters, (id) => 0.5 + (this.P[id].skills.checking ?? 60) / 50);
      if (!p) return;
      const call = drawCall();
      if (call.breakaway && call.kind === "minor" && Math.random() < 0.02) {
        const o = 1 - i;
        const shooter = pickWeighted(skatersOf(oppIce, this.P), (id) => Math.pow((this.P[id].skills.shooting ?? 60) / 60, 2) + (this.P[id].position === "D" ? 0 : 0.5));
        if (shooter) {
          const g = this.goalies[i], gp = g ? this.P[g] : null;
          const goal = Math.random() < clamp(PENALTY_SHOT_GOAL + ((this.P[shooter].skills.shooting ?? 65) - 70) * 6e-3 - ((gp ? effectiveGoalieOvr(gp, 0) : 70) - 75) * 6e-3, 0.12, 0.6);
          this.penaltyShot({ side: o, shooter, goalie: g, goal, fouler: p, reason: call.reason }, ice, oppIce);
          return;
        }
      }
      this.assessCall(i, p, call);
    }
    /** Puts a call into the books: the box, the penalty minutes, the power play, an ejection; one play-by-play line. */
    assessCall(i, p, call, note0 = "") {
      const kind = call.kind, short = SHORT_MIN[kind], pim = pimOf(call), out = ejects(call);
      if (kind !== "bench") this.line(p).pim += pim;
      this.stats[i].pim += pim;
      const teamId = this.team(i).id;
      let boxUntil = this.sec;
      let note = note0;
      if (short) {
        this.pens[i] = this.pens[i].filter((x) => x.end > this.sec);
        const start = this.penSlot(i);
        boxUntil = start + short * 60;
        this.pens[i].push({ player: p, min: short, start, end: boxUntil });
        this.stats[1 - i].ppChances++;
        this.unitIdx[1 - i]++;
        const m = this.men();
        if (start > this.sec) note += ` \u0428\u0442\u0440\u0430\u0444 \u043D\u0430\u0447\u043D\u0451\u0442\u0441\u044F, \u043A\u043E\u0433\u0434\u0430 \u0437\u0430\u043A\u043E\u043D\u0447\u0438\u0442\u0441\u044F \u043E\u0434\u043D\u043E \u0438\u0437 \u0443\u0434\u0430\u043B\u0435\u043D\u0438\u0439 \u2014 \xAB${this.label(i)}\xBB \u0434\u043E \u0442\u0435\u0445 \u043F\u043E\u0440 \u0432\u0442\u0440\u043E\u0451\u043C.`;
        else if (m[i] === 3) note += ` \xAB${this.label(i)}\xBB \u043E\u0441\u0442\u0430\u0451\u0442\u0441\u044F \u0432\u0442\u0440\u043E\u0451\u043C: ${m[1 - i]} \u043D\u0430 3!`;
      }
      if (out) this.misconducts[i] = [...this.misconducts[i].filter((x) => x.end > this.sec), { player: p, min: 20, start: this.sec, end: EJECT_END }];
      else if (kind === "misconduct" || call.plus === "misconduct") {
        const from = Math.max(this.sec, boxUntil);
        this.misconducts[i] = [...this.misconducts[i].filter((x) => x.end > this.sec), { player: p, min: 10, start: this.sec, end: from + 600 }];
        boxUntil = from + 600;
      }
      if (out) note += " \u0423\u0434\u0430\u043B\u0451\u043D \u0434\u043E \u043A\u043E\u043D\u0446\u0430 \u043C\u0430\u0442\u0447\u0430.";
      if (kind === "bench") note += " \u041E\u0442\u0431\u044B\u0432\u0430\u0435\u0442 \u0448\u0442\u0440\u0430\u0444 \u043F\u043E \u0443\u043A\u0430\u0437\u0430\u043D\u0438\u044E \u0442\u0440\u0435\u043D\u0435\u0440\u0430.";
      const name = this.P[p]?.name ?? "";
      this.push({ type: "penalty", team: teamId, player: p, pim, pp: short > 0, penKind: kind, penLen: penLength(call), penReason: call.reason, ejected: out || void 0, penUntil: this.penUntil(), boxUntil, text: `${penHeadline(call)}: ${name} (${this.label(i)}) \u2014 ${call.reason}${note ? `.${note}` : ""}` });
    }
    /** A penalty shot (буллит): the shooter alone against the goalie; a goal counts like any other. */
    penaltyShot(r, iceFoul = [], iceShoot = []) {
      const i = r.side, o = 1 - i, teamId = this.team(i).id, sp = this.P[r.shooter];
      const fouler = r.fouler ? this.P[r.fouler]?.name : "";
      this.push({ type: "info", team: teamId, text: `\u0428\u0442\u0440\u0430\u0444\u043D\u043E\u0439 \u0431\u0440\u043E\u0441\u043E\u043A! ${fouler ? `${fouler} (${this.label(o)}) \u2014 ${r.reason} \u043F\u0440\u0438 \u0432\u044B\u0445\u043E\u0434\u0435 \u043E\u0434\u0438\u043D \u043D\u0430 \u043E\u0434\u0438\u043D. ` : ""}\u0418\u0441\u043F\u043E\u043B\u043D\u044F\u0435\u0442 ${sp?.name ?? ""}` });
      this.shots[i]++;
      this.stats[i].shots++;
      this.line(r.shooter).shots++;
      const gl = r.goalie ? this.line(r.goalie) : null;
      if (gl) gl.shotsAgainst++;
      const time = this.clock();
      const m = this.men(), strength = m[i] < m[o] ? "SH" : m[i] === m[o] && m[i] < 5 ? "4v4" : "EV";
      if (r.goal) {
        this.score[i]++;
        this.line(r.shooter).goals++;
        if (gl) gl.goalsAgainst++;
        this.scorers.push({ period: this.period, time, team: teamId, scorer: r.shooter, assists: [], strength });
        this.push({ type: "goal", team: teamId, player: r.shooter, players: [], strength, shotType: "wrist", x: 84, y: 50, xg: PENALTY_SHOT_GOAL, zone: "slot", score: [this.score[0], this.score[1]], goalie: r.goalie, pp: false, penUntil: this.penUntil(), ice: i === 0 ? [iceShoot, iceFoul] : [iceFoul, iceShoot], text: `\u0413\u041E\u041B! ${sp?.name ?? ""} \u0440\u0435\u0430\u043B\u0438\u0437\u0443\u0435\u0442 \u0448\u0442\u0440\u0430\u0444\u043D\u043E\u0439 \u0431\u0440\u043E\u0441\u043E\u043A` });
      } else {
        if (gl) gl.saves++;
        this.push({ type: "shot", team: teamId, player: r.shooter, strength: "EV", shotType: "wrist", x: 84, y: 50, xg: PENALTY_SHOT_GOAL, zone: "slot", goalie: r.goalie, ice: i === 0 ? [iceShoot, iceFoul] : [iceFoul, iceShoot], text: `\u0428\u0442\u0440\u0430\u0444\u043D\u043E\u0439 \u0431\u0440\u043E\u0441\u043E\u043A: ${sp?.name ?? ""} \u2014 ${r.goalie ? `\u0441\u0435\u0439\u0432 ${this.P[r.goalie]?.name ?? ""}` : "\u043C\u0438\u043C\u043E"}` });
      }
    }
    /* ---------------- a period played on the rink (the manager controls a skater) ----------------
     * The rink decides what happens (shots, saves, goals, penalties, hits); the engine only keeps the books, so the
     * result, the box score, the player lines, the shot map and the play-by-play are the same as for a simulated game.
     */
    /** Starts a played block: the next period (or overtime) begins at the current game second. */
    beginPlayed(kind) {
      const start = this.events.length;
      this.period++;
      this.blockKind = kind;
      this.blockStart = this.sec;
      this.curBlockMeta = null;
      this.playedS0 = [this.score[0], this.score[1]];
      if (this.period === 1 && this.derby) this.push({ type: "info", text: `\u{1F525} ${this.derby.title}! ${this.derby.subtitle} \u2014 \u0430\u043D\u0448\u043B\u0430\u0433 \u043D\u0430 \u0442\u0440\u0438\u0431\u0443\u043D\u0430\u0445!` });
      this.push({ type: "period_start", text: `${periodName(this.period, kind)} \u043D\u0430\u0447\u0430\u043B\u0441\u044F` });
      return this.events.slice(start);
    }
    /** Game second of the played block: `elapsed` seconds on the period clock since its start. */
    playedClock(elapsed) {
      this.sec = this.blockStart + clamp(elapsed, 0, blockLen(this.blockKind) || 1200);
    }
    /** One play of a played block at `elapsed` seconds of the period. Returns the play-by-play event (if any). */
    recordPlayed(elapsed, r) {
      this.playedClock(elapsed);
      const i = r.side, o = 1 - i, teamId = this.team(i).id;
      const mark = (ti, id) => {
        if (id) this.teamOf[id] = ti;
      };
      if (r.type === "shot") {
        r.ice[0].forEach((id) => mark(0, id));
        r.ice[1].forEach((id) => mark(1, id));
        mark(i, r.shooter);
        r.assists.forEach((id) => mark(i, id));
        mark(o, r.blocker);
      }
      if (r.type === "hit") {
        mark(i, r.player);
        mark(o, r.victim);
      }
      if (r.type === "penalty") mark(i, r.player);
      if (r.type === "penaltyShot") {
        mark(i, r.shooter);
        if (r.fouler) mark(o, r.fouler);
      }
      if (r.type === "hit") {
        this.stats[i].hits++;
        this.push({ type: "hit", team: teamId, player: r.player, players: [r.victim], text: `\u0421\u0438\u043B\u043E\u0432\u043E\u0439 \u043F\u0440\u0438\u0451\u043C: ${this.P[r.player]?.name ?? ""} \u043F\u0440\u043E\u0442\u0438\u0432 ${this.P[r.victim]?.name ?? ""}` });
        return this.events[this.events.length - 1];
      }
      if (r.type === "info") {
        this.push({ type: "info", team: teamId, score: [this.score[0], this.score[1]], penUntil: this.penUntil(), text: r.text });
        return this.events[this.events.length - 1];
      }
      if (r.type === "penalty") {
        const min = r.min;
        if (r.coin) {
          this.line(r.player).pim += min;
          this.stats[i].pim += min;
          this.pens[i] = this.pens[i].filter((x) => x.end > this.sec);
          this.pens[i].push({ player: r.player, min, start: this.sec, end: this.sec + min * 60, coin: true });
          this.push({ type: "penalty", team: teamId, player: r.player, pim: min, pp: false, penKind: "major", penLen: `${min} \u043C\u0438\u043D`, penReason: r.reason, penUntil: this.penUntil(), boxUntil: this.sec + min * 60, text: `\u0411\u043E\u043B\u044C\u0448\u043E\u0439 \u0448\u0442\u0440\u0430\u0444 (${min} \u043C\u0438\u043D): ${this.P[r.player]?.name ?? ""} (${this.label(i)}) \u2014 ${r.reason} (\u0432\u0437\u0430\u0438\u043C\u043D\u044B\u0439)` });
          return this.events[this.events.length - 1];
        }
        const kind = r.kind ?? (min >= 5 ? "major" : min === 4 ? "double" : "minor");
        this.assessCall(i, r.player, { kind, reason: r.reason, ...r.plus ? { plus: r.plus } : {} });
        return this.events[this.events.length - 1];
      }
      if (r.type === "penaltyShot") {
        const fouler = r.fouler ? this.P[r.fouler]?.name : "";
        this.push({ type: "info", team: teamId, score: [this.score[0], this.score[1]], text: `\u0428\u0442\u0440\u0430\u0444\u043D\u043E\u0439 \u0431\u0440\u043E\u0441\u043E\u043A${fouler ? ` (${fouler} \u2014 ${r.reason})` : ""}: ${this.P[r.shooter]?.name ?? ""} \u2014 ${r.goal ? "\u0433\u043E\u043B!" : "\u043D\u0435 \u0440\u0435\u0430\u043B\u0438\u0437\u043E\u0432\u0430\u043D"}` });
        return this.events[this.events.length - 1];
      }
      const sp = this.P[r.shooter];
      const time = this.clock();
      const zone = r.zone, xg = Math.round(clamp(r.xg, 0, 0.95) * 1e3) / 1e3;
      const onNet = r.outcome === "goal" || r.outcome === "save";
      if (onNet) {
        this.shots[i]++;
        this.stats[i].shots++;
        this.line(r.shooter).shots++;
        this.stats[i].xg = Math.round(((this.stats[i].xg ?? 0) + xg) * 1e3) / 1e3;
        if (xg >= 0.12) this.stats[i].dangerShots = (this.stats[i].dangerShots ?? 0) + 1;
      }
      const outcome = r.outcome === "goal" ? "goal" : r.outcome === "save" ? "save" : "miss";
      if (r.outcome !== "block") this.shotMap.push({ t: i, player: r.shooter, period: this.period, time, x: r.x, y: r.y, xg, outcome, zone, strength: r.strength, shotType: r.shotType });
      const ice = [r.ice[0], r.ice[1]];
      if (r.outcome === "goal") {
        this.score[i]++;
        this.unansweredGoals[i]++;
        this.unansweredGoals[o] = 0;
        if (r.strength === "PP") {
          this.stats[i].ppGoals++;
          this.releaseOnPPGoal(o);
        }
        this.line(r.shooter).goals++;
        for (const a of r.assists) this.line(a).assists++;
        const mine = skatersOf(ice[i], this.P), theirs = skatersOf(ice[o], this.P);
        if (r.strength === "EV" || r.strength === "4v4" || r.strength === "EN") {
          for (const id of mine) this.line(id).plusMinus++;
          for (const id of theirs) this.line(id).plusMinus--;
        } else if (r.strength === "SH") for (const id of mine) this.line(id).plusMinus++;
        if (r.goalie) {
          const gl = this.line(r.goalie);
          gl.shotsAgainst++;
          gl.goalsAgainst++;
        }
        this.scorers.push({ period: this.period, time, team: teamId, scorer: r.shooter, assists: r.assists, strength: r.strength });
        const label = r.strength === "PP" ? " \u2014 \u0432 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435" : r.strength === "SH" ? " \u2014 \u0432 \u043C\u0435\u043D\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435" : r.strength === "EN" ? " \u2014 \u043F\u0443\u0441\u0442\u044B\u0435 \u0432\u043E\u0440\u043E\u0442\u0430!" : "";
        this.push({
          type: "goal",
          systems: r.systems,
          team: teamId,
          player: r.shooter,
          players: r.assists,
          strength: r.strength,
          shotType: r.shotType,
          x: r.x,
          y: r.y,
          xg,
          zone,
          score: [this.score[0], this.score[1]],
          goalie: r.goalie,
          pp: r.strength === "PP",
          penUntil: this.penUntil(),
          ice,
          text: `\u0413\u041E\u041B! ${sp?.name ?? ""}${r.assists.length ? ` (${r.assists.map((a) => this.P[a]?.name).join(", ")})` : ""}${label}`
        });
        return this.events[this.events.length - 1];
      }
      if (r.outcome === "save" && r.goalie) {
        const gl = this.line(r.goalie);
        gl.shotsAgainst++;
        gl.saves++;
        this.push({ type: "shot", systems: r.systems, team: teamId, player: r.shooter, shotType: r.shotType, strength: r.strength, x: r.x, y: r.y, xg, zone, goalie: r.goalie, ice, text: `\u0411\u0440\u043E\u0441\u043E\u043A ${sp?.name ?? ""} \u2014 \u0441\u0435\u0439\u0432 ${this.P[r.goalie]?.name ?? ""}` });
        return this.events[this.events.length - 1];
      }
      if (r.outcome === "miss") {
        this.push({ type: "miss", systems: r.systems, team: teamId, player: r.shooter, shotType: r.shotType, strength: r.strength, x: r.x, y: r.y, xg, zone, ice, text: `${r.post ? "\u0428\u0442\u0430\u043D\u0433\u0430!" : "\u041C\u0438\u043C\u043E \u0432\u043E\u0440\u043E\u0442:"} ${sp?.name ?? ""}` });
        return this.events[this.events.length - 1];
      }
      this.push({ type: "info", team: teamId, player: r.shooter, text: r.outcome === "block" ? `\u0411\u0440\u043E\u0441\u043E\u043A ${sp?.name ?? ""} \u0437\u0430\u0431\u043B\u043E\u043A\u0438\u0440\u043E\u0432\u0430\u043D${r.blocker ? `: ${this.P[r.blocker]?.name ?? ""}` : ""}` : r.post ? `\u0428\u0442\u0430\u043D\u0433\u0430! \u0411\u0440\u043E\u0441\u043E\u043A ${sp?.name ?? ""}` : `\u0411\u0440\u043E\u0441\u043E\u043A ${sp?.name ?? ""} \u2014 \u043C\u0438\u043C\u043E \u0432\u043E\u0440\u043E\u0442` });
      return this.events[this.events.length - 1];
    }
    /** Ends a played block at `elapsed` seconds of its clock (the full length, or the sudden-death goal). */
    endPlayed(elapsed) {
      const start = this.events.length, kind = this.blockKind, period = this.period;
      this.playedClock(elapsed);
      this.periodScores.push([this.score[0] - this.playedS0[0], this.score[1] - this.playedS0[1]]);
      this.push({ type: "period_end", text: `${periodName(period, kind)} \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D. \u0421\u0447\u0451\u0442 ${this.score[0]}:${this.score[1]}`, score: [this.score[0], this.score[1]] });
      if (kind === "reg") this.status = period >= 3 ? this.tied ? "ot" : "done" : "playing";
      else this.status = this.tied ? this.playoff ? "ot" : "so" : "done";
      return this.events.slice(start);
    }
    /** Penalties still running at the end of a played block: [player, end] per team (they carry over to the next one). */
    playedBox() {
      const of = (i) => [
        ...this.pens[i].filter((x) => x.end > this.sec).map((x) => x.coin ? [x.player, x.end, true] : [x.player, x.end]),
        // misconducts (10 minutes) and ejections (ДдКМ, match penalties: the end is EJECT_END) — the team stays at full strength
        ...this.misconducts[i].filter((x) => x.end > this.sec && !this.pens[i].some((y) => y.player === x.player && y.end > this.sec)).map((x) => [x.player, x.end, true])
      ];
      return [of(0), of(1)];
    }
    takeHit(i, iceI, iceO) {
      const a = pickWeighted(skatersOf(iceI, this.P), (id) => 0.4 + (this.P[id].skills.checking ?? 60) / 50);
      const v = pick(skatersOf(iceO, this.P));
      if (!a || !v) return;
      this.stats[i].hits++;
      if (!this.quiet) this.push({ type: "hit", team: this.team(i).id, player: a, players: [v], text: `\u0421\u0438\u043B\u043E\u0432\u043E\u0439 \u043F\u0440\u0438\u0451\u043C: ${this.P[a].name} \u043F\u0440\u043E\u0442\u0438\u0432 ${this.P[v].name}` });
    }
    /** Skaters dressed for the shootout, best shooters first (the manager's picker and the AI order use it). */
    shootoutCandidates(i) {
      const L = this.team(i).lineup;
      const ids = skatersOf([...L.F.flat(), ...L.D.flat(), L.u20F ?? null, L.u20D ?? null], this.P).filter((id) => !this.P[id].injury || this.P[id].playingThroughInjury);
      return [...new Set(ids)].sort((a, b) => shootoutSkill(this.P[b]) - shootoutSkill(this.P[a]));
    }
    /**
     * Shootout: three different shooters per team; it stops as soon as one side can no longer catch up. Still level
     * after three rounds, it goes on one pair at a time (any skater may shoot again) until a round is won.
     */
    simSO() {
      const start = this.soBegin();
      const order = this.soOrders();
      const att = [];
      for (let next = soNext(att); next && next.round < 200; next = soNext(att)) {
        const i = next.side;
        const sh = soShooter(order[i], next.round);
        const gid = this.goalies[1 - i] ?? null;
        const g = gid ? this.P[gid] : null;
        let ok = false;
        if (sh) {
          const sp = this.P[sh];
          const gOvr = g ? effectiveGoalieOvr(g, this.team(1 - i).roadStreak ?? 0) + (this.team(1 - i).coaching?.goalie ?? 0) : 55;
          const lead = (this.team(i).leadershipBonus ?? 0) * 8e-3;
          const pr = clamp(0.27 + lead + (shootoutSkill(sp) - 70) * 55e-4 - (gOvr - 70) * 35e-4, 0.12, 0.6);
          ok = Math.random() < pr;
        }
        const a = { side: i, shooter: sh ?? "", goalie: gid, goal: ok, round: next.round };
        att.push(a);
        if (sh) this.soPush(a, soTally(att));
      }
      this.soFinish(soTally(att));
      return this.events.slice(start);
    }
    /** The shooting order of each side: the manager's first three, then the bench's best shooters. */
    soOrders() {
      return [0, 1].map((i) => {
        const all = this.shootoutCandidates(i);
        const picked = (this.soOrder[i] ?? []).filter((id, k, arr) => all.includes(id) && arr.indexOf(id) === k).slice(0, 3);
        return [...picked, ...all.filter((id) => !picked.includes(id))];
      });
    }
    /**
     * A shootout played on the ice (PlayRink kind 'so'): its attempts into the books, exactly as a simulated series is
     * written, and the game decided. An undecided list (the series was left) is finished by the engine.
     */
    applyShootout(played) {
      this.hadSO = true;
      const start = this.soBegin();
      const att = [];
      for (const a of played) {
        const next = soNext(att);
        if (!next) break;
        const x = { ...a, side: next.side, round: next.round };
        att.push(x);
        this.soPush(x, soTally(att));
      }
      if (soNext(att)) {
        const order = this.soOrders();
        for (let next = soNext(att); next && next.round < 200; next = soNext(att)) {
          const sh = soShooter(order[next.side], next.round);
          const gid = this.goalies[1 - next.side] ?? null;
          const x = { side: next.side, shooter: sh ?? "", goalie: gid, goal: !!sh && Math.random() < 0.33, round: next.round };
          att.push(x);
          if (sh) this.soPush(x, soTally(att));
        }
      }
      this.soFinish(soTally(att));
      this.status = "done";
      return this.events.slice(start);
    }
    soBegin() {
      const start = this.events.length;
      this.period++;
      this.blockKind = "so";
      this.blockStart = this.sec;
      this.push({ type: "period_start", text: "\u041D\u0430\u0447\u0438\u043D\u0430\u0435\u0442\u0441\u044F \u0441\u0435\u0440\u0438\u044F \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432: \u043F\u043E \u0442\u0440\u0438 \u0431\u0440\u043E\u0441\u043A\u0430, \u043F\u0440\u0438 \u0440\u0430\u0432\u0435\u043D\u0441\u0442\u0432\u0435 \u2014 \u043F\u043E \u043E\u0434\u043D\u043E\u043C\u0443 \u0434\u043E \u043F\u0435\u0440\u0432\u043E\u0433\u043E \u043F\u0440\u043E\u043C\u0430\u0445\u0430" });
      return start;
    }
    soPush(a, so) {
      const sp = this.P[a.shooter];
      const g = a.goalie ? this.P[a.goalie] : null;
      const how = a.goal ? pick(["\u0417\u0410\u0411\u0418\u0412\u0410\u0415\u0422 \u0444\u0438\u043D\u0442\u043E\u043C", "\u0417\u0410\u0411\u0418\u0412\u0410\u0415\u0422 \u043A\u0438\u0441\u0442\u0435\u0432\u044B\u043C", "\u0417\u0410\u0411\u0418\u0412\u0410\u0415\u0422 \u043F\u043E\u0434 \u043F\u0435\u0440\u0435\u043A\u043B\u0430\u0434\u0438\u043D\u0443", "\u0417\u0410\u0411\u0418\u0412\u0410\u0415\u0422 \u043C\u0435\u0436\u0434\u0443 \u0449\u0438\u0442\u043A\u043E\u0432", "\u0417\u0410\u0411\u0418\u0412\u0410\u0415\u0422 \u0441 \u0431\u044D\u043A\u0445\u0435\u043D\u0434\u0430"]) : pick(["\u0432\u0440\u0430\u0442\u0430\u0440\u044C \u0431\u0435\u0440\u0451\u0442 \u0431\u0440\u043E\u0441\u043E\u043A", "\u0449\u0438\u0442\u043E\u043A \u0432\u0440\u0430\u0442\u0430\u0440\u044F", "\u043C\u0438\u043C\u043E \u0432\u043E\u0440\u043E\u0442", "\u0448\u0442\u0430\u043D\u0433\u0430!", "\u0432\u0440\u0430\u0442\u0430\u0440\u044C \u043D\u0435 \u043A\u0443\u043F\u0438\u043B\u0441\u044F \u043D\u0430 \u0444\u0438\u043D\u0442"]);
      this.push({
        type: a.goal ? "so_goal" : "so_miss",
        team: this.team(a.side).id,
        player: a.shooter,
        goalie: a.goalie ?? null,
        round: a.round,
        time: `${a.round}-\u0439 \u0440\u0430\u0443\u043D\u0434`,
        so: [so[0], so[1]],
        text: `\u0411\u0443\u043B\u043B\u0438\u0442, ${a.round}-\u0439 \u0440\u0430\u0443\u043D\u0434: ${sp?.name ?? "\u2014"} \u2014 ${how}${g ? ` (${g.name})` : ""}. \u0421\u0435\u0440\u0438\u044F ${so[0]}:${so[1]}`
      }, true);
    }
    soFinish(so) {
      const w = so[0] > so[1] ? 0 : 1;
      this.score[w]++;
      this.periodScores.push([so[0], so[1]]);
      this.push({ type: "period_end", text: `\u0411\u0443\u043B\u043B\u0438\u0442\u044B ${so[0]}:${so[1]}. \u041F\u043E\u0431\u0435\u0434\u0430 ${this.label(w)} \u2014 ${this.score[0]}:${this.score[1]}`, score: [this.score[0], this.score[1]], so: [so[0], so[1]] }, true);
    }
    computeStars(winner) {
      const cand2 = [];
      for (const id in this.lines) {
        const l = this.lines[id];
        const p = this.P[id];
        if (!p) continue;
        const ti = this.teamOf[id] ?? (isGoalie(p) ? this.goalies[0] === id ? 0 : 1 : 0);
        const won = ti === winner;
        let v = 0;
        if (isGoalie(p)) v = l.saves * 0.12 - l.goalsAgainst * 0.6 + (won ? 2 : 0) + (won && l.goalsAgainst === 0 ? 2 : 0);
        else {
          v = l.goals * 2 + l.assists + l.plusMinus * 0.3 + l.shots * 0.1 + (won ? 0.5 : 0);
          if (l.goals >= 3) v += 2;
        }
        if (l.goals + l.assists + l.saves > 0) cand2.push({ id, v, ti });
      }
      cand2.sort((a, b) => b.v - a.v);
      if (cand2.length > 1 && cand2[0].ti !== winner) {
        const i = cand2.findIndex((c) => c.ti === winner);
        if (i > 0) {
          const [c] = cand2.splice(i, 1);
          cand2.unshift(c);
        }
      }
      return cand2.slice(0, 3).map((c) => c.id);
    }
    result() {
      const [h, a] = this.score;
      const winner = h > a ? 0 : 1;
      const mins = this.hadSO ? 65 : Math.min(65, Math.round(this.sec / 60));
      for (const [id, m] of Object.entries(this.gMin)) this.line(id).minutes = m;
      for (const i of [0, 1]) {
        const gid = this.goalies[i];
        if (gid) this.line(gid).minutes = (this.gMin[gid] ?? 0) + Math.max(0, mins - Math.round(this.gOn[i] / 60));
      }
      const dressed = (st) => [...st.lineup.F.flat(), ...st.lineup.D.flat(), st.lineup.u20F, st.lineup.u20D, st.lineup.starterG, st.lineup.backupG].filter(
        (x) => !!x
      );
      for (const id of [...dressed(this.home), ...dressed(this.away)]) this.line(id);
      return {
        home: this.home.id,
        away: this.away.id,
        homeScore: h,
        awayScore: a,
        ot: this.period > 3 && !this.hadSO,
        so: this.hadSO,
        periods: this.period,
        periodScores: this.periodScores,
        homeStats: this.stats[0],
        awayStats: this.stats[1],
        events: this.events,
        scorers: this.scorers,
        lines: this.lines,
        homeGoalie: this.goalies[0],
        awayGoalie: this.goalies[1],
        homeDressed: dressed(this.home),
        awayDressed: dressed(this.away),
        stars: this.computeStars(winner),
        shotMap: this.shotMap.length ? this.shotMap : void 0
      };
    }
  };

  // src/game/simTeam.ts
  function buildSimTeam(state, tid, lineup) {
    const T = state.teams[tid];
    return {
      id: tid,
      lineup,
      name: T.name,
      tactics: getTeamTactics(T),
      chemGP: T.chemGP,
      chemPractice: T.chemPractice,
      leadershipBonus: teamLeadershipBonus(T, state.players),
      coaching: coachingEffects(T, state.players),
      roadStreak: T.roadStreak ?? 0
    };
  }

  // src/game/scouting.ts
  var emptyScouting = () => ({ knowledge: {}, assignments: [] });
  function ensureScouting(state) {
    var _a, _b;
    state.scouting ?? (state.scouting = emptyScouting());
    (_a = state.scouting).knowledge ?? (_a.knowledge = {});
    (_b = state.scouting).assignments ?? (_b.assignments = []);
    return state.scouting;
  }
  var scoutLevel = (state) => clamp(Math.round(state.teams[state.userTeamId]?.facilities?.scouting ?? 1), 1, 5);
  var scoutSlots = (state) => 1 + scoutLevel(state);
  function fame(p) {
    if (p.overall >= 84) return 70;
    if (p.overall >= 80) return 55;
    if (p.overall >= 75) return 35;
    if (p.overall >= 70) return 20;
    return 8;
  }
  function knowledgeOf(state, p) {
    if (p.teamId && p.teamId === state.userTeamId) return 100;
    const k = state.scouting?.knowledge?.[p.id] ?? 0;
    return clamp(Math.max(k, fame(p)) + (k > 0 ? Math.min(15, fame(p) * 0.25) : 0), 0, 100);
  }
  function gain(state, id, amount) {
    const sc = ensureScouting(state);
    sc.knowledge[id] = clamp((sc.knowledge[id] ?? 0) + amount, 0, 100);
  }
  function scoutGame(state, playerIds) {
    for (const id of playerIds) {
      const p = state.players[id];
      if (p && p.teamId !== state.userTeamId) gain(state, id, 12);
    }
  }
  function assignScout(state, kind, target) {
    const sc = ensureScouting(state);
    if (sc.assignments.some((a) => a.kind === kind && a.target === target)) return "\u0421\u043A\u0430\u0443\u0442 \u0443\u0436\u0435 \u0440\u0430\u0431\u043E\u0442\u0430\u0435\u0442 \u043F\u043E \u044D\u0442\u043E\u043C\u0443 \u0437\u0430\u0434\u0430\u043D\u0438\u044E";
    if (sc.assignments.length >= scoutSlots(state)) return `\u0412\u0441\u0435 \u0441\u043A\u0430\u0443\u0442\u044B \u0437\u0430\u043D\u044F\u0442\u044B (${scoutSlots(state)}). \u041E\u0442\u0437\u043E\u0432\u0438\u0442\u0435 \u043E\u0434\u043D\u043E \u0438\u0437 \u0437\u0430\u0434\u0430\u043D\u0438\u0439 \u0438\u043B\u0438 \u0443\u043B\u0443\u0447\u0448\u0438\u0442\u0435 \u0441\u043A\u0430\u0443\u0442\u0441\u043A\u043E\u0435 \u0431\u044E\u0440\u043E.`;
    if (kind === "player") {
      const p = state.players[target];
      if (!p) return "\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D";
      if (p.teamId === state.userTeamId) return "\u0421\u0432\u043E\u0438\u0445 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0448\u0442\u0430\u0431 \u0437\u043D\u0430\u0435\u0442 \u0438 \u0442\u0430\u043A";
      if (knowledgeOf(state, p) >= 96) return "\u042D\u0442\u043E\u0442 \u0438\u0433\u0440\u043E\u043A \u0443\u0436\u0435 \u0438\u0437\u0443\u0447\u0435\u043D";
    } else if (!state.teams[target] || target === state.userTeamId) return "\u041A\u043B\u0443\u0431 \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D";
    sc.assignments.push({ kind, target, since: state.day });
    return null;
  }
  function cancelScout(state, kind, target) {
    const sc = ensureScouting(state);
    sc.assignments = sc.assignments.filter((a) => !(a.kind === kind && a.target === target));
  }
  function stepScouting(state, days) {
    const sc = ensureScouting(state);
    const lv = scoutLevel(state);
    const done = [];
    const keep = [];
    for (const a of sc.assignments) {
      if (a.kind === "player") {
        const p = state.players[a.target];
        if (!p || p.teamId === state.userTeamId) continue;
        gain(state, p.id, (10 + 4 * lv) * days);
        if (knowledgeOf(state, p) >= 96) {
          const team = p.teamId ? state.teams[p.teamId]?.short ?? "" : "\u0441\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0439 \u0430\u0433\u0435\u043D\u0442";
          done.push(`\u0421\u043A\u0430\u0443\u0442\u0441\u043A\u0438\u0439 \u043E\u0442\u0447\u0451\u0442: ${p.name} (${team}) \u2014 \u0440\u0435\u0439\u0442\u0438\u043D\u0433 ${p.overall}, \u043F\u043E\u0442\u0435\u043D\u0446\u0438\u0430\u043B ${p.potential}.`);
          continue;
        }
      } else {
        const T = state.teams[a.target];
        if (!T) continue;
        for (const id of T.players) gain(state, id, (3 + lv) * days);
        const ps = T.players.map((id) => state.players[id]).filter(Boolean);
        const avg = ps.reduce((s, p) => s + knowledgeOf(state, p), 0) / Math.max(1, ps.length);
        if (avg >= 95) {
          done.push(`\u0421\u043A\u0430\u0443\u0442\u044B \u0437\u0430\u043A\u043E\u043D\u0447\u0438\u043B\u0438 \u0438\u0437\u0443\u0447\u0430\u0442\u044C \xAB${T.name}\xBB: \u0440\u0435\u0439\u0442\u0438\u043D\u0433\u0438 \u0432\u0441\u0435\u0445 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u043A\u043B\u0443\u0431\u0430 \u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B \u0442\u043E\u0447\u043D\u043E.`);
          continue;
        }
      }
      keep.push(a);
    }
    sc.assignments = keep;
    return done;
  }
  function ageScoutingReports(state) {
    const sc = ensureScouting(state);
    for (const id in sc.knowledge) {
      sc.knowledge[id] = Math.round(sc.knowledge[id] * 0.55);
      if (sc.knowledge[id] < 5) delete sc.knowledge[id];
    }
    sc.assignments = [];
  }

  // src/game/derbies.ts
  function norm2(s) {
    return s.toLowerCase().replace(/ё/g, "\u0435");
  }
  function isClub(t, keys) {
    const id = norm2(t.id);
    const nm = norm2(t.name);
    const ct = norm2(t.city);
    return keys.some((k) => id === k || nm.includes(k) || ct.includes(k));
  }
  function pair(a, b, k1, k2) {
    return isClub(a, k1) && isClub(b, k2) || isClub(b, k1) && isClub(a, k2);
  }
  var DERBY_RULES = [
    {
      id: "green",
      title: "\u0417\u0435\u043B\u0451\u043D\u043E\u0435 \u0434\u0435\u0440\u0431\u0438",
      subtitle: "\u041A\u0430\u0437\u0430\u043D\u044C \u043F\u0440\u043E\u0442\u0438\u0432 \u0423\u0444\u044B \u2014 \u0433\u043B\u0430\u0432\u043D\u043E\u0435 \u043F\u0440\u043E\u0442\u0438\u0432\u043E\u0441\u0442\u043E\u044F\u043D\u0438\u0435 \u0412\u043E\u0441\u0442\u043E\u043A\u0430",
      intensity: 3,
      match: (a, b) => pair(a, b, ["akbars", "\u0430\u043A \u0431\u0430\u0440\u0441", "\u043A\u0430\u0437\u0430\u043D\u044C"], ["salavat", "\u0441\u0430\u043B\u0430\u0432\u0430\u0442", "\u0443\u0444\u0430"])
    },
    {
      id: "army",
      title: "\u0410\u0440\u043C\u0435\u0439\u0441\u043A\u043E\u0435 \u0434\u0435\u0440\u0431\u0438",
      subtitle: `\u0411\u0438\u0442\u0432\u0430 \u0434\u0432\u0443\u0445 \u0430\u0440\u043C\u0435\u0439\u0441\u043A\u0438\u0445 \u0441\u0442\u043E\u043B\u0438\u0446 ${LG()}`,
      intensity: 3,
      match: (a, b) => pair(a, b, ["cska", "\u0446\u0441\u043A\u0430"], ["ska", "\u0441\u0430\u043D\u043A\u0442-\u043F\u0435\u0442\u0435\u0440\u0431\u0443\u0440\u0433"]) && !isClub(a, ["spartak", "\u0441\u043F\u0430\u0440\u0442\u0430\u043A"]) && !isClub(b, ["spartak", "\u0441\u043F\u0430\u0440\u0442\u0430\u043A"])
    },
    {
      id: "siberian",
      title: "\u0421\u0438\u0431\u0438\u0440\u0441\u043A\u043E\u0435 \u0434\u0435\u0440\u0431\u0438",
      subtitle: "\u041D\u043E\u0432\u043E\u0441\u0438\u0431\u0438\u0440\u0441\u043A \u043F\u0440\u043E\u0442\u0438\u0432 \u041E\u043C\u0441\u043A\u0430 \u2014 \u0431\u0438\u0442\u0432\u0430 \u0437\u0430 \u0421\u0438\u0431\u0438\u0440\u044C",
      intensity: 3,
      match: (a, b) => pair(a, b, ["sibir", "\u0441\u0438\u0431\u0438\u0440\u044C", "\u043D\u043E\u0432\u043E\u0441\u0438\u0431\u0438\u0440\u0441\u043A"], ["avangard", "\u0430\u0432\u0430\u043D\u0433\u0430\u0440\u0434", "\u043E\u043C\u0441\u043A"])
    },
    {
      id: "ural-classic",
      title: "\u0423\u0440\u0430\u043B\u044C\u0441\u043A\u043E\u0435 \u0434\u0435\u0440\u0431\u0438",
      subtitle: "\u042E\u0436\u043D\u043E\u0443\u0440\u0430\u043B\u044C\u0441\u043A\u0430\u044F \u043A\u043B\u0430\u0441\u0441\u0438\u043A\u0430 \u041C\u0430\u0433\u043D\u0438\u0442\u043E\u0433\u043E\u0440\u0441\u043A\u0430 \u0438 \u0427\u0435\u043B\u044F\u0431\u0438\u043D\u0441\u043A\u0430",
      intensity: 3,
      match: (a, b) => pair(a, b, ["metallurg", "\u043C\u0435\u0442\u0430\u043B\u043B\u0443\u0440\u0433", "\u043C\u0430\u0433\u043D\u0438\u0442\u043E\u0433\u043E\u0440\u0441\u043A"], ["traktor", "\u0442\u0440\u0430\u043A\u0442\u043E\u0440", "\u0447\u0435\u043B\u044F\u0431\u0438\u043D\u0441\u043A"])
    },
    {
      id: "fareast",
      title: "\u0414\u0430\u043B\u044C\u043D\u0435\u0432\u043E\u0441\u0442\u043E\u0447\u043D\u043E\u0435 \u0434\u0435\u0440\u0431\u0438",
      subtitle: "\u0425\u0430\u0431\u0430\u0440\u043E\u0432\u0441\u043A \u043F\u0440\u043E\u0442\u0438\u0432 \u0412\u043B\u0430\u0434\u0438\u0432\u043E\u0441\u0442\u043E\u043A\u0430 \u2014 \u0431\u0438\u0442\u0432\u0430 \u0437\u0430 \u0422\u0438\u0445\u0438\u0439 \u043E\u043A\u0435\u0430\u043D",
      intensity: 3,
      match: (a, b) => pair(a, b, ["amur", "\u0430\u043C\u0443\u0440", "\u0445\u0430\u0431\u0430\u0440\u043E\u0432\u0441\u043A"], ["admiral", "\u0430\u0434\u043C\u0438\u0440\u0430\u043B", "\u0432\u043B\u0430\u0434\u0438\u0432\u043E\u0441\u0442\u043E\u043A"])
    },
    {
      id: "moscow",
      title: "\u0421\u0442\u043E\u043B\u0438\u0447\u043D\u043E\u0435 \u0434\u0435\u0440\u0431\u0438",
      subtitle: "\u041F\u0440\u0438\u043D\u0446\u0438\u043F\u0438\u0430\u043B\u044C\u043D\u0430\u044F \u0431\u0438\u0442\u0432\u0430 \u043C\u043E\u0441\u043A\u043E\u0432\u0441\u043A\u0438\u0445 \u043A\u043B\u0443\u0431\u043E\u0432",
      intensity: 3,
      match: (a, b) => a.id !== b.id && norm2(a.city) === "\u043C\u043E\u0441\u043A\u0432\u0430" && norm2(b.city) === "\u043C\u043E\u0441\u043A\u0432\u0430"
    },
    {
      id: "ural-big",
      title: "\u0411\u043E\u043B\u044C\u0448\u043E\u0435 \u0443\u0440\u0430\u043B\u044C\u0441\u043A\u043E\u0435 \u0434\u0435\u0440\u0431\u0438",
      subtitle: "\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u0447\u0435\u0441\u0442\u0432\u043E \u043B\u0438\u0434\u0435\u0440\u043E\u0432 \u0423\u0440\u0430\u043B\u0430",
      intensity: 2,
      match: (a, b) => pair(a, b, ["avtomobilist", "\u0430\u0432\u0442\u043E\u043C\u043E\u0431\u0438\u043B\u0438\u0441\u0442", "\u0435\u043A\u0430\u0442\u0435\u0440\u0438\u043D\u0431\u0443\u0440\u0433"], ["metallurg", "\u043C\u0435\u0442\u0430\u043B\u043B\u0443\u0440\u0433", "\u0442\u0440\u0430\u043A\u0442\u043E\u0440", "traktor"])
    },
    {
      id: "tatar",
      title: "\u0422\u0430\u0442\u0430\u0440\u0441\u0442\u0430\u043D\u0441\u043A\u043E\u0435 \u0434\u0435\u0440\u0431\u0438",
      subtitle: "\u0420\u0435\u0441\u043F\u0443\u0431\u043B\u0438\u043A\u0430\u043D\u0441\u043A\u043E\u0435 \u043F\u0440\u043E\u0442\u0438\u0432\u043E\u0441\u0442\u043E\u044F\u043D\u0438\u0435 \u041A\u0430\u0437\u0430\u043D\u0438 \u0438 \u041D\u0438\u0436\u043D\u0435\u043A\u0430\u043C\u0441\u043A\u0430",
      intensity: 2,
      match: (a, b) => pair(a, b, ["akbars", "\u0430\u043A \u0431\u0430\u0440\u0441"], ["neftekhimik", "\u043D\u0435\u0444\u0442\u0435\u0445\u0438\u043C\u0438\u043A", "\u043D\u0438\u0436\u043D\u0435\u043A\u0430\u043C\u0441\u043A"])
    },
    {
      id: "two-capitals",
      title: "\u0414\u0435\u0440\u0431\u0438 \u0434\u0432\u0443\u0445 \u0441\u0442\u043E\u043B\u0438\u0446",
      subtitle: "\u0421\u0430\u043D\u043A\u0442-\u041F\u0435\u0442\u0435\u0440\u0431\u0443\u0440\u0433 \u043F\u0440\u043E\u0442\u0438\u0432 \u041C\u043E\u0441\u043A\u0432\u044B",
      intensity: 2,
      match: (a, b) => pair(a, b, ["ska", "\u0441\u0430\u043D\u043A\u0442-\u043F\u0435\u0442\u0435\u0440\u0431\u0443\u0440\u0433"], ["spartak", "\u0441\u043F\u0430\u0440\u0442\u0430\u043A", "dinamo-msk", "\u0434\u0438\u043D\u0430\u043C\u043E \u043C\u043E\u0441\u043A\u0432\u0430"])
    },
    {
      id: "volga",
      title: "\u0412\u043E\u043B\u0436\u0441\u043A\u043E\u0435 \u0434\u0435\u0440\u0431\u0438",
      subtitle: "\u041F\u0440\u043E\u0442\u0438\u0432\u043E\u0441\u0442\u043E\u044F\u043D\u0438\u0435 \u043A\u043B\u0443\u0431\u043E\u0432 \u041F\u043E\u0432\u043E\u043B\u0436\u044C\u044F",
      intensity: 2,
      match: (a, b) => pair(a, b, ["torpedo", "\u0442\u043E\u0440\u043F\u0435\u0434\u043E", "\u043D\u0438\u0436\u043D\u0438\u0439 \u043D\u043E\u0432\u0433\u043E\u0440\u043E\u0434"], ["lokomotiv", "\u043B\u043E\u043A\u043E\u043C\u043E\u0442\u0438\u0432", "lada", "\u043B\u0430\u0434\u0430"]) || pair(a, b, ["lada", "\u043B\u0430\u0434\u0430", "\u0442\u043E\u043B\u044C\u044F\u0442\u0442\u0438"], ["akbars", "\u0430\u043A \u0431\u0430\u0440\u0441"])
    }
  ];
  function getDerby(home, away) {
    if (!home || !away || home.id === away.id) return null;
    for (const r of DERBY_RULES) {
      if (r.match(home, away)) {
        const top = r.intensity === 3;
        return {
          id: r.id,
          title: r.title,
          subtitle: r.subtitle,
          intensity: r.intensity,
          gateBonus: top ? 45e5 : 28e5,
          hitMult: top ? 1.38 : 1.24,
          penMult: top ? 1.12 : 1.07,
          moraleMult: top ? 1.8 : 1.45
        };
      }
    }
    return null;
  }
  function isFarEastClub(team) {
    if (!team) return false;
    return isClub(team, ["admiral", "\u0430\u0434\u043C\u0438\u0440\u0430\u043B", "\u0432\u043B\u0430\u0434\u0438\u0432\u043E\u0441\u0442\u043E\u043A", "amur", "\u0430\u043C\u0443\u0440", "\u0445\u0430\u0431\u0430\u0440\u043E\u0432\u0441\u043A", "shanghai", "\u0448\u0430\u043D\u0445\u0430\u0439", "kunlun", "\u043A\u0443\u043D\u044C\u043B\u0443\u043D\u044C"]);
  }

  // src/game/dressingRoom.ts
  function roomMemory(s) {
    s.roomMemory ?? (s.roomMemory = { cool: {}, tags: {}, seq: 1 });
    return s.roomMemory;
  }
  var remember = (s, tag) => {
    roomMemory(s).tags[tag] = s.day;
  };
  function recalled(s, tag, days = 30) {
    const d = roomMemory(s).tags[tag];
    return d !== void 0 && s.day - d <= days ? d : null;
  }
  function recalledAll(s, prefix, days = 30) {
    const t = roomMemory(s).tags;
    return Object.keys(t).filter((k) => k.startsWith(prefix) && s.day - t[k] <= days);
  }
  var forget = (s, tag) => {
    delete roomMemory(s).tags[tag];
  };
  var lastName = (p) => (p?.name ?? "\u0438\u0433\u0440\u043E\u043A").split(" ").slice(-1)[0];
  var fx = (e = {}) => ({ morale: 0, board: 0, fans: 0, ...e });
  var opt = (id, text, effects, hint) => ({ id, text, effects, ...hint ? { hint } : {} });
  var pick2 = (xs) => xs[Math.floor(Math.random() * xs.length)];
  function applyEffects(state, e) {
    const T = state.teams[state.userTeamId];
    const P = state.players;
    const parts = [];
    const sign = (n) => n > 0 ? `+${n}` : String(n);
    const per = { ...e.players ?? {} };
    if (e.playerId && e.playerMorale) per[e.playerId] = (per[e.playerId] ?? 0) + e.playerMorale;
    for (const id of T.players) {
      const p2 = P[id];
      if (!p2) continue;
      const d = (e.morale ?? 0) + (per[id] ?? 0);
      if (d) p2.morale = clamp(p2.morale + d, 25, 99);
      if (e.rest) p2.fatigue = Math.max(0, (p2.fatigue ?? 0) - e.rest);
    }
    if (e.morale) parts.push(`\u043C\u043E\u0440\u0430\u043B\u044C ${sign(e.morale)}`);
    if (e.board && state.board) {
      state.board.confidence = clamp(state.board.confidence + e.board, 5, 100);
      parts.push(`\u0434\u043E\u0432\u0435\u0440\u0438\u0435 \u0440\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u0430 ${sign(e.board)}`);
    }
    if (e.fans) {
      state.fans = clamp((state.fans ?? 60) + e.fans, 0, 100);
      parts.push(`\u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 ${sign(e.fans)}`);
    }
    for (const id in per) if (per[id] && P[id]) parts.push(`${P[id].name} ${sign(per[id])}`);
    if (e.budget) {
      T.budget += e.budget;
      parts.push(`\u0431\u044E\u0434\u0436\u0435\u0442 ${e.budget > 0 ? "+" : ""}${formatMoney(e.budget)}`);
    }
    const p = e.playerId ? P[e.playerId] : void 0;
    if (p && p.teamId === T.id) {
      if (e.tradeFlag !== void 0) {
        if (e.tradeFlag) p.tradeFlag = e.tradeFlag;
        else delete p.tradeFlag;
        parts.push(e.tradeFlag === "block" ? `${lastName(p)} \u0432\u044B\u0441\u0442\u0430\u0432\u043B\u0435\u043D \u043D\u0430 \u043E\u0431\u043C\u0435\u043D` : e.tradeFlag === "keep" ? `${lastName(p)} \u2014 \xAB\u043D\u0435 \u043F\u0440\u043E\u0434\u0430\u0451\u0442\u0441\u044F\xBB` : `${lastName(p)} \u0441\u043D\u044F\u0442 \u0441 \u043E\u0431\u043C\u0435\u043D\u0430`);
      }
      if (e.role && !isGoalie(p)) {
        assignTeamRole(T, P, p.id, e.role);
        parts.push(`${lastName(p)} \u2014 ${e.role === "C" ? "\u043A\u0430\u043F\u0438\u0442\u0430\u043D" : "\u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442 \u043A\u0430\u043F\u0438\u0442\u0430\u043D\u0430"}`);
      }
      if (e.trainingXp) p.trainingXp = (p.trainingXp ?? 0) + e.trainingXp;
    }
    if (e.rest) parts.push("\u043D\u0430\u0433\u0440\u0443\u0437\u043A\u0438 \u0441\u043D\u0438\u0436\u0435\u043D\u044B");
    if (e.promise) {
      const pr = makePromise(state, e.promise);
      if (pr) parts.push(`\u043E\u0431\u0435\u0449\u0430\u043D\u0438\u0435: ${promiseLabel(state, pr)}`);
    }
    if (e.tag) remember(state, e.tag);
    return parts;
  }
  var RULES = {
    role: { games: 6, days: 28, ratio: 0.6 },
    pp: { games: 6, days: 28, ratio: 0.6 },
    starts: { games: 8, days: 35, ratio: 0.4 },
    dress: { games: 6, days: 28, ratio: 0.6 },
    rest: { games: 1, days: 10, ratio: 1 },
    scratch: { games: 1, days: 10, ratio: 1 },
    linemate: { games: 6, days: 28, ratio: 0.6 },
    extend: { games: 0, days: 30, ratio: 1 },
    callup: { games: 0, days: 14, ratio: 1 }
  };
  var contractScore = (p) => p.contract.years * 10 + (p.contract.next ? 100 + p.contract.next.years * 10 : 0);
  function makePromise(state, spec) {
    const p = state.players[spec.playerId];
    if (!p) return null;
    state.roomPromises ?? (state.roomPromises = []);
    state.roomPromises = state.roomPromises.filter((x) => !(x.playerId === spec.playerId && x.kind === spec.kind));
    const r = RULES[spec.kind];
    const pr = { ...spec, id: roomMemory(state).seq++, made: state.day, due: state.day + r.days, target: r.games, played: 0, hits: 0, ...spec.kind === "extend" ? { base: contractScore(p) } : {} };
    state.roomPromises.push(pr);
    return pr;
  }
  function promiseLabel(state, pr) {
    const p = state.players[pr.playerId], o = pr.otherId ? state.players[pr.otherId] : void 0;
    const n = lastName(p);
    switch (pr.kind) {
      case "role":
        return p && isGoalie(p) ? `${n} \u2014 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u0439 \u0432\u0440\u0430\u0442\u0430\u0440\u044C` : `${n} \u2014 \u0432 \u043F\u0435\u0440\u0432\u044B\u0445 \u0437\u0432\u0435\u043D\u044C\u044F\u0445`;
      case "pp":
        return `${n} \u2014 \u0432 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435`;
      case "starts":
        return `${n} \u2014 \u0431\u043E\u043B\u044C\u0448\u0435 \u043C\u0430\u0442\u0447\u0435\u0439 \u0432 \u0432\u043E\u0440\u043E\u0442\u0430\u0445`;
      case "dress":
        return `${n} \u2014 \u043C\u0435\u0441\u0442\u043E \u0432 \u0441\u043E\u0441\u0442\u0430\u0432\u0435`;
      case "rest":
        return `${n} \u2014 \u043C\u0430\u0442\u0447 \u043E\u0442\u0434\u044B\u0445\u0430`;
      case "scratch":
        return `${n} \u043F\u0440\u043E\u043F\u0443\u0441\u043A\u0430\u0435\u0442 \u043C\u0430\u0442\u0447 (\u043D\u0430\u043A\u0430\u0437\u0430\u043D\u0438\u0435)`;
      case "linemate":
        return `${n} \u0438 ${lastName(o)} \u2014 \u0432 \u043E\u0434\u043D\u043E\u043C \u0437\u0432\u0435\u043D\u0435`;
      case "extend":
        return `${n} \u2014 \u043F\u0440\u043E\u0434\u043B\u0435\u043D\u0438\u0435 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u0430`;
      case "callup":
        return `${n} \u2014 \u0432\u044B\u0437\u043E\u0432 \u0438\u0437 ${FL()}`;
    }
  }
  function honoured(pr, L, dressed, goalie, p) {
    const id = pr.playerId;
    const inF = (k) => k.some((i) => (L.F[i] ?? []).includes(id));
    const inD = (k) => k.some((i) => (L.D[i] ?? []).includes(id));
    switch (pr.kind) {
      case "role":
        return isGoalie(p) ? goalie === id : isDefense(p) ? inD([0, 1]) : inF([0, 1]);
      case "pp":
        return [...L.pp1 ?? [], ...L.pp2 ?? []].includes(id);
      case "starts":
        return goalie === id;
      case "dress":
        return dressed.has(id);
      case "rest":
      case "scratch":
        return !dressed.has(id);
      case "linemate": {
        const o = pr.otherId;
        return !!o && [...L.F, ...L.D].some((u) => u.includes(id) && u.includes(o));
      }
      default:
        return false;
    }
  }
  function trackPromises(state, g, res) {
    const U = state.userTeamId;
    if (g.home !== U && g.away !== U || !state.roomPromises?.length) return;
    const home = g.home === U;
    const dressed = new Set(home ? res.homeDressed : res.awayDressed);
    const goalie = home ? res.homeGoalie : res.awayGoalie;
    const L = state.teams[U].lineup;
    for (const pr of state.roomPromises) {
      const p = state.players[pr.playerId];
      if (!p || pr.target <= 0 || p.teamId !== U || p.injury && pr.kind !== "rest" && pr.kind !== "scratch") continue;
      pr.played++;
      if (honoured(pr, L, dressed, goalie, p)) pr.hits++;
    }
  }
  function stepPromises(state, say) {
    const U = state.userTeamId, T = state.teams[U], P = state.players;
    const list = state.roomPromises ?? [];
    const keep = [];
    const leaders = new Set([T.captainId, ...T.assistantIds ?? []].filter(Boolean));
    const top = T.players.map((id) => P[id]).filter((p) => p && !p.inVhl).sort((a, b) => b.overall - a.overall).slice(0, 6).map((p) => p.id);
    for (const pr of list) {
      const p = P[pr.playerId];
      if (!p || p.teamId !== U) continue;
      let verdict = null;
      if (pr.target > 0) {
        if (pr.played >= pr.target) verdict = pr.hits / pr.played >= RULES[pr.kind].ratio - 1e-9;
        else if (state.day > pr.due) verdict = pr.played > 0 ? pr.hits / pr.played >= RULES[pr.kind].ratio - 1e-9 : null;
        if (verdict === null && state.day > pr.due) continue;
      } else {
        const met = pr.kind === "extend" ? contractScore(p) > (pr.base ?? 0) : pr.kind === "callup" ? !p.inVhl : false;
        if (met) verdict = true;
        else if (state.day > pr.due) verdict = false;
      }
      if (verdict === null) {
        keep.push(pr);
        continue;
      }
      const what = promiseLabel(state, pr);
      if (pr.kind === "scratch") {
        if (verdict) {
          applyEffects(state, fx({ morale: 1, board: 1 }));
          say(`\u0414\u0438\u0441\u0446\u0438\u043F\u043B\u0438\u043D\u0430: ${p.name} \u043F\u0440\u043E\u043F\u0443\u0441\u0442\u0438\u043B \u043C\u0430\u0442\u0447, \u043A\u0430\u043A \u0438 \u0431\u044B\u043B\u043E \u0440\u0435\u0448\u0435\u043D\u043E. \u0420\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0430 \u0432\u043E\u0441\u043F\u0440\u0438\u043D\u044F\u043B\u0430 \u044D\u0442\u043E \u0432\u0441\u0435\u0440\u044C\u0451\u0437.`);
        } else {
          applyEffects(state, fx({ morale: -2, board: -2 }));
          say(`${p.name} \u0432\u044B\u0448\u0435\u043B \u043D\u0430 \u043B\u0451\u0434, \u0445\u043E\u0442\u044F \u0431\u044B\u043B \u043D\u0430\u043A\u0430\u0437\u0430\u043D. \u0412 \u043A\u043E\u043C\u0430\u043D\u0434\u0435 \u0433\u043E\u0432\u043E\u0440\u044F\u0442 \u043E \u0434\u0432\u043E\u0439\u043D\u044B\u0445 \u0441\u0442\u0430\u043D\u0434\u0430\u0440\u0442\u0430\u0445.`);
          remember(state, `double:${p.id}`);
        }
        continue;
      }
      if (verdict) {
        applyEffects(state, fx({ morale: 1, playerId: p.id, playerMorale: 8 }));
        forget(state, `broken:${p.id}`);
        remember(state, `kept:${p.id}`);
        say(`\u0421\u043B\u043E\u0432\u043E \u0441\u0434\u0435\u0440\u0436\u0430\u043D\u043E (${what}). ${p.name} \u0431\u043B\u0430\u0433\u043E\u0434\u0430\u0440\u0435\u043D, \u0432 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0435 \u044D\u0442\u043E \u0437\u0430\u043C\u0435\u0442\u0438\u043B\u0438.`);
      } else {
        const leader = leaders.has(p.id) || top.includes(p.id);
        applyEffects(state, fx({ morale: leader ? -2 : -1, playerId: p.id, playerMorale: -14 }));
        remember(state, `broken:${p.id}`);
        say(`\u041E\u0431\u0435\u0449\u0430\u043D\u0438\u0435 \u043D\u0435 \u0432\u044B\u043F\u043E\u043B\u043D\u0435\u043D\u043E (${what}). ${p.name} \u0440\u0430\u0437\u043E\u0447\u0430\u0440\u043E\u0432\u0430\u043D${leader ? ", \u0430 \u043E\u043D \u2014 \u043E\u0434\u0438\u043D \u0438\u0437 \u043B\u0438\u0434\u0435\u0440\u043E\u0432 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0438" : ""}.`);
      }
    }
    state.roomPromises = keep;
  }
  function context(s) {
    const T = s.teams[s.userTeamId], P = s.players, L = T.lineup;
    const all = T.players.map((id) => P[id]).filter(Boolean);
    const mine = all.filter((p) => !p.inVhl), vhl = all.filter((p) => p.inVhl);
    const healthy = mine.filter((p) => !p.injury);
    const dressed = new Set([...L.F.flat(), ...L.D.flat(), L.starterG, L.backupG].filter(Boolean));
    let last = null;
    for (let d = s.day - 1; d >= Math.max(0, s.day - 4) && !last; d--) {
      const g = (s.schedule[d] ?? []).find((x) => x.played && x.result && (x.home === T.id || x.away === T.id));
      if (g?.result) {
        const home = g.home === T.id, r = g.result;
        last = { won: home ? r.homeScore > r.awayScore : r.awayScore > r.homeScore, res: r, dressed: new Set(home ? r.homeDressed : r.awayDressed), opp: s.teams[home ? g.away : g.home] };
      }
    }
    const sk = mine.filter((p) => !isGoalie(p)).sort((a, b) => b.overall - a.overall);
    return {
      s,
      T,
      P,
      L,
      mine,
      vhl,
      healthy,
      dressed,
      last,
      skRank: new Map(sk.map((p, i) => [p.id, i])),
      fwdTop: new Set(L.F.slice(0, 2).flat().filter(Boolean)),
      dTop: new Set(L.D.slice(0, 2).flat().filter(Boolean)),
      pp: new Set([...L.pp1 ?? [], ...L.pp2 ?? []].filter(Boolean)),
      promised: new Set((s.roomPromises ?? []).map((x) => x.playerId))
    };
  }
  var fresh = (c, p) => {
    const d = roomMemory(c.s).cool[`p:${p.id}`];
    return d === void 0 || c.s.day - d > 15;
  };
  var free = (c, ps) => ps.filter((p) => fresh(c, p) && !c.promised.has(p.id));
  var topRole = (c, p) => isDefense(p) ? c.dTop.has(p.id) : c.fwdTop.has(p.id);
  var rank = (c, p) => c.skRank.get(p.id) ?? 99;
  var fine = (p) => clamp(Math.round(p.contract.salary * 0.02 / 1e5) * 1e5, 3e5, 3e6);
  var lostLast = (c) => !!c.last && !c.last.won;
  var cand = (c, f) => free(c, c.healthy).filter(f);
  var GENS = [
    /* ---- wishes ---- */
    {
      key: "wish-role",
      kind: "wish",
      weight: (c) => cand(c, (p) => !isGoalie(p) && rank(c, p) < (isDefense(p) ? 7 : 9) && !topRole(c, p)).length ? 3 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => !isGoalie(p2) && rank(c, p2) < (isDefense(p2) ? 7 : 9) && !topRole(c, p2)));
        const n = lastName(p);
        return {
          title: `${p.name} \u043F\u0440\u043E\u0441\u0438\u0442 \u0431\u043E\u043B\u044C\u0448\u0443\u044E \u0440\u043E\u043B\u044C`,
          text: pick2([
            `${p.name} \u0437\u0430\u0448\u0451\u043B \u043A \u0432\u0430\u043C \u0432 \u043A\u0430\u0431\u0438\u043D\u0435\u0442: \xAB\u042F \u0433\u043E\u0442\u043E\u0432 \u0438\u0433\u0440\u0430\u0442\u044C \u0431\u043E\u043B\u044C\u0448\u0435. \u0414\u0430\u0439\u0442\u0435 \u043C\u043D\u0435 \u0448\u0430\u043D\u0441 \u0432 \u043F\u0435\u0440\u0432\u044B\u0445 ${isDefense(p) ? "\u043F\u0430\u0440\u0430\u0445" : "\u0437\u0432\u0435\u043D\u044C\u044F\u0445"} \u2014 \u044F \u043D\u0435 \u043F\u043E\u0434\u0432\u0435\u0434\u0443\xBB.`,
            `${n} \u043F\u043E\u0441\u043B\u0435 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0438 \u0437\u0430\u0434\u0435\u0440\u0436\u0430\u043B\u0441\u044F \u0443 \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u043E\u0439: \xAB\u041C\u043D\u0435 \u0442\u0435\u0441\u043D\u043E \u0432 \u043D\u044B\u043D\u0435\u0448\u043D\u0435\u0439 \u0440\u043E\u043B\u0438. \u042F \u0445\u043E\u0447\u0443 \u0438\u0433\u0440\u0430\u0442\u044C \u0432 \u0442\u043E\u043F-${isDefense(p) ? "4" : "6"}\xBB.`,
            `\u0410\u0433\u0435\u043D\u0442 ${p.name} \u043F\u0435\u0440\u0435\u0434\u0430\u043B: \u0438\u0433\u0440\u043E\u043A \u0441\u0447\u0438\u0442\u0430\u0435\u0442, \u0447\u0442\u043E \u0437\u0430\u0441\u043B\u0443\u0436\u0438\u0432\u0430\u0435\u0442 \u043C\u0435\u0441\u0442\u0430 \u0432 \u043F\u0435\u0440\u0432\u044B\u0445 ${isDefense(p) ? "\u043F\u0430\u0440\u0430\u0445" : "\u0437\u0432\u0435\u043D\u044C\u044F\u0445"}, \u0438 \u0436\u0434\u0451\u0442 \u0440\u0430\u0437\u0433\u043E\u0432\u043E\u0440\u0430.`
          ]),
          playerIds: [p.id],
          options: [
            opt("promise", `\u041E\u0431\u0435\u0449\u0430\u044E: \u0432 \u0431\u043B\u0438\u0436\u0430\u0439\u0448\u0438\u0445 \u043C\u0430\u0442\u0447\u0430\u0445 \u0441\u044B\u0433\u0440\u0430\u0435\u0448\u044C \u0432 ${isDefense(p) ? "\u043F\u0435\u0440\u0432\u044B\u0445 \u043F\u0430\u0440\u0430\u0445" : "\u043F\u0435\u0440\u0432\u044B\u0445 \u0437\u0432\u0435\u043D\u044C\u044F\u0445"}.`, fx({ playerId: p.id, playerMorale: 6, promise: { kind: "role", playerId: p.id } }), "\u041D\u0443\u0436\u043D\u043E \u0441\u0442\u0430\u0432\u0438\u0442\u044C \u0435\u0433\u043E \u0432 \u043F\u0435\u0440\u0432\u044B\u0435 \u0437\u0432\u0435\u043D\u044C\u044F ~4 \u0438\u0437 6 \u043C\u0430\u0442\u0447\u0435\u0439. \u041D\u0435 \u0441\u0434\u0435\u0440\u0436\u0438\u0442\u0435 \u0441\u043B\u043E\u0432\u043E \u2014 \u0431\u0443\u0434\u0435\u0442 \u043A\u043E\u043D\u0444\u043B\u0438\u043A\u0442."),
            opt("earn", "\u041C\u0435\u0441\u0442\u043E \u0432 \u0441\u043E\u0441\u0442\u0430\u0432\u0435 \u043D\u0430\u0434\u043E \u0437\u0430\u0440\u0430\u0431\u043E\u0442\u0430\u0442\u044C \u043D\u0430 \u043B\u044C\u0434\u0443. \u0420\u0430\u0431\u043E\u0442\u0430\u0439 \u2014 \u0438 \u0432\u0441\u0451 \u0431\u0443\u0434\u0435\u0442.", fx({ playerId: p.id, playerMorale: -5, morale: 1 })),
            opt("vague", "\u041C\u044B \u0441 \u0442\u0440\u0435\u043D\u0435\u0440\u0430\u043C\u0438 \u044D\u0442\u043E \u043E\u0431\u0441\u0443\u0434\u0438\u043C. \u0411\u0443\u0434\u044C \u0433\u043E\u0442\u043E\u0432.", fx({ playerId: p.id, playerMorale: 2, tag: `vague:${p.id}` }), "\u0415\u0441\u043B\u0438 \u043E\u043D \u043F\u0440\u0438\u0434\u0451\u0442 \u0441\u043D\u043E\u0432\u0430 \u2014 \u043F\u0443\u0441\u0442\u044B\u0435 \u0441\u043B\u043E\u0432\u0430 \u043D\u0435 \u0441\u0440\u0430\u0431\u043E\u0442\u0430\u044E\u0442.")
          ],
          fallback: "earn"
        };
      }
    },
    {
      key: "wish-pp",
      kind: "wish",
      weight: (c) => cand(c, (p) => !isGoalie(p) && rank(c, p) < 10 && !c.pp.has(p.id) && (p.skills.shooting ?? 0) + (p.skills.passing ?? 0) > 140).length ? 2 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => !isGoalie(p2) && rank(c, p2) < 10 && !c.pp.has(p2.id) && (p2.skills.shooting ?? 0) + (p2.skills.passing ?? 0) > 140));
        return {
          title: `${p.name} \u0445\u043E\u0447\u0435\u0442 \u0438\u0433\u0440\u0430\u0442\u044C \u0432 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435`,
          text: pick2([
            `${p.name}: \xAB\u0423 \u043C\u0435\u043D\u044F \u0431\u0440\u043E\u0441\u043E\u043A \u0438 \u043F\u0430\u0441 \u0434\u043B\u044F \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0430. \u041F\u043E\u0447\u0435\u043C\u0443 \u044F \u0441\u0438\u0436\u0443 \u043D\u0430 \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0435, \u043A\u043E\u0433\u0434\u0430 \u043C\u044B \u0438\u0433\u0440\u0430\u0435\u043C 5 \u043D\u0430 4?\xBB`,
            `${lastName(p)} \u0441\u043F\u0440\u043E\u0441\u0438\u043B \u043D\u0430\u043F\u0440\u044F\u043C\u0443\u044E, \u0447\u0442\u043E \u0435\u043C\u0443 \u043D\u0443\u0436\u043D\u043E \u0441\u0434\u0435\u043B\u0430\u0442\u044C, \u0447\u0442\u043E\u0431\u044B \u043F\u043E\u043F\u0430\u0441\u0442\u044C \u0432 \u0431\u0440\u0438\u0433\u0430\u0434\u0443 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0430.`
          ]),
          playerIds: [p.id],
          options: [
            opt("promise", "\u0414\u043E\u0433\u043E\u0432\u043E\u0440\u0438\u043B\u0438\u0441\u044C: \u0442\u044B \u0432 \u0431\u0440\u0438\u0433\u0430\u0434\u0435 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0430.", fx({ playerId: p.id, playerMorale: 5, promise: { kind: "pp", playerId: p.id } }), "\u041F\u043E\u0441\u0442\u0430\u0432\u044C\u0442\u0435 \u0435\u0433\u043E \u0432 \u041F\u041F1 \u0438\u043B\u0438 \u041F\u041F2 \u0445\u043E\u0442\u044F \u0431\u044B \u043D\u0430 4 \u0438\u0437 6 \u043C\u0430\u0442\u0447\u0435\u0439."),
            opt("even", "\u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u043F\u043E\u043A\u0430\u0436\u0438 \u0441\u0435\u0431\u044F \u0432 \u0440\u0430\u0432\u043D\u044B\u0445 \u0441\u043E\u0441\u0442\u0430\u0432\u0430\u0445.", fx({ playerId: p.id, playerMorale: -3 })),
            opt("staff", "\u0420\u0435\u0448\u0435\u043D\u0438\u0435 \u0437\u0430 \u0442\u0440\u0435\u043D\u0435\u0440\u043E\u043C \u043F\u043E \u0441\u043F\u0435\u0446\u0431\u0440\u0438\u0433\u0430\u0434\u0430\u043C \u2014 \u043F\u043E\u0433\u043E\u0432\u043E\u0440\u0438 \u0441 \u043D\u0438\u043C.", fx({ playerId: p.id, playerMorale: -1, morale: 1 }))
          ],
          fallback: "even"
        };
      }
    },
    {
      key: "wish-starts",
      kind: "wish",
      weight: (c) => {
        const b = c.L.backupG ? c.P[c.L.backupG] : null, st = c.L.starterG ? c.P[c.L.starterG] : null;
        return b && st && !b.injury && fresh(c, b) && !c.promised.has(b.id) && b.overall >= st.overall - 4 ? 2.5 : 0;
      },
      build: (c) => {
        const b = c.P[c.L.backupG], st = c.P[c.L.starterG];
        return {
          title: `${b.name} \u0445\u043E\u0447\u0435\u0442 \u0431\u043E\u043B\u044C\u0448\u0435 \u0438\u0433\u0440\u0430\u0442\u044C`,
          text: pick2([
            `\u0412\u0440\u0430\u0442\u0430\u0440\u044C ${b.name}: \xAB\u042F \u0432 \u0445\u043E\u0440\u043E\u0448\u0435\u0439 \u0444\u043E\u0440\u043C\u0435 \u0438 \u0433\u043E\u0442\u043E\u0432 \u0434\u043E\u043A\u0430\u0437\u0430\u0442\u044C, \u0447\u0442\u043E \u043C\u043E\u0433\u0443 \u0431\u044B\u0442\u044C \u043F\u0435\u0440\u0432\u044B\u043C \u043D\u043E\u043C\u0435\u0440\u043E\u043C. \u041C\u043D\u0435 \u043D\u0443\u0436\u043D\u044B \u043C\u0430\u0442\u0447\u0438\xBB.`,
            `${lastName(b)} \u043D\u0435\u0434\u043E\u0432\u043E\u043B\u0435\u043D \u0440\u043E\u043B\u044C\u044E \u0441\u043C\u0435\u043D\u0449\u0438\u043A\u0430 ${lastName(st)} \u0438 \u043F\u0440\u043E\u0441\u0438\u0442 \u0440\u0435\u0433\u0443\u043B\u044F\u0440\u043D\u0443\u044E \u0438\u0433\u0440\u043E\u0432\u0443\u044E \u043F\u0440\u0430\u043A\u0442\u0438\u043A\u0443.`
          ]),
          playerIds: [b.id, st.id],
          options: [
            opt("promise", "\u041F\u043E\u043B\u0443\u0447\u0438\u0448\u044C \u0431\u043E\u043B\u044C\u0448\u0435 \u043C\u0430\u0442\u0447\u0435\u0439 \u2014 \u0431\u0443\u0434\u0435\u043C \u0440\u043E\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C.", fx({ playerId: b.id, playerMorale: 6, players: { [st.id]: -3 }, promise: { kind: "starts", playerId: b.id } }), `\u0412\u044B\u043F\u0443\u0441\u043A\u0430\u0439\u0442\u0435 ${lastName(b)} \u043E\u0441\u043D\u043E\u0432\u043D\u044B\u043C \u0445\u043E\u0442\u044F \u0431\u044B \u0432 4 \u0438\u0437 8 \u043C\u0430\u0442\u0447\u0435\u0439.`),
            opt("two", `\u041F\u0435\u0440\u0432\u044B\u0439 \u043D\u043E\u043C\u0435\u0440 \u2014 ${lastName(st)}. \u0422\u0432\u043E\u0451 \u0432\u0440\u0435\u043C\u044F \u043F\u0440\u0438\u0434\u0451\u0442.`, fx({ playerId: b.id, playerMorale: -6, players: { [st.id]: 3 } })),
            opt("compete", "\u041A\u043E\u043D\u043A\u0443\u0440\u0435\u043D\u0446\u0438\u044F \u043E\u0442\u043A\u0440\u044B\u0442\u0430: \u0441\u044B\u0433\u0440\u0430\u0435\u0442 \u0442\u043E\u0442, \u043A\u0442\u043E \u043B\u0443\u0447\u0448\u0435 \u0433\u043E\u0442\u043E\u0432.", fx({ playerId: b.id, playerMorale: 1, players: { [st.id]: -1 }, board: 1 }))
          ],
          fallback: "two"
        };
      }
    },
    {
      key: "wish-callup",
      kind: "wish",
      weight: (c) => {
        const need = (pos, n) => c.mine.filter(pos).sort((a, b) => b.overall - a.overall)[n - 1]?.overall ?? 0;
        return free(c, c.vhl).some((p) => !p.injury && !isGoalie(p) && p.overall >= (isDefense(p) ? need(isDefense, 6) : need(isForward, 12)) - 1) ? 2 : 0;
      },
      build: (c) => {
        const need = (pos, n) => c.mine.filter(pos).sort((a, b) => b.overall - a.overall)[n - 1]?.overall ?? 0;
        const p = pick2(free(c, c.vhl).filter((p2) => !p2.injury && !isGoalie(p2) && p2.overall >= (isDefense(p2) ? need(isDefense, 6) : need(isForward, 12)) - 1));
        return {
          title: `${p.name} \u043F\u0440\u043E\u0441\u0438\u0442\u0441\u044F \u0432 \u043E\u0441\u043D\u043E\u0432\u0443`,
          text: pick2([
            `${p.name} \u043D\u0430\u0431\u0438\u0440\u0430\u0435\u0442 \u043E\u0447\u043A\u0438 \u0432 ${FL()} \u0438 \u0437\u0432\u043E\u043D\u0438\u0442 \u0441\u0430\u043C: \xAB\u042F \u0433\u043E\u0442\u043E\u0432 \u043A ${LG()}. \u0421\u043A\u043E\u043B\u044C\u043A\u043E \u0435\u0449\u0451 \u0436\u0434\u0430\u0442\u044C?\xBB`,
            `\u0422\u0440\u0435\u043D\u0435\u0440 \u0444\u0430\u0440\u043C-\u043A\u043B\u0443\u0431\u0430 \u0441\u0447\u0438\u0442\u0430\u0435\u0442, \u0447\u0442\u043E ${lastName(p)} \u043F\u0435\u0440\u0435\u0440\u043E\u0441 ${FL()}. \u0418\u0433\u0440\u043E\u043A \u0436\u0434\u0451\u0442 \u0432\u044B\u0437\u043E\u0432\u0430.`
          ]),
          playerIds: [p.id],
          options: [
            opt("promise", "\u0412\u044B\u0437\u043E\u0432\u0435\u043C \u0432 \u0431\u043B\u0438\u0436\u0430\u0439\u0448\u0438\u0435 \u0434\u0432\u0435 \u043D\u0435\u0434\u0435\u043B\u0438.", fx({ playerId: p.id, playerMorale: 7, promise: { kind: "callup", playerId: p.id } }), `\u0412\u0435\u0440\u043D\u0438\u0442\u0435 \u0438\u0433\u0440\u043E\u043A\u0430 \u0438\u0437 ${FL()} \u0432 \u0442\u0435\u0447\u0435\u043D\u0438\u0435 14 \u0434\u043D\u0435\u0439 (\u0421\u043E\u0441\u0442\u0430\u0432 \u2192 \u0432\u044B\u0437\u0432\u0430\u0442\u044C).`),
            opt("month", `\u0415\u0449\u0451 \u043C\u0435\u0441\u044F\u0446 \u0432 ${FL()} \u2014 \u0442\u0430\u043C \u0442\u044B \u0438\u0433\u0440\u0430\u0435\u0448\u044C \u043F\u043E 20 \u043C\u0438\u043D\u0443\u0442.`, fx({ playerId: p.id, playerMorale: -2 })),
            opt("no", "\u041F\u043E\u043A\u0430 \u043C\u0435\u0441\u0442 \u043D\u0435\u0442.", fx({ playerId: p.id, playerMorale: -6 }))
          ],
          fallback: "no"
        };
      }
    },
    {
      key: "wish-dress",
      kind: "wish",
      weight: (c) => cand(c, (p) => !isGoalie(p) && p.age <= 23 && !c.dressed.has(p.id)).length ? 1.5 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => !isGoalie(p2) && p2.age <= 23 && !c.dressed.has(p2.id)));
        return {
          title: `${p.name} \u0443\u0441\u0442\u0430\u043B \u0441\u0438\u0434\u0435\u0442\u044C \u043D\u0430 \u0442\u0440\u0438\u0431\u0443\u043D\u0435`,
          text: `\u041C\u043E\u043B\u043E\u0434\u043E\u0439 ${p.name} (${p.age} \u043B\u0435\u0442) \u043D\u0435 \u043F\u043E\u043F\u0430\u0434\u0430\u0435\u0442 \u0432 \u0437\u0430\u044F\u0432\u043A\u0443: \xAB\u041C\u043D\u0435 \u043D\u0443\u0436\u043D\u0430 \u0438\u0433\u0440\u043E\u0432\u0430\u044F \u043F\u0440\u0430\u043A\u0442\u0438\u043A\u0430 \u2014 \u0445\u043E\u0442\u044C \u0432 \u0447\u0435\u0442\u0432\u0451\u0440\u0442\u043E\u043C \u0437\u0432\u0435\u043D\u0435\xBB.`,
          playerIds: [p.id],
          options: [
            opt("promise", "\u0411\u0443\u0434\u0435\u0448\u044C \u0438\u0433\u0440\u0430\u0442\u044C: \u043C\u0435\u0441\u0442\u043E \u0432 \u0441\u043E\u0441\u0442\u0430\u0432\u0435 \u0442\u0432\u043E\u0451.", fx({ playerId: p.id, playerMorale: 6, promise: { kind: "dress", playerId: p.id } }), "\u0412\u043A\u043B\u044E\u0447\u0430\u0439\u0442\u0435 \u0435\u0433\u043E \u0432 \u0441\u043E\u0441\u0442\u0430\u0432 4 \u0438\u0437 6 \u0431\u043B\u0438\u0436\u0430\u0439\u0448\u0438\u0445 \u043C\u0430\u0442\u0447\u0435\u0439."),
            opt("wait", "\u0422\u0435\u0440\u043F\u0435\u043D\u0438\u0435. \u0422\u0440\u0435\u043D\u0438\u0440\u0443\u0439\u0441\u044F \u2014 \u0448\u0430\u043D\u0441 \u0431\u0443\u0434\u0435\u0442.", fx({ playerId: p.id, playerMorale: -4 })),
            opt("mentor", "\u041F\u043E\u043A\u0430 \u0443\u0447\u0438\u0441\u044C \u0443 \u0441\u0442\u0430\u0440\u0448\u0438\u0445: \u043F\u0440\u0438\u043A\u0440\u0435\u043F\u043B\u044E \u043A \u0442\u0435\u0431\u0435 \u043E\u043F\u044B\u0442\u043D\u043E\u0433\u043E \u043D\u0430\u0441\u0442\u0430\u0432\u043D\u0438\u043A\u0430.", fx({ playerId: p.id, playerMorale: 1, trainingXp: 8 }))
          ],
          fallback: "wait"
        };
      }
    },
    {
      key: "wish-rest",
      kind: "wish",
      weight: (c) => cand(c, (p) => p.age >= 32 && !isGoalie(p) && c.dressed.has(p.id) || isGoalie(p) && (p.fatigue ?? 0) > 55).length ? 1.5 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => p2.age >= 32 && !isGoalie(p2) && c.dressed.has(p2.id) || isGoalie(p2) && (p2.fatigue ?? 0) > 55));
        return {
          title: `${p.name} \u043F\u0440\u043E\u0441\u0438\u0442 \u043E\u0442\u0434\u044B\u0445`,
          text: isGoalie(p) ? `${p.name}: \xAB\u0427\u0443\u0432\u0441\u0442\u0432\u0443\u044E \u0443\u0441\u0442\u0430\u043B\u043E\u0441\u0442\u044C \u2014 \u043D\u043E\u0433\u0438 \u043D\u0435 \u0442\u0435. \u0414\u0430\u0439\u0442\u0435 \u043C\u043D\u0435 \u043E\u0434\u0438\u043D \u043C\u0430\u0442\u0447 \u043F\u0435\u0440\u0435\u0434\u043E\u0445\u043D\u0443\u0442\u044C\xBB.` : `\u0412\u0435\u0442\u0435\u0440\u0430\u043D ${p.name} (${p.age}) \u043F\u043E\u0441\u043B\u0435 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0438: \xAB\u0421\u043F\u0438\u043D\u0430 \u043D\u043E\u0435\u0442. \u041E\u0434\u0438\u043D \u043C\u0430\u0442\u0447 \u043E\u0442\u0434\u044B\u0445\u0430 \u2014 \u0438 \u044F \u0441\u043D\u043E\u0432\u0430 \u0432 \u0441\u0442\u0440\u043E\u044E\xBB.`,
          playerIds: [p.id],
          options: [
            opt("promise", "\u041E\u0442\u0434\u043E\u0445\u043D\u0451\u0448\u044C \u0432 \u0431\u043B\u0438\u0436\u0430\u0439\u0448\u0435\u043C \u043C\u0430\u0442\u0447\u0435.", fx({ playerId: p.id, playerMorale: 4, promise: { kind: "rest", playerId: p.id } }), "\u041D\u0435 \u0432\u043A\u043B\u044E\u0447\u0430\u0439\u0442\u0435 \u0435\u0433\u043E \u0432 \u0441\u043E\u0441\u0442\u0430\u0432 \u043D\u0430 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u043C\u0430\u0442\u0447."),
            opt("need", "\u0422\u044B \u043D\u0443\u0436\u0435\u043D \u043A\u043E\u043C\u0430\u043D\u0434\u0435 \u0441\u0435\u0439\u0447\u0430\u0441. \u041F\u043E\u0442\u0435\u0440\u043F\u0438.", fx({ playerId: p.id, playerMorale: -4, board: 1 })),
            opt("minutes", "\u0421\u044B\u0433\u0440\u0430\u0435\u0448\u044C, \u043D\u043E \u043C\u0435\u043D\u044C\u0448\u0435 \u2014 \u0432\u0440\u0430\u0447\u0438 \u0437\u0430\u0439\u043C\u0443\u0442\u0441\u044F \u0441\u043F\u0438\u043D\u043E\u0439.", fx({ playerId: p.id, playerMorale: 1, budget: -3e5 }))
          ],
          fallback: "need"
        };
      }
    },
    {
      key: "wish-linemate",
      kind: "wish",
      weight: (c) => linematePair(c) ? 1.5 : 0,
      build: (c) => {
        const pr = linematePair(c);
        if (!pr) return null;
        const [a, b] = pr;
        const same = a.country === b.country;
        return {
          title: `${a.name} \u0445\u043E\u0447\u0435\u0442 \u0438\u0433\u0440\u0430\u0442\u044C \u0441 ${lastName(b)}`,
          text: same && isLegionnaire(a) ? `${a.name} \u0438 ${b.name} \u2014 \u0437\u0435\u043C\u043B\u044F\u043A\u0438, \u0432\u043D\u0435 \u043B\u044C\u0434\u0430 \u043D\u0435 \u0440\u0430\u0441\u0441\u0442\u0430\u044E\u0442\u0441\u044F. ${lastName(a)} \u0443\u0432\u0435\u0440\u0435\u043D, \u0447\u0442\u043E \u0432 \u043E\u0434\u043D\u043E\u043C \u0437\u0432\u0435\u043D\u0435 \u043E\u043D\u0438 \u0437\u0430\u0438\u0433\u0440\u0430\u044E\u0442.` : `${a.name}: \xAB\u0421 ${lastName(b)} \u043C\u044B \u043F\u043E\u043D\u0438\u043C\u0430\u0435\u043C \u0434\u0440\u0443\u0433 \u0434\u0440\u0443\u0433\u0430 \u0431\u0435\u0437 \u0441\u043B\u043E\u0432. \u041F\u043E\u0441\u0442\u0430\u0432\u044C\u0442\u0435 \u043D\u0430\u0441 \u0432\u043C\u0435\u0441\u0442\u0435\xBB.`,
          playerIds: [a.id, b.id],
          options: [
            opt("promise", "\u041F\u043E\u043F\u0440\u043E\u0431\u0443\u0435\u043C \u0432\u0430\u0441 \u0432 \u043E\u0434\u043D\u043E\u043C \u0437\u0432\u0435\u043D\u0435.", fx({ playerId: a.id, playerMorale: 5, players: { [b.id]: 3 }, promise: { kind: "linemate", playerId: a.id, otherId: b.id } }), "\u041F\u043E\u0441\u0442\u0430\u0432\u044C\u0442\u0435 \u0438\u0445 \u0432 \u043E\u0434\u043D\u043E \u0437\u0432\u0435\u043D\u043E \u0445\u043E\u0442\u044F \u0431\u044B \u0432 4 \u0438\u0437 6 \u043C\u0430\u0442\u0447\u0435\u0439."),
            opt("no", "\u0417\u0432\u0435\u043D\u044C\u044F \u0441\u043E\u0431\u0438\u0440\u0430\u0435\u0442 \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u0448\u0442\u0430\u0431.", fx({ playerId: a.id, playerMorale: -3 })),
            opt("practice", "\u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u043F\u043E\u043A\u0430\u0436\u0438\u0442\u0435 \u044D\u0442\u043E \u043D\u0430 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0430\u0445.", fx({ playerId: a.id, playerMorale: 0, players: { [b.id]: 1 } }))
          ],
          fallback: "no"
        };
      }
    },
    {
      key: "wish-captain",
      kind: "wish",
      weight: (c) => captainCandidate(c) ? 1 : 0,
      build: (c) => {
        const p = captainCandidate(c);
        if (!p) return null;
        const cap = c.T.captainId ? c.P[c.T.captainId] : void 0;
        return {
          title: `${p.name} \u0445\u043E\u0447\u0435\u0442 \u043D\u0430\u0448\u0438\u0432\u043A\u0443`,
          text: `${p.name} (${p.age}, \u0432 \u043A\u043B\u0443\u0431\u0435 \u043E\u0434\u0438\u043D \u0438\u0437 \u043B\u0438\u0434\u0435\u0440\u043E\u0432) \u043D\u0430\u043C\u0435\u043A\u043D\u0443\u043B, \u0447\u0442\u043E \u0433\u043E\u0442\u043E\u0432 \u0432\u0437\u044F\u0442\u044C \u043D\u0430 \u0441\u0435\u0431\u044F \u0431\u043E\u043B\u044C\u0448\u0435 \u043E\u0442\u0432\u0435\u0442\u0441\u0442\u0432\u0435\u043D\u043D\u043E\u0441\u0442\u0438 \u2014 \u0438 \u0445\u043E\u0442\u0435\u043B \u0431\u044B \u0431\u0443\u043A\u0432\u0443 \u043D\u0430 \u0441\u0432\u0438\u0442\u0435\u0440\u0435.`,
          playerIds: [p.id, ...cap ? [cap.id] : []],
          options: [
            opt("captain", `\u0411\u0443\u0434\u0435\u0448\u044C \u043A\u0430\u043F\u0438\u0442\u0430\u043D\u043E\u043C.${cap ? ` ${lastName(cap)} \u0441\u0442\u0430\u043D\u0435\u0442 \u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442\u043E\u043C.` : ""}`, fx({ playerId: p.id, playerMorale: 8, role: "C", players: cap ? { [cap.id]: -8 } : void 0, morale: cap ? -1 : 1 })),
            opt("assistant", "\u0411\u0443\u0434\u0435\u0448\u044C \u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442\u043E\u043C \u043A\u0430\u043F\u0438\u0442\u0430\u043D\u0430.", fx({ playerId: p.id, playerMorale: 4, role: "A" })),
            opt("no", "\u041B\u0438\u0434\u0435\u0440\u043E\u043C \u043C\u043E\u0436\u043D\u043E \u0431\u044B\u0442\u044C \u0438 \u0431\u0435\u0437 \u0431\u0443\u043A\u0432\u044B.", fx({ playerId: p.id, playerMorale: -5 }))
          ],
          fallback: "no"
        };
      }
    },
    {
      key: "wish-extend",
      kind: "wish",
      weight: (c) => c.s.phase === "season" && cand(c, (p) => p.contract.years <= 1 && !p.contract.next && p.overall >= 70).length ? 2 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => p2.contract.years <= 1 && !p2.contract.next && p2.overall >= 70));
        return {
          title: `${p.name}: \xAB\u0427\u0442\u043E \u0441 \u043C\u043E\u0438\u043C \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u043E\u043C?\xBB`,
          text: pick2([
            `\u0423 ${p.name} \u0438\u0441\u0442\u0435\u043A\u0430\u0435\u0442 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442. \u041E\u043D \u0445\u043E\u0447\u0435\u0442 \u043E\u0441\u0442\u0430\u0442\u044C\u0441\u044F, \u043D\u043E \u0436\u0434\u0451\u0442 \u043E\u043F\u0440\u0435\u0434\u0435\u043B\u0451\u043D\u043D\u043E\u0441\u0442\u0438: \xAB\u041C\u043D\u0435 \u0432\u0430\u0436\u043D\u043E \u043F\u043E\u043D\u0438\u043C\u0430\u0442\u044C, \u0447\u0442\u043E \u043A\u043B\u0443\u0431 \u043D\u0430 \u043C\u0435\u043D\u044F \u0440\u0430\u0441\u0441\u0447\u0438\u0442\u044B\u0432\u0430\u0435\u0442\xBB.`,
            `\u0410\u0433\u0435\u043D\u0442 ${p.name} \u0441\u043F\u0440\u0430\u0448\u0438\u0432\u0430\u0435\u0442, \u043F\u043B\u0430\u043D\u0438\u0440\u0443\u0435\u0442 \u043B\u0438 \u043A\u043B\u0443\u0431 \u043F\u0440\u043E\u0434\u043B\u0435\u0432\u0430\u0442\u044C \u0441\u043E\u0433\u043B\u0430\u0448\u0435\u043D\u0438\u0435 \u2014 \u0443 \u0438\u0433\u0440\u043E\u043A\u0430 \u0435\u0441\u0442\u044C \u0438\u043D\u0442\u0435\u0440\u0435\u0441 \u0434\u0440\u0443\u0433\u0438\u0445 \u043A\u043E\u043C\u0430\u043D\u0434.`
          ]),
          playerIds: [p.id],
          options: [
            opt("promise", "\u041F\u0440\u043E\u0434\u043B\u0438\u043C \u2014 \u043D\u0430\u0447\u043D\u0451\u043C \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B \u0432 \u0431\u043B\u0438\u0436\u0430\u0439\u0448\u0438\u0439 \u043C\u0435\u0441\u044F\u0446.", fx({ playerId: p.id, playerMorale: 6, promise: { kind: "extend", playerId: p.id } }), "\u041F\u043E\u0434\u043F\u0438\u0448\u0438\u0442\u0435 \u043F\u0440\u043E\u0434\u043B\u0435\u043D\u0438\u0435 \u0432 \u0442\u0435\u0447\u0435\u043D\u0438\u0435 30 \u0434\u043D\u0435\u0439 (\u041A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u044B)."),
            opt("later", "\u0412\u0435\u0440\u043D\u0451\u043C\u0441\u044F \u043A \u044D\u0442\u043E\u043C\u0443 \u043F\u043E\u0441\u043B\u0435 \u0441\u0435\u0437\u043E\u043D\u0430.", fx({ playerId: p.id, playerMorale: -4 })),
            opt("no", "\u041C\u044B \u043D\u0435 \u043F\u043B\u0430\u043D\u0438\u0440\u0443\u0435\u043C \u043F\u0440\u043E\u0434\u043B\u0435\u0432\u0430\u0442\u044C \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442.", fx({ playerId: p.id, playerMorale: -12, morale: -1, board: 1, tradeFlag: "block" }), "\u0418\u0433\u0440\u043E\u043A \u0431\u0443\u0434\u0435\u0442 \u0432\u044B\u0441\u0442\u0430\u0432\u043B\u0435\u043D \u043D\u0430 \u043E\u0431\u043C\u0435\u043D.")
          ],
          fallback: "later"
        };
      }
    },
    /* ---- agents ---- */
    {
      key: "agent-raise",
      kind: "agent",
      weight: (c) => cand(c, underpaid).length ? 2 : 0,
      build: (c) => {
        const p = pick2(cand(c, underpaid));
        const pts = points(p);
        return {
          title: `\u0410\u0433\u0435\u043D\u0442 ${p.name} \u0442\u0440\u0435\u0431\u0443\u0435\u0442 \u043F\u043E\u0432\u044B\u0448\u0435\u043D\u0438\u044F`,
          text: `${p.name}: ${pts} \u043E\u0447\u043A\u043E\u0432 \u0432 ${p.stats.gp} \u043C\u0430\u0442\u0447\u0430\u0445 \u043F\u0440\u0438 \u0437\u0430\u0440\u043F\u043B\u0430\u0442\u0435 ${formatMoney(p.contract.salary)}. \u0410\u0433\u0435\u043D\u0442 \u0441\u0447\u0438\u0442\u0430\u0435\u0442, \u0447\u0442\u043E \u043A\u043B\u0438\u0435\u043D\u0442 \u043D\u0435\u0434\u043E\u043E\u0446\u0435\u043D\u0451\u043D, \u0438 \u0443\u0433\u0440\u043E\u0436\u0430\u0435\u0442 \xAB\u0440\u0430\u0441\u0441\u043C\u043E\u0442\u0440\u0435\u0442\u044C \u0432\u0430\u0440\u0438\u0430\u043D\u0442\u044B\xBB.`,
          playerIds: [p.id],
          options: [
            opt("promise", "\u0413\u043E\u0442\u043E\u0432\u044B \u043E\u0431\u0441\u0443\u0434\u0438\u0442\u044C \u043D\u043E\u0432\u044B\u0439 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u0432 \u0442\u0435\u0447\u0435\u043D\u0438\u0435 \u043C\u0435\u0441\u044F\u0446\u0430.", fx({ playerId: p.id, playerMorale: 5, promise: { kind: "extend", playerId: p.id } }), "\u041F\u043E\u0434\u043F\u0438\u0448\u0438\u0442\u0435 \u043F\u0440\u043E\u0434\u043B\u0435\u043D\u0438\u0435 \u0432 \u0442\u0435\u0447\u0435\u043D\u0438\u0435 30 \u0434\u043D\u0435\u0439."),
            opt("contract", "\u041A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u0435\u0441\u0442\u044C \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442. \u041F\u0443\u0441\u0442\u044C \u0438\u0433\u0440\u0430\u0435\u0442.", fx({ playerId: p.id, playerMorale: -9, board: 2 })),
            opt("block", "\u0415\u0441\u043B\u0438 \u043E\u043D \u043D\u0435\u0434\u043E\u0432\u043E\u043B\u0435\u043D \u2014 \u0432\u044B\u0441\u0442\u0430\u0432\u0438\u043C \u043D\u0430 \u043E\u0431\u043C\u0435\u043D.", fx({ playerId: p.id, playerMorale: -14, morale: -1, tradeFlag: "block" }))
          ],
          fallback: "contract"
        };
      }
    },
    /* ---- conflicts ---- */
    {
      key: "conflict-critic",
      kind: "conflict",
      weight: (c) => cand(c, (p) => !isGoalie(p) && rank(c, p) < 5 && p.morale < 66 && !topRole(c, p)).length ? 3 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => !isGoalie(p2) && rank(c, p2) < 5 && p2.morale < 66 && !topRole(c, p2)));
        const f = fine(p);
        return {
          title: `${p.name} \u043F\u0443\u0431\u043B\u0438\u0447\u043D\u043E \u043A\u0440\u0438\u0442\u0438\u043A\u0443\u0435\u0442 \u0442\u0440\u0435\u043D\u0435\u0440\u0430`,
          text: pick2([
            `\u0412 \u0438\u043D\u0442\u0435\u0440\u0432\u044C\u044E \u043F\u043E\u0441\u043B\u0435 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0438 ${p.name} \u0437\u0430\u044F\u0432\u0438\u043B: \xAB\u042F \u043D\u0435 \u043F\u043E\u043D\u0438\u043C\u0430\u044E, \u043F\u043E\u0447\u0435\u043C\u0443 \u0438\u0433\u0440\u0430\u044E \u0432 ${isDefense(p) ? "\u0442\u0440\u0435\u0442\u044C\u0435\u0439 \u043F\u0430\u0440\u0435" : "\u0442\u0440\u0435\u0442\u044C\u0435\u043C \u0437\u0432\u0435\u043D\u0435"}. \u0412\u043E\u043F\u0440\u043E\u0441\u044B \u043D\u0435 \u043A\u043E \u043C\u043D\u0435\xBB.`,
            `${lastName(p)} \u0432 \u0441\u043E\u0446\u0441\u0435\u0442\u044F\u0445 \u0432\u044B\u043B\u043E\u0436\u0438\u043B \u0437\u0430\u0433\u0430\u0434\u043E\u0447\u043D\u044B\u0439 \u043F\u043E\u0441\u0442 \u043F\u0440\u043E \xAB\u0442\u0435\u0445, \u043A\u0442\u043E \u043D\u0435 \u0432\u0438\u0434\u0438\u0442 \u043E\u0447\u0435\u0432\u0438\u0434\u043D\u043E\u0433\u043E\xBB. \u0416\u0443\u0440\u043D\u0430\u043B\u0438\u0441\u0442\u044B \u0443\u0432\u0435\u0440\u0435\u043D\u044B \u2014 \u044D\u0442\u043E \u043F\u0440\u043E \u0432\u0430\u0441.`
          ]),
          playerIds: [p.id],
          options: [
            opt("talk", "\u041F\u043E\u0433\u043E\u0432\u043E\u0440\u0438\u0442\u044C \u0441 \u0433\u043B\u0430\u0437\u0443 \u043D\u0430 \u0433\u043B\u0430\u0437 \u0438 \u0432\u044B\u0441\u043B\u0443\u0448\u0430\u0442\u044C.", fx({ playerId: p.id, playerMorale: 6 })),
            opt("fine", `\u041E\u0448\u0442\u0440\u0430\u0444\u043E\u0432\u0430\u0442\u044C (${formatMoney(f)}) \u2014 \u0441\u043E\u0440 \u0438\u0437 \u0438\u0437\u0431\u044B \u043D\u0435 \u0432\u044B\u043D\u043E\u0441\u044F\u0442.`, fx({ playerId: p.id, playerMorale: -10, morale: 2, board: 1, budget: f })),
            opt("promise", `\u041F\u043E\u043E\u0431\u0435\u0449\u0430\u0442\u044C \u043C\u0435\u0441\u0442\u043E \u0432 \u043F\u0435\u0440\u0432\u044B\u0445 ${isDefense(p) ? "\u043F\u0430\u0440\u0430\u0445" : "\u0437\u0432\u0435\u043D\u044C\u044F\u0445"}.`, fx({ playerId: p.id, playerMorale: 8, morale: -2, promise: { kind: "role", playerId: p.id } }), "\u041E\u0441\u0442\u0430\u043B\u044C\u043D\u044B\u0435 \u0443\u0432\u0438\u0434\u044F\u0442, \u0447\u0442\u043E \u0433\u0440\u043E\u043C\u043A\u0438\u0435 \u0441\u043B\u043E\u0432\u0430 \u0440\u0430\u0431\u043E\u0442\u0430\u044E\u0442.")
          ],
          fallback: "talk"
        };
      }
    },
    {
      key: "conflict-fight",
      kind: "conflict",
      weight: (c) => fightPair(c) ? lostLast(c) ? 3 : 1.5 : 0,
      build: (c) => {
        const pr = fightPair(c);
        if (!pr) return null;
        const [v, y] = pr;
        const vLeader = c.T.captainId === v.id || (c.T.assistantIds ?? []).includes(v.id);
        return {
          title: `\u0414\u0440\u0430\u043A\u0430 \u043D\u0430 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0435: ${lastName(v)} \u2014 ${lastName(y)}`,
          text: pick2([
            `\u041D\u0430 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0435 ${v.name} (${v.age}) \u0438 ${y.name} (${y.age}) \u0441\u0446\u0435\u043F\u0438\u043B\u0438\u0441\u044C \u043F\u043E\u0441\u043B\u0435 \u0441\u0438\u043B\u043E\u0432\u043E\u0433\u043E \u043F\u0440\u0438\u0451\u043C\u0430 \u2014 \u043F\u0430\u0440\u0442\u043D\u0451\u0440\u0430\u043C \u043F\u0440\u0438\u0448\u043B\u043E\u0441\u044C \u0440\u0430\u0437\u043D\u0438\u043C\u0430\u0442\u044C.`,
            `${lastName(y)} \u0441\u043B\u0438\u0448\u043A\u043E\u043C \u0436\u0451\u0441\u0442\u043A\u043E \u0441\u044B\u0433\u0440\u0430\u043B \u043F\u0440\u043E\u0442\u0438\u0432 ${lastName(v)} \u0432 \u0434\u0432\u0443\u0441\u0442\u043E\u0440\u043E\u043D\u043A\u0435. \u0421\u043B\u043E\u0432\u043E \u0437\u0430 \u0441\u043B\u043E\u0432\u043E \u2014 \u0438 \u043F\u0435\u0440\u0447\u0430\u0442\u043A\u0438 \u043F\u043E\u043B\u0435\u0442\u0435\u043B\u0438 \u043D\u0430 \u043B\u0451\u0434.`
          ]),
          playerIds: [v.id, y.id],
          options: [
            opt("both", `\u041E\u0448\u0442\u0440\u0430\u0444\u043E\u0432\u0430\u0442\u044C \u043E\u0431\u043E\u0438\u0445 (${formatMoney(fine(v) + fine(y))}).`, fx({ morale: 1, players: { [v.id]: -6, [y.id]: -6 }, budget: fine(v) + fine(y), board: 1 })),
            opt("vet", `\u0412\u0441\u0442\u0430\u0442\u044C \u043D\u0430 \u0441\u0442\u043E\u0440\u043E\u043D\u0443 ${lastName(v)}: \u043C\u043E\u043B\u043E\u0434\u044B\u043C \u2014 \u0443\u0432\u0430\u0436\u0435\u043D\u0438\u0435 \u043A \u0441\u0442\u0430\u0440\u0448\u0438\u043C.`, fx({ players: { [v.id]: 6, [y.id]: -10 }, morale: 1 })),
            opt("young", `\u0412\u0441\u0442\u0430\u0442\u044C \u043D\u0430 \u0441\u0442\u043E\u0440\u043E\u043D\u0443 ${lastName(y)}: \u043D\u0430 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0435 \u0432\u0441\u0435 \u0440\u0430\u0432\u043D\u044B.`, fx({ players: { [v.id]: vLeader ? -10 : -7, [y.id]: 6 }, morale: vLeader ? -3 : -1 })),
            opt("dinner", "\u0421\u043E\u0431\u0440\u0430\u0442\u044C \u043A\u043E\u043C\u0430\u043D\u0434\u0443: \u0440\u0430\u0437\u0433\u043E\u0432\u043E\u0440 \u0438 \u0443\u0436\u0438\u043D \u0437\u0430 \u0441\u0447\u0451\u0442 \u043A\u043B\u0443\u0431\u0430.", fx({ morale: 2, players: { [v.id]: -1, [y.id]: -1 }, budget: -15e5 }))
          ],
          fallback: "both"
        };
      }
    },
    {
      key: "conflict-curfew",
      kind: "conflict",
      weight: (c) => lostLast(c) && cand(c, (p) => p.age <= 27 || p.morale < 55).length ? 2.5 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => p2.age <= 27 || p2.morale < 55));
        const f = fine(p) * 2;
        return {
          title: `${p.name} \u043D\u0430\u0440\u0443\u0448\u0438\u043B \u0440\u0435\u0436\u0438\u043C`,
          text: pick2([
            `\u041F\u043E\u0441\u043B\u0435 \u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u044F \u043E\u0442 \xAB${c.last?.opp.short ?? "\u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430"}\xBB ${p.name} \u0431\u044B\u043B \u0437\u0430\u043C\u0435\u0447\u0435\u043D \u0432 \u043D\u043E\u0447\u043D\u043E\u043C \u043A\u043B\u0443\u0431\u0435 \u0432 \u0442\u0440\u0438 \u0447\u0430\u0441\u0430 \u043D\u043E\u0447\u0438. \u0424\u043E\u0442\u043E \u0443\u0436\u0435 \u0433\u0443\u043B\u044F\u044E\u0442 \u043F\u043E \u0441\u0435\u0442\u0438.`,
            `${p.name} \u043E\u043F\u043E\u0437\u0434\u0430\u043B \u043D\u0430 \u0443\u0442\u0440\u0435\u043D\u043D\u044E\u044E \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0443 \u043D\u0430 \u0447\u0430\u0441 \u0438 \u043D\u0435 \u0441\u043C\u043E\u0433 \u0432\u043D\u044F\u0442\u043D\u043E \u043E\u0431\u044A\u044F\u0441\u043D\u0438\u0442\u044C \u043F\u0440\u0438\u0447\u0438\u043D\u0443.`
          ]),
          playerIds: [p.id],
          options: [
            opt("fine", `\u0428\u0442\u0440\u0430\u0444 ${formatMoney(f)}.`, fx({ playerId: p.id, playerMorale: -6, board: 2, fans: 1, budget: f })),
            opt("scratch", "\u041E\u0442\u0441\u0442\u0440\u0430\u043D\u0438\u0442\u044C \u043E\u0442 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u0433\u043E \u043C\u0430\u0442\u0447\u0430.", fx({ playerId: p.id, playerMorale: -8, morale: 1, board: 1, promise: { kind: "scratch", playerId: p.id } }), "\u041D\u0435 \u0441\u0442\u0430\u0432\u044C\u0442\u0435 \u0435\u0433\u043E \u0432 \u0441\u043E\u0441\u0442\u0430\u0432 \u043D\u0430 \u0431\u043B\u0438\u0436\u0430\u0439\u0448\u0438\u0439 \u043C\u0430\u0442\u0447 \u2014 \u0438\u043D\u0430\u0447\u0435 \u043A\u043E\u043C\u0430\u043D\u0434\u0430 \u0440\u0435\u0448\u0438\u0442, \u0447\u0442\u043E \u043F\u0440\u0430\u0432\u0438\u043B\u0430 \u043D\u0435 \u0434\u043B\u044F \u0432\u0441\u0435\u0445."),
            opt("hide", "\u0417\u0430\u043C\u044F\u0442\u044C \u0438\u0441\u0442\u043E\u0440\u0438\u044E, \u0440\u0430\u0437\u043E\u0431\u0440\u0430\u0442\u044C\u0441\u044F \u0432\u043D\u0443\u0442\u0440\u0438.", fx({ playerId: p.id, playerMorale: 3, board: -2, tag: `coverup:${p.id}` }), "\u0415\u0441\u043B\u0438 \u043F\u0440\u0430\u0432\u0434\u0430 \u0432\u0441\u043F\u043B\u044B\u0432\u0451\u0442 \u2014 \u0431\u0443\u0434\u0435\u0442 \u0441\u043A\u0430\u043D\u0434\u0430\u043B."),
            opt("public", "\u041F\u0443\u0431\u043B\u0438\u0447\u043D\u043E \u043E\u0441\u0443\u0434\u0438\u0442\u044C: \u0442\u0430\u043A\u043E\u0435 \u043F\u043E\u0432\u0435\u0434\u0435\u043D\u0438\u0435 \u043D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E.", fx({ playerId: p.id, playerMorale: -12, morale: -1, fans: 2, board: 1 }))
          ],
          fallback: "fine"
        };
      }
    },
    {
      key: "conflict-homesick",
      kind: "conflict",
      weight: (c) => cand(c, (p) => isLegionnaire(p) && p.morale < 62).length ? 2 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => isLegionnaire(p2) && p2.morale < 62));
        return {
          title: `${p.name} \u0441\u043A\u0443\u0447\u0430\u0435\u0442 \u043F\u043E \u0434\u043E\u043C\u0443`,
          text: `${p.name} (${p.country}) \u0442\u044F\u0436\u0435\u043B\u043E \u043F\u0435\u0440\u0435\u043D\u043E\u0441\u0438\u0442 \u0441\u0435\u0437\u043E\u043D \u0432\u0434\u0430\u043B\u0438 \u043E\u0442 \u0441\u0435\u043C\u044C\u0438: \u0432 \u0438\u0433\u0440\u0435 \u044D\u0442\u043E \u0443\u0436\u0435 \u0437\u0430\u043C\u0435\u0442\u043D\u043E. \u041E\u043D \u043F\u0440\u043E\u0441\u0438\u0442 \u043F\u0430\u0440\u0443 \u0434\u043D\u0435\u0439, \u0447\u0442\u043E\u0431\u044B \u0441\u043B\u0435\u0442\u0430\u0442\u044C \u0434\u043E\u043C\u043E\u0439.`,
          playerIds: [p.id],
          options: [
            opt("family", "\u041A\u043B\u0443\u0431 \u043E\u043F\u043B\u0430\u0442\u0438\u0442 \u043F\u0435\u0440\u0435\u043B\u0451\u0442 \u0441\u0435\u043C\u044C\u0438 \u043A \u043D\u0435\u043C\u0443.", fx({ playerId: p.id, playerMorale: 12, budget: -2e6 })),
            opt("days", "\u041E\u0442\u043F\u0443\u0441\u0442\u0438\u0442\u044C \u043D\u0430 \u043F\u0430\u0440\u0443 \u0434\u043D\u0435\u0439.", fx({ playerId: p.id, playerMorale: 9, morale: -1 }), "\u041E\u0441\u0442\u0430\u043B\u044C\u043D\u044B\u0435 \u043C\u043E\u0433\u0443\u0442 \u043F\u043E\u043F\u0440\u043E\u0441\u0438\u0442\u044C \u0442\u043E\u0433\u043E \u0436\u0435."),
            opt("psych", "\u0420\u0430\u0431\u043E\u0442\u0430 \u0441 \u043A\u043B\u0443\u0431\u043D\u044B\u043C \u043F\u0441\u0438\u0445\u043E\u043B\u043E\u0433\u043E\u043C.", fx({ playerId: p.id, playerMorale: 5, budget: -5e5 })),
            opt("no", "\u0421\u0435\u0437\u043E\u043D \u0432 \u0440\u0430\u0437\u0433\u0430\u0440\u0435 \u2014 \u043D\u0438\u043A\u0430\u043A\u0438\u0445 \u043E\u0442\u043B\u0443\u0447\u0435\u043A.", fx({ playerId: p.id, playerMorale: -8, board: 1 }))
          ],
          fallback: "no"
        };
      }
    },
    {
      key: "conflict-captain",
      kind: "conflict",
      weight: (c) => {
        const cap = c.T.captainId ? c.P[c.T.captainId] : null;
        const avg = c.mine.reduce((a, p) => a + p.morale, 0) / Math.max(1, c.mine.length);
        return cap && !cap.injury && fresh(c, cap) && (avg < 58 || c.T.record.streakType === "L" && c.T.record.streak >= 3) ? 2.5 : 0;
      },
      build: (c) => {
        const cap = c.P[c.T.captainId];
        return {
          title: `\u041A\u0430\u043F\u0438\u0442\u0430\u043D ${lastName(cap)} \u0433\u043E\u0432\u043E\u0440\u0438\u0442 \u043E\u0442 \u0438\u043C\u0435\u043D\u0438 \u043A\u043E\u043C\u0430\u043D\u0434\u044B`,
          text: pick2([
            `${cap.name} \u043F\u0440\u0438\u0448\u0451\u043B \u043E\u0442 \u0438\u043C\u0435\u043D\u0438 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0438: \u0440\u0435\u0431\u044F\u0442\u0430 \u0432\u044B\u0436\u0430\u0442\u044B, \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0438 \u0441\u043B\u0438\u0448\u043A\u043E\u043C \u0442\u044F\u0436\u0451\u043B\u044B\u0435, \u0438 \u044D\u0442\u043E \u0432\u0438\u0434\u043D\u043E \u0432 \u043A\u043E\u043D\u0446\u043E\u0432\u043A\u0430\u0445 \u043C\u0430\u0442\u0447\u0435\u0439.`,
            `\u041A\u0430\u043F\u0438\u0442\u0430\u043D ${cap.name}: \xAB\u041A\u043E\u043C\u0430\u043D\u0434\u0430 \u043D\u0435 \u043F\u043E\u043D\u0438\u043C\u0430\u0435\u0442, \u0447\u0435\u0433\u043E \u043E\u0442 \u043D\u0435\u0451 \u0445\u043E\u0442\u044F\u0442. \u041D\u0430\u043C \u043D\u0443\u0436\u0435\u043D \u0440\u0430\u0437\u0433\u043E\u0432\u043E\u0440 \u2014 \u0447\u0435\u0441\u0442\u043D\u044B\u0439, \u0431\u0435\u0437 \u043A\u0440\u0438\u043A\u0430\xBB.`
          ]),
          playerIds: [cap.id],
          options: [
            opt("ease", "\u0421\u043D\u0438\u0437\u0438\u0442\u044C \u043D\u0430\u0433\u0440\u0443\u0437\u043A\u0438 \u043D\u0430 \u043D\u0435\u0434\u0435\u043B\u044E.", fx({ morale: 3, board: -1, rest: 15 })),
            opt("keep", "\u041D\u0430\u0433\u0440\u0443\u0437\u043A\u0438 \u043E\u0441\u0442\u0430\u043D\u0443\u0442\u0441\u044F \u2014 \u043C\u044B \u0433\u043E\u0442\u043E\u0432\u0438\u043C\u0441\u044F \u043A \u0432\u0435\u0441\u043D\u0435.", fx({ morale: -2, playerId: cap.id, playerMorale: -5, board: 1 })),
            opt("meeting", "\u041F\u0443\u0441\u0442\u044C \u043A\u0430\u043F\u0438\u0442\u0430\u043D \u0441\u0430\u043C \u043F\u0440\u043E\u0432\u0435\u0434\u0451\u0442 \u0441\u043E\u0431\u0440\u0430\u043D\u0438\u0435 \u0438\u0433\u0440\u043E\u043A\u043E\u0432.", fx({ morale: 2, playerId: cap.id, playerMorale: 4 }))
          ],
          fallback: "keep"
        };
      }
    },
    {
      key: "conflict-broken",
      kind: "conflict",
      weight: (c) => brokenPlayer(c) ? 4 : 0,
      build: (c) => {
        const p = brokenPlayer(c);
        if (!p) return null;
        return {
          title: `${p.name} \u043D\u0430\u043F\u043E\u043C\u0438\u043D\u0430\u0435\u0442 \u043E \u0432\u0430\u0448\u0435\u043C \u043E\u0431\u0435\u0449\u0430\u043D\u0438\u0438`,
          text: `${p.name} \u0432 \u0438\u043D\u0442\u0435\u0440\u0432\u044C\u044E: \xAB\u0422\u0440\u0435\u043D\u0435\u0440 \u043E\u0431\u0435\u0449\u0430\u043B \u043C\u043D\u0435 \u043E\u0434\u043D\u043E, \u0430 \u0441\u0434\u0435\u043B\u0430\u043B \u0434\u0440\u0443\u0433\u043E\u0435. \u042F \u0442\u0430\u043A \u0440\u0430\u0431\u043E\u0442\u0430\u0442\u044C \u043D\u0435 \u043F\u0440\u0438\u0432\u044B\u043A\xBB. \u0420\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0430 \u0436\u0434\u0451\u0442 \u0432\u0430\u0448\u0435\u0439 \u0440\u0435\u0430\u043A\u0446\u0438\u0438.`,
          playerIds: [p.id],
          options: [
            opt("sorry", "\u041F\u0440\u0438\u0437\u043D\u0430\u0442\u044C \u043E\u0448\u0438\u0431\u043A\u0443 \u0438 \u0438\u0437\u0432\u0438\u043D\u0438\u0442\u044C\u0441\u044F \u043F\u0435\u0440\u0435\u0434 \u0438\u0433\u0440\u043E\u043A\u043E\u043C.", fx({ playerId: p.id, playerMorale: 7, board: -1, morale: 1 })),
            opt("internal", "\u042D\u0442\u043E \u0432\u043D\u0443\u0442\u0440\u0435\u043D\u043D\u0435\u0435 \u0434\u0435\u043B\u043E \u043A\u043E\u043C\u0430\u043D\u0434\u044B. \u0411\u0435\u0437 \u043A\u043E\u043C\u043C\u0435\u043D\u0442\u0430\u0440\u0438\u0435\u0432.", fx({ playerId: p.id, playerMorale: -4, morale: -1 })),
            opt("block", "\u0412\u044B\u0441\u0442\u0430\u0432\u0438\u0442\u044C \u043D\u0430 \u043E\u0431\u043C\u0435\u043D \u2014 \u0442\u0430\u043A \u0441 \u0442\u0440\u0435\u043D\u0435\u0440\u043E\u043C \u043D\u0435 \u0440\u0430\u0437\u0433\u043E\u0432\u0430\u0440\u0438\u0432\u0430\u044E\u0442.", fx({ playerId: p.id, playerMorale: -12, board: 1, tradeFlag: "block", morale: -1 }))
          ],
          fallback: "internal"
        };
      }
    },
    /* ---- media ---- */
    {
      key: "media-leak",
      kind: "media",
      weight: (c) => recalledAll(c.s, "coverup:", 60).some((t) => c.s.day - roomMemory(c.s).tags[t] >= 4) ? 3 : 0,
      build: (c) => {
        const tag = recalledAll(c.s, "coverup:", 60).find((t) => c.s.day - roomMemory(c.s).tags[t] >= 4);
        forget(c.s, tag);
        const p = c.P[tag.slice(8)];
        if (!p || Math.random() < 0.4) return null;
        return {
          title: "\u0423\u0442\u0435\u0447\u043A\u0430 \u0432 \u043F\u0440\u0435\u0441\u0441\u0443",
          text: `\u0416\u0443\u0440\u043D\u0430\u043B\u0438\u0441\u0442\u044B \u0440\u0430\u0441\u043A\u043E\u043F\u0430\u043B\u0438 \u0438\u0441\u0442\u043E\u0440\u0438\u044E \u0441 \u043D\u0430\u0440\u0443\u0448\u0435\u043D\u0438\u0435\u043C \u0440\u0435\u0436\u0438\u043C\u0430 ${p.name}, \u043A\u043E\u0442\u043E\u0440\u0443\u044E \u043A\u043B\u0443\u0431 \u043F\u044B\u0442\u0430\u043B\u0441\u044F \u0437\u0430\u043C\u044F\u0442\u044C. \u0412\u0430\u0441 \u0441\u043F\u0440\u0430\u0448\u0438\u0432\u0430\u044E\u0442, \u043F\u043E\u0447\u0435\u043C\u0443 \u0438\u0433\u0440\u043E\u043A \u043D\u0435 \u0431\u044B\u043B \u043D\u0430\u043A\u0430\u0437\u0430\u043D.`,
          playerIds: [p.id],
          options: [
            opt("admit", "\u041F\u0440\u0438\u0437\u043D\u0430\u0442\u044C: \u0440\u0435\u0448\u0438\u043B\u0438 \u0440\u0430\u0437\u043E\u0431\u0440\u0430\u0442\u044C\u0441\u044F \u0432\u043D\u0443\u0442\u0440\u0438, \u044D\u0442\u043E \u0431\u044B\u043B\u0430 \u043E\u0448\u0438\u0431\u043A\u0430.", fx({ fans: 1, board: -1, playerId: p.id, playerMorale: -5 })),
            opt("deny", "\u041E\u043F\u0440\u043E\u0432\u0435\u0440\u0433\u043D\u0443\u0442\u044C: \u043D\u0438\u0447\u0435\u0433\u043E \u043D\u0435 \u0431\u044B\u043B\u043E.", fx({ fans: -3, board: -2, tag: "liar" })),
            opt("fine", `\u041E\u0448\u0442\u0440\u0430\u0444\u043E\u0432\u0430\u0442\u044C \u0438\u0433\u0440\u043E\u043A\u0430 \u0437\u0430\u0434\u043D\u0438\u043C \u0447\u0438\u0441\u043B\u043E\u043C (${formatMoney(fine(p))}).`, fx({ fans: 2, board: 1, playerId: p.id, playerMorale: -9, budget: fine(p), morale: -1 }))
          ],
          fallback: "deny"
        };
      }
    },
    {
      key: "media-rumor",
      kind: "media",
      weight: (c) => cand(c, (p) => rank(c, p) < 6 && p.tradeFlag !== "keep").length && c.s.phase === "season" ? 1.5 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => rank(c, p2) < 6 && p2.tradeFlag !== "keep"));
        const others = Object.values(c.s.teams).filter((t) => t.id !== c.T.id);
        const rival = pick2(others);
        return {
          title: `\u0421\u043B\u0443\u0445\u0438: \xAB${rival.short}\xBB \u0438\u043D\u0442\u0435\u0440\u0435\u0441\u0443\u0435\u0442\u0441\u044F ${lastName(p)}`,
          text: `\u0421\u041C\u0418 \u043F\u0438\u0448\u0443\u0442, \u0447\u0442\u043E \xAB${rival.name}\xBB \u0433\u043E\u0442\u043E\u0432 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0438\u0442\u044C \u0437\u0430 ${p.name} \u0445\u043E\u0440\u043E\u0448\u0438\u0439 \u043F\u0430\u043A\u0435\u0442. \u0418\u0433\u0440\u043E\u043A \u043D\u0435\u0440\u0432\u043D\u0438\u0447\u0430\u0435\u0442 \u0438 \u0436\u0434\u0451\u0442, \u0447\u0442\u043E \u0441\u043A\u0430\u0436\u0435\u0442 \u043A\u043B\u0443\u0431.`,
          playerIds: [p.id],
          options: [
            opt("keep", "\u041F\u0443\u0431\u043B\u0438\u0447\u043D\u043E: \u0438\u0433\u0440\u043E\u043A \u043D\u0435 \u043F\u0440\u043E\u0434\u0430\u0451\u0442\u0441\u044F.", fx({ playerId: p.id, playerMorale: 8, tradeFlag: "keep", fans: 1 })),
            opt("open", "\u041C\u044B \u0432\u044B\u0441\u043B\u0443\u0448\u0430\u0435\u043C \u043B\u044E\u0431\u044B\u0435 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u044F.", fx({ playerId: p.id, playerMorale: -8, board: 1 })),
            opt("silent", "\u041D\u0435 \u043A\u043E\u043C\u043C\u0435\u043D\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0441\u043B\u0443\u0445\u0438.", fx({ playerId: p.id, playerMorale: -2 }))
          ],
          fallback: "silent"
        };
      }
    },
    {
      key: "media-tv",
      kind: "media",
      weight: (c) => cand(c, (p) => rank(c, p) < 4 || isGoalie(p) && p.id === c.L.starterG).length ? 1 : 0,
      build: (c) => {
        const p = pick2(cand(c, (p2) => rank(c, p2) < 4 || isGoalie(p2) && p2.id === c.L.starterG));
        return {
          title: `\xAB\u041C\u0430\u0442\u0447 \u0422\u0412\xBB \u0445\u043E\u0447\u0435\u0442 \u0441\u043D\u044F\u0442\u044C \u0444\u0438\u043B\u044C\u043C \u043F\u0440\u043E ${lastName(p)}`,
          text: `\u0422\u0435\u043B\u0435\u043A\u0430\u043D\u0430\u043B \u043F\u0440\u043E\u0441\u0438\u0442 \u043D\u0435\u0434\u0435\u043B\u044E \u0441\u044A\u0451\u043C\u043E\u043A \u0441 ${p.name}: \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0438, \u0434\u043E\u043C, \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0430. \u042D\u0442\u043E \u0440\u0435\u043A\u043B\u0430\u043C\u0430 \u043A\u043B\u0443\u0431\u0443, \u043D\u043E \u0438 \u043B\u0438\u0448\u043D\u0438\u0439 \u0448\u0443\u043C \u0432\u043E\u043A\u0440\u0443\u0433 \u043A\u043E\u043C\u0430\u043D\u0434\u044B.`,
          playerIds: [p.id],
          options: [
            opt("yes", "\u0421\u043E\u0433\u043B\u0430\u0441\u0438\u0442\u044C\u0441\u044F \u2014 \u043F\u0443\u0441\u0442\u044C \u0441\u0442\u0440\u0430\u043D\u0430 \u0437\u043D\u0430\u0435\u0442 \u043D\u0430\u0448\u0438\u0445 \u0433\u0435\u0440\u043E\u0435\u0432.", fx({ playerId: p.id, playerMorale: 4, fans: 4, morale: -1 })),
            opt("limited", "\u0422\u043E\u043B\u044C\u043A\u043E \u0431\u0435\u0437 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0438 \u0438 \u043D\u0435 \u0432 \u0434\u043D\u0438 \u043C\u0430\u0442\u0447\u0435\u0439.", fx({ playerId: p.id, playerMorale: 2, fans: 2 })),
            opt("no", "\u041E\u0442\u043A\u0430\u0437\u0430\u0442\u044C: \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435 \u0434\u043E \u0441\u044A\u0451\u043C\u043E\u043A.", fx({ playerId: p.id, playerMorale: -2, morale: 1 }))
          ],
          fallback: "limited"
        };
      }
    },
    /* ---- team & city ---- */
    {
      key: "team-dinner",
      kind: "team",
      weight: (c) => c.T.captainId && c.P[c.T.captainId] ? 1 : 0,
      build: (c) => {
        const cap = c.P[c.T.captainId];
        return {
          title: "\u041A\u043E\u043C\u0430\u043D\u0434\u043D\u044B\u0439 \u0432\u044B\u0435\u0437\u0434",
          text: `${cap.name} \u043F\u0440\u0435\u0434\u043B\u0430\u0433\u0430\u0435\u0442 \u0432 \u0441\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0439 \u0434\u0435\u043D\u044C \u0443\u0441\u0442\u0440\u043E\u0438\u0442\u044C \u043A\u043E\u043C\u0430\u043D\u0434\u043D\u044B\u0439 \u0432\u044B\u0435\u0437\u0434: \u0431\u0430\u043D\u044F, \u0443\u0436\u0438\u043D, \u0431\u0435\u0437 \u0442\u0435\u043B\u0435\u0444\u043E\u043D\u043E\u0432. \u041F\u0440\u043E\u0441\u0438\u0442 \u043A\u043B\u0443\u0431 \u043E\u043F\u043B\u0430\u0442\u0438\u0442\u044C.`,
          playerIds: [cap.id],
          options: [
            opt("full", `\u041E\u043F\u043B\u0430\u0442\u0438\u0442\u044C \u043F\u043E\u043B\u043D\u043E\u0441\u0442\u044C\u044E (${formatMoney(3e6)}).`, fx({ morale: 4, budget: -3e6, playerId: cap.id, playerMorale: 2 })),
            opt("dinner", `\u0422\u043E\u043B\u044C\u043A\u043E \u0443\u0436\u0438\u043D (${formatMoney(8e5)}).`, fx({ morale: 2, budget: -8e5 })),
            opt("no", "\u0421\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0439 \u0434\u0435\u043D\u044C \u2014 \u0434\u043B\u044F \u0432\u043E\u0441\u0441\u0442\u0430\u043D\u043E\u0432\u043B\u0435\u043D\u0438\u044F.", fx({ morale: -1, rest: 5, playerId: cap.id, playerMorale: -2 }))
          ],
          fallback: "no"
        };
      }
    },
    {
      key: "team-mentor",
      kind: "team",
      weight: (c) => mentorPair(c) ? 1.2 : 0,
      build: (c) => {
        const pr = mentorPair(c);
        if (!pr) return null;
        const [v, y] = pr;
        return {
          title: `${lastName(v)} \u0433\u043E\u0442\u043E\u0432 \u0432\u0437\u044F\u0442\u044C \u0448\u0435\u0444\u0441\u0442\u0432\u043E \u043D\u0430\u0434 ${lastName(y)}`,
          text: `\u0412\u0435\u0442\u0435\u0440\u0430\u043D ${v.name} (${v.age}) \u043F\u0440\u0435\u0434\u043B\u0430\u0433\u0430\u0435\u0442 \u0438\u043D\u0434\u0438\u0432\u0438\u0434\u0443\u0430\u043B\u044C\u043D\u043E \u0437\u0430\u043D\u0438\u043C\u0430\u0442\u044C\u0441\u044F \u0441 \u043C\u043E\u043B\u043E\u0434\u044B\u043C ${y.name} (${y.age}) \u043F\u043E\u0441\u043B\u0435 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043E\u043A.`,
          playerIds: [v.id, y.id],
          options: [
            opt("yes", "\u041E\u0442\u043B\u0438\u0447\u043D\u0430\u044F \u0438\u0434\u0435\u044F \u2014 \u043E\u043F\u043B\u0430\u0442\u0438\u043C \u0434\u043E\u043F\u043E\u043B\u043D\u0438\u0442\u0435\u043B\u044C\u043D\u044B\u0439 \u043B\u0451\u0434.", fx({ players: { [v.id]: 4, [y.id]: 4 }, budget: -4e5, playerId: y.id, trainingXp: 18 }), "\u041C\u043E\u043B\u043E\u0434\u043E\u0439 \u0438\u0433\u0440\u043E\u043A \u0431\u044B\u0441\u0442\u0440\u0435\u0435 \u043F\u0440\u043E\u0433\u0440\u0435\u0441\u0441\u0438\u0440\u0443\u0435\u0442."),
            opt("no", "\u0423 \u043C\u043E\u043B\u043E\u0434\u043E\u0433\u043E \u0438 \u0442\u0430\u043A \u043F\u043B\u043E\u0442\u043D\u044B\u0439 \u0433\u0440\u0430\u0444\u0438\u043A.", fx({ players: { [v.id]: -2 } }))
          ],
          fallback: "no"
        };
      }
    },
    {
      key: "fans-meeting",
      kind: "fans",
      weight: (c) => c.T.record.streakType === "L" && c.T.record.streak >= 4 || (c.s.fans ?? 60) < 42 ? 3 : 0,
      build: (c) => ({
        title: "\u0424\u0430\u043D\u0430\u0442\u044B \u0442\u0440\u0435\u0431\u0443\u044E\u0442 \u0432\u0441\u0442\u0440\u0435\u0447\u0438",
        text: pick2([
          `\u0424\u0430\u043D-\u0434\u0432\u0438\u0436\u0435\u043D\u0438\u0435 \xAB${c.T.short}\xBB \u0432\u044B\u0432\u0435\u0441\u0438\u043B\u043E \u0431\u0430\u043D\u043D\u0435\u0440 \xAB\u0413\u0434\u0435 \u0438\u0433\u0440\u0430?\xBB \u0438 \u0442\u0440\u0435\u0431\u0443\u0435\u0442 \u0432\u0441\u0442\u0440\u0435\u0447\u0438 \u0441 \u0442\u0440\u0435\u043D\u0435\u0440\u043E\u043C \u0438 \u0438\u0433\u0440\u043E\u043A\u0430\u043C\u0438.`,
          `\u041F\u043E\u0441\u043B\u0435 \u0441\u0435\u0440\u0438\u0438 \u043D\u0435\u0443\u0434\u0430\u0447 \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 \u0441\u043E\u0431\u0440\u0430\u043B\u0438\u0441\u044C \u0443 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043E\u0447\u043D\u043E\u0433\u043E \u043A\u0430\u0442\u043A\u0430 \u0438 \u0445\u043E\u0442\u044F\u0442 \u0443\u0441\u043B\u044B\u0448\u0430\u0442\u044C \u043E\u0431\u044A\u044F\u0441\u043D\u0435\u043D\u0438\u044F.`
        ]),
        playerIds: [],
        options: [
          opt("meet", "\u0412\u044B\u0439\u0442\u0438 \u043A \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0430\u043C \u0432\u043C\u0435\u0441\u0442\u0435 \u0441 \u043A\u0430\u043F\u0438\u0442\u0430\u043D\u043E\u043C.", fx({ fans: 6, morale: -1 })),
          opt("practice", "\u041E\u0442\u043A\u0440\u044B\u0442\u0430\u044F \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0430 \u0438 \u0430\u0432\u0442\u043E\u0433\u0440\u0430\u0444-\u0441\u0435\u0441\u0441\u0438\u044F.", fx({ fans: 3, morale: 1, budget: -3e5 })),
          opt("ignore", "\u041E\u0442\u0432\u0435\u0442\u0438\u043C \u043D\u0430 \u043B\u044C\u0434\u0443, \u0430 \u043D\u0435 \u0441\u043B\u043E\u0432\u0430\u043C\u0438.", fx({ fans: -5, morale: 1 }))
        ],
        fallback: "ignore"
      })
    },
    {
      key: "city-charity",
      kind: "fans",
      weight: () => 0.8,
      build: (c) => {
        const stars = c.mine.filter((p) => !p.injury).sort((a, b) => b.overall - a.overall).slice(0, 3);
        return {
          title: "\u0411\u043B\u0430\u0433\u043E\u0442\u0432\u043E\u0440\u0438\u0442\u0435\u043B\u044C\u043D\u0430\u044F \u0430\u043A\u0446\u0438\u044F",
          text: pick2([
            `\u041C\u044D\u0440\u0438\u044F ${c.T.city} \u043F\u0440\u0438\u0433\u043B\u0430\u0448\u0430\u0435\u0442 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u043D\u0430 \u0445\u043E\u043A\u043A\u0435\u0439\u043D\u044B\u0439 \u043F\u0440\u0430\u0437\u0434\u043D\u0438\u043A \u0434\u043B\u044F \u0434\u0435\u0442\u0441\u043A\u0438\u0445 \u0434\u043E\u043C\u043E\u0432.`,
            `\u0414\u0435\u0442\u0441\u043A\u0430\u044F \u0445\u043E\u043A\u043A\u0435\u0439\u043D\u0430\u044F \u0448\u043A\u043E\u043B\u0430 ${c.T.city} \u043F\u0440\u043E\u0441\u0438\u0442 \u043A\u043B\u0443\u0431 \u043F\u043E\u043C\u043E\u0447\u044C \u0441 \u0444\u043E\u0440\u043C\u043E\u0439 \u0438 \u043F\u0440\u043E\u0432\u0435\u0441\u0442\u0438 \u043C\u0430\u0441\u0442\u0435\u0440-\u043A\u043B\u0430\u0441\u0441.`
          ]),
          playerIds: stars.map((p) => p.id),
          options: [
            opt("stars", `\u041E\u0442\u043F\u0440\u0430\u0432\u0438\u0442\u044C \u0437\u0432\u0451\u0437\u0434 (${stars.map(lastName).join(", ")}).`, fx({ fans: 4, morale: 1, players: Object.fromEntries(stars.map((p) => [p.id, -1])) })),
            opt("money", `\u041F\u0435\u0440\u0435\u0447\u0438\u0441\u043B\u0438\u0442\u044C ${formatMoney(5e6)}.`, fx({ fans: 3, board: 2, budget: -5e6 })),
            opt("no", "\u041E\u0442\u043A\u0430\u0437\u0430\u0442\u044C\u0441\u044F \u2014 \u043F\u043B\u043E\u0442\u043D\u044B\u0439 \u043A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C.", fx({ fans: -2 }))
          ],
          fallback: "no"
        };
      }
    }
  ];
  function underpaid(p) {
    return !isGoalie(p) && p.stats.gp >= 15 && points(p) >= p.stats.gp * 0.75 && p.contract.salary < fairSalary(p.overall) * 0.7;
  }
  function linematePair(c) {
    const fw = free(c, c.healthy).filter((p) => isForward(p) && c.dressed.has(p.id));
    const lineOf = (id) => c.L.F.findIndex((l) => l.includes(id));
    for (const a of fw) for (const b of c.healthy) {
      if (a === b || !isForward(b) || !c.dressed.has(b.id) || lineOf(a.id) === lineOf(b.id)) continue;
      if (a.country === b.country && (isLegionnaire(a) || Math.random() < 0.15)) return [a, b];
    }
    return null;
  }
  function captainCandidate(c) {
    const leaders = /* @__PURE__ */ new Set([c.T.captainId, ...c.T.assistantIds ?? []]);
    const cap = c.T.captainId ? c.P[c.T.captainId] : null;
    return free(c, c.healthy).filter((p) => !isGoalie(p) && !leaders.has(p.id) && p.age >= 27 && rank(c, p) < 5 && p.morale >= 60 && (!cap || cap.injury || p.overall > cap.overall + 2))[0] ?? null;
  }
  function fightPair(c) {
    const ps = free(c, c.healthy).filter((p) => !isGoalie(p));
    const vets = ps.filter((p) => p.age >= 29), young = ps.filter((p) => p.age <= 24);
    for (const v of vets) for (const y of young) if (isDefense(v) === isDefense(y)) return Math.random() < 0.5 ? [v, y] : [pick2(vets), pick2(young)];
    return null;
  }
  function mentorPair(c) {
    const ps = free(c, c.healthy);
    const young = ps.filter((p) => p.age <= 21 && !isGoalie(p)), vets = ps.filter((p) => p.age >= 30 && p.overall >= 70 && !isGoalie(p));
    for (const y of young) {
      const v = vets.find((v2) => isDefense(v2) === isDefense(y));
      if (v) return [v, y];
    }
    return null;
  }
  function brokenPlayer(c) {
    for (const t of recalledAll(c.s, "broken:", 25)) {
      const p = c.P[t.slice(7)];
      if (p && p.teamId === c.T.id && !recalled(c.s, `aired:${p.id}`, 60)) return p;
    }
    return null;
  }
  function nextClubEvent(state, onlyKey) {
    const c = context(state);
    const mem = roomMemory(state);
    const pool = GENS.filter((g) => (!onlyKey || g.key === onlyKey) && (onlyKey || mem.cool[g.key] === void 0 || state.day - mem.cool[g.key] > 35) && !(state.roomEvents ?? []).some((e) => e.key === g.key)).map((g) => ({ g, w: g.weight(c) })).filter((x) => x.w > 0);
    for (let tries = 0; tries < 4 && pool.length; tries++) {
      const sum = pool.reduce((a, x) => a + x.w, 0);
      let r = Math.random() * sum, i = 0;
      while (i < pool.length - 1 && (r -= pool[i].w) > 0) i++;
      const { g } = pool.splice(i, 1)[0];
      const body = g.build(c);
      if (!body) continue;
      mem.cool[g.key] = state.day;
      for (const id of body.playerIds) mem.cool[`p:${id}`] = state.day;
      if (g.key === "conflict-broken") remember(state, `aired:${body.playerIds[0]}`);
      return { ...body, id: mem.seq++, key: g.key, kind: g.kind, day: state.day, expires: state.day + 3 };
    }
    return null;
  }
  function stepDressingRoom(state, days, say) {
    if (state.phase !== "season" && state.phase !== "playoffs") {
      state.roomEvents = [];
      state.roomPromises = [];
      return;
    }
    state.roomEvents ?? (state.roomEvents = []);
    for (const e of [...state.roomEvents]) if (state.day > e.expires) {
      const t = answerClubEvent(state, e.id, null);
      if (t) say(t);
    }
    stepPromises(state, say);
    const pending = state.roomEvents.length;
    if (pending >= 2) return;
    const c = context(state);
    const p = (pending ? 0.05 : 0.12) * (lostLast(c) ? 1.4 : 1) * Math.min(3, days);
    if (Math.random() < p) {
      const e = nextClubEvent(state);
      if (e) state.roomEvents.push(e);
    }
  }
  function answerClubEvent(state, eventId, optionId) {
    const list = state.roomEvents ?? [];
    const e = list.find((x) => x.id === eventId);
    if (!e) return null;
    state.roomEvents = list.filter((x) => x !== e);
    const o = e.options.find((x) => x.id === (optionId ?? e.fallback)) ?? e.options[e.options.length - 1];
    const parts = applyEffects(state, o.effects);
    return `${e.title}: ${optionId ? `\xAB${o.text}\xBB` : `\u0431\u0435\u0437 \u043E\u0442\u0432\u0435\u0442\u0430 \u2014 \xAB${o.text}\xBB`}${parts.length ? " \u2014 " + parts.join(", ") : ""}`;
  }
  function promiseProgress(state, pr) {
    const left = Math.max(0, pr.due - state.day);
    if (pr.target > 0) {
      const need = Math.ceil(pr.target * RULES[pr.kind].ratio - 1e-9);
      const missed = pr.played - pr.hits, allowed = pr.target - need;
      return { text: `${pr.hits} \u0438\u0437 ${need} \u043D\u0443\u0436\u043D\u044B\u0445 \xB7 \u043C\u0430\u0442\u0447\u0435\u0439 ${pr.played}/${pr.target} \xB7 \u0434\u043E ${left} \u0434\u043D.`, risk: missed > allowed - 1 && pr.played < pr.target };
    }
    return { text: `\u043E\u0441\u0442\u0430\u043B\u043E\u0441\u044C ${left} \u0434\u043D.`, risk: left <= 5 };
  }

  // src/game/press.ts
  var pressSeq = 1;
  var opt2 = (id, text, effects, hint) => ({ id, text, effects, ...hint ? { hint } : {} });
  var pick3 = (xs) => xs[Math.floor(Math.random() * xs.length)];
  var plural = (n, one, few, many) => {
    const m10 = n % 10, m100 = n % 100;
    return m10 === 1 && m100 !== 11 ? one : m10 >= 2 && m10 <= 4 && (m100 < 12 || m100 > 14) ? few : many;
  };
  var REPORTERS = [
    { name: "\u041F\u0430\u0432\u0435\u043B \u041B\u0430\u043F\u0442\u0435\u0432", outlet: "\xAB\u0427\u0435\u043C\u043F\u0438\u043E\u043D\u0430\u0442\xBB", style: "sharp" },
    { name: "\u0410\u043B\u0435\u043A\u0441\u0435\u0439 \u0413\u0443\u0440\u043E\u0432", outlet: "\xAB\u0421\u043E\u0432\u0435\u0442\u0441\u043A\u0438\u0439 \u0441\u043F\u043E\u0440\u0442\xBB", style: "sharp" },
    { name: "\u0418\u0440\u0438\u043D\u0430 \u0412\u0435\u0442\u0440\u043E\u0432\u0430", outlet: "\xAB\u0421\u043F\u043E\u0440\u0442-\u042D\u043A\u0441\u043F\u0440\u0435\u0441\u0441\xBB", style: "analyst" },
    { name: "\u0421\u0435\u0440\u0433\u0435\u0439 \u041A\u0438\u043C", outlet: "\xAB\u0420-\u0421\u043F\u043E\u0440\u0442\xBB", style: "analyst" },
    { name: "\u0414\u043C\u0438\u0442\u0440\u0438\u0439 \u0421\u043E\u0440\u043E\u043A\u0438\u043D", outlet: "\xAB\u041C\u0430\u0442\u0447 \u0422\u0412\xBB", style: "tv" },
    { name: "\u041C\u0430\u0440\u0438\u044F \u0411\u0435\u043B\u043E\u0432\u0430", outlet: "\u041B\u0438\u0433\u0430 \u0422\u0412", style: "tv" },
    { name: "\u041D\u0438\u043A\u0438\u0442\u0430 \u041E\u0440\u043B\u043E\u0432", outlet: "Sports.ru", style: "fan" },
    { name: "\u041E\u043B\u0435\u0433 \u041F\u0430\u043D\u043E\u0432", outlet: "", style: "local" }
  ];
  function confRank(s, t) {
    const conf = Object.values(s.teams).filter((x) => x.conference === t.conference);
    conf.sort((a, b) => b.record.points - a.record.points || b.record.gf - b.record.ga - (a.record.gf - a.record.ga));
    return conf.findIndex((x) => x.id === t.id) + 1;
  }
  function buildCtx(s, g, res) {
    const U = s.userTeamId, home = g.home === U, P = s.players;
    const T = s.teams[U], opp = s.teams[home ? g.away : g.home];
    const us = res ? home ? res.homeScore : res.awayScore : 0, them = res ? home ? res.awayScore : res.homeScore : 0;
    const ps = res?.periodScores ?? [];
    const a2 = ps.slice(0, 2).reduce((a, p) => [a[0] + (home ? p[0] : p[1]), a[1] + (home ? p[1] : p[0])], [0, 0]);
    return {
      s,
      g,
      T,
      opp,
      P,
      pre: !res,
      res,
      us,
      them,
      won: us > them,
      diff: us - them,
      score: `${us}:${them}`,
      streak: T.record.streakType === "L" ? T.record.streak : 0,
      winStreak: T.record.streakType === "W" ? T.record.streak : 0,
      myXg: res ? (home ? res.homeStats.xg : res.awayStats.xg) ?? 0 : 0,
      oppXg: res ? (home ? res.awayStats.xg : res.homeStats.xg) ?? 0 : 0,
      my: res ? home ? res.homeStats : res.awayStats : null,
      goalieId: res ? home ? res.homeGoalie : res.awayGoalie : null,
      derby: getDerby(s.teams[g.home], s.teams[g.away]),
      after2: a2,
      myIds: res ? home ? res.homeDressed : res.awayDressed : [],
      rank: confRank(s, T),
      oppRank: confRank(s, opp)
    };
  }
  function resultTopics(c) {
    const { s, T, opp, P, res, score, won, diff } = c;
    if (!res) return [];
    const out = [];
    const line = (id) => res.lines[id];
    const gl = c.goalieId ? line(c.goalieId) : null;
    const hero = c.myIds.map((id) => ({ id, l: line(id) })).filter((x) => x.l && P[x.id] && !isGoalie(P[x.id])).sort((a, b) => b.l.goals * 2 + b.l.assists - (a.l.goals * 2 + a.l.assists))[0];
    const heroPts = hero ? hero.l.goals + hero.l.assists : 0;
    const series = c.g.seriesId != null ? s.playoffs?.series.find((x) => x.id === c.g.seriesId) : void 0;
    const sw = series ? series.high === T.id ? series.wins : [series.wins[1], series.wins[0]] : null;
    if (series && sw && series.done) {
      const weWon = series.winner === T.id;
      out.push({
        key: weWon ? "series-won" : "eliminated",
        main: true,
        w: 12,
        style: weWon ? "tv" : "sharp",
        q: () => weWon ? {
          topic: "\u0421\u0435\u0440\u0438\u044F \u0432\u044B\u0438\u0433\u0440\u0430\u043D\u0430",
          question: pick3([`\u0412\u044B \u043F\u0440\u043E\u0448\u043B\u0438 \xAB${opp.short}\xBB \u2014 ${sw[0]}:${sw[1]} \u0432 \u0441\u0435\u0440\u0438\u0438. \u0427\u0442\u043E \u0441\u0442\u0430\u043B\u043E \u043A\u043B\u044E\u0447\u043E\u043C?`, `\u0421\u0435\u0440\u0438\u044F \u0441 \xAB${opp.short}\xBB \u043F\u043E\u0437\u0430\u0434\u0438 (${sw[0]}:${sw[1]}). \u041D\u0430 \u0447\u0442\u043E \u0440\u0430\u0441\u0441\u0447\u0438\u0442\u044B\u0432\u0430\u0435\u0442\u0435 \u0434\u0430\u043B\u044C\u0448\u0435?`]),
          options: [
            opt2("character", "\u0425\u0430\u0440\u0430\u043A\u0442\u0435\u0440. \u042D\u0442\u0430 \u043A\u043E\u043C\u0430\u043D\u0434\u0430 \u0443\u043C\u0435\u0435\u0442 \u0442\u0435\u0440\u043F\u0435\u0442\u044C.", fx({ morale: 3, fans: 2 })),
            opt2("next", "\u0420\u0430\u0434\u043E\u0432\u0430\u0442\u044C\u0441\u044F \u0431\u0443\u0434\u0435\u043C \u043B\u0435\u0442\u043E\u043C. \u0412\u043F\u0435\u0440\u0435\u0434\u0438 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u0440\u0430\u0443\u043D\u0434.", fx({ morale: 1, board: 2 })),
            opt2("fans", "\u041D\u0430\u0448\u0438 \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 \u2014 \u0441\u0435\u0434\u044C\u043C\u043E\u0439 \u0438\u0433\u0440\u043E\u043A. \u042D\u0442\u0430 \u0441\u0435\u0440\u0438\u044F \u2014 \u0438\u0445.", fx({ morale: 1, fans: 4 }))
          ]
        } : {
          topic: "\u0412\u044B\u043B\u0435\u0442 \u0438\u0437 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444",
          question: pick3([`\u0421\u0435\u0437\u043E\u043D \u0434\u043B\u044F \xAB${T.short}\xBB \u043E\u043A\u043E\u043D\u0447\u0435\u043D (${sw[0]}:${sw[1]} \u0432 \u0441\u0435\u0440\u0438\u0438 \u0441 \xAB${opp.short}\xBB). \u0427\u0442\u043E \u043D\u0435 \u043F\u043E\u043B\u0443\u0447\u0438\u043B\u043E\u0441\u044C?`, `\u0412\u044B \u0443\u0441\u0442\u0443\u043F\u0438\u043B\u0438 \u0441\u0435\u0440\u0438\u044E \xAB${opp.short}\xBB. \u041E\u0441\u0442\u0430\u043D\u0435\u0442\u0435\u0441\u044C \u0443 \u0440\u0443\u043B\u044F \u043A\u043E\u043C\u0430\u043D\u0434\u044B?`]),
          options: [
            opt2("self", "\u041E\u0442\u0432\u0435\u0442\u0441\u0442\u0432\u0435\u043D\u043D\u043E\u0441\u0442\u044C \u043D\u0430 \u043C\u043D\u0435. \u0412\u044B\u0432\u043E\u0434\u044B \u0441\u0434\u0435\u043B\u0430\u044E \u044F \u043F\u0435\u0440\u0432\u044B\u043C.", fx({ morale: 2, board: -1, fans: 2 })),
            opt2("proud", "\u042F \u0433\u043E\u0440\u0436\u0443\u0441\u044C \u0440\u0435\u0431\u044F\u0442\u0430\u043C\u0438 \u2014 \u043E\u043D\u0438 \u043E\u0442\u0434\u0430\u043B\u0438 \u0432\u0441\u0451.", fx({ morale: 3, board: -1, fans: 1 })),
            opt2("changes", "\u042D\u0442\u043E\u0439 \u043A\u043E\u043C\u0430\u043D\u0434\u0435 \u043D\u0443\u0436\u043D\u044B \u043F\u0435\u0440\u0435\u043C\u0435\u043D\u044B. \u041B\u0435\u0442\u043E\u043C \u043E\u043D\u0438 \u0431\u0443\u0434\u0443\u0442.", fx({ morale: -3, board: 3, fans: 1 }))
          ]
        }
      });
    } else if (series && sw) {
      const [a, b] = sw;
      out.push({
        key: "playoff-game",
        main: true,
        w: 8,
        style: "analyst",
        q: () => ({
          topic: `\u041F\u043B\u0435\u0439-\u043E\u0444\u0444: ${a}:${b} \u0432 \u0441\u0435\u0440\u0438\u0438`,
          question: a > b ? pick3([`\u0421\u0447\u0451\u0442 \u0432 \u0441\u0435\u0440\u0438\u0438 ${a}:${b}. \u0427\u0435\u0433\u043E \u043D\u0435 \u0445\u0432\u0430\u0442\u0430\u0435\u0442, \u0447\u0442\u043E\u0431\u044B \u0437\u0430\u043A\u0440\u044B\u0442\u044C \xAB${opp.short}\xBB?`, `\u0412\u044B \u0432\u0435\u0434\u0451\u0442\u0435 ${a}:${b}. \u041D\u0435 \u0431\u043E\u0438\u0442\u0435\u0441\u044C \u0440\u0430\u0441\u0441\u043B\u0430\u0431\u0438\u0442\u044C\u0441\u044F?`]) : a < b ? pick3([`${a}:${b} \u0432 \u0441\u0435\u0440\u0438\u0438 \u2014 \u0432\u044B \u043D\u0430 \u0433\u0440\u0430\u043D\u0438. \u0427\u0435\u043C \u043E\u0442\u0432\u0435\u0442\u0438\u0442\u0435?`, `\xAB${opp.short}\xBB \u0432\u0435\u0434\u0451\u0442 ${b}:${a}. \u0411\u0443\u0434\u0443\u0442 \u043F\u0435\u0440\u0435\u0441\u0442\u0430\u043D\u043E\u0432\u043A\u0438?`]) : `\u0412 \u0441\u0435\u0440\u0438\u0438 ${a}:${b}. \u041A\u0442\u043E \u0441\u0435\u0439\u0447\u0430\u0441 \u043F\u0441\u0438\u0445\u043E\u043B\u043E\u0433\u0438\u0447\u0435\u0441\u043A\u0438 \u0441\u0438\u043B\u044C\u043D\u0435\u0435?`,
          options: a >= b ? [
            opt2("focus", "\u041D\u0438\u0447\u0435\u0433\u043E \u043D\u0435 \u0440\u0435\u0448\u0435\u043D\u043E. \u0421\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u043C\u0430\u0442\u0447 \u2014 \u0441\u0430\u043C\u044B\u0439 \u0432\u0430\u0436\u043D\u044B\u0439.", fx({ morale: 2, board: 1 })),
            opt2("confident", "\u041C\u044B \u0441\u0438\u043B\u044C\u043D\u0435\u0435 \u0438 \u0434\u043E\u043A\u0430\u0436\u0435\u043C \u044D\u0442\u043E.", fx({ morale: 3, fans: 2, board: -1, tag: "press:favorite" })),
            opt2("respect", `\xAB${opp.short}\xBB \u2014 \u0434\u043E\u0441\u0442\u043E\u0439\u043D\u044B\u0439 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A, \u0431\u0443\u0434\u0435\u0442 \u0442\u044F\u0436\u0435\u043B\u043E.`, fx({ morale: 1, fans: -1, board: 1 }))
          ] : [
            opt2("believe", "\u041C\u044B \u0435\u0449\u0451 \u043D\u0435 \u0441\u043A\u0430\u0437\u0430\u043B\u0438 \u043F\u043E\u0441\u043B\u0435\u0434\u043D\u0435\u0433\u043E \u0441\u043B\u043E\u0432\u0430.", fx({ morale: 3, fans: 2 })),
            opt2("changes", "\u041F\u0435\u0440\u0435\u0441\u0442\u0430\u043D\u043E\u0432\u043A\u0438 \u0431\u0443\u0434\u0443\u0442. \u041A\u0442\u043E-\u0442\u043E \u043D\u0435 \u0442\u044F\u043D\u0435\u0442 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444.", fx({ morale: -3, board: 2 })),
            opt2("calm", "\u0421\u0435\u0440\u0438\u044F \u0434\u043B\u0438\u043D\u043D\u0430\u044F. \u041F\u0430\u043D\u0438\u043A\u0438 \u043D\u0435\u0442.", fx({ morale: 1, board: 0, fans: -1 }))
          ]
        })
      });
    }
    if (!won && c.streak >= 3)
      out.push({
        key: "lose-streak",
        main: true,
        w: 9,
        style: "sharp",
        q: () => ({
          topic: "\u0421\u0435\u0440\u0438\u044F \u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u0439",
          question: pick3([
            `\xAB${T.short}\xBB \u043F\u0440\u043E\u0438\u0433\u0440\u0430\u043B ${c.streak} ${plural(c.streak, "\u043C\u0430\u0442\u0447", "\u043C\u0430\u0442\u0447\u0430", "\u043C\u0430\u0442\u0447\u0435\u0439")} \u043F\u043E\u0434\u0440\u044F\u0434 (${score} \u0441 \xAB${opp.short}\xBB). \u0412\u044B \u0447\u0443\u0432\u0441\u0442\u0432\u0443\u0435\u0442\u0435 \u0434\u0430\u0432\u043B\u0435\u043D\u0438\u0435 \u0440\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u0430?`,
            `${c.streak} ${plural(c.streak, "\u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u0435", "\u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u044F", "\u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u0439")} \u043F\u043E\u0434\u0440\u044F\u0434. \u042D\u0442\u043E \u043A\u0440\u0438\u0437\u0438\u0441?`,
            `\u0411\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 \u0443\u0436\u0435 \u0442\u0440\u0435\u0431\u0443\u044E\u0442 \u043F\u0435\u0440\u0435\u043C\u0435\u043D \u043F\u043E\u0441\u043B\u0435 ${c.streak} \u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u0439 \u043F\u043E\u0434\u0440\u044F\u0434. \u0427\u0442\u043E \u0441\u043A\u0430\u0436\u0435\u0442\u0435 \u0438\u043C?`
          ]),
          options: [
            opt2("blame-self", "\u0412\u0441\u044F \u043E\u0442\u0432\u0435\u0442\u0441\u0442\u0432\u0435\u043D\u043D\u043E\u0441\u0442\u044C \u043D\u0430 \u043C\u043D\u0435. \u041A\u043E\u043C\u0430\u043D\u0434\u0443 \u043D\u0435 \u0442\u0440\u043E\u0433\u0430\u0439\u0442\u0435.", fx({ morale: 3, board: -2, fans: 1 })),
            opt2("blame-players", "\u041D\u0435\u043A\u043E\u0442\u043E\u0440\u044B\u043C \u0438\u0433\u0440\u043E\u043A\u0430\u043C \u043F\u043E\u0440\u0430 \u0432\u0441\u043F\u043E\u043C\u043D\u0438\u0442\u044C, \u0437\u0430 \u043A\u0430\u043A\u043E\u0439 \u043A\u043B\u0443\u0431 \u043E\u043D\u0438 \u0438\u0433\u0440\u0430\u044E\u0442.", fx({ morale: -4, board: 2, fans: 2, tag: "press:blame" })),
            opt2("luck", "\u041F\u043E \u043C\u043E\u043C\u0435\u043D\u0442\u0430\u043C \u043C\u044B \u043D\u0435 \u0445\u0443\u0436\u0435. \u0426\u0438\u0444\u0440\u044B \u043D\u0430 \u043D\u0430\u0448\u0435\u0439 \u0441\u0442\u043E\u0440\u043E\u043D\u0435, \u0440\u0435\u0437\u0443\u043B\u044C\u0442\u0430\u0442 \u043F\u0440\u0438\u0434\u0451\u0442.", fx({ morale: 1, board: -1, fans: -2 }))
          ]
        })
      });
    if (gl && gl.goalsAgainst >= 5 && c.goalieId) {
      const id = c.goalieId, n = P[id]?.name ?? "\u0432\u0440\u0430\u0442\u0430\u0440\u044C";
      out.push({
        key: "goalie-bad",
        main: true,
        w: 8,
        style: "sharp",
        q: () => ({
          topic: "\u0412\u043E\u043F\u0440\u043E\u0441 \u043F\u043E \u0432\u0440\u0430\u0442\u0430\u0440\u044E",
          question: pick3([`${n} \u043F\u0440\u043E\u043F\u0443\u0441\u0442\u0438\u043B ${gl.goalsAgainst} \u0448\u0430\u0439\u0431. \u0411\u0443\u0434\u0443\u0442 \u043F\u0435\u0440\u0435\u043C\u0435\u043D\u044B \u0432 \u0432\u043E\u0440\u043E\u0442\u0430\u0445?`, `${gl.goalsAgainst} ${plural(gl.goalsAgainst, "\u0433\u043E\u043B", "\u0433\u043E\u043B\u0430", "\u0433\u043E\u043B\u043E\u0432")} \u0432 \u0432\u043E\u0440\u043E\u0442\u0430 ${lastName(P[id])}. \u0412\u0440\u0430\u0442\u0430\u0440\u044C \u2014 \u0433\u043B\u0430\u0432\u043D\u044B\u0439 \u0432\u0438\u043D\u043E\u0432\u0430\u0442\u044B\u0439?`]),
          options: [
            opt2("trust", `\u042F \u0434\u043E\u0432\u0435\u0440\u044F\u044E ${lastName(P[id])}. \u041E\u043D \u0432\u044B\u0442\u0430\u0449\u0438\u0442 \u043D\u0430\u043C \u0435\u0449\u0451 \u043D\u0435 \u043E\u0434\u0438\u043D \u043C\u0430\u0442\u0447.`, fx({ morale: 1, board: -1, fans: -1, playerId: id, playerMorale: 6 })),
            opt2("compete", "\u041A\u043E\u043D\u043A\u0443\u0440\u0435\u043D\u0446\u0438\u044F \u043E\u0442\u043A\u0440\u044B\u0442\u0430: \u0441\u044B\u0433\u0440\u0430\u0435\u0442 \u0442\u043E\u0442, \u043A\u0442\u043E \u043B\u0443\u0447\u0448\u0435 \u0433\u043E\u0442\u043E\u0432.", fx({ board: 2, fans: 1, playerId: id, playerMorale: -6 })),
            opt2("team", "\u0412\u0440\u0430\u0442\u0430\u0440\u044C \u043D\u0435 \u0432\u0438\u043D\u043E\u0432\u0430\u0442 \u2014 \u043C\u044B \u0431\u0440\u043E\u0441\u0438\u043B\u0438 \u0435\u0433\u043E \u0431\u0435\u0437 \u0437\u0430\u0449\u0438\u0442\u044B.", fx({ morale: 2, playerId: id, playerMorale: 3 }))
          ]
        })
      });
    }
    if (gl && gl.goalsAgainst === 0 && won && c.goalieId) {
      const id = c.goalieId;
      out.push({
        key: "shutout",
        main: true,
        w: 7,
        style: "tv",
        q: () => ({
          topic: "\u0421\u0443\u0445\u0430\u0440\u044C",
          question: pick3([`${P[id]?.name} \u2014 \xAB\u0441\u0443\u0445\u043E\u0439\xBB \u043C\u0430\u0442\u0447 (${gl.saves} ${plural(gl.saves, "\u0441\u0435\u0439\u0432", "\u0441\u0435\u0439\u0432\u0430", "\u0441\u0435\u0439\u0432\u043E\u0432")}). \u041B\u0443\u0447\u0448\u0438\u0439 \u0432\u0440\u0430\u0442\u0430\u0440\u044C \u043B\u0438\u0433\u0438?`, `\u041D\u043E\u043B\u044C \u0432 \u0433\u0440\u0430\u0444\u0435 \xAB\u043F\u0440\u043E\u043F\u0443\u0449\u0435\u043D\u043E\xBB. \u0427\u044C\u044F \u044D\u0442\u043E \u0437\u0430\u0441\u043B\u0443\u0433\u0430 \u2014 \u0432\u0440\u0430\u0442\u0430\u0440\u044F \u0438\u043B\u0438 \u043E\u0431\u043E\u0440\u043E\u043D\u044B?`]),
          options: [
            opt2("goalie", `${lastName(P[id])} \u0441\u0435\u0433\u043E\u0434\u043D\u044F \u0431\u044B\u043B \u0441\u0442\u0435\u043D\u043E\u0439. \u042D\u0442\u043E \u0435\u0433\u043E \u0432\u0435\u0447\u0435\u0440.`, fx({ fans: 1, playerId: id, playerMorale: 7 })),
            opt2("team", "\u0428\u0435\u0441\u0442\u044C \u0447\u0435\u043B\u043E\u0432\u0435\u043A \u0438\u0433\u0440\u0430\u043B\u0438 \u0432 \u043E\u0431\u043E\u0440\u043E\u043D\u0435. \u042D\u0442\u043E \u043A\u043E\u043C\u0430\u043D\u0434\u043D\u044B\u0439 \u043D\u043E\u043B\u044C.", fx({ morale: 3, playerId: id, playerMorale: 1 })),
            opt2("calm", "\u041D\u043E\u043B\u044C \u2014 \u043F\u0440\u0438\u044F\u0442\u043D\u043E, \u043D\u043E \u0437\u0430\u0432\u0442\u0440\u0430 \u043E\u043D \u043D\u0438\u0447\u0435\u0433\u043E \u043D\u0435 \u0437\u043D\u0430\u0447\u0438\u0442.", fx({ board: 1, playerId: id, playerMorale: -1 }))
          ]
        })
      });
    }
    if (c.derby)
      out.push({
        key: "derby",
        main: true,
        w: 7,
        style: "fan",
        q: () => ({
          topic: c.derby.title,
          question: won ? pick3([`\u041F\u043E\u0431\u0435\u0434\u0430 \u0432 \u043F\u0440\u0438\u043D\u0446\u0438\u043F\u0438\u0430\u043B\u044C\u043D\u043E\u043C \u043C\u0430\u0442\u0447\u0435 \u0441 \xAB${opp.short}\xBB (${score}). \u0427\u0442\u043E \u0441\u043A\u0430\u0436\u0435\u0442\u0435 \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0430\u043C?`, `${c.derby.title} \u0437\u0430 \u0432\u0430\u043C\u0438 (${score}). \u0413\u043E\u0440\u043E\u0434 \u0432\u0430\u0448?`]) : pick3([`\u041F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u0435 \u0432 \u043F\u0440\u0438\u043D\u0446\u0438\u043F\u0438\u0430\u043B\u044C\u043D\u043E\u043C \u043C\u0430\u0442\u0447\u0435 \u0441 \xAB${opp.short}\xBB (${score}). \u0411\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 \u0440\u0430\u0437\u043E\u0447\u0430\u0440\u043E\u0432\u0430\u043D\u044B.`, `${c.derby.title} \u043F\u0440\u043E\u0438\u0433\u0440\u0430\u043D\u043E. \u041A\u0430\u043A \u0431\u0443\u0434\u0435\u0442\u0435 \u0441\u043C\u043E\u0442\u0440\u0435\u0442\u044C \u0432 \u0433\u043B\u0430\u0437\u0430 \u0442\u0440\u0438\u0431\u0443\u043D\u0430\u043C?`]),
          options: won ? [
            opt2("fans", "\u042D\u0442\u0430 \u043F\u043E\u0431\u0435\u0434\u0430 \u2014 \u0434\u043B\u044F \u043D\u0430\u0448\u0438\u0445 \u0442\u0440\u0438\u0431\u0443\u043D. \u041E\u043D\u0438 \u043D\u0430\u0441 \u043D\u0435\u0441\u043B\u0438 \u0432\u0435\u0441\u044C \u0432\u0435\u0447\u0435\u0440!", fx({ morale: 2, board: 1, fans: 4 })),
            opt2("provoke", "\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u043C\u043D\u043E\u0433\u043E \u0433\u043E\u0432\u043E\u0440\u0438\u043B \u0434\u043E \u0438\u0433\u0440\u044B. \u041B\u0451\u0434 \u0432\u0441\u0451 \u0440\u0430\u0441\u0441\u0442\u0430\u0432\u0438\u043B \u043F\u043E \u043C\u0435\u0441\u0442\u0430\u043C.", fx({ morale: 3, board: -2, fans: 5, tag: `press:feud:${opp.id}` })),
            opt2("calm", "\u0412\u0441\u0435\u0433\u043E \u0434\u0432\u0430 \u043E\u0447\u043A\u0430. \u0414\u0435\u0440\u0431\u0438 \u0438\u043B\u0438 \u043D\u0435\u0442 \u2014 \u0437\u0430\u0432\u0442\u0440\u0430 \u043D\u043E\u0432\u044B\u0439 \u043C\u0430\u0442\u0447.", fx({ board: 2, fans: -1 }))
          ] : [
            opt2("sorry", "\u041C\u044B \u043F\u043E\u0434\u0432\u0435\u043B\u0438 \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u043E\u0432. \u0418\u0437\u0432\u0438\u043D\u044F\u0435\u043C\u0441\u044F \u0438 \u043E\u0442\u0432\u0435\u0442\u0438\u043C \u0432 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u0439 \u0432\u0441\u0442\u0440\u0435\u0447\u0435.", fx({ board: 1, fans: 2 })),
            opt2("refs", "\u0421\u0435\u0433\u043E\u0434\u043D\u044F \u0441 \u043D\u0430\u043C\u0438 \u0438\u0433\u0440\u0430\u043B\u0438 \u043D\u0435 \u0442\u043E\u043B\u044C\u043A\u043E \u0445\u043E\u043A\u043A\u0435\u0438\u0441\u0442\u044B \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430\u2026", fx({ morale: 2, board: -3, fans: 3, tag: "press:refs" })),
            opt2("calm", "\u041E\u0431\u044B\u0447\u043D\u044B\u0439 \u043C\u0430\u0442\u0447 \u0440\u0435\u0433\u0443\u043B\u044F\u0440\u043A\u0438. \u042D\u043C\u043E\u0446\u0438\u0438 \u043E\u0441\u0442\u0430\u0432\u0438\u043C \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0430\u043C.", fx({ morale: 1, board: 1, fans: -3 }))
          ]
        })
      });
    if (won && c.after2[0] < c.after2[1])
      out.push({
        key: "comeback",
        main: true,
        w: 7,
        style: "tv",
        q: () => ({
          topic: "\u041A\u0430\u043C\u0431\u044D\u043A",
          question: pick3([`\u041F\u043E\u0441\u043B\u0435 \u0434\u0432\u0443\u0445 \u043F\u0435\u0440\u0438\u043E\u0434\u043E\u0432 \u0432\u044B \u0443\u0441\u0442\u0443\u043F\u0430\u043B\u0438 ${c.after2[0]}:${c.after2[1]}, \u0430 \u0432\u044B\u0438\u0433\u0440\u0430\u043B\u0438 ${score}. \u0427\u0442\u043E \u0441\u043A\u0430\u0437\u0430\u043B\u0438 \u0432 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0435?`, `\u041E\u0442\u044B\u0433\u0440\u0430\u0442\u044C\u0441\u044F \u0432 \u0442\u0440\u0435\u0442\u044C\u0435\u043C \u043F\u0435\u0440\u0438\u043E\u0434\u0435 \u2014 \u044D\u0442\u043E \u0445\u0430\u0440\u0430\u043A\u0442\u0435\u0440 \u0438\u043B\u0438 \u0432\u0435\u0437\u0435\u043D\u0438\u0435?`]),
          options: [
            opt2("speech", "\u0411\u0435\u0437 \u043A\u0440\u0438\u043A\u0430. \u041D\u0430\u043F\u043E\u043C\u043D\u0438\u043B, \u043A\u0442\u043E \u043C\u044B \u0442\u0430\u043A\u0438\u0435.", fx({ morale: 3, fans: 1 })),
            opt2("tactics", "\u041F\u043E\u043C\u0435\u043D\u044F\u043B\u0438 \u0441\u0445\u0435\u043C\u0443 \u0432\u044B\u0445\u043E\u0434\u0430 \u0438\u0437 \u0437\u043E\u043D\u044B \u2014 \u0438 \u0432\u0441\u0451 \u043F\u043E\u0448\u043B\u043E.", fx({ morale: 1, board: 2 })),
            opt2("players", "\u042D\u0442\u043E \u0432\u0441\u0451 \u0440\u0435\u0431\u044F\u0442\u0430. \u0422\u0440\u0435\u043D\u0435\u0440 \u0442\u0443\u0442 \u043D\u0438 \u043F\u0440\u0438 \u0447\u0451\u043C.", fx({ morale: 4, board: -1 }))
          ]
        })
      });
    if (!won && c.after2[0] > c.after2[1])
      out.push({
        key: "collapse",
        main: true,
        w: 7,
        style: "sharp",
        q: () => ({
          topic: "\u0423\u043F\u0443\u0449\u0435\u043D\u043D\u0430\u044F \u043F\u043E\u0431\u0435\u0434\u0430",
          question: pick3([`\u0412\u0435\u043B\u0438 ${c.after2[0]}:${c.after2[1]} \u043F\u043E\u0441\u043B\u0435 \u0434\u0432\u0443\u0445 \u043F\u0435\u0440\u0438\u043E\u0434\u043E\u0432 \u0438 \u043F\u0440\u043E\u0438\u0433\u0440\u0430\u043B\u0438. \u041A\u0430\u043A \u0442\u0430\u043A\u043E\u0435 \u0432\u043E\u0437\u043C\u043E\u0436\u043D\u043E?`, `\u041F\u0440\u043E\u0432\u0430\u043B \u0432 \u0442\u0440\u0435\u0442\u044C\u0435\u043C \u043F\u0435\u0440\u0438\u043E\u0434\u0435. \u041A\u043E\u043C\u0430\u043D\u0434\u0435 \u043D\u0435 \u0445\u0432\u0430\u0442\u0430\u0435\u0442 \u0444\u0438\u0437\u0438\u043A\u0438 \u0438\u043B\u0438 \u0433\u043E\u043B\u043E\u0432\u044B?`]),
          options: [
            opt2("fitness", "\u0421\u0435\u043B\u0438 \xAB\u0444\u0438\u0437\u0438\u0447\u0435\u0441\u043A\u0438\xBB. \u0414\u043E\u0431\u0430\u0432\u0438\u043C \u043E\u0431\u044A\u0451\u043C\u0430 \u0432 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0438.", fx({ morale: -2, board: 2 })),
            opt2("mental", "\u0413\u043E\u043B\u043E\u0432\u0430. \u041D\u0430\u0447\u0430\u043B\u0438 \u0438\u0433\u0440\u0430\u0442\u044C \u043D\u0430 \u0443\u0434\u0435\u0440\u0436\u0430\u043D\u0438\u0435 \u2014 \u044D\u0442\u043E \u043C\u043E\u044F \u043E\u0448\u0438\u0431\u043A\u0430.", fx({ morale: 2, board: -1, fans: 1 })),
            opt2("angry", "\u041C\u043D\u0435 \u0441\u0442\u044B\u0434\u043D\u043E \u0437\u0430 \u0442\u0440\u0435\u0442\u0438\u0439 \u043F\u0435\u0440\u0438\u043E\u0434. \u0420\u0430\u0437\u0433\u043E\u0432\u043E\u0440 \u0431\u0443\u0434\u0435\u0442 \u0436\u0451\u0441\u0442\u043A\u0438\u0439.", fx({ morale: -3, fans: 3, board: 1, tag: "press:blame" }))
          ]
        })
      });
    if (hero && hero.l.goals >= 3) {
      const id = hero.id;
      out.push({
        key: "hattrick",
        main: true,
        w: 8,
        style: "tv",
        q: () => ({
          topic: "\u0425\u0435\u0442-\u0442\u0440\u0438\u043A",
          question: pick3([`${P[id].name} \u043E\u0444\u043E\u0440\u043C\u0438\u043B \u0445\u0435\u0442-\u0442\u0440\u0438\u043A! \u0428\u043B\u044F\u043F\u044B \u0435\u0449\u0451 \u043B\u0435\u0442\u044F\u0442 \u043D\u0430 \u043B\u0451\u0434. \u0412\u0430\u0448\u0438 \u0432\u043F\u0435\u0447\u0430\u0442\u043B\u0435\u043D\u0438\u044F?`, `\u0425\u0435\u0442-\u0442\u0440\u0438\u043A ${lastName(P[id])}. \u041E\u043D \u043B\u0443\u0447\u0448\u0438\u0439 \u0441\u043D\u0430\u0439\u043F\u0435\u0440 \u043B\u0438\u0433\u0438?`]),
          options: [
            opt2("praise", `${lastName(P[id])} \u2014 \u0441\u043D\u0430\u0439\u043F\u0435\u0440 \u043E\u0442 \u0431\u043E\u0433\u0430. \u042F \u0441\u0447\u0430\u0441\u0442\u043B\u0438\u0432, \u0447\u0442\u043E \u043E\u043D \u043D\u0430\u0448.`, fx({ fans: 2, playerId: id, playerMorale: 8, morale: -1 })),
            opt2("line", "\u0425\u0435\u0442-\u0442\u0440\u0438\u043A \u2014 \u044D\u0442\u043E \u0435\u0449\u0451 \u0438 \u043F\u0435\u0440\u0435\u0434\u0430\u0447\u0438 \u043F\u0430\u0440\u0442\u043D\u0451\u0440\u043E\u0432. \u041E\u0442\u043B\u0438\u0447\u043D\u0430\u044F \u0440\u0430\u0431\u043E\u0442\u0430 \u0437\u0432\u0435\u043D\u0430.", fx({ morale: 3, playerId: id, playerMorale: 2 })),
            opt2("more", "\u041E\u0442\u043B\u0438\u0447\u043D\u043E, \u043D\u043E \u0432 \u0437\u0430\u0449\u0438\u0442\u0435 \u0435\u043C\u0443 \u0435\u0449\u0451 \u0440\u0430\u0431\u043E\u0442\u0430\u0442\u044C \u0438 \u0440\u0430\u0431\u043E\u0442\u0430\u0442\u044C.", fx({ board: 1, playerId: id, playerMorale: -3 }))
          ]
        })
      });
    } else if (hero && heroPts >= 3) {
      const id = hero.id;
      out.push({
        key: "hero",
        main: true,
        w: 6,
        style: "tv",
        q: () => ({
          topic: "\u0413\u0435\u0440\u043E\u0439 \u043C\u0430\u0442\u0447\u0430",
          question: pick3([`${P[id].name} \u043D\u0430\u0431\u0440\u0430\u043B ${heroPts} ${plural(heroPts, "\u043E\u0447\u043A\u043E", "\u043E\u0447\u043A\u0430", "\u043E\u0447\u043A\u043E\u0432")} (${hero.l.goals}+${hero.l.assists}). \u042D\u0442\u043E \u0435\u0433\u043E \u043B\u0443\u0447\u0448\u0438\u0439 \u043C\u0430\u0442\u0447 \u0432 \u0441\u0435\u0437\u043E\u043D\u0435?`, `${heroPts} ${plural(heroPts, "\u043E\u0447\u043A\u043E", "\u043E\u0447\u043A\u0430", "\u043E\u0447\u043A\u043E\u0432")} ${lastName(P[id])} \u0437\u0430 \u0432\u0435\u0447\u0435\u0440. \u041E\u043D \u0437\u0430\u0441\u043B\u0443\u0436\u0438\u0432\u0430\u0435\u0442 \u0432\u044B\u0437\u043E\u0432\u0430 \u0432 \u0441\u0431\u043E\u0440\u043D\u0443\u044E?`]),
          options: [
            opt2("praise", `${lastName(P[id])} \u2014 \u0438\u0433\u0440\u043E\u043A \u0443\u0440\u043E\u0432\u043D\u044F \u0441\u0431\u043E\u0440\u043D\u043E\u0439. \u041E\u043D \u0437\u0430\u0441\u043B\u0443\u0436\u0438\u043B \u0432\u0441\u0435 \u043A\u043E\u043C\u043F\u043B\u0438\u043C\u0435\u043D\u0442\u044B.`, fx({ morale: -1, fans: 2, playerId: id, playerMorale: 7 })),
            opt2("team", "\u0415\u0433\u043E \u043E\u0447\u043A\u0438 \u2014 \u0437\u0430\u0441\u043B\u0443\u0433\u0430 \u0432\u0441\u0435\u0433\u043E \u0437\u0432\u0435\u043D\u0430 \u0438 \u0432\u0441\u0435\u0439 \u043A\u043E\u043C\u0430\u043D\u0434\u044B.", fx({ morale: 3, board: 1, playerId: id, playerMorale: 1 })),
            opt2("demand", "\u0425\u043E\u0440\u043E\u0448\u043E, \u043D\u043E \u043E\u0442 \u043D\u0435\u0433\u043E \u043C\u044B \u0436\u0434\u0451\u043C \u0442\u0430\u043A\u043E\u0433\u043E \u043A\u0430\u0436\u0434\u044B\u0439 \u0432\u0435\u0447\u0435\u0440.", fx({ board: 2, playerId: id, playerMorale: -3 }))
          ]
        })
      });
    }
    if (won && diff >= 3)
      out.push({
        key: "rout-win",
        main: true,
        w: 5,
        style: "fan",
        q: () => ({
          topic: "\u041A\u0440\u0443\u043F\u043D\u0430\u044F \u043F\u043E\u0431\u0435\u0434\u0430",
          question: pick3([`\u0420\u0430\u0437\u0433\u0440\u043E\u043C \xAB${opp.short}\xBB \u2014 ${score}. \u041D\u0435 \u0431\u043E\u0438\u0442\u0435\u0441\u044C \u0437\u0432\u0451\u0437\u0434\u043D\u043E\u0439 \u0431\u043E\u043B\u0435\u0437\u043D\u0438?`, `${score}! \u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u0432\u043E\u043E\u0431\u0449\u0435 \u0431\u044B\u043B \u043D\u0430 \u043B\u044C\u0434\u0443?`]),
          options: [
            opt2("praise", "\u0420\u0435\u0431\u044F\u0442\u0430 \u0437\u0430\u0441\u043B\u0443\u0436\u0438\u043B\u0438 \u043F\u043E\u0445\u0432\u0430\u043B\u0443. \u0422\u0430\u043A \u0438 \u0434\u043E\u043B\u0436\u0435\u043D \u0438\u0433\u0440\u0430\u0442\u044C \u043D\u0430\u0448 \u043A\u043B\u0443\u0431.", fx({ morale: 3, fans: 2 })),
            opt2("work", "\u0420\u0430\u043D\u043E \u0440\u0430\u0441\u0441\u043B\u0430\u0431\u043B\u044F\u0442\u044C\u0441\u044F. \u0420\u0430\u0437\u0431\u0435\u0440\u0451\u043C \u043E\u0448\u0438\u0431\u043A\u0438 \u2014 \u0438\u0445 \u0431\u044B\u043B\u043E \u043D\u0435\u043C\u0430\u043B\u043E.", fx({ morale: 1, board: 2 })),
            opt2("weak", "\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u0431\u044B\u043B \u043D\u0435 \u0432 \u043B\u0443\u0447\u0448\u0435\u043C \u0441\u043E\u0441\u0442\u043E\u044F\u043D\u0438\u0438, \u044D\u0442\u043E \u043D\u0435 \u043F\u043E\u043A\u0430\u0437\u0430\u0442\u0435\u043B\u044C.", fx({ morale: -1, board: 1, fans: -1 }))
          ]
        })
      });
    if (!won && diff <= -3)
      out.push({
        key: "rout-loss",
        main: true,
        w: 6,
        style: "sharp",
        q: () => ({
          topic: "\u0420\u0430\u0437\u0433\u0440\u043E\u043C\u043D\u043E\u0435 \u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u0435",
          question: pick3([`${score}. \u042D\u0442\u043E \u0445\u0443\u0434\u0448\u0438\u0439 \u043C\u0430\u0442\u0447 \u043A\u043E\u043C\u0430\u043D\u0434\u044B \u043F\u0440\u0438 \u0432\u0430\u0441?`, `\u0420\u0430\u0437\u0433\u0440\u043E\u043C \u043E\u0442 \xAB${opp.short}\xBB. \u0418\u0433\u0440\u043E\u043A\u0438 \u0441\u0434\u0430\u043B\u0438\u0441\u044C?`, `\u041F\u043E\u0441\u043B\u0435 ${score} \u043A\u0442\u043E-\u0442\u043E \u0434\u043E\u043B\u0436\u0435\u043D \u043E\u0442\u0432\u0435\u0442\u0438\u0442\u044C. \u041A\u0442\u043E?`]),
          options: [
            opt2("shame", "\u0421\u0442\u044B\u0434\u043D\u043E. \u041C\u044B \u0438\u0437\u0432\u0438\u043D\u044F\u0435\u043C\u0441\u044F \u043F\u0435\u0440\u0435\u0434 \u043A\u0430\u0436\u0434\u044B\u043C, \u043A\u0442\u043E \u0431\u044B\u043B \u043D\u0430 \u0442\u0440\u0438\u0431\u0443\u043D\u0435.", fx({ fans: 3, morale: -1 })),
            opt2("names", "\u041D\u0435\u043A\u043E\u0442\u043E\u0440\u044B\u0435 \u0441\u0435\u0433\u043E\u0434\u043D\u044F \u043F\u0440\u043E\u0441\u0442\u043E \u043E\u0442\u0431\u044B\u0432\u0430\u043B\u0438 \u043D\u043E\u043C\u0435\u0440. \u0421\u0434\u0435\u043B\u0430\u044E \u0432\u044B\u0432\u043E\u0434\u044B.", fx({ morale: -4, board: 2, fans: 2, tag: "press:blame" })),
            opt2("forget", "\u0422\u0430\u043A\u0438\u0435 \u043C\u0430\u0442\u0447\u0438 \u043D\u0430\u0434\u043E \u0431\u044B\u0441\u0442\u0440\u043E \u0437\u0430\u0431\u044B\u0442\u044C. \u041E\u0434\u043D\u043E \u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u0435 \u2014 \u043D\u0435 \u0442\u0440\u0430\u0433\u0435\u0434\u0438\u044F.", fx({ morale: 2, board: -2, fans: -2 }))
          ]
        })
      });
    if (res.ot || res.so)
      out.push(won ? {
        key: "ot-win",
        main: true,
        w: 4,
        style: "analyst",
        q: () => ({
          topic: "\u041D\u0435\u0440\u0432\u043D\u0430\u044F \u043A\u043E\u043D\u0446\u043E\u0432\u043A\u0430",
          question: pick3([`\u041F\u043E\u0431\u0435\u0434\u0430 ${res.so ? "\u043F\u043E \u0431\u0443\u043B\u043B\u0438\u0442\u0430\u043C" : "\u0432 \u043E\u0432\u0435\u0440\u0442\u0430\u0439\u043C\u0435"} \u043D\u0430\u0434 \xAB${opp.short}\xBB. \u041F\u043E\u0447\u0435\u043C\u0443 \u043D\u0435 \u0443\u0434\u0430\u043B\u043E\u0441\u044C \u0434\u043E\u0436\u0430\u0442\u044C \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430 \u0432 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u0435 \u0432\u0440\u0435\u043C\u044F?`, `${res.so ? "\u0411\u0443\u043B\u043B\u0438\u0442\u044B" : "\u041E\u0432\u0435\u0440\u0442\u0430\u0439\u043C"} \u2014 \u043B\u043E\u0442\u0435\u0440\u0435\u044F \u0438\u043B\u0438 \u043C\u0430\u0441\u0442\u0435\u0440\u0441\u0442\u0432\u043E?`]),
          options: [
            opt2("character", "\u0413\u043B\u0430\u0432\u043D\u043E\u0435 \u2014 \u0445\u0430\u0440\u0430\u043A\u0442\u0435\u0440. \u0422\u0430\u043A\u0438\u0435 \u043F\u043E\u0431\u0435\u0434\u044B \u0441\u043F\u043B\u0430\u0447\u0438\u0432\u0430\u044E\u0442 \u043A\u043E\u043C\u0430\u043D\u0434\u0443.", fx({ morale: 3, fans: 1 })),
            opt2("critical", "\u0422\u0435\u0440\u044F\u0442\u044C \u043E\u0447\u043A\u043E \u0432 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u0435 \u0432\u0440\u0435\u043C\u044F \u043D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E, \u0431\u0443\u0434\u0435\u043C \u0440\u0430\u0431\u043E\u0442\u0430\u0442\u044C.", fx({ morale: -1, board: 2 })),
            opt2("fans", "\u0417\u0440\u0438\u0442\u0435\u043B\u0438 \u043F\u043E\u043B\u0443\u0447\u0438\u043B\u0438 \u043D\u0430\u0441\u0442\u043E\u044F\u0449\u0438\u0439 \u0445\u043E\u043A\u043A\u0435\u0439 \u2014 \u0440\u0430\u0434\u0438 \u044D\u0442\u043E\u0433\u043E \u043C\u044B \u0438 \u0438\u0433\u0440\u0430\u0435\u043C.", fx({ morale: 1, board: -1, fans: 3 }))
          ]
        })
      } : {
        key: "ot-loss",
        main: true,
        w: 4,
        style: "analyst",
        q: () => ({
          topic: res.so ? "\u041F\u0440\u043E\u0438\u0433\u0440\u044B\u0448 \u043F\u043E \u0431\u0443\u043B\u043B\u0438\u0442\u0430\u043C" : "\u041F\u0440\u043E\u0438\u0433\u0440\u044B\u0448 \u0432 \u043E\u0432\u0435\u0440\u0442\u0430\u0439\u043C\u0435",
          question: pick3([`\u041E\u0434\u043D\u043E \u043E\u0447\u043A\u043E \u0438\u0437 \u0434\u0432\u0443\u0445 \u0432\u043E\u0437\u043C\u043E\u0436\u043D\u044B\u0445. \u0414\u043E\u0432\u043E\u043B\u044C\u043D\u044B \u0438\u043B\u0438 \u0440\u0430\u0441\u0441\u0442\u0440\u043E\u0435\u043D\u044B?`, `${res.so ? "\u0421\u0435\u0440\u0438\u044F \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432" : "\u041E\u0432\u0435\u0440\u0442\u0430\u0439\u043C"} \u0441\u043D\u043E\u0432\u0430 \u043D\u0435 \u0432\u0430\u0448. \u042D\u0442\u043E \u043F\u0441\u0438\u0445\u043E\u043B\u043E\u0433\u0438\u044F?`]),
          options: [
            opt2("point", "\u041E\u0447\u043A\u043E \u043D\u0430 \u0432\u044B\u0435\u0437\u0434\u0435 \u0443 \u0442\u0430\u043A\u043E\u0433\u043E \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430 \u2014 \u043D\u043E\u0440\u043C\u0430\u043B\u044C\u043D\u043E.", fx({ morale: 2, board: -1 })),
            opt2("angry", "\u0420\u0430\u0441\u0441\u0442\u0440\u043E\u0435\u043D. \u041C\u044B \u0434\u043E\u043B\u0436\u043D\u044B \u0431\u044B\u043B\u0438 \u0440\u0435\u0448\u0438\u0442\u044C \u0432\u0441\u0451 \u0432 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u0435 \u0432\u0440\u0435\u043C\u044F.", fx({ board: 1, fans: 1 })),
            opt2("so", res.so ? "\u0411\u0443\u0434\u0435\u043C \u0431\u043E\u043B\u044C\u0448\u0435 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0431\u0443\u043B\u043B\u0438\u0442\u044B. \u042D\u0442\u043E \u043F\u043E\u043F\u0440\u0430\u0432\u0438\u043C\u043E." : "\u0422\u0440\u0438 \u043D\u0430 \u0442\u0440\u0438 \u2014 \u043E\u0442\u0434\u0435\u043B\u044C\u043D\u044B\u0439 \u0432\u0438\u0434 \u0441\u043F\u043E\u0440\u0442\u0430. \u0411\u0443\u0434\u0435\u043C \u0443\u0447\u0438\u0442\u044C\u0441\u044F.", fx({ morale: 1, board: 1 }))
          ]
        })
      });
    if (!won && (c.my?.pim ?? 0) >= 14)
      out.push({
        key: "discipline",
        main: true,
        w: 5,
        style: "analyst",
        q: () => ({
          topic: "\u0414\u0438\u0441\u0446\u0438\u043F\u043B\u0438\u043D\u0430",
          question: pick3([`${c.my.pim} \u043C\u0438\u043D\u0443\u0442 \u0448\u0442\u0440\u0430\u0444\u0430 \u2014 \u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u0435 ${score}. \u042D\u0442\u043E \u043F\u0440\u043E\u0431\u043B\u0435\u043C\u0430 \u0434\u0438\u0441\u0446\u0438\u043F\u043B\u0438\u043D\u044B \u0438\u043B\u0438 \u0441\u0443\u0434\u0435\u0439\u0441\u0442\u0432\u0430?`, `\u0412\u044B \u0441\u043D\u043E\u0432\u0430 \u043F\u0440\u043E\u0438\u0433\u0440\u0430\u043B\u0438 \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0435 \u0448\u0442\u0440\u0430\u0444\u043D\u0438\u043A\u043E\u0432. \u041A\u0442\u043E \u0431\u0443\u0434\u0435\u0442 \u043D\u0430\u043A\u0430\u0437\u0430\u043D?`]),
          options: [
            opt2("discipline", "\u041D\u0430\u0448\u0430 \u0432\u0438\u043D\u0430. \u0413\u043B\u0443\u043F\u044B\u0435 \u0443\u0434\u0430\u043B\u0435\u043D\u0438\u044F \u2014 \u044D\u0442\u043E \u0442\u043E, \u0447\u0442\u043E \u043C\u044B \u043E\u0431\u044F\u0437\u0430\u043D\u044B \u0443\u0431\u0440\u0430\u0442\u044C.", fx({ morale: -1, board: 2 })),
            opt2("refs", "\u042F \u043F\u043E\u0441\u043C\u043E\u0442\u0440\u044E \u0432\u0438\u0434\u0435\u043E. \u0427\u0430\u0441\u0442\u044C \u0443\u0434\u0430\u043B\u0435\u043D\u0438\u0439 \u0432\u044B\u0437\u044B\u0432\u0430\u0435\u0442 \u0432\u043E\u043F\u0440\u043E\u0441\u044B.", fx({ morale: 2, board: -2, fans: 2, tag: "press:refs" })),
            opt2("style", "\u041C\u044B \u0438\u0433\u0440\u0430\u0435\u043C \u0436\u0451\u0441\u0442\u043A\u043E \u0438 \u043D\u0435 \u0438\u0437\u043C\u0435\u043D\u0438\u043C \u0441\u0432\u043E\u0435\u043C\u0443 \u0441\u0442\u0438\u043B\u044E.", fx({ morale: 2, board: -1, fans: 1 }))
          ]
        })
      });
    if (!won && c.myXg > c.oppXg + 0.8)
      out.push({
        key: "unlucky",
        main: true,
        w: 5,
        style: "analyst",
        q: () => ({
          topic: "\u041D\u0435 \u043F\u043E\u0432\u0435\u0437\u043B\u043E",
          question: pick3([`\u041F\u043E \u043C\u043E\u043C\u0435\u043D\u0442\u0430\u043C \u0432\u044B \u0431\u044B\u043B\u0438 \u043B\u0443\u0447\u0448\u0435 (xG ${c.myXg.toFixed(1)}:${c.oppXg.toFixed(1)}), \u043D\u043E \u043F\u0440\u043E\u0438\u0433\u0440\u0430\u043B\u0438 ${score}. \u0427\u0442\u043E \u043D\u0435 \u0442\u0430\u043A \u0441 \u0440\u0435\u0430\u043B\u0438\u0437\u0430\u0446\u0438\u0435\u0439?`, `${c.my?.shots ?? 0} ${plural(c.my?.shots ?? 0, "\u0431\u0440\u043E\u0441\u043E\u043A", "\u0431\u0440\u043E\u0441\u043A\u0430", "\u0431\u0440\u043E\u0441\u043A\u043E\u0432")} \u2014 \u0438 ${c.us} ${plural(c.us, "\u0433\u043E\u043B", "\u0433\u043E\u043B\u0430", "\u0433\u043E\u043B\u043E\u0432")}. \u041D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u043C \u043D\u0443\u0436\u0435\u043D \u043F\u0441\u0438\u0445\u043E\u043B\u043E\u0433?`]),
          options: [
            opt2("patience", "\u0415\u0441\u043B\u0438 \u043F\u0440\u043E\u0434\u043E\u043B\u0436\u0438\u043C \u0442\u0430\u043A \u0438\u0433\u0440\u0430\u0442\u044C \u2014 \u0448\u0430\u0439\u0431\u044B \u043F\u043E\u043B\u0435\u0442\u044F\u0442. \u042F \u0441\u043F\u043E\u043A\u043E\u0435\u043D.", fx({ morale: 2, fans: -1 })),
            opt2("finish", "\u041D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u0435 \u0434\u043E\u043B\u0436\u043D\u044B \u0437\u0430\u0431\u0438\u0432\u0430\u0442\u044C \u0442\u0430\u043A\u0438\u0435 \u043C\u043E\u043C\u0435\u043D\u0442\u044B. \u042D\u0442\u043E \u0438\u0445 \u0440\u0430\u0431\u043E\u0442\u0430.", fx({ morale: -2, board: 2, fans: 1 })),
            opt2("goalie", "\u041E\u0442\u0434\u0430\u0434\u0438\u043C \u0434\u043E\u043B\u0436\u043D\u043E\u0435 \u0432\u0440\u0430\u0442\u0430\u0440\u044E \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430 \u2014 \u043E\u043D \u0441\u0435\u0433\u043E\u0434\u043D\u044F \u0431\u044B\u043B \u0441\u0442\u0435\u043D\u043E\u0439.", fx({ morale: 1, board: 1 }))
          ]
        })
      });
    if (won && c.oppXg > c.myXg + 0.8)
      out.push({
        key: "lucky",
        main: true,
        w: 4,
        style: "sharp",
        q: () => ({
          topic: "\u041F\u043E\u0431\u0435\u0434\u0430 \u0432\u043E\u043F\u0440\u0435\u043A\u0438",
          question: pick3([`\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u0441\u043E\u0437\u0434\u0430\u043B \u0431\u043E\u043B\u044C\u0448\u0435 (xG ${c.myXg.toFixed(1)}:${c.oppXg.toFixed(1)}), \u043D\u043E \u043F\u043E\u0431\u0435\u0434\u0438\u043B\u0438 \u0432\u044B. \u041F\u043E\u0432\u0435\u0437\u043B\u043E?`, `\u0411\u0435\u0437 \u0432\u0440\u0430\u0442\u0430\u0440\u044F \u0432\u044B \u0431\u044B \u0441\u0435\u0433\u043E\u0434\u043D\u044F \u043F\u0440\u043E\u0438\u0433\u0440\u0430\u043B\u0438 \u043A\u0440\u0443\u043F\u043D\u043E. \u0421\u043E\u0433\u043B\u0430\u0441\u043D\u044B?`]),
          options: [
            opt2("goalie", "\u0412\u0440\u0430\u0442\u0430\u0440\u044C \u0432\u044B\u0438\u0433\u0440\u0430\u043B \u043D\u0430\u043C \u044D\u0442\u043E\u0442 \u043C\u0430\u0442\u0447 \u2014 \u043D\u0435 \u0441\u0442\u0435\u0441\u043D\u044F\u044E\u0441\u044C \u044D\u0442\u043E \u0441\u043A\u0430\u0437\u0430\u0442\u044C.", fx({ morale: 1, players: c.goalieId ? { [c.goalieId]: 5 } : void 0 })),
            opt2("efficient", "\u041C\u044B \u0431\u044B\u043B\u0438 \u044D\u0444\u0444\u0435\u043A\u0442\u0438\u0432\u043D\u0435\u0435. \u042D\u0442\u043E \u0442\u043E\u0436\u0435 \u043C\u0430\u0441\u0442\u0435\u0440\u0441\u0442\u0432\u043E.", fx({ morale: 2, fans: 1, board: -1 })),
            opt2("honest", "\u0427\u0435\u0441\u0442\u043D\u043E \u2014 \u043F\u043E\u0432\u0435\u0437\u043B\u043E. \u0422\u0430\u043A \u0438\u0433\u0440\u0430\u0442\u044C \u0434\u0430\u043B\u044C\u0448\u0435 \u043D\u0435\u043B\u044C\u0437\u044F.", fx({ morale: -1, board: 2 }))
          ]
        })
      });
    if (won && c.winStreak >= 4)
      out.push({
        key: "win-streak",
        main: true,
        w: 5,
        style: "tv",
        q: () => ({
          topic: "\u041F\u043E\u0431\u0435\u0434\u043D\u0430\u044F \u0441\u0435\u0440\u0438\u044F",
          question: pick3([`\u0423\u0436\u0435 ${c.winStreak} ${plural(c.winStreak, "\u043F\u043E\u0431\u0435\u0434\u0430", "\u043F\u043E\u0431\u0435\u0434\u044B", "\u043F\u043E\u0431\u0435\u0434")} \u043F\u043E\u0434\u0440\u044F\u0434. \u041C\u043E\u0436\u043D\u043E \u0433\u043E\u0432\u043E\u0440\u0438\u0442\u044C \u043E \xAB${T.short}\xBB \u043A\u0430\u043A \u043E \u0444\u0430\u0432\u043E\u0440\u0438\u0442\u0435?`, `\u0421\u0435\u0440\u0438\u044F \u0438\u0437 ${c.winStreak} \u043F\u043E\u0431\u0435\u0434. \u0412 \u0447\u0451\u043C \u0441\u0435\u043A\u0440\u0435\u0442?`]),
          options: [
            opt2("favorite", "\u0414\u0430, \u043C\u044B \u0445\u043E\u0442\u0438\u043C \u0432\u044B\u0438\u0433\u0440\u044B\u0432\u0430\u0442\u044C \u0432\u0441\u0451 \u0438 \u043D\u0435 \u043F\u0440\u044F\u0447\u0435\u043C\u0441\u044F.", fx({ morale: 2, board: 1, fans: 3, tag: "press:favorite" })),
            opt2("modest", "\u0424\u0430\u0432\u043E\u0440\u0438\u0442\u043E\u0432 \u043E\u043F\u0440\u0435\u0434\u0435\u043B\u044F\u0435\u0442 \u0432\u0435\u0441\u043D\u0430. \u041C\u044B \u043F\u0440\u043E\u0441\u0442\u043E \u0434\u0435\u043B\u0430\u0435\u043C \u0441\u0432\u043E\u044E \u0440\u0430\u0431\u043E\u0442\u0443.", fx({ morale: 1, board: 2 })),
            opt2("rest", "\u0421\u0435\u0440\u0438\u044F \u0440\u0430\u043D\u043E \u0438\u043B\u0438 \u043F\u043E\u0437\u0434\u043D\u043E \u043F\u0440\u0435\u0440\u0432\u0451\u0442\u0441\u044F \u2014 \u0432\u0430\u0436\u043D\u043E, \u043A\u0430\u043A \u043C\u044B \u043D\u0430 \u044D\u0442\u043E \u043E\u0442\u0432\u0435\u0442\u0438\u043C.", fx({ board: 1, fans: -1 }))
          ]
        })
      });
    if (c.my && c.my.ppChances >= 4 && c.my.ppGoals === 0 && !won)
      out.push({
        key: "pp-fail",
        main: true,
        w: 4,
        style: "analyst",
        q: () => ({
          topic: "\u0411\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u043E",
          question: `0 \u0438\u0437 ${c.my.ppChances} \u0432 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435. \u0427\u0442\u043E \u043F\u0440\u043E\u0438\u0441\u0445\u043E\u0434\u0438\u0442 \u0441\u043E \u0441\u043F\u0435\u0446\u0431\u0440\u0438\u0433\u0430\u0434\u0430\u043C\u0438?`,
          options: [
            opt2("change", "\u0411\u0443\u0434\u0435\u043C \u043C\u0435\u043D\u044F\u0442\u044C \u0441\u043E\u0441\u0442\u0430\u0432\u044B \u0431\u0440\u0438\u0433\u0430\u0434. \u041A\u0442\u043E-\u0442\u043E \u043F\u043E\u0442\u0435\u0440\u044F\u0435\u0442 \u043C\u0435\u0441\u0442\u043E.", fx({ morale: -1, board: 2 })),
            opt2("trust", "\u0421\u0445\u0435\u043C\u0430 \u0440\u0430\u0431\u043E\u0447\u0430\u044F, \u043F\u0440\u043E\u0441\u0442\u043E \u043D\u0435 \u0437\u0430\u043B\u0435\u0442\u0435\u043B\u043E. \u0414\u043E\u0432\u0435\u0440\u044F\u044E \u0440\u0435\u0431\u044F\u0442\u0430\u043C.", fx({ morale: 2, fans: -1 })),
            opt2("coach", "\u042D\u0442\u043E \u0432\u043E\u043F\u0440\u043E\u0441 \u043A \u0442\u0440\u0435\u043D\u0435\u0440\u0443 \u043F\u043E \u0441\u043F\u0435\u0446\u0431\u0440\u0438\u0433\u0430\u0434\u0430\u043C. \u0420\u0430\u0437\u0431\u0435\u0440\u0451\u043C\u0441\u044F.", fx({ morale: 1, board: 0 }))
          ]
        })
      });
    if (c.my && c.my.ppGoals >= 2)
      out.push({
        key: "pp-hot",
        main: true,
        w: 3,
        style: "tv",
        q: () => ({
          topic: "\u0411\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u043E",
          question: `${c.my.ppGoals} ${plural(c.my.ppGoals, "\u0433\u043E\u043B", "\u0433\u043E\u043B\u0430", "\u0433\u043E\u043B\u043E\u0432")} \u0432 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0435. \u042D\u0442\u043E \u043B\u0443\u0447\u0448\u0430\u044F \u0431\u0440\u0438\u0433\u0430\u0434\u0430 \u043B\u0438\u0433\u0438?`,
          options: [
            opt2("yes", "\u041C\u044B \u043C\u043D\u043E\u0433\u043E \u043D\u0430\u0434 \u044D\u0442\u0438\u043C \u0440\u0430\u0431\u043E\u0442\u0430\u043B\u0438 \u2014 \u043F\u0440\u0438\u044F\u0442\u043D\u043E \u0432\u0438\u0434\u0435\u0442\u044C \u0440\u0435\u0437\u0443\u043B\u044C\u0442\u0430\u0442.", fx({ morale: 2, fans: 1 })),
            opt2("humble", "\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u0434\u0430\u0432\u0430\u043B \u043D\u0430\u043C \u0448\u0430\u043D\u0441\u044B. \u0412 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u0440\u0430\u0437 \u0442\u0430\u043A \u043D\u0435 \u0431\u0443\u0434\u0435\u0442.", fx({ board: 1 })),
            opt2("pk", "\u041B\u0443\u0447\u0448\u0435 \u0441\u043F\u0440\u043E\u0441\u0438\u0442\u0435 \u043F\u0440\u043E \u043C\u0435\u043D\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u043E \u2014 \u0442\u0430\u043C \u0440\u0430\u0431\u043E\u0442\u044B \u0431\u043E\u043B\u044C\u0448\u0435.", fx({ morale: 1, board: 1 }))
          ]
        })
      });
    out.push(won ? {
      key: "win",
      main: true,
      w: 1,
      q: () => ({
        topic: "\u041F\u043E\u0441\u043B\u0435 \u043F\u043E\u0431\u0435\u0434\u044B",
        question: pick3([`\u041F\u043E\u0431\u0435\u0434\u0430 \u043D\u0430\u0434 \xAB${opp.short}\xBB \u2014 ${score}. \u0414\u043E\u0432\u043E\u043B\u044C\u043D\u044B \u0438\u0433\u0440\u043E\u0439 \u043A\u043E\u043C\u0430\u043D\u0434\u044B?`, `${score} \u0441 \xAB${opp.short}\xBB. \u0427\u0442\u043E \u043F\u043E\u043D\u0440\u0430\u0432\u0438\u043B\u043E\u0441\u044C \u0431\u043E\u043B\u044C\u0448\u0435 \u0432\u0441\u0435\u0433\u043E?`, `\u0414\u0432\u0430 \u043E\u0447\u043A\u0430 \u0432 \u043A\u043E\u043F\u0438\u043B\u043A\u0435. \u041A\u0430\u043A\u043E\u0439 \u044D\u043F\u0438\u0437\u043E\u0434 \u0441\u0442\u0430\u043B \u043F\u0435\u0440\u0435\u043B\u043E\u043C\u043D\u044B\u043C?`]),
        options: [
          opt2("happy", "\u0414\u0430. \u041F\u043B\u0430\u043D \u043D\u0430 \u0438\u0433\u0440\u0443 \u0432\u044B\u043F\u043E\u043B\u043D\u0435\u043D, \u0440\u0435\u0431\u044F\u0442\u0430 \u043C\u043E\u043B\u043E\u0434\u0446\u044B.", fx({ morale: 2, board: 1, fans: 1 })),
          opt2("more", "\u0420\u0435\u0437\u0443\u043B\u044C\u0442\u0430\u0442 \u0435\u0441\u0442\u044C, \u0438\u0433\u0440\u044B \u043F\u043E\u043A\u0430 \u043D\u0435\u0442. \u0411\u0443\u0434\u0435\u043C \u043F\u0440\u0438\u0431\u0430\u0432\u043B\u044F\u0442\u044C.", fx({ board: 2 })),
          opt2("fans", "\u0421\u043F\u0430\u0441\u0438\u0431\u043E \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0430\u043C \u2014 \u0441 \u0442\u0430\u043A\u043E\u0439 \u043F\u043E\u0434\u0434\u0435\u0440\u0436\u043A\u043E\u0439 \u043F\u0440\u043E\u0438\u0433\u0440\u044B\u0432\u0430\u0442\u044C \u043D\u0435\u043B\u044C\u0437\u044F.", fx({ morale: 1, fans: 3 }))
        ]
      })
    } : {
      key: "loss",
      main: true,
      w: 1,
      q: () => ({
        topic: "\u041F\u043E\u0441\u043B\u0435 \u043F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u044F",
        question: pick3([`\u041F\u043E\u0440\u0430\u0436\u0435\u043D\u0438\u0435 \u043E\u0442 \xAB${opp.short}\xBB \u2014 ${score}. \u0412 \u0447\u0451\u043C \u043F\u0440\u0438\u0447\u0438\u043D\u0430?`, `${score}. \u0427\u0435\u0433\u043E \u043D\u0435 \u0445\u0432\u0430\u0442\u0438\u043B\u043E \u0441\u0435\u0433\u043E\u0434\u043D\u044F?`, `\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u0431\u044B\u043B \u0431\u044B\u0441\u0442\u0440\u0435\u0435 \u0432\u043E \u0432\u0441\u0451\u043C. \u0421\u043E\u0433\u043B\u0430\u0441\u043D\u044B?`]),
        options: [
          opt2("self", "\u042F \u043D\u0435\u043F\u0440\u0430\u0432\u0438\u043B\u044C\u043D\u043E \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u0438\u043B \u043A\u043E\u043C\u0430\u043D\u0434\u0443. \u0418\u0441\u043F\u0440\u0430\u0432\u0438\u043C.", fx({ morale: 2, board: -1, fans: 1 })),
          opt2("effort", "\u041D\u0435 \u0445\u0432\u0430\u0442\u0438\u043B\u043E \u0441\u0430\u043C\u043E\u043E\u0442\u0434\u0430\u0447\u0438. \u042D\u0442\u043E \u043D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E.", fx({ morale: -3, board: 2, fans: 2 })),
          opt2("long", "\u0421\u0435\u0437\u043E\u043D \u0434\u043B\u0438\u043D\u043D\u044B\u0439. \u0421\u0434\u0435\u043B\u0430\u0435\u043C \u0432\u044B\u0432\u043E\u0434\u044B \u0431\u0435\u0437 \u043F\u0430\u043D\u0438\u043A\u0438.", fx({ morale: 1, board: 1, fans: -1 }))
        ]
      })
    });
    return out;
  }
  function contextTopics(c) {
    const { s, T, P, res, opp } = c;
    const out = [];
    const mine = T.players.map((id) => P[id]).filter((p) => p && !p.inVhl);
    const byOvr2 = [...mine].filter((p) => !isGoalie(p)).sort((a, b) => b.overall - a.overall);
    const top8 = new Set(byOvr2.slice(0, 8).map((p) => p.id));
    const local = REPORTERS.find((r) => r.style === "local");
    local.outlet = `\xAB\u0412\u0435\u0447\u0435\u0440\u043D\u0438\u0439 ${T.city}\xBB`;
    if (recalled(s, "press:refs", 10) !== null)
      out.push({
        key: "fu-refs",
        main: false,
        w: 6,
        style: "sharp",
        q: () => {
          remember(s, "press:refs-done");
          delete roomMemory(s).tags["press:refs"];
          return {
            topic: "\u0421\u043B\u043E\u0432\u0430 \u043E \u0441\u0443\u0434\u044C\u044F\u0445",
            question: `\u0414\u0438\u0441\u0446\u0438\u043F\u043B\u0438\u043D\u0430\u0440\u043D\u044B\u0439 \u043A\u043E\u043C\u0438\u0442\u0435\u0442 ${LG()} \u0438\u0437\u0443\u0447\u0430\u0435\u0442 \u0432\u0430\u0448\u0438 \u0441\u043B\u043E\u0432\u0430 \u043E \u0441\u0443\u0434\u0435\u0439\u0441\u0442\u0432\u0435. \u0413\u043E\u0442\u043E\u0432\u044B \u0438\u0437\u0432\u0438\u043D\u0438\u0442\u044C\u0441\u044F?`,
            options: [
              opt2("fine", "\u0417\u0430\u043F\u043B\u0430\u0447\u0443 \u0448\u0442\u0440\u0430\u0444, \u043D\u043E \u043E\u0442 \u0441\u043B\u043E\u0432 \u043D\u0435 \u043E\u0442\u043A\u0430\u0436\u0443\u0441\u044C.", fx({ fans: 2, board: -2, budget: -1e6 })),
              opt2("sorry", "\u0421\u043A\u0430\u0437\u0430\u043B \u043D\u0430 \u044D\u043C\u043E\u0446\u0438\u044F\u0445. \u041F\u0440\u0438\u043D\u043E\u0448\u0443 \u0438\u0437\u0432\u0438\u043D\u0435\u043D\u0438\u044F \u0430\u0440\u0431\u0438\u0442\u0440\u0430\u043C.", fx({ fans: -1, board: 1, budget: -3e5 })),
              opt2("silent", "\u041A\u043E\u043C\u043C\u0435\u043D\u0442\u0438\u0440\u043E\u0432\u0430\u0442\u044C \u0440\u0430\u0431\u043E\u0442\u0443 \u043A\u043E\u043C\u0438\u0442\u0435\u0442\u0430 \u043D\u0435 \u0431\u0443\u0434\u0443.", fx({ board: -1, budget: -6e5 }))
            ]
          };
        }
      });
    if (recalled(s, "press:favorite", 30) !== null && c.streak >= 2)
      out.push({
        key: "fu-favorite",
        main: false,
        w: 6,
        style: "sharp",
        q: () => {
          delete roomMemory(s).tags["press:favorite"];
          return {
            topic: "\u0424\u0430\u0432\u043E\u0440\u0438\u0442?",
            question: "\u041D\u0435 \u0442\u0430\u043A \u0434\u0430\u0432\u043D\u043E \u0432\u044B \u043D\u0430\u0437\u044B\u0432\u0430\u043B\u0438 \u043A\u043E\u043C\u0430\u043D\u0434\u0443 \u0444\u0430\u0432\u043E\u0440\u0438\u0442\u043E\u043C. \u041D\u0435 \u043F\u043E\u0442\u043E\u0440\u043E\u043F\u0438\u043B\u0438\u0441\u044C?",
            options: [
              opt2("stand", "\u041D\u0435 \u043F\u043E\u0442\u043E\u0440\u043E\u043F\u0438\u043B\u0441\u044F. \u0421\u0438\u043B\u044C\u043D\u044B\u0435 \u043A\u043E\u043C\u0430\u043D\u0434\u044B \u0442\u043E\u0436\u0435 \u043F\u0440\u043E\u0438\u0433\u0440\u044B\u0432\u0430\u044E\u0442.", fx({ morale: 2, fans: 1, board: -1 })),
              opt2("wrong", "\u041F\u0440\u0438\u0437\u043D\u0430\u044E, \u0441\u043A\u0430\u0437\u0430\u043B \u043B\u0438\u0448\u043D\u0435\u0435. \u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u043D\u0430\u0434\u043E \u0438\u0433\u0440\u0430\u0442\u044C.", fx({ board: 1, fans: -1 })),
              opt2("joke", "\u0424\u0430\u0432\u043E\u0440\u0438\u0442 \u2014 \u044D\u0442\u043E \u0442\u043E\u0442, \u043A\u0442\u043E \u0432\u044B\u0438\u0433\u0440\u044B\u0432\u0430\u0435\u0442 \u0432 \u0430\u043F\u0440\u0435\u043B\u0435. \u0415\u0449\u0451 \u043D\u0435 \u0430\u043F\u0440\u0435\u043B\u044C.", fx({ morale: 1, fans: 1 }))
            ]
          };
        }
      });
    if (recalled(s, "press:blame", 14) !== null)
      out.push({
        key: "fu-blame",
        main: false,
        w: 4,
        style: "analyst",
        q: () => {
          delete roomMemory(s).tags["press:blame"];
          return {
            topic: "\u041A\u0440\u0438\u0442\u0438\u043A\u0430 \u0438\u0433\u0440\u043E\u043A\u043E\u0432",
            question: "\u041F\u043E\u0441\u043B\u0435 \u0432\u0430\u0448\u0435\u0439 \u043F\u0443\u0431\u043B\u0438\u0447\u043D\u043E\u0439 \u043A\u0440\u0438\u0442\u0438\u043A\u0438 \u0433\u043E\u0432\u043E\u0440\u044F\u0442, \u0447\u0442\u043E \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0430 \u043E\u0431\u0438\u0434\u0435\u043B\u0430\u0441\u044C. \u042D\u0442\u043E \u0442\u0430\u043A?",
            options: [
              opt2("fine", "\u041F\u0440\u043E\u0444\u0435\u0441\u0441\u0438\u043E\u043D\u0430\u043B\u044B \u0443\u043C\u0435\u044E\u0442 \u0441\u043B\u044B\u0448\u0430\u0442\u044C \u043A\u0440\u0438\u0442\u0438\u043A\u0443. \u041E\u0431\u0438\u0434 \u043D\u0435\u0442.", fx({ board: 1, morale: -1 })),
              opt2("sorry", "\u041C\u043E\u0436\u0435\u0442, \u0441\u0442\u043E\u0438\u043B\u043E \u0441\u043A\u0430\u0437\u0430\u0442\u044C \u044D\u0442\u043E \u0432 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0435, \u0430 \u043D\u0435 \u0437\u0434\u0435\u0441\u044C.", fx({ morale: 3, board: -1 })),
              opt2("more", "\u0415\u0441\u043B\u0438 \u043A\u0442\u043E-\u0442\u043E \u043E\u0431\u0438\u0434\u0435\u043B\u0441\u044F \u2014 \u0437\u043D\u0430\u0447\u0438\u0442, \u044F \u043F\u043E\u043F\u0430\u043B \u0432 \u0442\u043E\u0447\u043A\u0443.", fx({ morale: -3, board: 1, fans: 2 }))
            ]
          };
        }
      });
    if (recalled(s, "skip", 10) !== null)
      out.push({
        key: "fu-skip",
        main: false,
        w: 4,
        style: "local",
        q: () => {
          delete roomMemory(s).tags["skip"];
          return {
            topic: "\u041F\u0440\u043E\u043F\u0443\u0441\u043A \u043F\u0440\u0435\u0441\u0441-\u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438",
            question: "\u0412 \u043F\u0440\u043E\u0448\u043B\u044B\u0439 \u0440\u0430\u0437 \u0432\u044B \u043D\u0435 \u0432\u044B\u0448\u043B\u0438 \u043A \u043F\u0440\u0435\u0441\u0441\u0435. \u0411\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 \u0445\u043E\u0442\u044F\u0442 \u0441\u043B\u044B\u0448\u0430\u0442\u044C \u0442\u0440\u0435\u043D\u0435\u0440\u0430. \u041F\u043E\u0447\u0435\u043C\u0443?",
            options: [
              opt2("sorry", "\u0411\u044B\u043B \u043D\u0435\u043F\u0440\u0430\u0432. \u0422\u0430\u043A\u043E\u0433\u043E \u0431\u043E\u043B\u044C\u0448\u0435 \u043D\u0435 \u043F\u043E\u0432\u0442\u043E\u0440\u0438\u0442\u0441\u044F.", fx({ fans: 2 })),
              opt2("busy", "\u0411\u044B\u043B \u043D\u0443\u0436\u043D\u0435\u0435 \u0432 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0435.", fx({ morale: 2, fans: -1 })),
              opt2("rude", "\u042F \u0442\u0440\u0435\u043D\u0435\u0440, \u0430 \u043D\u0435 \u0448\u043E\u0443\u043C\u0435\u043D.", fx({ fans: -3, board: -1, morale: 1 }))
            ]
          };
        }
      });
    for (const t of recalledAll(s, "press:feud:", 40)) {
      if (t.slice(11) !== opp.id) continue;
      out.push({
        key: "fu-feud",
        main: false,
        w: 5,
        style: "fan",
        q: () => ({
          topic: "\u041F\u0435\u0440\u0435\u043F\u0430\u043B\u043A\u0430 \u0441 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u043E\u043C",
          question: `\u041F\u043E\u0441\u043B\u0435 \u043F\u0440\u043E\u0448\u043B\u043E\u0439 \u0432\u0441\u0442\u0440\u0435\u0447\u0438 \u0442\u0440\u0435\u043D\u0435\u0440 \xAB${opp.short}\xBB \u043E\u0442\u0432\u0435\u0442\u0438\u043B \u043D\u0430 \u0432\u0430\u0448\u0438 \u0441\u043B\u043E\u0432\u0430: \xAB\u041F\u0443\u0441\u0442\u044C \u0441\u043D\u0430\u0447\u0430\u043B\u0430 \u0432\u044B\u0438\u0433\u0440\u0430\u0435\u0442 \u0447\u0442\u043E-\u043D\u0438\u0431\u0443\u0434\u044C\xBB. \u0412\u0430\u0448 \u043E\u0442\u0432\u0435\u0442?`,
          options: [
            opt2("fire", "\u041F\u043E\u0441\u043C\u043E\u0442\u0440\u0438\u043C, \u043A\u0442\u043E \u0431\u0443\u0434\u0435\u0442 \u0441\u043C\u0435\u044F\u0442\u044C\u0441\u044F \u043F\u043E\u0441\u043B\u0435\u0434\u043D\u0438\u043C.", fx({ morale: 2, fans: 3, board: -2 })),
            opt2("peace", "\u0423\u0432\u0430\u0436\u0430\u044E \u043A\u043E\u043B\u043B\u0435\u0433\u0443. \u041F\u0443\u0441\u0442\u044C \u0433\u043E\u0432\u043E\u0440\u0438\u0442 \u043B\u0451\u0434.", fx({ board: 2, fans: -1 })),
            opt2("joke", "\u041F\u0435\u0440\u0435\u0434\u0430\u0439\u0442\u0435 \u0435\u043C\u0443 \u043F\u0440\u0438\u0432\u0435\u0442 \u0438 \u043F\u043E\u0436\u0435\u043B\u0430\u043D\u0438\u044F \u0437\u0434\u043E\u0440\u043E\u0432\u044C\u044F.", fx({ fans: 2 }))
          ]
        })
      });
    }
    const broken = recalledAll(s, "broken:", 20).map((t) => P[t.slice(7)]).find((p) => p && p.teamId === T.id);
    if (broken)
      out.push({
        key: "fu-broken",
        main: false,
        w: 5,
        style: "sharp",
        q: () => ({
          topic: "\u041D\u0435\u0432\u044B\u043F\u043E\u043B\u043D\u0435\u043D\u043D\u043E\u0435 \u043E\u0431\u0435\u0449\u0430\u043D\u0438\u0435",
          question: `\u0413\u043E\u0432\u043E\u0440\u044F\u0442, \u0432\u044B \u043E\u0431\u0435\u0449\u0430\u043B\u0438 ${broken.name} \u0431\u043E\u043B\u044C\u0448\u0435, \u0447\u0435\u043C \u0434\u0430\u043B\u0438. \u0412\u0430\u043C \u043C\u043E\u0436\u043D\u043E \u0432\u0435\u0440\u0438\u0442\u044C \u043D\u0430 \u0441\u043B\u043E\u0432\u043E?`,
          options: [
            opt2("fix", "\u0421\u0438\u0442\u0443\u0430\u0446\u0438\u044F \u0438\u0437\u043C\u0435\u043D\u0438\u043B\u0430\u0441\u044C. \u042F \u043F\u043E\u0433\u043E\u0432\u043E\u0440\u044E \u0441 \u0438\u0433\u0440\u043E\u043A\u043E\u043C \u0438 \u0432\u0441\u0451 \u0438\u0441\u043F\u0440\u0430\u0432\u043B\u044E.", fx({ playerId: broken.id, playerMorale: 4, board: -1 })),
            opt2("form", "\u042F \u043D\u0438\u0447\u0435\u0433\u043E \u043D\u0435 \u0434\u043E\u043B\u0436\u0435\u043D \u0438\u0433\u0440\u043E\u043A\u0443, \u043A\u043E\u0442\u043E\u0440\u044B\u0439 \u043D\u0435 \u0432 \u0444\u043E\u0440\u043C\u0435.", fx({ playerId: broken.id, playerMorale: -6, morale: -1, board: 1 })),
            opt2("none", "\u0420\u0430\u0437\u0433\u043E\u0432\u043E\u0440\u044B \u0432 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0435 \u043E\u0441\u0442\u0430\u044E\u0442\u0441\u044F \u0432 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0435.", fx({ morale: -1 }))
          ]
        })
      });
    const promise = (s.roomPromises ?? []).find((x) => P[x.playerId]?.teamId === T.id && x.kind !== "scratch");
    if (promise)
      out.push({
        key: "fu-promise",
        main: false,
        w: 2.5,
        style: "analyst",
        q: () => ({
          topic: "\u041E\u0431\u0435\u0449\u0430\u043D\u0438\u0435 \u0438\u0433\u0440\u043E\u043A\u0443",
          question: `\u0425\u043E\u0434\u044F\u0442 \u0441\u043B\u0443\u0445\u0438 \u043E \u0432\u0430\u0448\u0435\u043C \u043E\u0431\u0435\u0449\u0430\u043D\u0438\u0438 (${promiseLabel(s, promise)}). \u041F\u043E\u0434\u0442\u0432\u0435\u0440\u0436\u0434\u0430\u0435\u0442\u0435?`,
          options: [
            opt2("word", "\u0421\u043B\u043E\u0432\u043E \u0442\u0440\u0435\u043D\u0435\u0440\u0430 \u2014 \u0437\u0430\u043A\u043E\u043D. \u0417\u043D\u0430\u0447\u0438\u0442, \u0442\u0430\u043A \u0438 \u0431\u0443\u0434\u0435\u0442.", fx({ playerId: promise.playerId, playerMorale: 3, morale: -1 })),
            opt2("form", "\u0412\u0441\u0451 \u0440\u0435\u0448\u0430\u0435\u0442 \u0444\u043E\u0440\u043C\u0430. \u041E\u0431\u0435\u0449\u0430\u043D\u0438\u0439 \u043D\u0438\u043A\u043E\u043C\u0443 \u043D\u0435 \u0440\u0430\u0437\u0434\u0430\u044E.", fx({ playerId: promise.playerId, playerMorale: -4, morale: 1, board: 1 })),
            opt2("none", "\u041D\u0430\u0448\u0438 \u0440\u0430\u0437\u0433\u043E\u0432\u043E\u0440\u044B \u0441 \u0438\u0433\u0440\u043E\u043A\u0430\u043C\u0438 \u2014 \u043D\u0435 \u0434\u043B\u044F \u043F\u0440\u0435\u0441\u0441\u044B.", fx({}))
          ]
        })
      });
    const fightDay = roomMemory(s).cool["conflict-fight"];
    if (fightDay !== void 0 && s.day - fightDay <= 6)
      out.push({
        key: "fu-fight",
        main: false,
        w: 3,
        style: "fan",
        q: () => ({
          topic: "\u0421\u043B\u0443\u0445\u0438 \u0438\u0437 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0438",
          question: "\u0413\u043E\u0432\u043E\u0440\u044F\u0442, \u043D\u0430 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0435 \u0434\u0435\u043B\u043E \u0434\u043E\u0448\u043B\u043E \u0434\u043E \u0434\u0440\u0430\u043A\u0438. \u0427\u0442\u043E \u043F\u0440\u043E\u0438\u0441\u0445\u043E\u0434\u0438\u0442 \u0432 \u043A\u043E\u043B\u043B\u0435\u043A\u0442\u0438\u0432\u0435?",
          options: [
            opt2("work", "\u0420\u0430\u0431\u043E\u0447\u0438\u0435 \u043C\u043E\u043C\u0435\u043D\u0442\u044B. \u0417\u043D\u0430\u0447\u0438\u0442, \u0440\u0435\u0431\u044F\u0442\u0430\u043C \u043D\u0435 \u0432\u0441\u0451 \u0440\u0430\u0432\u043D\u043E.", fx({ morale: 1, fans: 1 })),
            opt2("punished", "\u0412\u0438\u043D\u043E\u0432\u043D\u044B\u0435 \u043D\u0430\u043A\u0430\u0437\u0430\u043D\u044B, \u0432\u043E\u043F\u0440\u043E\u0441 \u0437\u0430\u043A\u0440\u044B\u0442.", fx({ board: 1, morale: -1 })),
            opt2("deny", "\u041D\u0438\u0447\u0435\u0433\u043E \u0442\u0430\u043A\u043E\u0433\u043E \u043D\u0435 \u0431\u044B\u043B\u043E.", fx({ fans: -1, tag: "liar" }))
          ]
        })
      });
    if (res) {
      const scorers = new Set(res.scorers.filter((x) => x.team === T.id).map((x) => x.scorer));
      const young = c.myIds.map((id) => P[id]).find((p) => p && p.age <= 21 && scorers.has(p.id));
      if (young)
        out.push({
          key: "young",
          main: false,
          w: 3,
          style: "local",
          q: () => ({
            topic: "\u041C\u043E\u043B\u043E\u0434\u0451\u0436\u044C",
            question: pick3([`${young.name} \u0432 ${young.age} \u0437\u0430\u0431\u0438\u0432\u0430\u0435\u0442 \u0432 ${LG()}. \u0413\u043E\u0442\u043E\u0432\u044B \u0434\u0430\u0432\u0430\u0442\u044C \u0435\u043C\u0443 \u0431\u043E\u043B\u044C\u0448\u0435 \u0438\u0433\u0440\u043E\u0432\u043E\u0433\u043E \u0432\u0440\u0435\u043C\u0435\u043D\u0438?`, `\u0413\u043E\u043B ${lastName(young)} \u2014 \u043F\u0440\u0430\u0437\u0434\u043D\u0438\u043A \u0434\u043B\u044F \u0448\u043A\u043E\u043B\u044B \u043A\u043B\u0443\u0431\u0430. \u041E\u043D \u0443\u0436\u0435 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u0439 \u0438\u0433\u0440\u043E\u043A?`]),
            options: [
              opt2("more", "\u0417\u0430\u0441\u043B\u0443\u0436\u0438\u043B \u2014 \u0431\u0443\u0434\u0435\u0442 \u0438\u0433\u0440\u0430\u0442\u044C \u0431\u043E\u043B\u044C\u0448\u0435.", fx({ fans: 2, playerId: young.id, playerMorale: 6, morale: -1 }), "\u041C\u043E\u043B\u043E\u0434\u043E\u0439 \u0438\u0433\u0440\u043E\u043A \u0431\u0443\u0434\u0435\u0442 \u0436\u0434\u0430\u0442\u044C \u0440\u043E\u043B\u0438."),
              opt2("patience", "\u041D\u0435 \u0431\u0443\u0434\u0435\u043C \u043F\u0435\u0440\u0435\u0445\u0432\u0430\u043B\u0438\u0432\u0430\u0442\u044C. \u041F\u0443\u0442\u044C \u0442\u043E\u043B\u044C\u043A\u043E \u043D\u0430\u0447\u0438\u043D\u0430\u0435\u0442\u0441\u044F.", fx({ board: 1, playerId: young.id, playerMorale: 1 })),
              opt2("school", "\u042D\u0442\u043E \u0437\u0430\u0441\u043B\u0443\u0433\u0430 \u0442\u0440\u0435\u043D\u0435\u0440\u043E\u0432 \u043D\u0430\u0448\u0435\u0439 \u0448\u043A\u043E\u043B\u044B.", fx({ fans: 2, board: 1 }))
            ]
          })
        });
      const ms = c.myIds.map((id) => ({ p: P[id], l: res.lines[id] })).find((x) => x.p && x.l && x.l.goals > 0 && [10, 20, 30, 40].some((m) => x.p.stats.goals >= m && x.p.stats.goals - x.l.goals < m));
      if (ms) {
        const m = [40, 30, 20, 10].find((k) => ms.p.stats.goals >= k);
        out.push({
          key: "milestone",
          main: false,
          w: 3,
          style: "tv",
          q: () => ({
            topic: "\u042E\u0431\u0438\u043B\u0435\u0439\u043D\u0430\u044F \u0448\u0430\u0439\u0431\u0430",
            question: `${ms.p.name} \u0437\u0430\u0431\u0438\u043B ${m}-\u044E \u0448\u0430\u0439\u0431\u0443 \u0432 \u0441\u0435\u0437\u043E\u043D\u0435. \u0413\u0434\u0435 \u0435\u0433\u043E \u043F\u043E\u0442\u043E\u043B\u043E\u043A?`,
            options: [
              opt2("sky", "\u041F\u043E\u0442\u043E\u043B\u043A\u0430 \u043D\u0435\u0442. \u041E\u043D \u043C\u043E\u0436\u0435\u0442 \u0441\u0442\u0430\u0442\u044C \u043B\u0443\u0447\u0448\u0438\u043C \u0441\u043D\u0430\u0439\u043F\u0435\u0440\u043E\u043C \u043B\u0438\u0433\u0438.", fx({ playerId: ms.p.id, playerMorale: 5, fans: 1 })),
              opt2("team", "\u0415\u0433\u043E \u0433\u043E\u043B\u044B \u2014 \u044D\u0442\u043E \u0440\u0430\u0431\u043E\u0442\u0430 \u0432\u0441\u0435\u0439 \u043F\u044F\u0442\u0451\u0440\u043A\u0438.", fx({ morale: 2, playerId: ms.p.id, playerMorale: 1 })),
              opt2("focus", "\u041B\u0438\u0447\u043D\u0430\u044F \u0441\u0442\u0430\u0442\u0438\u0441\u0442\u0438\u043A\u0430 \u0432\u0442\u043E\u0440\u0438\u0447\u043D\u0430. \u0412\u0430\u0436\u043D\u0430 \u043A\u043E\u043C\u0430\u043D\u0434\u0430.", fx({ board: 1 }))
            ]
          })
        });
      }
      const leg = c.myIds.map((id) => P[id]).find((p) => p && isLegionnaire(p) && scorers.has(p.id));
      if (leg)
        out.push({
          key: "legion",
          main: false,
          w: 1.2,
          style: "analyst",
          q: () => ({
            topic: "\u041B\u0435\u0433\u0438\u043E\u043D\u0435\u0440",
            question: `${leg.name} \u0437\u0430\u0431\u0438\u043B \u0441\u0435\u0433\u043E\u0434\u043D\u044F. \u041A\u0430\u043A \u043E\u043D \u0430\u0434\u0430\u043F\u0442\u0438\u0440\u043E\u0432\u0430\u043B\u0441\u044F \u0432 ${LG()}?`,
            options: [
              opt2("great", "\u041E\u0442\u043B\u0438\u0447\u043D\u043E: \u043E\u043D \u0443\u0436\u0435 \u0433\u043E\u0432\u043E\u0440\u0438\u0442 \u043F\u043E-\u0440\u0443\u0441\u0441\u043A\u0438 \u043B\u0443\u0447\u0448\u0435, \u0447\u0435\u043C \u044F \u043F\u043E-\u0430\u043D\u0433\u043B\u0438\u0439\u0441\u043A\u0438.", fx({ playerId: leg.id, playerMorale: 4, fans: 1 })),
              opt2("more", "\u041B\u0435\u0433\u0438\u043E\u043D\u0435\u0440 \u0434\u043E\u043B\u0436\u0435\u043D \u0440\u0435\u0448\u0430\u0442\u044C \u043C\u0430\u0442\u0447\u0438. \u041E\u0442 \u043D\u0435\u0433\u043E \u0436\u0434\u0451\u043C \u0431\u043E\u043B\u044C\u0448\u0435\u0433\u043E.", fx({ playerId: leg.id, playerMorale: -3, board: 1 })),
              opt2("team", "\u0414\u043B\u044F \u043D\u0430\u0441 \u043D\u0435\u0442 \u043B\u0435\u0433\u0438\u043E\u043D\u0435\u0440\u043E\u0432 \u2014 \u0432\u0441\u0435 \u0441\u0432\u043E\u0438.", fx({ morale: 2, playerId: leg.id, playerMorale: 2 }))
            ]
          })
        });
      const capId = T.captainId, capLine = capId ? res.lines[capId] : null;
      if (capId && capLine && capLine.goals + capLine.assists >= 2)
        out.push({
          key: "captain",
          main: false,
          w: 1.5,
          style: "tv",
          q: () => ({
            topic: "\u041A\u0430\u043F\u0438\u0442\u0430\u043D",
            question: `\u041A\u0430\u043F\u0438\u0442\u0430\u043D ${P[capId].name} \u0441\u043D\u043E\u0432\u0430 \u0441\u0440\u0435\u0434\u0438 \u043B\u0443\u0447\u0448\u0438\u0445. \u041A\u0430\u043A\u043E\u0432\u043E \u0435\u0433\u043E \u0437\u043D\u0430\u0447\u0435\u043D\u0438\u0435 \u0434\u043B\u044F \u043A\u043E\u043C\u0430\u043D\u0434\u044B?`,
            options: [
              opt2("heart", "\u041E\u043D \u2014 \u0441\u0435\u0440\u0434\u0446\u0435 \u044D\u0442\u043E\u0439 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0438.", fx({ playerId: capId, playerMorale: 5, morale: 1 })),
              opt2("example", "\u041F\u0440\u0438\u043C\u0435\u0440 \u0434\u043B\u044F \u043C\u043E\u043B\u043E\u0434\u044B\u0445 \u2014 \u0438 \u043D\u0430 \u043B\u044C\u0434\u0443, \u0438 \u0432\u043D\u0435 \u0435\u0433\u043E.", fx({ morale: 2, playerId: capId, playerMorale: 2 })),
              opt2("equal", "\u0423 \u043D\u0430\u0441 \u043D\u0435\u0442 \u043D\u0435\u0437\u0430\u043C\u0435\u043D\u0438\u043C\u044B\u0445. \u041A\u0430\u043F\u0438\u0442\u0430\u043D \u2014 \u043E\u0434\u0438\u043D \u0438\u0437 \u0434\u0432\u0430\u0434\u0446\u0430\u0442\u0438.", fx({ playerId: capId, playerMorale: -3, board: 1 }))
            ]
          })
        });
      if ((c.my?.shots ?? 0) >= 40 || (c.my?.shots ?? 99) <= 18) {
        const many = (c.my?.shots ?? 0) >= 40;
        out.push({
          key: "shots",
          main: false,
          w: 1.2,
          style: "analyst",
          q: () => ({
            topic: "\u0411\u0440\u043E\u0441\u043A\u0438",
            question: many ? `${c.my.shots} \u0431\u0440\u043E\u0441\u043A\u043E\u0432 \u0432 \u0441\u0442\u0432\u043E\u0440. \u042D\u0442\u043E \u0432\u0430\u0448 \u0441\u0442\u0438\u043B\u044C \u2014 \u0431\u0440\u043E\u0441\u0430\u0442\u044C \u0441\u043E \u0432\u0441\u0435\u0445 \u043F\u043E\u0437\u0438\u0446\u0438\u0439?` : `\u0412\u0441\u0435\u0433\u043E ${c.my.shots} \u0431\u0440\u043E\u0441\u043A\u043E\u0432 \u0432 \u0441\u0442\u0432\u043E\u0440. \u041F\u043E\u0447\u0435\u043C\u0443 \u0442\u0430\u043A \u043C\u0430\u043B\u043E?`,
            options: many ? [
              opt2("volume", "\u0414\u0430. \u041A\u0430\u0436\u0434\u044B\u0439 \u0431\u0440\u043E\u0441\u043E\u043A \u2014 \u0448\u0430\u043D\u0441 \u043D\u0430 \u0434\u043E\u0431\u0438\u0432\u0430\u043D\u0438\u0435.", fx({ morale: 1, fans: 1 })),
              opt2("quality", "\u041D\u0430\u043C \u043D\u0443\u0436\u043D\u044B \u043D\u0435 \u0431\u0440\u043E\u0441\u043A\u0438, \u0430 \u043E\u043F\u0430\u0441\u043D\u044B\u0435 \u043C\u043E\u043C\u0435\u043D\u0442\u044B. \u0411\u0443\u0434\u0435\u043C \u0440\u0430\u0431\u043E\u0442\u0430\u0442\u044C.", fx({ board: 1 })),
              opt2("goalie", "\u0421\u043F\u0440\u043E\u0441\u0438\u0442\u0435 \u043B\u0443\u0447\u0448\u0435 \u0443 \u0432\u0440\u0430\u0442\u0430\u0440\u044F \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430, \u043A\u0430\u043A \u043E\u043D \u0443\u0441\u0442\u0430\u043B.", fx({ fans: 1 }))
            ] : [
              opt2("system", "\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u0437\u0430\u043A\u0440\u044B\u043B \u0446\u0435\u043D\u0442\u0440. \u0411\u0443\u0434\u0435\u043C \u0438\u0441\u043A\u0430\u0442\u044C \u0440\u0435\u0448\u0435\u043D\u0438\u044F.", fx({ board: 1 })),
              opt2("brave", "\u041D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u043C \u043D\u0435 \u0445\u0432\u0430\u0442\u0430\u0435\u0442 \u0441\u043C\u0435\u043B\u043E\u0441\u0442\u0438. \u042D\u0442\u043E \u0438\u0437\u043C\u0435\u043D\u0438\u0442\u0441\u044F.", fx({ morale: -2, board: 1, fans: 1 })),
              opt2("plan", "\u042D\u0442\u043E \u0431\u044B\u043B\u043E \u0447\u0430\u0441\u0442\u044C\u044E \u043F\u043B\u0430\u043D\u0430: \u0442\u0435\u0440\u043F\u0435\u0442\u044C \u0438 \u043B\u043E\u0432\u0438\u0442\u044C \u043D\u0430 \u043E\u0448\u0438\u0431\u043A\u0430\u0445.", fx({ morale: 1, fans: -1 }))
            ]
          })
        });
      }
      if ((c.my?.hits ?? 0) >= 30)
        out.push({
          key: "hits",
          main: false,
          w: 1,
          style: "fan",
          q: () => ({
            topic: "\u0421\u0438\u043B\u043E\u0432\u0430\u044F \u0431\u043E\u0440\u044C\u0431\u0430",
            question: `${c.my.hits} \u0441\u0438\u043B\u043E\u0432\u044B\u0445 \u043F\u0440\u0438\u0451\u043C\u043E\u0432. \u0425\u043E\u043A\u043A\u0435\u0439 \xAB${T.short}\xBB \u0441\u0442\u0430\u043B \u0436\u0451\u0441\u0442\u0447\u0435?`,
            options: [
              opt2("tough", "\u041C\u044B \u043F\u043E\u043A\u0430\u0437\u044B\u0432\u0430\u0435\u043C \u0445\u0430\u0440\u0430\u043A\u0442\u0435\u0440. \u0421 \u043D\u0430\u043C\u0438 \u0431\u0443\u0434\u0443\u0442 \u0441\u0447\u0438\u0442\u0430\u0442\u044C\u0441\u044F.", fx({ morale: 2, fans: 2, board: -1 })),
              opt2("clean", "\u0416\u0451\u0441\u0442\u043A\u043E, \u043D\u043E \u0432 \u0440\u0430\u043C\u043A\u0430\u0445 \u043F\u0440\u0430\u0432\u0438\u043B.", fx({ board: 1 })),
              opt2("careful", "\u041D\u0443\u0436\u043D\u043E \u0431\u0435\u0440\u0435\u0447\u044C \u0441\u0438\u043B\u044B \u043D\u0430 \u0441\u0435\u0437\u043E\u043D \u2014 \u0431\u0443\u0434\u0435\u043C \u0430\u043A\u043A\u0443\u0440\u0430\u0442\u043D\u0435\u0435.", fx({ morale: -1, board: 1 }))
            ]
          })
        });
    }
    const block = mine.find((p) => p.tradeFlag === "block" && top8.has(p.id));
    if (block)
      out.push({
        key: "trade-block",
        main: false,
        w: 2.5,
        style: "sharp",
        q: () => ({
          topic: "\u0421\u043B\u0443\u0445\u0438 \u043E\u0431 \u043E\u0431\u043C\u0435\u043D\u0435",
          question: `\u041F\u0440\u0430\u0432\u0434\u0430, \u0447\u0442\u043E ${block.name} \u0432\u044B\u0441\u0442\u0430\u0432\u043B\u0435\u043D \u043D\u0430 \u043E\u0431\u043C\u0435\u043D?`,
          options: [
            opt2("deny", "\u041D\u0435\u043F\u0440\u0430\u0432\u0434\u0430. \u041E\u043D \u0432\u0430\u0436\u0435\u043D \u0434\u043B\u044F \u043A\u043E\u043C\u0430\u043D\u0434\u044B.", fx({ playerId: block.id, playerMorale: 4, tag: "liar" }), "\u0415\u0441\u043B\u0438 \u043E\u0431\u043C\u0435\u043D \u0432\u0441\u0451 \u0436\u0435 \u0441\u043B\u0443\u0447\u0438\u0442\u0441\u044F \u2014 \u043F\u0440\u0435\u0441\u0441\u0430 \u044D\u0442\u043E \u043F\u0440\u0438\u043F\u043E\u043C\u043D\u0438\u0442."),
            opt2("confirm", "\u041C\u044B \u0440\u0430\u0441\u0441\u043C\u0430\u0442\u0440\u0438\u0432\u0430\u0435\u043C \u0432\u0430\u0440\u0438\u0430\u043D\u0442\u044B, \u044D\u0442\u043E \u043D\u043E\u0440\u043C\u0430\u043B\u044C\u043D\u0430\u044F \u043F\u0440\u0430\u043A\u0442\u0438\u043A\u0430.", fx({ playerId: block.id, playerMorale: -6, board: 1 })),
            opt2("none", "\u0422\u0440\u0430\u043D\u0441\u0444\u0435\u0440\u044B \u043D\u0435 \u043A\u043E\u043C\u043C\u0435\u043D\u0442\u0438\u0440\u0443\u044E.", fx({ playerId: block.id, playerMorale: -1 }))
          ]
        })
      });
    const expiring = byOvr2.find((p) => p.contract.years <= 1 && !p.contract.next && p.overall >= 72);
    if (expiring && s.phase === "season")
      out.push({
        key: "expiring",
        main: false,
        w: 1.5,
        style: "analyst",
        q: () => ({
          topic: "\u041A\u043E\u043D\u0442\u0440\u0430\u043A\u0442",
          question: `\u0423 ${expiring.name} \u0438\u0441\u0442\u0435\u043A\u0430\u0435\u0442 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442. \u041A\u043B\u0443\u0431 \u0431\u0443\u0434\u0435\u0442 \u0435\u0433\u043E \u043F\u0440\u043E\u0434\u043B\u0435\u0432\u0430\u0442\u044C?`,
          options: [
            opt2("yes", "\u0425\u043E\u0442\u0438\u043C \u0432\u0438\u0434\u0435\u0442\u044C \u0435\u0433\u043E \u0432 \u043A\u043E\u043C\u0430\u043D\u0434\u0435 \u0434\u043E\u043B\u0433\u0438\u0435 \u0433\u043E\u0434\u044B.", fx({ playerId: expiring.id, playerMorale: 5, fans: 1 })),
            opt2("talks", "\u041F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B \u0438\u0434\u0443\u0442 \u2014 \u043F\u043E\u0434\u0440\u043E\u0431\u043D\u043E\u0441\u0442\u0438 \u043F\u043E\u0437\u0436\u0435.", fx({ playerId: expiring.id, playerMorale: 1 })),
            opt2("open", "\u0412\u0441\u0451 \u0437\u0430\u0432\u0438\u0441\u0438\u0442 \u043E\u0442 \u0435\u0433\u043E \u0438\u0433\u0440\u044B \u0434\u043E \u043A\u043E\u043D\u0446\u0430 \u0441\u0435\u0437\u043E\u043D\u0430.", fx({ playerId: expiring.id, playerMorale: -4, board: 1 }))
          ]
        })
      });
    const unhappy = mine.find((p) => p.morale < 45 && top8.has(p.id) && !p.injury);
    if (unhappy)
      out.push({
        key: "unhappy",
        main: false,
        w: 3,
        style: "sharp",
        q: () => ({
          topic: "\u041D\u0435\u0434\u043E\u0432\u043E\u043B\u044C\u043D\u044B\u0439 \u0438\u0433\u0440\u043E\u043A",
          question: pick3([`\u0425\u043E\u0434\u044F\u0442 \u0441\u043B\u0443\u0445\u0438, \u0447\u0442\u043E ${unhappy.name} \u043D\u0435\u0434\u043E\u0432\u043E\u043B\u0435\u043D \u0441\u0432\u043E\u0435\u0439 \u0440\u043E\u043B\u044C\u044E. \u042D\u0442\u043E \u0442\u0430\u043A?`, `\u041E\u043A\u0440\u0443\u0436\u0435\u043D\u0438\u0435 ${lastName(unhappy)} \u0433\u043E\u0432\u043E\u0440\u0438\u0442 \u043E \u0436\u0435\u043B\u0430\u043D\u0438\u0438 \u0441\u043C\u0435\u043D\u0438\u0442\u044C \u043A\u043B\u0443\u0431. \u0412\u0430\u0448\u0430 \u0440\u0435\u0430\u043A\u0446\u0438\u044F?`]),
          options: [
            opt2("talk", "\u041C\u044B \u0441 \u043D\u0438\u043C \u043F\u043E\u0433\u043E\u0432\u043E\u0440\u0438\u043C. \u041F\u0440\u043E\u0431\u043B\u0435\u043C \u043D\u0435\u0442, \u0435\u0441\u0442\u044C \u0440\u0430\u0431\u043E\u0447\u0438\u0435 \u0432\u043E\u043F\u0440\u043E\u0441\u044B.", fx({ playerId: unhappy.id, playerMorale: 4 })),
            opt2("none", "\u0423 \u043D\u0430\u0441 \u043D\u0435\u0442 \u043D\u0435\u0434\u043E\u0432\u043E\u043B\u044C\u043D\u044B\u0445 \u2014 \u0435\u0441\u0442\u044C \u0442\u0435, \u043A\u0442\u043E \u0445\u043E\u0447\u0435\u0442 \u0438\u0433\u0440\u0430\u0442\u044C \u0431\u043E\u043B\u044C\u0448\u0435. \u042D\u0442\u043E \u043D\u043E\u0440\u043C\u0430\u043B\u044C\u043D\u043E.", fx({ playerId: unhappy.id, playerMorale: 1, morale: 1 })),
            opt2("door", "\u041A\u0442\u043E \u043D\u0435\u0434\u043E\u0432\u043E\u043B\u0435\u043D \u2014 \u043C\u043E\u0436\u0435\u0442 \u0438\u0441\u043A\u0430\u0442\u044C \u0434\u0440\u0443\u0433\u0443\u044E \u043A\u043E\u043C\u0430\u043D\u0434\u0443.", fx({ playerId: unhappy.id, playerMorale: -10, board: 1, fans: 1, morale: -1 }))
          ]
        })
      });
    if (s.board && s.board.confidence < 40)
      out.push({
        key: "board",
        main: false,
        w: 3,
        style: "sharp",
        q: () => ({
          topic: "\u041A\u0440\u0435\u0441\u043B\u043E \u0442\u0440\u0435\u043D\u0435\u0440\u0430",
          question: pick3(["\u0413\u043E\u0432\u043E\u0440\u044F\u0442, \u0440\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u043E \u0443\u0436\u0435 \u0438\u0449\u0435\u0442 \u0432\u0430\u043C \u0437\u0430\u043C\u0435\u043D\u0443. \u0412\u044B \u0447\u0443\u0432\u0441\u0442\u0432\u0443\u0435\u0442\u0435, \u0447\u0442\u043E \u043A\u0440\u0435\u0441\u043B\u043E \u0448\u0430\u0442\u0430\u0435\u0442\u0441\u044F?", `\u0414\u043E\u0432\u0435\u0440\u0438\u0435 \u0440\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u0430 \u0442\u0430\u0435\u0442. \u0421\u043A\u043E\u043B\u044C\u043A\u043E \u043C\u0430\u0442\u0447\u0435\u0439 \u0432\u0430\u043C \u0434\u0430\u043B\u0438 \u043D\u0430 \u0438\u0441\u043F\u0440\u0430\u0432\u043B\u0435\u043D\u0438\u0435?`]),
          options: [
            opt2("calm", "\u042F \u0434\u0443\u043C\u0430\u044E \u043E \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u043C \u043C\u0430\u0442\u0447\u0435, \u0430 \u043D\u0435 \u043E \u0441\u0432\u043E\u0451\u043C \u043A\u0440\u0435\u0441\u043B\u0435.", fx({ morale: 1 })),
            opt2("results", "\u0422\u0440\u0435\u043D\u0435\u0440\u0430 \u043E\u0446\u0435\u043D\u0438\u0432\u0430\u044E\u0442 \u043F\u043E \u0440\u0435\u0437\u0443\u043B\u044C\u0442\u0430\u0442\u0443. \u042F \u044D\u0442\u043E \u043F\u043E\u043D\u0438\u043C\u0430\u044E.", fx({ board: 2, morale: -1 })),
            opt2("support", "\u041C\u043D\u0435 \u043D\u0443\u0436\u043D\u0430 \u043F\u043E\u0434\u0434\u0435\u0440\u0436\u043A\u0430, \u0430 \u043D\u0435 \u0441\u043B\u0443\u0445\u0438. \u041F\u0443\u0441\u0442\u044C \u0440\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u043E \u0441\u043A\u0430\u0436\u0435\u0442 \u044D\u0442\u043E \u043C\u043D\u0435 \u0432 \u043B\u0438\u0446\u043E.", fx({ board: -3, morale: 2, fans: 1 }))
          ]
        })
      });
    if (T.record.gp >= 10 && c.rank <= 2)
      out.push({
        key: "standings-top",
        main: false,
        w: 1.5,
        style: "tv",
        q: () => ({
          topic: "\u0422\u0443\u0440\u043D\u0438\u0440\u043D\u0430\u044F \u0442\u0430\u0431\u043B\u0438\u0446\u0430",
          question: `\xAB${T.short}\xBB \u2014 ${c.rank}-\u0439 \u043D\u0430 ${T.conference === "\u0417\u0430\u043F\u0430\u0434" ? "\u0417\u0430\u043F\u0430\u0434\u0435" : T.conference === "\u0412\u043E\u0441\u0442\u043E\u043A" ? "\u0412\u043E\u0441\u0442\u043E\u043A\u0435" : "\u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438"}. \u0426\u0435\u043B\u044C \u2014 \u043F\u0435\u0440\u0432\u043E\u0435 \u043C\u0435\u0441\u0442\u043E?`,
          options: [
            opt2("yes", "\u0414\u0430. \u0414\u043E\u043C\u0430\u0448\u043D\u0438\u0439 \u043B\u0451\u0434 \u0432 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444 \u0434\u043E\u0440\u043E\u0433\u043E\u0433\u043E \u0441\u0442\u043E\u0438\u0442.", fx({ morale: 1, fans: 2, board: 1 })),
            opt2("step", "\u0422\u0430\u0431\u043B\u0438\u0446\u0430 \u2014 \u0434\u043B\u044F \u0436\u0443\u0440\u043D\u0430\u043B\u0438\u0441\u0442\u043E\u0432. \u041C\u044B \u0438\u0434\u0451\u043C \u043E\u0442 \u043C\u0430\u0442\u0447\u0430 \u043A \u043C\u0430\u0442\u0447\u0443.", fx({ board: 1 })),
            opt2("early", "\u0420\u0430\u043D\u043E \u0441\u043C\u043E\u0442\u0440\u0435\u0442\u044C \u0432 \u0442\u0430\u0431\u043B\u0438\u0446\u0443 \u2014 \u0441\u0435\u0437\u043E\u043D \u0434\u043B\u0438\u043D\u043D\u044B\u0439.", fx({ morale: 1, fans: -1 }))
          ]
        })
      });
    if (T.record.gp >= 15 && c.rank > 8)
      out.push({
        key: "standings-low",
        main: false,
        w: 2,
        style: "local",
        q: () => ({
          topic: "\u0417\u043E\u043D\u0430 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444",
          question: `\u0412\u044B ${c.rank}-\u0435 \u2014 \u0437\u0430 \u0447\u0435\u0440\u0442\u043E\u0439 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444. \u0412\u0435\u0440\u0438\u0442\u0435, \u0447\u0442\u043E \u0443\u0441\u043F\u0435\u0435\u0442\u0435?`,
          options: [
            opt2("believe", "\u0412\u0435\u0440\u044E. \u041E\u0442\u0441\u0442\u0430\u0432\u0430\u043D\u0438\u0435 \u043D\u0435 \u0442\u0430\u043A\u043E\u0435 \u0431\u043E\u043B\u044C\u0448\u043E\u0435.", fx({ morale: 2, fans: 1 })),
            opt2("honest", "\u041A\u0430\u0436\u0434\u044B\u0439 \u043C\u0430\u0442\u0447 \u0442\u0435\u043F\u0435\u0440\u044C \u043A\u0430\u043A \u0444\u0438\u043D\u0430\u043B. \u041F\u043E-\u0434\u0440\u0443\u0433\u043E\u043C\u0443 \u043D\u0435\u043B\u044C\u0437\u044F.", fx({ board: 1, morale: 1 })),
            opt2("rebuild", "\u0423 \u043D\u0430\u0441 \u043F\u0435\u0440\u0435\u0441\u0442\u0440\u043E\u0439\u043A\u0430, \u0432\u0430\u0436\u043D\u043E \u0440\u0430\u0437\u0432\u0438\u0442\u0438\u0435 \u043C\u043E\u043B\u043E\u0434\u044B\u0445.", fx({ board: -2, fans: -2, morale: 1 }))
          ]
        })
      });
    const injured = byOvr2.slice(0, 6).find((p) => p.injury && p.injury.days >= 10);
    if (injured)
      out.push({
        key: "injury",
        main: false,
        w: 2.5,
        style: "local",
        q: () => ({
          topic: "\u0422\u0440\u0430\u0432\u043C\u0430 \u043B\u0438\u0434\u0435\u0440\u0430",
          question: `\u041A\u0430\u043A \u043A\u043E\u043C\u0430\u043D\u0434\u0430 \u0441\u043F\u0440\u0430\u0432\u0438\u0442\u0441\u044F \u0431\u0435\u0437 ${injured.name}? \u041E\u043D \u0432\u044B\u0431\u044B\u043B \u0435\u0449\u0451 \u043D\u0430 ${injured.injury.days} \u0434\u043D.`,
          options: [
            opt2("chance", "\u042D\u0442\u043E \u0448\u0430\u043D\u0441 \u0434\u043B\u044F \u0434\u0440\u0443\u0433\u0438\u0445. \u041A\u0442\u043E-\u0442\u043E \u043E\u0431\u044F\u0437\u0430\u0442\u0435\u043B\u044C\u043D\u043E \u0432\u044B\u0441\u0442\u0440\u0435\u043B\u0438\u0442.", fx({ morale: 2 })),
            opt2("miss", "\u0415\u0433\u043E \u0431\u0443\u0434\u0435\u0442 \u043D\u0435 \u0445\u0432\u0430\u0442\u0430\u0442\u044C \u2014 \u0437\u0430\u043C\u0435\u043D\u0438\u0442\u044C \u0442\u0430\u043A\u043E\u0433\u043E \u0438\u0433\u0440\u043E\u043A\u0430 \u043D\u0435\u0432\u043E\u0437\u043C\u043E\u0436\u043D\u043E.", fx({ playerId: injured.id, playerMorale: 4, morale: -1 })),
            opt2("market", "\u0411\u0443\u0434\u0435\u043C \u0438\u0441\u043A\u0430\u0442\u044C \u0443\u0441\u0438\u043B\u0435\u043D\u0438\u0435 \u043D\u0430 \u0440\u044B\u043D\u043A\u0435.", fx({ board: 1, morale: -1, fans: 1 }))
          ]
        })
      });
    for (let d = s.day + (c.pre ? 1 : 0); d <= s.day + 3; d++) {
      const ng = (s.schedule[d] ?? []).find((x) => !x.played && x.id !== c.g.id && (x.home === T.id || x.away === T.id));
      if (!ng) continue;
      const no = s.teams[ng.home === T.id ? ng.away : ng.home];
      const der = getDerby(s.teams[ng.home], s.teams[ng.away]);
      if (der || confRank(s, no) <= 3)
        out.push({
          key: "next-opp",
          main: false,
          w: 1.8,
          style: "tv",
          q: () => ({
            topic: "\u0421\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A",
            question: der ? `\u0412\u043F\u0435\u0440\u0435\u0434\u0438 ${der.title.toLowerCase()} \u0441 \xAB${no.short}\xBB. \u0423\u0436\u0435 \u0434\u0443\u043C\u0430\u0435\u0442\u0435 \u043E \u043D\u0451\u043C?` : `\u0421\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u2014 \u043B\u0438\u0434\u0435\u0440 \xAB${no.short}\xBB. \u041A\u0430\u043A \u0431\u0443\u0434\u0435\u0442\u0435 \u0435\u0433\u043E \u043E\u0441\u0442\u0430\u043D\u0430\u0432\u043B\u0438\u0432\u0430\u0442\u044C?`,
            options: [
              opt2("ready", "\u041C\u044B \u0433\u043E\u0442\u043E\u0432\u044B \u043A \u043B\u044E\u0431\u043E\u043C\u0443 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0443.", fx({ morale: 2, fans: 1 })),
              opt2("respect", `\xAB${no.short}\xBB \u2014 \u0441\u0438\u043B\u044C\u043D\u0430\u044F \u043A\u043E\u043C\u0430\u043D\u0434\u0430, \u043D\u043E \u0443 \u043D\u0438\u0445 \u0435\u0441\u0442\u044C \u0441\u043B\u0430\u0431\u044B\u0435 \u043C\u0435\u0441\u0442\u0430.`, fx({ board: 1 })),
              opt2("provoke", "\u041F\u0443\u0441\u0442\u044C \u043E\u043D\u0438 \u0434\u0443\u043C\u0430\u044E\u0442, \u043A\u0430\u043A \u043E\u0441\u0442\u0430\u043D\u0430\u0432\u043B\u0438\u0432\u0430\u0442\u044C \u043D\u0430\u0441.", fx({ morale: 2, fans: 3, board: -1, tag: `press:feud:${no.id}` }))
            ]
          })
        });
      break;
    }
    if ((T.roadStreak ?? 0) >= 3)
      out.push({
        key: "road",
        main: false,
        w: 1.2,
        style: "analyst",
        q: () => ({
          topic: "\u0412\u044B\u0435\u0437\u0434\u043D\u0430\u044F \u0441\u0435\u0440\u0438\u044F",
          question: `${T.roadStreak}-\u0439 \u043C\u0430\u0442\u0447 \u043F\u043E\u0434\u0440\u044F\u0434 \u043D\u0430 \u0432\u044B\u0435\u0437\u0434\u0435. \u041F\u0435\u0440\u0435\u043B\u0451\u0442\u044B \u0441\u043A\u0430\u0437\u044B\u0432\u0430\u044E\u0442\u0441\u044F?`,
          options: [
            opt2("tired", "\u041A\u043E\u043D\u0435\u0447\u043D\u043E. \u0411\u0443\u0434\u0435\u043C \u0431\u043E\u043B\u044C\u0448\u0435 \u0432\u043E\u0441\u0441\u0442\u0430\u043D\u0430\u0432\u043B\u0438\u0432\u0430\u0442\u044C\u0441\u044F.", fx({ rest: 6, board: -1 })),
            opt2("excuse", "\u041F\u0435\u0440\u0435\u043B\u0451\u0442\u044B \u2014 \u043D\u0435 \u043E\u043F\u0440\u0430\u0432\u0434\u0430\u043D\u0438\u0435. \u0423 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u043E\u0432 \u0442\u043E\u0442 \u0436\u0435 \u043A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C.", fx({ board: 1, morale: -1 })),
            opt2("bond", "\u0412\u044B\u0435\u0437\u0434\u044B \u0441\u043F\u043B\u0430\u0447\u0438\u0432\u0430\u044E\u0442 \u2014 \u043C\u044B \u043C\u043D\u043E\u0433\u043E \u0432\u0440\u0435\u043C\u0435\u043D\u0438 \u043F\u0440\u043E\u0432\u043E\u0434\u0438\u043C \u0432\u043C\u0435\u0441\u0442\u0435.", fx({ morale: 2 }))
          ]
        })
      });
    if ((s.fans ?? 60) < 45)
      out.push({
        key: "fans",
        main: false,
        w: 2,
        style: "local",
        q: () => ({
          topic: "\u0422\u0440\u0438\u0431\u0443\u043D\u044B",
          question: "\u0422\u0440\u0438\u0431\u0443\u043D\u044B \u043F\u0443\u0441\u0442\u0435\u044E\u0442, \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 \u0440\u0430\u0437\u043E\u0447\u0430\u0440\u043E\u0432\u0430\u043D\u044B. \u041A\u0430\u043A \u0432\u0435\u0440\u043D\u0443\u0442\u044C \u043B\u044E\u0434\u0435\u0439 \u043D\u0430 \u0445\u043E\u043A\u043A\u0435\u0439?",
          options: [
            opt2("play", "\u0422\u043E\u043B\u044C\u043A\u043E \u0438\u0433\u0440\u043E\u0439. \u041B\u0443\u0447\u0448\u0430\u044F \u0440\u0435\u043A\u043B\u0430\u043C\u0430 \u2014 \u043F\u043E\u0431\u0435\u0434\u044B.", fx({ morale: 1 })),
            opt2("open", "\u041F\u0440\u043E\u0432\u0435\u0434\u0451\u043C \u043E\u0442\u043A\u0440\u044B\u0442\u0443\u044E \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043A\u0443 \u0438 \u0432\u0441\u0442\u0440\u0435\u0447\u0443 \u0441 \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0430\u043C\u0438.", fx({ fans: 3, budget: -3e5 })),
            opt2("blame", "\u041D\u0430\u0441\u0442\u043E\u044F\u0449\u0438\u0435 \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 \u0441 \u043D\u0430\u043C\u0438 \u0432 \u043B\u044E\u0431\u043E\u0439 \u0441\u0438\u0442\u0443\u0430\u0446\u0438\u0438.", fx({ fans: -3, morale: 1 }))
          ]
        })
      });
    const backup = c.goalieId && T.lineup.starterG && c.goalieId !== T.lineup.starterG ? c.goalieId : null;
    const bl = backup && res ? res.lines[backup] : null;
    if (backup && bl && c.won && bl.shotsAgainst > 0 && bl.saves / bl.shotsAgainst >= 0.92)
      out.push({
        key: "goalie-backup",
        main: false,
        w: 2.5,
        style: "analyst",
        q: () => ({
          topic: "\u0412\u0440\u0430\u0442\u0430\u0440\u0441\u043A\u0430\u044F \u0440\u043E\u0442\u0430\u0446\u0438\u044F",
          question: `${P[backup].name} \u043E\u0442\u043B\u0438\u0447\u043D\u043E \u0441\u044B\u0433\u0440\u0430\u043B (${bl.saves} \u0438\u0437 ${bl.shotsAgainst}). \u041D\u0430\u0448\u0451\u043B\u0441\u044F \u043D\u043E\u0432\u044B\u0439 \u043F\u0435\u0440\u0432\u044B\u0439 \u043D\u043E\u043C\u0435\u0440?`,
          options: [
            opt2("compete", "\u041A\u043E\u043D\u043A\u0443\u0440\u0435\u043D\u0446\u0438\u044F \u0432 \u0432\u043E\u0440\u043E\u0442\u0430\u0445 \u2014 \u044D\u0442\u043E \u043F\u0440\u0435\u043A\u0440\u0430\u0441\u043D\u043E.", fx({ playerId: backup, playerMorale: 4, players: { [T.lineup.starterG]: -2 } })),
            opt2("starter", `\u041F\u0435\u0440\u0432\u044B\u0439 \u043D\u043E\u043C\u0435\u0440 \u2014 ${lastName(P[T.lineup.starterG])}. \u042D\u0442\u043E \u043D\u0435 \u043E\u0431\u0441\u0443\u0436\u0434\u0430\u0435\u0442\u0441\u044F.`, fx({ playerId: backup, playerMorale: -3, players: { [T.lineup.starterG]: 3 } })),
            opt2("promise", `${lastName(P[backup])} \u043F\u043E\u043B\u0443\u0447\u0438\u0442 \u0431\u043E\u043B\u044C\u0448\u0435 \u043C\u0430\u0442\u0447\u0435\u0439.`, fx({ playerId: backup, playerMorale: 6, players: { [T.lineup.starterG]: -4 }, promise: { kind: "starts", playerId: backup } }), "\u042D\u0442\u043E \u043E\u0431\u0435\u0449\u0430\u043D\u0438\u0435: ~4 \u0438\u0437 8 \u043C\u0430\u0442\u0447\u0435\u0439 \u0432 \u0432\u043E\u0440\u043E\u0442\u0430\u0445.")
          ]
        })
      });
    if (c.res && Math.random() < 0.35) {
      const wonBy = c.won;
      out.push({
        key: "opp-coach",
        main: false,
        w: 1.2,
        style: "fan",
        q: () => ({
          topic: "\u0421\u043B\u043E\u0432\u0430 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430",
          question: wonBy ? `\u0422\u0440\u0435\u043D\u0435\u0440 \xAB${opp.short}\xBB \u0437\u0430\u044F\u0432\u0438\u043B, \u0447\u0442\u043E \u0432\u0430\u043C \u043F\u0440\u043E\u0441\u0442\u043E \u043F\u043E\u0432\u0435\u0437\u043B\u043E. \u0412\u0430\u0448 \u043E\u0442\u0432\u0435\u0442?` : `\u0422\u0440\u0435\u043D\u0435\u0440 \xAB${opp.short}\xBB \u0441\u043A\u0430\u0437\u0430\u043B, \u0447\u0442\u043E \xAB${T.short}\xBB \u0438\u0433\u0440\u0430\u0435\u0442 \u043F\u0440\u0438\u043C\u0438\u0442\u0438\u0432\u043D\u043E. \u041E\u0431\u0438\u0434\u043D\u043E?`,
          options: [
            opt2("fire", wonBy ? "\u041F\u0443\u0441\u0442\u044C \u043F\u043E\u0441\u043C\u043E\u0442\u0440\u0438\u0442 \u043D\u0430 \u0442\u0430\u0431\u043B\u043E \u0435\u0449\u0451 \u0440\u0430\u0437." : "\u041F\u043E\u0441\u043C\u043E\u0442\u0440\u0438\u043C, \u043A\u0430\u043A \u043E\u043D \u0437\u0430\u0433\u043E\u0432\u043E\u0440\u0438\u0442 \u0432 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u0439 \u0432\u0441\u0442\u0440\u0435\u0447\u0435.", fx({ morale: 2, fans: 3, board: -2, tag: `press:feud:${opp.id}` })),
            opt2("ignore", "\u041D\u0435 \u043A\u043E\u043C\u043C\u0435\u043D\u0442\u0438\u0440\u0443\u044E \u0441\u043B\u043E\u0432\u0430 \u043A\u043E\u043B\u043B\u0435\u0433.", fx({ board: 1 })),
            opt2("joke", wonBy ? "\u0412\u0435\u0437\u0451\u0442 \u0441\u0438\u043B\u044C\u043D\u0435\u0439\u0448\u0438\u043C." : "\u041F\u0440\u0438\u043C\u0438\u0442\u0438\u0432\u043D\u043E, \u0437\u0430\u0442\u043E \u0440\u0435\u0437\u0443\u043B\u044C\u0442\u0430\u0442\u0438\u0432\u043D\u043E. \u041D\u0443, \u0432 \u0434\u0440\u0443\u0433\u043E\u0439 \u0440\u0430\u0437.", fx({ fans: 2 }))
          ]
        })
      });
    }
    return out;
  }
  function preTopics(c) {
    const { s, T, opp, g } = c;
    const out = [];
    const series = g.seriesId != null ? s.playoffs?.series.find((x) => x.id === g.seriesId) : void 0;
    if (series) {
      const sw = series.high === T.id ? series.wins : [series.wins[1], series.wins[0]];
      const decisive = sw[0] === 3 || sw[1] === 3;
      out.push({
        key: "pre-playoff",
        main: true,
        w: 9,
        style: "tv",
        q: () => ({
          topic: decisive ? "\u0420\u0435\u0448\u0430\u044E\u0449\u0438\u0439 \u043C\u0430\u0442\u0447" : "\u041F\u043B\u0435\u0439-\u043E\u0444\u0444",
          question: decisive ? sw[1] === 3 && sw[0] < 3 ? `\u0421\u0447\u0451\u0442 ${sw[0]}:${sw[1]}: \u043F\u0440\u043E\u0438\u0433\u0440\u044B\u0448 \u2014 \u0438 \u0441\u0435\u0437\u043E\u043D \u043E\u043A\u043E\u043D\u0447\u0435\u043D. \u0427\u0442\u043E \u0441\u043A\u0430\u0436\u0435\u0442\u0435 \u043A\u043E\u043C\u0430\u043D\u0434\u0435 \u043F\u0435\u0440\u0435\u0434 \u0438\u0433\u0440\u043E\u0439?` : sw[0] === 3 && sw[1] < 3 ? `\u041E\u0434\u043D\u0430 \u043F\u043E\u0431\u0435\u0434\u0430 \u0434\u043E \u0432\u044B\u0445\u043E\u0434\u0430 \u0432 \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u0440\u0430\u0443\u043D\u0434. \u041A\u0430\u043A \u043D\u0435 \u043F\u0435\u0440\u0435\u0433\u043E\u0440\u0435\u0442\u044C?` : "\u0421\u0435\u0434\u044C\u043C\u043E\u0439 \u043C\u0430\u0442\u0447. \u0427\u0442\u043E \u0447\u0443\u0432\u0441\u0442\u0432\u0443\u0435\u0442\u0435?" : `\u0421\u0447\u0451\u0442 \u0432 \u0441\u0435\u0440\u0438\u0438 ${sw[0]}:${sw[1]}. \u0427\u0442\u043E \u0438\u0437\u043C\u0435\u043D\u0438\u0442\u0441\u044F \u0432 \u0441\u0435\u0433\u043E\u0434\u043D\u044F\u0448\u043D\u0435\u043C \u043C\u0430\u0442\u0447\u0435?`,
          options: [
            opt2("calm", "\u041D\u0438\u0447\u0435\u0433\u043E \u043E\u0441\u043E\u0431\u0435\u043D\u043D\u043E\u0433\u043E. \u0414\u0435\u043B\u0430\u0435\u043C \u0442\u043E, \u0447\u0442\u043E \u0443\u043C\u0435\u0435\u043C.", fx({ morale: 2, board: 1 })),
            opt2("fire", "\u042D\u0442\u043E \u043C\u0430\u0442\u0447 \u0436\u0438\u0437\u043D\u0438. \u041E\u0442\u0434\u0430\u0434\u0438\u043C \u0432\u0441\u0451 \u0434\u043E \u043F\u043E\u0441\u043B\u0435\u0434\u043D\u0435\u0439 \u043A\u0430\u043F\u043B\u0438.", fx({ morale: 3, fans: 2, board: -1 })),
            opt2("secret", "\u0415\u0441\u0442\u044C \u043F\u0430\u0440\u0430 \u0441\u044E\u0440\u043F\u0440\u0438\u0437\u043E\u0432 \u0434\u043B\u044F \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430. \u041F\u043E\u0434\u0440\u043E\u0431\u043D\u043E\u0441\u0442\u0435\u0439 \u043D\u0435 \u0431\u0443\u0434\u0435\u0442.", fx({ morale: 1, fans: 1 }))
          ]
        })
      });
    }
    if (c.derby)
      out.push({
        key: "pre-derby",
        main: true,
        w: 8,
        style: "fan",
        q: () => ({
          topic: `\u041F\u0435\u0440\u0435\u0434 \u043C\u0430\u0442\u0447\u0435\u043C: ${c.derby.title}`,
          question: pick3([`\u0421\u0435\u0433\u043E\u0434\u043D\u044F ${c.derby.title.toLowerCase()} \u0441 \xAB${opp.short}\xBB. \u041E\u0441\u043E\u0431\u0430\u044F \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u043A\u0430?`, `\u0413\u043E\u0440\u043E\u0434 \u0436\u0434\u0451\u0442 \u0434\u0435\u0440\u0431\u0438. \u0427\u0442\u043E \u043F\u043E\u043E\u0431\u0435\u0449\u0430\u0435\u0442\u0435 \u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0430\u043C?`]),
          options: [
            opt2("fans", "\u041E\u0431\u0435\u0449\u0430\u044E \u043E\u0434\u043D\u043E: \u043D\u0438\u043A\u0442\u043E \u043D\u0435 \u0443\u0439\u0434\u0451\u0442 \u0441 \u0442\u0440\u0438\u0431\u0443\u043D \u0440\u0430\u0437\u043E\u0447\u0430\u0440\u043E\u0432\u0430\u043D\u043D\u044B\u043C.", fx({ fans: 3, morale: 1 })),
            opt2("provoke", `\xAB${opp.short}\xBB \u043D\u0430\u0441 \u0431\u043E\u0438\u0442\u0441\u044F. \u0418 \u043F\u0440\u0430\u0432\u0438\u043B\u044C\u043D\u043E \u0434\u0435\u043B\u0430\u0435\u0442.`, fx({ morale: 3, fans: 4, board: -2, tag: `press:feud:${opp.id}` })),
            opt2("calm", "\u0414\u0432\u0430 \u043E\u0447\u043A\u0430, \u043A\u0430\u043A \u0438 \u0432 \u043B\u044E\u0431\u043E\u043C \u0434\u0440\u0443\u0433\u043E\u043C \u043C\u0430\u0442\u0447\u0435.", fx({ board: 2, fans: -2 }))
          ]
        })
      });
    if (!series && c.oppRank <= 2 && T.record.gp >= 8)
      out.push({
        key: "pre-leader",
        main: true,
        w: 6,
        style: "analyst",
        q: () => ({
          topic: "\u041C\u0430\u0442\u0447 \u0441 \u043B\u0438\u0434\u0435\u0440\u043E\u043C",
          question: `\u0421\u0435\u0433\u043E\u0434\u043D\u044F \u043F\u0440\u043E\u0442\u0438\u0432 \u043B\u0438\u0434\u0435\u0440\u0430 \u2014 \xAB${opp.short}\xBB. \u042D\u0442\u043E \u044D\u043A\u0437\u0430\u043C\u0435\u043D \u0434\u043B\u044F \u043A\u043E\u043C\u0430\u043D\u0434\u044B?`,
          options: [
            opt2("exam", "\u0414\u0430, \u0438 \u043C\u044B \u0445\u043E\u0442\u0438\u043C \u0435\u0433\u043E \u0441\u0434\u0430\u0442\u044C \u043D\u0430 \u043E\u0442\u043B\u0438\u0447\u043D\u043E.", fx({ morale: 2, fans: 1 })),
            opt2("normal", "\u041E\u0431\u044B\u0447\u043D\u044B\u0439 \u043C\u0430\u0442\u0447. \u041B\u0438\u0434\u0435\u0440\u044B \u0442\u043E\u0436\u0435 \u043F\u0440\u043E\u0438\u0433\u0440\u044B\u0432\u0430\u044E\u0442.", fx({ morale: 1, board: 1 })),
            opt2("underdog", "\u0414\u0430\u0432\u043B\u0435\u043D\u0438\u0435 \u043D\u0430 \u043D\u0438\u0445 \u2014 \u043C\u044B \u043C\u043E\u0436\u0435\u043C \u0438\u0433\u0440\u0430\u0442\u044C \u0441\u0432\u043E\u0431\u043E\u0434\u043D\u043E.", fx({ morale: 2, board: -1 }))
          ]
        })
      });
    return out;
  }
  function centre(q) {
    for (const k of ["morale", "board", "fans"]) {
      const m = q.options.reduce((a, o) => a + o.effects[k], 0) / q.options.length;
      const shift = m > 0 ? Math.floor(m + 0.25) : Math.ceil(m - 0.25);
      if (shift) for (const o of q.options) o.effects[k] -= shift;
    }
    return q;
  }
  function assemble(main, extra, total, base) {
    const maxW = Math.max(...main.map((t) => t.w));
    const firsts = main.filter((t) => t.w === maxW);
    const chosen = [pick3(firsts)];
    const rest = [...main.filter((t) => !chosen.includes(t) && t.w >= 3 && t.key !== "win" && t.key !== "loss"), ...extra];
    while (chosen.length < total && rest.length) {
      const sum = rest.reduce((a, t) => a + t.w, 0);
      let r = Math.random() * sum, i = 0;
      while (i < rest.length - 1 && (r -= rest[i].w) > 0) i++;
      chosen.push(rest.splice(i, 1)[0]);
    }
    const used = /* @__PURE__ */ new Set();
    const qs = [];
    for (const t of chosen) {
      const raw = t.q();
      if (!raw) continue;
      const body = centre(raw);
      const pool = REPORTERS.filter((r) => !used.has(r.name));
      const rep = pool.filter((r) => r.style === t.style)[0] ?? pick3(pool);
      used.add(rep.name);
      qs.push({ ...body, reporter: `${rep.name}${rep.outlet ? `, ${rep.outlet}` : ""}` });
    }
    if (!qs.length) return null;
    const [first, ...queue] = qs;
    return { ...base, ...first, queue, step: 1, total: qs.length, totals: { morale: 0, board: 0, fans: 0 } };
  }
  function createPressConference(state, g, res) {
    const U = state.userTeamId;
    if (g.home !== U && g.away !== U) return null;
    const c = buildCtx(state, g, res);
    const main = resultTopics(c);
    const extra = contextTopics(c);
    const total = Math.random() < 0.45 ? 3 : 2;
    return assemble(main, extra, total, { id: pressSeq++ + state.day * 1e3, day: state.day, gameId: g.id, kind: "post", title: `\u041F\u043E\u0441\u043B\u0435 \u043C\u0430\u0442\u0447\u0430 \u0441 \xAB${c.opp.short}\xBB (${c.score})` });
  }
  function createPrePressConference(state, g) {
    const U = state.userTeamId;
    if (g.home !== U && g.away !== U) return null;
    const c = buildCtx(state, g, null);
    const main = preTopics(c);
    if (!main.length) return null;
    const extra = contextTopics(c).filter((t) => t.key.startsWith("fu-") || t.key === "injury" || t.key === "board" || t.key === "unhappy");
    return assemble(main, extra, extra.length && Math.random() < 0.6 ? 2 : 1, { id: pressSeq++ + state.day * 1e3, day: state.day, gameId: g.id, kind: "pre", title: `\u041F\u0435\u0440\u0435\u0434 \u043C\u0430\u0442\u0447\u0435\u043C \u0441 \xAB${c.opp.short}\xBB` });
  }
  function answerPressConference(state, optionId) {
    const pc = state.press;
    if (!pc) return null;
    if (!optionId) {
      state.press = null;
      remember(state, "skip");
      return `\u041F\u0440\u0435\u0441\u0441-\u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u044F (\xAB${pc.title ?? pc.topic}\xBB): \u0442\u0440\u0435\u043D\u0435\u0440 \u0443\u0448\u0451\u043B \u0431\u0435\u0437 \u043A\u043E\u043C\u043C\u0435\u043D\u0442\u0430\u0440\u0438\u0435\u0432.`;
    }
    const o = pc.options.find((x) => x.id === optionId);
    if (!o) return null;
    applyEffects(state, o.effects);
    const tot = pc.totals ?? (pc.totals = { morale: 0, board: 0, fans: 0 });
    tot.morale += o.effects.morale;
    tot.board += o.effects.board;
    tot.fans += o.effects.fans;
    const next = pc.queue?.shift();
    if (next) {
      Object.assign(pc, { topic: next.topic, question: next.question, options: next.options, reporter: next.reporter, step: (pc.step ?? 1) + 1 });
      return null;
    }
    state.press = null;
    const sign = (n) => n > 0 ? `+${n}` : String(n);
    const parts = [tot.morale && `\u043C\u043E\u0440\u0430\u043B\u044C ${sign(tot.morale)}`, tot.board && `\u0440\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u043E ${sign(tot.board)}`, tot.fans && `\u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 ${sign(tot.fans)}`].filter(Boolean);
    return `\u041F\u0440\u0435\u0441\u0441-\u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u044F (${pc.title ?? pc.topic}): \xAB${o.text}\xBB${parts.length ? " \u2014 \u0438\u0442\u043E\u0433: " + parts.join(", ") : ""}`;
  }
  var fanGateMult = (fans = 60) => 0.88 + clamp(fans, 0, 100) * 2e-3;
  function __godotResetPressSeq() {
    pressSeq = 1;
  }

  // src/game/preseason.ts
  var PRESEASON_TOURNAMENTS = [
    { name: "\u041C\u0435\u043C\u043E\u0440\u0438\u0430\u043B \u0420\u043E\u043C\u0430\u0437\u0430\u043D\u0430", host: "metallurg-mg", city: "\u041C\u0430\u0433\u043D\u0438\u0442\u043E\u0433\u043E\u0440\u0441\u043A" },
    { name: "\u041A\u0443\u0431\u043E\u043A \u0420\u0435\u0441\u043F\u0443\u0431\u043B\u0438\u043A\u0438 \u0411\u0430\u0448\u043A\u043E\u0440\u0442\u043E\u0441\u0442\u0430\u043D", host: "salavat", city: "\u0423\u0444\u0430" },
    { name: "\u041A\u0443\u0431\u043E\u043A \u041C\u0438\u043D\u0441\u043A\u0430", host: "dinamo-mn", city: "\u041C\u0438\u043D\u0441\u043A" },
    { name: "\u041A\u0443\u0431\u043E\u043A \u0413\u0443\u0431\u0435\u0440\u043D\u0430\u0442\u043E\u0440\u0430 \u041D\u0438\u0436\u0435\u0433\u043E\u0440\u043E\u0434\u0441\u043A\u043E\u0439 \u043E\u0431\u043B\u0430\u0441\u0442\u0438", host: "torpedo", city: "\u041D\u0438\u0436\u043D\u0438\u0439 \u041D\u043E\u0432\u0433\u043E\u0440\u043E\u0434" },
    { name: "\u0422\u0443\u0440\u043D\u0438\u0440 \u043F\u0430\u043C\u044F\u0442\u0438 \u041D\u0438\u043A\u043E\u043B\u0430\u044F \u041F\u0443\u0447\u043A\u043E\u0432\u0430", host: "ska", city: "\u0421\u0430\u043D\u043A\u0442-\u041F\u0435\u0442\u0435\u0440\u0431\u0443\u0440\u0433" },
    { name: "\u041A\u0443\u0431\u043E\u043A \u041C\u044D\u0440\u0430 \u041C\u043E\u0441\u043A\u0432\u044B", host: "cska", city: "\u041C\u043E\u0441\u043A\u0432\u0430" },
    { name: "Sochi Hockey Open", host: "sochi", city: "\u0421\u043E\u0447\u0438" },
    { name: "\u041A\u0443\u0431\u043E\u043A \u0411\u043B\u0438\u043D\u043E\u0432\u0430", host: "avangard", city: "\u041E\u043C\u0441\u043A" },
    { name: "\u041A\u0443\u0431\u043E\u043A \u0422\u0430\u0442\u043D\u0435\u0444\u0442\u0438", host: "akbars", city: "\u041A\u0430\u0437\u0430\u043D\u044C" },
    { name: "\u041A\u0443\u0431\u043E\u043A \u041F\u0440\u0435\u0437\u0438\u0434\u0435\u043D\u0442\u0430 \u0420\u0435\u0441\u043F\u0443\u0431\u043B\u0438\u043A\u0438 \u041A\u0430\u0437\u0430\u0445\u0441\u0442\u0430\u043D", host: "barys", city: "\u0410\u0441\u0442\u0430\u043D\u0430" }
  ];
  var MOSCOW = ["cska", "spartak", "dinamo-msk"];
  function shuffle(xs) {
    const a = [...xs];
    for (let i = a.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [a[i], a[j]] = [a[j], a[i]];
    }
    return a;
  }
  function createPreseason(state) {
    const U = state.teams[state.userTeamId];
    if (!U) return null;
    const valid = PRESEASON_TOURNAMENTS.filter((t) => state.teams[t.host]);
    let def = valid.find((t) => t.host === U.id) ?? (MOSCOW.includes(U.id) ? valid.find((t) => t.host === "cska") : void 0);
    if (!def) {
      const sameConf = valid.filter((t) => state.teams[t.host].conference === U.conference);
      def = shuffle(sameConf.length ? sameConf : valid)[0];
    }
    let name, host, city;
    if (def) ({ name, host, city } = def);
    else {
      host = U.id;
      city = U.city;
      name = `\u041A\u0443\u0431\u043E\u043A \u0433\u043E\u0440\u043E\u0434\u0430 ${U.city}`;
    }
    if (host === "cska" && MOSCOW.includes(U.id)) host = U.id;
    const pool = shuffle(state.teamOrder.filter((id) => id !== U.id && id !== host));
    const near = pool.filter((id) => state.teams[id].conference === state.teams[host].conference);
    const others = [...near, ...pool.filter((id) => !near.includes(id))];
    const teams = [host, ...host === U.id ? [] : [U.id], ...others].slice(0, 4);
    const year = seasonStartYear(state.league.season);
    const dates = [`${16} \u0430\u0432\u0433 ${year}`, `${18} \u0430\u0432\u0433 ${year}`, `${20} \u0430\u0432\u0433 ${year}`];
    const [a, b, c, d] = teams;
    const pairs = [
      [[a, b], [c, d]],
      [[a, c], [b, d]],
      [[a, d], [b, c]]
    ];
    const games = [];
    pairs.forEach((round2, r) => round2.forEach(([h, aw]) => games.push({ home: h, away: aw, date: dates[r] })));
    return { season: state.league.season, name, host, city, teams, games, done: false, tested: [] };
  }
  function preseasonTable(ps) {
    const rows = {};
    for (const id of ps.teams) rows[id] = { id, gp: 0, pts: 0, gf: 0, ga: 0 };
    for (const g of ps.games) {
      if (!g.result) continue;
      const r = g.result;
      const H = rows[g.home], A = rows[g.away];
      H.gp++;
      A.gp++;
      H.gf += r.home;
      H.ga += r.away;
      A.gf += r.away;
      A.ga += r.home;
      const beyond = !!(r.ot || r.so);
      const hw = r.home > r.away;
      (hw ? H : A).pts += beyond ? 2 : 3;
      if (beyond) (hw ? A : H).pts += 1;
    }
    return Object.values(rows).sort((x, y) => y.pts - x.pts || y.gf - y.ga - (x.gf - x.ga) || y.gf - x.gf);
  }
  var nextPreseasonRound = (ps) => {
    const i = ps.games.findIndex((g) => !g.result);
    return i < 0 ? -1 : Math.floor(i / 2);
  };
  function preseasonLineup(state, mode) {
    const U = state.teams[state.userTeamId];
    const P = state.players;
    const opts = lineupConstraintsFor(state, U.id);
    const base = sanitizeLineup(U.lineup, U.players, P, opts);
    if (mode === "main") return base;
    const young = U.players.filter((id) => P[id] && isYouthPlayer(P[id]) && !P[id].injury);
    if (!young.length) return base;
    const vets = U.players.map((id) => P[id]).filter((p) => p && !isYouthPlayer(p) && p.position !== "G").sort((a, b) => b.age - a.age).slice(0, Math.min(6, young.length)).map((p) => p.id);
    const pool = U.players.filter((id) => !vets.includes(id) && !P[id]?.injury);
    return autoLineup(pool, P, opts);
  }
  function play(state, g, userLineup) {
    const U = state.userTeamId;
    const lh = g.home === U && userLineup ? userLineup : prepareLineup(state, g.home);
    const la = g.away === U && userLineup ? userLineup : prepareLineup(state, g.away);
    const sim = new GameSim(buildSimTeam(state, g.home, lh), buildSimTeam(state, g.away, la), state.players, false, null);
    sim.quiet = true;
    const res = sim.runAll();
    g.result = {
      home: res.homeScore,
      away: res.awayScore,
      ot: res.ot || void 0,
      so: res.so || void 0,
      scorers: res.scorers.filter((x) => x.team === U).map((x) => x.scorer)
    };
    return [...res.homeDressed, ...res.awayDressed];
  }
  function playPreseasonRound(state, mode) {
    const ps = state.preseason;
    if (!ps || ps.done) return null;
    const round2 = nextPreseasonRound(ps);
    if (round2 < 0) return null;
    const U = state.teams[state.userTeamId];
    const P = state.players;
    const lineup = preseasonLineup(state, mode);
    let text = "";
    for (const g of ps.games.slice(round2 * 2, round2 * 2 + 2)) {
      if (g.result) continue;
      const mine = g.home === U.id || g.away === U.id;
      const dressed = play(state, g, mine ? lineup : null);
      if (!mine) continue;
      recordLineupChemistryGP(U, lineup);
      const used = dressed.filter((id) => P[id]?.teamId === U.id);
      for (const id of used) {
        const p = P[id];
        if (!ps.tested.includes(id)) ps.tested.push(id);
        if (isYouthPlayer(p)) {
          p.trainingXp = clamp((p.trainingXp ?? 0) + (mode === "youth" ? 9 : 4), 0, 99);
          p.morale = clamp(p.morale + (mode === "youth" ? 4 : 1), 30, 99);
        }
      }
      const r = g.result;
      const us = g.home === U.id ? r.home : r.away;
      const them = g.home === U.id ? r.away : r.home;
      const opp = state.teams[g.home === U.id ? g.away : g.home];
      text = `${ps.name}: ${U.short} \u2014 ${opp.short} ${us}:${them}${r.so ? " (\u0411)" : r.ot ? " (\u041E\u0422)" : ""}`;
    }
    return { text, finished: finishIfDone(state) };
  }
  function finishIfDone(state) {
    const ps = state.preseason;
    if (!ps || ps.done || ps.games.some((g) => !g.result)) return false;
    ps.done = true;
    ps.champion = preseasonTable(ps)[0]?.id;
    const U = state.teams[state.userTeamId];
    if (ps.champion === U.id) {
      state.fans = clamp((state.fans ?? 60) + 4, 0, 100);
      if (state.board) state.board.confidence = clamp(state.board.confidence + 3, 5, 100);
      for (const id of U.players) if (state.players[id]) state.players[id].morale = clamp(state.players[id].morale + 3, 30, 99);
    }
    return true;
  }
  function autoFinishPreseason(state) {
    const ps = state.preseason;
    if (!ps || ps.done) return false;
    let guard = 0;
    while (!ps.done && guard++ < 5) if (!playPreseasonRound(state, "main")) break;
    return ps.done;
  }
  var preseasonOpen = (state) => !!state.preseason && !state.preseason.done && state.phase === "season" && state.day === 0;

  // src/game/inbox.ts
  var SEV_ORDER = { urgent: 0, warn: 1, info: 2 };
  function buildInbox(state, includeDismissed = false) {
    const out = [];
    const U = state.teams[state.userTeamId];
    if (!U) return out;
    const P = state.players;
    const mine = U.players.map((id) => P[id]).filter(Boolean);
    const today = state.schedule[state.day] ?? [];
    const gameToday = today.find((g) => !g.played && (g.home === U.id || g.away === U.id)) ?? null;
    if (state.press) {
      out.push({ id: `press-${state.press.id}`, severity: "info", kind: "press", title: `\u041F\u0440\u0435\u0441\u0441-\u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u044F: ${state.press.topic}`, text: state.press.question, view: "dashboard" });
    }
    for (const e of state.roomEvents ?? []) {
      const left = e.expires - state.day;
      out.push({ id: `event-${e.id}`, severity: "warn", kind: "event", title: e.title, text: `${e.text} ${left <= 0 ? "\u041E\u0442\u0432\u0435\u0442\u0438\u0442\u044C \u043D\u0443\u0436\u043D\u043E \u0441\u0435\u0433\u043E\u0434\u043D\u044F." : `\u041E\u0442\u0432\u0435\u0442 \u0436\u0434\u0443\u0442 \u0435\u0449\u0451 ${left + 1} \u0434\u043D.`}`, view: "dashboard", playerId: e.playerIds[0] });
    }
    for (const pr of state.roomPromises ?? []) {
      const pg = promiseProgress(state, pr);
      if (pg.risk && pr.kind !== "scratch") out.push({ id: `promise-${pr.id}-${pr.played}`, severity: "info", kind: "promise", title: `\u041E\u0431\u0435\u0449\u0430\u043D\u0438\u0435 \u043F\u043E\u0434 \u0443\u0433\u0440\u043E\u0437\u043E\u0439: ${promiseLabel(state, pr)}`, text: pg.text, view: pr.kind === "extend" ? "contracts" : pr.kind === "callup" ? "roster" : "lines", playerId: pr.playerId });
    }
    if (preseasonOpen(state)) {
      const ps = state.preseason;
      out.push({ id: `preseason-${ps.season}`, severity: "info", kind: "preseason", title: `\u041F\u0440\u0435\u0434\u0441\u0435\u0437\u043E\u043D\u043A\u0430: ${ps.name}`, text: `\u0410\u0432\u0433\u0443\u0441\u0442, ${ps.city}. \u041F\u0440\u043E\u0432\u0435\u0440\u044C\u0442\u0435 \u0437\u0432\u0435\u043D\u044C\u044F \u0438 \u043C\u043E\u043B\u043E\u0434\u0451\u0436\u044C \u0434\u043E \u0441\u0442\u0430\u0440\u0442\u0430 \u0441\u0435\u0437\u043E\u043D\u0430 \u2014 \u043C\u0430\u0442\u0447\u0438 \u043D\u0435 \u0438\u0434\u0443\u0442 \u0432 \u0437\u0430\u0447\u0451\u0442.`, view: "dashboard" });
    }
    for (const o of state.offers) {
      const from = state.teams[o.from];
      const left = o.expires - state.day;
      out.push({
        id: `offer-${o.id}`,
        severity: left <= 1 ? "urgent" : "warn",
        kind: "offer",
        title: `\u041F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u043E\u0431\u043C\u0435\u043D\u0430 \u043E\u0442 \xAB${from?.name ?? o.from}\xBB`,
        text: `\u0425\u043E\u0442\u044F\u0442: ${o.get.map((id) => P[id]?.name).join(", ")} \xB7 \u0434\u0430\u044E\u0442: ${o.give.map((id) => P[id]?.name).join(", ")} \xB7 ${left <= 0 ? "\u0438\u0441\u0442\u0435\u043A\u0430\u0435\u0442 \u0441\u0435\u0433\u043E\u0434\u043D\u044F" : `\u0435\u0449\u0451 ${left + 1} \u0434\u043D.`}`,
        view: "trades"
      });
    }
    for (const r of state.rfaOffers ?? []) {
      const p = P[r.playerId];
      out.push({ id: `rfa-${r.id}`, severity: "urgent", kind: "rfa", title: `\u041E\u0444\u0444\u0435\u0440-\u0448\u0438\u0442 \u043D\u0430 ${p?.name ?? "\u0438\u0433\u0440\u043E\u043A\u0430"}`, text: "\u0414\u0440\u0443\u0433\u043E\u0439 \u043A\u043B\u0443\u0431 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0438\u043B \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u043D\u0430\u0448\u0435\u043C\u0443 \u041E\u0421\u0410. \u041D\u0443\u0436\u043D\u043E \u0440\u0435\u0448\u0438\u0442\u044C: \u0443\u0440\u0430\u0432\u043D\u044F\u0442\u044C \u0438\u043B\u0438 \u043F\u043E\u043B\u0443\u0447\u0438\u0442\u044C \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044E.", view: "contracts", playerId: r.playerId });
    }
    if (state.phase !== "offseason") {
      const L = U.lineup;
      const holes = [...L.F.flat(), ...L.D.flat()].filter((x) => !x).length + (L.starterG ? 0 : 1);
      if (holes > 0) out.push({ id: `lineup-${state.seasonNumber}-${holes}`, severity: "urgent", kind: "lineup", title: "\u041D\u0435\u043F\u043E\u043B\u043D\u044B\u0439 \u0441\u043E\u0441\u0442\u0430\u0432 \u043D\u0430 \u043C\u0430\u0442\u0447", text: `\u0412 \u0437\u0432\u0435\u043D\u044C\u044F\u0445 ${holes} \u043F\u0443\u0441\u0442\u044B\u0445 \u043C\u0435\u0441\u0442. \u0417\u0430\u043F\u043E\u043B\u043D\u0438\u0442\u0435 \u0441\u043E\u0441\u0442\u0430\u0432 \u0438\u043B\u0438 \u0432\u044B\u0437\u043E\u0432\u0438\u0442\u0435 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0438\u0437 ${FL()}.`, view: "lines" });
      const g = L.starterG ? P[L.starterG] : null;
      const fresh2 = goalieFreshness(g);
      if (gameToday && g && fresh2 < 62) {
        const b = L.backupG ? P[L.backupG] : null;
        const auto = U.tactics?.autoGoalie !== false && restTiredStarter(L, P);
        if (!auto) out.push({ id: `goalie-${state.day}`, severity: "warn", kind: "goalie", title: "\u0412\u0440\u0430\u0442\u0430\u0440\u044C \u0443\u0441\u0442\u0430\u043B", text: `${g.name}: \u0441\u0432\u0435\u0436\u0435\u0441\u0442\u044C ${fresh2}%${b ? `. ${b.name} \u0441\u0432\u0435\u0436 \u043D\u0430 ${goalieFreshness(b)}% \u2014 \u043C\u043E\u0436\u0435\u0442, \u0434\u0430\u0442\u044C \u0435\u043C\u0443 \u043C\u0430\u0442\u0447?` : ""}`, view: "lines", playerId: g.id });
      }
    }
    for (const p of mine) {
      if (!p.injury || p.injury.daySustained == null || state.day - p.injury.daySustained > 3) continue;
      out.push({
        id: `injury-${p.id}-${p.injury.daySustained}`,
        severity: p.injury.days >= 14 ? "warn" : "info",
        kind: "injury",
        title: `\u0422\u0440\u0430\u0432\u043C\u0430: ${p.name}`,
        text: `${p.injury.name}, \u0435\u0449\u0451 ${formatInjuryDays(p.injury.days)}.${p.injury.days >= 14 ? " \u041C\u043E\u0436\u043D\u043E \u043F\u0435\u0440\u0435\u0432\u0435\u0441\u0442\u0438 \u0432 \u0414\u0421\u0411\u0422 \u0438 \u043E\u0441\u0432\u043E\u0431\u043E\u0434\u0438\u0442\u044C \u043C\u0435\u0441\u0442\u043E \u043F\u043E\u0434 \u043F\u043E\u0442\u043E\u043B\u043A\u043E\u043C." : ""}`,
        view: "roster",
        playerId: p.id
      });
    }
    const ltir = mine.filter((p) => p.inLtir && !p.injury);
    if (ltir.length) out.push({ id: `ltir-${ltir.map((p) => p.id).join(",")}`, severity: "warn", kind: "ltir", title: "\u0418\u0433\u0440\u043E\u043A\u0438 \u0433\u043E\u0442\u043E\u0432\u044B \u0432\u044B\u0439\u0442\u0438 \u0438\u0437 \u0414\u0421\u0411\u0422", text: ltir.map((p) => p.name).join(", "), view: "club" });
    const cap = getCapSummary(state, U.id);
    if (cap.over) out.push({ id: `cap-${state.seasonNumber}-${cap.sanctionsActive ? "s" : "g"}`, severity: "urgent", kind: "cap", title: "\u041F\u0440\u0435\u0432\u044B\u0448\u0435\u043D \u043F\u043E\u0442\u043E\u043B\u043E\u043A \u0437\u0430\u0440\u043F\u043B\u0430\u0442", text: cap.sanctionsActive ? `\u0414\u0435\u0439\u0441\u0442\u0432\u0443\u044E\u0442 \u0441\u0430\u043D\u043A\u0446\u0438\u0438 ${LG()}: \u0448\u0442\u0440\u0430\u0444\u044B \u0438 \u0431\u043B\u043E\u043A\u0438\u0440\u043E\u0432\u043A\u0430 \u043B\u0438\u0434\u0435\u0440\u043E\u0432.` : `\u041B\u044C\u0433\u043E\u0442\u043D\u044B\u0439 \u043F\u0435\u0440\u0438\u043E\u0434: ${cap.graceDaysLeft} \u0434\u043D.`, view: "contracts" });
    if (state.phase === "season") {
      const regLen = state.schedule.length;
      const late = state.day >= regLen * 0.55;
      const expiring = mine.filter((p) => p.contract.years <= 1 && !p.contract.next && p.overall >= 70).sort((a, b) => b.overall - a.overall);
      if (late && expiring.length) {
        out.push({
          id: `contracts-${state.seasonNumber}-${expiring.length}`,
          severity: "warn",
          kind: "contract",
          title: `\u0418\u0441\u0442\u0435\u043A\u0430\u044E\u0442 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u044B: ${expiring.length}`,
          text: `${expiring.slice(0, 3).map((p) => `${p.name} (${p.overall})`).join(", ")}${expiring.length > 3 ? "\u2026" : ""}. \u041F\u0440\u043E\u0434\u043B\u0438\u0442\u0435 \u0441\u0435\u0439\u0447\u0430\u0441, \u043F\u043E\u043A\u0430 \u0438\u0433\u0440\u043E\u043A\u0438 \u043D\u0435 \u0432\u044B\u0448\u043B\u0438 \u043D\u0430 \u0440\u044B\u043D\u043E\u043A.`,
          view: "contracts"
        });
      }
      const w = tradeWindow(state);
      if (w.open && w.daysLeft <= 5 && w.windowId !== "offseason") {
        out.push({ id: `deadline-${w.windowId}`, severity: "info", kind: "deadline", title: `\u041E\u043A\u043D\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u0432 \u0437\u0430\u043A\u0440\u044B\u0432\u0430\u0435\u0442\u0441\u044F \u0447\u0435\u0440\u0435\u0437 ${w.daysLeft} \u0434\u043D.`, text: w.text, view: "trades" });
      }
    }
    for (const p of mine) {
      if (p.morale < 35 && p.overall >= 68 && !p.inVhl) {
        out.push({ id: `request-${p.id}-${state.seasonNumber}`, severity: "warn", kind: "request", title: `${p.name} \u043F\u0440\u043E\u0441\u0438\u0442 \u043E\u0431\u043C\u0435\u043D`, text: `\u041C\u043E\u0440\u0430\u043B\u044C ${p.morale}. \u0418\u0433\u0440\u043E\u043A \u043D\u0435\u0434\u043E\u0432\u043E\u043B\u0435\u043D \u0440\u043E\u043B\u044C\u044E \u2014 \u043F\u043E\u0433\u043E\u0432\u043E\u0440\u0438\u0442\u0435 \u0441 \u043D\u0438\u043C (\u0431\u043E\u043B\u044C\u0448\u0435 \u0438\u0433\u0440\u043E\u0432\u043E\u0433\u043E \u0432\u0440\u0435\u043C\u0435\u043D\u0438) \u0438\u043B\u0438 \u0432\u044B\u0441\u0442\u0430\u0432\u044C\u0442\u0435 \u043D\u0430 \u043E\u0431\u043C\u0435\u043D.`, view: "trades", playerId: p.id });
      }
    }
    const unhappy = mine.filter((p) => p.morale >= 35 && p.morale < 45);
    if (unhappy.length >= 3) out.push({ id: `morale-${state.day >> 3}`, severity: "info", kind: "morale", title: `\u041D\u0438\u0437\u043A\u0430\u044F \u043C\u043E\u0440\u0430\u043B\u044C \u0443 ${unhappy.length} \u0438\u0433\u0440\u043E\u043A\u043E\u0432`, text: unhappy.slice(0, 4).map((p) => p.name).join(", "), view: "management" });
    if (state.board && state.board.confidence < 35) out.push({ id: `board-${state.day >> 3}`, severity: "warn", kind: "board", title: "\u0420\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u043E \u0442\u0435\u0440\u044F\u0435\u0442 \u0442\u0435\u0440\u043F\u0435\u043D\u0438\u0435", text: `\u0414\u043E\u0432\u0435\u0440\u0438\u0435 ${state.board.confidence}/100. \u0417\u0430\u0434\u0430\u0447\u0430 \u0441\u0435\u0437\u043E\u043D\u0430: ${state.board.text.toLowerCase()}.`, view: "dashboard" });
    if (state.phase !== "playoffs") {
      const sc = ensureScouting(state);
      const free2 = scoutSlots(state) - sc.assignments.length;
      if (free2 > 0) out.push({ id: `scout-${free2}-${state.day >> 4}`, severity: "info", kind: "scout", title: `\u0421\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0435 \u0441\u043A\u0430\u0443\u0442\u044B: ${free2}`, text: "\u041E\u0442\u043F\u0440\u0430\u0432\u044C\u0442\u0435 \u0441\u043A\u0430\u0443\u0442\u043E\u0432 \u0438\u0437\u0443\u0447\u0430\u0442\u044C \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0438\u043B\u0438 \u043A\u043B\u0443\u0431\u044B \u2014 \u0440\u0435\u0439\u0442\u0438\u043D\u0433\u0438 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u043E\u0432 \u0441\u0442\u0430\u043D\u0443\u0442 \u0442\u043E\u0447\u043D\u044B\u043C\u0438.", view: "trades" });
    }
    const dismissed = state.inboxDismissed ?? {};
    return out.filter((t) => includeDismissed || dismissed[t.id] === void 0).sort((a, b) => SEV_ORDER[a.severity] - SEV_ORDER[b.severity]);
  }
  var blockingTasks = (state) => buildInbox(state).filter((t) => t.severity === "urgent" || t.kind === "offer" || t.kind === "request" || t.kind === "event");

  // src/game/offseason.ts
  function toFreeAgency(state, id, keepRightsTeamId) {
    const p = state.players[id];
    if (!p) return;
    if (p.teamId) {
      const t = state.teams[p.teamId];
      t.players = t.players.filter((x) => x !== id);
      ensureCaptains(t, state.players);
      const opts = lineupConstraintsFor(state, t.id);
      t.lineup = t.id === state.userTeamId ? sanitizeLineup(t.lineup, t.players, state.players, opts) : autoLineup(t.players, state.players, opts);
    }
    p.teamId = null;
    p.inVhl = false;
    p.inLtir = false;
    p.playingThroughInjury = false;
    p.nmc = false;
    p.rightsTeamId = keepRightsTeamId && isRfaEligibleAge(p.age) ? keepRightsTeamId : null;
    p.contract = { salary: 0, years: 0 };
    delete p.tradeFlag;
    delete p.talks;
    if (!state.freeAgents.includes(id)) state.freeAgents.push(id);
    clearTradeCache();
  }
  var aiYears = (age) => 1 + Math.floor(Math.random() * Math.min(3, maxYears(age)));
  var recordSeasonHistoryOnce = recordSeasonHistory;
  function startOffseason(state) {
    recordSeasonHistoryOnce(state);
    state.waivers = [];
    state.rfaOffers = [];
    for (const c of state.teams[state.userTeamId]?.coaches ?? []) if (c.contract) c.contract.years = Math.max(0, c.contract.years - 1);
    delete state.coachTalks;
    const retired = processVeteranRetirements(state, (txt, tid) => addNews(state, "milestone", txt, tid));
    const P = state.players;
    const progressions = [];
    for (const id in P) {
      const p = P[id];
      const wasYouth = isYouthPlayer(p);
      const planUsed = wasYouth ? getPlayerPlan(p).id : void 0;
      const from = p.overall;
      progressPlayerWithTraining(p);
      if (isYouthPlayer(p) && !p.trainingPlan) p.trainingPlan = recommendYouthPlan(p);
      if (p.teamId && p.overall !== from) {
        progressions.push({ id, from, to: p.overall, plan: planUsed });
      }
      p.fatigue = 0;
      if (p.teamId !== state.userTeamId && p.inVhl) {
        const club = p.teamId ? state.teams[p.teamId] : null;
        if (club && activeKhlCount(club.players, P) < 30) p.inVhl = false;
      }
      const c = p.contract;
      c.years = Math.max(0, c.years - 1);
      if (c.years === 0 && c.next) {
        p.contract = { salary: c.next.salary, years: c.next.years, ...c.next.twoWay !== void 0 ? { twoWay: c.next.twoWay } : {}, ...c.next.bonuses?.length ? { bonuses: c.next.bonuses } : {} };
      }
      delete p.talks;
    }
    const expiring = [];
    for (const t of Object.values(state.teams)) {
      const cap = teamSalaryCap(state, t.id);
      t.deadCap = 0;
      t.capViolationDays = 0;
      t.capViolationGames = 0;
      t.capFinesTotal = 0;
      t.roadStreak = 0;
      if (t.id === state.userTeamId) {
        for (const id of t.players) {
          if (P[id] && P[id].contract.years === 0) {
            if (isRfaEligibleAge(P[id].age)) P[id].rightsTeamId = t.id;
            expiring.push(id);
          }
        }
        ensureCaptains(t, P);
        continue;
      }
      const fl = teamForeignLimit(t, state.league.foreignLimit);
      for (const id of [...t.players]) {
        const p = P[id];
        if (!p || p.contract.years !== 0) continue;
        const salary = salaryDemand(p.overall, p.age, p.potential);
        const legAfter = countRosterLegionnaires(t.players, P);
        const overLeg = fl !== null && isLegionnaire(p) && legAfter > fl;
        if (!overLeg && Math.random() < 0.78 && payroll(t.players, P) + salary <= cap) {
          p.contract = { salary, years: aiYears(p.age) };
          if (p.age >= 29 && p.overall >= 85 && p.contract.years >= 2) p.nmc = true;
        } else {
          const keepRfa = isRfaEligibleAge(p.age) && p.overall >= 70 ? t.id : null;
          toFreeAgency(state, id, keepRfa);
        }
      }
      ensureCaptains(t, P);
    }
    const orderWorstFirst = [...state.teamOrder].sort((a, b) => compareTeams(state.teams[b], state.teams[a]));
    const draft = createJuniorDraft(state, orderWorstFirst);
    addNews(
      state,
      "info",
      `\u041E\u0442\u043A\u0440\u044B\u0442\u0430 \u042F\u0440\u043C\u0430\u0440\u043A\u0430 \u044E\u043D\u0438\u043E\u0440\u043E\u0432 ${LG()} \u0438 \u0432\u044B\u043F\u0443\u0441\u043A \u0430\u043A\u0430\u0434\u0435\u043C\u0438\u0439 \u041C\u0425\u041B (${draft.rounds} \u0440\u0430\u0443\u043D\u0434\u0430): \u0432\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u043C\u043E\u043B\u043E\u0434\u044B\u0445 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 17\u201319 \u043B\u0435\u0442 \u0432 \u0440\u0430\u0437\u0434\u0435\u043B\u0435 \xAB\u041C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u044C\u0435\xBB.`,
      state.userTeamId
    );
    clearTradeCache();
    return { expiring, progressions, revenue: 0, retired, draft };
  }
  function letGoUser(state, id) {
    const p = state.players[id];
    toFreeAgency(state, id, null);
    if (state.offseason) state.offseason.expiring = state.offseason.expiring.filter((x) => x !== id);
    if (p) addNews(state, "trade", `${p.name} \u043F\u043E\u043A\u0438\u0434\u0430\u0435\u0442 ${state.teams[state.userTeamId].name} \u043A\u0430\u043A \u043D\u0435\u043E\u0433\u0440\u0430\u043D\u0438\u0447\u0435\u043D\u043D\u043E \u0441\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0439 \u0430\u0433\u0435\u043D\u0442`, state.userTeamId);
  }
  function qualifyUserRfa(state, id) {
    const p = state.players[id];
    const U = state.userTeamId;
    if (!p || p.teamId !== U) return "\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D";
    if (!isRfaEligibleAge(p.age)) return `${p.name} \u0434\u043E\u0441\u0442\u0438\u0433 28 \u043B\u0435\u0442 \u0438 \u0438\u043C\u0435\u0435\u0442 \u0441\u0442\u0430\u0442\u0443\u0441 \u041D\u0421\u0410`;
    toFreeAgency(state, id, U);
    if (state.offseason) state.offseason.expiring = state.offseason.expiring.filter((x) => x !== id);
    addNews(
      state,
      "trade",
      `\xAB${state.teams[U].name}\xBB \u0441\u0434\u0435\u043B\u0430\u043B\u0430 \u043A\u0432\u0430\u043B\u0438\u0444\u0438\u043A\u0430\u0446\u0438\u043E\u043D\u043D\u043E\u0435 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 ${p.name} (\u041E\u0421\u0410) \u0438 \u0437\u0430\u043A\u0440\u0435\u043F\u0438\u043B\u0430 \u0441\u043F\u043E\u0440\u0442\u0438\u0432\u043D\u044B\u0435 \u043F\u0440\u0430\u0432\u0430 \u0432 ${LG()}.`,
      U
    );
    if (Math.random() < 0.45) {
      const nextId = (state.rfaOffers?.length ?? 0) + Date.now();
      const sheet = maybeGenerateAiRfaOffer(state, nextId);
      if (sheet) {
        state.rfaOffers ?? (state.rfaOffers = []);
        state.rfaOffers.push(sheet);
        const from = state.teams[sheet.fromTeamId];
        addNews(
          state,
          "offer",
          `\u041E\u0424\u0424\u0415\u0420\u0428\u0418\u0422 ${LG()}: \xAB${from.name}\xBB \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0438\u043B \u0432\u0430\u0448\u0435\u043C\u0443 \u041E\u0421\u0410 ${state.players[sheet.playerId].name} \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 ${formatMoney(sheet.salary)} \xD7 ${sheet.years} \u0433. \u041F\u043E\u0432\u0442\u043E\u0440\u0438\u0442\u0435 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u0438\u043B\u0438 \u043F\u043E\u043B\u0443\u0447\u0438\u0442\u0435 \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044E ${formatMoney(sheet.compensation)}!`,
          U
        );
      }
    }
    return null;
  }
  function fillRoster(state, t) {
    const P = state.players;
    const cap = teamSalaryCap(state, t.id);
    const fl = teamForeignLimit(t, state.league.foreignLimit);
    const need = (g, min) => {
      let n = t.players.filter((id) => groupOf2(P[id]) === g).length;
      while (n < min) {
        const curLeg = countRosterLegionnaires(t.players, P);
        const best = state.freeAgents.map((id) => P[id]).filter(
          (p) => p && groupOf2(p) === g && (!p.rightsTeamId || p.rightsTeamId === t.id || p.rightsTeamId !== state.userTeamId) && (fl === null || !isLegionnaire(p) || curLeg < fl)
        ).sort(byOvr)[0];
        if (!best) break;
        const salary = salaryDemand(best.overall, best.age, best.potential);
        if (t.players.length >= 18 && payroll(t.players, P) + salary > cap) break;
        best.contract = { salary, years: aiYears(best.age) };
        best.teamId = t.id;
        best.rightsTeamId = isRfaEligibleAge(best.age) ? t.id : null;
        t.players.push(best.id);
        state.freeAgents = state.freeAgents.filter((x) => x !== best.id);
        n++;
      }
    };
    need("F", 12);
    need("D", 6);
    need("G", 2);
  }
  function nextSeasonLabel(s) {
    const m = /^(\d{4})\/(\d{2})$/.exec(s);
    if (!m) return s + " \u2022 2";
    const y = parseInt(m[1], 10) + 1;
    return `${y}/${String((y + 1) % 100).padStart(2, "0")}`;
  }
  function beginNewSeason(state) {
    const plan = state.offseason;
    if (plan?.draft && !plan.draft.completed) {
      autoCompleteDraft(state, plan.draft);
    }
    if (plan) {
      for (const id of [...plan.expiring]) {
        const p = state.players[id];
        const keepRights = p && isRfaEligibleAge(p.age) ? state.userTeamId : null;
        toFreeAgency(state, id, keepRights);
      }
    }
    recordSeasonHistoryOnce(state);
    const user = state.teams[state.userTeamId];
    for (const t of Object.values(state.teams)) if (t.id !== user.id) fillRoster(state, t);
    const P = state.players;
    for (const id in P) {
      const p = P[id];
      p.stats = emptyStats();
      p.injury = null;
      p.inLtir = false;
      p.playingThroughInjury = false;
      p.fatigue = 0;
      delete p.seasonGrowth;
      p.morale = 70 + Math.round(Math.random() * 10);
      delete p.talks;
    }
    state.seasonNumber += 1;
    state.league.season = nextSeasonLabel(state.league.season);
    resetSeasonSplits(state);
    state.waivers = [];
    state.rfaOffers = [];
    state.allStar = null;
    for (const t of Object.values(state.teams)) {
      const management = ensureTeamManagement(t);
      management.load = 10;
      management.familiarity = 100;
      management.focusDays = 0;
      management.meetingCooldown = 0;
      management.staffCooldown = { head: 0, assistant: 0 };
      management.disciplineDays = 0;
      management.trust = Math.max(60, management.trust);
      t.record = emptyRecord();
      t.seed = null;
      t.deadCap = 0;
      t.capViolationDays = 0;
      t.capViolationGames = 0;
      t.capFinesTotal = 0;
      t.roadStreak = 0;
      t.seasonGateRevenue = 0;
      t.tactics ?? (t.tactics = defaultTactics());
      ensureCaptains(t, P);
      const opts = lineupConstraintsFor(state, t.id);
      t.lineup = t.id === user.id ? sanitizeLineup(t.lineup, t.players, P, opts) : autoLineup(t.players, P, opts);
    }
    const { days, nextId } = buildSchedule(state.teamOrder.map((id) => state.teams[id]), state.league.gamesPerTeam, 1, state.league.season, eventBreaks(seasonEvents(state)));
    state.schedule = days;
    state.day = 0;
    state.nextGameId = nextId;
    state.phase = "season";
    state.playoffs = null;
    state.offseason = null;
    state.offers = [];
    state.deadlinePassed = false;
    state.announcedWindows = [];
    clearTradeCache();
    setBoardGoal(state);
    ageScoutingReports(state);
    state.press = null;
    state.preseason = createPreseason(state);
    const fs = user.players.filter((id) => groupOf2(P[id]) === "F").length;
    const ds = user.players.filter((id) => isDefense(P[id])).length;
    const gs = user.players.filter((id) => isGoalie(P[id])).length;
    addNews(
      state,
      "info",
      `\u0421\u0442\u0430\u0440\u0442\u0443\u0435\u0442 \u0441\u0435\u0437\u043E\u043D ${state.league.season}. \u0421\u043E\u0441\u0442\u0430\u0432 ${user.name}: ${fs} \u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u0445, ${ds} \u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A\u043E\u0432, ${gs} \u0432\u0440\u0430\u0442\u0430\u0440\u044F. \u0424\u041E\u0422: ${formatMoney(payroll(user.players, P))}. \u0417\u0430\u0434\u0430\u0447\u0430 \u0440\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u0430: ${state.board.text.toLowerCase()}.`,
      user.id
    );
  }

  // src/game/storage.ts
  function storageError() {
    throw Error("storageError unavailable in Godot");
  }
  function writeSave() {
    throw Error("writeSave unavailable in Godot");
  }

  // src/game/state.ts
  function runAllStarWeekend(state, ev) {
    const asg = simulateAllStarWeekend(state, ev);
    if (!asg) return false;
    state.allStar = asg;
    const cfg = ev?.config;
    const starIds = asg.teams ? asg.teams.flatMap((t) => t.roster) : [...asg.westRoster, ...asg.eastRoster];
    const starSet = new Set(starIds);
    const moraleGain = cfg?.moraleBoost ?? 8;
    const fatigueDrop = cfg?.fatigueRelief ?? 18;
    for (const p of Object.values(state.players)) {
      if (!p) continue;
      if (starSet.has(p.id)) {
        p.morale = clamp(p.morale + moraleGain, 30, 99);
      } else if (isGoalie(p) && (p.fatigue ?? 0) > 0) {
        p.fatigue = Math.max(0, (p.fatigue ?? 0) - fatigueDrop);
      }
      if (cfg?.injuryRecoveryDays && p.injury && p.injury.days > 0) {
        p.injury.days = Math.max(0, p.injury.days - cfg.injuryRecoveryDays);
        if (p.injury.days === 0) p.injury = null;
      }
    }
    if (cfg?.fanBoost) {
      state.fans = clamp((state.fans ?? 60) + cfg.fanBoost, 0, 100);
    }
    const perPlayerBonus = asg.mediaBonusPerPlayer ?? cfg?.mediaBonusPerPlayer ?? 15e6;
    const mvpExtra = state.players[asg.mvpId]?.teamId === state.userTeamId ? asg.mvpBonus ?? cfg?.mvpBonus ?? 0 : 0;
    const userBonus = asg.userSelectedIds.length * perPlayerBonus + mvpExtra + (cfg?.budgetBonus ?? 0);
    if (userBonus > 0) {
      const ut = state.teams[state.userTeamId];
      ut.budget += userBonus;
      ut.seasonGateRevenue = (ut.seasonGateRevenue ?? 0) + userBonus;
    }
    const mvpName = state.players[asg.mvpId]?.name ?? "\u2014";
    const fastName = state.players[asg.fastestSkaterId]?.name ?? "\u2014";
    const hardName = state.players[asg.hardestShotId]?.name ?? "\u2014";
    const userNames = asg.userSelectedIds.map((id) => state.players[id]?.name).filter(Boolean);
    const place = [asg.city, asg.arena].filter(Boolean).join(", ");
    const placeStr = place ? ` (${place})` : "";
    const heading = asg.title ?? `\u041D\u0435\u0434\u0435\u043B\u044F \u0417\u0432\u0451\u0437\u0434 ${LG()}`;
    const scoreStr = asg.final ? `\u0424\u0438\u043D\u0430\u043B: ${asg.final.a} \u2014 ${asg.final.b} ${asg.final.scoreA}:${asg.final.scoreB}` : `\u0417\u0430\u043F\u0430\u0434 \u2014 \u0412\u043E\u0441\u0442\u043E\u043A ${asg.westScore}:${asg.eastScore}`;
    const skillsStr = asg.skillsContest === false ? "" : `, \u043A\u0440\u0443\u0433 \u043D\u0430 \u0441\u043A\u043E\u0440\u043E\u0441\u0442\u044C \u2014 ${fastName}, \u0441\u0438\u043B\u0430 \u0431\u0440\u043E\u0441\u043A\u0430 \u2014 ${hardName}`;
    const bonusParts = [];
    if (moraleGain > 0) bonusParts.push(`+${moraleGain} \u043A \u043C\u043E\u0440\u0430\u043B\u0438`);
    if (userBonus > 0) bonusParts.push(`\u043C\u0435\u0434\u0438\u0430-\u0431\u043E\u043D\u0443\u0441 +${formatMoney(userBonus)}`);
    const userTail = userNames.length ? ` \u041E\u0442 \u043D\u0430\u0448\u0435\u0433\u043E \u043A\u043B\u0443\u0431\u0430 \u0441\u044B\u0433\u0440\u0430\u043B\u0438: ${userNames.join(", ")}${bonusParts.length ? ` (${bonusParts.join(", ")})` : ""}.` : "";
    addNews(
      state,
      "milestone",
      `\u2605 ${heading}${placeStr}: ${scoreStr}! MVP \u2014 ${mvpName}${skillsStr}.${userTail}`,
      state.userTeamId
    );
    return true;
  }
  var Store = class {
    constructor() {
      __publicField(this, "state", null);
      __publicField(this, "listeners", /* @__PURE__ */ new Set());
      __publicField(this, "statusListeners", /* @__PURE__ */ new Set());
      __publicField(this, "saveTimer", null);
      __publicField(this, "queue", Promise.resolve());
      __publicField(this, "status", { state: "idle", at: 0 });
      __publicField(this, "get", () => this.state);
      __publicField(this, "getStatus", () => this.status);
      __publicField(this, "subscribe", (l) => {
        this.listeners.add(l);
        return () => {
          this.listeners.delete(l);
        };
      });
      __publicField(this, "subscribeStatus", (l) => {
        this.statusListeners.add(l);
        return () => {
          this.statusListeners.delete(l);
        };
      });
    }
    emit() {
      for (const l of this.listeners) l();
    }
    setStatus(s) {
      this.status = s;
      for (const l of this.statusListeners) l();
    }
    update(fn) {
      if (!this.state) return;
      fn(this.state);
      this.state = { ...this.state };
      setCurrentLeague(this.state.league?.name, this.state.league?.farm);
      this.emit();
      this.scheduleSave();
    }
    /** Replace the active career (or close it with null). Call flush() first if the current one must be kept. */
    set(s) {
      if (this.saveTimer) clearTimeout(this.saveTimer);
      this.saveTimer = null;
      this.state = s;
      setCurrentLeague(s?.league?.name, s?.league?.farm);
      this.emit();
      if (s) this.scheduleSave();
      else this.setStatus({ state: "idle", at: 0 });
    }
    scheduleSave() {
      if (this.saveTimer) clearTimeout(this.saveTimer);
      this.saveTimer = setTimeout(() => {
        this.saveTimer = null;
        void this.saveNow();
      }, 500);
    }
    /** Write the active career to its slot right now. Resolves to false if the write failed. */
    saveNow() {
      if (this.saveTimer) clearTimeout(this.saveTimer);
      this.saveTimer = null;
      const captured = this.state;
      if (!captured) return this.queue.then(() => true);
      this.setStatus({ state: "saving", at: Date.now() });
      const job = this.queue.then(async () => {
        const cur = this.state && this.state.saveId === captured.saveId ? this.state : captured;
        try {
          await writeSave(buildMeta(cur), snapshot(cur));
          this.setStatus({ state: "saved", at: Date.now() });
          return true;
        } catch (e) {
          this.setStatus({ state: "error", at: Date.now(), error: storageError(e) });
          return false;
        }
      });
      this.queue = job.then(() => void 0);
      return job;
    }
    /** Finish any pending or running write. */
    flush() {
      if (this.saveTimer) return this.saveNow();
      return this.queue.then(() => this.status.state !== "error");
    }
  };
  var store = new Store();
  if (typeof window !== "undefined") {
    window.addEventListener("pagehide", () => void store.flush());
    document.addEventListener("visibilitychange", () => {
      if (document.visibilityState === "hidden") void store.flush();
    });
  }
  function snapshot(s) {
    const U = s.userTeamId;
    const userPlayedIds = [];
    for (const day of s.schedule) {
      for (const g of day) {
        if (g.played && g.result?.shotMap && (g.home === U || g.away === U)) userPlayedIds.push(g.id);
      }
    }
    const keepShots = new Set(userPlayedIds.slice(-12));
    return {
      ...s,
      schedule: s.schedule.map(
        (day) => day.map((g) => {
          const r = g.result;
          if (!r) return g;
          const lines = {};
          for (const gid of [r.homeGoalie, r.awayGoalie]) if (gid && r.lines[gid]) lines[gid] = r.lines[gid];
          const shotMap = keepShots.has(g.id) ? r.shotMap : void 0;
          return { ...g, result: { ...r, events: [], homeDressed: [], awayDressed: [], lines, shotMap } };
        })
      )
    };
  }
  function buildMeta(s) {
    const U = s.teams[s.userTeamId];
    const r = U.record;
    return {
      id: s.saveId,
      name: s.saveName,
      teamId: U.id,
      teamName: U.name,
      teamShort: U.short,
      city: U.city,
      primaryColor: U.primaryColor,
      secondaryColor: U.secondaryColor,
      ...U.logo ? { logo: U.logo } : {},
      league: s.league.name,
      ...s.mod?.name ? { mod: s.mod.name } : {},
      season: s.league.season,
      seasonNumber: s.seasonNumber,
      phase: s.phase,
      day: s.day,
      totalDays: s.schedule.length,
      gp: r.gp,
      gamesPerTeam: s.league.gamesPerTeam,
      wins: r.w + r.otw + r.sow,
      losses: r.l + r.otl + r.sol,
      points: r.points,
      place: rankConference(s, U.conference).indexOf(U) + 1,
      conference: U.conference,
      trophies: s.trophies.length,
      createdAt: s.createdAt,
      updatedAt: Date.now()
    };
  }
  var newsId = 1;
  function addNews(state, type, text, team, game) {
    state.news.unshift({ id: newsId++, day: state.day, type, text, team, game });
    if (state.news.length > 250) state.news.length = 250;
  }
  function compareTeams(a, b) {
    const ra = a.record;
    const rb = b.record;
    return rb.points - ra.points || rb.w - ra.w || rb.w + rb.otw - (ra.w + ra.otw) || rb.gf - rb.ga - (ra.gf - ra.ga) || rb.gf - ra.gf;
  }
  function rankConference(state, conf) {
    return state.teamOrder.map((id) => state.teams[id]).filter((t) => t.conference === conf).sort(compareTeams);
  }
  function rankAll(state) {
    return state.teamOrder.map((id) => state.teams[id]).sort(compareTeams);
  }
  var roundName = (r) => ["1/8 \u0444\u0438\u043D\u0430\u043B\u0430", "1/4 \u0444\u0438\u043D\u0430\u043B\u0430", "\u0424\u0438\u043D\u0430\u043B \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438", "\u0424\u0438\u043D\u0430\u043B \u041A\u0443\u0431\u043A\u0430 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430"][r] ?? "\u041F\u043B\u0435\u0439-\u043E\u0444\u0444";
  function setUserLineup(L) {
    store.update((s) => {
      s.teams[s.userTeamId].lineup = L;
    });
  }
  function autoFillLineup() {
    store.update((s) => {
      const t = s.teams[s.userTeamId];
      t.lineup = autoLineup(t.players, s.players, lineupConstraintsFor(s, t.id));
    });
  }
  function swapStarterBackup() {
    store.update((s) => {
      const L = s.teams[s.userTeamId].lineup;
      if (!L.backupG) return;
      const prev = L.starterG;
      L.starterG = L.backupG;
      L.backupG = prev;
    });
  }
  function setTeamRole(playerId, role) {
    store.update((s) => {
      const t = s.teams[s.userTeamId];
      const p = s.players[playerId];
      if (!p || p.teamId !== t.id || isGoalie(p)) return;
      assignTeamRole(t, s.players, playerId, role);
    });
  }
  function setUserTactics(patch) {
    store.update((s) => {
      const t = s.teams[s.userTeamId];
      t.tactics = { ...getTeamTactics(t), ...patch };
    });
  }
  function coachingAction(action) {
    if (!store.get()) return "\u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u0437\u0430\u0433\u0440\u0443\u0437\u0438\u0442\u0435 \u043A\u0430\u0440\u044C\u0435\u0440\u0443.";
    let error = null;
    store.update((s) => {
      error = action(s);
      if (!error) addNews(s, "info", s.teams[s.userTeamId].management?.lastAction ?? "\u0420\u0435\u0448\u0435\u043D\u0438\u0435 \u0448\u0442\u0430\u0431\u0430 \u043F\u0440\u0438\u043D\u044F\u0442\u043E.", s.userTeamId);
    });
    return error;
  }
  function pitchToPlayer(id, pitch) {
    let out = { ok: false, text: "\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D" };
    store.update((s) => {
      const p = s.players[id];
      if (!p || p.teamId && p.teamId !== s.userTeamId) return;
      if (talksLeft(s, p) <= 0) {
        out = { ok: false, text: `${p.name} \u043F\u0440\u0435\u0440\u0432\u0430\u043B \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B.` };
        return;
      }
      const r = pitchPlayer(s, p, s.userTeamId, pitch);
      out = { ok: r.ok, text: r.ok ? `${r.text} (${r.delta >= 0 ? "+" : ""}${r.delta} \u043A \u0438\u043D\u0442\u0435\u0440\u0435\u0441\u0443)` : r.text };
    });
    return out;
  }
  function pitchToCoach(id, pitch, years) {
    let out = { ok: false, text: "\u0422\u0440\u0435\u043D\u0435\u0440 \u0443\u0436\u0435 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D" };
    store.update((s) => {
      const c = s.coachMarket?.find((x) => x.id === id);
      if (!c) return;
      if (coachTalks(s, c).left <= 0) {
        out = { ok: false, text: `${c.name} \u043F\u0440\u0435\u0440\u0432\u0430\u043B \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B.` };
        return;
      }
      const r = pitchCoach(s, c, s.userTeamId, pitch, years);
      out = { ok: r.ok, text: r.ok ? `${r.text} (${r.delta >= 0 ? "+" : ""}${r.delta} \u043A \u0438\u043D\u0442\u0435\u0440\u0435\u0441\u0443)` : r.text };
    });
    return out;
  }
  function offerCoachContract(id, role, terms) {
    let out = { ok: false, text: "\u0422\u0440\u0435\u043D\u0435\u0440 \u0443\u0436\u0435 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D", left: 0 };
    store.update((s) => {
      const c = s.coachMarket?.find((x) => x.id === id);
      if (!c) return;
      const clean = { salary: Math.max(0, Math.round(terms.salary / 1e5) * 1e5), years: Math.round(terms.years), signingBonus: Math.max(0, Math.round(terms.signingBonus / 1e5) * 1e5), bonuses: sanitizeBonuses(terms.bonuses).filter((b) => bonusKindsFor(null).includes(b.kind)) };
      const t = s.teams[s.userTeamId];
      const m = t.management;
      if (m && m.staffCooldown[role] > 0 && t.coaches?.some((x) => x.role === role && !x.acting)) {
        out = { ok: false, text: `\u0421\u043B\u0435\u0434\u0443\u044E\u0449\u0430\u044F \u0441\u043C\u0435\u043D\u0430 \u043D\u0430 \u044D\u0442\u043E\u0439 \u0434\u043E\u043B\u0436\u043D\u043E\u0441\u0442\u0438 \u0447\u0435\u0440\u0435\u0437 ${Math.ceil(m.staffCooldown[role])} \u0434\u043D.`, left: coachTalks(s, c).left };
        return;
      }
      const guarantee = !!coachTalks(s, c).pitched?.includes("authority");
      const v = evaluateCoachOffer(s, c, role, clean);
      if (!v.accept) {
        out = { ok: false, text: v.text, left: v.left, tone: v.tone, counter: v.counter };
        return;
      }
      const err = hireCoach(s, id, role, { salary: clean.salary, contract: coachContractFrom(clean, guarantee) });
      if (err) {
        out = { ok: false, text: err, left: v.left };
        return;
      }
      if (s.coachTalks) delete s.coachTalks[id];
      const extra = [clean.signingBonus ? `\u043F\u043E\u0434\u044A\u0451\u043C\u043D\u044B\u0435 ${formatMoney(clean.signingBonus)}` : "", clean.bonuses.length ? `\u0431\u043E\u043D\u0443\u0441\u044B: ${clean.bonuses.map((b) => `${bonusText(b)} \u2014 ${formatMoney(b.amount)}`).join(", ")}` : "", guarantee ? "\u0433\u0430\u0440\u0430\u043D\u0442\u0438\u044F \u043F\u043E\u043B\u043D\u043E\u043C\u043E\u0447\u0438\u0439" : ""].filter(Boolean).join("; ");
      const text = `${c.name} \u2014 ${role === "head" ? "\u0433\u043B\u0430\u0432\u043D\u044B\u0439 \u0442\u0440\u0435\u043D\u0435\u0440" : "\u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442"} \xAB${t.name}\xBB: ${clean.years} ${clean.years === 1 ? "\u0433\u043E\u0434" : "\u0433\u043E\u0434\u0430"}, ${formatMoney(clean.salary)} \u0437\u0430 \u0441\u0435\u0437\u043E\u043D${extra ? ` (${extra})` : ""}.`;
      addNews(s, "info", text, t.id);
      out = { ok: true, text, left: v.left, tone: "ok" };
    });
    return out;
  }
  var fireUserCoach = (role) => coachingAction((s) => fireCoach(s, role));
  var setUserTeamFocus = (focus) => coachingAction((s) => {
    const previous = s.teams[s.userTeamId].management?.focus;
    const error = changeTeamFocus(s, focus);
    if (!error && previous !== focus) checkpointDecision(s, `\u0420\u0443\u0447\u043D\u043E\u0439 \u043F\u043B\u0430\u043D \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u043A\u0438: ${TEAM_FOCUS[focus].label}`);
    return error;
  });
  var setUserTrainingWeek = (days) => coachingAction((s) => {
    const error = setTrainingWeek(s, days);
    if (!error) checkpointDecision(s, days ? "\u041D\u043E\u0432\u0430\u044F \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043E\u0447\u043D\u0430\u044F \u043D\u0435\u0434\u0435\u043B\u044F" : "\u0412\u043E\u0437\u0432\u0440\u0430\u0442 \u043A \u0440\u0443\u0447\u043D\u043E\u0439 \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u043A\u0435");
    return error;
  });
  var prepareUserOpponent = (game, plan) => coachingAction((s) => prepareForOpponent(s, game, plan));
  var markUserDecision = () => coachingAction((s) => {
    checkpointDecision(s, "\u041A\u043E\u043D\u0442\u0440\u043E\u043B\u044C\u043D\u0430\u044F \u0442\u043E\u0447\u043A\u0430 \u0441\u043E\u0441\u0442\u0430\u0432\u0430 \u0438 \u0442\u0430\u043A\u0442\u0438\u043A\u0438");
    const m = s.teams[s.userTeamId].management;
    if (m) m.lastAction = "\u0421\u043E\u0441\u0442\u0430\u0432 \u0438 \u0442\u0430\u043A\u0442\u0438\u043A\u0430 \u043E\u0442\u043C\u0435\u0447\u0435\u043D\u044B \u0434\u043B\u044F \u043F\u043E\u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u0433\u043E \u0441\u0440\u0430\u0432\u043D\u0435\u043D\u0438\u044F.";
    return null;
  });
  var holdTeamMeeting = (action) => coachingAction((s) => interveneTeam(s, action));
  function setTrainingPlan(playerId, plan) {
    store.update((s) => {
      const p = s.players[playerId];
      if (!p || p.teamId !== s.userTeamId || !isYouthPlayer(p)) return;
      p.trainingPlan = plan;
    });
  }
  function autoAssignYouthPlans() {
    store.update((s) => {
      const t = s.teams[s.userTeamId];
      for (const id of t.players) {
        const p = s.players[id];
        if (p && isYouthPlayer(p)) p.trainingPlan = recommendYouthPlan(p);
      }
    });
  }
  function runGame(state, g) {
    const home = prepareLineup(state, g.home);
    const away = prepareLineup(state, g.away);
    noteGoalieRotation(state, g, home, away);
    const derby = getDerby(state.teams[g.home], state.teams[g.away]);
    const sim = new GameSim(buildSimTeam(state, g.home, home), buildSimTeam(state, g.away, away), state.players, g.kind === "playoff", derby);
    const mine = g.home === state.userTeamId || g.away === state.userTeamId;
    sim.quiet = !mine;
    sim.keepShotMap = mine;
    return sim.runAll();
  }
  function noteGoalieRotation(state, g, home, away) {
    const U = state.userTeamId, L = g.home === U ? home : g.away === U ? away : null, own = state.teams[U]?.lineup;
    if (!L || !own?.starterG || L.starterG === own.starterG || L.starterG !== own.backupG) return;
    const s = state.players[own.starterG], b = L.starterG ? state.players[L.starterG] : null;
    if (s && b) addNews(state, "info", `\u0420\u043E\u0442\u0430\u0446\u0438\u044F \u0432\u0440\u0430\u0442\u0430\u0440\u0435\u0439: ${s.name} \u0443\u0441\u0442\u0430\u043B (\u0441\u0432\u0435\u0436\u0435\u0441\u0442\u044C ${goalieFreshness(s)}%) \u2014 \u0432 \u0432\u043E\u0440\u043E\u0442\u0430\u0445 ${b.name}.`, U);
  }
  function makeUserSim(state, g) {
    const preparation = { ...state, teams: { ...state.teams, [g.home]: { ...state.teams[g.home] }, [g.away]: { ...state.teams[g.away] } } };
    const home = prepareLineup(preparation, g.home);
    const away = prepareLineup(preparation, g.away);
    const derby = getDerby(state.teams[g.home], state.teams[g.away]);
    const sim = new GameSim(buildSimTeam(state, g.home, home), buildSimTeam(state, g.away, away), state.players, g.kind === "playoff", derby);
    sim.userSide = g.home === state.userTeamId ? 0 : g.away === state.userTeamId ? 1 : null;
    return { sim, home, away };
  }
  function applyRecord(t, gf, ga, beyond, so, win) {
    const r = t.record;
    r.gp++;
    r.gf += gf;
    r.ga += ga;
    let code;
    if (win) {
      r.points += 2;
      if (!beyond) {
        r.w++;
        code = "\u0412";
      } else if (so) {
        r.sow++;
        code = "\u0412\u0411";
      } else {
        r.otw++;
        code = "\u0412\u041E\u0422";
      }
      r.streak = r.streakType === "W" ? r.streak + 1 : 1;
      r.streakType = "W";
    } else if (beyond) {
      if (so) r.sol++;
      else r.otl++;
      r.points += 1;
      code = so ? "\u041F\u0411" : "\u041F\u041E\u0422";
      r.streak = r.streakType === "L" ? r.streak + 1 : 1;
      r.streakType = "L";
    } else {
      r.l++;
      code = "\u041F";
      r.streak = r.streakType === "L" ? r.streak + 1 : 1;
      r.streakType = "L";
    }
    r.last.push(code);
    if (r.last.length > 10) r.last.shift();
  }
  function commitResult(state, g, res) {
    g.played = true;
    g.result = res;
    const P = state.players;
    const H = state.teams[g.home];
    const A = state.teams[g.away];
    const U = state.userTeamId;
    const beyond = res.ot || res.so;
    const hw = res.homeScore > res.awayScore;
    const derby = getDerby(H, A);
    const regLen = regularSeasonLength(state.schedule);
    recordLineupChemistryGP(H, H.lineup);
    recordLineupChemistryGP(A, A.lineup);
    H.roadStreak = 0;
    A.roadStreak = (A.roadStreak ?? 0) + (isFarEastClub(H) ? 2 : 1);
    let homeGate = computeHomeGateRevenue(
      H.facilities?.arena ?? 1,
      g.kind === "playoff",
      isWeekendDay(g.day, regLen, state.league.season),
      A.record.points
    ) + (derby ? derby.gateBonus : 0);
    if (H.id === U) homeGate = Math.round(homeGate * fanGateMult(state.fans) / 1e5) * 1e5;
    H.budget += homeGate;
    H.seasonGateRevenue = (H.seasonGateRevenue ?? 0) + homeGate;
    if (g.kind === "regular") {
      applyRecord(H, res.homeScore, res.awayScore, beyond, res.so, hw);
      applyRecord(A, res.awayScore, res.homeScore, beyond, res.so, !hw);
      for (const tid of [g.home, g.away]) {
        const cap = getCapSummary(state, tid);
        if (cap.sanctionsActive) {
          const T = state.teams[tid];
          T.capViolationGames = (T.capViolationGames ?? 0) + 1;
          if (T.capViolationGames % CAP_GAMES_PER_POINT_DEDUCTION === 0) {
            T.record.capPenaltyPoints = (T.record.capPenaltyPoints ?? 0) + 2;
            T.record.points = recomputePoints(T.record);
            addNews(
              state,
              "info",
              `\u0421\u0430\u043D\u043A\u0446\u0438\u0438 ${LG()}: \u0441 \u043A\u043B\u0443\u0431\u0430 \xAB${T.name}\xBB \u0441\u043D\u044F\u0442\u043E 2 \u0442\u0443\u0440\u043D\u0438\u0440\u043D\u044B\u0445 \u043E\u0447\u043A\u0430 \u0437\u0430 \u043F\u0440\u043E\u0432\u0435\u0434\u0435\u043D\u0438\u0435 ${T.capViolationGames} \u043C\u0430\u0442\u0447\u0435\u0439 \u0441 \u043F\u0440\u0435\u0432\u044B\u0448\u0435\u043D\u0438\u0435\u043C \u043F\u043E\u0442\u043E\u043B\u043A\u0430 \u0437\u0430\u0440\u043F\u043B\u0430\u0442!`,
              tid
            );
          }
        }
      }
    }
    recordCoachingResult(H, hw);
    recordCoachingResult(A, !hw);
    const winnerId = hw ? g.home : g.away;
    const moraleMult = derby ? derby.moraleMult : 1;
    for (const id in res.lines) {
      const l = res.lines[id];
      const p = P[id];
      if (!p) continue;
      const ti = res.homeDressed.includes(id) ? g.home : g.away;
      const club = state.teams[ti];
      const won = ti === winnerId;
      if (isGoalie(p) && l.minutes === 0) {
        p.fatigue = Math.max(0, (p.fatigue ?? 0) - 4);
        continue;
      }
      creditGame(p, ti, g.kind === "playoff" ? "playoff" : "regular", { line: l, goalie: isGoalie(p), won, beyond });
      if (isGoalie(p)) {
        const load = 19 + (l.shotsAgainst >= 34 ? 5 : l.shotsAgainst >= 28 ? 2 : 0) + (ti === g.away && isFarEastClub(H) ? 4 : 0);
        p.fatigue = clamp((p.fatigue ?? 0) + Math.round(load * clamp(l.minutes / 60, 0.35, 1)), 0, 96);
      }
      const hasSteadyCap = !!(club?.captainId && P[club.captainId] && !P[club.captainId].injury && P[club.captainId].morale >= 70);
      const rawSwing = won ? 3 : beyond ? -1 : hasSteadyCap ? -2 : -3;
      p.morale = clamp(p.morale + Math.round(rawSwing * moraleMult) + l.goals * 2 + l.assists, 30, 99);
    }
    if (derby && (g.home === U || g.away === U) && state.board) {
      const userWonDerby = winnerId === U;
      state.board.confidence = clamp(state.board.confidence + (userWonDerby ? 3 : beyond ? 0 : -2), 5, 100);
    }
    for (const tid of [g.home, g.away]) {
      const dressed = tid === g.home ? res.homeDressed : res.awayDressed;
      const medLv = state.teams[tid].facilities?.medical ?? 1;
      for (const pid of dressed) {
        const p = P[pid];
        if (!p || p.inLtir) continue;
        if (p.injury && p.playingThroughInjury) {
          if (Math.random() < 0.22) {
            const extra = Math.max(4, Math.round((6 + Math.floor(Math.random() * 8)) * medicalDurationMult(medLv)));
            p.injury.days += extra;
            p.injury.totalDays = Math.max(p.injury.totalDays ?? p.injury.days, p.injury.days);
            p.injury.severity = severityOfDays(p.injury.days);
            p.injury.daySustained = state.day;
            p.playingThroughInjury = false;
            if (tid === U) {
              state.teams[U].lineup = sanitizeLineup(state.teams[U].lineup, state.teams[U].players, P, lineupConstraintsFor(state, U));
              addNews(
                state,
                "injury",
                `\u0420\u0435\u0446\u0438\u0434\u0438\u0432 (\xAB\u043D\u0430 \u0443\u043A\u043E\u043B\u0430\u0445\xBB): ${p.name} \u0443\u0441\u0443\u0433\u0443\u0431\u0438\u043B \u043F\u043E\u0432\u0440\u0435\u0436\u0434\u0435\u043D\u0438\u0435 (+${formatInjuryDays(extra)}, \u0432\u0441\u0435\u0433\u043E ${formatInjuryDays(p.injury.days)}).`,
                tid
              );
            }
          }
          continue;
        }
        if (p.injury) continue;
        const gTired = isGoalie(p) && goalieFreshness(p) < 48;
        const baseCh = isGoalie(p) ? gTired ? 0.014 : 45e-4 : 95e-4 + (p.age >= 32 ? 35e-4 : 0);
        const ch = baseCh * medicalRiskMult(medLv);
        if (Math.random() < ch) {
          p.injury = rollInjury(isGoalie(p), medLv, state.day);
          p.playingThroughInjury = false;
          if (tid === U) {
            state.teams[U].lineup = sanitizeLineup(state.teams[U].lineup, state.teams[U].players, P, lineupConstraintsFor(state, U));
            const retStr = injuryReturnDate(state.day, p.injury.days, regLen, state.league.season);
            const ltirHint = p.injury.days >= LTIR_MIN_DAYS ? " \u2022 \u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u043F\u0435\u0440\u0435\u0432\u043E\u0434 \u0432 \u0414\u0421\u0411\u0422" : "";
            addNews(
              state,
              "injury",
              `\u0422\u0440\u0430\u0432\u043C\u0430: ${p.name} \u2014 ${p.injury.name.toLowerCase()}, \u0441\u0440\u043E\u043A ~${formatInjuryDays(p.injury.days)} (\u0434\u043E ${retStr})${ltirHint}`,
              tid
            );
          }
        }
      }
    }
    if (g.kind === "playoff" && g.seriesId != null && state.playoffs) {
      const s = state.playoffs.series.find((x) => x.id === g.seriesId);
      if (s) {
        const wi = winnerId === s.high ? 0 : 1;
        s.wins[wi]++;
        if (s.wins[wi] >= 4 && !s.done) {
          s.done = true;
          s.winner = winnerId;
          const loser = state.teams[winnerId === s.high ? s.low : s.high];
          addNews(state, "playoff", `${state.teams[winnerId].name} \u0432\u044B\u0438\u0433\u0440\u044B\u0432\u0430\u0435\u0442 \u0441\u0435\u0440\u0438\u044E (${roundName(s.round)}) \u0443 ${loser.name} \u2014 ${s.wins[0]}:${s.wins[1]}`);
        }
      }
    }
    if (g.home === U || g.away === U) {
      const tag = res.so ? " (\u0411)" : res.ot ? " (\u041E\u0422)" : "";
      const stars = res.stars.map((id) => P[id]?.name).filter(Boolean).join(", ");
      const hXg = (res.homeStats.xg ?? 0).toFixed(2);
      const aXg = (res.awayStats.xg ?? 0).toFixed(2);
      const derbyPrefix = derby ? `\u{1F525} ${derby.title}: ` : "";
      const gateNote = g.home === U ? ` \u041A\u0430\u0441\u0441\u0430 \u0430\u0440\u0435\u043D\u044B: +${formatMoney(homeGate)}.` : "";
      addNews(
        state,
        "result",
        `${derbyPrefix}${H.short} ${res.homeScore}:${res.awayScore}${tag} ${A.short}. \u0411\u0440\u043E\u0441\u043A\u0438 ${res.homeStats.shots}:${res.awayStats.shots} (xG ${hXg}:${aXg}). \u0417\u0432\u0451\u0437\u0434\u044B: ${stars || "\u2014"}.${gateNote}`,
        U,
        g.id
      );
      const oppDressed = g.home === U ? res.awayDressed : res.homeDressed;
      scoutGame(state, oppDressed);
      const userWon = g.home === U === hw;
      const swing = (userWon ? 1 : beyond ? -0.5 : -1) * (g.kind === "playoff" ? 2 : 1) * (derby ? 1.5 : 1);
      state.fans = Math.max(0, Math.min(100, Math.round(((state.fans ?? 60) + swing) * 10) / 10));
      trackPromises(state, g, res);
      state.press = createPressConference(state, g, res);
    }
  }
  function aiResolveCapExcess(state, t) {
    const P = state.players;
    state.waivers ?? (state.waivers = []);
    let guard = 0;
    while (capExcess(state, t.id) > 0 && t.players.length > 18 && guard++ < 6) {
      const activeIds = t.players.filter((id) => P[id] && !P[id].inVhl && !isOnWaivers(state, id));
      const cnt = {
        F: activeIds.filter((id) => groupOf2(P[id]) === "F").length,
        D: activeIds.filter((id) => groupOf2(P[id]) === "D").length,
        G: activeIds.filter((id) => groupOf2(P[id]) === "G").length
      };
      const mins = { F: 12, D: 6, G: 2 };
      const candidates = activeIds.map((id) => P[id]).filter((p) => p && !p.nmc && p.contract.salary >= 1e7 && cnt[groupOf2(p)] > mins[groupOf2(p)]).sort((a, b) => a.overall - a.contract.salary / 8e6 - (b.overall - b.contract.salary / 8e6));
      if (!candidates.length) break;
      const drop = candidates[0];
      const vhlCount2 = t.players.filter((id) => P[id]?.inVhl).length;
      if (vhlCount2 < MAX_VHL_PLAYERS) {
        if (isWaiverExempt(drop)) {
          drop.inVhl = true;
          continue;
        }
        if ((state.waivers?.length ?? 0) < 6 && Math.random() < 0.7) {
          state.waivers.push({
            playerId: drop.id,
            fromTeamId: t.id,
            postedDay: state.day,
            expiresDay: state.day + WAIVER_DAYS
          });
          addNews(state, "trade", `\u0414\u0440\u0430\u0444\u0442 \u043E\u0442\u043A\u0430\u0437\u043E\u0432 ${LG()} (48 \u0447): \xAB${t.name}\xBB \u0432\u044B\u0441\u0442\u0430\u0432\u0438\u043B\u0430 ${drop.name} (\u041E\u0412\u0420 ${drop.overall}, ${formatMoney(drop.contract.salary)}).`);
          drop.inVhl = true;
          continue;
        }
      }
      const dead = Math.round(drop.contract.salary * 0.1 / 1e5) * 1e5;
      t.deadCap = (t.deadCap ?? 0) + dead;
      toFreeAgency(state, drop.id);
    }
  }
  function postDay(state) {
    const regLen = regularSeasonLength(state.schedule);
    const calStep = state.day > 0 ? Math.max(
      1,
      Math.round(
        (seasonDateObj(state.day, regLen, state.league.season).getTime() - seasonDateObj(state.day - 1, regLen, state.league.season).getTime()) / 864e5
      )
    ) : 1;
    stepTeamManagement(state, calStep);
    if (state.preseason && !state.preseason.done && state.phase === "season") {
      autoFinishPreseason(state);
      announcePreseason(state);
    }
    for (const text of stepScouting(state, calStep)) addNews(state, "info", text, state.userTeamId);
    if (state.press && state.press.day < state.day - 2) state.press = null;
    stepDressingRoom(state, calStep, (t) => addNews(state, "info", t, state.userTeamId));
    if (!state.press) {
      const ug = (state.schedule[state.day] ?? []).find((x) => !x.played && (x.home === state.userTeamId || x.away === state.userTeamId));
      if (ug) state.press = createPrePressConference(state, ug);
    }
    const playedToday = /* @__PURE__ */ new Set();
    const justPlayedDay = state.schedule[state.day - 1] ?? [];
    for (const g of justPlayedDay) {
      if (g.result?.homeGoalie) playedToday.add(g.result.homeGoalie);
      if (g.result?.awayGoalie) playedToday.add(g.result.awayGoalie);
    }
    for (const p of Object.values(state.players)) {
      if (p && isGoalie(p) && (p.fatigue ?? 0) > 0 && !playedToday.has(p.id)) {
        const medLv = p.teamId ? state.teams[p.teamId]?.facilities?.medical ?? 1 : 1;
        p.fatigue = Math.max(0, (p.fatigue ?? 0) - medicalGoalieRestRecovery(medLv));
      }
    }
    for (const p of Object.values(state.players)) {
      if (!p?.injury) continue;
      const justSustained = p.injury.daySustained === state.day - 1;
      const tick = justSustained ? Math.max(0, calStep - 1) : calStep;
      if (tick <= 0) continue;
      p.injury.days -= tick;
      if (p.injury.days <= 0) {
        p.injury = null;
        p.playingThroughInjury = false;
        if (p.teamId === state.userTeamId) {
          if (p.inLtir) {
            addNews(
              state,
              "injury",
              `${p.name} \u043F\u043E\u043B\u043D\u043E\u0441\u0442\u044C\u044E \u0432\u043E\u0441\u0441\u0442\u0430\u043D\u043E\u0432\u0438\u043B\u0441\u044F! \u0412\u044B\u0432\u0435\u0434\u0438\u0442\u0435 \u0438\u0433\u0440\u043E\u043A\u0430 \u0438\u0437 \u0414\u0421\u0411\u0422 \u0432\u043E \u0432\u043A\u043B\u0430\u0434\u043A\u0435 \xAB\u0421\u043E\u0441\u0442\u0430\u0432\xBB (\u043D\u0443\u0436\u043D\u043E \u043C\u0435\u0441\u0442\u043E \u043F\u043E\u0434 \u043F\u043E\u0442\u043E\u043B\u043A\u043E\u043C \u0437\u0430\u0440\u043F\u043B\u0430\u0442).`,
              state.userTeamId
            );
          } else {
            addNews(state, "injury", `${p.name} \u0432\u043E\u0441\u0441\u0442\u0430\u043D\u043E\u0432\u0438\u043B\u0441\u044F \u043F\u043E\u0441\u043B\u0435 \u0442\u0440\u0430\u0432\u043C\u044B \u0438 \u0433\u043E\u0442\u043E\u0432 \u0438\u0433\u0440\u0430\u0442\u044C.`, state.userTeamId);
          }
        } else if (p.inLtir) {
          p.inLtir = false;
        }
      }
    }
    const asgEv = allStarEvent(state);
    const asgEnabled = !seasonEvents(state)?.some((e) => e.type === "allstar") || !!asgEv;
    if (state.phase === "season" && !state.allStar && regLen >= 24 && asgEnabled && state.day === allStarDay(state, regLen)) {
      runAllStarWeekend(state, asgEv);
    }
    if (state.waivers && state.waivers.length > 0) {
      const worstFirst = [...rankAll(state)].reverse();
      processDailyWaivers(
        state,
        worstFirst,
        (t) => effectivePayroll(t, state.players, state.phase),
        (txt, tid) => addNews(state, "trade", txt, tid)
      );
      for (const t of Object.values(state.teams)) {
        ensureCaptains(t, state.players);
        const opts = lineupConstraintsFor(state, t.id);
        if (t.id === state.userTeamId) t.lineup = sanitizeLineup(t.lineup, t.players, state.players, opts);
      }
    }
    if (state.phase === "season" && state.day > 6 && state.day % 9 === 0 && (state.waivers?.length ?? 0) < 3) {
      const aiTeams = state.teamOrder.filter((id) => id !== state.userTeamId && state.teams[id].players.length >= 23);
      if (aiTeams.length) {
        const tid = aiTeams[Math.floor(Math.random() * aiTeams.length)];
        const T = state.teams[tid];
        const P = state.players;
        const dressedSet = new Set([...T.lineup.F.flat(), ...T.lineup.D.flat(), T.lineup.starterG, T.lineup.backupG].filter(Boolean));
        const grpCounts = {
          F: T.players.filter((id) => groupOf2(P[id]) === "F").length,
          D: T.players.filter((id) => groupOf2(P[id]) === "D").length,
          G: T.players.filter((id) => groupOf2(P[id]) === "G").length
        };
        const surplus = T.players.map((id) => P[id]).filter((p) => {
          if (!p || p.injury || dressedSet.has(p.id) || p.inVhl || p.nmc || isWaiverExempt(p)) return false;
          const g = groupOf2(p);
          const minKeep = g === "F" ? 13 : g === "D" ? 7 : 3;
          if (grpCounts[g] < minKeep) return false;
          return p.overall >= 71 && p.overall <= 77 && !isOnWaivers(state, p.id);
        }).sort((a, b) => b.contract.salary - a.contract.salary)[0];
        if (surplus) {
          state.waivers ?? (state.waivers = []);
          state.waivers.push({ playerId: surplus.id, fromTeamId: tid, postedDay: state.day, expiresDay: state.day + WAIVER_DAYS });
          addNews(state, "trade", `\u0414\u0440\u0430\u0444\u0442 \u043E\u0442\u043A\u0430\u0437\u043E\u0432 ${LG()} (48 \u0447): \xAB${T.name}\xBB \u043F\u043E\u043C\u0435\u0441\u0442\u0438\u043B\u0430 ${surplus.name} (\u041E\u0412\u0420 ${surplus.overall}, ${formatMoney(surplus.contract.salary)}) \u0432 \u0441\u043F\u0438\u0441\u043E\u043A \u043E\u0442\u043A\u0430\u0437\u043E\u0432.`);
        }
      }
    }
    state.announcedWindows ?? (state.announcedWindows = []);
    if (state.phase === "season") {
      const events = seasonEvents(state);
      for (const e of events ?? []) {
        const key = `ev:${e.index}`;
        if (e.enabled === false || e.type !== "break" && e.type !== "custom" || e.from !== state.day || state.announcedWindows.includes(key)) continue;
        state.announcedWindows.push(key);
        const cfg = e.config;
        const span = e.to > e.from ? ` (\u0434\u043E ${seasonDateOnly(e.to, regularSeasonLength(state.schedule), state.league.season)})` : "";
        const place = [cfg?.city, cfg?.arena].filter(Boolean).join(", ");
        const placeStr = place ? ` [${place}]` : "";
        const fx2 = [];
        if (cfg?.fatigueRelief && cfg.fatigueRelief > 0) {
          for (const p of Object.values(state.players)) {
            if (p && (p.fatigue ?? 0) > 0) p.fatigue = Math.max(0, (p.fatigue ?? 0) - cfg.fatigueRelief);
          }
          fx2.push(`\u043E\u0442\u0434\u044B\u0445 (\u0443\u0441\u0442\u0430\u043B\u043E\u0441\u0442\u044C -${cfg.fatigueRelief})`);
        }
        if (cfg?.injuryRecoveryDays && cfg.injuryRecoveryDays > 0) {
          for (const p of Object.values(state.players)) {
            if (p?.injury && p.injury.days > 0) {
              p.injury.days = Math.max(0, p.injury.days - cfg.injuryRecoveryDays);
              if (p.injury.days === 0) p.injury = null;
            }
          }
          fx2.push(`\u0432\u043E\u0441\u0441\u0442\u0430\u043D\u043E\u0432\u043B\u0435\u043D\u0438\u0435 \u0442\u0440\u0430\u0432\u043C -${cfg.injuryRecoveryDays} \u0434\u043D.`);
        }
        if (cfg?.moraleBoost) {
          const ut = state.teams[state.userTeamId];
          for (const pid of ut.players) {
            const pl = state.players[pid];
            if (pl) pl.morale = clamp(pl.morale + cfg.moraleBoost, 20, 99);
          }
          fx2.push(`\u043C\u043E\u0440\u0430\u043B\u044C ${cfg.moraleBoost > 0 ? "+" : ""}${cfg.moraleBoost}`);
        }
        if (cfg?.fanBoost) {
          state.fans = clamp((state.fans ?? 60) + cfg.fanBoost, 0, 100);
          fx2.push(`\u0431\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 ${cfg.fanBoost > 0 ? "+" : ""}${cfg.fanBoost}`);
        }
        if (cfg?.budgetBonus) {
          const ut = state.teams[state.userTeamId];
          ut.budget += cfg.budgetBonus;
          fx2.push(`\u0431\u044E\u0434\u0436\u0435\u0442 ${cfg.budgetBonus > 0 ? "+" : ""}${formatMoney(cfg.budgetBonus)}`);
        }
        let exhTail = "";
        if (cfg?.playMode === "exhibition" && cfg.teams && cfg.teams.length >= 2) {
          const scores = cfg.teams.map((nm) => ({ nm, pts: 0, gf: 0 }));
          const results = [];
          for (let i = 0; i < scores.length; i++) {
            for (let j = i + 1; j < scores.length; j++) {
              const sa = 1 + Math.floor(Math.random() * 6);
              let sb = 1 + Math.floor(Math.random() * 6);
              if (sa === sb) sb += Math.random() < 0.5 ? 1 : -1;
              const ga = Math.max(0, sa), gb = Math.max(0, sb);
              scores[i].gf += ga;
              scores[j].gf += gb;
              if (ga > gb) scores[i].pts += 2;
              else scores[j].pts += 2;
              results.push(`${scores[i].nm} \u2014 ${scores[j].nm} ${ga}:${gb}`);
            }
          }
          scores.sort((a, b) => b.pts - a.pts || b.gf - a.gf);
          exhTail = ` \u0418\u0442\u043E\u0433\u0438 \u0442\u0443\u0440\u043D\u0438\u0440\u0430: ${results.join(", ")}. \u041F\u043E\u0431\u0435\u0434\u0438\u0442\u0435\u043B\u044C \u2014 ${scores[0].nm}!`;
        }
        const fxTail = fx2.length ? ` \u042D\u0444\u0444\u0435\u043A\u0442: ${fx2.join(", ")}.` : "";
        addNews(state, "info", `${e.type === "break" ? "\u041F\u0430\u0443\u0437\u0430 \u0432 \u0447\u0435\u043C\u043F\u0438\u043E\u043D\u0430\u0442\u0435" : "\u041A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C"} ${LG()}: ${e.title}${placeStr}${span}.${e.note ? " " + e.note : ""}${exhTail}${fxTail}`);
      }
      const w = tradeWindow(state);
      if (w.windowId === "freeze" && !state.announcedWindows.includes("freeze")) {
        state.announcedWindows.push("freeze");
        addNews(state, "trade", events ? `${w.windowTitle}: \u043E\u0431\u044A\u044F\u0432\u043B\u0435\u043D \u043C\u043E\u0440\u0430\u0442\u043E\u0440\u0438\u0439 ${LG()} \u043D\u0430 \u043E\u0431\u043C\u0435\u043D\u044B \u043C\u0435\u0436\u0434\u0443 \u043A\u043B\u0443\u0431\u0430\u043C\u0438.` : `\u041F\u0430\u0443\u0437\u0430 \u0441\u0431\u043E\u0440\u043D\u044B\u0445: \u043E\u0431\u044A\u044F\u0432\u043B\u0435\u043D \u0432\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0439 \u043C\u043E\u0440\u0430\u0442\u043E\u0440\u0438\u0439 ${LG()} \u043D\u0430 \u043E\u0431\u043C\u0435\u043D\u044B \u043C\u0435\u0436\u0434\u0443 \u043A\u043B\u0443\u0431\u0430\u043C\u0438.`);
      } else if (w.windowId === "winter" && !state.announcedWindows.includes("winter")) {
        state.announcedWindows.push("winter");
        addNews(state, "trade", `\u041E\u0442\u043A\u0440\u044B\u0442\u043E \u0437\u0438\u043C\u043D\u0435\u0435 (\xAB\u043F\u0440\u0435\u0434\u0434\u0435\u0434\u043B\u0430\u0439\u043D\u043E\u0432\u043E\u0435\xBB) \u043E\u043A\u043D\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u0432 ${LG()} \u2014 \u043A\u043B\u0443\u0431\u044B \u0432\u0435\u0434\u0443\u0442 \u0444\u0438\u043D\u0430\u043B\u044C\u043D\u0443\u044E \u0433\u043E\u043D\u043A\u0443 \u0437\u0430 \u0443\u0441\u0438\u043B\u0435\u043D\u0438\u0435\u043C.`);
      } else if (!state.deadlinePassed && w.windowId === "closed") {
        state.deadlinePassed = true;
        state.offers = [];
        addNews(state, "trade", "\u0414\u0435\u0434\u043B\u0430\u0439\u043D \u043E\u0431\u043C\u0435\u043D\u043E\u0432 \u043F\u0440\u043E\u0448\u0451\u043B: \u0434\u043E \u043C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u044C\u044F \u0443\u0441\u0438\u043B\u0438\u0432\u0430\u0442\u044C\u0441\u044F \u043C\u043E\u0436\u043D\u043E \u0442\u043E\u043B\u044C\u043A\u043E \u0441\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u043C\u0438 \u0430\u0433\u0435\u043D\u0442\u0430\u043C\u0438.");
      }
    }
    if (state.phase === "season" || state.phase === "playoffs") {
      for (const t of Object.values(state.teams)) {
        if (t.id !== state.userTeamId && capExcess(state, t.id) > 0 && (t.capViolationDays ?? 0) >= 4) {
          aiResolveCapExcess(state, t);
        }
        const excess = capExcess(state, t.id);
        if (excess > 0) {
          t.capViolationDays = (t.capViolationDays ?? 0) + 1;
          if (t.id === state.userTeamId && t.capViolationDays === 1) {
            addNews(
              state,
              "info",
              `\u041F\u0440\u0435\u0434\u0443\u043F\u0440\u0435\u0436\u0434\u0435\u043D\u0438\u0435 ${LG()}: \u0424\u041E\u0422 \u043F\u0440\u0435\u0432\u044B\u0448\u0430\u0435\u0442 \u043F\u043E\u0442\u043E\u043B\u043E\u043A \u0437\u0430\u0440\u043F\u043B\u0430\u0442 \u043D\u0430 ${formatMoney(excess)}! \u0414\u0430\u043D\u043E ${CAP_GRACE_DAYS} \u0434\u043D. \u043D\u0430 \u0440\u0430\u0437\u0433\u0440\u0443\u0437\u043A\u0443 \u0432\u0435\u0434\u043E\u043C\u043E\u0441\u0442\u0438.`,
              t.id
            );
          }
          if (t.capViolationDays > CAP_GRACE_DAYS) {
            const fine2 = dailyCapFine(excess);
            t.budget -= fine2;
            t.capFinesTotal = (t.capFinesTotal ?? 0) + fine2;
            const cap = getCapSummary(state, t.id);
            if (t.id === state.userTeamId) {
              t.lineup = sanitizeLineup(t.lineup, t.players, state.players, lineupConstraintsFor(state, t.id));
              if (t.capViolationDays === CAP_GRACE_DAYS + 1) {
                const suspNames = cap.suspendedIds.map((id) => state.players[id]?.name).filter(Boolean).join(", ");
                addNews(
                  state,
                  "info",
                  `\u0416\u0401\u0421\u0422\u041A\u0418\u0415 \u0421\u0410\u041D\u041A\u0426\u0418\u0418 ${LG()}: \u043B\u044C\u0433\u043E\u0442\u043D\u044B\u0439 \u0441\u0440\u043E\u043A \u0438\u0441\u0442\u0451\u043A! \u0417\u0430\u0431\u043B\u043E\u043A\u0438\u0440\u043E\u0432\u0430\u043D\u044B \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u044B \u043B\u0438\u0434\u0435\u0440\u043E\u0432 (${suspNames || "\u2014"}), \u0432\u0432\u0435\u0434\u0451\u043D \u0435\u0436\u0435\u0434\u043D\u0435\u0432\u043D\u044B\u0439 \u0448\u0442\u0440\u0430\u0444 ${formatMoney(fine2)} \u0438 \u0443\u0447\u0451\u0442 \u0448\u0442\u0440\u0430\u0444\u043D\u044B\u0445 \u043C\u0430\u0442\u0447\u0435\u0439 (\u22122 \u043E\u0447\u043A\u0430 \u043A\u0430\u0436\u0434\u044B\u0435 ${CAP_GAMES_PER_POINT_DEDUCTION} \u0438\u0433\u0440).`,
                  t.id
                );
              }
            }
            if ((t.capViolationDays - CAP_GRACE_DAYS) % 4 === 1) {
              for (const pid of t.players) {
                const pl = state.players[pid];
                if (pl) pl.morale = clamp(pl.morale - (cap.suspendedIds.includes(pid) ? 4 : 2), 25, 99);
              }
              if (t.id === state.userTeamId && state.board) {
                state.board.confidence = clamp(state.board.confidence - 4, 5, 100);
              }
            }
          }
        } else if ((t.capViolationDays ?? 0) > 0) {
          if (t.id === state.userTeamId && (t.capViolationDays ?? 0) > CAP_GRACE_DAYS) {
            addNews(state, "info", `\u041A\u043B\u0443\u0431 \u0432\u0435\u0440\u043D\u0443\u043B\u0441\u044F \u043F\u043E\u0434 \u043F\u043E\u0442\u043E\u043B\u043E\u043A \u0437\u0430\u0440\u043F\u043B\u0430\u0442 ${LG()}: \u0431\u043B\u043E\u043A\u0438\u0440\u043E\u0432\u043A\u0430 \u043B\u0438\u0434\u0435\u0440\u043E\u0432 \u0438 \u0435\u0436\u0435\u0434\u043D\u0435\u0432\u043D\u044B\u0435 \u0448\u0442\u0440\u0430\u0444\u044B \u0441\u043D\u044F\u0442\u044B.`, t.id);
          }
          t.capViolationDays = 0;
        }
      }
    }
    if ((state.phase === "season" || state.phase === "playoffs") && state.day > 0 && state.day % 7 === 0) {
      stepYouthTrainingWeek(state, (pl, _fromOvr, toOvr, skillLabel, planLabel) => {
        addNews(
          state,
          "info",
          `\u041F\u0440\u043E\u0433\u0440\u0435\u0441\u0441 \u043C\u043E\u043B\u043E\u0434\u0451\u0436\u0438: ${pl.name} (${pl.age} \u043B.) \u043F\u0440\u0438\u0431\u0430\u0432\u0438\u043B \u043F\u043E \u043F\u043B\u0430\u043D\u0443 \xAB${planLabel}\xBB \u2014 \u0440\u0435\u0439\u0442\u0438\u043D\u0433 ${toOvr} (+1 \xAB${skillLabel}\xBB).`,
          state.userTeamId
        );
      });
    }
    state.offers = state.offers.filter((o) => o.expires >= state.day);
    const off = maybeIncomingOffer(state);
    if (off) {
      state.offers.push(off);
      const P = state.players;
      addNews(state, "offer", `${state.teams[off.from].name} \u043F\u0440\u0435\u0434\u043B\u0430\u0433\u0430\u0435\u0442 \u043E\u0431\u043C\u0435\u043D: ${off.give.map((id) => P[id].name).join(", ")} \u0437\u0430 ${off.get.map((id) => P[id].name).join(", ")}.${off.reason ? " " + off.reason + "." : ""}`, state.userTeamId);
    }
    const item = maybeAiTrade(state);
    if (item) {
      item.id = newsId++;
      state.news.unshift(item);
    }
    if (state.phase === "season" && state.day >= state.schedule.length) startPlayoffs(state);
    else if (state.phase === "playoffs") ensurePlayoffDay(state);
  }
  function simulateDay(includeUser, appearance) {
    let userSimmed = false;
    store.update((state) => {
      const U = state.userTeamId;
      const today = state.schedule[state.day] ?? [];
      const pending = today.filter((g) => !g.played);
      const hasUser = pending.some((g) => g.home === U || g.away === U);
      if (hasUser && !includeUser) return;
      for (const g of pending) {
        const res = runGame(state, g);
        const u = g.home === U || g.away === U;
        commitResult(state, g, res);
        if (u) {
          if (appearance?.id === g.id && appearance.uniforms) g.uniforms = appearance.uniforms;
          userSimmed = true;
        }
      }
      state.day += 1;
      postDay(state);
    });
    return userSimmed;
  }
  var blockingIds = (state) => new Set(blockingTasks(state).map((t) => t.id));
  var newBlocking = (state, before) => blockingTasks(state).filter((t) => !before.has(t.id));
  function simulateDays(n, stopOnInbox = true) {
    let days = 0;
    let stop = "done";
    for (let i = 0; i < n; i++) {
      const cur = store.get();
      if (!cur || cur.phase === "offseason") break;
      const before = blockingIds(cur);
      simulateDay(true);
      days++;
      const after = store.get();
      if (stopOnInbox && after && i < n - 1 && newBlocking(after, before).length) {
        stop = "inbox";
        break;
      }
    }
    return { days, stop };
  }
  function simulateToNextUserGame(stopOnInbox = false) {
    let result = "stalled";
    store.update((state) => {
      const U = state.userTeamId;
      let before = stopOnInbox ? blockingIds(state) : null;
      for (let i = 0; i < 1500; i++) {
        if (state.phase === "offseason") {
          result = "offseason";
          return;
        }
        const today = state.schedule[state.day] ?? [];
        const ug = today.find((g) => !g.played && (g.home === U || g.away === U));
        if (ug) {
          result = "userGame";
          return;
        }
        for (const g of today) {
          if (g.played) continue;
          commitResult(state, g, runGame(state, g));
        }
        state.day += 1;
        postDay(state);
        if (before) {
          if (newBlocking(state, before).length) {
            result = "inbox";
            return;
          }
          before = blockingIds(state);
        }
      }
    });
    return result;
  }
  function commitUserResult(gameId, result, uniforms) {
    store.update((state) => {
      const g = (state.schedule[state.day] ?? []).find((x) => x.id === gameId);
      if (!g || g.played) return;
      if (uniforms) g.uniforms = uniforms;
      commitResult(state, g, result);
      for (const o of state.schedule[state.day]) if (!o.played) commitResult(state, o, runGame(state, o));
      state.day += 1;
      postDay(state);
    });
  }
  function computeAwards(state) {
    const P = state.players;
    const all = Object.values(P).filter((p) => p.teamId && p.stats.gp > 0);
    const top = (arr, f) => [...arr].sort((a, b) => f(b) - f(a))[0];
    const mk = (title, p, value) => p ? [{ title, player: p.id, team: p.teamId, value }] : [];
    const sk = all.filter(isSkater);
    return [
      ...mk("\u041B\u0443\u0447\u0448\u0438\u0439 \u0431\u043E\u043C\u0431\u0430\u0440\u0434\u0438\u0440", top(sk, points), "\u043E\u0447\u043A\u043E\u0432"),
      ...mk("\u041B\u0443\u0447\u0448\u0438\u0439 \u0441\u043D\u0430\u0439\u043F\u0435\u0440", top(sk, (p) => p.stats.goals), "\u0448\u0430\u0439\u0431"),
      ...mk("\u041B\u0443\u0447\u0448\u0438\u0439 \u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442", top(sk, (p) => p.stats.assists), "\u043F\u0435\u0440\u0435\u0434\u0430\u0447"),
      ...mk("\u041B\u0443\u0447\u0448\u0438\u0439 \u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A", top(sk.filter(isDefense), points), "\u043E\u0447\u043A\u043E\u0432"),
      ...mk("\u041B\u0443\u0447\u0448\u0438\u0439 \u0432\u0440\u0430\u0442\u0430\u0440\u044C", top(all.filter(isGoalie).filter((p) => p.stats.gp >= 15 && p.stats.shotsAgainst > 20), (p) => p.stats.saves / Math.max(1, p.stats.shotsAgainst)), "% \u041E\u0411")
    ].map((a) => {
      const p = P[a.player];
      const value = a.title === "\u041B\u0443\u0447\u0448\u0438\u0439 \u0432\u0440\u0430\u0442\u0430\u0440\u044C" ? `${(p.stats.saves / Math.max(1, p.stats.shotsAgainst) * 100).toFixed(1)}% \u041E\u0411` : `${a.title.includes("\u0421\u043D\u0430\u0439\u043F\u0435\u0440") || a.title.includes("\u0441\u043D\u0430\u0439\u043F\u0435\u0440") ? p.stats.goals : a.title.includes("\u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442") ? p.stats.assists : p.stats.goals + p.stats.assists} ${a.value}`;
      return { ...a, value };
    });
  }
  function startPlayoffs(state) {
    state.phase = "playoffs";
    const series = [];
    let sid = 1;
    for (const conf of ["\u0417\u0430\u043F\u0430\u0434", "\u0412\u043E\u0441\u0442\u043E\u043A"]) {
      const ranked = rankConference(state, conf);
      ranked.forEach((t, i) => {
        t.seed = i + 1;
      });
      const k = Math.min(8, ranked.length - ranked.length % 2);
      for (let i = 0; i < k / 2; i++) series.push({ id: sid++, round: 0, conf, high: ranked[i].id, low: ranked[k - 1 - i].id, wins: [0, 0], games: [], done: false, winner: null });
    }
    const awards = computeAwards(state);
    state.playoffs = { round: 0, series, champion: null, mvp: null, awards };
    const U = state.teams[state.userTeamId];
    const regularBonuses = settleBonuses(state, "regular");
    if (regularBonuses.total > 0) addNews(state, "info", `\u0411\u043E\u043D\u0443\u0441\u044B \u043F\u043E \u0438\u0442\u043E\u0433\u0430\u043C \u0440\u0435\u0433\u0443\u043B\u044F\u0440\u043D\u043E\u0433\u043E \u0447\u0435\u043C\u043F\u0438\u043E\u043D\u0430\u0442\u0430: ${formatMoney(regularBonuses.total)} \u2014 ${regularBonuses.lines.join("; ")}.`, U.id);
    const promises = checkPromises(state);
    if (promises.length) addNews(state, "info", `\u041E\u0431\u0435\u0449\u0430\u043D\u0438\u044F \u0438\u0433\u0440\u043E\u043A\u0430\u043C: ${promises.join("; ")}.`, U.id);
    addNews(state, "playoff", `\u0420\u0435\u0433\u0443\u043B\u044F\u0440\u043D\u044B\u0439 \u0447\u0435\u043C\u043F\u0438\u043E\u043D\u0430\u0442 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D. \u041E\u0431\u043B\u0430\u0434\u0430\u0442\u0435\u043B\u044C \u041A\u0443\u0431\u043A\u0430 \u041A\u043E\u043D\u0442\u0438\u043D\u0430 \u2014 ${rankAll(state)[0].name}. \u0421\u0442\u0430\u0440\u0442\u0443\u0435\u0442 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444 \u041A\u0443\u0431\u043A\u0430 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430!`);
    addNews(state, "playoff", U.seed && U.seed <= 8 ? `${U.name} \u0432\u044B\u0445\u043E\u0434\u0438\u0442 \u0432 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444 \u0441 ${U.seed}-\u0433\u043E \u043C\u0435\u0441\u0442\u0430 \u0432 \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438 \xAB${U.conference}\xBB` : `${U.name} \u043D\u0435 \u043F\u0440\u043E\u0431\u0438\u043B\u0430\u0441\u044C \u0432 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444`, U.id);
    ensurePlayoffDay(state);
  }
  function buildNextRound(state) {
    const po = state.playoffs;
    const prev = po.series.filter((s) => s.round === po.round);
    const next = [];
    let sid = Math.max(...po.series.map((s) => s.id)) + 1;
    if (po.round < 2) {
      for (const conf of ["\u0417\u0430\u043F\u0430\u0434", "\u0412\u043E\u0441\u0442\u043E\u043A"]) {
        let winners = prev.filter((s) => s.conf === conf && s.winner).map((s) => state.teams[s.winner]);
        if (!winners.length) winners = [rankConference(state, conf)[0]];
        winners.sort((a, b) => (a.seed ?? 99) - (b.seed ?? 99));
        while (winners.length > 2) {
          const hi = winners.shift();
          const lo = winners.pop();
          next.push({ id: sid++, round: po.round + 1, conf, high: hi.id, low: lo.id, wins: [0, 0], games: [], done: false, winner: null });
        }
        if (winners.length === 2) {
          next.push({ id: sid++, round: po.round + 1, conf, high: winners[0].id, low: winners[1].id, wins: [0, 0], games: [], done: false, winner: null });
        } else if (winners.length === 1) {
          const hi = winners[0];
          next.push({ id: sid++, round: po.round + 1, conf, high: hi.id, low: hi.id, wins: [4, 0], games: [], done: true, winner: hi.id });
        }
      }
    } else {
      const wc = prev.find((s) => s.conf === "\u0417\u0430\u043F\u0430\u0434")?.winner;
      const ec = prev.find((s) => s.conf === "\u0412\u043E\u0441\u0442\u043E\u043A")?.winner;
      const west = wc ? state.teams[wc] : rankConference(state, "\u0417\u0430\u043F\u0430\u0434")[0];
      const east = ec ? state.teams[ec] : rankConference(state, "\u0412\u043E\u0441\u0442\u043E\u043A")[0];
      const [hi, lo] = compareTeams(west, east) <= 0 ? [west, east] : [east, west];
      next.push({ id: sid++, round: 3, conf: "\u0424\u0438\u043D\u0430\u043B", high: hi.id, low: lo.id, wins: [0, 0], games: [], done: false, winner: null });
      addNews(state, "playoff", `\u0424\u0438\u043D\u0430\u043B \u041A\u0443\u0431\u043A\u0430 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430: ${hi.name} \u043F\u0440\u043E\u0442\u0438\u0432 ${lo.name}. \u041F\u0440\u0435\u0438\u043C\u0443\u0449\u0435\u0441\u0442\u0432\u043E \u043F\u043B\u043E\u0449\u0430\u0434\u043A\u0438 \u0443 ${hi.name}.`);
    }
    po.series.push(...next);
    po.round += 1;
  }
  function finishSeason(state) {
    const po = state.playoffs;
    const champId = po.series.find((s) => s.round === 3)?.winner;
    if (!champId) return;
    po.champion = champId;
    const P = state.players;
    const champ = state.teams[champId];
    const regular = rankAll(state)[0];
    const U = state.teams[state.userTeamId];
    const userSeries = po.series.filter((s) => s.high === U.id || s.low === U.id);
    let userResult = "\u041D\u0435 \u0432\u044B\u0448\u043B\u0430 \u0432 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444";
    if (champId === U.id) userResult = "\u041E\u0431\u043B\u0430\u0434\u0430\u0442\u0435\u043B\u044C \u041A\u0443\u0431\u043A\u0430 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430";
    else if (userSeries.length) {
      const lost = userSeries.find((s) => s.winner && s.winner !== U.id);
      userResult = lost ? `\u041F\u043B\u0435\u0439-\u043E\u0444\u0444: \u0432\u044B\u043B\u0435\u0442 \u0432 \u0441\u0442\u0430\u0434\u0438\u0438 \xAB${roundName(lost.round)}\xBB` : "\u0423\u0447\u0430\u0441\u0442\u043D\u0438\u043A \u043F\u043B\u0435\u0439-\u043E\u0444\u0444";
    }
    const mvp = champ.players.map((id) => P[id]).filter(isSkater).sort((a, b) => points(b) - points(a))[0];
    po.mvp = mvp?.id ?? null;
    const playoffBonuses = settleBonuses(state, "playoffs");
    if (playoffBonuses.total > 0) addNews(state, "info", `\u0411\u043E\u043D\u0443\u0441\u044B \u0437\u0430 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444: ${formatMoney(playoffBonuses.total)} \u2014 ${playoffBonuses.lines.join("; ")}.`, U.id);
    let userRev = 0;
    let userPay = 0;
    for (const t of Object.values(state.teams)) {
      const arenaLv = t.facilities?.arena ?? 1;
      let settlement = 26e7 + (arenaLv - 1) * 25e6 + t.record.points * 85e5;
      settlement += po.series.filter((s) => s.high === t.id || s.low === t.id).length * 4e7;
      if (t.id === champId) settlement += 1e8;
      if (regular.id === t.id) settlement += 5e7;
      const pay = payroll(t.players, P);
      t.budget += settlement - pay;
      if (t.id === state.userTeamId) {
        userRev = settlement + (t.seasonGateRevenue ?? 0);
        userPay = pay;
      }
    }
    if (champId === U.id) state.trophies.push({ season: state.league.season, title: "\u041A\u0443\u0431\u043E\u043A \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430" });
    if (regular.id === U.id) state.trophies.push({ season: state.league.season, title: "\u041A\u0443\u0431\u043E\u043A \u041A\u043E\u043D\u0442\u0438\u043D\u0430" });
    const finalSeries = po.series.find((s) => s.round === 3);
    const loser = state.teams[champId === finalSeries.high ? finalSeries.low : finalSeries.high];
    const place = rankConference(state, U.conference).indexOf(U) + 1;
    const verdict = evaluateBoard(state, { place, madePlayoffs: userSeries.length > 0, roundsWon: userSeries.filter((x) => x.winner === U.id).length });
    const penPts = U.record.capPenaltyPoints ?? 0;
    const finalBonus = penPts > 0 ? Math.round(verdict.bonus * 0.5) : verdict.bonus;
    U.budget += finalBonus;
    const fineNote = (U.capFinesTotal ?? 0) > 0 ? `, \u0448\u0442\u0440\u0430\u0444\u044B \u043F\u043E\u0442\u043E\u043B\u043A\u0430 ${formatMoney(U.capFinesTotal)}` : "";
    state.summaries.push({ season: state.league.season, champion: champId, regularWinner: regular.id, userResult, userPoints: U.record.points, userPlace: place, awards: po.awards, revenue: userRev, payroll: userPay, board: verdict.text, boardBonus: finalBonus });
    addNews(state, "info", `${verdict.text}${finalBonus > 0 ? ` \u041F\u0440\u0435\u043C\u0438\u0430\u043B\u044C\u043D\u044B\u0435 \u043A\u043B\u0443\u0431\u0443: ${formatMoney(finalBonus)}.` : ""} \u0424\u0438\u043D\u0430\u043D\u0441\u044B \u0441\u0435\u0437\u043E\u043D\u0430: \u0434\u043E\u0445\u043E\u0434\u044B ${formatMoney(userRev)}, \u0437\u0430\u0440\u043F\u043B\u0430\u0442\u044B ${formatMoney(userPay)}${fineNote}.`, U.id);
    addNews(state, "playoff", `${champ.name} \u2014 \u043E\u0431\u043B\u0430\u0434\u0430\u0442\u0435\u043B\u044C \u041A\u0443\u0431\u043A\u0430 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430! \u0424\u0438\u043D\u0430\u043B \u043F\u0440\u043E\u0442\u0438\u0432 ${loser.name} \u2014 ${finalSeries.wins[0]}:${finalSeries.wins[1]}. \u0421\u0430\u043C\u044B\u0439 \u0446\u0435\u043D\u043D\u044B\u0439 \u0438\u0433\u0440\u043E\u043A \u043F\u043B\u0435\u0439-\u043E\u0444\u0444: ${mvp?.name ?? "\u2014"}.`);
    state.phase = "offseason";
    state.offseason = startOffseason(state);
    addNews(state, "info", "\u041C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u044C\u0435: \u043F\u0440\u043E\u0434\u043B\u0438\u0442\u0435 \u0438\u0441\u0442\u0435\u043A\u0430\u044E\u0449\u0438\u0435 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u044B \u0438 \u043F\u043E\u0434\u043F\u0438\u0448\u0438\u0442\u0435 \u0441\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0445 \u0430\u0433\u0435\u043D\u0442\u043E\u0432, \u0437\u0430\u0442\u0435\u043C \u043D\u0430\u0447\u043D\u0438\u0442\u0435 \u043D\u043E\u0432\u044B\u0439 \u0441\u0435\u0437\u043E\u043D.", U.id);
  }
  function ensurePlayoffDay(state) {
    if (state.day < state.schedule.length) return;
    const po = state.playoffs;
    if (!po || po.champion) return;
    for (let guard = 0; guard < 10; guard++) {
      const round2 = po.series.filter((s) => s.round === po.round);
      const active = round2.filter((s) => !s.done);
      if (!active.length) {
        if (po.round === 3) {
          finishSeason(state);
          return;
        }
        buildNextRound(state);
        continue;
      }
      const day = state.schedule.length;
      const games = [];
      for (const s of active) {
        const k = s.games.length;
        const home = [0, 1, 4, 6].includes(k) ? s.high : s.low;
        const away = home === s.high ? s.low : s.high;
        const g = { id: state.nextGameId++, day, home, away, played: false, result: null, kind: "playoff", seriesId: s.id };
        s.games.push(g.id);
        games.push(g);
      }
      state.schedule.push(games);
      return;
    }
  }
  var names = (state, ids) => ids.map((id) => state.players[id]?.name).join(", ");
  function tradeVerdict(state, partnerId, give, get, cash = 0) {
    if (!give.length && !get.length && !cash) return { status: "empty", reason: "\u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u0438\u0433\u0440\u043E\u043A\u043E\u0432: \u0441\u0432\u043E\u0438\u0445 \u0441\u043B\u0435\u0432\u0430, \u043F\u0430\u0440\u0442\u043D\u0451\u0440\u0430 \u0441\u043F\u0440\u0430\u0432\u0430", ratio: 0 };
    const user = state.teams[state.userTeamId];
    const w = tradeWindow(state);
    if (!w.open) return { status: "blocked", reason: w.text, ratio: 0 };
    const shape = tradeShapeProblem(give, get, cash);
    if (shape) return { status: "empty", reason: shape, ratio: 0 };
    if (cash > 0 && user.budget < cash) return { status: "blocked", reason: `\u0412 \u0431\u044E\u0434\u0436\u0435\u0442\u0435 \u043A\u043B\u0443\u0431\u0430 \u043D\u0435\u0442 ${formatTradeCash(cash)} \u043D\u0430 \u0434\u043E\u043F\u043B\u0430\u0442\u0443`, ratio: 0 };
    if (give.some((id) => get.includes(id))) return { status: "blocked", reason: "\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u043C\u043E\u0436\u0435\u0442 \u0431\u044B\u0442\u044C \u0441 \u043E\u0431\u0435\u0438\u0445 \u0441\u0442\u043E\u0440\u043E\u043D", ratio: 0 };
    const problem = userSideProblem(state, give, get);
    if (problem) return { status: "blocked", reason: `\u041E\u0431\u043C\u0435\u043D \u043D\u0435\u0432\u043E\u0437\u043C\u043E\u0436\u0435\u043D: ${problem}`, ratio: 0 };
    const ev = evaluateTrade(state, partnerId, give, get, cash);
    if (ev.ok) return { status: "yes", reason: ev.reason, ratio: ev.ratio };
    const margin = give.length === 0 || get.length === 0 ? 1.1 : 1.03;
    return { status: ev.ratio >= margin * 0.9 && !/отклоняет: (?!по их оценке)/.test(ev.reason) ? "close" : "no", reason: ev.reason, ratio: ev.ratio };
  }
  function proposeTrade(partnerId, give, get, cash = 0) {
    let out = { ok: false, reason: "" };
    store.update((state) => {
      const U = state.userTeamId;
      const user = state.teams[U];
      const v = tradeVerdict(state, partnerId, give, get, cash);
      if (v.status !== "yes") {
        out = { ok: false, reason: v.reason };
        return;
      }
      executeTrade(state, U, partnerId, give, get, cash);
      const money = formatTradeCash(cash);
      const toUser = [get.length ? names(state, get) : "", cash < 0 ? money : ""].filter(Boolean).join(" \u0438 ");
      const toPartner = [give.length ? names(state, give) : "", cash > 0 ? money : ""].filter(Boolean).join(" \u0438 ");
      addNews(state, "trade", `${give.length && get.length ? "\u041E\u0431\u043C\u0435\u043D" : "\u0421\u0434\u0435\u043B\u043A\u0430"} \u0441 ${state.teams[partnerId].name}: \u0432 ${user.name} \u2014 ${toUser}, \u0432 ${state.teams[partnerId].short} \u2014 ${toPartner}`, U);
      out = { ok: true, reason: v.reason };
    });
    return out;
  }
  function respondOffer(offerId, accept) {
    let err = null;
    store.update((state) => {
      const o = state.offers.find((x) => x.id === offerId);
      if (!o) return;
      const U = state.userTeamId;
      const P = state.players;
      const user = state.teams[U];
      if (!accept) {
        state.offers = state.offers.filter((x) => x.id !== offerId);
        addNews(state, "offer", `\u0412\u044B \u043E\u0442\u043A\u043B\u043E\u043D\u0438\u043B\u0438 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 ${state.teams[o.from].name}`, U);
        return;
      }
      const w = tradeWindow(state);
      const stale = o.get.some((id) => P[id].teamId !== U) || o.give.some((id) => P[id].teamId !== o.from);
      const problem = !w.open ? w.text : stale ? "\u041F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u0443\u0441\u0442\u0430\u0440\u0435\u043B\u043E: \u0441\u043E\u0441\u0442\u0430\u0432\u044B \u0438\u0437\u043C\u0435\u043D\u0438\u043B\u0438\u0441\u044C" : userSideProblem(state, o.get, o.give) ?? clubSideProblem(state, o.from, o.give, o.get);
      if (problem) {
        err = problem.charAt(0).toUpperCase() + problem.slice(1);
        if (stale || !w.open) state.offers = state.offers.filter((x) => x.id !== offerId);
        return;
      }
      state.offers = state.offers.filter((x) => x.id !== offerId);
      executeTrade(state, U, o.from, o.get, o.give);
      addNews(state, "trade", `\u041E\u0431\u043C\u0435\u043D \u0441 ${state.teams[o.from].name}: \u0432 ${user.name} \u2014 ${names(state, o.give)}, \u0432 ${state.teams[o.from].short} \u2014 ${names(state, o.get)}`, U);
    });
    return err;
  }
  function setTradeBlockWants(patch) {
    store.update((state) => {
      const tb = ensureTradeBlock(state);
      tb.wants = { ...tb.wants, ...patch };
    });
  }
  function shopTradeBlockNow() {
    let out = { ok: false, text: "" };
    store.update((state) => {
      const r = shopTradeBlock(state);
      if (r.error && !r.offers.length) {
        out = { ok: false, text: r.error };
        return;
      }
      const P = state.players;
      for (const o of r.offers) {
        state.offers.push(o);
        addNews(state, "offer", `${state.teams[o.from].name} \u043E\u0442\u0432\u0435\u0447\u0430\u0435\u0442 \u043D\u0430 \u0431\u043B\u043E\u043A \u043E\u0431\u043C\u0435\u043D\u043E\u0432: ${o.give.map((id) => P[id].name).join(", ")} \u0437\u0430 ${o.get.map((id) => P[id].name).join(", ")}.`, state.userTeamId);
      }
      out = { ok: true, text: `\u041F\u043E\u043B\u0443\u0447\u0435\u043D\u043E \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0439: ${r.offers.length}. \u041E\u043D\u0438 \u043F\u043E\u044F\u0432\u0438\u043B\u0438\u0441\u044C \u0432 \u0441\u043F\u0438\u0441\u043A\u0435 \u0432\u0445\u043E\u0434\u044F\u0449\u0438\u0445 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0439.` };
    });
    return out;
  }
  function assignUserScout(kind, target) {
    let err = null;
    store.update((state) => {
      err = assignScout(state, kind, target);
    });
    return err;
  }
  function cancelUserScout(kind, target) {
    store.update((state) => cancelScout(state, kind, target));
  }
  function answerRoomEvent(eventId, optionId) {
    store.update((state) => {
      const text = answerClubEvent(state, eventId, optionId);
      if (text) addNews(state, "info", text, state.userTeamId);
    });
  }
  function answerPress(optionId) {
    store.update((state) => {
      const text = answerPressConference(state, optionId);
      if (text) addNews(state, "info", text, state.userTeamId);
    });
  }
  function announcePreseason(state) {
    const ps = state.preseason;
    if (!ps || !ps.done || ps.champion === void 0) return;
    const key = `preseason-${ps.season}`;
    state.announcedWindows ?? (state.announcedWindows = []);
    if (state.announcedWindows.includes(key)) return;
    state.announcedWindows.push(key);
    const table = preseasonTable(ps);
    const place = table.findIndex((r) => r.id === state.userTeamId) + 1;
    const champ = state.teams[ps.champion];
    addNews(
      state,
      place === 1 ? "milestone" : "info",
      place === 1 ? `\u{1F3C6} \xAB${state.teams[state.userTeamId].name}\xBB \u0432\u044B\u0438\u0433\u0440\u044B\u0432\u0430\u0435\u0442 \u043F\u0440\u0435\u0434\u0441\u0435\u0437\u043E\u043D\u043D\u044B\u0439 \u0442\u0443\u0440\u043D\u0438\u0440 \xAB${ps.name}\xBB! \u0411\u043E\u043B\u0435\u043B\u044C\u0449\u0438\u043A\u0438 \u0438 \u0440\u0443\u043A\u043E\u0432\u043E\u0434\u0441\u0442\u0432\u043E \u0434\u043E\u0432\u043E\u043B\u044C\u043D\u044B.` : `\u041F\u0440\u0435\u0434\u0441\u0435\u0437\u043E\u043D\u043D\u044B\u0439 \u0442\u0443\u0440\u043D\u0438\u0440 \xAB${ps.name}\xBB (${ps.city}): \u043F\u043E\u0431\u0435\u0434\u0438\u0442\u0435\u043B\u044C \u2014 \xAB${champ.name}\xBB, \u0443 \u043D\u0430\u0441 ${place}-\u0435 \u043C\u0435\u0441\u0442\u043E.`,
      state.userTeamId
    );
  }
  function playPreseason(mode) {
    let text = null;
    store.update((state) => {
      if (state.phase !== "season" || state.day !== 0) return;
      const r = playPreseasonRound(state, mode);
      if (!r) return;
      text = r.text;
      if (r.finished) announcePreseason(state);
    });
    return text;
  }
  function setTradeFlag(id, flag) {
    store.update((state) => {
      const p = state.players[id];
      if (!p || p.teamId !== state.userTeamId) return;
      if (flag) p.tradeFlag = flag;
      else delete p.tradeFlag;
    });
  }
  function committedPayroll(state, t) {
    return effectivePayroll(t, state.players, state.phase);
  }
  function offerContract(id, salary, years, withNmc = false, twoWay = false, extras, rewrite = false) {
    let out = { ok: false, text: "\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D", left: 0 };
    store.update((state) => {
      const P = state.players;
      const p = P[id];
      const t = state.teams[state.userTeamId];
      if (!p) return;
      const fail = (text) => {
        out = { ok: false, text, left: talksLeft(state, p) };
      };
      const free2 = !p.teamId;
      const own = p.teamId === t.id;
      salary = Math.round(salary / 1e5) * 1e5;
      years = Math.round(years);
      const applyNmc = withNmc && canHaveNmc(p) && years >= 2 && !twoWay;
      if (twoWay && !canSignTwoWay(p)) return fail("\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u0441\u043E\u0433\u043B\u0430\u0441\u0435\u043D \u043D\u0430 \u0434\u0432\u0443\u0441\u0442\u043E\u0440\u043E\u043D\u043D\u0438\u0439 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442. \u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u043E\u0434\u043D\u043E\u0441\u0442\u043E\u0440\u043E\u043D\u043D\u0438\u0439.");
      const applyTwoWay = twoWay && !applyNmc;
      if (!free2 && !own) return fail("\u0418\u0433\u0440\u043E\u043A \u043F\u0440\u0438\u043D\u0430\u0434\u043B\u0435\u0436\u0438\u0442 \u0434\u0440\u0443\u0433\u043E\u043C\u0443 \u043A\u043B\u0443\u0431\u0443 \u2014 \u0435\u0433\u043E \u043C\u043E\u0436\u043D\u043E \u043F\u043E\u043B\u0443\u0447\u0438\u0442\u044C \u0442\u043E\u043B\u044C\u043A\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u043C");
      if (!(salary > 0) || years < 1) return fail("\u0423\u043A\u0430\u0436\u0438\u0442\u0435 \u043E\u043A\u043B\u0430\u0434 \u0438 \u0441\u0440\u043E\u043A \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u0430");
      const salBounds = playerSalaryBounds(state, p);
      if (salBounds.configuredMin !== null && salary < salBounds.configuredMin) {
        return fail(`\u041E\u043A\u043B\u0430\u0434 \u043D\u0438\u0436\u0435 \u043C\u0438\u043D\u0438\u043C\u0430\u043B\u044C\u043D\u043E\u0433\u043E \u043F\u043E\u0440\u043E\u0433\u0430 \u043B\u0438\u0433\u0438${p.age <= 21 && state.league.minSalaryU21 !== void 0 ? " (U21)" : ""}: \u043C\u0438\u043D\u0438\u043C\u0443\u043C ${formatMoney(salBounds.configuredMin)}`);
      }
      if (salBounds.max !== null && salary > salBounds.max) {
        return fail(`\u041E\u043A\u043B\u0430\u0434 \u043F\u0440\u0435\u0432\u044B\u0448\u0430\u0435\u0442 \u043C\u0430\u043A\u0441\u0438\u043C\u0430\u043B\u044C\u043D\u044B\u0439 \u043F\u043E\u0440\u043E\u0433 \u043B\u0438\u0433\u0438: \u043C\u0430\u043A\u0441\u0438\u043C\u0443\u043C ${formatMoney(salBounds.max)}`);
      }
      const capState = getCapSummary(state, t.id);
      if (capState.sanctionsActive) return fail(`${LG()} \u0437\u0430\u0431\u043B\u043E\u043A\u0438\u0440\u043E\u0432\u0430\u043B\u0430 \u0440\u0435\u0433\u0438\u0441\u0442\u0440\u0430\u0446\u0438\u044E \u043D\u043E\u0432\u044B\u0445 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u043E\u0432 \u0438\u0437-\u0437\u0430 \u043F\u0440\u0435\u0432\u044B\u0448\u0435\u043D\u0438\u044F \u043F\u043E\u0442\u043E\u043B\u043A\u0430 \u0437\u0430\u0440\u043F\u043B\u0430\u0442!`);
      const expired = own && p.contract.years === 0;
      const isRewrite = own && rewrite && !expired;
      const extension = own && !isRewrite && p.contract.years === 1;
      if (own && !expired && !extension && !isRewrite) return fail(`\u041A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u0434\u0435\u0439\u0441\u0442\u0432\u0443\u0435\u0442 \u0435\u0449\u0451 ${p.contract.years} \u0441\u0435\u0437\u043E\u043D\u0430 \u2014 \u043F\u0440\u043E\u0434\u043B\u0435\u0432\u0430\u0442\u044C \u0435\u0433\u043E \u043C\u043E\u0436\u043D\u043E \u0432 \u043F\u043E\u0441\u043B\u0435\u0434\u043D\u0438\u0439 \u0433\u043E\u0434`);
      if (own && !isRewrite && p.contract.next) return fail("\u041A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u044D\u0442\u043E\u0433\u043E \u0438\u0433\u0440\u043E\u043A\u0430 \u0443\u0436\u0435 \u043F\u0440\u043E\u0434\u043B\u0451\u043D");
      if (free2 && activeKhlCount(t.players, P) >= MAX_ROSTER) {
        return fail(
          `\u0412 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u0435 ${LG()} \u0443\u0436\u0435 ${MAX_ROSTER} \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u2014 \u043E\u0442\u043F\u0440\u0430\u0432\u044C\u0442\u0435 \u0438\u0433\u0440\u043E\u043A\u0430 \u0432 \u0444\u0430\u0440\u043C-\u043A\u043B\u0443\u0431 ${FL()}, \u043F\u0435\u0440\u0435\u0432\u0435\u0434\u0438\u0442\u0435 \u0442\u0440\u0430\u0432\u043C\u0438\u0440\u043E\u0432\u0430\u043D\u043D\u043E\u0433\u043E \u0432 \u0414\u0421\u0411\u0422 \u0438\u043B\u0438 \u043E\u0441\u0432\u043E\u0431\u043E\u0434\u0438\u0442\u0435 \u043C\u0435\u0441\u0442\u043E`
        );
      }
      if (free2 && isLegionnaire(p)) {
        const fl = teamForeignLimit(t, state.league.foreignLimit);
        if (fl !== null) {
          const curLeg = countRosterLegionnaires(t.players, P);
          if (curLeg >= fl) return fail(`\u0414\u043E\u0441\u0442\u0438\u0433\u043D\u0443\u0442 \u043B\u0438\u043C\u0438\u0442 \u043B\u0435\u0433\u0438\u043E\u043D\u0435\u0440\u043E\u0432 ${LG()} (${curLeg} \u0438\u0437 ${fl}) \u2014 \u0441\u043D\u0430\u0447\u0430\u043B\u0430 \u043E\u0441\u0432\u043E\u0431\u043E\u0434\u0438\u0442\u0435 \u043B\u0435\u0433\u0438\u043E\u043D\u0435\u0440\u0441\u043A\u0443\u044E \u0432\u0430\u043A\u0430\u043D\u0441\u0438\u044E`);
        }
      }
      const clubCap = clubPayrollBudget(state, t.id);
      const hardCap = signingHardCap(state, t.id);
      const rfaOwnerId = free2 && p.rightsTeamId && p.rightsTeamId !== t.id && state.teams[p.rightsTeamId] ? p.rightsTeamId : null;
      const rfaComp = rfaOwnerId ? offerSheetCompensation(salary, p.overall) : 0;
      if (extension) {
        const next = commitments(t.players, P, 2)[1] + salary;
        if (next > hardCap) return fail(`\u0421\u043E \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u0433\u043E \u0441\u0435\u0437\u043E\u043D\u0430 \u0424\u041E\u0422 \u0441\u043E\u0441\u0442\u0430\u0432\u0438\u0442 ${formatMoney(next)} \u2014 \u044D\u0442\u043E \u0432\u044B\u0448\u0435 \u043F\u043E\u0442\u043E\u043B\u043A\u0430 \u043B\u0438\u0433\u0438 (${formatMoney(hardCap)})`);
      } else {
        const replacingInSeason = own && (isRewrite || expired && state.phase !== "offseason") ? p.contract.salary : 0;
        const now = committedPayroll(state, t) + salary - replacingInSeason;
        if (now > hardCap) return fail(`\u0421 \u044D\u0442\u0438\u043C \u043E\u043A\u043B\u0430\u0434\u043E\u043C \u0424\u041E\u0422 \u0441\u043E\u0441\u0442\u0430\u0432\u0438\u0442 ${formatMoney(now)} \u2014 \u044D\u0442\u043E \u0432\u044B\u0448\u0435 \u043F\u043E\u0442\u043E\u043B\u043A\u0430 \u043B\u0438\u0433\u0438 (${formatMoney(hardCap)})`);
      }
      const signing = Math.max(0, Math.round((extras?.signingBonus ?? 0) / 1e5) * 1e5);
      const bonuses = sanitizeBonuses(extras?.bonuses).filter((b) => bonusKindsFor(p).includes(b.kind));
      if (clubCap === null && t.budget < salary + rfaComp + signing) {
        return fail(
          rfaComp > 0 ? `\u0414\u043B\u044F \u043E\u0444\u0444\u0435\u0440\u0448\u0438\u0442\u0430 \u041E\u0421\u0410 \u043D\u0443\u0436\u0435\u043D \u0431\u044E\u0434\u0436\u0435\u0442 \u043D\u0430 \u043E\u043A\u043B\u0430\u0434 + \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044E${signing ? " + \u043F\u043E\u0434\u044A\u0451\u043C\u043D\u044B\u0435" : ""} (${formatMoney(salary + rfaComp + signing)}), \u0441\u0435\u0439\u0447\u0430\u0441 \u2014 ${formatMoney(t.budget)}` : `\u0412 \u0431\u044E\u0434\u0436\u0435\u0442\u0435 \u043A\u043B\u0443\u0431\u0430 \u0434\u043E\u043B\u0436\u043D\u043E \u0431\u044B\u0442\u044C \u043D\u0435 \u043C\u0435\u043D\u044C\u0448\u0435 \u0433\u043E\u0434\u043E\u0432\u043E\u0433\u043E \u043E\u043A\u043B\u0430\u0434\u0430 \u0438\u0433\u0440\u043E\u043A\u0430${signing ? " \u0438 \u043F\u043E\u0434\u044A\u0451\u043C\u043D\u044B\u0445" : ""} (${formatMoney(salary + signing)}), \u0441\u0435\u0439\u0447\u0430\u0441 \u2014 ${formatMoney(t.budget)}`
        );
      }
      const promised = !!(p.talks && p.talks.key === talksKey(state) && p.talks.promise);
      const v = negotiate(state, p, salary, years, t.id, applyNmc, applyTwoWay, { signingBonus: signing, bonuses });
      if (!v.accept) {
        out = { ok: false, text: v.text, left: v.left, counter: v.counter, tone: v.tone };
        return;
      }
      delete p.talks;
      const nmcTag = applyNmc ? " (\u0441 \u043F\u0443\u043D\u043A\u0442\u043E\u043C \u0417\u041D\u041E)" : applyTwoWay ? ` (\u0434\u0432\u0443\u0441\u0442\u043E\u0440\u043E\u043D\u043D\u0438\u0439 ${LG()}/${FL()})` : "";
      const extraTag = [signing ? `\u043F\u043E\u0434\u044A\u0451\u043C\u043D\u044B\u0435 ${formatMoney(signing)}` : "", bonuses.length ? `\u0431\u043E\u043D\u0443\u0441\u044B: ${bonuses.map((b) => `${bonusText(b)} \u2014 ${formatMoney(b.amount)}`).join(", ")}` : ""].filter(Boolean).join("; ");
      const term = `${years} ${years === 1 ? "\u0433\u043E\u0434" : years < 5 ? "\u0433\u043E\u0434\u0430" : "\u043B\u0435\u0442"}, ${formatMoney(salary)} \u0437\u0430 \u0441\u0435\u0437\u043E\u043D${nmcTag}${extraTag ? ` (${extraTag})` : ""}`;
      const cFlags = { twoWay: applyTwoWay, ...bonuses.length ? { bonuses } : {}, ...signing > 0 ? { signingBonus: signing } : {} };
      let debtNote = "";
      const signedHappy = () => {
        if (signing) t.budget -= signing;
        if (clubCap !== null) {
          const payNow = effectivePayroll(t, P, state.phase);
          if (payNow > clubCap) {
            const debt = payNow - clubCap;
            debtNote = ` \u0424\u041E\u0422 (${formatMoney(payNow)}) \u043F\u0440\u0435\u0432\u044B\u0441\u0438\u043B \u0431\u044E\u0434\u0436\u0435\u0442 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 (${formatMoney(clubCap)}) \u2014 \u0434\u043E\u043B\u0433: ${formatMoney(debt)}.`;
            addNews(state, "info", `\u0414\u041E\u041B\u0413 \u041F\u041E \u0417/\u041F: \u0424\u041E\u0422 \xAB${t.name}\xBB (${formatMoney(payNow)}) \u043F\u0440\u0435\u0432\u044B\u0441\u0438\u043B \u0431\u044E\u0434\u0436\u0435\u0442 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 (${formatMoney(clubCap)}). \u0422\u0435\u043A\u0443\u0449\u0438\u0439 \u0434\u043E\u043B\u0433: ${formatMoney(debt)}.`, t.id);
          }
        }
        if (v.generous) p.morale = clamp(p.morale + 6, 30, 99);
        if (promised) p.promise = { season: state.seasonNumber + (extension || state.phase === "offseason" ? 1 : 0) };
      };
      if (free2) {
        if (rfaOwnerId) {
          const rightsClub = state.teams[rfaOwnerId];
          const clubPay = committedPayroll(state, rightsClub);
          if (aiShouldMatchOfferSheet(state, rightsClub, p, salary, clubPay)) {
            p.contract = { salary, years, ...cFlags };
            p.teamId = rightsClub.id;
            p.rightsTeamId = rightsClub.id;
            rightsClub.players.push(id);
            state.freeAgents = state.freeAgents.filter((x) => x !== id);
            rightsClub.lineup = autoLineup(rightsClub.players, P, lineupConstraintsFor(state, rightsClub.id));
            addNews(
              state,
              "trade",
              `\u041E\u0444\u0444\u0435\u0440\u0448\u0438\u0442 \u043F\u043E\u0432\u0442\u043E\u0440\u0451\u043D! \xAB${rightsClub.name}\xBB \u043F\u043E\u0432\u0442\u043E\u0440\u0438\u043B\u0430 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \xAB${t.name}\xBB \u043F\u043E \u041E\u0421\u0410 ${p.name} (${term}) \u0438 \u0441\u043E\u0445\u0440\u0430\u043D\u0438\u043B\u0430 \u0438\u0433\u0440\u043E\u043A\u0430.`,
              t.id
            );
            out = {
              ok: false,
              matchedByClub: true,
              left: 0,
              text: `\xAB${rightsClub.name}\xBB \u0432\u043E\u0441\u043F\u043E\u043B\u044C\u0437\u043E\u0432\u0430\u043B\u0430\u0441\u044C \u043F\u0440\u0430\u0432\u043E\u043C \u041E\u0421\u0410 \u0438 \u043F\u043E\u0432\u0442\u043E\u0440\u0438\u043B\u0430 \u0432\u0430\u0448 \u043E\u0444\u0444\u0435\u0440\u0448\u0438\u0442 (${term}) \u2014 \u0438\u0433\u0440\u043E\u043A \u043E\u0441\u0442\u0430\u0451\u0442\u0441\u044F \u0432 \u0441\u0432\u043E\u0451\u043C \u043A\u043B\u0443\u0431\u0435!`
            };
            return;
          }
          t.budget -= rfaComp;
          rightsClub.budget += rfaComp;
        }
        p.contract = { salary, years, ...cFlags };
        signedHappy();
        p.teamId = t.id;
        p.inVhl = false;
        p.nmc = applyNmc;
        p.rightsTeamId = isRfaEligibleAge(p.age) ? t.id : null;
        if (isYouthPlayer(p) && !p.trainingPlan) p.trainingPlan = recommendYouthPlan(p);
        t.players.push(id);
        state.freeAgents = state.freeAgents.filter((x) => x !== id);
        ensureCaptains(t, P);
        t.lineup = sanitizeLineup(t.lineup, t.players, P, lineupConstraintsFor(state, t.id));
        const compNote = rfaOwnerId ? ` (\u043E\u0444\u0444\u0435\u0440\u0448\u0438\u0442 \u041E\u0421\u0410 \xB7 \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044F \xAB${state.teams[rfaOwnerId].short}\xBB ${formatMoney(rfaComp)})` : "";
        addNews(state, "trade", `${t.name} \u043F\u043E\u0434\u043F\u0438\u0441\u044B\u0432\u0430\u0435\u0442 ${rfaOwnerId ? "\u041E\u0421\u0410" : "\u0441\u0432\u043E\u0431\u043E\u0434\u043D\u043E\u0433\u043E \u0430\u0433\u0435\u043D\u0442\u0430"} ${p.name}: ${term}${compNote}`, t.id);
        out = { ok: true, text: `${p.name} \u043F\u043E\u0434\u043F\u0438\u0441\u0430\u043B \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442: ${term}${compNote}.${debtNote}`, left: v.left };
      } else if (expired) {
        p.contract = { salary, years, ...cFlags };
        signedHappy();
        p.nmc = applyNmc;
        p.rightsTeamId = isRfaEligibleAge(p.age) ? t.id : null;
        if (state.offseason) state.offseason.expiring = state.offseason.expiring.filter((x) => x !== id);
        addNews(state, "trade", `${p.name} \u043E\u0441\u0442\u0430\u0451\u0442\u0441\u044F \u0432 ${t.name}: \u043D\u043E\u0432\u044B\u0439 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u043D\u0430 ${term}`, t.id);
        out = { ok: true, text: `${p.name} \u043F\u043E\u0434\u043F\u0438\u0441\u0430\u043B \u043D\u043E\u0432\u044B\u0439 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442: ${term}.${debtNote}`, left: v.left };
      } else if (isRewrite) {
        p.contract = { salary, years, ...cFlags };
        signedHappy();
        p.nmc = applyNmc;
        p.rightsTeamId = isRfaEligibleAge(p.age) ? t.id : null;
        if (state.offseason) state.offseason.expiring = state.offseason.expiring.filter((x) => x !== id);
        addNews(state, "trade", `${t.name} \u043F\u0435\u0440\u0435\u043F\u043E\u0434\u043F\u0438\u0441\u0430\u043B\u0430 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u0441 ${p.name}: ${term}`, t.id);
        out = { ok: true, text: `${p.name} \u043F\u0435\u0440\u0435\u043F\u043E\u0434\u043F\u0438\u0441\u0430\u043B \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442: ${term}.${debtNote}`, left: v.left };
      } else {
        p.contract.next = { salary, years, ...cFlags };
        signedHappy();
        if (applyNmc) p.nmc = true;
        p.morale = clamp(p.morale + 5, 30, 99);
        addNews(state, "trade", `${p.name} \u043F\u0440\u043E\u0434\u043B\u0438\u043B \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u0441 ${t.name}: \u0441\u043E \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u0433\u043E \u0441\u0435\u0437\u043E\u043D\u0430 \u2014 ${term}`, t.id);
        out = { ok: true, text: `${p.name} \u043F\u0440\u043E\u0434\u043B\u0438\u043B \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442: \u0441\u043E \u0441\u043B\u0435\u0434\u0443\u044E\u0449\u0435\u0433\u043E \u0441\u0435\u0437\u043E\u043D\u0430 \u2014 ${term}.${debtNote}`, left: v.left };
      }
    });
    return out;
  }
  function sendToVhlOrWaivers(playerId) {
    let err = null;
    store.update((state) => {
      const P = state.players;
      const p = P[playerId];
      const U = state.userTeamId;
      const t = state.teams[U];
      if (!p || p.teamId !== U) {
        err = "\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u0432 \u0432\u0430\u0448\u0435\u043C \u043A\u043B\u0443\u0431\u0435";
        return;
      }
      if (p.inVhl) {
        err = `\u0418\u0433\u0440\u043E\u043A \u0443\u0436\u0435 \u043D\u0430\u0445\u043E\u0434\u0438\u0442\u0441\u044F \u0432 \u0444\u0430\u0440\u043C-\u043A\u043B\u0443\u0431\u0435 ${FL()}`;
        return;
      }
      if (isOnWaivers(state, playerId)) {
        err = `\u0418\u0433\u0440\u043E\u043A \u0443\u0436\u0435 \u0432\u044B\u0441\u0442\u0430\u0432\u043B\u0435\u043D \u043D\u0430 \u0434\u0440\u0430\u0444\u0442 \u043E\u0442\u043A\u0430\u0437\u043E\u0432 ${LG()} (48 \u0447)`;
        return;
      }
      if (p.nmc) {
        err = `\u0423 ${p.name} \u0434\u0435\u0439\u0441\u0442\u0432\u0443\u0435\u0442 \u043F\u0443\u043D\u043A\u0442 \u0417\u041D\u041E (\u0437\u0430\u043F\u0440\u0435\u0442 \u043D\u0430 \u043E\u0431\u043C\u0435\u043D \u0438 \u043E\u0442\u043F\u0440\u0430\u0432\u043A\u0443 \u0432 ${FL()} / \u0441\u043F\u0438\u0441\u043E\u043A \u043E\u0442\u043A\u0430\u0437\u043E\u0432)`;
        return;
      }
      const curVhl = t.players.filter((id) => P[id]?.inVhl).length;
      if (curVhl >= MAX_VHL_PLAYERS) {
        err = `\u0412 \u0444\u0430\u0440\u043C-\u043A\u043B\u0443\u0431\u0435 ${FL()} \u0443\u0436\u0435 \u043C\u0430\u043A\u0441\u0438\u043C\u0443\u043C \u043A\u043E\u043C\u0430\u043D\u0434\u0438\u0440\u043E\u0432\u0430\u043D\u043D\u044B\u0445 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 (${MAX_VHL_PLAYERS})`;
        return;
      }
      const activeAfter = t.players.filter((id) => id !== playerId && P[id] && !P[id].inVhl);
      const gGroup = groupOf2(p);
      const minReq = gGroup === "G" ? 2 : gGroup === "D" ? 4 : 8;
      const remGroup = activeAfter.filter((id) => groupOf2(P[id]) === gGroup).length;
      if (remGroup < minReq) {
        err = `\u0412 \u043E\u0441\u043D\u043E\u0432\u0435 ${LG()} \u0434\u043E\u043B\u0436\u043D\u043E \u043E\u0441\u0442\u0430\u0442\u044C\u0441\u044F \u043C\u0438\u043D\u0438\u043C\u0443\u043C ${minReq} \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u044D\u0442\u043E\u0439 \u043B\u0438\u043D\u0438\u0438`;
        return;
      }
      if (isWaiverExempt(p) || state.phase === "offseason") {
        p.inVhl = true;
        ensureCaptains(t, P);
        t.lineup = sanitizeLineup(t.lineup, t.players, P, lineupConstraintsFor(state, U));
        addNews(
          state,
          "info",
          `${p.name} \u043A\u043E\u043C\u0430\u043D\u0434\u0438\u0440\u043E\u0432\u0430\u043D \u0432 \u0444\u0430\u0440\u043C-\u043A\u043B\u0443\u0431 ${FL()} \u043F\u043E \u0434\u0432\u0443\u0441\u0442\u043E\u0440\u043E\u043D\u043D\u0435\u043C\u0443 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u0443 (\u0440\u0430\u0437\u0433\u0440\u0443\u0437\u043A\u0430 \u043F\u043E\u0442\u043E\u043B\u043A\u0430: ${formatMoney(vhlPlayerCapRelief(p))}).`,
          U
        );
      } else {
        state.waivers ?? (state.waivers = []);
        state.waivers.push({
          playerId,
          fromTeamId: U,
          postedDay: state.day,
          expiresDay: state.day + WAIVER_DAYS
        });
        const opts = lineupConstraintsFor(state, U);
        opts.excluded?.add(playerId);
        t.lineup = sanitizeLineup(t.lineup, t.players, P, opts);
        addNews(
          state,
          "trade",
          `\xAB${t.name}\xBB \u043F\u043E\u043C\u0435\u0441\u0442\u0438\u043B\u0430 ${p.name} \u0432 \u0441\u043F\u0438\u0441\u043E\u043A \u043E\u0442\u043A\u0430\u0437\u043E\u0432 ${LG()} \u043D\u0430 48 \u0447\u0430\u0441\u043E\u0432 (2 \u0434\u043D\u044F). \u0415\u0441\u043B\u0438 \u043D\u0438\u043A\u0442\u043E \u043D\u0435 \u0437\u0430\u0431\u0435\u0440\u0451\u0442 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u2014 \u0438\u0433\u0440\u043E\u043A \u043E\u0442\u043F\u0440\u0430\u0432\u0438\u0442\u0441\u044F \u0432 ${FL()}.`,
          U
        );
      }
    });
    return err;
  }
  function recallFromVhl(playerId) {
    let err = null;
    store.update((state) => {
      const P = state.players;
      const p = P[playerId];
      const U = state.userTeamId;
      const t = state.teams[U];
      if (!p || p.teamId !== U || !p.inVhl) return;
      if (activeKhlCount(t.players, P) >= MAX_ROSTER) {
        err = `\u0412 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u0435 ${LG()} \u0443\u0436\u0435 \u043C\u0430\u043A\u0441\u0438\u043C\u0443\u043C \u0438\u0433\u0440\u043E\u043A\u043E\u0432 (${MAX_ROSTER}/30) \u2014 \u0441\u043D\u0430\u0447\u0430\u043B\u0430 \u043E\u0442\u043F\u0440\u0430\u0432\u044C\u0442\u0435 \u0434\u0440\u0443\u0433\u043E\u0433\u043E \u0438\u0433\u0440\u043E\u043A\u0430 \u0432 ${FL()} \u0438\u043B\u0438 \u043E\u0441\u0432\u043E\u0431\u043E\u0434\u0438\u0442\u0435 \u043C\u0435\u0441\u0442\u043E`;
        return;
      }
      const fl = teamForeignLimit(t, state.league.foreignLimit);
      if (fl !== null && isLegionnaire(p) && countRosterLegionnaires(t.players, P) >= fl) {
        err = `\u041D\u0435\u043B\u044C\u0437\u044F \u0432\u044B\u0437\u0432\u0430\u0442\u044C \u043B\u0435\u0433\u0438\u043E\u043D\u0435\u0440\u0430 \u0438\u0437 ${FL()}: \u0432 \u043E\u0441\u043D\u043E\u0432\u0435 ${LG()} \u0443\u0436\u0435 ${fl} \u0438\u0437 ${fl} \u0438\u043D\u043E\u0441\u0442\u0440\u0430\u043D\u0446\u0435\u0432`;
        return;
      }
      const reliefLost = state.phase === "offseason" ? 0 : vhlPlayerCapRelief(p);
      const afterPay = effectivePayroll(t, P, state.phase) + reliefLost;
      const callupCap = signingHardCap(state, U);
      if (state.phase !== "offseason" && afterPay > callupCap) {
        err = `\u0412\u044B\u0437\u043E\u0432 \u0438\u0437 ${FL()} \u043F\u043E\u0434\u043D\u0438\u043C\u0435\u0442 \u0424\u041E\u0422 ${LG()} \u0434\u043E ${formatMoney(afterPay)} (\u0432\u044B\u0448\u0435 \u043F\u043E\u0442\u043E\u043B\u043A\u0430 \u043B\u0438\u0433\u0438 ${formatMoney(callupCap)})`;
        return;
      }
      p.inVhl = false;
      ensureCaptains(t, P);
      t.lineup = sanitizeLineup(t.lineup, t.players, P, lineupConstraintsFor(state, U));
      addNews(state, "info", `${p.name} \u0432\u044B\u0437\u0432\u0430\u043D \u0438\u0437 \u0444\u0430\u0440\u043C-\u043A\u043B\u0443\u0431\u0430 ${FL()} \u0432 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u0439 \u0441\u043E\u0441\u0442\u0430\u0432 \xAB${t.name}\xBB.`, U);
    });
    return err;
  }
  function claimFromWaivers(playerId) {
    let err = null;
    store.update((state) => {
      const w = (state.waivers ?? []).find((x) => x.playerId === playerId);
      if (!w) {
        err = "\u0418\u0433\u0440\u043E\u043A \u0443\u0436\u0435 \u043F\u043E\u043A\u0438\u043D\u0443\u043B \u0441\u043F\u0438\u0441\u043E\u043A \u043E\u0442\u043A\u0430\u0437\u043E\u0432";
        return;
      }
      const U = state.userTeamId;
      if (w.fromTeamId === U) {
        err = "\u042D\u0442\u043E \u0438\u0433\u0440\u043E\u043A \u0432\u0430\u0448\u0435\u0433\u043E \u043A\u043B\u0443\u0431\u0430";
        return;
      }
      const P = state.players;
      const p = P[playerId];
      const t = state.teams[U];
      const fromTeam = state.teams[w.fromTeamId];
      if (!p || !fromTeam) return;
      if (activeKhlCount(t.players, P) >= MAX_ROSTER) {
        err = `\u0412 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u0435 ${LG()} \u0443\u0436\u0435 ${MAX_ROSTER} \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u2014 \u0441\u043D\u0430\u0447\u0430\u043B\u0430 \u043E\u0441\u0432\u043E\u0431\u043E\u0434\u0438\u0442\u0435 \u043C\u0435\u0441\u0442\u043E \u0432 \u043E\u0441\u043D\u043E\u0432\u0435`;
        return;
      }
      const fl = teamForeignLimit(t, state.league.foreignLimit);
      if (fl !== null && isLegionnaire(p) && countRosterLegionnaires(t.players, P) >= fl) {
        err = `\u041F\u0440\u0435\u0432\u044B\u0448\u0435\u043D \u043B\u0438\u043C\u0438\u0442 \u043B\u0435\u0433\u0438\u043E\u043D\u0435\u0440\u043E\u0432 (${fl})`;
        return;
      }
      const afterPay = effectivePayroll(t, P, state.phase) + p.contract.salary;
      const waiverCap = signingHardCap(state, U);
      if (afterPay > waiverCap) {
        err = `\u041A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 ${formatMoney(p.contract.salary)} \u043D\u0435 \u043F\u043E\u043C\u0435\u0449\u0430\u0435\u0442\u0441\u044F \u043F\u043E\u0434 \u043F\u043E\u0442\u043E\u043B\u043E\u043A \u043B\u0438\u0433\u0438 (${formatMoney(afterPay)} / ${formatMoney(waiverCap)})`;
        return;
      }
      state.waivers = (state.waivers ?? []).filter((x) => x.playerId !== playerId);
      fromTeam.players = fromTeam.players.filter((id) => id !== playerId);
      p.teamId = U;
      p.inVhl = false;
      if (isRfaEligibleAge(p.age)) p.rightsTeamId = U;
      t.players.push(playerId);
      ensureCaptains(fromTeam, P);
      ensureCaptains(t, P);
      fromTeam.lineup = autoLineup(fromTeam.players, P, lineupConstraintsFor(state, fromTeam.id));
      t.lineup = sanitizeLineup(t.lineup, t.players, P, lineupConstraintsFor(state, U));
      addNews(
        state,
        "trade",
        `\u0414\u0440\u0430\u0444\u0442 \u043E\u0442\u043A\u0430\u0437\u043E\u0432 ${LG()}: \xAB${t.name}\xBB \u0431\u0435\u0441\u043F\u043B\u0430\u0442\u043D\u043E \u0437\u0430\u0431\u0440\u0430\u043B\u0430 ${p.name} (${formatMoney(p.contract.salary)}) \u0438\u0437 \xAB${fromTeam.name}\xBB!`,
        U
      );
    });
    return err;
  }
  function tenderQualifyingOffer(playerId) {
    let err = null;
    store.update((state) => {
      err = qualifyUserRfa(state, playerId);
    });
    return err;
  }
  function acquireRfaRights(playerId, price) {
    let out = { ok: false, reason: "" };
    store.update((state) => {
      const p = state.players[playerId];
      const U = state.userTeamId;
      const t = state.teams[U];
      if (!p || !p.rightsTeamId || p.rightsTeamId === U || p.teamId) {
        out = { ok: false, reason: "\u0421\u043F\u043E\u0440\u0442\u0438\u0432\u043D\u044B\u0435 \u043F\u0440\u0430\u0432\u0430 \u044D\u0442\u043E\u0433\u043E \u0438\u0433\u0440\u043E\u043A\u0430 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B \u0434\u043B\u044F \u0432\u044B\u043A\u0443\u043F\u0430" };
        return;
      }
      if (t.budget < price) {
        out = { ok: false, reason: "\u041D\u0435\u0434\u043E\u0441\u0442\u0430\u0442\u043E\u0447\u043D\u043E \u0441\u0440\u0435\u0434\u0441\u0442\u0432 \u0432 \u0431\u044E\u0434\u0436\u0435\u0442\u0435 \u043A\u043B\u0443\u0431\u0430" };
        return;
      }
      const holder = state.teams[p.rightsTeamId];
      t.budget -= price;
      if (holder) holder.budget += price;
      p.rightsTeamId = U;
      addNews(
        state,
        "trade",
        `\xAB${t.name}\xBB \u0432\u044B\u043A\u0443\u043F\u0438\u043B\u0430 \u0443 \xAB${holder?.name ?? LG()}\xBB \u0441\u043F\u043E\u0440\u0442\u0438\u0432\u043D\u044B\u0435 \u043F\u0440\u0430\u0432\u0430 \u041E\u0421\u0410 \u043D\u0430 ${p.name} \u0437\u0430 ${formatMoney(price)}!`,
        U
      );
      out = { ok: true, reason: `\u0421\u043F\u043E\u0440\u0442\u0438\u0432\u043D\u044B\u0435 \u043F\u0440\u0430\u0432\u0430 \u041E\u0421\u0410 \u043D\u0430 ${p.name} \u043F\u0435\u0440\u0435\u0448\u043B\u0438 \u0432 \xAB${t.name}\xBB!` };
    });
    return out;
  }
  function respondRfaOfferSheet(offerId, matchOffer) {
    let err = null;
    store.update((state) => {
      const sheet = (state.rfaOffers ?? []).find((o) => o.id === offerId);
      if (!sheet) return;
      const U = state.userTeamId;
      const t = state.teams[U];
      const from = state.teams[sheet.fromTeamId];
      const p = state.players[sheet.playerId];
      if (!p || !from) {
        state.rfaOffers = (state.rfaOffers ?? []).filter((o) => o.id !== offerId);
        return;
      }
      if (matchOffer) {
        if (activeKhlCount(t.players, state.players) >= MAX_ROSTER) {
          err = `\u0412 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u0435 ${LG()} \u0443\u0436\u0435 ${MAX_ROSTER} \u0438\u0433\u0440\u043E\u043A\u043E\u0432`;
          return;
        }
        const afterPay = committedPayroll(state, t) + sheet.salary;
        const rfaCap = signingHardCap(state, U);
        if (afterPay > rfaCap) {
          err = `\u0424\u041E\u0422 \u0441 \u044D\u0442\u0438\u043C \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u043E\u043C (${formatMoney(afterPay)}) \u043F\u0440\u0435\u0432\u044B\u0441\u0438\u0442 \u043F\u043E\u0442\u043E\u043B\u043E\u043A \u043B\u0438\u0433\u0438 (${formatMoney(rfaCap)})`;
          return;
        }
        if (clubPayrollBudget(state, U) === null && t.budget < sheet.salary) {
          err = `\u041D\u0435\u0434\u043E\u0441\u0442\u0430\u0442\u043E\u0447\u043D\u043E \u0441\u0440\u0435\u0434\u0441\u0442\u0432 \u0432 \u0431\u044E\u0434\u0436\u0435\u0442\u0435 (${formatMoney(t.budget)})`;
          return;
        }
        p.contract = { salary: sheet.salary, years: sheet.years };
        p.teamId = U;
        p.rightsTeamId = U;
        t.players.push(p.id);
        state.freeAgents = state.freeAgents.filter((id) => id !== p.id);
        state.rfaOffers = (state.rfaOffers ?? []).filter((o) => o.id !== offerId);
        t.lineup = sanitizeLineup(t.lineup, t.players, state.players, lineupConstraintsFor(state, U));
        addNews(
          state,
          "trade",
          `\xAB${t.name}\xBB \u043F\u043E\u0432\u0442\u043E\u0440\u0438\u043B\u0430 \u043E\u0444\u0444\u0435\u0440\u0448\u0438\u0442 \xAB${from.name}\xBB \u0438 \u0441\u043E\u0445\u0440\u0430\u043D\u0438\u043B\u0430 \u041E\u0421\u0410 ${p.name} (${formatMoney(sheet.salary)} \xD7 ${sheet.years} \u0433.)!`,
          U
        );
      } else {
        p.contract = { salary: sheet.salary, years: sheet.years };
        p.teamId = from.id;
        p.rightsTeamId = from.id;
        from.players.push(p.id);
        from.budget = Math.max(0, from.budget - sheet.compensation);
        t.budget += sheet.compensation;
        state.freeAgents = state.freeAgents.filter((id) => id !== p.id);
        state.rfaOffers = (state.rfaOffers ?? []).filter((o) => o.id !== offerId);
        from.lineup = autoLineup(from.players, state.players, lineupConstraintsFor(state, from.id));
        addNews(
          state,
          "trade",
          `\u041E\u0421\u0410 ${p.name} \u043F\u0435\u0440\u0435\u0445\u043E\u0434\u0438\u0442 \u0432 \xAB${from.name}\xBB \u043F\u043E \u043E\u0444\u0444\u0435\u0440\u0448\u0438\u0442\u0443; \xAB${t.name}\xBB \u043F\u043E\u043B\u0443\u0447\u0430\u0435\u0442 \u0434\u0435\u043D\u0435\u0436\u043D\u0443\u044E \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044E ${formatMoney(sheet.compensation)}!`,
          U
        );
      }
    });
    return err;
  }
  function pickJuniorProspect(prospectId) {
    let pickedName = null;
    store.update((state) => {
      const draft = state.offseason?.draft;
      if (!draft || draft.completed) return;
      if (currentDraftTeamId(draft) !== state.userTeamId) {
        advanceAiDraftToUser(state, draft);
      }
      if (currentDraftTeamId(draft) !== state.userTeamId) return;
      const rec = executeSingleDraftPick(state, draft, prospectId);
      if (rec) {
        const p = state.players[rec.playerId];
        pickedName = p?.name ?? null;
        if (p) {
          addNews(
            state,
            "milestone",
            `\u042F\u0440\u043C\u0430\u0440\u043A\u0430 \u044E\u043D\u0438\u043E\u0440\u043E\u0432 ${LG()} (\u0440\u0430\u0443\u043D\u0434 ${rec.round}, \u043F\u0438\u043A #${rec.overallPick}): \xAB${state.teams[state.userTeamId].name}\xBB \u0432\u044B\u0431\u0438\u0440\u0430\u0435\u0442 ${p.name} (${p.age} \u043B., \u041E\u0412\u0420 ${p.overall}, \u043F\u043E\u0442. ${p.potential})!`,
            state.userTeamId
          );
        }
      }
      advanceAiDraftToUser(state, draft);
    });
    return pickedName;
  }
  function finishJuniorDraftAuto() {
    store.update((state) => {
      const draft = state.offseason?.draft;
      if (!draft || draft.completed) return;
      const beforeLen = draft.picks.length;
      autoCompleteDraft(state, draft);
      const userNew = draft.picks.slice(beforeLen).filter((pk) => pk.teamId === state.userTeamId);
      if (userNew.length) {
        const namesList = userNew.map((pk) => state.players[pk.playerId]?.name).filter(Boolean).join(", ");
        addNews(state, "milestone", `\u0410\u0432\u0442\u043E\u0432\u044B\u0431\u043E\u0440 \u042F\u0440\u043C\u0430\u0440\u043A\u0438 \u044E\u043D\u0438\u043E\u0440\u043E\u0432 ${LG()}: \u0432 \u0441\u0438\u0441\u0442\u0435\u043C\u0443 \u043A\u043B\u0443\u0431\u0430 \u0437\u0430\u0447\u0438\u0441\u043B\u0435\u043D\u044B ${namesList}.`, state.userTeamId);
      }
    });
  }
  function toggleHallOfFameJersey(entryId) {
    store.update((state) => {
      const item = (state.hallOfFame ?? []).find((h) => h.id === entryId);
      if (item && item.teamId === state.userTeamId) {
        item.jerseyRetired = !item.jerseyRetired;
      }
    });
  }
  function releasePlayer(id) {
    let err = null;
    store.update((state) => {
      const p = state.players[id];
      const U = state.userTeamId;
      if (!p || p.teamId !== U) {
        err = "\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D \u0432 \u0432\u0430\u0448\u0435\u043C \u043A\u043B\u0443\u0431\u0435";
        return;
      }
      const t = state.teams[U];
      const cost = buyoutCost(state, p);
      const dead = state.phase !== "offseason" && p.contract.years > 0 && !p.contract.twoWay ? buyoutDeadCap(p.contract.salary) : 0;
      const debt = cost > t.budget ? cost - Math.max(0, t.budget) : 0;
      t.budget -= cost;
      if (dead > 0) t.deadCap = (t.deadCap ?? 0) + dead;
      toFreeAgency(state, id);
      if (state.offseason) state.offseason.expiring = state.offseason.expiring.filter((x) => x !== id);
      const twoWayNote = p.contract.twoWay ? " (\u0434\u0432\u0443\u0441\u0442\u043E\u0440\u043E\u043D\u043D\u0438\u0439 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442)" : "";
      const deadNote = dead > 0 ? ` (\xAB\u043C\u0451\u0440\u0442\u0432\u044B\u0435 \u0434\u0435\u043D\u044C\u0433\u0438\xBB \u043F\u043E\u0434 \u043F\u043E\u0442\u043E\u043B\u043A\u043E\u043C: ${formatMoney(dead)})` : "";
      const debtNote = debt > 0 ? ` \xB7 \u0434\u043E\u043B\u0433 \u043F\u043E \u0431\u044E\u0434\u0436\u0435\u0442\u0443: ${formatMoney(debt)}` : "";
      addNews(state, "trade", `${t.name} \u0440\u0430\u0441\u0442\u043E\u0440\u0433\u0430\u0435\u0442 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u0441 ${p.name}${twoWayNote}${cost > 0 ? `; \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044F \u0438\u0433\u0440\u043E\u043A\u0443 \u043F\u043E \u0440\u0435\u0433\u043B\u0430\u043C\u0435\u043D\u0442\u0443 \u2014 ${formatMoney(cost)}${deadNote}${debtNote}` : " (\u0431\u0435\u0437 \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u0438)"}`, U);
    });
    return err;
  }
  function letGo(id) {
    store.update((state) => letGoUser(state, id));
  }
  function placePlayerInLtir(playerId) {
    let err = null;
    store.update((state) => {
      const U = state.userTeamId;
      const p = state.players[playerId];
      const t = state.teams[U];
      if (!p || p.teamId !== U) {
        err = "\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u043F\u0440\u0438\u043D\u0430\u0434\u043B\u0435\u0436\u0438\u0442 \u0432\u0430\u0448\u0435\u043C\u0443 \u043A\u043B\u0443\u0431\u0443";
        return;
      }
      if (state.phase === "offseason") {
        err = "\u0412 \u043C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u044C\u0435 \u0441\u043F\u0438\u0441\u043E\u043A \u0442\u0440\u0430\u0432\u043C\u0438\u0440\u043E\u0432\u0430\u043D\u043D\u044B\u0445 \u043D\u0435 \u0434\u0435\u0439\u0441\u0442\u0432\u0443\u0435\u0442";
        return;
      }
      if (!canPlaceInLtir(p)) {
        err = `\u0412 \u0414\u0421\u0411\u0422 ${LG()} \u043C\u043E\u0436\u043D\u043E \u043F\u0435\u0440\u0435\u0432\u0435\u0441\u0442\u0438 \u0442\u043E\u043B\u044C\u043A\u043E \u0438\u0433\u0440\u043E\u043A\u0430 \u0441 \u0442\u0440\u0430\u0432\u043C\u043E\u0439 \u043E\u0442 ${LTIR_MIN_DAYS} \u0434\u043D\u0435\u0439`;
        return;
      }
      p.inLtir = true;
      p.playingThroughInjury = false;
      t.lineup = sanitizeLineup(t.lineup, t.players, state.players, lineupConstraintsFor(state, U));
      addNews(
        state,
        "injury",
        `${p.name} \u043F\u0435\u0440\u0435\u0432\u0435\u0434\u0451\u043D \u0432 \u0414\u0421\u0411\u0422 ${LG()}: \u0435\u0433\u043E \u0437\u0430\u0440\u043F\u043B\u0430\u0442\u0430 (${formatMoney(p.contract.salary)}) \u0432\u0440\u0435\u043C\u0435\u043D\u043D\u043E \u0432\u044B\u0432\u0435\u0434\u0435\u043D\u0430 \u0438\u0437-\u043F\u043E\u0434 \u043F\u043E\u0442\u043E\u043B\u043A\u0430 \u0437\u0430\u0440\u043F\u043B\u0430\u0442.`,
        U
      );
    });
    return err;
  }
  function activatePlayerFromLtir(playerId) {
    let err = null;
    store.update((state) => {
      const U = state.userTeamId;
      const p = state.players[playerId];
      const t = state.teams[U];
      if (!p || p.teamId !== U || !p.inLtir) return;
      if (p.injury && p.injury.days > 0) {
        err = `${p.name} \u0435\u0449\u0451 \u0432\u043E\u0441\u0441\u0442\u0430\u043D\u0430\u0432\u043B\u0438\u0432\u0430\u0435\u0442\u0441\u044F (${formatInjuryDays(p.injury.days)}) \u2014 \u0432\u044B\u0432\u0435\u0441\u0442\u0438 \u0438\u0437 \u0414\u0421\u0411\u0422 \u043C\u043E\u0436\u043D\u043E \u043F\u043E\u0441\u043B\u0435 \u0432\u044B\u0437\u0434\u043E\u0440\u043E\u0432\u043B\u0435\u043D\u0438\u044F`;
        return;
      }
      if (activeKhlCount(t.players, state.players) >= MAX_ROSTER) {
        err = `\u0412 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u0435 ${LG()} \u0443\u0436\u0435 ${MAX_ROSTER} \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u2014 \u0441\u043D\u0430\u0447\u0430\u043B\u0430 \u043E\u0442\u043F\u0440\u0430\u0432\u044C\u0442\u0435 \u043A\u043E\u0433\u043E-\u043D\u0438\u0431\u0443\u0434\u044C \u0432 ${FL()} \u0438\u043B\u0438 \u043E\u0441\u0432\u043E\u0431\u043E\u0434\u0438\u0442\u0435 \u043C\u0435\u0441\u0442\u043E`;
        return;
      }
      const fl = teamForeignLimit(t, state.league.foreignLimit);
      if (fl !== null && isLegionnaire(p) && countRosterLegionnaires(t.players, state.players) >= fl) {
        err = `\u041D\u0435\u043B\u044C\u0437\u044F \u0432\u044B\u0432\u0435\u0441\u0442\u0438 \u043B\u0435\u0433\u0438\u043E\u043D\u0435\u0440\u0430 \u0438\u0437 \u0414\u0421\u0411\u0422: \u0432 \u043E\u0441\u043D\u043E\u0432\u0435 ${LG()} \u0443\u0436\u0435 ${fl} \u0438\u0437 ${fl} \u0438\u043D\u043E\u0441\u0442\u0440\u0430\u043D\u0446\u0435\u0432`;
        return;
      }
      p.inLtir = false;
      const excess = capExcess(state, U);
      if (excess > 0) {
        p.inLtir = true;
        err = `\u041D\u0435\u043B\u044C\u0437\u044F \u0432\u044B\u0432\u0435\u0441\u0442\u0438 ${p.name} \u0438\u0437 \u0414\u0421\u0411\u0422: \u0424\u041E\u0422 \u043F\u0440\u0435\u0432\u044B\u0441\u0438\u0442 \u043F\u043E\u0442\u043E\u043B\u043E\u043A ${LG()} \u043D\u0430 ${formatMoney(excess)}. \u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u043E\u0441\u0432\u043E\u0431\u043E\u0434\u0438\u0442\u0435 \u043C\u0435\u0441\u0442\u043E (\u043F\u0435\u0440\u0435\u0432\u043E\u0434 \u0432 ${FL()}, \u043E\u0431\u043C\u0435\u043D \u0438\u043B\u0438 \u0432\u044B\u043A\u0443\u043F).`;
        return;
      }
      t.lineup = sanitizeLineup(t.lineup, t.players, state.players, lineupConstraintsFor(state, U));
      addNews(state, "injury", `${p.name} \u0432\u044B\u0432\u0435\u0434\u0435\u043D \u0438\u0437 \u0414\u0421\u0411\u0422 ${LG()} \u0438 \u0441\u043D\u043E\u0432\u0430 \u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0434\u043B\u044F \u0437\u0430\u044F\u0432\u043A\u0438 \u043D\u0430 \u043C\u0430\u0442\u0447\u0438.`, U);
    });
    return err;
  }
  function togglePlayThroughInjury(playerId) {
    let err = null;
    store.update((state) => {
      const U = state.userTeamId;
      const p = state.players[playerId];
      const t = state.teams[U];
      if (!p || p.teamId !== U) return;
      if (p.playingThroughInjury) {
        p.playingThroughInjury = false;
        t.lineup = sanitizeLineup(t.lineup, t.players, state.players, lineupConstraintsFor(state, U));
        return;
      }
      if (!canPlayThroughInjury(p, state.phase)) {
        err = `\u0412\u044B\u0445\u043E\u0434 \xAB\u043D\u0430 \u0443\u043A\u043E\u043B\u0430\u0445\xBB \u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0442\u043E\u043B\u044C\u043A\u043E \u0432 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444 \u041A\u0443\u0431\u043A\u0430 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430 \u043F\u0440\u0438 \u043B\u0451\u0433\u043A\u043E\u0439 \u0442\u0440\u0430\u0432\u043C\u0435 (\u0434\u043E ${PLAY_THROUGH_MAX_DAYS} \u0434\u043D.)`;
        return;
      }
      p.playingThroughInjury = true;
      t.lineup = sanitizeLineup(t.lineup, t.players, state.players, lineupConstraintsFor(state, U));
      addNews(
        state,
        "injury",
        `\u041A\u0443\u0431\u043E\u043A \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430: \u0432\u0440\u0430\u0447\u0438 \u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043B\u0438 ${p.name} \u043A \u0438\u0433\u0440\u0435 \xAB\u043D\u0430 \u0443\u043A\u043E\u043B\u0430\u0445\xBB (\u0448\u0442\u0440\u0430\u0444 \u22123 \u043A \u043D\u0430\u0432\u044B\u043A\u0430\u043C, \u043F\u043E\u0432\u044B\u0448\u0435\u043D\u043D\u044B\u0439 \u0440\u0438\u0441\u043A \u0440\u0435\u0446\u0438\u0434\u0438\u0432\u0430).`,
        U
      );
    });
    return err;
  }
  function upgradeClubFacility(key) {
    let err = null;
    store.update((state) => {
      const U = state.userTeamId;
      const t = state.teams[U];
      const fac = ensureFacilities(t);
      const cur = fac[key];
      const cost = facilityUpgradeCost(cur);
      if (cost === null) {
        err = "\u042D\u0442\u043E\u0442 \u043E\u0442\u0434\u0435\u043B \u0443\u0436\u0435 \u043C\u043E\u0434\u0435\u0440\u043D\u0438\u0437\u0438\u0440\u043E\u0432\u0430\u043D \u0434\u043E \u043C\u0430\u043A\u0441\u0438\u043C\u0430\u043B\u044C\u043D\u043E\u0433\u043E 5-\u0433\u043E \u0443\u0440\u043E\u0432\u043D\u044F";
        return;
      }
      if (t.budget < cost) {
        err = `\u041D\u0435\u0434\u043E\u0441\u0442\u0430\u0442\u043E\u0447\u043D\u043E \u0441\u0440\u0435\u0434\u0441\u0442\u0432 \u0432 \u0431\u044E\u0434\u0436\u0435\u0442\u0435 \u043A\u043B\u0443\u0431\u0430: \u043D\u0443\u0436\u043D\u043E ${formatMoney(cost)}, \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u043E ${formatMoney(t.budget)}`;
        return;
      }
      t.budget -= cost;
      fac[key] = cur + 1;
      if (state.board) {
        state.board.confidence = clamp(state.board.confidence + 2, 5, 100);
      }
      const meta = FACILITY_META.find((m) => m.key === key);
      addNews(
        state,
        "milestone",
        `\u041C\u043E\u0434\u0435\u0440\u043D\u0438\u0437\u0430\u0446\u0438\u044F \u043A\u043B\u0443\u0431\u0430: \xAB${meta?.title ?? key}\xBB \u043F\u043E\u0432\u044B\u0448\u0435\u043D \u0434\u043E \u0423\u0440. ${fac[key]} (\u2212${formatMoney(cost)}). ${meta ? meta.effectLabel(fac[key]) : ""}`,
        U
      );
    });
    return err;
  }
  var setTimeout = (_fn, _ms) => 0;
  var clearTimeout = (_id) => {
  };
  function __godotSetNewsId(id) {
    newsId = id;
  }

  // godot/runtime/career-kernel.ts
  function apply(input, action, seed, now, rawArgs = "{}") {
    const state = JSON.parse(input), args = JSON.parse(rawArgs);
    if (!state || typeof state !== "object" || !state.teams || !state.players || !Array.isArray(state.schedule)) throw new Error("Invalid career state");
    if (action === "day" && state.phase === "offseason") throw new Error("Season is over; complete the offseason first");
    if (action === "nextSeason" && state.phase !== "offseason") throw new Error("Not in offseason");
    let rng = seed >>> 0;
    const random = Math.random, time = Date.now;
    Math.random = () => {
      rng = Math.imul(rng, 1664525) + 1013904223 >>> 0;
      return rng / 4294967296;
    };
    Date.now = () => now;
    try {
      const maxId = (state.news ?? []).reduce((max, n) => Math.max(max, typeof n?.id === "number" ? n.id : 0), 0);
      clearTradeCache();
      __godotSetNewsId(maxId + 1);
      store.set(state);
      let userPlayed = false, message, match;
      const own = (id) => typeof id === "string" && state.players[id]?.teamId === state.userTeamId;
      const playerId = () => {
        if (!own(args.id)) throw new Error("\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u043F\u0440\u0438\u043D\u0430\u0434\u043B\u0435\u0436\u0438\u0442 \u0432\u0430\u0448\u0435\u043C\u0443 \u043A\u043B\u0443\u0431\u0443");
        return args.id;
      };
      switch (action) {
        case "coachMatch": {
          if (state.phase === "offseason" || !Array.isArray(args.steps) || args.steps.length > 34 || !Number.isInteger(args.gameId) || typeof args.commit !== "boolean") throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0441\u043E\u0441\u0442\u043E\u044F\u043D\u0438\u0435 \u043C\u0430\u0442\u0447\u0430");
          const game = (state.schedule[state.day] ?? []).find((g) => g.id === args.gameId && !g.played && (g.home === state.userTeamId || g.away === state.userTeamId));
          if (!game) throw new Error("\u0421\u0435\u0433\u043E\u0434\u043D\u044F\u0448\u043D\u0438\u0439 \u043C\u0430\u0442\u0447 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
          const { sim } = makeUserSim(state, game), side = game.home === state.userTeamId ? 0 : 1;
          installLiveSnapshots(sim);
          for (const step of args.steps) {
            if (!step || typeof step !== "object" || sim.status === "done" || !["balanced", "aggressive", "trap"].includes(step.forecheck) || !["balanced", "shoot", "cycle"].includes(step.style) || !["normal", "early", "never"].includes(step.pullGoalie) || typeof step.shortBench !== "boolean" || typeof step.emptyNet !== "boolean" || typeof step.timeout !== "boolean" || typeof step.swapGoalie !== "boolean") throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0440\u0435\u0448\u0435\u043D\u0438\u0435 \u043D\u0430 \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0435");
            applyIntermissionPP(sim, step, state, side);
            applyIntermissionSwap(sim, step, state, side);
            sim.setTactics(side, { forecheck: step.forecheck, style: step.style, pullGoalie: step.pullGoalie });
            sim.setShortBench(side, step.shortBench);
            sim.setForceEmptyNet(side, step.emptyNet);
            if (step.timeout && !sim.useTeamTimeout(side, sim.sec)) throw new Error("\u0422\u0430\u0439\u043C-\u0430\u0443\u0442 \u0443\u0436\u0435 \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u043E\u0432\u0430\u043D");
            if (step.swapGoalie) {
              const L = cloneLineup(sim.team(side).lineup);
              if (!L.backupG || !state.players[L.backupG] || isUnavailable(state.players[L.backupG], state.phase)) throw new Error("\u0417\u0430\u043F\u0430\u0441\u043D\u043E\u0439 \u0432\u0440\u0430\u0442\u0430\u0440\u044C \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
              const old = L.starterG;
              L.starterG = L.backupG;
              L.backupG = old;
              sim.setLineup(side, L);
              sim.setGoalie(side, L.starterG);
            }
            const blockStart = sim.sec, blockKind = sim.status;
            let blockEvents;
            if (sim.status === "so") {
              const candidates = sim.shootoutCandidates(side), selected = step.shooters ?? [];
              if (!Array.isArray(selected) || selected.length > 3 || new Set(selected).size !== selected.length || selected.some((id) => !candidates.includes(id))) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u0438\u0441\u043F\u043E\u043B\u043D\u0438\u0442\u0435\u043B\u0438 \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432");
              const order = [...selected];
              for (const id of candidates) if (order.length < 3 && !order.includes(id)) order.push(id);
              sim.soOrder[side] = order;
              blockEvents = sim.simShootout();
            } else if (sim.status === "ot") blockEvents = sim.simOT();
            else blockEvents = sim.simPeriod();
            applyLiveInterventions(sim, step, state, game, blockEvents, blockStart, blockKind);
          }
          match = { gameId: game.id, home: game.home, away: game.away, period: sim.period, status: sim.status, score: sim.score, shots: sim.shots, stats: sim.stats, periodScores: sim.periodScores, goalie: sim.goalies[side], backup: sim.team(side).lineup.backupG, timeoutUsed: sim.timeoutUsed[side], tactics: sim.tactics[side], shortBench: sim.shortBench[side], emptyNet: sim.forceEmptyNet[side], shootoutCandidates: sim.status === "so" ? sim.shootoutCandidates(side) : [], events: sim.events.filter((e) => ["goal", "penalty", "so_goal", "so_miss", "period_start", "period_end", "info"].includes(e.type)).slice(-60) };
          if (args.commit) {
            if (sim.status !== "done") throw new Error("\u041C\u0430\u0442\u0447 \u0435\u0449\u0451 \u043D\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D");
            __godotResetPressSeq();
            commitUserResult(game.id, sim.result());
            userPlayed = true;
            message = "\u041C\u0430\u0442\u0447 \u0438 \u0438\u0433\u0440\u043E\u0432\u043E\u0439 \u0434\u0435\u043D\u044C \u0441\u043E\u0445\u0440\u0430\u043D\u0435\u043D\u044B.";
          }
          break;
        }
        case "day":
          userPlayed = simulateDay(true);
          break;
        case "nextSeason":
          store.update((s) => beginNewSeason(s));
          break;
        case "lineupSlot": {
          const team = state.teams[state.userTeamId], P = state.players, before = team.lineup, L = cloneLineup(before);
          const key = args.slot, row = args.row, col = args.col, id = args.id;
          if (id !== null && (!own(id) || !team.players.includes(id) || P[id].inVhl)) throw new Error("\u0418\u0433\u0440\u043E\u043A \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0432 \u043E\u0441\u043D\u043E\u0432\u043D\u043E\u043C \u0441\u043E\u0441\u0442\u0430\u0432\u0435");
          const special = ["pp1", "pp2", "pk1", "pk2"].includes(key);
          if (special) {
            if (!Number.isInteger(col) || col < 0 || col >= (key.startsWith("pp") ? 5 : 4) || id && !dressedSkaters(L).has(id)) throw new Error("\u0412 \u0441\u043F\u0435\u0446\u0431\u0440\u0438\u0433\u0430\u0434\u044B \u043C\u043E\u0436\u043D\u043E \u043F\u043E\u0441\u0442\u0430\u0432\u0438\u0442\u044C \u0442\u043E\u043B\u044C\u043A\u043E \u043F\u043E\u043B\u0435\u0432\u043E\u0433\u043E \u0438\u0433\u0440\u043E\u043A\u0430 \u0438\u0437 \u0437\u0432\u0435\u043D\u044C\u0435\u0432");
            assignSpecial(L, key, col, id);
          } else {
            let current;
            const scalar = ["starterG", "backupG", "u20F", "u20D"].includes(key);
            if (scalar) current = L[key] ?? null;
            else if (["F", "D"].includes(key) && Number.isInteger(row) && row >= 0 && row < (key === "F" ? 4 : 3) && Number.isInteger(col) && col >= 0 && col < (key === "F" ? 3 : 2)) current = L[key][row][col];
            else throw new Error("\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u043E\u0435 \u043C\u0435\u0441\u0442\u043E \u0432 \u0441\u043E\u0441\u0442\u0430\u0432\u0435");
            if (id && ["starterG", "backupG"].includes(key) !== (P[id].position === "G")) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0430\u043C\u043F\u043B\u0443\u0430 \u0434\u043B\u044F \u0432\u044B\u0431\u0440\u0430\u043D\u043D\u043E\u0433\u043E \u043C\u0435\u0441\u0442\u0430");
            if (id) {
              for (const group of [L.F, L.D]) for (const line of group) for (let i = 0; i < line.length; i++) if (line[i] === id) line[i] = current;
              for (const k of ["starterG", "backupG", "u20F", "u20D"]) if (L[k] === id) L[k] = current;
            }
            if (scalar) L[key] = id;
            else L[key][row][col] = id;
          }
          dedupeLineup(L, before);
          if (L.u20F && !isU20ForwardLimiter(P[L.u20F])) throw new Error("\u0412 \u0441\u043B\u043E\u0442 U20 \u043C\u043E\u0436\u043D\u043E \u043F\u043E\u0441\u0442\u0430\u0432\u0438\u0442\u044C \u0442\u043E\u043B\u044C\u043A\u043E \u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0435\u0433\u043E \u0415\u0410\u042D\u0421 \u0434\u043E 20 \u043B\u0435\u0442");
          if (L.u20D && !isU20DefenseLimiter(P[L.u20D])) throw new Error("\u0412 \u0441\u043B\u043E\u0442 U20 \u043C\u043E\u0436\u043D\u043E \u043F\u043E\u0441\u0442\u0430\u0432\u0438\u0442\u044C \u0442\u043E\u043B\u044C\u043A\u043E \u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A\u0430 \u0415\u0410\u042D\u0421 \u0434\u043E 20 \u043B\u0435\u0442");
          const limit = teamForeignLimit(team, state.league.foreignLimit);
          if (limit !== null && countLineupLegionnaires(L, P) > limit) throw new Error(`\u041F\u0440\u0435\u0432\u044B\u0448\u0435\u043D \u043B\u0438\u043C\u0438\u0442 \u043B\u0435\u0433\u0438\u043E\u043D\u0435\u0440\u043E\u0432 \u0432 \u0437\u0430\u044F\u0432\u043A\u0435: ${limit}`);
          const used = [...L.F.flat(), ...L.D.flat(), ...L.pp1, ...L.pp2, ...L.pk1, ...L.pk2, L.starterG, L.backupG, L.u20F, L.u20D].filter(Boolean);
          for (const p of used) if (isUnavailable(P[p], state.phase)) throw new Error(`${P[p]?.name ?? "\u0418\u0433\u0440\u043E\u043A"} \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0438\u0437-\u0437\u0430 \u0442\u0440\u0430\u0432\u043C\u044B \u0438\u043B\u0438 \u0414\u0421\u0411\u0422`);
          for (const p of getCapSummary(state, team.id).suspendedIds) if (used.includes(p)) throw new Error(`${P[p]?.name ?? "\u0418\u0433\u0440\u043E\u043A"} \u0437\u0430\u0431\u043B\u043E\u043A\u0438\u0440\u043E\u0432\u0430\u043D \u043B\u0438\u0433\u043E\u0439`);
          setUserLineup(L);
          message = "\u0417\u0432\u0435\u043D\u044C\u044F \u043E\u0431\u043D\u043E\u0432\u043B\u0435\u043D\u044B.";
          break;
        }
        case "specialAuto": {
          if (!["pp", "pk", "all"].includes(args.kind)) throw new Error("\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u0430\u044F \u0441\u043F\u0435\u0446\u0431\u0440\u0438\u0433\u0430\u0434\u0430");
          const L = cloneLineup(state.teams[state.userTeamId].lineup);
          autoSpecialTeams(L, state.players, args.kind === "all" ? void 0 : args.kind);
          setUserLineup(L);
          message = "\u0421\u043F\u0435\u0446\u0431\u0440\u0438\u0433\u0430\u0434\u044B \u043F\u043E\u0434\u043E\u0431\u0440\u0430\u043D\u044B \u0430\u0432\u0442\u043E\u043C\u0430\u0442\u0438\u0447\u0435\u0441\u043A\u0438.";
          break;
        }
        case "days": {
          if (state.phase === "offseason") throw new Error("\u0421\u0435\u0437\u043E\u043D \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D");
          const r = simulateDays(5, true);
          message = `\u0421\u0438\u043C\u0443\u043B\u0438\u0440\u043E\u0432\u0430\u043D\u043E \u0434\u043D\u0435\u0439: ${r.days}. ${r.stop === "inbox" ? "\u041F\u043E\u044F\u0432\u0438\u043B\u0430\u0441\u044C \u043D\u043E\u0432\u0430\u044F \u0437\u0430\u0434\u0430\u0447\u0430 \u0432\u043E \u0432\u0445\u043E\u0434\u044F\u0449\u0438\u0445." : "\u0421\u0438\u043C\u0443\u043B\u044F\u0446\u0438\u044F \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043D\u0430."}`;
          break;
        }
        case "toGame": {
          if (state.phase === "offseason") throw new Error("\u0421\u0435\u0437\u043E\u043D \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D");
          const r = simulateToNextUserGame(true);
          message = { userGame: "\u0421\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u043C\u0430\u0442\u0447 \u0432\u0430\u0448\u0435\u0439 \u043A\u043E\u043C\u0430\u043D\u0434\u044B \u0433\u043E\u0442\u043E\u0432.", offseason: "\u0421\u0435\u0437\u043E\u043D \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D.", stalled: "\u0421\u0438\u043C\u0443\u043B\u044F\u0446\u0438\u044F \u043E\u0441\u0442\u0430\u043D\u043E\u0432\u043B\u0435\u043D\u0430.", inbox: "\u041F\u043E\u044F\u0432\u0438\u043B\u0430\u0441\u044C \u043D\u043E\u0432\u0430\u044F \u0437\u0430\u0434\u0430\u0447\u0430 \u0432\u043E \u0432\u0445\u043E\u0434\u044F\u0449\u0438\u0445." }[r];
          break;
        }
        case "preseason":
          if (!["main", "youth"].includes(args.mode)) throw new Error("\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B\u0439 \u0441\u043E\u0441\u0442\u0430\u0432");
          message = playPreseason(args.mode) ?? "\u041F\u0440\u0435\u0434\u0441\u0435\u0437\u043E\u043D\u043D\u044B\u0439 \u0442\u0443\u0440 \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D.";
          break;
        case "press":
          if (!state.press || args.option !== null && !state.press.options.some((x) => x.id === args.option)) throw new Error("\u0412\u043E\u043F\u0440\u043E\u0441 \u0438\u043B\u0438 \u043E\u0442\u0432\u0435\u0442 \u0431\u043E\u043B\u044C\u0448\u0435 \u043D\u0435 \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B");
          answerPress(args.option);
          message = "\u041E\u0442\u0432\u0435\u0442 \u043D\u0430 \u043F\u0440\u0435\u0441\u0441-\u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438 \u0441\u043E\u0445\u0440\u0430\u043D\u0451\u043D.";
          break;
        case "room": {
          const e = (state.roomEvents ?? []).find((x) => x.id === args.id);
          if (!e || !e.options.some((x) => x.id === args.option)) throw new Error("\u0421\u0438\u0442\u0443\u0430\u0446\u0438\u044F \u0438\u043B\u0438 \u043E\u0442\u0432\u0435\u0442 \u0431\u043E\u043B\u044C\u0448\u0435 \u043D\u0435 \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B");
          answerRoomEvent(args.id, args.option);
          message = "\u0420\u0435\u0448\u0435\u043D\u0438\u0435 \u0432 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0435 \u0441\u043E\u0445\u0440\u0430\u043D\u0435\u043D\u043E.";
          break;
        }
        case "offer":
          if (!(state.offers ?? []).some((x) => x.id === args.id) || typeof args.accept !== "boolean") throw new Error("\u041F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u0431\u043E\u043B\u044C\u0448\u0435 \u043D\u0435 \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u043E");
          message = respondOffer(args.id, args.accept) ?? (args.accept ? "\u041F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u043F\u0440\u0438\u043D\u044F\u0442\u043E." : "\u041F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u043E\u0442\u043A\u043B\u043E\u043D\u0435\u043D\u043E.");
          break;
        case "rfa":
          if (!(state.rfaOffers ?? []).some((x) => x.id === args.id) || typeof args.match !== "boolean") throw new Error("\u041E\u0444\u0444\u0435\u0440\u0448\u0438\u0442 \u0431\u043E\u043B\u044C\u0448\u0435 \u043D\u0435 \u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
          message = respondRfaOfferSheet(args.id, args.match) ?? (args.match ? "\u041E\u0444\u0444\u0435\u0440\u0448\u0438\u0442 \u043F\u043E\u0432\u0442\u043E\u0440\u0451\u043D." : "\u0418\u0433\u0440\u043E\u043A \u043E\u0442\u043F\u0443\u0449\u0435\u043D \u0437\u0430 \u043A\u043E\u043C\u043F\u0435\u043D\u0441\u0430\u0446\u0438\u044E.");
          break;
        case "claim":
          if (!(state.waivers ?? []).some((x) => x.playerId === args.id)) throw new Error("\u0418\u0433\u0440\u043E\u043A \u0431\u043E\u043B\u044C\u0448\u0435 \u043D\u0435 \u043D\u0430 \u0434\u0440\u0430\u0444\u0442\u0435 \u043E\u0442\u043A\u0430\u0437\u043E\u0432");
          message = claimFromWaivers(args.id) ?? "\u0418\u0433\u0440\u043E\u043A \u0437\u0430\u0431\u0440\u0430\u043D \u0441 \u0434\u0440\u0430\u0444\u0442\u0430 \u043E\u0442\u043A\u0430\u0437\u043E\u0432.";
          break;
        case "tradeFlag":
          if (![null, "block", "keep"].includes(args.flag)) throw new Error("\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B\u0439 \u0441\u0442\u0430\u0442\u0443\u0441");
          setTradeFlag(playerId(), args.flag);
          message = "\u0421\u0442\u0430\u0442\u0443\u0441 \u043E\u0431\u043C\u0435\u043D\u0430 \u043E\u0431\u043D\u043E\u0432\u043B\u0451\u043D.";
          break;
        case "tradeWants": {
          const { positions, minOvr, maxAge, maxSalary } = args;
          if (!Array.isArray(positions) || positions.length > 5 || new Set(positions).size !== positions.length || positions.some((p) => !["C", "LW", "RW", "D", "G"].includes(p)) || !Number.isInteger(minOvr) || minOvr < 0 || minOvr > 85 || !Number.isInteger(maxAge) || maxAge < 20 || maxAge > 40 || !Number.isFinite(maxSalary) || maxSalary < 0 || maxSalary > 1e9) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u043F\u043E\u0436\u0435\u043B\u0430\u043D\u0438\u044F \u043A \u043E\u0431\u043C\u0435\u043D\u0443");
          setTradeBlockWants({ positions, minOvr, maxAge, maxSalary });
          message = "\u041F\u043E\u0436\u0435\u043B\u0430\u043D\u0438\u044F \u043A \u043E\u0431\u043C\u0435\u043D\u0443 \u0441\u043E\u0445\u0440\u0430\u043D\u0435\u043D\u044B.";
          break;
        }
        case "buyRights": {
          const p = state.players[args.id];
          if (!p || p.teamId || !p.rightsTeamId || p.rightsTeamId === state.userTeamId || !state.freeAgents.includes(args.id) || !isRfaEligibleAge(p.age)) throw new Error("\u041F\u0440\u0430\u0432\u0430 \u0438\u0433\u0440\u043E\u043A\u0430 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B");
          const window2 = tradeWindow(state);
          if (!window2.open) throw new Error(window2.text);
          const price = Math.round(offerSheetCompensation(p.contract.salary || 25e6, p.overall) * 0.75);
          message = acquireRfaRights(args.id, price).reason;
          break;
        }
        case "hallJersey":
          if (typeof args.id !== "string" || !(state.hallOfFame ?? []).some((h) => h.id === args.id && h.teamId === state.userTeamId)) throw new Error("\u0417\u0430\u043F\u0438\u0441\u044C \u043A\u043B\u0443\u0431\u0430 \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D\u0430");
          toggleHallOfFameJersey(args.id);
          message = "\u0421\u0442\u0430\u0442\u0443\u0441 \u043D\u043E\u043C\u0435\u0440\u0430 \u0438\u0437\u043C\u0435\u043D\u0451\u043D.";
          break;
        case "shop":
          message = shopTradeBlockNow().text;
          break;
        case "pitch":
          if (typeof args.id !== "string" || !state.players[args.id] || state.players[args.id].teamId && !own(args.id) || !["role", "ambition", "coach", "development", "relocation"].includes(args.pitch)) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B");
          message = pitchToPlayer(args.id, args.pitch).text;
          break;
        case "coachOffer": {
          if (!(state.coachMarket ?? []).some((c) => c.id === args.id) || !["head", "assistant"].includes(args.role) || !Number.isFinite(args.salary) || args.salary < 0 || args.salary > 1e9 || !Number.isInteger(args.years) || args.years < 1 || args.years > 3) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u0443\u0441\u043B\u043E\u0432\u0438\u044F \u0442\u0440\u0435\u043D\u0435\u0440\u0430");
          const signing = args.signing ?? 0, bonuses = args.bonuses ?? [];
          if (!Number.isFinite(signing) || signing < 0 || signing > 1e9 || !Array.isArray(bonuses) || bonuses.length > 5 || new Set(bonuses.map((b) => b?.kind)).size !== bonuses.length || bonuses.some((b) => !b || !["playoffs", "round2", "confFinal", "final", "cup"].includes(b.kind) || b.target !== 0 || !Number.isFinite(b.amount) || b.amount <= 0 || b.amount > 1e9)) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u0431\u043E\u043D\u0443\u0441\u044B \u0442\u0440\u0435\u043D\u0435\u0440\u0430");
          const r = offerCoachContract(args.id, args.role, { salary: args.salary, years: args.years, signingBonus: signing, bonuses });
          message = r.text + ` \u041F\u043E\u043F\u044B\u0442\u043E\u043A: ${r.left}.`;
          break;
        }
        case "coachPitch":
          if (!(state.coachMarket ?? []).some((c) => c.id === args.id) || !["ambition", "authority", "project", "staff"].includes(args.pitch) || !Number.isInteger(args.years) || args.years < 1 || args.years > 3) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u044B \u0441 \u0442\u0440\u0435\u043D\u0435\u0440\u043E\u043C");
          message = pitchToCoach(args.id, args.pitch, args.years).text;
          break;
        case "coachFire":
          if (!["head", "assistant"].includes(args.role)) throw new Error("\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u0430\u044F \u0434\u043E\u043B\u0436\u043D\u043E\u0441\u0442\u044C");
          message = fireUserCoach(args.role) ?? "\u0422\u0440\u0435\u043D\u0435\u0440 \u0443\u0432\u043E\u043B\u0435\u043D.";
          break;
        case "meeting":
          if (!["support", "demand", "bonding"].includes(args.kind)) throw new Error("\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u043E\u0435 \u0441\u043E\u0431\u0440\u0430\u043D\u0438\u0435");
          message = holdTeamMeeting(args.kind) ?? "\u0420\u0435\u0448\u0435\u043D\u0438\u0435 \u043F\u0440\u0438\u043D\u044F\u0442\u043E.";
          break;
        case "scout":
          if (!["player", "team"].includes(args.kind) || typeof args.target !== "string" || !(args.kind === "player" ? state.players[args.target] : state.teams[args.target])) throw new Error("\u041E\u0431\u044A\u0435\u043A\u0442 \u0441\u043A\u0430\u0443\u0442\u0438\u043D\u0433\u0430 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
          message = assignUserScout(args.kind, args.target) ?? "\u0417\u0430\u0434\u0430\u043D\u0438\u0435 \u0441\u043A\u0430\u0443\u0442\u0443 \u0432\u044B\u0434\u0430\u043D\u043E.";
          break;
        case "scoutCancel":
          if (!["player", "team"].includes(args.kind) || typeof args.target !== "string") throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0437\u0430\u0434\u0430\u043D\u0438\u0435");
          cancelUserScout(args.kind, args.target);
          message = "\u0417\u0430\u0434\u0430\u043D\u0438\u0435 \u0441\u043A\u0430\u0443\u0442\u0430 \u043E\u0442\u043C\u0435\u043D\u0435\u043D\u043E.";
          break;
        case "autoLineup":
          autoFillLineup();
          message = "\u0417\u0432\u0435\u043D\u044C\u044F \u043F\u043E\u0434\u043E\u0431\u0440\u0430\u043D\u044B \u0430\u0432\u0442\u043E\u043C\u0430\u0442\u0438\u0447\u0435\u0441\u043A\u0438.";
          break;
        // Lines.tsx «Автосостав»: the best lineup under the legionnaire limit and league suspensions («Сбросить» is autoLineup above)
        case "autoLineupBest": {
          const U = state.teams[state.userTeamId];
          setUserLineup(autoLineup(U.players, state.players, lineupConstraintsFor(state, U.id)));
          message = "\u0417\u0432\u0435\u043D\u044C\u044F \u0441\u043E\u0431\u0440\u0430\u043D\u044B \u0441 \u0443\u0447\u0451\u0442\u043E\u043C \u043B\u0438\u043C\u0438\u0442\u043E\u0432 (\u0430\u0432\u0442\u043E\u0441\u043E\u0441\u0442\u0430\u0432).";
          break;
        }
        case "swapGoalies":
          swapStarterBackup();
          message = "\u0412\u0440\u0430\u0442\u0430\u0440\u0438 \u043F\u043E\u043C\u0435\u043D\u044F\u043B\u0438\u0441\u044C \u043C\u0435\u0441\u0442\u0430\u043C\u0438.";
          break;
        case "role": {
          const id = playerId();
          if (![null, "C", "A"].includes(args.role) || state.players[id].position === "G") throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u0430\u044F \u0440\u043E\u043B\u044C \u0438\u0433\u0440\u043E\u043A\u0430");
          setTeamRole(id, args.role);
          message = "\u0420\u043E\u043B\u044C \u0438\u0433\u0440\u043E\u043A\u0430 \u043E\u0431\u043D\u043E\u0432\u043B\u0435\u043D\u0430.";
          break;
        }
        case "tactics": {
          if (!["balanced", "aggressive", "trap"].includes(args.forecheck) || !["balanced", "shoot", "cycle"].includes(args.style) || !["normal", "early", "never"].includes(args.pullGoalie)) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u0430\u044F \u0442\u0430\u043A\u0442\u0438\u043A\u0430");
          setUserTactics({ forecheck: args.forecheck, style: args.style, pullGoalie: args.pullGoalie });
          message = "\u0422\u0430\u043A\u0442\u0438\u043A\u0430 \u043E\u0431\u043D\u043E\u0432\u043B\u0435\u043D\u0430.";
          break;
        }
        case "focus": {
          if (!["balanced", "attack", "defense", "special", "recovery", "chemistry", "skills"].includes(args.focus)) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0439 \u043F\u043B\u0430\u043D \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u043A\u0438");
          message = setUserTeamFocus(args.focus) ?? "\u041F\u043B\u0430\u043D \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u043A\u0438 \u043E\u0431\u043D\u043E\u0432\u043B\u0451\u043D.";
          break;
        }
        case "training": {
          const id = playerId(), p = state.players[id];
          if (p.age > 23 || !["balanced", "sniper", "playmaker", "twoway", "intensive", "goalie_reflex", "goalie_pos"].includes(args.plan) || (p.position === "G" ? ["sniper", "playmaker", "twoway"].includes(args.plan) : ["goalie_reflex", "goalie_pos"].includes(args.plan))) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0439 \u043F\u043B\u0430\u043D \u0440\u0430\u0437\u0432\u0438\u0442\u0438\u044F");
          setTrainingPlan(id, args.plan);
          message = "\u041F\u043B\u0430\u043D \u0440\u0430\u0437\u0432\u0438\u0442\u0438\u044F \u043E\u0431\u043D\u043E\u0432\u043B\u0451\u043D.";
          break;
        }
        case "week":
          if (args.days !== null && (!Array.isArray(args.days) || args.days.length !== 7 || args.days.some((d) => !["balanced", "attack", "defense", "special", "recovery", "chemistry", "skills"].includes(d)))) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0440\u0430\u0441\u043F\u0438\u0441\u0430\u043D\u0438\u0435 \u0442\u0440\u0435\u043D\u0438\u0440\u043E\u0432\u043E\u043A");
          message = setUserTrainingWeek(args.days) ?? (args.days ? "\u041D\u0435\u0434\u0435\u043B\u044C\u043D\u044B\u0439 \u0446\u0438\u043A\u043B \u0441\u043E\u0445\u0440\u0430\u043D\u0451\u043D." : "\u041D\u0435\u0434\u0435\u043B\u044C\u043D\u044B\u0439 \u0446\u0438\u043A\u043B \u0432\u044B\u043A\u043B\u044E\u0447\u0435\u043D.");
          break;
        case "prepare": {
          const game = nextUserGame(state, state.userTeamId);
          if (!game || game.id !== args.id || !["balance", "pressure", "control", "safe"].includes(args.plan)) throw new Error("\u0411\u043B\u0438\u0436\u0430\u0439\u0448\u0438\u0439 \u043C\u0430\u0442\u0447 \u0438\u043B\u0438 \u043F\u043B\u0430\u043D \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B");
          message = prepareUserOpponent(game.id, args.plan) ?? "\u041F\u043B\u0430\u043D \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u043A\u0438 \u043A \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0443 \u0441\u043E\u0445\u0440\u0430\u043D\u0451\u043D.";
          break;
        }
        case "checkpoint":
          message = markUserDecision() ?? "\u0420\u0435\u0448\u0435\u043D\u0438\u0435 \u043E\u0442\u043C\u0435\u0447\u0435\u043D\u043E.";
          break;
        case "trainingAuto":
          autoAssignYouthPlans();
          message = "\u041F\u043B\u0430\u043D\u044B \u043C\u043E\u043B\u043E\u0434\u044B\u0445 \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u043F\u043E\u0434\u043E\u0431\u0440\u0430\u043D\u044B \u0430\u0432\u0442\u043E\u043C\u0430\u0442\u0438\u0447\u0435\u0441\u043A\u0438.";
          break;
        case "farm":
          message = sendToVhlOrWaivers(playerId()) ?? "\u0420\u0435\u0448\u0435\u043D\u0438\u0435 \u043F\u043E \u0444\u0430\u0440\u043C-\u043A\u043B\u0443\u0431\u0443 \u043F\u0440\u0438\u043D\u044F\u0442\u043E.";
          break;
        case "recall":
          message = recallFromVhl(playerId()) ?? "\u0418\u0433\u0440\u043E\u043A \u0432\u044B\u0437\u0432\u0430\u043D \u0438\u0437 \u0444\u0430\u0440\u043C-\u043A\u043B\u0443\u0431\u0430.";
          break;
        case "ltir":
          message = placePlayerInLtir(playerId()) ?? "\u0418\u0433\u0440\u043E\u043A \u043F\u0435\u0440\u0435\u0432\u0435\u0434\u0451\u043D \u0432 \u0414\u0421\u0411\u0422.";
          break;
        case "activate":
          message = activatePlayerFromLtir(playerId()) ?? "\u0418\u0433\u0440\u043E\u043A \u0432\u044B\u0432\u0435\u0434\u0435\u043D \u0438\u0437 \u0414\u0421\u0411\u0422.";
          break;
        case "playHurt":
          message = togglePlayThroughInjury(playerId()) ?? "\u0420\u0435\u0448\u0435\u043D\u0438\u0435 \u043E\u0431 \u0438\u0433\u0440\u0435 \u0441 \u0442\u0440\u0430\u0432\u043C\u043E\u0439 \u043E\u0431\u043D\u043E\u0432\u043B\u0435\u043D\u043E.";
          break;
        case "release":
          message = releasePlayer(playerId()) ?? "\u041A\u043E\u043D\u0442\u0440\u0430\u043A\u0442 \u0440\u0430\u0441\u0442\u043E\u0440\u0433\u043D\u0443\u0442.";
          break;
        case "qualify":
          if (state.phase !== "offseason" || !state.offseason?.expiring?.includes(args.id)) throw new Error("\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u0432\u0445\u043E\u0434\u0438\u0442 \u0432 \u0441\u043F\u0438\u0441\u043E\u043A \u0438\u0441\u0442\u0435\u043A\u0430\u044E\u0449\u0438\u0445 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u043E\u0432");
          message = tenderQualifyingOffer(playerId()) ?? "\u041A\u0432\u0430\u043B\u0438\u0444\u0438\u043A\u0430\u0446\u0438\u043E\u043D\u043D\u043E\u0435 \u043F\u0440\u0435\u0434\u043B\u043E\u0436\u0435\u043D\u0438\u0435 \u043E\u0442\u043F\u0440\u0430\u0432\u043B\u0435\u043D\u043E.";
          break;
        case "letGo":
          if (state.phase !== "offseason" || !state.offseason?.expiring?.includes(args.id)) throw new Error("\u0418\u0433\u0440\u043E\u043A \u043D\u0435 \u0432\u0445\u043E\u0434\u0438\u0442 \u0432 \u0441\u043F\u0438\u0441\u043E\u043A \u0438\u0441\u0442\u0435\u043A\u0430\u044E\u0449\u0438\u0445 \u043A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u043E\u0432");
          letGo(playerId());
          message = "\u0418\u0433\u0440\u043E\u043A \u043E\u0442\u043F\u0443\u0449\u0435\u043D \u0431\u0435\u0437 \u0441\u043E\u0445\u0440\u0430\u043D\u0435\u043D\u0438\u044F \u043F\u0440\u0430\u0432.";
          break;
        case "contract": {
          if (typeof args.id !== "string" || !state.players[args.id] || state.players[args.id].teamId && !own(args.id)) throw new Error("\u0418\u0433\u0440\u043E\u043A \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0434\u043B\u044F \u043F\u0435\u0440\u0435\u0433\u043E\u0432\u043E\u0440\u043E\u0432");
          if (!Number.isFinite(args.salary) || args.salary <= 0 || args.salary > 1e9 || !Number.isInteger(args.years) || args.years < 1 || args.years > 5) throw new Error("\u041D\u0435\u043A\u043E\u0440\u0440\u0435\u043A\u0442\u043D\u044B\u0439 \u043E\u043A\u043B\u0430\u0434 \u0438\u043B\u0438 \u0441\u0440\u043E\u043A");
          const signing = args.signing ?? 0, bonuses = args.bonuses ?? [];
          if (!Number.isFinite(signing) || signing < 0 || signing > 1e9 || !Array.isArray(bonuses) || bonuses.length > 11 || bonuses.some((b) => !b || !["goals", "points", "games", "wins", "svpct", "shutouts", "playoffs", "round2", "confFinal", "final", "cup"].includes(b.kind) || !Number.isFinite(b.target) || b.target < 0 || !Number.isFinite(b.amount) || b.amount <= 0 || b.amount > 1e9)) throw new Error("\u041D\u0435\u043A\u043E\u0440\u0440\u0435\u043A\u0442\u043D\u044B\u0435 \u0431\u043E\u043D\u0443\u0441\u044B");
          const r = offerContract(args.id, args.salary, args.years, !!args.nmc, !!args.twoWay, { signingBonus: signing, bonuses }, !!args.rewrite);
          const tag = r.ok ? "\u2713 \u041F\u0420\u0418\u041D\u042F\u0422\u041E: " : r.tone === "close" ? "\u2248 \u041F\u041E\u0427\u0422\u0418: " : "\u2715 \u041E\u0422\u041A\u0410\u0417: ";
          message = tag + r.text;
          break;
        }
        case "trade": {
          const give = Array.isArray(args.give) ? args.give : [args.give], get = Array.isArray(args.get) ? args.get : [args.get], cash = args.cash ?? 0;
          if (typeof args.partner !== "string" || args.partner === state.userTeamId || !state.teams[args.partner] || give.length > 30 || get.length > 30 || new Set(give).size !== give.length || new Set(get).size !== get.length || give.some((id) => !own(id)) || get.some((id) => typeof id !== "string" || state.players[id]?.teamId !== args.partner) || !Number.isFinite(cash) || Math.abs(cash) > 2e8) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u0443\u0447\u0430\u0441\u0442\u043D\u0438\u043A\u0438 \u0438\u043B\u0438 \u0441\u0443\u043C\u043C\u0430 \u043E\u0431\u043C\u0435\u043D\u0430");
          const r = proposeTrade(args.partner, give, get, cash);
          message = r.reason;
          break;
        }
        case "draft": {
          if (state.phase !== "offseason" || !state.offseason?.draft || state.offseason.draft.completed || currentDraftTeamId(state.offseason.draft) !== state.userTeamId || !state.offseason.draft.prospects.some((p) => p.id === args.id)) throw new Error("\u042E\u043D\u0438\u043E\u0440 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0434\u043B\u044F \u0432\u044B\u0431\u043E\u0440\u0430");
          const name = pickJuniorProspect(args.id);
          message = name ? `\u0412\u044B\u0431\u0440\u0430\u043D \u0438\u0433\u0440\u043E\u043A: ${name}.` : "\u0412\u044B\u0431\u043E\u0440 \u043D\u0435 \u0441\u043E\u0441\u0442\u043E\u044F\u043B\u0441\u044F.";
          break;
        }
        case "draftAuto":
          if (state.phase !== "offseason") throw new Error("\u0414\u0440\u0430\u0444\u0442 \u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0432 \u043C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u044C\u0435");
          finishJuniorDraftAuto();
          message = "\u041E\u0441\u0442\u0430\u0432\u0448\u0438\u0435\u0441\u044F \u0432\u044B\u0431\u043E\u0440\u044B \u0432\u044B\u043F\u043E\u043B\u043D\u0435\u043D\u044B \u0430\u0432\u0442\u043E\u043C\u0430\u0442\u0438\u0447\u0435\u0441\u043A\u0438.";
          break;
        case "upgrade":
          if (!["medical", "academy", "arena", "scouting"].includes(args.key)) throw new Error("\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B\u0439 \u043E\u0442\u0434\u0435\u043B");
          message = upgradeClubFacility(args.key) ?? "\u041E\u0442\u0434\u0435\u043B \u043C\u043E\u0434\u0435\u0440\u043D\u0438\u0437\u0438\u0440\u043E\u0432\u0430\u043D.";
          break;
        default:
          throw new Error("\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u043E\u0435 \u0434\u0435\u0439\u0441\u0442\u0432\u0438\u0435 \u043A\u0430\u0440\u044C\u0435\u0440\u044B");
      }
      const result = store.get();
      return JSON.stringify({ state: result, randomState: rng, userPlayed, ...message === void 0 ? {} : { message }, ...match === void 0 ? {} : { match } });
    } finally {
      store.set(null);
      clearTradeCache();
      Math.random = random;
      Date.now = time;
    }
  }
  function quotes(input, rawIds) {
    const state = JSON.parse(input), ids = JSON.parse(rawIds);
    if (!state || typeof state !== "object" || !state.teams || !state.players || !Array.isArray(ids) || ids.length > 400) throw new Error("Invalid quotes request");
    const team = state.userTeamId, out = {};
    for (const id of ids) {
      const p = typeof id === "string" ? state.players[id] : null;
      if (!p) continue;
      out[id] = { ask: askingSalary(state, p, 1, team), interest: playerInterest(state, p, team).score, left: talksLeft(state, p) };
    }
    return JSON.stringify(out);
  }
  function desk(input, rawArgs) {
    const state = JSON.parse(input), args = JSON.parse(rawArgs || "{}");
    if (!state || typeof state !== "object" || !state.teams || !state.players || !state.teams[state.userTeamId]) throw new Error("Invalid desk request");
    const t = state.teams[state.userTeamId], P = state.players, name = (id) => id && P[id]?.name || id || "\u2014";
    const game = nextUserGame(state, t.id);
    const opponentId = game ? game.home === t.id ? game.away : game.home : null;
    const brief = opponentId ? opponentBrief(state, opponentId) : null;
    const tactics = getTeamTactics(t);
    const index = Number.isInteger(args.index) && args.index >= 0 && args.index < 12 ? args.index : 0;
    const review = decisionReview(state, index);
    const history = [...t.decisionLog ?? []].reverse().filter((d) => d.season === state.league.season).map((d) => ({ day: d.day, label: d.label }));
    const units = [...(t.lineup?.F ?? []).map((ids) => ({ ids, kind: "F" })), ...(t.lineup?.D ?? []).map((ids) => ({ ids, kind: "D" }))].map(({ ids, kind }) => {
      const c = kind === "F" ? calcForwardChemistry(ids, P, t.chemGP, t.chemPractice) : calcDefenseChemistry(ids, P, t.chemGP, t.chemPractice);
      return { kind, names: ids.map(name), roles: c.roles.map((r) => r.label), score: c.score, games: c.gamesTogether, summary: c.summary };
    });
    return JSON.stringify({
      phase: state.phase,
      game: game ? { id: game.id, played: !!game.played, opponent: opponentId, short: state.teams[opponentId]?.short ?? opponentId } : null,
      brief: brief ? { ...brief, threats: brief.threats.map(([id, xg]) => ({ name: name(id), xg })) } : null,
      plans: Object.entries(COACH_PLANS).map(([id, p]) => ({ id, label: p.label, benefit: p.benefit, risk: p.risk, selected: tactics.forecheck === p.forecheck && tactics.style === p.style })),
      readiness: trainingReadiness(t.management?.load),
      load: t.management?.load ?? 0,
      focus: Object.entries(TEAM_FOCUS).map(([id, f]) => ({ id, label: f.label, description: f.description, recovery: f.recovery })),
      weeks: TRAINING_WEEKS,
      weekly: t.weeklyTraining ?? null,
      report: t.trainingReport ?? null,
      units,
      history,
      review: review ? {
        label: review.decision.label,
        day: review.decision.day,
        snapshot: `${FORECHECK_INFO[review.decision.tactics.forecheck]?.short ?? review.decision.tactics.forecheck} \xB7 ${ATTACK_STYLE_INFO[review.decision.tactics.style]?.short ?? review.decision.tactics.style} \xB7 \u043F\u043E\u0434\u0433\u043E\u0442\u043E\u0432\u043A\u0430 \xAB${TEAM_FOCUS[review.decision.focus]?.label ?? review.decision.focus}\xBB`,
        week: review.decision.trainingWeek ? review.decision.trainingWeek.map((f) => TEAM_FOCUS[f]?.label ?? f) : null,
        before: review.before,
        after: review.after,
        ready: review.ready,
        delta: review.delta,
        caution: review.caution,
        units: review.units.map((u) => ({ names: u.ids.map(name), before: u.before, after: u.after }))
      } : null
    });
  }
  return __toCommonJS(career_kernel_exports);
})();
