// Version 7 only: a match-local intermission swap using the original assistant operation.
import type { GameSim } from '../../src/game/engine';
import { swapInLineup } from '../../src/game/assistant';
import { isUnavailable } from '../../src/game/medical';

export function validIntermissionSwap(sim: GameSim, change: any, state: any, side: 0 | 1): boolean {
  if (!change || typeof change !== 'object' || Array.isArray(change) || Object.keys(change).some(k=>!['a','b'].includes(k)) ||
      typeof change.a !== 'string' || typeof change.b !== 'string' || !change.a || !change.b || change.a === change.b ||
      sim.period < 1 || !['playing','ot'].includes(sim.status)) return false;
  const L=sim.team(side).lineup,team=state.teams[state.userTeamId];
  const skaters=[...L.F.flat(),...L.D.flat(),L.u20F,L.u20D].filter((id):id is string=>!!id);
  return !!team && Array.isArray(team.players) && [change.a,change.b].every(id=>
    skaters.filter(x=>x===id).length===1 && team.players.includes(id) && state.players[id]?.teamId===state.userTeamId && !isUnavailable(state.players[id],state.phase));
}
export function applyIntermissionSwap(sim: GameSim, step: any, state: any, side: 0 | 1): void {
  if (step.swapChange === undefined) return;
  if (!validIntermissionSwap(sim,step.swapChange,state,side)) throw new Error('Игроки недоступны или перестановка недопустима');
  const {a,b}=step.swapChange;
  sim.setLineup(side,swapInLineup(sim.team(side).lineup,a,b));
}
