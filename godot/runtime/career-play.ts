// A career match played on the ice (PlayMatch from the original, without React).
// PlayRink decides the ice and GameSim keeps the books exactly like the friendly match; the
// result enters the season only through the original commitUserResult, the same function the
// web game calls when its played match ends. The session itself is never saved: leaving
// before the final siren leaves today's game unplayed.
import { store, makeUserSim, commitUserResult, __godotSetNewsId } from '../../src/game/state';
import { __godotResetPressSeq } from '../../src/game/press';
import { clearTradeCache } from '../../src/game/ai';
import { dressedTeam } from '../../src/game/uniforms';
import type { Game, GameState, Player } from '../../src/types';
import type { Key, ReplayClip } from '../../src/game/rinkPlayback';
import { kitsOf, playedMatchSession, validPlayRequest, type PlayedSetup } from './interactive-shootout';
import { careerOutroInfo } from './outro-spec';

function todaysGame(state: GameState, gameId: unknown): Game {
  if (!state || typeof state !== 'object' || !state.teams || !state.players || !Array.isArray(state.schedule)) throw new Error('Недопустимое состояние карьеры');
  if ((state as { phase?: string }).phase === 'offseason') throw new Error('Сезон завершён');
  if ((state as { godotMatch?: unknown }).godotMatch) throw new Error('Сначала завершите или отмените тренерский матч');
  const game = (state.schedule[state.day] ?? []).find(g => g.id === gameId && !g.played && (g.home === state.userTeamId || g.away === state.userTeamId));
  if (!game) throw new Error('Сегодняшний матч недоступен');
  return game;
}

const round = (v: number, d: number) => { const k = 10 ** d; return Math.round(v * k) / k; };
/**
 * A rink recording thinned for the career save (a full one is ~300 KB): skaters every fifth
 * frame, the puck every second one, both always keeping the first and last key and the keys
 * around the release and the goal. Positions are rink percent (0.1 % is 6 cm along the ice).
 */
export function compactClip(clip: ReplayClip | null): ReplayClip | null {
  if (!clip) return null;
  const near = (t: number) => Math.abs(t - clip.release) < .005 || Math.abs(t - clip.goal) < .005;
  const thin = (keys: Key[], every: number, digits: number) => keys.filter((k, i) => i === 0 || i === keys.length - 1 || i % every === 0 || near(k.t))
    .map(k => ({ t: round(k.t, 5), x: round(k.x, digits), y: round(k.y, digits), h: round(k.h ?? 0, 2),
      ...(k.dir ? { dir: { x: round(k.dir.x, 2), y: round(k.dir.y, 2) } } : {}) }));
  return { ...clip, tracks: clip.tracks.map(tr => ({ ...tr, keys: thin(tr.keys, 5, 1) })), puck: thin(clip.puck, 2, 2) };
}

export function createCareerMatch(stateText: string, requestText: string, seed: number) {
  const state = JSON.parse(stateText) as GameState, request = JSON.parse(requestText);
  if (!request || !Number.isInteger(request.gameId) || !Number.isInteger(seed) || seed < 0 || seed > 0xffffffff || !validPlayRequest(request))
    throw new Error('Недопустимые параметры матча');
  const game = todaysGame(state, request.gameId), side: 0 | 1 = game.home === state.userTeamId ? 0 : 1;
  // The books (AI goalie rotation in prepareLineup, hit actors, shootout eligibility) draw on
  // Math.random. A career result must not depend on the host's generator (V8 vs Jint), so the
  // whole session runs on its own seeded stream: the same seed and inputs give the same save.
  let rng = (seed ^ 0x5bd1e995) >>> 0;
  const seeded = <R>(run: () => R): R => {
    const random = Math.random;
    Math.random = () => { rng = (Math.imul(rng, 1664525) + 1013904223) >>> 0; return rng / 4294967296; };
    try { return run(); } finally { Math.random = random; }
  };
  return seeded(() => careerSession(state, stateText, request, seed, game, side, seeded));
}

function careerSession(state: GameState, stateText: string, request: PlayedSetup['request'], seed: number, game: Game, side: 0 | 1,
  seeded: <R>(run: () => R) => R) {
  const { sim } = makeUserSim(state, game);
  const home = dressedTeam(state.teams[game.home], game.uniforms?.home), away = dressedTeam(state.teams[game.away], game.uniforms?.away);
  // Only the two clubs (and whoever the engine dressed) are sent to the screen, not the league.
  const players: Record<string, Player> = {};
  for (const id of [...home.players, ...away.players]) if (state.players[id]) players[id] = state.players[id];
  const L = [sim.team(0).lineup, sim.team(1).lineup] as const;
  for (const lineup of L) for (const id of [...lineup.F.flat(), ...lineup.D.flat(), ...lineup.pp1, ...lineup.pp2, ...lineup.pk1, ...lineup.pk2, lineup.starterG, lineup.backupG, lineup.u20F, lineup.u20D])
    if (id && state.players[id]) players[id] = state.players[id];
  const session = playedMatchSession({ sim, home, away, players: state.players, lineups: [L[0], L[1]], side, request, seed, outro: careerOutroInfo(state, game),
    metadata: { home, away, players, userSide: side, kits: kitsOf(home, away), career: { gameId: game.id, playoff: sim.playoff, kind: game.kind ?? 'regular' } } });
  let committed = false;
  const calls: Record<string, unknown> = {};
  for (const [key, value] of Object.entries(session))
    calls[key] = typeof value === 'function' ? (...args: unknown[]) => seeded(() => (value as (...a: unknown[]) => unknown)(...args)) : value;
  return {
    ...(calls as typeof session),
    /**
     * The original career transaction for a finished match: today's game gets this result, the
     * other games of the day are simulated, the day advances. Same random stream and clock
     * contract as the career kernel. Real PlayRink goal clips are returned in goal order.
     */
    commit: (randomState: number, now: number) => {
      if (committed) throw new Error('Результат уже сохранён');
      if (!Number.isInteger(randomState) || randomState < 0 || randomState > 0xffffffff || !Number.isFinite(now)) throw new Error('Недопустимые параметры сохранения');
      const { result, clips } = session.finished();
      // A fresh copy: nothing the screen or the rink touched leaks into the saved career.
      const fresh = JSON.parse(stateText) as GameState;
      todaysGame(fresh, game.id);
      let rng = randomState >>> 0;
      const random = Math.random, time = Date.now;
      Math.random = () => { rng = (Math.imul(rng, 1664525) + 1013904223) >>> 0; return rng / 4294967296; };
      Date.now = () => now;
      try {
        const maxId = (fresh.news ?? []).reduce((max: number, n: { id?: number }) => Math.max(max, typeof n?.id === 'number' ? n.id : 0), 0);
        clearTradeCache(); __godotSetNewsId(maxId + 1); store.set(fresh);
        __godotResetPressSeq(); commitUserResult(game.id, result);
        const out = store.get();
        const saved = out?.schedule.flat().find(g => g.id === game.id);
        if (!out || !saved?.played) throw new Error('Результат не записан');
        committed = true;
        return JSON.stringify({ state: out, randomState: rng, gameId: game.id, clips: clips.map(compactClip) });
      } finally { store.set(null); clearTradeCache(); Math.random = random; Date.now = time; }
    },
  };
}
