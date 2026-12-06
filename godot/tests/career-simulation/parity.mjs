import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-simulation-'));
try{
 const file=join(dir,'original.mjs');await build({stdin:{contents:`export * as game from './src/game/state';export * as off from './src/game/offseason';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent',plugins:[{name:'news-id',setup(b){b.onLoad({filter:/[\\/]src[\\/]game[\\/]state\.ts$/},args=>({loader:'ts',contents:readFileSync(args.path,'utf8')+'\nexport function __godotSetNewsId(id: number) { newsId = id; }\n'}));}}]});
 const {game,off}=await import(pathToFileURL(file));const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));const chosen=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.teams=chosen;roster.gamesPerTeam=8;delete roster.calendarEvents;const state=game.createGameState(roster,chosen[0].id);state.preseason.done=true;const first=state.schedule.findIndex(day=>day.length>0);state.day=first;
 const cases=[];for(let v=0;v<3;v++){
  const input=structuredClone(state);if(v===1){input.userTeamId=chosen[2].id;input.preseason.done=false;}if(v===2){input.day=0;input.news=[];}
  let x=(v*1151+427)>>>0;const old=Math.random,now=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296};Date.now=()=>1700000000000;let output;
  try{const s=structuredClone(input);game.__godotSetNewsId(Math.max(0,...s.news.map(n=>n.id))+1);game.store.set(s);const userPlayed=game.simulateDay(true);output={state:game.store.get(),randomState:x,userPlayed};game.store.set(null);}finally{Math.random=old;Date.now=now;}
  cases.push({input,action:'day',seed:v*1151+427,now:1700000000000,expected:output});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/career-simulation/CareerSimulation.csproj','--',path],{stdio:'inherit',timeout:600000});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
