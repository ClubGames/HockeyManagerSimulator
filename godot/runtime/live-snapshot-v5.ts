// Version 5 journal only. The original GameSim snapshot omits bench/goalie state.
// Install on this match instance before it simulates anything; v1–v4 stay unchanged.
import type { GameSim } from '../../src/game/engine';
import { cloneLineup } from '../../src/game/lineupEdit';

export function installLiveSnapshots(sim: GameSim): void {
  // TypeScript private fields here compile to ordinary properties in the pinned engine bundle.
  // Fail closed if the original changes its representation instead of silently replaying incorrectly.
  const s=sim as any;
  if(typeof s.captureSnap!=='function'||typeof s.restoreSnap!=='function'||!Array.isArray(s.goalies)||!Array.isArray(s.gOn)||!s.gMin||!s.teamOf||!Array.isArray(s.forceEmptyNet))throw new Error('Неподдерживаемая версия снимка матча');
  const capture=s.captureSnap,restore=s.restoreSnap;
  s.captureSnap=function(){
    const snap=capture.call(this);
    snap.godotV5={status:this.status,goalies:[...this.goalies],gOn:[...this.gOn],gMin:{...this.gMin},teamOf:{...this.teamOf},forceEmptyNet:[...this.forceEmptyNet],home:cloneLineup(this.home.lineup),away:cloneLineup(this.away.lineup)};
    return snap;
  };
  s.restoreSnap=function(snap:any){
    const extra=snap?.godotV5;if(!extra)throw new Error('Снимок тренерского матча неполон');
    restore.call(this,snap);
    this.status=extra.status;this.goalies=[...extra.goalies];this.gOn=[...extra.gOn];this.gMin={...extra.gMin};this.teamOf={...extra.teamOf};this.forceEmptyNet=[...extra.forceEmptyNet];
    // The original intentionally keeps current user tactics; in a precomputed block that would
    // instead retain future tactical changes. Every Godot v5 intervention is journalled.
    this.tactics=[{...snap.tactics[0]},{...snap.tactics[1]}];
    this.setLineup(0,cloneLineup(extra.home));this.setLineup(1,cloneLineup(extra.away));
  };
}
