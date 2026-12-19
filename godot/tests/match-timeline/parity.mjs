import {build} from 'esbuild';
import vm from 'node:vm';
import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join,resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {spawnSync} from 'node:child_process';
const dir=mkdtempSync(join(tmpdir(),'hms-timeline-'));
try {
 const file=join(dir,'original.mjs');
 await build({stdin:{contents:`export {createGameState} from './src/game/state';export {timelineFrame,advanceRinkClock} from './src/game/rinkPlayback';export {foldEvents,applyEvent} from './src/game/live';export {blockLen} from './src/game/engine';export {intermissionHints} from './src/game/assistant';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});
 const {createGameState,timelineFrame,advanceRinkClock,foldEvents,applyEvent,blockLen,intermissionHints}=await import(pathToFileURL(file));
 const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 roster.teams=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.gamesPerTeam=8;delete roster.calendarEvents;
 const keep=new Set([...roster.teams.flatMap(t=>t.players),...roster.freeAgents]);roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>keep.has(id)));
 const initial=createGameState(roster,roster.teams[0].id);initial.preseason.done=true;initial.day=initial.schedule.findIndex(day=>day.some(g=>g.home===initial.userTeamId||g.away===initial.userTeamId));
 const gameId=initial.schedule[initial.day].find(g=>g.home===initial.userTeamId||g.away===initial.userTeamId).id;
 const careerSource=readFileSync('godot/assets/runtime/career-kernel.js','utf8'),timelineSource=readFileSync('godot/assets/runtime/match-timeline.js','utf8');
 const context=vm.createContext({});vm.runInContext(careerSource,context);vm.runInContext(timelineSource,context);
 const hash=createHash('sha256').update(careerSource).digest('hex').toUpperCase(),cases=[],kinds=new Set(),selected={playing:0,ot:0,so:0,playoffOt:0};let tested=0;
 for(const playoff of [false,true]) for(let seed=31;seed<120&&(playoff?!kinds.has('playoff-ot'):(!kinds.has('so')||tested<10));seed++) {
  const state=structuredClone(initial),game=state.schedule[state.day].find(g=>g.id===gameId);if(playoff)game.kind='playoff';
  const journal={version:1,engine:hash,gameId:game.id,seed,now:1700000000000,steps:[]};
  let view,previousScore=[0,0],previousEvents=[];
  while(journal.steps.length<6){
   const step={forecheck:seed%2?'balanced':'aggressive',style:'balanced',pullGoalie:'normal',shortBench:false,emptyNet:false,timeout:journal.steps.length===1&&seed%3===0,swapGoalie:journal.steps.length===1&&seed%5===0,shooters:[]};journal.steps.push(step);
   const result=JSON.parse(context.HockeyCareerKernel.apply(JSON.stringify(state),'coachMatch',seed,journal.now,JSON.stringify({gameId:game.id,steps:journal.steps,commit:false})));
   view=result.match;journal.view=view;journal.randomAfter=result.randomState;state.godotMatch=journal;
   const output=JSON.parse(context.HockeyMatchTimeline.prepare(JSON.stringify(state)));assert.deepEqual(output.view,view);assert.equal(output.randomAfter,result.randomState);
   const {view:ignored,randomAfter,...expected}=output;kinds.add(playoff&&expected.kind==='ot'?'playoff-ot':expected.kind);tested++;assert.deepEqual(expected.before,previousScore);previousScore=[...view.score];
   if(expected.kind!=='so'){const score=[...expected.before];for(const e of expected.events)if(e.type==='goal')score[e.team===game.home?0:1]++;assert.deepEqual(score,view.score);}
   const keys=['score','shots','xg','dangerShots','hits','pim','ppGoals','ppChances','periods','goalies','penUntil','box'];
   const visible=live=>Object.fromEntries(keys.map(k=>[k,structuredClone(live[k])]));
   const original=foldEvents(previousEvents,game.home);assert.deepEqual(expected.liveBefore,visible(original));assert.deepEqual(expected.shotsBefore,original.shotMap);
   for(let n=0;n<expected.events.length;n++){const count=original.shotMap.length;applyEvent(original,expected.events[n],game.home);assert.deepEqual(expected.liveAfter[n],visible(original));assert.deepEqual(expected.shotsAfter[n],original.shotMap.length>count?original.shotMap.at(-1):null);}
   previousEvents.push(...expected.events);assert.deepEqual(original.shots,view.shots);assert.deepEqual(original.score,view.score);
   const periodLive=foldEvents(expected.events,game.home);periodLive.score=[view.score[0]-expected.before[0],view.score[1]-expected.before[1]];
   const statKeys=['score','shots','xg','dangerShots','ppGoals','ppChances','pim','hits','goalies'];
   const stats=l=>Object.fromEntries(statKeys.map(k=>[k,structuredClone(l[k])]));
   const notable=es=>JSON.parse(JSON.stringify(es.filter(e=>e.type==='goal'||e.type==='penalty').map(e=>({type:e.type,period:e.period,time:e.time,team:e.team,player:e.player,players:e.players,strength:e.strength,pim:e.pim,text:e.text,score:e.score}))));
   const history=JSON.parse(JSON.stringify(previousEvents.filter(e=>typeof e.text==='string'&&e.text.length>0).map(e=>({type:e.type,period:e.period,time:e.time,team:e.team,round:e.round,text:e.text,...(expected.kind==='so'&&e.period===view.period?{shootout:true}:{})}))));
   const breakStats={period:stats(periodLive),match:stats(original),periodEvents:notable(expected.events),matchEvents:notable(previousEvents),history,shotMap:structuredClone(original.shotMap)};
   assert.deepEqual(breakStats.shotMap,original.shotMap,'Statistics shot map must only contain folded events');
   if(expected.kind==='so'){assert.equal(breakStats.periodEvents.length,0,'Shootout attempts must not become regulation goals');assert(breakStats.matchEvents.every(e=>e.type==='goal'||e.type==='penalty'));assert.deepEqual(breakStats.match.score,view.score);}
   const expectedStats={breakStats,kind:expected.kind},summary=JSON.parse(context.HockeyMatchTimeline.prepare(JSON.stringify(state),false,true));
   assert.deepEqual({breakStats:summary.breakStats,kind:summary.kind},expectedStats,'Final statistics differ from original fold');assert.deepEqual(summary.view,view);assert.equal(summary.randomAfter,result.randomState);
   const hidden=structuredClone(state);hidden.godotMatch.revealPending=true;assert.throws(()=>context.HockeyMatchTimeline.prepare(JSON.stringify(hidden),false,true));
   assert.throws(()=>context.HockeyMatchTimeline.prepare(JSON.stringify(state),true,true));
   let expectedAdvice=null;
   if(['playing','ot'].includes(view.status)){
    const initialText=JSON.stringify(state),advice=JSON.parse(context.HockeyMatchTimeline.prepare(initialText,true));assert.equal(JSON.stringify(state),initialText);assert.deepEqual(advice.view,view);assert.equal(advice.randomAfter,result.randomState);
    let bench=expected.benchBefore;for(const changed of expected.benchAfter)if(changed)bench=changed;
    const reference=intermissionHints({live:original,userIdx:game.home===state.userTeamId?0:1,faceoffs:[0,0],lineup:bench.lineup,P:state.players,tactics:view.tactics,period:view.period,goalieId:view.goalie,shortBench:view.shortBench});
    assert.deepEqual(advice.breakStats,breakStats,'Intermission statistics differ from the original event fold');
    expectedAdvice={advice:advice.advice,backupAvailable:advice.backupAvailable,breakStats};assert.deepEqual(advice.advice,JSON.parse(JSON.stringify(reference)));assert.equal(advice.advice.some(x=>x.id==='fo'),false,'Unavailable faceoffs must not produce advice');
    const pending=structuredClone(state);pending.godotMatch.revealPending=true;assert.throws(()=>context.HockeyMatchTimeline.prepare(JSON.stringify(pending),true));
   }else assert.throws(()=>context.HockeyMatchTimeline.prepare(JSON.stringify(state),true));
   assert.equal(expected.blockDuration,expected.kind==='so'?0:blockLen(expected.kind==='ot'?(game.kind==='playoff'?'ot5':'ot3'):'reg'));
   const frames=[];for(const seg of expected.timeline.slice(0,4))for(const t of [seg.start,(seg.start+seg.end)/2,seg.end])frames.push({sec:t,frame:timelineFrame(expected.timeline,t)});
   const advances=expected.timeline.length?[{sec:expected.start,dt:4.25,speed:2,expected:advanceRinkClock(expected.timeline,expected.start,4.25,2)}]:[];
   const category=playoff&&expected.kind==='ot'?'playoffOt':expected.kind;
   if((!playoff||category==='playoffOt')&&selected[category]<(category==='playing'?4:category==='ot'?2:1)){cases.push({state:structuredClone(state),expected,expectedAdvice,expectedStats,frames,advances});selected[category]++;}
   if(view.status==='done')break;
  }
 }
 assert(kinds.has('playing')&&kinds.has('ot')&&kinds.has('so')&&kinds.has('playoff-ot'),`Missing match phases: ${[...kinds]}`);
 const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify({cases}));
 const command=process.env.DOTNET||'dotnet',run=spawnSync(command,['run','--project','godot/tests/match-timeline/MatchTimeline.csproj','--',fixture],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`JS journal verification: ${tested} blocks (${cases.length} C# fixtures); phases ${[...kinds].join(', ')}.`);
} finally {rmSync(dir,{recursive:true,force:true});}
