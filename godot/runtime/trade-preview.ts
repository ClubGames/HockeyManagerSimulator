// Isolated, read-only views of the original trade desk. No save or career RNG is touched.
import { tradeVerdict } from '../../src/game/state';
import { clearTradeCache, tradeWindow, getTradeWindowsSchedule, tradeValue, CASH_PER_VALUE } from '../../src/game/ai';
import { asScouted } from '../../src/game/scouting';
import { countRosterLegionnaires, isLegionnaire, teamForeignLimit } from '../../src/game/legionnaires';
import { payroll } from '../../src/game/ratings';
import { clubPayrollBudget, signingHardCap, teamSalaryCap } from '../../src/game/cap';
import { setCurrentLeague } from '../../src/brand';
function input(stateText:string,raw:string) {
  const state=JSON.parse(stateText),a=JSON.parse(raw),give=a.give,get=a.get;
  if(!state?.teams?.[state.userTeamId]||!state.players||typeof a.partner!=='string'||a.partner===state.userTeamId||!state.teams[a.partner]||!Array.isArray(give)||!Array.isArray(get)||give.length>3||get.length>3||new Set(give).size!==give.length||new Set(get).size!==get.length||give.some((id:unknown)=>typeof id!=='string'||state.players[id]?.teamId!==state.userTeamId)||get.some((id:unknown)=>typeof id!=='string'||state.players[id]?.teamId!==a.partner)||!Number.isFinite(a.cash)||Math.abs(a.cash)>200000000)throw new Error('Недопустимые участники или сумма обмена');
  setCurrentLeague(state.league?.name,state.league?.farm);return {state,a,give,get};
}
function read<T>(f:()=>T):T {
  clearTradeCache();const old=Math.random;Math.random=()=>{throw new Error('Оценка обмена не должна расходовать случайность');};
  try{return f();}finally{Math.random=old;clearTradeCache();}
}
export function preview(inputText:string,raw:string):string {
  const {state,a,give,get}=input(inputText,raw);
  return JSON.stringify(read(()=>tradeVerdict(state,a.partner,give,get,a.cash)));
}
/** The original trade bar's financial, roster and scouted-value projections. */
export function details(inputText:string,raw:string):string {
  const {state,a,give,get}=input(inputText,raw);
  return JSON.stringify(read(()=>{
    const user=state.teams[state.userTeamId],partner=state.teams[a.partner],P=state.players,after=user.players.filter((id:string)=>!give.includes(id)).concat(get);
    const dead=state.phase==='offseason'?0:(user.deadCap??0),beforePayroll=payroll(user.players,P)+dead,afterPayroll=payroll(after,P)+dead,cap=teamSalaryCap(state,user.id),hard=signingHardCap(state,user.id),clubCap=clubPayrollBudget(state,user.id);
    const salaryDump=beforePayroll>hard&&afterPayroll<=beforePayroll-5000000,capBlocked=afterPayroll>hard&&!salaryDump,clubDebt=clubCap!==null?Math.max(0,afterPayroll-clubCap):0;
    const foreignLimit=teamForeignLimit(user,state.league.foreignLimit),beforeForeign=countRosterLegionnaires(user.players,P),afterForeign=countRosterLegionnaires(after,P);
    const foreignBlocked=foreignLimit!==null&&afterForeign>foreignLimit&&(afterForeign>beforeForeign||get.some((id:string)=>isLegionnaire(P[id])));
    const giveValue=give.reduce((n:number,id:string)=>n+tradeValue(P[id]),0)+Math.max(0,a.cash)/CASH_PER_VALUE;
    const getValue=get.reduce((n:number,id:string)=>n+tradeValue(asScouted(state,P[id])),0)+Math.max(0,-a.cash)/CASH_PER_VALUE;
    return {window:tradeWindow(state),windows:getTradeWindowsSchedule(state),beforePayroll,afterPayroll,cap,clubDebt,salaryDump,capBlocked,foreignLimit,beforeForeign,afterForeign,foreignBlocked,giveValue,getValue,userBudget:user.budget,partnerBudget:partner.budget};
  }));
}
