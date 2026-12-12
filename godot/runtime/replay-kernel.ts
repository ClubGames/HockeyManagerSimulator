// Isolated presentation bridge. This reconstructs an illustrative clip; engine events have no player tracking.
import { buildReplayClip } from '../../src/game/rinkPlayback';
export function create(stateText: string, eventText: string, homeId: string, awayId: string): string {
  const state = JSON.parse(stateText), e = JSON.parse(eventText);
  const home = state.teams?.[homeId], away = state.teams?.[awayId];
  if (!home || !away || !state.players || e?.type !== 'goal' || (e.team !== homeId && e.team !== awayId)) return 'null';
  return JSON.stringify(buildReplayClip(e, home, away, state.players));
}
