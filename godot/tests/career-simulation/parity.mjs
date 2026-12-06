import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-simulation-'));
try{
 const file=join(dir,'original.mjs');await build({stdin:{contents:`export * as game from './src/game/state';export * as off from './src/game/offseason';export {clearTradeCache} from './src/game/ai';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent',plugins:[{name:'news-id',setup(b){b.onLoad({filter:/[\\/]src[\\/]game[\\/]state\.ts$/},args=>({loader:'ts',contents:readFileSync(args.path,'utf8')+'\nexport function __godotSetNewsId(id: number) { newsId = id; }\n'}));}}]});
 const {game,off,clearTradeCache}=await import(pathToFileURL(file));const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));const chosen=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.teams=chosen;roster.gamesPerTeam=8;delete roster.calendarEvents;const state=game.createGameState(roster,chosen[0].id);state.preseason.done=true;const first=state.schedule.findIndex(day=>day.length>0);state.day=first;
 const cases=[];for(let v=0;v<3;v++){
  const input=structuredClone(state);if(v===1){input.userTeamId=chosen[2].id;input.preseason.done=false;}if(v===2){input.day=0;input.news=[];}
  let x=(v*1151+427)>>>0;const old=Math.random,now=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296};Date.now=()=>1700000000000;let output;
  try{const s=structuredClone(input);game.__godotSetNewsId(Math.max(0,...s.news.map(n=>n.id))+1);game.store.set(s);const userPlayed=game.simulateDay(true);output={state:game.store.get(),randomState:x,userPlayed};game.store.set(null);}finally{Math.random=old;Date.now=now;}
  cases.push({input,action:'day',seed:v*1151+427,now:1700000000000,expected:output});
 }
 // A full-size 24-club match day checks the shipped roster and real daily workload.
 const fullRoster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 const full=game.createGameState(fullRoster,fullRoster.teams[0].id);full.preseason.done=true;full.day=full.schedule.reduce((best,day,i)=>day.length>full.schedule[best].length?i:best,0);
 const fullInput=structuredClone(full);let fullSeed=1234567;const oldRandom=Math.random,oldTime=Date.now;
 Math.random=()=>{fullSeed=(Math.imul(fullSeed,1664525)+1013904223)>>>0;return fullSeed/4294967296};Date.now=()=>1700000000000;let fullOutput;
 try{clearTradeCache();game.__godotSetNewsId(Math.max(0,...full.news.map(n=>n.id))+1);game.store.set(full);const userPlayed=game.simulateDay(true);fullOutput={state:game.store.get(),randomState:fullSeed,userPlayed};game.store.set(null);}finally{Math.random=oldRandom;Date.now=oldTime;clearTradeCache();}
 console.log(`Full built-in league day: ${fullInput.schedule[fullInput.day].length} games.`);cases.push({input:fullInput,action:'day',seed:1234567,now:1700000000000,expected:fullOutput});
 // A complete short league: regular games, full best-of-seven playoffs, offseason and a new season.
 const shortRoster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 shortRoster.teams=[shortRoster.teams[0],shortRoster.teams[1],shortRoster.teams[12],shortRoster.teams[13]];shortRoster.gamesPerTeam=2;delete shortRoster.calendarEvents;
 const keep=new Set([...shortRoster.teams.flatMap(t=>t.players),...shortRoster.freeAgents]);shortRoster.players=Object.fromEntries(Object.entries(shortRoster.players).filter(([id])=>keep.has(id)));
 const initial=game.createGameState(shortRoster,shortRoster.teams[0].id);initial.preseason.done=true;const input=structuredClone(initial);let seed=191919,days=0,old=Math.random,clock=Date.now;
 Math.random=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296};Date.now=()=>1700000000000;
 let output;try{
  clearTradeCache();game.__godotSetNewsId(Math.max(0,...input.news.map(n=>n.id))+1);game.store.set(structuredClone(input));
  while(game.store.get().phase!=='offseason' && days<100){game.simulateDay(true);game.store.set(game.snapshot(game.store.get()));days++;}
  if(game.store.get().phase!=='offseason')throw Error('Cycle did not reach offseason');
  game.store.update(s=>off.beginNewSeason(s));output={state:game.store.get(),randomState:seed,userPlayed:false};game.store.set(null);
 }finally{Math.random=old;Date.now=clock;clearTradeCache();}
 console.log(`Reference cycle reached season two after ${days} days.`);cases.push({input,action:'cycle',seed:191919,now:1700000000000,expected:output});
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/career-simulation/CareerSimulation.csproj','--',path],{stdio:'inherit',timeout:600000});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
