"use strict";
var HockeyTradePreview = (() => {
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

  // godot/runtime/trade-preview.ts
  var trade_preview_exports = {};
  __export(trade_preview_exports, {
    details: () => details,
    preview: () => preview
  });

  // src/game/ratings.ts
  var clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
  var isDefense = (p) => p.position === "D";
  var isGoalie = (p) => p.position === "G";
  var isSkater = (p) => p.position !== "G";
  function fairSalary(ovr) {
    return Math.max(1, Math.round(Math.pow(Math.max(1, ovr - 62), 1.9) * 0.15)) * 1e6;
  }
  function payroll(team, P) {
    return team.reduce((s, id) => s + (P[id]?.contract.salary ?? 0), 0);
  }

  // src/brand.ts
  var GAME_NAME_RU = "\u0425\u043E\u043A\u043A\u0435\u0439\u043D\u044B\u0439 \u0421\u0438\u043C\u0443\u043B\u044F\u0442\u043E\u0440 \u041C\u0435\u043D\u0435\u0434\u0436\u0435\u0440\u0430";
  var GAME_NAME_EN = "Hockey Simulator Manager";
  var GAME_NAME = `${GAME_NAME_RU} \u2013 ${GAME_NAME_EN}`;
  var DEFAULT_LEAGUE_NAME = "\u0425\u041B";
  var currentLeague = null;
  var currentFarm = null;
  function setCurrentLeague(name, farm) {
    currentLeague = typeof name === "string" && name.trim() || null;
    currentFarm = typeof farm === "string" && farm.trim() || null;
  }
  function LG() {
    return currentLeague || DEFAULT_LEAGUE_NAME;
  }

  // src/game/chemistry.ts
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
  function activeKhlCount(ids, P) {
    let n = 0;
    for (const id of ids) {
      const p = P[id];
      if (p && !p.inVhl && !p.inLtir) n++;
    }
    return n;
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

  // src/game/scouting.ts
  var scoutLevel = (state) => clamp(Math.round(state.teams[state.userTeamId]?.facilities?.scouting ?? 1), 1, 5);
  var maxOvrError = (level) => [8, 7, 6, 5, 4][clamp(Math.round(level), 1, 5) - 1];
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
  function noise(id, salt) {
    let h = 2166136261;
    const s = id + "|" + salt;
    for (let i = 0; i < s.length; i++) {
      h ^= s.charCodeAt(i);
      h = Math.imul(h, 16777619);
    }
    return (h >>> 0) % 20001 / 1e4 - 1;
  }
  function scoutedOvr(state, p) {
    const k = knowledgeOf(state, p);
    if (k >= 96) return { value: p.overall, err: 0, exact: true, knowledge: k };
    const err = Math.max(1, Math.round(maxOvrError(scoutLevel(state)) * (1 - k / 100)));
    const bias = Math.round(noise(p.id, state.league.season) * err * 0.75);
    return { value: clamp(p.overall + bias, 40, 99), err, exact: false, knowledge: k };
  }
  function scoutedPotential(state, p) {
    const k = knowledgeOf(state, p);
    if (k >= 96) return { value: p.potential, err: 0, exact: true, knowledge: k };
    const youth = p.age <= 21 ? 1.6 : p.age <= 24 ? 1.3 : 1;
    const err = Math.max(1, Math.round(maxOvrError(scoutLevel(state)) * youth * (1 - k / 100)));
    const bias = Math.round(noise(p.id, state.league.season + "pot") * err * 0.8);
    return { value: clamp(p.potential + bias, 40, 99), err, exact: false, knowledge: k };
  }
  function asScouted(state, p) {
    const v = scoutedOvr(state, p);
    return v.exact ? p : { ...p, overall: v.value, potential: scoutedPotential(state, p).value };
  }

  // src/game/derbies.ts
  function norm(s) {
    return s.toLowerCase().replace(/ё/g, "\u0435");
  }
  function isClub(t, keys) {
    const id = norm(t.id);
    const nm = norm(t.name);
    const ct = norm(t.city);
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
      match: (a, b) => a.id !== b.id && norm(a.city) === "\u043C\u043E\u0441\u043A\u0432\u0430" && norm(b.city) === "\u043C\u043E\u0441\u043A\u0432\u0430"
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

  // src/game/cap.ts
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

  // src/game/dynasty.ts
  var INT_NAMES = Object.entries(INTL);

  // src/game/ai.ts
  var byOvr = (a, b) => b.overall - a.overall || a.age - b.age;
  var groupOf = (p) => isGoalie(p) ? "G" : isDefense(p) ? "D" : "F";
  var GROUPS = ["F", "D", "G"];
  var GROUP_MANY = { F: "\u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u0445", D: "\u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A\u043E\u0432", G: "\u0432\u0440\u0430\u0442\u0430\u0440\u0435\u0439" };
  var MIN_ROSTER = { F: 12, D: 6, G: 2 };
  var USER_MIN = { F: 8, D: 4, G: 2 };
  var DRESSED = { F: 12, D: 6, G: 1 };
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
  function getTradeWindowsSchedule(state) {
    const reg = regularDays(state);
    const deadline = tradeDeadline(state);
    const freeze = novemberTradeFreeze(state);
    const d = state.day;
    const isOff = state.phase === "offseason";
    const statusOf = (s, e) => {
      if (isOff) return "past";
      if (d > e) return "past";
      if (d < s) return "upcoming";
      return "active";
    };
    const out = [];
    if (freeze && freeze[1] > freeze[0]) {
      out.push({
        id: "autumn",
        title: "\u041E\u0441\u0435\u043D\u043D\u0435\u0435 \u043E\u043A\u043D\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u0432",
        open: true,
        startDay: 0,
        endDay: freeze[0] - 1,
        status: statusOf(0, freeze[0] - 1),
        note: "\u0421\u0442\u0430\u0440\u0442 \u0440\u0435\u0433\u0443\u043B\u044F\u0440\u043D\u043E\u0433\u043E \u0447\u0435\u043C\u043F\u0438\u043E\u043D\u0430\u0442\u0430 \u2014 \u043E\u0442\u043A\u0440\u044B\u0442\u044B \u043E\u0431\u043C\u0435\u043D\u044B \u043C\u0435\u0436\u0434\u0443 \u0432\u0441\u0435\u043C\u0438 \u043A\u043B\u0443\u0431\u0430\u043C\u0438."
      });
      out.push({
        id: "freeze",
        title: tradeFreezeTitle(state),
        open: false,
        startDay: freeze[0],
        endDay: freeze[1] - 1,
        status: statusOf(freeze[0], freeze[1] - 1),
        note: seasonEvents(state)?.find((e) => e.type === "freeze")?.note ?? "\u0412\u0440\u0435\u043C\u0435\u043D\u043D\u044B\u0439 \u043C\u043E\u0440\u0430\u0442\u043E\u0440\u0438\u0439 \u043D\u0430 \u043E\u0431\u043C\u0435\u043D\u044B \u043D\u0430 \u0432\u0440\u0435\u043C\u044F \u043C\u0435\u0436\u0434\u0443\u043D\u0430\u0440\u043E\u0434\u043D\u043E\u0433\u043E \u043E\u043A\u043D\u0430 \u0441\u0431\u043E\u0440\u043D\u044B\u0445."
      });
      out.push({
        id: "winter",
        title: "\u0417\u0438\u043C\u043D\u0435\u0435 \u043E\u043A\u043D\u043E (\xAB\u041F\u0440\u0435\u0434\u0434\u0435\u0434\u043B\u0430\u0439\u043D\u043E\u0432\u043E\u0435\xBB)",
        open: true,
        startDay: freeze[1],
        endDay: Math.max(freeze[1], deadline - 1),
        status: statusOf(freeze[1], Math.max(freeze[1], deadline - 1)),
        note: "\u0413\u043E\u0440\u044F\u0447\u0438\u0439 \u0440\u044B\u043D\u043E\u043A \u043F\u0435\u0440\u0435\u0434 \u0434\u0435\u0434\u043B\u0430\u0439\u043D\u043E\u043C: \u043F\u0440\u0435\u0442\u0435\u043D\u0434\u0435\u043D\u0442\u044B \u0430\u043A\u0442\u0438\u0432\u043D\u043E \u0438\u0449\u0443\u0442 \u0443\u0441\u0438\u043B\u0435\u043D\u0438\u0435."
      });
    } else {
      out.push({
        id: "autumn",
        title: "\u0420\u0435\u0433\u0443\u043B\u044F\u0440\u043D\u043E\u0435 \u043E\u043A\u043D\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u0432",
        open: true,
        startDay: 0,
        endDay: Math.max(0, deadline - 1),
        status: statusOf(0, Math.max(0, deadline - 1)),
        note: `\u041E\u0431\u043C\u0435\u043D\u044B \u0440\u0430\u0437\u0440\u0435\u0448\u0435\u043D\u044B \u0434\u043E \u043D\u0430\u0441\u0442\u0443\u043F\u043B\u0435\u043D\u0438\u044F \u0434\u0435\u0434\u043B\u0430\u0439\u043D\u0430 ${LG()}.`
      });
    }
    out.push({
      id: "closed",
      title: "\u0417\u0430\u043F\u0440\u0435\u0442 \u043F\u043E\u0441\u043B\u0435 \u0434\u0435\u0434\u043B\u0430\u0439\u043D\u0430 \u0438 \u043F\u043B\u0435\u0439-\u043E\u0444\u0444",
      open: false,
      startDay: deadline,
      endDay: Math.max(deadline, Math.max(reg, state.schedule.length) - 1),
      status: isOff ? "past" : d >= deadline || state.phase === "playoffs" ? "active" : "upcoming",
      note: "\u041E\u0431\u043C\u0435\u043D\u044B \u0437\u0430\u043A\u0440\u044B\u0442\u044B \u0434\u043E \u043A\u043E\u043D\u0446\u0430 \u041A\u0443\u0431\u043A\u0430 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430; \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u043E \u0442\u043E\u043B\u044C\u043A\u043E \u043F\u043E\u0434\u043F\u0438\u0441\u0430\u043D\u0438\u0435 \u0441\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0445 \u0430\u0433\u0435\u043D\u0442\u043E\u0432."
    });
    out.push({
      id: "offseason",
      title: "\u041C\u0435\u0436\u0441\u0435\u0437\u043E\u043D\u043D\u043E\u0435 \u043E\u043A\u043D\u043E \u043E\u0431\u043C\u0435\u043D\u043E\u0432",
      open: true,
      startDay: Math.max(reg, state.schedule.length),
      endDay: Math.max(reg, state.schedule.length),
      status: isOff ? "active" : "upcoming",
      note: "\u041F\u043E\u0441\u043B\u0435 \u0444\u0438\u043D\u0430\u043B\u0430 \u041A\u0443\u0431\u043A\u0430 \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430 \u0432\u0441\u0435 \u043E\u0433\u0440\u0430\u043D\u0438\u0447\u0435\u043D\u0438\u044F \u043D\u0430 \u043F\u0435\u0440\u0435\u0445\u043E\u0434\u044B \u0441\u043D\u0438\u043C\u0430\u044E\u0442\u0441\u044F."
    });
    return out;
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
    const list = state.teams[teamId].players.map((id) => state.players[id]).filter((p) => p && groupOf(p) === g).map((p) => p.overall).sort((a, b) => b - a).slice(0, DRESSED[g]);
    while (list.length < DRESSED[g]) list.push(55);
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
      counts[g] = t.players.filter((id) => groupOf(P[id]) === g).length;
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
    v *= 1 + 0.12 * clamp(ctx.need[groupOf(p)] / 4, -1, 1);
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
      const n = after.filter((id) => groupOf(P[id]) === g).length;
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
    const unwanted = give.map((id) => groupOf(P[id])).find((g) => ctx.need[g] < -1.5);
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

  // src/game/storage.ts
  function storageError() {
    throw Error("storageError unavailable in Godot");
  }
  function writeSave() {
    throw Error("writeSave unavailable in Godot");
  }

  // src/game/state.ts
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
  function compareTeams(a, b) {
    const ra = a.record;
    const rb = b.record;
    return rb.points - ra.points || rb.w - ra.w || rb.w + rb.otw - (ra.w + ra.otw) || rb.gf - rb.ga - (ra.gf - ra.ga) || rb.gf - ra.gf;
  }
  function rankConference(state, conf) {
    return state.teamOrder.map((id) => state.teams[id]).filter((t) => t.conference === conf).sort(compareTeams);
  }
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
  var setTimeout = (_fn, _ms) => 0;
  var clearTimeout = (_id) => {
  };

  // godot/runtime/trade-preview.ts
  function input(stateText, raw) {
    const state = JSON.parse(stateText), a = JSON.parse(raw), give = a.give, get = a.get;
    if (!state?.teams?.[state.userTeamId] || !state.players || typeof a.partner !== "string" || a.partner === state.userTeamId || !state.teams[a.partner] || !Array.isArray(give) || !Array.isArray(get) || give.length > 3 || get.length > 3 || new Set(give).size !== give.length || new Set(get).size !== get.length || give.some((id) => typeof id !== "string" || state.players[id]?.teamId !== state.userTeamId) || get.some((id) => typeof id !== "string" || state.players[id]?.teamId !== a.partner) || !Number.isFinite(a.cash) || Math.abs(a.cash) > 2e8) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u0443\u0447\u0430\u0441\u0442\u043D\u0438\u043A\u0438 \u0438\u043B\u0438 \u0441\u0443\u043C\u043C\u0430 \u043E\u0431\u043C\u0435\u043D\u0430");
    setCurrentLeague(state.league?.name, state.league?.farm);
    return { state, a, give, get };
  }
  function read(f) {
    clearTradeCache();
    const old = Math.random;
    Math.random = () => {
      throw new Error("\u041E\u0446\u0435\u043D\u043A\u0430 \u043E\u0431\u043C\u0435\u043D\u0430 \u043D\u0435 \u0434\u043E\u043B\u0436\u043D\u0430 \u0440\u0430\u0441\u0445\u043E\u0434\u043E\u0432\u0430\u0442\u044C \u0441\u043B\u0443\u0447\u0430\u0439\u043D\u043E\u0441\u0442\u044C");
    };
    try {
      return f();
    } finally {
      Math.random = old;
      clearTradeCache();
    }
  }
  function preview(inputText, raw) {
    const { state, a, give, get } = input(inputText, raw);
    return JSON.stringify(read(() => tradeVerdict(state, a.partner, give, get, a.cash)));
  }
  function details(inputText, raw) {
    const { state, a, give, get } = input(inputText, raw);
    return JSON.stringify(read(() => {
      const user = state.teams[state.userTeamId], partner = state.teams[a.partner], P = state.players, after = user.players.filter((id) => !give.includes(id)).concat(get);
      const dead = state.phase === "offseason" ? 0 : user.deadCap ?? 0, beforePayroll = payroll(user.players, P) + dead, afterPayroll = payroll(after, P) + dead, cap = teamSalaryCap(state, user.id), hard = signingHardCap(state, user.id), clubCap = clubPayrollBudget(state, user.id);
      const salaryDump = beforePayroll > hard && afterPayroll <= beforePayroll - 5e6, capBlocked = afterPayroll > hard && !salaryDump;
      const foreignLimit = teamForeignLimit(user, state.league.foreignLimit), beforeForeign = countRosterLegionnaires(user.players, P), afterForeign = countRosterLegionnaires(after, P);
      const foreignBlocked = foreignLimit !== null && afterForeign > foreignLimit && (afterForeign > beforeForeign || get.some((id) => isLegionnaire(P[id])));
      const giveValue = give.reduce((n, id) => n + tradeValue(P[id]), 0) + Math.max(0, a.cash) / CASH_PER_VALUE;
      const getValue = get.reduce((n, id) => n + tradeValue(asScouted(state, P[id])), 0) + Math.max(0, -a.cash) / CASH_PER_VALUE;
      return { window: tradeWindow(state), windows: getTradeWindowsSchedule(state), beforePayroll, afterPayroll, cap, ...clubCap !== null ? { clubDebt: Math.max(0, afterPayroll - clubCap) } : {}, salaryDump, capBlocked, foreignLimit, beforeForeign, afterForeign, foreignBlocked, giveValue, getValue, userBudget: user.budget, partnerBudget: partner.budget };
    }));
  }
  return __toCommonJS(trade_preview_exports);
})();
