"use strict";
var HockeyInboxKernel = (() => {
  var __defProp = Object.defineProperty;
  var __getOwnPropDesc = Object.getOwnPropertyDescriptor;
  var __getOwnPropNames = Object.getOwnPropertyNames;
  var __hasOwnProp = Object.prototype.hasOwnProperty;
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

  // godot/runtime/inbox-kernel.ts
  var inbox_kernel_exports = {};
  __export(inbox_kernel_exports, {
    dismiss: () => dismiss,
    list: () => list
  });

  // src/game/ratings.ts
  var clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
  var isGoalie = (p) => p.position === "G";
  function payroll(team, P) {
    return team.reduce((s, id) => s + (P[id]?.contract.salary ?? 0), 0);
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
  var MAX_VHL_RELIEF_PER_PLAYER = 35e6;
  var VHL_RELIEF_SHARE = 0.6;
  var WAIVER_EXEMPT_MAX_AGE = 22;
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

  // src/game/schedule.ts
  function seasonStartYear(season = "2025/26") {
    return Number(season.match(/^\d{4}/)?.[0]) || 2025;
  }
  var DAY_MS = 864e5;
  function shiftedDay(iso, years, season) {
    const [y, m, d] = iso.split("-").map(Number);
    const t = Date.UTC(y + years, m - 1, Math.min(d, new Date(Date.UTC(y + years, m, 0)).getUTCDate()));
    return Math.round((t - Date.UTC(seasonStartYear(season), 8, 1)) / DAY_MS);
  }
  var eventsCache = /* @__PURE__ */ new WeakMap();
  function seasonEvents(state) {
    const list2 = state.calendarEvents;
    if (!list2) return null;
    const season = state.league.season;
    const key = `${season}|${state.calendarEventsSeason ?? ""}`;
    const hit = eventsCache.get(list2);
    if (hit && hit.key === key) return hit.out;
    const years = seasonStartYear(season) - seasonStartYear(state.calendarEventsSeason ?? season);
    const out = list2.map((e, index) => ({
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
    eventsCache.set(list2, { key, out });
    return out;
  }

  // src/game/medical.ts
  var PLAY_THROUGH_MAX_DAYS = 6;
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
  function isUnavailable(p, phase) {
    if (!p) return true;
    if (p.inLtir) return true;
    if (!p.injury) return false;
    if (phase === "playoffs" && p.playingThroughInjury && p.injury.days <= PLAY_THROUGH_MAX_DAYS) return false;
    return true;
  }
  function isLtirCapExempt(p) {
    return !!(p && p.inLtir);
  }

  // src/game/cap.ts
  var CAP_GRACE_DAYS = 7;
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
  function clubPayrollBudget(state, teamId) {
    const clubCap = state.teams[teamId]?.salaryCap;
    return typeof clubCap === "number" && Number.isFinite(clubCap) && clubCap > 0 ? clubCap : null;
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
  function goalieFreshness(p) {
    if (!p) return 100;
    return clamp(Math.round(100 - (p.fatigue ?? 0)), 0, 100);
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

  // src/game/dynasty.ts
  var INT_NAMES = Object.entries(INTL);

  // src/game/ai.ts
  function restTiredStarter(L, P) {
    if (!L.starterG || !L.backupG) return false;
    const s = P[L.starterG], b = P[L.backupG];
    if (!s || !b || b.injury) return false;
    const sf = goalieFreshness(s), bf = goalieFreshness(b);
    return sf < 60 && bf >= sf + 15 && b.overall >= s.overall - 12;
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

  // src/game/preseason.ts
  var preseasonOpen = (state) => !!state.preseason && !state.preseason.done && state.phase === "season" && state.day === 0;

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

  // src/game/dressingRoom.ts
  var lastName = (p) => (p?.name ?? "\u0438\u0433\u0440\u043E\u043A").split(" ").slice(-1)[0];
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
  function promiseProgress(state, pr) {
    const left = Math.max(0, pr.due - state.day);
    if (pr.target > 0) {
      const need = Math.ceil(pr.target * RULES[pr.kind].ratio - 1e-9);
      const missed = pr.played - pr.hits, allowed = pr.target - need;
      return { text: `${pr.hits} \u0438\u0437 ${need} \u043D\u0443\u0436\u043D\u044B\u0445 \xB7 \u043C\u0430\u0442\u0447\u0435\u0439 ${pr.played}/${pr.target} \xB7 \u0434\u043E ${left} \u0434\u043D.`, risk: missed > allowed - 1 && pr.played < pr.target };
    }
    return { text: `\u043E\u0441\u0442\u0430\u043B\u043E\u0441\u044C ${left} \u0434\u043D.`, risk: left <= 5 };
  }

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
      const fresh = goalieFreshness(g);
      if (gameToday && g && fresh < 62) {
        const b = L.backupG ? P[L.backupG] : null;
        const auto = U.tactics?.autoGoalie !== false && restTiredStarter(L, P);
        if (!auto) out.push({ id: `goalie-${state.day}`, severity: "warn", kind: "goalie", title: "\u0412\u0440\u0430\u0442\u0430\u0440\u044C \u0443\u0441\u0442\u0430\u043B", text: `${g.name}: \u0441\u0432\u0435\u0436\u0435\u0441\u0442\u044C ${fresh}%${b ? `. ${b.name} \u0441\u0432\u0435\u0436 \u043D\u0430 ${goalieFreshness(b)}% \u2014 \u043C\u043E\u0436\u0435\u0442, \u0434\u0430\u0442\u044C \u0435\u043C\u0443 \u043C\u0430\u0442\u0447?` : ""}`, view: "lines", playerId: g.id });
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
      const free = scoutSlots(state) - sc.assignments.length;
      if (free > 0) out.push({ id: `scout-${free}-${state.day >> 4}`, severity: "info", kind: "scout", title: `\u0421\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0435 \u0441\u043A\u0430\u0443\u0442\u044B: ${free}`, text: "\u041E\u0442\u043F\u0440\u0430\u0432\u044C\u0442\u0435 \u0441\u043A\u0430\u0443\u0442\u043E\u0432 \u0438\u0437\u0443\u0447\u0430\u0442\u044C \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0438\u043B\u0438 \u043A\u043B\u0443\u0431\u044B \u2014 \u0440\u0435\u0439\u0442\u0438\u043D\u0433\u0438 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u043E\u0432 \u0441\u0442\u0430\u043D\u0443\u0442 \u0442\u043E\u0447\u043D\u044B\u043C\u0438.", view: "trades" });
    }
    const dismissed = state.inboxDismissed ?? {};
    return out.filter((t) => includeDismissed || dismissed[t.id] === void 0).sort((a, b) => SEV_ORDER[a.severity] - SEV_ORDER[b.severity]);
  }
  function dismissInboxTask(state, id) {
    state.inboxDismissed ?? (state.inboxDismissed = {});
    state.inboxDismissed[id] = state.day;
    for (const k in state.inboxDismissed) if (state.inboxDismissed[k] < state.day - 60) delete state.inboxDismissed[k];
  }

  // godot/runtime/inbox-kernel.ts
  function parse(input) {
    const state = JSON.parse(input);
    if (!state || !state.teams || !state.players || !Array.isArray(state.schedule) || typeof state.userTeamId !== "string" || !state.teams[state.userTeamId]) throw new Error("\u041D\u0435\u043A\u043E\u0440\u0440\u0435\u043A\u0442\u043D\u043E\u0435 \u0441\u043E\u0441\u0442\u043E\u044F\u043D\u0438\u0435 \u043A\u0430\u0440\u044C\u0435\u0440\u044B");
    setCurrentLeague(state.league?.name, state.league?.farm);
    return state;
  }
  function list(input) {
    return JSON.stringify(buildInbox(parse(input)));
  }
  function dismiss(input, id) {
    if (typeof id !== "string" || !id || id.length > 512) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u0430\u044F \u0437\u0430\u0434\u0430\u0447\u0430");
    const task = buildInbox(parse(input)).find((t) => t.id === id);
    if (!task || ["press", "event", "preseason"].includes(task.kind)) throw new Error("\u0417\u0430\u0434\u0430\u0447\u0430 \u0431\u043E\u043B\u044C\u0448\u0435 \u043D\u0435 \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u0430 \u0434\u043B\u044F \u0441\u043A\u0440\u044B\u0442\u0438\u044F");
    const state = parse(input);
    dismissInboxTask(state, id);
    return JSON.stringify(state);
  }
  return __toCommonJS(inbox_kernel_exports);
})();
