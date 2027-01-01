"use strict";
var HockeyMods = (() => {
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

  // godot/runtime/mod-kernel.ts
  var mod_kernel_exports = {};
  __export(mod_kernel_exports, {
    installedName: () => installedName,
    load: () => load,
    manifest: () => manifest,
    modBase: () => modBase,
    modUrl: () => modUrl,
    safeFolderName: () => safeFolderName,
    zipPlan: () => zipPlan,
    zipSegments: () => zipSegments
  });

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
  function applyUniformsFile(teams, raw, warn) {
    const entries = raw && typeof raw === "object" && !Array.isArray(raw) ? raw.teams : null;
    if (!entries || typeof entries !== "object" || Array.isArray(entries)) throw new Error('\u043E\u0436\u0438\u0434\u0430\u0435\u0442\u0441\u044F \u043E\u0431\u044A\u0435\u043A\u0442 { "teams": { "id-\u043A\u043E\u043C\u0430\u043D\u0434\u044B": { "home": {}, "away": {}, "alternates": [] } } }');
    const byId = new Map(teams.map((team) => [team.id, team]));
    for (const [id, value] of Object.entries(entries)) {
      const team = byId.get(id);
      if (!team) {
        warn(`\u041D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u0430\u044F \u043A\u043E\u043C\u0430\u043D\u0434\u0430 \xAB${id}\xBB \u2014 \u043F\u0440\u043E\u0432\u0435\u0440\u044C\u0442\u0435 id \u0432 roster.json`);
        continue;
      }
      const uniforms = parseUniforms(value, (message) => warn(`\xAB${id}\xBB: ${message}`));
      if (!uniforms) {
        warn(`\xAB${id}\xBB: \u043A\u043E\u043C\u043F\u043B\u0435\u043A\u0442\u044B \u0434\u043E\u043B\u0436\u043D\u044B \u0431\u044B\u0442\u044C \u043E\u0431\u044A\u0435\u043A\u0442\u043E\u043C`);
        continue;
      }
      team.uniforms = uniforms;
    }
  }

  // src/game/ratings.ts
  var clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
  var isForward = (p) => p.position === "C" || p.position === "LW" || p.position === "RW";
  var isDefense = (p) => p.position === "D";
  var isGoalie = (p) => p.position === "G";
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
  function fairSalary(ovr) {
    return Math.max(1, Math.round(Math.pow(Math.max(1, ovr - 62), 1.9) * 0.15)) * 1e6;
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

  // src/brand.ts
  var GAME_NAME_RU = "\u0425\u043E\u043A\u043A\u0435\u0439\u043D\u044B\u0439 \u0421\u0438\u043C\u0443\u043B\u044F\u0442\u043E\u0440 \u041C\u0435\u043D\u0435\u0434\u0436\u0435\u0440\u0430";
  var GAME_NAME_EN = "Hockey Simulator Manager";
  var GAME_NAME = `${GAME_NAME_RU} \u2013 ${GAME_NAME_EN}`;
  var DEFAULT_LEAGUE_NAME = "\u0425\u041B";
  var DEFAULT_FARM_NAME = "\u0412\u0425\u041B";
  var currentLeague = null;
  function LG() {
    return currentLeague || DEFAULT_LEAGUE_NAME;
  }

  // src/game/chemistry.ts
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

  // src/game/schedule.ts
  function seasonStartYear(season = "2025/26") {
    return Number(season.match(/^\d{4}/)?.[0]) || 2025;
  }
  var DAY_MS = 864e5;
  var pad2 = (n) => (n < 10 ? "0" : "") + n;
  function scheduleDayToDate(day, season = "2025/26") {
    const d = new Date(Date.UTC(seasonStartYear(season), 8, 1) + day * DAY_MS);
    return `${d.getUTCFullYear()}-${pad2(d.getUTCMonth() + 1)}-${pad2(d.getUTCDate())}`;
  }
  function scheduleDateToDay(date, season = "2025/26") {
    const m = /^(\d{4})-(\d{1,2})-(\d{1,2})$/.exec(String(date ?? "").trim());
    if (!m) return NaN;
    const y = +m[1], mo = +m[2], d = +m[3];
    const t = Date.UTC(y, mo - 1, d);
    const back = new Date(t);
    if (back.getUTCMonth() !== mo - 1 || back.getUTCDate() !== d) return NaN;
    return Math.round((t - Date.UTC(seasonStartYear(season), 8, 1)) / DAY_MS);
  }
  var EVENT_TYPES = {
    break: "break",
    pause: "break",
    \u043F\u0430\u0443\u0437\u0430: "break",
    allstar: "allstar",
    "all-star": "allstar",
    asg: "allstar",
    "\u043C\u0430\u0442\u0447 \u0437\u0432\u0451\u0437\u0434": "allstar",
    "\u043C\u0430\u0442\u0447 \u0437\u0432\u0435\u0437\u0434": "allstar",
    deadline: "deadline",
    \u0434\u0435\u0434\u043B\u0430\u0439\u043D: "deadline",
    freeze: "freeze",
    moratorium: "freeze",
    \u043C\u043E\u0440\u0430\u0442\u043E\u0440\u0438\u0439: "freeze",
    custom: "custom",
    event: "custom",
    \u0441\u043E\u0431\u044B\u0442\u0438\u0435: "custom"
  };
  var EVENT_TITLES = { break: "\u041F\u0430\u0443\u0437\u0430", allstar: "\u041C\u0430\u0442\u0447 \u0437\u0432\u0451\u0437\u0434", deadline: "\u0414\u0435\u0434\u043B\u0430\u0439\u043D \u043E\u0431\u043C\u0435\u043D\u043E\u0432", freeze: "\u041C\u043E\u0440\u0430\u0442\u043E\u0440\u0438\u0439 \u043D\u0430 \u043E\u0431\u043C\u0435\u043D\u044B", custom: "\u0421\u043E\u0431\u044B\u0442\u0438\u0435" };
  var isoOk = (v) => typeof v === "string" && Number.isFinite(scheduleDateToDay(v, "2000/01"));
  function parseCalendarEvents(json, season) {
    const warnings = [];
    const root = json;
    if (!root || Array.isArray(json) || !Array.isArray(root.events)) return { warnings };
    const fileSeason = typeof root.season === "string" ? root.season.trim() : "";
    if (fileSeason && seasonStartYear(fileSeason) !== seasonStartYear(season)) {
      warnings.push(`\u041A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C: \u0441\u043E\u0431\u044B\u0442\u0438\u044F \u0441\u043E\u0441\u0442\u0430\u0432\u043B\u0435\u043D\u044B \u043D\u0430 \u0441\u0435\u0437\u043E\u043D ${fileSeason}, \u0430 \u0440\u043E\u0441\u0442\u0435\u0440 \u2014 \u043D\u0430 ${season}; \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u0443\u044E\u0442\u0441\u044F \u0434\u0430\u0442\u044B \u0438\u0433\u0440\u044B`);
      return { warnings };
    }
    const events = [];
    root.events.forEach((e, i) => {
      const where = `\u041A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C, \u0441\u043E\u0431\u044B\u0442\u0438\u0435 \u2116${i + 1}`;
      const type = EVENT_TYPES[String(e?.type ?? "").trim().toLowerCase()];
      if (!type) return warnings.push(`${where}: \u043D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B\u0439 \u0442\u0438\u043F \xAB${e?.type}\xBB (break, allstar, deadline, freeze, custom)`);
      const date = e?.date, from = e?.from ?? date, to = e?.to ?? from;
      for (const v of [date, from, to]) if (v !== void 0 && !isoOk(v)) return warnings.push(`${where}: \u0434\u0430\u0442\u0430 \xAB${v}\xBB \u043D\u0435 \u0432 \u0444\u043E\u0440\u043C\u0430\u0442\u0435 \u0413\u0413\u0413\u0413-\u041C\u041C-\u0414\u0414`);
      if (from === void 0) return warnings.push(`${where}: \u043D\u0435\u0442 \u0434\u0430\u0442\u044B (date \u0438\u043B\u0438 from/to)`);
      const a = scheduleDateToDay(from, season), b = scheduleDateToDay(to, season);
      if (b < a) return warnings.push(`${where}: \u043A\u043E\u043D\u0435\u0446 ${to} \u0440\u0430\u043D\u044C\u0448\u0435 \u043D\u0430\u0447\u0430\u043B\u0430 ${from}`);
      if (a < 0 || b > 400) return warnings.push(`${where}: \u0434\u0430\u0442\u044B ${from}\u2013${to} \u0432\u043D\u0435 \u0441\u0435\u0437\u043E\u043D\u0430 ${season}`);
      let day = date ?? (type === "deadline" ? to : from);
      if (type === "allstar" && date === void 0) day = scheduleDayToDate(Math.round((a + b) / 2), season);
      const d = scheduleDateToDay(day, season);
      if (d < a || d > b) return warnings.push(`${where}: \u0434\u0435\u043D\u044C ${day} \u0432\u043D\u0435 \u043F\u0440\u043E\u043C\u0435\u0436\u0443\u0442\u043A\u0430 ${from}\u2013${to}`);
      const title = typeof e?.title === "string" && e.title.trim() ? e.title.trim() : EVENT_TITLES[type];
      const note = typeof e?.note === "string" && e.note.trim() ? e.note.trim() : void 0;
      const span = type === "allstar" && e?.from === void 0 && e?.to === void 0 ? [scheduleDayToDate(d - 1, season), scheduleDayToDate(d + 1, season)] : [from, to];
      const enabled = typeof e?.enabled === "boolean" ? e.enabled : void 0;
      const rawCfg = e?.config && typeof e.config === "object" && !Array.isArray(e.config) ? e.config : {};
      const cfgPick = (k) => rawCfg[k] !== void 0 ? rawCfg[k] : e?.[k];
      const cfg = {};
      const city = cfgPick("city");
      if (typeof city === "string" && city.trim()) cfg.city = city.trim();
      const arena = cfgPick("arena");
      if (typeof arena === "string" && arena.trim()) cfg.arena = arena.trim();
      const format = cfgPick("format");
      if (format === "classic" || format === "fourTeams") cfg.format = format;
      const teams = cfgPick("teams");
      if (Array.isArray(teams)) {
        const list = teams.filter((x) => typeof x === "string" && x.trim()).map((x) => x.trim());
        if (list.length) cfg.teams = list;
      }
      const rosterSize = cfgPick("rosterSize");
      if (typeof rosterSize === "number" && Number.isFinite(rosterSize) && rosterSize >= 4 && rosterSize <= 30) cfg.rosterSize = Math.round(rosterSize);
      const skillsContest = cfgPick("skillsContest");
      if (typeof skillsContest === "boolean") cfg.skillsContest = skillsContest;
      const playable = cfgPick("playable");
      if (typeof playable === "boolean") cfg.playable = playable;
      const mediaBonusPerPlayer = cfgPick("mediaBonusPerPlayer");
      if (typeof mediaBonusPerPlayer === "number" && Number.isFinite(mediaBonusPerPlayer) && mediaBonusPerPlayer >= 0) cfg.mediaBonusPerPlayer = Math.round(mediaBonusPerPlayer);
      const mvpBonus = cfgPick("mvpBonus");
      if (typeof mvpBonus === "number" && Number.isFinite(mvpBonus) && mvpBonus >= 0) cfg.mvpBonus = Math.round(mvpBonus);
      const budgetBonus = cfgPick("budgetBonus");
      if (typeof budgetBonus === "number" && Number.isFinite(budgetBonus)) cfg.budgetBonus = Math.round(budgetBonus);
      const moraleBoost = cfgPick("moraleBoost");
      if (typeof moraleBoost === "number" && Number.isFinite(moraleBoost)) cfg.moraleBoost = Math.round(moraleBoost);
      const fanBoost = cfgPick("fanBoost");
      if (typeof fanBoost === "number" && Number.isFinite(fanBoost)) cfg.fanBoost = Math.round(fanBoost);
      const fatigueRelief = cfgPick("fatigueRelief");
      if (typeof fatigueRelief === "number" && Number.isFinite(fatigueRelief) && fatigueRelief >= 0) cfg.fatigueRelief = Math.round(fatigueRelief);
      const injuryRecoveryDays = cfgPick("injuryRecoveryDays");
      if (typeof injuryRecoveryDays === "number" && Number.isFinite(injuryRecoveryDays) && injuryRecoveryDays >= 0) cfg.injuryRecoveryDays = Math.round(injuryRecoveryDays);
      const tradeFreeze = cfgPick("tradeFreeze");
      if (typeof tradeFreeze === "boolean") cfg.tradeFreeze = tradeFreeze;
      const playMode = cfgPick("playMode");
      if (playMode === "exhibition" || playMode === "miniTournament" || playMode === "classic" || playMode === "info") cfg.playMode = playMode;
      events.push({
        type,
        title,
        ...note ? { note } : {},
        from: span[0],
        to: span[1],
        date: day,
        ...enabled !== void 0 ? { enabled } : {},
        ...Object.keys(cfg).length ? { config: cfg } : {}
      });
    });
    for (const t of ["allstar", "deadline", "freeze"]) if (events.filter((e) => e.type === t).length > 1) warnings.push(`\u041A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C: \u0441\u043E\u0431\u044B\u0442\u0438\u0439 \xAB${t}\xBB \u043D\u0435\u0441\u043A\u043E\u043B\u044C\u043A\u043E \u2014 \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u0443\u0435\u0442\u0441\u044F \u043F\u0435\u0440\u0432\u043E\u0435`);
    return { events, warnings };
  }
  function parseScheduleFile(json, teamIds, season, firstId = 1) {
    const root = json;
    const list = Array.isArray(json) ? json : root?.games;
    if (!Array.isArray(list) || !list.length) throw new Error("\u0432 \u043A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u0435 \u043D\u0435\u0442 \u043C\u0430\u0442\u0447\u0435\u0439 (\u043E\u0436\u0438\u0434\u0430\u0435\u0442\u0441\u044F \u043C\u0430\u0441\u0441\u0438\u0432 games)");
    const warnings = [];
    const fileSeason = !Array.isArray(json) && typeof root?.season === "string" ? root.season.trim() : "";
    if (fileSeason && seasonStartYear(fileSeason) !== seasonStartYear(season)) throw new Error(`\u043A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C \u0441\u043E\u0441\u0442\u0430\u0432\u043B\u0435\u043D \u043D\u0430 \u0441\u0435\u0437\u043E\u043D ${fileSeason}, \u0430 \u0440\u043E\u0441\u0442\u0435\u0440 \u2014 \u043D\u0430 ${season}`);
    const known = new Set(teamIds);
    const byDay = /* @__PURE__ */ new Map();
    const count = new Map(teamIds.map((id2) => [id2, 0]));
    list.forEach((g, i) => {
      const where = `\u043C\u0430\u0442\u0447 \u2116${i + 1}`;
      const home = String(g?.home ?? "").trim(), away = String(g?.away ?? "").trim();
      if (!known.has(home)) throw new Error(`${where}: \u043D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B\u0439 \u043A\u043B\u0443\u0431 \xAB${home}\xBB`);
      if (!known.has(away)) throw new Error(`${where}: \u043D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u044B\u0439 \u043A\u043B\u0443\u0431 \xAB${away}\xBB`);
      if (home === away) throw new Error(`${where}: \u043A\u043B\u0443\u0431 \xAB${home}\xBB \u043D\u0435 \u043C\u043E\u0436\u0435\u0442 \u0438\u0433\u0440\u0430\u0442\u044C \u0441\u0430\u043C \u0441 \u0441\u043E\u0431\u043E\u0439`);
      const day = scheduleDateToDay(g?.date, season);
      if (!Number.isFinite(day)) throw new Error(`${where}: \u0434\u0430\u0442\u0430 \xAB${g?.date}\xBB \u043D\u0435 \u0432 \u0444\u043E\u0440\u043C\u0430\u0442\u0435 \u0413\u0413\u0413\u0413-\u041C\u041C-\u0414\u0414`);
      if (day < 0) throw new Error(`${where}: \u0434\u0430\u0442\u0430 ${g.date} \u0440\u0430\u043D\u044C\u0448\u0435 \u043D\u0430\u0447\u0430\u043B\u0430 \u0441\u0435\u0437\u043E\u043D\u0430 (1 \u0441\u0435\u043D\u0442\u044F\u0431\u0440\u044F)`);
      if (day > 400) throw new Error(`${where}: \u0434\u0430\u0442\u0430 ${g.date} \u0441\u043B\u0438\u0448\u043A\u043E\u043C \u0434\u0430\u043B\u0435\u043A\u043E \u043E\u0442 \u043D\u0430\u0447\u0430\u043B\u0430 \u0441\u0435\u0437\u043E\u043D\u0430`);
      const slate = byDay.get(day) ?? [];
      for (const o of slate) for (const t of [home, away]) if (o.home === t || o.away === t) throw new Error(`${where}: \u043A\u043B\u0443\u0431 \xAB${t}\xBB \u0443\u0436\u0435 \u0438\u0433\u0440\u0430\u0435\u0442 ${g.date}`);
      slate.push({ home, away });
      byDay.set(day, slate);
      count.set(home, count.get(home) + 1);
      count.set(away, count.get(away) + 1);
    });
    const last = Math.max(...byDay.keys());
    const declared = Number(root && !Array.isArray(json) ? root.days : NaN);
    const D = Math.max(last + 1, Number.isFinite(declared) ? Math.min(400, Math.round(declared)) : 0);
    const days = [];
    let id = firstId;
    for (let d = 0; d < D; d++) days.push((byDay.get(d) ?? []).map((g) => ({ id: id++, day: d, home: g.home, away: g.away, played: false, result: null, kind: "regular", seriesId: null })));
    const idle = teamIds.filter((t) => !count.get(t));
    if (idle.length) warnings.push(`\u041A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C: \u043D\u0435\u0442 \u043C\u0430\u0442\u0447\u0435\u0439 \u0443 \u043A\u043B\u0443\u0431\u043E\u0432 ${idle.join(", ")}`);
    const counts = new Set(count.values());
    const gamesPerTeam = counts.size === 1 ? [...counts][0] : null;
    if (gamesPerTeam === null) warnings.push(`\u041A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C: \u0443 \u043A\u043B\u0443\u0431\u043E\u0432 \u0440\u0430\u0437\u043D\u043E\u0435 \u0447\u0438\u0441\u043B\u043E \u043C\u0430\u0442\u0447\u0435\u0439 (\u043E\u0442 ${Math.min(...counts)} \u0434\u043E ${Math.max(...counts)})`);
    return { days, nextId: id, gamesPerTeam, warnings };
  }

  // src/game/medical.ts
  var PLAY_THROUGH_MAX_DAYS = 6;
  function severityOfDays(days) {
    if (days >= 22) return "severe";
    if (days >= 8) return "moderate";
    return "minor";
  }
  function normalizeInjury(raw) {
    if (!raw || typeof raw !== "object") return null;
    const r = raw;
    const rawDays = Number(r.days);
    const rawGames = Number(r.games);
    let days = 0;
    if (Number.isFinite(rawDays) && rawDays > 0) {
      days = Math.max(1, Math.round(rawDays));
    } else if (Number.isFinite(rawGames) && rawGames > 0) {
      days = Math.max(1, Math.round(rawGames * 2.5));
    } else {
      return null;
    }
    const totalRaw = Number(r.totalDays);
    const totalDays = Number.isFinite(totalRaw) && totalRaw >= days ? Math.round(totalRaw) : days;
    const sev = r.severity === "minor" || r.severity === "moderate" || r.severity === "severe" ? r.severity : severityOfDays(totalDays);
    const daySustained = Number.isFinite(Number(r.daySustained)) ? Math.round(Number(r.daySustained)) : void 0;
    return {
      name: String(r.name || "\u0422\u0440\u0430\u0432\u043C\u0430"),
      days,
      totalDays,
      severity: sev,
      ...daySustained !== void 0 ? { daySustained } : {}
    };
  }
  function isUnavailable(p, phase) {
    if (!p) return true;
    if (p.inLtir) return true;
    if (!p.injury) return false;
    if (phase === "playoffs" && p.playingThroughInjury && p.injury.days <= PLAY_THROUGH_MAX_DAYS) return false;
    return true;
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
  var maxYears = (age) => age >= 35 ? 1 : age >= 32 ? 2 : age >= 30 ? 3 : 5;
  function generateContract(p) {
    const r = seeded(`${p.id}|${p.name}`);
    const ageF = p.age <= 21 ? 0.6 : p.age <= 23 ? 0.8 : p.age <= 31 ? 1 : p.age <= 34 ? 0.9 : 0.75;
    const salary = round(fairSalary(p.overall) * ageF * (0.88 + r() * 0.24));
    const x = r();
    let years;
    if (p.age <= 23) years = x < 0.45 ? 2 : 3;
    else if (p.age <= 29) years = x < 0.2 ? 1 : x < 0.55 ? 2 : x < 0.85 ? 3 : 4;
    else if (p.age <= 33) years = x < 0.55 ? 1 : 2;
    else years = 1;
    return { salary, years: Math.min(years, maxYears(p.age)) };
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

  // src/game/training.ts
  var YOUTH_MAX_AGE = 23;
  function isYouthPlayer(p) {
    return !!p && p.age <= YOUTH_MAX_AGE;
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

  // src/game/roster.ts
  var POS_MAP = {
    C: "C",
    \u0426: "C",
    CENTER: "C",
    "\u0426\u041D": "C",
    LW: "LW",
    \u041B\u041A: "LW",
    \u041B\u041D: "LW",
    LEFT: "LW",
    RW: "RW",
    \u041F\u041A: "RW",
    \u041F\u041D: "RW",
    RIGHT: "RW",
    D: "D",
    \u0417: "D",
    \u0417\u0410\u0429: "D",
    DEF: "D",
    LD: "D",
    RD: "D",
    \u041B\u0417: "D",
    \u041F\u0417: "D",
    G: "G",
    \u0412: "G",
    \u0412\u0420: "G",
    GOALIE: "G",
    \u0412\u0420\u0410\u0422\u0410\u0420\u042C: "G"
  };
  var SHORT_MAP = {
    "\u0421\u041A\u0410": "\u0421\u041A\u0410",
    "\u0426\u0421\u041A\u0410": "\u0426\u0421\u041A\u0410",
    "\u0414\u0438\u043D\u0430\u043C\u043E \u041C\u043E\u0441\u043A\u0432\u0430": "\u0414\u041C",
    "\u0414\u0438\u043D\u0430\u043C\u043E \u041C": "\u0414\u041C",
    "\u0421\u043F\u0430\u0440\u0442\u0430\u043A": "\u0421\u041F\u0410",
    "\u0421\u043F\u0430\u0440\u0442\u0430\u043A \u041C\u043E\u0441\u043A\u0432\u0430": "\u0421\u041F\u0410",
    "\u041B\u043E\u043A\u043E\u043C\u043E\u0442\u0438\u0432": "\u041B\u041E\u041A",
    "\u0421\u0435\u0432\u0435\u0440\u0441\u0442\u0430\u043B\u044C": "\u0421\u0415\u0412",
    "\u0412\u0438\u0442\u044F\u0437\u044C": "\u0412\u0418\u0422",
    "\u0422\u043E\u0440\u043F\u0435\u0434\u043E": "\u0422\u041E\u0420",
    "\u0422\u043E\u0440\u043F\u0435\u0434\u043E \u041D\u041D": "\u0422\u041E\u0420",
    "\u0425\u041A \u0421\u043E\u0447\u0438": "\u0421\u041E\u0427",
    "\u0421\u043E\u0447\u0438": "\u0421\u041E\u0427",
    "\u0414\u0438\u043D\u0430\u043C\u043E \u041C\u0438\u043D\u0441\u043A": "\u0414\u041C\u041D",
    "\u0414\u0438\u043D\u0430\u043C\u043E \u0420\u0438\u0433\u0430": "\u0414\u0420\u0418",
    "\u0410\u043A \u0411\u0430\u0440\u0441": "\u0410\u041A\u0411",
    "\u0421\u0430\u043B\u0430\u0432\u0430\u0442 \u042E\u043B\u0430\u0435\u0432": "\u0421\u0410\u041B",
    "\u041C\u0435\u0442\u0430\u043B\u043B\u0443\u0440\u0433 \u041C\u0430\u0433\u043D\u0438\u0442\u043E\u0433\u043E\u0440\u0441\u043A": "\u041C\u041C\u0413",
    "\u041C\u0435\u0442\u0430\u043B\u043B\u0443\u0440\u0433 \u041C\u0433": "\u041C\u041C\u0413",
    "\u0422\u0440\u0430\u043A\u0442\u043E\u0440": "\u0422\u0420\u0410",
    "\u0410\u0432\u0430\u043D\u0433\u0430\u0440\u0434": "\u0410\u0412\u0410",
    "\u0411\u0430\u0440\u044B\u0441": "\u0411\u0410\u0420",
    "\u0410\u0432\u0442\u043E\u043C\u043E\u0431\u0438\u043B\u0438\u0441\u0442": "\u0410\u0412\u0422",
    "\u0421\u0438\u0431\u0438\u0440\u044C": "\u0421\u0418\u0411",
    "\u041D\u0435\u0444\u0442\u0435\u0445\u0438\u043C\u0438\u043A": "\u041D\u0415\u0424",
    "\u0410\u043C\u0443\u0440": "\u0410\u041C\u0423",
    "\u041B\u0430\u0434\u0430": "\u041B\u0410\u0414",
    "\u041A\u0443\u043D\u044C\u043B\u0443\u043D\u044C \u0420\u0435\u0434 \u0421\u0442\u0430\u0440": "\u041A\u0420\u0421",
    "\u0428\u0430\u043D\u0445\u0430\u0439\u0441\u043A\u0438\u0435 \u0414\u0440\u0430\u043A\u043E\u043D\u044B": "\u0428\u0425\u0414",
    "\u0410\u0434\u043C\u0438\u0440\u0430\u043B": "\u0410\u0414\u041C",
    "\u0425\u041A \u041C\u043E\u0441\u043A\u0432\u0430": "\u041C\u0421\u041A",
    "\u041C\u0438\u043D\u0441\u043A\u0438\u0435 \u0417\u0443\u0431\u0440\u044B": "\u041C\u0417\u0411"
  };
  var PALETTE = ["#0A4FA3", "#C8102E", "#1E7A46", "#E8B23C", "#2E6DB4", "#1D8A4E", "#1F6FC2", "#2C73C4", "#1B5FB0", "#D12D3A", "#1C5BA8", "#4CAF50"];
  var DEFAULT_CAP = 9e8;
  var DEFAULT_BUDGET = 15e8;
  var DEFAULT_GAMES = 68;
  function slug(s) {
    const map = { \u0430: "a", \u0431: "b", \u0432: "v", \u0433: "g", \u0434: "d", \u0435: "e", \u0451: "e", \u0436: "zh", \u0437: "z", \u0438: "i", \u0439: "y", \u043A: "k", \u043B: "l", \u043C: "m", \u043D: "n", \u043E: "o", \u043F: "p", \u0440: "r", \u0441: "s", \u0442: "t", \u0443: "u", \u0444: "f", \u0445: "h", \u0446: "c", \u0447: "ch", \u0448: "sh", \u0449: "sch", \u044A: "", \u044B: "y", \u044C: "", \u044D: "e", \u044E: "yu", \u044F: "ya" };
    return s.toLowerCase().split("").map((ch) => map[ch] ?? ch).join("").replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "") || "team";
  }
  function hashStr2(s) {
    let h = 2166136261;
    for (let i = 0; i < s.length; i++) {
      h ^= s.charCodeAt(i);
      h = Math.imul(h, 16777619);
    }
    return h >>> 0;
  }
  function num(v, def) {
    const n = typeof v === "string" ? parseFloat(v) : typeof v === "number" ? v : NaN;
    return Number.isFinite(n) ? n : def;
  }
  function clampNum(v, def, lo, hi) {
    return Math.max(lo, Math.min(hi, num(v, def)));
  }
  function deriveSkills(pos, ovr, seed) {
    const r = (k) => (Math.imul(seed + k * 7919, 2654435761) >>> 0) % 11 - 5;
    if (pos === "G") return { reflexes: ovr + r(1), positioning: ovr + r(2), reboundControl: ovr + r(3), puckHandling: ovr - 6 + r(4), endurance: ovr + r(5) };
    const tilt = pos === "D" ? { shooting: -8, defense: 7, checking: 6 } : pos === "C" ? { passing: 4, defense: 2, shooting: -1 } : { shooting: 5, defense: -5 };
    return {
      skating: ovr + r(1),
      shooting: ovr + r(2) + (tilt.shooting ?? 0),
      passing: ovr + r(3) + (tilt.passing ?? 0),
      puckControl: ovr + r(4),
      checking: ovr + r(5) + (tilt.checking ?? 0),
      defense: ovr + r(6) + (tilt.defense ?? 0)
    };
  }
  function normalizeFaceUrl(raw) {
    if (typeof raw !== "string") return void 0;
    const s = raw.trim();
    if (!s || s.length > 2e3) return void 0;
    if (/^https?:\/\//i.test(s) || /^data:image\//i.test(s) || /^\.{0,2}\/[^\s]/.test(s)) return s;
    if (/^[\w\-./]+\.(jpe?g|png|webp|gif|avif|svg)$/i.test(s)) return s;
    return void 0;
  }
  function normalizePlayer(raw, teamId, idx, prefix, warnings, onGenerated, farm = DEFAULT_FARM_NAME) {
    const name = String(raw?.name ?? "").trim() || `\u0418\u0433\u0440\u043E\u043A ${idx + 1}`;
    const posKey = String(raw?.position ?? raw?.pos ?? "C").trim().toUpperCase();
    let position = POS_MAP[posKey];
    if (!position) {
      warnings.push(`\u0418\u0433\u0440\u043E\u043A \xAB${name}\xBB: \u043D\u0435\u0438\u0437\u0432\u0435\u0441\u0442\u043D\u0430\u044F \u043F\u043E\u0437\u0438\u0446\u0438\u044F \xAB${raw?.position}\xBB, \u043F\u043E\u0441\u0442\u0430\u0432\u043B\u0435\u043D\u0430 \u0426`);
      position = "C";
    }
    const age = Math.round(clampNum(raw?.age, 26, 18, 45));
    const explicitOvr = typeof raw?.overall === "number" ? clampNum(raw.overall, 0, 1, 99) : 0;
    let skills = {};
    if (raw?.skills && typeof raw.skills === "object") {
      for (const k of Object.keys(raw.skills)) {
        const v = num(raw.skills[k], NaN);
        if (Number.isFinite(v)) skills[k] = Math.round(clampNum(v, 65, 1, 99));
      }
      if (!Object.keys(skills).length) skills = deriveSkills(position, explicitOvr || 65, hashStr2(name));
    } else {
      skills = deriveSkills(position, explicitOvr || 65, hashStr2(name));
    }
    const id = String(raw?.id ?? `${prefix}-p${idx + 1}`);
    const rawLeague = String(raw?.league ?? raw?.status ?? "").trim().toLowerCase();
    const inVhl = !!teamId && (raw?.inVhl === true || raw?.vhl === true || raw?.farm === true || rawLeague === "\u0432\u0445\u043B" || rawLeague === "vhl" || rawLeague === "farm" || rawLeague === "\u0444\u0430\u0440\u043C" || rawLeague === farm.toLowerCase());
    const explicitNmc = typeof raw?.nmc === "boolean" ? raw.nmc : typeof raw?.contract?.nmc === "boolean" ? raw.contract.nmc : void 0;
    const rawContractType = String(raw?.contract?.type ?? raw?.contractType ?? "").trim().toLowerCase();
    const explicitTwoWay = typeof raw?.contract?.twoWay === "boolean" ? raw.contract.twoWay : typeof raw?.twoWay === "boolean" ? raw.twoWay : rawContractType ? rawContractType.includes("two") || rawContractType.includes("2") || rawContractType.includes("\u0434\u0432\u0443") || rawContractType.includes("\u0432\u0445\u043B") || rawContractType.includes("vhl") ? true : rawContractType.includes("one") || rawContractType.includes("1") || rawContractType.includes("\u043E\u0434\u043D\u043E") ? false : void 0 : void 0;
    const parsedSalary = Math.max(0, Math.round(num(raw?.contract?.salary ?? raw?.salary, 0)));
    const parsedSigningBonus = Math.max(0, Math.round(num(raw?.contract?.signingBonus ?? raw?.signingBonus, 0)));
    const parsedBonuses = sanitizeBonuses(raw?.contract?.bonuses ?? raw?.bonuses).filter((b) => bonusKindsFor({ position }).includes(b.kind));
    const inferredTwoWay = explicitTwoWay !== void 0 ? explicitTwoWay : age <= 22 || inVhl && (parsedSalary === 0 || parsedSalary <= 25e6) ? true : void 0;
    const face = normalizeFaceUrl(raw?.face ?? raw?.photo ?? raw?.image ?? raw?.avatar);
    let preferences;
    if (raw?.preferences && typeof raw.preferences === "object") {
      const rp = raw.preferences;
      const pref = {};
      if (rp.priority === "money" || rp.priority === "winning" || rp.priority === "role") pref.priority = rp.priority;
      if (Array.isArray(rp.preferredTeams)) {
        const list = rp.preferredTeams.filter((x) => typeof x === "string" && x.trim().length > 0).map((x) => x.trim());
        if (list.length) pref.preferredTeams = list;
      }
      if (Array.isArray(rp.avoidTeams)) {
        const list = rp.avoidTeams.filter((x) => typeof x === "string" && x.trim().length > 0).map((x) => x.trim());
        if (list.length) pref.avoidTeams = list;
      }
      if (typeof rp.prefersContender === "boolean") pref.prefersContender = rp.prefersContender;
      if (typeof rp.prefersBigMarket === "boolean") pref.prefersBigMarket = rp.prefersBigMarket;
      if (typeof rp.demandMult === "number" && Number.isFinite(rp.demandMult)) pref.demandMult = clampNum(rp.demandMult, 1, 0.7, 1.4);
      if (typeof rp.note === "string" && rp.note.trim()) pref.note = rp.note.trim();
      if (Object.keys(pref).length > 0) preferences = pref;
    }
    const player = {
      id,
      name,
      position,
      age,
      height: Math.round(clampNum(raw?.height, position === "G" ? 186 : 185, 160, 210)),
      weight: Math.round(clampNum(raw?.weight, 88, 60, 120)),
      number: Math.round(num(raw?.number, idx + 1)),
      country: String(raw?.country ?? raw?.nationality ?? "\u2014"),
      hand: String(raw?.hand ?? raw?.catch ?? "L").toUpperCase().startsWith("R") ? "R" : "L",
      ...face ? { face } : {},
      overall: 0,
      potential: Math.round(clampNum(raw?.potential, 0, 1, 99)),
      skills,
      contract: {
        salary: parsedSalary,
        years: Math.round(clampNum(raw?.contract?.years ?? raw?.years, 0, 0, 6)),
        ...inferredTwoWay !== void 0 ? { twoWay: inferredTwoWay } : {},
        ...parsedSigningBonus > 0 ? { signingBonus: parsedSigningBonus } : {},
        ...parsedBonuses.length > 0 ? { bonuses: parsedBonuses } : {}
      },
      ...inVhl ? { inVhl: true } : {},
      ...explicitNmc !== void 0 ? { nmc: explicitNmc } : {},
      ...preferences ? { preferences } : {},
      injury: normalizeInjury(raw?.injury),
      morale: Math.round(clampNum(raw?.morale, 72, 20, 99)),
      teamId,
      stats: emptyStats(),
      history: []
    };
    player.overall = computeOverall(player);
    if (!player.potential) player.potential = age <= 25 ? Math.min(99, Math.max(player.overall, player.overall + Math.round((26 - age) * 1.6))) : player.overall;
    if (isYouthPlayer(player)) player.trainingPlan = recommendYouthPlan(player);
    if (teamId && (!player.contract.salary || !player.contract.years)) {
      const g = generateContract(player);
      if (!player.contract.salary) player.contract.salary = g.salary;
      if (!player.contract.years) player.contract.years = g.years;
      onGenerated?.({ salary: player.contract.salary, years: player.contract.years });
    }
    return player;
  }
  var WEST_DIVISIONS = ["\u0431\u043E\u0431\u0440\u043E\u0432", "\u0442\u0430\u0440\u0430\u0441\u043E\u0432", "bobrov", "tarasov"];
  var EAST_DIVISIONS = ["\u0445\u0430\u0440\u043B\u0430\u043C\u043E\u0432", "\u0447\u0435\u0440\u043D\u044B\u0448\u0451\u0432", "\u0447\u0435\u0440\u043D\u044B\u0448\u0435\u0432", "kharlamov", "chernyshev", "chernyshov"];
  function detectConference(raw, division) {
    const s = String(raw ?? "").trim().toLowerCase();
    if (s.includes("\u0432\u043E\u0441\u0442") || s.includes("east") || s === "e" || s === "\u0432") return "\u0412\u043E\u0441\u0442\u043E\u043A";
    if (s.includes("\u0437\u0430\u043F") || s.includes("west") || s === "w" || s === "\u0437") return "\u0417\u0430\u043F\u0430\u0434";
    const d = String(division ?? "").trim().toLowerCase();
    if (d) {
      if (EAST_DIVISIONS.some((x) => d.includes(x))) return "\u0412\u043E\u0441\u0442\u043E\u043A";
      if (WEST_DIVISIONS.some((x) => d.includes(x))) return "\u0417\u0430\u043F\u0430\u0434";
    }
    return null;
  }
  function normalizeRoster(json) {
    const warnings = [];
    const root = json;
    if (!root || typeof root !== "object" || Array.isArray(root)) throw new Error('\u0424\u0430\u0439\u043B \u0434\u043E\u043B\u0436\u0435\u043D \u0431\u044B\u0442\u044C JSON-\u043E\u0431\u044A\u0435\u043A\u0442\u043E\u043C \u0441 \u043F\u043E\u043B\u0435\u043C "teams"');
    const rawTeams = Array.isArray(root.teams) ? root.teams : [];
    if (rawTeams.length < 2) throw new Error('\u0412 \u0444\u0430\u0439\u043B\u0435 \u0434\u043E\u043B\u0436\u043D\u043E \u0431\u044B\u0442\u044C \u043A\u0430\u043A \u043C\u0438\u043D\u0438\u043C\u0443\u043C \u0434\u0432\u0435 \u043A\u043E\u043C\u0430\u043D\u0434\u044B \u0432 \u043C\u0430\u0441\u0441\u0438\u0432\u0435 "teams"');
    const league = root.league ?? {};
    const farmRaw = league.farm ?? league.farmLeague ?? league.farmName ?? league.secondLeague ?? root.farmLeague ?? root.farm;
    const farmName = String((farmRaw && typeof farmRaw === "object" ? farmRaw.name : farmRaw) ?? "").trim().slice(0, 40);
    if (!farmName) warnings.push(`\u041D\u0435 \u0443\u043A\u0430\u0437\u0430\u043D\u043E \u043D\u0430\u0437\u0432\u0430\u043D\u0438\u0435 \u0432\u0442\u043E\u0440\u043E\u0439 (\u0444\u0430\u0440\u043C) \u043B\u0438\u0433\u0438 \u2014 \u0434\u043E\u0431\u0430\u0432\u044C\u0442\u0435 \u0432 roster.json "league": { "farm": "\u2026" }. \u041F\u043E\u043A\u0430 \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u0443\u0435\u0442\u0441\u044F \xAB${DEFAULT_FARM_NAME}\xBB`);
    const farm = farmName || DEFAULT_FARM_NAME;
    const foreignLimit = Math.round(clampNum(league.foreignLimit ?? root.foreignLimit, DEFAULT_FOREIGN_LIMIT, 0, 25));
    const players = {};
    const teams = [];
    const filled = [];
    const seenIds = /* @__PURE__ */ new Set();
    const detected = rawTeams.map((t) => detectConference(t?.conference ?? t?.conf ?? t?.["\u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u044F"], t?.division ?? t?.["\u0434\u0438\u0432\u0438\u0437\u0438\u043E\u043D"]));
    let west = detected.filter((c) => c === "\u0417\u0430\u043F\u0430\u0434").length;
    let east = detected.filter((c) => c === "\u0412\u043E\u0441\u0442\u043E\u043A").length;
    const conferences = detected.map((c, i) => {
      if (c) return c;
      const given = rawTeams[i]?.conference ?? rawTeams[i]?.conf;
      const pick = west <= east ? "\u0417\u0430\u043F\u0430\u0434" : "\u0412\u043E\u0441\u0442\u043E\u043A";
      if (pick === "\u0417\u0430\u043F\u0430\u0434") west++;
      else east++;
      const tn = String(rawTeams[i]?.name ?? `\u041A\u043E\u043C\u0430\u043D\u0434\u0430 ${i + 1}`);
      warnings.push(given != null && String(given).trim() ? `\xAB${tn}\xBB: \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u044F \xAB${given}\xBB \u043D\u0435 \u0440\u0430\u0441\u043F\u043E\u0437\u043D\u0430\u043D\u0430 (\u043D\u0443\u0436\u043D\u043E \xAB\u0417\u0430\u043F\u0430\u0434\xBB \u0438\u043B\u0438 \xAB\u0412\u043E\u0441\u0442\u043E\u043A\xBB) \u2014 \u043A\u043E\u043C\u0430\u043D\u0434\u0430 \u043E\u0442\u043D\u0435\u0441\u0435\u043D\u0430 \u043A \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438 \xAB${pick}\xBB` : `\xAB${tn}\xBB: \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u044F \u043D\u0435 \u0443\u043A\u0430\u0437\u0430\u043D\u0430 \u2014 \u043A\u043E\u043C\u0430\u043D\u0434\u0430 \u043E\u0442\u043D\u0435\u0441\u0435\u043D\u0430 \u043A \u043A\u043E\u043D\u0444\u0435\u0440\u0435\u043D\u0446\u0438\u0438 \xAB${pick}\xBB`);
      return pick;
    });
    rawTeams.forEach((t, i) => {
      const name = String(t?.name ?? `\u041A\u043E\u043C\u0430\u043D\u0434\u0430 ${i + 1}`).trim();
      let id = String(t?.id ?? slug(name));
      while (seenIds.has(id)) id = id + "-2";
      seenIds.add(id);
      const rawPlayers = Array.isArray(t?.players) ? t.players : [];
      const ids = [];
      rawPlayers.forEach((p, j) => {
        const pl = normalizePlayer(p, id, j, id, warnings, (c) => filled.push({ team: i, player: j, contract: c }), farm);
        let pid = pl.id;
        let k = 2;
        while (players[pid]) pid = `${pl.id}-${k++}`;
        pl.id = pid;
        players[pid] = pl;
        ids.push(pid);
      });
      if (rawPlayers.length < 15) warnings.push(`\xAB${name}\xBB: \u0432\u0441\u0435\u0433\u043E ${rawPlayers.length} \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u2014 \u0440\u0435\u043A\u043E\u043C\u0435\u043D\u0434\u0443\u0435\u0442\u0441\u044F 20\u201328 (12 \u043D\u0430\u043F\u0430\u0434\u0430\u044E\u0449\u0438\u0445, 6\u20138 \u0437\u0430\u0449\u0438\u0442\u043D\u0438\u043A\u043E\u0432, 2 \u0432\u0440\u0430\u0442\u0430\u0440\u044F)`);
      const short = String(t?.short ?? SHORT_MAP[name] ?? name.replace(/[^\p{L}\p{N}]/gu, "").slice(0, 3).toUpperCase());
      const officialColors = getOfficialClubPalette({ id, name, short });
      const rawLogo = typeof t?.logo === "string" && t.logo.trim() ? t.logo.trim() : void 0;
      const team = {
        id,
        name,
        short,
        city: String(t?.city ?? ""),
        conference: conferences[i],
        division: String(t?.division ?? ""),
        primaryColor: String(t?.primaryColor ?? t?.color ?? officialColors?.primaryColor ?? PALETTE[i % PALETTE.length]),
        secondaryColor: String(t?.secondaryColor ?? officialColors?.secondaryColor ?? "#FFFFFF"),
        ...rawLogo ? { logo: rawLogo } : {},
        uniforms: parseUniforms(t?.uniforms, (message) => warnings.push(`\xAB${name}\xBB: ${message}`)),
        budget: Math.max(0, num(t?.budget, DEFAULT_BUDGET)),
        ...(() => {
          const fin = t?.financials && typeof t.financials === "object" ? t.financials : void 0;
          const primaryKeys = [
            "salaryBudget",
            "playerBudget",
            "playersBudget",
            "playerSalaryBudget",
            "budgetPlayers",
            "payrollLimit",
            "wageBudget",
            "salary_budget",
            "player_budget",
            "players_budget",
            "budget_players",
            "payroll_limit",
            "wage_budget"
          ];
          const fallbackKeys = ["salaryCap", "playerSalaryCap", "salaryLimit", "salary_cap", "salary_limit"];
          const toNum = (v) => typeof v === "number" ? v : typeof v === "string" && v.trim() ? Number(v.trim()) : NaN;
          const pick = (obj, keys) => {
            if (!obj) return NaN;
            for (const k of keys) {
              const n = toNum(obj[k]);
              if (Number.isFinite(n) && n > 0) return n;
            }
            return NaN;
          };
          const parsed = [pick(t, primaryKeys), pick(fin, primaryKeys), pick(t, fallbackKeys), pick(fin, fallbackKeys)].find((n) => Number.isFinite(n) && n > 0) ?? NaN;
          return Number.isFinite(parsed) && parsed > 0 ? { salaryCap: Math.round(parsed) } : {};
        })(),
        players: ids,
        lineup: emptyLineup(),
        record: emptyRecord(),
        seed: null,
        deadCap: 0,
        capViolationDays: 0,
        capViolationGames: 0,
        capFinesTotal: 0,
        tactics: defaultTactics(),
        facilities: defaultFacilities(Math.max(0, num(t?.budget, 15e8)))
      };
      if (Array.isArray(t?.coaches)) team.coaches = t.coaches;
      ensureTeamManagement(team);
      const hasExplicitNmc = ids.some((pid) => players[pid]?.nmc !== void 0);
      if (!hasExplicitNmc) {
        const vetStar = ids.map((pid) => players[pid]).filter((p) => p && !p.inVhl && p.age >= 29 && p.overall >= 84 && p.contract.years >= 2).sort((a, b) => b.overall - a.overall)[0];
        if (vetStar) vetStar.nmc = true;
      }
      if (typeof t?.captainId === "string" && ids.includes(t.captainId)) team.captainId = t.captainId;
      if (Array.isArray(t?.assistantIds)) team.assistantIds = t.assistantIds.filter((x) => typeof x === "string" && ids.includes(x)).slice(0, 2);
      rawPlayers.forEach((rp, j) => {
        const pid = ids[j];
        const role = String(rp?.role ?? rp?.captain ?? "").trim().toUpperCase();
        if ((role === "C" || role === "\u041A" || rp?.captain === true) && !team.captainId) team.captainId = pid;
        else if (role === "A" || role === "\u0410") {
          team.assistantIds ?? (team.assistantIds = []);
          if (team.assistantIds.length < 2 && !team.assistantIds.includes(pid)) team.assistantIds.push(pid);
        }
      });
      ensureCaptains(team, players);
      team.lineup = autoLineup(ids, players, { foreignLimit: teamForeignLimit(team, foreignLimit) });
      teams.push(team);
    });
    const fas = [];
    const rawFA = Array.isArray(root.freeAgents) ? root.freeAgents : [];
    rawFA.forEach((p, j) => {
      const pl = normalizePlayer(p, null, j, "fa", warnings);
      let pid = pl.id;
      let k = 2;
      while (players[pid]) pid = `${pl.id}-${k++}`;
      pl.id = pid;
      pl.contract = { salary: 0, years: 0 };
      players[pid] = pl;
      fas.push(pid);
    });
    const freeCoaches = parseFreeCoaches(root, teams, warnings);
    const noGoalies = teams.filter((t) => t.players.filter((id) => isGoalie(players[id])).length === 0);
    if (noGoalies.length) warnings.push(`\u041D\u0435\u0442 \u0432\u0440\u0430\u0442\u0430\u0440\u0435\u0439: ${noGoalies.map((t) => t.name).join(", ")} \u2014 \u0432 \u043C\u0430\u0442\u0447\u0430\u0445 \u0431\u0443\u0434\u0435\u0442 \u0438\u0433\u0440\u0430\u0442\u044C \xAB\u0437\u0430\u043C\u0435\u043D\u0430\xBB (\u0440\u0435\u0439\u0442\u0438\u043D\u0433 55)`);
    const optNum = (...vals) => {
      for (const v of vals) {
        const n = typeof v === "number" ? v : typeof v === "string" && v.trim() ? Number(v.trim()) : NaN;
        if (Number.isFinite(n) && n >= 0) return n;
      }
      return void 0;
    };
    const salaryFloorRaw = optNum(league.salaryFloor, league.salary_floor, root.salaryFloor, root.salary_floor);
    const minSalaryRaw = optNum(league.minSalary, league.min_salary, league.minPlayerSalary, root.minSalary, root.min_salary);
    const minSalaryU21Raw = optNum(league.minSalaryU21, league.min_salary_u21, league.minYouthSalary, root.minSalaryU21);
    const maxSalaryRaw = optNum(league.maxSalary, league.max_salary, league.maxPlayerSalary, root.maxSalary, root.max_salary);
    const maxBonusShareRaw = optNum(league.maxBonusShare, league.max_bonus_share, root.maxBonusShare);
    const maxSigningShareRaw = optNum(league.maxSigningShare, league.max_signing_share, root.maxSigningShare);
    const commercialPoolRaw = optNum(league.commercialPool, league.commercial_pool, root.commercialPool);
    const bonusCapExemptShareRaw = optNum(league.bonusCapExemptShare, league.bonus_cap_exempt_share, root.bonusCapExemptShare);
    const salaryFloor = salaryFloorRaw !== void 0 && salaryFloorRaw > 0 ? Math.round(salaryFloorRaw) : void 0;
    const minSalary = minSalaryRaw !== void 0 && minSalaryRaw > 0 ? Math.round(minSalaryRaw) : void 0;
    const minSalaryU21 = minSalaryU21Raw !== void 0 && minSalaryU21Raw > 0 ? Math.round(minSalaryU21Raw) : void 0;
    const maxSalary = maxSalaryRaw !== void 0 && maxSalaryRaw > 0 ? Math.round(maxSalaryRaw) : void 0;
    const maxBonusShare = maxBonusShareRaw !== void 0 && maxBonusShareRaw > 0 && maxBonusShareRaw <= 5 ? maxBonusShareRaw : void 0;
    const maxSigningShare = maxSigningShareRaw !== void 0 && maxSigningShareRaw > 0 && maxSigningShareRaw <= 5 ? maxSigningShareRaw : void 0;
    const commercialPool = commercialPoolRaw !== void 0 && commercialPoolRaw >= 0 ? Math.round(commercialPoolRaw) : void 0;
    const bonusCapExemptShare = bonusCapExemptShareRaw !== void 0 && bonusCapExemptShareRaw >= 0 && bonusCapExemptShareRaw <= 1 ? bonusCapExemptShareRaw : void 0;
    if (minSalary !== void 0 || minSalaryU21 !== void 0 || maxSalary !== void 0) {
      let below = 0, above = 0;
      for (const t of teams) for (const pid of t.players) {
        const pl = players[pid];
        if (!pl || pl.contract.salary <= 0) continue;
        const lo = pl.age <= 21 && minSalaryU21 !== void 0 ? minSalaryU21 : minSalary;
        if (lo !== void 0 && pl.contract.salary < lo) below++;
        if (maxSalary !== void 0 && pl.contract.salary > maxSalary) above++;
      }
      if (below > 0) warnings.push(`\u041A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u044B: ${below} \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0438\u043C\u0435\u044E\u0442 \u043E\u043A\u043B\u0430\u0434 \u043D\u0438\u0436\u0435 \u043C\u0438\u043D\u0438\u043C\u0430\u043B\u044C\u043D\u043E\u0439 \u0437\u0430\u0440\u043F\u043B\u0430\u0442\u044B \u043B\u0438\u0433\u0438`);
      if (above > 0) warnings.push(`\u041A\u043E\u043D\u0442\u0440\u0430\u043A\u0442\u044B: ${above} \u0438\u0433\u0440\u043E\u043A\u043E\u0432 \u0438\u043C\u0435\u044E\u0442 \u043E\u043A\u043B\u0430\u0434 \u0432\u044B\u0448\u0435 \u043C\u0430\u043A\u0441\u0438\u043C\u0430\u043B\u044C\u043D\u043E\u0439 \u0437\u0430\u0440\u043F\u043B\u0430\u0442\u044B \u043B\u0438\u0433\u0438`);
    }
    return {
      leagueName: String(league.name ?? root.name ?? "").trim() || DEFAULT_LEAGUE_NAME,
      farmName: farm,
      season: String(league.season ?? root.season ?? "2025/26"),
      gamesPerTeam: Math.round(clampNum(league.gamesPerTeam ?? root.gamesPerTeam, DEFAULT_GAMES, 2, 120)),
      salaryCap: Math.max(1, num(league.salaryCap ?? root.salaryCap, DEFAULT_CAP)),
      ...salaryFloor !== void 0 ? { salaryFloor } : {},
      ...minSalary !== void 0 ? { minSalary } : {},
      ...minSalaryU21 !== void 0 ? { minSalaryU21 } : {},
      ...maxSalary !== void 0 ? { maxSalary } : {},
      ...maxBonusShare !== void 0 ? { maxBonusShare } : {},
      ...maxSigningShare !== void 0 ? { maxSigningShare } : {},
      ...commercialPool !== void 0 ? { commercialPool } : {},
      ...bonusCapExemptShare !== void 0 ? { bonusCapExemptShare } : {},
      foreignLimit,
      teams,
      players,
      freeAgents: fas,
      ...freeCoaches ? { freeCoaches } : {},
      warnings,
      raw: root,
      filled
    };
  }
  var COACH_ROLE_ALIASES = {
    head: "head",
    "head coach": "head",
    hc: "head",
    "\u0433\u043B\u0430\u0432\u043D\u044B\u0439": "head",
    "\u0433\u043B\u0430\u0432\u043D\u044B\u0439 \u0442\u0440\u0435\u043D\u0435\u0440": "head",
    "\u0433\u0442": "head",
    assistant: "assistant",
    "assistant coach": "assistant",
    ac: "assistant",
    "\u0430\u0441\u0441\u0438\u0441\u0442\u0435\u043D\u0442": "assistant",
    "\u043F\u043E\u043C\u043E\u0449\u043D\u0438\u043A": "assistant"
  };
  function parseFreeCoaches(root, teams, warnings) {
    const raw = root?.freeCoaches ?? root?.coachMarket;
    if (raw === void 0) return void 0;
    if (!Array.isArray(raw)) {
      warnings.push("freeCoaches \u0434\u043E\u043B\u0436\u0435\u043D \u0431\u044B\u0442\u044C \u043C\u0430\u0441\u0441\u0438\u0432\u043E\u043C \u2014 \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u0443\u0435\u0442\u0441\u044F \u0432\u0441\u0442\u0440\u043E\u0435\u043D\u043D\u044B\u0439 \u0441\u043F\u0438\u0441\u043E\u043A \u0441\u0432\u043E\u0431\u043E\u0434\u043D\u044B\u0445 \u0442\u0440\u0435\u043D\u0435\u0440\u043E\u0432");
      return void 0;
    }
    const key = (n) => n.toLowerCase().replace(/ё/g, "\u0435").replace(/\s+/g, " ").trim();
    const employed = /* @__PURE__ */ new Map();
    for (const t of teams) for (const c of t.coaches ?? []) employed.set(key(c.name), t.name);
    const ids = /* @__PURE__ */ new Set(), names = /* @__PURE__ */ new Set(), out = [];
    raw.forEach((r, j) => {
      const name = typeof r?.name === "string" ? r.name.trim() : "";
      if (!name) {
        warnings.push(`freeCoaches[${j}]: \u043D\u0435\u0442 \u0438\u043C\u0435\u043D\u0438 \u2014 \u0437\u0430\u043F\u0438\u0441\u044C \u043F\u0440\u043E\u043F\u0443\u0449\u0435\u043D\u0430`);
        return;
      }
      const role = COACH_ROLE_ALIASES[String(r?.role ?? "head").trim().toLowerCase()] ?? "head";
      const c = normalizeCoach({ ...r, role }, makeCoach(`free-coach-${j + 1}`, name, role, "balanced"));
      c.role = role;
      if (names.has(key(c.name))) {
        warnings.push(`freeCoaches: ${c.name} \u0443\u043A\u0430\u0437\u0430\u043D \u0434\u0432\u0430\u0436\u0434\u044B \u2014 \u043E\u0441\u0442\u0430\u0432\u043B\u0435\u043D\u0430 \u043F\u0435\u0440\u0432\u0430\u044F \u0437\u0430\u043F\u0438\u0441\u044C`);
        return;
      }
      const club = employed.get(key(c.name));
      if (club) {
        warnings.push(`freeCoaches: ${c.name} \u0443\u0436\u0435 \u0432 \u0448\u0442\u0430\u0431\u0435 \u043A\u043B\u0443\u0431\u0430 ${club} \u2014 \u043D\u0430 \u0440\u044B\u043D\u043E\u043A \u043D\u0435 \u0432\u044B\u0441\u0442\u0430\u0432\u043B\u0435\u043D`);
        return;
      }
      let id = c.id, k = 2;
      while (ids.has(id)) id = `${c.id}-${k++}`;
      c.id = id;
      ids.add(id);
      names.add(key(c.name));
      out.push(c);
    });
    return out;
  }
  function parseRosterText(text) {
    let json;
    try {
      json = JSON.parse(text);
    } catch (e) {
      throw new Error("\u041E\u0448\u0438\u0431\u043A\u0430 \u0440\u0430\u0437\u0431\u043E\u0440\u0430 JSON: " + e.message);
    }
    return normalizeRoster(json);
  }

  // src/game/mods.ts
  var MODS_ROOT = "./mods";
  var LEGACY_MOD_ID = "KHL_2627";
  var modBase = (id) => `${MODS_ROOT}/${encodeURIComponent(id)}`;
  var DEFAULT_MOD_REF = { id: LEGACY_MOD_ID, name: "\u041B\u0438\u0433\u0430 2026/27", base: modBase(LEGACY_MOD_ID), roster: `${modBase(LEGACY_MOD_ID)}/roster.json` };
  function modUrl(base, rel) {
    const s = rel.trim();
    if (!s || /^[a-z][a-z0-9+.-]*:/i.test(s) || s.startsWith("/")) return s;
    const clean = s.replace(/^(\.\/)+/, "");
    return base === "." || base === "" ? `./${clean}` : `${base.replace(/\/+$/, "")}/${clean}`;
  }
  function rebaseRosterAssets(r, base) {
    const fix = (v) => v && !/^data:/i.test(v) ? modUrl(base, v) : v;
    for (const t of r.teams) {
      if (t.logo) t.logo = fix(t.logo);
      for (const c of t.coaches ?? []) if (c.face) c.face = fix(c.face);
    }
    for (const p of Object.values(r.players)) if (p.face) p.face = fix(p.face);
    for (const c of r.freeCoaches ?? []) if (c.face) c.face = fix(c.face);
  }

  // src/game/zip.ts
  var TextDecoder = class {
    constructor(..._a) {
    }
    decode(_b) {
      throw new Error("TextDecoder unavailable in Godot");
    }
  };
  var cp866 = null;
  try {
    cp866 = new TextDecoder("ibm866");
  } catch {
  }
  var utf8 = new TextDecoder("utf-8", { fatal: true });
  function zipSegments(name) {
    const parts = name.split("/").filter((x) => x && x !== ".");
    if (!parts.length || parts.some((x) => x === ".." || /^[a-z]:$/i.test(x))) return null;
    if (parts[0] === "__MACOSX" || parts.some((x) => x === ".DS_Store" || x === "Thumbs.db")) return null;
    return parts;
  }
  function safeFolderName(name) {
    const s = String(name).replace(/[<>:"/\\|?*\u0000-\u001f%#]/g, "_").replace(/^[\s.]+|[\s.]+$/g, "").slice(0, 80);
    return /^(con|prn|aux|nul|com\d|lpt\d)$/i.test(s) || !s ? "mod" : s;
  }
  function modsInZip(entries, archiveName) {
    const files = [];
    for (const e of entries) {
      if (e.dir) continue;
      const seg = zipSegments(e.name);
      if (seg) files.push({ e, seg });
    }
    const isRoot = (f) => /^(roster|mod)\.json$/i.test(f.seg[f.seg.length - 1]);
    let roots = [...new Set(files.filter(isRoot).map((f) => f.seg.slice(0, -1).join("/")))].sort((a, b) => a.length - b.length);
    roots = roots.filter((r, i) => !roots.slice(0, i).some((o) => o === "" || r.startsWith(o + "/")));
    if (!roots.length) throw new Error("\u0412 \u0430\u0440\u0445\u0438\u0432\u0435 \u043D\u0435\u0442 roster.json \u2014 \u044D\u0442\u043E \u043D\u0435 \u043C\u043E\u0434 \u0438\u0433\u0440\u044B. \u041C\u043E\u0434 \u2014 \u043F\u0430\u043F\u043A\u0430 \u0441 roster.json (\u0438, \u043F\u043E \u0436\u0435\u043B\u0430\u043D\u0438\u044E, mod.json, schedule.json, logos/).");
    const base = String(archiveName || "mod").split(/[\\/]/).pop().replace(/\.zip$/i, "");
    const taken = /* @__PURE__ */ new Set();
    return roots.map((root) => {
      const rootSeg = root ? root.split("/") : [];
      let id = safeFolderName(rootSeg.length ? rootSeg[rootSeg.length - 1] : base);
      while (taken.has(id.toLowerCase())) id += "_2";
      taken.add(id.toLowerCase());
      const mine = files.filter((f) => f.seg.length > rootSeg.length && rootSeg.every((s, i) => f.seg[i] === s));
      return { id, files: mine.map((f) => ({ rel: f.seg.slice(rootSeg.length).join("/"), entry: f.e })) };
    });
  }

  // godot/runtime/mod-kernel.ts
  var str = (v) => typeof v === "string" && v.trim() ? v.trim() : void 0;
  function manifest(id, text) {
    let m = {};
    if (text !== null) {
      try {
        m = JSON.parse(text.replace(/^\ufeff/, ""));
      } catch {
        m = {};
      }
    }
    const base = modBase(id);
    const schedule = m?.schedule === null || m?.schedule === false ? null : str(m?.schedule) ?? "schedule.json";
    const cover = str(m?.cover) ?? str(m?.logo);
    const e = {
      id,
      base,
      name: str(m?.name) ?? id.replace(/_/g, " "),
      ...str(m?.description) ? { description: str(m?.description) } : {},
      ...str(m?.author) ? { author: str(m?.author) } : {},
      ...m?.version !== void 0 && m?.version !== null && String(m.version).trim() ? { version: String(m.version).trim() } : {},
      roster: str(m?.roster) ?? "roster.json",
      schedule,
      ...cover ? { cover: modUrl(base, cover) } : {}
    };
    return JSON.stringify(e);
  }
  function fetchLikeJson(text) {
    const t = text.trim();
    if (!t.startsWith("{") && !t.startsWith("[")) throw new Error("\u0444\u0430\u0439\u043B \u043D\u0435 \u043D\u0430\u0439\u0434\u0435\u043D (\u0441\u0435\u0440\u0432\u0435\u0440 \u0432\u0435\u0440\u043D\u0443\u043B \u043D\u0435 JSON)");
    try {
      return JSON.parse(t);
    } catch (e) {
      throw new Error("\u043E\u0448\u0438\u0431\u043A\u0430 \u0440\u0430\u0437\u0431\u043E\u0440\u0430 JSON: " + e.message);
    }
  }
  function seeded2(seed, fn) {
    const original = Math.random;
    let s = seed >>> 0 || 1;
    Math.random = () => {
      s = Math.imul(s, 1664525) + 1013904223 >>> 0;
      return s / 4294967296;
    };
    try {
      return fn();
    } finally {
      Math.random = original;
    }
  }
  function load(entryJson, rosterText, uniformsText, scheduleText, seed) {
    const m = JSON.parse(entryJson);
    return seeded2(seed, () => {
      const rosterUrl = modUrl(m.base, m.roster);
      let r;
      try {
        const t = rosterText.trim();
        if (!t.startsWith("{") && !t.startsWith("[")) throw new Error("\u0424\u0430\u0439\u043B \u043D\u0435 \u043F\u043E\u0445\u043E\u0436 \u043D\u0430 JSON (\u0432\u043E\u0437\u043C\u043E\u0436\u043D\u043E, \u0441\u0435\u0440\u0432\u0435\u0440 \u0432\u0435\u0440\u043D\u0443\u043B index.html \u0432\u043C\u0435\u0441\u0442\u043E roster.json)");
        r = parseRosterText(t);
        const uniformsUrl = modUrl(m.base, "uniforms.json");
        if (uniformsText !== null) {
          try {
            const text = uniformsText.trim();
            if (!/^<!doctype html|^<html/i.test(text)) applyUniformsFile(r.teams, JSON.parse(text), (message) => r.warnings.push(`uniforms.json: ${message}`));
          } catch (e) {
            r.warnings.push(`\u0424\u043E\u0440\u043C\u0430 ${uniformsUrl} \u043D\u0435 \u0437\u0430\u0433\u0440\u0443\u0436\u0435\u043D\u0430: ${e.message}. \u0418\u0441\u043F\u043E\u043B\u044C\u0437\u0443\u044E\u0442\u0441\u044F \u043F\u0440\u0435\u0436\u043D\u0438\u0435 \u043A\u043E\u043C\u043F\u043B\u0435\u043A\u0442\u044B`);
          }
        }
        rebaseRosterAssets(r, m.base);
      } catch (e) {
        throw new Error(`${rosterUrl}: ${e?.message ?? e}`);
      }
      if (m.schedule) {
        let json;
        try {
          json = scheduleText === null ? void 0 : fetchLikeJson(scheduleText);
        } catch {
          json = void 0;
        }
        const ev = json !== void 0 ? parseCalendarEvents(json, r.season) : { warnings: [], events: void 0 };
        r.warnings.push(...ev.warnings);
        if (ev.events) r.calendarEvents = { season: r.season, events: ev.events };
        const games = Array.isArray(json) ? json : json?.games;
        if (json !== void 0 && !(ev.events && (!Array.isArray(games) || !games.length))) {
          try {
            const sch = parseScheduleFile(json, r.teams.map((t) => t.id), r.season, 1);
            for (const e of ev.events ?? []) {
              if (e.type !== "break") continue;
              const a = scheduleDateToDay(e.from, r.season), b = scheduleDateToDay(e.to, r.season);
              const n = sch.days.slice(a, b + 1).reduce((k, d) => k + d.length, 0);
              if (n) sch.warnings.push(`\u041A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C: \u043D\u0430 \u043F\u0430\u0443\u0437\u0443 \xAB${e.title}\xBB (${e.from}\u2013${e.to}) \u043D\u0430\u0437\u043D\u0430\u0447\u0435\u043D\u043E \u043C\u0430\u0442\u0447\u0435\u0439: ${n}`);
            }
            r.schedule = { days: sch.days, nextId: sch.nextId };
            r.warnings.push(...sch.warnings);
            if (sch.gamesPerTeam !== null && sch.gamesPerTeam !== r.gamesPerTeam) {
              r.warnings.push(`\u041A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C: ${sch.gamesPerTeam} \u043C\u0430\u0442\u0447\u0435\u0439 \u043D\u0430 \u043A\u043B\u0443\u0431 (\u0432 \u0440\u043E\u0441\u0442\u0435\u0440\u0435 \u0443\u043A\u0430\u0437\u0430\u043D\u043E ${r.gamesPerTeam}) \u2014 \u0438\u0441\u043F\u043E\u043B\u044C\u0437\u0443\u0435\u0442\u0441\u044F \u043A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C`);
              r.gamesPerTeam = sch.gamesPerTeam;
            }
          } catch (e) {
            r.warnings.push(`\u041A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C ${m.schedule} \u043D\u0435 \u043F\u043E\u0434\u043E\u0448\u0451\u043B (${e.message}) \u2014 \u043A\u0430\u043B\u0435\u043D\u0434\u0430\u0440\u044C \u0441\u043E\u0441\u0442\u0430\u0432\u043B\u0435\u043D \u0430\u0432\u0442\u043E\u043C\u0430\u0442\u0438\u0447\u0435\u0441\u043A\u0438`);
          }
        }
      }
      r.mod = { id: m.id, name: m.name, base: m.base, roster: rosterUrl };
      const out = r;
      delete out.raw;
      delete out.filled;
      return JSON.stringify(out);
    });
  }
  function zipPlan(entriesJson, archiveName) {
    const names = JSON.parse(entriesJson);
    const entries = names.map((n) => ({ name: n.name, dir: n.dir, size: 0, read: async () => new Uint8Array() }));
    const packs = modsInZip(entries, archiveName);
    return JSON.stringify(packs.map((p) => ({ id: p.id, files: p.files.map((f) => ({ rel: f.rel, name: f.entry.name })) })));
  }
  function installedName(id, modJsonText) {
    if (modJsonText === null) return id;
    try {
      const m = JSON.parse(modJsonText.replace(/^\ufeff/, ""));
      if (m && typeof m.name === "string" && m.name.trim()) return m.name.trim();
    } catch {
    }
    return id;
  }
  return __toCommonJS(mod_kernel_exports);
})();
