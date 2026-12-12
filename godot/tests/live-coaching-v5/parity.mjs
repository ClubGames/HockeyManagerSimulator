import {build} from 'esbuild';import vm from 'node:vm';import assert from 'node:assert/strict';import {createHash} from 'node:crypto';
import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';import {spawnSync} from 'node:child_process';
const dir=mkdtempSync(join(tmpdir(),'hms-live-coach-'));
try{
 const file=join(dir,'original.mjs');await build({stdin:{contents:`export * as game from './src/game/state';export * as edit from './src/game/lineupEdit';export {clearTradeCache} from './src/game/ai';export {__godotResetPressSeq} from './src/game/press';export {FORECHECK_INFO,ATTACK_STYLE_INFO} from './src/game/chemistry';export {manualEmptyStates} from './godot/runtime/live-coaching-v4';export {installLiveSnapshots} from './godot/runtime/live-snapshot-v5';export {foldEvents} from './src/game/live';export {intermissionHints} from './src/game/assistant';export {isUnavailable} from './src/game/medical';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent',plugins:[{name:'exports',setup(b){b.onLoad({filter:/[\\/]src[\\/]game[\\/]press\.ts$/},a=>({loader:'ts',contents:readFileSync(a.path,'utf8')+'\nexport function __godotResetPressSeq(){pressSeq=1;}'}));b.onLoad({filter:/[\\/]src[\\/]game[\\/]state\.ts$/},a=>({loader:'ts',contents:readFileSync(a.path,'utf8')+'\nexport function __godotSetNewsId(n:number){newsId=n;}'}));}}]});
 const {game,edit,clearTradeCache,__godotResetPressSeq,FORECHECK_INFO,ATTACK_STYLE_INFO,manualEmptyStates,installLiveSnapshots,foldEvents,intermissionHints,isUnavailable}=await import(pathToFileURL(file));const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 roster.teams=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.gamesPerTeam=8;delete roster.calendarEvents;const keep=new Set([...roster.teams.flatMap(t=>t.players),...roster.freeAgents]);roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>keep.has(id)));
 const initial=game.createGameState(roster,roster.teams[0].id);initial.preseason.done=true;initial.day=initial.schedule.findIndex(day=>day.some(g=>g.home===initial.userTeamId||g.away===initial.userTeamId));
 const id=initial.schedule[initial.day].find(g=>g.home===initial.userTeamId||g.away===initial.userTeamId).id,now=1700000000000;
 const legacy=readFileSync('godot/assets/runtime/career-kernel.js','utf8'),live=readFileSync('godot/assets/runtime/live-career-v5.js','utf8'),timeline=readFileSync('godot/assets/runtime/match-timeline.js','utf8');
 const legacyVM=vm.createContext({}),liveVM=vm.createContext({}),timelineVM=vm.createContext({});vm.runInContext(legacy,legacyVM);vm.runInContext(live,liveVM);vm.runInContext(timeline,timelineVM);
 const apply=(ctx,state,steps,commit,seed)=>JSON.parse(ctx.HockeyCareerKernel.apply(JSON.stringify(state),'coachMatch',seed,now,JSON.stringify({gameId:id,steps,commit})));
 const simple=()=>({forecheck:'balanced',style:'balanced',pullGoalie:'normal',shortBench:false,emptyNet:false,timeout:false,swapGoalie:false,shooters:[]});
 function reference(base,steps,commit,seed,adviceOnly=false){
  let rng=seed;const old=Math.random,time=Date.now;Math.random=()=>{rng=(Math.imul(rng,1664525)+1013904223)>>>0;return rng/4294967296};Date.now=()=>now;
  try{
   clearTradeCache();const s=structuredClone(base);game.__godotSetNewsId(Math.max(0,...s.news.map(n=>n.id))+1);game.store.set(s);const g=s.schedule[s.day].find(g=>g.id===id),sim=game.makeUserSim(s,g).sim,side=g.home===s.userTeamId?0:1,team=s.teams[s.userTeamId];installLiveSnapshots(sim);
   let lastEvents=[],beforeScore=[0,0];
   for(const step of steps){
    beforeScore=[...sim.score];const start=sim.sec;sim.setTactics(side,{forecheck:step.forecheck,style:step.style,pullGoalie:step.pullGoalie});sim.setShortBench(side,step.shortBench);sim.setForceEmptyNet(side,step.emptyNet);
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
   if(adviceOnly){const backup=sim.team(side).lineup.backupG,matchLive=foldEvents(sim.events,g.home),periodLive=foldEvents(lastEvents,g.home);periodLive.score=[sim.score[0]-beforeScore[0],sim.score[1]-beforeScore[1]];
    const stats=l=>Object.fromEntries(['score','shots','xg','dangerShots','ppGoals','ppChances','pim','hits','goalies'].map(k=>[k,l[k]]));
    const notable=es=>es.filter(e=>e.type==='goal'||e.type==='penalty').map(e=>({type:e.type,period:e.period,time:e.time,team:e.team,player:e.player,players:e.players,strength:e.strength,pim:e.pim,text:e.text,score:e.score}));
    return JSON.parse(JSON.stringify({advice:intermissionHints({live:matchLive,userIdx:side,faceoffs:[0,0],lineup:sim.team(side).lineup,P:s.players,tactics:sim.tactics[side],period:sim.period,goalieId:sim.goalies[side],shortBench:sim.shortBench[side]}),backupAvailable:!!backup&&!!s.players[backup]&&!isUnavailable(s.players[backup],s.phase),breakStats:{period:stats(periodLive),match:stats(matchLive),periodEvents:notable(lastEvents),matchEvents:notable(sim.events),history:sim.events.filter(e=>typeof e.text==='string'&&e.text.length>0).map(e=>({type:e.type,period:e.period,time:e.time,team:e.team,round:e.round,text:e.text})),shotMap:matchLive.shotMap}}));}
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
 const cases=[];for(const seed of [31,88,451]){
  let steps=[],preview=apply(liveVM,initial,steps,false,seed);assert.deepEqual(preview,apply(legacyVM,initial,steps,false,seed));
  steps.push({...simple(),interventions:[{elapsed:50,kind:'fore_trap'},{elapsed:100,kind:'style_cycle'},{elapsed:150,kind:'bench_short'},{elapsed:200,kind:'bench_full'},{elapsed:250,kind:'pull'},{elapsed:300,kind:'return'},{elapsed:350,kind:'goalie'},{elapsed:400,kind:'goalie'},{elapsed:420,kind:'swap_12'},{elapsed:430,kind:'swap_14'},{elapsed:440,kind:'swap_23'},{elapsed:450,kind:'swap_34'},{elapsed:500,kind:'fore_aggressive'},{elapsed:600,kind:'style_shoot'},{elapsed:700,kind:'timeout'},{elapsed:800,kind:'protect'}]});
  preview=apply(liveVM,initial,steps,false,seed);assert.deepEqual(preview,reference(initial,steps,false,seed));
  const journal={version:5,gameId:id,seed,now,steps,view:preview.match,randomAfter:preview.randomState};const from=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...initial,godotMatch:journal})));assert.deepEqual(from.view,preview.match);assert.equal(from.randomAfter,preview.randomState);
  const baselineSteps=[simple()],baseline=apply(liveVM,initial,baselineSteps,false,seed),baselineJournal={version:5,gameId:id,seed,now,steps:baselineSteps,view:baseline.match,randomAfter:baseline.randomState};
  const before=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...initial,godotMatch:baselineJournal})));
  assert.deepEqual(from.benchBefore,before.benchBefore,'Initial bench leaked a later intervention');
  const firstAt=steps[0].interventions[0].elapsed;let shown=from.benchBefore,original=before.benchBefore;
  for(let i=0;i<from.events.length&&from.events[i].sec<firstAt;i++){if(from.benchAfter[i])shown=from.benchAfter[i];if(before.benchAfter[i])original=before.benchAfter[i];assert.deepEqual(shown,original,'Bench diverged before the first intervention');}
  const checkAt=(time,kind,check)=>{let b=from.benchBefore;for(let i=0;i<from.events.length;i++){if(from.benchAfter[i])b=from.benchAfter[i];if(from.events[i].sec===time&&from.events[i].type==='info'&&from.events[i].text.includes(kind)){check(b);return;}}throw Error('Missing bench event '+kind);};
  checkAt(350,'Замена вратаря',b=>assert.notEqual(b.lineup.backupG,from.benchBefore.lineup.backupG));
  checkAt(400,'Замена вратаря',b=>assert.equal(b.lineup.backupG,from.benchBefore.lineup.backupG));
  checkAt(420,'звенья',b=>assert.deepEqual(b.lineup.F[0],from.benchBefore.lineup.F[1]));
  checkAt(700,'ТАЙМ-АУТ',b=>assert.equal(b.timeoutUsed,true));
  for(let block=0;block<33&&preview.match.status!=='done';block++){steps.push(simple());preview=apply(liveVM,initial,steps,false,seed);}
  assert.equal(preview.match.status,'done');const output=apply(liveVM,initial,steps,true,seed);assert.deepEqual(output,reference(initial,steps,true,seed));cases.push({input:initial,seed,now,gameId:id,steps,expected:output,expectedAdvice:reference(initial,[steps[0]],false,seed,true)});
  const bad=[{elapsed:-1,kind:'press'},{elapsed:1201,kind:'press'},{elapsed:20,kind:'invalid'}];for(const invalid of bad)assert.throws(()=>apply(liveVM,initial,[{...simple(),interventions:[invalid]}],false,seed));
  assert.throws(()=>apply(liveVM,initial,[{...simple(),interventions:[{elapsed:100,kind:'timeout'},{elapsed:200,kind:'timeout'}]}],false,seed));
  assert.throws(()=>apply(liveVM,initial,[{...simple(),interventions:[{elapsed:200,kind:'press'},{elapsed:100,kind:'protect'}]}],false,seed));
 }
 // Several decisions at the same second are revealed together, for either user side.
 for(const home of [true,false]){
  const base=structuredClone(initial),g=base.schedule[base.day].find(x=>x.id===id);base.userTeamId=home?g.home:g.away;
  const steps=[{...simple(),interventions:[{elapsed:100,kind:'fore_trap'},{elapsed:100,kind:'style_cycle'},{elapsed:100,kind:'goalie'},{elapsed:100,kind:'swap_12'},{elapsed:100,kind:'timeout'}]}],seed=31;
  const out=apply(liveVM,base,steps,false,seed),journal={version:5,gameId:id,seed,now,steps,view:out.match,randomAfter:out.randomState};
  const frame=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal})));
  const advice=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal}),true));assert.deepEqual({advice:advice.advice,backupAvailable:advice.backupAvailable,breakStats:advice.breakStats},reference(base,steps,false,seed,true));assert.deepEqual(advice.view,out.match);assert.equal(advice.randomAfter,out.randomState);assert.equal(advice.timeline,undefined);
  const at=time=>{let b=frame.benchBefore;frame.events.forEach((e,i)=>{if(e.sec<=time&&frame.benchAfter[i])b=frame.benchAfter[i];});return b;};
  const before=at(99.999),after=at(100);assert.equal(before.forecheck,'balanced');assert.equal(before.style,'balanced');assert.equal(before.timeoutUsed,false);
  assert.equal(after.forecheck,'trap');assert.equal(after.style,'cycle');assert.equal(after.timeoutUsed,true);assert.equal(after.lineup.backupG,before.lineup.starterG);assert.deepEqual(after.lineup.F[0],before.lineup.F[1]);
 }
 // Original quick line exchange: all six combinations, both sides, exact lineup and persistence into the next block.
 for(const home of [true,false]){
  const base=structuredClone(initial),g=base.schedule[base.day].find(x=>x.id===id);base.userTeamId=home?g.home:g.away;
  for(const pair of ['12','13','14','23','24','34']){
   const side=home?0:1,i=Number(pair[0])-1,j=Number(pair[1])-1;
   const L=edit.cloneLineup(game.makeUserSim(base,g).sim.team(side).lineup),f=L.F[i],d=L.D[i%3];L.F[i]=L.F[j];L.F[j]=f;L.D[i%3]=L.D[j%3];L.D[j%3]=d;
   const steps=[{...simple(),interventions:[{elapsed:50,kind:'swap_'+pair}]}],seed=31;let output=apply(liveVM,base,steps,false,seed);
   assert.deepEqual(output,reference(base,steps,false,seed));
   let journal={version:5,gameId:id,seed,now,steps,view:output.match,randomAfter:output.randomState};
   let frame=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal})));assert.deepEqual(frame.benchLineup,L);
   steps.push(simple());output=apply(liveVM,base,steps,false,seed);journal={...journal,steps,view:output.match,randomAfter:output.randomState};
   frame=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...base,godotMatch:journal})));assert.deepEqual(frame.benchLineup,L,'Line change did not persist');
   for(const bad of ['swap_11','swap_21','swap_15','swap_00','swap_abc'])assert.throws(()=>apply(liveVM,base,[{...simple(),interventions:[{elapsed:50,kind:bad}]}],false,seed));
  }
 }
 // Exercise replanning in both regular-season 3-on-3 and playoff 5-on-5 overtime.
 for(const playoff of [false,true]){
  const base=structuredClone(initial),g=base.schedule[base.day].find(x=>x.id===id);base.userTeamId=g.away;if(playoff)g.kind='playoff';let found=false;
  for(let seed=31;seed<250&&!found;seed++){
   const steps=[];let output=apply(liveVM,base,steps,false,seed);
   while(output.match.status==='playing'&&steps.length<3){steps.push(simple());output=apply(liveVM,base,steps,false,seed);}
   if(output.match.status!=='ot')continue;
   steps.push({...simple(),interventions:[{elapsed:0,kind:'press'},{elapsed:0,kind:'timeout'}]});
   assert.deepEqual(apply(liveVM,base,steps,false,seed),reference(base,steps,false,seed));found=true;
  }
  assert(found,`No ${playoff?'playoff':'regular-season'} overtime fixture`);
 }
 // Shootouts cannot be replanned as an ordinary period.
 let foundSO=false;for(let seed=31;seed<400&&!foundSO;seed++){
  const steps=[];let out=apply(liveVM,initial,steps,false,seed);
  while(out.match.status!=='done'&&out.match.status!=='so'&&steps.length<8){steps.push(simple());out=apply(liveVM,initial,steps,false,seed);}
  if(out.match.status==='so'){steps.push({...simple(),interventions:[{elapsed:0,kind:'press'}]});assert.throws(()=>apply(liveVM,initial,steps,false,seed));foundSO=true;}
 }
 assert(foundSO,'No shootout fixture');
 // A future equalising goal must not hide the current pulled goalie, and only the revealed goal restores him.
 const g=initial.schedule[initial.day].find(x=>x.id===id),side=g.home===initial.userTeamId?0:1,team=initial.teams[initial.userTeamId];
 const tie=side===0?[2,2]:[2,2],events=[{type:'period_start'}, {type:'info',team:initial.userTeamId,text:`⚡ ПУСТЫЕ ВОРОТА! «${team.short}» меняет вратаря на шестого полевого игрока!`},{type:'goal',team:initial.userTeamId,score:tie}];
 assert.deepEqual(manualEmptyStates(simple(),events,initial,g),[false,true,false]);
 for(const home of [true,false]){
  const user=initial.userTeamId,other=home?'other-away':'other-home',fixture={home:home?user:other,away:home?other:user},idx=home?0:1;
  const trailing=idx===0?[1,3]:[3,1],tied=[3,3],leading=idx===0?[4,3]:[3,4];
  const pull={type:'info',team:user,text:`⚡ ПУСТЫЕ ВОРОТА! «${team.short}» меняет вратаря на шестого полевого игрока!`};
  const back={type:'info',team:user,text:`Вратарь «${team.short}» возвращается в ворота.`};
  const seq=[pull,{type:'goal',team:other,score:trailing},{type:'goal',team:user,score:trailing},{type:'goal',team:user,score:tied},pull,{type:'goal',team:user,score:leading},pull,back];
  assert.deepEqual(manualEmptyStates(simple(),seq,initial,fixture),[true,true,true,false,true,false,true,false]);
  assert.deepEqual(manualEmptyStates({...simple(),emptyNet:true},[{type:'goal',team:other,score:tied}],initial,fixture),[true]);
 }

 assert.throws(()=>apply(liveVM,initial,[{...simple(),interventions:[{elapsed:30,kind:'return'}]}],false,31));
 assert.throws(()=>apply(liveVM,initial,[{...simple(),interventions:[{elapsed:30,kind:'bench_full'}]}],false,31));
 const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify({cases}));
 const run=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/live-coaching-v5/LiveCoachingV5.csproj','--',fixture],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`Live coaching v5: ${cases.length} independent full matches, prefix preservation, deterministic RNG and invalid actions checked.`);
}finally{rmSync(dir,{recursive:true,force:true});}
