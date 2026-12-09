import type { ReplayClip } from '../../src/game/rinkPlayback';

/** Only metadata and the latest 20 clips survive a completed rink. */
export type RecordedGoal = {
  period:number; tau:number; clip:ReplayClip | null;
  shortStart:boolean; shortEnd:boolean; reason:'unavailable' | 'limit' | null;
};
export const GOAL_REPLAY_LIMIT = 20;

/** Called once before discarding a completed regulation/overtime rink, never during play. */
export function keepGoalClips(goals: RecordedGoal[], period: number, goalClip: (tau:number) => ReplayClip | null) {
  const first = Math.max(0, goals.length - GOAL_REPLAY_LIMIT);
  for (let i=0; i<goals.length; i++) {
    const entry = goals[i];
    if (i < first) { entry.clip = null; entry.reason = 'limit'; continue; }
    if (entry.period !== period) continue;
    entry.clip = goalClip(entry.tau);
    entry.reason = entry.clip ? null : 'unavailable';
    // The original clip normally has seven seconds before the goal and at
    // least 3.4 after it. Derive warnings from actual bounds, not the clock.
    entry.shortStart = !!entry.clip && entry.clip.duration * entry.clip.goal < 7 - 1e-6;
    entry.shortEnd = !!entry.clip && entry.clip.duration * (1 - entry.clip.goal) < 3.4 - 1e-6;
  }
}
