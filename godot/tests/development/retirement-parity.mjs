import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-retire-'));
try{
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as dynasty from './src/game/dynasty.ts';export * as roster from './src/game/roster.ts';export * as game from './src/game/state.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const {dynasty,roster,game}=await import(pathToFileURL(file));
 const raw=roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8'));const base=game.createGameState(raw,raw.teams[0].id),ids=base.teamOrder.slice(0,3),members=ids.flatMap(t=>base.teams[t].players),cases=[];
 function add(action,input,seed,extra,fn){const copy=structuredClone(input);let x=seed>>>0,calls=0;const orig=Math.random;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;calls++;return x/4294967296};let value;try{value=fn(copy)??null;}finally{Math.random=orig;}cases.push({action,input,seed,...extra,expected:{data:copy,value,calls}});}
 function player(i){const p=structuredClone(base.players[members[i%members.length]]);p.age=30+i%17;p.overall=55+(i*7)%40;p.teamId=i%4===0?null:ids[i%3];p.stats={gp:i%80,goals:i%30,assists:i%25,wins:i%22,shutouts:i%6};p.history=[];
  if(i%3!==0)p.history.push({season:'2023/24',teamId:ids[(i+1)%3],gp:i%110,goals:i%60,assists:i%70,wins:i%40,shutouts:i%10,overall:60+i%35});
  if(i%5===0)p.history.push({season:'2025/26',teamId:ids[(i+2)%3],gp:i%30,goals:i%14,assists:i%15,wins:i%10,shutouts:i%3,overall:55+i%30});return p;}
 for(let i=0;i<1800;i++)add('retire-check',player(i),99+i*19,{},p=>dynasty.shouldVeteranRetire(p));
 for(let i=0;i<800;i++){
  const p=player(i),force=i%7===0,state={teams:Object.fromEntries(ids.map(id=>[id,{id,name:base.teams[id].name}])),league:{season:'2025/26'},userTeamId:ids[i%3]};
  if(i%13===0){p.teamId=null;p.history=[];}
  add('hall',state,1,{player:p,force},s=>dynasty.buildHallOfFameEntry(s,p,force));
 }
 for(let v=0;v<250;v++){
  const teams={},players={},freeAgents=[];for(let j=0;j<3;j++){const tid=ids[j],t={id:tid,name:base.teams[tid].name,players:[],captainId:null,assistantIds:[]};teams[tid]=t;
   for(let i=0;i<15;i++){const p=player(v*45+j*15+i);p.id=`${v}-${j}-${i}`;p.teamId=(i+v)%5===0?null:tid;players[p.id]=p;if(p.teamId)t.players.push(p.id);else freeAgents.push(p.id);}
   t.captainId=t.players[0]??null;t.assistantIds=t.players.slice(1,3);
  }
  const state={teams,players,freeAgents,userTeamId:ids[v%3],league:{season:'2025/26'}};if(v%2===0)state.hallOfFame=Array.from({length:v%90},(_,i)=>({id:`old${i}`}));
  add('retire',state,271828+v,{},s=>{const notes=[];const retired=dynasty.processVeteranRetirements(s,(text,teamId)=>notes.push({text,teamId:teamId??null}));return {retired,notices:notes};});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
