// The task list is derived on a throwaway copy. Some original helpers lazily initialize
// scouting; a read-only UI refresh must not silently change the saved career.
import { buildInbox, dismissInboxTask } from '../../src/game/inbox';
import { setCurrentLeague } from '../../src/brand';
function parse(input:string):any {
  const state=JSON.parse(input);
  if(!state || !state.teams || !state.players || !Array.isArray(state.schedule) || typeof state.userTeamId!=='string' || !state.teams[state.userTeamId]) throw new Error('Некорректное состояние карьеры');
  setCurrentLeague(state.league?.name,state.league?.farm);
  return state;
}
export function list(input:string):string {
  return JSON.stringify(buildInbox(parse(input)));
}
export function dismiss(input:string,id:string):string {
  if(typeof id!=='string'||!id||id.length>512)throw new Error('Недопустимая задача');
  const task=buildInbox(parse(input)).find(t=>t.id===id);
  if(!task||['press','event','preseason'].includes(task.kind))throw new Error('Задача больше не доступна для скрытия');
  const state=parse(input);dismissInboxTask(state,id);return JSON.stringify(state);
}
