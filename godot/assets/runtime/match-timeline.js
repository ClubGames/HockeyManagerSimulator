"use strict";
var HockeyMatchTimeline = (() => {
  var __defProp = Object.defineProperty;
  var __getOwnPropDesc = Object.getOwnPropertyDescriptor;
  var __getOwnPropNames = Object.getOwnPropertyNames;
  var __hasOwnProp = Object.prototype.hasOwnProperty;
  var __defNormalProp = (obj, key2, value) => key2 in obj ? __defProp(obj, key2, { enumerable: true, configurable: true, writable: true, value }) : obj[key2] = value;
  var __export = (target, all) => {
    for (var name in all)
      __defProp(target, name, { get: all[name], enumerable: true });
  };
  var __copyProps = (to, from, except, desc) => {
    if (from && typeof from === "object" || typeof from === "function") {
      for (let key2 of __getOwnPropNames(from))
        if (!__hasOwnProp.call(to, key2) && key2 !== except)
          __defProp(to, key2, { get: () => from[key2], enumerable: !(desc = __getOwnPropDesc(from, key2)) || desc.enumerable });
    }
    return to;
  };
  var __toCommonJS = (mod) => __copyProps(__defProp({}, "__esModule", { value: true }), mod);
  var __publicField = (obj, key2, value) => __defNormalProp(obj, typeof key2 !== "symbol" ? key2 + "" : key2, value);

  // godot/runtime/match-timeline.ts
  var match_timeline_exports = {};
  __export(match_timeline_exports, {
    prepare: () => prepare
  });

  // src/game/hockeyIQ.ts
  function roleDecisions(role) {
    return {
      shot: role === "sniper" ? 1.22 : role === "dangler" ? 0.9 : role === "stayHome" ? 0.78 : 1,
      pass: role === "dangler" || role === "twoWay" ? 0.85 : role === "sniper" ? 1.12 : 1,
      netFront: role === "power" ? -3 : role === "sniper" ? -0.8 : 0,
      slot: role === "sniper" ? -2.5 : role === "dangler" ? -0.8 : 0
    };
  }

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
  function payroll(team, P) {
    return team.reduce((s, id) => s + (P[id]?.contract.salary ?? 0), 0);
  }

  // src/game/defaults.ts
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
    const key2 = unitChemKey(ids ?? []);
    const gp = key2 && chemGP ? chemGP[key2] ?? 0 : 0;
    if (gp >= 12) {
      pts += 2;
      notes.push(`\u0441\u044B\u0433\u0440\u0430\u043D\u044B (${gp} \u0438\u0433\u0440)`);
    } else if (gp >= 4) {
      pts += 1;
      notes.push(`${gp} \u0438\u0433\u0440 \u0432\u043C\u0435\u0441\u0442\u0435`);
    }
    const sessions = key2 ? Math.max(0, Math.min(12, practice?.[key2] ?? 0)) : 0;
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
    const key2 = unitChemKey(ids ?? []);
    const gp = key2 && chemGP ? chemGP[key2] ?? 0 : 0;
    if (gp >= 12) {
      pts += 1.5;
      notes.push(`\u0441\u044B\u0433\u0440\u0430\u043D\u044B (${gp} \u0438\u0433\u0440)`);
    } else if (gp >= 4) {
      pts += 0.8;
      notes.push(`${gp} \u0438\u0433\u0440 \u0432\u043C\u0435\u0441\u0442\u0435`);
    }
    const sessions = key2 ? Math.max(0, Math.min(12, practice?.[key2] ?? 0)) : 0;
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
  function getTeamTactics(team) {
    return team?.tactics ? { ...defaultTactics(), ...team.tactics } : defaultTactics();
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

  // src/game/medical.ts
  var PLAY_THROUGH_MAX_DAYS = 6;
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
  function coachingEffects(t, players) {
    const m = t.management;
    if (!m || !t.coaches?.length) return { attack: 0, defense: 0, special: 0, development: 1, goalie: 0 };
    const skill = (key2) => {
      const h = t.coaches.find((c) => c.role === "head")?.[key2] ?? 65;
      const a = t.coaches.find((c) => c.role === "assistant")?.[key2] ?? 65;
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
      const key2 = `${i}|${mode}|${special ? `${this.unitIdx[i] % 2}|${n}` : mode === "ot3" ? 0 : li}${u20Tag}`;
      let u = this.units.get(key2);
      if (!u) {
        const ids = this.onIce(i, li, mode, useU20, n);
        const skaters = skatersOf(ids, this.P);
        for (const id of skaters) this.teamOf[id] = i;
        u = { ids, skaters, att: this.attackOf(i, li, mode, ids) + (this.team(i).coaching?.attack ?? 0), def: this.defenseOf(i, li, mode, ids) + (this.team(i).coaching?.defense ?? 0) };
        this.units.set(key2, u);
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
  function makeUserSim(state, g) {
    const preparation = { ...state, teams: { ...state.teams, [g.home]: { ...state.teams[g.home] }, [g.away]: { ...state.teams[g.away] } } };
    const home = prepareLineup(preparation, g.home);
    const away = prepareLineup(preparation, g.away);
    const derby = getDerby(state.teams[g.home], state.teams[g.away]);
    const sim = new GameSim(buildSimTeam(state, g.home, home), buildSimTeam(state, g.away, away), state.players, g.kind === "playoff", derby);
    sim.userSide = g.home === state.userTeamId ? 0 : g.away === state.userTeamId ? 1 : null;
    return { sim, home, away };
  }
  var setTimeout = (_fn, _ms) => 0;
  var clearTimeout = (_id) => {
  };

  // src/game/lineupEdit.ts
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
  var dressedSkaters = (L) => new Set([...L.F.flat(), ...L.D.flat()].filter((x) => !!x));

  // src/game/rinkGeometry.ts
  var RINK = {
    length: 60,
    width: 30,
    corner: 8.5,
    goalLine: 4,
    /** Centre of the 30 cm blue line, measured from the nearer end boards. */
    blueLine: 22.86 - 0.15,
    blueWidth: 0.3,
    redWidth: 0.3,
    lineWidth: 0.05,
    circleR: 4.5,
    /** End-zone faceoff spots: distance from the end boards. */
    endDot: 4 + 6,
    /** Neutral-zone faceoff spots: distance from the end boards (1.5 m outside the blue line). */
    neutralDot: 22.86 + 1.5,
    /** Lateral offset of all non-centre faceoff spots from the long axis. */
    dotOffset: 7,
    dotR: 0.3,
    crease: 1.83,
    goalWidth: 1.83,
    goalHeight: 1.22,
    goalDepth: 1.12,
    /**
     * The goalkeeper's trapezoid behind each net (since 2019/20, FHR markings): its lines run from the goal line
     * 2.44 m outside the middle of each post to the end boards 3.35 m outside it — half widths from the long axis.
     * Behind the goal line the goalie may play the puck only inside it (else a minor for delay of game).
     */
    trapezoid: { atGoalLine: 0.915 + 2.44, atBoards: 0.915 + 3.35 }
  };
  var pctX = (m) => m / RINK.length * 100;
  var pctY = (m) => m / RINK.width * 100;
  var FACEOFF_SPOTS = {
    center: { x: RINK.length / 2, y: RINK.width / 2 },
    end: [RINK.endDot, RINK.length - RINK.endDot].flatMap((x) => [RINK.width / 2 - RINK.dotOffset, RINK.width / 2 + RINK.dotOffset].map((y) => ({ x, y }))),
    neutral: [RINK.neutralDot, RINK.length - RINK.neutralDot].flatMap((x) => [RINK.width / 2 - RINK.dotOffset, RINK.width / 2 + RINK.dotOffset].map((y) => ({ x, y })))
  };
  var endsSwitched = (period) => period % 2 === 0;

  // src/game/rinkPlayback.ts
  var clamp2 = (x, a, b) => Math.max(a, Math.min(b, x));
  var key = (t, x, y, h = 0) => ({ t, x, y, h });
  function samplePath(path, time, smooth = false) {
    if (!path.length) return { x: 50, y: 50, h: 0 };
    if (time <= path[0].t) return { ...path[0] };
    for (let i = 1; i < path.length; i++) {
      if (time > path[i].t) continue;
      const a = path[i - 1], b = path[i];
      let u = clamp2((time - a.t) / (b.t - a.t || 1), 0, 1);
      if (smooth) u = u * u * (3 - 2 * u);
      return { x: a.x + (b.x - a.x) * u, y: a.y + (b.y - a.y) * u, h: a.h + (b.h - a.h) * u };
    }
    return { ...path[path.length - 1] };
  }
  function headingAt(path, time) {
    if (!path.length) return null;
    const unit = (d) => {
      if (!d) return null;
      const m = Math.hypot(d.x, d.y);
      return m > 1e-12 ? { x: d.x / m, y: d.y / m } : null;
    };
    if (time <= path[0].t) return unit(path[0].dir);
    for (let i = 1; i < path.length; i++) {
      const a = path[i - 1], b = path[i];
      if (time > b.t) continue;
      const da = unit(a.dir), db = unit(b.dir);
      if (time === b.t) return db ?? da;
      if (!da || !db) return da ?? db;
      const u = clamp2((time - a.t) / Math.max(1e-12, b.t - a.t), 0, 1);
      const a1 = Math.atan2(da.y, da.x), a2 = Math.atan2(db.y, db.x);
      const delta = Math.atan2(Math.sin(a2 - a1), Math.cos(a2 - a1));
      const angle = a1 + delta * u;
      return { x: Math.cos(angle), y: Math.sin(angle) };
    }
    return unit(path[path.length - 1].dir);
  }
  function eventSeed(e) {
    let n = e.sec * 101 + e.period * 17 | 0;
    for (const c of `${e.team}:${e.player}:${e.shotType}`) n = Math.imul(n ^ c.charCodeAt(0), 16777619);
    return n >>> 0;
  }
  function lineupIds(team, players) {
    return [.../* @__PURE__ */ new Set([...team.lineup.F[0] ?? [], ...team.lineup.D[0] ?? [], ...team.players])].filter((id) => !!id && !!players[id] && players[id].position !== "G" && !players[id].inVhl).slice(0, 5);
  }
  function buildReplayClip(e, home, away, players) {
    if (!e.player || !players[e.player]) return null;
    const side = e.team === away.id ? 1 : 0;
    const other = side === 0 ? 1 : 0;
    const teams = [home, away];
    const seed = eventSeed(e), sign = seed % 2 ? 1 : -1;
    const sx = clamp2(e.x === void 0 ? e.zone === "point" ? 65 : e.zone === "crease" ? 89 : 81 : side ? 100 - e.x : e.x, 5, 92);
    const sy = clamp2(e.y ?? 50 + sign * 16, 6, 94);
    const shot = e.shotType ?? "wrist";
    const rush = e.strength === "SH" || shot === "backhand" && sx > 78;
    const labels = { wrist: rush ? "\u0412\u044B\u0445\u043E\u0434 \u043A \u0432\u043E\u0440\u043E\u0442\u0430\u043C" : "\u041A\u0438\u0441\u0442\u0435\u0432\u043E\u0439 \u0431\u0440\u043E\u0441\u043E\u043A", snap: "\u0411\u0440\u043E\u0441\u043E\u043A \u0441 \u0445\u043E\u0434\u0443", slap: "\u0429\u0435\u043B\u0447\u043E\u043A", tip: "\u041F\u043E\u0434\u0441\u0442\u0430\u0432\u043B\u0435\u043D\u0438\u0435 \u043D\u0430 \u043F\u044F\u0442\u0430\u043A\u0435", rebound: "\u0411\u043E\u0440\u044C\u0431\u0430 \u0437\u0430 \u043E\u0442\u0441\u043A\u043E\u043A", backhand: "\u041F\u0435\u0440\u0435\u043A\u043B\u0430\u0434\u043A\u0430 \u0438 \u0431\u0440\u043E\u0441\u043E\u043A \u0441 \u043D\u0435\u0443\u0434\u043E\u0431\u043D\u043E\u0439" };
    const release = shot === "slap" ? 0.7 : shot === "snap" ? 0.59 : shot === "backhand" ? 0.72 : 0.66;
    const flight = shot === "slap" ? 0.09 : shot === "snap" ? 0.095 : shot === "tip" ? 0.08 : shot === "rebound" ? 0.1 : 0.14;
    const goal = release + flight;
    const rawAttack = e.ice?.[side] ?? lineupIds(teams[side], players).slice(0, e.period > 3 ? 3 : 5);
    const ids = [.../* @__PURE__ */ new Set([e.player, ...e.players ?? [], ...rawAttack])].filter((id) => !!id && !!players[id] && players[id].position !== "G").slice(0, 6);
    const defense = [...new Set(e.ice?.[other] ?? lineupIds(teams[other], players).slice(0, e.period > 3 ? 3 : 5))].filter((id) => !!id && !!players[id] && players[id].position !== "G");
    const helpers = (e.players ?? []).filter((id) => ids.includes(id) && id !== e.player);
    const tracks = [];
    const scorer = [key(0, sx - (rush ? 32 : shot === "tip" || shot === "rebound" ? 3 : 9), sy + sign * (rush ? 13 : 6)), key(0.32, sx - (rush ? 15 : 4), sy - sign * 4), key(0.54, sx - 1.4, sy + (shot === "backhand" ? sign * 5 : 0)), key(release, sx, sy), key(1, Math.min(91, sx + 4), clamp2(sy + sign * 10, 9, 91))];
    tracks.push({ id: e.player, side, keys: scorer });
    ids.slice(1).forEach((id, i) => {
      const hx = i === 0 ? shot === "tip" || shot === "rebound" ? 66 : sx - 8 : 64 + i * 3;
      const hy = i === 0 ? clamp2(50 - sign * 27, 8, 92) : [22, 78, 42, 62, 50][i % 5];
      tracks.push({ id, side, keys: [key(0, hx - (rush ? 22 : 3), hy + sign * 4), key(0.32, hx, hy), key(0.54, hx + 1, hy + sign * 2), key(1, Math.min(88, hx + 10), hy - sign * 7)] });
    });
    defense.forEach((id, i) => {
      const ex = [sx - 2, 85, 78, 67, 81][i % 5], ey = [sy + sign * 7, 49, 27, 72, 65][i % 5];
      tracks.push({ id, side: other, keys: [key(0, clamp2(ex - (rush ? 20 : 2), 12, 91), clamp2(ey - sign * 9, 8, 92)), key(0.54, clamp2(ex, 10, 91), clamp2(ey, 8, 92)), key(1, clamp2(ex + 3, 10, 91), clamp2(ey - sign * 4, 8, 92))] });
    });
    const at = (id, t) => ({ ...samplePath(tracks.find((tr) => tr.id === id).keys, t), t });
    let puck;
    if (helpers.length) {
      const primary = helpers[0], secondary = helpers[1];
      puck = secondary ? [at(secondary, 0), at(secondary, 0.16), at(primary, 0.29), at(primary, 0.32), at(primary, 0.43)] : [at(primary, 0), at(primary, 0.32), at(primary, 0.43)];
      puck.push(at(e.player, 0.56), at(e.player, release));
    } else puck = scorer.filter((k) => k.t <= release).map((k) => ({ ...k }));
    const targetY = e.type === "miss" ? 50 + sign * 9 : 50 + sign * (1.6 + seed % 13 / 10);
    const height = shot === "rebound" ? 0.14 : shot === "backhand" ? 0.7 : 0.4 + seed % 60 / 100;
    if (shot === "tip" || shot === "rebound") {
      const origin = helpers[0] ? at(helpers[0], 0.43) : key(0.43, 65, 50 - sign * 23);
      puck = helpers[0] ? [at(helpers[0], 0), origin] : [key(0, 65, 50 - sign * 23), origin];
      if (shot === "rebound") puck.push(key(0.53, 90, 50 + (origin.y - 50) * 0.12, 0.15));
      puck.push(key(0.61, sx, sy, shot === "tip" ? 0.28 : 0), key(release, sx, sy, shot === "tip" ? 0.28 : 0));
    }
    const goalLine = 100 - pctX(RINK.goalLine), netBack = goalLine + pctX(RINK.goalDepth);
    const endX = e.type === "shot" ? goalLine - 2.4 : goalLine + 0.3;
    puck.push(key(release + flight / 2, (sx + endX) / 2, (sy + targetY) / 2, height), key(goal, endX, targetY, e.type === "shot" ? 0.1 : height * 0.8));
    if (e.type === "shot") puck.push(key(1, endX, targetY, 0));
    else puck.push(key(goal + 0.06, netBack - 0.3, targetY, 0.2), key(1, netBack - 1, targetY + 0.5, 0));
    if (e.goalie !== null && e.strength !== "EN") {
      const gid = e.goalie ?? teams[other].players.find((id) => players[id]?.position === "G");
      if (gid && players[gid]) {
        const goalieKeys = [0, 0.2, 0.43, 0.54, release, release + flight / 2, goal, 1].map((t) => {
          const p = samplePath(puck, Math.max(0, t - 0.035));
          const y = t >= release + flight / 2 ? targetY : 50 + (p.y - 50) * 0.12;
          return key(t, t < release ? 90 : 90.8, clamp2(y, 45.5, 54.5));
        });
        tracks.push({ id: gid, side: other, goalie: true, keys: goalieKeys });
      }
    }
    const ownGoalie = teams[side].lineup.starterG;
    if (ownGoalie && players[ownGoalie]) tracks.push({ id: ownGoalie, side, goalie: true, keys: [key(0, 10, 50), key(1, 10, 50)] });
    const flip = side === 1 !== endsSwitched(e.period);
    const mirror = (p) => flip ? { ...p, x: 100 - p.x } : p;
    const duration = Math.max(8, goal * 8 + 3.4), ratio = 8 / duration;
    const tail = (keys) => {
      const result = keys.map((p) => ({ ...mirror(p), t: p.t * ratio }));
      if (ratio < 1 && result.length) result.push({ ...result[result.length - 1], t: 1 });
      return result;
    };
    return { label: e.strength === "EN" ? "\u0411\u0440\u043E\u0441\u043E\u043A \u0432 \u043F\u0443\u0441\u0442\u044B\u0435 \u0432\u043E\u0440\u043E\u0442\u0430" : labels[shot], duration, release: release * ratio, goal: goal * ratio, tracks: tracks.map((tr) => ({ ...tr, keys: tail(tr.keys) })), puck: tail(puck), scorer: e.player, attacking: side, dir: flip ? -1 : 1, shot };
  }
  function clipFrame(clip, time) {
    return {
      puck: samplePath(clip.puck, time),
      skaters: clip.tracks.map((tr) => {
        const dir = headingAt(tr.keys, time);
        return { id: tr.id, side: tr.side, goalie: tr.goalie, pos: samplePath(tr.keys, time), ...dir ? { dir } : {} };
      })
    };
  }
  function liveRinkFrame(sec, ids, goalies, _event, _homeId) {
    const skaters = [];
    ids.forEach((list, side) => list.forEach((id, i) => skaters.push({ id, side, pos: {
      x: (side ? 53 : 47) + (side ? 1 : -1) * (i > 2 ? 17 : i * 6) + Math.sin(sec / 3 + i) * 2,
      y: [50, 24, 76, 35, 65, 50][i % 6],
      h: 0
    } })));
    goalies.forEach((id, side) => {
      if (id) skaters.push({ id, side, goalie: true, pos: { x: side ? 90 : 10, y: 50, h: 0 } });
    });
    return { puck: { ...skaters.find((s) => !s.goalie)?.pos ?? { x: 50, y: 50, h: 0 } }, skaters };
  }
  function faceoffFrame(ids, goalies, x = 50, y = 50) {
    const frame = liveRinkFrame(0, ids, goalies, null, "");
    frame.skaters.forEach((p) => {
      if (!p.goalie) {
        const index = ids[p.side].indexOf(p.id), sign = p.side ? 1 : -1;
        p.pos = { x: clamp2(x + sign * (index === 0 ? 2 : index > 2 ? 17 : 9), 8, 92), y: clamp2(y + [0, -19, 19, -12, 12, 0][index % 6], 8, 92), h: 0 };
      }
    });
    frame.puck = { x, y, h: 0.8 };
    frame.faceoff = true;
    return frame;
  }
  var DOT_X = pctX(FACEOFF_SPOTS.end[0].x);
  var DOT_Y = pctY(FACEOFF_SPOTS.end[0].y);
  function buildRinkTimeline(events, home, away, players, start, end, initialFrame) {
    const result = [];
    const ids = [lineupIds(home, players), lineupIds(away, players)];
    const goalies = [home.lineup.starterG, away.lineup.starterG];
    let previous = initialFrame ?? faceoffFrame(ids, goalies), cursor = start;
    const bridge = (to, until) => {
      if (until > cursor) result.push({ start: cursor, end: until, duration: clamp2((until - cursor) / 15, 1.2, 2.5), from: previous, to });
      cursor = until;
      previous = to;
    };
    const faceoff = (until, x = 50, y = 50) => {
      const ready = faceoffFrame(ids, goalies, x, y);
      bridge(ready, Math.min(until, cursor + 0.5));
      if (until > cursor) {
        const dropped = { ...ready, puck: { x, y, h: 0 } };
        result.push({ start: cursor, end: until, duration: 1.5, from: ready, to: dropped, faceoff: true });
        previous = dropped;
        cursor = until;
      }
    };
    const shots = events.filter((e) => ["goal", "shot", "miss", "penalty"].includes(e.type) && e.player && players[e.player]).sort((a, b) => a.sec - b.sec || Number(b.type === "goal") - Number(a.type === "goal"));
    if (!initialFrame) faceoff(Math.min(end, start + 1, start + ((shots[0]?.sec ?? start + 5) - start) * 0.2));
    shots.forEach((e, i) => {
      if (e.sec <= cursor + 0.05) return;
      if (e.type === "penalty") {
        bridge(previous, e.sec);
        faceoff(Math.min(end, (shots[i + 1]?.sec ?? end) - 0.1, e.sec + 1), e.team === home.id !== endsSwitched(e.period) ? DOT_X : 100 - DOT_X, DOT_Y);
        return;
      }
      const clip = buildReplayClip(e, home, away, players);
      if (!clip) return;
      const span = Math.min(8, (e.sec - cursor) * 0.8 / clip.goal);
      const begins = e.sec - clip.goal * span;
      const nextSec = Math.min(end, shots[i + 1]?.sec ?? end);
      const tail = Math.min((1 - clip.goal) * span, Math.max(0, nextSec - e.sec) * 0.2);
      bridge(clipFrame(clip, 0), begins);
      result.push({ start: begins, end: e.sec, duration: clip.duration * clip.goal, clip, event: e });
      cursor = e.sec;
      previous = clipFrame(clip, clip.goal);
      if (tail > 0) {
        result.push({ start: cursor, end: cursor + tail, duration: clip.duration * (1 - clip.goal), clip, event: e });
        cursor += tail;
        previous = clipFrame(clip, 1);
      }
      if (e.ice) {
        ids[0] = e.ice[0].filter((id) => !!id && !!players[id] && players[id].position !== "G");
        ids[1] = e.ice[1].filter((id) => !!id && !!players[id] && players[id].position !== "G");
      }
      if (e.type !== "miss" && nextSec > cursor + 1) faceoff(Math.min(nextSec - 0.1, cursor + 1), e.type === "goal" ? 50 : e.team === home.id !== endsSwitched(e.period) ? 100 - DOT_X : DOT_X, e.type === "goal" ? 50 : (e.y ?? 50) > 50 ? 100 - DOT_Y : DOT_Y);
    });
    bridge(previous, end);
    return result;
  }

  // src/game/live.ts
  var emptyLive = () => ({
    score: [0, 0],
    shots: [0, 0],
    xg: [0, 0],
    dangerShots: [0, 0],
    shotMap: [],
    hits: [0, 0],
    pim: [0, 0],
    ppGoals: [0, 0],
    ppChances: [0, 0],
    periods: [],
    goalies: {},
    penUntil: [0, 0],
    box: null
  });
  function goalie(L, id) {
    var _a;
    return (_a = L.goalies)[id] ?? (_a[id] = { saves: 0, shotsAgainst: 0, goalsAgainst: 0 });
  }
  function row(L, period) {
    while (L.periods.length < period) L.periods.push([0, 0]);
    return L.periods[period - 1];
  }
  function recordShot(L, ti, e, outcome) {
    const xg = e.xg ?? 0;
    L.xg[ti] = Math.round((L.xg[ti] + xg) * 1e3) / 1e3;
    if (xg >= 0.12) L.dangerShots[ti]++;
    if (e.x !== void 0 && e.y !== void 0) {
      L.shotMap.push({
        t: ti,
        player: e.player,
        period: e.period,
        time: e.time,
        x: e.x,
        y: e.y,
        xg,
        outcome,
        zone: e.zone ?? "slot",
        strength: e.strength ?? "EV",
        shotType: e.shotType ?? "wrist"
      });
    }
  }
  function applyEvent(L, e, homeId) {
    const ti = e.team == null ? null : e.team === homeId ? 0 : 1;
    if (e.penUntil) L.penUntil = [e.penUntil[0], e.penUntil[1]];
    if (e.box) L.box = [e.box[0].map((x) => [x[0], x[1]]), e.box[1].map((x) => [x[0], x[1]])];
    switch (e.type) {
      case "period_start":
        row(L, e.period);
        break;
      case "period_end":
        if (e.so) L.periods[e.period - 1] = [e.so[0], e.so[1]];
        break;
      case "goal":
        if (ti === null) break;
        L.shots[ti]++;
        recordShot(L, ti, e, "goal");
        row(L, e.period)[ti]++;
        if (e.pp || e.strength === "PP") L.ppGoals[ti]++;
        if (e.goalie) {
          const g = goalie(L, e.goalie);
          g.shotsAgainst++;
          g.goalsAgainst++;
        }
        break;
      case "shot":
        if (ti === null) break;
        L.shots[ti]++;
        recordShot(L, ti, e, "save");
        if (e.goalie) {
          const g = goalie(L, e.goalie);
          g.shotsAgainst++;
          g.saves++;
        }
        break;
      case "miss":
        if (ti !== null) {
          L.shots[ti]++;
          recordShot(L, ti, e, "miss");
        }
        break;
      case "hit":
        if (ti !== null) L.hits[ti]++;
        break;
      case "penalty":
        if (ti === null) break;
        L.pim[ti] += e.pim ?? 0;
        if (e.pp) L.ppChances[ti === 0 ? 1 : 0]++;
        break;
      case "so_goal":
        if (ti !== null) row(L, e.period)[ti]++;
        break;
      default:
        break;
    }
    if (e.score) L.score = [e.score[0], e.score[1]];
    return L;
  }
  function foldEvents(events, homeId) {
    const L = emptyLive();
    for (const e of events) applyEvent(L, e, homeId);
    return L;
  }

  // src/game/assistant.ts
  var lastName2 = (p) => p ? p.name.split(" ").slice(-1)[0] : "\u2014";
  var faceoffSkill = (p) => p.skills.puckControl ?? p.skills.puckHandling ?? p.skills.passing ?? 60;
  function intermissionHints(h) {
    const { live, userIdx: u, P, lineup: L } = h;
    const o = 1 - u;
    const out = [];
    const diff = live.score[u] - live.score[o];
    const fo = h.faceoffs[u] + h.faceoffs[o];
    if (fo >= 8) {
      const pct = Math.round(h.faceoffs[o] / fo * 100);
      if (pct >= 60) {
        const c2 = L.F[1]?.[0] ? P[L.F[1][0]] : null;
        const top2 = new Set([L.F[0]?.[0], L.F[1]?.[0]].filter(Boolean));
        const cand = [...L.F.flat(), L.u20F ?? null].filter((id) => !!id && !!P[id] && !top2.has(id)).map((id) => P[id]).sort((a, b) => faceoffSkill(b) - faceoffSkill(a))[0];
        if (c2 && cand && faceoffSkill(cand) > faceoffSkill(c2) + 2) {
          out.push({ id: "fo", tone: "bad", text: `\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u0432\u044B\u0438\u0433\u0440\u044B\u0432\u0430\u0435\u0442 ${pct}% \u0432\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u043D\u0438\u0439. \u041F\u043E\u0441\u0442\u0430\u0432\u044C\u0442\u0435 ${lastName2(cand)} (\u0440\u0443\u043A\u0438 ${faceoffSkill(cand)}) \u0446\u0435\u043D\u0442\u0440\u043E\u043C \u0432\u043E 2-\u0435 \u0437\u0432\u0435\u043D\u043E \u0432\u043C\u0435\u0441\u0442\u043E ${lastName2(c2)} (${faceoffSkill(c2)}).`, action: { kind: "swap", a: cand.id, b: c2.id }, actionLabel: `${lastName2(cand)} \u2192 \u0446\u0435\u043D\u0442\u0440 2-\u0433\u043E \u0437\u0432\u0435\u043D\u0430` });
        } else {
          out.push({ id: "fo", tone: "warn", text: `\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u0432\u044B\u0438\u0433\u0440\u044B\u0432\u0430\u0435\u0442 ${pct}% \u0432\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u043D\u0438\u0439. \u041B\u0443\u0447\u0448\u0435 \u0438\u0433\u0440\u0430\u0442\u044C \u043E\u0442 \u043E\u0431\u043E\u0440\u043E\u043D\u044B \u043F\u043E\u0441\u043B\u0435 \u043F\u0440\u043E\u0438\u0433\u0440\u0430\u043D\u043D\u044B\u0445 \u0432\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u043D\u0438\u0439 \u0432 \u0441\u0432\u043E\u0435\u0439 \u0437\u043E\u043D\u0435.` });
        }
      } else if (pct <= 38) out.push({ id: "fo", tone: "good", text: `\u041C\u044B \u0432\u044B\u0438\u0433\u0440\u044B\u0432\u0430\u0435\u043C ${100 - pct}% \u0432\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u043D\u0438\u0439 \u2014 \u0431\u043E\u043B\u044C\u0448\u0435 \u0432\u043B\u0430\u0434\u0435\u043D\u0438\u044F, \u043F\u0440\u043E\u0434\u043E\u043B\u0436\u0430\u0439\u0442\u0435 \u0432 \u0442\u043E\u043C \u0436\u0435 \u0434\u0443\u0445\u0435.` });
    }
    const sh = live.shots[u], so = live.shots[o];
    const xg = live.xg[u], xo = live.xg[o];
    if (so >= sh + 7) {
      if (h.tactics.forecheck !== "aggressive" && diff <= 0)
        out.push({ id: "shots", tone: "bad", text: `\u0421\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u043F\u0435\u0440\u0435\u0431\u0440\u043E\u0441\u0430\u043B \u043D\u0430\u0441 ${so}:${sh}. \u041D\u0443\u0436\u0435\u043D \u0430\u0433\u0440\u0435\u0441\u0441\u0438\u0432\u043D\u044B\u0439 \u0444\u043E\u0440\u0447\u0435\u043A \u2014 \u0434\u0430\u0432\u0438\u0442\u0435 \u043D\u0430 \u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A\u043E\u0432 \u0432 \u0438\u0445 \u0437\u043E\u043D\u0435.`, action: { kind: "forecheck", value: "aggressive" }, actionLabel: "\u0410\u0433\u0440\u0435\u0441\u0441\u0438\u0432\u043D\u044B\u0439 \u0444\u043E\u0440\u0447\u0435\u043A" });
      else if (diff > 0 && h.tactics.forecheck !== "trap")
        out.push({ id: "shots", tone: "warn", text: `\u0412\u0435\u0434\u0451\u043C, \u043D\u043E \u0431\u0440\u043E\u0441\u043A\u0438 ${sh}:${so}. \u0417\u0430\u043A\u0440\u043E\u0439\u0442\u0435 \u0441\u0440\u0435\u0434\u043D\u044E\u044E \u0437\u043E\u043D\u0443 (\u043B\u043E\u0432\u0443\u0448\u043A\u0430), \u0447\u0442\u043E\u0431\u044B \u0443\u0434\u0435\u0440\u0436\u0430\u0442\u044C \u0441\u0447\u0451\u0442.`, action: { kind: "forecheck", value: "trap" }, actionLabel: "\u041B\u043E\u0432\u0443\u0448\u043A\u0430 \u0432 \u0441\u0440\u0435\u0434\u043D\u0435\u0439 \u0437\u043E\u043D\u0435" });
    }
    if (xg + 0.6 < xo && h.tactics.style === "shoot") {
      out.push({ id: "xg", tone: "warn", text: `\u0411\u0440\u043E\u0441\u0430\u0435\u043C \u043C\u043D\u043E\u0433\u043E, \u043D\u043E \u0438\u0437\u0434\u0430\u043B\u0435\u043A\u0430: xG ${xg.toFixed(2)}:${xo.toFixed(2)}. \u0418\u0433\u0440\u0430\u0439\u0442\u0435 \u0447\u0435\u0440\u0435\u0437 \u043F\u043E\u0437\u0438\u0446\u0438\u043E\u043D\u043D\u0443\u044E \u0430\u0442\u0430\u043A\u0443 \u0438 \u043F\u044F\u0442\u0430\u0447\u043E\u043A.`, action: { kind: "style", value: "cycle" }, actionLabel: "\u041F\u043E\u0437\u0438\u0446\u0438\u043E\u043D\u043D\u0430\u044F \u0430\u0442\u0430\u043A\u0430" });
    } else if (xg > xo + 0.8 && diff <= 0) {
      out.push({ id: "xg", tone: "good", text: `\u041F\u043E \u043A\u0430\u0447\u0435\u0441\u0442\u0432\u0443 \u043C\u043E\u043C\u0435\u043D\u0442\u043E\u0432 \u043C\u044B \u043B\u0443\u0447\u0448\u0435 (xG ${xg.toFixed(2)}:${xo.toFixed(2)}). \u0413\u043E\u043B\u044B \u043F\u0440\u0438\u0434\u0443\u0442 \u2014 \u043D\u0435 \u043B\u043E\u043C\u0430\u0439\u0442\u0435 \u0438\u0433\u0440\u0443.` });
    } else if (sh <= 5 && h.period >= 1 && h.tactics.style !== "shoot") {
      out.push({ id: "xg", tone: "warn", text: `\u0412\u0441\u0435\u0433\u043E ${sh} \u0431\u0440\u043E\u0441\u043A\u043E\u0432. \u0411\u043E\u043B\u044C\u0448\u0435 \u0431\u0440\u043E\u0441\u0430\u0439\u0442\u0435 \u0441 \u0445\u043E\u0434\u0443 \u2014 \u043F\u043E\u0434\u0441\u0442\u0430\u0432\u043B\u0435\u043D\u0438\u044F \u0438 \u0434\u043E\u0431\u0438\u0432\u0430\u043D\u0438\u044F \u0440\u0435\u0448\u0430\u044E\u0442.`, action: { kind: "style", value: "shoot" }, actionLabel: "\u0411\u043E\u043B\u044C\u0448\u0435 \u0431\u0440\u043E\u0441\u043A\u043E\u0432" });
    }
    if (live.ppChances[u] >= 2 && live.ppGoals[u] === 0) {
      const pp1 = L.pp1.filter(Boolean);
      const pp2 = L.pp2.filter(Boolean);
      const worst = pp1.map((id) => P[id]).filter(Boolean).sort((a, b) => (a.skills.shooting ?? 60) + (a.skills.passing ?? 60) - ((b.skills.shooting ?? 60) + (b.skills.passing ?? 60)))[0];
      const best = pp2.map((id) => P[id]).filter(Boolean).sort((a, b) => (b.skills.shooting ?? 60) + (b.skills.passing ?? 60) - ((a.skills.shooting ?? 60) + (a.skills.passing ?? 60)))[0];
      if (worst && best && (best.skills.shooting ?? 60) + (best.skills.passing ?? 60) > (worst.skills.shooting ?? 60) + (worst.skills.passing ?? 60)) {
        out.push({ id: "pp", tone: "warn", text: `\u0411\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u043E 0 \u0438\u0437 ${live.ppChances[u]}. \u041F\u0435\u0440\u0435\u0432\u0435\u0434\u0438\u0442\u0435 ${lastName2(best)} \u0432 \u043F\u0435\u0440\u0432\u0443\u044E \u0431\u0440\u0438\u0433\u0430\u0434\u0443 \u0432\u043C\u0435\u0441\u0442\u043E ${lastName2(worst)}.`, action: { kind: "pp", a: best.id, b: worst.id }, actionLabel: `${lastName2(best)} \u0432 1-\u0435 \u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u043E` });
      } else out.push({ id: "pp", tone: "warn", text: `\u0411\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u043E 0 \u0438\u0437 ${live.ppChances[u]}: \u0431\u043E\u043B\u044C\u0448\u0435 \u0434\u0432\u0438\u0436\u0435\u043D\u0438\u044F \u0431\u0435\u0437 \u0448\u0430\u0439\u0431\u044B \u0438 \u0431\u0440\u043E\u0441\u043A\u043E\u0432 \u043E\u0442 \u0441\u0438\u043D\u0435\u0439 \u0441 \u043F\u043E\u0434\u0441\u0442\u0430\u0432\u043B\u0435\u043D\u0438\u0435\u043C.` });
    }
    if (live.pim[u] >= 8 && live.pim[u] >= live.pim[o] + 4) {
      out.push({ id: "pim", tone: "warn", text: `${live.pim[u]} \u043C\u0438\u043D\u0443\u0442 \u0448\u0442\u0440\u0430\u0444\u0430. \u041C\u0435\u043D\u044C\u0448\u0435 \u0441\u0438\u043B\u043E\u0432\u044B\u0445 \u0432 \u0447\u0443\u0436\u043E\u0439 \u0437\u043E\u043D\u0435 \u2014 \u0430\u0433\u0440\u0435\u0441\u0441\u0438\u0432\u043D\u044B\u0439 \u0444\u043E\u0440\u0447\u0435\u043A \u043F\u0440\u043E\u0432\u043E\u0446\u0438\u0440\u0443\u0435\u0442 \u0443\u0434\u0430\u043B\u0435\u043D\u0438\u044F.`, action: h.tactics.forecheck === "aggressive" ? { kind: "forecheck", value: "balanced" } : void 0, actionLabel: h.tactics.forecheck === "aggressive" ? "\u0421\u0431\u0430\u043B\u0430\u043D\u0441\u0438\u0440\u043E\u0432\u0430\u043D\u043D\u044B\u0439 \u0444\u043E\u0440\u0447\u0435\u043A" : void 0 });
    }
    if (h.goalieId) {
      const g = live.goalies[h.goalieId];
      if (g && g.shotsAgainst >= 8) {
        const sv = g.saves / g.shotsAgainst;
        const backup = L.backupG ? P[L.backupG] : null;
        if (sv < 0.84 && backup && g.goalsAgainst >= 3) {
          out.push({ id: "g", tone: "bad", text: `${lastName2(P[h.goalieId])}: ${(sv * 100).toFixed(1)}% \u043E\u0442\u0440\u0430\u0436\u0451\u043D\u043D\u044B\u0445. ${lastName2(backup)} \u0433\u043E\u0442\u043E\u0432 (\u0441\u0432\u0435\u0436\u0435\u0441\u0442\u044C ${goalieFreshness(backup)}%) \u2014 \u0437\u0430\u043C\u0435\u043D\u0430 \u043C\u043E\u0436\u0435\u0442 \u0432\u0441\u0442\u0440\u044F\u0445\u043D\u0443\u0442\u044C \u043A\u043E\u043C\u0430\u043D\u0434\u0443.`, action: { kind: "goalie" }, actionLabel: `\u0412\u044B\u043F\u0443\u0441\u0442\u0438\u0442\u044C ${lastName2(backup)}` });
        } else if (sv >= 0.95 && g.shotsAgainst >= 12) out.push({ id: "g", tone: "good", text: `${lastName2(P[h.goalieId])} \u0432 \u0443\u0434\u0430\u0440\u0435: ${g.saves} \u0438\u0437 ${g.shotsAgainst}.` });
      }
    }
    if (h.period === 2 && diff >= 1 && !h.shortBench) {
      out.push({ id: "bench", tone: "warn", text: "\u0412\u0435\u0434\u0451\u043C \u043F\u0435\u0440\u0435\u0434 \u0442\u0440\u0435\u0442\u044C\u0438\u043C \u043F\u0435\u0440\u0438\u043E\u0434\u043E\u043C. \u041C\u043E\u0436\u043D\u043E \u0441\u043E\u043A\u0440\u0430\u0442\u0438\u0442\u044C \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0443 \u0434\u043E \u0442\u0440\u0451\u0445 \u0437\u0432\u0435\u043D\u044C\u0435\u0432 \u2014 \u043B\u0438\u0434\u0435\u0440\u044B \u043F\u043E\u043B\u0443\u0447\u0430\u0442 \u0431\u043E\u043B\u044C\u0448\u0435 \u0432\u0440\u0435\u043C\u0435\u043D\u0438, \u043D\u043E \u0431\u044B\u0441\u0442\u0440\u0435\u0435 \u0443\u0441\u0442\u0430\u043D\u0443\u0442.", action: { kind: "shortBench", value: true }, actionLabel: "\u0418\u0433\u0440\u0430\u0442\u044C \u0432 3 \u0437\u0432\u0435\u043D\u0430" });
    } else if (h.period === 2 && diff <= -2 && h.tactics.forecheck !== "aggressive") {
      out.push({ id: "bench", tone: "bad", text: `\u041F\u0440\u043E\u0438\u0433\u0440\u044B\u0432\u0430\u0435\u043C ${live.score[u]}:${live.score[o]}. \u0412 \u0442\u0440\u0435\u0442\u044C\u0435\u043C \u043F\u0435\u0440\u0438\u043E\u0434\u0435 \u043D\u0443\u0436\u0435\u043D \u043F\u0440\u0435\u0441\u0441\u0438\u043D\u0433 \u0438 \u0440\u0430\u043D\u043D\u0435\u0435 \u0441\u043D\u044F\u0442\u0438\u0435 \u0432\u0440\u0430\u0442\u0430\u0440\u044F.`, action: { kind: "forecheck", value: "aggressive" }, actionLabel: "\u041F\u0440\u0435\u0441\u0441\u0438\u043D\u0433" });
    }
    if (!out.length) out.push({ id: "ok", tone: "good", text: "\u0418\u0433\u0440\u0430 \u0438\u0434\u0451\u0442 \u043F\u043E \u043F\u043B\u0430\u043D\u0443 \u2014 \u0441\u0443\u0449\u0435\u0441\u0442\u0432\u0435\u043D\u043D\u044B\u0445 \u0437\u0430\u043C\u0435\u0447\u0430\u043D\u0438\u0439 \u043D\u0435\u0442." });
    return out.slice(0, 4);
  }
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

  // godot/runtime/live-coaching.ts
  function applyLiveInterventions(sim, step, state, game, initial, start, kind) {
    const actions = step.interventions ?? [];
    if (!Array.isArray(actions) || actions.length > 32) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0439 \u0436\u0443\u0440\u043D\u0430\u043B \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0445 \u0432\u043C\u0435\u0448\u0430\u0442\u0435\u043B\u044C\u0441\u0442\u0432");
    if (actions.length && kind === "so") throw new Error("\u0412\u043C\u0435\u0448\u0430\u0442\u0435\u043B\u044C\u0441\u0442\u0432\u043E \u0432\u043E \u0432\u0440\u0435\u043C\u044F \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u043E");
    let events = initial, previous = -1;
    const side = game.home === state.userTeamId ? 0 : 1, team = state.teams[state.userTeamId];
    for (const action of actions) {
      if (!action || typeof action !== "object" || !Number.isFinite(action.elapsed) || action.elapsed < 0 || action.elapsed < previous || !["press", "protect", "timeout"].includes(action.kind)) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u043E\u0435 \u0432\u043C\u0435\u0448\u0430\u0442\u0435\u043B\u044C\u0441\u0442\u0432\u043E");
      const at = start + action.elapsed;
      if (at >= sim.sec) throw new Error("\u041E\u0442\u0440\u0435\u0437\u043E\u043A \u0443\u0436\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D");
      let count = 0;
      while (count < events.length && events[count].sec <= at) count++;
      if (count === 0) throw new Error("\u0414\u043E\u0436\u0434\u0438\u0442\u0435\u0441\u044C \u043D\u0430\u0447\u0430\u043B\u0430 \u043E\u0442\u0440\u0435\u0437\u043A\u0430");
      if (kind === "ot" && events.slice(0, count).some((e) => e.type === "goal")) throw new Error("\u041E\u0432\u0435\u0440\u0442\u0430\u0439\u043C \u0443\u0436\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D \u0433\u043E\u043B\u043E\u043C");
      const revealed = events.slice(0, count);
      const updated = sim.replanLivePeriod(revealed, at, state.userTeamId, () => {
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

  // godot/runtime/live-coaching-v3.ts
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
  function applyLiveInterventions2(sim, step, state, game, initial, start, kind) {
    const actions = step.interventions ?? [];
    if (!Array.isArray(actions) || actions.length > 32) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0439 \u0436\u0443\u0440\u043D\u0430\u043B \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0445 \u0432\u043C\u0435\u0448\u0430\u0442\u0435\u043B\u044C\u0441\u0442\u0432");
    if (actions.length && kind === "so") throw new Error("\u0412\u043C\u0435\u0448\u0430\u0442\u0435\u043B\u044C\u0441\u0442\u0432\u043E \u0432\u043E \u0432\u0440\u0435\u043C\u044F \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u043E");
    let events = initial, previous = -1;
    const side = game.home === state.userTeamId ? 0 : 1, team = state.teams[state.userTeamId];
    for (const action of actions) {
      if (!action || typeof action !== "object" || !Number.isFinite(action.elapsed) || action.elapsed < 0 || action.elapsed < previous || !["press", "protect", "timeout", "fore_balanced", "fore_aggressive", "fore_trap", "style_balanced", "style_shoot", "style_cycle", "bench_short", "bench_full", "pull", "return", "goalie"].includes(action.kind)) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u043E\u0435 \u0432\u043C\u0435\u0448\u0430\u0442\u0435\u043B\u044C\u0441\u0442\u0432\u043E");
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

  // godot/runtime/live-coaching-v4.ts
  var pullNote2 = (team) => `\u26A1 \u041F\u0423\u0421\u0422\u042B\u0415 \u0412\u041E\u0420\u041E\u0422\u0410! \xAB${team.short}\xBB \u043C\u0435\u043D\u044F\u0435\u0442 \u0432\u0440\u0430\u0442\u0430\u0440\u044F \u043D\u0430 \u0448\u0435\u0441\u0442\u043E\u0433\u043E \u043F\u043E\u043B\u0435\u0432\u043E\u0433\u043E \u0438\u0433\u0440\u043E\u043A\u0430!`;
  var returnNote2 = (team) => `\u0412\u0440\u0430\u0442\u0430\u0440\u044C \xAB${team.short}\xBB \u0432\u043E\u0437\u0432\u0440\u0430\u0449\u0430\u0435\u0442\u0441\u044F \u0432 \u0432\u043E\u0440\u043E\u0442\u0430.`;
  function manualEmptyStates2(step, events, state, game) {
    let empty = !!step.emptyNet;
    const team = state.teams[state.userTeamId], side = game.home === state.userTeamId ? 0 : 1;
    return events.map((e) => {
      if (empty && e.type === "goal" && e.team === state.userTeamId && e.score && e.score[side] >= e.score[1 - side]) empty = false;
      if (e.type === "info" && e.team === state.userTeamId && e.text === pullNote2(team)) empty = true;
      else if (e.type === "info" && e.team === state.userTeamId && e.text === returnNote2(team)) empty = false;
      return empty;
    });
  }
  function applyLiveInterventions3(sim, step, state, game, initial, start, kind) {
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
      const revealed = events.slice(0, count), states = manualEmptyStates2(step, revealed, state, game), empty = states.length ? states[states.length - 1] : !!step.emptyNet;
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
          return on ? pullNote2(team) : returnNote2(team);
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

  // godot/runtime/match-timeline.ts
  function prepare(input, adviceOnly = false, statsOnly = false) {
    const state = JSON.parse(input), j = state.godotMatch;
    if (!j || state.phase === "offseason" || !Array.isArray(j.steps) || j.steps.length < 1 || j.steps.length > 34) throw new Error("\u041D\u0435\u0442 \u0441\u044B\u0433\u0440\u0430\u043D\u043D\u043E\u0433\u043E \u043F\u0435\u0440\u0438\u043E\u0434\u0430");
    if (adviceOnly && (j.revealPending || !["playing", "ot"].includes(j.view?.status))) throw new Error("\u0421\u043E\u0432\u0435\u0442\u044B \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B \u0442\u043E\u043B\u044C\u043A\u043E \u043F\u043E\u0441\u043B\u0435 \u043F\u0440\u043E\u0441\u043C\u043E\u0442\u0440\u0430 \u043F\u0435\u0440\u0438\u043E\u0434\u0430");
    if (adviceOnly && statsOnly) throw new Error("\u041D\u0435\u0441\u043E\u0432\u043C\u0435\u0441\u0442\u0438\u043C\u044B\u0435 \u0440\u0435\u0436\u0438\u043C\u044B \u043F\u0440\u043E\u0441\u043C\u043E\u0442\u0440\u0430");
    if (statsOnly && (j.revealPending || !["playing", "ot", "so", "done"].includes(j.view?.status))) throw new Error("\u0421\u0442\u0430\u0442\u0438\u0441\u0442\u0438\u043A\u0430 \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u0430 \u0442\u043E\u043B\u044C\u043A\u043E \u043F\u043E\u0441\u043B\u0435 \u043F\u0440\u043E\u0441\u043C\u043E\u0442\u0440\u0430 \u043E\u0442\u0440\u0435\u0437\u043A\u0430");
    const summary = adviceOnly || statsOnly;
    const game = (state.schedule[state.day] ?? []).find((g) => g.id === j.gameId && !g.played && (g.home === state.userTeamId || g.away === state.userTeamId));
    if (!game) throw new Error("\u041C\u0430\u0442\u0447 \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D");
    let rng = j.seed >>> 0;
    const random = Math.random, now = Date.now;
    Math.random = () => {
      rng = Math.imul(rng, 1664525) + 1013904223 >>> 0;
      return rng / 4294967296;
    };
    Date.now = () => j.now;
    try {
      const sim = makeUserSim(state, game).sim, side = game.home === state.userTeamId ? 0 : 1;
      if (j.version >= 5) installLiveSnapshots(sim);
      const atEvent = /* @__PURE__ */ new WeakMap(), raw = sim, push = raw.push;
      const bench = () => ({ lineup: cloneLineup(sim.team(side).lineup), backupAvailable: !!sim.team(side).lineup.backupG && !!state.players[sim.team(side).lineup.backupG] && !isUnavailable(state.players[sim.team(side).lineup.backupG], state.phase), goalie: sim.goalies[side], timeoutUsed: sim.timeoutUsed[side], forecheck: sim.tactics[side].forecheck, style: sim.tactics[side].style, shortBench: sim.shortBench[side] });
      if (!summary) raw.push = function(...args) {
        const count = this.events.length;
        push.apply(this, args);
        if (this.events.length > count) atEvent.set(this.events[this.events.length - 1], bench());
      };
      let start = 0, end = 0, before = [0, 0], events = [], kind = "", liveBefore, liveAfter = [], benchBefore, benchAfter = [], shotsBefore = [], shotsAfter = [];
      for (const step of j.steps) {
        if (!step || typeof step !== "object" || sim.status === "done" || !["balanced", "aggressive", "trap"].includes(step.forecheck) || !["balanced", "shoot", "cycle"].includes(step.style) || !["normal", "early", "never"].includes(step.pullGoalie) || typeof step.shortBench !== "boolean" || typeof step.emptyNet !== "boolean" || typeof step.timeout !== "boolean" || typeof step.swapGoalie !== "boolean") throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0440\u0435\u0448\u0435\u043D\u0438\u0435 \u043D\u0430 \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0435");
        start = sim.sec;
        before = [...sim.score];
        kind = sim.status;
        if (j.version >= 6) applyIntermissionPP(sim, step, state, side);
        if (j.version >= 7) applyIntermissionSwap(sim, step, state, side);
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
        if (!adviceOnly) benchBefore = bench();
        const live = summary ? null : foldEvents(sim.events, game.home);
        const visible = () => JSON.parse(JSON.stringify({ score: live.score, shots: live.shots, xg: live.xg, dangerShots: live.dangerShots, hits: live.hits, pim: live.pim, ppGoals: live.ppGoals, ppChances: live.ppChances, periods: live.periods, goalies: live.goalies, penUntil: live.penUntil, box: live.box }));
        if (!summary) {
          liveBefore = visible();
          shotsBefore = [...live.shotMap];
        }
        if (sim.status === "so") {
          const candidates = sim.shootoutCandidates(side), selected = step.shooters ?? [];
          if (!Array.isArray(selected) || selected.length > 3 || new Set(selected).size !== selected.length || selected.some((id) => !candidates.includes(id))) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u0438\u0441\u043F\u043E\u043B\u043D\u0438\u0442\u0435\u043B\u0438 \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432");
          const order = [...selected];
          for (const id of candidates) if (order.length < 3 && !order.includes(id)) order.push(id);
          sim.soOrder[side] = order;
          events = sim.simShootout();
        } else if (sim.status === "ot") events = sim.simOT();
        else events = sim.simPeriod();
        events = (j.version >= 4 ? applyLiveInterventions3 : j.version === 3 ? applyLiveInterventions2 : applyLiveInterventions)(sim, step, state, game, events, start, kind);
        end = sim.sec;
        if (!summary) {
          shotsAfter = [];
          liveAfter = events.map((e) => {
            const count = live.shotMap.length;
            applyEvent(live, e, game.home);
            shotsAfter.push(live.shotMap.length > count ? live.shotMap[live.shotMap.length - 1] : null);
            return visible();
          });
          let last = JSON.stringify(benchBefore);
          benchAfter = events.map((e) => {
            const b = atEvent.get(e);
            if (!b) throw new Error("\u041D\u0435\u0442 \u0441\u043E\u0441\u0442\u043E\u044F\u043D\u0438\u044F \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0438 \u0434\u043B\u044F \u0441\u043E\u0431\u044B\u0442\u0438\u044F");
            const key2 = JSON.stringify(b);
            if (key2 === last) return null;
            last = key2;
            return b;
          });
        }
      }
      const view = { gameId: game.id, home: game.home, away: game.away, period: sim.period, status: sim.status, score: sim.score, shots: sim.shots, stats: sim.stats, periodScores: sim.periodScores, goalie: sim.goalies[side], backup: sim.team(side).lineup.backupG, timeoutUsed: sim.timeoutUsed[side], tactics: sim.tactics[side], shortBench: sim.shortBench[side], emptyNet: sim.forceEmptyNet[side], shootoutCandidates: sim.status === "so" ? sim.shootoutCandidates(side) : [], events: sim.events.filter((e) => ["goal", "penalty", "so_goal", "so_miss", "period_start", "period_end", "info"].includes(e.type)).slice(-60) };
      const randomAfter = rng;
      if (summary) {
        const matchLive = foldEvents(sim.events, game.home), periodLive = foldEvents(events, game.home);
        periodLive.score = [sim.score[0] - before[0], sim.score[1] - before[1]];
        const selectStats = (l) => ({ score: l.score, shots: l.shots, xg: l.xg, dangerShots: l.dangerShots, ppGoals: l.ppGoals, ppChances: l.ppChances, pim: l.pim, hits: l.hits, goalies: l.goalies });
        const notable = (list) => list.filter((e) => e.type === "goal" || e.type === "penalty").map((e) => ({ type: e.type, period: e.period, time: e.time, team: e.team, player: e.player, players: e.players, strength: e.strength, pim: e.pim, text: e.text, score: e.score }));
        const history = sim.events.filter((e) => typeof e.text === "string" && e.text.length > 0).map((e) => ({ type: e.type, period: e.period, time: e.time, team: e.team, round: e.round, text: e.text, ...kind === "so" && e.period === sim.period ? { shootout: true } : {} }));
        const breakStats = { period: selectStats(periodLive), match: selectStats(matchLive), periodEvents: notable(events), matchEvents: notable(sim.events), history, shotMap: matchLive.shotMap };
        if (statsOnly) return JSON.stringify({ view, randomAfter, breakStats, kind });
        const advice = intermissionHints({ live: matchLive, userIdx: side, faceoffs: [0, 0], lineup: sim.team(side).lineup, P: state.players, tactics: sim.tactics[side], period: sim.period, goalieId: sim.goalies[side], shortBench: sim.shortBench[side] });
        const backup = sim.team(side).lineup.backupG;
        const backupAvailable = !!backup && !!state.players[backup] && !isUnavailable(state.players[backup], state.phase);
        const pp = advice.find((h) => h.action?.kind === "pp")?.action;
        const ppAvailable = j.version >= 6 && pp?.kind === "pp" && validIntermissionPP(sim, { a: pp.a, b: pp.b }, state, side);
        const ppPairs = j.version >= 6 ? sim.team(side).lineup.pp2.flatMap((a) => sim.team(side).lineup.pp1.map((b) => ({ a, b })).filter((p) => validIntermissionPP(sim, p, state, side))) : [];
        const ppOptions = { second: [...new Set(ppPairs.map((p) => p.a))], first: [...new Set(ppPairs.map((p) => p.b))] };
        const L = sim.team(side).lineup, skaters = [...L.F.flat(), ...L.D.flat(), L.u20F, L.u20D].filter((id) => !!id);
        const swapOptions = j.version >= 7 ? [...new Set(skaters.filter((a) => skaters.some((b) => validIntermissionSwap(sim, { a, b }, state, side))))] : [];
        const swapPositions = /* @__PURE__ */ Object.create(null);
        L.F.forEach((line, i) => line.forEach((id, k) => {
          if (id && swapOptions.includes(id)) swapPositions[id] = `\u0417\u0432\u0435\u043D\u043E ${i + 1} \xB7 \u043C\u0435\u0441\u0442\u043E ${k + 1}`;
        }));
        L.D.forEach((pair2, i) => pair2.forEach((id, k) => {
          if (id && swapOptions.includes(id)) swapPositions[id] = `\u041F\u0430\u0440\u0430 ${i + 1} \xB7 \u043C\u0435\u0441\u0442\u043E ${k + 1}`;
        }));
        if (L.u20F && swapOptions.includes(L.u20F)) swapPositions[L.u20F] = "13-\u0439 \u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u0439 U20";
        if (L.u20D && swapOptions.includes(L.u20D)) swapPositions[L.u20D] = "7-\u0439 \u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A U20";
        const suggestion = advice.find((h) => h.action?.kind === "swap")?.action;
        const swapAvailable = j.version >= 7 && suggestion?.kind === "swap" && validIntermissionSwap(sim, { a: suggestion.a, b: suggestion.b }, state, side);
        return JSON.stringify({ view, randomAfter, advice, backupAvailable, breakStats, ...j.version >= 6 ? { ppAvailable: !!ppAvailable, ppOptions } : {}, ...j.version >= 7 ? { swapAvailable: !!swapAvailable, swapOptions, swapPositions } : {} });
      }
      const timeline = kind === "so" ? [] : buildRinkTimeline(events, state.teams[game.home], state.teams[game.away], state.players, start, end);
      const blockDuration = kind === "so" ? 0 : blockLen(kind === "ot" ? game.kind === "playoff" ? "ot5" : "ot3" : "reg");
      const manualEmpty = j.version >= 3 ? { before: !!j.steps[j.steps.length - 1].emptyNet, after: manualEmptyStates(j.steps[j.steps.length - 1], events, state, game) } : void 0;
      return JSON.stringify({ view, randomAfter, start, end, before, kind, events, timeline, liveBefore, liveAfter, shotsBefore, shotsAfter, benchBefore, benchAfter, blockDuration, ...manualEmpty ? { manualEmpty } : {}, ...j.version >= 4 ? { benchLineup: sim.team(side).lineup } : {} });
    } finally {
      Math.random = random;
      Date.now = now;
    }
  }
  return __toCommonJS(match_timeline_exports);
})();
