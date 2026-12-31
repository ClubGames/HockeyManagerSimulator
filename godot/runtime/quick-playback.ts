// Presentation-only reconstruction of one already simulated standalone block.
// It does not simulate, persist, or consume random numbers.
import { buildRinkTimeline } from '../../src/game/rinkPlayback';
import { applyEvent, foldEvents } from '../../src/game/live';
import type { GameEvent } from '../../src/types';

export function prepare(input:string,index:number):string {
  const data=JSON.parse(input),events:GameEvent[]=data?.result?.events,home=data?.home,away=data?.away,players=data?.players;
  if(!Array.isArray(events)||events.length>10000||!home?.id||!away?.id||home.id===away.id||!players||!Number.isInteger(index))throw new Error('Нет данных для просмотра');
  const ranges:{start:number;end:number}[]=[];let first=-1;
  for(let i=0;i<events.length;i++){
    const e=events[i];if(e.type==='period_start'){if(first!==-1)throw new Error('Незавершённый отрезок');first=i;}
    if(e.type==='period_end'){if(first<0)throw new Error('Нет начала отрезка');ranges.push({start:first,end:i+1});first=-1;}
    else if(first<0)throw new Error('Событие вне отрезка');
  }
  if(first!==-1||index<0||index>=ranges.length)throw new Error('Отрезок недоступен');
  const range=ranges[index],block=events.slice(range.start,range.end),last=block[block.length-1];
  const start=block[0].sec,end=last.sec,period=block[0].period;
  if(!Number.isFinite(start)||!Number.isFinite(end)||end<start||!Number.isInteger(period)||block.some(e=>e.period!==period))throw new Error('Некорректные события отрезка');
  const kind=data.result.so&&period===data.result.periods?'so':period>3?'ot':'playing';
  const live=foldEvents(events.slice(0,range.start),home.id),before=[...live.score],shotsBefore=[...live.shotMap];
  const visible=()=>JSON.parse(JSON.stringify({score:live.score,shots:live.shots,xg:live.xg,dangerShots:live.dangerShots,hits:live.hits,pim:live.pim,ppGoals:live.ppGoals,ppChances:live.ppChances,periods:live.periods,goalies:live.goalies,penUntil:live.penUntil,box:live.box}));
  const liveBefore=visible(),liveAfter:any[]=[],shotsAfter:any[]=[];
  for(const event of block){const n=live.shotMap.length;applyEvent(live,event,home.id);shotsAfter.push(live.shotMap.length>n?live.shotMap[live.shotMap.length-1]:null);liveAfter.push(visible());}
  const timeline=kind==='so'?[]:buildRinkTimeline(block,home,away,players,start,end);
  return JSON.stringify({count:ranges.length,index,start,end,before,kind,events:block,timeline,liveBefore,liveAfter,shotsBefore,shotsAfter,blockDuration:kind==='so'?0:kind==='ot'?300:1200});
}
