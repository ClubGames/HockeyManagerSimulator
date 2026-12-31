import {build} from 'esbuild';import assert from 'node:assert/strict';import vm from 'node:vm';
import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';import {spawnSync} from 'node:child_process';
const dir=mkdtempSync(join(tmpdir(),'hms-quick-'));
try{
 const file=join(dir,'original.mjs');
 // Extract the actual quickSim function, while avoiding bundling the unrelated React/3D UI.
 const component=readFileSync('src/components/QuickPlay.tsx','utf8'),begin=component.indexOf('interface Built '),end=component.indexOf('export function QuickPlay(',begin);assert(begin>=0&&end>begin);
 const quickSource=`import {GameSim} from '../../src/game/engine';import {matchTeam} from '../../src/net/teamPack';import type {TeamPack} from '../../src/net/wire';import type {Team,Player} from '../../src/types';type QuickKind='so'|'match';\n`+component.slice(begin,end);
 await build({stdin:{contents:`export {packTeam,matchTeam} from './src/net/teamPack'; export {GameSim} from './src/game/engine';export {quickSim} from './godot/tests/quick-simulation/original-extracted';export {buildReplayClip,buildRinkTimeline} from './src/game/rinkPlayback'; export {foldEvents,applyEvent} from './src/game/live';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent',plugins:[{name:'quick-original',setup(b){b.onResolve({filter:/original-extracted$/},()=>({path:'quick',namespace:'quick-original'}));b.onLoad({filter:/.*/,namespace:'quick-original'},()=>({contents:quickSource,loader:'ts',resolveDir:resolve('godot/tests')}));}}]});
 const {packTeam,matchTeam,GameSim,quickSim,buildReplayClip,buildRinkTimeline,foldEvents,applyEvent}=await import(pathToFileURL(file));
 const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));roster.teams=roster.teams.slice(0,2);const ids=new Set(roster.teams.flatMap(t=>t.players));roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>ids.has(id)));
 const rosterText=JSON.stringify(roster),source=readFileSync('godot/assets/runtime/quick-simulation.js','utf8'),context=vm.createContext({});vm.runInContext(source,context);
 const actual=(request,seed)=>JSON.parse(context.HockeyQuickSimulation.simulate(rosterText,JSON.stringify(request),seed));
 const playbackContext=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/quick-playback.js','utf8'),playbackContext);
 const replayContext=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/replay-kernel.js','utf8'),replayContext);
 async function original(request,seed){
  const mine=await packTeam(roster,request.mine,null),theirs=await packTeam(roster,request.theirs,null),side=request.side;
  const {sim,H,A,P}=quickSim(mine,theirs,side,request.kind,request.shooters);
  const before=Math.random;let rng=seed>>>0;Math.random=()=>{rng=(Math.imul(rng,1664525)+1013904223)>>>0;return rng/4294967296;};
  try{let result;if(request.kind==='so'){sim.simShootout();result=sim.result();}else result=sim.runAll();return JSON.parse(JSON.stringify({home:H,away:A,players:P,result,randomAfter:rng,kind:request.kind}));}
  finally{Math.random=before;}
 }
 const mine=roster.teams[0].id,theirs=roster.teams[1].id,pack=await packTeam(roster,mine,null),candidates=Object.values(matchTeam(pack,0).players).filter(p=>p.position!=='G').map(p=>p.id.slice(2));
 // Select from the actual dressed candidates, not arbitrary roster players.
 const probe=new GameSim({id:'home',lineup:matchTeam(pack,0).lineup},{id:'away',lineup:matchTeam(pack,1).lineup},{...matchTeam(pack,0).players,...matchTeam(pack,1).players},false,null);
 const shooters=probe.shootoutCandidates(0).slice(0,3).map(id=>id.slice(2));assert.equal(shooters.length,3);assert(shooters.every(id=>candidates.includes(id)));
 const cases=[];let count=0,observed={ot:false,so:false};
 function playback(out){
  const text=JSON.stringify(out),events=out.result.events,ranges=[];let start=-1;
  for(let i=0;i<events.length;i++){if(events[i].type==='period_start')start=i;if(events[i].type==='period_end'){assert(start>=0);ranges.push(events.slice(start,i+1));start=-1;}}assert.equal(start,-1);
  let prior=[];const blocks=[];
  for(let index=0;index<ranges.length;index++){
   const block=ranges[index],got=JSON.parse(playbackContext.HockeyQuickPlayback.prepare(text,index));blocks.push(got);assert.equal(got.count,ranges.length);assert.deepEqual(got.events,block);assert.equal(got.start,block[0].sec);assert.equal(got.end,block.at(-1).sec);
   const kind=out.result.so&&block[0].period===out.result.periods?'so':block[0].period>3?'ot':'playing';assert.equal(got.kind,kind);if(kind==='so')observed.so=true;if(kind==='ot')observed.ot=true;
   const live=foldEvents(prior,out.home.id);const visible=()=>JSON.parse(JSON.stringify(Object.fromEntries(['score','shots','xg','dangerShots','hits','pim','ppGoals','ppChances','periods','goalies','penUntil','box'].map(k=>[k,live[k]]))));assert.deepEqual(got.before,live.score);assert.deepEqual(got.liveBefore,visible());assert.deepEqual(got.shotsBefore,live.shotMap);assert.equal(got.blockDuration,kind==='so'?0:kind==='ot'?300:1200);
   assert.deepEqual(got.timeline,kind==='so'?[]:JSON.parse(JSON.stringify(buildRinkTimeline(block,out.home,out.away,out.players,got.start,got.end))));
   for(let i=0;i<block.length;i++){const n=live.shotMap.length;applyEvent(live,block[i],out.home.id);assert.deepEqual(got.liveAfter[i],visible());assert.deepEqual(got.shotsAfter[i],live.shotMap.length>n?live.shotMap.at(-1):null);}
   prior.push(...block);
  }
  assert.deepEqual(prior,events);assert.deepEqual(blocks.at(-1).liveAfter.at(-1).score,[out.result.homeScore,out.result.awayScore]);assert.throws(()=>playbackContext.HockeyQuickPlayback.prepare(text,ranges.length));assert.equal(JSON.stringify(out),text);return blocks;
 }
 for(const opponent of [theirs,mine])for(const side of [0,1])for(const kind of ['match','so'])for(const seed of [31,451]){
  const request={mine,theirs:opponent,side,kind,...(kind==='so'?{shooters:[...shooters].reverse()}:{} )};
  const expected=await original(request,seed),out=actual(request,seed);assert.deepEqual(out,expected);assert.deepEqual(actual(request,seed),out);assert.notEqual(out.home.id,out.away.id);assert(out.result.homeScore!==out.result.awayScore);assert.equal(out.result.so,kind==='so'?true:out.result.so);if(kind==='so')assert(out.result.events.some(e=>e.type==='so_goal'||e.type==='so_miss'));if(seed===31&&opponent===mine&&side===0&&kind==='match'){assert(out.result.events.some(e=>e.type==='goal'&&e.player),'Quick UI replay fixture has no goal');assert(out.result.shotMap?.length>0,'Quick UI fixture has no shot map');}
  const blocks=playback(out);
  const goal=out.result.events.find(e=>e.type==='goal'&&e.player);let clip=null;
  if(goal){const state={teams:{[out.home.id]:out.home,[out.away.id]:out.away},players:out.players};clip=buildReplayClip(goal,out.home,out.away,out.players);assert(clip);assert.deepEqual(JSON.parse(replayContext.HockeyReplayKernel.create(JSON.stringify(state),JSON.stringify(goal),out.home.id,out.away.id)),clip);}
  if(seed===31)cases.push({request,seed,expected,blocks,...(goal?{goal,clip}: {})});count++;
 }
 // Find actual overtime and match-deciding shootout fixtures, not only standalone shootouts.
 for(let seed=1;seed<500&&(!observed.ot||!observed.matchSo);seed++){
  const out=actual({mine,theirs,side:0,kind:'match'},seed);
  if((out.result.ot&&!observed.ot)||(out.result.so&&!observed.matchSo)){
   const blocks=playback(out);if(out.result.so)observed.matchSo=true;
   cases.push({request:{mine,theirs,side:0,kind:'match'},seed,expected:out,blocks});
  }
 }
 assert(observed.ot&&observed.matchSo&&observed.so,'Missing overtime or shootout playback fixture');
 for(const request of [{mine:'missing',theirs,side:0,kind:'match'},{mine,theirs,side:2,kind:'so'},{mine,theirs,side:0,kind:'so',shooters:[shooters[0],shooters[0]]},{mine,theirs,side:0,kind:'so',shooters:['missing']},{mine,theirs,side:0,kind:'match',shooters:[shooters[0]]}])assert.throws(()=>actual(request,31));
 assert.equal(JSON.stringify(roster),rosterText,'Roster mutated');
 const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify({roster,cases}));
 const run=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/quick-simulation/QuickSimulation.csproj','--',fixture],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`Quick simulation: ${count} original matches/shootouts, both sides and same-club cases passed.`);
}finally{rmSync(dir,{recursive:true,force:true});}
