// Replays journalled bench decisions with the original engine's live replanning method.
// The original already simulated the block once; its RNG is deliberately consumed before each replan,
// just as in Match.tsx. This is not a frame-by-frame rink simulation.
import type { GameSim } from '../../src/game/engine';
import type { GameEvent } from '../../src/types';
import { cloneLineup } from '../../src/game/lineupEdit';
import { isUnavailable } from '../../src/game/medical';
import { FORECHECK_INFO, ATTACK_STYLE_INFO } from '../../src/game/chemistry';

type Action={elapsed:number;kind:string};
const pullNote=(team:any)=>`⚡ ПУСТЫЕ ВОРОТА! «${team.short}» меняет вратаря на шестого полевого игрока!`;
const returnNote=(team:any)=>`Вратарь «${team.short}» возвращается в ворота.`;
/** Recover the user-visible state without reading the precomputed future. */
export function manualEmptyStates(step:any,events:GameEvent[],state:any,game:any):boolean[] {
  let empty=!!step.emptyNet;const team=state.teams[state.userTeamId],side=game.home===state.userTeamId?0:1;
  return events.map(e=>{
    if(empty&&e.type==='goal'&&e.team===state.userTeamId&&e.score&&e.score[side]>=e.score[1-side])empty=false;
    if(e.type==='info'&&e.team===state.userTeamId&&e.text===pullNote(team))empty=true;
    else if(e.type==='info'&&e.team===state.userTeamId&&e.text===returnNote(team))empty=false;
    return empty;
  });
}

export function applyLiveInterventions(sim:GameSim,step:any,state:any,game:any,initial:GameEvent[],start:number,kind:string):GameEvent[] {
  const actions:Action[]=step.interventions??[];
  if(!Array.isArray(actions)||actions.length>32)throw new Error('Недопустимый журнал тренерских вмешательств');
  if(actions.length && kind==='so')throw new Error('Вмешательство во время буллитов недоступно');
  let events=initial,previous=-1;const side=game.home===state.userTeamId?0:1,team=state.teams[state.userTeamId];
  for(const action of actions){
    if(!action||typeof action!=='object'||!Number.isFinite(action.elapsed)||action.elapsed<0||action.elapsed<previous||!['press','protect','timeout','fore_balanced','fore_aggressive','fore_trap','style_balanced','style_shoot','style_cycle','bench_short','bench_full','pull','return','goalie','swap_12','swap_13','swap_14','swap_23','swap_24','swap_34'].includes(action.kind))throw new Error('Недопустимое тренерское вмешательство');
    const at=start+action.elapsed;if(at>=sim.sec)throw new Error('Отрезок уже завершён');
    let count=0;while(count<events.length&&events[count].sec<=at)count++;
    if(count===0)throw new Error('Дождитесь начала отрезка');
    if(kind==='ot'&&events.slice(0,count).some(e=>e.type==='goal'))throw new Error('Овертайм уже завершён голом');
    const revealed=events.slice(0,count),states=manualEmptyStates(step,revealed,state,game),empty=states.length?states[states.length-1]:!!step.emptyNet;
    const updated=sim.replanLivePeriod(revealed,at,state.userTeamId,()=>{
      // The original snapshot does not include forceEmptyNet; restore it from the revealed events.
      sim.setForceEmptyNet(side,empty);
      if(action.kind==='timeout'){
        if(!sim.useTeamTimeout(side,at))throw new Error('Тайм-аут уже использован');
        return `⏱ ТАЙМ-АУТ (30 сек) «${team.name}» — тренерский штаб сбивает кураж соперника и выпускает лидеров!`;
      }
      if(action.kind==='press'){
        if(sim.tactics[side].forecheck==='aggressive'&&sim.tactics[side].style==='shoot')throw new Error('Команда уже играет в атаку');
        sim.setForecheck(side,'aggressive');sim.setAttackStyle(side,'shoot');
        return `Тренерский мостик «${team.short}»: ВСЕ ВПЕРЁД! Агрессивный прессинг и броски с любых позиций.`;
      }
      if(action.kind.startsWith('fore_')){
        const value=action.kind.slice(5) as 'balanced'|'aggressive'|'trap';if(sim.tactics[side].forecheck===value)throw new Error('Форчек уже выбран');
        sim.setForecheck(side,value);return `Тренерский мостик «${team.short}»: система форчекинга → ${FORECHECK_INFO[value].label}`;
      }
      if(action.kind.startsWith('style_')){
        const value=action.kind.slice(6) as 'balanced'|'shoot'|'cycle';if(sim.tactics[side].style===value)throw new Error('Стиль атаки уже выбран');
        sim.setAttackStyle(side,value);return `Тренерский мостик «${team.short}»: акцент в атаке → ${ATTACK_STYLE_INFO[value].label}`;
      }
      if(action.kind==='bench_short'||action.kind==='bench_full'){
        const on=action.kind==='bench_short';if(sim.shortBench[side]===on)throw new Error('Режим скамейки уже выбран');sim.setShortBench(side,on);
        return on?`Тренерский мостик «${team.short}»: игра в три звена — четвёртое садится на скамейку.`:`Тренерский мостик «${team.short}»: снова в четыре звена.`;
      }
      if(action.kind==='pull'||action.kind==='return'){
        const on=action.kind==='pull';if(empty===on)throw new Error(on?'Вратарь уже снят':'Вратарь уже в воротах');sim.setForceEmptyNet(side,on);return on?pullNote(team):returnNote(team);
      }
      if(action.kind.startsWith('swap_')){
        const i=Number(action.kind[5])-1,j=Number(action.kind[6])-1,L=cloneLineup(sim.team(side).lineup);
        if(!L.F[i]||!L.F[j]||!L.D[i%3]||!L.D[j%3])throw new Error('Звенья недоступны');
        [L.F[i],L.F[j]]=[L.F[j],L.F[i]];[L.D[i%3],L.D[j%3]]=[L.D[j%3],L.D[i%3]];sim.setLineup(side,L);
        return `Тренерский мостик «${team.short}»: звенья ${i+1} и ${j+1} поменялись местами.`;
      }
      if(action.kind==='goalie'){
        const L=cloneLineup(sim.team(side).lineup);if(!L.backupG||!state.players[L.backupG]||isUnavailable(state.players[L.backupG],state.phase))throw new Error('Запасной вратарь недоступен');
        const old=L.starterG;L.starterG=L.backupG;L.backupG=old;sim.setLineup(side,L);sim.setGoalie(side,L.starterG);
        const name=state.players[L.starterG]?.name??'бэкап';return `🔄 Замена вратаря «${team.short}»: в игру вступает ${name}!`;
      }
      if(sim.tactics[side].forecheck==='trap'&&sim.tactics[side].style==='cycle'&&sim.shortBench[side])throw new Error('Команда уже удерживает счёт');
      sim.setForecheck(side,'trap');sim.setAttackStyle(side,'cycle');sim.setShortBench(side,true);
      return `Тренерский мостик «${team.short}»: закрываемся — ловушка в средней зоне, держим шайбу, три звена.`;
    });
    if(!updated)throw new Error('Невозможно пересчитать отрезок');
    // This identity check is important: the original stores snapshots by event identity.
    if(revealed.some((e,i)=>updated[i]!==e))throw new Error('Уже показанные события изменились');
    events=updated;previous=action.elapsed;
  }
  return events;
}
