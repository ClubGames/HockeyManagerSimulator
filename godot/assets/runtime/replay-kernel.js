"use strict";
var HockeyReplayKernel = (() => {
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
      for (let key2 of __getOwnPropNames(from))
        if (!__hasOwnProp.call(to, key2) && key2 !== except)
          __defProp(to, key2, { get: () => from[key2], enumerable: !(desc = __getOwnPropDesc(from, key2)) || desc.enumerable });
    }
    return to;
  };
  var __toCommonJS = (mod) => __copyProps(__defProp({}, "__esModule", { value: true }), mod);

  // godot/runtime/replay-kernel.ts
  var replay_kernel_exports = {};
  __export(replay_kernel_exports, {
    create: () => create
  });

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
  var clamp = (x, a, b) => Math.max(a, Math.min(b, x));
  var key = (t, x, y, h = 0) => ({ t, x, y, h });
  function samplePath(path, time, smooth = false) {
    if (!path.length) return { x: 50, y: 50, h: 0 };
    if (time <= path[0].t) return { ...path[0] };
    for (let i = 1; i < path.length; i++) {
      if (time > path[i].t) continue;
      const a = path[i - 1], b = path[i];
      let u = clamp((time - a.t) / (b.t - a.t || 1), 0, 1);
      if (smooth) u = u * u * (3 - 2 * u);
      return { x: a.x + (b.x - a.x) * u, y: a.y + (b.y - a.y) * u, h: a.h + (b.h - a.h) * u };
    }
    return { ...path[path.length - 1] };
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
    const sx = clamp(e.x === void 0 ? e.zone === "point" ? 65 : e.zone === "crease" ? 89 : 81 : side ? 100 - e.x : e.x, 5, 92);
    const sy = clamp(e.y ?? 50 + sign * 16, 6, 94);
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
    const scorer = [key(0, sx - (rush ? 32 : shot === "tip" || shot === "rebound" ? 3 : 9), sy + sign * (rush ? 13 : 6)), key(0.32, sx - (rush ? 15 : 4), sy - sign * 4), key(0.54, sx - 1.4, sy + (shot === "backhand" ? sign * 5 : 0)), key(release, sx, sy), key(1, Math.min(91, sx + 4), clamp(sy + sign * 10, 9, 91))];
    tracks.push({ id: e.player, side, keys: scorer });
    ids.slice(1).forEach((id, i) => {
      const hx = i === 0 ? shot === "tip" || shot === "rebound" ? 66 : sx - 8 : 64 + i * 3;
      const hy = i === 0 ? clamp(50 - sign * 27, 8, 92) : [22, 78, 42, 62, 50][i % 5];
      tracks.push({ id, side, keys: [key(0, hx - (rush ? 22 : 3), hy + sign * 4), key(0.32, hx, hy), key(0.54, hx + 1, hy + sign * 2), key(1, Math.min(88, hx + 10), hy - sign * 7)] });
    });
    defense.forEach((id, i) => {
      const ex = [sx - 2, 85, 78, 67, 81][i % 5], ey = [sy + sign * 7, 49, 27, 72, 65][i % 5];
      tracks.push({ id, side: other, keys: [key(0, clamp(ex - (rush ? 20 : 2), 12, 91), clamp(ey - sign * 9, 8, 92)), key(0.54, clamp(ex, 10, 91), clamp(ey, 8, 92)), key(1, clamp(ex + 3, 10, 91), clamp(ey - sign * 4, 8, 92))] });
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
          return key(t, t < release ? 90 : 90.8, clamp(y, 45.5, 54.5));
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
  var DOT_X = pctX(FACEOFF_SPOTS.end[0].x);
  var DOT_Y = pctY(FACEOFF_SPOTS.end[0].y);

  // godot/runtime/replay-kernel.ts
  function create(stateText, eventText, homeId, awayId) {
    const state = JSON.parse(stateText), e = JSON.parse(eventText);
    const home = state.teams?.[homeId], away = state.teams?.[awayId];
    if (!home || !away || !state.players || e?.type !== "goal" || e.team !== homeId && e.team !== awayId) return "null";
    return JSON.stringify(buildReplayClip(e, home, away, state.players));
  }
  return __toCommonJS(replay_kernel_exports);
})();
