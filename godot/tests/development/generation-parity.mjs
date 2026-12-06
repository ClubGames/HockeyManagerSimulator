import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-juniors-'));
try{
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as dynasty from './src/game/dynasty.ts';export * as roster from './src/game/roster.ts';export * as game from './src/game/state.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const {dynasty,roster,game}=await import(pathToFileURL(file));
 const raw=roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),base=game.createGameState(raw,raw.teams[0].id),cases=[];
 for(let v=0;v<180;v++){
  const order=base.teamOrder.slice(0,[2,4,8,12,24][v%5]);const state={seasonNumber:1+v%15,userTeamId:order[v%order.length],teams:{},players:{},freeAgents:[]};
  for(const [j,id] of order.entries()){
   const orig=base.teams[id],t={id,name:orig.name,players:orig.players.slice(0,[0,10,23,30,40][(v+j)%5]),facilities:{academy:1+(v+j)%5,scouting:1+(v*2+j)%5}};state.teams[id]=t;
   for(const pid of t.players){const p=base.players[pid];state.players[pid]={id:p.id,name:p.name,position:p.position,overall:p.overall,potential:p.potential,country:p.country,teamId:id,inVhl:!!p.inVhl,inLtir:false};}
  }
  const input=structuredClone(state);let x=(v*49271+1)>>>0,calls=0;const old=Math.random;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;calls++;return x/4294967296};let value;try{value=dynasty.createJuniorDraft(state,order);}finally{Math.random=old;}
  cases.push({action:'draft-generate',input,order,seed:v*49271+1,expected:{data:state,value,calls}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
