/**
 * The scene after the final siren: what kind (matchOutro.ts outroSpecOf / careerOutroInfo, copied here so the runtime does
 * not pull in the 3D arena; godot/tests/match-outro checks the copy against the original).
 */
export type OutroKind = 'win' | 'series' | 'cup';
export type OutroSpec = { winner: 0 | 1; kind: OutroKind; score: [number, number]; end?: 'ot' | 'so'; star?: string | null; series?: [number, number]; cup?: string; season?: string };
export type OutroContext = {
  home: string; away: string;
  series?: { high: string; low: string; wins: [number, number]; final: boolean } | null;
  cup?: string; season?: string;
  teamOf: (id: string) => string | null | undefined;
};
export type OutroInfo = Pick<OutroContext, 'series' | 'cup' | 'season'>;

export function outroSpecOf(res: { homeScore: number; awayScore: number; ot?: boolean; so?: boolean; stars?: string[] }, ctx: OutroContext): OutroSpec {
  const winner: 0 | 1 = res.homeScore >= res.awayScore ? 0 : 1;
  const wId = winner ? ctx.away : ctx.home;
  let kind: OutroKind = 'win', series: [number, number] | undefined;
  const s = ctx.series;
  if (s) {
    const wins: [number, number] = [s.wins[0], s.wins[1]];
    wins[wId === s.high ? 0 : 1]++;
    const homeHigh = ctx.home === s.high;
    series = homeHigh ? wins : [wins[1], wins[0]];
    if (Math.max(...wins) >= 4) kind = s.final ? 'cup' : 'series';
  }
  const star = res.stars?.find(id => ctx.teamOf(id) === wId) ?? null;
  return { winner, kind, score: [res.homeScore, res.awayScore], end: res.so ? 'so' : res.ot ? 'ot' : undefined, star, series, cup: ctx.cup, season: ctx.season };
}

export function careerOutroInfo(s: { playoffs?: { series: { id: number; round: number; high: string; low: string; wins: [number, number] }[] } | null; league: { season: string } }, game: { kind?: string; seriesId: number | null }): OutroInfo {
  const sr = game.kind === 'playoff' && game.seriesId != null ? s.playoffs?.series.find((x) => x.id === game.seriesId) : undefined;
  return { series: sr ? { high: sr.high, low: sr.low, wins: [sr.wins[0], sr.wins[1]], final: sr.round === 3 } : null, cup: 'Кубок Гагарина', season: s.league.season };
}
