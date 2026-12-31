// Replays journalled bench decisions with the original engine's live replanning method.
// The original already simulated the block once; its RNG is deliberately consumed before each replan,
// just as in Match.tsx. This is not a frame-by-frame rink simulation.
import type { GameSim } from '../../src/game/engine';
import type { GameEvent } from '../../src/types';

type Action={elapsed:number;kind:'press'|'protect'|'timeout'};
export function applyLiveInterventions(sim:GameSim,step:any,state:any,game:any,initial:GameEvent[],start:number,kind:string):GameEvent[] {
  const actions:Action[]=step.interventions??[];
  if(!Array.isArray(actions)||actions.length>32)throw new Error('Недопустимый журнал тренерских вмешательств');
  if(actions.length && kind==='so')throw new Error('Вмешательство во время буллитов недоступно');
  let events=initial,previous=-1;const side=game.home===state.userTeamId?0:1,team=state.teams[state.userTeamId];
  for(const action of actions){
    if(!action||typeof action!=='object'||!Number.isFinite(action.elapsed)||action.elapsed<0||action.elapsed<previous||!['press','protect','timeout'].includes(action.kind))throw new Error('Недопустимое тренерское вмешательство');
    const at=start+action.elapsed;if(at>=sim.sec)throw new Error('Отрезок уже завершён');
    let count=0;while(count<events.length&&events[count].sec<=at)count++;
    if(count===0)throw new Error('Дождитесь начала отрезка');
    if(kind==='ot'&&events.slice(0,count).some(e=>e.type==='goal'))throw new Error('Овертайм уже завершён голом');
    const revealed=events.slice(0,count);
    const updated=sim.replanLivePeriod(revealed,at,state.userTeamId,()=>{
      if(action.kind==='timeout'){
        if(!sim.useTeamTimeout(side,at))throw new Error('Тайм-аут уже использован');
        return `⏱ ТАЙМ-АУТ (30 сек) «${team.name}» — тренерский штаб сбивает кураж соперника и выпускает лидеров!`;
      }
      if(action.kind==='press'){
        if(sim.tactics[side].forecheck==='aggressive'&&sim.tactics[side].style==='shoot')throw new Error('Команда уже играет в атаку');
        sim.setForecheck(side,'aggressive');sim.setAttackStyle(side,'shoot');
        return `Тренерский мостик «${team.short}»: ВСЕ ВПЕРЁД! Агрессивный прессинг и броски с любых позиций.`;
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
