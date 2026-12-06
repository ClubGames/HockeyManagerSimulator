import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-create-'));
try{
 const file=join(dir,'source.mjs');await build({stdin:{contents:`export * as game from './src/game/state';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const orig=await import(pathToFileURL(file));const base=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));const cases=[];
 for(let v=0;v<64;v++){
  const r=structuredClone(base),team=r.teams[v%r.teams.length];if(v%4===0)r.salaryCap=100000000;if(v%5===0){r.foreignLimit=1;for(const id of team.players.slice(0,10))r.players[id].country='США';}if(v%7===0)delete r.freeCoaches;
  if(v%6===0)delete r.calendarEvents;
  if(v%8===0)r.schedule={days:[[{id:22,day:0,home:r.teams[0].id,away:r.teams[1].id,played:false,result:null,kind:'regular',seriesId:null}],[]],nextId:23};
  const input=structuredClone(r);let x=(v*7919+63)>>>0,calls=0;const old=Math.random,now=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;calls++;return x/4294967296};Date.now=()=>1700000000000;let value;try{value=orig.game.createGameState(r,team.id);}finally{Math.random=old;Date.now=now;}
  cases.push({action:'career-create',input,team:team.id,seed:v*7919+63,saveId:value.saveId,createdAt:1700000000000,expected:{data:input,value,calls}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
