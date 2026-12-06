// Bridge for the original game rules inside Godot. This is an adapter, not a rewritten match engine.
// The module is bundled by build-career-kernel.mjs; its public API passes JSON only.
import { store, simulateDay, __godotSetNewsId } from '../../src/game/state';
import { beginNewSeason } from '../../src/game/offseason';
import { clearTradeCache } from '../../src/game/ai';

type Action = 'day' | 'nextSeason';
export function apply(input: string, action: Action, seed: number, now: number): string {
  const state = JSON.parse(input);
  if (!state || typeof state !== 'object' || !state.teams || !state.players || !Array.isArray(state.schedule)) throw new Error('Invalid career state');
  if (action === 'day' && state.phase === 'offseason') throw new Error('Season is over; complete the offseason first');
  if (action === 'nextSeason' && state.phase !== 'offseason') throw new Error('Not in offseason');
  let rng = seed >>> 0;
  const random = Math.random, time = Date.now;
  Math.random = () => { rng = (Math.imul(rng, 1664525) + 1013904223) >>> 0; return rng / 4294967296; };
  Date.now = () => now;
  try {
    const maxId = (state.news ?? []).reduce((max: number, n: { id?: number }) => Math.max(max, typeof n?.id === 'number' ? n.id : 0), 0);
    clearTradeCache();
    __godotSetNewsId(maxId + 1);
    store.set(state);
    let userPlayed = false;
    if (action === 'day') userPlayed = simulateDay(true);
    else store.update(s => beginNewSeason(s));
    const result = store.get();
    return JSON.stringify({ state: result, randomState: rng, userPlayed });
  } finally {
    store.set(null);
    clearTradeCache();
    Math.random = random; Date.now = time;
  }
}
