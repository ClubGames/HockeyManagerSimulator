import {build} from 'esbuild';import vm from 'node:vm';import assert from 'node:assert/strict';import {createHash} from 'node:crypto';
import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';import {spawnSync} from 'node:child_process';
const dir=mkdtempSync(join(tmpdir(),'hms-live-coach-'));
try{
 const file=join(dir,'original.mjs');await build({stdin:{contents:`export * as game from './src/game/state';export * as edit from './src/game/lineupEdit';export {clearTradeCache} from './src/game/ai';export {__godotResetPressSeq} from './src/game/press';export {FORECHECK_INFO,ATTACK_STYLE_INFO} from './src/game/chemistry';export {manualEmptyStates} from './godot/runtime/live-coaching-v4';export {installLiveSnapshots} from './godot/runtime/live-snapshot-v5';export {foldEvents,applyEvent} from './src/game/live';export {intermissionHints} from './src/game/assistant';export {isUnavailable} from './src/game/medical';export {promoteToPP1,swapInLineup} from './src/game/assistant';export {validIntermissionSwap} from './godot/runtime/intermission-swap-v7';export {validIntermissionPP} from './godot/runtime/intermission-pp-v6';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent',plugins:[{name:'exports',setup(b){b.onLoad({filter:/[\\/]src[\\/]game[\\/]press\.ts$/},a=>({loader:'ts',contents:readFileSync(a.path,'utf8')+'\nexport function __godotResetPressSeq(){pressSeq=1;}'}));b.onLoad({filter:/[\\/]src[\\/]game[\\/]state\.ts$/},a=>({loader:'ts',contents:readFileSync(a.path,'utf8')+'\nexport function __godotSetNewsId(n:number){newsId=n;}'}));}}]});
 const {game,edit,clearTradeCache,__godotResetPressSeq,FORECHECK_INFO,ATTACK_STYLE_INFO,manualEmptyStates,installLiveSnapshots,foldEvents,applyEvent,intermissionHints,isUnavailable,promoteToPP1,validIntermissionPP,swapInLineup,validIntermissionSwap}=await import(pathToFileURL(file));const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 roster.teams=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.gamesPerTeam=8;delete roster.calendarEvents;const keep=new Set([...roster.teams.flatMap(t=>t.players),...roster.freeAgents]);roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>keep.has(id)));
 const initial=game.createGameState(roster,roster.teams[0].id);initial.preseason.done=true;initial.day=initial.schedule.findIndex(day=>day.some(g=>g.home===initial.userTeamId||g.away===initial.userTeamId));
 const id=initial.schedule[initial.day].find(g=>g.home===initial.userTeamId||g.away===initial.userTeamId).id,now=1700000000000;
 const legacy=readFileSync('godot/assets/runtime/career-kernel.js','utf8'),live=readFileSync('godot/assets/runtime/live-career-v7.js','utf8'),timeline=readFileSync('godot/assets/runtime/match-timeline.js','utf8');
 const legacyVM=vm.createContext({}),liveVM=vm.createContext({}),timelineVM=vm.createContext({});vm.runInContext(legacy,legacyVM);vm.runInContext(live,liveVM);vm.runInContext(timeline,timelineVM);
 const apply=(ctx,state,steps,commit,seed)=>JSON.parse(ctx.HockeyCareerKernel.apply(JSON.stringify(state),'coachMatch',seed,now,JSON.stringify({gameId:id,steps,commit})));
 const simple=()=>({forecheck:'balanced',style:'balanced',pullGoalie:'normal',shortBench:false,emptyNet:false,timeout:false,swapGoalie:false,shooters:[]});
 function reference(base,steps,commit,seed,adviceOnly=false,shotsAudit=false,statsAudit=false){
  let rng=seed;const old=Math.random,time=Date.now;Math.random=()=>{rng=(Math.imul(rng,1664525)+1013904223)>>>0;return rng/4294967296};Date.now=()=>now;
  try{
   clearTradeCache();const s=structuredClone(base);game.__godotSetNewsId(Math.max(0,...s.news.map(n=>n.id))+1);game.store.set(s);const g=s.schedule[s.day].find(g=>g.id===id),sim=game.makeUserSim(s,g).sim,side=g.home===s.userTeamId?0:1,team=s.teams[s.userTeamId];installLiveSnapshots(sim);
   let lastEvents=[],beforeScore=[0,0],lastKind='';
   for(const step of steps){
    beforeScore=[...sim.score];lastKind=sim.status;const start=sim.sec;if(step.ppChange)sim.setLineup(side,promoteToPP1(sim.team(side).lineup,step.ppChange.a,step.ppChange.b));if(step.swapChange)sim.setLineup(side,swapInLineup(sim.team(side).lineup,step.swapChange.a,step.swapChange.b));sim.setTactics(side,{forecheck:step.forecheck,style:step.style,pullGoalie:step.pullGoalie});sim.setShortBench(side,step.shortBench);sim.setForceEmptyNet(side,step.emptyNet);
    if(step.timeout)sim.useTeamTimeout(side,sim.sec);if(step.swapGoalie){const L=edit.cloneLineup(sim.team(side).lineup),old=L.starterG;L.starterG=L.backupG;L.backupG=old;sim.setLineup(side,L);sim.setGoalie(side,L.starterG);}
    let ev;if(sim.status==='so'){const order=[...step.shooters];for(const candidate of sim.shootoutCandidates(side))if(order.length<3&&!order.includes(candidate))order.push(candidate);sim.soOrder[side]=order;ev=sim.simShootout();}else if(sim.status==='ot')ev=sim.simOT();else ev=sim.simPeriod();
    for(const a of step.interventions??[]){const at=start+a.elapsed;let n=0;while(n<ev.length&&ev[n].sec<=at)n++;const seen=ev.slice(0,n),prefix=JSON.stringify(seen);
     let empty=!!step.emptyNet;
     for(const e of seen){
      if(empty&&e.type==='goal'&&e.team===s.userTeamId&&e.score&&e.score[side]>=e.score[1-side])empty=false;
      if(e.type==='info'&&e.team===s.userTeamId&&e.text===`⚡ ПУСТЫЕ ВОРОТА! «${team.short}» меняет вратаря на шестого полевого игрока!`)empty=true;
      else if(e.type==='info'&&e.team===s.userTeamId&&e.text===`Вратарь «${team.short}» возвращается в ворота.`)empty=false;
     }
     ev=sim.replanLivePeriod(seen,at,s.userTeamId,()=>{
      sim.setForceEmptyNet(side,empty);
      if(a.kind.startsWith('fore_')){const value=a.kind.slice(5);sim.setForecheck(side,value);return `Тренерский мостик «${team.short}»: система форчекинга → ${FORECHECK_INFO[value].label}`;}
      if(a.kind.startsWith('style_')){const value=a.kind.slice(6);sim.setAttackStyle(side,value);return `Тренерский мостик «${team.short}»: акцент в атаке → ${ATTACK_STYLE_INFO[value].label}`;}
      if(a.kind==='bench_short'||a.kind==='bench_full'){const on=a.kind==='bench_short';sim.setShortBench(side,on);return on?`Тренерский мостик «${team.short}»: игра в три звена — четвёртое садится на скамейку.`:`Тренерский мостик «${team.short}»: снова в четыре звена.`;}
      if(a.kind==='pull'||a.kind==='return'){const on=a.kind==='pull';sim.setForceEmptyNet(side,on);return on?`⚡ ПУСТЫЕ ВОРОТА! «${team.short}» меняет вратаря на шестого полевого игрока!`:`Вратарь «${team.short}» возвращается в ворота.`;}
      if(a.kind.startsWith('swap_')){const i=Number(a.kind[5])-1,j=Number(a.kind[6])-1,L=edit.cloneLineup(sim.team(side).lineup),f=L.F[i],d=L.D[i%3];L.F[i]=L.F[j];L.F[j]=f;L.D[i%3]=L.D[j%3];L.D[j%3]=d;sim.setLineup(side,L);return `Тренерский мостик «${team.short}»: звенья ${i+1} и ${j+1} поменялись местами.`;}
      if(a.kind==='goalie'){const L=edit.cloneLineup(sim.team(side).lineup),old=L.starterG;L.starterG=L.backupG;L.backupG=old;sim.setLineup(side,L);sim.setGoalie(side,L.starterG);return `🔄 Замена вратаря «${team.short}»: в игру вступает ${s.players[L.starterG]?.name??'бэкап'}!`;}

      if(a.kind==='press'){sim.setForecheck(side,'aggressive');sim.setAttackStyle(side,'shoot');return `Тренерский мостик «${team.short}»: ВСЕ ВПЕРЁД! Агрессивный прессинг и броски с любых позиций.`;}
      if(a.kind==='protect'){sim.setForecheck(side,'trap');sim.setAttackStyle(side,'cycle');sim.setShortBench(side,true);return `Тренерский мостик «${team.short}»: закрываемся — ловушка в средней зоне, держим шайбу, три звена.`;}
      if(!sim.useTeamTimeout(side,at))throw Error('Reference timeout reused');return `⏱ ТАЙМ-АУТ (30 сек) «${team.name}» — тренерский штаб сбивает кураж соперника и выпускает лидеров!`;
     });assert(ev);assert.equal(JSON.stringify(ev.slice(0,n)),prefix,'Previously revealed events changed');
    }
    lastEvents=ev;
   }
   const match={gameId:g.id,home:g.home,away:g.away,period:sim.period,status:sim.status,score:sim.score,shots:sim.shots,stats:sim.stats,periodScores:sim.periodScores,goalie:sim.goalies[side],backup:sim.team(side).lineup.backupG,timeoutUsed:sim.timeoutUsed[side],tactics:sim.tactics[side],shortBench:sim.shortBench[side],emptyNet:sim.forceEmptyNet[side],shootoutCandidates:sim.status==='so'?sim.shootoutCandidates(side):[],events:sim.events.filter(e=>['goal','penalty','so_goal','so_miss','period_start','period_end','info'].includes(e.type)).slice(-60)};
   if(shotsAudit){const previous=sim.events.slice(0,sim.events.length-lastEvents.length),live=foldEvents(previous,g.home),before=structuredClone(live.shotMap),after=[];for(const event of lastEvents){const n=live.shotMap.length;applyEvent(live,event,g.home);after.push(live.shotMap.length>n?live.shotMap.at(-1):null);}return JSON.parse(JSON.stringify({before,after}));}
   if(adviceOnly||statsAudit){const backup=sim.team(side).lineup.backupG,matchLive=foldEvents(sim.events,g.home),periodLive=foldEvents(lastEvents,g.home);periodLive.score=[sim.score[0]-beforeScore[0],sim.score[1]-beforeScore[1]];
    const stats=l=>Object.fromEntries(['score','shots','xg','dangerShots','ppGoals','ppChances','pim','hits','goalies'].map(k=>[k,l[k]]));
    const notable=es=>es.filter(e=>e.type==='goal'||e.type==='penalty').map(e=>({type:e.type,period:e.period,time:e.time,team:e.team,player:e.player,players:e.players,strength:e.strength,pim:e.pim,text:e.text,score:e.score}));
    const history=sim.events.filter(e=>typeof e.text==='string'&&e.text.length>0).map(e=>({type:e.type,period:e.period,time:e.time,team:e.team,round:e.round,text:e.text,...(lastKind==='so'&&e.period===sim.period?{shootout:true}:{})}));
    const breakStats={period:stats(periodLive),match:stats(matchLive),periodEvents:notable(lastEvents),matchEvents:notable(sim.events),history,shotMap:matchLive.shotMap};
    if(statsAudit)return JSON.parse(JSON.stringify({breakStats,kind:lastKind}));
    return JSON.parse(JSON.stringify({advice:intermissionHints({live:matchLive,userIdx:side,faceoffs:[0,0],lineup:sim.team(side).lineup,P:s.players,tactics:sim.tactics[side],period:sim.period,goalieId:sim.goalies[side],shortBench:sim.shortBench[side]}),backupAvailable:!!backup&&!!s.players[backup]&&!isUnavailable(s.players[backup],s.phase),breakStats}));}
   const copied=structuredClone(match);if(commit){__godotResetPressSeq();game.commitUserResult(g.id,sim.result());}
   return JSON.parse(JSON.stringify({state:game.store.get(),randomState:rng,userPlayed:commit,...(commit?{message:'Матч и игровой день сохранены.'}:{}),match:copied}));
  }finally{game.store.set(null);clearTradeCache();Math.random=old;Date.now=time;}
 }
 // Merely starting a v5 journal must not change a match without mid-period decisions.
 // Compare the preserved v4 bundle through every full block and the committed state/RNG.
 {
  const oldVM=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/live-career-v4.js','utf8'),oldVM);
  for(const seed of [17,98,911]){
   const steps=[];let out=apply(liveVM,initial,steps,false,seed);assert.deepEqual(out,apply(oldVM,initial,steps,false,seed));
   while(out.match.status!=='done'&&steps.length<34){steps.push(simple());out=apply(liveVM,initial,steps,false,seed);assert.deepEqual(out,apply(oldVM,initial,steps,false,seed),'Unintervened block changed');}
   assert.equal(out.match.status,'done');assert.deepEqual(apply(liveVM,initial,steps,true,seed),apply(oldVM,initial,steps,true,seed),'Unintervened committed match changed');
  }
 }
 // Adversarial restoration oracle: record actual live state at event emission independently
 // of the saved snapshots, introduce goalie changes, then poison the future before replanning.
 // This tests what is restored, not merely whether two copies of the same algorithm agree.
 for(const side of [0,1])for(const late of [false,true]){
  const state=structuredClone(initial),g=state.schedule[state.day].find(g=>g.id===id);state.userTeamId=side===0?g.home:g.away;
  let seed=493;const old=Math.random;Math.random=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296};
  try{
   const sim=game.makeUserSim(state,g).sim;installLiveSnapshots(sim);const states=new Map();let pushes=0;
   const originalPush=sim.push;
   const read=()=>JSON.parse(JSON.stringify({status:sim.status,goalies:sim.goalies,gOn:sim.gOn,gMin:sim.gMin,teamOf:sim.teamOf,forceEmptyNet:sim.forceEmptyNet,tactics:sim.tactics,home:sim.home.lineup,away:sim.away.lineup}));
   sim.push=function(...args){originalPush.apply(this,args);const e=this.events[this.events.length-1];states.set(e,read());
    if(++pushes===4){for(const i of [0,1]){const L=edit.cloneLineup(this.team(i).lineup),prev=L.starterG;L.starterG=L.backupG;L.backupG=prev;this.setLineup(i,L);this.setGoalie(i,L.starterG);}this.forceEmptyNet[side]=true;this.setForecheck(side,'trap');}
   };
   const events=sim.simPeriod();assert(events.length>8,'Not enough events for snapshot regression');
   const chosen=events[late?Math.floor(events.length*.65):1],at=chosen.sec,revealed=events.filter(e=>e.sec<=at),last=revealed[revealed.length-1],expected=states.get(last);
   assert(expected);assert.equal(expected.gOn[side]>0,late,'Goalie change not present in selected historical state');
   sim.status='done';sim.goalies=['future-home','future-away'];sim.gOn=[9999,9999];sim.gMin={'future':999};sim.teamOf={future:1};sim.forceEmptyNet=[true,true];sim.setForecheck(side,'aggressive');
   const future=edit.cloneLineup(sim.team(side).lineup);future.F[0][0]='future-player';sim.setLineup(side,future);
   let restored=false;const output=sim.replanLivePeriod(revealed,at,state.userTeamId,()=>{assert.deepEqual(read(),expected,'Replan leaked future goalie/lineup/tactics state');restored=true;return null;});
   assert(output&&restored);assert.deepEqual(output.slice(0,revealed.length),revealed);
  }finally{Math.random=old;}
 }
 // A starter is replaced at 400 s and returns at 800 s. After multiple replans the
 // original result's minute accounting must reflect these actual shifts, not the future run.
 for(const side of [0,1]){
  const state=structuredClone(initial),g=state.schedule[state.day].find(g=>g.id===id);state.userTeamId=side===0?g.home:g.away;
  let seed=311;const old=Math.random;Math.random=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296};
  try{
   const sim=game.makeUserSim(state,g).sim;installLiveSnapshots(sim);const starter=sim.goalies[side],backup=sim.team(side).lineup.backupG;assert(starter&&backup&&starter!==backup);
   let events=sim.simPeriod();
   for(const [at,target,previous] of [[400,backup,starter],[800,starter,backup]]){
    const shown=events.filter(e=>e.sec<=at);assert(shown.length);
    events=sim.replanLivePeriod(shown,at,state.userTeamId,()=>{
     assert.equal(sim.goalies[side],previous);const L=edit.cloneLineup(sim.team(side).lineup);assert.equal(L.backupG,target);L.backupG=L.starterG;L.starterG=target;sim.setLineup(side,L);sim.setGoalie(side,target);return 'Тестовая замена вратаря';
    });assert(events);assert.equal(sim.goalies[side],target);
   }
   assert.equal(sim.gMin[starter],7);assert.equal(sim.gMin[backup],7);assert.equal(sim.gOn[side],800);
   sim.simPeriod();sim.simPeriod();const end=Math.min(65,Math.round(sim.sec/60)),result=sim.result();
   assert.equal(result.lines[starter].minutes,7+Math.max(0,end-Math.round(800/60)));assert.equal(result.lines[backup].minutes,7);
  }finally{Math.random=old;}
 }
 const v5VM=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/live-career-v5.js','utf8'),v5VM);
 const cases=[];
 for(const home of [true,false])for(const seed of [31,88,451]){
  const base=structuredClone(initial),g=base.schedule[base.day].find(x=>x.id===id);base.userTeamId=home?g.home:g.away;
  const steps=[simple()],snapshot=JSON.stringify(base);let out=apply(liveVM,base,steps,false,seed);assert.deepEqual(out,apply(v5VM,base,steps,false,seed),'Version 6 without changes differs from v5');
  const journal=(out)=>({version:7,gameId:id,seed,now,steps,view:out.match,randomAfter:out.randomState});
  let frame=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal(out)})));const old=frame.benchLineup;
  const a=old.pp2.find(x=>x&&base.players[x]&&!isUnavailable(base.players[x],base.phase)&&!old.pp1.includes(x));
  const b=old.pp1.find(x=>x&&base.players[x]&&!isUnavailable(base.players[x],base.phase)&&!old.pp2.includes(x));assert(a&&b,'Missing eligible power-play players');
  const summary=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal(out)}),true));assert(summary.ppOptions.second.includes(a)&&summary.ppOptions.first.includes(b));assert.deepEqual(summary.view,out.match);assert.equal(summary.randomAfter,out.randomState);
  const probeState=structuredClone(base),probe=game.makeUserSim(probeState,probeState.schedule[probeState.day].find(x=>x.id===id)).sim,side=home?0:1;probe.period=1;probe.status='playing';probe.setLineup(side,edit.cloneLineup(old));
  assert(validIntermissionPP(probe,{a,b},probeState,side));probeState.players[a].inLtir=true;assert(!validIntermissionPP(probe,{a,b},probeState,side),'Unavailable player accepted');probeState.players[a].inLtir=false;
  const originalTeam=probeState.players[a].teamId;probeState.players[a].teamId='other';assert(!validIntermissionPP(probe,{a,b},probeState,side),'Other club player accepted');probeState.players[a].teamId=originalTeam;
  probe.status='so';assert(!validIntermissionPP(probe,{a,b},probeState,side),'Shootout change accepted');probe.status='playing';probe.period=0;assert(!validIntermissionPP(probe,{a,b},probeState,side),'Before-match change accepted');
  const unchangedSteps=[simple(),{...simple(),interventions:[{elapsed:100,kind:'press'},{elapsed:200,kind:'timeout'}]}];assert.deepEqual(apply(liveVM,base,unchangedSteps,false,seed),apply(v5VM,base,unchangedSteps,false,seed),'Existing interventions diverged from v5');
  const candidates=[...old.F.flat(),...old.D.flat(),old.u20F,old.u20D].filter(x=>x&&base.players[x]&&!isUnavailable(base.players[x],base.phase));const sa=candidates[0],sb=candidates.find(x=>x!==sa);assert(sa&&sb);
  const sw={a:sa,b:sb};assert(summary.swapOptions.includes(sa)&&summary.swapOptions.includes(sb));assert.equal(summary.swapPositions[sa],'Звено 1 · место 1');assert.equal(summary.swapPositions[sb],'Звено 1 · место 2');
  const changed=swapInLineup(promoteToPP1(old,a,b),sa,sb),next={...simple(),ppChange:{a,b},swapChange:sw,interventions:[{elapsed:100,kind:'press'},{elapsed:200,kind:'timeout'}]};
  for(const bad of [null,{}, {a:sa,b:sa}, {a:'unknown',b:sb},{a:sa,b:sb,extra:1},[],{a:1,b:sb}])assert.throws(()=>apply(liveVM,base,[steps[0],{...simple(),swapChange:bad}],false,seed),'Invalid skater swap accepted');
  assert.throws(()=>apply(liveVM,base,[{...simple(),swapChange:sw}],false,seed),'Before-match swap accepted');
  probe.period=1;probe.status='playing';assert(validIntermissionSwap(probe,sw,probeState,side));probeState.players[sa].inLtir=true;assert(!validIntermissionSwap(probe,sw,probeState,side));probeState.players[sa].inLtir=false;
  const savedTeam=probeState.players[sa].teamId;probeState.players[sa].teamId='other';assert(!validIntermissionSwap(probe,sw,probeState,side));probeState.players[sa].teamId=savedTeam;
  const duplicate=edit.cloneLineup(old);duplicate.F[0][1]=sa;probe.setLineup(side,duplicate);assert(!validIntermissionSwap(probe,sw,probeState,side),'Duplicate skater accepted');probe.setLineup(side,edit.cloneLineup(old));
  probe.status='so';assert(!validIntermissionSwap(probe,sw,probeState,side));probe.status='playing';probe.period=0;assert(!validIntermissionSwap(probe,sw,probeState,side));
  const v6=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/live-career-v6.js','utf8'),v6);assert.deepEqual(apply(liveVM,base,[steps[0],{...simple(),ppChange:{a,b}}],false,seed),apply(v6,base,[steps[0],{...simple(),ppChange:{a,b}}],false,seed),'Version 7 changed v6 behavior without swaps');
  // Exercise changes across forward, defence and U20 slots, not only within one line.
  const variations=[[old.F[0][0],old.D[0][0]],[old.F[0][0],old.u20F],[old.D[0][0],old.u20D]].filter(([x,y])=>x&&y&&summary.swapOptions.includes(x)&&summary.swapOptions.includes(y));
  for(const [x,y] of variations){const variant=[steps[0],{...simple(),swapChange:{a:x,b:y}}],actual=apply(liveVM,base,variant,false,seed),j={version:7,gameId:id,seed,now,steps:variant,view:actual.match,randomAfter:actual.randomState};
   const nextFrame=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:j})));assert.deepEqual(actual,reference(base,variant,false,seed));assert.deepEqual(nextFrame.benchBefore.lineup,swapInLineup(old,x,y));
   const nextAdvice=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:j}),true));assert.equal(nextAdvice.swapPositions[x],summary.swapPositions[y]);assert.equal(nextAdvice.swapPositions[y],summary.swapPositions[x]);}
  for(const invalid of [null,{}, {a,b:a}, {a:b,b:a},{a:'not-on-team',b}, {a,b,other:true}, [], {a:1,b}])assert.throws(()=>apply(liveVM,base,[steps[0],{...simple(),ppChange:invalid}],false,seed),'Invalid power-play change accepted');
  assert.throws(()=>apply(liveVM,base,[{...simple(),ppChange:{a,b}}],false,seed),'Power-play change before first period accepted');
  steps.push(next);out=apply(liveVM,base,steps,false,seed);assert.deepEqual(out,reference(base,steps,false,seed));
  const summaryAfter=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal(out)}),true));assert.deepEqual({advice:summaryAfter.advice,backupAvailable:summaryAfter.backupAvailable,breakStats:summaryAfter.breakStats},reference(base,steps,false,seed,true));assert.equal(summaryAfter.swapPositions[sa],'Звено 1 · место 2');assert.equal(summaryAfter.swapPositions[sb],'Звено 1 · место 1');
  frame=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal(out)})));assert.deepEqual(frame.view,out.match);assert.equal(frame.randomAfter,out.randomState);assert.deepEqual(frame.benchBefore.lineup,changed);assert.deepEqual(frame.benchLineup,changed);const shots=reference(base,steps,false,seed,false,true);assert.deepEqual(frame.shotsBefore,shots.before);assert.deepEqual(frame.shotsAfter,shots.after);
  const info=frame.events.findIndex(e=>e.sec===frame.start+100&&e.type==='info'&&e.text.includes('ВСЕ ВПЕРЁД'));assert(info>=0);let shown=frame.benchBefore;for(let i=0;i<=info;i++)if(frame.benchAfter[i])shown=frame.benchAfter[i];assert.deepEqual(shown.lineup,changed,'Replan lost the power-play change');
  while(out.match.status!=='done'&&steps.length<34){steps.push(simple());out=apply(liveVM,base,steps,false,seed);
   const f=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal(out)})));assert.deepEqual(f.benchBefore.lineup,changed,'Power-play change did not persist through later periods');
   const after=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal(out)}),false,true));assert.deepEqual({breakStats:after.breakStats,kind:after.kind},reference(base,steps,false,seed,false,false,true),'Final statistics after PP changes or replans differ from original');
  }
  assert.equal(out.match.status,'done');const output=apply(liveVM,base,steps,true,seed);assert.deepEqual(output,reference(base,steps,true,seed));assert.deepEqual(out.state.teams[base.userTeamId].lineup,base.teams[base.userTeamId].lineup,'Match swap changed the career lineup before commit');assert.equal(JSON.stringify(base),snapshot,'Power-play preview mutated career');
  cases.push({input:base,seed,now,gameId:id,steps,expected:output,before:old,after:changed});
 }
 // A real assistant PP recommendation can be staged, without relying on a fabricated hint.
 {
  const base=structuredClone(initial),g=base.schedule[base.day].find(x=>x.id===id);base.userTeamId=g.home;const lineup=base.teams[base.userTeamId].lineup;
  for(const player of lineup.pp1.filter(Boolean)){base.players[player].skills.shooting=10;base.players[player].skills.passing=10;}
  for(const player of lineup.pp2.filter(Boolean)){base.players[player].skills.shooting=99;base.players[player].skills.passing=99;}
  let found=false;
  for(let seed=1;seed<400&&!found;seed++){
   const steps=[simple()],out=apply(liveVM,base,steps,false,seed),journal={version:7,gameId:id,seed,now,steps,view:out.match,randomAfter:out.randomState};
   const advice=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal}),true)),hint=advice.advice.find(x=>x.id==='pp'&&x.action?.kind==='pp');if(!hint)continue;
   assert.equal(advice.ppAvailable,true);assert(advice.ppOptions.second.includes(hint.action.a));assert(advice.ppOptions.first.includes(hint.action.b));
   const old=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal}))).benchLineup;
   steps.push({...simple(),ppChange:{a:hint.action.a,b:hint.action.b}});const after=apply(liveVM,base,steps,false,seed);
   const next=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:{...journal,steps,view:after.match,randomAfter:after.randomState}})));
   assert.deepEqual(next.benchBefore.lineup,promoteToPP1(old,hint.action.a,hint.action.b));assert.deepEqual(after,reference(base,steps,false,seed));found=true;
  }
  assert(found,'No real power-play assistant recommendation found');
 }
 const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify({cases}));
 const run=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/live-coaching-v7/LiveCoachingV7.csproj','--',fixture],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`Live coaching v7: ${cases.length} complete matches, player and power-play changes, validation and snapshot compatibility checked.`);
}finally{rmSync(dir,{recursive:true,force:true});}
