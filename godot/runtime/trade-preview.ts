// An isolated, non-mutating view of the original trade desk's live verdict.
import { tradeVerdict } from '../../src/game/state';
import { clearTradeCache } from '../../src/game/ai';
import { setCurrentLeague } from '../../src/brand';
export function preview(input:string,raw:string):string {
  const state=JSON.parse(input),a=JSON.parse(raw),give=a.give,get=a.get;
  if(!state?.teams?.[state.userTeamId]||!state.players||typeof a.partner!=='string'||a.partner===state.userTeamId||!state.teams[a.partner]||!Array.isArray(give)||!Array.isArray(get)||give.length>3||get.length>3||new Set(give).size!==give.length||new Set(get).size!==get.length||give.some((id:unknown)=>typeof id!=='string'||state.players[id]?.teamId!==state.userTeamId)||get.some((id:unknown)=>typeof id!=='string'||state.players[id]?.teamId!==a.partner)||!Number.isFinite(a.cash)||Math.abs(a.cash)>200000000)throw new Error('Недопустимые участники или сумма обмена');
  setCurrentLeague(state.league?.name,state.league?.farm);clearTradeCache();
  const old=Math.random;Math.random=()=>{throw new Error('Оценка обмена не должна расходовать случайность');};
  try{return JSON.stringify(tradeVerdict(state,a.partner,give,get,a.cash));}finally{Math.random=old;clearTradeCache();}
}
