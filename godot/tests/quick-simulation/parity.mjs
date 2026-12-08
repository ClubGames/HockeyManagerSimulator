import {build} from 'esbuild';import assert from 'node:assert/strict';import vm from 'node:vm';
import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';import {spawnSync} from 'node:child_process';
const dir=mkdtempSync(join(tmpdir(),'hms-quick-'));
try{
 const file=join(dir,'original.mjs');await build({stdin:{contents:`export {packTeam,matchTeam} from './src/net/teamPack'; export {GameSim} from './src/game/engine';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});
 const {packTeam,matchTeam,GameSim}=await import(pathToFileURL(file));
 const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));roster.teams=roster.teams.slice(0,2);const ids=new Set(roster.teams.flatMap(t=>t.players));roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>ids.has(id)));
 const rosterText=JSON.stringify(roster),source=readFileSync('godot/assets/runtime/quick-simulation.js','utf8'),context=vm.createContext({});vm.runInContext(source,context);
 const actual=(request,seed)=>JSON.parse(context.HockeyQuickSimulation.simulate(rosterText,JSON.stringify(request),seed));
 async function original(request,seed){
  const mine=await packTeam(roster,request.mine,null),theirs=await packTeam(roster,request.theirs,null),side=request.side;
  const h=matchTeam(side===0?mine:theirs,0),a=matchTeam(side===0?theirs:mine,1),players={...h.players,...a.players};
  const sim=new GameSim({id:h.team.id,lineup:h.lineup,name:h.team.name},{id:a.team.id,lineup:a.lineup,name:a.team.name},players,false,null);
  const before=Math.random;let rng=seed>>>0;Math.random=()=>{rng=(Math.imul(rng,1664525)+1013904223)>>>0;return rng/4294967296;};
  try{let result;if(request.kind==='so'){sim.status='so';sim.period=4;if(request.shooters?.length)sim.soOrder[side]=request.shooters.map(id=>`${side}~${id}`);sim.simShootout();result=sim.result();}else result=sim.runAll();return JSON.parse(JSON.stringify({home:h.team,away:a.team,players,result,randomAfter:rng,kind:request.kind}));}
  finally{Math.random=before;}
 }
 const mine=roster.teams[0].id,theirs=roster.teams[1].id,pack=await packTeam(roster,mine,null),candidates=Object.values(matchTeam(pack,0).players).filter(p=>p.position!=='G').map(p=>p.id.slice(2));
 // Select from the actual dressed candidates, not arbitrary roster players.
 const probe=new GameSim({id:'home',lineup:matchTeam(pack,0).lineup},{id:'away',lineup:matchTeam(pack,1).lineup},{...matchTeam(pack,0).players,...matchTeam(pack,1).players},false,null);
 const shooters=probe.shootoutCandidates(0).slice(0,3).map(id=>id.slice(2));assert.equal(shooters.length,3);assert(shooters.every(id=>candidates.includes(id)));
 const cases=[];let count=0;
 for(const opponent of [theirs,mine])for(const side of [0,1])for(const kind of ['match','so'])for(const seed of [31,451]){
  const request={mine,theirs:opponent,side,kind,...(kind==='so'?{shooters:[...shooters].reverse()}:{} )};
  const expected=await original(request,seed),out=actual(request,seed);assert.deepEqual(out,expected);assert.deepEqual(actual(request,seed),out);assert.notEqual(out.home.id,out.away.id);assert(out.result.homeScore!==out.result.awayScore);assert.equal(out.result.so,kind==='so'?true:out.result.so);if(kind==='so')assert(out.result.events.some(e=>e.type==='so_goal'||e.type==='so_miss'));
  if(seed===31)cases.push({request,seed,expected});count++;
 }
 for(const request of [{mine:'missing',theirs,side:0,kind:'match'},{mine,theirs,side:2,kind:'so'},{mine,theirs,side:0,kind:'so',shooters:[shooters[0],shooters[0]]},{mine,theirs,side:0,kind:'so',shooters:['missing']},{mine,theirs,side:0,kind:'match',shooters:[shooters[0]]}])assert.throws(()=>actual(request,31));
 assert.equal(JSON.stringify(roster),rosterText,'Roster mutated');
 const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify({roster,cases}));
 const run=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/quick-simulation/QuickSimulation.csproj','--',fixture],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`Quick simulation: ${count} original matches/shootouts, both sides and same-club cases passed.`);
}finally{rmSync(dir,{recursive:true,force:true});}
