// Presentation only: deterministically re-run a saved match journal without committing or revealing future blocks.
import { makeUserSim } from '../../src/game/state';
import { isUnavailable } from '../../src/game/medical';
import { cloneLineup } from '../../src/game/lineupEdit';
import { buildRinkTimeline } from '../../src/game/rinkPlayback';
import { applyEvent, foldEvents } from '../../src/game/live';
import { blockLen } from '../../src/game/engine';
import { intermissionHints } from '../../src/game/assistant';
import { applyLiveInterventions } from './live-coaching';
import { applyLiveInterventions as applyLiveV3, manualEmptyStates } from './live-coaching-v3';
import { applyLiveInterventions as applyLiveV4 } from './live-coaching-v4';
import { installLiveSnapshots } from './live-snapshot-v5';
import { applyIntermissionPP, validIntermissionPP } from './intermission-pp-v6';
import { applyIntermissionSwap, validIntermissionSwap } from './intermission-swap-v7';

export function prepare(input: string, adviceOnly=false, statsOnly=false): string {
  const state=JSON.parse(input),j=state.godotMatch;
  if(!j||state.phase==='offseason'||!Array.isArray(j.steps)||j.steps.length<1||j.steps.length>34)throw new Error('Нет сыгранного периода');
  if(adviceOnly&&(j.revealPending||!['playing','ot'].includes(j.view?.status)))throw new Error('Советы доступны только после просмотра периода');
  if(adviceOnly&&statsOnly)throw new Error('Несовместимые режимы просмотра');
  if(statsOnly&&(j.revealPending||!['playing','ot','so','done'].includes(j.view?.status)))throw new Error('Статистика доступна только после просмотра отрезка');
  const summary=adviceOnly||statsOnly;
  const game=(state.schedule[state.day]??[]).find((g:any)=>g.id===j.gameId&&!g.played&&(g.home===state.userTeamId||g.away===state.userTeamId));
  if(!game)throw new Error('Матч не найден');
  let rng=j.seed>>>0;const random=Math.random,now=Date.now;
  Math.random=()=>{rng=(Math.imul(rng,1664525)+1013904223)>>>0;return rng/4294967296;};Date.now=()=>j.now;
  try {
    const sim=makeUserSim(state,game).sim,side=game.home===state.userTeamId?0:1;
    if(j.version>=5)installLiveSnapshots(sim);
    // Record the actual bench at each event, including original events retained by a replan.
    // Never use the precomputed end-of-period bench as the currently visible bench.
    const atEvent=new WeakMap<object,any>(), raw=sim as any, push=raw.push;
    const bench=()=>({lineup:cloneLineup(sim.team(side).lineup),backupAvailable:!!sim.team(side).lineup.backupG&&!!state.players[sim.team(side).lineup.backupG!]&&!isUnavailable(state.players[sim.team(side).lineup.backupG!],state.phase),goalie:sim.goalies[side],timeoutUsed:sim.timeoutUsed[side],forecheck:sim.tactics[side].forecheck,style:sim.tactics[side].style,shortBench:sim.shortBench[side]});
    if(!summary)raw.push=function(...args:any[]){const count=this.events.length;push.apply(this,args);if(this.events.length>count)atEvent.set(this.events[this.events.length-1],bench());};
    let start=0,end=0,before=[0,0],events:any[]=[],kind='',liveBefore:any,liveAfter:any[]=[],benchBefore:any,benchAfter:any[]=[],shotsBefore:any[]=[],shotsAfter:any[]=[];
    for(const step of j.steps){
      if(!step||typeof step!=='object'||sim.status==='done'||!['balanced','aggressive','trap'].includes(step.forecheck)||!['balanced','shoot','cycle'].includes(step.style)||!['normal','early','never'].includes(step.pullGoalie)||typeof step.shortBench!=='boolean'||typeof step.emptyNet!=='boolean'||typeof step.timeout!=='boolean'||typeof step.swapGoalie!=='boolean')throw new Error('Недопустимое решение на скамейке');
      start=sim.sec;before=[...sim.score];kind=sim.status;
      if(j.version>=6)applyIntermissionPP(sim,step,state,side);
      if(j.version>=7)applyIntermissionSwap(sim,step,state,side);
      sim.setTactics(side,{forecheck:step.forecheck,style:step.style,pullGoalie:step.pullGoalie});sim.setShortBench(side,step.shortBench);sim.setForceEmptyNet(side,step.emptyNet);
      if(step.timeout&&!sim.useTeamTimeout(side,sim.sec))throw new Error('Тайм-аут уже использован');
      if(step.swapGoalie){const L=cloneLineup(sim.team(side).lineup);if(!L.backupG||!state.players[L.backupG]||isUnavailable(state.players[L.backupG],state.phase))throw new Error('Запасной вратарь недоступен');const old=L.starterG;L.starterG=L.backupG;L.backupG=old;sim.setLineup(side,L);sim.setGoalie(side,L.starterG);}
      if(!adviceOnly)benchBefore=bench();
      const live=summary?null:foldEvents(sim.events,game.home);
      const visible=()=>JSON.parse(JSON.stringify({score:live!.score,shots:live!.shots,xg:live!.xg,dangerShots:live!.dangerShots,hits:live!.hits,pim:live!.pim,ppGoals:live!.ppGoals,ppChances:live!.ppChances,periods:live!.periods,goalies:live!.goalies,penUntil:live!.penUntil,box:live!.box}));
      if(!summary){liveBefore=visible();shotsBefore=[...live!.shotMap];}
      if(sim.status==='so'){const candidates=sim.shootoutCandidates(side),selected=step.shooters??[];if(!Array.isArray(selected)||selected.length>3||new Set(selected).size!==selected.length||selected.some((id:string)=>!candidates.includes(id)))throw new Error('Недопустимые исполнители буллитов');const order=[...selected];for(const id of candidates)if(order.length<3&&!order.includes(id))order.push(id);sim.soOrder[side]=order;events=sim.simShootout();}
      else if(sim.status==='ot')events=sim.simOT();else events=sim.simPeriod();
      events=(j.version>=4?applyLiveV4:j.version===3?applyLiveV3:applyLiveInterventions)(sim,step,state,game,events,start,kind);end=sim.sec;
      if(!summary){
        shotsAfter=[];
        liveAfter=events.map(e=>{const count=live!.shotMap.length;applyEvent(live!,e,game.home);shotsAfter.push(live!.shotMap.length>count?live!.shotMap[live!.shotMap.length-1]:null);return visible();});
        let last=JSON.stringify(benchBefore);
        benchAfter=events.map(e=>{const b=atEvent.get(e);if(!b)throw new Error('Нет состояния скамейки для события');const key=JSON.stringify(b);if(key===last)return null;last=key;return b;});
      }
    }
    const view={gameId:game.id,home:game.home,away:game.away,period:sim.period,status:sim.status,score:sim.score,shots:sim.shots,stats:sim.stats,periodScores:sim.periodScores,goalie:sim.goalies[side],backup:sim.team(side).lineup.backupG,timeoutUsed:sim.timeoutUsed[side],tactics:sim.tactics[side],shortBench:sim.shortBench[side],emptyNet:sim.forceEmptyNet[side],shootoutCandidates:sim.status==='so'?sim.shootoutCandidates(side):[],events:sim.events.filter(e=>['goal','penalty','so_goal','so_miss','period_start','period_end','info'].includes(e.type)).slice(-60)};
    const randomAfter=rng;
    if(summary){
      // Rink-level faceoff tallies are not recorded by this presentation. A zero tally
      // intentionally suppresses faceoff advice rather than inventing statistics.
      const matchLive=foldEvents(sim.events,game.home),periodLive=foldEvents(events,game.home);
      // Events carry the running match score; a period tab must show goals in that block only.
      periodLive.score=[sim.score[0]-before[0],sim.score[1]-before[1]];
      const selectStats=(l:any)=>({score:l.score,shots:l.shots,xg:l.xg,dangerShots:l.dangerShots,ppGoals:l.ppGoals,ppChances:l.ppChances,pim:l.pim,hits:l.hits,goalies:l.goalies});
      const notable=(list:any[])=>list.filter(e=>e.type==='goal'||e.type==='penalty').map(e=>({type:e.type,period:e.period,time:e.time,team:e.team,player:e.player,players:e.players,strength:e.strength,pim:e.pim,text:e.text,score:e.score}));
      const history=sim.events.filter(e=>typeof e.text==='string'&&e.text.length>0).map(e=>({type:e.type,period:e.period,time:e.time,team:e.team,round:e.round,text:e.text,...(kind==='so'&&e.period===sim.period?{shootout:true}:{})}));
      const breakStats={period:selectStats(periodLive),match:selectStats(matchLive),periodEvents:notable(events),matchEvents:notable(sim.events),history,shotMap:matchLive.shotMap};
      if(statsOnly)return JSON.stringify({view,randomAfter,breakStats,kind});
      const advice=intermissionHints({live:matchLive,userIdx:side,faceoffs:[0,0],lineup:sim.team(side).lineup,P:state.players,tactics:sim.tactics[side],period:sim.period,goalieId:sim.goalies[side],shortBench:sim.shortBench[side]});
      const backup=sim.team(side).lineup.backupG;
      const backupAvailable=!!backup&&!!state.players[backup]&&!isUnavailable(state.players[backup],state.phase);
      const pp=advice.find(h=>h.action?.kind==='pp')?.action;
      const ppAvailable=j.version>=6&&pp?.kind==='pp'&&validIntermissionPP(sim,{a:pp.a,b:pp.b},state,side);
      const ppPairs=j.version>=6?sim.team(side).lineup.pp2.flatMap(a=>sim.team(side).lineup.pp1.map(b=>({a,b})).filter(p=>validIntermissionPP(sim,p,state,side))):[];
      const ppOptions={second:[...new Set(ppPairs.map(p=>p.a))],first:[...new Set(ppPairs.map(p=>p.b))]};
      const L=sim.team(side).lineup,skaters=[...L.F.flat(),...L.D.flat(),L.u20F,L.u20D].filter((id):id is string=>!!id);
      const swapOptions=j.version>=7?[...new Set(skaters.filter(a=>skaters.some(b=>validIntermissionSwap(sim,{a,b},state,side))))]:[];
      // Labels describe the revealed match-local lineup, including changes from prior periods.
      const swapPositions: Record<string,string>=Object.create(null);
      L.F.forEach((line,i)=>line.forEach((id,k)=>{if(id&&swapOptions.includes(id))swapPositions[id]=`Звено ${i+1} · место ${k+1}`;}));
      L.D.forEach((pair,i)=>pair.forEach((id,k)=>{if(id&&swapOptions.includes(id))swapPositions[id]=`Пара ${i+1} · место ${k+1}`;}));
      if(L.u20F&&swapOptions.includes(L.u20F))swapPositions[L.u20F]='13-й нападающий U20';
      if(L.u20D&&swapOptions.includes(L.u20D))swapPositions[L.u20D]='7-й защитник U20';
      const suggestion=advice.find(h=>h.action?.kind==='swap')?.action;
      const swapAvailable=j.version>=7&&suggestion?.kind==='swap'&&validIntermissionSwap(sim,{a:suggestion.a,b:suggestion.b},state,side);
      return JSON.stringify({view,randomAfter,advice,backupAvailable,breakStats,...(j.version>=6?{ppAvailable:!!ppAvailable,ppOptions}:{}),...(j.version>=7?{swapAvailable:!!swapAvailable,swapOptions,swapPositions}:{})});
    }
    const timeline=kind==='so'?[]:buildRinkTimeline(events,state.teams[game.home],state.teams[game.away],state.players,start,end);
    const blockDuration=kind==='so'?0:blockLen(kind==='ot'?(game.kind==='playoff'?'ot5':'ot3'):'reg');
    const manualEmpty=j.version>=3?{before:!!j.steps[j.steps.length-1].emptyNet,after:manualEmptyStates(j.steps[j.steps.length-1],events,state,game)}:undefined;
    return JSON.stringify({view,randomAfter,start,end,before,kind,events,timeline,liveBefore,liveAfter,shotsBefore,shotsAfter,benchBefore,benchAfter,blockDuration,...(manualEmpty?{manualEmpty}:{}),...(j.version>=4?{benchLineup:sim.team(side).lineup}:{})});
  } finally {Math.random=random;Date.now=now;}
}
