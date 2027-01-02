"use strict";
var HockeyQuickPlayback = (() => {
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

  // godot/runtime/quick-playback.ts
  var quick_playback_exports = {};
  __export(quick_playback_exports, {
    prepare: () => prepare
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
      const u = clamp((time - a.t) / Math.max(1e-12, b.t - a.t), 0, 1);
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
        p.pos = { x: clamp(x + sign * (index === 0 ? 2 : index > 2 ? 17 : 9), 8, 92), y: clamp(y + [0, -19, 19, -12, 12, 0][index % 6], 8, 92), h: 0 };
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
      if (until > cursor) result.push({ start: cursor, end: until, duration: clamp((until - cursor) / 15, 1.2, 2.5), from: previous, to });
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

  // godot/runtime/quick-playback.ts
  function prepare(input, index) {
    const data = JSON.parse(input), events = data?.result?.events, home = data?.home, away = data?.away, players = data?.players;
    if (!Array.isArray(events) || events.length > 1e4 || !home?.id || !away?.id || home.id === away.id || !players || !Number.isInteger(index)) throw new Error("\u041D\u0435\u0442 \u0434\u0430\u043D\u043D\u044B\u0445 \u0434\u043B\u044F \u043F\u0440\u043E\u0441\u043C\u043E\u0442\u0440\u0430");
    const ranges = [];
    let first = -1;
    for (let i = 0; i < events.length; i++) {
      const e = events[i];
      if (e.type === "period_start") {
        if (first !== -1) throw new Error("\u041D\u0435\u0437\u0430\u0432\u0435\u0440\u0448\u0451\u043D\u043D\u044B\u0439 \u043E\u0442\u0440\u0435\u0437\u043E\u043A");
        first = i;
      }
      if (e.type === "period_end") {
        if (first < 0) throw new Error("\u041D\u0435\u0442 \u043D\u0430\u0447\u0430\u043B\u0430 \u043E\u0442\u0440\u0435\u0437\u043A\u0430");
        ranges.push({ start: first, end: i + 1 });
        first = -1;
      } else if (first < 0) throw new Error("\u0421\u043E\u0431\u044B\u0442\u0438\u0435 \u0432\u043D\u0435 \u043E\u0442\u0440\u0435\u0437\u043A\u0430");
    }
    if (first !== -1 || index < 0 || index >= ranges.length) throw new Error("\u041E\u0442\u0440\u0435\u0437\u043E\u043A \u043D\u0435\u0434\u043E\u0441\u0442\u0443\u043F\u0435\u043D");
    const range = ranges[index], block = events.slice(range.start, range.end), last = block[block.length - 1];
    const start = block[0].sec, end = last.sec, period = block[0].period;
    if (!Number.isFinite(start) || !Number.isFinite(end) || end < start || !Number.isInteger(period) || block.some((e) => e.period !== period)) throw new Error("\u041D\u0435\u043A\u043E\u0440\u0440\u0435\u043A\u0442\u043D\u044B\u0435 \u0441\u043E\u0431\u044B\u0442\u0438\u044F \u043E\u0442\u0440\u0435\u0437\u043A\u0430");
    const kind = data.result.so && period === data.result.periods ? "so" : period > 3 ? "ot" : "playing";
    const live = foldEvents(events.slice(0, range.start), home.id), before = [...live.score], shotsBefore = [...live.shotMap];
    const visible = () => JSON.parse(JSON.stringify({ score: live.score, shots: live.shots, xg: live.xg, dangerShots: live.dangerShots, hits: live.hits, pim: live.pim, ppGoals: live.ppGoals, ppChances: live.ppChances, periods: live.periods, goalies: live.goalies, penUntil: live.penUntil, box: live.box }));
    const liveBefore = visible(), liveAfter = [], shotsAfter = [];
    for (const event of block) {
      const n = live.shotMap.length;
      applyEvent(live, event, home.id);
      shotsAfter.push(live.shotMap.length > n ? live.shotMap[live.shotMap.length - 1] : null);
      liveAfter.push(visible());
    }
    const timeline = kind === "so" ? [] : buildRinkTimeline(block, home, away, players, start, end);
    return JSON.stringify({ count: ranges.length, index, start, end, before, kind, events: block, timeline, liveBefore, liveAfter, shotsBefore, shotsAfter, blockDuration: kind === "so" ? 0 : kind === "ot" ? 300 : 1200 });
  }
  return __toCommonJS(quick_playback_exports);
})();
