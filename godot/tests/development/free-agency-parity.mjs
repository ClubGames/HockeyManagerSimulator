import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-free-'));
try {
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as offseason from './src/game/offseason.ts';export * as chemistry from './src/game/chemistry.ts';export * as roster from './src/game/roster.ts';export * as game from './src/game/state.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const orig=await import(pathToFileURL(file));
 const raw=orig.roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),base=orig.game.createGameState(raw,raw.teams[0].id),order=base.teamOrder.slice(0,2),cases=[];
 for(let v=0;v<720;v++){
  const state={teams:{},players:{},teamOrder:order,userTeamId:order[v%2],league:{salaryCap:[0,200e6,1e9][v%3],foreignLimit:v%6},phase:['season','playoffs','offseason'][v%3],day:[0,6,7,30][v%4],freeAgents:[]};
  for(const [j,id] of order.entries()){
   const source=base.teams[id],t={id,name:source.name,city:source.city,players:[...source.players],lineup:structuredClone(source.lineup),record:structuredClone(source.record),deadCap:v%5?0:100e6,capViolationDays:10,capViolationGames:5,capFinesTotal:1000000,captainId:source.captainId,assistantIds:source.assistantIds};state.teams[id]=t;
   for(const [i,pid] of t.players.entries()){
    const p=base.players[pid];state.players[pid]={id:p.id,name:p.name,position:p.position,age:[19,23,27,28,35][(i+v)%5],overall:p.overall,morale:p.morale,country:(i+v)%4===0?'США':p.country,skills:p.skills,weight:p.weight,hand:p.hand,teamId:id,contract:{salary:1000000*(i%10+1),years:2,twoWay:(i+v)%2===0},inVhl:(i+v)%17===0,inLtir:(i+v)%19===0,injury:(i+v)%13===0?{days:4}:null,playingThroughInjury:(i+v)%7===0,fatigue:22,talks:{offers:1},tradeFlag:'block'};
   }
  }
  const tid=order[Math.floor(v/3)%2],team=state.teams[tid],id=v%17===0?'missing':team.players[v%team.players.length],rights=v%2===0?tid:null;
  if(v%23===0&&id!=='missing'){state.players[id].teamId=null;team.players=team.players.filter(x=>x!==id);state.freeAgents.push(id);}
  let input=structuredClone(state);orig.offseason.toFreeAgency(state,id,rights);cases.push({action:'free-agency',input,seed:1,playerId:id,rights,expected:{data:structuredClone(state),value:null,calls:id==='missing'?0:1}});
  if(v<240){input=structuredClone(state);orig.chemistry.ensureCaptains(state.teams[tid],state.players);cases.push({action:'captains',input,teamId:tid,seed:1,expected:{data:state,value:null,calls:0}});}
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
