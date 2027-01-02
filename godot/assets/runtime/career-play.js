"use strict";
var HockeyCareerPlay = (() => {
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

  // godot/runtime/career-play.ts
  var career_play_exports = {};
  __export(career_play_exports, {
    compactClip: () => compactClip,
    createCareerMatch: () => createCareerMatch
  });

  // src/game/hockeyIQ.ts
  var unit = (x) => Math.max(0, Math.min(1, Number.isFinite(x) ? x : 1));
  function fatigueExecution(energy) {
    const tired = (1 - unit(energy)) ** 2;
    return { reaction: 1 + 0.65 * tired, passError: 1 + 0.8 * tired, shotError: 1 + 0.6 * tired };
  }
  function roleDecisions(role) {
    return {
      shot: role === "sniper" ? 1.22 : role === "dangler" ? 0.9 : role === "stayHome" ? 0.78 : 1,
      pass: role === "dangler" || role === "twoWay" ? 0.85 : role === "sniper" ? 1.12 : 1,
      netFront: role === "power" ? -3 : role === "sniper" ? -0.8 : 0,
      slot: role === "sniper" ? -2.5 : role === "dangler" ? -0.8 : 0
    };
  }
  function supportRoleCost(role, x, y) {
    const r = roleDecisions(role);
    return x > 52 && Math.abs(y - 15) < 3 ? r.netFront : x > 45 && x < 52 && Math.abs(y - 15) < 6 ? r.slot : 0;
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
    const sk2 = p.skills;
    for (const k in w) s += (sk2[k] ?? 65) * w[k];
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
  function unitUnderstanding(ids, games, practice) {
    if (ids.length !== 2 && ids.length !== 3) return 0;
    const key = unitChemKey(ids);
    if (!key || new Set(ids).size !== ids.length) return 0;
    return clamp(((games?.[key] ?? 0) + (practice?.[key] ?? 0) * 0.5) / 12, 0, 1);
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
  function hexLuminance(hex) {
    const c = (hex || "").trim().replace("#", "");
    if (c.length !== 6) return 128;
    const r = parseInt(c.slice(0, 2), 16);
    const g = parseInt(c.slice(2, 4), 16);
    const b = parseInt(c.slice(4, 6), 16);
    if (Number.isNaN(r) || Number.isNaN(g) || Number.isNaN(b)) return 128;
    return 0.299 * r + 0.587 * g + 0.114 * b;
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

  // src/game/board.ts
  var GOAL_LEVEL = { top10: 1, playoffs: 2, round2: 3, semis: 4 };
  function evaluateBoard(state, r) {
    const b = state.board;
    const level = r.madePlayoffs ? 2 + r.roundsWon : r.place <= 10 ? 1 : 0;
    const need = GOAL_LEVEL[b.goal];
    const verdict = level > need ? "exceeded" : level === need ? "met" : "failed";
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

  // src/game/medical.ts
  var LTIR_MIN_DAYS = 14;
  var PLAY_THROUGH_MAX_DAYS = 6;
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
  function isLtirCapExempt(p) {
    return !!(p && p.inLtir);
  }
  function medicalDurationMult(level = 1) {
    const lv = Math.max(1, Math.min(5, level));
    return [1, 0.92, 0.85, 0.78, 0.72][lv - 1];
  }
  function medicalRiskMult(level = 1) {
    const lv = Math.max(1, Math.min(5, level));
    return [1, 0.94, 0.88, 0.83, 0.78][lv - 1];
  }
  function medicalGoalieRestRecovery(level = 1) {
    const lv = Math.max(1, Math.min(5, level));
    return [11, 12, 14, 15, 17][lv - 1];
  }
  function academyXpMult(level = 1) {
    const lv = Math.max(1, Math.min(5, level));
    return [1, 1.08, 1.16, 1.24, 1.32][lv - 1];
  }
  function scoutingMaxSpread(level = 1) {
    const lv = Math.max(1, Math.min(5, level));
    return [5, 4, 3, 2, 1][lv - 1];
  }
  function computeHomeGateRevenue(arenaLevel = 1, isPlayoff = false, isWeekend = false, awayPoints = 0) {
    const lv = Math.max(1, Math.min(5, arenaLevel));
    const base = [42e5, 54e5, 68e5, 83e5, 1e7][lv - 1];
    const wkMult = isWeekend ? 1.15 : 1;
    const poMult = isPlayoff ? 1.55 : 1;
    const marquee = awayPoints >= 60 ? 6e5 : 0;
    return Math.round((base + marquee) * wkMult * poMult / 1e5) * 1e5;
  }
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
      const names = cfg?.teams && cfg.teams.length >= 4 ? cfg.teams.slice(0, 4) : ["KHL BLR Stars", "KHL RUS Stars", "KHL World Stars", "KHL U23 Stars"];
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
      const teams = names.map((name) => {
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

  // src/game/contracts.ts
  var maxYears = (age) => age >= 35 ? 1 : age >= 32 ? 2 : age >= 30 ? 3 : 5;

  // src/game/negotiation.ts
  function checkPromises(state) {
    const t = state.teams[state.userTeamId];
    const out = [];
    if (!t) return out;
    const L2 = t.lineup;
    const top = new Set([...L2.F[0] ?? [], ...L2.F[1] ?? [], ...L2.D[0] ?? [], ...L2.D[1] ?? [], L2.starterG].filter((x) => !!x));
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
  var starOf = (p) => Math.max(0, Math.min(1, ((p?.overall ?? 70) - 72) / 13));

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
      const L2 = this.team(i).lineup;
      const n = kind === "pp" ? 5 : 4;
      const primary = kind === "pp" ? L2.pp1 : L2.pk1;
      const secondary = kind === "pp" ? L2.pp2 : L2.pk2;
      const chosen = this.unitIdx[i] % 2 === 1 && secondary.length >= n ? secondary : primary;
      const out = [];
      for (const id of chosen) if (id && this.P[id] && !isGoalie(this.P[id]) && !out.includes(id)) out.push(id);
      const fb = [...L2.F[0] ?? [], ...L2.F[1] ?? [], ...L2.D[0] ?? [], ...L2.D[1] ?? [], ...L2.F[2] ?? []];
      for (const id of fb) {
        if (out.length >= n) break;
        if (id && this.P[id] && !isGoalie(this.P[id]) && !out.includes(id)) out.push(id);
      }
      while (out.length < n) out.push(null);
      return out;
    }
    onIce(i, li, mode, useU20 = 0, n = 5) {
      const L2 = this.team(i).lineup;
      const F = L2.F[li] ?? [null, null, null];
      const D = L2.D[li % 3] ?? [null, null];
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
          const f0 = L2.F[0] ?? [];
          const d0 = L2.D[0] ?? [];
          return [f0[0] ?? null, f0[1] ?? null, d0[0] ?? null];
        }
        default: {
          const out = [F[0] ?? null, F[1] ?? null, F[2] ?? null, D[0] ?? null, D[1] ?? null];
          if (mode === "ev" && useU20 & 1 && L2.u20F && this.P[L2.u20F] && !out.includes(L2.u20F)) out[useU20 >> 2 & 3] = L2.u20F;
          if (mode === "ev" && useU20 & 2 && L2.u20D && this.P[L2.u20D] && !out.includes(L2.u20D)) out[3 + (useU20 >> 4 & 1)] = L2.u20D;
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
      const L2 = this.team(i).lineup;
      const out = ids.map((id) => ok(id) ? id : null);
      const used = new Set(out.filter((id) => !!id));
      const dPool = [...L2.D.flat(), L2.u20D ?? null];
      const fPool = [...L2.F.flat(), L2.u20F ?? null];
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
      const L2 = T.lineup;
      const cf = calcForwardChemistry(L2.F[li], this.P, T.chemGP, T.chemPractice).score;
      const cd = calcDefenseChemistry(L2.D[li % 3], this.P, T.chemGP, T.chemPractice).score;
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
      const L2 = this.team(i).lineup;
      const ids = skatersOf([...L2.F.flat(), ...L2.D.flat(), L2.u20F ?? null, L2.u20D ?? null], this.P).filter((id) => !this.P[id].injury || this.P[id].playingThroughInjury);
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
  function honoured(pr, L2, dressed, goalie, p) {
    const id = pr.playerId;
    const inF = (k) => k.some((i) => (L2.F[i] ?? []).includes(id));
    const inD = (k) => k.some((i) => (L2.D[i] ?? []).includes(id));
    switch (pr.kind) {
      case "role":
        return isGoalie(p) ? goalie === id : isDefense(p) ? inD([0, 1]) : inF([0, 1]);
      case "pp":
        return [...L2.pp1 ?? [], ...L2.pp2 ?? []].includes(id);
      case "starts":
        return goalie === id;
      case "dress":
        return dressed.has(id);
      case "rest":
      case "scratch":
        return !dressed.has(id);
      case "linemate": {
        const o = pr.otherId;
        return !!o && [...L2.F, ...L2.D].some((u) => u.includes(id) && u.includes(o));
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
    const L2 = state.teams[U].lineup;
    for (const pr of state.roomPromises) {
      const p = state.players[pr.playerId];
      if (!p || pr.target <= 0 || p.teamId !== U || p.injury && pr.kind !== "rest" && pr.kind !== "scratch") continue;
      pr.played++;
      if (honoured(pr, L2, dressed, goalie, p)) pr.hits++;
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
    const T = s.teams[s.userTeamId], P = s.players, L2 = T.lineup;
    const all = T.players.map((id) => P[id]).filter(Boolean);
    const mine = all.filter((p) => !p.inVhl), vhl = all.filter((p) => p.inVhl);
    const healthy = mine.filter((p) => !p.injury);
    const dressed = new Set([...L2.F.flat(), ...L2.D.flat(), L2.starterG, L2.backupG].filter(Boolean));
    let last = null;
    for (let d = s.day - 1; d >= Math.max(0, s.day - 4) && !last; d--) {
      const g = (s.schedule[d] ?? []).find((x) => x.played && x.result && (x.home === T.id || x.away === T.id));
      if (g?.result) {
        const home = g.home === T.id, r = g.result;
        last = { won: home ? r.homeScore > r.awayScore : r.awayScore > r.homeScore, res: r, dressed: new Set(home ? r.homeDressed : r.awayDressed), opp: s.teams[home ? g.away : g.home] };
      }
    }
    const sk2 = mine.filter((p) => !isGoalie(p)).sort((a, b) => b.overall - a.overall);
    return {
      s,
      T,
      P,
      L: L2,
      mine,
      vhl,
      healthy,
      dressed,
      last,
      skRank: new Map(sk2.map((p, i) => [p.id, i])),
      fwdTop: new Set(L2.F.slice(0, 2).flat().filter(Boolean)),
      dTop: new Set(L2.D.slice(0, 2).flat().filter(Boolean)),
      pp: new Set([...L2.pp1 ?? [], ...L2.pp2 ?? []].filter(Boolean)),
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
  var fanGateMult = (fans = 60) => 0.88 + clamp(fans, 0, 100) * 2e-3;
  function __godotResetPressSeq() {
    pressSeq = 1;
  }

  // src/game/cap.ts
  var CAP_GRACE_DAYS = 7;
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
  function playerIceRole(L2, id, inVhl = false) {
    if (inVhl) return "vhl";
    if (L2.starterG === id) return "top";
    if ((L2.F[0] ?? []).includes(id) || (L2.F[1] ?? []).includes(id) || (L2.D[0] ?? []).includes(id) || (L2.D[1] ?? []).includes(id) || L2.pp1.includes(id)) {
      return "top";
    }
    if ((L2.F[2] ?? []).includes(id) || (L2.F[3] ?? []).includes(id) || (L2.D[2] ?? []).includes(id) || L2.backupG === id || L2.u20F === id || L2.u20D === id) {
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
          const sk2 = p.skills;
          const k1 = pickWeightedSkill(p, plan.weights);
          const capSkill = Math.min(99, Math.max(p.potential + 3, (sk2[k1] ?? 65) + 1));
          sk2[k1] = clamp((sk2[k1] ?? 65) + 1, 30, capSkill);
          p.seasonGrowth ?? (p.seasonGrowth = {});
          p.seasonGrowth[k1] = (p.seasonGrowth[k1] ?? 0) + 1;
          if (gap >= 4 || plan.id === "intensive") {
            const k2 = pickWeightedSkill(p, plan.weights);
            sk2[k2] = clamp((sk2[k2] ?? 65) + 1, 30, Math.min(99, p.potential + 4));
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
    const sk2 = p.skills;
    const keys = isGoalie(p) ? GOALIE_KEYS : SKATER_KEYS;
    const avgWeight = keys.reduce((s, k) => s + (plan.weights[k] ?? 1), 0) / keys.length;
    for (const k of keys) {
      const v = sk2[k];
      if (v === void 0) continue;
      const wRatio = wasYouth && d > 0 ? (plan.weights[k] ?? 1) / Math.max(0.1, avgWeight) : 1;
      const delta = Math.round(d * wRatio + (Math.random() * 2 - 1));
      sk2[k] = clamp(v + delta, 30, 99);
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

  // src/game/ai.ts
  var byOvr = (a, b) => b.overall - a.overall || a.age - b.age;
  var groupOf = (p) => isGoalie(p) ? "G" : isDefense(p) ? "D" : "F";
  function buildSpecialUnits(L2, P) {
    const dressed = [...L2.F.flat(), ...L2.D.flat()].filter((x) => !!x && !!P[x] && !isGoalie(P[x]));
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
    const L2 = emptyLineup();
    for (let i = 0; i < 4; i++) L2.F[i] = [take("C"), take("LW"), take("RW")];
    for (let i = 0; i < 3; i++) {
      const d0 = D[2 * i]?.id ?? null;
      const d1 = D[2 * i + 1]?.id ?? null;
      if (d0) used.add(d0);
      if (d1) used.add(d1);
      L2.D[i] = [d0, d1];
    }
    Object.assign(L2, buildSpecialUnits(L2, P));
    L2.starterG = G[0]?.id ?? null;
    L2.backupG = G[1]?.id ?? null;
    L2.u20F = F.filter((p) => !used.has(p.id) && isU20ForwardLimiter(p)).sort(byOvr)[0]?.id ?? null;
    L2.u20D = D.filter((p) => !used.has(p.id) && isU20DefenseLimiter(p)).sort(byOvr)[0]?.id ?? null;
    return L2;
  }
  function sanitizeLineup(L2, ids, P, opts) {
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
    out.starterG = pickGoalie([L2.starterG, L2.backupG]);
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
    for (let i = 0; i < 4; i++) out.F[i] = [slot(L2.F[i]?.[0], "C"), slot(L2.F[i]?.[1], "LW"), slot(L2.F[i]?.[2], "RW")];
    for (let i = 0; i < 3; i++) out.D[i] = [slot(L2.D[i]?.[0], "D"), slot(L2.D[i]?.[1], "D")];
    out.backupG = pickGoalie([L2.backupG]);
    const dressed = new Set([...out.F.flat(), ...out.D.flat()].filter((x) => !!x));
    const df = [...dressed].filter((id) => isForward(P[id]));
    const dd = [...dressed].filter((id) => isDefense(P[id]));
    const fAtt = [...df].sort((a, b) => attackRating(P[b]) - attackRating(P[a]));
    const dAtt = [...dd].sort((a, b) => attackRating(P[b]) - attackRating(P[a]));
    const fDef = [...dressed].filter((id) => isForward(P[id])).sort((a, b) => defenseRating(P[b]) - defenseRating(P[a]));
    const dDef = [...dressed].filter((id) => isDefense(P[id])).sort((a, b) => defenseRating(P[b]) - defenseRating(P[a]));
    const unit2 = (u, n, fb, reserved = /* @__PURE__ */ new Set()) => {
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
    out.pp1 = unit2(L2.pp1, 5, [...fAtt, ...dAtt]);
    const ppUsed = new Set(out.pp1.filter((x) => !!x));
    out.pp2 = unit2(L2.pp2, 5, [...fAtt.slice(3), ...dAtt.slice(2), ...fAtt, ...dAtt], ppUsed);
    out.pk1 = unit2(L2.pk1, 4, [...fDef, ...dDef]);
    const pkUsed = new Set(out.pk1.filter((x) => !!x));
    out.pk2 = unit2(L2.pk2, 4, [...fDef.slice(2), ...dDef.slice(2), ...fDef, ...dDef], pkUsed);
    if (L2.u20F && ok(L2.u20F) && !used.has(L2.u20F) && isU20ForwardLimiter(P[L2.u20F])) {
      out.u20F = L2.u20F;
      used.add(L2.u20F);
    } else {
      out.u20F = F.find((p) => !used.has(p.id) && isU20ForwardLimiter(p))?.id ?? null;
      if (out.u20F) used.add(out.u20F);
    }
    if (L2.u20D && ok(L2.u20D) && !used.has(L2.u20D) && isU20DefenseLimiter(P[L2.u20D])) {
      out.u20D = L2.u20D;
      used.add(L2.u20D);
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
  function restTiredStarter(L2, P) {
    if (!L2.starterG || !L2.backupG) return false;
    const s = P[L2.starterG], b = P[L2.backupG];
    if (!s || !b || b.injury) return false;
    const sf = goalieFreshness(s), bf = goalieFreshness(b);
    return sf < 60 && bf >= sf + 15 && b.overall >= s.overall - 12;
  }
  function prepareLineup(state, teamId) {
    const t = state.teams[teamId];
    const opts = lineupConstraintsFor(state, teamId);
    if (teamId === state.userTeamId) {
      const L3 = sanitizeLineup(t.lineup, t.players, state.players, opts);
      if (t.tactics?.autoGoalie !== false && restTiredStarter(L3, state.players)) return { ...L3, starterG: L3.backupG, backupG: L3.starterG };
      return L3;
    }
    const L2 = autoLineup(t.players, state.players, opts);
    if (L2.starterG && L2.backupG) {
      const s = state.players[L2.starterG];
      const b = state.players[L2.backupG];
      const sFresh = goalieFreshness(s);
      const bFresh = goalieFreshness(b);
      if (sFresh < 64 && bFresh >= sFresh + 12 || b.overall >= s.overall - 7 && Math.random() < 0.24) {
        L2.starterG = L2.backupG;
        L2.backupG = s.id;
      }
    }
    t.lineup = L2;
    return L2;
  }
  var GROUPS = ["F", "D", "G"];
  var GROUP_ACC = { F: "\u043D\u0430\u043F\u0430\u0434\u0435\u043D\u0438\u0435", D: "\u043E\u0431\u043E\u0440\u043E\u043D\u0443", G: "\u0432\u0440\u0430\u0442\u0430\u0440\u0441\u043A\u0443\u044E \u043B\u0438\u043D\u0438\u044E" };
  var GROUP_ONE = { F: "\u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0435\u0433\u043E", D: "\u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A\u0430", G: "\u0432\u0440\u0430\u0442\u0430\u0440\u044F" };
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
    const L2 = league(state);
    if (L2.teams[teamId]) return L2.teams[teamId];
    const t = state.teams[teamId];
    const P = state.players;
    const need = {};
    const counts = {};
    const worst = {};
    for (const g of GROUPS) {
      const d = dressedOvr(state, teamId, g);
      need[g] = L2.avg[g] - avgOf(d);
      worst[g] = d[d.length - 1];
      counts[g] = t.players.filter((id) => groupOf(P[id]) === g).length;
    }
    const sk2 = t.players.map((id) => P[id]).filter(isSkater).sort(byOvr);
    const go = t.players.map((id) => P[id]).filter(isGoalie).sort(byOvr);
    const franchise = /* @__PURE__ */ new Set([...sk2.slice(0, 2).map((p) => p.id), ...go.slice(0, 1).map((p) => p.id)]);
    const n = state.teamOrder.length;
    const progress = state.phase === "season" ? state.day / Math.max(1, regularDays(state)) : 0;
    let mode;
    if (state.phase !== "season" || progress < 0.15) {
      const r = L2.strengthRank[teamId] / n;
      mode = r <= 0.34 ? "contend" : r >= 0.7 ? "rebuild" : "middle";
    } else {
      const conf = state.teamOrder.filter((id) => state.teams[id].conference === t.conference);
      const place = 1 + conf.filter((id) => id !== teamId && state.teams[id].record.points > t.record.points).length;
      mode = place <= 5 ? "contend" : place >= Math.min(10, conf.length - 2) ? "rebuild" : "middle";
    }
    return L2.teams[teamId] = { mode, need, counts, worst, franchise };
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
      if (groupOf(p) !== g || p.injury || p.contract.years <= 0 || p.tradeFlag === "keep" || p.nmc && p.morale >= 52) return false;
      if (ct.franchise.has(p.id) && p.tradeFlag !== "block") return false;
      if (p.overall < cf.worst[g] + 2) return false;
      if (cf.mode === "rebuild" && p.age > 27) return false;
      if (cf.mode === "contend" && p.age <= 21 && p.overall < cf.worst[g] + 4) return false;
      return true;
    });
    const X = weightedPick(targets, (p) => (p.tradeFlag === "block" ? 5 : 1) * (1 + (p.overall - cf.worst[g]) / 8));
    if (!X) return null;
    const vx = tradeValue(X);
    const spare = F.players.map((id) => P[id]).filter((p) => !p.injury && !(p.nmc && p.morale >= 52) && p.contract.years > 0 && !cf.franchise.has(p.id) && groupOf(p) !== g && cf.counts[groupOf(p)] > MIN_ROSTER[groupOf(p)]);
    const fit = (p) => {
      let s = clamp(ct.need[groupOf(p)] / 4, -1, 1) * 0.06;
      s += Math.min(3, cf.counts[groupOf(p)] - MIN_ROSTER[groupOf(p)]) * 0.01;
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
    if (block.length) targets = block.filter((p) => cf.need[groupOf(p)] > -2.5 || p.overall >= cf.worst[groupOf(p)] + 2);
    else {
      if (!hasWants(wants)) return null;
      targets = U.players.map((id) => P[id]).filter((p) => p && available(p) && p.tradeFlag !== "keep" && !cu.franchise.has(p.id) && cf.need[groupOf(p)] > 0.3 && p.overall >= cf.worst[groupOf(p)] + 2);
    }
    const X = weightedPick(targets, (p) => valueFor(cf, p) * (1 + Math.max(0, cf.need[groupOf(p)]) / 3));
    if (!X) return null;
    const vx = valueFor(cf, X);
    const spare = F.players.map((id) => P[id]).filter((p) => p && available(p) && !cf.franchise.has(p.id) && cf.counts[groupOf(p)] - (groupOf(p) === groupOf(X) ? 0 : 1) >= MIN_ROSTER[groupOf(p)]);
    const fit = hasWants(wants) ? spare.filter((p) => matchesWants(wants, p)) : spare.filter((p) => groupOf(p) !== groupOf(X) || cu.need[groupOf(p)] > 0);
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
      const why = block.length ? `${F.name} \u043E\u0442\u043A\u043B\u0438\u043A\u0430\u0435\u0442\u0441\u044F \u043D\u0430 \u0432\u0430\u0448 \u0431\u043B\u043E\u043A \u043E\u0431\u043C\u0435\u043D\u043E\u0432: \u0438\u043D\u0442\u0435\u0440\u0435\u0441\u0435\u043D ${X.name}` : `${F.name} \u0432\u0438\u0434\u0438\u0442 \u0432\u0430\u0448 \u0437\u0430\u043F\u0440\u043E\u0441 \u0438 \u0438\u0449\u0435\u0442 ${GROUP_ONE[groupOf(X)]}`;
      return { give, get: [X.id], reason: `${why}; \u0432\u0437\u0430\u043C\u0435\u043D \u2014 ${POS_LONG[main.position]} ${main.name} (${main.age} \u043B.)${hasWants(wants) ? ", \u043A\u0430\u043A \u0432\u044B \u0438 \u043F\u0440\u043E\u0441\u0438\u043B\u0438" : ""}` };
    }
    return null;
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

  // src/game/preseason.ts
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
    const U = state.userTeamId, L2 = g.home === U ? home : g.away === U ? away : null, own = state.teams[U]?.lineup;
    if (!L2 || !own?.starterG || L2.starterG === own.starterG || L2.starterG !== own.backupG) return;
    const s = state.players[own.starterG], b = L2.starterG ? state.players[L2.starterG] : null;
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
        F: activeIds.filter((id) => groupOf(P[id]) === "F").length,
        D: activeIds.filter((id) => groupOf(P[id]) === "D").length,
        G: activeIds.filter((id) => groupOf(P[id]) === "G").length
      };
      const mins = { F: 12, D: 6, G: 2 };
      const candidates = activeIds.map((id) => P[id]).filter((p) => p && !p.nmc && p.contract.salary >= 1e7 && cnt[groupOf(p)] > mins[groupOf(p)]).sort((a, b) => a.overall - a.contract.salary / 8e6 - (b.overall - b.contract.salary / 8e6));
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
          F: T.players.filter((id) => groupOf(P[id]) === "F").length,
          D: T.players.filter((id) => groupOf(P[id]) === "D").length,
          G: T.players.filter((id) => groupOf(P[id]) === "G").length
        };
        const surplus = T.players.map((id) => P[id]).filter((p) => {
          if (!p || p.injury || dressedSet.has(p.id) || p.inVhl || p.nmc || isWaiverExempt(p)) return false;
          const g = groupOf(p);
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
    const sk2 = all.filter(isSkater);
    return [
      ...mk("\u041B\u0443\u0447\u0448\u0438\u0439 \u0431\u043E\u043C\u0431\u0430\u0440\u0434\u0438\u0440", top(sk2, points), "\u043E\u0447\u043A\u043E\u0432"),
      ...mk("\u041B\u0443\u0447\u0448\u0438\u0439 \u0441\u043D\u0430\u0439\u043F\u0435\u0440", top(sk2, (p) => p.stats.goals), "\u0448\u0430\u0439\u0431"),
      ...mk("\u041B\u0443\u0447\u0448\u0438\u0439 \u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442", top(sk2, (p) => p.stats.assists), "\u043F\u0435\u0440\u0435\u0434\u0430\u0447"),
      ...mk("\u041B\u0443\u0447\u0448\u0438\u0439 \u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A", top(sk2.filter(isDefense), points), "\u043E\u0447\u043A\u043E\u0432"),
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
  var setTimeout = (_fn, _ms) => 0;
  var clearTimeout = (_id) => {
  };
  function __godotSetNewsId(id) {
    newsId = id;
  }

  // src/game/uniforms.ts
  var UNIFORM_FIELDS = ["jersey", "trim", "trim2", "pants", "socks", "sockTrim", "helmet", "glove", "numberFill", "numberStroke", "pads"];
  var contrast = (a, b) => Math.abs(hexLuminance(a) - hexLuminance(b)) > 70;
  function defaultUniform(team, side) {
    const primary = team.primaryColor, secondary = team.secondaryColor, accent = getOfficialClubPalette(team)?.accentColor ?? "#141414";
    const dark = hexLuminance(primary) < 90 ? primary : hexLuminance(accent) < 90 ? accent : hexLuminance(secondary) < 90 ? secondary : "#161c26";
    if (side === 0) {
      const trim22 = contrast(accent, primary) && accent.toLowerCase() !== secondary.toLowerCase() ? accent : contrast(primary, "#ffffff") ? "#ffffff" : "#141414";
      const fill2 = hexLuminance(primary) > 170 ? dark : "#ffffff";
      return {
        jersey: primary,
        trim: secondary,
        trim2: trim22,
        pants: dark,
        socks: primary,
        sockTrim: secondary,
        helmet: primary,
        glove: dark === primary ? secondary : primary,
        numberFill: fill2,
        numberStroke: contrast(secondary, fill2) ? secondary : dark,
        pads: "#f4f6f8"
      };
    }
    const ink = hexLuminance(primary) < 200 ? primary : dark;
    const trim2 = hexLuminance(secondary) < 200 && secondary.toLowerCase() !== ink.toLowerCase() ? secondary : accent;
    return {
      jersey: "#f4f7fa",
      trim: ink,
      trim2,
      pants: dark,
      socks: "#f4f7fa",
      sockTrim: ink,
      helmet: "#f4f7fa",
      glove: ink,
      numberFill: ink,
      numberStroke: "#ffffff",
      pads: "#f4f6f8"
    };
  }
  function uniformOptions(team) {
    return [team.uniforms?.home ?? { id: "home", name: "\u0414\u043E\u043C\u0430\u0448\u043D\u044F\u044F" }, team.uniforms?.away ?? { id: "away", name: "\u0413\u043E\u0441\u0442\u0435\u0432\u0430\u044F" }, ...team.uniforms?.alternates ?? []];
  }
  function resolveUniform(team, side, id = side === 0 ? "home" : "away") {
    if (team.matchUniform) return team.matchUniform;
    const kit = uniformOptions(team).find((k) => k.id === id);
    const base = defaultUniform(team, id === "away" ? 1 : id === "home" ? 0 : side);
    const colors = { ...base };
    for (const key of UNIFORM_FIELDS) if (kit?.[key]) colors[key] = kit[key];
    return colors;
  }
  var dressedTeam = (team, colors) => colors ? { ...team, matchUniform: colors } : team;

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
  function inTrapezoid(behind, across) {
    if (behind <= 0) return true;
    const T = RINK.trapezoid, u = Math.min(1, behind / RINK.goalLine);
    return Math.abs(across) <= T.atGoalLine + (T.atBoards - T.atGoalLine) * u;
  }
  var pctX = (m) => m / RINK.length * 100;
  var pctY = (m) => m / RINK.width * 100;
  var FACEOFF_SPOTS = {
    center: { x: RINK.length / 2, y: RINK.width / 2 },
    end: [RINK.endDot, RINK.length - RINK.endDot].flatMap((x) => [RINK.width / 2 - RINK.dotOffset, RINK.width / 2 + RINK.dotOffset].map((y) => ({ x, y }))),
    neutral: [RINK.neutralDot, RINK.length - RINK.neutralDot].flatMap((x) => [RINK.width / 2 - RINK.dotOffset, RINK.width / 2 + RINK.dotOffset].map((y) => ({ x, y })))
  };
  var endsSwitched = (period) => period % 2 === 0;
  var BOARDS_H = 1.07;
  var BENCH_FRONT = [1.5, 10.5];
  var smoothstep = (e0, e1, v) => {
    const t = Math.max(0, Math.min(1, (v - e0) / (e1 - e0)));
    return t * t * (3 - 2 * t);
  };
  var inBenchFront = (x, z) => z < 0 && Math.abs(x) > BENCH_FRONT[0] && Math.abs(x) < BENCH_FRONT[1];
  function glassTop(x, z) {
    if (inBenchFront(x, z)) return BOARDS_H;
    const hl = RINK.length / 2, c = RINK.corner;
    return BOARDS_H + 1.8 + 0.6 * smoothstep(hl - c - 1, hl - c * 0.35, Math.abs(x));
  }

  // src/game/rinkPlayback.ts
  var FIGHT_DUR = 5.2;
  var FOUL_MOVE_DUR = { fHead: 0.8, fElbow: 0.7, fKnee: 0.65, fSlash: 0.6, fHigh: 0.7, fTrip: 0.6, fHook: 0.9, fHold: 0.9, fCross: 0.6, fRough: 1.3, fBoard: 0.65 };
  function foulMove(reason) {
    const t = reason.toLowerCase();
    if (t.includes("\u0432 \u0433\u043E\u043B\u043E\u0432\u0443") || t.includes("\u0433\u043E\u043B\u043E\u0432")) return "fHead";
    if (t.includes("\u043B\u043E\u043A\u0442")) return "fElbow";
    if (t.includes("\u043A\u043E\u043B\u0435\u043D") || t.includes("\u043D\u043E\u0433\u043E\u0439")) return "fKnee";
    if (t.includes("\u043F\u043E\u0434\u043D\u043E\u0436\u043A") || t.includes("\u043E\u0442\u0441\u0435\u0447\u0435\u043D")) return "fTrip";
    if (t.includes("\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430 \u043A\u043B\u044E\u0448\u043A\u043E\u0439") || t.includes("\u043A\u0440\u044E\u043A")) return "fHook";
    if (t.includes("\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430 \u0440\u0443\u043A\u0430\u043C\u0438") || t.includes("\u0437\u0430\u0445\u0432\u0430\u0442") || t.includes("\u0443\u0434\u0435\u0440\u0436\u0430\u043D\u0438\u0435") || t.includes("\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430") && !t.includes("\u0438\u0433\u0440\u044B")) return "fHold";
    if (t.includes("\u0442\u043E\u043B\u0447\u043E\u043A \u043A\u043B\u044E\u0448\u043A\u043E\u0439") || t.includes("\u043A\u0440\u043E\u0441\u0441") || t.includes("\u043A\u043E\u043D\u0446\u043E\u043C \u043A\u043B\u044E\u0448\u043A\u0438") || t.includes("\u043A\u043E\u043B\u044E\u0449")) return "fCross";
    if (t.includes("\u0443\u0434\u0430\u0440 \u043A\u043B\u044E\u0448\u043A\u043E\u0439") || t.includes("\u0440\u0443\u0431\u044F\u0449")) return "fSlash";
    if (t.includes("\u0432\u044B\u0441\u043E\u043A") || t.includes("\u0432\u044B\u0441\u043E\u0442\u0430")) return "fHigh";
    if (t.includes("\u0433\u0440\u0443\u0431") || t.includes("\u0434\u0440\u0430\u043A")) return "fRough";
    if (t.includes("\u0441\u0437\u0430\u0434\u0438") || t.includes("\u043D\u0430 \u0431\u043E\u0440\u0442")) return "fBoard";
    return null;
  }
  var DOT_X = pctX(FACEOFF_SPOTS.end[0].x);
  var DOT_Y = pctY(FACEOFF_SPOTS.end[0].y);

  // src/game/skating.ts
  function steer(vx, vy, wx, wy, dt, o) {
    if (!(dt > 0) || !(o.acc > 0)) return { dvx: 0, dvy: 0, stop: false };
    let dvx = wx - vx, dvy = wy - vy;
    const sp = Math.hypot(vx, vy), dl = Math.hypot(dvx, dvy);
    if (dl < 1e-9) return { dvx: 0, dvy: 0, stop: false };
    const brake = o.brake ?? 1.7;
    if (o.plain || sp < 1.2) {
      const lim = o.acc * dt * (o.plain ? sp > 0.5 && dvx * vx + dvy * vy < 0 ? brake : 1 : 1 + (o.burst ?? 0.3) * (1 - sp / 4));
      if (dl > lim) {
        dvx *= lim / dl;
        dvy *= lim / dl;
      }
      return { dvx, dvy, stop: false };
    }
    const tx = vx / sp, ty = vy / sp;
    let along = dvx * tx + dvy * ty, across = -dvx * ty + dvy * tx;
    const wsp = Math.hypot(wx, wy), dot = wx * tx + wy * ty;
    const stop = sp > 3 && wsp < 0.8 || dot < -0.26 * wsp;
    if (!stop) {
      const sc = o.scrub ?? 0;
      along = (1 - sc) * (wsp - sp) + sc * along;
    }
    const limA = o.acc * dt * (along >= 0 ? 1 + (o.burst ?? 0.3) * Math.max(0, 1 - sp / 4) : stop ? brake * 1.25 : brake);
    const limN = o.acc * dt * (stop ? 0.35 : o.grip ?? 1.6);
    if (stop) along = Math.min(along, 0);
    const e = Math.hypot(along / limA, across / limN);
    if (e > 1) {
      along /= e;
      across /= e;
    }
    dvx = along * tx - across * ty;
    dvy = along * ty + across * tx;
    const nx = vx + dvx, ny = vy + dvy, next = Math.hypot(nx, ny);
    const maxSpeed = sp + Math.max(0, Math.min(wsp - sp, limA));
    if (next > maxSpeed && next > 0) {
      dvx = nx * maxSpeed / next - vx;
      dvy = ny * maxSpeed / next - vy;
    }
    return { dvx, dvy, stop };
  }
  function coast(vx, vy, dt) {
    const speed = Math.hypot(vx, vy);
    if (!(dt > 0) || speed < 1e-9) return { dvx: 0, dvy: 0 };
    const bladeDrag = 0.35, airDrag = 0.06;
    const next = Math.max(0, (speed + bladeDrag / airDrag) * Math.exp(-airDrag * dt) - bladeDrag / airDrag);
    const factor = next / speed - 1;
    return { dvx: vx * factor, dvy: vy * factor };
  }

  // src/game/stickHandling.ts
  var CARRY_REACH = 1.21;
  var FOREHAND_OFFSET = 0.42;
  var clamp01 = (u) => Math.max(0, Math.min(1, u));
  var smooth = (u) => {
    const t = clamp01(u);
    return t * t * (3 - 2 * t);
  };
  function carryOffset(hand, time, speed, phase = 0) {
    const touch = Math.sin(time * 4.8 + phase) * 0.09 * Math.min(1, Math.max(0.2, speed / 4));
    return { forward: CARRY_REACH, lateral: hand * FOREHAND_OFFSET + touch };
  }
  function bladePoint(x, y, facing, forward, lateral) {
    const c = Math.cos(facing), s = Math.sin(facing);
    return { x: x + c * forward - s * lateral, y: y + s * forward + c * lateral };
  }
  function bladeOffset(x, y, facing, blade) {
    const dx = blade.x - x, dy = blade.y - y, c = Math.cos(facing), s = Math.sin(facing);
    return { forward: dx * c + dy * s, lateral: -dx * s + dy * c };
  }
  function handledOffset(hand, lateral, wide = false) {
    const u = Math.max(-1, Math.min(1, lateral));
    return hand * FOREHAND_OFFSET * (1 - Math.abs(u)) + u * (wide ? 0.72 : 0.65);
  }
  function windupOffset(from, elapsed, what, hand) {
    const u = smooth(elapsed / (what === "shot" ? 0.12 : 0.14));
    return {
      forward: from.forward + ((what === "shot" ? 0.5 : 0.6) - from.forward) * u,
      lateral: from.lateral + (hand * FOREHAND_OFFSET - from.lateral) * u
    };
  }
  function dekeOffset(carry, kind, progress, side, from = carry) {
    const u = clamp01(progress), bell = Math.sin(Math.PI * u) * smooth(Math.min(u, 1 - u) / 0.2);
    const entry = 1 - smooth(u / 0.25);
    const base = {
      forward: carry.forward + (from.forward - carry.forward) * entry,
      lateral: carry.lateral + (from.lateral - carry.lateral) * entry
    };
    let forward = base.forward, lateral = base.lateral, turn = 0;
    if (kind === "side") lateral += (side * 0.55 - lateral) * bell;
    else if (kind === "toe") {
      forward += (0.3 - forward) * bell;
      lateral += (side * 0.6 - lateral) * bell;
    } else if (kind === "between") {
      forward += (-0.33 - forward) * bell;
      lateral = lateral * (1 - bell) + side * 0.35 * Math.sin(2 * Math.PI * u) * bell;
    } else {
      const tuck = smooth(Math.min(u, 1 - u) / 0.2);
      forward += ((kind === "spin" ? 0.62 : 0.5) - forward) * tuck;
      lateral *= 1 - tuck;
      if (kind === "spin") turn = side * Math.PI * 2 * smooth(u);
    }
    return { forward, lateral, turn };
  }

  // src/game/faceoffFormation.ts
  var W = RINK.width;
  var MID = W / 2;
  var GOAL = RINK.goalLine;
  var FO_PLACE = {
    C: { x: -0.95, y: 0 },
    LW: { x: -1.2, y: -4.3 },
    RW: { x: -1.2, y: 4.3 },
    LD: { x: -6.8, y: -3.6 },
    RD: { x: -6.8, y: 3.6 },
    D: { x: -6.8, y: 0 },
    X: { x: -4.2, y: 0 },
    XL: { x: -3.4, y: -2.4 },
    XR: { x: -3.4, y: 2.4 }
  };
  function foPlaces(nF, nD, boards = 0) {
    const free2 = new Set(Object.keys(FO_PLACE));
    const take = (prefs) => {
      const p = prefs.find((x) => free2.has(x)) ?? [...free2][0] ?? "X";
      free2.delete(p);
      return p;
    };
    if (nD === 1) free2.delete("LD"), free2.delete("RD");
    else free2.delete("D");
    const D = [];
    const F = [];
    if (nF === 0 && nD > 0) D.push(take(["C"]));
    for (let i = D.length; i < nD; i++) D.push(take(nD === 1 ? ["D"] : ["LD", "RD", "X", "XL", "XR", "LW", "RW"]));
    const lone = boards > 0 ? ["RW", "LW"] : ["LW", "RW"];
    for (let i = 0; i < nF; i++) F.push(take(i === 0 ? ["C"] : nF === 2 ? [...lone, "X"] : ["LW", "RW", "X", "XL", "XR", "LD", "RD", "D"]));
    return { F, D };
  }
  function foSpot(d, place, minX = GOAL + 1.4) {
    const o = FO_PLACE[place];
    let x = d.x + o.x, y = d.y + o.y;
    if (x < minX) {
      const toMid = Math.sign(MID - d.y) || 1, inside2 = place === "D" || Math.sign(o.y) === toMid;
      if (inside2) {
        x = GOAL + 3.4;
        y = MID - toMid * 1.3;
      } else {
        x = GOAL + 2;
        y = d.y + o.y * 1.25;
      }
    }
    return { x, y: Math.min(W - 1, Math.max(1, y)) };
  }
  var boardsSide = (dl) => Math.abs(dl.y - MID) < 1 ? 0 : dl.y < MID ? -1 : 1;

  // src/game/playRink.ts
  var NO_PAD = { mx: 0, my: 0, sprint: false, shoot: false, pass: false, deke: false, swap: false };
  var REACH_DUR = 0.36;
  var DEKE_DUR = { side: 0.45, toe: 0.55, between: 0.6, spin: 0.65, fake: 0.5 };
  var FORECHECK_NAME = ["\u043F\u0430\u0441\u0441\u0438\u0432\u043D\u044B\u0439 1-2-2", "\u0441\u0431\u0430\u043B\u0430\u043D\u0441\u0438\u0440\u043E\u0432\u0430\u043D\u043D\u044B\u0439", "\u0430\u0433\u0440\u0435\u0441\u0441\u0438\u0432\u043D\u044B\u0439 2-1-2"];
  var BREAKOUT_NAME = ["\u0441\u0442\u0430\u043D\u0434\u0430\u0440\u0442\u043D\u044B\u0439 \u0432\u044B\u0445\u043E\u0434", "\u0434\u043B\u0438\u043D\u043D\u044B\u0439 \u043F\u0430\u0441 (stretch)", "\u043D\u0430\u0434\u0451\u0436\u043D\u044B\u0439 \u0432\u044B\u0445\u043E\u0434"];
  var DEKE_NAME = { side: "\u0444\u0438\u043D\u0442", toe: "\u043F\u0440\u043E\u0442\u044F\u0436\u043A\u0430", between: "\u043C\u0435\u0436\u0434\u0443 \u043D\u043E\u0433", spin: "\u0432\u0435\u0440\u0442\u0443\u0448\u043A\u0430", fake: "\u043B\u043E\u0436\u043D\u044B\u0439 \u0437\u0430\u043C\u0430\u0445" };
  var CELEB_NAME = { cel1: "\u0440\u0443\u043A\u0438 \u0432\u0432\u0435\u0440\u0445", cel2: "\u043B\u0443\u043A \u0438 \u0441\u0442\u0440\u0435\u043B\u0430", cel3: "\u043F\u0430\u043B\u0435\u0446 \u0432 \u043D\u0435\u0431\u043E", cel4: "\u0441\u043B\u044B\u0448\u0443 \u0442\u0440\u0438\u0431\u0443\u043D\u044B", celStick: "\u0432\u0435\u0440\u0445\u043E\u043C \u043D\u0430 \u043A\u043B\u044E\u0448\u043A\u0435", celKnee: "\u043D\u0430 \u043E\u0434\u043D\u043E\u043C \u043A\u043E\u043B\u0435\u043D\u0435", celPump: "\u043A\u0443\u043B\u0430\u043A", celStickPump: "\u043D\u0430 \u043A\u043B\u044E\u0448\u043A\u0435 \u0441 \u043A\u0443\u043B\u0430\u043A\u043E\u043C", celKneePump: "\u043D\u0430 \u043A\u043E\u043B\u0435\u043D\u0435 \u0441 \u043A\u0443\u043B\u0430\u043A\u043E\u043C" };
  var TIMEOUT_SEC = 30;
  var L = 60;
  var W2 = 30;
  var MID2 = 15;
  var GOAL2 = RINK.goalLine;
  var OPP_GOAL = L - RINK.goalLine;
  var BLUE = RINK.blueLine;
  var OPP_BLUE = L - RINK.blueLine;
  var RED = 30;
  var POST = RINK.goalWidth / 2;
  var BAR = RINK.goalHeight;
  var BENCH = [{ x: 24, y: 0.9 }, { x: 36, y: 0.9 }];
  var HOP_FLY = 1;
  var HOP_DOOR = 1.15;
  var HOP_GATE = 0.9;
  var BENCH_DOOR = 3.7;
  var HOP_SPAN = 2.6;
  var BOX = [{ x: 27, y: 29.1 }, { x: 33, y: 29.1 }];
  var NET_DEPTH = RINK.goalDepth;
  var NET_HALF = POST + 0.06;
  var CAGES = [
    { x0: GOAL2 - NET_DEPTH, x1: GOAL2, y0: MID2 - NET_HALF, y1: MID2 + NET_HALF },
    { x0: OPP_GOAL, x1: OPP_GOAL + NET_DEPTH, y0: MID2 - NET_HALF, y1: MID2 + NET_HALF }
  ];
  var STEP = 1 / 60;
  var REACH = 0.72;
  var FRAMES_KEPT = 20;
  var ZONE_MULT2 = { crease: 2.04, slot: 1.46, circles: 0.9, point: 0.33, perimeter: 0.26 };
  var WINDUP = { wrist: 0.32, snap: 0.2, slap: 0.55, backhand: 0.3, tip: 0.1, pass: 0.24, saucer: 0.26 };
  var FOLLOW = { wrist: 0.45, snap: 0.38, slap: 0.5, backhand: 0.45, tip: 0.25, pass: 0.32, saucer: 0.42 };
  var NET_X = RINK.length / 2 - RINK.goalLine;
  var GOAL_CAL = 0.62;
  var PS_CAL = 5;
  var PEN_REASON = {
    trip: "\u043F\u043E\u0434\u043D\u043E\u0436\u043A\u0430",
    hook: "\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430 \u043A\u043B\u044E\u0448\u043A\u043E\u0439",
    interference: "\u0430\u0442\u0430\u043A\u0430 \u0438\u0433\u0440\u043E\u043A\u0430, \u043D\u0435 \u0432\u043B\u0430\u0434\u0435\u044E\u0449\u0435\u0433\u043E \u0448\u0430\u0439\u0431\u043E\u0439",
    charge: "\u0430\u0442\u0430\u043A\u0430 \u0441 \u0440\u0430\u0437\u0431\u0435\u0433\u0430",
    board: "\u0442\u043E\u043B\u0447\u043E\u043A \u043D\u0430 \u0431\u043E\u0440\u0442",
    slash: "\u0443\u0434\u0430\u0440 \u043A\u043B\u044E\u0448\u043A\u043E\u0439",
    hold: "\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430",
    high: "\u0438\u0433\u0440\u0430 \u0432\u044B\u0441\u043E\u043A\u043E \u043F\u043E\u0434\u043D\u044F\u0442\u043E\u0439 \u043A\u043B\u044E\u0448\u043A\u043E\u0439",
    goalie: "\u043F\u043E\u043C\u0435\u0445\u0430 \u0432\u0440\u0430\u0442\u0430\u0440\u044E",
    elbow: "\u0443\u0434\u0430\u0440 \u043B\u043E\u043A\u0442\u0435\u043C",
    head: "\u0430\u0442\u0430\u043A\u0430 \u0432 \u0433\u043E\u043B\u043E\u0432\u0443 \u0438\u043B\u0438 \u0448\u0435\u044E",
    behind: "\u0430\u0442\u0430\u043A\u0430 \u0441\u0437\u0430\u0434\u0438",
    knee: "\u0443\u0434\u0430\u0440 \u043A\u043E\u043B\u0435\u043D\u043E\u043C",
    rough: "\u0433\u0440\u0443\u0431\u043E\u0441\u0442\u044C",
    bench: "\u043D\u0430\u0440\u0443\u0448\u0435\u043D\u0438\u0435 \u0447\u0438\u0441\u043B\u0435\u043D\u043D\u043E\u0433\u043E \u0441\u043E\u0441\u0442\u0430\u0432\u0430",
    delay: "\u0432\u044B\u0431\u0440\u043E\u0441 \u0448\u0430\u0439\u0431\u044B \u0437\u0430 \u043F\u0440\u0435\u0434\u0435\u043B\u044B \u043F\u043B\u043E\u0449\u0430\u0434\u043A\u0438",
    gkDelay: "\u0437\u0430\u0434\u0435\u0440\u0436\u043A\u0430 \u0438\u0433\u0440\u044B",
    fight: "\u0434\u0440\u0430\u043A\u0430",
    dive: "\u0441\u0438\u043C\u0443\u043B\u044F\u0446\u0438\u044F",
    unsport: "\u043D\u0435\u0441\u043F\u043E\u0440\u0442\u0438\u0432\u043D\u043E\u0435 \u043F\u043E\u0432\u0435\u0434\u0435\u043D\u0438\u0435"
  };
  var clamp2 = (x, a, b) => Math.max(a, Math.min(b, x));
  var dist = (a, b) => Math.hypot(a.x - b.x, a.y - b.y);
  var stickPower = (held) => clamp2(0.6 + held * 1.15, 0.6, 1);
  var ONE_TIMER_WINDOW = 0.45;
  var buttonPower = (held) => clamp2(0.25 + held / 0.6, 0.25, 1);
  var smooth01 = (v) => {
    const t = clamp2(v, 0, 1);
    return t * t * (3 - 2 * t);
  };
  var OFFICIAL_AT = 0.75;
  var PS_PREP = { away: 6, ref: 3, place: 1.5, set: 1, cap: 11 };
  var PS_REF_OFF = 5.5;
  var PST = { away: 1, place: 2, skate: 3, set: 4 };
  var PS_STAGE = ["away", "place", "skate", "set"];
  var HOLD_IN = 0.35;
  var holdIn = (k) => k === "cover" ? 0.55 : k === "lie" ? 0.45 : k === "clutch" ? 0.4 : HOLD_IN;
  var GK_JUMP = 0.38;
  var GK_DOWN = 0.8;
  var LONG_SHOT = 26;
  var LEAD_MAX = 1;
  var SHOT_BUFFER = 0.35;
  var FO_GATHER_MAX = 11;
  var FO_DROP = { windup: 0.3, fall: 0.147, battle: 0.45 };
  var angDiff = (a, b) => {
    let d = b - a;
    while (d > Math.PI) d -= Math.PI * 2;
    while (d < -Math.PI) d += Math.PI * 2;
    return d;
  };
  var loc = (s, p) => s ? { x: L - p.x, y: W2 - p.y } : { x: p.x, y: p.y };
  var sk = (p, k, d = 62) => p?.skills?.[k] ?? d;
  function rng(seed) {
    let a = seed | 0;
    return () => {
      a = a + 1831565813 | 0;
      let t = Math.imul(a ^ a >>> 15, 1 | a);
      t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t;
      return ((t ^ t >>> 14) >>> 0) / 4294967296;
    };
  }
  function inside(p, m = 0.5) {
    const r = RINK.corner;
    let x = clamp2(p.x, m, L - m), y = clamp2(p.y, m, W2 - m);
    const cx = clamp2(x, r, L - r), cy = clamp2(y, r, W2 - r);
    if (cx !== x && cy !== y) {
      const dx = x - cx, dy = y - cy, d = Math.hypot(dx, dy);
      if (d > r - m) {
        x = cx + dx / d * (r - m);
        y = cy + dy / d * (r - m);
      }
    }
    return { x, y };
  }
  function segDist(p, a, b) {
    const dx = b.x - a.x, dy = b.y - a.y, l2 = dx * dx + dy * dy || 1;
    const t = clamp2(((p.x - a.x) * dx + (p.y - a.y) * dy) / l2, 0, 1);
    return Math.hypot(p.x - (a.x + dx * t), p.y - (a.y + dy * t));
  }
  var inBox = (p, c, m) => p.x > c.x0 - m && p.x < c.x1 + m && p.y > c.y0 - m && p.y < c.y1 + m;
  var nearBoards = (p, m) => {
    const c = inside(p, m);
    return c.x !== p.x || c.y !== p.y;
  };
  var CELEB_DUR = 2.8;
  var zoneDot = (s, y) => loc(s, { x: RINK.endDot, y: loc(s, { x: 0, y }).y < MID2 ? MID2 - RINK.dotOffset : MID2 + RINK.dotOffset });
  var neutralDot = (s, y) => loc(s, { x: L - RINK.neutralDot, y: loc(s, { x: 0, y }).y < MID2 ? MID2 - RINK.dotOffset : MID2 + RINK.dotOffset });
  function shotZone(p) {
    const dx = OPP_GOAL - p.x, dy = Math.abs(p.y - MID2), d = Math.hypot(dx, dy);
    if (dx < -0.3) return "perimeter";
    if (d < 2.8) return "crease";
    if (d < 9.5 && dy < 4.8) return "slot";
    if (dx > 15) return "point";
    if (dy < 11 && d < 15.5) return "circles";
    return "perimeter";
  }
  function newSeat(side) {
    return {
      side,
      ctl: null,
      prevPad: NO_PAD,
      pressAt: { shoot: -1, pass: -1 },
      ss: { back: -1, loadEnd: -1, rest: 0, ang: 0, sweep: 0, sweepAt: 0, wasOut: false, ot: false, otEnd: -1, still: 0, backSweep: 0, handSide: 0, sideAt: -9, pend: null },
      handle: null,
      handleSwing: -9,
      aimPt: null,
      aimVec: { x: 0, y: 0 },
      lastDekeAt: -9,
      hustleOn: false,
      blockBy: null,
      handleFast: false,
      callForPass: 0,
      autoAt: 0,
      foCall: null,
      foPress: -1,
      foBtn: false,
      ltAt: -9,
      rbAt: -9,
      pinTapAt: -9,
      lRest: 0,
      rbFlick: false
    };
  }
  var _PlayRink = class _PlayRink {
    constructor(opts) {
      __publicField(this, "plays", []);
      /** frames of the last seconds (the 2D and the 3D rink draw them; goal clips are cut from them) */
      __publicField(this, "frames", []);
      __publicField(this, "releases", []);
      /** events since the last drain() */
      __publicField(this, "out", []);
      __publicField(this, "opts");
      __publicField(this, "rules");
      __publicField(this, "difficulty");
      /** how much readier the AI is to shoot in a short period (its 20 minutes in fewer real ones: about the shots of a real period in it) */
      __publicField(this, "pace");
      __publicField(this, "len");
      __publicField(this, "rate");
      __publicField(this, "tau", 0);
      __publicField(this, "clock", 0);
      __publicField(this, "mode", "stop");
      /** each team's timeout still to take (one per match; see callTimeout) */
      __publicField(this, "timeoutLeft", [true, true]);
      /** a timeout called in play, taken at the next whistle */
      __publicField(this, "toPending", null);
      __publicField(this, "toInfo", null);
      __publicField(this, "score");
      __publicField(this, "shots", [0, 0]);
      __publicField(this, "hits", [0, 0]);
      __publicField(this, "faceoffWins", [0, 0]);
      __publicField(this, "goalsFor", []);
      /** set by the 3D view: a screen point → rink percent (the mouse aims with it) */
      __publicField(this, "screenPick", null);
      /** goalie pulled for an extra attacker (the manager's choice for his side, the AI's for the other) */
      __publicField(this, "pulled", [false, false]);
      __publicField(this, "agents", /* @__PURE__ */ new Map());
      __publicField(this, "agentList", []);
      __publicField(this, "rand");
      __publicField(this, "puck", { x: 30, y: 15, h: 0, vx: 0, vy: 0, vh: 0, carrier: null, last: null, noTouch: null, noTouchUntil: 0, shot: null, passTo: null, passBy: null, icing: null, dead: true, inNet: null, leg: 0, saucer: false });
      __publicField(this, "humanPassLeg", -1);
      __publicField(this, "stopInfo", { reason: "start", dot: { x: 30, y: 15 }, until: 0.6, icingSide: null });
      /** the faceoff: `gather` while the players skate to their places (spots by id), then the official sets, winds up and throws the puck down
       *  (`drop`: the moment it leaves his hand), and the centres battle for it for a moment (`decide`) */
      __publicField(this, "fo", null);
      __publicField(this, "pending", []);
      /** the goalie's freeze: the puck caught in his glove or covered under him until the faceoff */
      /** the goalie's frozen puck: in the glove or covered, from where he stopped it (`from`) to his hold over a moment */
      __publicField(this, "held", null);
      /** a fight under way (at a stoppage): the two of them, since when, who wins it, the loser already down */
      __publicField(this, "fightOn", null);
      /** a penalty shot (a breakaway fouled from behind): awarded at the whistle, taken alone against the goalie */
      __publicField(this, "ps", null);
      /**
       * Getting a penalty shot (or the next shootout attempt) ready, as it is done on TV: everybody else (the last
       * shooter too) skates off to the benches — the broadcast shows the replay meanwhile —, the referee puts the puck
       * on the centre spot, the shooter comes out and stops behind it, the referee backs off and whistles: go.
       */
      __publicField(this, "prep", null);
      /** The shootout (kind 'so'): the attempts so far. */
      __publicField(this, "soAttempts", []);
      /** the goal celebration the scorer's manager picked */
      __publicField(this, "celeb", null);
      __publicField(this, "zoneIn", [false, false]);
      __publicField(this, "touches", []);
      __publicField(this, "lastSave", -9);
      /** a man jumped on before the one he replaces got to the bench (too many men while both are out there) */
      __publicField(this, "early", [null, null]);
      /**
       * The humans at the controls, each with his own skater and input state (a seat): one in a match against the AI,
       * two in an online match. The code that reads a seat's state (`ctl`, `ss`, `handle`, …) reads the current one,
       * `z`; step() makes each seat current in turn for its controls, the rest of the rink asks seatFor / seatOf.
       */
      __publicField(this, "seat0", newSeat(0));
      __publicField(this, "twin", null);
      __publicField(this, "z", this.seat0);
      __publicField(this, "lineIdx", [0, 0]);
      __publicField(this, "seatArr1", []);
      /** the team tactics the manager calls from the d-pad: forecheck (-1 passive 1-2-2, 0 balanced, 1 aggressive 2-1-2) and breakout (0 standard, 1 stretch, 2 safe) */
      __publicField(this, "forecheck", [0, 0]);
      __publicField(this, "breakout", [0, 0]);
      __publicField(this, "attackStyle", ["balanced", "balanced"]);
      __publicField(this, "pairIdx", [0, 0]);
      __publicField(this, "ppIdx", [0, 0]);
      /** single changes: a tired man's place in his line taken by a fresher one from the bench (lineup id → who plays) */
      __publicField(this, "sub", [/* @__PURE__ */ new Map(), /* @__PURE__ */ new Map()]);
      /** when each side last sent forwards / defencemen off on the fly (the two never change together) */
      __publicField(this, "changedAt", [{ F: -99, D: -99 }, { F: -99, D: -99 }]);
      /** called off with the puck on his stick: he goes as soon as he has given it up */
      __publicField(this, "offNext", /* @__PURE__ */ new Set());
      __publicField(this, "changeCheck", 0);
      __publicField(this, "aiTick", 0);
      __publicField(this, "stepAcc", 0);
      __publicField(this, "goalieIds");
      __publicField(this, "teams");
      __publicField(this, "P");
      __publicField(this, "clips", []);
      /** The benches and the penalty boxes stay where they are in the arena when the teams switch ends: in the
       *  simulation's own (unflipped) frame they swap sides in the periods the picture is mirrored. */
      __publicField(this, "sides");
      /* ---------------- online ---------------- */
      /** The guest's copy of the host's rink: frames are streamed in (ingest), nothing is simulated here. */
      __publicField(this, "mirror", false);
      __publicField(this, "remote", null);
      /** how far the host's ticks have got: the last frame sent, and plays / releases / goals by running count */
      __publicField(this, "sent", { tau: -1, plays: 0, releases: 0, clips: 0 });
      __publicField(this, "playN", 0);
      __publicField(this, "releaseN", 0);
      __publicField(this, "changeNow", [false, false]);
      /** Motion for the 3D players: windups as they happen (a held shot keeps the stick loaded), follow-throughs after. */
      __publicField(this, "motion", {
        update: () => {
        },
        prune: (tau) => {
          let n = 0;
          while (n < this.releases.length && this.releases[n].t < tau - 18) n++;
          if (n) this.releases.splice(0, n);
        },
        netX: (side) => (side === 0 !== this.flipped ? 1 : -1) * NET_X,
        goalAt: (tau) => {
          for (let i = this.plays.length - 1; i >= 0; i--) {
            const p = this.plays[i];
            if (p.tau > tau) continue;
            if (tau - p.tau > 6) return null;
            if (p.kind === "goal" && p.side !== null) return { side: p.side, tau: p.tau, netX: this.motion.netX(p.side) };
          }
          return null;
        },
        releaseAt: (id, tau) => {
          const a = this.agents.get(id);
          if (a && a.act?.k === "windup" && Math.abs(tau - this.tau) < 0.25) {
            const kind = a.act.what === "pass" ? "pass" : this.tau - a.act.t0 > 0.45 ? "slap" : "wrist";
            const u = clamp2((this.tau - a.act.t0) / WINDUP[kind], 0, 0.92);
            const net = this.netWorld(a.side);
            return { rel: { id, side: a.side, t: this.tau + (1 - u) * WINDUP[kind], kind, windup: WINDUP[kind], follow: FOLLOW[kind], tx: net.x, tz: net.z }, s: -1 + u, aim: smooth01(u * 3) };
          }
          let best = null;
          for (const rel of this.releases) {
            if (rel.id !== id) continue;
            const sec = tau - rel.t;
            if (sec < -rel.windup - 0.2 || sec > rel.follow + 0.25) continue;
            const s = sec < 0 ? sec / rel.windup : sec / (rel.follow / 1.9);
            const aim = smooth01((sec + rel.windup + 0.2) / 0.2) * (1 - smooth01((sec - rel.follow * 0.55) / (rel.follow * 0.45 + 0.25)));
            if (!best || Math.abs(sec) < Math.abs(tau - best.rel.t)) best = { rel, s, aim };
          }
          return best;
        }
      });
      __publicField(this, "pathAt", -1);
      __publicField(this, "pathCache", []);
      this.opts = opts;
      this.P = opts.players;
      this.teams = [opts.home, opts.away];
      this.rules = { offside: true, icing: true, penalties: true, ...opts.rules };
      this.difficulty = opts.difficulty ?? "pro";
      this.len = opts.kind === "ot3" ? 300 : 1200;
      this.rate = 1200 / (60 * clamp2(opts.periodMinutes ?? 5, 1, 20));
      this.pace = clamp2(1 + 0.45 * Math.log2(20 / clamp2(opts.periodMinutes ?? 5, 1, 20)), 1, 2.2);
      this.score = [opts.score?.[0] ?? 0, opts.score?.[1] ?? 0];
      this.rand = rng(opts.seed ?? Math.floor(Math.random() * 2 ** 31));
      this.goalieIds = opts.goalies ?? [opts.lineups[0].starterG, opts.lineups[1].starterG];
      for (const s of [0, 1]) {
        const tactics = this.teams[s].tactics;
        if (tactics) {
          this.forecheck[s] = tactics.forecheck === "aggressive" ? 1 : tactics.forecheck === "trap" ? -1 : 0;
          this.attackStyle[s] = tactics.style;
        }
        const Lu = opts.lineups[s];
        const ids = [...Lu.F.flat(), ...Lu.D.flat(), Lu.u20F, Lu.u20D, ...Lu.pp1, ...Lu.pp2, ...Lu.pk1, ...Lu.pk2];
        for (const id of ids) if (this.validSkater(id)) this.agent(id, s);
        const g = this.goalieIds[s];
        if (g && this.P[g]) {
          const a = this.agent(g, s, true);
          a.on = "ice";
          const n = loc(s, { x: GOAL2 + 1, y: MID2 });
          a.x = n.x;
          a.y = n.y;
          a.fa = s ? Math.PI : 0;
        }
        for (const [id, end, coin] of opts.box?.[s] ?? []) {
          const a = this.agents.get(id);
          if (!a || a.goalie || end <= 0) continue;
          if (end > EJECT_END / 10) {
            a.ejected = true;
            a.on = "bench";
            continue;
          }
          a.on = "box";
          a.boxUntil = end;
          a.coin = !!coin;
          const seat = this.boxSeat(a);
          a.x = seat.x;
          a.y = seat.y;
        }
      }
      if (opts.timeouts) this.timeoutLeft = [opts.timeouts[0], opts.timeouts[1]];
      if (opts.kind === "so") {
        this.rules = { offside: false, icing: false, penalties: false };
        this.len = 1e9;
        this.soQueue();
        this.startStop("so", { x: 30, y: 15 }, 1.6);
        return;
      }
      for (const s of [0, 1]) this.setUnit(s, true, false);
      this.setupFaceoff({ x: 30, y: 15 }, null, false);
      this.startStop("start", { x: 30, y: 15 }, 0.4);
    }
    /** the skater the manager controls (the current seat's: see `z`) */
    get ctl() {
      return this.z.ctl;
    }
    set ctl(v) {
      this.z.ctl = v;
    }
    get foCall() {
      return this.z.foCall;
    }
    set foCall(v) {
      this.z.foCall = v;
    }
    /** A penalty shot is being taken (the match screen may show it; the clock is stopped). */
    get penaltyShot() {
      return this.ps?.live ? { shooter: this.ps.shooter.id, side: this.ps.side } : null;
    }
    /** The shootout: the series score, the next shooter (null: decided) and whether an attempt is under way. */
    get shootout() {
      if (this.opts.kind !== "so") return null;
      if (this.mirror) return this.remote?.so?.st ?? { so: soTally(this.soAttempts), next: null, live: null };
      const next = this.ps && !this.ps.live ? { side: this.ps.side, round: this.ps.round ?? 1, shooter: this.ps.shooter.id } : null;
      const live = this.ps?.live ? { side: this.ps.side, shooter: this.ps.shooter.id, round: this.ps.round ?? 1 } : null;
      return { so: soTally(this.soAttempts), next, live };
    }
    /** (the tests reset the current seat's last pad through these) */
    get prevPad() {
      return this.z.prevPad;
    }
    set prevPad(v) {
      this.z.prevPad = v;
    }
    get pressAt() {
      return this.z.pressAt;
    }
    get ss() {
      return this.z.ss;
    }
    set ss(v) {
      this.z.ss = v;
    }
    get handle() {
      return this.z.handle;
    }
    set handle(v) {
      this.z.handle = v;
    }
    get handleSwing() {
      return this.z.handleSwing;
    }
    set handleSwing(v) {
      this.z.handleSwing = v;
    }
    get aimPt() {
      return this.z.aimPt;
    }
    set aimPt(v) {
      this.z.aimPt = v;
    }
    get aimVec() {
      return this.z.aimVec;
    }
    set aimVec(v) {
      this.z.aimVec = v;
    }
    get lastDekeAt() {
      return this.z.lastDekeAt;
    }
    set lastDekeAt(v) {
      this.z.lastDekeAt = v;
    }
    get hustleOn() {
      return this.z.hustleOn;
    }
    set hustleOn(v) {
      this.z.hustleOn = v;
    }
    get blockBy() {
      return this.z.blockBy;
    }
    set blockBy(v) {
      this.z.blockBy = v;
    }
    get handleFast() {
      return this.z.handleFast;
    }
    set handleFast(v) {
      this.z.handleFast = v;
    }
    seats() {
      if (this.opts.humans?.length) {
        if (!this.twin || this.twin.length !== this.opts.humans.length) {
          this.twin = this.opts.humans.map((side, i) => i === 0 ? Object.assign(this.seat0, { side }) : newSeat(side));
        }
        return this.twin;
      }
      if (this.opts.userSide === null) return _PlayRink.NO_SEATS;
      this.seat0.side = this.opts.userSide;
      if (this.seatArr1.length === 0) this.seatArr1.push(this.seat0);
      return this.seatArr1;
    }
    /** The human playing side s (undefined: the AI's bench). */
    seatFor(s) {
      if (!this.opts.humans?.length) {
        if (this.opts.userSide === s) {
          this.seat0.side = s;
          return this.seat0;
        }
        return void 0;
      }
      const ss = this.seats();
      for (let i = 0; i < ss.length; i++) if (ss[i].side === s) return ss[i];
      return void 0;
    }
    /** The human skating `a` right now. */
    seatOf(a) {
      if (!a) return void 0;
      if (!this.opts.humans?.length) {
        if (this.opts.userSide === a.side && this.seat0.ctl === a.id) {
          this.seat0.side = a.side;
          return this.seat0;
        }
        return void 0;
      }
      const ss = this.seats();
      for (let i = 0; i < ss.length; i++) if (ss[i].ctl === a.id && ss[i].side === a.side) return ss[i];
      return void 0;
    }
    human(s) {
      return !!this.seatFor(s);
    }
    /** Runs `f` with seat `z` current. */
    as(z, f) {
      const o = this.z;
      this.z = z;
      try {
        return f();
      } finally {
        this.z = o;
      }
    }
    get callForPass() {
      return this.z.callForPass;
    }
    set callForPass(v) {
      this.z.callForPass = v;
    }
    get autoAt() {
      return this.z.autoAt;
    }
    set autoAt(v) {
      this.z.autoAt = v;
    }
    get bench() {
      return (this.sides ?? (this.sides = this.opts.flip ? { bench: [BENCH[1], BENCH[0]], box: [BOX[1], BOX[0]] } : { bench: BENCH, box: BOX })).bench;
    }
    get box() {
      return (this.sides ?? (this.sides = this.opts.flip ? { bench: [BENCH[1], BENCH[0]], box: [BOX[1], BOX[0]] } : { bench: BENCH, box: BOX })).box;
    }
    /** The shootout: the next attempt is set up (or, the series decided, nothing — the stop under way ends the block). */
    soQueue() {
      const so = this.opts.so, next = soNext(this.soAttempts, so?.first ?? 0, so?.rounds ?? 3);
      if (!next || next.round > 200) {
        this.ps = null;
        return;
      }
      const order = so?.order[next.side] ?? [];
      const valid = order.filter((id2) => {
        const a = this.agents.get(id2);
        return a && !a.goalie && !a.ejected;
      });
      const id = soShooter(valid.length ? valid : [...this.agents.values()].filter((a) => a.side === next.side && !a.goalie).map((a) => a.id), next.round);
      const sh = id ? this.agents.get(id) : void 0;
      if (!sh) {
        this.soAttempts.push({ side: next.side, shooter: "", goalie: null, goal: false, round: next.round });
        this.soQueue();
        return;
      }
      this.ps = { shooter: sh, side: next.side, fouler: null, reason: "\u0431\u0443\u043B\u043B\u0438\u0442", live: false, t0: this.tau, goals: this.goalsFor.length, shotSeen: false, round: next.round };
    }
    /* ---------------- public API ---------------- */
    get flipped() {
      return !!this.opts.flip;
    }
    /** the automatic switch to the carrier / the defender, turned on or off mid-period (a control preference) */
    setAutoSwitch(on) {
      this.opts.autoSwitch = on;
    }
    /** The way the manager's team attacks in presentation terms (+1: toward +x); undefined without a manager. */
    get attack() {
      const s = this.seats()[0]?.side ?? null;
      return s === null ? void 0 : s === 0 !== this.flipped ? 1 : -1;
    }
    /** The interactive rink is simulated as it is played: nothing to compute ahead. */
    ensure(_tau) {
    }
    get ended() {
      return this.mode === "end";
    }
    get lastTau() {
      return this.frames.length ? this.frames[this.frames.length - 1].tau : 0;
    }
    /** Events since the last call. */
    drain() {
      const o = this.out;
      this.out = [];
      return this.opts.kind === "so" ? o.filter((x) => x.type !== "shot") : o;
    }
    /** Advances real time by `dt` seconds (fixed internal steps of 1/60 s) with the manager's controls. */
    advance(dt, pad = NO_PAD) {
      if (this.mirror) return;
      this.stepAcc = Math.min(this.stepAcc + dt, 0.25);
      while (this.stepAcc >= STEP - 1e-9) {
        this.stepAcc -= STEP;
        this.step(typeof pad === "function" ? pad() : pad);
      }
    }
    /** Every skater and goalie of both teams (the guest's copy must know the same people). */
    agentIds() {
      return [...this.agents.keys()];
    }
    /** A copy for the online guest: built from the same options, its own opening frames dropped (the host's come). */
    static mirrorOf(opts) {
      const k = new _PlayRink(opts);
      k.mirror = true;
      k.frames.length = 0;
      k.plays.length = 0;
      k.releases.length = 0;
      k.clips.length = 0;
      return k;
    }
    /**
     * The host: everything new since the last call for the guest whose seat is `seat` (null when no new frame is due:
     * the frames go at `hz` per second, the guest's picture interpolates between them).
     */
    netTick(seat, hz = 30) {
      const gap = 1 / hz - 1e-6, frames = [];
      let last = this.sent.tau;
      for (const f of this.frames) if (f.tau > last + gap) {
        frames.push(f);
        last = f.tau;
      }
      if (!frames.length) return null;
      this.sent.tau = last;
      const fromEnd = (list, total, sentN) => total - sentN > 0 ? list.slice(Math.max(0, list.length - (total - sentN))) : [];
      const plays = fromEnd(this.plays, this.playN, this.sent.plays), releases = fromEnd(this.releases, this.releaseN, this.sent.releases);
      const clips = this.clips.slice(this.sent.clips).map((c) => c.e);
      this.sent.plays = this.playN;
      this.sent.releases = this.releaseN;
      this.sent.clips = this.clips.length;
      const wind = [];
      for (const a of this.agents.values()) if (a.act?.k === "windup" && a.on === "ice") wind.push([a.id, a.act.what, a.act.t0]);
      return {
        frames,
        plays,
        releases,
        clips,
        wind,
        tau: this.tau,
        clock: this.clock,
        mode: this.mode,
        score: [this.score[0], this.score[1]],
        shots: [this.shots[0], this.shots[1]],
        pulled: [this.pulled[0], this.pulled[1]],
        men: this.men(),
        boxed: this.boxed(),
        delayed: this.delayed,
        hud: this.hud(seat),
        aim: this.aimMarker(seat),
        to: this.timeoutNow(),
        tol: [this.timeoutLeft[0], this.timeoutLeft[1]],
        lines: [this.lineOn(0), this.lineOn(1)],
        ...this.opts.kind === "so" ? { so: { at: this.soAttempts.map((a) => ({ ...a })), st: this.shootout } } : {}
      };
    }
    /** The guest: the host's tick into this copy. */
    ingest(t) {
      for (const f of t.frames) if (!this.frames.length || f.tau > this.frames[this.frames.length - 1].tau) this.keep(f);
      for (const p of t.plays) this.plays.push(p);
      if (this.plays.length > 200) this.plays.splice(0, this.plays.length - 150);
      for (const r of t.releases) this.releases.push(r);
      for (const e of t.clips) this.clips.push({ e, clip: null });
      this.tau = t.tau;
      this.clock = t.clock;
      this.mode = t.mode;
      this.score[0] = t.score[0];
      this.score[1] = t.score[1];
      this.shots[0] = t.shots[0];
      this.shots[1] = t.shots[1];
      this.pulled[0] = t.pulled[0];
      this.pulled[1] = t.pulled[1];
      const wind = new Map(t.wind.map(([id, what, t0]) => [id, { what, t0 }]));
      for (const a of this.agents.values()) {
        const w = wind.get(a.id);
        if (w) a.act = { k: "windup", t0: w.t0, what: w.what };
        else if (a.act?.k === "windup") a.act = null;
      }
      this.remote = { hud: t.hud, aim: t.aim, men: t.men, boxed: t.boxed, delayed: t.delayed, to: t.to ?? null, lines: t.lines, so: t.so };
      if (t.so) this.soAttempts.splice(0, this.soAttempts.length, ...t.so.at);
      if (t.tol) this.timeoutLeft = [t.tol[0], t.tol[1]];
    }
    /** Skaters per side right now (in the box ones excluded, an extra attacker included). */
    men() {
      if (this.mirror) return this.remote?.men ?? [5, 5];
      return [this.skaters(0).length, this.skaters(1).length];
    }
    /** Men in the box per side with the time left on their penalties (period-clock seconds). */
    boxed() {
      if (this.mirror) return this.remote?.boxed ?? [[], []];
      const list = this.agentList;
      const b0 = [], b1 = [];
      for (let i = 0; i < list.length; i++) {
        const a = list[i];
        if (a.on !== "box" || a.coin) continue;
        (a.side === 0 ? b0 : b1).push({ id: a.id, left: Math.max(0, a.boxUntil - this.clock) });
      }
      if (b0.length > 1) b0.sort((p, q) => p.left - q.left);
      if (b1.length > 1) b1.sort((p, q) => p.left - q.left);
      return [b0, b1];
    }
    /** A delayed penalty is signalled against this side (the referee's arm is up). */
    get delayed() {
      if (this.mirror) return this.remote?.delayed ?? null;
      return this.pending.length ? this.pending[0].side : null;
    }
    /** On-ice skaters per side (ids), for the books. */
    ice() {
      return [this.skaters(0, true).map((a) => a.id), this.skaters(1, true).map((a) => a.id)];
    }
    goalieOn(s) {
      return this.goalieOf(s)?.id ?? null;
    }
    /** The manager's view of his controlled player: what each button does right now and the charge of a windup. */
    hud(seat = 0) {
      if (this.mirror) return this.remote?.hud ?? { ctl: null, power: 0, context: "defend", labels: { shoot: "\u0421\u0438\u043B\u043E\u0432\u043E\u0439", pass: "\u0421\u043C\u0435\u043D\u0430", deke: "\u041E\u0442\u0431\u043E\u0440" }, energy: 1, faceoff: false, foCue: null, foCall: null, move: null };
      const z = this.seats()[seat];
      if (z && z !== this.z) return this.as(z, () => this.hud(seat));
      const me = this.ctl ? this.agents.get(this.ctl) : void 0, s = z ? z.side : null;
      const p = this.puck;
      const lastG = this.goalsFor[this.goalsFor.length - 1], st = this.stopInfo;
      const context2 = this.mode === "stop" && st.reason === "goal" && s !== null && lastG?.side === s ? "celebrate" : this.mode === "stop" && st.reason !== "end" && st.reason !== "start" && st.reason !== "goal" && st.reason !== "so" ? "stop" : me && p.carrier === me ? "carry" : s !== null && (p.carrier?.side === s || p.passTo && p.passTo.side === s) ? "support" : "defend";
      const act = me?.act;
      const otLoad = me?.oneTimer && me.otAt !== void 0 && !act ? (me.otBy === "stick" ? stickPower : buttonPower)(this.tau - me.otAt) : 0;
      const power = act?.k === "windup" ? act.what === "shot" ? this.ss.back >= 0 ? stickPower(this.tau - this.ss.back) : buttonPower(this.tau - act.t0) : clamp2((this.tau - act.t0) / 0.5, 0, 1) : otLoad;
      const labels = context2 === "celebrate" ? { shoot: "\u0420\u0443\u043A\u0438", pass: "\u041A\u043E\u043B\u0435\u043D\u043E", deke: "\u041F\u0430\u043B\u0435\u0446" } : context2 === "carry" ? { shoot: "\u0411\u0440\u043E\u0441\u043E\u043A", pass: "\u041F\u0430\u0441", deke: "\u0424\u0438\u043D\u0442" } : context2 === "support" ? { shoot: "\u0412 \u043A\u0430\u0441\u0430\u043D\u0438\u0435", pass: "\u0414\u0430\u0439 \u043F\u0430\u0441", deke: "\u0424\u0438\u043D\u0442" } : { shoot: "\u0421\u0438\u043B\u043E\u0432\u043E\u0439", pass: "\u0421\u043C\u0435\u043D\u0430", deke: "\u041E\u0442\u0431\u043E\u0440" };
      const mv = me ? this.moveOf(me).mv : null;
      const fo = this.mode === "faceoff" ? this.fo : null;
      const foCue = fo && !fo.done && !fo.gather && s !== null ? this.tau >= fo.drop ? "now" : "ready" : null;
      const foCall = this.foCall && this.tau < this.foCall.until ? this.foCall.text : null;
      const move = act?.k === "deke" ? DEKE_NAME[act.kind] : act?.k === "poke" ? act.lift ? "\u043F\u043E\u0434\u0431\u0438\u043B \u043A\u043B\u044E\u0448\u043A\u0443" : "\u043E\u0442\u0431\u043E\u0440 \u043A\u043B\u044E\u0448\u043A\u043E\u0439" : me?.otHold && act?.k === "windup" ? "\u0449\u0435\u043B\u0447\u043E\u043A \u0432 \u043A\u0430\u0441\u0430\u043D\u0438\u0435 \u2014 \u0431\u0435\u0439!" : me?.oneTimer && !act ? "\u0437\u0430\u043C\u0430\u0445 \u0432 \u043A\u0430\u0441\u0430\u043D\u0438\u0435" : act?.k === "sweep" ? "\u043A\u043B\u044E\u0448\u043A\u0430 \u043F\u043E \u043B\u044C\u0434\u0443" : act?.k === "kick" ? "\u0448\u0430\u0439\u0431\u0430 \u043A\u043E\u043D\u044C\u043A\u043E\u043C" : mv === "dive" ? "\u0431\u0440\u043E\u0441\u043E\u043A \u043F\u043E\u0434 \u0448\u0430\u0439\u0431\u0443" : mv === "fight" ? "\u0434\u0440\u0430\u043A\u0430!" : me?.boardPlay ? "\u0438\u0433\u0440\u0430 \u0443 \u0431\u043E\u0440\u0442\u0430" : me?.protect ? "\u043F\u0440\u0438\u043A\u0440\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443" : me?.keepFa !== void 0 ? "\u043A\u043E\u043D\u0442\u0440\u043E\u043B\u044C \u043E\u0431\u0437\u043E\u0440\u0430" : context2 === "celebrate" ? this.celeb ? CELEB_NAME[this.celeb.kind] : "\u043F\u0440\u0430\u0437\u0434\u043D\u043E\u0432\u0430\u043D\u0438\u0435: \u2715 \u25CB \u25A1 \u25B3, L2, R2, R3" : null;
      return { ctl: this.ctl, power, context: context2, labels, energy: me?.energy ?? 1, faceoff: this.mode === "faceoff", foCue, foCall, move };
    }
    /** The manager hands his skater back to the AI (the rest of the period is simulated). */
    autopilot() {
      this.opts.userSide = null;
      this.opts.humans = void 0;
      for (const z of [this.seat0, ...this.twin ?? []]) z.ctl = null;
      this.twin = null;
      this.z = this.seat0;
    }
    /** Plays the rest of the block without the manager (fast: no presentation). */
    runToEnd(maxSteps = 2e5) {
      this.autopilot();
      for (let i = 0; i < maxSteps && !this.ended; i++) this.step(NO_PAD);
    }
    /** Pull (true) or return (false) side s's goalie. */
    setPulled(s, on) {
      this.pulled[s] = on;
    }
    /** Line change right now (at the next chance on the fly) for side s: everyone, only the forwards (NHL: offensive) or only the defence pair. */
    requestChange(s, who = "all") {
      this.changeNow[s] = this.changeNow[s] && this.changeNow[s] !== who ? "all" : who;
    }
    /** One atomic bench instruction; reused by pause UI and intermissions. */
    setCoachPlan(s, plan) {
      const p = COACH_PLANS[plan];
      this.forecheck[s] = p.forecheck === "aggressive" ? 1 : p.forecheck === "trap" ? -1 : 0;
      this.breakout[s] = p.breakout;
      this.attackStyle[s] = p.style;
      this.play("change", s, `\u041F\u043B\u0430\u043D: ${p.label}. ${p.risk}`);
    }
    shiftEnergy(s) {
      const men = this.skaters(s, false);
      return men.length ? men.reduce((sum, a) => sum + a.energy, 0) / men.length : 1;
    }
    /** D-pad: cycle the existing individual instructions. */
    cycleForecheck(s) {
      const v = this.forecheck[s] === 0 ? 1 : this.forecheck[s] === 1 ? -1 : 0;
      this.forecheck[s] = v;
      return FORECHECK_NAME[v + 1];
    }
    cycleBreakout(s) {
      this.breakout[s] = (this.breakout[s] + 1) % 3;
      return BREAKOUT_NAME[this.breakout[s]];
    }
    /** The frame both rinks draw at presentation time `tau` (interpolated between simulation steps). */
    frameAt(tau) {
      const f = this.frames;
      if (!f.length) return this.liveFrame(this.snapshot(), this.snapshot(), 0);
      if (tau >= f[f.length - 1].tau) return this.liveFrame(f[f.length - 1], f[f.length - 1], 0);
      if (tau <= f[0].tau) return this.liveFrame(f[0], f[0], 0);
      let lo = 0, hi = f.length - 1;
      while (hi - lo > 1) {
        const m = lo + hi >> 1;
        if (f[m].tau <= tau) lo = m;
        else hi = m;
      }
      return this.liveFrame(f[lo], f[hi], (tau - f[lo].tau) / (f[hi].tau - f[lo].tau || 1));
    }
    /** Presentation x (rink percent 0…100), mirrored when the teams have switched ends. */
    px(x) {
      return (this.opts.flip ? L - x : x) / 0.6;
    }
    liveFrame(a, b, u) {
      const flip = this.opts.flip, userSide = this.opts.userSide;
      const same = a === b || u === 0;
      const bIds = b.ids, bSk = b.sk, bLen = bIds.length;
      const skaters = new Array(a.sk.length);
      for (let i = 0; i < a.sk.length; i++) {
        const s = a.sk[i];
        let x = s.x, y = s.y, fa = s.fa, t = s;
        if (!same) {
          let j = -1;
          if (i < bLen && bIds[i] === s.id) j = i;
          else {
            for (let k = 0; k < bLen; k++) if (bIds[k] === s.id) {
              j = k;
              break;
            }
          }
          t = j < 0 ? s : bSk[j];
          const jump = Math.hypot(t.x - s.x, t.y - s.y) > 3;
          x = jump ? t.x : s.x + (t.x - s.x) * u;
          y = jump ? t.y : s.y + (t.y - s.y) * u;
          fa = s.fa + angDiff(s.fa, t.fa) * u;
        }
        const cf = Math.cos(fa);
        skaters[i] = {
          id: s.id,
          side: s.side,
          goalie: s.goalie || void 0,
          box: s.box || void 0,
          pos: { x: this.px(x), y: y / 0.3, h: 0 },
          dir: { x: flip ? -cf : cf, y: Math.sin(fa) },
          ctrl: t.ctrl && s.side === userSide || void 0,
          fall: t.fall || void 0,
          fallKind: t.fall ? t.fk : void 0,
          fallSide: t.fall && t.fk === "side" ? t.fs : void 0,
          check: t.check || void 0,
          poke: t.poke && !t.mv ? t.poke : void 0,
          deke: t.deke || void 0,
          move: t.mv ?? void 0,
          moveT: t.mv ? same || s.mv !== t.mv ? t.mt : s.mt + (t.mt - s.mt) * u : void 0,
          stagger: t.stag || void 0,
          staggerDir: t.stag && t.jk ? { x: flip ? -t.jx : t.jx, y: t.jy } : void 0,
          staggerK: t.stag && t.jk ? t.jk : void 0,
          stance: t.st ?? void 0,
          stanceT: t.st ? same || s.st !== t.st ? t.stT : s.stT + (t.stT - s.stT) * u : void 0,
          handle: t.hl ? same ? t.hl : s.hl + (t.hl - s.hl) * u : void 0,
          hop: t.hop ? same ? Math.max(0, t.hop) : Math.max(0, (s.hop || t.hop) + (t.hop - (s.hop || t.hop)) * u) : void 0,
          gate: t.gate ? true : void 0,
          fightWin: t.mv === "fight" && t.fw ? true : void 0
        };
      }
      let cap;
      for (let i = this.plays.length - 1; i >= 0; i--) {
        const p = this.plays[i];
        if (p.tau <= a.tau + 1e-9) {
          if (a.tau - p.tau < 2.6) cap = p;
          break;
        }
      }
      return {
        puck: { x: this.px(same ? a.px : a.px + (b.px - a.px) * u), y: (same ? a.py : a.py + (b.py - a.py) * u) / 0.3, h: same ? a.ph : a.ph + (b.ph - a.ph) * u },
        skaters,
        faceoff: a.stop === 1 || void 0,
        stopped: a.stop > 0 || void 0,
        carrier: a.carrier >= 0 ? a.ids[a.carrier] : null,
        caption: cap?.text,
        official: a.stop ? { x: this.px(a.ox), y: a.oy / 0.3, h: 0 } : void 0,
        dot: a.stop ? { x: this.px(a.dx), y: a.dy / 0.3, h: 0 } : void 0,
        psStage: a.stop && a.pst ? PS_STAGE[a.pst - 1] : void 0
      };
    }
    /** Game clock at presentation time (the match screen shows it). */
    /** The sound's seed (see SoundSource): the same on the host's rink and the guest's copy — both are built from the
     *  same options (the clubs, the period, the score), the simulation's seed is the host's alone. */
    get soundSeed() {
      const o = this.opts;
      if (o.seed !== void 0) return o.seed >>> 0;
      const key = `${o.home.id}|${o.away.id}|${o.kind ?? "reg"}|${o.period ?? 1}|${(o.score ?? [0, 0]).join(":")}`;
      let h = 2166136261;
      for (let i = 0; i < key.length; i++) {
        h ^= key.charCodeAt(i);
        h = Math.imul(h, 16777619);
      }
      return h >>> 0;
    }
    clockAt(tau) {
      const f = this.frames;
      if (!f.length) return this.clock;
      const fr = tau >= f[f.length - 1].tau ? f[f.length - 1] : f.find((x) => x.tau >= tau) ?? f[f.length - 1];
      return fr.clock;
    }
    netWorld(side) {
      return { x: this.motion.netX(side), z: 0 };
    }
    world(p) {
      return { x: (this.px(p.x) - 50) * RINK.length / 100, z: (p.y / 0.3 - 50) * RINK.width / 100 };
    }
    /** The goal sequence for the 3D replay (the frames of the 2D rink around the goal at `tau`). */
    goalClip(tau) {
      const c = this.clips.find((x) => Math.abs(x.e.tau - tau) < 1e-6);
      if (!c) return null;
      if (!c.clip && this.tau - c.e.tau >= 9.1) c.clip = this.buildClip(c.e);
      return c.clip ?? this.buildClip(c.e);
    }
    buildClip(e) {
      const startAt = Math.max(this.frames[0]?.tau ?? 0, e.tau - 7);
      const gestureFrames = this.frames.filter((f) => f.tau >= e.tau && f.tau <= e.tau + 9);
      let tail = 3.4;
      for (const f of gestureFrames) for (const a of f.sk) if (a.id === e.scorer && a.mv?.startsWith("cel"))
        tail = Math.max(tail, f.tau - e.tau + (1 - a.mt) * CELEB_DUR);
      const endAt = Math.min(this.lastTau, e.tau + Math.min(9, tail));
      const frames = this.frames.filter((f, i) => f.tau >= startAt - 1e-9 && f.tau <= endAt + 1e-9 && i % 2 === 0);
      if (frames.length < 3) return null;
      const at = frames.find((f) => f.tau >= e.tau - 1e-9) ?? frames[frames.length - 1];
      const duration = Math.max(0.5, endAt - startAt), norm3 = (t) => clamp2((t - startAt) / duration, 0, 1);
      const flip = this.opts.flip;
      const tracks = at.sk.filter((s) => !s.box).map((s) => {
        const keys = [];
        for (const f of frames) {
          const q = f.sk.find((x) => x.id === s.id);
          if (q && !q.box) {
            const cf = Math.cos(q.fa);
            keys.push({ t: norm3(f.tau), x: this.px(q.x), y: q.y / 0.3, h: 0, dir: { x: flip ? -cf : cf, y: Math.sin(q.fa) } });
          }
        }
        if (!keys.length) return null;
        if (keys[0].t > 0) keys.unshift({ ...keys[0], t: 0 });
        if (keys[keys.length - 1].t < 1) keys.push({ ...keys[keys.length - 1], t: 1 });
        return { id: s.id, side: s.side, goalie: s.goalie || void 0, keys };
      }).filter((t) => !!t);
      const puck = frames.map((f) => ({ t: norm3(f.tau), x: this.px(f.px), y: f.py / 0.3, h: f.ph }));
      const touches = [];
      let held = null;
      for (const f of frames) {
        const id = f.carrier >= 0 ? f.ids[f.carrier] : null, t = norm3(f.tau);
        if (id && id === held) touches[touches.length - 1].t1 = t;
        else if (id) touches.push({ id, t0: t, t1: t });
        held = id;
      }
      const celebrations = [];
      for (const f of frames) for (const a of f.sk) {
        if (f.tau < e.tau || a.id !== e.scorer || !a.mv?.startsWith("cel")) continue;
        const t0 = norm3(f.tau), start = (f.tau - a.mt * CELEB_DUR - startAt) / duration;
        const last = celebrations.at(-1);
        if (last && last.id === a.id && last.kind === a.mv && Math.abs(last.start - start) < 0.01)
          last.t1 = Math.min(1, t0 + 1 / 30 / duration);
        else celebrations.push({ id: a.id, kind: a.mv, t0, t1: Math.min(1, t0 + 1 / 30 / duration), start });
      }
      const labels = { wrist: "\u041A\u0438\u0441\u0442\u0435\u0432\u043E\u0439 \u0431\u0440\u043E\u0441\u043E\u043A", snap: "\u0411\u0440\u043E\u0441\u043E\u043A \u0441 \u0445\u043E\u0434\u0443", slap: "\u0429\u0435\u043B\u0447\u043E\u043A", tip: "\u041F\u043E\u0434\u0441\u0442\u0430\u0432\u043B\u0435\u043D\u0438\u0435 \u043D\u0430 \u043F\u044F\u0442\u0430\u043A\u0435", rebound: "\u0414\u043E\u0431\u0438\u0432\u0430\u043D\u0438\u0435", backhand: "\u0411\u0440\u043E\u0441\u043E\u043A \u0441 \u043D\u0435\u0443\u0434\u043E\u0431\u043D\u043E\u0439" };
      return { label: e.strength === "EN" ? "\u0411\u0440\u043E\u0441\u043E\u043A \u0432 \u043F\u0443\u0441\u0442\u044B\u0435 \u0432\u043E\u0440\u043E\u0442\u0430" : labels[e.kind], duration, celebrations, release: norm3(e.release), goal: norm3(e.tau), tracks, puck, scorer: e.scorer, attacking: e.side, bodies: true, dir: e.side === 0 !== this.flipped ? 1 : -1, touches, shot: e.kind };
    }
    /* ---------------- set-up ---------------- */
    validSkater(id) {
      const p = id ? this.P[id] : void 0;
      return !!p && p.position !== "G" && !p.inVhl && !this.agents.get(id)?.ejected;
    }
    agent(id, side, goalie = false) {
      let a = this.agents.get(id);
      if (a) return a;
      const p = this.P[id];
      const skate = sk(p, "skating");
      const Lu = this.opts.lineups[side];
      const kindD = !goalie && (Lu.D.some((x) => x.includes(id)) || Lu.u20D === id || !Lu.F.some((x) => x.includes(id)) && p?.position === "D");
      a = {
        id,
        side,
        goalie,
        name: p?.name ?? id,
        hand: p?.hand === "L" ? -1 : 1,
        kindD,
        role: goalie ? "G" : kindD ? "LD" : "C",
        x: this.bench[side].x,
        y: this.bench[side].y,
        vx: 0,
        vy: 0,
        fa: side ? Math.PI : 0,
        max: goalie ? 4.4 : 7 + (skate - 60) * 0.05,
        acc: goalie ? 14 : 5.4 + (skate - 60) * 0.045,
        shoot: sk(p, "shooting"),
        pass: sk(p, "passing"),
        hands: sk(p, "puckControl", sk(p, "puckHandling")),
        check: sk(p, "checking"),
        def: sk(p, "defense"),
        bal: sk(p, "checking") * 0.5 + skate * 0.3 + sk(p, "endurance", 70) * 0.2,
        fo: sk(p, "puckControl", 62) * 0.45 + sk(p, "checking") * 0.3 + sk(p, "passing") * 0.25,
        endur: sk(p, "endurance", 70),
        ovr: p?.overall ?? 70,
        rebound: sk(p, "reboundControl", 70),
        arch: archetypeOf(p),
        star: starOf(p),
        energy: goalie ? 1 : this.energyCeiling(side),
        on: "bench",
        leaving: false,
        boxUntil: 0,
        stun: 0,
        fall: 0,
        act: null,
        cool: 0,
        ownAt: -9,
        fallK: "back",
        fallS: 1,
        fallAt: -9,
        manual: false,
        wx: 0,
        wy: 0,
        sprint: false,
        tx: this.bench[side].x,
        ty: this.bench[side].y,
        urg: 0.6,
        back: false,
        decideAt: 0,
        carryT: null,
        lastPuck: -9,
        spot: -1,
        rolled: -1,
        oneTimer: false,
        dekeBeat: -9,
        dekeF: 1.6,
        dekeR: 6,
        stagger: 0
      };
      if (this.agents.has(id)) {
        const prev = this.agents.get(id);
        const idx = this.agentList.indexOf(prev);
        if (idx >= 0) this.agentList[idx] = a;
        else this.agentList.push(a);
      } else this.agentList.push(a);
      this.agents.set(id, a);
      return a;
    }
    onIce(side) {
      const out = [], list = this.agentList;
      for (let i = 0; i < list.length; i++) {
        const a = list[i];
        if (a.on === "ice" && (side === void 0 || a.side === side)) out.push(a);
      }
      return out;
    }
    /** Skaters of a side on the ice (not the goalie); `withLeaving` also counts men on their way to the bench. */
    skaters(side, withLeaving = true) {
      const out = [], list = this.agentList;
      for (let i = 0; i < list.length; i++) {
        const a = list[i];
        if (a.on === "ice" && a.side === side && !a.goalie && (withLeaving || !a.leaving)) out.push(a);
      }
      return out;
    }
    goalieOf(side) {
      const list = this.agentList;
      for (let i = 0; i < list.length; i++) {
        const a = list[i];
        if (a.on === "ice" && a.side === side && a.goalie && !a.leaving) return a;
      }
      return null;
    }
    /** men serving penalties that leave the team short (a coincidental major — a fight — does not) */
    boxCount(side) {
      let n = 0;
      const list = this.agentList;
      for (let i = 0; i < list.length; i++) {
        const a = list[i];
        if (a.side === side && a.on === "box" && !a.coin) n++;
      }
      return n;
    }
    /** How many skaters side s should have: five (three in the 3-on-3 overtime) less the men in the box. */
    /** Period-clock seconds per real second now: the special-teams clock while the sides are uneven (penalties). */
    clockRate() {
      const pc = this.opts.penaltyClock ?? "period";
      if (pc === "period" || this.manpower(0) === this.manpower(1)) return this.rate;
      return Math.min(this.rate, pc === "real" ? 1 : pc);
    }
    manpower(s) {
      const mine = Math.min(2, this.boxCount(s)), theirs = Math.min(2, this.boxCount(1 - s));
      if (this.opts.kind === "ot3") return clamp2(3 + Math.max(0, theirs - mine), 3, 5);
      return 5 - mine;
    }
    play(kind, side, text, who) {
      this.plays.push({ tau: this.tau, g: this.clock, kind, side, player: who?.id, text });
      this.playN++;
      if (this.plays.length > 200) this.plays.splice(0, 50);
    }
    boxSeat(a) {
      const n = [...this.agents.values()].filter((b) => b.side === a.side && b.on === "box" && b !== a).length;
      return { x: this.box[a.side].x + (a.side ? 1 : -1) * (0.8 + n * 1), y: 31.4 };
    }
    /** The unit side s should have on the ice for the current manpower: ids, forwards first. */
    unitFor(s) {
      const n = this.manpower(s), other = this.manpower(1 - s), Lu = this.opts.lineups[s];
      const free2 = (id) => this.validSkater(id) && this.agents.get(id)?.on !== "box";
      let ids;
      if (n > other && n >= 4 && this.opts.kind !== "ot3") ids = (this.ppIdx[s] % 2 ? Lu.pp2 : Lu.pp1).slice(0, n);
      else if (n < other && n <= 4 && this.opts.kind !== "ot3") ids = n === 4 ? (this.ppIdx[s] % 2 ? Lu.pk2 : Lu.pk1).slice(0, 4) : [Lu.pk1[0] ?? null, ...Lu.pk1.slice(2, 4)];
      else {
        const F = Lu.F[this.lineIdx[s] % Math.max(1, Lu.F.length)] ?? [], D = Lu.D[this.pairIdx[s] % Math.max(1, Lu.D.length)] ?? [];
        ids = n >= 5 ? [...F, ...D] : n === 4 ? [F[0], F[1], ...D] : [F[0], F[1], D[0]];
        if (n > 5) ids.push(F[2]);
      }
      const swap = this.sub[s];
      const out = [...new Set(ids.map((id) => id && swap.has(id) && free2(swap.get(id)) ? swap.get(id) : id).filter(free2))];
      const wantD = n >= 4 ? 2 : 1;
      const pool = [...Lu.F.flat(), ...Lu.D.flat(), Lu.u20F, Lu.u20D].filter(free2);
      while (out.length < n) {
        const needD = out.filter((id) => this.agents.get(id)?.kindD).length < wantD && out.length >= n - wantD;
        const next = pool.find((id) => !out.includes(id) && !!this.agents.get(id)?.kindD === needD && (this.agents.get(id)?.energy ?? 0) > 0.3) ?? pool.find((id) => !out.includes(id));
        if (!next) break;
        out.push(next);
      }
      return out.slice(0, n);
    }
    /** Puts side s's unit on the ice (at a whistle: an instant change; the faceoff places everybody). */
    setUnit(s, force = false, hop = true) {
      const want = this.unitFor(s);
      const extra = this.pulled[s] && this.goalieOf(s) === null;
      const cur = this.skaters(s);
      if (!force && cur.length === want.length + (extra ? 1 : 0) && want.every((id) => cur.some((a) => a.id === id))) return;
      for (const a of cur) if (!want.includes(a.id)) {
        a.on = "bench";
        a.leaving = false;
        a.act = null;
      }
      let k = 0;
      for (const id of want) {
        const a = this.agents.get(id);
        if (a.on !== "ice") {
          const x = this.bench[s].x + (k++ - 2) * 0.9, y = this.bench[s].y + 1;
          if (hop) {
            this.stepOn(a, x, y, true);
            if (a.inGate) {
              const q = [...this.onIce(s)].filter((b) => b !== a && b.inGate && b.hopTo !== void 0 && b.hopTo > this.tau && Math.abs(b.x - a.x) < 0.5).length;
              a.hopTo += q * 0.45;
              a.y += q * 0.25;
            }
          } else {
            a.on = "ice";
            a.x = x;
            a.y = y;
            a.vx = 0;
            a.vy = 0;
          }
        }
        a.leaving = false;
      }
      if (extra) this.addExtra(s);
      this.assignRoles(s);
    }
    /** Facing out from the bench onto the ice. */
    toIce(s) {
      return Math.sign(MID2 - this.bench[s].y) >= 0 ? Math.PI / 2 : -Math.PI / 2;
    }
    /**
     * A man comes onto the ice at (x, y) by the bench: over the boards on the fly, through the bench door at a whistle
     * (`door`). He stands there while the 3D picture shows him getting out of the bench (the frames carry `hop`), and
     * only then skates — never sliding off before he is on the ice.
     */
    stepOn(a, x, y, door, gate = this.viaGate(a, door)) {
      a.on = "ice";
      a.leaving = false;
      a.act = null;
      a.inGate = gate;
      a.outGate = void 0;
      const b = this.bench[a.side];
      if (gate) {
        x = b.x + (x < b.x ? -BENCH_DOOR : BENCH_DOOR);
        y = b.y + 0.6;
      } else x = b.x + Math.max(-HOP_SPAN, Math.min(HOP_SPAN, x - b.x));
      a.x = x;
      a.y = y;
      a.vx = 0;
      a.vy = 0;
      a.fa = this.toIce(a.side);
      a.hopTo = this.tau + (gate ? door ? HOP_DOOR : HOP_GATE : HOP_FLY);
    }
    /**
     * Over the boards or through the gate: at a whistle most of them walk out of the door; on the fly the forwards hop
     * the boards and the defencemen mostly come and go through the door; a goalie always uses it. (A hash of the man and
     * his trip count, not a roll: the play's random stream stays as it was.)
     */
    viaGate(a, whistle) {
      if (a.goalie) return true;
      const n = a.trips = (a.trips ?? 0) + 1;
      let h = 2166136261 ^ n * 2654435761;
      for (let i = 0; i < a.id.length; i++) h = Math.imul(h ^ a.id.charCodeAt(i), 16777619);
      const r = (h >>> 0) % 1e3 / 1e3;
      return r < (whistle ? 0.7 : a.kindD ? 0.65 : 0.12);
    }
    /** Where a man coming off heads: the nearer bench door (through the gate) or the nearest stretch of the bench front. */
    offSpot(a) {
      const b = this.bench[a.side];
      a.outGate ?? (a.outGate = this.viaGate(a, this.mode !== "play"));
      if (a.outGate) return { x: b.x + (a.x < b.x ? -BENCH_DOOR : BENCH_DOOR), y: b.y + 0.3 };
      return { x: b.x + Math.max(-HOP_SPAN, Math.min(HOP_SPAN, a.x - b.x)), y: b.y + 0.5 };
    }
    addExtra(s) {
      const Lu = this.opts.lineups[s];
      const id = [...Lu.F.flat(), ...Lu.D.flat()].find((x) => this.validSkater(x) && this.agents.get(x)?.on === "bench");
      if (!id) return;
      const a = this.agents.get(id);
      this.stepOn(a, this.bench[s].x, this.bench[s].y + 1, this.mode !== "play");
    }
    assignRoles(s) {
      const list = this.skaters(s, false);
      const F = list.filter((a) => !a.kindD), D = list.filter((a) => a.kindD);
      const fr = ["C", "LW", "RW"], dr = ["LD", "RD"];
      F.forEach((a, i) => {
        a.role = fr[i] ?? "RW";
      });
      D.forEach((a, i) => {
        a.role = dr[i] ?? "RD";
      });
    }
    /* ---------------- whistles and faceoffs ---------------- */
    startStop(reason, dot, wait = 1.3, icingSide = null) {
      this.mode = "stop";
      this.stopInfo = { reason, dot, until: this.tau + wait, icingSide };
      const p = this.puck;
      this.held = null;
      if (reason !== "goal") {
        p.dead = true;
        if (p.carrier) {
          const c = p.carrier;
          p.carrier = null;
          p.vx = c.vx * 0.85;
          p.vy = c.vy * 0.85;
          p.h = 0;
          p.vh = 0;
        }
      }
      p.shot = null;
      p.passTo = null;
      p.passBy = null;
      p.icing = null;
      for (const a of this.onIce()) {
        if (a.act?.k !== "deke") a.act = null;
        a.oneTimer = false;
      }
      if (this.pending.length) {
        const list = this.pending;
        this.pending = [];
        for (const pen of list) this.assess(pen);
      }
    }
    /** The penalty kind of a call: given, else from its minutes (a major for a dangerous foul brings the automatic ДдКМ). */
    callOf(pen) {
      if (pen.kind) return { kind: pen.kind, reason: pen.reason, ...pen.plus ? { plus: pen.plus } : {} };
      if (pen.min === 5) return { kind: "major", reason: pen.reason, plus: pen.plus ?? "game" };
      return { kind: pen.min === 4 ? "double" : pen.reason === PEN_REASON.bench ? "bench" : "minor", reason: pen.reason, ...pen.plus ? { plus: pen.plus } : {} };
    }
    assess(pen, coin = false) {
      const g = pen.player.goalie ? pen.player : null;
      const a = g ? this.skaters(g.side, false).filter((x) => x.on === "ice" && !x.coin).sort((u, v) => (u.kindD ? 1 : 0) - (v.kindD ? 1 : 0))[0] : pen.player;
      if (!a || a.on !== "ice") return;
      if (pen.ps && !coin && pen.ps.on === "ice" && !pen.ps.ejected) {
        this.awardPenaltyShot(pen);
        return;
      }
      const call = coin ? { kind: "major", reason: pen.reason } : this.callOf(pen);
      if (!coin && !call.plus && (call.kind === "minor" || call.kind === "double") && this.rand() < (call.reason === PEN_REASON.rough ? 0.08 : 0.02)) call.plus = "misconduct";
      const short = coin ? 0 : SHORT_MIN[call.kind], out = !coin && ejects(call);
      a.coin = coin || short === 0;
      a.on = "box";
      a.leaving = false;
      a.act = null;
      a.boxUntil = this.clock + (short ? short : call.kind === "misconduct" ? 10 : 20) * 60;
      a.boxMin = coin ? pen.min : short === 4 ? 4 : short === 5 ? 5 : 2;
      a.ejected = out || void 0;
      a.miscUntil = call.plus === "misconduct" ? a.boxUntil + 600 : void 0;
      if (this.early[a.side]?.leaver === a || this.early[a.side]?.id === a.id) this.early[a.side] = null;
      if (coin) {
        this.play("penalty", pen.side, `${a.name} \u2014 ${pen.reason} (5 \u043C\u0438\u043D, \u0432\u0437\u0430\u0438\u043C\u043D\u044B\u0435: \u0441\u043E\u0441\u0442\u0430\u0432\u044B \u0440\u0430\u0432\u043D\u044B\u0435)`, a);
        a.boxGo = true;
        a.stun = 0;
        a.fall = 0;
        this.out.push({ type: "penalty", side: pen.side, player: a.id, min: pen.min, reason: pen.reason, coin: true });
        for (const z of this.seats()) if (z.ctl === a.id) z.ctl = null;
        return;
      }
      a.boxGo = true;
      a.stun = 0;
      a.fall = 0;
      if (this.puck.carrier === a) this.puck.carrier = null;
      this.out.push({ type: "penalty", side: pen.side, player: (g ?? a).id, min: short || (call.kind === "misconduct" ? 10 : 20), reason: pen.reason, kind: call.kind, ...call.plus ? { plus: call.plus } : {} });
      const len = penLength(call);
      this.play("penalty", pen.side, `\u0423\u0434\u0430\u043B\u0435\u043D\u0438\u0435: ${(g ?? a).name} \u2014 ${pen.reason}${call.kind === "bench" ? " (\u043C\u0430\u043B\u044B\u0439 \u0441\u043A\u0430\u043C\u0435\u0435\u0447\u043D\u044B\u0439)" : ""}, ${len}${out ? " \u2014 \u0434\u043E \u043A\u043E\u043D\u0446\u0430 \u043C\u0430\u0442\u0447\u0430" : ""}${g ? ` (\u043E\u0442\u0431\u044B\u0432\u0430\u0435\u0442 ${a.name})` : ""}`, a);
      if (short) {
        this.ppIdx[1 - pen.side] = 0;
        this.ppIdx[pen.side] = 0;
      }
      for (const z of this.seats()) if (z.ctl === a.id) z.ctl = null;
    }
    stepStop() {
      if (this.prep && !this.fightOn) {
        this.stepPrep();
        return;
      }
      const st = this.stopInfo, fg = this.fightOn;
      const ring = fg ? { x: (fg.a.x + fg.b.x) / 2, y: (fg.a.y + fg.b.y) / 2 } : null;
      for (const a of this.onIce()) {
        if (a.goalie) {
          this.goalieTarget(a);
          continue;
        }
        a.manual = false;
        if (fg && ring && (a === fg.a || a === fg.b)) {
          const o = a === fg.a ? fg.b : fg.a, d = dist(a, o) || 1, sw = Math.sin((this.tau - fg.t0) * 1.3) * 0.35;
          const u = this.tau - fg.t0, half = 0.42 - 0.03 * smooth01((u - 1.3) / 0.5) * (1 - smooth01((u - FIGHT_DUR + 1.2) / 0.3));
          a.tx = ring.x + (a.x - o.x) / d * half - (a.y - o.y) / d * sw;
          a.ty = ring.y + (a.y - o.y) / d * half + (a.x - o.x) / d * sw;
          a.urg = 0.45;
          a.fa += angDiff(a.fa, Math.atan2(o.y - a.y, o.x - a.x)) * 0.3;
          continue;
        }
        if (ring && dist(a, ring) < 4.5) {
          const d = dist(a, ring) || 1;
          a.tx = ring.x + (a.x - ring.x) / d * 5;
          a.ty = ring.y + (a.y - ring.y) / d * 5;
          a.urg = 0.5;
          continue;
        }
        if (st.reason === "goal" && this.goalsFor.length) {
          const g = this.goalsFor[this.goalsFor.length - 1], sc = this.agents.get(g.id);
          if (sc && a.side === g.side && a !== sc) {
            a.tx = sc.x - (sc.x - a.x) * 0.25;
            a.ty = sc.y - (sc.y - a.y) * 0.25;
            a.urg = 0.7;
          } else if (a === sc) {
            const t = inside({ x: a.x + a.vx * 0.6, y: a.y + a.vy * 0.6 }, 2);
            a.tx = t.x;
            a.ty = t.y;
            a.urg = 0.5;
          } else {
            a.tx = a.x;
            a.ty = a.y;
            a.urg = 0.3;
          }
        } else {
          a.tx = a.x + a.vx * 0.15;
          a.ty = a.y + a.vy * 0.15;
          a.urg = 0.3;
        }
      }
      for (const a of this.onIce()) this.move(a);
      if (fg) {
        for (const a of [fg.a, fg.b]) if (a.stun <= 0) a.fa += angDiff(a.fa, Math.atan2((a === fg.a ? fg.b : fg.a).y - a.y, (a === fg.a ? fg.b : fg.a).x - a.x)) * 0.5;
      }
      this.collide();
      if (this.puck.inNet !== null) this.netPuck();
      else if (this.held) this.holdPuck();
      else this.deadSlide();
      if (fg) this.stepFight();
      if (this.tau < st.until || this.fightOn) return;
      if (this.opts.kind === "so") {
        if (this.ps && !this.ps.live) this.beginPrep();
        else if (!this.ps) this.finish();
        return;
      }
      if (st.reason === "end" || st.reason === "goal" && this.opts.kind !== "reg" && this.goalsFor.length) {
        if (this.toPending !== null) {
          this.timeoutLeft[this.toPending] = true;
          this.toPending = null;
        }
        this.finish();
        return;
      }
      if (this.ps && !this.ps.live) {
        this.beginPrep();
        return;
      }
      if (st.reason !== "start") this.aiTimeout(st.icingSide);
      if (this.toPending !== null && st.reason !== "start") {
        this.beginTimeout(this.toPending, st.dot, st.icingSide);
        return;
      }
      this.setupFaceoff(st.dot, st.icingSide, st.reason !== "start");
    }
    /** The foul on a breakaway: no power play — the man fouled takes a penalty shot after the whistle. */
    awardPenaltyShot(pen) {
      const v = pen.ps, a = pen.player;
      this.ps = { shooter: v, side: v.side, fouler: a, reason: pen.reason, live: false, t0: this.tau, goals: this.goalsFor.length, shotSeen: false };
      this.play("penalty", a.side, `\u0428\u0442\u0440\u0430\u0444\u043D\u043E\u0439 \u0431\u0440\u043E\u0441\u043E\u043A! ${a.name} \u2014 ${pen.reason} \u043F\u0440\u0438 \u0432\u044B\u0445\u043E\u0434\u0435 \u043E\u0434\u0438\u043D \u043D\u0430 \u043E\u0434\u0438\u043D. \u0418\u0441\u043F\u043E\u043B\u043D\u044F\u0435\u0442 ${v.name}`, a);
      this.stopInfo.until = Math.max(this.stopInfo.until, this.tau + 2.5);
    }
    beginPrep() {
      this.celeb = null;
      const so = this.opts.kind === "so";
      this.prep = { stage: "away", t0: this.tau, min: so && this.soAttempts.length ? PS_PREP.away : PS_PREP.ref };
      for (const a of this.onIce()) if (!a.goalie && a !== this.ps.shooter) {
        a.leaving = true;
        a.act = null;
      }
      for (const z of this.seats()) z.ctl = null;
    }
    /** The penalty shot being got ready (see `prep`), a step of it. */
    stepPrep() {
      const pr = this.prep, ps = this.ps, sh = ps.shooter, s = ps.side, t = this.tau - pr.t0, p = this.puck;
      const spot = loc(s, { x: RED - 1, y: MID2 });
      for (const a of this.onIce()) {
        if (a.goalie) {
          this.goalieTarget(a);
          continue;
        }
        a.manual = false;
        a.back = false;
        if (a === sh) {
          const w = pr.stage === "away" ? loc(s, { x: RED - 6, y: MID2 - 4 }) : spot;
          a.tx = w.x;
          a.ty = w.y;
          a.urg = pr.stage === "away" ? 0.5 : 0.7;
          continue;
        }
        a.tx = this.bench[a.side].x;
        a.ty = this.bench[a.side].y + 0.5;
        a.urg = 0.75;
        if (dist(a, this.bench[a.side]) < 2.4) {
          a.on = "bench";
          a.leaving = false;
          a.act = null;
        }
      }
      for (const a of this.onIce()) this.move(a);
      if (sh.on === "ice" && (pr.stage === "skate" || pr.stage === "set") && dist(sh, spot) < 1.2) sh.fa += angDiff(sh.fa, s ? Math.PI : 0) * 0.15;
      this.collide();
      if (pr.stage === "away") {
        if (p.inNet !== null) this.netPuck();
        else if (this.held) this.holdPuck();
        else this.deadSlide();
      } else {
        const k = pr.stage === "place" ? clamp2(1 - t / 0.9, 0, 1) : 0;
        this.held = null;
        p.inNet = null;
        p.carrier = null;
        p.shot = null;
        p.passTo = null;
        p.dead = true;
        p.x = RED;
        p.y = MID2;
        p.h = 0.95 * k;
        p.vx = 0;
        p.vy = 0;
        p.vh = 0;
      }
      const others = this.onIce().filter((a) => !a.goalie && a !== sh);
      const next = (stage) => {
        pr.stage = stage;
        pr.t0 = this.tau;
      };
      if (pr.stage === "away") {
        if (t > PS_PREP.cap) for (const a of others) {
          a.on = "bench";
          a.leaving = false;
          a.act = null;
        }
        if (t >= pr.min && !this.onIce().some((a) => !a.goalie && a !== sh)) next("place");
      } else if (pr.stage === "place") {
        if (t >= PS_PREP.place) {
          next("skate");
          if (sh.on !== "ice") this.stepOn(sh, this.bench[s].x, this.bench[s].y + 1, true);
        }
      } else if (pr.stage === "skate") {
        const ready = dist(sh, spot) < 0.45 && Math.hypot(sh.vx, sh.vy) < 0.8;
        if (t > PS_PREP.cap && !ready) {
          sh.x = spot.x;
          sh.y = spot.y;
          sh.vx = 0;
          sh.vy = 0;
        }
        if (ready || t > PS_PREP.cap) next("set");
      } else if (t >= PS_PREP.set) {
        this.prep = null;
        this.startPenaltyShot();
      }
    }
    /** The shooter (set behind the puck at centre ice) takes it, the goalie in his net: go. */
    startPenaltyShot() {
      const ps = this.ps, s = ps.side, o = 1 - s, sh = ps.shooter;
      this.held = null;
      this.celeb = null;
      for (const a of this.onIce()) if (!a.goalie && a !== sh) {
        a.on = "bench";
        a.leaving = false;
        a.act = null;
        a.x = this.bench[a.side].x;
        a.y = this.bench[a.side].y;
        a.vx = 0;
        a.vy = 0;
      }
      for (const side of [0, 1]) {
        const g = this.goalieOf(side);
        if (g) {
          const n = loc(side, { x: GOAL2 + 1, y: MID2 });
          g.x = n.x;
          g.y = n.y;
          g.vx = 0;
          g.vy = 0;
          g.fa = side ? Math.PI : 0;
          g.act = null;
        }
      }
      const at = loc(s, { x: RED - 1, y: MID2 });
      if (sh.on !== "ice" || dist(sh, at) > 1.5) {
        sh.x = at.x;
        sh.y = at.y;
        sh.vx = 0;
        sh.vy = 0;
      }
      sh.on = "ice";
      sh.hopTo = void 0;
      sh.fa = s ? Math.PI : 0;
      sh.vx += Math.cos(sh.fa) * 1.2;
      sh.act = null;
      sh.stun = 0;
      sh.fall = 0;
      sh.stagger = 0;
      sh.leaving = false;
      const p = this.puck;
      p.dead = false;
      p.inNet = null;
      p.shot = null;
      p.passTo = null;
      p.passBy = null;
      p.icing = null;
      p.h = 0;
      p.vh = 0;
      p.vx = 0;
      p.vy = 0;
      p.x = 30;
      p.y = MID2;
      p.carrier = sh;
      p.last = sh;
      sh.ownAt = this.tau;
      for (const z of this.seats()) z.ctl = z.side === s ? sh.id : null;
      ps.live = true;
      ps.t0 = this.tau;
      ps.goals = this.goalsFor.length;
      ps.shotSeen = false;
      this.mode = "play";
      void o;
    }
    /** The penalty shot ends: a goal (the usual goal stoppage follows), a save, the puck lost or going back, too long. */
    penaltyShotWatch() {
      const ps = this.ps, p = this.puck, sh = ps.shooter, s = ps.side, o = 1 - s;
      if (p.shot) ps.shotSeen = true;
      const goal = this.goalsFor.length > ps.goals;
      const back = p.carrier === sh && loc(s, { x: p.x + p.vx, y: 0 }).x < loc(s, p).x - 0.6 && loc(s, sh).x > RED + 3;
      const over = goal || ps.shotSeen && !p.shot || this.held !== null || p.carrier !== sh && !p.shot && this.tau - ps.t0 > 1 || back || this.tau - ps.t0 > 14;
      if (!over) return;
      this.ps = null;
      if (this.opts.kind === "so") {
        const a = { side: s, shooter: sh.id, goalie: this.goalieOf(o)?.id ?? null, goal, round: ps.round ?? 1 };
        this.soAttempts.push(a);
        const so = soTally(this.soAttempts);
        this.out.push({ type: "soAttempt", ...a, so });
        this.play(goal ? "goal" : "freeze", s, `\u0411\u0443\u043B\u043B\u0438\u0442, ${a.round}-\u0439 \u0440\u0430\u0443\u043D\u0434: ${sh.name} \u2014 ${goal ? "\u0413\u041E\u041B!" : "\u043D\u0435 \u0437\u0430\u0431\u0438\u043B"}. \u0421\u0435\u0440\u0438\u044F ${so[0]}:${so[1]}`, sh);
        this.soQueue();
        if (!goal && this.mode === "play") this.startStop("so", { x: 30, y: 15 }, 1.8);
        else if (goal) this.stopInfo.until = Math.max(this.stopInfo.until, this.tau + 2.6);
        return;
      }
      this.out.push({ type: "penaltyShot", side: s, shooter: sh.id, goalie: this.goalieOf(o)?.id ?? null, goal, ...ps.fouler ? { fouler: ps.fouler.id } : {}, reason: ps.reason });
      if (goal) return;
      this.play("freeze", o, `\u0428\u0442\u0440\u0430\u0444\u043D\u043E\u0439 \u0431\u0440\u043E\u0441\u043E\u043A \u043D\u0435 \u0440\u0435\u0430\u043B\u0438\u0437\u043E\u0432\u0430\u043D: ${sh.name}`, sh);
      if (this.mode === "play") this.startStop("freeze", zoneDot(o, MID2), 1.4);
    }
    /**
     * A timeout (one per team per match): at a stoppage at once, in play at the next whistle. Both teams go to their
     * benches for 30 seconds, the coach draws on his card, the men out there get their breath back. Returns what
     * happened: 'now', 'next' (at the next whistle), or null (none left / not now).
     */
    callTimeout(s) {
      if (this.mirror || !this.timeoutLeft[s] || this.mode === "end" || this.mode === "timeout" || this.toPending !== null) return null;
      this.timeoutLeft[s] = false;
      if (this.mode === "faceoff" && this.fo && !this.fo.done) {
        this.beginTimeout(s, this.fo.dot, null);
        return "now";
      }
      this.toPending = s;
      return this.mode === "stop" ? "now" : "next";
    }
    /** Online: seat `i`'s player is in his menu (away) or back; meanwhile the AI skates his whole team. */
    setAway(i, on) {
      const z = this.seats()[i];
      if (z) {
        z.away = on;
        if (on) z.ctl = null;
      }
    }
    /** Ends the timeout now (the manager skips the rest). */
    endTimeout() {
      if (this.toInfo) this.toInfo.until = Math.min(this.toInfo.until, this.tau);
    }
    /** The timeout under way: whose and the seconds left (null: none). */
    timeoutNow() {
      if (this.mirror) return this.remote?.to ?? null;
      return this.mode === "timeout" && this.toInfo ? { side: this.toInfo.side, left: Math.max(0, this.toInfo.until - this.tau) } : null;
    }
    /** The AI bench's timeouts: its tired men pinned after an icing, or late in the game a goal or two down. */
    aiTimeout(icingSide) {
      if (this.toPending !== null) return;
      for (const s of [0, 1]) {
        if (this.human(s) || !this.timeoutLeft[s]) continue;
        const men = this.skaters(s, false), e = men.length ? men.reduce((m, a) => m + a.energy, 0) / men.length : 1;
        const diff = (this.opts.score?.[1 - s] ?? 0) + this.score[1 - s] - (this.opts.score?.[s] ?? 0) - this.score[s];
        const late = this.opts.kind === "reg" && (this.opts.period ?? 1) >= 3 && this.len - this.clock < 90;
        const pinned = icingSide === s && e < 0.5 && ((this.opts.period ?? 1) >= 2 || this.clock > this.len / 2) && this.rand() < 0.5;
        if (pinned || late && diff >= 1 && diff <= 2 && this.rand() < 0.5) {
          this.timeoutLeft[s] = false;
          this.toPending = s;
          return;
        }
      }
    }
    beginTimeout(s, dot, icingSide) {
      this.toPending = null;
      this.mode = "timeout";
      this.toInfo = { side: s, dot, icingSide, until: this.tau + TIMEOUT_SEC, t0: this.tau };
      const p = this.puck;
      p.dead = true;
      p.carrier = null;
      p.shot = null;
      p.passTo = null;
      p.icing = null;
      for (const a of this.onIce()) {
        a.act = null;
        a.manual = false;
        a.oneTimer = false;
        a.hopTo = void 0;
      }
      this.out.push({ type: "timeout", side: s });
      this.play("timeout", s, `\u0422\u0430\u0439\u043C-\u0430\u0443\u0442: ${(s ? this.opts.away : this.opts.home).name}`);
    }
    /** Each team gathers at its bench in front of the coaches; everybody gets his breath back. */
    stepTimeout() {
      const to = this.toInfo;
      for (const s of [0, 1]) {
        const men = this.skaters(s), b = this.bench[s];
        men.forEach((a, i) => {
          const k = i - (men.length - 1) / 2;
          a.tx = b.x + k * 0.95;
          a.ty = b.y + 0.75 + 0.35 * Math.abs(k) * 0.5;
          a.urg = 0.55;
          a.back = false;
          a.manual = false;
        });
        const g = this.goalieOf(s);
        if (g) {
          const n = loc(s, { x: GOAL2 + 1.2, y: MID2 });
          g.tx = n.x;
          g.ty = n.y;
          g.urg = 0.4;
        }
      }
      for (const a of this.onIce()) {
        this.move(a);
        if (!a.goalie && Math.hypot(a.tx - a.x, a.ty - a.y) < 0.4 && Math.hypot(a.vx, a.vy) < 0.6) a.fa += angDiff(a.fa, -Math.PI / 2 * Math.sign(MID2 - this.bench[a.side].y || 1)) * 0.08;
      }
      this.collide();
      for (const a of this.agents.values()) if (!a.goalie && a.on !== "box") a.energy = Math.min(this.energyCeiling(a.side), a.energy + STEP / 55);
      if (this.tau < to.until) return;
      this.toInfo = null;
      this.setupFaceoff(to.dot, to.icingSide, true);
    }
    finish() {
      if (this.mode === "end") return;
      this.mode = "end";
      this.out.push({ type: "end" });
    }
    setupFaceoff(dot, icingSide, gather = true) {
      this.held = null;
      this.celeb = null;
      this.fightOn = null;
      for (const s of [0, 1]) {
        const sk2 = this.skaters(s);
        const wrongSize = sk2.length !== this.manpower(s) + (this.pulled[s] && !this.goalieOf(s) ? 1 : 0);
        if (s === icingSide && !wrongSize) {
          this.changeNow[s] = false;
          continue;
        }
        const want = this.changeNow[s], even = this.manpower(s) === this.manpower(1 - s);
        let changed = false;
        for (const kind of ["F", "D"]) {
          const on = sk2.filter((a) => a.kindD === (kind === "D"));
          const e = on.length ? on.reduce((m, a) => m + a.energy, 0) / on.length : 1;
          const next = this.freshest(s, kind), eNext = this.groupEnergy(s, kind, next);
          if (want === "all" || want === kind || e < 0.82 && eNext > e + 0.08) {
            this.setGroup(s, kind, next);
            changed = true;
          }
        }
        if (even) {
          if (changed) this.ppIdx[s]++;
        } else {
          const e = sk2.length ? sk2.reduce((m, a) => m + a.energy, 0) / sk2.length : 1;
          const unitE = (k) => {
            this.ppIdx[s] = k;
            const u = this.unitFor(s);
            return u.reduce((m, id) => m + (this.agents.get(id)?.energy ?? 0), 0) / Math.max(1, u.length);
          };
          const cur = this.ppIdx[s] % 2, mine = unitE(cur), other = unitE(cur + 1);
          this.ppIdx[s] = want || e < 0.8 && other > mine + 0.05 ? cur + 1 : cur;
        }
        for (const a of this.unitFor(s).map((id) => this.agents.get(id))) if (a.energy < 0.5) this.subFor(s, a, 0.75);
        if (changed || wrongSize || this.unitFor(s).some((id) => this.agents.get(id)?.on !== "ice")) this.setUnit(s, true);
        for (const a of this.skaters(s)) this.offNext.delete(a.id);
        this.changeNow[s] = false;
      }
      for (const s of [0, 1]) {
        const g = this.goalieIds[s] ? this.agents.get(this.goalieIds[s]) : void 0;
        if (!g) continue;
        if (this.pulled[s] && this.aiPullOk(s)) {
          if (g.on === "ice") g.on = "bench";
          if (this.skaters(s).length < this.manpower(s) + 1) this.addExtra(s);
        } else if (g.on !== "ice") {
          g.on = "ice";
          g.leaving = false;
          const ex = this.skaters(s).length - this.manpower(s);
          if (ex > 0) {
            const cut = this.skaters(s).filter((a) => a.id !== this.seatFor(s)?.ctl).slice(-ex);
            cut.forEach((a) => {
              a.on = "bench";
            });
          }
        }
      }
      const p = this.puck;
      p.dead = true;
      p.carrier = null;
      p.inNet = null;
      p.shot = null;
      p.passTo = null;
      p.icing = null;
      p.x = dot.x;
      p.y = dot.y;
      p.h = 1.1;
      p.vx = 0;
      p.vy = 0;
      p.vh = 0;
      this.touches = [];
      const place = /* @__PURE__ */ new Map();
      for (const s of [0, 1]) {
        this.assignRoles(s);
        const list = this.skaters(s), d = loc(s, dot);
        const F = list.filter((a) => !a.kindD), D = list.filter((a) => a.kindD);
        const places = foPlaces(F.length, D.length, boardsSide(d));
        const take = (a, q) => {
          const l = inside(foSpot(d, q, GOAL2 + 1.4), 1);
          const g2 = loc(s, l);
          place.set(a.id, g2);
          a.act = null;
          a.stun = 0;
          a.fall = 0;
          a.leaving = false;
          if (!gather) {
            a.x = g2.x;
            a.y = g2.y;
            a.vx = 0;
            a.vy = 0;
            a.fa = s ? Math.PI : 0;
            a.hopTo = void 0;
          }
          a.tx = g2.x;
          a.ty = g2.y;
        };
        F.forEach((a, i) => take(a, places.F[i]));
        D.forEach((a, i) => take(a, places.D[i]));
        const g = this.goalieOf(s);
        if (g) {
          const n = loc(s, { x: GOAL2 + 1, y: MID2 });
          place.set(g.id, n);
          if (!gather) {
            g.x = n.x;
            g.y = n.y;
            g.vx = 0;
            g.vy = 0;
            g.fa = s ? Math.PI : 0;
          }
        }
      }
      for (const z of this.seats()) {
        z.foPress = -1;
        z.foBtn = false;
        z.foSkip = false;
        const c = this.center(z.side);
        if (c) z.ctl = c.id;
      }
      this.mode = "faceoff";
      const setAt = this.tau;
      const late = [...this.agents.values()].some((a) => a.on === "ice" && a.hopTo !== void 0 && a.hopTo > this.tau) ? HOP_DOOR : 0;
      this.fo = { dot, setAt, drop: setAt + 1.1 + this.rand() * 0.5, done: false, gather, until: setAt + FO_GATHER_MAX + late, spots: place, decide: NaN };
      this.zoneIn = [loc(0, dot).x > OPP_BLUE, loc(1, dot).x > OPP_BLUE];
    }
    /** A man standing in the straight path to `to` (within 0.8 m of it, ahead): the point beside him to skate for. */
    inTheWay(a, to) {
      const dx = to.x - a.x, dy = to.y - a.y, d = Math.hypot(dx, dy);
      if (d < 1e-6) return null;
      const ux = dx / d, uy = dy / d;
      let best = null, bestAlong = Infinity, bestOff = 0;
      for (const b of this.onIce()) {
        if (b === a) continue;
        const rx = b.x - a.x, ry = b.y - a.y, along = rx * ux + ry * uy, off = -rx * uy + ry * ux;
        if (along <= 0.2 || along >= d + 0.3 || Math.abs(off) >= 0.8 || along >= bestAlong) continue;
        best = b;
        bestAlong = along;
        bestOff = off;
      }
      if (!best) return null;
      const sg = bestOff > 0 ? -1 : 1, gap = 1.05;
      return { x: best.x - uy * sg * gap, y: best.y + ux * sg * gap };
    }
    center(s) {
      const list = this.skaters(s), d = this.fo?.dot ?? this.puck;
      return list.length ? list.reduce((b, a) => dist(a, d) < dist(b, d) ? a : b) : null;
    }
    stepFaceoff(presses) {
      const fo = this.fo;
      const p = this.puck;
      if (!fo.done) for (const z of this.seats()) {
        const c = this.center(z.side);
        if (c && !z.away) z.ctl = c.id;
      }
      if (fo.gather) {
        this.seats().forEach((z, i) => {
          if (presses[i]?.faceoff) z.foSkip = true;
        });
        const live = this.seats().filter((z) => !z.away);
        if (live.length && live.every((z) => z.foSkip)) {
          for (const a of this.onIce()) {
            const sp2 = fo.spots.get(a.id);
            if (!sp2) continue;
            a.x = sp2.x;
            a.y = sp2.y;
            a.vx = 0;
            a.vy = 0;
            a.hopTo = void 0;
            a.act = null;
          }
        }
        let ready = true;
        for (const a of this.onIce()) {
          a.manual = false;
          const sp2 = fo.spots.get(a.id);
          if (!sp2) {
            if (a.goalie) this.goalieTarget(a);
            else {
              a.tx = a.x;
              a.ty = a.y;
              a.urg = 0.3;
            }
          } else {
            a.tx = sp2.x;
            a.ty = sp2.y;
            const d2 = Math.hypot(sp2.x - a.x, sp2.y - a.y);
            a.urg = d2 > 8 ? 0.85 : 0.6;
            if (d2 > 0.6) ready = false;
            const by = d2 > 0.6 ? this.inTheWay(a, sp2) : null;
            if (by) {
              a.tx = by.x;
              a.ty = by.y;
            }
          }
          this.move(a);
          if (sp2 && Math.hypot(sp2.x - a.x, sp2.y - a.y) < 1.5 && !a.goalie) a.fa += angDiff(a.fa, a.side ? Math.PI : 0) * 0.2;
        }
        this.collide();
        p.x = fo.dot.x;
        p.y = fo.dot.y;
        p.h = 1.1;
        if (!ready && this.tau < fo.until) return;
        for (const a of this.onIce()) {
          const sp2 = fo.spots.get(a.id);
          if (sp2 && Math.hypot(sp2.x - a.x, sp2.y - a.y) < 1.2) {
            a.x = sp2.x;
            a.y = sp2.y;
          }
          a.vx = 0;
          a.vy = 0;
          if (!a.goalie || sp2) a.fa = a.side ? Math.PI : 0;
          a.tx = a.x;
          a.ty = a.y;
        }
        fo.gather = false;
        fo.setAt = this.tau;
        fo.drop = this.tau + 1.1 + this.rand() * 0.5;
        return;
      }
      this.seats().forEach((z, i) => {
        const press = presses[i];
        if (press && (press.faceoff || press.shoot || press.pass) && z.foPress < 0) {
          z.foPress = this.tau;
          z.foBtn = press.faceoff;
        }
      });
      for (const a of this.onIce()) {
        a.manual = false;
        if (a.goalie) this.goalieTarget(a);
        else {
          a.tx = a.x;
          a.ty = a.y;
          a.urg = 0.2;
        }
        this.move(a);
      }
      const t = this.tau - fo.drop;
      if (t >= -FO_DROP.windup && t < 0) p.h = 1.1 + 0.22 * smooth01((t + FO_DROP.windup) / FO_DROP.windup);
      else if (t >= 0) p.h = Math.max(0, 1.32 - t * 9);
      if (t > FO_DROP.fall) {
        p.x = fo.dot.x + Math.sin(t * 31) * 0.09 * (1 - smooth01((t - FO_DROP.fall) / FO_DROP.battle));
        p.y = fo.dot.y + Math.sin(t * 19 + 1) * 0.05;
      }
      if (t < FO_DROP.fall + FO_DROP.battle || fo.done) return;
      p.x = fo.dot.x;
      p.y = fo.dot.y;
      fo.done = true;
      const c0 = this.center(0), c1 = this.center(1);
      if (!c0 || !c1) {
        this.mode = "play";
        p.dead = false;
        p.h = 0;
        return;
      }
      let pr = 0.5 + (c0.fo - c1.fo) / 170;
      for (const z of this.seats()) {
        if (z.away) continue;
        const t2 = z.foPress < 0 ? 9 : z.foPress - fo.drop, clean = z.foBtn ? 0.2 : 0.14;
        const bonus = t2 < -0.07 ? -0.45 : t2 <= clean ? z.foBtn ? 0.36 : 0.3 : t2 <= 0.32 ? 0.1 : -0.12;
        pr += z.side === 0 ? bonus : -bonus;
        z.foCall = { text: t2 < -0.07 ? "\u0420\u0430\u043D\u043E!" : t2 <= clean ? "\u0418\u0434\u0435\u0430\u043B\u044C\u043D\u043E!" : t2 <= 0.32 ? "\u041D\u0435\u043F\u043B\u043E\u0445\u043E" : z.foPress < 0 ? "\u041D\u0435 \u043D\u0430\u0436\u0430\u043B\u0438" : "\u041F\u043E\u0437\u0434\u043D\u043E", until: this.tau + 1.4 };
      }
      const r = this.rand(), w = r < clamp2(pr, 0.06, 0.94) ? 0 : 1;
      const winner = w ? c1 : c0;
      this.faceoffWins[w]++;
      const mates = this.skaters(w).filter((a) => a !== winner);
      const near = (list) => list.sort((a, b) => dist(a, p) - dist(b, p))[0];
      const behind = mates.filter((a) => !a.kindD && loc(w, a).x < loc(w, p).x - 0.4);
      const back = (r * 7.31 % 1 < 0.22 ? near(behind) : void 0) ?? near(mates.filter((a) => a.kindD)) ?? near(behind) ?? mates[0];
      const aim = back ? { x: back.x, y: back.y } : loc(w, { x: loc(w, p).x - 5, y: MID2 });
      const dx = aim.x - p.x, dy = aim.y - p.y, d = Math.hypot(dx, dy) || 1, sp = clamp2(d * 1.3, 4, 9);
      p.dead = false;
      p.h = 0;
      p.vh = 0;
      p.vx = dx / d * sp;
      p.vy = dy / d * sp;
      p.last = winner;
      p.leg++;
      p.noTouch = winner;
      p.noTouchUntil = this.tau + 0.4;
      (w ? c0 : c1).rolled = p.leg;
      if (back) {
        p.passTo = back;
        p.passBy = winner;
      }
      const zw = back && loc(w, aim).x < loc(w, p).x ? this.seatFor(w) : void 0;
      if (zw && back && !zw.away) {
        zw.ctl = back.id;
        zw.autoAt = this.tau + 1;
      }
      this.out.push({ type: "faceoff", side: w, player: winner.id });
      this.play("faceoff", w, `\u0412\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u043D\u0438\u0435 \u0432\u044B\u0438\u0433\u0440\u0430\u043B ${winner.name}`, winner);
      this.mode = "play";
      this.fo = null;
    }
    /* ---------------- after the whistle: the puck slides on, the goalie's freeze, fights, celebrations ---------------- */
    /** The goalie holds the frozen puck: in his glove at the chest, or covered on the ice under his glove / pads. */
    holdPuck() {
      const h = this.held, g = h.g, p = this.puck;
      const lat = h.kind === "glove" ? 0.28 * g.hand : h.kind === "clutch" ? 0.04 * g.hand : h.kind === "lie" ? 0 : 0.04;
      const fwd = h.kind === "glove" ? 0.28 : h.kind === "clutch" ? 0.26 : h.kind === "lie" ? 0.35 : 0.42;
      const x = g.x + Math.cos(g.fa) * fwd - Math.sin(g.fa) * lat, y = g.y + Math.sin(g.fa) * fwd + Math.cos(g.fa) * lat;
      const hh = h.kind === "glove" ? 1 : h.kind === "clutch" ? 0.62 : 0.02;
      h.at ?? (h.at = { x: g.x, y: g.y });
      const u = h.from ? smooth01((this.tau - h.t0) / holdIn(h.kind)) : 1, f = h.from ? { x: h.from.x + g.x - h.at.x, y: h.from.y + g.y - h.at.y, h: h.from.h } : { x, y, h: hh };
      p.x = f.x + (x - f.x) * u;
      p.y = f.y + (y - f.y) * u;
      p.h = f.h + (hh - f.h) * u;
      p.vx = 0;
      p.vy = 0;
      p.vh = 0;
    }
    /** A dead puck (after the whistle) slides on, off the boards and the cages, until it stops — no rules apply to it. */
    deadSlide() {
      const p = this.puck, dt = STEP, ox = p.x, oy = p.y;
      if (p.h > 0 || p.vh > 0) {
        p.vh -= 9.81 * dt;
        p.h += p.vh * dt;
        if (p.h <= 0) {
          p.h = 0;
          p.vh = Math.abs(p.vh) > 1.2 ? -p.vh * 0.25 : 0;
          p.vx *= 0.9;
          p.vy *= 0.9;
        }
      } else {
        const sp = Math.hypot(p.vx, p.vy);
        if (sp > 0) {
          const ns = Math.max(0, sp - (1.6 + sp * 0.04) * dt);
          p.vx *= ns / sp;
          p.vy *= ns / sp;
        }
      }
      if (!p.vx && !p.vy) return;
      p.x += p.vx * dt;
      p.y += p.vy * dt;
      for (const cg of CAGES) if (inBox(p, cg, 0.04) && !inBox({ x: ox, y: oy }, cg, 0.04)) {
        if (ox < cg.x0 - 0.04 || ox > cg.x1 + 0.04) p.vx = -p.vx * 0.4;
        else p.vy = -p.vy * 0.4;
        p.x = ox;
        p.y = oy;
      }
      const c = inside(p, 0.08);
      if (c.x !== p.x || c.y !== p.y) {
        const nx = p.x - c.x, ny = p.y - c.y, nl = Math.hypot(nx, ny) || 1, vn = (p.vx * nx + p.vy * ny) / nl;
        if (vn > 0) {
          p.vx -= 1.5 * vn * nx / nl;
          p.vy -= 1.5 * vn * ny / nl;
          p.vx *= 0.85;
          p.vy *= 0.85;
        }
        p.x = c.x;
        p.y = c.y;
        p.h = Math.min(p.h, 1.5);
      }
    }
    /**
     * The manager's man drops the gloves with the nearest opponent (in play: the whistle goes at once). The other man
     * may turn it down (then the one who started it gets a minor for roughing); a fight lasts a few seconds, the
     * weaker one usually ends up on the ice, and both get five minutes — coincidental majors: the teams play on at
     * full strength, the two serve them in full and go to their benches after.
     */
    tryFight(me) {
      if (!this.rules.penalties || this.fightOn || me.goalie || me.on !== "ice" || me.coin) return false;
      const o = this.skaters(1 - me.side, false).filter((b) => b.stun <= 0).sort((u, v) => dist(u, me) - dist(v, me))[0];
      if (!o || dist(o, me) > (this.mode === "stop" ? 7 : 3.5)) {
        this.play("loose", me.side, `${me.name}: \u0440\u044F\u0434\u043E\u043C \u043D\u0435\u0442 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A\u0430 \u0434\u043B\u044F \u0434\u0440\u0430\u043A\u0438`, me);
        return false;
      }
      const accept = clamp2(0.42 + (o.check - 60) / 90 + (o.bal - 60) / 220, 0.2, 0.85);
      if (this.rand() > accept) {
        this.play("hit", o.side, `${o.name} \u043E\u0442\u043A\u0430\u0437\u044B\u0432\u0430\u0435\u0442\u0441\u044F \u043E\u0442 \u0434\u0440\u0430\u043A\u0438 \u2014 ${me.name} \u043D\u0430\u043A\u0430\u0437\u0430\u043D \u0437\u0430 \u0433\u0440\u0443\u0431\u043E\u0441\u0442\u044C`, o);
        if (this.mode === "stop") {
          me.foulMv = { kind: "fRough", t0: this.tau };
          this.assess({ side: me.side, player: me, reason: PEN_REASON.rough, min: 2 });
        } else this.foul(me, PEN_REASON.rough, o);
        return true;
      }
      const power = (a) => a.check + a.bal * 0.6 + (a.kindD ? 4 : 0);
      const win = this.rand() < clamp2(0.5 + (power(me) - power(o)) / 120, 0.15, 0.85) ? me : o;
      me.act = null;
      o.act = null;
      me.foulMv = void 0;
      o.foulMv = void 0;
      me.oneTimer = false;
      o.oneTimer = false;
      if (this.mode === "play") {
        const all = [FACEOFF_SPOTS.center, ...FACEOFF_SPOTS.end, ...FACEOFF_SPOTS.neutral], at = { x: this.puck.x, y: this.puck.y };
        const dot = all.reduce((b, q) => dist(q, at) < dist(b, at) ? q : b, all[0]);
        this.startStop("penalty", { x: dot.x, y: dot.y }, FIGHT_DUR + 1.5);
      }
      this.fightOn = { a: me, b: o, t0: this.tau, win, down: false };
      this.stopInfo.until = Math.max(this.stopInfo.until, this.tau + FIGHT_DUR + 1.2);
      this.play("penalty", me.side, `\u0414\u0440\u0430\u043A\u0430! ${me.name} \u0438 ${o.name} \u0441\u0431\u0440\u043E\u0441\u0438\u043B\u0438 \u043F\u0435\u0440\u0447\u0430\u0442\u043A\u0438`, me);
      return true;
    }
    stepFight() {
      const fg = this.fightOn, u = this.tau - fg.t0, lose = fg.win === fg.a ? fg.b : fg.a;
      if (!fg.down && u > FIGHT_DUR - 1.1) {
        fg.down = true;
        this.knockDown(lose, "back", 1, 1);
        this.play("hit", fg.win.side, `${fg.win.name} \u0432\u044B\u0438\u0433\u0440\u044B\u0432\u0430\u0435\u0442 \u0434\u0440\u0430\u043A\u0443 \u0443 ${lose.name}`, fg.win);
      }
      if (u < FIGHT_DUR) return;
      this.fightOn = null;
      for (const a of [fg.a, fg.b]) if (a.on === "ice") this.assess({ side: a.side, player: a, reason: PEN_REASON.fight, min: 5 }, true);
      this.stopInfo.until = Math.max(this.stopInfo.until, this.tau + 0.8);
    }
    /**
     * The buttons at a stoppage: after a goal of his team the scorer celebrates the way the manager picks (✕ ○ □ △,
     * L2 riding the stick, R2 down on one knee, R3 fist pumps — on top of the stick or the knee too); otherwise △
     * twice (or the fight key) drops the gloves.
     */
    stopInput(press) {
      const z = this.z, st = this.stopInfo;
      if (st.reason === "goal") {
        const g = this.goalsFor[this.goalsFor.length - 1];
        const sc = g && g.side === z.side ? this.agents.get(g.id) : void 0;
        if (!g || !sc || sc.on !== "ice") return;
        const cur = this.celeb?.id === sc.id ? this.celeb.kind : null;
        let k = press.lift || press.shoot ? "cel1" : press.o ? "cel2" : press.sq || press.deke ? "cel3" : press.pin ? "cel4" : press.vision ? "celStick" : press.pass ? "celKnee" : null;
        if (press.r3) k = cur === "celStick" || cur === "celStickPump" ? "celStickPump" : cur === "celKnee" || cur === "celKneePump" ? "celKneePump" : "celPump";
        if (!k || k === cur) return;
        const keep = !!cur && (k === "celStickPump" || k === "celKneePump");
        this.celeb = { id: sc.id, kind: k, t0: keep ? this.celeb.t0 : this.tau };
        st.until = Math.max(st.until, Math.min(g.tau + 9, this.tau + (keep ? 1.6 : CELEB_DUR - 0.2)));
        return;
      }
      if (st.reason === "end" || st.reason === "start" || st.reason === "so") return;
      if (press.pin) {
        if (this.tau - z.pinTapAt < 0.38) {
          press.fight = true;
          z.pinTapAt = -9;
        } else z.pinTapAt = this.tau;
      }
      if (!press.fight) return;
      const me = this.ctl ? this.agents.get(this.ctl) : void 0;
      if (me && me.on === "ice" && !me.goalie && me.side === z.side) this.tryFight(me);
    }
    /** Whether seat `seat`'s team has just scored and its scorer can celebrate (the buttons pick the celebration). */
    celebrating(seat = 0) {
      if (this.mirror) return this.remote?.hud?.context === "celebrate";
      const z = this.seats()[seat], g = this.goalsFor[this.goalsFor.length - 1];
      return !!z && !!g && this.mode === "stop" && this.stopInfo.reason === "goal" && g.side === z.side;
    }
    /* ---------------- the main step ---------------- */
    step(padIn) {
      this.tau += STEP;
      const seats = this.seats(), pads = Array.isArray(padIn) ? padIn : [padIn];
      const input = seats.map((z, i) => {
        const pad = pads[i] ?? NO_PAD, prev = z.prevPad;
        const press = {
          shoot: pad.shoot && !prev.shoot,
          pass: pad.pass && !prev.pass,
          deke: pad.deke && !prev.deke,
          swap: pad.swap && !prev.swap,
          faceoff: !!pad.faceoff && !prev.faceoff,
          poke: !!pad.poke && !prev.poke,
          lift: !!pad.lift && !prev.lift,
          pin: !!pad.pin && !prev.pin,
          hustle: !!pad.hustle && !prev.hustle,
          push: !!pad.push && !prev.push,
          r3: !!pad.r3 && !prev.r3,
          fight: !!pad.fight && !prev.fight,
          o: !!pad.o && !prev.o,
          sq: !!pad.sq && !prev.sq,
          lb: !!pad.lb && !prev.lb,
          vision: !!pad.vision && !prev.vision
        };
        const release = { shoot: !pad.shoot && prev.shoot, pass: !pad.pass && prev.pass, vision: !pad.vision && !!prev.vision, poke: !pad.poke && !!prev.poke };
        z.prevPad = { ...pad };
        if (press.shoot) z.pressAt.shoot = this.tau;
        if (press.pass) z.pressAt.pass = this.tau;
        return { z, pad, press, release };
      });
      this.boxWalk();
      if (this.mode === "end") {
        this.record();
        return;
      }
      if (this.mode === "stop") {
        for (const x of input) if (!x.z.away) this.as(x.z, () => this.stopInput(x.press));
        this.stepStop();
        this.record();
        return;
      }
      if (this.mode === "timeout") {
        this.stepTimeout();
        this.record();
        return;
      }
      if (this.mode === "faceoff") {
        this.stepFaceoff(input.map((x) => x.press));
        this.record();
        return;
      }
      if (!this.ps?.live) this.clock += STEP * this.clockRate();
      if (this.clock >= this.len) {
        this.clock = this.len;
        this.play("freeze", null, "\u0421\u0438\u0440\u0435\u043D\u0430: \u043A\u043E\u043D\u0435\u0446 \u043F\u0435\u0440\u0438\u043E\u0434\u0430");
        this.startStop("end", { x: 30, y: 15 }, 1.2);
        this.record();
        return;
      }
      this.boxes();
      this.energy();
      if (!this.ps?.live) {
        this.goaliePulls();
        this.changes();
      }
      if (this.puck.carrier) this.puck.carrier.ownAt = this.tau;
      const agList = this.agentList;
      for (let i = 0; i < agList.length; i++) {
        const a = agList[i];
        if (a.on !== "ice") continue;
        a.manual = false;
        a.protect = false;
        a.boardPlay = false;
        a.keepFa = void 0;
      }
      for (let i = 0; i < input.length; i++) {
        const x = input[i];
        if (x.z.away) {
          x.z.ctl = null;
          continue;
        }
        this.as(x.z, () => this.user(x.pad, x.press, x.release));
      }
      this.think();
      for (let i = 0; i < agList.length; i++) {
        const a = agList[i];
        if (a.on === "ice") this.move(a);
      }
      this.collide();
      this.acts();
      this.puckStep();
      if (this.ps?.live && this.mode !== "play") this.penaltyShotWatch();
      if (this.mode !== "play") {
        this.record();
        return;
      }
      this.contact();
      if (this.puck.carrier) this.puck.carrier.ownAt = this.tau;
      if (this.ps?.live) {
        this.penaltyShotWatch();
        this.record();
        return;
      }
      this.zones();
      this.delayedWhistle();
      this.record();
    }
    /* ---------------- penalty box, legs, changes ---------------- */
    /** Players called for a penalty skate to their box door (5.5 m/s, easing in), then take a seat. */
    boxWalk() {
      const list = this.agentList;
      for (let i = 0; i < list.length; i++) {
        const a = list[i];
        if (a.on !== "box" || !a.boxGo) continue;
        const door = { x: this.box[a.side].x, y: this.box[a.side].y }, dx = door.x - a.x, dy = door.y - a.y, d = Math.hypot(dx, dy);
        if (d < 0.35) {
          a.boxGo = false;
          if (a.ejected) {
            this.toDressingRoom(a);
            continue;
          }
          const seat = this.boxSeat(a);
          a.x = seat.x;
          a.y = seat.y;
          a.vx = 0;
          a.vy = 0;
          a.fa = -Math.PI / 2;
          continue;
        }
        const v = Math.min(5.5, 1.2 + d * 1.6), k = Math.min(1, STEP * 5);
        a.vx += (dx / d * v - a.vx) * k;
        a.vy += (dy / d * v - a.vy) * k;
        a.x += a.vx * STEP;
        a.y += a.vy * STEP;
        a.fa = Math.atan2(a.vy, a.vx);
      }
    }
    /**
     * An ejected man leaves through the box door; if his team plays short for it (a major with its ДдКМ, a match
     * penalty) a teammate from the bench serves those minutes in the box.
     */
    toDressingRoom(a) {
      const left = a.boxUntil - this.clock, short = !a.coin && left > 0;
      a.on = "bench";
      a.boxGo = false;
      a.coin = false;
      a.vx = 0;
      a.vy = 0;
      a.x = this.box[a.side].x;
      a.y = this.box[a.side].y;
      this.play("change", a.side, `${a.name} \u043E\u0442\u043F\u0440\u0430\u0432\u043B\u044F\u0435\u0442\u0441\u044F \u0432 \u0440\u0430\u0437\u0434\u0435\u0432\u0430\u043B\u043A\u0443`, a);
      if (!short) return;
      const Lu = this.opts.lineups[a.side];
      const id = [...Lu.F.flat().reverse(), ...Lu.D.flat().reverse(), Lu.u20F, Lu.u20D].find((x) => this.validSkater(x) && this.agents.get(x)?.on === "bench");
      const b = id ? this.agents.get(id) : void 0;
      if (!b) return;
      b.on = "box";
      b.coin = false;
      b.boxUntil = a.boxUntil;
      b.boxMin = a.boxMin;
      b.boxGo = false;
      b.miscUntil = void 0;
      const seat = this.boxSeat(b);
      b.x = seat.x;
      b.y = seat.y;
      b.vx = 0;
      b.vy = 0;
      b.fa = -Math.PI / 2;
      this.play("change", a.side, `\u0428\u0442\u0440\u0430\u0444 ${a.name} \u043E\u0442\u0431\u044B\u0432\u0430\u0435\u0442 ${b.name}`, b);
    }
    boxes() {
      for (const a of this.agents.values()) {
        if (a.on !== "box" || this.clock < a.boxUntil - 1e-6) continue;
        if (a.ejected) {
          this.toDressingRoom(a);
          continue;
        }
        if (a.miscUntil && this.clock < a.miscUntil - 1e-6) {
          a.coin = true;
          a.boxUntil = a.miscUntil;
          a.miscUntil = void 0;
          continue;
        }
        if (a.coin) {
          a.coin = false;
          a.on = "bench";
          a.boxGo = false;
          a.x = this.bench[a.side].x;
          a.y = this.bench[a.side].y;
          a.vx = 0;
          a.vy = 0;
          this.play("change", a.side, `${a.name} \u043E\u0442\u0431\u044B\u043B \u0448\u0442\u0440\u0430\u0444`, a);
          continue;
        }
        a.on = "ice";
        a.boxGo = false;
        a.x = this.box[a.side].x;
        a.y = this.box[a.side].y - 0.4;
        a.vx = 0;
        a.vy = -2;
        a.leaving = false;
        a.fa = -Math.PI / 2;
        this.play("change", a.side, `${a.name} \u0432\u043E\u0437\u0432\u0440\u0430\u0449\u0430\u0435\u0442\u0441\u044F \u043F\u043E\u0441\u043B\u0435 \u0443\u0434\u0430\u043B\u0435\u043D\u0438\u044F`, a);
        this.assignRoles(a.side);
      }
    }
    energy() {
      for (const a of this.agents.values()) {
        if (a.goalie) continue;
        if (a.on === "ice") {
          const sp = Math.hypot(a.vx, a.vy) / a.max;
          a.energy = Math.max(0, a.energy - STEP / 52 * (0.5 + 0.5 * sp) * (a.sprint ? 1.8 : 1) * (1.25 - a.endur / 200));
        } else a.energy = Math.min(this.energyCeiling(a.side), a.energy + STEP / 28);
      }
    }
    /** Late in the game the AI bench pulls its goalie when one or two goals down (only with the puck up ice). */
    aiPullOk(s) {
      return this.goalieIds[s] !== null;
    }
    goaliePulls() {
      for (const s of [0, 1]) {
        if (this.human(s)) continue;
        const diff = this.score[1 - s] - this.score[s];
        const late = this.opts.kind === "reg" && (this.opts.period ?? 1) >= 3 && this.len - this.clock < 100;
        const want = late && diff >= 1 && diff <= 2;
        if (want && !this.pulled[s]) {
          const pl = loc(s, this.puck);
          if (pl.x > RED - 4 && this.puck.carrier?.side === s) this.pulled[s] = true;
        }
        if (!want && this.pulled[s]) this.pulled[s] = false;
      }
      for (const s of [0, 1]) {
        const g = this.goalieIds[s] ? this.agents.get(this.goalieIds[s]) : void 0;
        if (!g) continue;
        if (this.pulled[s] && g.on === "ice" && !g.leaving) {
          g.leaving = true;
          this.play("change", s, `${this.teams[s].short ?? this.teams[s].name}: \u0432\u0440\u0430\u0442\u0430\u0440\u044C \u0443\u0445\u043E\u0434\u0438\u0442 \u043D\u0430 \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0443 \u2014 \u0448\u0435\u0441\u0442\u043E\u0439 \u043F\u043E\u043B\u0435\u0432\u043E\u0439!`, g);
        }
        if (!this.pulled[s] && g.leaving && g.on === "ice") g.leaving = false;
        if (g.leaving && g.on === "ice" && dist(g, this.bench[s]) < 2.4) {
          g.on = "bench";
          g.leaving = false;
          this.addExtra(s);
          this.assignRoles(s);
        }
        if (!this.pulled[s] && g.on === "bench" && this.mode === "play") {
          const extra = this.skaters(s).length - this.manpower(s);
          if (extra > 0) {
            const off = this.skaters(s).filter((a) => a !== this.puck.carrier && a.id !== this.seatFor(s)?.ctl).sort((a, b) => dist(a, this.bench[s]) - dist(b, this.bench[s]))[0];
            if (off && !off.leaving) off.leaving = true;
            if (off && dist(off, this.bench[s]) < 2.4) {
              off.on = "bench";
              off.leaving = false;
              g.on = "ice";
              g.x = this.bench[s].x;
              g.y = this.bench[s].y + 1;
              g.vx = 0;
              g.vy = 0;
            }
          } else {
            g.on = "ice";
            g.x = this.bench[s].x;
            g.y = this.bench[s].y + 1;
          }
        }
      }
    }
    /** Average energy of side s's forward line / defence pair number i (the men who could go out: not in the box). */
    groupEnergy(s, kind, i) {
      const g = (kind === "F" ? this.opts.lineups[s].F : this.opts.lineups[s].D)[i] ?? [];
      const men = g.filter((id) => this.validSkater(id) && this.agents.get(id)?.on !== "box").map((id) => this.agents.get(id));
      return men.length ? men.reduce((m, a) => m + a.energy, 0) / men.length : -1;
    }
    /**
     * The line / pair to send out next: the freshest of the others, the next in the rotation a little preferred and
     * the fourth line / third pair a little less (top units play more).
     */
    freshest(s, kind) {
      const groups = kind === "F" ? this.opts.lineups[s].F : this.opts.lineups[s].D, n = groups.length;
      const cur = (kind === "F" ? this.lineIdx[s] : this.pairIdx[s]) % Math.max(1, n);
      let best = cur, top = -Infinity;
      for (let i = 0; i < n; i++) {
        const e = this.groupEnergy(s, kind, i);
        if (i === cur || e < 0) continue;
        const score = e - (i - cur + n) % n / n * 0.06 - (kind === "F" ? i >= 3 ? 0.07 : 0 : i >= 2 ? 0.04 : 0);
        if (score > top) {
          top = score;
          best = i;
        }
      }
      return best;
    }
    setGroup(s, kind, i) {
      if (kind === "F") this.lineIdx[s] = i;
      else this.pairIdx[s] = i;
      for (const [k, v] of [...this.sub[s]]) if (this.agents.get(k)?.kindD === (kind === "D") || this.agents.get(v)?.kindD === (kind === "D")) this.sub[s].delete(k);
    }
    /** The freshest man of a's kind on the bench (above `min` energy) to take a's place in the unit; null: nobody. */
    subFor(s, a, min) {
      const want = this.unitFor(s);
      let best = null;
      for (const b of this.agents.values()) if (b.side === s && !b.goalie && b.on === "bench" && b.kindD === a.kindD && !want.includes(b.id) && b.energy > min && b.energy > (best?.energy ?? -1)) best = b;
      if (!best) return null;
      const key = [...this.sub[s]].find(([, v]) => v === a.id)?.[0] ?? a.id;
      this.sub[s].set(key, best.id);
      return best;
    }
    /**
     * Which of side s's units is out there now, in words for the HUD: «2-е звено · 1-я пара», «1-я бригада
     * большинства», «смешанный состав» — by the men actually on the ice (a line counts with two of its three).
     */
    lineOn(s) {
      if (this.mirror) return this.remote?.lines?.[s] ?? "";
      const on = new Set(this.skaters(s, false).map((a) => a.id)), Lu = this.opts.lineups[s];
      const best = (groups, need) => {
        let at = -1, top = 0;
        groups.forEach((g, i) => {
          const n2 = g.filter((id) => id && on.has(id)).length;
          if (n2 >= need && n2 > top) {
            top = n2;
            at = i;
          }
        });
        return at;
      };
      const n = this.manpower(s), other = this.manpower(1 - s);
      if (this.opts.kind !== "ot3" && n !== other && on.size >= 3) {
        const pp = n > other, list = pp ? [Lu.pp1, Lu.pp2] : [Lu.pk1, Lu.pk2], i = best(list, Math.max(2, on.size - 1));
        return i >= 0 ? `${i + 1}-\u044F \u0431\u0440\u0438\u0433\u0430\u0434\u0430 ${pp ? "\u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0430" : "\u043C\u0435\u043D\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u0430"}` : pp ? "\u0431\u043E\u043B\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u043E" : "\u043C\u0435\u043D\u044C\u0448\u0438\u043D\u0441\u0442\u0432\u043E";
      }
      const f = best(Lu.F, 2), d = best(Lu.D, 2);
      const parts = [f >= 0 ? `${f + 1}-\u0435 \u0437\u0432\u0435\u043D\u043E` : "", d >= 0 ? `${d + 1}-\u044F \u043F\u0430\u0440\u0430` : ""].filter(Boolean);
      return parts.length ? parts.join(" \xB7 ") : "\u0441\u043C\u0435\u0448\u0430\u043D\u043D\u044B\u0439 \u0441\u043E\u0441\u0442\u0430\u0432";
    }
    /** The next line and / or pair picked (the freshest), ahead of a change. */
    nextUnit(s, who = "all") {
      if (who !== "D") this.setGroup(s, "F", this.freshest(s, "F"));
      if (who !== "F") this.setGroup(s, "D", this.freshest(s, "D"));
      this.ppIdx[s]++;
    }
    /**
     * Whether side s can change on the fly without being caught short: never while the other team has the puck
     * (unless it is deep in its own end and only forwards go), forwards once the puck is out past their own blue line
     * with it in their hands or past centre, defencemen only with the puck past centre ice.
     */
    safeToChange(s, kind, spent = false) {
      if (this.mode !== "play") return false;
      const c = this.puck.carrier, pl = loc(s, this.puck);
      if (spent) return c && c.side !== s ? kind === "F" && pl.x > RED + 4 : pl.x > BLUE + 2;
      if (c && c.side !== s) return kind === "F" && pl.x > OPP_BLUE + 3;
      if (kind === "D") return pl.x > RED + 2;
      return pl.x > BLUE + 4 && (c?.side === s || pl.x > RED);
    }
    /**
     * Changes on the fly. The forwards change as a line and the defencemen as a pair, never at the same time; a
     * tired line / pair goes off only when it is safe; a man out of breath in a line that is still fine goes off on his
     * own for the freshest man of his kind; the new man jumps on at the door.
     */
    changes() {
      if (this.tau < this.changeCheck) {
        for (const a of this.skaters(0).concat(this.skaters(1))) {
          if (!a.leaving) continue;
          const d = dist(a, this.offSpot(a));
          if (d < 2.6) this.swapAtBench(a);
          else if (d < 7 && !this.early[a.side] && this.mode === "play" && this.rand() < 9e-4) this.jumpEarly(a);
        }
        this.tooManyMen();
        return;
      }
      this.changeCheck = this.tau + 0.5;
      for (const id of this.offNext) {
        const a = this.agents.get(id);
        if (!a || a.on !== "ice") {
          this.offNext.delete(id);
          continue;
        }
        const at = this.changedAt[a.side], other = a.kindD ? at.F : at.D;
        if (a !== this.puck.carrier && this.tau - other > 2) {
          a.leaving = true;
          this.offNext.delete(id);
          at[a.kindD ? "D" : "F"] = this.tau;
        }
      }
      for (const s of [0, 1]) {
        const list = this.skaters(s, false);
        if (!list.length || list.length < this.skaters(s).length) continue;
        const c = this.puck.carrier, forced = this.changeNow[s], at = this.changedAt[s];
        if (this.manpower(s) !== this.manpower(1 - s)) {
          const avg = list.reduce((m, a) => m + a.energy, 0) / list.length;
          if ((avg < 0.42 || forced) && this.safeToChange(s, "F")) {
            this.ppIdx[s]++;
            this.changeNow[s] = false;
            at.F = at.D = this.tau;
            for (const a of list) if ((forced || a.energy < 0.7) && a !== c) a.leaving = true;
          }
          for (const z of this.seats()) if (z.ctl && this.agents.get(z.ctl)?.leaving) this.as(z, () => this.pickControl(true));
          continue;
        }
        const kinds = ["F", "D"].map((kind) => {
          const on = list.filter((a) => a.kindD === (kind === "D"));
          return { kind, on, e: on.length ? on.reduce((m, a) => m + a.energy, 0) / on.length : 1 };
        }).sort((a, b) => a.e - b.e);
        let done = false;
        for (const { kind, on, e } of kinds) {
          const asked = forced === "all" || forced === kind;
          if (!on.length || !(asked || e < (kind === "F" ? 0.55 : 0.5))) continue;
          const other = kind === "F" ? at.D : at.F;
          if (this.tau - other < (asked ? 2.5 : 5)) continue;
          if (!this.safeToChange(s, kind, e < 0.2)) continue;
          this.setGroup(s, kind, this.freshest(s, kind));
          at[kind] = this.tau;
          for (const a of on) if (asked || a.energy < 0.8) {
            if (a === c) this.offNext.add(a.id);
            else a.leaving = true;
          }
          this.changeNow[s] = forced === "all" ? kind === "F" ? "D" : "F" : forced === kind ? false : forced;
          done = true;
          break;
        }
        if (!done && !forced && this.tau - Math.max(at.F, at.D) > 3) {
          const worn = list.filter((a) => a.energy < 0.3 && a !== c).sort((a, b) => a.energy - b.energy)[0];
          const kind = worn?.kindD ? "D" : "F";
          if (worn && this.safeToChange(s, kind, worn.energy < 0.12) && this.subFor(s, worn, 0.6)) {
            worn.leaving = true;
            at[kind] = this.tau;
          }
        }
        for (const z of this.seats()) if (z.ctl && this.agents.get(z.ctl)?.leaving) this.as(z, () => this.pickControl(true));
      }
    }
    /** The replacement comes over the boards while `a` is still on his way in. */
    jumpEarly(a) {
      const s = a.side, want = this.unitFor(s), onIce = this.skaters(s);
      const max = this.manpower(s) + (this.pulled[s] && !this.goalieOf(s) ? 1 : 0);
      if (onIce.filter((b2) => !b2.leaving).length >= max) return;
      const pick4 = want.find((id) => !onIce.some((b2) => b2.id === id) && !!this.agents.get(id)?.kindD === a.kindD) ?? want.find((id) => !onIce.some((b2) => b2.id === id));
      if (!pick4) return;
      const b = this.agents.get(pick4);
      if (b.on !== "bench" || b.goalie) return;
      const o = this.offSpot(a);
      this.stepOn(b, o.x + (this.rand() - 0.5) * 0.6, this.bench[s].y + 0.6, false);
      this.early[s] = { id: b.id, leaver: a };
      this.assignRoles(s);
    }
    /**
     * Too many men (a bench minor, served here by the man who was late off): called when, with the man coming
     * off still more than a couple of metres from the bench, the one who came on early plays the puck.
     */
    tooManyMen() {
      for (const s of [0, 1]) {
        const e = this.early[s];
        if (!e) continue;
        if (e.leaver.on !== "ice" || !e.leaver.leaving) {
          this.early[s] = null;
          continue;
        }
        const c = this.puck.carrier;
        if (c?.id === e.id && dist(e.leaver, this.offSpot(e.leaver)) > 2.6) {
          this.early[s] = null;
          if (this.rand() < 0.75) this.foul(e.leaver, PEN_REASON.bench, c);
        }
      }
    }
    swapAtBench(a) {
      const s = a.side;
      if (this.early[s]?.leaver === a) this.early[s] = null;
      a.on = "bench";
      a.leaving = false;
      a.act = null;
      if (this.puck.carrier === a) this.loose(a.vx, a.vy);
      const want = this.unitFor(s);
      const onIce = this.skaters(s);
      const needD = a.kindD;
      const pick4 = want.find((id) => !onIce.some((b) => b.id === id) && !!this.agents.get(id)?.kindD === needD) ?? want.find((id) => !onIce.some((b) => b.id === id));
      const max = this.manpower(s) + (this.pulled[s] && !this.goalieOf(s) ? 1 : 0);
      if (pick4 && onIce.length < max) {
        const b = this.agents.get(pick4);
        if (b === a) {
          a.on = "ice";
          a.leaving = false;
        } else {
          const o = this.offSpot(a);
          this.stepOn(b, o.x + (this.rand() - 0.5) * 0.6, this.bench[s].y + 0.6, this.mode !== "play");
        }
      }
      this.assignRoles(s);
      for (const z of this.seats()) if (z.ctl === a.id) this.as(z, () => this.pickControl(true));
    }
    /* ---------------- the manager's skater ---------------- */
    pickControl(nearestToPuck = true, exclude) {
      const s = this.z.side;
      const list = this.skaters(s, false).filter((a) => a !== exclude && a.on === "ice");
      if (!list.length) {
        this.ctl = null;
        return;
      }
      const p = this.puck.carrier?.side === s ? this.puck.carrier : null;
      const best = p && p !== exclude ? p : nearestToPuck ? list.reduce((b, a) => dist(a, this.puck) < dist(b, this.puck) ? a : b) : list[0];
      this.ctl = best.id;
    }
    /**
     * The man a switch goes to: the mouse — the teammate nearest the cursor; the stick pushed — the teammate it points
     * at (within ±60° of it, the angle first, then the distance); otherwise the one nearest the puck. The stick used to
     * count for little against the distance to the puck, so pointing at a man rarely picked him.
     */
    switchPick(me, list, pad) {
      const p = this.puck;
      if (pad.aimAt) {
        const at = pad.aimAt;
        return list.reduce((b, a) => dist(a, at) < dist(b, at) ? a : b);
      }
      const mx = this.opts.flip ? -pad.mx : pad.mx, my = pad.my, m = Math.hypot(mx, my);
      if (m > 0.45) {
        const ux = mx / m, uy = my / m;
        const cone = list.map((a) => {
          const dx = a.x - me.x, dy = a.y - me.y, d = Math.hypot(dx, dy) || 1;
          return { a, d, ang: Math.acos(clamp2((dx * ux + dy * uy) / d, -1, 1)) };
        }).filter((c) => c.ang < 1.05);
        if (cone.length) return cone.reduce((b, c) => c.ang * 6 + c.d * 0.12 < b.ang * 6 + b.d * 0.12 ? c : b).a;
      }
      return list.reduce((b, a) => dist(a, p) < dist(b, p) ? a : b);
    }
    /**
     * On defence against an attack (the other team carries the puck in our half, or up the ice toward us): the
     * skater best placed to stop it — goal side of the carrier, on the line from him to our net, a few metres
     * in front of him. Null when the other team is not attacking.
     */
    defender(s) {
      const c = this.puck.carrier;
      if (!c || c.side === s) return null;
      const net = loc(s, { x: GOAL2, y: MID2 }), lc = loc(s, c);
      const toNet = dist(c, net) || 1, ux = (net.x - c.x) / toNet, uy = (net.y - c.y) / toNet;
      const toward = c.vx * ux + c.vy * uy;
      if (!(lc.x < RED - 3 || lc.x < RED + 6 && toward > 1.5)) return null;
      const ahead = Math.min(4, toNet * 0.35), ideal = { x: c.x + ux * ahead, y: c.y + uy * ahead };
      const score = (a) => dist(a, ideal) + (dist(a, net) < toNet + 0.5 ? 0 : 8) + (a.stun > 0 ? 20 : 0);
      const list = this.skaters(s, false).filter((a) => !a.leaving);
      if (!list.length) return null;
      return { best: list.reduce((b, a) => score(a) < score(b) ? a : b), score };
    }
    user(pad, press, release) {
      const s = this.z.side;
      this.blockBy = null;
      this.handleFast = false;
      let me = this.ctl ? this.agents.get(this.ctl) : void 0;
      if (!me || me.on !== "ice" || me.leaving || me.side !== s || me.goalie) {
        this.pickControl();
        me = this.ctl ? this.agents.get(this.ctl) : void 0;
      }
      if (!me) return;
      const p = this.puck;
      this.handle = null;
      this.aimPt = pad.aimAt ?? null;
      if (me.act?.k === "reach" && me.act.done && (press.shoot || press.pass || press.deke)) me.act = null;
      const hasPuck = p.carrier === me;
      if (press.shoot && hasPuck) this.z.shotBuf = this.tau;
      else if (!hasPuck) this.z.shotBuf = -1;
      const teamHas = !hasPuck && (p.carrier?.side === s || p.passTo?.side === s && p.passBy?.side === s);
      const swapNow = press.swap || press.pass && !hasPuck && !teamHas;
      if (this.opts.autoSwitch !== false && !swapNow && !hasPuck && !teamHas && this.tau >= this.autoAt && (!me.act || me.stun > 0)) {
        this.autoAt = this.tau + 0.35;
        const lazy = Math.hypot(pad.mx, pad.my) < 0.3;
        const guard = this.defender(s);
        if (guard) {
          const { best, score } = guard;
          if (best !== me && (me.stun > 0 || score(me) - score(best) > (lazy ? 2.5 : 5))) {
            this.ctl = best.id;
            me = best;
            this.autoAt = this.tau + 1;
          }
        } else {
          const near = this.skaters(s, false).filter((a) => a.stun <= 0).reduce((b, a) => dist(a, p) < dist(b, p) ? a : b, me);
          if (near !== me && dist(near, p) < dist(me, p) - (lazy ? 3.5 : 7) && dist(me, p) > 6) {
            this.ctl = near.id;
            me = near;
          }
        }
      }
      if (swapNow) {
        const list = this.skaters(s, false).filter((a) => a !== me && a.on === "ice" && !a.leaving);
        if (list.length) {
          me = this.switchPick(me, list, pad);
          this.ctl = me.id;
          this.autoAt = this.tau + 1.6;
        }
        return;
      }
      me.manual = true;
      const z = this.z;
      const mx = this.opts.flip ? -pad.mx : pad.mx, my = pad.my, mag = Math.min(1, Math.hypot(mx, my));
      me.wx = mag > 0.12 ? mx / Math.max(mag, 1e-6) * mag : 0;
      me.wy = mag > 0.12 ? my / Math.max(mag, 1e-6) * mag : 0;
      if (p.passTo === me && this.humanPassLeg === p.leg && !p.carrier && !p.dead && me.stun <= 0 && me.on === "ice") {
        const c = this.catchAt(me), bt = this.blade2(me, c.at);
        const pdx = bt.x - me.x, pdy = bt.y - me.y, pd = Math.hypot(pdx, pdy);
        if (pd > 0.25 && c.t < 1.8) {
          const ux = pdx / pd, uy = pdy / pd;
          const wMag = Math.hypot(me.wx, me.wy);
          const dot = wMag > 0.12 ? (me.wx * ux + me.wy * uy) / wMag : 0;
          if (wMag < 0.25 || dot > -0.35) {
            const blend = wMag < 0.25 ? 0.92 : 0.62;
            const want = clamp2(pd / 1.4, 0.45, 1);
            me.wx = me.wx * (1 - blend) + ux * want * blend;
            me.wy = me.wy * (1 - blend) + uy * want * blend;
          }
        }
      }
      if (press.hustle) this.hustleOn = !this.hustleOn;
      if (mag < 0.15 || me.energy <= 0.08) this.hustleOn = false;
      me.sprint = (pad.sprint || this.hustleOn) && me.energy > 0.08;
      if (press.vision) z.ltAt = this.tau;
      if (press.poke) z.rbAt = this.tau;
      const rbHeld = pad.poke ? this.tau - z.rbAt : 0;
      me.back = (!!pad.vision || this.autoBack(me, mag)) && !hasPuck && !teamHas;
      z.faHold = hasPuck && pad.vision ? z.faHold ?? me.fa : void 0;
      me.keepFa = z.faHold;
      me.protect = hasPuck && !!pad.lift && !pad.pin;
      me.boardPlay = hasPuck && !!pad.pin && nearBoards(me, 1.9);
      if (pad.lb && !hasPuck && !teamHas) this.blockBy = me;
      this.handleFast = !!pad.nhl && hasPuck && pad.pass;
      const aim = pad.aimAt ? { x: pad.aimAt.x - me.x, y: pad.aimAt.y - me.y } : { x: mx, y: my };
      this.aimVec = aim;
      if (press.pin) {
        if (this.tau - z.pinTapAt < 0.38) {
          press.fight = true;
          z.pinTapAt = -9;
        } else z.pinTapAt = this.tau;
      }
      if (press.fight && me.stun <= 0 && this.tryFight(me)) return;
      if (me.stun > 0) {
        this.ss.back = -1;
        return;
      }
      if (me.act?.k === "sweep" && (!pad.poke || hasPuck || teamHas)) me.act = null;
      const rbPuck = hasPuck && !!pad.poke;
      if (rbPuck) {
        const ssx = pad.sx ?? 0, ssy = pad.sy ?? 0, sm = Math.hypot(ssx, ssy), ss = this.ss;
        const up = sm > 0.6 && -ssy > 0.5 * sm;
        ss.rest = -9;
        ss.back = -1;
        ss.pend = null;
        ss.wasOut = sm >= 0.3;
        ss.sweep = 0;
        this.handle = null;
        if ((press.shoot || up && !z.rbFlick) && (!me.act || me.act.k === "windup") && this.tau > me.cool - 0.2) {
          z.rbFlick = true;
          me.act = null;
          if (rbHeld >= 0.4) this.flipPuck(me, aim);
          else this.dumpIn(me, aim);
          return;
        }
        if (sm < 0.3) z.rbFlick = false;
      } else z.rbFlick = false;
      if (!rbPuck && this.skillStick(me, pad, hasPuck, teamHas)) return;
      if (hasPuck) {
        if (release.vision && this.tau - z.ltAt < 0.22 && !me.act && this.tau > me.cool) {
          this.deke(me, 0, 0, void 0, "spin");
          return;
        }
        if (press.r3 && !me.act && this.tau > me.cool) {
          this.kick(me);
          return;
        }
        if (mag < 0.3) z.lRest = this.tau;
        if (pad.lb && mag > 0.8 && this.tau - z.lRest < 0.16 && !me.act && this.tau > me.cool && !pad.pass) {
          z.lRest = -9;
          const rel = angDiff(me.fa, Math.atan2(my, mx));
          this.deke(me, mx, my, void 0, Math.cos(rel) < -0.4 ? "between" : Math.cos(rel) > 0.6 ? "toe" : "side");
          return;
        }
        const asked = press.shoot || z.shotBuf !== void 0 && z.shotBuf >= 0 && this.tau - z.shotBuf < SHOT_BUFFER;
        if (asked && !me.act && this.tau > me.cool) {
          me.act = { k: "windup", t0: this.tau, what: "shot", ...pad.shoot ? {} : { fire: true } };
          z.shotBuf = -1;
        }
        if (me.act?.k === "windup" && me.act.what === "shot") {
          const held = this.tau - me.act.t0;
          if (release.shoot) me.act.fire = true;
          if (press.deke && held < 0.6) {
            me.act = null;
            this.deke(me, mx, my, void 0, "fake");
            return;
          }
          if (me.act.fire && held >= 0.12) {
            me.act = null;
            this.shoot(me, buttonPower(held), held, aim);
            return;
          }
        }
        if (press.pass && !me.act) me.act = { k: "windup", t0: this.tau, what: "pass" };
        if (press.lb && me.act?.k === "windup" && me.act.what === "pass" && me.act.t0 < this.tau - 1e-6) {
          me.act = null;
          this.play("loose", s, `${me.name}: \u043F\u0430\u0441 \u043E\u0442\u043C\u0435\u043D\u0451\u043D`, me);
          return;
        }
        if (release.pass && me.act?.k === "windup" && me.act.what === "pass") {
          const held = this.tau - me.act.t0;
          me.act = null;
          if (pad.nhl) {
            if (Math.hypot(pad.sx ?? 0, pad.sy ?? 0) >= 0.3) return;
            this.passFrom(me, aim, !!pad.lb || !!pad.poke, clamp2(held / 0.6, 0, 1));
          } else this.passFrom(me, aim, held > 0.35 || !!pad.lb || !!pad.poke);
          return;
        }
        if (press.deke && !me.act && this.tau > me.cool) {
          if (pad.dekeKind) {
            const side = pad.dekeSide ? this.opts.flip ? -pad.dekeSide : pad.dekeSide : void 0;
            this.deke(me, mx, my, side, pad.dekeKind);
            this.lastDekeAt = -9;
            return;
          }
          const back = Math.hypot(mx, my) > 0.4 && Math.cos(angDiff(me.fa, Math.atan2(my, mx))) < -0.4;
          if (pad.lb) {
            const side = Math.hypot(mx, my) > 0.4 && Math.abs(Math.sin(angDiff(me.fa, Math.atan2(my, mx)))) > 0.6;
            this.deke(me, mx, my, void 0, back ? "between" : side ? "toe" : "fake");
            return;
          }
          const kind = pad.sprint && Math.hypot(me.vx, me.vy) > 3 ? "spin" : this.tau - this.lastDekeAt < 1.05 ? "between" : back ? "toe" : "side";
          this.deke(me, mx, my, void 0, kind);
          this.lastDekeAt = kind === "between" ? -9 : this.tau;
        }
        return;
      }
      if (me.act?.k === "windup") me.act = null;
      if (teamHas) {
        if (press.pass) {
          this.callForPass = this.tau + 1.2;
          this.play("loose", s, `${me.name}: \xAB\u041F\u0430\u0441!\xBB`, me);
        }
        if (press.r3 && p.passTo === me) me.kickRecv = this.tau + 0.8;
        if (press.shoot) {
          me.oneTimer = true;
          me.otAt = this.tau;
          me.otBy = "button";
          me.otFire = void 0;
        }
        if (release.shoot && me.oneTimer && me.otBy === "button") {
          if (p.passTo === me) me.otFire = this.tau;
          else me.oneTimer = false;
        }
        return;
      }
      me.oneTimer = false;
      me.otHold = false;
      const ready = !me.act && this.tau > me.cool;
      if (pad.lb && pad.poke && (press.lb || press.poke) && (ready || me.act?.k === "poke")) {
        this.dive(me);
        return;
      }
      if (pad.poke && rbHeld > 0.38 && (!me.act || me.act.k === "poke" && me.act.done)) {
        me.act = { k: "sweep", t0: this.tau, at: this.tau + 0.12 };
        return;
      }
      if (press.poke && ready) {
        const ssx = pad.srx ?? pad.sx ?? 0, ssy = pad.sry ?? pad.sy ?? 0;
        if (Math.hypot(ssx, ssy) > 0.4) me.fa += clamp2(angDiff(me.fa, Math.atan2(ssy, this.opts.flip ? -ssx : ssx)), -0.9, 0.9);
        this.startPoke(me);
        return;
      }
      if (press.lift && ready) {
        this.startPoke(me, true);
        return;
      }
      if (press.pin && ready) {
        this.startCheck(me, void 0, "pin");
        return;
      }
      if (press.r3 && ready) {
        this.startCheck(me, void 0, "hip");
        return;
      }
      if (press.push && ready) {
        this.startCheck(me, void 0, void 0, true);
        return;
      }
      if (press.shoot && ready) this.startCheck(me);
      if (press.deke && ready) this.startPoke(me);
    }
    /**
     * The skill stick (right stick / second touch stick / mouse drag), NHL style, in screen terms: up is forward
     * (the shot), down is back (the windup), left / right the forehand and the backhand. Returns true when it did
     * something (the buttons then wait).
     */
    skillStick(me, pad, hasPuck, teamHas) {
      const ss = this.ss;
      const sx = pad.sx ?? 0, sy = pad.sy ?? 0, m = Math.min(1, Math.hypot(sx, sy));
      const f = -sy, l = sx;
      const rx0 = pad.srx ?? sx, rx = this.opts.flip ? -rx0 : rx0, ry = pad.sry ?? sy;
      const lat = -Math.sin(me.fa) * rx + Math.cos(me.fa) * ry, fwd = Math.cos(me.fa) * rx + Math.sin(me.fa) * ry;
      const latSign = lat > 0 ? 1 : lat < 0 ? -1 : l > 0 ? 1 : -1;
      this.handle = hasPuck && m >= 0.3 && ss.back < 0 ? { lat: clamp2(lat, -1, 1), fwd: clamp2(fwd, -1, 1) } : null;
      if (this.handleFast && hasPuck) {
        if (this.handle && Math.abs(lat) > 0.5) {
          const sd = lat > 0 ? 1 : -1;
          if (ss.handSide && ss.handSide !== sd) this.handleSwing = this.tau;
          ss.handSide = sd;
        }
        ss.pend = null;
        ss.back = -1;
        ss.loadEnd = -1;
        ss.sweep = 0;
        ss.wasOut = m >= 0.3;
        ss.rest = m < 0.3 ? this.tau : -9;
        if (m < 0.3) ss.handSide = 0;
        return false;
      }
      if (this.handle && Math.abs(lat) > 0.55) {
        const sd = lat > 0 ? 1 : -1;
        if (ss.handSide && ss.handSide !== sd) {
          this.handleSwing = this.tau;
          const g = this.goalieOf(1 - me.side);
          if (g && dist(g, me) < 5.5 && this.tau - me.dekeBeat > 0.8) {
            me.dekeBeat = this.tau;
            me.dekeF = 1.3;
            me.dekeR = 5.5;
          }
        }
        ss.handSide = sd;
        ss.sideAt = this.tau;
      }
      if (m < 0.3 && ss.ot && !hasPuck && teamHas) {
        if (ss.otEnd < 0) ss.otEnd = this.tau;
        if (this.tau - ss.otEnd < 0.2) return false;
      }
      if (m < 0.3) {
        if (ss.pend && hasPuck) {
          const pd = ss.pend;
          ss.pend = null;
          this.flick(me, pd);
        }
        ss.pend = null;
        if (ss.back >= 0 && hasPuck && me.act?.k === "windup" && me.act.what === "shot") {
          if (ss.loadEnd < 0) ss.loadEnd = this.tau;
          if (this.tau - ss.loadEnd < 0.2) return true;
          const held = ss.loadEnd - ss.back;
          me.act = null;
          if (held > 0.18 && this.tau > me.cool - 0.3) this.deke(me, 0, 0, void 0, "fake");
        }
        if (ss.ot) {
          if (!me.otFire) me.oneTimer = false;
          ss.ot = false;
          ss.otEnd = -1;
        }
        ss.back = -1;
        ss.loadEnd = -1;
        ss.rest = this.tau;
        ss.wasOut = false;
        ss.sweep = 0;
        ss.handSide = 0;
        return false;
      }
      const ang = Math.atan2(sy, sx);
      const through = ss.loadEnd >= 0;
      if (through) {
        ss.loadEnd = -1;
        ss.sweep = ss.backSweep;
        ss.still = this.tau;
      } else if (ss.wasOut) {
        const da = angDiff(ss.ang, ang);
        ss.sweep += da;
        if (Math.abs(da) > 0.05) ss.still = this.tau;
        else if (this.tau - ss.still > 0.1 && !ss.pend) {
          ss.sweep = 0;
          ss.sweepAt = this.tau;
          ss.backSweep = 0;
        }
      } else {
        ss.sweep = 0;
        ss.sweepAt = this.tau;
        ss.still = this.tau;
      }
      ss.ang = ang;
      ss.wasOut = true;
      const flick = this.tau - ss.rest < 0.3 && m > 0.62;
      if (hasPuck) {
        if (me.act?.k === "deke" && me.act.kind === "side" && this.tau - me.act.t0 < 0.5 && m > 0.65 && Math.abs(l) > 0.65 * m && latSign === -me.act.s) {
          ss.pend = null;
          ss.rest = -9;
          this.deke(me, 0, 0, latSign, "between");
          return true;
        }
        if (this.tau < me.cool && !(me.act?.k === "windup")) return true;
        if (Math.abs(ss.sweep) > 4.6 && this.tau - ss.sweepAt < 0.9) {
          const dir = ss.sweep > 0 ? 1 : -1;
          ss.sweep = 0;
          ss.back = -1;
          ss.pend = null;
          if (me.act?.k === "windup") me.act = null;
          this.deke(me, 0, 0, dir, "spin");
          return true;
        }
        if (pad.lb && !me.act) {
          if (flick && Math.abs(l) > 0.7 * m) {
            ss.rest = -9;
            ss.pend = null;
            this.deke(me, 0, 0, latSign, "toe");
            return true;
          }
          if (flick && f < -0.6 * m) {
            ss.rest = -9;
            ss.pend = null;
            this.deke(me, 0, 0, latSign, "between");
            return true;
          }
          if (flick && f > 0.6 * m) {
            ss.rest = -9;
            ss.pend = null;
            this.deke(me, 0, 0, void 0, "fake");
            return true;
          }
          return true;
        }
        if (ss.pend) {
          if (Math.abs(ss.sweep - ss.pend.sweep) > 1) ss.pend = null;
          else if (this.tau - ss.pend.at > 0.08) {
            const pd = ss.pend;
            ss.pend = null;
            this.flick(me, pd);
          }
          return true;
        }
        if (m > 0.55 && f < -0.5 * m && (ss.back >= 0 || Math.abs(ss.sweep) < 1.5)) {
          if (ss.back < 0) {
            ss.back = this.tau;
            ss.backSweep = ss.sweep;
            if (!me.act) me.act = { k: "windup", t0: this.tau, what: "shot" };
          }
          return true;
        }
        if (ss.back >= 0 && m > 0.45) {
          const held = this.tau - ss.back;
          if (f > 0.3 * m && (through || !(Math.abs(ss.sweep - ss.backSweep) > 1.6 && held < 0.3))) {
            ss.back = -1;
            if (me.act?.k === "windup") me.act = null;
            this.shoot(me, stickPower(held), Math.max(held, 0.3), this.aimVec, held > 0.32 ? "slap" : "snap");
            return true;
          }
          if (Math.abs(l) > 0.6 * m && !(Math.abs(ss.sweep - ss.backSweep) > 1.2 && held < 0.3)) {
            ss.back = -1;
            if (me.act?.k === "windup") me.act = null;
            this.deke(me, 0, 0, latSign, "toe");
            return true;
          }
          return true;
        }
        const drag = this.tau - ss.sideAt < 0.3 && f > 0.6 * m && m > 0.6;
        if (!me.act && (flick && (f > 0.6 * m || Math.abs(l) > 0.7 * m) || drag)) {
          ss.rest = -9;
          ss.sideAt = -9;
          ss.pend = { at: this.tau, f, l, s: latSign, sweep: ss.sweep, drag };
          return true;
        }
        return false;
      }
      if (teamHas) {
        if (m > 0.55 && f < -0.5 * m) {
          if (!ss.ot || !me.oneTimer) {
            me.otAt = this.tau;
            me.otFire = void 0;
          }
          me.oneTimer = true;
          me.otBy = "stick";
          ss.ot = true;
          ss.otEnd = -1;
          return false;
        }
        if (ss.ot && f > 0.3 * m && m > 0.45) {
          ss.ot = false;
          ss.otEnd = -1;
          ss.rest = -9;
          if (this.puck.passTo === me) me.otFire = this.tau;
          else me.oneTimer = false;
          return true;
        }
        return false;
      }
      if (pad.nhl) {
        if (m > 0.55 && f < -0.5 * m) {
          if (ss.back < 0) ss.back = this.tau;
          return true;
        }
        if (f > 0.55 * m && m > 0.6 && !me.act && this.tau > me.cool) {
          const loaded = ss.back >= 0 && this.tau - ss.back < 1.2;
          ss.back = -1;
          ss.rest = -9;
          if (loaded) {
            this.startCheck(me, void 0, "shoulder");
            return true;
          }
          if (flick) {
            this.startCheck(me, void 0, void 0, true);
            return true;
          }
        }
        return false;
      }
      if (flick && !me.act && this.tau > me.cool) {
        ss.rest = -9;
        me.fa += clamp2(angDiff(me.fa, Math.atan2(ry, rx)), -0.7, 0.7);
        this.startPoke(me);
        return true;
      }
      return false;
    }
    /** A skill-stick flick that has gone: up a wrist shot (a hard one after a drag to the side), sideways a deke. */
    flick(me, pd) {
      if (this.puck.carrier !== me || me.act || me.stun > 0) return;
      const m = Math.hypot(pd.f, pd.l) || 1;
      if (pd.f > 0.6 * m) {
        this.shoot(me, pd.drag ? 0.9 : 0.8, pd.drag ? 0.26 : 0.22, this.aimVec, "wrist");
        return;
      }
      if (this.tau < me.cool) return;
      this.deke(me, 0, 0, pd.s, "side");
    }
    /* ---------------- AI ---------------- */
    diffOf(a) {
      if (this.seats().length !== 1 || this.human(a.side)) return 1;
      return this.difficulty === "rookie" ? 0.75 : this.difficulty === "star" ? 1.3 : 1.1;
    }
    think() {
      const p = this.puck;
      const update = this.tau >= this.aiTick;
      if (update) this.aiTick = this.tau + 0.1;
      const agList = this.agentList;
      for (let i = 0; i < agList.length; i++) {
        const a = agList[i];
        if (a.on === "ice" && a.goalie) this.goalieTarget(a);
      }
      if (!update) {
        if (p.carrier && !p.carrier.manual) this.carrierAct(p.carrier, false);
        return;
      }
      for (let i = 0; i < agList.length; i++) {
        const a = agList[i];
        if (a.on === "ice" && a.leaving && !a.manual && !a.goalie) {
          const o = this.offSpot(a);
          a.tx = o.x;
          a.ty = o.y;
          a.urg = 1;
          a.back = false;
        }
      }
      const carrier = p.carrier;
      if (carrier && !carrier.manual) this.carrierAct(carrier, true);
      this.pathAt = -1;
      const recv = p.passTo && !p.carrier ? p.passTo : null;
      if (recv && !recv.manual && recv.on === "ice") {
        const c = this.catchAt(recv), t = this.blade2(recv, c.at), dx = t.x - recv.x, dy = t.y - recv.y, d = Math.hypot(dx, dy);
        const on = d > 0.4 && c.t < 1.6 ? clamp2(Math.hypot(recv.vx, recv.vy) * 0.25, 0, 1.25) / d : 0;
        const g = inside({ x: t.x + dx * on, y: t.y + dy * on }, 1);
        recv.tx = g.x;
        recv.ty = g.y;
        recv.urg = 1;
        recv.back = false;
      }
      const owner = carrier?.side ?? (p.passTo && p.passBy?.side === p.passTo.side ? p.passTo.side : null);
      for (const s of [0, 1]) {
        const free2 = this.skaters(s, false).filter((a) => !a.manual && a !== carrier && a !== recv && a.stun <= 0);
        const down = this.skaters(s, false).filter((a) => !a.manual && a !== carrier && a !== recv && a.stun > 0);
        for (const a of down) {
          a.tx = a.x;
          a.ty = a.y;
          a.urg = 0.3;
        }
        if (!free2.length) continue;
        this.holdLine(s, free2);
        if (!carrier && !p.dead) this.chase(s, free2, owner === s ? recv : null);
        if (owner === s || owner === null && p.last?.side === s) this.attackShape(s, free2);
        else this.defendShape(s, free2);
      }
    }
    /**
     * A free puck: whoever gets to it first (along its real path: friction, the boards) goes for it. Our own pass on
     * its way to a teammate is left to him unless somebody is clearly sooner; the manager's man when he is closest.
     * A second man goes too when the puck is all but on his stick — nobody watches a puck roll past him because a
     * teammate is also coming.
     */
    chase(s, free2, mine) {
      const zc = this.seatFor(s)?.ctl, ctlMe = zc ? this.agents.get(zc) : void 0;
      const user = ctlMe && ctlMe.side === s && ctlMe.manual && ctlMe.stun <= 0 ? ctlMe : null;
      const lead = mine ? this.catchAt(mine).t : user ? this.catchAt(user).t : Infinity;
      const cands = free2.map((a) => ({ a, c: this.catchAt(a) })).sort((u, v) => u.c.t - v.c.t);
      if (!cands.length) return;
      const first = cands[0];
      const go = [];
      if (mine ? first.c.t < lead - 0.3 : user ? first.c.t < lead * 0.8 : true) go.push({ a: first.a, at: first.c.at });
      for (const c of cands.slice(go.length ? 1 : 0, 3)) {
        if (go.length >= 2) break;
        if (c.c.t < 0.7 && c.c.t < lead && c.c.t < first.c.t + 0.45 && !go.some((g) => g.a === c.a)) go.push({ a: c.a, at: c.c.at });
      }
      for (const g of go) {
        const b = this.blade2(g.a, g.at);
        g.a.tx = b.x;
        g.a.ty = b.y;
        g.a.urg = 1;
        g.a.back = false;
        free2.splice(free2.indexOf(g.a), 1);
      }
    }
    /** The free puck's path over the next 2.4 s (friction, bounces off the ice and the boards; nobody touching it), every 0.05 s. */
    path() {
      if (this.pathAt === this.tau) return this.pathCache;
      const p = this.puck, dt = 0.05, out = [];
      let x = p.x, y = p.y, vx = p.vx, vy = p.vy, h = p.h, vh = p.vh;
      if (p.carrier) {
        for (let i = 0; i < 48; i++) out.push({ x: p.x + p.vx * dt * (i + 1), y: p.y + p.vy * dt * (i + 1), h: 0 });
      } else for (let i = 0; i < 48; i++) {
        if (h > 0 || vh > 0) {
          vh -= 9.81 * dt;
          h += vh * dt;
          if (h <= 0) {
            h = 0;
            vh = Math.abs(vh) > 1.2 ? -vh * 0.25 : 0;
            vx *= 0.9;
            vy *= 0.9;
          }
        } else {
          const sp = Math.hypot(vx, vy);
          if (sp > 0) {
            const ns = Math.max(0, sp - (0.9 + sp * 0.02) * dt);
            vx *= ns / sp;
            vy *= ns / sp;
          }
        }
        x += vx * dt;
        y += vy * dt;
        const c = inside({ x, y }, 0.08);
        if (c.x !== x || c.y !== y) {
          const nx = x - c.x, ny = y - c.y, nl = Math.hypot(nx, ny) || 1, vn = (vx * nx + vy * ny) / nl;
          if (vn > 0) {
            vx -= 1.62 * vn * nx / nl;
            vy -= 1.62 * vn * ny / nl;
            vx *= 0.9;
            vy *= 0.9;
          }
          x = c.x;
          y = c.y;
        }
        out.push({ x, y, h });
      }
      this.pathAt = this.tau;
      this.pathCache = out;
      return out;
    }
    /** How long skater `a` needs to get his stick to a spot: a reaction, turning round (his speed away from it), then skating. */
    reachTime(a, at) {
      const dx = at.x - a.x, dy = at.y - a.y, d = Math.hypot(dx, dy);
      if (d < 0.75) return 0;
      const ux = dx / d, uy = dy / d, along = a.vx * ux + a.vy * uy;
      const vmax = a.max * (0.72 + 0.28 * a.energy) * 1.08, acc = Math.max(4, a.acc);
      const turn = Math.max(0, -along) / (acc * 1.7);
      const v0 = Math.max(0, along), ta = Math.max(0, (vmax - v0) / acc), da = v0 * ta + 0.5 * acc * ta * ta, run = d - 0.75;
      const tRun = run <= da ? (-v0 + Math.sqrt(v0 * v0 + 2 * acc * run)) / acc : ta + (run - da) / vmax;
      return 0.12 + turn + tRun + (a.stun > 0 ? a.stun : 0);
    }
    /** Where and when skater `a` can first get to the free puck along its path (else the end of the path). */
    catchAt(a) {
      const path = this.path();
      for (let i = 0; i < path.length; i++) {
        const q2 = path[i], t = (i + 1) * 0.05;
        if (q2.h > 0.5) continue;
        if (this.reachTime(a, q2) <= t) return { t, at: inside(q2, 0.6) };
      }
      const q = path[path.length - 1];
      return { t: Math.max(2.4, this.reachTime(a, q)), at: inside(q, 0.6) };
    }
    blade(a) {
      if (this.puck.carrier === a) return { x: this.puck.x, y: this.puck.y };
      return bladePoint(a.x, a.y, a.fa, REACH, 0);
    }
    blade2(a, spot) {
      const dx = spot.x - a.x, dy = spot.y - a.y, d = Math.hypot(dx, dy);
      if (d < 0.6) return { x: spot.x - Math.cos(a.fa) * 0.6, y: spot.y - Math.sin(a.fa) * 0.6 };
      return { x: spot.x - dx / d * 0.6, y: spot.y - dy / d * 0.6 };
    }
    setT(a, l, s, urg, back) {
      const g = loc(s, l), c = inside(g, 0.8);
      a.tx = c.x;
      a.ty = c.y;
      a.urg = urg;
      a.back = back ?? this.backIn(a, l, s);
    }
    /**
     * A defenceman sent back toward his own net (`l` in his frame) while one of theirs carries the puck at him from up
     * the ice skates there backwards, facing the play — he turns his back on the man only once the man is level with
     * him or past (then he races back forwards), or when it is a long way back and the man is still far off.
     */
    backIn(a, l, s) {
      const c = this.puck.carrier;
      if (!a.kindD || a.goalie || !c || c.side === s) return false;
      const me = loc(s, a), cl = loc(s, c), ahead = cl.x - me.x;
      if (ahead < 0.8 || cl.x < BLUE - 3 || Math.abs(cl.y - me.y) > 12 || l.x > me.x - 0.3) return false;
      return ahead < 14 && me.x - l.x < 22;
    }
    /** Greedy assignment of players to spots (a man keeps his spot unless another is much closer). */
    assign(list, spots, s, urg, onside) {
      const left = [...list], used = /* @__PURE__ */ new Set();
      while (left.length && used.size < spots.length) {
        let best = null;
        for (const a of left) {
          const l = loc(s, a);
          spots.forEach((sp2, i) => {
            if (used.has(i)) return;
            const c = dist(l, sp2) - (a.spot === i ? 3 : 0) + (onside ? supportRoleCost(a.arch, sp2.x, sp2.y) : 0);
            if (!best || c < best.c) best = { a, i, c };
          });
        }
        if (!best) break;
        const b = best;
        used.add(b.i);
        left.splice(left.indexOf(b.a), 1);
        b.a.spot = b.i;
        let sp = spots[b.i];
        if (onside && b.a.kindD && this.zoneIn[s] && this.puck.carrier?.side === s && !this.puck.carrier.kindD) {
          const defs = this.skaters(s, false).filter((d) => d.kindD);
          const pinch = defs.filter((d) => d.arch === "offD" && d.energy > 0.5).sort((a, b2) => dist(a, this.puck) - dist(b2, this.puck) || a.id.localeCompare(b2.id))[0];
          if (defs.length >= 2 && b.a === pinch && loc(s, this.puck).x > 48) sp = { ...sp, x: sp.x + 1.7 };
          if (b.a.arch === "stayHome") sp = { ...sp, x: sp.x - 0.6 };
        }
        if (onside && !this.zoneIn[s]) sp = { x: Math.min(sp.x, OPP_BLUE - 0.8), y: sp.y };
        const dr = this.drift(b.a, 0.9);
        this.setT(b.a, { x: sp.x + dr.x, y: sp.y + dr.y }, s, urg);
      }
      for (const a of left) this.setT(a, { x: RED, y: MID2 }, s, 0.6);
    }
    drift(a, amp) {
      let h = 7;
      for (let i = 0; i < a.id.length; i++) h = Math.imul(h, 31) + a.id.charCodeAt(i) | 0;
      const ph = (h & 1023) / 1023 * Math.PI * 2, w = 0.5 + (h >>> 10 & 255) / 255 * 0.4;
      return { x: Math.sin(this.tau * w + ph) * amp, y: Math.cos(this.tau * w * 0.73 + ph * 1.7) * amp };
    }
    attackShape(s, free2) {
      const P = loc(s, this.puck), strong = P.y < MID2 ? -1 : 1;
      const F = free2.filter((a) => !a.kindD), D = free2.filter((a) => a.kindD);
      const pp = this.manpower(s) > this.manpower(1 - s);
      let fs, ds;
      if (this.zoneIn[s] && P.x > OPP_BLUE - 3) {
        if (pp) {
          fs = [{ x: OPP_GOAL - 1.8, y: MID2 - strong * 0.6 }, { x: OPP_GOAL - 8, y: MID2 }, { x: OPP_GOAL - 9.5, y: MID2 + strong * 9 }, { x: OPP_GOAL - 9.5, y: MID2 - strong * 9 }];
          ds = [{ x: OPP_BLUE + 1.8, y: MID2 + strong * 2 }, { x: OPP_BLUE + 2.5, y: MID2 - strong * 7 }];
        } else {
          fs = [{ x: OPP_GOAL - 2.1, y: MID2 - strong * 0.8 }, { x: OPP_GOAL - 9.5, y: MID2 + strong * 1.5 }, { x: OPP_GOAL - 6.5, y: MID2 - strong * 7.5 }, { x: clamp2(P.x - 3.5, OPP_BLUE + 2, OPP_GOAL - 1), y: clamp2(P.y - strong * 4, 2.5, 27.5) }];
          ds = [{ x: OPP_BLUE + 1.1, y: MID2 + strong * 11.2 }, { x: OPP_BLUE + 1.6, y: MID2 - strong * 2.5 }];
        }
      } else if (P.x > BLUE - 2) {
        const lim = OPP_BLUE - 0.9;
        fs = [{ x: Math.min(lim, P.x + 8), y: 4.5 }, { x: Math.min(lim, P.x + 8), y: 25.5 }, { x: Math.min(lim, P.x + 4), y: MID2 - strong * 4 }];
        ds = [{ x: Math.max(GOAL2 + 3, P.x - 8), y: 10 }, { x: Math.max(GOAL2 + 3, P.x - 8), y: 20 }];
      } else {
        const bo = this.breakout[s];
        fs = bo === 1 ? [{ x: BLUE - 3, y: 2.8 }, { x: OPP_BLUE - 1, y: MID2 - strong * 7 }, { x: clamp2(P.x + 6, GOAL2 + 4, RED), y: MID2 - strong * 2 }] : bo === 2 ? [{ x: GOAL2 + 6, y: 2.5 }, { x: GOAL2 + 6, y: 27.5 }, { x: clamp2(P.x + 3, GOAL2 + 3, BLUE - 2), y: MID2 - strong * 3 }] : [{ x: BLUE - 3, y: 2.8 }, { x: BLUE - 3, y: 27.2 }, { x: clamp2(P.x + 5, GOAL2 + 4, BLUE), y: MID2 - strong * 2 }];
        ds = [{ x: Math.max(GOAL2 + 1.2, P.x - 3.5), y: clamp2(P.y + (MID2 - P.y) * 0.5, 4, 26) }, { x: GOAL2 + 2.5, y: MID2 - strong * 5 }];
      }
      if (this.zoneIn[s] && (P.y < 3 || P.y > 27) && fs.length >= 3) {
        fs[2] = { x: clamp2(P.x - 3, OPP_BLUE + 1, OPP_GOAL - 2), y: P.y < 3 ? 5 : 25 };
      }
      if (pp && this.zoneIn[s]) this.assign([...F, ...D], [...fs, ...ds], s, 0.85, true);
      else {
        this.assign(F, fs, s, 0.9, true);
        this.assign(D, ds, s, 0.8, true);
      }
    }
    defendShape(s, free2) {
      const p = this.puck, P = loc(s, p), o = 1 - s;
      const carrier = p.carrier && p.carrier.side === o ? p.carrier : null;
      const opps = this.skaters(o, false);
      const pk = this.manpower(s) < this.manpower(o);
      const left = [...free2];
      this.finishChecks(s);
      let rushD = [];
      if (carrier) {
        const cl = loc(s, carrier), vin = -(s ? -1 : 1) * carrier.vx;
        if (vin > 3 && cl.x > GOAL2 + 7 && cl.x < OPP_BLUE && !pk) {
          rushD = this.backD(s, left.filter((a) => a.kindD), cl.x < BLUE + 2 ? BLUE + 1 : RED - 1);
          for (const d of rushD) {
            left.splice(left.indexOf(d), 1);
            if (dist(d, carrier) < 2.3) this.aiDefend(d, carrier);
          }
        }
      }
      if (carrier && left.length) {
        const cl = loc(s, carrier);
        const Fs = left.filter((a) => !a.kindD);
        const goalSide = (a) => loc(s, a).x < cl.x - 0.5;
        const pool = cl.x < BLUE + 2 ? left : left.filter((a) => !a.kindD || goalSide(a) && dist(a, carrier) < 4);
        if (!pool.length) pool.push(...Fs.length ? Fs : left);
        let pr = pool.reduce((b, a) => dist(a, carrier) < dist(b, carrier) ? a : b);
        const zc = this.seatFor(s)?.ctl, ctlMe = zc ? this.agents.get(zc) : void 0;
        if (ctlMe && ctlMe.side === s && dist(ctlMe, carrier) < dist(pr, carrier) + 1) pr = null;
        const fc = this.opts.lineups ? 1 : 1;
        const pkHold = pk && cl.x < BLUE + 1 && dist(pr ?? carrier, carrier) > 5;
        if (pr && !pkHold && !(cl.x > OPP_BLUE + 6 && dist(pr, carrier) > 14 * fc) && !(pr.kindD && cl.x > BLUE + 2 && !goalSide(pr))) {
          const lead = clamp2(dist(pr, carrier) / Math.max(1, pr.max), 0, 0.8);
          const fut = { x: carrier.x + carrier.vx * lead, y: carrier.y + carrier.vy * lead };
          const own2 = loc(s, { x: GOAL2, y: MID2 }), dx = own2.x - fut.x, dy = own2.y - fut.y, d = Math.hypot(dx, dy) || 1;
          let t = inside({ x: fut.x + dx / d * 0.9, y: fut.y + dy / d * 0.9 }, 0.7);
          const pq = this.puck;
          if (Math.hypot(carrier.vx, carrier.vy) < 2.5 && dist(pr, carrier) < 4) {
            const ux = pq.x - carrier.x, uy = pq.y - carrier.y, ud = Math.hypot(ux, uy) || 1;
            const side = inside({ x: pq.x + ux / ud * 1 + dx / d * 0.3, y: pq.y + uy / ud * 1 + dy / d * 0.3 }, 0.7);
            if (!this.pokeLine(pr, this.liftFrom(pr, carrier), false)) t = side;
          }
          pr.tx = t.x;
          pr.ty = t.y;
          pr.urg = 1;
          pr.back = false;
          left.splice(left.indexOf(pr), 1);
          this.aiDefend(pr, carrier);
        }
      }
      const own = { x: GOAL2, y: MID2 };
      if (carrier && left.length && !pk) {
        const cl = loc(s, carrier);
        if (cl.x < BLUE && dist(cl, own) < 11) {
          const lane = left.reduce((b, a) => dist(a, carrier) < dist(b, carrier) ? a : b);
          if (dist(lane, carrier) < 7) {
            const dx = own.x - cl.x, dy = own.y - cl.y, d = Math.hypot(dx, dy) || 1, k = Math.min(2.2, d * 0.35);
            this.setT(lane, { x: cl.x + dx / d * k, y: cl.y + dy / d * k }, s, 1);
            left.splice(left.indexOf(lane), 1);
            this.aiDefend(lane, carrier);
          }
        }
      }
      if (P.x < BLUE + 2) {
        if (pk) {
          const sh = (P.y - MID2) * 0.25;
          const spots = [{ x: GOAL2 + 3.3, y: MID2 - 2.8 + sh }, { x: GOAL2 + 3.3, y: MID2 + 2.8 + sh }, { x: GOAL2 + 9.5, y: MID2 - 4.5 + sh }, { x: GOAL2 + 9.5, y: MID2 + 4.5 + sh }];
          this.assign(left.filter((a) => a.kindD), spots.slice(0, 2), s, 0.9, false);
          this.assign(left.filter((a) => !a.kindD), spots.slice(2), s, 0.9, false);
          return;
        }
        const threats = opps.filter((a) => a !== carrier).map((a) => ({ a, l: loc(s, a) })).sort((u, v) => dist(u.l, own) - dist(v.l, own));
        for (const t of threats) {
          if (!left.length) break;
          const m = left.reduce((b, a) => dist(loc(s, a), t.l) < dist(loc(s, b), t.l) ? a : b);
          left.splice(left.indexOf(m), 1);
          const dx = own.x - t.l.x, dy = own.y - t.l.y, d = Math.hypot(dx, dy) || 1, k = d > 16 ? 4 : 1.4;
          this.setT(m, { x: t.l.x + dx / d * k, y: t.l.y + dy / d * k }, s, 0.95);
        }
        left.forEach((a, i) => this.setT(a, { x: GOAL2 + 5.5, y: MID2 + (i ? 1.5 : -1.5) }, s, 0.9));
        return;
      }
      if (P.x < OPP_BLUE) {
        const D2 = left.filter((a) => a.kindD), F2 = left.filter((a) => !a.kindD);
        const backD = rushD.length ? [] : this.backD(s, D2.length ? D2 : F2.slice(0, 1), RED - 1);
        const rest = F2.filter((a) => !backD.includes(a));
        const ths = opps.filter((a) => a !== carrier).map((a) => loc(s, a)).sort((u, v) => u.x - v.x);
        rest.forEach((a, i) => {
          const t = ths[i];
          this.setT(a, t ? { x: t.x - 2, y: t.y + (MID2 - t.y) * 0.2 } : { x: P.x - 5, y: i % 2 ? 7 : 23 }, s, t && loc(s, a).x > t.x ? 1 : 0.9);
        });
        return;
      }
      const style = this.forecheck[s];
      const D = left.filter((a) => a.kindD), F = left.filter((a) => !a.kindD);
      const fs = style > 0 ? [{ x: P.x - 2.5, y: MID2 + (P.y - MID2) * 0.7 }, { x: P.x - 6, y: MID2 }] : style < 0 ? [{ x: RED + 1.5, y: MID2 - 5 }, { x: RED + 1.5, y: MID2 + 5 }] : [{ x: P.x - 6, y: MID2 + (P.y - MID2) * 0.4 }, { x: RED + 4, y: MID2 }];
      this.assign(F, fs, s, style > 0 ? 0.95 : 0.85, false);
      this.backD(s, D, style > 0 ? OPP_BLUE + 0.8 : style < 0 ? RED - 3 : this.zoneIn[s] ? OPP_BLUE + 1 : OPP_BLUE - 2.5);
    }
    /**
     * The defencemen against a rush: a gap to the carrier that grows with his speed toward our net, never higher
     * than `cap`, always goal-side of the deepest attacker (no man behind them for a stretch pass), the strong-side
     * man in the carrier's lane, the other one deeper across the middle. Backwards while they hold the gap; beaten
     * (the carrier level or past, flying), they turn and race back. Returns the men it placed.
     */
    backD(s, D, cap) {
      if (!D.length) return [];
      const p = this.puck, o = 1 - s;
      const threat = p.carrier && p.carrier.side === o ? p.carrier : null;
      const c = loc(s, threat ?? p);
      const vx = (s ? -1 : 1) * (threat ? threat.vx : p.vx);
      const speedIn = Math.max(0, -vx);
      const k = D.reduce((m, a) => m + this.diffOf(a), 0) / D.length;
      const gap = (clamp2(3 + 0.33 * (c.x - BLUE), 3.2, 9) + speedIn * 0.3) * (0.8 + 0.2 * k);
      let line = Math.min(cap, c.x - gap);
      for (const a of this.skaters(o, false)) {
        if (a === threat) continue;
        const l = loc(s, a);
        if (l.x < line + 1.2) line = Math.min(line, l.x - 1.8);
      }
      line = Math.max(GOAL2 + 6, line);
      const strong = c.y < MID2 ? -1 : 1;
      const spots = [
        { x: line, y: clamp2(c.y + (MID2 - c.y) * 0.35, 4, 26) },
        { x: Math.max(GOAL2 + 5.5, line - (D.length > 1 ? 1.6 : 0)), y: MID2 - strong * 3.8 }
      ];
      const order = D.length > 1 && Math.abs(loc(s, D[1]).y - spots[0].y) < Math.abs(loc(s, D[0]).y - spots[0].y) ? [D[1], D[0]] : D;
      order.slice(0, 2).forEach((a, i) => {
        const me = loc(s, a), sp = spots[i];
        const high = me.x - sp.x, level = me.x > c.x - 1.2;
        if (high < -0.5) {
          this.setT(a, sp, s, c.x - me.x < 5 ? 0.9 : 0.5, true);
          return;
        }
        const ahead = c.x - me.x;
        const race = level || high > 2.5 && speedIn > 3.5 && ahead < 2.5 + 0.4 * speedIn || high > 6 && ahead < 8;
        if (race) this.setT(a, { x: Math.max(GOAL2 + 4, sp.x - 2.5), y: sp.y + (MID2 - sp.y) * 0.4 }, s, 1, false);
        else this.setT(a, sp, s, high > 1 ? 1 : 0.95, speedIn > 1.5 || high > 0.5);
      });
      return order.slice(0, 2);
    }
    /**
     * Keeping the puck in the zone: a puck on its way out over the blue line we attack is met at the line by the
     * defenceman who gets there first (he stays onside, just inside it); one of theirs carrying it out along the
     * boards is stood up at the line. The other defenceman covers up high. Uses men from `free`.
     */
    holdLine(s, free2) {
      if (!this.zoneIn[s]) return;
      const p = this.puck, P = loc(s, p);
      if (p.dead || p.shot || P.x < OPP_BLUE - 0.6 || P.x > OPP_BLUE + 15) return;
      const D = free2.filter((a) => a.kindD);
      if (!D.length) return;
      const carrier = p.carrier && p.carrier.side !== s ? p.carrier : null;
      if (p.carrier && !carrier) return;
      let spot = null, tCross = 0;
      if (!carrier) {
        const path = this.path();
        for (let i = 0; i < path.length; i++) {
          const q = loc(s, path[i]);
          if (q.x <= OPP_BLUE + 0.5) {
            if (path[i].h < 1.8) {
              spot = { x: OPP_BLUE + 0.7, y: clamp2(q.y, 0.9, W2 - 0.9) };
              tCross = (i + 1) * 0.05;
            }
            break;
          }
        }
      } else {
        const c = loc(s, carrier), vx = (s ? -1 : 1) * carrier.vx, vy = (s ? -1 : 1) * carrier.vy;
        if (c.x < OPP_BLUE + 7 && vx < 0.5) {
          spot = { x: OPP_BLUE + 0.6, y: clamp2(c.y + vy * 0.3, 1, W2 - 1) };
          tCross = Math.max(0.3, (c.x - OPP_BLUE) / Math.max(1, -vx));
        }
      }
      if (!spot) return;
      const g = loc(s, spot), at = loc(s, g);
      void g;
      const best = D.map((a) => ({ a, t: this.reachTime(a, at) })).sort((u, v) => u.t - v.t)[0];
      if (best.t > tCross + 0.7) return;
      this.setT(best.a, spot, s, 1);
      free2.splice(free2.indexOf(best.a), 1);
      if (carrier && dist(best.a, carrier) < 2.3) this.aiDefend(best.a, carrier);
      const other = D.find((a) => a !== best.a);
      if (other) {
        this.setT(other, { x: OPP_BLUE - 3.5, y: MID2 + (spot.y < MID2 ? 4 : -4) }, s, 0.95, true);
        free2.splice(free2.indexOf(other), 1);
      }
    }
    /** Finishing the check: a man who has just moved the puck along the boards or in the middle gets hit. */
    finishChecks(s) {
      const o = 1 - s;
      for (const a of this.skaters(s, false)) {
        if (a.manual || a.act || this.tau < a.cool || a.stun > 0) continue;
        for (const t of this.skaters(o, false)) {
          if (t.stun > 0 || this.tau - t.lastPuck > 0.6 || this.puck.carrier === t) continue;
          const d = dist(a, t);
          if (d < 1.9 && Math.cos(angDiff(a.fa, Math.atan2(t.y - a.y, t.x - a.x))) > 0.5 && this.rand() < 0.022 * Math.pow(a.check / 70, 2) * this.diffOf(a)) {
            this.startCheck(a, t);
            break;
          }
        }
      }
    }
    /** The pressing defender's stick: poke checks and body checks on the carrier. */
    aiDefend(a, c) {
      if (a.act || this.tau < a.cool || a.stun > 0) return;
      const d = dist(a, c), k = this.diffOf(a) / fatigueExecution(a.energy).reaction;
      const front = Math.cos(angDiff(a.fa, Math.atan2(c.y - a.y, c.x - a.x))) > 0.5;
      if (!front) return;
      const sp = Math.hypot(c.vx, c.vy), boards = inside(c, 2.2).x !== c.x || inside(c, 2.2).y !== c.y;
      const cl = loc(a.side, c), danger = cl.x < BLUE && Math.hypot(cl.x - GOAL2, cl.y - MID2) < 13 ? 1.8 : 1;
      if (d < 2.1 && (sp > 2 || boards) && this.rand() < (boards ? 0.05 : 0.03) * danger * Math.pow(a.check / 70, 2) * k) {
        this.startCheck(a, c);
        return;
      }
      const loading = c.act?.k === "windup" && c.act.what === "shot" ? 2.4 : 1;
      if (d < (loading > 1 ? 2 : 1.7) && this.rand() < (0.06 + a.check / 1500) * danger * loading * k) {
        const lift = this.liftFrom(a, c), line = this.pokeLine(a, lift, false);
        if (!line) {
          if (this.holdsBack(a)) return;
        } else if (this.stickContact(line.pts, c)?.what === "legs" && this.holdsBack(a)) return;
        this.startPoke(a);
      }
    }
    /** The carrier's choices (AI): shoot, pass, carry, dump, deke. */
    carrierAct(a, decide) {
      const s = a.side, me = loc(s, a), opps = this.skaters(1 - s, false);
      const pressure = Math.min(99, ...opps.map((o2) => dist(o2, a)));
      if (a.act?.k === "windup") {
        const held = this.tau - a.act.t0, what = a.act.what;
        if (held > (what === "pass" ? 0.12 : a.act.t0 < 0 ? 0 : this.aiWind(a)) || pressure < 1) {
          a.act = null;
          if (what === "shot") this.shoot(a, clamp2(held / 0.8, 0.2, 1), held, null);
          else this.passFrom(a, null, false);
        }
        return;
      }
      const charge = opps.find((o2) => {
        const d = dist(o2, a);
        if (d > 5.5 || d < 0.4 || o2.stun > 0) return false;
        const cl = (o2.vx * (a.x - o2.x) + o2.vy * (a.y - o2.y)) / d;
        return cl > 3 && Math.cos(angDiff(a.fa, Math.atan2(o2.y - a.y, o2.x - a.x))) > -0.2;
      });
      if (decide && charge && this.tau < a.decideAt && this.tau - a.lastPuck > 0.2 && this.rand() < 0.7 * this.diffOf(a)) a.decideAt = this.tau;
      if (decide && this.tau >= a.decideAt) {
        const k = this.diffOf(a);
        a.decideAt = this.tau + fatigueExecution(a.energy).reaction * (pressure < 2 ? 0.2 : 0.32) / Math.min(1.2, k) + this.rand() * 0.15;
        const net = { x: OPP_GOAL, y: MID2 };
        const lane = this.laneOpen(a, loc(s, net), 0.75);
        const zs = this.seatFor(s), ctlMe = zs?.ctl ? this.agents.get(zs.ctl) : void 0;
        if (zs && ctlMe && ctlMe.side === s && this.tau < zs.callForPass && ctlMe !== a && this.passLaneOk(a, ctlMe)) {
          zs.callForPass = 0;
          this.passTo(a, ctlMe, false);
          return;
        }
        const prime = me.x > OPP_BLUE + 0.5 && me.x < OPP_GOAL - 0.4 && lane && (shotZone(me) === "crease" || shotZone(me) === "slot");
        if (me.x > OPP_BLUE + 0.5 && me.x < OPP_GOAL - 0.4) {
          const z = shotZone(me);
          const base = { crease: 0.4, slot: 0.13, circles: 0.022, point: 0.022, perimeter: 4e-3 }[z];
          const traffic = this.skaters(s).some((m) => m !== a && dist(loc(s, m), net) < 3);
          const urge = (1 + clamp2(this.tau - a.lastPuck - 1.5, 0, 2) * 0.15) * this.pace;
          let ps = base * (lane ? 1 : 0.3) * (a.shoot / 72) * (z === "point" && traffic ? 1.6 : 1) * urge;
          if (this.tau - this.lastSave < 1.3 && dist(me, net) < 5 && lane) ps = Math.max(ps, 0.55);
          const caught = this.tau - a.lastPuck < 0.45 && this.touches.length > 1 && this.touches[this.touches.length - 2]?.side === s;
          if (caught && lane && (z === "circles" || z === "slot")) ps = Math.max(ps, (z === "slot" ? 0.3 : 0.1) * clamp2(a.shoot / 72, 0.7, 1.25) * this.pace * this.pace);
          if (this.opts.kind !== "reg" && this.zoneIn[s]) ps *= 1.2;
          if (prime) ps = (z === "crease" ? 0.8 : 0.6) * clamp2(a.shoot / 72, 0.8, 1.2) * (pressure < 1.2 ? 0.5 : 1);
          ps *= k * roleDecisions(a.arch).shot * (this.attackStyle[s] === "shoot" ? 1.15 : this.attackStyle[s] === "cycle" && !prime ? 0.86 : 1);
          if ((z === "crease" || z === "slot" && dist(me, net) < 6.5) && pressure > 1.6 && this.tau > a.cool && this.tau - a.dekeBeat > 1.5 && this.rand() < 0.22 * (a.hands / 75) * k) {
            this.deke(a, 0, 0, void 0, this.aiDekeKind(a, true));
            a.decideAt = this.tau + 0.35;
            return;
          }
          if (this.rand() < ps) {
            if (z === "point" && pressure > 3.5) {
              a.act = { k: "windup", t0: this.tau, what: "shot" };
              return;
            }
            this.shoot(a, 0.4 + this.rand() * 0.3, 0.15, null);
            return;
          }
        }
        const best = this.bestPass(a);
        const myVal = this.value(s, me) - (pressure < 1.6 ? 0.25 : 0);
        const chain = Math.max(0, this.touches.filter((t2) => t2.side === s).length - 1);
        const held = this.tau - a.lastPuck;
        if (best) {
          const fwd = loc(s, best.m).x - me.x;
          const better = best.v > myVal + (prime ? 0.3 : (0.12 + chain * 0.06) * roleDecisions(a.arch).pass * (this.attackStyle[s] === "cycle" ? 0.8 : 1)) && held > 0.35 && this.rand() < 0.6;
          const bailout = (pressure < (prime ? 1 : 1.7) || !!charge && !prime) && held > 0.25 && (fwd > -4 || pressure < 1) && best.v > myVal - 0.15 && this.rand() < 0.5;
          const outlet = me.x < BLUE && pressure < 3 && best.v > myVal - 0.2 && this.rand() < 0.7;
          if (better || bailout || outlet) {
            this.passTo(a, best.m, false);
            return;
          }
        }
        if (me.x > RED - 4 && me.x < OPP_BLUE && !this.zoneIn[s]) {
          const wall = opps.filter((o2) => {
            const l = loc(s, o2);
            return l.x > me.x && l.x < OPP_BLUE + 3 && Math.abs(l.y - me.y) < 6;
          }).length;
          if (wall >= 2 && pressure < 4 && this.rand() < 0.55) {
            this.dump(a);
            return;
          }
        }
        const pk = this.manpower(s) < this.manpower(1 - s);
        if (me.x < BLUE && (pk || pressure < 1.2 && this.rand() < 0.25)) {
          this.clear(a, pk);
          return;
        }
        if (me.x > BLUE - 4 && pressure < 2.4 && !a.kindD && this.rand() < a.hands / 260 * k) {
          const o2 = opps.find((o3) => {
            const rx = o3.x - a.x, ry = o3.y - a.y, along = rx * Math.cos(a.fa) + ry * Math.sin(a.fa);
            return along > 0.5 && along < 2.6;
          });
          if (o2) {
            const lat = (o2.x - a.x) * -Math.sin(a.fa) + (o2.y - a.y) * Math.cos(a.fa);
            this.deke(a, 0, 0, lat > 0 ? -1 : 1, this.aiDekeKind(a, false));
            return;
          }
        }
        a.carryT = this.carryTarget(a, me, pressure);
      }
      let t = a.carryT ?? loc(s, { x: me.x + 6, y: me.y });
      const o = pressure < 1.8 ? opps.reduce((b, x) => dist(x, a) < dist(b, a) ? x : b) : null;
      if (o && dist(o, a) < 1.35) a.shieldUntil = this.tau + 0.35;
      if (o) {
        const dx = a.x - o.x, dy = a.y - o.y, d = Math.hypot(dx, dy) || 1;
        t = { x: a.x + dx / d * 3 + (t.x - a.x) * 0.5, y: a.y + dy / d * 3 + (t.y - a.y) * 0.5 };
      }
      const tl = loc(s, t);
      if (!this.zoneIn[s] && this.rules.offside && this.skaters(s).some((m) => m !== a && loc(s, m).x > OPP_BLUE + 0.1)) tl.x = Math.min(tl.x, OPP_BLUE - 1);
      const c = inside(loc(s, tl), 0.9);
      a.tx = c.x;
      a.ty = c.y;
      a.urg = pressure < 3 ? 1 : 0.85;
      a.back = false;
    }
    /**
     * How long an AI shooter loads his shot — his signature release: a sniper's quick snap, a dangler's wrist shot in
     * tight, a power forward's or an attacking defenceman's slap shot from distance (a star sticks to it; others vary).
     */
    aiWind(a) {
      const own = 0.35 + a.id.length % 3 * 0.08;
      const far = dist(loc(a.side, a), { x: OPP_GOAL, y: MID2 }) > 13;
      const sig = a.arch === "sniper" ? 0.36 : a.arch === "dangler" ? far ? 0.36 : 0.25 : a.arch === "power" || a.arch === "offD" ? far ? 0.6 : 0.4 : own;
      return own + (sig - own) * (0.4 + 0.6 * a.star);
    }
    carryTarget(a, me, pressure) {
      const s = a.side;
      if (me.x < BLUE) return loc(s, { x: me.x + 10, y: me.y < MID2 ? 5 : 25 });
      if (me.x < OPP_BLUE) {
        const opps = this.skaters(1 - s, false).map((o) => loc(s, o));
        const lanes = [6, MID2, 24].map((y) => ({ y, room: Math.min(9, ...opps.map((o) => Math.hypot(o.x - OPP_BLUE, o.y - y))) - Math.abs(y - me.y) * 0.08 }));
        const best = lanes.reduce((b, l) => l.room > b.room ? l : b);
        return loc(s, { x: OPP_BLUE + 4, y: best.y });
      }
      const lane = this.laneOpen(a, { x: OPP_GOAL, y: MID2 }, 1);
      if (lane && pressure > 2 && me.x < OPP_GOAL - 6) return loc(s, { x: OPP_GOAL - 6.5, y: MID2 + (me.y < MID2 ? -2 : 2) });
      if (me.x > OPP_GOAL - 3) return loc(s, { x: OPP_GOAL - 7, y: me.y < MID2 ? 4 : 26 });
      if (Math.abs(me.y - MID2) > 7) return loc(s, { x: OPP_GOAL - 1, y: me.y < MID2 ? 4.5 : 25.5 });
      return loc(s, { x: OPP_GOAL - 10, y: me.y < MID2 ? 6 : 24 });
    }
    /** How good the puck is at this spot for side s (local coordinates): a scoring chance in the zone, progress outside. */
    value(_s, l) {
      if (l.x > OPP_BLUE && l.x < OPP_GOAL + 0.5) return ZONE_MULT2[shotZone(l)] * 0.6 + 0.3;
      return l.x / L * 0.55;
    }
    laneOpen(a, targetLocal, w) {
      const t = loc(a.side, targetLocal);
      return this.skaters(1 - a.side, false).every((o) => segDist(o, a, t) > w);
    }
    passLaneOk(a, m) {
      return this.skaters(1 - a.side, false).every((o) => segDist(o, a, m) > 0.9) && dist(a, m) > 2.5 && dist(a, m) < 36;
    }
    energyCeiling(side) {
      return trainingReadiness(this.teams[side].management?.load);
    }
    understanding(a, m) {
      if (a.side !== m.side || a.kindD !== m.kindD) return 0;
      const ids = this.skaters(a.side, false).filter((p) => p.kindD === a.kindD).map((p) => p.id);
      const t = this.teams[a.side];
      return unitUnderstanding(ids, t.chemGP, t.chemPractice);
    }
    bestPass(a) {
      const s = a.side, opps = this.skaters(1 - s, false);
      let best = null;
      for (const m of this.skaters(s, false)) {
        if (m === a || m.stun > 0) continue;
        const d = dist(a, m);
        if (d < 3 || d > 34) continue;
        const ml = loc(s, m);
        if (this.rules.offside && !this.zoneIn[s] && ml.x > OPP_BLUE - 0.2) continue;
        const open = Math.min(6, ...opps.map((o) => dist(o, m)));
        const lane = Math.min(4, ...opps.map((o) => segDist(o, a, m)));
        if (lane < 0.9) continue;
        const v = this.value(s, ml) + open * 0.05 + lane * 0.06 - d / 70 + this.understanding(a, m) * (0.04 + (a.arch === "dangler" && m.arch === "sniper" ? 0.035 : 0));
        if (!best || v > best.v) best = { m, v };
      }
      return best;
    }
    /* ---------------- goalies ---------------- */
    /** The goalie's target for this step — round his own net, not through it, when it lies on the other side. */
    goalieTarget(g) {
      this.goalieAim(g);
      const w = this.roundNet(g.side, g, { x: g.tx, y: g.ty });
      if (w) {
        g.tx = w.x;
        g.ty = w.y;
      }
    }
    /** Where to skate first on the way from `from` to `to` so as to go round side s's net (by the post nearer the way):
     *  null when the straight line is clear of it. */
    roundNet(s, from, to, m = 0.42) {
      const F = loc(s, from), T = loc(s, to);
      if (F.x > GOAL2 && T.x > GOAL2) return null;
      const box = { x0: GOAL2 - NET_DEPTH - m, x1: GOAL2 + 0.1, y0: MID2 - NET_HALF - m, y1: MID2 + NET_HALF + m };
      const hits = (a, b) => {
        let t0 = 0, t1 = 1;
        const dx = b.x - a.x, dy = b.y - a.y;
        for (const [q, d, lo, hi] of [[a.x, dx, box.x0, box.x1], [a.y, dy, box.y0, box.y1]]) {
          if (Math.abs(d) < 1e-9) {
            if (q < lo || q > hi) return false;
            continue;
          }
          let u = (lo - q) / d, v = (hi - q) / d;
          if (u > v) [u, v] = [v, u];
          t0 = Math.max(t0, u);
          t1 = Math.min(t1, v);
          if (t0 > t1) return false;
        }
        return t1 - t0 > 1e-6;
      };
      if (!hits(F, T)) return null;
      const by = Math.abs(F.y - MID2) > NET_HALF ? F.y : Math.abs(T.y - MID2) > 0.3 ? T.y : F.y;
      const side = by < MID2 ? -1 : 1, w = MID2 + side * (NET_HALF + m + 0.12);
      const front = { x: GOAL2 + 0.3, y: w }, back = { x: GOAL2 - NET_DEPTH - m - 0.12, y: w };
      const [there, other] = T.x < GOAL2 - NET_DEPTH / 2 ? [back, front] : [front, back];
      return loc(s, hits(F, there) ? other : there);
    }
    goalieAim(g) {
      g.manual = false;
      if (g.leaving) {
        g.tx = this.bench[g.side].x;
        g.ty = this.bench[g.side].y + 0.5;
        g.urg = 1;
        return;
      }
      if (this.goalieAct(g)) return;
      const s = g.side, p = this.puck, P = loc(s, p);
      let t;
      if (P.x < GOAL2 + 0.3) t = { x: GOAL2 + 0.35, y: MID2 + (P.y < MID2 ? -0.7 : 0.7) };
      else {
        const dx = P.x - GOAL2, dy = P.y - MID2, d = Math.hypot(dx, dy) || 1, depth = d < 4 ? 0.45 : d < 12 ? 0.95 : 1.2;
        t = { x: GOAL2 + dx / d * depth, y: clamp2(MID2 + dy / d * depth, MID2 - 1.25, MID2 + 1.25) };
      }
      const c = loc(s, t);
      g.tx = c.x;
      g.ty = c.y;
      g.urg = 1;
      g.back = true;
    }
    /**
     * The goalie's plays out of his crease (the AI, both teams' goalies): a puck dumped or rimmed in behind his net
     * that he gets to well before the forecheckers — out to stop it inside the trapezoid (never outside it), then he
     * leaves it for a defenceman right there, passes it up the side to an open man, or rims it out under pressure, and
     * goes back; a loose puck just out of his crease with an attacker coming for it — he jumps out at it: lies on it in
     * his crease, knocks it away out of it (falling on a puck outside the crease is a minor), then he is down
     * on the ice for a moment. True while he is on such a play (his target set — or move() acting the jump out).
     */
    /** A number 0…1 for a choice that only changes how a play looks or its exact moment, from the play itself — not
     *  drawn from the match's random sequence, which would turn the rest of the match into another one. */
    look(key) {
      const v = Math.sin(key * 12.9898 + 78.233) * 43758.5453;
      return v - Math.floor(v);
    }
    goalieAct(g) {
      const p = this.puck, s = g.side;
      if (this.mode !== "play" || this.ps || this.opts.kind === "so" || this.held) {
        g.gk = void 0;
        return false;
      }
      const gk = g.gk;
      if (gk?.k === "jump" || gk?.k === "down") return true;
      if (gk?.k === "have") {
        if (p.carrier || p.shot || p.dead || dist(p, g) > 1.4) {
          g.gk = void 0;
          g.gkCool = this.tau + 1.5;
          return false;
        }
        g.tx = g.x;
        g.ty = g.y;
        g.urg = 0.2;
        g.back = false;
        const opp = Math.min(99, ...this.skaters(1 - s, false).filter((a) => a.stun <= 0).map((a) => dist(a, p)));
        if (this.tau >= gk.until || opp < 2.6) this.goaliePlays(g, opp);
        return true;
      }
      if (gk?.k === "fetch") {
        const t2 = this.fetchSpot(g, 0.15);
        if (!t2 || this.tau - gk.t0 > 4) {
          g.gk = void 0;
          g.gkCool = this.tau + 1.5;
          return false;
        }
        g.tx = t2.x;
        g.ty = t2.y;
        g.urg = 1;
        g.back = false;
        return true;
      }
      if ((g.gkCool ?? 0) > this.tau || g.stun > 0) return false;
      const t = this.fetchSpot(g, 0.9, true);
      if (t) {
        g.gk = { k: "fetch", t0: this.tau };
        g.tx = t.x;
        g.ty = t.y;
        g.urg = 1;
        g.back = false;
        this.play("loose", s, `${g.name} \u0432\u044B\u0445\u043E\u0434\u0438\u0442 \u0438\u0437 \u0432\u043E\u0440\u043E\u0442 \u0437\u0430 \u0448\u0430\u0439\u0431\u043E\u0439`, g);
        return true;
      }
      return this.jumpOut(g);
    }
    /** Where the goalie meets a free puck behind his own net, inside the trapezoid, if he gets there `margin` s before
     *  any opponent (and about as soon as his own men) — else null. `start`: whether to go at all (the puck behind the
     *  goal line already, or about to be); on his way he keeps going while it stays about there. */
    fetchSpot(g, margin, start = false) {
      const p = this.puck, s = g.side;
      if (p.carrier || p.dead || p.shot || p.inNet !== null || p.h > 0.4 || p.icing !== null) return null;
      if (p.passTo && p.passBy?.side === s && p.passBy !== g) return null;
      const sp = Math.hypot(p.vx, p.vy);
      if (sp > 15) return null;
      if (start) {
        const now = loc(s, p), soon = loc(s, inside({ x: p.x + p.vx * 0.4, y: p.y + p.vy * 0.4 }, 0.45));
        if (now.x > GOAL2 - 0.2 && soon.x > GOAL2 - 0.2) return null;
      }
      let at = null, tg = 0;
      for (let t = 0; t <= 1.6 + 1e-9; t += 0.1) {
        const q = inside({ x: p.x + p.vx * t * (1 - 0.03 * t), y: p.y + p.vy * t * (1 - 0.03 * t) }, 0.45);
        const need = dist(g, q) / (g.max * 0.95) + 0.15;
        if (need <= t || t > 1.55) {
          at = q;
          tg = need;
          break;
        }
      }
      if (!at) return null;
      const A = loc(s, at), behind = GOAL2 - A.x, slack = start ? 0 : 0.6;
      if (behind < (start ? 0.35 : -0.2) || Math.abs(A.y - MID2) > 6 + slack || !inTrapezoid(behind, Math.abs(A.y - MID2) + 0.55 - slack)) return null;
      const race = (side) => Math.min(99, ...this.skaters(side, false).filter((a) => a.stun <= 0 && a.on === "ice").map((a) => dist(a, at) / (a.max * 0.9)));
      if (race(1 - s) < tg + margin || start && race(s) < tg - 0.3) return null;
      return at;
    }
    /** He has got to it behind his net: stopped dead on his stick, his team's to play. */
    goalieGather(g) {
      const p = this.puck, s = g.side;
      this.trapezoidRule(g);
      const a = Math.atan2(p.y - g.y, p.x - g.x), b = inside({ x: g.x + Math.cos(a) * 0.7, y: g.y + Math.sin(a) * 0.7 }, 0.12);
      const B = loc(s, b);
      if (inTrapezoid(GOAL2 - B.x, B.y - MID2)) {
        p.x = b.x;
        p.y = b.y;
      }
      p.vx = 0;
      p.vy = 0;
      p.h = 0;
      p.vh = 0;
      p.leg++;
      p.last = g;
      p.passTo = null;
      p.icing = null;
      p.noTouch = null;
      p.saucer = false;
      g.gk = { k: "have", t0: this.tau, until: this.tau + 0.4 + this.look(this.tau) * 0.6 };
      this.play("loose", s, `${g.name} \u043E\u0441\u0442\u0430\u043D\u0430\u0432\u043B\u0438\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u0437\u0430 \u0432\u043E\u0440\u043E\u0442\u0430\u043C\u0438`, g);
    }
    /** Behind the net with the puck stopped: left for a defenceman right there, a pass up the side to an open man, or
     *  (nobody open, a forechecker on him) rimmed hard round the boards. */
    goaliePlays(g, opp) {
      const p = this.puck, s = g.side;
      this.trapezoidRule(g);
      g.gk = void 0;
      g.gkCool = this.tau + 2.5;
      const mates = this.skaters(s, false).filter((a) => a.stun <= 0 && a.on === "ice");
      const near = mates.filter((a) => dist(a, p) < 2.2).sort((u, v) => dist(u, p) - dist(v, p))[0];
      if (near && opp > 3.5) {
        p.noTouch = g;
        p.noTouchUntil = this.tau + 1.2;
        this.play("loose", s, `${g.name} \u043E\u0441\u0442\u0430\u0432\u043B\u044F\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u043F\u0430\u0440\u0442\u043D\u0451\u0440\u0443 \u2014 ${near.name}`, g);
        return;
      }
      const opps = this.skaters(1 - s, false);
      let best = null;
      for (const a of mates) {
        const d2 = dist(a, p), A = loc(s, a);
        if (d2 < 3 || d2 > 26 || Math.abs(A.y - MID2) < 3.5 && A.x < GOAL2 + 9) continue;
        const open = Math.min(99, ...opps.map((o) => dist(o, a))), lane = Math.min(99, ...opps.map((o) => segDist(o, p, a)));
        if (lane < 1.3 || open < 2.2 || this.roundNet(s, p, a, 0.12)) continue;
        const v = Math.min(open, 8) * 0.5 + Math.min(lane, 5) - d2 * 0.06 + (A.x - loc(s, p).x) * 0.04;
        if (!best || v > best.v) best = { a, v };
      }
      let t, sp;
      const to = best?.a ?? null;
      if (to) {
        t = { x: to.x + to.vx * 0.3, y: to.y + to.vy * 0.3 };
        sp = clamp2(dist(p, t) * 0.9 + 4, 7, 17);
      } else {
        const f = opps.filter((o) => o.stun <= 0).sort((u, v) => dist(u, p) - dist(v, p))[0];
        const up = f ? loc(s, f).y > MID2 : loc(s, p).y < MID2, rim = (u) => loc(s, { x: GOAL2 + 14, y: u ? 0.6 : W2 - 0.6 });
        t = !this.roundNet(s, p, rim(up), 0.12) ? rim(up) : !this.roundNet(s, p, rim(!up), 0.12) ? rim(!up) : loc(s, { x: Math.min(loc(s, p).x, GOAL2 - NET_DEPTH - 0.3), y: up ? 0.6 : W2 - 0.6 });
        sp = 17;
      }
      const dx = t.x - p.x, dy = t.y - p.y, d = Math.hypot(dx, dy) || 1;
      p.vx = dx / d * sp;
      p.vy = dy / d * sp;
      p.h = 0;
      p.vh = 0;
      p.leg++;
      p.passTo = to;
      p.passBy = g;
      p.noTouch = g;
      p.noTouchUntil = this.tau + 0.5;
      p.last = g;
      p.icing = null;
      this.released(g);
      this.play("loose", s, to ? `${g.name} \u043E\u0442\u0434\u0430\u0451\u0442 \u0448\u0430\u0439\u0431\u0443 \u2014 ${to.name}` : `${g.name} \u0432\u044B\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u043F\u043E \u0431\u043E\u0440\u0442\u0443`, g);
    }
    /** Behind the goal line the goalie plays the puck only inside the trapezoid — a minor for delay of game
     *  otherwise (the puck's position decides). True if he broke it. */
    trapezoidRule(g) {
      const P = loc(g.side, this.puck), behind = GOAL2 - P.x;
      if (inTrapezoid(behind, P.y - MID2)) return false;
      this.foul(g, PEN_REASON.gkDelay, g);
      return true;
    }
    /** A loose puck just out of his crease, an attacker coming for it, the goalie as close: he jumps out at it. */
    jumpOut(g) {
      const p = this.puck, s = g.side;
      if (p.carrier || p.dead || p.shot || p.h > 0.3 || p.inNet !== null || p.noTouch === g && this.tau < p.noTouchUntil) return false;
      const P = loc(s, p), dC = Math.hypot(P.x - GOAL2, P.y - MID2);
      if (P.x < GOAL2 + 0.4 || dC < 1.3 || dC > 3.4 || Math.abs(P.y - MID2) > 2.8 || Math.hypot(p.vx, p.vy) > 6) return false;
      const dg = dist(g, p);
      const da = Math.min(99, ...this.skaters(1 - s, false).filter((a) => a.stun <= 0).map((a) => dist(a, p)));
      if (da > 4.5 || da < dg * 0.7 || dg > 2.8) return false;
      if (Math.min(99, ...this.skaters(s, false).filter((a) => a.stun <= 0).map((a) => dist(a, p))) < dg - 0.3) return false;
      if (g.jumpSeen === void 0 || this.tau - g.jumpSeen > 0.5) {
        g.jumpSeen = this.tau;
        return false;
      }
      if (this.tau - g.jumpSeen < 0.12 + this.look(g.jumpSeen) * 0.15) return false;
      g.jumpSeen = void 0;
      const to = { x: p.x + p.vx * GK_JUMP * 0.8, y: p.y + p.vy * GK_JUMP * 0.8 };
      g.gk = { k: "jump", t0: this.tau, from: { x: g.x, y: g.y }, to };
      g.fa = Math.atan2(to.y - g.y, to.x - g.x);
      this.play("loose", s, `${g.name} \u0432\u044B\u043F\u0440\u044B\u0433\u0438\u0432\u0430\u0435\u0442 \u0437\u0430 \u0448\u0430\u0439\u0431\u043E\u0439`, g);
      return true;
    }
    /** The jump out acted out (move() for him): launched along the ice onto the puck, then down for a moment. */
    gkMove(g) {
      const gk = g.gk, p = this.puck;
      if (gk.k === "jump") {
        const u = Math.min(1, (this.tau - gk.t0) / GK_JUMP), e = 1 - (1 - u) * (1 - u);
        const x = gk.from.x + (gk.to.x - gk.from.x) * e, y = gk.from.y + (gk.to.y - gk.from.y) * e;
        g.vx = (x - g.x) / STEP;
        g.vy = (y - g.y) / STEP;
        g.x = x;
        g.y = y;
        if (u >= 1 || dist(g, p) < 0.6 && !p.carrier) this.jumpLand(g);
        return;
      }
      if (gk.k !== "down") return;
      g.vx *= 0.85;
      g.vy *= 0.85;
      g.x += g.vx * STEP;
      g.y += g.vy * STEP;
      if (this.tau >= gk.until) {
        g.gk = void 0;
        g.gkCool = this.tau + 2;
      }
    }
    jumpLand(g) {
      const p = this.puck, s = g.side;
      g.gk = { k: "down", t0: this.tau, until: this.tau + GK_DOWN };
      if (p.carrier || p.dead || p.shot || p.h > 0.4 || dist(g, p) > 1.1) return;
      const P = loc(s, p), inCrease = P.x >= GOAL2 - 0.1 && Math.hypot(P.x - GOAL2, P.y - MID2) < RINK.crease + 0.35;
      const pressed = this.skaters(1 - s, false).some((a) => a.stun <= 0 && dist(a, p) < 2.6);
      if (inCrease && pressed) {
        this.play("freeze", s, `${g.name} \u043B\u043E\u0436\u0438\u0442\u0441\u044F \u043D\u0430 \u0448\u0430\u0439\u0431\u0443`, g);
        this.scrum(g);
        this.startStop("freeze", zoneDot(s, p.y), 1.2);
        this.held = { g, kind: "lie", t0: this.tau, from: { x: p.x, y: p.y, h: 0 } };
        this.holdPuck();
        return;
      }
      const t = loc(s, { x: GOAL2 + 1.5, y: P.y < MID2 ? 1 : W2 - 1 }), dx = t.x - p.x, dy = t.y - p.y, d = Math.hypot(dx, dy) || 1, sp = 9 + this.look(this.tau) * 4;
      p.vx = dx / d * sp;
      p.vy = dy / d * sp;
      p.h = 0;
      p.vh = 0;
      p.leg++;
      p.passTo = null;
      p.last = g;
      p.icing = null;
      p.noTouch = g;
      p.noTouchUntil = this.tau + 0.6;
      this.released(g, true);
      this.play("clear", s, `${g.name} \u0432 \u043F\u0440\u044B\u0436\u043A\u0435 \u0432\u044B\u0431\u0438\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443`, g);
    }
    /** Out of position: how far the goalie is from his angle on this shot (metres). */
    goalieOff(g, from) {
      const s = g.side, P = loc(s, from);
      const dx = P.x - GOAL2, dy = P.y - MID2, d = Math.hypot(dx, dy) || 1, depth = d < 4 ? 0.45 : d < 12 ? 0.95 : 1.2;
      const ideal = loc(s, { x: GOAL2 + dx / d * depth, y: clamp2(MID2 + dy / d * depth, MID2 - 1.25, MID2 + 1.25) });
      return dist(g, ideal);
    }
    /* ---------------- skating ---------------- */
    move(a) {
      const dt = STEP;
      if (a.goalie && (a.gk?.k === "jump" || a.gk?.k === "down")) {
        this.gkMove(a);
        return;
      }
      if (a.hopTo !== void 0) {
        if (this.tau < a.hopTo) {
          a.vx = 0;
          a.vy = 0;
          a.fa = this.toIce(a.side);
          return;
        }
        a.hopTo = void 0;
      }
      if (a.stun > 0) {
        a.stun -= dt;
        if (a.fall > 0) a.fall = Math.max(0, a.fall - dt);
        const k2 = Math.exp(-dt * (a.fall > 0 ? 1.8 : 3.5));
        a.vx *= k2;
        a.vy *= k2;
        a.x += a.vx * dt;
        a.y += a.vy * dt;
        this.boards(a);
        return;
      }
      const ef = 0.72 + 0.28 * a.energy, k = this.diffOf(a);
      let vmax = a.goalie ? a.max : a.max * ef * (a.sprint ? 1.12 : 1) * (k > 1 ? 1.03 : k < 1 ? 0.95 : 1);
      if (this.puck.carrier === a) vmax *= (0.93 + a.hands / 2e3) * (a.sprint ? 0.95 : 1);
      if (a.act?.k === "windup") vmax *= a.act.what === "shot" ? 0.6 : 0.85;
      if (a.back) vmax *= a.manual ? 0.8 : a.kindD ? 0.9 : 0.84;
      if (this.seats().some((z) => z.blockBy === a)) vmax *= 0.55;
      if (a.protect) vmax *= 0.85;
      if (a.boardPlay) vmax *= 0.55;
      if (a.act?.k === "sweep") vmax *= 0.8;
      let wx, wy;
      if (a.manual) {
        wx = a.wx * vmax;
        wy = a.wy * vmax;
      } else {
        if (!a.goalie) a.sprint = a.urg >= 1 && a.energy > 0.45;
        const dx = a.tx - a.x, dy = a.ty - a.y, d = Math.hypot(dx, dy);
        const want = d < 0.12 ? 0 : Math.min(vmax * a.urg, Math.sqrt(2 * (a.goalie ? 9 : 4.5) * d));
        wx = d > 1e-6 ? dx / d * want : 0;
        wy = d > 1e-6 ? dy / d * want : 0;
      }
      const acc = a.acc * ef * (a.sprint ? 1.12 : 1);
      const idle = a.manual && Math.hypot(a.wx, a.wy) < 0.05;
      let dvx, dvy;
      if (idle && !a.goalie) {
        const gliding = coast(a.vx, a.vy, dt);
        dvx = gliding.dvx;
        dvy = gliding.dvy;
      } else if (idle) {
        dvx = -a.vx * Math.min(1, 0.9 * dt);
        dvy = -a.vy * Math.min(1, 0.9 * dt);
      } else {
        const st = steer(a.vx, a.vy, wx, wy, dt, { acc, plain: a.goalie, grip: a.manual ? 1.9 : 1.8, scrub: 0.72 });
        dvx = st.dvx;
        dvy = st.dvy;
      }
      a.vx += dvx;
      a.vy += dvy;
      a.x += a.vx * dt;
      a.y += a.vy * dt;
      this.boards(a);
      const sp = Math.hypot(a.vx, a.vy);
      let face = a.fa;
      if (a.goalie) face = Math.atan2(this.puck.y - a.y, this.puck.x - a.x);
      else if (this.puck.carrier === a) {
        if (a.boardPlay) {
          const c = inside(a, 1.9);
          face = Math.atan2(a.y - c.y, a.x - c.x);
        } else if (a.keepFa !== void 0) face = a.keepFa;
        else if (sp > 0.7) face = Math.atan2(a.vy, a.vx);
      } else if (a.back && sp > 1.2 && Math.abs(angDiff(Math.atan2(-a.vy, -a.vx), Math.atan2(this.puck.y - a.y, this.puck.x - a.x))) < 1.9) {
        const rev = Math.atan2(-a.vy, -a.vx);
        face = rev + clamp2(angDiff(rev, Math.atan2(this.puck.y - a.y, this.puck.x - a.x)), -0.35, 0.35);
      } else if (a.back || sp < 1.3) face = Math.atan2(this.puck.y - a.y, this.puck.x - a.x);
      else face = Math.atan2(a.vy, a.vx);
      const rate = (sp > 4 ? 5.5 : 9) * dt;
      a.fa += clamp2(angDiff(a.fa, face), -rate, rate);
    }
    /**
     * The manager's man skates backwards by himself in front of a rush (as the AI defencemen do): one of theirs carrying
     * the puck at him from up the ice, close enough to matter, and the stick not taking him up to meet the man (he is
     * backing off or going across) — not in a burst (that is a race back). The moment the carrier is level with him or
     * past, he turns and skates forwards again.
     */
    autoBack(me, mag) {
      const c = this.puck.carrier;
      if (!c || c.side === me.side || me.sprint || me.goalie) return false;
      const s = me.side, ml = loc(s, me), cl = loc(s, c), f = s ? -1 : 1;
      const ahead = cl.x - ml.x;
      if (ahead < 0.6 || ahead > 15 || Math.abs(cl.y - ml.y) > 10 || ml.x > OPP_BLUE) return false;
      const coming = f * c.vx < -1 || ahead < 6;
      return coming && f * me.wx <= 0.3 * Math.max(mag, 0.15);
    }
    boards(a) {
      const c = inside(a, a.goalie ? 0.45 : 0.4);
      if (c.x !== a.x || c.y !== a.y) {
        const nx = a.x - c.x, ny = a.y - c.y, n = Math.hypot(nx, ny) || 1, vn = (a.vx * nx + a.vy * ny) / n;
        if (vn > 0) {
          a.vx -= 1.25 * vn * nx / n;
          a.vy -= 1.25 * vn * ny / n;
        }
        a.x = c.x;
        a.y = c.y;
      }
      for (const cg of CAGES) if (inBox(a, cg, 0.38)) {
        const pen = [a.x - (cg.x0 - 0.38), cg.x1 + 0.38 - a.x, a.y - (cg.y0 - 0.38), cg.y1 + 0.38 - a.y], k = pen.indexOf(Math.min(...pen));
        if (k === 0) {
          a.x = cg.x0 - 0.38;
          a.vx = Math.min(0, a.vx);
        } else if (k === 1) {
          a.x = cg.x1 + 0.38;
          a.vx = Math.max(0, a.vx);
        } else if (k === 2) {
          a.y = cg.y0 - 0.38;
          a.vy = Math.min(0, a.vy);
        } else {
          a.y = cg.y1 + 0.38;
          a.vy = Math.max(0, a.vy);
        }
      }
    }
    collide() {
      const list = this.agentList, n = list.length;
      for (let i = 0; i < n; i++) {
        const a = list[i];
        if (a.on !== "ice") continue;
        for (let j = i + 1; j < n; j++) {
          const b = list[j];
          if (b.on !== "ice") continue;
          const r = (a.goalie ? 0.45 : 0.36) + (b.goalie ? 0.45 : 0.36);
          const dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy);
          if (d >= r || d < 1e-6) continue;
          const nx = dx / d, ny = dy / d, push = (r - d) / 2;
          const wa = a.goalie ? 0.2 : 0.5, wb = b.goalie ? 0.2 : 0.5;
          a.x -= nx * push * (wa / 0.5);
          a.y -= ny * push * (wa / 0.5);
          b.x += nx * push * (wb / 0.5);
          b.y += ny * push * (wb / 0.5);
          const vn = (b.vx - a.vx) * nx + (b.vy - a.vy) * ny;
          if (vn < 0) {
            a.vx += nx * vn * 0.5;
            a.vy += ny * vn * 0.5;
            b.vx -= nx * vn * 0.5;
            b.vy -= ny * vn * 0.5;
          }
          if (a.goalie !== b.goalie && a.side !== b.side && this.mode === "play") this.creaseContact(a.goalie ? a : b, a.goalie ? b : a, -vn);
        }
      }
    }
    creaseContact(g, a, speed) {
      const gl = loc(g.side, g);
      if (gl.x > GOAL2 + 1.9 || Math.abs(gl.y - MID2) > 1.9 || speed < 2.2 || this.tau - (a.gi ?? -9) < 2) return;
      a.gi = this.tau;
      const p = this.puck, onPuck = !p.dead && dist(a, p) < 1 && !p.carrier;
      g.stagger = Math.max(g.stagger, this.tau + 0.35 + speed * 0.05);
      if (onPuck || a.stun > 0) return;
      if (this.rand() < clamp2(0.02 + speed * 0.03, 0.06, 0.25)) this.foul(a, PEN_REASON.goalie, g);
    }
    /**
     * After the whistle: an attacker who crashed the net on a frozen puck, a shove or two — usually nothing, sometimes
     * a minor each (4-on-4) or one for the man who started it.
     */
    scrum(g) {
      if (!this.rules.penalties) return;
      const near = this.skaters(1 - g.side, false).filter((a2) => dist(a2, g) < 1.6 && Math.hypot(a2.vx, a2.vy) > 2.5);
      if (!near.length || this.rand() > 0.12) return;
      const a = near[0], d = this.skaters(g.side, false).sort((u, v) => dist(u, a) - dist(v, a))[0];
      if (!d || dist(d, a) > 3) return;
      this.play("hit", d.side, `\u0421\u0442\u044B\u0447\u043A\u0430 \u0443 \u0432\u043E\u0440\u043E\u0442: ${d.name} \u0438 ${a.name}`, d);
      const both = this.rand() < 0.55;
      if (both || this.rand() < 0.5) this.pending.push({ side: a.side, player: a, reason: PEN_REASON.rough, min: 2 });
      if (both || !this.pending.some((q) => q.player === a)) this.pending.push({ side: d.side, player: d, reason: PEN_REASON.rough, min: 2 });
      for (const q of this.pending) if ((q.player === a || q.player === d) && q.reason === PEN_REASON.rough) q.player.foulMv = { kind: "fRough", t0: this.tau };
    }
    /* ---------------- actions: shots, passes, dekes, checks, pokes ---------------- */
    releaseRec(a, kind, target, windup) {
      const w = this.world(target);
      this.releaseN++;
      this.releases.push({ id: a.id, side: a.side, t: this.tau, kind, windup: Math.max(0.08, Math.min(WINDUP[kind], windup)), follow: FOLLOW[kind], tx: w.x, tz: w.z });
    }
    strength(s) {
      const o = 1 - s;
      if (!this.goalieOf(o)) return "EN";
      const bs = Math.min(2, this.boxCount(s)), bo = Math.min(2, this.boxCount(o));
      if (bs < bo) return "PP";
      if (bs > bo) return "SH";
      return this.skaters(s).length === 4 && this.skaters(o).length === 4 ? "4v4" : "EV";
    }
    /** Assists: the last two teammates who had the puck before the scorer since the other team last had it. */
    assistsFor(scorer) {
      const out = [];
      for (let i = this.touches.length - 1; i >= 0 && out.length < 2; i--) {
        const t = this.touches[i];
        if (t.side !== scorer.side) break;
        if (t.id !== scorer.id && !out.includes(t.id)) out.push(t.id);
      }
      return out;
    }
    /**
     * A shot. `power` 0…1 (how long it was loaded), `aim` the stick at the release (presentation-free sim vector:
     * toward one post or the other), null for the AI (it picks the open side).
     */
    shoot(a, power, held, aim, kindIn) {
      const p = this.puck, s = a.side, o = 1 - s;
      if (p.carrier !== a && kindIn !== "tip") return;
      const me = loc(s, a), net = { x: OPP_GOAL, y: MID2 };
      const g = this.goalieOf(o);
      const gl = g ? loc(s, g) : null;
      const toNet = Math.atan2(loc(s, { x: 0, y: 0 }).y === 0 ? 0 : 0, 1);
      void toNet;
      const facing = Math.atan2(Math.sin(a.fa), Math.cos(a.fa)), netAng = Math.atan2(loc(s, net).y - a.y, loc(s, net).x - a.x);
      const backSide = angDiff(facing, netAng) * a.hand > 1;
      let kind = kindIn ?? (held > 0.55 && power > 0.6 ? "slap" : held > 0.28 ? "snap" : backSide ? "backhand" : "wrist");
      if (!kindIn && this.tau - this.lastSave < 1.3 && dist(me, net) < 5) kind = "rebound";
      const d = dist(me, net);
      const long = !kindIn && d > LONG_SHOT;
      if (long && a.manual && aim && Math.hypot(aim.x, aim.y) > 0.35) {
        const off = Math.abs(angDiff(Math.atan2(aim.y, aim.x), Math.atan2(loc(s, net).y - a.y, loc(s, net).x - a.x)));
        if (off > 0.55) {
          const n = Math.hypot(aim.x, aim.y), t = inside({ x: a.x + aim.x / n * 45, y: a.y + aim.y / n * 45 }, 1.5);
          this.slide(a, t, 17 + 7 * power, 0.12);
          this.play("clear", s, `${a.name} \u0432\u044B\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443`, a);
          return;
        }
      }
      const spot = this.aimSpot(a, power, aim, gl, false, kind === "slap");
      let ty = spot.ty, th = long ? 0.02 : spot.th;
      const zs0 = this.seatOf(a);
      if (long && a.manual && zs0 && !zs0.aimPt) {
        const sp = Math.hypot(a.vx, a.vy);
        const v = aim && Math.hypot(aim.x, aim.y) > 0.35 ? aim : sp > 1 ? { x: a.vx / sp, y: a.vy / sp } : { x: Math.cos(a.fa), y: Math.sin(a.fa) };
        const tip = loc(s, { x: a.x + v.x, y: a.y + v.y }), dx2 = tip.x - me.x, dy2 = tip.y - me.y;
        if (dx2 > 0.05) ty = clamp2(me.y + dy2 / dx2 * (OPP_GOAL - me.x), 0.8, W2 - 0.8);
      }
      const pressure = Math.min(9, ...this.skaters(o, false).map((x) => dist(x, a)));
      const k = this.diffOf(a);
      const mine = a.manual && !!this.seatOf(a) && !long ? 0.55 : 1;
      const sig = fatigueExecution(a.energy).shotError * (long ? Math.pow(d / LONG_SHOT, 1.6) : 1) * mine * (0.16 + (88 - a.shoot) * 8e-3) * (kind === "slap" ? 1.25 : kind === "backhand" ? 1.35 : 1) * (1 + Math.hypot(a.vx, a.vy) / 16) * (pressure < 1.4 ? 1.3 : 1) * clamp2(d / 11, 0.5, 2.2) / Math.sqrt(k);
      ty += this.gauss() * sig;
      th += long ? 0 : this.gauss() * sig * 0.55;
      th = Math.max(0.02, th);
      const base = { wrist: 21, snap: 25, slap: 28, backhand: 17, tip: 20, rebound: 19 }[kind];
      let speed = base + a.shoot * 0.1 * (kind === "slap" ? 0.6 + 0.4 * power : 0.75 + 0.25 * power);
      if (kind === "tip") speed = Math.max(14, Math.hypot(p.vx, p.vy) * 0.8);
      let target = loc(s, { x: OPP_GOAL, y: ty });
      const onNet = Math.abs(ty - MID2) < POST - 0.04 && th < BAR - 0.04;
      const post = !onNet && Math.abs(Math.abs(ty - MID2) - POST) < 0.09 && th < BAR;
      let outcome = onNet ? "save" : "miss";
      const zone = shotZone(me);
      const q = 1 + (a.shoot - 70) * 6e-3;
      const xg = clamp2((1 - goalieSavePct(77)) * q * ZONE_MULT2[zone], 6e-3, 0.42);
      if (onNet) {
        let pg;
        if (!g || dist(g, loc(s, { x: OPP_GOAL, y: MID2 })) > 3.5) pg = 0.92;
        else {
          const sv = goalieSavePct(g.ovr) + (g.rebound - 70) * 2e-4;
          const corner = 0.55 + 0.75 * Math.pow(Math.abs(ty - MID2) / POST, 2) + 0.25 * clamp2(th / BAR, 0, 1);
          const speedF = Math.pow(speed / 27, 1.3);
          const screen = this.onIce().some((x) => x !== a && x !== g && !x.goalie && segDist(x, a, target) < 0.5 && dist(x, target) < 6 && dist(x, target) > 0.6) ? 1.45 : 1;
          const off = this.goalieOff(g, p), move = 1 + clamp2(off - 0.3, 0, 2.2) * 1.5;
          const rebound = kind === "rebound" ? 1.5 : 1;
          const dekeF = this.tau - a.dekeBeat < 0.7 && d < a.dekeR ? a.dekeF : 1;
          const tip = kind === "tip" ? 1.5 : 1;
          const diff = !this.seats().length ? 1 : this.human(s) ? this.difficulty === "rookie" ? 1.4 : this.difficulty === "star" ? 0.8 : 1 : this.difficulty === "rookie" ? 0.75 : this.difficulty === "star" ? 1.15 : 1;
          const solo = this.ps?.live && this.ps.shooter === a ? PS_CAL : 1;
          pg = GOAL_CAL * (1 - sv) * q * ZONE_MULT2[zone] * corner * speedF * screen * move * rebound * dekeF * tip * diff * solo;
          pg = clamp2(pg, 8e-3, 0.8);
          if (long) pg *= 0.15;
        }
        if (this.rand() < pg) outcome = "goal";
      }
      if (outcome === "goal" && g && gl && dist(gl, net) < 3.5 && kind !== "tip") {
        const o2 = loc(s, p);
        if (o2.x > OPP_GOAL - 0.3) o2.x = OPP_GOAL - 0.3;
        const f = (gl.x - o2.x) / Math.max(0.5, OPP_GOAL - o2.x);
        if (f > 0 && f < 1) {
          const at = o2.y + f * (ty - o2.y), body = 0.5;
          if (Math.abs(at - gl.y) < body && th < 0.95) {
            const tyFor = (yc) => o2.y + (yc - o2.y) / f;
            const fits = (y) => Math.abs(y - MID2) < POST - 0.1;
            const a2 = tyFor(gl.y - body - 0.08), b = tyFor(gl.y + body + 0.08);
            const pick4 = [a2, b].filter(fits).sort((u, v) => Math.abs(u - ty) - Math.abs(v - ty))[0];
            if (pick4 !== void 0) ty = pick4;
            else th = Math.max(th, 1.02);
            target = loc(s, { x: OPP_GOAL, y: ty });
          }
        }
      }
      const pl = loc(s, p);
      if (pl.x > OPP_GOAL - 0.3) {
        const q2 = loc(s, { x: OPP_GOAL - 0.3, y: pl.y });
        p.x = q2.x;
        p.y = q2.y;
      }
      const dx = target.x - p.x, dy = target.y - p.y, dd = Math.hypot(dx, dy) || 1, T = dd / speed;
      p.carrier = null;
      p.dead = false;
      p.leg++;
      p.passTo = null;
      p.passBy = null;
      p.saucer = false;
      p.vx = dx / dd * speed;
      p.vy = dy / dd * speed;
      p.h = 0.05;
      p.vh = long ? 0.6 + power * 1.2 : (th - 0.05 + 0.5 * 9.81 * T * T) / T;
      p.noTouch = a;
      p.noTouchUntil = this.tau + 0.3;
      p.last = a;
      this.released(a, kind === "tip");
      this.armIcing(a);
      p.shot = { systems: this.systems(), by: a, side: s, t0: this.tau, outcome, kind, from: { x: a.x, y: a.y }, xg, zone, goalie: g, strength: this.strength(s), ice: this.ice(), assists: this.assistsFor(a), post };
      this.touches.push({ id: a.id, side: s });
      a.lastPuck = this.tau;
      a.cool = this.tau + 0.35;
      this.releaseRec(a, kind === "rebound" ? "snap" : kind, target, held);
    }
    /**
     * Where a shot is aimed (before the shooter's error), team-local: across the goal mouth (ty) and the height (th).
     * The manager's skater: toward the mouse cursor, or the side the skating stick points to (straight at the net:
     * the side the goalie leaves open), low on a quick release and high on a loaded one. The AI: the open side, the
     * height at random.
     */
    aimSpot(a, power, aim, gl, preview = false, slap = false) {
      const zs = this.seatOf(a), s = a.side, manual = a.manual && !!zs;
      const auto = gl ? gl.y > MID2 ? -1 : 1 : preview ? 1 : this.rand() < 0.5 ? -1 : 1;
      let ty = MID2 + auto * (POST - 0.2);
      if (manual && zs.aimPt) ty = clamp2(loc(s, zs.aimPt).y, MID2 - POST + 0.15, MID2 + POST - 0.15);
      else if (aim && Math.hypot(aim.x, aim.y) > 0.35) {
        const n = (loc(s, { x: L / 2 + aim.x, y: W2 / 2 + aim.y }).y - W2 / 2) / Math.hypot(aim.x, aim.y);
        if (!manual) ty = MID2 + (n < 0 ? -1 : 1) * (POST - 0.2);
        else if (Math.abs(n) > 0.22) ty = MID2 + clamp2(n * 2.2, -1, 1) * (POST - 0.2);
      }
      const ph = manual ? zs.aimPt?.h : void 0;
      if (manual) return { ty, th: ph !== void 0 ? clamp2(ph, 0.1, BAR - 0.14) : power >= 0.62 ? 0.92 : 0.16 };
      const high = slap ? this.rand() < 0.4 : this.rand() < (power > 0.6 ? 0.55 : 0.3);
      return { ty, th: high ? 0.85 + this.rand() * 0.25 : 0.1 + this.rand() * 0.2 };
    }
    /**
     * The aim marker on the net (NHL style): where the manager's puck carrier would put a shot now — world metres
     * (x, z on the ice, y the height) and the charge of the shot. Null without the puck or far from the net.
     */
    aimMarker(seat = 0) {
      if (this.mirror) return this.remote?.aim ?? null;
      const zs = this.seats()[seat];
      if (!zs) return null;
      if (zs !== this.z) return this.as(zs, () => this.aimMarker(seat));
      const me = this.ctl ? this.agents.get(this.ctl) : void 0;
      if (!me || this.mode !== "play" || this.puck.carrier !== me || !me.manual) return null;
      const s = me.side, mine = loc(s, me);
      if (mine.x < RED - 2) return null;
      const g = this.goalieOf(1 - s), gl = g ? loc(s, g) : null;
      const act = me.act;
      const charge = act?.k === "windup" && act.what === "shot" ? this.ss.back >= 0 ? stickPower(this.tau - this.ss.back) : buttonPower(this.tau - act.t0) : 0;
      const spot = this.aimSpot(me, charge, this.aimVec, gl, true);
      const w = this.world(loc(s, { x: OPP_GOAL, y: spot.ty }));
      return { x: w.x, y: spot.th, z: w.z, charge };
    }
    /** Rink percent (the 2D picture: x 0…100 along as drawn, y 0…100 across) → rink coordinates (for the mouse). */
    fromPercent(x, y) {
      const rx = x * 0.6;
      return { x: this.opts.flip ? L - rx : rx, y: y * 0.3 };
    }
    gauss() {
      let u = 0, v = 0;
      while (u === 0) u = this.rand();
      while (v === 0) v = this.rand();
      return Math.sqrt(-2 * Math.log(u)) * Math.cos(2 * Math.PI * v);
    }
    /** A pass in the direction of the stick (the manager) to the teammate it points at best. */
    passFrom(a, aim, saucer, power = 0.5) {
      const s = a.side, list = this.skaters(s, false).filter((m2) => m2 !== a && m2.stun <= 0);
      if (!list.length) return;
      let m;
      if (aim && Math.hypot(aim.x, aim.y) > 0.3) {
        const ax = aim.x / Math.hypot(aim.x, aim.y), ay = aim.y / Math.hypot(aim.x, aim.y);
        const score = (b) => {
          const dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy) || 1;
          return (dx * ax + dy * ay) / d * 2 - d / 45;
        };
        m = list.reduce((b, x) => score(x) > score(b) ? x : b);
      } else {
        const best = this.bestPass(a);
        m = best?.m ?? list.reduce((b, x) => loc(s, x).x > loc(s, b).x ? x : b);
      }
      this.passTo(a, m, saucer, power);
    }
    /** power 0…1: a soft tap … a hard one (0.5: the usual pass) */
    passTo(a, m, saucer, power = 0.5) {
      const p = this.puck;
      if (p.carrier !== a) return;
      const d = dist(p, m), k = this.diffOf(a);
      const speed = clamp2(9 + d * 0.5, 10, 23) * (0.92 + a.pass / 900) * (0.75 + 0.5 * clamp2(power, 0, 1));
      const mv = Math.hypot(m.vx, m.vy);
      let ahead = mv > 1.5 ? clamp2(mv * 0.12, 0.25, 0.9) : 0;
      if (a.manual && mv > 1.2) {
        const udx = m.vx / mv, udy = m.vy / mv;
        const probe = inside({ x: m.x + udx * 2.2, y: m.y + udy * 2.2 }, 1.5);
        const oppNear = this.onIce().some((o) => o.side !== a.side && !o.goalie && dist(o, probe) < 2.2);
        const wallRoom = Math.min(probe.x - 1.5, L - 1.5 - probe.x, probe.y - 1.5, W2 - 1.5 - probe.y);
        if (!oppNear && wallRoom > 0.6) {
          const dirToNet = a.side === 0 ? udx : -udx;
          const boost = dirToNet > 0.35 ? 1.45 : 1;
          ahead = clamp2(mv * 0.22 * boost, 0.5, 2.35);
        } else {
          ahead = clamp2(mv * 0.08, 0.15, 0.55);
        }
      }
      const flight = (D) => {
        const dec = 0.9 + speed * 0.02, disc = speed * speed - 2 * dec * D;
        return disc > 0 ? (speed - Math.sqrt(disc)) / dec : 2 * D / speed;
      };
      let t = d / speed, tx = m.x, ty = m.y;
      for (let i = 0; i < 3; i++) {
        const tl = Math.min(t, LEAD_MAX);
        tx = m.x + m.vx * tl + (mv > 1e-6 ? m.vx / mv * ahead : 0);
        ty = m.y + m.vy * tl + (mv > 1e-6 ? m.vy / mv * ahead : 0);
        const c = inside({ x: tx, y: ty }, 1.2);
        tx = c.x;
        ty = c.y;
        t = flight(Math.hypot(tx - p.x, ty - p.y));
      }
      const err = this.gauss() * (1 - 0.1 * this.understanding(a, m)) * fatigueExecution(a.energy).passError * (0.075 - a.pass / 1800) / Math.sqrt(k);
      const ang = Math.atan2(ty - p.y, tx - p.x) + err, dd = Math.hypot(tx - p.x, ty - p.y);
      tx = p.x + Math.cos(ang) * dd;
      ty = p.y + Math.sin(ang) * dd;
      p.carrier = null;
      p.dead = false;
      p.leg++;
      p.shot = null;
      p.saucer = saucer;
      this.humanPassLeg = a.manual ? p.leg : -1;
      p.vx = Math.cos(ang) * speed;
      p.vy = Math.sin(ang) * speed;
      p.h = 0.02;
      p.vh = saucer ? 3.2 : 0;
      p.passTo = m;
      p.passBy = a;
      p.last = a;
      p.noTouch = a;
      p.noTouchUntil = this.tau + 0.3;
      this.released(a);
      this.armIcing(a);
      a.lastPuck = this.tau;
      a.cool = this.tau + 0.25;
      this.releaseRec(a, saucer ? "saucer" : "pass", { x: tx, y: ty }, 0.2);
      const zp = this.seatFor(a.side);
      if (zp && a.manual) zp.ctl = m.id;
    }
    dump(a) {
      const s = a.side, me = loc(s, a), far = me.y < MID2 ? 26 : 4;
      const t = loc(s, { x: OPP_GOAL + 1.5, y: far });
      this.slide(a, t, 17, 0.25);
      this.play("dump", s, `${a.name} \u0432\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u0432 \u0437\u043E\u043D\u0443`, a);
    }
    /** R1 + the shot (a quick one): a dump-in round the boards into the far corner (or the corner the stick points to). */
    dumpIn(a, aim) {
      const s = a.side, me = loc(s, a), ay = Math.hypot(aim.x, aim.y) > 0.3 ? s ? -aim.y : aim.y : 0;
      const side = Math.abs(ay) > 0.3 ? ay > 0 ? 26 : 4 : me.y < MID2 ? 26 : 4;
      this.slide(a, loc(s, { x: OPP_GOAL + 1.5, y: side }), 18, 0.25);
      this.play("dump", s, `${a.name} \u0432\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u0432 \u0437\u043E\u043D\u0443`, a);
    }
    /** R1 held + the shot: a flip — the puck lobbed high (about 2 m) over the sticks, some 16 m on where he aims. */
    flipPuck(a, aim) {
      let ax = aim.x, ay = aim.y;
      if (Math.hypot(ax, ay) < 0.3) {
        ax = Math.cos(a.fa);
        ay = Math.sin(a.fa);
      }
      const d = Math.hypot(ax, ay) || 1, t = inside({ x: a.x + ax / d * 17, y: a.y + ay / d * 17 }, 1.5);
      this.slide(a, t, 13, 0);
      this.puck.saucer = true;
      this.puck.h = 0.1;
      this.puck.vh = 6.2;
      this.play("clear", a.side, `${a.name} \u043F\u043E\u0434\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443`, a);
    }
    /** R3 with the puck: kicked off the skate a little ahead of him, onto his own stick a moment later. */
    kick(a) {
      const p = this.puck;
      if (p.carrier !== a) return;
      const along = Math.max(0, Math.cos(a.fa) * a.vx + Math.sin(a.fa) * a.vy), sp = along + 1.8;
      this.loose(Math.cos(a.fa) * sp, Math.sin(a.fa) * sp);
      p.x = a.x + Math.cos(a.fa) * 0.3;
      p.y = a.y + Math.sin(a.fa) * 0.3;
      p.noTouch = a;
      p.noTouchUntil = this.tau + 0.2;
      p.last = a;
      this.released(a);
      a.act = { k: "kick", t0: this.tau };
      a.cool = this.tau + 0.35;
      a.lastPuck = this.tau;
      this.play("loose", a.side, `${a.name}: \u043F\u043D\u0443\u043B \u0448\u0430\u0439\u0431\u0443 \u043A\u043E\u043D\u044C\u043A\u043E\u043C`, a);
    }
    /** L1 + R1 on defence: he lays out along the ice (a dive) — a wide body to block a shot or a pass for a second. */
    dive(a) {
      a.act = null;
      if (Math.hypot(a.vx, a.vy) > 1.2) a.fa = Math.atan2(a.vy, a.vx);
      a.vx += Math.cos(a.fa) * 2.2;
      a.vy += Math.sin(a.fa) * 2.2;
      a.diveUntil = this.tau + 1.15;
      a.diveSweepAt = this.tau + 0.25;
      a.diveSweepDir = 1;
      a.stun = 1.15;
      a.fall = 1.15;
      a.fallK = "front";
      a.fallS = 1;
      a.fallAt = this.tau;
      a.cool = this.tau + 1.3;
      this.play("block", a.side, `${a.name} \u043B\u043E\u0436\u0438\u0442\u0441\u044F \u043F\u043E\u0434 \u0448\u0430\u0439\u0431\u0443`, a);
    }
    /** One pass of a stick sweep (R1 held on defence): the blade along the ice in an arc in front of him. */
    resolveSweep(a) {
      const p = this.puck, c = p.carrier;
      if (!c || c.side === a.side || dist(a, c) > 2.4) return;
      const from = a.fa - 1 * (a.sweepDir ?? 1), pts = [];
      for (let k = 0; k <= 20; k++) {
        const ang = from + (a.sweepDir ?? 1) * 2 * k / 20;
        pts.push({ x: a.x + Math.cos(ang) * 1.3, y: a.y + Math.sin(ang) * 1.3 });
      }
      a.sweepDir = -(a.sweepDir ?? 1);
      const hit = this.stickContact(pts, c);
      if (!hit) return;
      if (hit.what === "puck" || hit.what === "blade") {
        c.act = null;
        c.cool = Math.max(c.cool, this.tau + 0.4);
        const ang = from + -a.sweepDir * 2 * hit.i / 20, tx = -Math.sin(ang) * -a.sweepDir, ty = Math.cos(ang) * -a.sweepDir;
        const sp = hit.what === "puck" ? 2.6 : 1.6;
        this.loose(c.vx * 0.4 + tx * sp, c.vy * 0.4 + ty * sp);
        p.noTouch = c;
        p.noTouchUntil = this.tau + 0.45;
        this.play("takeaway", a.side, `\u0412\u044B\u0431\u0438\u043B \u0448\u0430\u0439\u0431\u0443 \u043A\u043B\u044E\u0448\u043A\u043E\u0439: ${a.name}`, a);
        return;
      }
      if (hit.what === "legs") this.stickInLegs(a, c, true);
    }
    /**
     * One pass of the stick swept across the ice in front of a man laid out in a dive: his hands are out past his
     * helmet (some 0.75 m ahead of him), the blade a stick's length beyond them in an arc from one side to the other.
     * It knocks the puck off a carrier's stick (or a loose puck) away sideways.
     */
    diveSweep(a) {
      const p = this.puck, c = p.carrier, dir = a.diveSweepDir ?? 1;
      a.diveSweepDir = dir > 0 ? -1 : 1;
      if (p.dead || p.shot || p.h > 0.25 || c && c.side === a.side || dist(a, p) > 2.6) return;
      const hx = a.x + Math.cos(a.fa) * 0.75, hy = a.y + Math.sin(a.fa) * 0.75, from = a.fa - 0.75 * dir, pts = [];
      for (let k = 0; k <= 20; k++) {
        const ang2 = from + dir * 1.5 * k / 20;
        pts.push({ x: hx + Math.cos(ang2) * 1.35, y: hy + Math.sin(ang2) * 1.35 });
      }
      let i = -1;
      if (c) {
        const hit = this.stickContact(pts, c);
        if (hit && (hit.what === "puck" || hit.what === "blade")) i = hit.i;
      } else i = pts.findIndex((q) => dist(q, p) < 0.22);
      if (i < 0) return;
      const ang = from + dir * 1.5 * i / 20, tx = -Math.sin(ang) * dir, ty = Math.cos(ang) * dir;
      if (c) {
        c.act = null;
        c.cool = Math.max(c.cool, this.tau + 0.4);
      }
      this.loose((c ? c.vx * 0.4 : p.vx * 0.3) + tx * 3, (c ? c.vy * 0.4 : p.vy * 0.3) + ty * 3);
      if (c) {
        p.noTouch = c;
        p.noTouchUntil = this.tau + 0.45;
      }
      p.last = a;
      p.icing = null;
      this.released(a, true);
      this.play("takeaway", a.side, `${a.name} \u0432 \u043F\u0430\u0434\u0435\u043D\u0438\u0438 \u0432\u044B\u0431\u0438\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u043A\u043B\u044E\u0448\u043A\u043E\u0439`, a);
    }
    /**
     * The puck is played toward the far end (a shot, a pass, a clear, a dump): icing is pending if it left from the
     * team's own half — the puck itself short of the red line (the line counts as the attacking half) — and the team
     * is not short-handed by penalties at that moment (a pulled goalie does not count).
     */
    armIcing(a) {
      const p = this.puck, s = a.side;
      p.icing = loc(s, p).x < RED - 0.1 && this.manpower(s) >= this.manpower(1 - s) ? s : null;
      p.icingY = p.y;
      p.icingCrossed = false;
      p.icingCall = false;
      p.icingT = 0;
    }
    callIcing() {
      const p = this.puck, s = p.icing;
      this.out.push({ type: "icing", side: s });
      this.play("icing", s, `\u041F\u0440\u043E\u0431\u0440\u043E\u0441: ${this.teams[s].short ?? this.teams[s].name}`);
      this.startStop("icing", zoneDot(s, p.icingY ?? p.y), 1.2, s);
    }
    /**
     * Hybrid icing (rules 65–66), watched as the puck travels: no icing if a defender could have played it on its
     * way (or let it go on his way to the bench), if the defending goalie comes out of his crease for it, or if it hits
     * the goal frame (see puckSub); otherwise the race to the end-zone faceoff dots decides — the defender first (or too
     * close to call): icing as soon as the puck is over the goal line; the attacker first: play on. A puck rimmed round
     * behind the net and coming back out: whoever is nearer the puck. Only a defender going for it: icing once he is over
     * his blue line; nobody going for it: icing a moment after the puck crossed.
     */
    icingWatch(ox, oy) {
      const p = this.puck, s = p.icing, o = 1 - s, l = loc(s, p), lo = loc(s, { x: ox, y: oy });
      if (p.inNet !== null || p.carrier) return;
      const team = this.teams[s].short ?? this.teams[s].name;
      const wave = (why) => {
        p.icing = null;
        if (l.x < OPP_BLUE) return;
        this.out.push({ type: "waived", side: s, text: `\u041F\u0440\u043E\u0431\u0440\u043E\u0441 \u043D\u0435 \u0437\u0430\u0444\u0438\u043A\u0441\u0438\u0440\u043E\u0432\u0430\u043D (${team}): ${why}` });
        this.play("loose", s, `\u041F\u0440\u043E\u0431\u0440\u043E\u0441\u0430 \u043D\u0435\u0442: ${why}`);
      };
      if (!p.icingCrossed && p.h < 0.5 && Math.hypot(p.vx, p.vy) < 30) {
        for (const d of this.skaters(o)) if (d.stun <= 0 && segDist(d, { x: ox, y: oy }, p) < 1.2 && !(p.noTouch === d && this.tau < p.noTouchUntil)) {
          wave(`${d.name} \u043C\u043E\u0433 \u0441\u044B\u0433\u0440\u0430\u0442\u044C \u0448\u0430\u0439\u0431\u0443`);
          return;
        }
      }
      const g = this.goalieOf(o);
      if (g && l.x > OPP_BLUE && dist(loc(s, g), { x: OPP_GOAL, y: MID2 }) > 2.5) {
        wave(`\u0432\u0440\u0430\u0442\u0430\u0440\u044C ${g.name} \u0432\u044B\u0448\u0435\u043B \u0437\u0430 \u0448\u0430\u0439\u0431\u043E\u0439`);
        return;
      }
      if (!p.icingCrossed && lo.x <= OPP_GOAL && l.x > OPP_GOAL && Math.abs(l.y - MID2) > POST + 0.1) {
        p.icingCrossed = true;
        p.icingT = this.tau;
      }
      const sp = Math.hypot(p.vx, p.vy);
      if (p.icingCall) {
        if (p.icingCrossed) this.callIcing();
        else if (sp < 0.4) p.icing = null;
        return;
      }
      if (!p.icingCrossed && sp < 0.4) {
        p.icing = null;
        return;
      }
      if (l.x < OPP_BLUE) return;
      const DOT = L - RINK.endDot;
      const att = this.skaters(s, false).filter((a) => a.stun <= 0), def = this.skaters(o, false).filter((a) => a.stun <= 0);
      const lead = (list) => list.reduce((b, a) => !b || loc(s, a).x > loc(s, b).x ? a : b, null);
      const la = lead(att), ld = lead(def), ax = la ? loc(s, la).x : -99, dx = ld ? loc(s, ld).x : -99;
      const decide = (attFirst) => {
        if (attFirst && la) {
          wave(`${la.name} \u043F\u0435\u0440\u0432\u044B\u043C \u0443\u0441\u043F\u0435\u0432\u0430\u0435\u0442 \u043A \u0442\u043E\u0447\u043A\u0430\u043C`);
          return;
        }
        p.icingCall = true;
        if (p.icingCrossed) this.callIcing();
      };
      const lvx = s ? -p.vx : p.vx;
      if (ax >= DOT || dx >= DOT) decide(ax >= DOT && ax - dx > 0.6);
      else if (p.icingCrossed && l.x < OPP_GOAL - 0.3 && lvx < -0.5) {
        const near = (list) => Math.min(99, ...list.map((a) => dist(a, p)));
        decide(near(att) < near(def) - 0.6);
      } else if (p.icingCrossed && (this.tau - p.icingT > 2.5 || dx > OPP_BLUE && ax < dx - 4)) decide(false);
    }
    clear(a, pk) {
      const s = a.side, me = loc(s, a);
      const pressure = Math.min(9, ...this.skaters(1 - s, false).map((x) => dist(x, a)));
      if (!pk && me.x < BLUE - 4 && pressure < 2.2 && this.rand() < 0.4) {
        const side = me.y < MID2 ? 0 : W2, t2 = loc(s, { x: clamp2(me.x + 9, BLUE - 3, BLUE - 0.5), y: side });
        const speed = 19, d = dist(a, t2), T = d / speed, k = this.diffOf(a);
        const aimH = 1.75 + this.rand() * 0.7 + this.gauss() * (0.7 - a.pass / 400) / Math.sqrt(k);
        this.slide(a, t2, speed, 0);
        this.puck.saucer = true;
        this.puck.vh = (aimH - 0.02 + 4.905 * T * T) / T;
        this.play("clear", s, `${a.name} \u0432\u044B\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u043F\u043E \u0441\u0442\u0435\u043A\u043B\u0443`, a);
        return;
      }
      const t = pk ? loc(s, { x: OPP_GOAL + 2, y: me.y < MID2 ? 6 : 24 }) : loc(s, { x: BLUE + 9, y: me.y < MID2 ? 1.2 : 28.8 });
      this.slide(a, t, pk ? 24 : 17, pk ? 1.2 : 0.2);
      this.play("clear", s, `${a.name} \u0432\u044B\u0431\u0440\u0430\u0441\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u0438\u0437 \u0437\u043E\u043D\u044B`, a);
    }
    slide(a, t, speed, loft) {
      const p = this.puck, dx = t.x - p.x, dy = t.y - p.y, d = Math.hypot(dx, dy) || 1;
      p.carrier = null;
      p.dead = false;
      p.leg++;
      p.shot = null;
      p.passTo = null;
      p.passBy = null;
      p.saucer = loft > 0.5;
      p.vx = dx / d * speed;
      p.vy = dy / d * speed;
      p.h = 0.02;
      p.vh = loft * 4;
      p.last = a;
      p.noTouch = a;
      p.noTouchUntil = this.tau + 0.4;
      this.released(a);
      this.armIcing(a);
      a.lastPuck = this.tau;
      a.cool = this.tau + 0.3;
      this.releaseRec(a, "pass", t, 0.2);
    }
    /** A newly assigned carrier (faceoff, penalty shot or restored setup) may not
     * have had a puck tick yet. Never load from an obsolete point metres away. */
    heldBlade(a) {
      return dist(a, this.puck) <= 1.7 ? bladeOffset(a.x, a.y, a.fa, this.puck) : carryOffset(a.hand, this.tau, Math.hypot(a.vx, a.vy), a.id.length);
    }
    deke(a, mx, my, forced, kindIn) {
      const opps = this.skaters(1 - a.side, false);
      const nearest = opps.reduce((b, x) => !b || dist(x, a) < dist(b, a) ? x : b, null);
      let s = forced ?? 1;
      if (!forced) {
        const lat = -Math.sin(a.fa) * mx + Math.cos(a.fa) * my;
        if (Math.abs(lat) > 0.25) s = lat > 0 ? 1 : -1;
        else if (nearest) s = (nearest.x - a.x) * -Math.sin(a.fa) + (nearest.y - a.y) * Math.cos(a.fa) > 0 ? -1 : 1;
      }
      const kind = kindIn ?? "side";
      a.act = { k: "deke", t0: this.tau, s, kind, blade: this.heldBlade(a) };
      a.cool = this.tau + DEKE_DUR[kind] + 0.3;
      const g = this.goalieOf(1 - a.side);
      const nx = -Math.sin(a.fa) * s, ny = Math.cos(a.fa) * s;
      if (kind === "side") {
        a.vx += nx * 1.6;
        a.vy += ny * 1.6;
        if (g && dist(g, a) < 5.5) {
          a.dekeBeat = this.tau;
          a.dekeF = 1.6;
          a.dekeR = 6;
        }
      } else if (kind === "toe") {
        a.vx += nx * 1.2;
        a.vy += ny * 1.2;
        const front = opps.find((o) => o.stun <= 0 && dist(o, a) < 2.8 && Math.cos(angDiff(a.fa, Math.atan2(o.y - a.y, o.x - a.x))) > 0.4);
        if (front && this.rand() < 0.35 + (a.hands - front.def) / 150) {
          front.stun = 0.35;
          front.stagger = this.tau + 0.4;
        }
        if (g && dist(g, a) < 5) {
          a.dekeBeat = this.tau;
          a.dekeF = 1.7;
          a.dekeR = 6;
        }
      } else if (kind === "between") {
        a.vx += nx * 1;
        a.vy += ny * 1;
        if (g && dist(g, a) < 7) {
          a.dekeBeat = this.tau;
          a.dekeF = 1.95;
          a.dekeR = 7;
        }
      } else if (kind === "spin") {
        if (nearest && dist(nearest, a) < 3) {
          const ax = a.x - nearest.x, ay = a.y - nearest.y, d = Math.hypot(ax, ay) || 1;
          a.vx = a.vx * 0.75 + ax / d * 1.4;
          a.vy = a.vy * 0.75 + ay / d * 1.4;
        } else {
          a.vx *= 0.85;
          a.vy *= 0.85;
        }
        if (g && dist(g, a) < 4.5) {
          a.dekeBeat = this.tau;
          a.dekeF = 1.5;
          a.dekeR = 5;
        }
      } else {
        if (g && dist(g, a) < 11) {
          a.dekeBeat = this.tau;
          a.dekeF = 1.45;
          a.dekeR = 11;
        }
        const net = loc(a.side, { x: OPP_GOAL, y: MID2 });
        for (const o of opps) if (o.stun <= 0 && segDist(o, a, net) < 0.9 && dist(o, a) < 4.5 && this.rand() < 0.55) {
          o.stun = 0.4;
          o.stagger = this.tau + 0.4;
        }
      }
      const near = opps.some((o) => dist(o, a) < 1.5);
      const risk = { side: 0.14, toe: 0.16, between: 0.22, spin: 0.12, fake: 0.05 }[kind] - a.hands / 900;
      if (near && this.rand() < risk) {
        this.loose(a.vx + Math.cos(a.fa) * 2, a.vy + Math.sin(a.fa) * 2);
        this.puck.noTouch = a;
        this.puck.noTouchUntil = this.tau + 0.4;
        return;
      }
      if (this.human(a.side) && a.manual) this.play("loose", a.side, `${a.name}: ${DEKE_NAME[kind]}`, a);
    }
    /** The deke an AI carrier picks: his hands and the situation (a checker on his back: a spin; a man in front: a toe drag). */
    aiDekeKind(a, closeGoalie) {
      const r = this.rand(), h = a.hands;
      const behind = this.skaters(1 - a.side, false).some((o) => dist(o, a) < 1.8 && Math.cos(angDiff(a.fa, Math.atan2(o.y - a.y, o.x - a.x))) < -0.2);
      if (r * 7.31 % 1 < 0.3 * a.star * a.star) {
        if (a.arch === "dangler") return behind ? "spin" : h > 70 ? "between" : "toe";
        if (a.arch === "sniper" && closeGoalie) return "fake";
      }
      if (behind && r < 0.45) return "spin";
      if (closeGoalie) return r < 0.25 && h > 72 ? "between" : r < 0.55 ? "fake" : "side";
      if (h > 76 && r < 0.15) return "between";
      return r < 0.45 ? "toe" : "side";
    }
    /** kindIn forces the kind of hit (the NHL buttons: Y a board pin, the stick down-and-up a shoulder check); light: a push check */
    startCheck(a, tgt, kindIn, light = false) {
      const o = 1 - a.side;
      const cands = this.skaters(o, false).filter((b) => b.stun <= 0 && dist(a, b) < 2.6 && Math.cos(angDiff(a.fa, Math.atan2(b.y - a.y, b.x - a.x))) > 0.35);
      const t = tgt ?? cands.sort((p, q) => dist(a, p) - dist(a, q))[0];
      let kind = "shoulder";
      if (t) {
        const boards = inside(t, 1.6).x !== t.x || inside(t, 1.6).y !== t.y;
        const dx = t.x - a.x, dy = t.y - a.y, d = Math.hypot(dx, dy) || 1, tsp = Math.hypot(t.vx, t.vy);
        const across = tsp > 2.5 ? Math.abs((t.vx * dy - t.vy * dx) / (d * tsp)) : 0;
        if (boards && Math.hypot(a.vx - t.vx, a.vy - t.vy) < 4.5) kind = "pin";
        else if (across > 0.75) kind = "hip";
      }
      if (kindIn) kind = kindIn;
      const onPuck = !!t && (this.puck.carrier === t || this.tau - t.ownAt < 0.35);
      a.act = { k: "check", t0: this.tau, tgt: t ?? null, done: !t, kind, onPuck, ...light ? { light } : {} };
      a.cool = this.tau + (light ? 0.6 : 0.9);
      if (t) {
        const dx = t.x - a.x, dy = t.y - a.y, d = Math.hypot(dx, dy) || 1, kick = light ? 1.2 : 2.2;
        a.vx += dx / d * kick;
        a.vy += dy / d * kick;
      }
    }
    /** An AI defender who sees the carrier's skates between his stick and the puck pulls it back (the better, the surer). */
    holdsBack(a) {
      return !a.manual && this.rand() < clamp2(0.66 + (a.check - 60) / 120 + (this.diffOf(a) - 1) * 0.2, 0.5, 0.93);
    }
    /** Whether a's poke at the carrier c is a stick lift: from beside or behind him (or always, when asked for). */
    liftFrom(a, c, force = false) {
      return c.side !== a.side && dist(a, c) < (force ? 2.1 : 1.9) && (force || Math.cos(angDiff(c.fa, Math.atan2(a.y - c.y, a.x - c.x))) < 0.1);
    }
    startPoke(a, forceLift = false) {
      const c = this.puck.carrier;
      const lift = !!c && this.liftFrom(a, c, forceLift);
      a.act = { k: "poke", t0: this.tau, done: false, lift };
      a.cool = this.tau + 0.7;
    }
    acts() {
      for (const a of this.onIce()) {
        if ((a.diveUntil ?? 0) > this.tau && this.tau >= (a.diveSweepAt ?? Infinity)) {
          a.diveSweepAt = this.tau + 0.4;
          this.diveSweep(a);
        }
        const act = a.act;
        if (!act) continue;
        if (act.k === "deke" && this.tau - act.t0 > DEKE_DUR[act.kind]) a.act = null;
        else if (act.k === "kick") {
          if (this.tau - act.t0 > 0.4) a.act = null;
        } else if (act.k === "sweep") {
          if (this.tau >= act.at) {
            act.at = this.tau + 0.4;
            this.resolveSweep(a);
          }
        } else if (act.k === "windup" && this.puck.carrier !== a) a.act = null;
        else if (act.k === "poke") {
          if (!act.done && this.tau - act.t0 > 0.12) {
            act.done = true;
            this.resolvePoke(a);
          }
          if (this.tau - act.t0 > 0.38) a.act = null;
        } else if (act.k === "reach") {
          if (!act.done && this.tau - act.t0 > REACH_DUR * 0.4) {
            act.done = true;
            this.resolveReach(a);
          }
          if (this.tau - act.t0 > REACH_DUR) a.act = null;
        } else if (act.k === "check") {
          const t = act.tgt;
          if (!act.done && t && t.on === "ice" && dist(a, t) < 0.95) {
            act.done = true;
            this.resolveCheck(a, t);
          }
          if (this.tau - act.t0 > 0.42) {
            if (!act.done) {
              act.done = true;
              if (t && Math.hypot(a.vx, a.vy) > 5.5) this.jolt(a, this.tau + 0.35, a.vx, a.vy, 0.4);
            }
            a.act = null;
          }
        }
      }
    }
    /**
     * What a stick laid along `pts` (the blade's path: a poke's thrust, a sweep's arc — nearest first) touches first
     * on the carrier c: the puck, his blade, his shaft, or his skates. The carrier's stick runs from his hands (in
     * front of his chest) to the blade cupping the puck; his skates are a disc under him.
     */
    stickContact(pts, c) {
      const p = this.puck, b = { x: p.x, y: p.y };
      const h = { x: c.x + Math.cos(c.fa) * 0.3, y: c.y + Math.sin(c.fa) * 0.3 };
      const hb = Math.hypot(h.x - b.x, h.y - b.y) || 1, heel = { x: b.x + (h.x - b.x) / hb * 0.3, y: b.y + (h.y - b.y) / hb * 0.3 };
      for (let i = 0; i < pts.length; i++) {
        const q = pts[i];
        if (dist(q, b) < 0.17) return { what: "puck", at: q, i };
        if (segDist(q, b, heel) < 0.13) return { what: "blade", at: q, i };
        if (segDist(q, heel, h) < 0.09) return { what: "shaft", at: q, i };
        if (dist(q, c) < (c.boardPlay ? 0.48 : c.protect ? 0.42 : 0.3)) return { what: "legs", at: q, i };
      }
      return null;
    }
    /**
     * The blade's path of a poke from a toward `dir`: from the end of his natural reach out to full stretch. `side`
     * shifts where it starts across his body (a lift reaching round the carrier's hip on the forehand or backhand).
     */
    pokePath(a, dir, from = 0.25, to = 1.6, side = 0) {
      const out = [], ox = a.x - Math.sin(dir) * side, oy = a.y + Math.cos(dir) * side;
      for (let r = from; r <= to + 1e-9; r += 0.05) out.push({ x: ox + Math.cos(dir) * r, y: oy + Math.sin(dir) * r });
      return out;
    }
    /** A blade path bent round a point (his hip) on to a target: from `from` metres out, null if longer than `reach`. */
    bentPath(a, via, to, from, reach) {
      const l1 = dist(a, via), l2 = dist(via, to);
      if (l1 + l2 > reach || l1 < from) return null;
      const out = [];
      for (let r = from; r <= l1 + l2 + 1e-9; r += 0.05) {
        if (r <= l1) out.push({ x: a.x + (via.x - a.x) * r / l1, y: a.y + (via.y - a.y) * r / l1 });
        else {
          const u = (r - l1) / (l2 || 1);
          out.push({ x: via.x + (to.x - via.x) * u, y: via.y + (to.y - via.y) * u });
        }
      }
      return out;
    }
    /**
     * Where a stick goes: the manager's man pokes the way he faces (helped onto the puck when it is roughly
     * there); the AI aims at the puck, less precisely on the easy levels. A lift goes for the carrier's stick instead
     * of the puck — the first point along his shaft it can reach without his skates in the way, straight on or
     * reaching round his hip; `null` when there is none (the stick would only find his legs).
     */
    pokeLine(a, lift = a.act?.k === "poke" && !!a.act.lift, noisy = true) {
      const p = this.puck, toPuck = Math.atan2(p.y - a.y, p.x - a.x), off = angDiff(a.fa, toPuck), c = p.carrier;
      if (a.manual && !(lift && c && c.side !== a.side)) {
        const dir = Math.abs(off) < 0.6 ? a.fa + off * 0.85 : a.fa;
        return { dir, pts: this.pokePath(a, dir) };
      }
      if (a.manual) noisy = false;
      const noise = noisy ? (this.rand() - 0.5) * 0.24 / this.diffOf(a) : 0;
      if (c && c.side !== a.side && lift) {
        const h = { x: c.x + Math.cos(c.fa) * 0.3, y: c.y + Math.sin(c.fa) * 0.3 };
        for (const side of [0, 0.4, -0.4]) for (const f of [0.55, 0.35, 0.75, 0.2, 0.9]) {
          const t = { x: h.x + (p.x - h.x) * f, y: h.y + (p.y - h.y) * f };
          const o = { x: a.x, y: a.y }, d0 = Math.atan2(t.y - o.y, t.x - o.x);
          const ox = a.x - Math.sin(d0) * side, oy = a.y + Math.cos(d0) * side, dir = Math.atan2(t.y - oy, t.x - ox);
          if (Math.hypot(t.x - ox, t.y - oy) > 1.6) continue;
          const hit = this.stickContact(this.pokePath(a, dir, 0.45, 1.6, side), c);
          if (hit && hit.what !== "legs") return { dir: dir + noise, pts: this.pokePath(a, dir + noise, 0.45, 1.6, side) };
        }
        const px = -Math.sin(c.fa), py = Math.cos(c.fa), near = (a.x - c.x) * px + (a.y - c.y) * py >= 0 ? 1 : -1;
        for (const sd of [near, -near]) {
          const hip = { x: c.x + px * 0.46 * sd + Math.cos(c.fa) * 0.1, y: c.y + py * 0.46 * sd + Math.sin(c.fa) * 0.1 };
          for (const f of [0.5, 0.25, 0.8]) {
            const t = { x: h.x + (p.x - h.x) * f + (noisy ? (this.rand() - 0.5) * 0.12 / this.diffOf(a) : 0), y: h.y + (p.y - h.y) * f };
            const pts = this.bentPath(a, hip, t, 0.45, 1.9);
            if (!pts) continue;
            const hit = this.stickContact(pts, c);
            if (hit && hit.what !== "legs") return { dir: Math.atan2(hip.y - a.y, hip.x - a.x), pts };
          }
        }
        return null;
      }
      return { dir: toPuck + noise, pts: this.pokePath(a, toPuck + noise) };
    }
    /**
     * The stick in the carrier's skates instead of on the puck: whether he goes down depends on his speed and his
     * balance — down, it is a trip; staying up but held up, a hook now and then (the referee's call either way).
     */
    stickInLegs(a, c, sweep = false) {
      const spd = Math.hypot(c.vx, c.vy);
      const pFall = clamp2(0.12 + spd / 14 - (c.bal - 60) / 160, 0.06, 0.75) * (sweep ? 0.8 : 1);
      if (this.rand() < pFall) {
        this.knockDown(c, "front", 1, 0.85);
        if (this.rand() < 0.8) this.foul(a, PEN_REASON.trip, c);
        else this.play("loose", a.side, `${c.name} \u043F\u0430\u0434\u0430\u0435\u0442 \u043F\u043E\u0441\u043B\u0435 \u043A\u043E\u043D\u0442\u0430\u043A\u0442\u0430 \u043A\u043B\u044E\u0448\u043A\u043E\u0439 \u2014 \u0441\u0432\u0438\u0441\u0442\u043E\u043A \u043C\u043E\u043B\u0447\u0438\u0442`, c);
      } else {
        c.stagger = Math.max(c.stagger, this.tau + 0.3);
        c.vx *= 0.75;
        c.vy *= 0.75;
        const behind = Math.cos(angDiff(c.fa, Math.atan2(a.y - c.y, a.x - c.x))) < -0.2;
        if (this.rand() < (behind ? 0.12 : 0.04)) this.foul(a, PEN_REASON.hook, c);
      }
    }
    /**
     * A poke check / a stick lift resolved by where the sticks actually meet (no dice for the takeaway itself):
     * on the puck — it is knocked off his blade along the thrust (met close in, the poker gathers it); on his blade —
     * it is jarred loose at his feet; on the shaft — a lift takes his stick off the ice and the puck stays, a chop
     * makes him fumble it; in his skates — he may go down: a trip.
     */
    resolvePoke(a) {
      const p = this.puck, c = p.carrier;
      const lift = a.act?.k === "poke" && !!a.act.lift;
      if (c && c.side !== a.side) {
        const line = this.pokeLine(a);
        const dir = line?.dir ?? Math.atan2(p.y - a.y, p.x - a.x);
        const hit = this.stickContact(line?.pts ?? this.pokePath(a, dir, 0.45), c);
        if (!hit) return;
        if (hit.what === "legs" && this.holdsBack(a)) return;
        const reachAt = dist(a, hit.at);
        const take = (how) => {
          c.act = null;
          c.cool = Math.max(c.cool, this.tau + 0.4);
          this.play("takeaway", a.side, `${how}: ${a.name}`, a);
        };
        if (lift && (hit.what === "shaft" || hit.what === "blade")) {
          take("\u041F\u043E\u0434\u0431\u0438\u043B \u043A\u043B\u044E\u0448\u043A\u0443");
          c.stagger = this.tau + 0.3;
          c.cool = Math.max(c.cool, this.tau + 0.5);
          if (dist(this.blade(a), p) < 0.9) this.steal(a, c);
          else {
            this.loose(c.vx * 0.25, c.vy * 0.25);
            p.noTouch = c;
            p.noTouchUntil = this.tau + 0.5;
          }
          if (this.rand() < (hit.what === "shaft" ? 0.05 : 0.015)) {
            const blood = this.rand() < 0.25;
            c.stagger = Math.max(c.stagger, this.tau + 0.4);
            this.foul(a, PEN_REASON.high, c, blood ? 4 : 2);
          }
          return;
        }
        if (hit.what === "puck") {
          take(lift ? "\u041F\u043E\u0434\u0431\u0438\u043B \u043A\u043B\u044E\u0448\u043A\u0443" : "\u041E\u0442\u0431\u043E\u0440 \u043A\u043B\u044E\u0448\u043A\u043E\u0439");
          if (this.rand() < clamp2((c.hands - a.check) / 160 + 0.08, 0.02, 0.3)) {
            c.stagger = Math.max(c.stagger, this.tau + 0.12);
            return;
          }
          if (reachAt < 1.25 && Math.hypot(a.vx - c.vx, a.vy - c.vy) < 6) {
            this.steal(a, c);
            return;
          }
          const n = { x: p.x - hit.at.x, y: p.y - hit.at.y }, nd = Math.hypot(n.x, n.y) || 1;
          const kx = Math.cos(dir) * 0.6 + n.x / nd * 0.4, ky = Math.sin(dir) * 0.6 + n.y / nd * 0.4, kd = Math.hypot(kx, ky) || 1;
          const sp = 1.6 + 1.8 * clamp2((reachAt - 0.6) / 1, 0, 1) + (a.check - 60) / 50;
          this.loose(c.vx * 0.35 + kx / kd * sp, c.vy * 0.35 + ky / kd * sp);
          p.noTouch = c;
          p.noTouchUntil = this.tau + 0.45;
          return;
        }
        if (hit.what === "blade") {
          take("\u0412\u044B\u0431\u0438\u043B \u0448\u0430\u0439\u0431\u0443 \u0441 \u043A\u0440\u044E\u043A\u0430");
          if (this.rand() < 0.025) this.foul(a, PEN_REASON.slash, c);
          this.loose(c.vx * 0.8 + Math.cos(dir) * 1.3, c.vy * 0.8 + Math.sin(dir) * 1.3);
          p.noTouch = c;
          p.noTouchUntil = this.tau + 0.25;
          return;
        }
        if (hit.what === "shaft") {
          if (this.rand() < clamp2(0.35 + (c.hands - 60) / 80, 0.15, 0.8)) {
            c.stagger = Math.max(c.stagger, this.tau + 0.15);
          } else {
            take("\u0412\u044B\u0431\u0438\u043B \u043A\u043B\u044E\u0448\u043A\u0443");
            this.loose(c.vx * 0.7 + Math.cos(dir) * 0.6, c.vy * 0.7 + Math.sin(dir) * 0.6);
            p.noTouch = c;
            p.noTouchUntil = this.tau + 0.25;
          }
          const r = this.rand();
          if (r < (lift ? 0.012 : 0.03)) this.foul(a, PEN_REASON.slash, c);
          else if (lift && r < 0.022) {
            const blood = this.rand() < 0.25;
            c.stagger = Math.max(c.stagger, this.tau + 0.4);
            this.foul(a, PEN_REASON.high, c, blood ? 4 : 2);
          }
          return;
        }
        this.stickInLegs(a, c);
        return;
      }
      const reach = { x: a.x + Math.cos(a.fa) * 1.35, y: a.y + Math.sin(a.fa) * 1.35 };
      if (!c && !p.dead && dist(reach, p) < 0.9 && p.h < 0.4 && !p.shot) {
        const dx = a.x - p.x, dy = a.y - p.y, d = Math.hypot(dx, dy) || 1;
        p.vx = dx / d * 2.5;
        p.vy = dy / d * 2.5;
        p.leg++;
        p.passTo = null;
      }
    }
    resolveCheck(a, t) {
      const dx = t.x - a.x, dy = t.y - a.y, d = Math.hypot(dx, dy) || 1, nx = dx / d, ny = dy / d;
      const closing = Math.max(0, (a.vx - t.vx) * nx + (a.vy - t.vy) * ny);
      const act = a.act?.k === "check" ? a.act : null;
      const kind = act ? act.kind : "shoulder";
      const dk = t.act?.k === "deke" ? t.act.kind : null;
      const tsp = Math.hypot(t.vx, t.vy);
      const k = Math.sqrt(this.diffOf(a) / this.diffOf(t));
      const p = this.puck;
      const late = this.tau - t.ownAt;
      const playing = p.carrier === t || late < 1 || !!act?.onPuck || !p.carrier && !p.shot && !p.dead && dist(t, p) < 1.8 || p.passTo === t && dist(t, p) < 6;
      const slip = clamp2(0.1 + ((t.hands + t.bal) / 2 - a.check) / 220 + (dk === "spin" ? 0.3 : dk ? 0.15 : 0) + (kind === "shoulder" && closing > 8 ? 0.08 : 0) - (kind === "pin" ? 0.08 : 0), 0.04, 0.5) / k;
      const pr = clamp2(0.42 + (a.check - t.bal) / 110 + (kind === "hip" ? tsp / 16 : kind === "pin" ? 0.12 : closing / 14), 0.12, 0.92) * k * (t.boardPlay ? 0.6 : t.protect ? 0.8 : 1);
      const r = this.rand();
      if (r < slip) {
        const sp = Math.hypot(a.vx, a.vy);
        a.act = null;
        this.jolt(a, this.tau + 0.5, a.vx, a.vy, clamp2(sp / 9, 0.3, 0.9));
        if (sp > 6 && this.rand() < 0.3) this.knockDown(a, "front", 1, 0.95);
        else {
          a.stun = 0.25;
        }
        const sl = Math.sign(t.vx * -ny + t.vy * nx) || 1;
        this.jolt(t, this.tau + 0.15, -ny * sl, nx * sl, 0.25);
        this.play("hit", t.side, `${t.name} \u0443\u0432\u0435\u0440\u043D\u0443\u043B\u0441\u044F \u043E\u0442 \u0441\u0438\u043B\u043E\u0432\u043E\u0433\u043E \u2014 ${a.name} \u043C\u0438\u043C\u043E`, t);
        return;
      }
      if (r < slip + (1 - slip) * pr) {
        const light = !!act?.light;
        const impact = (kind === "hip" ? 1.2 + tsp * 0.8 : kind === "pin" ? 1 : 1.5 + closing) * (light ? 0.5 : 1);
        const fall = kind !== "pin" && (impact > 4.2 || this.rand() < (light ? 0.06 : kind === "hip" ? 0.45 : 0.3));
        const fromBehind = Math.cos(angDiff(t.fa, Math.atan2(ny, nx))) > 0.6;
        if (fall) {
          const side = Math.cos(t.fa) * ny - Math.sin(t.fa) * nx > 0 ? 1 : -1;
          this.knockDown(t, kind === "hip" ? "side" : fromBehind ? "front" : "back", side, 1 + impact * 0.1);
        } else {
          t.stun = kind === "pin" ? 0.9 : 0.45;
          t.act = null;
          this.jolt(t, this.tau + 0.45, nx, ny, kind === "pin" ? 0.3 : clamp2(impact / 4.2 * Math.sqrt((a.check + 20) / (t.bal + 20)), 0.25, 1));
        }
        if (kind === "pin") {
          t.vx *= 0.15;
          t.vy *= 0.15;
          a.vx = t.vx;
          a.vy = t.vy;
        } else {
          t.vx = t.vx * 0.3 + nx * impact * 0.6;
          t.vy = t.vy * 0.3 + ny * impact * 0.6;
          a.vx *= 0.5;
          a.vy *= 0.5;
        }
        if (p.carrier === t) {
          const kk = kind === "pin" ? 0.3 : 1;
          this.loose((t.vx * 0.6 + (this.rand() - 0.5) * 3) * kk, (t.vy * 0.6 + (this.rand() - 0.5) * 3) * kk);
          p.noTouch = t;
          p.noTouchUntil = this.tau + 0.6;
        }
        this.hits[a.side]++;
        this.out.push({ type: "hit", side: a.side, player: a.id, victim: t.id });
        this.play("hit", a.side, `${light ? "\u0422\u043E\u043B\u0447\u043E\u043A" : kind === "hip" ? "\u0421\u0438\u043B\u043E\u0432\u043E\u0439 \u0431\u0435\u0434\u0440\u043E\u043C" : kind === "pin" ? "\u041F\u0440\u0438\u0436\u0430\u043B \u043A \u0431\u043E\u0440\u0442\u0443" : "\u0421\u0438\u043B\u043E\u0432\u043E\u0439 \u043F\u0440\u0438\u0451\u043C"}${fall ? " \u2014 \u0441\u043E\u043F\u0435\u0440\u043D\u0438\u043A \u043D\u0430 \u043B\u044C\u0434\u0443" : ""}: ${a.name} \u2014 ${t.name}`, a);
        const nearBoards2 = inside(t, 1.6).x !== t.x || inside(t, 1.6).y !== t.y;
        const r2 = this.rand();
        if (!playing && this.rand() < (late < 2 ? 0.3 : 0.6)) this.foul(a, PEN_REASON.interference, t);
        else if (kind !== "pin" && fromBehind && nearBoards2 && fall && r2 < 0.3) this.foul(a, PEN_REASON.behind, t, 5);
        else if (kind !== "pin" && fromBehind && nearBoards2 && r2 < 0.35) this.foul(a, PEN_REASON.board, t, impact > 5 && fall ? 5 : 2);
        else if (kind === "shoulder" && !light && closing > 7 && r2 < 0.25) this.foul(a, PEN_REASON.charge, t);
        else if (kind === "shoulder" && !light && closing > 6.5 && fall && !fromBehind && r2 < 0.255) this.foul(a, PEN_REASON.head, t, 5);
        else if (kind === "shoulder" && !light && r2 > 0.988) this.foul(a, PEN_REASON.elbow, t, closing > 7 && fall ? 5 : 2);
        else if (kind === "hip" && fall && r2 > 0.97) this.foul(a, PEN_REASON.knee, t);
        else if (kind === "pin" && r2 > 0.94) this.foul(a, PEN_REASON.hold, t);
        return;
      }
      a.act = null;
      a.stun = 0.3;
      this.jolt(a, this.tau + 0.4, -nx, -ny, clamp2(0.3 + closing / 12, 0.3, 0.75));
      a.vx = a.vx * 0.2 - nx * 1.2;
      a.vy = a.vy * 0.2 - ny * 1.2;
      this.jolt(t, this.tau + 0.3, nx, ny, clamp2(0.2 + closing / 16, 0.2, 0.5));
      this.play("hit", t.side, `${t.name} \u0443\u0441\u0442\u043E\u044F\u043B \u043F\u043E\u0441\u043B\u0435 \u0441\u0438\u043B\u043E\u0432\u043E\u0433\u043E ${a.name}`, t);
      if (!playing && late > 2 && this.rand() < 0.15) this.foul(a, PEN_REASON.interference, t);
      else if (playing && this.rand() < 0.035) {
        t.vx *= 0.6;
        t.vy *= 0.6;
        this.foul(a, PEN_REASON.hold, t);
      }
    }
    /** Knocked off balance until `until`: pushed the way (nx, ny) this hard (0…1) — the stronger jolt wins. */
    jolt(a, until, nx, ny, k) {
      const d = Math.hypot(nx, ny);
      if (d > 1e-6 && (a.stagger <= this.tau || k >= (a.jk ?? 0))) {
        a.jx = nx / d;
        a.jy = ny / d;
        a.jk = clamp2(k, 0, 1);
      }
      a.stagger = Math.max(a.stagger, until);
    }
    /** Down on the ice: stunned for `sec` (getting up the last part), falling the given way. */
    knockDown(a, kind, side, sec) {
      a.stun = sec;
      a.fall = sec;
      a.fallK = kind;
      a.fallS = side;
      a.fallAt = this.tau;
      a.act = null;
      if (this.puck.carrier === a) {
        this.loose(a.vx * 0.5 + (this.rand() - 0.5) * 2, a.vy * 0.5 + (this.rand() - 0.5) * 2);
        this.puck.noTouch = a;
        this.puck.noTouchUntil = this.tau + 0.5;
      }
    }
    foul(a, reason, victim, min = 2, kind) {
      if (!this.rules.penalties || this.pending.some((p) => p.player === a)) return;
      if (min === 5 && !kind && (reason === PEN_REASON.head || reason === PEN_REASON.behind) && this.rand() < 0.08) kind = "match";
      const ps = min === 2 && !kind && this.breakaway(a, victim, reason) ? victim : void 0;
      this.pending.push({ side: a.side, player: a, reason, min, ...kind ? { kind } : {}, ...ps ? { ps } : {} });
      if (!ps && min === 2 && victim.fall > 0 && (reason === PEN_REASON.hook || reason === PEN_REASON.hold) && this.rand() < 0.06 && !this.pending.some((p) => p.player === victim)) {
        this.pending.push({ side: victim.side, player: victim, reason: PEN_REASON.dive, min: 2 });
      }
      const mv = foulMove(reason);
      if (mv) a.foulMv = { kind: mv, t0: this.tau - 0.08 };
      this.play("penalty", a.side, `\u041E\u0442\u043B\u043E\u0436\u0435\u043D\u043D\u044B\u0439 \u0448\u0442\u0440\u0430\u0444: ${a.name} \u2014 ${reason}${min === 5 ? " (\u0431\u043E\u043B\u044C\u0448\u043E\u0439 \u0448\u0442\u0440\u0430\u0444)" : ""}`, a);
      void victim;
      if (this.puck.carrier?.side === a.side) this.whistlePenalty();
    }
    /**
     * A clean breakaway fouled from behind (rule: a penalty shot): the man fouled had the puck in the attacking
     * half, nobody but the goalie between him and the net, and the foul was a trip, a hook, a hold or a slash.
     */
    breakaway(a, victim, reason) {
      if (this.opts.kind === "ot3" || victim.goalie) return false;
      if (![PEN_REASON.trip, PEN_REASON.hook, PEN_REASON.hold, PEN_REASON.slash].includes(reason)) return false;
      const p = this.puck, had = p.carrier === victim || this.tau - victim.ownAt < 0.6;
      if (!had) return false;
      const s = victim.side, me = loc(s, victim);
      if (me.x < RED + 2) return false;
      if (me.x < OPP_BLUE - 4 || Math.hypot(me.x - OPP_GOAL, me.y - MID2) > 24) return false;
      const vToNet = loc(s, { x: victim.x + victim.vx, y: victim.y + victim.vy }).x - me.x;
      if (vToNet < 2.5) return false;
      const behind = Math.cos(angDiff(victim.fa, Math.atan2(a.y - victim.y, a.x - victim.x))) < -0.3;
      if (!behind) return false;
      return !this.skaters(1 - s, false).some((d) => d !== a && loc(s, d).x > me.x - 0.5);
    }
    delayedWhistle() {
      if (!this.pending.length) return;
      const s = this.pending[0].side, p = this.puck;
      if (p.carrier?.side === s || p.last?.side === s && p.last !== null && this.tau - p.last.lastPuck < 0.05) this.whistlePenalty();
    }
    whistlePenalty() {
      const s = this.pending[0].side;
      this.startStop("penalty", zoneDot(s, this.puck.y), 1.6);
    }
    loose(vx, vy) {
      const p = this.puck;
      p.carrier = null;
      p.vx = vx;
      p.vy = vy;
      p.vh = 0;
      p.h = 0;
      p.dead = false;
      p.shot = null;
      p.passTo = null;
      p.passBy = null;
      p.leg++;
      p.saucer = false;
    }
    /* ---------------- the puck ---------------- */
    puckStep() {
      const p = this.puck;
      if (p.dead) return;
      if (p.carrier) {
        const c = p.carrier;
        const sp2 = Math.hypot(c.vx, c.vy);
        const carry = carryOffset(c.hand, this.tau, sp2, c.id.length);
        let off = carry.lateral, reach = carry.forward, fa = c.fa;
        if (c.act?.k === "deke") {
          const d = dekeOffset(carry, c.act.kind, (this.tau - c.act.t0) / DEKE_DUR[c.act.kind], c.act.s, c.act.blade);
          off = d.lateral;
          reach = d.forward;
          fa += d.turn;
        }
        const zc = this.seatOf(c);
        const handling = c.manual && zc?.handle && (!c.act || zc.handleFast && c.act.k === "windup" && c.act.what === "pass");
        if (handling && zc?.handle) {
          off = handledOffset(c.hand, zc.handle.lat, zc.handleFast);
          reach = carry.forward + zc.handle.fwd * 0.22;
        }
        if (c.act?.k === "windup" && !handling) {
          if (!c.act.blade) {
            c.act.blade = this.heldBlade(c);
            c.act.bladeAt = this.tau;
          }
          const w = windupOffset(c.act.blade, this.tau - (c.act.bladeAt ?? c.act.t0), c.act.what, c.hand);
          reach = w.forward;
          off = w.lateral;
        }
        if (c.act?.k === "reach") {
          reach = REACH + 0.55 * (1 - smooth01((this.tau - c.act.t0) / REACH_DUR / 0.6 - 0.66));
          off = 0;
        }
        if (c.boardPlay) {
          reach = 0.32;
          off = 0;
        } else if (c.protect && !c.act) {
          const o = this.skaters(1 - c.side, false).reduce((b2, x) => !b2 || dist(x, c) < dist(b2, c) ? x : b2, null);
          if (o && dist(o, c) < 4) {
            const side = (o.x - c.x) * -Math.sin(fa) + (o.y - c.y) * Math.cos(fa) > 0 ? 1 : -1;
            off = -side * 0.62;
            reach = 0.42;
          }
        }
        const b = bladePoint(c.x, c.y, fa, reach, off);
        for (const cg of CAGES) if (inBox(b, cg, 0.06)) {
          const pen = [b.x - (cg.x0 - 0.06), cg.x1 + 0.06 - b.x, b.y - (cg.y0 - 0.06), cg.y1 + 0.06 - b.y], k = pen.indexOf(Math.min(...pen));
          if (k === 0) b.x = cg.x0 - 0.06;
          else if (k === 1) b.x = cg.x1 + 0.06;
          else if (k === 2) b.y = cg.y0 - 0.06;
          else b.y = cg.y1 + 0.06;
        }
        const ib = inside(b, 0.12);
        p.x = ib.x;
        p.y = ib.y;
        p.h = 0;
        p.vx = c.vx;
        p.vy = c.vy;
        p.vh = 0;
        return;
      }
      const sp = Math.hypot(p.vx, p.vy);
      const n = sp > 16 ? 4 : sp > 6 ? 2 : 1, dt = STEP / n;
      for (let i = 0; i < n && !p.dead && !p.carrier && this.mode === "play"; i++) this.puckSub(dt);
    }
    puckSub(dt) {
      const p = this.puck;
      const ox = p.x, oy = p.y, oh = p.h;
      if (p.h > 0 || p.vh > 0) {
        p.vh -= 9.81 * dt;
        p.h += p.vh * dt;
        if (p.h <= 0) {
          p.h = 0;
          p.vh = Math.abs(p.vh) > 1.2 ? -p.vh * 0.25 : 0;
          p.vx *= 0.9;
          p.vy *= 0.9;
          p.saucer = false;
        }
      } else {
        const sp = Math.hypot(p.vx, p.vy);
        if (sp > 0) {
          const ns = Math.max(0, sp - (0.9 + sp * 0.02) * dt);
          p.vx *= ns / sp;
          p.vy *= ns / sp;
        }
      }
      p.x += p.vx * dt;
      p.y += p.vy * dt;
      const shot = p.shot;
      if (shot && p.h < 1) {
        for (const a of this.onIce()) {
          const dive = (a.diveUntil ?? 0) > this.tau;
          if (a.goalie || a === shot.by || a.stun > 0 && !dive || p.noTouch === a && this.tau < p.noTouchUntil) continue;
          const d = segDist(a, { x: ox, y: oy }, p);
          const stance = dive || this.seats().some((z) => z.blockBy === a);
          if (a.side !== shot.side && d < (dive ? p.h < 0.6 ? 1.15 : 0.3 : stance ? p.h < 1.1 ? 0.95 : 0.5 : p.h < 0.5 ? 0.48 : 0.36) && this.rand() < (stance ? 0.96 : 0.8)) {
            this.block(a, shot);
            if (stance) a.stun = Math.max(a.stun, 0.3);
            return;
          }
          if (a.side === shot.side && p.h < 0.5 && dist(this.blade(a), p) < 0.5 && this.rand() < 0.03 * 60 * dt * (a.manual ? 2 : 1)) {
            this.tip(a, shot);
            return;
          }
        }
      }
      if (!shot && p.passBy && p.h < 0.6) {
        for (const a of this.onIce()) {
          if (a.goalie || a.side === p.passBy.side || a.rolled === p.leg || p.noTouch === a && this.tau < p.noTouchUntil) continue;
          const dive = (a.diveUntil ?? 0) > this.tau;
          if (a.stun > 0 && !dive) continue;
          const lane = dive ? 1.2 : this.seats().some((z) => z.blockBy === a) ? 0.95 : a.act?.k === "sweep" ? 1.4 : 0;
          if (!lane || segDist(a, { x: ox, y: oy }, p) > lane) continue;
          a.rolled = p.leg;
          if (this.rand() > (dive ? 0.9 : 0.8)) continue;
          const ang = Math.atan2(p.vy, p.vx) + Math.PI + (this.rand() - 0.5) * 2.4, v = 2 + this.rand() * 3;
          p.vx = Math.cos(ang) * v;
          p.vy = Math.sin(ang) * v;
          p.vh = 0;
          p.h = 0;
          p.leg++;
          p.passTo = null;
          p.passBy = null;
          p.saucer = false;
          p.last = a;
          p.icing = null;
          p.noTouch = null;
          this.released(a, true);
          this.play("interception", a.side, `${a.name} \u043F\u0435\u0440\u0435\u043A\u0440\u044B\u0432\u0430\u0435\u0442 \u043F\u0435\u0440\u0435\u0434\u0430\u0447\u0443`, a);
          return;
        }
      }
      for (const s of [0, 1]) {
        const g = this.goalieOf(s);
        if (!g || g.stun > 0) continue;
        if (shot && shot.side !== s) {
          if (shot.outcome === "goal" && p.x !== ox) {
            const u = (g.x - ox) / (p.x - ox);
            if (u >= 0 && u <= 1) {
              const y = oy + (p.y - oy) * u, h = oh + (p.h - oh) * u;
              if (Math.abs(y - g.y) < 0.38 && h < 0.85) {
                p.x = g.x;
                p.y = y;
                p.h = h;
                shot.outcome = "save";
                this.save(g, shot);
                return;
              }
            }
          }
          if (shot.outcome !== "save") continue;
          const gl = loc(shot.side, g), pl = loc(shot.side, p), po = loc(shot.side, { x: ox, y: oy });
          const lat = Math.abs(pl.y - gl.y), reach = lat < 1.1 && p.h < 1.9;
          const crossed = po.x < gl.x - 0.05 && pl.x >= gl.x - 0.05;
          const atLine = pl.x >= OPP_GOAL - 0.3 && dist(g, p) < 1.3;
          if (dist(g, p) < 0.4 || crossed && reach || atLine) {
            this.save(g, shot);
            return;
          }
          continue;
        }
        if (!shot && g.gk?.k === "fetch" && p.h < 0.4 && dist(g, p) < 0.95 && Math.hypot(p.vx - g.vx, p.vy - g.vy) < 16) {
          const current = loc(s, p);
          if (inTrapezoid(GOAL2 - current.x, current.y - MID2)) {
            this.goalieGather(g);
            return;
          }
          g.gk = void 0;
          g.gkCool = this.tau + 1.5;
          continue;
        }
        if (g.gk && g.gk.k !== "fetch") continue;
        if (!shot && p.h < 1.1 && segDist(g, { x: ox, y: oy }, p) < 0.5 && !(p.noTouch === g && this.tau < p.noTouchUntil)) {
          const spd = Math.hypot(p.vx, p.vy);
          if (spd < 9 || this.rand() < 0.8) {
            this.goalieStop(g, spd);
            return;
          }
        }
      }
      for (const s of [0, 1]) {
        const gx = s === 0 ? GOAL2 : OPP_GOAL, before = s === 0 ? ox > gx : ox < gx, after = s === 0 ? p.x <= gx : p.x >= gx;
        if (!before || !after) continue;
        const u = (gx - ox) / (p.x - ox || 1e-9), y = oy + (p.y - oy) * u, h = oh + (p.h - oh) * u;
        const ay = Math.abs(y - MID2);
        if (ay < POST - 0.04 && h < BAR - 0.04) {
          this.goal(1 - s, { x: gx, y, h });
          return;
        }
        if (ay >= POST - 0.04 && ay < POST + 0.07 && h < BAR || ay < POST + 0.04 && h >= BAR - 0.04 && h < BAR + 0.06) {
          p.x = gx + (s === 0 ? 0.05 : -0.05);
          p.y = y;
          p.vx = -p.vx * 0.55;
          p.vy = p.vy * 0.8 + (this.rand() - 0.5) * 4;
          p.leg++;
          p.defl = true;
          if (p.icing !== null && p.icing !== s) p.icing = null;
          if (shot) this.missed(shot, true);
          this.play("wide", shot?.side ?? null, "\u0428\u0442\u0430\u043D\u0433\u0430!");
          return;
        }
        if (shot && shot.side !== s) this.missed(shot, false);
      }
      for (const cg of CAGES) if (inBox(p, cg, 0.04) && !inBox({ x: ox, y: oy }, cg, 0.04)) {
        const fromX = ox < cg.x0 - 0.04 || ox > cg.x1 + 0.04;
        const mouth = cg.x0 < L / 2 ? ox > cg.x1 : ox < cg.x0;
        if (fromX && mouth && Math.abs(p.y - MID2) < POST - 0.04 && p.h < BAR - 0.04) continue;
        if (fromX) p.vx = -p.vx * 0.4;
        else p.vy = -p.vy * 0.4;
        p.x = ox;
        p.y = oy;
        p.leg++;
        p.defl = true;
        if (p.icing !== null && (cg.x0 < L / 2 ? 0 : 1) !== p.icing) p.icing = null;
      }
      const c = inside(p, 0.08);
      if (c.x !== p.x || c.y !== p.y) {
        const wx = c.x - L / 2, wz = c.y - MID2;
        if (p.h > glassTop(wx, wz)) {
          if (shot) this.missed(shot, false);
          p.x = c.x;
          p.y = c.y;
          this.outOfPlay(inBenchFront(wx, wz));
          return;
        }
        const nx = p.x - c.x, ny = p.y - c.y, nl = Math.hypot(nx, ny) || 1, vn = (p.vx * nx + p.vy * ny) / nl;
        const e = p.h > BOARDS_H ? 1.5 : 1.62;
        if (vn > 0) {
          p.vx -= e * vn * nx / nl;
          p.vy -= e * vn * ny / nl;
          p.vx *= 0.9;
          p.vy *= 0.9;
          if (p.h > BOARDS_H) p.vh = Math.min(p.vh, 0) * 0.5;
        }
        p.x = c.x;
        p.y = c.y;
        p.defl = true;
        if (shot) this.missed(shot, false);
      }
      if (shot && this.tau - shot.t0 > Math.max(2.5, dist(shot.from, { x: shot.side ? GOAL2 : OPP_GOAL, y: MID2 }) / 14 + 0.8)) this.missed(shot, false);
      if (p.icing !== null && this.rules.icing && !p.shot) this.icingWatch(ox, oy);
    }
    /** The puck leaves a player's stick (or body: `defl`, not played on purpose). */
    released(a, defl = false) {
      this.puck.rel = { by: a, x: a.x, y: a.y };
      this.puck.defl = defl;
    }
    /**
     * Out of play (rules): the whistle; a faceoff at the dot nearest to where the puck was last played — but in
     * the neutral zone when the attacking team sent it out from its attacking zone. A player who sends it straight out
     * over the glass from his own zone (not touching anyone or the boards and glass on the way; not into a players'
     * bench, where there is no glass) gets a minor for delay of game, and the faceoff is in his end.
     */
    outOfPlay(bench) {
      const p = this.puck, r = p.rel;
      const by = r?.by ?? p.last;
      const s = by?.side ?? null;
      const from = r ? { x: r.x, y: r.y } : { x: p.x, y: p.y };
      const delay = !!r && !p.defl && !bench && loc(r.by.side, from).x < BLUE && r.by.on === "ice" && this.rules.penalties;
      this.play("out", s, bench ? "\u0428\u0430\u0439\u0431\u0430 \u0443\u043B\u0435\u0442\u0435\u043B\u0430 \u0432 \u0437\u043E\u043D\u0443 \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0438 \u2014 \u043E\u0441\u0442\u0430\u043D\u043E\u0432\u043A\u0430 \u0438\u0433\u0440\u044B" : "\u0428\u0430\u0439\u0431\u0430 \u0443\u043B\u0435\u0442\u0435\u043B\u0430 \u0437\u0430 \u0441\u0442\u0435\u043A\u043B\u043E \u2014 \u043E\u0441\u0442\u0430\u043D\u043E\u0432\u043A\u0430 \u0438\u0433\u0440\u044B", by ?? void 0);
      p.vx = 0;
      p.vy = 0;
      p.vh = 0;
      p.h = 0;
      if (delay && r) {
        if (!this.pending.some((q) => q.player === r.by)) this.pending.push({ side: r.by.side, player: r.by, reason: PEN_REASON.delay, min: 2 });
        this.startStop("penalty", zoneDot(r.by.side, from.y), 1.6);
        return;
      }
      let dot;
      if (s !== null && loc(s, from).x > OPP_BLUE) dot = neutralDot(s, from.y);
      else {
        const all = [FACEOFF_SPOTS.center, ...FACEOFF_SPOTS.end, ...FACEOFF_SPOTS.neutral];
        dot = all.reduce((b, q) => dist(q, from) < dist(b, from) ? q : b, all[0]);
        dot = { x: dot.x, y: dot.y };
      }
      this.startStop("out", dot, 1.4);
    }
    missed(shot, post) {
      if (this.puck.shot !== shot) return;
      this.puck.shot = null;
      this.out.push({ type: "shot", systems: shot.systems, side: shot.side, shooter: shot.by.id, goalie: shot.goalie?.id ?? null, outcome: "miss", post: post || shot.post, assists: [], strength: shot.strength, shotType: shot.kind, ...this.pct(shot), xg: shot.xg, zone: shot.zone, ice: shot.ice });
      if (!post) this.play("wide", shot.side, `\u041C\u0438\u043C\u043E: ${shot.by.name}`, shot.by);
    }
    systems() {
      return [0, 1].map((s) => ({ forecheck: this.forecheck[s] === 1 ? "aggressive" : this.forecheck[s] === -1 ? "trap" : "balanced", style: this.attackStyle[s] }));
    }
    pct(shot) {
      return { x: Math.round(shot.from.x / 0.6 * 10) / 10, y: Math.round(shot.from.y / 0.3 * 10) / 10 };
    }
    block(a, shot) {
      const p = this.puck;
      p.shot = null;
      const ang = this.rand() * Math.PI * 2;
      p.vx = Math.cos(ang) * 4 + p.vx * 0.1;
      p.vy = Math.sin(ang) * 4 + p.vy * 0.1;
      p.vh = 0;
      p.h = Math.min(p.h, 0.2);
      p.leg++;
      p.noTouch = a;
      p.noTouchUntil = this.tau + 0.25;
      p.last = a;
      p.icing = null;
      this.out.push({ type: "shot", systems: shot.systems, side: shot.side, shooter: shot.by.id, goalie: shot.goalie?.id ?? null, outcome: "block", blocker: a.id, assists: [], strength: shot.strength, shotType: shot.kind, ...this.pct(shot), xg: shot.xg, zone: shot.zone, ice: shot.ice });
      this.play("block", a.side, `\u0411\u043B\u043E\u043A-\u0448\u043E\u0442: ${a.name}`, a);
      if (a.on === "ice" && this.rand() < 0.38 + a.def / 450) {
        const b = this.blade(a);
        p.x = b.x;
        p.y = b.y;
        p.vx = a.vx;
        p.vy = a.vy;
        this.take(a, false);
        return;
      }
      const back = Math.atan2(shot.by.y - p.y, shot.by.x - p.x) + (this.rand() - 0.5) * 2.2, v = 3 + this.rand() * 4;
      p.vx = Math.cos(back) * v;
      p.vy = Math.sin(back) * v;
      this.released(a, true);
      if (this.rand() < 0.07) {
        const sp = 7 + this.rand() * 6;
        p.vx = Math.cos(back + Math.PI) * sp * 0.3 + p.vx;
        p.vy = Math.sin(back + Math.PI) * sp * 0.3 + p.vy;
        p.h = 0.6;
        p.vh = 6 + this.rand() * 5;
      }
      shot.by.cool = Math.max(shot.by.cool, this.tau + 0.45);
      p.noTouch = shot.by;
      p.noTouchUntil = this.tau + 0.45;
    }
    tip(a, shot) {
      const p = this.puck;
      p.shot = null;
      p.carrier = a;
      this.touches.push({ id: shot.by.id, side: shot.side });
      this.shoot(a, 0.5, 0, null, "tip");
      p.carrier = null;
    }
    save(g, shot) {
      const p = this.puck;
      p.shot = null;
      this.shots[shot.side]++;
      this.out.push({ type: "shot", systems: shot.systems, side: shot.side, shooter: shot.by.id, goalie: g.id, outcome: "save", assists: [], strength: shot.strength, shotType: shot.kind, ...this.pct(shot), xg: shot.xg, zone: shot.zone, ice: shot.ice });
      this.lastSave = this.tau;
      const lat = -Math.sin(g.fa) * (p.x - g.x) + Math.cos(g.fa) * (p.y - g.y);
      const blocker = p.h > 0.45 && lat * g.hand < -0.12;
      const catchP = (p.h > 0.45 ? 0.55 : 0.32) * (0.75 + g.rebound / 280) * (shot.kind === "slap" ? 0.75 : 1) * (blocker ? 0.3 : 1);
      {
        const fwd = Math.cos(g.fa) * (p.x - g.x) + Math.sin(g.fa) * (p.y - g.y), l = clamp2(lat, -1, 1), f = clamp2(fwd, 0.05, 0.6);
        p.x = g.x + Math.cos(g.fa) * f - Math.sin(g.fa) * l;
        p.y = g.y + Math.sin(g.fa) * f + Math.cos(g.fa) * l;
        p.h = clamp2(p.h, 0, 1.6);
      }
      if (this.rand() < catchP) {
        const kind = p.h > 0.3 && p.h < 1 && Math.abs(lat) < 0.32 && this.look(p.x + p.y) < 0.6 ? "clutch" : p.h > 0.32 ? "glove" : "cover";
        p.vx = 0;
        p.vy = 0;
        p.vh = 0;
        const from = { x: p.x, y: p.y, h: p.h };
        this.play("freeze", g.side, kind === "glove" ? `\u0421\u0435\u0439\u0432: ${g.name} \u043B\u043E\u0432\u0438\u0442 \u0448\u0430\u0439\u0431\u0443 \u0432 \u043B\u043E\u0432\u0443\u0448\u043A\u0443` : kind === "clutch" ? `\u0421\u0435\u0439\u0432: ${g.name} \u043F\u0440\u0438\u0436\u0438\u043C\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u043A \u0441\u0435\u0431\u0435` : `\u0421\u0435\u0439\u0432: ${g.name} \u043B\u043E\u0432\u0438\u0442 \u0438 \u043D\u0430\u043A\u0440\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443`, g);
        this.scrum(g);
        this.startStop("freeze", zoneDot(g.side, p.y), 1.3);
        this.held = { g, kind, t0: this.tau, from };
        this.holdPuck();
        return;
      }
      const out = loc(g.side, { x: 1, y: 0 }).x > 0 ? 0 : Math.PI;
      const ang = (g.side === 0 ? 0 : Math.PI) + (this.rand() - 0.5) * 2.4;
      void out;
      const spd = 3.5 + this.rand() * 6 * (1.2 - g.rebound / 200);
      p.vx = Math.cos(ang) * spd;
      p.vy = Math.sin(ang) * spd;
      p.h = Math.min(p.h, 0.9);
      p.vh = 0.5;
      p.leg++;
      p.noTouch = g;
      p.noTouchUntil = this.tau + 0.4;
      p.last = g;
      p.icing = null;
      this.released(g, true);
      if (shot.kind !== "tip" && p.vh >= 0 && this.rand() < 0.11) {
        const up = Math.atan2(p.y - MID2, (g.side === 0 ? -1 : 1) * 3) + (this.rand() - 0.5) * 1.4, v = 6 + this.rand() * 6;
        p.vx = Math.cos(up) * v;
        p.vy = Math.sin(up) * v;
        p.h = 1.2;
        p.vh = 7 + this.rand() * 4;
        this.play("save", g.side, `\u0421\u0435\u0439\u0432: ${g.name} \u2014 \u0448\u0430\u0439\u0431\u0430 \u0443\u0445\u043E\u0434\u0438\u0442 \u0432\u0432\u0435\u0440\u0445`, g);
        return;
      }
      this.play("save", g.side, `\u0421\u0435\u0439\u0432: ${g.name}`, g);
    }
    goalieStop(g, spd) {
      const p = this.puck, attackers = this.skaters(1 - g.side).some((a) => dist(a, g) < 3.2);
      if (spd < 9 && attackers) {
        const fwd = Math.cos(g.fa) * (p.x - g.x) + Math.sin(g.fa) * (p.y - g.y);
        const kind = fwd > 0.55 || fwd > 0.3 && this.look(p.x * 3 + p.y) < 0.35 ? "lie" : "cover";
        p.vx = 0;
        p.vy = 0;
        p.h = 0;
        this.play("freeze", g.side, kind === "lie" ? `${g.name} \u043B\u043E\u0436\u0438\u0442\u0441\u044F \u043D\u0430 \u0448\u0430\u0439\u0431\u0443` : `${g.name} \u043D\u0430\u043A\u0440\u044B\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443`, g);
        this.scrum(g);
        this.startStop("freeze", zoneDot(g.side, p.y), 1.2);
        this.held = { g, kind, t0: this.tau, ...dist(p, g) < 1.4 ? { from: { x: p.x, y: p.y, h: 0 } } : {} };
        this.holdPuck();
        return;
      }
      p.x = g.x + Math.cos(g.fa) * 0.45;
      p.y = g.y + Math.sin(g.fa) * 0.45;
      const mate = this.skaters(g.side, false).filter((a) => a.kindD).sort((a, b) => dist(a, g) - dist(b, g))[0];
      const t = mate ? { x: mate.x, y: mate.y } : loc(g.side, { x: GOAL2 + 4, y: loc(g.side, g).y < MID2 ? 4 : 26 });
      const dx = t.x - p.x, dy = t.y - p.y, d = Math.hypot(dx, dy) || 1, sp = clamp2(d * 0.9, 5, 14);
      p.vx = dx / d * sp;
      p.vy = dy / d * sp;
      p.h = 0;
      p.vh = 0;
      p.leg++;
      p.passTo = mate ?? null;
      p.passBy = g;
      p.noTouch = g;
      p.noTouchUntil = this.tau + 0.4;
      p.last = g;
      p.icing = null;
      this.released(g);
    }
    goal(side, at) {
      const p = this.puck, shot = p.shot;
      const last = shot?.by ?? (p.last && p.last.side === side ? p.last : [...this.touches].reverse().map((t) => this.agents.get(t.id)).find((a) => a && a.side === side) ?? p.last);
      if (!last) return;
      const kind = shot?.kind ?? "rebound";
      const from = shot?.from ?? { x: last.x, y: last.y };
      const lp = loc(side, from), zone = shotZone(lp);
      const strength = shot?.strength ?? this.strength(side);
      const assists = shot?.assists ?? this.assistsFor(last);
      const g = this.goalieOf(1 - side);
      const xg = shot?.xg ?? clamp2((1 - goalieSavePct(77)) * ZONE_MULT2[zone], 6e-3, 0.42);
      p.shot = null;
      if (this.opts.kind === "so") {
        this.goalsFor.push({ id: last.id, side, tau: this.tau, clock: this.clock });
        const rel2 = [...this.releases].reverse().find((r) => r.id === last.id);
        this.clips.push({ e: { tau: this.tau, scorer: last.id, side, kind, release: rel2?.t ?? this.tau - 0.4, strength: "EV" }, clip: null });
        p.x = at.x;
        p.y = at.y;
        p.h = Math.min(at.h, 1);
        p.inNet = 1 - side;
        p.carrier = null;
        this.startStop("goal", { x: 30, y: 15 }, this.human(side) ? 3.4 : 2.8);
        p.dead = false;
        return;
      }
      this.shots[side]++;
      this.score[side]++;
      this.goalsFor.push({ id: last.id, side, tau: this.tau, clock: this.clock });
      const pctFrom = { x: Math.round(from.x / 0.6 * 10) / 10, y: Math.round(from.y / 0.3 * 10) / 10 };
      this.out.push({ type: "shot", systems: shot?.systems ?? this.systems(), side, shooter: last.id, goalie: shot?.goalie?.id ?? g?.id ?? null, outcome: "goal", assists, strength, shotType: kind, ...pctFrom, xg, zone, ice: shot?.ice ?? this.ice() });
      this.play("goal", side, `\u0413\u041E\u041B! ${last.name}`, last);
      const rel = [...this.releases].reverse().find((r) => r.id === last.id);
      this.clips.push({ e: { tau: this.tau, scorer: last.id, side, kind, release: rel?.t ?? this.tau - 0.4, strength }, clip: null });
      if (strength === "PP") {
        const boxed = [...this.agents.values()].filter((a) => a.side !== side && a.on === "box" && a.boxMin !== 5 && !a.coin && !a.ejected).sort((a, b) => a.boxUntil - b.boxUntil)[0];
        if (boxed) boxed.boxUntil = boxed.boxMin === 4 && boxed.boxUntil - this.clock > 120 ? this.clock + 120 : this.clock;
      }
      if (this.pending.length && this.pending[0].side !== side) {
        for (const pen of this.pending) this.out.push({ type: "waived", side: pen.side, text: `\u0413\u043E\u043B \u043F\u0440\u0438 \u043E\u0442\u043B\u043E\u0436\u0435\u043D\u043D\u043E\u043C \u0448\u0442\u0440\u0430\u0444\u0435: \u0443\u0434\u0430\u043B\u0435\u043D\u0438\u0435 ${pen.player.name} \u043E\u0442\u043C\u0435\u043D\u0435\u043D\u043E` });
        this.pending = [];
      }
      p.x = at.x;
      p.y = at.y;
      p.h = Math.min(at.h, 1);
      p.inNet = 1 - side;
      p.carrier = null;
      this.startStop("goal", { x: 30, y: 15 }, this.human(side) ? 3.8 : 3.2);
      p.dead = false;
    }
    netPuck() {
      const p = this.puck, s = p.inNet;
      const back = s === 0 ? GOAL2 - NET_DEPTH + 0.12 : OPP_GOAL + NET_DEPTH - 0.12;
      p.vx *= 0.9;
      p.vy *= 0.85;
      p.x += p.vx * STEP;
      p.y += p.vy * STEP;
      if (s === 0 ? p.x < back : p.x > back) {
        p.x = back;
        p.vx = 0;
      }
      p.y = clamp2(p.y, MID2 - POST + 0.08, MID2 + POST - 0.08);
      p.h = Math.max(0, p.h - STEP * 1.8);
    }
    /** Pick-ups and interceptions of a free puck (passes included). */
    contact() {
      const p = this.puck;
      if (p.carrier || p.dead || p.shot) return;
      if (p.h > 0.5) {
        if (p.h > 1.9) return;
        for (const a2 of this.onIce()) {
          if (a2.goalie || a2.stun > 0 || a2.leaving || a2.gloved === p.leg || p.noTouch === a2 && this.tau < p.noTouchUntil || dist(a2, p) > 0.8) continue;
          a2.gloved = p.leg;
          if (this.rand() > 0.55 * this.diffOf(a2)) continue;
          p.h = 0;
          p.vh = 0;
          p.vx = a2.vx;
          p.vy = a2.vy;
          p.saucer = false;
          p.passTo = null;
          p.leg++;
          p.x = a2.x + Math.cos(a2.fa) * 0.45;
          p.y = a2.y + Math.sin(a2.fa) * 0.45;
          p.last = a2;
          p.icing = null;
          this.released(a2, true);
          this.play("loose", a2.side, `${a2.name} \u0441\u0431\u0438\u0432\u0430\u0435\u0442 \u0448\u0430\u0439\u0431\u0443 \u0440\u0443\u043A\u043E\u0439`, a2);
          return;
        }
        return;
      }
      const sp = Math.hypot(p.vx, p.vy);
      let best = null;
      for (const a2 of this.onIce()) {
        if (a2.goalie || a2.stun > 0 || a2.leaving || p.noTouch === a2 && this.tau < p.noTouchUntil || a2.rolled === p.leg || a2.hopTo !== void 0 && this.tau < a2.hopTo) continue;
        const kickIt = a2 === p.passTo && (a2.kickRecv ?? 0) > this.tau;
        const humanRecv = a2 === p.passTo && this.humanPassLeg === p.leg;
        const reach = a2 === p.passTo ? kickIt ? humanRecv ? 1.55 : 1.25 : humanRecv ? 1.35 : 1 : a2.act?.k === "sweep" ? 1.45 : p.passTo && a2.side !== p.passTo.side ? 0.62 : 0.8;
        const d = Math.min(dist(this.blade(a2), p), dist(a2, p) + 0.15);
        if (d < reach && (!best || d < best.d)) best = { a: a2, d };
      }
      if (!best) {
        this.reachFor(sp);
        return;
      }
      const a = best.a;
      const rel = Math.hypot(p.vx - a.vx, p.vy - a.vy);
      const intercept = p.passTo && a.side !== p.passTo.side;
      let pr = rel < 7 ? 1 : clamp2(1.2 - rel / 24 + a.hands / 350, 0.15, 1);
      if (a === p.passTo && this.humanPassLeg === p.leg && !intercept) pr = Math.max(pr, 0.88);
      if (intercept) pr *= 0.55 * this.diffOf(a);
      if (p.saucer && p.h > 0.15) pr *= a === p.passTo ? this.humanPassLeg === p.leg ? 0.92 : 0.9 : 0.1;
      if (a === p.passTo && (a.kickRecv ?? 0) > this.tau) {
        pr = 1;
        a.kickRecv = 0;
        a.act = { k: "kick", t0: this.tau };
      }
      a.rolled = p.leg;
      if (this.rand() < pr) {
        this.take(a, !!intercept);
        return;
      }
      const ang = Math.atan2(p.vy, p.vx) + (this.rand() - 0.5) * 1.2, ns = sp * 0.45;
      p.vx = Math.cos(ang) * ns;
      p.vy = Math.sin(ang) * ns;
      p.leg++;
      p.passTo = null;
      p.noTouch = a;
      p.noTouchUntil = this.tau + 0.2;
    }
    /**
     * A free puck just out of reach (a stretch beyond the blade, in front of him): the nearest skater going for it
     * lunges and pulls it in with the stick at full stretch — a short move the 3D figure acts out.
     */
    reachFor(sp) {
      const p = this.puck;
      const maxSp = p.passTo && this.humanPassLeg === p.leg ? 18 : 11;
      if (sp > maxSp || p.h > 0.3) return;
      let best = null;
      for (const a2 of this.onIce()) {
        if (a2.goalie || a2.stun > 0 || a2.leaving || a2.act || a2.cool > this.tau || p.noTouch === a2 && this.tau < p.noTouchUntil) continue;
        if (p.passTo && p.passTo !== a2 && p.passTo.side === a2.side && p.passBy?.side === a2.side) continue;
        const d = dist(a2, p);
        if (d < 0.9 || d > REACH + 1.15) continue;
        if (Math.cos(angDiff(a2.fa, Math.atan2(p.y - a2.y, p.x - a2.x))) < 0.25) continue;
        const closing = ((a2.x - p.x) * (p.vx - a2.vx) + (a2.y - p.y) * (p.vy - a2.vy)) / d;
        if (closing > 3) continue;
        if (!a2.manual && this.rand() > 0.12) continue;
        if (!best || d < best.d) best = { a: a2, d };
      }
      if (!best) return;
      const a = best.a;
      a.act = { k: "reach", t0: this.tau, done: false };
      a.cool = this.tau + REACH_DUR + 0.25;
    }
    resolveReach(a) {
      const p = this.puck;
      if (p.carrier || p.dead || p.shot || p.h > 0.35 || p.noTouch === a && this.tau < p.noTouchUntil) return;
      const d = dist(a, p);
      if (d > REACH + 1.35 || Math.cos(angDiff(a.fa, Math.atan2(p.y - a.y, p.x - a.x))) < 0.1) return;
      const intercept = !!p.passTo && a.side !== p.passTo.side;
      const rel = Math.hypot(p.vx - a.vx, p.vy - a.vy);
      const pr = clamp2(0.62 + a.hands / 400 - (d - 1) * 0.18 - rel / 30, 0.2, 0.92) * (intercept ? 0.7 * this.diffOf(a) : 1);
      a.rolled = p.leg;
      if (this.rand() < pr) {
        p.x = a.x + (p.x - a.x) * 0.55;
        p.y = a.y + (p.y - a.y) * 0.55;
        this.take(a, intercept);
        this.play("takeaway", a.side, `\u0414\u043E\u0442\u044F\u043D\u0443\u043B\u0441\u044F \u0434\u043E \u0448\u0430\u0439\u0431\u044B: ${a.name}`, a);
        return;
      }
      const dx = a.x - p.x, dy = a.y - p.y, dd = Math.hypot(dx, dy) || 1;
      p.vx = p.vx * 0.4 + dx / dd * 1.8;
      p.vy = p.vy * 0.4 + dy / dd * 1.8;
      p.leg++;
      p.passTo = null;
    }
    /** A takeaway: the puck goes from the carrier's blade onto the stealer's (who keeps skating with it). */
    steal(a, from) {
      const p = this.puck;
      this.loose(a.vx, a.vy);
      const b = this.blade(a);
      p.x = b.x;
      p.y = b.y;
      p.noTouch = from;
      p.noTouchUntil = this.tau + 0.5;
      this.take(a, false);
    }
    take(a, intercept) {
      const p = this.puck;
      const wasPass = p.passTo === a && p.passBy?.side === a.side;
      a.otHold = false;
      const prevSide = this.touches.length ? this.touches[this.touches.length - 1].side : null;
      if (prevSide !== null && prevSide !== a.side) this.touches = [];
      this.touches.push({ id: a.id, side: a.side });
      if (p.icing !== null && p.icing !== a.side && this.rules.icing && this.mode === "play") {
        if (p.icingCrossed && !a.goalie) {
          this.touches.pop();
          this.callIcing();
          return;
        }
        const s = p.icing, team = this.teams[s].short ?? this.teams[s].name;
        if (loc(s, p).x > OPP_BLUE) this.out.push({ type: "waived", side: s, text: `\u041F\u0440\u043E\u0431\u0440\u043E\u0441 \u043D\u0435 \u0437\u0430\u0444\u0438\u043A\u0441\u0438\u0440\u043E\u0432\u0430\u043D (${team}): ${a.name} \u0441\u044B\u0433\u0440\u0430\u043B \u0448\u0430\u0439\u0431\u0443` });
      }
      p.carrier = a;
      p.passTo = null;
      p.passBy = null;
      p.shot = null;
      p.h = 0;
      p.vh = 0;
      p.saucer = false;
      p.last = a;
      p.icing = null;
      a.lastPuck = this.tau;
      a.decideAt = this.tau + 0.15 + this.rand() * 0.2;
      a.carryT = null;
      if (intercept) this.play("interception", a.side, `\u041F\u0435\u0440\u0435\u0445\u0432\u0430\u0442: ${a.name}`, a);
      const zt = this.seatFor(a.side);
      if (zt) zt.ctl = a.id;
      if (wasPass && a.oneTimer && a.manual) {
        const t0 = a.otAt ?? this.tau, by = a.otBy ?? "button";
        a.oneTimer = false;
        if (a.otFire !== void 0) {
          const fired = a.otFire, early = this.tau - fired;
          a.otFire = void 0;
          if (early < ONE_TIMER_WINDOW) {
            const wind = Math.max(0, fired - t0);
            const far = Math.hypot(a.x - (a.side ? GOAL2 : OPP_GOAL), a.y - MID2) > 9;
            this.shoot(a, (by === "stick" ? stickPower : buttonPower)(wind), Math.max(wind, 0.4), zt?.aimVec ?? null, far || wind > 0.32 ? "slap" : "snap");
            return;
          }
          this.play("loose", a.side, `${a.name}: \u0437\u0430\u043C\u0430\u0445 \u0440\u0430\u043D\u044C\u0448\u0435 \u0432\u0440\u0435\u043C\u0435\u043D\u0438 \u2014 \u043F\u0440\u0438\u043D\u044F\u043B \u0448\u0430\u0439\u0431\u0443`, a);
        } else {
          a.act = { k: "windup", t0, what: "shot" };
          a.otHold = true;
          if (by === "stick" && zt) {
            zt.ss.back = t0;
            zt.ss.loadEnd = -1;
          }
        }
      }
      if (wasPass && !a.manual && this.rand() < 0.35 && shotZone(loc(a.side, a)) !== "perimeter" && loc(a.side, a).x > OPP_BLUE + 4 && this.laneOpen(a, { x: OPP_GOAL, y: MID2 }, 0.7)) {
        this.shoot(a, 0.8, 0.4, null, loc(a.side, a).x < OPP_GOAL - 12 ? "slap" : "snap");
      }
    }
    /** Offside (the puck enters the zone with a teammate already over the line) and zone tracking. */
    zones() {
      const p = this.puck;
      for (let si = 0; si < 2; si++) {
        const s = si;
        const x = loc(s, p).x;
        if (!this.zoneIn[s] && x > OPP_BLUE + 0.15) {
          const by = p.carrier ?? p.last;
          if (this.rules.offside && by && by.side === s) {
            const sks = this.skaters(s);
            let who;
            for (let i = 0; i < sks.length; i++) {
              const m = sks[i];
              if (m !== p.carrier && loc(s, m).x > OPP_BLUE + 0.35 && !m.leaving) {
                who = m;
                break;
              }
            }
            if (who) {
              this.out.push({ type: "offside", side: s });
              this.play("offside", s, `\u041E\u0444\u0441\u0430\u0439\u0434: ${who.name}`, who);
              this.startStop("offside", neutralDot(s, p.y), 1.2);
              return;
            }
          }
          this.zoneIn[s] = true;
        } else if (this.zoneIn[s] && x < OPP_BLUE - 0.3) this.zoneIn[s] = false;
      }
    }
    snapshot() {
      const ids = [];
      const sk2 = [];
      const carrierId = this.puck.carrier?.id;
      let carrierIdx = -1;
      const st = this.mode === "faceoff" ? 1 : this.mode === "stop" || this.mode === "end" || this.mode === "timeout" ? 2 : 0;
      const dot = this.mode === "faceoff" && this.fo ? this.fo.dot : this.stopInfo.dot;
      const tau = this.tau, agents = this.agentList;
      for (let i = 0; i < agents.length; i++) {
        const a = agents[i];
        if (a.on !== "ice" && a.on !== "box") continue;
        if (a.id === carrierId) carrierIdx = ids.length;
        ids.push(a.id);
        const act = a.act;
        const mv = this.moveOf(a), stc = this.stanceOf(a);
        const stag = a.stagger > tau ? clamp2((a.stagger - tau) / 0.45, 0, 1) : 0;
        const hop = a.hopTo !== void 0 && tau < a.hopTo ? a.hopTo - tau : 0;
        sk2.push({
          id: a.id,
          side: a.side,
          goalie: a.goalie,
          box: a.on === "box" && !a.boxGo,
          x: a.x,
          y: a.y,
          fa: a.fa,
          ctrl: !!this.seatOf(a),
          // going down takes a moment (the body tips over), getting up the last 0.35 s
          fall: a.fall > 0 ? smooth01(Math.min(1, (tau - a.fallAt) / 0.28)) * smooth01(Math.min(1, a.fall / 0.35)) : 0,
          fk: a.fallK,
          fs: a.fallS,
          check: act?.k === "check" && !a.foulMv ? Math.sin(Math.PI * clamp2((tau - act.t0) / 0.42, 0, 1)) : 0,
          poke: act?.k === "poke" ? Math.sin(Math.PI * clamp2((tau - act.t0) / 0.38, 0, 1)) : 0,
          deke: act?.k === "deke" && (act.kind === "side" || act.kind === "toe") ? act.s * Math.sin(Math.PI * clamp2((tau - act.t0) / DEKE_DUR[act.kind], 0, 1)) * 0.55 : 0,
          mv: mv.mv,
          mt: mv.mt,
          stag,
          jx: stag ? a.jx ?? 0 : 0,
          jy: stag ? a.jy ?? 0 : 0,
          jk: stag ? a.jk ?? 0 : 0,
          st: stc.st,
          stT: stc.stT,
          hl: a.manual && this.puck.carrier === a ? this.seatOf(a)?.handle?.lat ?? 0 : 0,
          hop,
          gate: (a.leaving ? a.outGate ?? (a.outGate = this.viaGate(a, this.mode !== "play")) : hop > 0 && a.inGate) ? 1 : 0,
          fw: this.fightOn?.win === a ? 1 : 0
        });
      }
      const frame = {
        tau,
        clock: this.clock,
        px: this.puck.x,
        py: this.puck.y,
        ph: this.puck.h,
        carrier: carrierIdx,
        ids,
        sk: sk2,
        stop: st,
        ox: dot.x,
        oy: dot.y - OFFICIAL_AT,
        dx: dot.x,
        dy: dot.y
      };
      if (this.prep && this.mode === "stop") {
        frame.pst = PST[this.prep.stage];
        frame.ox = RED;
        frame.oy = this.prep.stage === "skate" || this.prep.stage === "set" ? MID2 + PS_REF_OFF : MID2 - OFFICIAL_AT;
      }
      return frame;
    }
    /**
     * The stance a skater shows (the manager's buttons, and the AI doing the same things): blocking — the manager's
     * block button, or a defender in the lane of a shot being wound up close by; a one-timer — the manager's stick
     * loaded, or a pass on its way to a man set up in the slot; calling for the puck; the vision stance — backing up
     * facing the play; a hustle burst. Blended in over 0.18 s.
     */
    stanceOf(a) {
      let k = null;
      const p = this.puck, c = p.carrier;
      if (a.otHold && a.act?.k === "windup" && a.on === "ice") k = "oneTimer";
      else if (a.act?.k === "sweep" && a.on === "ice") k = "sweep";
      else if (a.boardPlay && c === a) k = "board";
      else if ((a.protect || !a.manual && (a.shieldUntil ?? 0) > this.tau) && c === a && !a.act) k = "protect";
      else if (!a.goalie && a.on === "ice" && a.stun <= 0 && !a.act) {
        const cl = c && c.side !== a.side ? loc(c.side, c) : null;
        if (this.seats().some((z) => z.blockBy === a) || cl && c.act?.k === "windup" && c.act.what === "shot" && dist(a, c) < 6 && segDist(a, c, loc(c.side, { x: OPP_GOAL, y: MID2 })) < 0.9) k = "block";
        else if (a.oneTimer && a.manual || p.passTo === a && !c && p.passBy?.side === a.side && loc(a.side, a).x > OPP_BLUE + 4 && dist(loc(a.side, a), { x: OPP_GOAL, y: MID2 }) < 15) k = "oneTimer";
        else if (this.tau < (this.seatOf(a)?.callForPass ?? 0)) k = "call";
        else if (a.back && c !== a && Math.hypot(a.vx, a.vy) > 0.6) k = "vision";
        else if (a.sprint && Math.hypot(a.vx, a.vy) > 5.5) k = "hustle";
      }
      if (k !== (a.stK ?? null)) {
        a.stK = k;
        a.stAt = this.tau;
      }
      return k ? { st: k, stT: smooth01((this.tau - (a.stAt ?? 0)) / 0.18) } : _PlayRink.NO_STANCE;
    }
    moveOf(a) {
      const act = a.act;
      if (this.held?.g === a) return { mv: this.held.kind, mt: smooth01((this.tau - this.held.t0) / holdIn(this.held.kind)) };
      if (a.goalie && a.gk) {
        const gk = a.gk;
        if (gk.k === "jump") return { mv: "gjump", mt: clamp2((this.tau - gk.t0) / GK_JUMP, 0, 1) };
        if (gk.k === "down") return { mv: "gdown", mt: clamp2((this.tau - gk.t0) / (gk.until - gk.t0), 0, 1) };
        if (gk.k === "have") return { mv: "gplay", mt: smooth01((this.tau - gk.t0) / 0.25) };
      }
      const fg = this.fightOn;
      if (fg && (fg.a === a || fg.b === a) && a.fall <= 0) return { mv: "fight", mt: clamp2((this.tau - fg.t0) / FIGHT_DUR, 0, 1) };
      if (this.celeb?.id === a.id && this.mode === "stop") {
        const u = (this.tau - this.celeb.t0) / CELEB_DUR;
        if (u >= 0 && u < 1) return { mv: this.celeb.kind, mt: u };
      }
      if ((a.diveUntil ?? 0) > this.tau) return { mv: "dive", mt: clamp2(1 - (a.diveUntil - this.tau) / 1.15, 0, 1) };
      if (a.foulMv) {
        const u = (this.tau - a.foulMv.t0) / FOUL_MOVE_DUR[a.foulMv.kind];
        if (u >= 0 && u < 1 && (a.on === "ice" || a.boxGo)) return { mv: a.foulMv.kind, mt: u };
        if (u >= 1) a.foulMv = void 0;
      }
      if (act?.k === "deke") return { mv: act.kind, mt: clamp2((this.tau - act.t0) / DEKE_DUR[act.kind], 0, 1) };
      if (act?.k === "check") return { mv: act.light ? "push" : act.kind, mt: clamp2((this.tau - act.t0) / 0.42, 0, 1) };
      if (act?.k === "poke" && act.lift) return { mv: "lift", mt: clamp2((this.tau - act.t0) / 0.38, 0, 1) };
      if (act?.k === "reach") return { mv: "reach", mt: clamp2((this.tau - act.t0) / REACH_DUR, 0, 1) };
      if (act?.k === "kick") return { mv: "kick", mt: clamp2((this.tau - act.t0) / 0.4, 0, 1) };
      return _PlayRink.NO_MOVE;
    }
    record() {
      this.keep(this.snapshot());
    }
    keep(f) {
      this.frames.push(f);
      if (this.frames.length > FRAMES_KEPT * 60 + 30 && this.frames[0].tau < this.tau - FRAMES_KEPT) {
        for (const c of this.clips) if (!c.clip && this.tau - c.e.tau > 9.1) c.clip = this.buildClip(c.e);
        this.frames.splice(0, 30);
      }
    }
  };
  /** The seats in play now (none: both benches are the AI's). */
  __publicField(_PlayRink, "NO_SEATS", []);
  /* ---------------- frames ---------------- */
  __publicField(_PlayRink, "NO_STANCE", { st: null, stT: 0 });
  /** The move a skater is acting out (a deke, a check, a stick lift) and how far into it he is, 0…1. */
  __publicField(_PlayRink, "NO_MOVE", { mv: null, mt: 0 });
  var PlayRink = _PlayRink;

  // godot/runtime/goal-replay-archive.ts
  function archivedGoalReplay(goal) {
    return {
      available: !!goal.clip,
      period: goal.period,
      scorer: goal.scorer,
      side: goal.side,
      clockRemaining: goal.clockRemaining,
      clip: goal.clip,
      shortStart: goal.shortStart,
      shortEnd: goal.shortEnd
    };
  }
  var GOAL_REPLAY_LIMIT = 20;
  function goalReplayList(goals) {
    const { omitted } = goalReplayWindow(goals.length);
    return { omitted, goals: goals.slice(omitted).map(({ period, scorer, side, clockRemaining }) => ({ period, scorer, side, clockRemaining })) };
  }
  function goalReplayWindow(total) {
    if (!Number.isInteger(total) || total < 0) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0447\u0438\u0441\u043B\u043E \u0433\u043E\u043B\u043E\u0432");
    const omitted = Math.max(0, total - GOAL_REPLAY_LIMIT);
    return { count: total - omitted, omitted };
  }
  function goalReplayIndex(index, total) {
    const window2 = goalReplayWindow(total);
    if (!Number.isInteger(index) || index < 0 || index >= window2.count) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0439 \u043D\u043E\u043C\u0435\u0440 \u0433\u043E\u043B\u0430");
    return window2.omitted + index;
  }
  function goalClipBounds(clip) {
    return {
      shortStart: !!clip && clip.duration * clip.goal < 7 - 1e-6,
      shortEnd: !!clip && clip.duration * (1 - clip.goal) < 3.4 - 1e-6
    };
  }
  function keepGoalClips(goals, period, goalClip) {
    const first = Math.max(0, goals.length - GOAL_REPLAY_LIMIT);
    for (let i = 0; i < goals.length; i++) {
      const entry = goals[i];
      if (i < first) {
        entry.clip = null;
        entry.reason = "limit";
        continue;
      }
      if (entry.period !== period) continue;
      entry.clip = goalClip(entry.tau);
      entry.reason = entry.clip ? null : "unavailable";
      Object.assign(entry, goalClipBounds(entry.clip));
    }
  }

  // godot/runtime/outro-spec.ts
  function outroSpecOf(res, ctx) {
    const winner = res.homeScore >= res.awayScore ? 0 : 1;
    const wId = winner ? ctx.away : ctx.home;
    let kind = "win", series;
    const s = ctx.series;
    if (s) {
      const wins = [s.wins[0], s.wins[1]];
      wins[wId === s.high ? 0 : 1]++;
      const homeHigh = ctx.home === s.high;
      series = homeHigh ? wins : [wins[1], wins[0]];
      if (Math.max(...wins) >= 4) kind = s.final ? "cup" : "series";
    }
    const star = res.stars?.find((id) => ctx.teamOf(id) === wId) ?? null;
    return { winner, kind, score: [res.homeScore, res.awayScore], end: res.so ? "so" : res.ot ? "ot" : void 0, star, series, cup: ctx.cup, season: ctx.season };
  }
  function careerOutroInfo(s, game) {
    const sr = game.kind === "playoff" && game.seriesId != null ? s.playoffs?.series.find((x) => x.id === game.seriesId) : void 0;
    return { series: sr ? { high: sr.high, low: sr.low, wins: [sr.wins[0], sr.wins[1]], final: sr.round === 3 } : null, cup: "\u041A\u0443\u0431\u043E\u043A \u0413\u0430\u0433\u0430\u0440\u0438\u043D\u0430", season: s.league.season };
  }

  // src/game/periodReport.ts
  function periodScoresForReport(completed, score, period, includeActive, activeDelta) {
    const rows = completed.map((p) => [p[0], p[1]]);
    if (!includeActive || rows.length >= Math.max(1, period)) return rows;
    const totals = rows.reduce((sum, p) => [sum[0] + p[0], sum[1] + p[1]], [0, 0]);
    const active = activeDelta ? [activeDelta[0], activeDelta[1]] : [score[0] - totals[0], score[1] - totals[1]];
    return [...rows, active];
  }

  // godot/runtime/interactive-shootout.ts
  var EXTRA_BUTTONS = ["nhl", "poke", "lift", "pin", "lb", "vision", "hustle", "push", "r3", "fight", "o", "sq"];
  var DEKE_KINDS = ["side", "toe", "between", "spin", "fake"];
  function extraPad(raw, rink) {
    const out = {};
    const bad = () => {
      throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0443\u043F\u0440\u0430\u0432\u043B\u0435\u043D\u0438\u0435");
    };
    for (const k of EXTRA_BUTTONS) {
      if (raw[k] === void 0) continue;
      if (typeof raw[k] !== "boolean") bad();
      if (raw[k]) out[k] = true;
    }
    if (raw.dekeKind !== void 0 && raw.dekeKind !== null) {
      if (!DEKE_KINDS.includes(raw.dekeKind)) bad();
      out.dekeKind = raw.dekeKind;
    }
    if (raw.dekeSide !== void 0 && raw.dekeSide !== null && raw.dekeSide !== 0) {
      if (raw.dekeSide !== 1 && raw.dekeSide !== -1) bad();
      out.dekeSide = raw.dekeSide;
    }
    for (const k of ["srx", "sry"]) {
      if (raw[k] === void 0 || raw[k] === null) continue;
      if (!Number.isFinite(raw[k]) || Math.abs(raw[k]) > 1.000001) bad();
      out[k] = Math.max(-1, Math.min(1, raw[k]));
    }
    if (raw.aimPct !== void 0 && raw.aimPct !== null) {
      const a = raw.aimPct;
      if (!a || typeof a !== "object" || !Number.isFinite(a.x) || !Number.isFinite(a.y) || a.x < 0 || a.x > 100 || a.y < 0 || a.y > 100) bad();
      out.aimAt = rink.fromPercent(a.x, a.y);
    }
    return out;
  }
  function benchCommand(rink, side, name) {
    if (!["change", "changeF", "changeD", "timeout", "pull", "forecheck", "breakout"].includes(name)) throw new Error("\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u0430\u044F \u043A\u043E\u043C\u0430\u043D\u0434\u0430 \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0438");
    if (name === "forecheck") return JSON.stringify({ result: rink.cycleForecheck(side) });
    if (name === "breakout") return JSON.stringify({ result: rink.cycleBreakout(side) });
    if (name === "pull") {
      const on = !rink.pulled[side];
      rink.setPulled(side, on);
      return JSON.stringify({ result: on ? "pull" : "return" });
    }
    if (name === "timeout") {
      if (rink.timeoutNow()) {
        rink.endTimeout();
        return JSON.stringify({ result: "skip" });
      }
      return JSON.stringify({ result: rink.callTimeout(side) });
    }
    rink.requestChange(side, name === "changeF" ? "F" : name === "changeD" ? "D" : "all");
    return JSON.stringify({ result: "queued" });
  }
  function recentPlays(rink) {
    const ps = rink.plays, n = ps.length;
    if (n === 0) return [];
    const start = n > 6 ? n - 6 : 0, out = new Array(n - start);
    for (let i = start; i < n; i++) {
      const p = ps[i];
      out[i - start] = { tau: p.tau, kind: p.kind, side: p.side, player: p.player ?? null, text: p.text };
    }
    return out;
  }
  function benchState(rink, side) {
    return { line: rink.lineOn(side), energy: rink.shiftEnergy(side), pulled: rink.pulled[side], forecheck: rink.forecheck[side], breakout: rink.breakout[side], timeout: rink.timeoutNow(), timeouts: rink.timeoutLeft };
  }
  function rinkGoalReplay(rink, period, goal) {
    if (!goal) return null;
    const clip = rink.goalClip(goal.tau);
    return {
      available: !!clip,
      period,
      scorer: goal.id,
      side: goal.side,
      clockRemaining: Math.max(0, rink.len - goal.clock),
      clip,
      ...goalClipBounds(clip)
    };
  }
  function currentGoalReplay(rink, period) {
    return rinkGoalReplay(rink, period, rink.goalsFor[rink.goalsFor.length - 1]);
  }
  function introRosterOf(players, lineups, captains) {
    const out = [], seen = /* @__PURE__ */ new Set();
    [0, 1].forEach((s) => {
      const L2 = lineups[s];
      const add = (id, goalie) => {
        if (id && !seen.has(id)) {
          seen.add(id);
          out.push({ id, side: s, goalie, rating: players[id]?.overall ?? null });
        }
      };
      [...L2.F.flat(), ...L2.D.flat(), L2.u20F, L2.u20D, ...L2.pp1, ...L2.pp2, ...L2.pk1, ...L2.pk2].forEach((id) => add(id, false));
      add(L2.starterG, true);
      add(L2.backupG, true);
    });
    const cap = (id, s) => !id ? null : seen.has(id) ? id : seen.has(`${s}~${id}`) ? `${s}~${id}` : null;
    return JSON.stringify({ roster: out, captains: [cap(captains[0], 0), cap(captains[1], 1)] });
  }
  function playedCarryReport(box, sec) {
    return box.map((team) => team.map(([id, end, coin]) => ({ id, left: Math.max(0, end - sec), fullStrength: !!coin, ejected: end > EJECT_END / 10 })));
  }
  function validPlayRequest(request) {
    return !!request && ["rookie", "pro", "star"].includes(request.difficulty) && [1, 3, 5, 8, 12, 20].includes(request.periodMinutes) && ["period", "real", 2, 4].includes(request.penaltyClock) && typeof request.autoSwitch === "boolean";
  }
  function kitsOf(home, away) {
    return [resolveUniform(home, 0), resolveUniform(away, 1)];
  }
  function playedMatchSession(setup) {
    const { sim, home, away, players, lineups, side, request, seed } = setup, spectator = setup.spectator === true;
    sim.userSide = spectator ? null : side;
    let rink, kind = "reg", phase = "playing", block = 0;
    let carry, timeouts = [true, true];
    let customizedTactics = false, plannedBreakout = 0;
    const replays = [];
    const metadata = JSON.stringify(setup.metadata);
    function start() {
      if (phase === "done") throw new Error("\u041C\u0430\u0442\u0447 \u0443\u0436\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D");
      kind = sim.status === "so" ? "so" : sim.status === "ot" ? sim.playoff ? "ot5" : "ot3" : "reg";
      const options = {
        home,
        away,
        players,
        lineups,
        userSide: spectator ? null : side,
        periodMinutes: request.periodMinutes,
        penaltyClock: request.penaltyClock,
        autoSwitch: request.autoSwitch,
        difficulty: request.difficulty,
        seed: seed + block++ >>> 0,
        goalies: [sim.goalies[0] ?? lineups[0].starterG, sim.goalies[1] ?? lineups[1].starterG],
        score: [sim.score[0], sim.score[1]],
        timeouts
      };
      if (kind === "so") {
        rink = new PlayRink({ ...options, kind: "so", period: sim.period + 1, so: { order: sim.soOrders() }, timeouts: [false, false] });
      } else {
        sim.beginPlayed(kind);
        const start2 = sim.sec;
        const box = carry ? carry.map((team) => team.map(([id, end, coin]) => coin ? [id, end - start2, true] : [id, end - start2])) : void 0;
        rink = new PlayRink({ ...options, kind, period: sim.period, flip: endsSwitched(sim.period), box });
        if (customizedTactics) {
          const tactics = sim.tactics[side];
          rink.forecheck[side] = tactics.forecheck === "aggressive" ? 1 : tactics.forecheck === "trap" ? -1 : 0;
          rink.attackStyle[side] = tactics.style;
          rink.breakout[side] = plannedBreakout;
        }
      }
      phase = "playing";
    }
    function book(events) {
      for (const o of events) {
        if (o.type === "shot") {
          const event = sim.recordPlayed(rink.clock, o);
          if (o.outcome === "goal" && event) {
            const goal = rink.goalsFor[rink.goalsFor.length - 1];
            replays.push({
              period: sim.period,
              tau: goal?.tau ?? rink.tau,
              scorer: goal?.id ?? o.shooter,
              side: goal?.side ?? o.side,
              clockRemaining: Math.max(0, rink.len - (goal?.clock ?? rink.clock)),
              clip: null,
              shortStart: false,
              shortEnd: false,
              reason: "unavailable"
            });
          }
        } else if (o.type === "penalty" || o.type === "hit" || o.type === "penaltyShot") sim.recordPlayed(rink.clock, o);
        else if (o.type === "waived") sim.recordPlayed(rink.clock, { type: "info", side: o.side, text: o.text });
        else if (o.type === "timeout") sim.recordPlayed(rink.clock, { type: "info", side: o.side, text: `\u0422\u0430\u0439\u043C-\u0430\u0443\u0442: ${(o.side ? away : home).name}` });
      }
    }
    function state(events) {
      return JSON.stringify({
        phase,
        kind,
        period: kind === "so" && phase !== "done" ? sim.period + 1 : sim.period,
        flip: kind !== "so" && endsSwitched(sim.period),
        tau: rink.tau,
        clock: rink.clock,
        length: rink.len,
        ended: phase === "done",
        score: phase === "done" ? sim.score : rink.score,
        shots: sim.shots,
        hits: [sim.stats[0].hits, sim.stats[1].hits],
        periodScores: sim.periodScores,
        men: rink.men(),
        boxed: rink.boxed(),
        frame: rink.frameAt(rink.tau),
        hud: rink.hud(),
        aim: rink.aimMarker(),
        bench: kind === "so" ? null : benchState(rink, side),
        shootout: rink.shootout,
        attempts: rink.soAttempts,
        plays: recentPlays(rink),
        events
      });
    }
    start();
    const introRoster = introRosterOf(players, lineups, setup.captains ?? [home.captainId, away.captainId]);
    return {
      metadata: () => metadata,
      introRoster: () => introRoster,
      // The scene after the final siren (PlayMatch: outroSpecOf the result with the series as it stood before the game).
      // (none for a shootout-only session or before the end)
      outroSpec: () => JSON.stringify({ spec: phase !== "done" || !setup.outro ? null : outroSpecOf(sim.result(), { ...setup.outro, home: home.id, away: away.id, teamOf: (id) => players[id]?.teamId }) }),
      snapshot: () => state([]),
      // Career commit needs the books and the actual goal clips (in goal-event order).
      finished: () => {
        if (phase !== "done") throw new Error("\u041C\u0430\u0442\u0447 \u0435\u0449\u0451 \u043D\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D");
        return { result: sim.result(), clips: replays.map((r) => r.clip) };
      },
      // A read-only snapshot of the already-booked match; never call result() or advance the rink.
      // A live shootout also includes its attempts and series tally, but not the final bonus point.
      liveReport: () => {
        if (phase !== "playing") throw new Error("\u0422\u0435\u043A\u0443\u0449\u0438\u0439 \u043F\u0440\u043E\u0442\u043E\u043A\u043E\u043B \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
        const shootout = kind === "so";
        const period = shootout ? rink.opts.period ?? sim.period + 1 : sim.period;
        const attempts = shootout ? rink.soAttempts : [];
        const tally = shootout ? soTally(attempts) : null;
        const periodScores = periodScoresForReport(sim.periodScores, sim.score, period, true, tally ?? void 0);
        return JSON.stringify({
          phase: "playing",
          period,
          score: sim.score,
          periodScores,
          stats: sim.stats,
          shotMap: sim.shotMap,
          events: sim.events.filter((e) => e.type === "goal" || e.type === "penalty"),
          ...shootout ? { attempts, shootout: tally } : {}
        });
      },
      // Only already-played events. Reading never calls result(), consumes randomness, or changes the match.
      report: () => {
        if (phase === "playing") throw new Error("\u041F\u0440\u043E\u0442\u043E\u043A\u043E\u043B \u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D \u0432 \u043F\u0435\u0440\u0435\u0440\u044B\u0432\u0435 \u0438\u043B\u0438 \u043F\u043E\u0441\u043B\u0435 \u043C\u0430\u0442\u0447\u0430");
        return JSON.stringify({
          phase,
          period: sim.period,
          score: sim.score,
          periodScores: periodScoresForReport(sim.periodScores, sim.score, sim.period, false),
          stats: sim.stats,
          shotMap: sim.shotMap,
          events: sim.events.filter((e) => e.type === "goal" || e.type === "penalty"),
          carry: phase === "break" ? playedCarryReport(sim.playedBox(), sim.sec) : [[], []],
          attempts: kind === "so" ? rink.soAttempts : [],
          shootout: kind === "so" ? rink.shootout?.so ?? null : null
        });
      },
      // During a live block, show the last scored goal without advancing play.
      // If this rink has none yet, reuse the last recording from an earlier block.
      lastGoalReplay: () => {
        if (phase !== "playing" || kind === "so") throw new Error("\u0411\u044B\u0441\u0442\u0440\u044B\u0439 \u043F\u043E\u0432\u0442\u043E\u0440 \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
        const current = currentGoalReplay(rink, sim.period);
        if (current) return JSON.stringify({ goal: current });
        const prior = replays[replays.length - 1];
        return JSON.stringify({ goal: prior ? archivedGoalReplay(prior) : null });
      },
      // Live history is a bounded view of already-booked goals, with clips loaded lazily.
      // Current-rink clips may grow after an early read; earlier blocks use their archive.
      liveGoalCount: () => {
        if (phase !== "playing" || kind === "so") throw new Error("\u0411\u044B\u0441\u0442\u0440\u044B\u0439 \u043F\u043E\u0432\u0442\u043E\u0440 \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
        return JSON.stringify(goalReplayWindow(replays.length));
      },
      liveGoalList: () => {
        if (phase !== "playing" || kind === "so") throw new Error("\u0411\u044B\u0441\u0442\u0440\u044B\u0439 \u043F\u043E\u0432\u0442\u043E\u0440 \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
        return JSON.stringify(goalReplayList(replays));
      },
      liveGoalReplay: (index) => {
        if (phase !== "playing" || kind === "so") throw new Error("\u0411\u044B\u0441\u0442\u0440\u044B\u0439 \u043F\u043E\u0432\u0442\u043E\u0440 \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
        const entry = replays[goalReplayIndex(index, replays.length)];
        if (entry.period === sim.period) {
          const goal = rink.goalsFor.find((g) => Math.abs(g.tau - entry.tau) < 1e-6);
          const live = rinkGoalReplay(rink, entry.period, goal);
          return JSON.stringify({ goal: live ?? archivedGoalReplay(entry) });
        }
        return JSON.stringify({ goal: archivedGoalReplay(entry) });
      },
      // Metadata and clips are kept separate so opening the protocol never transfers
      // all recorded trajectories through Jint at once. Neither method advances play.
      goalReplays: () => {
        if (phase === "playing") throw new Error("\u041F\u043E\u0432\u0442\u043E\u0440\u044B \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B \u0432 \u043F\u0435\u0440\u0435\u0440\u044B\u0432\u0435 \u0438\u043B\u0438 \u043F\u043E\u0441\u043B\u0435 \u043C\u0430\u0442\u0447\u0430");
        return JSON.stringify({ goals: replays.map(({ clip, shortStart, shortEnd, reason }) => ({ available: !!clip, shortStart, shortEnd, reason })) });
      },
      goalReplay: (index) => {
        if (phase === "playing") throw new Error("\u041F\u043E\u0432\u0442\u043E\u0440\u044B \u0434\u043E\u0441\u0442\u0443\u043F\u043D\u044B \u0432 \u043F\u0435\u0440\u0435\u0440\u044B\u0432\u0435 \u0438\u043B\u0438 \u043F\u043E\u0441\u043B\u0435 \u043C\u0430\u0442\u0447\u0430");
        if (!Number.isInteger(index) || index < 0 || index >= replays.length) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0439 \u043D\u043E\u043C\u0435\u0440 \u0433\u043E\u043B\u0430");
        return JSON.stringify({ clip: replays[index].clip });
      },
      next: () => {
        if (phase !== "break") throw new Error("\u0421\u043B\u0435\u0434\u0443\u044E\u0449\u0438\u0439 \u043E\u0442\u0440\u0435\u0437\u043E\u043A \u043F\u043E\u043A\u0430 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
        start();
        return state([]);
      },
      // The original GameSim supplies both candidates and fallback order. Selection is
      // possible only after overtime has ended and before the shootout rink is created.
      shooters: () => {
        if (phase !== "break" || sim.status !== "so") return JSON.stringify({ available: false });
        return JSON.stringify({ available: true, candidates: sim.shootoutCandidates(side), selected: sim.soOrders()[side].slice(0, 3) });
      },
      setShooters: (text) => {
        if (phase !== "break" || sim.status !== "so") throw new Error("\u0412\u044B\u0431\u043E\u0440 \u0438\u0441\u043F\u043E\u043B\u043D\u0438\u0442\u0435\u043B\u0435\u0439 \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
        const ids = JSON.parse(text), candidates = sim.shootoutCandidates(side);
        if (!Array.isArray(ids) || ids.length > 3 || new Set(ids).size !== ids.length || ids.some((id) => typeof id !== "string" || !candidates.includes(id))) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u0438\u0441\u043F\u043E\u043B\u043D\u0438\u0442\u0435\u043B\u0438 \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432");
        sim.soOrder[side] = ids.length ? ids : null;
        return JSON.stringify({ available: true, candidates, selected: sim.soOrders()[side].slice(0, 3) });
      },
      // Same bench actions as PlayMatch: the rink owns timing and safety, not the UI.
      // Do not drain events here: a timeout at a faceoff may emit one synchronously.
      command: (name) => {
        if (!["change", "changeF", "changeD", "timeout", "pull", "forecheck", "breakout"].includes(name) || phase !== "playing" || kind === "so")
          throw new Error("\u041A\u043E\u043C\u0430\u043D\u0434\u0430 \u0441\u043A\u0430\u043C\u0435\u0439\u043A\u0438 \u0441\u0435\u0439\u0447\u0430\u0441 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u043D\u0430");
        const result = benchCommand(rink, side, name);
        if (name === "forecheck") {
          customizedTactics = true;
          sim.setForecheck(side, rink.forecheck[side] === 1 ? "aggressive" : rink.forecheck[side] === -1 ? "trap" : "balanced");
        } else if (name === "breakout") {
          customizedTactics = true;
          plannedBreakout = rink.breakout[side];
        }
        return result;
      },
      // «Досимулировать» (PlayMatch simRest): the rest of this period by the rink AI (both benches on autopilot),
      // the rest of the match by the engine; a shootout under way keeps the attempts taken, the engine takes the rest.
      // Goals the engine adds have no rink recording: their slots stay empty so clips keep the goal-event order.
      simRest: () => {
        if (phase === "done") throw new Error("\u041C\u0430\u0442\u0447 \u0443\u0436\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D");
        let events = [];
        if (phase === "playing") {
          if (kind === "so") {
            rink.drain();
            sim.applyShootout(rink.soAttempts);
          } else {
            rink.runToEnd();
            events = rink.drain();
            book(events);
            if (rink.score[0] !== sim.score[0] || rink.score[1] !== sim.score[1]) throw new Error("\u0421\u0447\u0451\u0442 \u043B\u044C\u0434\u0430 \u0438 \u043F\u0440\u043E\u0442\u043E\u043A\u043E\u043B\u0430 \u043D\u0435 \u0441\u043E\u0432\u043F\u0430\u043B");
            keepGoalClips(replays, sim.period, (tau) => rink.goalClip(tau));
            sim.endPlayed(rink.clock);
            carry = sim.playedBox();
            timeouts = [rink.timeoutLeft[0], rink.timeoutLeft[1]];
          }
        }
        for (let guard = 0; sim.status !== "done" && guard < 12; guard++) {
          if (sim.status === "playing") sim.simPeriod();
          else if (sim.status === "ot") sim.simOT();
          else sim.simShootout();
        }
        if (sim.status !== "done") throw new Error("\u041C\u0430\u0442\u0447 \u043D\u0435 \u0443\u0434\u0430\u043B\u043E\u0441\u044C \u0434\u043E\u0441\u0438\u043C\u0443\u043B\u0438\u0440\u043E\u0432\u0430\u0442\u044C");
        for (const e of sim.events.filter((x) => x.type === "goal").slice(replays.length))
          replays.push({ period: e.period ?? sim.period, tau: 0, scorer: e.player ?? "", side: e.team === away.id ? 1 : 0, clockRemaining: 0, clip: null, shortStart: false, shortEnd: false, reason: "unavailable" });
        phase = "done";
        return state(events);
      },
      tick: (padText) => {
        const raw = JSON.parse(padText);
        if (!raw || typeof raw !== "object" || Array.isArray(raw) || !Number.isFinite(raw.mx) || !Number.isFinite(raw.my) || Math.abs(raw.mx) > 1 || Math.abs(raw.my) > 1 || raw.sx !== void 0 && (!Number.isFinite(raw.sx) || Math.abs(raw.sx) > 1) || raw.sy !== void 0 && (!Number.isFinite(raw.sy) || Math.abs(raw.sy) > 1) || typeof raw.sprint !== "boolean" || typeof raw.shoot !== "boolean" || typeof raw.deke !== "boolean" || typeof raw.pass !== "boolean" || typeof raw.swap !== "boolean" || typeof raw.faceoff !== "boolean") throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0443\u043F\u0440\u0430\u0432\u043B\u0435\u043D\u0438\u0435");
        if (phase !== "playing") return state([]);
        const pad = {
          ...NO_PAD,
          mx: raw.mx,
          my: raw.my,
          sx: raw.sx ?? 0,
          sy: raw.sy ?? 0,
          sprint: raw.sprint,
          shoot: raw.shoot,
          deke: raw.deke,
          pass: raw.pass,
          swap: raw.swap,
          faceoff: raw.faceoff,
          ...extraPad(raw, rink)
        };
        rink.advance(1 / 60, pad);
        const events = rink.drain();
        if (kind !== "so") {
          book(events);
          if (rink.score[0] !== sim.score[0] || rink.score[1] !== sim.score[1]) throw new Error("\u0421\u0447\u0451\u0442 \u043B\u044C\u0434\u0430 \u0438 \u043F\u0440\u043E\u0442\u043E\u043A\u043E\u043B\u0430 \u043D\u0435 \u0441\u043E\u0432\u043F\u0430\u043B");
        }
        if (rink.ended) {
          if (kind === "so") {
            if (soNext(rink.soAttempts)) throw new Error("\u0421\u0435\u0440\u0438\u044F \u0431\u0443\u043B\u043B\u0438\u0442\u043E\u0432 \u043D\u0435 \u0437\u0430\u0432\u0435\u0440\u0448\u0435\u043D\u0430");
            sim.applyShootout(rink.soAttempts);
            phase = "done";
          } else {
            keepGoalClips(replays, sim.period, (tau) => rink.goalClip(tau));
            sim.endPlayed(rink.clock);
            carry = sim.playedBox();
            timeouts = [rink.timeoutLeft[0], rink.timeoutLeft[1]];
            phase = sim.status === "done" ? "done" : "break";
          }
        }
        return state(events);
      }
    };
  }

  // godot/runtime/career-play.ts
  function todaysGame(state, gameId) {
    if (!state || typeof state !== "object" || !state.teams || !state.players || !Array.isArray(state.schedule)) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u043E\u0435 \u0441\u043E\u0441\u0442\u043E\u044F\u043D\u0438\u0435 \u043A\u0430\u0440\u044C\u0435\u0440\u044B");
    if (state.phase === "offseason") throw new Error("\u0421\u0435\u0437\u043E\u043D \u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D");
    if (state.godotMatch) throw new Error("\u0421\u043D\u0430\u0447\u0430\u043B\u0430 \u0437\u0430\u0432\u0435\u0440\u0448\u0438\u0442\u0435 \u0438\u043B\u0438 \u043E\u0442\u043C\u0435\u043D\u0438\u0442\u0435 \u0442\u0440\u0435\u043D\u0435\u0440\u0441\u043A\u0438\u0439 \u043C\u0430\u0442\u0447");
    const game = (state.schedule[state.day] ?? []).find((g) => g.id === gameId && !g.played && (g.home === state.userTeamId || g.away === state.userTeamId));
    if (!game) throw new Error("\u0421\u0435\u0433\u043E\u0434\u043D\u044F\u0448\u043D\u0438\u0439 \u043C\u0430\u0442\u0447 \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
    return game;
  }
  var round = (v, d) => {
    const k = 10 ** d;
    return Math.round(v * k) / k;
  };
  function compactClip(clip) {
    if (!clip) return null;
    const near = (t) => Math.abs(t - clip.release) < 5e-3 || Math.abs(t - clip.goal) < 5e-3;
    const thin = (keys, every, digits) => keys.filter((k, i) => i === 0 || i === keys.length - 1 || i % every === 0 || near(k.t)).map((k) => ({
      t: round(k.t, 5),
      x: round(k.x, digits),
      y: round(k.y, digits),
      h: round(k.h ?? 0, 2),
      ...k.dir ? { dir: { x: round(k.dir.x, 2), y: round(k.dir.y, 2) } } : {}
    }));
    return { ...clip, tracks: clip.tracks.map((tr) => ({ ...tr, keys: thin(tr.keys, 5, 1) })), puck: thin(clip.puck, 2, 2) };
  }
  function createCareerMatch(stateText, requestText, seed) {
    const state = JSON.parse(stateText), request = JSON.parse(requestText);
    if (!request || !Number.isInteger(request.gameId) || !Number.isInteger(seed) || seed < 0 || seed > 4294967295 || !validPlayRequest(request))
      throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u043F\u0430\u0440\u0430\u043C\u0435\u0442\u0440\u044B \u043C\u0430\u0442\u0447\u0430");
    const game = todaysGame(state, request.gameId), side = game.home === state.userTeamId ? 0 : 1;
    let rng2 = (seed ^ 1540483477) >>> 0;
    const seeded2 = (run) => {
      const random = Math.random;
      Math.random = () => {
        rng2 = Math.imul(rng2, 1664525) + 1013904223 >>> 0;
        return rng2 / 4294967296;
      };
      try {
        return run();
      } finally {
        Math.random = random;
      }
    };
    return seeded2(() => careerSession(state, stateText, request, seed, game, side, seeded2));
  }
  function careerSession(state, stateText, request, seed, game, side, seeded2) {
    const { sim } = makeUserSim(state, game);
    const home = dressedTeam(state.teams[game.home], game.uniforms?.home), away = dressedTeam(state.teams[game.away], game.uniforms?.away);
    const players = {};
    for (const id of [...home.players, ...away.players]) if (state.players[id]) players[id] = state.players[id];
    const L2 = [sim.team(0).lineup, sim.team(1).lineup];
    for (const lineup of L2) for (const id of [...lineup.F.flat(), ...lineup.D.flat(), ...lineup.pp1, ...lineup.pp2, ...lineup.pk1, ...lineup.pk2, lineup.starterG, lineup.backupG, lineup.u20F, lineup.u20D])
      if (id && state.players[id]) players[id] = state.players[id];
    const session = playedMatchSession({
      sim,
      home,
      away,
      players: state.players,
      lineups: [L2[0], L2[1]],
      side,
      request,
      seed,
      outro: careerOutroInfo(state, game),
      metadata: { home, away, players, userSide: side, kits: kitsOf(home, away), career: { gameId: game.id, playoff: sim.playoff, kind: game.kind ?? "regular" } }
    });
    let committed = false;
    const calls = {};
    for (const [key, value] of Object.entries(session))
      calls[key] = typeof value === "function" ? (...args) => seeded2(() => value(...args)) : value;
    return {
      ...calls,
      /**
       * The original career transaction for a finished match: today's game gets this result, the
       * other games of the day are simulated, the day advances. Same random stream and clock
       * contract as the career kernel. Real PlayRink goal clips are returned in goal order.
       */
      commit: (randomState, now) => {
        if (committed) throw new Error("\u0420\u0435\u0437\u0443\u043B\u044C\u0442\u0430\u0442 \u0443\u0436\u0435 \u0441\u043E\u0445\u0440\u0430\u043D\u0451\u043D");
        if (!Number.isInteger(randomState) || randomState < 0 || randomState > 4294967295 || !Number.isFinite(now)) throw new Error("\u041D\u0435\u0434\u043E\u043F\u0443\u0441\u0442\u0438\u043C\u044B\u0435 \u043F\u0430\u0440\u0430\u043C\u0435\u0442\u0440\u044B \u0441\u043E\u0445\u0440\u0430\u043D\u0435\u043D\u0438\u044F");
        const { result, clips } = session.finished();
        const fresh2 = JSON.parse(stateText);
        todaysGame(fresh2, game.id);
        let rng2 = randomState >>> 0;
        const random = Math.random, time = Date.now;
        Math.random = () => {
          rng2 = Math.imul(rng2, 1664525) + 1013904223 >>> 0;
          return rng2 / 4294967296;
        };
        Date.now = () => now;
        try {
          const maxId = (fresh2.news ?? []).reduce((max, n) => Math.max(max, typeof n?.id === "number" ? n.id : 0), 0);
          clearTradeCache();
          __godotSetNewsId(maxId + 1);
          store.set(fresh2);
          __godotResetPressSeq();
          commitUserResult(game.id, result);
          const out = store.get();
          const saved = out?.schedule.flat().find((g) => g.id === game.id);
          if (!out || !saved?.played) throw new Error("\u0420\u0435\u0437\u0443\u043B\u044C\u0442\u0430\u0442 \u043D\u0435 \u0437\u0430\u043F\u0438\u0441\u0430\u043D");
          committed = true;
          return JSON.stringify({ state: out, randomState: rng2, gameId: game.id, clips: clips.map(compactClip) });
        } finally {
          store.set(null);
          clearTradeCache();
          Math.random = random;
          Date.now = time;
        }
      }
    };
  }
  return __toCommonJS(career_play_exports);
})();
