// The match commentator's lines (Russian broadcast style) — pure logic, run with: npx tsx scripts/commentator-test.ts
import assert from 'node:assert/strict';
import { goalLine, penaltyLine, shootoutGoalLine, kickoffLine, finalLine, lineForEvent, type CommentContext } from '../src/game/commentator';
import type { GameEvent, Player, Team } from '../src/types';

const home = { id: 'vyuga', name: 'Вьюга' } as Team;
const away = { id: 'groza', name: 'Гроза' } as Team;
const player = (id: string, name: string): Player => ({ id, name } as Player);
const players = { a: player('a', 'Виталий Бочкарёв'), b: player('b', 'Тайлер Кингсли') };
const ctx: CommentContext = { players, home, away };

{
  const e = { type: 'goal', team: 'vyuga', player: 'a', score: [4, 2] } as GameEvent;
  assert.equal(goalLine(e, ctx), 'Гол! Виталий Бочкарёв! «Вьюга» — счёт 4:2!');
}
{
  // away team, no score (a replayed highlight: the header is enough)
  const e = { type: 'goal', team: 'groza', player: 'b' } as GameEvent;
  assert.equal(goalLine(e, ctx), 'Гол! Тайлер Кингсли! «Гроза»!');
}
{
  // a penalty-shot goal (the engine stores it as a goal too) — same line
  const e = { type: 'goal', team: 'groza', player: 'b', score: [2, 2] } as GameEvent;
  assert.equal(goalLine(e, ctx), 'Гол! Тайлер Кингсли! «Гроза» — счёт 2:2!');
}
{
  const e = { type: 'penalty', team: 'vyuga', player: 'b', pim: 2 } as GameEvent;
  assert.equal(penaltyLine(e, ctx), 'Штраф! Тайлер Кингсли!');
}
{
  const e = { type: 'penalty', team: 'groza', player: 'b', pim: 5 } as GameEvent;
  assert.equal(penaltyLine(e, ctx), 'Большой штраф! Тайлер Кингсли!');
}
{
  const e = { type: 'penalty', team: 'vyuga', player: 'b', pim: 2, ejected: true } as GameEvent;
  assert.equal(penaltyLine(e, ctx), 'Удаление! Тайлер Кингсли!');
}
{
  const e = { type: 'so_goal', team: 'vyuga', player: 'a', so: [2, 0] } as GameEvent;
  assert.equal(shootoutGoalLine(e, ctx), 'Гол в большинстве! Виталий Бочкарёв! «Вьюга» — серия 2:0!');
}
{
  assert.equal(kickoffLine(ctx), 'Начинается матч! «Вьюга» против «Гроза»!');
}
{
  assert.equal(finalLine([4, 2], ctx), 'Матч окончен! «Вьюга» — счёт 4:2!');
  assert.equal(finalLine([2, 4], ctx), 'Матч окончен! «Гроза» — счёт 2:4!');
}
{
  assert.equal(lineForEvent({ type: 'goal', team: 'vyuga', player: 'a', score: [1, 0] } as GameEvent, ctx), 'Гол! Виталий Бочкарёв! «Вьюга» — счёт 1:0!');
  assert.equal(lineForEvent({ type: 'penalty', team: 'vyuga', player: 'b', pim: 2 } as GameEvent, ctx), 'Штраф! Тайлер Кингсли!');
  assert.equal(lineForEvent({ type: 'shot', team: 'vyuga', player: 'a' } as GameEvent, ctx), null);
  assert.equal(lineForEvent({ type: 'period_end', team: null } as GameEvent, ctx), null);
}
{
  // tolerate a missing player gracefully (the report shows old event shapes) — no line without a name
  assert.equal(goalLine({ type: 'goal', team: 'vyuga', player: 'zzz' } as GameEvent, ctx), null);
  assert.equal(penaltyLine({ type: 'penalty', team: 'vyuga', player: 'zzz', pim: 2 } as GameEvent, ctx), null);
  // an unknown team id still says something — the house team is named so the line never breaks
  assert.equal(goalLine({ type: 'goal', team: 'unknown-team', player: 'a' } as GameEvent, ctx), 'Гол! Виталий Бочкарёв! «Вьюга»!');
}
console.log('✓ commentator-test: all checks passed');
