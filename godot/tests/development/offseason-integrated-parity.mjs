import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-offseason-real-'));
try{
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as offseason from './src/game/offseason.ts';export * as roster from './src/game/roster.ts';export * as game from './src/game/state.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const orig=await import(pathToFileURL(file));
 const raw=orig.roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),base=orig.game.createGameState(raw,raw.teams[0].id),cases=[];
 for(let v=0;v<100;v++){
  const order=base.teamOrder.slice(0,[2,4,6][v%3]);const state={teams:{},players:{},teamOrder:order,userTeamId:order[v%order.length],league:{season:'2025/26',salaryCap:[100e6,500e6,1e9][v%3],foreignLimit:1+v%5},freeAgents:[],waivers:[],rfaOffers:[],news:[],phase:'offseason',day:250,seasonNumber:1+v%10};
  for(const [j,id] of order.entries()){
   const t=structuredClone(base.teams[id]);t.coaches=[{role:'head',contract:{years:v%4}}];t.facilities={academy:1+(v+j)%5,scouting:1+(v*2+j)%5,medical:1,arena:1};state.teams[id]=t;
   for(const [k,pid] of t.players.entries()){
    const p=structuredClone(base.players[pid]);p.age=18+(k*3+v+j)%26;p.overall=55+(k*7+v)%40;p.potential=Math.max(p.overall,70+(k*3+v)%25);p.teamId=id;p.contract.years=(k+v)%4;p.contract.salary=5e6*(1+k%5);p.inVhl=(k+v)%6===0;p.inLtir=(k+v)%19===0;p.country=(k+v)%4===0?'США':'Россия';p.talks={count:2};p.tradeFlag='block';p.stats.gp=(k+v)%10;
    if(k%9===0)p.contract.next={salary:12300000,years:2,twoWay:false,bonuses:k%2?[{kind:'goals',target:10,amount:1e6}]:[]};state.players[pid]=p;
   }
  }
  const input=structuredClone(state);let x=(v*313+41)>>>0,calls=0;const old=Math.random;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;calls++;return x/4294967296};let plan;try{plan=orig.offseason.startOffseason(state);}finally{Math.random=old;}
  const notices=state.news.slice().reverse().map(({type,text,team})=>({type,text,team:team??null}));state.news=[];
  cases.push({action:'offseason-real',input,seed:v*313+41,expected:{data:state,value:{plan,notices},calls}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
