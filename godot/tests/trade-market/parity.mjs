import {build} from 'esbuild';import assert from 'node:assert/strict';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-trade-market-'));
try{
 const file=join(dir,'source.mjs');await build({stdin:{contents:`export {createGameState} from './src/game/state';export {hasWants,matchesWants} from './src/game/ai';export {asScouted,scoutedOvr} from './src/game/scouting';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});
 const m=await import(pathToFileURL(file)),roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));roster.teams=roster.teams.slice(0,4);roster.gamesPerTeam=8;delete roster.calendarEvents;
 const keep=new Set([...roster.teams.flatMap(t=>t.players),...roster.freeAgents]);roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>keep.has(id)));
 const base=JSON.parse(JSON.stringify(m.createGameState(roster,roster.teams[0].id))),cases=[];let found=0,empty=0;
 for(let i=0;i<140;i++){
  const state=structuredClone(base),user=state.teams[state.userTeamId];user.facilities.scouting=[1,1.6,2,3,4,5][i%6];
  const w={positions:[[],['C'],['D','G'],['LW','RW']][i%4],minOvr:[0,60,70,80][(i*7)%4],maxAge:[40,40,24,30][(i*13)%4],maxSalary:[0,0,35000000,15000000][(i*3)%4]};
  if(i===0)Object.assign(w,{positions:[],minOvr:0,maxAge:40,maxSalary:0});state.tradeBlock={wants:w};
  state.scouting={knowledge:Object.fromEntries(Object.keys(state.players).filter((_,j)=>(j+i)%3===0).map((id,j)=>[id,[1,10,40,70,95,100][(i+j)%6]])),assignments:[]};
  const before=JSON.stringify(state);const expected=m.hasWants(w)?state.teamOrder.filter(id=>id!==user.id).flatMap(id=>state.teams[id].players).map(id=>state.players[id]).filter(p=>p&&m.matchesWants(w,m.asScouted(state,p))).sort((a,b)=>m.asScouted(state,b).overall-m.asScouted(state,a).overall).slice(0,8).map(p=>({id:p.id,team:p.teamId,name:p.name,position:p.position,age:p.age,salary:p.contract.salary,rating:m.scoutedOvr(state,p)})):[];
  assert.equal(JSON.stringify(state),before);found+=expected.length>0;empty+=expected.length===0;cases.push({state,expected});
 }
 assert(found&&empty);const fixture=join(dir,'cases.json');writeFileSync(fixture,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/trade-market/TradeMarket.csproj','--',fixture],{stdio:'inherit'});if(p.error)throw p.error;if(p.status!==0)process.exitCode=p.status||1;console.log(`Trade market JS fixtures: ${cases.length} scenarios, ${found} nonempty, ${empty} empty.`);
}finally{rmSync(dir,{recursive:true,force:true});}
