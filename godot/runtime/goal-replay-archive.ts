import type { ReplayClip } from '../../src/game/rinkPlayback';

/** Only metadata and the latest 20 clips survive a completed rink. */
export type RecordedGoal = {
  period:number; tau:number; scorer:string; side:0 | 1; clockRemaining:number; clip:ReplayClip | null;
  shortStart:boolean; shortEnd:boolean; reason:'unavailable' | 'limit' | null;
};

/** Metadata belongs to the scored event, not to the optional recording. */
export function archivedGoalReplay(goal: RecordedGoal) {
  return { available:!!goal.clip, period:goal.period, scorer:goal.scorer, side:goal.side,
    clockRemaining:goal.clockRemaining, clip:goal.clip, shortStart:goal.shortStart, shortEnd:goal.shortEnd };
}
export const GOAL_REPLAY_LIMIT = 20;
export type GoalSummary = Pick<RecordedGoal, 'period' | 'scorer' | 'side' | 'clockRemaining'>;

/** Only already-scored metadata, never clips or private rink state, in the same bounded order. */
export function goalReplayList(goals: readonly GoalSummary[]) {
  const { omitted } = goalReplayWindow(goals.length);
  return { omitted, goals:goals.slice(omitted).map(({period,scorer,side,clockRemaining}) =>
    ({period,scorer,side,clockRemaining})) };
}

/** Bounded chronological view; indexes in the UI refer to this window, not the full match. */
export function goalReplayWindow(total: number) {
  if (!Number.isInteger(total) || total < 0) throw new Error('Недопустимое число голов');
  const omitted = Math.max(0, total - GOAL_REPLAY_LIMIT);
  return { count:total - omitted, omitted };
}
/** Translate a window-relative index without ever exposing an omitted entry. */
export function goalReplayIndex(index: number, total: number) {
  const window = goalReplayWindow(total);
  if (!Number.isInteger(index) || index < 0 || index >= window.count) throw new Error('Недопустимый номер гола');
  return window.omitted + index;
}

/** The original window is up to seven seconds before and at least 3.4 after the goal. */
export function goalClipBounds(clip: ReplayClip | null) {
  return { shortStart:!!clip && clip.duration * clip.goal < 7 - 1e-6,
    shortEnd:!!clip && clip.duration * (1 - clip.goal) < 3.4 - 1e-6 };
}

/** Called once before discarding a completed regulation/overtime rink, never during play. */
export function keepGoalClips(goals: RecordedGoal[], period: number, goalClip: (tau:number) => ReplayClip | null) {
  const first = Math.max(0, goals.length - GOAL_REPLAY_LIMIT);
  for (let i=0; i<goals.length; i++) {
    const entry = goals[i];
    if (i < first) { entry.clip = null; entry.reason = 'limit'; continue; }
    if (entry.period !== period) continue;
    entry.clip = goalClip(entry.tau);
    entry.reason = entry.clip ? null : 'unavailable';
    // Derive warnings from the actual clip bounds, not the clock.
    Object.assign(entry, goalClipBounds(entry.clip));
  }
}
