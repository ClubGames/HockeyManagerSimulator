import {build} from 'esbuild';import vm from 'node:vm';import assert from 'node:assert/strict';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-inbox-'));
try{
 const file=join(dir,'source.mjs');await build({stdin:{contents:`export {buildInbox,dismissInboxTask} from './src/game/inbox';export {createGameState} from './src/game/state';export {setCurrentLeague} from './src/brand';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});
 const original=await import(pathToFileURL(file)),roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));roster.teams=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.gamesPerTeam=8;delete roster.calendarEvents;
 const keep=new Set([...roster.teams.flatMap(t=>t.players),...roster.freeAgents]);roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>keep.has(id)));
 const base=JSON.parse(JSON.stringify(original.createGameState(roster,roster.teams[0].id)));base.godotSimulationRandom=123456;const user=base.teams[base.userTeamId],own=user.players.map(id=>base.players[id]);
 user.lineup.F[0][0]=null;own[0].morale=20;own[0].overall=80;own[1].injury={name:'Ушиб',days:20,daySustained:0};base.board.confidence=20;base.preseason.done=true;
 base.offers=[{id:817,from:roster.teams[1].id,give:[roster.teams[1].players[0]],get:[own[0].id],expires:1,reason:'Тест'}];
 base.press={id:42,topic:'Игра',question:'Как настрой?',options:[]};delete base.scouting;
 const src=readFileSync('godot/assets/runtime/inbox-kernel.js','utf8'),ctx=vm.createContext({});vm.runInContext(src,ctx);
 const list=s=>JSON.parse(ctx.HockeyInboxKernel.list(JSON.stringify(s))),dismiss=(s,id)=>JSON.parse(ctx.HockeyInboxKernel.dismiss(JSON.stringify(s),id)),cases=[];
 for(let i=0;i<6;i++){
  const state=structuredClone(base);state.day=i*3;if(i===1){state.offers=[];state.press=null;}if(i===2){state.phase='playoffs';}if(i===3){state.inboxDismissed={'lineup-1-1':0};}if(i===4){state.board.confidence=80;state.offers=[];state.league.farm='Фарм Лига';}if(i===5){state.teams[state.userTeamId].lineup.F[0][0]=own[0].id;}
  original.setCurrentLeague(state.league?.name,state.league?.farm);const input=JSON.stringify(state),tasks=original.buildInbox(structuredClone(state));assert.deepEqual(list(state),tasks);assert.equal(JSON.stringify(state),input);
  const dismissals=[];for(const task of tasks.filter(t=>!['press','event','preseason'].includes(t.kind))){
   const expected=structuredClone(state);original.dismissInboxTask(expected,task.id);const got=dismiss(state,task.id);assert.deepEqual(got,expected);const after=original.buildInbox(structuredClone(expected));assert.deepEqual(list(got),after);assert(!after.some(t=>t.id===task.id));assert.throws(()=>dismiss(got,task.id));dismissals.push({id:task.id,state:expected,tasks:after});
  }
  assert(dismissals.length);for(const task of tasks.filter(t=>['press','event','preseason'].includes(t.kind)))assert.throws(()=>dismiss(state,task.id));assert.throws(()=>dismiss(state,'unknown'));
  cases.push({state,tasks,dismiss:dismissals});
 }
 assert(cases[0].tasks.some(t=>t.kind==='offer')&&cases[0].tasks.some(t=>t.kind==='lineup')&&cases[0].tasks.some(t=>t.kind==='press')&&cases[0].tasks.some(t=>t.kind==='injury'));
 const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify(cases));const run=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/inbox/Inbox.csproj','--',fixture],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`Inbox JS parity: ${cases.length} scenarios, ${cases.reduce((n,c)=>n+c.dismiss.length,0)} dismissals; hidden/stale task guards passed.`);
}finally{rmSync(dir,{recursive:true,force:true});}
