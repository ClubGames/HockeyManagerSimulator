// The match commentator: the lines the broadcast voice speaks at the match's notable moments, built out of the
// match's own events (pure logic, no React; the voice lives in components/sound/useCommentator.ts).
// The lines are deterministic per event: the live match and the report's 3D replay of the same goal agree.
import type { GameEvent, Player, Team } from '../types';

export interface CommentContext {
  players: Record<string, Player>;
  home: Team;
  away: Team;
}

const quote = (s: string) => `«${s}»`;

function teamOfEvent(e: GameEvent, ctx: CommentContext): Team | null {
  if (e.team === ctx.home.id) return ctx.home;
  if (e.team === ctx.away.id) return ctx.away;
  return null;
}

/** "Гол! Виталий Бочкарёв! «Северогорск» — теперь счёт 4:2." */
export function goalLine(e: GameEvent, ctx: CommentContext): string | null {
  const scorer = e.player ? ctx.players[e.player]?.name : undefined;
  if (!scorer) return null;
  const team = teamOfEvent(e, ctx) ?? ctx.home;
  const sc = e.score;
  return `Гол! ${scorer}! ${quote(team.name)}${sc ? ` — счёт ${sc[0]}:${sc[1]}` : ''}!`;
}

/** "Гол в большинстве! Иван Петров! «Северогорск» — серия 1:0." */
export function shootoutGoalLine(e: GameEvent, ctx: CommentContext): string | null {
  const scorer = e.player ? ctx.players[e.player]?.name : undefined;
  if (!scorer) return null;
  const team = teamOfEvent(e, ctx) ?? ctx.home;
  const so = e.so;
  return `Гол в большинстве! ${scorer}! ${quote(team.name)}${so ? ` — серия ${so[0]}:${so[1]}` : ''}!`;
}

/** "Удаление! Ростислав Ястребов!" / "Штраф! Тайлер Кингсли!" / "Большой штраф! Андрей Никифоров!". */
export function penaltyLine(e: GameEvent, ctx: CommentContext): string | null {
  const player = e.player ? ctx.players[e.player]?.name : undefined;
  if (!player) return null;
  if (e.ejected) return `Удаление! ${player}!`;
  if ((e.pim ?? 0) >= 5) return `Большой штраф! ${player}!`;
  return `Штраф! ${player}!`;
}

/** The broadcast's opening line: "Начинается матч! «Северогорск» против «Громовск»!". */
export function kickoffLine(ctx: CommentContext): string {
  return `Начинается матч! ${quote(ctx.home.name)} против ${quote(ctx.away.name)}!`;
}

/** "Матч окончен! «Северогорск» — 4:2!" */
export function finalLine(score: [number, number], ctx: CommentContext): string {
  const winner = score[0] > score[1] ? ctx.home : ctx.away;
  return `Матч окончен! ${quote(winner.name)} — счёт ${score[0]}:${score[1]}!`;
}

/** One line for one moment of the live match (the event the match speaks); null — no line. */
export function lineForEvent(e: GameEvent, ctx: CommentContext): string | null {
  switch (e.type) {
    case 'goal': return goalLine(e, ctx);
    case 'so_goal': return shootoutGoalLine(e, ctx);
    case 'penalty': return penaltyLine(e, ctx);
    default: return null;
  }
}
