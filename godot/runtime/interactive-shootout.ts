// Isolated, unsaved stateful adapter for the original interactive rink.
import { autoLineup } from '../../src/game/ai';
import { emptyStats } from '../../src/game/defaults';
import { GameSim } from '../../src/game/engine';
import { PlayRink, NO_PAD, type PadState, type PlayOut } from '../../src/game/playRink';
import { endsSwitched } from '../../src/game/rinkGeometry';
import { EJECT_END } from '../../src/game/penalties';
import { soNext } from '../../src/game/shootout';
import { matchTeam } from '../../src/net/teamPack';
import type { NormalizedRoster } from '../../src/game/roster';
import type { Lineup, Player, Team } from '../../src/types';
import { resolveUniform } from '../../src/game/uniforms';
import { archivedGoalReplay, goalClipBounds, goalReplayIndex, goalReplayList, goalReplayWindow, keepGoalClips, type RecordedGoal } from './goal-replay-archive';
import type { TeamPack } from '../../src/net/wire';
import { outroSpecOf, type OutroInfo } from './outro-spec';

// Mirrors packTeam's synchronous match data; it intentionally omits fetching a logo and the
// network-only hash. matchTeam namespaces all ids, including when a club plays itself.
function pack(roster: NormalizedRoster, id: string): TeamPack {
  const t=roster.teams.find(x=>x.id===id);
  if(!t)throw new Error('Клуб не найден во встроенной лиге');
  const ids=t.players.filter(id=>roster.players[id]),P:Record<string,Player>={};
  for(const id of ids){
    const p=roster.players[id];
    P[id]={id:p.id,name:p.name,position:p.position,age:p.age,height:p.height,weight:p.weight,number:p.number,country:p.country,hand:p.hand,
      overall:p.overall,potential:p.potential,skills:{...p.skills},contract:{salary:0,years:1},injury:null,morale:70,teamId:p.teamId,stats:emptyStats(),history:[]};
  }
  return {mod:null,team:{id:t.id,name:t.name,short:t.short,city:t.city,primaryColor:t.primaryColor,secondaryColor:t.secondaryColor,uniforms:t.uniforms},players:ids.map(id=>P[id]),lineup:autoLineup(ids,P),hash:''};
}

// The controls past the six basic buttons (playInput.ts): the gamepad's NHL scheme and its extra buttons, which the
// keyboard and the touch screen have as well, the swiped deke, and the mouse aiming at a point of the 2D rink
// (aimPct, rink percent as drawn; fromPercent turns it into rink coordinates as framePad does). Only presses that are
// on are copied, so a pad without them is exactly the pad the parity runs feed.
const EXTRA_BUTTONS = ['nhl', 'poke', 'lift', 'pin', 'lb', 'vision', 'hustle', 'push', 'r3', 'fight', 'o', 'sq'] as const;
const DEKE_KINDS = ['side', 'toe', 'between', 'spin', 'fake'];
export function extraPad(raw: any, rink: PlayRink): Partial<PadState> {
  const out: Partial<PadState> = {};
  const bad = () => { throw new Error('Недопустимое управление'); };
  for (const k of EXTRA_BUTTONS) { if (raw[k] === undefined) continue; if (typeof raw[k] !== 'boolean') bad(); if (raw[k]) out[k] = true; }
  if (raw.dekeKind !== undefined && raw.dekeKind !== null) { if (!DEKE_KINDS.includes(raw.dekeKind)) bad(); out.dekeKind = raw.dekeKind; }
  if (raw.dekeSide !== undefined && raw.dekeSide !== null && raw.dekeSide !== 0) { if (raw.dekeSide !== 1 && raw.dekeSide !== -1) bad(); out.dekeSide = raw.dekeSide; }
  // the skill stick turned by a camera along the rink (PlayMatch framePad / screenToRink)
  for (const k of ['srx', 'sry'] as const) {
    if (raw[k] === undefined || raw[k] === null) continue;
    if (!Number.isFinite(raw[k]) || Math.abs(raw[k]) > 1.000001) bad();
    out[k] = Math.max(-1, Math.min(1, raw[k]));
  }
  if (raw.aimPct !== undefined && raw.aimPct !== null) {
    const a = raw.aimPct;
    if (!a || typeof a !== 'object' || !Number.isFinite(a.x) || !Number.isFinite(a.y) || a.x < 0 || a.x > 100 || a.y < 0 || a.y > 100) bad();
    out.aimAt = rink.fromPercent(a.x, a.y);
  }
  return out;
}

// Deliberately fixed to one physics step per call: the caller schedules 60 steps per
// second and must not feed wall-clock pauses or silently discard button edges.
export function create(rosterText: string, requestText: string, seed: number) {
  const roster = JSON.parse(rosterText) as NormalizedRoster, request = JSON.parse(requestText);
  if (!roster || !Array.isArray(roster.teams) || !roster.players || !request ||
      typeof request.mine !== 'string' || typeof request.theirs !== 'string' ||
      ![0, 1].includes(request.side) || !Number.isInteger(seed) || seed < 0 || seed > 0xffffffff ||
      !['rookie', 'pro', 'star'].includes(request.difficulty))
    throw new Error('Недопустимые параметры серии');
  const side = request.side as 0 | 1, mine = pack(roster, request.mine), theirs = pack(roster, request.theirs);
  const h = matchTeam(side === 0 ? mine : theirs, 0), a = matchTeam(side === 0 ? theirs : mine, 1);
  const players = { ...h.players, ...a.players };
  const sim = new GameSim({ id: h.team.id, lineup: h.lineup, name: h.team.name },
    { id: a.team.id, lineup: a.lineup, name: a.team.name }, players, false, null);
  const shooters = request.shooters ?? [];
  if (!Array.isArray(shooters) || shooters.length > 3 || new Set(shooters).size !== shooters.length ||
      shooters.some((id: unknown) => typeof id !== 'string' || !sim.shootoutCandidates(side).includes(`${side}~${id}`)))
    throw new Error('Недопустимые исполнители буллитов');
  if (shooters.length) sim.soOrder[side] = shooters.map((id: string) => `${side}~${id}`);
  const rink = new PlayRink({ home: h.team, away: a.team, players, lineups: [h.lineup, a.lineup],
    userSide: side, kind: 'so', periodMinutes: 20, seed, difficulty: request.difficulty, so: { order: sim.soOrders() } });
  const metadata = JSON.stringify({ home: h.team, away: a.team, players, kits: kitsOf(h.team as Team, a.team as Team) });
  function state(events: unknown[]) {
    return JSON.stringify({ tau: rink.tau, ended: rink.ended, frame: rink.frameAt(rink.tau),
      hud: rink.hud(), aim: rink.aimMarker(), shootout: rink.shootout, attempts: rink.soAttempts, events });
  }
  return {
    metadata: () => metadata,
    snapshot: () => state([]),
    tick: (padText: string) => {
      const raw = JSON.parse(padText);
      if (!raw || typeof raw !== 'object' || Array.isArray(raw) ||
          !Number.isFinite(raw.mx) || !Number.isFinite(raw.my) || Math.abs(raw.mx) > 1 || Math.abs(raw.my) > 1 ||
          (raw.sx !== undefined && (!Number.isFinite(raw.sx) || Math.abs(raw.sx) > 1)) ||
          (raw.sy !== undefined && (!Number.isFinite(raw.sy) || Math.abs(raw.sy) > 1)) ||
          ['sprint', 'shoot', 'deke'].some(k => typeof raw[k] !== 'boolean'))
        throw new Error('Недопустимое управление');
      // Top-view button and skill-stick controls; held button shots are released by changing shoot to false.
      const pad: PadState = { ...NO_PAD, mx: raw.mx, my: raw.my, sx: raw.sx ?? 0, sy: raw.sy ?? 0, sprint: raw.sprint, shoot: raw.shoot, deke: raw.deke, ...extraPad(raw, rink) };
      if (!rink.ended) rink.advance(1 / 60, pad);
      return state(rink.drain());
    },
  };
}

// Commands only request existing rink behaviour; they do not advance or drain its event queue.
function benchCommand(rink: PlayRink, side: 0 | 1, name: string) {
  if (!['change','changeF','changeD','timeout','pull','forecheck','breakout'].includes(name)) throw new Error('Неизвестная команда скамейки');
  if (name === 'forecheck') return JSON.stringify({ result:rink.cycleForecheck(side) });
  if (name === 'breakout') return JSON.stringify({ result:rink.cycleBreakout(side) });
  if (name === 'pull') {
    const on = !rink.pulled[side]; rink.setPulled(side, on);
    return JSON.stringify({ result:on ? 'pull' : 'return' });
  }
  if (name === 'timeout') {
    if (rink.timeoutNow()) { rink.endTimeout(); return JSON.stringify({ result:'skip' }); }
    return JSON.stringify({ result:rink.callTimeout(side) });
  }
  rink.requestChange(side, name === 'changeF' ? 'F' : name === 'changeD' ? 'D' : 'all');
  return JSON.stringify({ result:'queued' });
}
/** The last few play-by-play entries (liveShow's material: what happened before a stoppage, the goal's scorer). The
 * host keeps its own window and drops repeats; six covers any burst of one tick. */
function recentPlays(rink: PlayRink) {
  return rink.plays.slice(-6).map(p => ({ tau: p.tau, kind: p.kind, side: p.side, player: p.player ?? null, text: p.text }));
}
function benchState(rink: PlayRink, side: 0 | 1) {
  return { line:rink.lineOn(side), energy:rink.shiftEnergy(side), pulled:rink.pulled[side], forecheck:rink.forecheck[side], breakout:rink.breakout[side], timeout:rink.timeoutNow(), timeouts:rink.timeoutLeft };
}

// Preview only frames already recorded. PlayRink itself decides when a clip may
// be cached, so an early preview does not freeze the later celebration/tail.
function rinkGoalReplay(rink: PlayRink, period: number, goal: PlayRink['goalsFor'][number] | undefined) {
  if (!goal) return null;
  const clip = rink.goalClip(goal.tau);
  return { available:!!clip, period, scorer:goal.id, side:goal.side,
    clockRemaining:Math.max(0, rink.len - goal.clock), clip, ...goalClipBounds(clip) };
}
function currentGoalReplay(rink: PlayRink, period: number) {
  return rinkGoalReplay(rink, period, rink.goalsFor[rink.goalsFor.length - 1]);
}

/** A single, unsaved regulation period. It is not a full match or a career result. */
/** The clubs' captains in the roster (home, away). */
function captainsOf(roster: NormalizedRoster, home: string, away: string) {
  return [home, away].map(id => (roster.teams.find(t => t.id === id) as { captainId?: string | null } | undefined)?.captainId ?? null);
}
/** The 3D entrance (matchIntro.ts in LiveScene3D): everyone dressed, as PlayMatch's roster3d, and the captains. */
function introRosterOf(players: Record<string, Player>, lineups: Lineup[], captains: (string | null | undefined)[]) {
  const out: { id: string; side: 0 | 1; goalie: boolean; rating: number | null }[] = [], seen = new Set<string>();
  ([0, 1] as const).forEach((s) => {
    const L = lineups[s];
    const add = (id: string | null | undefined, goalie: boolean) => { if (id && !seen.has(id)) { seen.add(id); out.push({ id, side: s, goalie, rating: players[id]?.overall ?? null }); } };
    [...L.F.flat(), ...L.D.flat(), L.u20F, L.u20D, ...L.pp1, ...L.pp2, ...L.pk1, ...L.pk2].forEach((id) => add(id, false));
    add(L.starterG, true); add(L.backupG, true);
  });
  // (a club's people carry their side's prefix in a match between packs: matchTeam)
  const cap = (id: string | null | undefined, s: 0 | 1) => !id ? null : seen.has(id) ? id : seen.has(`${s}~${id}`) ? `${s}~${id}` : null;
  return JSON.stringify({ roster: out, captains: [cap(captains[0], 0), cap(captains[1], 1)] });
}

export function createPeriod(rosterText: string, requestText: string, seed: number) {
  const roster = JSON.parse(rosterText) as NormalizedRoster, request = JSON.parse(requestText);
  if (!roster || !Array.isArray(roster.teams) || !roster.players || !request ||
      typeof request.mine !== 'string' || typeof request.theirs !== 'string' ||
      ![0, 1].includes(request.side) || !Number.isInteger(seed) || seed < 0 || seed > 0xffffffff ||
      !['rookie', 'pro', 'star'].includes(request.difficulty) ||
      ![1, 3, 5, 8, 12, 20].includes(request.periodMinutes) ||
      !['period', 'real', 2, 4].includes(request.penaltyClock) || typeof request.autoSwitch !== 'boolean')
    throw new Error('Недопустимые параметры периода');
  const side = request.side as 0 | 1, mine = pack(roster, request.mine), theirs = pack(roster, request.theirs);
  const h = matchTeam(side === 0 ? mine : theirs, 0), a = matchTeam(side === 0 ? theirs : mine, 1);
  const players = { ...h.players, ...a.players };
  const rink = new PlayRink({ home: h.team, away: a.team, players, lineups: [h.lineup, a.lineup],
    userSide: side, kind: 'reg', period: 1, periodMinutes: request.periodMinutes, penaltyClock: request.penaltyClock,
    autoSwitch: request.autoSwitch, difficulty: request.difficulty, seed });
  const metadata = JSON.stringify({ home: h.team, away: a.team, players, userSide:side, kits: kitsOf(h.team as Team, a.team as Team) });
  function state(events: unknown[]) {
    return JSON.stringify({ tau: rink.tau, clock: rink.clock, length: rink.len, ended: rink.ended,
      score: rink.score, shots: rink.shots, hits: rink.hits, faceoffWins: rink.faceoffWins,
      men: rink.men(), boxed: rink.boxed(), frame: rink.frameAt(rink.tau), hud: rink.hud(), aim: rink.aimMarker(), bench:benchState(rink, side), plays: recentPlays(rink), events });
  }
  const introRoster = introRosterOf(players, [h.lineup, a.lineup], captainsOf(roster, side === 0 ? request.mine : request.theirs, side === 0 ? request.theirs : request.mine));
  return {
    metadata: () => metadata,
    introRoster: () => introRoster,
    snapshot: () => state([]),
    // The standalone period keeps its rink after the horn, unlike a full match.
    lastGoalReplay: () => JSON.stringify({ goal:currentGoalReplay(rink, 1) }),
    liveGoalCount: () => JSON.stringify(goalReplayWindow(rink.goalsFor.length)),
    liveGoalList: () => JSON.stringify(goalReplayList(rink.goalsFor.map(goal => ({ period:1, scorer:goal.id,
      side:goal.side, clockRemaining:Math.max(0, rink.len - goal.clock) })))),
    liveGoalReplay: (index: number) => JSON.stringify({ goal:rinkGoalReplay(rink, 1, rink.goalsFor[goalReplayIndex(index, rink.goalsFor.length)]) }),
    command: (name: string) => {
      if (rink.ended) throw new Error('Команда скамейки сейчас недоступна');
      return benchCommand(rink, side, name);
    },
    tick: (padText: string) => {
      const raw = JSON.parse(padText);
      if (!raw || typeof raw !== 'object' || Array.isArray(raw) ||
          !Number.isFinite(raw.mx) || !Number.isFinite(raw.my) || Math.abs(raw.mx) > 1 || Math.abs(raw.my) > 1 ||
          (raw.sx !== undefined && (!Number.isFinite(raw.sx) || Math.abs(raw.sx) > 1)) ||
          (raw.sy !== undefined && (!Number.isFinite(raw.sy) || Math.abs(raw.sy) > 1)) ||
          ['sprint', 'shoot', 'deke', 'pass', 'swap', 'faceoff'].some(k => typeof raw[k] !== 'boolean'))
        throw new Error('Недопустимое управление');
      const pad: PadState = { ...NO_PAD, mx: raw.mx, my: raw.my, sx: raw.sx ?? 0, sy: raw.sy ?? 0,
        sprint: raw.sprint, shoot: raw.shoot, deke: raw.deke, pass: raw.pass, swap: raw.swap, faceoff: raw.faceoff, ...extraPad(raw, rink) };
      if (!rink.ended) rink.advance(1 / 60, pad);
      return state(rink.drain());
    },
  };
}


/** Convert the original playedBox absolute end times without changing the simulator. */
export function playedCarryReport(box: ReturnType<GameSim['playedBox']>, sec: number) {
  return box.map(team => team.map(([id,end,coin]) =>
    ({ id, left:Math.max(0,end-sec), fullStrength:!!coin, ejected:end>EJECT_END/10 })));
}

/** Settings shared by the friendly and the career played match. */
export function validPlayRequest(request: any): boolean {
  return !!request && ['rookie', 'pro', 'star'].includes(request.difficulty) && [1, 3, 5, 8, 12, 20].includes(request.periodMinutes) &&
    ['period', 'real', 2, 4].includes(request.penaltyClock) && typeof request.autoSwitch === 'boolean';
}
export type PlayedSetup = {
  sim: GameSim; home: Team; away: Team; players: Record<string, Player>; lineups: [Lineup, Lineup]; side: 0 | 1;
  /** the captains' ids (home, away) when the teams do not carry them (a friendly between packs) */
  captains?: (string | null | undefined)[];
  request: { difficulty: 'rookie' | 'pro' | 'star'; periodMinutes: number; penaltyClock: 'period' | 'real' | 2 | 4; autoSwitch: boolean };
  seed: number; metadata: Record<string, unknown>;
  /** QuickPlay «Боты против ботов»: both benches are the AI's (PlayMatch passes userSide null to PlayRink). */
  spectator?: boolean;
  /** the scene after the final siren (a career game: its playoff series and the trophy; a friendly: {}) */
  outro?: OutroInfo | null;
};

/** Unsaved friendly match. PlayRink controls the ice; GameSim keeps the original books. */
export function createMatch(rosterText: string, requestText: string, seed: number) {
  const roster = JSON.parse(rosterText) as NormalizedRoster, request = JSON.parse(requestText);
  if (!roster || !Array.isArray(roster.teams) || !roster.players || !request ||
      typeof request.mine !== 'string' || typeof request.theirs !== 'string' ||
      ![0, 1].includes(request.side) || !Number.isInteger(seed) || seed < 0 || seed > 0xffffffff || !validPlayRequest(request) ||
      (request.spectator !== undefined && typeof request.spectator !== 'boolean'))
    throw new Error('Недопустимые параметры матча');
  const side = request.side as 0 | 1, mine = pack(roster, request.mine), theirs = pack(roster, request.theirs), spectator = request.spectator === true;
  const h = matchTeam(side === 0 ? mine : theirs, 0), a = matchTeam(side === 0 ? theirs : mine, 1), players = { ...h.players, ...a.players };
  const sim = new GameSim({ id:h.team.id, lineup:h.lineup, name:h.team.name }, { id:a.team.id, lineup:a.lineup, name:a.team.name }, players, false, null);
  return playedMatchSession({ sim, home:h.team as Team, away:a.team as Team, players, lineups:[h.lineup, a.lineup], side, request, seed, spectator, outro:{},
    captains:captainsOf(roster, side === 0 ? request.mine : request.theirs, side === 0 ? request.theirs : request.mine),
    metadata:{ home:h.team, away:a.team, players, userSide:side, kits:kitsOf(h.team as Team, a.team as Team), ...(spectator ? { spectator:true } : {}) } });
}

/** Presentation colours exactly as the original resolves them (home dark, away light, mod kits). */
export function kitsOf(home: Team, away: Team) { return [resolveUniform(home, 0), resolveUniform(away, 1)]; }

/**
 * The played match proper (PlayMatch without React): PlayRink decides the ice, GameSim keeps the books.
 * The caller supplies the GameSim (a friendly or the career's makeUserSim); playoff overtime is 5×5.
 */
export function playedMatchSession(setup: PlayedSetup) {
  const { sim, home, away, players, lineups, side, request, seed } = setup, spectator = setup.spectator === true;
  sim.userSide = spectator ? null : side;
  let rink: PlayRink, kind: 'reg' | 'ot3' | 'ot5' | 'so' = 'reg', phase: 'playing' | 'break' | 'done' = 'playing', block = 0;
  let carry: ReturnType<GameSim['playedBox']> | undefined, timeouts: [boolean, boolean] = [true, true];
  let customizedTactics = false, plannedBreakout = 0;
  // Goal order matches the goal events in the report, including penalty-shot goals.
  // Only the most recent 20 recordings are retained; the match itself is not saved.
  const replays: RecordedGoal[] = [];
  const metadata = JSON.stringify(setup.metadata);
  function start() {
    if (phase === 'done') throw new Error('Матч уже завершён');
    kind = sim.status === 'so' ? 'so' : sim.status === 'ot' ? (sim.playoff ? 'ot5' : 'ot3') : 'reg';
    const options = { home, away, players, lineups,
      userSide:spectator ? null : side, periodMinutes:request.periodMinutes, penaltyClock:request.penaltyClock, autoSwitch:request.autoSwitch,
      difficulty:request.difficulty, seed:(seed + block++) >>> 0,
      goalies:[sim.goalies[0] ?? lineups[0].starterG, sim.goalies[1] ?? lineups[1].starterG] as [string | null, string | null],
      score:[sim.score[0], sim.score[1]] as [number, number], timeouts };
    if (kind === 'so') {
      rink = new PlayRink({ ...options, kind:'so', period:sim.period+1, so:{ order:sim.soOrders() }, timeouts:[false,false] });
    } else {
      sim.beginPlayed(kind);
      const start = sim.sec;
      const box = carry ? carry.map(team => team.map(([id,end,coin]) => coin ? [id,end-start,true] : [id,end-start])) as unknown as [[string,number,boolean?][],[string,number,boolean?][]] : undefined;
      rink = new PlayRink({ ...options, kind, period:sim.period, flip:endsSwitched(sim.period), box });
      // PlayMatch carries individual bench calls into later periods after a
      // manual cycle, without applying a coach plan or emitting an extra event.
      if (customizedTactics) {
        const tactics = sim.tactics[side];
        rink.forecheck[side] = tactics.forecheck === 'aggressive' ? 1 : tactics.forecheck === 'trap' ? -1 : 0;
        rink.attackStyle[side] = tactics.style;
        rink.breakout[side] = plannedBreakout;
      }
    }
    phase = 'playing';
  }
  function book(events: PlayOut[]) {
    for (const o of events) {
      if (o.type === 'shot') {
        const event = sim.recordPlayed(rink.clock, o);
        if (o.outcome === 'goal' && event) {
          const goal = rink.goalsFor[rink.goalsFor.length-1];
          replays.push({ period:sim.period, tau:goal?.tau ?? rink.tau, scorer:goal?.id ?? o.shooter, side:goal?.side ?? o.side,
            clockRemaining:Math.max(0, rink.len - (goal?.clock ?? rink.clock)), clip:null, shortStart:false, shortEnd:false, reason:'unavailable' });
        }
      } else if (o.type === 'penalty' || o.type === 'hit' || o.type === 'penaltyShot') sim.recordPlayed(rink.clock, o);
      else if (o.type === 'waived') sim.recordPlayed(rink.clock, { type:'info', side:o.side, text:o.text });
      else if (o.type === 'timeout') sim.recordPlayed(rink.clock, { type:'info', side:o.side, text:`Тайм-аут: ${(o.side ? away : home).name}` });
    }
  }
  function state(events: PlayOut[]) {
    return JSON.stringify({ phase, kind, period:kind === 'so' && phase !== 'done' ? sim.period+1 : sim.period, flip:kind !== 'so' && endsSwitched(sim.period),
      tau:rink.tau, clock:rink.clock, length:rink.len, ended:phase === 'done', score:phase === 'done' ? sim.score : rink.score,
      shots:sim.shots, hits:[sim.stats[0].hits, sim.stats[1].hits], periodScores:sim.periodScores,
      men:rink.men(), boxed:rink.boxed(), frame:rink.frameAt(rink.tau), hud:rink.hud(), aim:rink.aimMarker(),
      bench:kind === 'so' ? null : benchState(rink, side),
      shootout:rink.shootout, attempts:rink.soAttempts, plays: recentPlays(rink), events });
  }
  start();
  const introRoster = introRosterOf(players, lineups, setup.captains ?? [home.captainId, away.captainId]);
  return {
    metadata: () => metadata,
    introRoster: () => introRoster,
    // The scene after the final siren (PlayMatch: outroSpecOf the result with the series as it stood before the game).
    // (none for a shootout-only session or before the end)
    outroSpec: () => JSON.stringify({ spec: phase !== 'done' || !setup.outro ? null
      : outroSpecOf(sim.result(), { ...setup.outro, home:home.id, away:away.id, teamOf:(id) => players[id]?.teamId }) }),
    snapshot: () => state([]),
    // Career commit needs the books and the actual goal clips (in goal-event order).
    finished: () => { if (phase !== 'done') throw new Error('Матч ещё не завершён'); return { result:sim.result(), clips:replays.map(r => r.clip) }; },
    // A read-only snapshot of the already-booked match; never call result() or advance the rink.
    // Shootout attempts and the next shooter are intentionally excluded from this live view.
    liveReport: () => {
      if (phase !== 'playing' || kind === 'so') throw new Error('Текущий протокол сейчас недоступен');
      const totals = sim.periodScores.reduce((sum, score) => [sum[0] + score[0], sum[1] + score[1]], [0, 0]);
      const periodScores = [...sim.periodScores, [sim.score[0] - totals[0], sim.score[1] - totals[1]]];
      return JSON.stringify({ phase:'playing', period:sim.period, score:sim.score, periodScores,
        stats:sim.stats, shotMap:sim.shotMap, events:sim.events.filter(e => e.type === 'goal' || e.type === 'penalty') });
    },
    // Only already-played events. Reading never calls result(), consumes randomness, or changes the match.
    report: () => {
      if (phase === 'playing') throw new Error('Протокол доступен в перерыве или после матча');
      return JSON.stringify({ phase, period:sim.period, score:sim.score, periodScores:sim.periodScores,
        stats:sim.stats, shotMap:sim.shotMap, events:sim.events.filter(e => e.type === 'goal' || e.type === 'penalty'),
        carry:phase === 'break' ? playedCarryReport(sim.playedBox(),sim.sec) : [[],[]],
        attempts:kind === 'so' ? rink.soAttempts : [], shootout:kind === 'so' ? rink.shootout?.so ?? null : null });
    },
    // During a live block, show the last scored goal without advancing play.
    // If this rink has none yet, reuse the last recording from an earlier block.
    lastGoalReplay: () => {
      if (phase !== 'playing' || kind === 'so') throw new Error('Быстрый повтор сейчас недоступен');
      const current = currentGoalReplay(rink, sim.period);
      if (current) return JSON.stringify({ goal:current });
      const prior = replays[replays.length - 1];
      return JSON.stringify({ goal:prior ? archivedGoalReplay(prior) : null });
    },
    // Live history is a bounded view of already-booked goals, with clips loaded lazily.
    // Current-rink clips may grow after an early read; earlier blocks use their archive.
    liveGoalCount: () => {
      if (phase !== 'playing' || kind === 'so') throw new Error('Быстрый повтор сейчас недоступен');
      return JSON.stringify(goalReplayWindow(replays.length));
    },
    liveGoalList: () => {
      if (phase !== 'playing' || kind === 'so') throw new Error('Быстрый повтор сейчас недоступен');
      return JSON.stringify(goalReplayList(replays));
    },
    liveGoalReplay: (index: number) => {
      if (phase !== 'playing' || kind === 'so') throw new Error('Быстрый повтор сейчас недоступен');
      const entry = replays[goalReplayIndex(index, replays.length)];
      if (entry.period === sim.period) {
        const goal = rink.goalsFor.find(g => Math.abs(g.tau - entry.tau) < 1e-6);
        const live = rinkGoalReplay(rink, entry.period, goal);
        return JSON.stringify({ goal:live ?? archivedGoalReplay(entry) });
      }
      return JSON.stringify({ goal:archivedGoalReplay(entry) });
    },
    // Metadata and clips are kept separate so opening the protocol never transfers
    // all recorded trajectories through Jint at once. Neither method advances play.
    goalReplays: () => {
      if (phase === 'playing') throw new Error('Повторы доступны в перерыве или после матча');
      return JSON.stringify({ goals:replays.map(({clip,shortStart,shortEnd,reason}) => ({ available:!!clip, shortStart, shortEnd, reason })) });
    },
    goalReplay: (index: number) => {
      if (phase === 'playing') throw new Error('Повторы доступны в перерыве или после матча');
      if (!Number.isInteger(index) || index < 0 || index >= replays.length) throw new Error('Недопустимый номер гола');
      return JSON.stringify({ clip:replays[index].clip });
    },
    next: () => { if (phase !== 'break') throw new Error('Следующий отрезок пока недоступен'); start(); return state([]); },
    // The original GameSim supplies both candidates and fallback order. Selection is
    // possible only after overtime has ended and before the shootout rink is created.
    shooters: () => {
      if (phase !== 'break' || sim.status !== 'so') return JSON.stringify({ available:false });
      return JSON.stringify({ available:true, candidates:sim.shootoutCandidates(side), selected:sim.soOrders()[side].slice(0,3) });
    },
    setShooters: (text: string) => {
      if (phase !== 'break' || sim.status !== 'so') throw new Error('Выбор исполнителей сейчас недоступен');
      const ids: unknown = JSON.parse(text), candidates = sim.shootoutCandidates(side);
      if (!Array.isArray(ids) || ids.length > 3 || new Set(ids).size !== ids.length ||
          ids.some(id => typeof id !== 'string' || !candidates.includes(id))) throw new Error('Недопустимые исполнители буллитов');
      sim.soOrder[side] = ids.length ? ids : null;
      return JSON.stringify({ available:true, candidates, selected:sim.soOrders()[side].slice(0,3) });
    },
    // Same bench actions as PlayMatch: the rink owns timing and safety, not the UI.
    // Do not drain events here: a timeout at a faceoff may emit one synchronously.
    command: (name: string) => {
      if (!['change','changeF','changeD','timeout','pull','forecheck','breakout'].includes(name) || phase !== 'playing' || kind === 'so')
        throw new Error('Команда скамейки сейчас недоступна');
      const result = benchCommand(rink, side, name);
      if (name === 'forecheck') {
        customizedTactics = true;
        sim.setForecheck(side, rink.forecheck[side] === 1 ? 'aggressive' : rink.forecheck[side] === -1 ? 'trap' : 'balanced');
      } else if (name === 'breakout') { customizedTactics = true; plannedBreakout = rink.breakout[side]; }
      return result;
    },
    // «Досимулировать» (PlayMatch simRest): the rest of this period by the rink AI (both benches on autopilot),
    // the rest of the match by the engine; a shootout under way keeps the attempts taken, the engine takes the rest.
    // Goals the engine adds have no rink recording: their slots stay empty so clips keep the goal-event order.
    simRest: () => {
      if (phase === 'done') throw new Error('Матч уже завершён');
      let events: PlayOut[] = [];
      if (phase === 'playing') {
        if (kind === 'so') { rink.drain(); sim.applyShootout(rink.soAttempts); }
        else {
          rink.runToEnd(); events = rink.drain(); book(events);
          if (rink.score[0] !== sim.score[0] || rink.score[1] !== sim.score[1]) throw new Error('Счёт льда и протокола не совпал');
          keepGoalClips(replays, sim.period, tau => rink.goalClip(tau));
          sim.endPlayed(rink.clock); carry = sim.playedBox(); timeouts = [rink.timeoutLeft[0],rink.timeoutLeft[1]];
        }
      }
      for (let guard = 0; sim.status !== 'done' && guard < 12; guard++) {
        if (sim.status === 'playing') sim.simPeriod();
        else if (sim.status === 'ot') sim.simOT();
        else sim.simShootout();
      }
      if (sim.status !== 'done') throw new Error('Матч не удалось досимулировать');
      for (const e of sim.events.filter(x => x.type === 'goal').slice(replays.length))
        replays.push({ period:e.period ?? sim.period, tau:0, scorer:e.player ?? '', side:e.team === away.id ? 1 : 0, clockRemaining:0, clip:null, shortStart:false, shortEnd:false, reason:'unavailable' });
      phase = 'done';
      return state(events);
    },
    tick: (padText: string) => {
      const raw = JSON.parse(padText);
      if (!raw || typeof raw !== 'object' || Array.isArray(raw) ||
          !Number.isFinite(raw.mx) || !Number.isFinite(raw.my) || Math.abs(raw.mx)>1 || Math.abs(raw.my)>1 ||
          (raw.sx !== undefined && (!Number.isFinite(raw.sx) || Math.abs(raw.sx)>1)) ||
          (raw.sy !== undefined && (!Number.isFinite(raw.sy) || Math.abs(raw.sy)>1)) ||
          ['sprint','shoot','deke','pass','swap','faceoff'].some(k => typeof raw[k] !== 'boolean')) throw new Error('Недопустимое управление');
      if (phase !== 'playing') return state([]);
      const pad: PadState = { ...NO_PAD, mx:raw.mx, my:raw.my, sx:raw.sx ?? 0, sy:raw.sy ?? 0,
        sprint:raw.sprint, shoot:raw.shoot, deke:raw.deke, pass:raw.pass, swap:raw.swap, faceoff:raw.faceoff, ...extraPad(raw, rink) };
      rink.advance(1/60,pad);
      const events = rink.drain();
      if (kind !== 'so') {
        book(events);
        if (rink.score[0] !== sim.score[0] || rink.score[1] !== sim.score[1]) throw new Error('Счёт льда и протокола не совпал');
      }
      if (rink.ended) {
        if (kind === 'so') {
          if (soNext(rink.soAttempts)) throw new Error('Серия буллитов не завершена');
          sim.applyShootout(rink.soAttempts); phase = 'done';
        } else {
          keepGoalClips(replays, sim.period, tau => rink.goalClip(tau));
          sim.endPlayed(rink.clock); carry = sim.playedBox(); timeouts = [rink.timeoutLeft[0],rink.timeoutLeft[1]];
          phase = sim.status === 'done' ? 'done' : 'break';
        }
      }
      return state(events);
    },
  };
}
