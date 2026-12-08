// Isolated, unsaved stateful adapter for the original interactive rink.
import { autoLineup } from '../../src/game/ai';
import { emptyStats } from '../../src/game/defaults';
import { GameSim } from '../../src/game/engine';
import { PlayRink, NO_PAD, type PadState } from '../../src/game/playRink';
import { matchTeam } from '../../src/net/teamPack';
import type { NormalizedRoster } from '../../src/game/roster';
import type { Player } from '../../src/types';
import type { TeamPack } from '../../src/net/wire';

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
  const metadata = JSON.stringify({ home: h.team, away: a.team, players });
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
      const pad: PadState = { ...NO_PAD, mx: raw.mx, my: raw.my, sx: raw.sx ?? 0, sy: raw.sy ?? 0, sprint: raw.sprint, shoot: raw.shoot, deke: raw.deke };
      if (!rink.ended) rink.advance(1 / 60, pad);
      return state(rink.drain());
    },
  };
}

/** A single, unsaved regulation period. It is not a full match or a career result. */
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
  const metadata = JSON.stringify({ home: h.team, away: a.team, players });
  function state(events: unknown[]) {
    return JSON.stringify({ tau: rink.tau, clock: rink.clock, length: rink.len, ended: rink.ended,
      score: rink.score, shots: rink.shots, hits: rink.hits, faceoffWins: rink.faceoffWins,
      men: rink.men(), boxed: rink.boxed(), frame: rink.frameAt(rink.tau), hud: rink.hud(), aim: rink.aimMarker(), events });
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
          ['sprint', 'shoot', 'deke', 'pass', 'swap', 'faceoff'].some(k => typeof raw[k] !== 'boolean'))
        throw new Error('Недопустимое управление');
      const pad: PadState = { ...NO_PAD, mx: raw.mx, my: raw.my, sx: raw.sx ?? 0, sy: raw.sy ?? 0,
        sprint: raw.sprint, shoot: raw.shoot, deke: raw.deke, pass: raw.pass, swap: raw.swap, faceoff: raw.faceoff };
      if (!rink.ended) rink.advance(1 / 60, pad);
      return state(rink.drain());
    },
  };
}
