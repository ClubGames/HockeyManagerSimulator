import {build} from 'esbuild';import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join} from 'node:path';import {pathToFileURL} from 'node:url';import {spawnSync} from 'node:child_process';import vm from 'node:vm';import assert from 'node:assert/strict';
const dir=mkdtempSync(join(tmpdir(),'hms-replay-'));try{
 const bundle=join(dir,'source.mjs');await build({stdin:{contents:`export * as game from './src/game/state.ts'; export * as roster from './src/game/roster.ts'; export * as replay from './src/game/rinkPlayback.ts'; export * as motion from './src/components/replayMotion.ts'; export {replayCelebration} from './src/components/replayCelebration.ts'; export {CELEB_NAME} from './src/game/playRink.ts';`,resolveDir:process.cwd()},bundle:true,platform:'node',format:'esm',outfile:bundle,logLevel:'silent'});
 const {game,roster,replay,motion,replayCelebration,CELEB_NAME}=await import(pathToFileURL(bundle));const random=Math.random;let seed=123456;Math.random=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
 let state,g,events;try{state=game.createGameState(roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),'ska');g=state.schedule.flat().find(x=>x.home===state.userTeamId||x.away===state.userTeamId);const sim=game.makeUserSim(state,g).sim;sim.simPeriod();sim.simPeriod();sim.simPeriod();while(sim.status!=='done'){if(sim.status==='ot')sim.simOT();else sim.simShootout();}events=sim.events.filter(e=>e.type==='goal');}finally{Math.random=random;}
 if(!events.length)throw Error('No real goal event');const teams=[state.teams[g.home],state.teams[g.away]],ps=state.players,cases=[];
 const add=e=>{const clip=replay.buildReplayClip(e,...teams,ps),samples=[];if(clip)for(const time of [-1,0,.1,.32,.5,.7,.95,1,2])for(const smooth of [false,true])samples.push({time,smooth,...replay.samplePath(clip.puck,time,smooth)});cases.push({event:e,clip,samples});};
 for(const e of events)add(e);
 const base=events[0];for(const team of [g.home,g.away])for(const period of [1,2,3,4])for(const shotType of ['wrist','slap','snap','backhand','tip','rebound'])add({...base,team,period,shotType,x:team===g.home?83:17,y:35,strength:'EV'});
 add({...base,player:'missing-player'});const context=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/replay-kernel.js','utf8'),context);for(const c of cases)assert.deepStrictEqual(JSON.parse(context.HockeyReplayKernel.create(JSON.stringify(state),JSON.stringify(c.event),g.home,g.away)),c.clip);
 // Recorded metadata only: compare every sampled interval to the original presentation helpers.
 const annotations=[];
 const addAnnotations=clip=>{
  const plan=motion.planMotion(clip),times=[-0.01,0,1,1.01];
  for(const item of [...clip.touches,...clip.celebrations])for(const t of [item.t0,item.t1])times.push(t-2e-9,t-5e-10,t,t+5e-10,t+2e-9);
  for(let i=0;i<=100;i++)times.push(i/100);
  annotations.push({clip,samples:times.map(time=>({time,carrier:motion.carrierAt(plan,time)?.id??null,celebration:replayCelebration(clip,clip.scorer,clip.attacking,time).move??null}))});
 };
 const keys=[{t:0,x:20,y:50,h:0},{t:1,x:80,y:50,h:0}];
 for(const side of [0,1])for(const dir of [-1,1])for(const kind of ['cel1','cel2','cel3','cel4','celStick','celKnee','celPump','celStickPump','celKneePump']){
  const scorer=`${side}~p`,other=`${1-side}~p`;
  addAnnotations({label:'recorded',duration:10,release:.6,goal:.7,scorer,attacking:side,dir,tracks:[{id:scorer,side,keys},{id:other,side:1-side,keys},{id:'keeper',side:1-side,goalie:true,keys}],puck:keys,
   touches:[{id:other,t0:.21,t1:.3},{id:scorer,t0:.1,t1:.2},{id:scorer,t0:.3,t1:.4},{id:'missing',t0:0,t1:1},{id:'keeper',t0:0,t1:1}],
   celebrations:[{id:scorer,kind:'cel1',t0:.7,t1:.95,start:.7},{id:scorer,kind,t0:.8,t1:.9,start:.7},{id:other,kind:'cel2',t0:.7,t1:1,start:.7}]});
 }
 // Deterministic overlapping and tied intervals exercise stable ordering and
 // exact boundary behaviour beyond the hand-written and real-clip fixtures.
 let fuzz=0x9812ab47;
 const rand=()=>((fuzz=(Math.imul(fuzz,1664525)+1013904223)>>>0)/4294967296);
 const kinds=['cel1','cel2','cel3','cel4','celStick','celKnee','celPump','celStickPump','celKneePump','futureGesture'];
 for(let fixture=0;fixture<120;fixture++){
  const side=fixture%2,scorer=`${side}~scorer`,other=`${1-side}~opponent`;
  const tracks=[{id:scorer,side,keys},{id:other,side:1-side,keys},{id:'keeper',side:1-side,goalie:true,keys}];
  const touches=[],celebrations=[];
  for(let i=0;i<14;i++){
   // Quantization deliberately creates overlapping intervals and equal starts.
   const t0=Math.floor(rand()*9)/10,t1=Math.min(1,t0+Math.floor(rand()*5)/10);
   touches.push({id:[scorer,other,'keeper','missing'][Math.floor(rand()*4)],t0,t1});
  }
  for(let i=0;i<8;i++){
   const t0=Math.floor(rand()*9)/10,t1=Math.min(1,t0+Math.floor(rand()*5)/10);
   celebrations.push({id:i%3===0?other:scorer,kind:kinds[Math.floor(rand()*kinds.length)],t0,t1,start:t0});
  }
  addAnnotations({label:'fuzz',duration:10,release:.5,goal:.6,scorer,attacking:side,dir:fixture%4<2?1:-1,tracks,puck:keys,touches,celebrations});
 }
 // Sampling uses deliberately nonuniform and duplicate timestamps, plus
 // empty/single-key paths and points outside the recorded key range.
 const paths=[];
 for(let fixture=0;fixture<180;fixture++){
  const length=fixture===0?0:fixture===1?1:2+Math.floor(rand()*28);
  const stamps=Array.from({length},()=>Math.floor(rand()*51)/50).sort((a,b)=>a-b);
  const path=stamps.map(t=>({t,x:rand()*120-10,y:rand()*120-10,h:rand()*3}));
  const times=[-1,0,1,2,...stamps.flatMap(t=>[t-1e-10,t,t+1e-10]),...Array.from({length:60},()=>rand()*1.4-.2)];
  paths.push({keys:path,samples:times.flatMap(time=>[false,true].map(smooth=>{const {x,y,h}=replay.samplePath(path,time,smooth);return {time,smooth,x,y,h};}))});
 }
 // Real clips: the first preview has a short tail; the later one includes newly recorded frames.
 const real=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/interactive-shootout.js','utf8'),real);
 const built=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));built.teams=built.teams.slice(0,2);const ids=new Set(built.teams.flatMap(t=>t.players));built.players=Object.fromEntries(Object.entries(built.players).filter(([id])=>ids.has(id)));
 const session=real.HockeyInteractiveShootout.createPeriod(JSON.stringify(built),JSON.stringify({mine:built.teams[0].id,theirs:built.teams[1].id,side:0,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true}),1);
 const neutral=JSON.stringify({mx:0,my:0,sprint:false,shoot:false,pass:false,swap:false,faceoff:false,deke:false});let s=JSON.parse(session.snapshot());
 for(let i=0;i<10000&&!s.ended&&s.score[0]+s.score[1]===0;i++)s=JSON.parse(session.tick(neutral));
 assert(s.score[0]+s.score[1]>0,'actual replay fixture has no goal');let early=JSON.parse(session.lastGoalReplay()).goal;assert(early?.available&&early.shortEnd);addAnnotations(early.clip);
 for(let i=0;i<240&&!s.ended;i++)s=JSON.parse(session.tick(neutral));let later=JSON.parse(session.lastGoalReplay()).goal;assert(later?.available&&!later.shortEnd);addAnnotations(later.clip);
 const file=join(dir,'cases.json');writeFileSync(file,JSON.stringify({state,home:g.home,away:g.away,cases,paths,annotations,celebrationNames:CELEB_NAME}));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/replays/Replays.csproj','--',file],{stdio:'inherit',timeout:300000});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
