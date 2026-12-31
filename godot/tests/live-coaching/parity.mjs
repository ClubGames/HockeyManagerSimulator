import {build} from 'esbuild';import vm from 'node:vm';import assert from 'node:assert/strict';import {createHash} from 'node:crypto';
import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';import {spawnSync} from 'node:child_process';
const dir=mkdtempSync(join(tmpdir(),'hms-live-coach-'));
try{
 const file=join(dir,'original.mjs');await build({stdin:{contents:`export * as game from './src/game/state';export * as edit from './src/game/lineupEdit';export {clearTradeCache} from './src/game/ai';export {__godotResetPressSeq} from './src/game/press';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent',plugins:[{name:'exports',setup(b){b.onLoad({filter:/[\\/]src[\\/]game[\\/]press\.ts$/},a=>({loader:'ts',contents:readFileSync(a.path,'utf8')+'\nexport function __godotResetPressSeq(){pressSeq=1;}'}));b.onLoad({filter:/[\\/]src[\\/]game[\\/]state\.ts$/},a=>({loader:'ts',contents:readFileSync(a.path,'utf8')+'\nexport function __godotSetNewsId(n:number){newsId=n;}'}));}}]});
 const {game,edit,clearTradeCache,__godotResetPressSeq}=await import(pathToFileURL(file));const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 roster.teams=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.gamesPerTeam=8;delete roster.calendarEvents;const keep=new Set([...roster.teams.flatMap(t=>t.players),...roster.freeAgents]);roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>keep.has(id)));
 const initial=game.createGameState(roster,roster.teams[0].id);initial.preseason.done=true;initial.day=initial.schedule.findIndex(day=>day.some(g=>g.home===initial.userTeamId||g.away===initial.userTeamId));
 const id=initial.schedule[initial.day].find(g=>g.home===initial.userTeamId||g.away===initial.userTeamId).id,now=1700000000000;
 const legacy=readFileSync('godot/assets/runtime/career-kernel.js','utf8'),live=readFileSync('godot/assets/runtime/live-career-kernel.js','utf8'),timeline=readFileSync('godot/assets/runtime/match-timeline.js','utf8');
 const legacyVM=vm.createContext({}),liveVM=vm.createContext({}),timelineVM=vm.createContext({});vm.runInContext(legacy,legacyVM);vm.runInContext(live,liveVM);vm.runInContext(timeline,timelineVM);
 const apply=(ctx,state,steps,commit,seed)=>JSON.parse(ctx.HockeyCareerKernel.apply(JSON.stringify(state),'coachMatch',seed,now,JSON.stringify({gameId:id,steps,commit})));
 const simple=()=>({forecheck:'balanced',style:'balanced',pullGoalie:'normal',shortBench:false,emptyNet:false,timeout:false,swapGoalie:false,shooters:[]});
 function reference(base,steps,commit,seed){
  let rng=seed;const old=Math.random,time=Date.now;Math.random=()=>{rng=(Math.imul(rng,1664525)+1013904223)>>>0;return rng/4294967296};Date.now=()=>now;
  try{
   clearTradeCache();const s=structuredClone(base);game.__godotSetNewsId(Math.max(0,...s.news.map(n=>n.id))+1);game.store.set(s);const g=s.schedule[s.day].find(g=>g.id===id),sim=game.makeUserSim(s,g).sim,side=g.home===s.userTeamId?0:1,team=s.teams[s.userTeamId];
   for(const step of steps){
    const start=sim.sec;sim.setTactics(side,{forecheck:step.forecheck,style:step.style,pullGoalie:step.pullGoalie});sim.setShortBench(side,step.shortBench);sim.setForceEmptyNet(side,step.emptyNet);
    if(step.timeout)sim.useTeamTimeout(side,sim.sec);if(step.swapGoalie){const L=edit.cloneLineup(sim.team(side).lineup),old=L.starterG;L.starterG=L.backupG;L.backupG=old;sim.setLineup(side,L);sim.setGoalie(side,L.starterG);}
    let ev;if(sim.status==='so'){const order=[...step.shooters];for(const candidate of sim.shootoutCandidates(side))if(order.length<3&&!order.includes(candidate))order.push(candidate);sim.soOrder[side]=order;ev=sim.simShootout();}else if(sim.status==='ot')ev=sim.simOT();else ev=sim.simPeriod();
    for(const a of step.interventions??[]){const at=start+a.elapsed;let n=0;while(n<ev.length&&ev[n].sec<=at)n++;const seen=ev.slice(0,n),prefix=JSON.stringify(seen);
     ev=sim.replanLivePeriod(seen,at,s.userTeamId,()=>{
      if(a.kind==='press'){sim.setForecheck(side,'aggressive');sim.setAttackStyle(side,'shoot');return `Тренерский мостик «${team.short}»: ВСЕ ВПЕРЁД! Агрессивный прессинг и броски с любых позиций.`;}
      if(a.kind==='protect'){sim.setForecheck(side,'trap');sim.setAttackStyle(side,'cycle');sim.setShortBench(side,true);return `Тренерский мостик «${team.short}»: закрываемся — ловушка в средней зоне, держим шайбу, три звена.`;}
      if(!sim.useTeamTimeout(side,at))throw Error('Reference timeout reused');return `⏱ ТАЙМ-АУТ (30 сек) «${team.name}» — тренерский штаб сбивает кураж соперника и выпускает лидеров!`;
     });assert(ev);assert.equal(JSON.stringify(ev.slice(0,n)),prefix,'Previously revealed events changed');
    }
   }
   const match={gameId:g.id,home:g.home,away:g.away,period:sim.period,status:sim.status,score:sim.score,shots:sim.shots,stats:sim.stats,periodScores:sim.periodScores,goalie:sim.goalies[side],backup:sim.team(side).lineup.backupG,timeoutUsed:sim.timeoutUsed[side],tactics:sim.tactics[side],shortBench:sim.shortBench[side],emptyNet:sim.forceEmptyNet[side],shootoutCandidates:sim.status==='so'?sim.shootoutCandidates(side):[],events:sim.events.filter(e=>['goal','penalty','so_goal','so_miss','period_start','period_end','info'].includes(e.type)).slice(-60)};
   const copied=structuredClone(match);if(commit){__godotResetPressSeq();game.commitUserResult(g.id,sim.result());}
   return JSON.parse(JSON.stringify({state:game.store.get(),randomState:rng,userPlayed:commit,...(commit?{message:'Матч и игровой день сохранены.'}:{}),match:copied}));
  }finally{game.store.set(null);clearTradeCache();Math.random=old;Date.now=time;}
 }
 const cases=[];for(const seed of [31,88,451]){
  let steps=[],preview=apply(liveVM,initial,steps,false,seed);assert.deepEqual(preview,apply(legacyVM,initial,steps,false,seed));
  steps.push({...simple(),interventions:[{elapsed:123.5,kind:'press'},{elapsed:383,kind:'timeout'},{elapsed:621,kind:'protect'}]});
  preview=apply(liveVM,initial,steps,false,seed);assert.deepEqual(preview,reference(initial,steps,false,seed));
  const journal={version:2,gameId:id,seed,now,steps,view:preview.match,randomAfter:preview.randomState};const from=JSON.parse(timelineVM.HockeyMatchTimeline.prepare(JSON.stringify({...initial,godotMatch:journal})));assert.deepEqual(from.view,preview.match);assert.equal(from.randomAfter,preview.randomState);
  for(let block=0;block<33&&preview.match.status!=='done';block++){steps.push(simple());preview=apply(liveVM,initial,steps,false,seed);}
  assert.equal(preview.match.status,'done');const output=apply(liveVM,initial,steps,true,seed);assert.deepEqual(output,reference(initial,steps,true,seed));cases.push({input:initial,seed,now,gameId:id,steps,expected:output});
  const bad=[{elapsed:-1,kind:'press'},{elapsed:1201,kind:'press'},{elapsed:20,kind:'invalid'}];for(const invalid of bad)assert.throws(()=>apply(liveVM,initial,[{...simple(),interventions:[invalid]}],false,seed));
  assert.throws(()=>apply(liveVM,initial,[{...simple(),interventions:[{elapsed:100,kind:'timeout'},{elapsed:200,kind:'timeout'}]}],false,seed));
  assert.throws(()=>apply(liveVM,initial,[{...simple(),interventions:[{elapsed:200,kind:'press'},{elapsed:100,kind:'protect'}]}],false,seed));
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
 const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify({cases}));
 const run=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/live-coaching/LiveCoaching.csproj','--',fixture],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`Live coaching: ${cases.length} independent full matches, prefix preservation, deterministic RNG and invalid actions checked.`);
}finally{rmSync(dir,{recursive:true,force:true});}
