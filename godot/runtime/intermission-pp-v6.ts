// Version 6 only: stage a single power-play promotion for the next block.
// This changes the match simulation's lineup, not the career roster.
import type { GameSim } from '../../src/game/engine';
import { promoteToPP1 } from '../../src/game/assistant';
import { dressedSkaters } from '../../src/game/lineupEdit';
import { isUnavailable } from '../../src/game/medical';

export function validIntermissionPP(sim: GameSim, change: any, state: any, side: 0 | 1): boolean {
  if (!change || typeof change !== 'object' || Array.isArray(change) || Object.keys(change).some(k=>!['a','b'].includes(k)) ||
      typeof change.a !== 'string' || typeof change.b !== 'string' || !change.a || !change.b || change.a === change.b ||
      sim.period < 1 || !['playing','ot'].includes(sim.status)) return false;
  const {a,b}=change,L=sim.team(side).lineup,team=state.teams[state.userTeamId],dressed=dressedSkaters(L);
  return !!team && Array.isArray(team.players) && L.pp2.includes(a) && L.pp1.includes(b) && !L.pp1.includes(a) && !L.pp2.includes(b) &&
    [a,b].every(id=>dressed.has(id) && team.players.includes(id) && state.players[id]?.teamId===state.userTeamId && !isUnavailable(state.players[id],state.phase));
}
export function applyIntermissionPP(sim: GameSim, step: any, state: any, side: 0 | 1): void {
  if (step.ppChange === undefined) return;
  if (!validIntermissionPP(sim,step.ppChange,state,side)) throw new Error('Игроки большинства недоступны или перестановка недопустима');
  const {a,b}=step.ppChange;sim.setLineup(side,promoteToPP1(sim.team(side).lineup,a,b));
}
