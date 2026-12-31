import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-season-flow-'));
try{
 const src=readFileSync('src/game/state.ts','utf8');const i=src.indexOf('function finishSeason('),j=src.indexOf('export function ensurePlayoffDay(',i);if(i<0||j<0)throw Error('source markers missing');
 const start=process.argv.includes("--new-season");
 const code=`import {rankConference,rankAll,roundName,addNews} from './src/game/state';import {isSkater,points,payroll,formatMoney} from './src/game/ratings';import {settleBonuses} from './src/game/bonuses';import {evaluateBoard} from './src/game/board';import {startOffseason} from './src/game/offseason';
 export * as game from './src/game/state';export * as roster from './src/game/roster';export * as offseason from './src/game/offseason';
 ${src.slice(i,j)}\nexport {finishSeason};`;
 const file=join(dir,'src.mjs');await build({stdin:{contents:code,resolveDir:resolve('.'),loader:'ts'},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const orig=await import(pathToFileURL(file));
 const raw=orig.roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),base=orig.game.createGameState(raw,raw.teams[0].id),cases=[];
 for(let v=0;v<(start?50:80);v++){
  const order=base.teamOrder.slice(0,[2,4,6][v%3]),champ=order[v%order.length],other=order[(v+1)%order.length],user=order[(v+2)%order.length];
  const state={teams:{},players:{},teamOrder:order,userTeamId:user,league:{season:'2025/26',gamesPerTeam:start?16:68,salaryCap:[100e6,500e6,1e9][v%3],foreignLimit:1+v%5},freeAgents:[],waivers:[],rfaOffers:[],news:[],phase:'playoffs',day:250,seasonNumber:1+v%10,board:{goal:['top10','playoffs','round2','semis'][v%4],text:'Цель',confidence:v%100},summaries:[],trophies:[]};
  for(const [j,id] of order.entries()){
   const t=structuredClone(base.teams[id]);t.coaches=[{role:'head',contract:{years:v%4}}];t.facilities={academy:1+(v+j)%5,scouting:1+(v*2+j)%5,medical:1,arena:1+(j%5)};t.record.points=70+(v+j)%15;t.seed=j+1;state.teams[id]=t;
   for(const [k,pid] of t.players.entries()){
    const p=structuredClone(base.players[pid]);p.age=18+(k*3+v+j)%26;p.overall=55+(k*7+v)%40;p.potential=Math.max(p.overall,70+(k*3+v)%25);p.teamId=id;p.contract.years=(k+v)%4;p.contract.salary=5e6*(1+k%5);p.inVhl=(k+v)%6===0;p.inLtir=(k+v)%19===0;p.country=(k+v)%4===0?'США':'Россия';p.stats.gp=(k+v)%10;
    if(k%9===0)p.contract.next={salary:12300000,years:2,twoWay:false};state.players[pid]=p;
   }
  }
  state.playoffs={round:3,champion:null,mvp:null,awards:[],series:[{id:1,round:0,high:champ,low:other,winner:champ,wins:[4,2],done:true},{id:2,round:3,high:champ,low:other,winner:v%10===0?null:champ,wins:[4,2],done:v%10!==0}]};
  const input=structuredClone(state);let x=(v*719+101)>>>0,calls=0;const old=Math.random;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;calls++;return x/4294967296};try{orig.finishSeason(state);if(start&&v%10!==0)orig.offseason.beginNewSeason(state);}finally{Math.random=old;}
  const notices=state.news.slice().reverse().map(({type,text,team})=>({type,text,team:team??null}));state.news=[];
  cases.push({action:start?'finish-and-start':'finish-real',input,seed:v*719+101,expected:{data:state,value:{finished:v%10!==0,notices},calls}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
