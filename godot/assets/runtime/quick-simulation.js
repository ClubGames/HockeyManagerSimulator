"use strict";
var HockeyQuickSimulation = (() => {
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

  // godot/runtime/quick-simulation.ts
  var quick_simulation_exports = {};
  __export(quick_simulation_exports, {
    simulate: () => simulate
  });

  // src/game/ratings.ts
  var clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
  var mean = (xs) => xs.length ? xs.reduce((a, b) => a + b, 0) / xs.length : 0;
  var isForward = (p) => p.position === "C" || p.position === "LW" || p.position === "RW";
  var isDefense = (p) => p.position === "D";
  var isGoalie = (p) => p.position === "G";
  var isSkater = (p) => p.position !== "G";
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
  function isLegionnaire(p) {
    if (!p) return false;
    const c = String(p.country ?? "").trim().toLowerCase();
    return !EAEU_COUNTRIES.has(c);
  }

  // src/brand.ts
  var GAME_NAME_RU = "\u0425\u043E\u043A\u043A\u0435\u0439\u043D\u044B\u0439 \u0421\u0438\u043C\u0443\u043B\u044F\u0442\u043E\u0440 \u041C\u0435\u043D\u0435\u0434\u0436\u0435\u0440\u0430";
  var GAME_NAME_EN = "Hockey Simulator Manager";
  var GAME_NAME = `${GAME_NAME_RU} \u2013 ${GAME_NAME_EN}`;
  var DEFAULT_LEAGUE_NAME = "\u0425\u041B";
  var currentLeague = null;
  function LG() {
    return currentLeague || DEFAULT_LEAGUE_NAME;
  }

  // src/game/medical.ts
  var PLAY_THROUGH_MAX_DAYS = 6;
  function isUnavailable(p, phase) {
    if (!p) return true;
    if (p.inLtir) return true;
    if (!p.injury) return false;
    if (phase === "playoffs" && p.playingThroughInjury && p.injury.days <= PLAY_THROUGH_MAX_DAYS) return false;
    return true;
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
  function goalieFreshness(p) {
    if (!p) return 100;
    return clamp(Math.round(100 - (p.fatigue ?? 0)), 0, 100);
  }
  function effectiveGoalieOvr(p, roadStreak = 0) {
    if (!p) return 55;
    const fresh = goalieFreshness(p);
    let pen = 0;
    if (fresh < 45) pen = 6 + Math.round((45 - fresh) * 0.15);
    else if (fresh < 65) pen = Math.round((65 - fresh) * 0.18);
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
  var INT_NAMES = Object.entries(INTL);

  // src/game/ai.ts
  var byOvr = (a, b) => b.overall - a.overall || a.age - b.age;
  function buildSpecialUnits(L, P) {
    const dressed = [...L.F.flat(), ...L.D.flat()].filter((x) => !!x && !!P[x] && !isGoalie(P[x]));
    const dressedF = dressed.filter((id) => !isDefense(P[id]));
    const dressedD = dressed.filter((id) => isDefense(P[id]));
    const fAtt = [...dressedF].sort((a, b) => attackRating(P[b]) - attackRating(P[a]));
    const dAtt = [...dressedD].sort((a, b) => attackRating(P[b]) - attackRating(P[a]));
    const fDef = [...dressedF].sort((a, b) => defenseRating(P[b]) - defenseRating(P[a]));
    const dDef = [...dressedD].sort((a, b) => defenseRating(P[b]) - defenseRating(P[a]));
    const pad = (ids, n) => [...ids, ...Array(Math.max(0, n - ids.length)).fill(null)].slice(0, n);
    return {
      pp1: pad([...fAtt.slice(0, 3), ...dAtt.slice(0, 2)], 5),
      pp2: pad([...fAtt.slice(3, 6), ...dAtt.slice(2, 4)], 5),
      pk1: pad([...fDef.slice(0, 2), ...dDef.slice(0, 2)], 4),
      pk2: pad([...fDef.slice(2, 4), ...dDef.slice(2, 4)], 4)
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
    const cand = [["sniper", shoot - mean2 - 3], ["dangler", hands - mean2 - 0.5], ["speed", skate - mean2 - 0.5], ["power", check + size - mean2 + 3.5]];
    const best = cand.reduce((b, c) => c[1] > b[1] ? c : b);
    return best[1] > 2 ? best[0] : "twoWay";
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
  function soShooter(order, round) {
    return order.length ? order[(round - 1) % order.length] : null;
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
    let q = rnd(), opt = inf.kinds[0];
    for (const o of inf.kinds) {
      q -= o[2];
      if (q <= 0) {
        opt = o;
        break;
      }
    }
    return { kind: opt[0], reason: inf.reason, ...opt[1] ? { plus: opt[1] } : {}, breakaway: !!inf.breakaway };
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
      const cand = [];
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
        if (l.goals + l.assists + l.saves > 0) cand.push({ id, v, ti });
      }
      cand.sort((a, b) => b.v - a.v);
      if (cand.length > 1 && cand[0].ti !== winner) {
        const i = cand.findIndex((c) => c.ti === winner);
        if (i > 0) {
          const [c] = cand.splice(i, 1);
          cand.unshift(c);
        }
      }
      return cand.slice(0, 3).map((c) => c.id);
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

  // src/game/uniforms.ts
  var UNIFORM_FIELDS = ["jersey", "trim", "trim2", "pants", "socks", "sockTrim", "helmet", "glove", "numberFill", "numberStroke", "pads"];
  function parseUniforms(raw, warn = () => {
  }) {
    if (!raw || typeof raw !== "object" || Array.isArray(raw)) return void 0;
    const r = raw;
    const parse = (v, id, name) => {
      if (!v || typeof v !== "object" || Array.isArray(v)) return void 0;
      const o = v, colors = {};
      for (const key of UNIFORM_FIELDS) if (o[key] !== void 0) {
        if (typeof o[key] === "string" && /^#[\da-f]{6}$/i.test(o[key])) colors[key] = o[key];
        else warn(`\u0424\u043E\u0440\u043C\u0430 \xAB${name}\xBB: ${key} \u0434\u043E\u043B\u0436\u0435\u043D \u0431\u044B\u0442\u044C \u0446\u0432\u0435\u0442\u043E\u043C #RRGGBB`);
      }
      return { id, name: typeof o.name === "string" && o.name.trim() ? o.name.trim().slice(0, 80) : name, ...colors };
    };
    const ids = /* @__PURE__ */ new Set(["home", "away"]);
    const alternates = [];
    if (Array.isArray(r.alternates)) for (const v of r.alternates.slice(0, 20)) {
      const id = v && typeof v.id === "string" ? v.id.trim() : "";
      if (!/^[\w-]{1,64}$/.test(id) || ids.has(id)) {
        warn("\u0410\u043B\u044C\u0442\u0435\u0440\u043D\u0430\u0442\u0438\u0432\u043D\u0430\u044F \u0444\u043E\u0440\u043C\u0430: \u043D\u0443\u0436\u0435\u043D \u0443\u043D\u0438\u043A\u0430\u043B\u044C\u043D\u044B\u0439 id (\u043D\u0435 home/away)");
        continue;
      }
      ids.add(id);
      const kit = parse(v, id, `\u0410\u043B\u044C\u0442\u0435\u0440\u043D\u0430\u0442\u0438\u0432\u043D\u0430\u044F ${alternates.length + 1}`);
      if (kit) alternates.push(kit);
    }
    return { home: parse(r.home, "home", "\u0414\u043E\u043C\u0430\u0448\u043D\u044F\u044F"), away: parse(r.away, "away", "\u0413\u043E\u0441\u0442\u0435\u0432\u0430\u044F"), alternates };
  }

  // src/net/teamPack.ts
  function matchPlayer(p) {
    return {
      id: p.id,
      name: p.name,
      position: p.position,
      age: p.age,
      height: p.height,
      weight: p.weight,
      number: p.number,
      country: p.country,
      hand: p.hand,
      overall: p.overall,
      potential: p.potential,
      skills: { ...p.skills },
      contract: { salary: 0, years: 1 },
      injury: null,
      morale: 70,
      teamId: p.teamId,
      stats: emptyStats(),
      history: []
    };
  }
  function matchTeam(pack2, side) {
    const pre = `${side}~`;
    const id = (x) => x ? pre + x : null;
    const players = {};
    for (const p of pack2.players) players[pre + p.id] = { ...matchPlayer(p), id: pre + p.id, teamId: pre + pack2.team.id };
    const L = pack2.lineup;
    const lineup = {
      F: L.F.map((l) => l.map(id)),
      D: L.D.map((l) => l.map(id)),
      pp1: (L.pp1 ?? []).map(id),
      pp2: (L.pp2 ?? []).map(id),
      pk1: (L.pk1 ?? []).map(id),
      pk2: (L.pk2 ?? []).map(id),
      starterG: id(L.starterG),
      backupG: id(L.backupG),
      u20F: id(L.u20F),
      u20D: id(L.u20D)
    };
    const team = {
      ...pack2.team,
      uniforms: parseUniforms(pack2.team.uniforms),
      id: pre + pack2.team.id,
      conference: "\u0417\u0430\u043F\u0430\u0434",
      division: "",
      budget: 0,
      players: Object.keys(players),
      lineup,
      record: emptyRecord(),
      seed: null
    };
    return { team, players, lineup };
  }

  // godot/runtime/quick-simulation.ts
  function pack(roster, id) {
    const t = roster.teams.find((x) => x.id === id);
    if (!t) throw new Error("\u041A\u043B\u0443\u0431 \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D \u0432\u043E \u0432\u0441\u0442\u0440\u043E\u0435\u043D\u043D\u043E\u0439 \u043B\u0438\u0433\u0435");
    const ids = t.players.filter((id2) => roster.players[id2]), P = {};
    for (const id2 of ids) {
      const p = roster.players[id2];
      P[id2] = {
        id: p.id,
        name: p.name,
        position: p.position,
        age: p.age,
        height: p.height,
        weight: p.weight,
        number: p.number,
        country: p.country,
        hand: p.hand,
        overall: p.overall,
        potential: p.potential,
        skills: { ...p.skills },
        contract: { salary: 0, years: 1 },
        injury: null,
        morale: 70,
        teamId: p.teamId,
        stats: emptyStats(),
        history: []
      };
    }
    return { mod: null, team: { id: t.id, name: t.name, short: t.short, city: t.city, primaryColor: t.primaryColor, secondaryColor: t.secondaryColor, uniforms: t.uniforms }, players: ids.map((id2) => P[id2]), lineup: autoLineup(ids, P), hash: "" };
  }
  function simulate(rosterText, requestText, seed) {
    const roster = JSON.parse(rosterText), request = JSON.parse(requestText);
    if (!roster || !Array.isArray(roster.teams) || !roster.players || typeof roster.players !== "object" || !request || typeof request !== "object" || typeof request.mine !== "string" || typeof request.theirs !== "string" || ![0, 1].includes(request.side) || !["match", "so"].includes(request.kind) || !Number.isInteger(seed) || seed < 0 || seed > 4294967295) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u043F\u0430\u0440\u0430\u043C\u0435\u0442\u0440\u044B \u0431\u044B\u0441\u0442\u0440\u043E\u0433\u043E \u043C\u0430\u0442\u0447\u0430");
    const mine = pack(roster, request.mine), theirs = pack(roster, request.theirs), side = request.side;
    const h = matchTeam(side === 0 ? mine : theirs, 0), a = matchTeam(side === 0 ? theirs : mine, 1), players = { ...h.players, ...a.players };
    const sim = new GameSim({ id: h.team.id, lineup: h.lineup, name: h.team.name }, { id: a.team.id, lineup: a.lineup, name: a.team.name }, players, false, null);
    const shooters = request.shooters ?? [];
    if (!Array.isArray(shooters) || shooters.length > 3 || shooters.some((x) => typeof x !== "string") || new Set(shooters).size !== shooters.length || request.kind === "match" && shooters.length > 0 || shooters.some((id) => !sim.shootoutCandidates(side).includes(`${side}~${id}`))) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u0438\u0441\u043F\u043E\u043B\u043D\u0438\u0442\u0435\u043B\u0438 \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432");
    let rng = seed >>> 0;
    const random = Math.random;
    Math.random = () => {
      rng = Math.imul(rng, 1664525) + 1013904223 >>> 0;
      return rng / 4294967296;
    };
    try {
      let result;
      if (request.kind === "so") {
        sim.status = "so";
        sim.period = 4;
        if (shooters.length) sim.soOrder[side] = shooters.map((id) => `${side}~${id}`);
        sim.simShootout();
        result = sim.result();
      } else result = sim.runAll();
      return JSON.stringify({ home: h.team, away: a.team, players, result, randomAfter: rng, kind: request.kind });
    } finally {
      Math.random = random;
    }
  }
  return __toCommonJS(quick_simulation_exports);
})();
