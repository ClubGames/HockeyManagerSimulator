// Career match played on the ice: the bundled session (PlayRink + GameSim books) must enter the
// season exactly as the original commitUserResult does with the same result, random stream and clock.
import vm from 'node:vm';import assert from 'node:assert/strict';
import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-career-play-'));
const NEUTRAL=JSON.stringify({mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false});
try{
 const file=join(dir,'original.mjs');
 await build({stdin:{contents:`export * as game from './src/game/state';export {__godotResetPressSeq} from './src/game/press';export {clearTradeCache} from './src/game/ai';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent',plugins:[{name:'news-id',setup(b){b.onLoad({filter:/[\\/]src[\\/]game[\\/]press\.ts$/},args=>({loader:'ts',contents:readFileSync(args.path,'utf8')+'\nexport function __godotResetPressSeq() { pressSeq = 1; }\n'}));b.onLoad({filter:/[\\/]src[\\/]game[\\/]state\.ts$/},args=>({loader:'ts',contents:readFileSync(args.path,'utf8')+'\nexport function __godotSetNewsId(id: number) { newsId = id; }\n'}));}}]});
 const {game,clearTradeCache,__godotResetPressSeq}=await import(pathToFileURL(file));
 const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 const chosen=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.teams=chosen;roster.gamesPerTeam=8;delete roster.calendarEvents;
 const source=readFileSync('godot/assets/runtime/career-play.js','utf8');
 let total=0;const fixtures=[];
 // The fourth match is left to «Досимулировать» after 900 ticks (rink AI to the end of the period, then the engine).
 for(const [userIdx,seed,minutes,simAfter] of [[0,11,1],[1,29,1],[2,7,3],[3,41,1,900]]){
  const state=game.createGameState(roster,chosen[userIdx].id);state.preseason.done=true;
  const day=state.schedule.findIndex(d=>d.some(g=>g.home===state.userTeamId||g.away===state.userTeamId));state.day=day;
  const g=state.schedule[day].find(x=>x.home===state.userTeamId||x.away===state.userTeamId);
  const ctx=vm.createContext({});vm.runInContext(source,ctx);
  const request={gameId:g.id,difficulty:'pro',periodMinutes:minutes,penaltyClock:'period',autoSwitch:true};
  const text=JSON.stringify(state);
  for(const bad of [{...request,gameId:-1},{...request,periodMinutes:2}])assert.throws(()=>ctx.HockeyCareerPlay.createCareerMatch(text,JSON.stringify(bad),seed));
  assert.throws(()=>ctx.HockeyCareerPlay.createCareerMatch(JSON.stringify({...state,godotMatch:{}}),JSON.stringify(request),seed),/тренерский/);
  const s=ctx.HockeyCareerPlay.createCareerMatch(text,JSON.stringify(request),seed);
  const meta=JSON.parse(s.metadata());
  assert.equal(meta.userSide,g.home===state.userTeamId?0:1);assert.equal(meta.career.gameId,g.id);assert.equal(meta.kits.length,2);
  assert.ok(Object.keys(meta.players).length>=40,'both rosters are sent to the screen');
  assert.throws(()=>s.commit(1,1700000000000),/не завершён/);
  let snap=JSON.parse(s.snapshot()),ticks=0,blocks=1;
  while(!snap.ended){
   if(snap.phase==='break'){snap=JSON.parse(s.next());blocks++;continue;}
   if(ticks===simAfter){snap=JSON.parse(s.simRest());assert.ok(snap.ended&&snap.phase==='done','simRest ends the match');assert.throws(()=>s.simRest(),/завершён/);continue;}
   snap=JSON.parse(s.tick(NEUTRAL));if(++ticks>400000)throw new Error('match did not end');
  }
  const {result,clips}=JSON.parse(JSON.stringify(s.finished()));
  // Determinism: the same seed and inputs replay to the same books on any host generator
  // (AI goalie rotation and hit actors draw on Math.random). The host's Math.random is restored.
  {const hostRandom=vm.runInContext('Math.random',ctx);const again=ctx.HockeyCareerPlay.createCareerMatch(text,JSON.stringify(request),seed);let a=JSON.parse(again.snapshot());
   let n=0;while(!a.ended)a=JSON.parse(a.phase==='break'?again.next():n===simAfter?again.simRest():(n++,again.tick(NEUTRAL)));
   assert.equal(JSON.stringify(again.finished()),JSON.stringify({result,clips}),'same seed, same played match');assert.equal(vm.runInContext('Math.random',ctx),hostRandom,'host Math.random restored');}
  const goals=result.events.filter(e=>e.type==='goal');
  assert.equal(clips.length,goals.length,'one recording slot per goal event');
  assert.deepEqual([result.homeScore,result.awayScore],snap.score);
  const seedRandom=(userIdx*7919+101)>>>0,now=1700000000000;
  const committed=s.commit(seedRandom,now),out=JSON.parse(committed);
  fixtures.push({state:text,request,seed,randomState:seedRandom,now,gameId:g.id,score:snap.score,expected:committed,...(simAfter?{simAfter}:{})});
  assert.throws(()=>s.commit(seedRandom,now),/уже сохранён/);
  // The original transaction on a fresh copy with the same result.
  let x=seedRandom;const old=Math.random,time=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296};Date.now=()=>now;let expected;
  try{const fresh=JSON.parse(text);clearTradeCache();game.__godotSetNewsId(Math.max(0,...fresh.news.map(n=>n.id))+1);game.store.set(fresh);__godotResetPressSeq();game.commitUserResult(g.id,result);expected=JSON.parse(JSON.stringify(game.store.get()));game.store.set(null);clearTradeCache();}
  finally{Math.random=old;Date.now=time;}
  assert.deepEqual(out.state,expected,'career state equals the original commitUserResult');
  assert.equal(out.randomState,x,'random stream equals the original');
  const saved=out.state.schedule[day].find(x=>x.id===g.id);
  assert.ok(saved.played&&saved.result,'game is played');assert.deepEqual([saved.result.homeScore,saved.result.awayScore],snap.score);
  assert.equal(out.state.day,day+1,'the day advanced');assert.ok(out.state.schedule[day].every(x=>x.played),'other games of the day simulated');
  const recorded=clips.filter(Boolean);
  assert.equal(out.clips.length,clips.length);
  for(let i=0;i<clips.length;i++){
   const full=clips[i],thin=out.clips[i];if(!full){assert.equal(thin,null);continue;}
   assert.ok(Array.isArray(thin.tracks)&&thin.tracks.length===full.tracks.length&&thin.duration===full.duration&&thin.goal===full.goal&&thin.scorer===full.scorer,'real rink clip kept');
   for(const [a,b] of [[full.puck,thin.puck],...full.tracks.map((t,j)=>[t.keys,thin.tracks[j].keys])]){
    assert.ok(b.length>=2&&b[0].t===Math.round(a[0].t*1e5)/1e5&&b.at(-1).t===Math.round(a.at(-1).t*1e5)/1e5,'end keys kept');
   }
   const bytes=JSON.stringify(thin).length;assert.ok(bytes<JSON.stringify(full).length/3,'clip compacted');
   if(i===0)console.log(`clip ${JSON.stringify(full).length} → ${bytes} bytes`);
  }
  total+=ticks;
  console.log(`career played match ${userIdx}: ${snap.score.join(':')} after ${blocks} blocks, ${ticks} ticks, goals ${goals.length}, clips ${recorded.length}`);
 }
 const fixture=join(dir,'cases.json');writeFileSync(fixture,JSON.stringify(fixtures));
 const run=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/career-play/CareerPlay.csproj','--',resolve('godot/assets/runtime/career-play.js'),fixture],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`::notice title=Career played match::4 career matches played on the original rink (${total} ticks; one finished by «Досимулировать») and committed identically to commitUserResult`);
}finally{rmSync(dir,{recursive:true,force:true});}
