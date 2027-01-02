export type PeriodScore = [number, number];

/**
 * The period rows for a match report. During a played block the host's `GameSim` keeps only completed rows;
 * the report shown while that block is live also needs its current row. `period` is the one-based block number.
 * A host which already published the active row (length === period) is left untouched, which keeps old and new
 * online peers interoperable without changing the wire message shape.
 *
 * `activeDelta` is used for a shootout: its row is the series tally, not the match score minus the completed
 * periods (the winner's bonus point is added only when the series is committed to the books).
 */
export function periodScoresForReport(
  completed: readonly (readonly [number, number])[],
  score: readonly [number, number],
  period: number,
  includeActive: boolean,
  activeDelta?: readonly [number, number],
): PeriodScore[] {
  const rows = completed.map((p) => [p[0], p[1]] as PeriodScore);
  if (!includeActive || rows.length >= Math.max(1, period)) return rows;
  const totals = rows.reduce((sum, p) => [sum[0] + p[0], sum[1] + p[1]] as PeriodScore, [0, 0] as PeriodScore);
  const active = activeDelta
    ? [activeDelta[0], activeDelta[1]] as PeriodScore
    : [score[0] - totals[0], score[1] - totals[1]] as PeriodScore;
  return [...rows, active];
}
