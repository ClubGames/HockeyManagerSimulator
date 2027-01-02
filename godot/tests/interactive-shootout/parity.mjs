import {build} from 'esbuild';
import assert from 'node:assert/strict';
import vm from 'node:vm';
import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join,resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {spawnSync} from 'node:child_process';
const playsOf=r=>r.plays.slice(-6).map(p=>({tau:p.tau,kind:p.kind,side:p.side,player:p.player??null,text:p.text}));
const tallyOf=attempts=>attempts.reduce((t,a)=>{if(a.goal)t[a.side]++;return t;},[0,0]);
const dir=mkdtempSync(join(tmpdir(),'hms-interactive-'));
try {
 const file=join(dir,'original.mjs');
 await build({stdin:{contents:"export {packTeam,matchTeam} from './src/net/teamPack';export {GameSim} from './src/game/engine';export {PlayRink,NO_PAD} from './src/game/playRink';export {resolveUniform} from './src/game/uniforms';export {soNext} from './src/game/shootout';export {archivedGoalReplay,goalClipBounds,goalReplayIndex,goalReplayList,goalReplayWindow,keepGoalClips,GOAL_REPLAY_LIMIT} from './godot/runtime/goal-replay-archive';",resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});
 const {packTeam,matchTeam,GameSim,PlayRink,NO_PAD,soNext,archivedGoalReplay,goalClipBounds,goalReplayIndex,goalReplayList,goalReplayWindow,keepGoalClips,GOAL_REPLAY_LIMIT,resolveUniform}=await import(pathToFileURL(file));
 // Exercise the retention boundary and missing/short recordings without changing the rink.
 const fake=(period,tau)=>({period,tau,scorer:'0~player',side:0,clockRemaining:60-tau,clip:null,shortStart:false,shortEnd:false,reason:'unavailable'});
 const missing=fake(1,3);assert.deepEqual(archivedGoalReplay(missing),{available:false,period:1,scorer:'0~player',side:0,clockRemaining:57,clip:null,shortStart:false,shortEnd:false});
 const missingBefore=JSON.stringify(missing);archivedGoalReplay(missing);assert.equal(JSON.stringify(missing),missingBefore,'metadata read mutated archive');
 const noClipRead=fake(1,1);Object.defineProperty(noClipRead,'clip',{get(){throw new Error('list touched a recording');}});
 assert.deepEqual(goalReplayList([noClipRead]),{omitted:0,goals:[{period:1,scorer:'0~player',side:0,clockRemaining:59}]});
 const full={duration:10.4,goal:7/10.4},early={duration:6,goal:2/6},late={duration:8,goal:7/8};
 assert.deepEqual(goalClipBounds(null),{shortStart:false,shortEnd:false});
 assert.deepEqual(goalClipBounds(full),{shortStart:false,shortEnd:false});
 assert.deepEqual(goalClipBounds(early),{shortStart:true,shortEnd:false});
 assert.deepEqual(goalClipBounds(late),{shortStart:false,shortEnd:true});
 const archive=Array.from({length:18},(_,i)=>fake(1,i));
 keepGoalClips(archive,1,t=>t===0?early:t===1?late:t===2?null:full);
 assert(archive[0].shortStart&&!archive[0].shortEnd);assert(!archive[1].shortStart&&archive[1].shortEnd);assert.equal(archive[2].reason,'unavailable');
 for(let i=18;i<25;i++)archive.push(fake(2,i));
 const fetched=[];keepGoalClips(archive,2,t=>{fetched.push(t);return full;});
 assert.equal(GOAL_REPLAY_LIMIT,20);assert.deepEqual(fetched,[18,19,20,21,22,23,24]);
 for(const [total,count,omitted] of [[0,0,0],[1,1,0],[19,19,0],[20,20,0],[21,20,1],[1000,20,980]])assert.deepEqual(goalReplayWindow(total),{count,omitted});
 for(const bad of [-1,.5,NaN,Infinity])assert.throws(()=>goalReplayWindow(bad));
 for(const total of [0,1,19,20,21,25,100]){
  const entries=Array.from({length:total},(_,i)=>i),window=goalReplayWindow(total);
  assert.deepEqual(Array.from({length:window.count},(_,i)=>entries[goalReplayIndex(i,total)]),entries.slice(window.omitted));
  for(const bad of [-1,window.count,.5,NaN,Infinity,'0'])assert.throws(()=>goalReplayIndex(bad,total));
 }
 for(const total of [0,1,19,20,21,25,100]){
  const entries=Array.from({length:total},(_,i)=>fake(i+1,i)),before=JSON.stringify(entries),list=goalReplayList(entries),omitted=Math.max(0,total-20);
  assert.equal(list.omitted,omitted);assert.equal(list.goals.length,total-omitted);
  assert.deepEqual(list.goals,entries.slice(omitted).map(({period,scorer,side,clockRemaining})=>({period,scorer,side,clockRemaining})));
  if(list.goals.length)list.goals[0].scorer='changed';assert.equal(JSON.stringify(entries),before,'list leaked or mutated source');
 }
 assert(archive.slice(0,5).every(x=>x.clip===null&&x.reason==='limit'));
 assert.deepEqual(archivedGoalReplay(archive[0]),{available:false,period:1,scorer:'0~player',side:0,clockRemaining:60,clip:null,shortStart:true,shortEnd:false},'eviction discarded event metadata');
 assert(archive.slice(5).every(x=>x.clip===full&&x.reason===null));
 assert.equal(archive.filter(x=>x.clip).length,20);
 const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 roster.teams=roster.teams.slice(0,2);const ids=new Set(roster.teams.flatMap(t=>t.players));roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>ids.has(id)));
 const rosterText=JSON.stringify(roster), ctx=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/interactive-shootout.js','utf8'),ctx);
 const mine=roster.teams[0].id,theirs=roster.teams[1].id;
 function directLiveGoal(rink,period,index=-1){
  const goal=rink.goalsFor.at(index);if(!goal)return {goal:null};
  const clip=rink.goalClip(goal.tau);
  return JSON.parse(JSON.stringify({goal:{available:!!clip,period,scorer:goal.id,side:goal.side,clockRemaining:Math.max(0,rink.len-goal.clock),clip,
   shortStart:!!clip&&clip.duration*clip.goal<7-1e-6,shortEnd:!!clip&&clip.duration*(1-clip.goal)<3.4-1e-6}}));
 }
 function expectedList(goals){const omitted=Math.max(0,goals.length-20);return {omitted,goals:goals.slice(omitted).map(({period,scorer,side,clockRemaining})=>({period,scorer,side,clockRemaining}))};}
 function rinkList(rink){return expectedList(rink.goalsFor.map(g=>({period:1,scorer:g.id,side:g.side,clockRemaining:Math.max(0,rink.len-g.clock)})));}
 const sampleBox=[[['minor',1250],['coincidental',1300,true]],[['misconduct',1600,true],['ejected',10000000,true]]];
 const sampleCopy=JSON.stringify(sampleBox),sampleCarry=JSON.parse(JSON.stringify(ctx.HockeyInteractiveShootout.playedCarryReport(sampleBox,1200)));
 assert.deepEqual(sampleCarry,[[{id:'minor',left:50,fullStrength:false,ejected:false},{id:'coincidental',left:100,fullStrength:true,ejected:false}],[{id:'misconduct',left:400,fullStrength:true,ejected:false},{id:'ejected',left:9998800,fullStrength:true,ejected:true}]]);
 assert.equal(JSON.stringify(sampleBox),sampleCopy,'carry report mutated the books');
 const pack=await packTeam(roster,mine,null), candidateTeam=matchTeam(pack,0);
 const probe=new GameSim({id:candidateTeam.team.id,lineup:candidateTeam.lineup},{id:candidateTeam.team.id,lineup:candidateTeam.lineup},candidateTeam.players,false,null);
 const shooters=probe.shootoutCandidates(0).slice(0,3).map(id=>id.slice(2)).reverse();assert.equal(shooters.length,3);
 const cases=[];let controlFrames=0, seenAttempts=0, total=0;
 for(const side of [0,1])for(const opponent of [theirs,mine]) {
  const request={mine,theirs:opponent,side,difficulty:side?'star':'pro',shooters},seed=73+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,opponent,null);
  const h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const sim=new GameSim({id:h.team.id,lineup:h.lineup,name:h.team.name},{id:a.team.id,lineup:a.lineup,name:a.team.name},players,false,null);
  sim.soOrder[side]=shooters.map(id=>`${side}~${id}`);
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'so',periodMinutes:20,seed,difficulty:request.difficulty,so:{order:sim.soOrders()}});
  const session=ctx.HockeyInteractiveShootout.create(rosterText,JSON.stringify(request),seed);
  assert.deepEqual(JSON.parse(session.metadata()),JSON.parse(JSON.stringify({home:h.team,away:a.team,players,kits:[resolveUniform(h.team,0),resolveUniform(a.team,1)]})));
  const get=(events=[])=>JSON.parse(JSON.stringify({tau:rink.tau,ended:rink.ended,frame:rink.frameAt(rink.tau),hud:rink.hud(),aim:rink.aimMarker(),shootout:rink.shootout,attempts:rink.soAttempts,events}));
  assert.deepEqual(JSON.parse(session.snapshot()),get());
  const pads=[],samples=[];let ownStart=-1, beforeControlled=null, moved=false, events=[];
  for(let i=0;i<30000&&!rink.ended;i++) {
   const live=rink.shootout?.live;
   if(live?.side===side){if(ownStart<0)ownStart=i;controlFrames++;const frame=rink.frameAt(rink.tau).skaters.find(s=>s.ctrl);if(frame){if(!beforeControlled)beforeControlled=frame.pos;else if(Math.abs(frame.pos.x-beforeControlled.x)>1)moved=true;}}
   else {ownStart=-1;beforeControlled=null;}
   const age=ownStart<0?-1:i-ownStart;
   const pad={mx:age>=0?(side===0?1:-1):0,my:0,sprint:age>=0,shoot:age>=150&&age<175,deke:false};
   rink.advance(1/60,{...NO_PAD,...pad});const out=rink.drain();events.push(...out.filter(x=>x.type==='soAttempt'));
   const got=JSON.parse(session.tick(JSON.stringify(pad))), expected=get(out);
   assert.deepEqual(got,expected,`original mismatch at ${side}/${opponent}/${i}`);
   if(i<1800){pads.push(pad);if(i%60===0||i===1799)samples.push({step:i,expected});}
   total++;
  }
  assert(rink.ended,'series did not end');assert.equal(soNext(rink.soAttempts),null);assert(moved,'manual movement did not move a shooter');
  assert(events.length>0);assert.equal(events.length,rink.soAttempts.length);assert(rink.releases.some(r=>r.side===side&&r.kind!=='pass'&&r.kind!=='saucer'),'manual shot was not released');seenAttempts+=events.length;
  const finished=session.snapshot();assert.equal(session.tick(JSON.stringify({mx:0,my:0,sprint:false,shoot:false,deke:false})),finished,'finished series advanced or repeated events');
  cases.push({request,seed,pads,samples});
 }
 // Real PlayRink right-stick shots and dekes for both sides.
 let skillSteps=0;
 for(const side of [0,1]) for(const mode of ['wrist','slap','deke']) {
  const request={mine,theirs,side,difficulty:'pro',shooters},seed=92+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,theirs,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const sim=new GameSim({id:h.team.id,lineup:h.lineup,name:h.team.name},{id:a.team.id,lineup:a.lineup,name:a.team.name},players,false,null);sim.soOrder[side]=shooters.map(id=>`${side}~${id}`);
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'so',periodMinutes:20,seed,difficulty:'pro',so:{order:sim.soOrders()}});
  const session=ctx.HockeyInteractiveShootout.create(rosterText,JSON.stringify(request),seed);
  const pads=[],samples=[];let age=0,shot=false;
  for(let i=0;i<4000&&!rink.ended;i++){
   const live=rink.shootout?.live;if(live?.side===side)age++;else age=0;
   const sy=mode==='wrist'?(age>=120&&age<124?-1:0):mode==='slap'?(age>=90&&age<116?1:age>=117&&age<121?-1:0):0;
   const pad={mx:age>0?(side===0?1:-1):0,my:0,sx:mode==='deke'&&age>=90&&age<94?1:0,sy,sprint:age>0,shoot:mode==='deke'&&age>=150&&age<175,deke:false};
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain();
   const expected=JSON.parse(JSON.stringify({tau:rink.tau,ended:rink.ended,frame:rink.frameAt(rink.tau),hud:rink.hud(),aim:rink.aimMarker(),shootout:rink.shootout,attempts:rink.soAttempts,events}));
   assert.deepEqual(JSON.parse(session.tick(JSON.stringify(pad))),expected,`skill-stick mismatch side ${side} step ${i}`);
   pads.push(pad);skillSteps++;if(i%60===0)samples.push({step:i,expected});
   if(mode==='deke'?rink.frameAt(rink.tau).skaters.some(s=>s.ctrl&&s.move==='side'):rink.releases.some(r=>r.side===side&&r.kind===mode))shot=true;
   if(shot&&rink.soAttempts.some(x=>x.side===side))break;
  }
  assert(shot&&rink.soAttempts.some(x=>x.side===side),`${mode} skill stick did not produce a real attempt`);
  cases.push({request,seed,pads,samples});
 }
 console.log(`Skill-stick parity: ${skillSteps} steps across wrist shots, slap shots and dekes on both sides.`);
 // Aim is the original, pre-error preview, not a simulated shot or guessed trajectory.
 for(const side of [0,1]) {
  const request={mine,theirs,side,difficulty:'pro',shooters},seed=111+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,theirs,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const sim=new GameSim({id:h.team.id,lineup:h.lineup,name:h.team.name},{id:a.team.id,lineup:a.lineup,name:a.team.name},players,false,null);sim.soOrder[side]=shooters.map(id=>`${side}~${id}`);
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'so',periodMinutes:20,seed,difficulty:'pro',so:{order:sim.soOrders()}});
  const session=ctx.HockeyInteractiveShootout.create(rosterText,JSON.stringify(request),seed), pads=[],samples=[];
  let age=0,negative=null,positive=null,withoutControl=false;
  for(let i=0;i<3000&&!rink.ended;i++) {
   const live=rink.shootout?.live;age=live?.side===side?age+1:0;
   const pad={mx:age?(side===0?1:-1):0,my:age?(age<60?-.8:.8):0,sprint:false,shoot:false,deke:false};
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain(),aim=rink.aimMarker();
   const expected=JSON.parse(JSON.stringify({tau:rink.tau,ended:rink.ended,frame:rink.frameAt(rink.tau),hud:rink.hud(),aim,shootout:rink.shootout,attempts:rink.soAttempts,events}));
   const got=JSON.parse(session.tick(JSON.stringify(pad)));assert.deepEqual(got,expected,`aim mismatch ${side}/${i}`);
   assert.equal(session.snapshot(),session.snapshot(),'reading aim changed the snapshot');
   if(!got.hud.ctl){assert.equal(aim,null);withoutControl=true;}
   if(aim){assert(Math.abs(aim.x-(side===0?26:-26))<1e-8);assert(Math.abs(aim.z)<1);if(age===50)negative=aim.z;if(age===80)positive=aim.z;}
   pads.push(pad);if(i%60===0||age===50||age===80)samples.push({step:i,expected});
   if(negative!==null&&positive!==null&&withoutControl)break;
  }
  assert(withoutControl&&negative!==null&&positive!==null&&negative<positive,'aim marker did not track steering');
  cases.push({request,seed,pads,samples});
 }
 // An independent regulation period: full per-tick parity and sampled Jint playback.
 let periodSteps=0,periodShots=0,periodFaces=0,manualPasses=0,manualShots=0,goals=0;
 for(const side of [0,1])for(const opponent of [theirs,mine]) {
  const request={mine,theirs:opponent,side,difficulty:side?'star':'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true},seed=140+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,opponent,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:1,periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:request.difficulty,seed});
  const session=ctx.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify(request),seed);
  const get=(events=[])=>JSON.parse(JSON.stringify({tau:rink.tau,clock:rink.clock,length:rink.len,ended:rink.ended,score:rink.score,shots:rink.shots,hits:rink.hits,faceoffWins:rink.faceoffWins,men:rink.men(),boxed:rink.boxed(),frame:rink.frameAt(rink.tau),hud:rink.hud(),aim:rink.aimMarker(),bench:{line:rink.lineOn(side),energy:rink.shiftEnergy(side),pulled:rink.pulled[side],forecheck:rink.forecheck[side],breakout:rink.breakout[side],timeout:rink.timeoutNow(),timeouts:rink.timeoutLeft},plays:playsOf(rink),events}));
  assert.deepEqual(JSON.parse(session.metadata()),JSON.parse(JSON.stringify({home:h.team,away:a.team,players,userSide:side,kits:[resolveUniform(h.team,0),resolveUniform(a.team,1)]})));assert.deepEqual(JSON.parse(session.snapshot()),get());
  assert.deepEqual(JSON.parse(session.lastGoalReplay()),{goal:null});
  assert.deepEqual(JSON.parse(session.liveGoalCount()),{count:0,omitted:0});assert.deepEqual(JSON.parse(session.liveGoalList()),{omitted:0,goals:[]});assert.throws(()=>session.liveGoalReplay(0));
  const pads=[],samples=[],tally=[0,0];let carryAge=0,carryCount=0,controlled=0,releaseCount=0,goalStep=-1;
  for(let i=0;i<40000&&!rink.ended;i++) {
   const hud=rink.hud();if(hud.ctl)controlled++;
   if(hud.context==='carry'){if(carryAge===0)carryCount++;carryAge++;}else carryAge=0;
   const pad={mx:side===0?1:-1,my:Math.sin(i/160)*.6,sx:0,sy:0,sprint:i%200<75,shoot:carryAge>=12&&carryAge<28&&carryCount%2===0,pass:carryAge>=12&&carryAge<28&&carryCount%2===1,swap:i%310===0,faceoff:hud.foCue==='now',deke:i%260===0};
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain(),expected=get(events);
   assert.deepEqual(JSON.parse(session.tick(JSON.stringify(pad))),expected,`period mismatch ${side}/${opponent}/${i}`);
   periodShots+=events.filter(x=>x.type==='shot').length;periodFaces+=events.filter(x=>x.type==='faceoff').length;periodSteps++;
   for(const event of events)if(event.type==='shot'&&event.outcome==='goal'){tally[event.side]++;goals++;}
   for(const release of rink.releases.slice(releaseCount))if(release.id===hud.ctl&&release.side===side){if(release.kind==='pass'||release.kind==='saucer')manualPasses++;else manualShots++;}releaseCount=rink.releases.length;
   pads.push(pad);if(i%60===0||rink.ended)samples.push({step:pads.length-1,expected});
   if(events.some(e=>e.type==='shot'&&e.outcome==='goal'))goalStep=i;
   if(!rink.ended&&goalStep>=0&&(i===goalStep||i===goalStep+240)){
    const before=session.snapshot(),live=directLiveGoal(rink,1);assert.deepEqual(JSON.parse(session.lastGoalReplay()),live);
    assert.equal(session.snapshot(),before,'live goal replay changed the rink');
    pads.push({lastGoalReplay:true});samples.push({step:pads.length-1,expected:live});
    const window=goalReplayWindow(rink.goalsFor.length);assert.deepEqual(JSON.parse(session.liveGoalCount()),window);
    pads.push({liveGoalCount:true});samples.push({step:pads.length-1,expected:window});
    const list=rinkList(rink);assert.deepEqual(JSON.parse(session.liveGoalList()),list);assert.equal(session.snapshot(),before);
    pads.push({liveGoalList:true});samples.push({step:pads.length-1,expected:list});
    for(let n=0;n<window.count;n++){
     const replay=directLiveGoal(rink,1,window.omitted+n);assert.deepEqual(JSON.parse(session.liveGoalReplay(n)),replay);assert.equal(session.snapshot(),before);
     pads.push({liveGoalReplay:n});samples.push({step:pads.length-1,expected:replay});
    }
    for(const bad of [-1,window.count,.5,NaN,'0'])assert.throws(()=>session.liveGoalReplay(bad));
   }
  }
  assert(rink.ended&&rink.clock>=rink.len&&controlled>0,'period did not finish with user control');assert.deepEqual(rink.score,tally,'score did not match original goal events');
  const finished=session.snapshot(),neutral={mx:0,my:0,sprint:false,shoot:false,pass:false,swap:false,faceoff:false,deke:false};
  assert.equal(session.tick(JSON.stringify(neutral)),finished,'finished period advanced');assert.throws(()=>session.command('timeout'));
  const finalReplay=directLiveGoal(rink,1);assert.deepEqual(JSON.parse(session.lastGoalReplay()),finalReplay);assert.equal(session.snapshot(),finished);
  pads.push({lastGoalReplay:true});samples.push({step:pads.length-1,expected:finalReplay});
  const finalWindow=goalReplayWindow(rink.goalsFor.length);assert.deepEqual(JSON.parse(session.liveGoalCount()),finalWindow);
  pads.push({liveGoalCount:true});samples.push({step:pads.length-1,expected:finalWindow});
  const finalList=rinkList(rink);assert.deepEqual(JSON.parse(session.liveGoalList()),finalList);assert.equal(session.snapshot(),finished);
  pads.push({liveGoalList:true});samples.push({step:pads.length-1,expected:finalList});
  for(let n=0;n<finalWindow.count;n++){
   const replay=directLiveGoal(rink,1,finalWindow.omitted+n);assert.deepEqual(JSON.parse(session.liveGoalReplay(n)),replay);assert.equal(session.snapshot(),finished);
   pads.push({liveGoalReplay:n});samples.push({step:pads.length-1,expected:replay});
  }
  assert(rink.releases.some(r=>r.side===side),'no release by user team');
  cases.push({mode:'period',request,seed,pads,samples});
 }
 assert(periodShots>0&&periodFaces>0,'period fixtures missed shots or faceoffs');
 console.log(`Regulation period parity: ${periodSteps} steps, ${periodShots} shots, ${periodFaces} faceoffs, ${goals} goals, ${manualPasses} controlled passes, ${manualShots} controlled shots across both sides and same-team fixtures.`);
 assert(manualPasses>0&&manualShots>0,'fixtures did not exercise controlled passes and shots');
 // Two real goals within the same rink in both modes, including lazy reads of the older clip.
 // A long period and neutral controls let PlayRink score both without test-only mutations.
 for(const mode of ['period','match']) {
  const request={mine,theirs,side:0,difficulty:'pro',periodMinutes:20,penaltyClock:'period',autoSwitch:true},seed=8;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,theirs,null),h=matchTeam(m,0),a=matchTeam(t,1),players={...h.players,...a.players};
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:0,kind:'reg',period:1,periodMinutes:20,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed});
  const session=mode==='match'?ctx.HockeyInteractiveShootout.createMatch(rosterText,JSON.stringify(request),seed):ctx.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify(request),seed),pads=[],samples=[];
  const pad={mx:0,my:0,sx:0,sy:0,sprint:false,shoot:false,pass:false,swap:false,faceoff:false,deke:false};
  let secondAt=-1,checks=0,earlyDuration=0;
  for(let i=0;i<20000&&!rink.ended;i++){
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain(),state=JSON.parse(session.tick(JSON.stringify(pad)));
   assert.equal(state.clock,rink.clock);assert.deepEqual(state.score,rink.score);assert.deepEqual(state.events,JSON.parse(JSON.stringify(events)));
   pads.push(pad);if(i%120===0)samples.push({step:pads.length-1,expected:state});
   if(rink.goalsFor.length===2&&secondAt<0)secondAt=i;
   if(secondAt>=0&&(i===secondAt||i===secondAt+240)){
    const stable=session.snapshot(),window=JSON.parse(session.liveGoalCount());assert.deepEqual(window,{count:2,omitted:0});
    pads.push({liveGoalCount:true});samples.push({step:pads.length-1,expected:window});
    const list=rinkList(rink);assert.deepEqual(JSON.parse(session.liveGoalList()),list);
    pads.push({liveGoalList:true});samples.push({step:pads.length-1,expected:list});
    const goals=[];
    for(let n=0;n<2;n++){
     const expected=directLiveGoal(rink,1,n),actual=JSON.parse(session.liveGoalReplay(n));
     assert.deepEqual(actual,expected,'same-period history differs from original');assert(actual.goal.available);goals.push(actual.goal);
     pads.push({liveGoalReplay:n});samples.push({step:pads.length-1,expected});
    }
    assert(goals[0].clockRemaining>goals[1].clockRemaining,'same-period goal order or clocks wrong');
    const latest=directLiveGoal(rink,1);assert.deepEqual(JSON.parse(session.lastGoalReplay()),latest);
    pads.push({lastGoalReplay:true});samples.push({step:pads.length-1,expected:latest});
    assert.equal(session.snapshot(),stable,'same-period replay read changed the rink');
    if(i===secondAt){assert(goals[1].shortEnd);earlyDuration=goals[1].clip.duration;}
    else {assert(!goals[1].shortEnd&&goals[1].clip.duration>earlyDuration);}
    checks++;
   }
   if(secondAt>=0&&i===secondAt+240)break;
  }
  assert.equal(checks,2,'same-period goals or expanding clip missing');
  cases.push({mode,request,seed,pads,samples});
  console.log(`Same-period history (${mode}): seed ${seed}, two real goals, early and extended second clip, ${pads.length} actions.`);
 }
 // Full friendly transition prototype compared against the original PlayMatch orchestration.
 let matchSteps=0,matchGoals=0,matchPens=0,matchOT=0,matchSO=0,matchCarry=0,matchShotPoints=0,matchOTGoal=0,otBench=0,otTactics=0,otTimeoutEvents=0,replayFull=0,replayShortEnd=0,replayCarried=0,liveMatchReads=0,historyMulti=0,selectedSides=new Set();
 for(const [side,seed,neutral,opponent] of [[0,200,false,theirs],[1,201,false,theirs],[0,39,true,theirs],[1,39,true,mine],[0,30,true,theirs],[0,30,true,mine],[0,1,true,theirs]]) {
  const request={mine,theirs:opponent,side,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true};
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,opponent,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const sim=new GameSim({id:h.team.id,lineup:h.lineup,name:h.team.name},{id:a.team.id,lineup:a.lineup,name:a.team.name},players,false,null);sim.userSide=side;
  const session=ctx.HockeyInteractiveShootout.createMatch(rosterText,JSON.stringify(request),seed),pads=[],samples=[];
  let carry, timeouts=[true,true], block=0, kind, rink, phase='playing';
  const recorded=[];
  function start() {
   kind=sim.status==='so'?'so':sim.status==='ot'?'ot3':'reg';
   const options={home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,periodMinutes:request.periodMinutes,penaltyClock:request.penaltyClock,autoSwitch:request.autoSwitch,difficulty:request.difficulty,seed:(seed+block++)>>>0,goalies:[sim.goalies[0]??h.lineup.starterG,sim.goalies[1]??a.lineup.starterG],score:[...sim.score],timeouts};
   if(kind==='so'){matchSO++;rink=new PlayRink({...options,kind,period:sim.period+1,so:{order:sim.soOrders()},timeouts:[false,false]});}
   else {if(kind==='ot3')matchOT++;sim.beginPlayed(kind);const start=sim.sec;const box=carry?.map(team=>team.map(([id,end,coin])=>coin?[id,end-start,true]:[id,end-start]));rink=new PlayRink({...options,kind,period:sim.period,flip:sim.period%2===0,box});}
   phase='playing';
  }
  function get(events=[]) {return JSON.parse(JSON.stringify({phase,kind,period:kind==='so'&&phase!=='done'?sim.period+1:sim.period,flip:kind!=='so'&&sim.period%2===0,tau:rink.tau,clock:rink.clock,length:rink.len,ended:phase==='done',score:phase==='done'?sim.score:rink.score,shots:sim.shots,hits:[sim.stats[0].hits,sim.stats[1].hits],periodScores:sim.periodScores,men:rink.men(),boxed:rink.boxed(),frame:rink.frameAt(rink.tau),hud:rink.hud(),aim:rink.aimMarker(),bench:kind==='so'?null:{line:rink.lineOn(side),energy:rink.shiftEnergy(side),pulled:rink.pulled[side],forecheck:rink.forecheck[side],breakout:rink.breakout[side],timeout:rink.timeoutNow(),timeouts:rink.timeoutLeft},shootout:rink.shootout,attempts:rink.soAttempts,plays:playsOf(rink),events}));}
  assert.deepEqual(JSON.parse(session.metadata()),JSON.parse(JSON.stringify({home:h.team,away:a.team,players,userSide:side,kits:[resolveUniform(h.team,0),resolveUniform(a.team,1)]})));
  start();assert.deepEqual(JSON.parse(session.snapshot()),get());assert.deepEqual(JSON.parse(session.lastGoalReplay()),{goal:null});assert.deepEqual(JSON.parse(session.liveGoalCount()),{count:0,omitted:0});assert.deepEqual(JSON.parse(session.liveGoalList()),{omitted:0,goals:[]});assert.throws(()=>session.liveGoalReplay(0));assert.throws(()=>session.next());assert.throws(()=>session.report());assert.throws(()=>session.goalReplays());assert.throws(()=>session.goalReplay(0));
  assert.deepEqual(JSON.parse(session.shooters()),{available:false});assert.throws(()=>session.setShooters('[]'));
  function getReport(){return JSON.parse(JSON.stringify({phase,period:sim.period,score:sim.score,periodScores:sim.periodScores,stats:sim.stats,shotMap:sim.shotMap,
   events:sim.events.filter(e=>e.type==='goal'||e.type==='penalty'),carry:phase==='break'?sim.playedBox().map(team=>team.map(([id,end,coin])=>({id,left:Math.max(0,end-sim.sec),fullStrength:!!coin,ejected:end>1000000}))):[[],[]],
   attempts:kind==='so'?rink.soAttempts:[],shootout:kind==='so'?rink.shootout?.so??null:null}));}
  function checkLiveReport(){
   const before=session.snapshot(),shootout=kind==='so',period=shootout?sim.period+1:sim.period,attempts=shootout?rink.soAttempts:[],tally=shootout?tallyOf(attempts):null;
   const totals=sim.periodScores.reduce((s,p)=>[s[0]+p[0],s[1]+p[1]],[0,0]);
   const expected=JSON.parse(JSON.stringify({phase:'playing',period,score:sim.score,
    periodScores:shootout?[...sim.periodScores,tally]:[...sim.periodScores,[sim.score[0]-totals[0],sim.score[1]-totals[1]]],stats:sim.stats,shotMap:sim.shotMap,
    events:sim.events.filter(e=>e.type==='goal'||e.type==='penalty'),...(shootout?{attempts,shootout:tally}:{})}));
   assert.deepEqual(JSON.parse(session.liveReport()),expected,'live report differs from played books');
   assert.equal(session.liveReport(),JSON.stringify(expected));assert.equal(session.snapshot(),before,'live report changed match');
   pads.push({liveReport:true});samples.push({step:pads.length-1,expected});
  }
  checkLiveReport();
  function checkReport(){const before=session.snapshot(),expected=getReport(),got=JSON.parse(session.report());assert.deepEqual(got,expected,'report differs from played books');
   assert.equal(session.snapshot(),before,'report changed match');assert.deepEqual(JSON.parse(session.report()),expected,'report not stable');
   pads.push({report:true});samples.push({step:pads.length-1,expected});
   const replayInfo={goals:recorded.map(({clip,shortStart,shortEnd,reason})=>({available:!!clip,shortStart,shortEnd,reason}))};
   assert.deepEqual(JSON.parse(session.goalReplays()),replayInfo,'replay availability mismatch');
   pads.push({goalReplays:true});samples.push({step:pads.length-1,expected:replayInfo});
   for(let j=0;j<recorded.length;j++){
    const clip={clip:recorded[j].clip};assert.deepEqual(JSON.parse(session.goalReplay(j)),clip,'original goal clip mismatch');
    pads.push({goalReplay:j});samples.push({step:pads.length-1,expected:clip});
   }
   for(const bad of [-1,recorded.length,.5,NaN,'0'])assert.throws(()=>session.goalReplay(bad));
   assert.equal(session.snapshot(),before,'replay reads changed match');}
  function checkLiveHistory(){
   const before=session.snapshot(),window=goalReplayWindow(recorded.length);assert.deepEqual(JSON.parse(session.liveGoalCount()),window);
   if(window.count>1)historyMulti++;
   pads.push({liveGoalCount:true});samples.push({step:pads.length-1,expected:window});
   const list=expectedList(recorded);assert.deepEqual(JSON.parse(session.liveGoalList()),list);assert.equal(session.snapshot(),before);
   pads.push({liveGoalList:true});samples.push({step:pads.length-1,expected:list});
   for(let n=0;n<window.count;n++){
    const entry=recorded[window.omitted+n];let expected;
    if(entry.period===sim.period){const i=rink.goalsFor.findIndex(g=>Math.abs(g.tau-entry.tau)<1e-6);assert(i>=0);expected=directLiveGoal(rink,entry.period,i);}
    else {const clip=entry.clip;expected={goal:{available:!!clip,period:entry.period,scorer:entry.scorer,side:entry.side,clockRemaining:entry.clockRemaining,clip,shortStart:entry.shortStart,shortEnd:entry.shortEnd}};}
    assert.deepEqual(JSON.parse(session.liveGoalReplay(n)),expected,'live history differs from original or archived clip');
    pads.push({liveGoalReplay:n});samples.push({step:pads.length-1,expected});
   }
   for(const bad of [-1,window.count,.5,NaN,'0'])assert.throws(()=>session.liveGoalReplay(bad));
   assert.equal(session.snapshot(),before,'history reads changed live match');
  }
  let currentPeriod=1,carryAge=0,otGoalieStage=0,liveGoalStep=-1;
  for(let i=0;i<100000&&phase!=='done';i++) {
   if(phase==='break') {
    checkReport();assert.throws(()=>session.liveReport());const previous=get();const before=session.snapshot();assert.deepEqual(JSON.parse(before),previous);
    assert.throws(()=>session.liveGoalCount());assert.throws(()=>session.liveGoalList());assert.throws(()=>session.liveGoalReplay(0));
    const neutral={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
    assert.equal(session.tick(JSON.stringify(neutral)),before,'break advanced');for(const command of ['pull','forecheck','breakout'])assert.throws(()=>session.command(command));assert.equal(session.snapshot(),before);
    if(sim.status==='so'){
     const candidates=sim.shootoutCandidates(side),initial={available:true,candidates,selected:sim.soOrders()[side].slice(0,3)};
     assert(candidates.length>=4);assert.deepEqual(JSON.parse(session.shooters()),initial);assert.equal(session.snapshot(),before,'reading selection advanced match');
     pads.push({shooters:true});samples.push({step:pads.length-1,expected:initial});
     for(const invalid of ['null','{}','[1]',JSON.stringify([candidates[0],candidates[0]]),JSON.stringify(candidates.slice(0,4)),JSON.stringify([`${1-side}~${candidates[0].slice(2)}`]),'{'])assert.throws(()=>session.setShooters(invalid));
     assert.deepEqual(JSON.parse(session.shooters()),initial,'invalid selection changed order');assert.equal(session.snapshot(),before);
     // Partial picks are filled by the original ranking; an empty list restores it.
     sim.soOrder[side]=[candidates[3]];let expectedPick={available:true,candidates,selected:sim.soOrders()[side].slice(0,3)};
     assert.deepEqual(JSON.parse(session.setShooters(JSON.stringify([candidates[3]]))),expectedPick);
     pads.push({setShooters:[candidates[3]]});samples.push({step:pads.length-1,expected:expectedPick});
     sim.soOrder[side]=null;assert.deepEqual(JSON.parse(session.setShooters('[]')),initial);
     pads.push({setShooters:[]});samples.push({step:pads.length-1,expected:initial});
     const picked=[candidates[3],candidates[1],candidates[0]];
     sim.soOrder[side]=picked;expectedPick={available:true,candidates,selected:sim.soOrders()[side].slice(0,3)};
     assert.deepEqual(JSON.parse(session.setShooters(JSON.stringify(picked))),expectedPick);assert.equal(session.snapshot(),before,'selection changed rink');
     pads.push({setShooters:picked});samples.push({step:pads.length-1,expected:expectedPick});selectedSides.add(side);
    }else {assert.deepEqual(JSON.parse(session.shooters()),{available:false});assert.throws(()=>session.setShooters('[]'));}
    start();const got=JSON.parse(session.next()),expected=get();assert.deepEqual(got,expected,'transition mismatch');
    pads.push({next:true});samples.push({step:pads.length-1,expected});
    if(kind==='so'){const beforeSo=session.snapshot();checkLiveReport();assert.throws(()=>session.command('timeout'));assert.throws(()=>session.command('change'));assert.throws(()=>session.lastGoalReplay());assert.throws(()=>session.liveGoalCount());assert.throws(()=>session.liveGoalList());assert.throws(()=>session.liveGoalReplay(0));for(const command of ['pull','forecheck','breakout'])assert.throws(()=>session.command(command));assert.equal(session.snapshot(),beforeSo);}
    else {
     checkLiveReport();checkLiveHistory();
     const last=recorded.at(-1), clip=last?.clip??null;
     const replay={goal:last?{available:!!clip,period:last.period,scorer:last.scorer,side:last.side,clockRemaining:last.clockRemaining,clip,shortStart:last.shortStart,shortEnd:last.shortEnd}:null};
     const stable=session.snapshot();assert.deepEqual(JSON.parse(session.lastGoalReplay()),replay,'previous period replay lost');assert.equal(session.snapshot(),stable);
     pads.push({lastGoalReplay:true});samples.push({step:pads.length-1,expected:replay});
    }
    assert.throws(()=>session.report(),'report exposed during play');assert.deepEqual(rink.score,sim.score,'score lost on transition');
    assert.equal(sim.period,kind==='so'?currentPeriod:currentPeriod+1,'period sequence');if(kind!=='so')currentPeriod++;
   }
   if(kind==='ot3'&&seed!==39&&otBench===0&&rink.mode==='faceoff'){
    // Toggle the goalie request in 3-on-3 without advancing, then request a
    // change and an immediate timeout; skipping must preserve its event.
    for(const on of [true,false]){rink.setPulled(side,on);const result={result:on?'pull':'return'};assert.deepEqual(JSON.parse(session.command('pull')),result);pads.push({command:'pull'});samples.push({step:pads.length-1,expected:result});}
    rink.requestChange(side,'F');assert.deepEqual(JSON.parse(session.command('changeF')),{result:'queued'});pads.push({command:'changeF'});samples.push({step:pads.length-1,expected:{result:'queued'}});
    assert.equal(rink.callTimeout(side),'now');assert.deepEqual(JSON.parse(session.command('timeout')),{result:'now'});pads.push({command:'timeout'});samples.push({step:pads.length-1,expected:{result:'now'}});
    rink.endTimeout();assert.deepEqual(JSON.parse(session.command('timeout')),{result:'skip'});pads.push({command:'timeout'});samples.push({step:pads.length-1,expected:{result:'skip'}});otBench++;
   }
   if(kind==='ot3'&&side===0&&seed===30&&opponent===mine&&rink.mode==='play'&&otTactics===0){
    const fc=rink.cycleForecheck(side);sim.setForecheck(side,'aggressive');assert.deepEqual(JSON.parse(session.command('forecheck')),{result:fc});pads.push({command:'forecheck'});samples.push({step:pads.length-1,expected:{result:fc}});
    const bo=rink.cycleBreakout(side);assert.deepEqual(JSON.parse(session.command('breakout')),{result:bo});pads.push({command:'breakout'});samples.push({step:pads.length-1,expected:{result:bo}});otTactics++;
   }
   if(kind==='ot3'&&side===0&&seed===30&&opponent===mine){
    const onIce=rink.frameAt(rink.tau).skaters.some(s=>s.side===side&&s.goalie&&!s.box);
    if(otGoalieStage===0&&onIce){rink.setPulled(side,true);assert.deepEqual(JSON.parse(session.command('pull')),{result:'pull'});pads.push({command:'pull'});samples.push({step:pads.length-1,expected:{result:'pull'}});otGoalieStage=1;}
    else if(otGoalieStage===1&&!onIce){rink.setPulled(side,false);assert.deepEqual(JSON.parse(session.command('pull')),{result:'return'});pads.push({command:'pull'});samples.push({step:pads.length-1,expected:{result:'return'}});otGoalieStage=2;}
    else if(otGoalieStage===2&&onIce)otGoalieStage=3;
   }
   const hud=rink.hud();carryAge=hud.context==='carry'?carryAge+1:0;
   const pad=neutral?{mx:0,my:0,sx:0,sy:0,sprint:false,shoot:false,pass:false,swap:false,faceoff:false,deke:false}:{mx:((side===0)!==(sim.period%2===0))?1:-1,my:Math.sin(i/160)*.6,sx:0,sy:0,sprint:i%200<75,shoot:carryAge>=12&&carryAge<28,pass:carryAge>=60&&carryAge<75,swap:i%310===0,faceoff:hud.foCue==='now',deke:i%260===0};
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain();
   if(kind!=='so') {
    for(const o of events) {
     if(o.type==='shot'||o.type==='penalty'||o.type==='hit'||o.type==='penaltyShot')sim.recordPlayed(rink.clock,o);
     else if(o.type==='waived')sim.recordPlayed(rink.clock,{type:'info',side:o.side,text:o.text});
     else if(o.type==='timeout')sim.recordPlayed(rink.clock,{type:'info',side:o.side,text:`Тайм-аут: ${(o.side?a:h).team.name}`});
     if(o.type==='shot'&&o.outcome==='goal'){matchGoals++;const g=rink.goalsFor.at(-1);recorded.push({period:sim.period,tau:g.tau,scorer:g.id,side:g.side,clockRemaining:Math.max(0,rink.len-g.clock),clip:null,shortStart:false,shortEnd:false,reason:'unavailable'});}if(o.type==='penalty')matchPens++;
     if(kind==='ot3'&&o.type==='timeout'&&o.side===side)otTimeoutEvents++;
    }
    assert.deepEqual(rink.score,sim.score,'books diverged');
   }
   if(rink.ended){
    if(kind==='so'){assert.equal(soNext(rink.soAttempts),null);sim.applyShootout(rink.soAttempts);phase='done';}
    else {if(kind==='ot3'&&rink.clock<rink.len)matchOTGoal++;
     for(let j=0;j<recorded.length;j++){
      const r=recorded[j];if(j<recorded.length-20){r.clip=null;r.reason='limit';continue;}
      if(r.period===sim.period){r.clip=JSON.parse(JSON.stringify(rink.goalClip(r.tau)));r.reason=r.clip?null:'unavailable';
       r.shortStart=!!r.clip&&r.clip.duration*r.clip.goal<7-1e-6;r.shortEnd=!!r.clip&&r.clip.duration*(1-r.clip.goal)<3.4-1e-6;}
     }
     sim.endPlayed(rink.clock);carry=sim.playedBox();matchCarry+=carry[0].length+carry[1].length;timeouts=[...rink.timeoutLeft];phase=sim.status==='done'?'done':'break';}
   }
   const expected=get(events),got=JSON.parse(session.tick(JSON.stringify(pad)));
   assert.deepEqual(got,expected,`match mismatch side ${side} step ${i}`);
   pads.push(pad);matchSteps++;if(i%120===0||phase!=='playing')samples.push({step:pads.length-1,expected});
   if(kind==='so'&&phase==='playing'&&(i%1200===0||events.some(e=>e.type==='soAttempt')))checkLiveReport();
   if(kind!=='so'&&phase==='playing'){
    if(i%1200===0||events.some(e=>(e.type==='shot'&&e.outcome==='goal')||e.type==='penalty'))checkLiveReport();
    if(events.some(e=>e.type==='shot'&&e.outcome==='goal'))liveGoalStep=i;
    if(liveGoalStep>=0&&(i===liveGoalStep||i===liveGoalStep+240)){
     const before=session.snapshot(),replay=directLiveGoal(rink,sim.period);
     assert.deepEqual(JSON.parse(session.lastGoalReplay()),replay,'live match clip differs from original');assert.equal(session.snapshot(),before,'live match replay changed state');
     pads.push({lastGoalReplay:true});samples.push({step:pads.length-1,expected:replay});liveMatchReads++;checkLiveHistory();
    }
   }
  }
  assert.equal(phase,'done','match did not finish');assert.throws(()=>session.liveReport());assert.notEqual(sim.score[0],sim.score[1]);assert(sim.period>=3);assert.equal(JSON.parse(session.snapshot()).period,sim.period,'final period incorrect');checkReport();
  for(const r of recorded)if(r.clip){if(r.shortEnd)replayShortEnd++;else replayFull++;if(r.period<sim.period)replayCarried++;}
  if(side===0&&seed===30&&opponent===mine)assert.equal(otGoalieStage,3,'overtime goalie did not actually leave and return');
  assert.throws(()=>session.next());const final=session.snapshot();assert.equal(session.tick(JSON.stringify({mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false})),final);
  const report=JSON.parse(session.report());assert.equal(report.events.filter(e=>e.type==='goal').length,sim.scorers.length,'goals missing from report');
  assert.equal(report.shotMap.filter(x=>x.outcome==='goal').length,sim.scorers.length,'map lost an on-ice goal');matchShotPoints+=report.shotMap.length;
  for(const shot of report.shotMap)assert([0,1].includes(shot.t)&&shot.x>=0&&shot.x<=100&&shot.y>=0&&shot.y<=100&&shot.xg>=0&&shot.xg<=1&&['goal','save','miss'].includes(shot.outcome),'invalid shot map point');
  if(kind==='so'){const tally=[0,0];for(const a of report.attempts){if(a.goal)tally[a.side]++;if(a.side===side&&a.round<=3)assert.equal(a.shooter,sim.soOrder[side][a.round-1],'selected shooter not used');}assert.deepEqual(report.shootout,tally);assert.deepEqual(report.periodScores.at(-1),tally);assert.equal(report.score[tally[0]>tally[1]?0:1],rink.score[tally[0]>tally[1]?0:1]+1,'shootout winner point missing');}
  assert.deepEqual(JSON.parse(session.shooters()),{available:false});assert.throws(()=>session.setShooters('[]'));
  // The full seed 1 match used to drift between Node and stock Jint (first sampled
  // mismatch at step 14889: platform libm vs V8 fdlibm). With V8Math installed in
  // Jint every match, including seed 1, is compared over all of its steps.
  cases.push({mode:'match',request,seed,pads,samples});
 }
 assert(matchGoals>0&&matchPens>0&&matchOT>0&&matchOTGoal>0&&matchSO>0&&matchShotPoints>0&&otBench>0&&otTactics===1&&otTimeoutEvents===1&&selectedSides.size===2,'match fixtures missed goals, penalties, shot map, overtime, bench tactics or shootout selections for both sides');
 assert(replayFull>0&&replayShortEnd>0&&replayCarried>0&&liveMatchReads>0&&historyMulti>0,'recordings missed full, shortened overtime, live, carried or multiple goal clips');
 console.log(`Goal recordings: ${replayFull} full tails, ${replayShortEnd} shortened tails, ${replayCarried} retained through later periods, ${liveMatchReads} live match reads, ${historyMulti} multi-goal history checks.`);
 console.log(`Match transition parity: ${matchSteps} steps, ${matchGoals} goals, ${matchPens} penalties, ${matchShotPoints} shot points, ${matchCarry} carryovers, ${matchOT} overtimes, ${matchOTGoal} sudden-death goals, ${matchSO} shootouts; shooter choices for sides ${[...selectedSides]}; tactical and goalie pull/return in 3-on-3.`);
 // A real late penalty from PlayRink, carried from period one to period two.
 {
  const request={mine,theirs,side:0,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true},seed=37;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,theirs,null),h=matchTeam(m,0),a=matchTeam(t,1),players={...h.players,...a.players};
  const sim=new GameSim({id:h.team.id,lineup:h.lineup},{id:a.team.id,lineup:a.lineup},players);sim.beginPlayed('reg');
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:0,kind:'reg',period:1,periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed});
  const session=ctx.HockeyInteractiveShootout.createMatch(rosterText,JSON.stringify(request),seed),pads=[],samples=[];let visiblePenaltyClock=false;
  const pad={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
  for(let i=0;i<25000&&!rink.ended;i++){
   rink.advance(1/60,NO_PAD);for(const o of rink.drain())if(['shot','penalty','hit','penaltyShot'].includes(o.type))sim.recordPlayed(rink.clock,o);
   const got=JSON.parse(session.tick(JSON.stringify(pad)));if((got.boxed[0].length||got.boxed[1].length)&&!got.frame.caption&&!got.hud.move)visiblePenaltyClock=true;
   pads.push(pad);if(i%120===0||rink.ended)samples.push({step:i,expected:got});
  }
  assert(rink.ended);assert(visiblePenaltyClock,'fixture did not expose a live penalty clock');sim.endPlayed(rink.clock);const carry=sim.playedBox(),remaining=carry[1][0];
  assert(remaining&&remaining[1]>sim.sec,'fixture did not yield a late penalty');
  const before=session.snapshot(),report=JSON.parse(session.report());assert.equal(session.snapshot(),before);
  assert.equal(report.carry[1][0].id,remaining[0]);assert(Math.abs(report.carry[1][0].left-(remaining[1]-sim.sec))<1e-6);
  assert.equal(report.carry[1][0].fullStrength,false);assert.equal(report.carry[1][0].ejected,false);
  pads.push({report:true});samples.push({step:pads.length-1,expected:report});
  const next=JSON.parse(session.next());pads.push({next:true});samples.push({step:pads.length-1,expected:next});
  assert.equal(next.period,2);assert.equal(next.flip,true);assert.equal(next.boxed[1][0].id,remaining[0]);
  assert(Math.abs(next.boxed[1][0].left-(remaining[1]-sim.sec))<1e-6,'wrong penalty time carried');
  assert.deepEqual(next.score,sim.score);assert.equal(next.men[1],4,'penalised side did not start short');
  // A forward change while on a power play uses the original special-team unit rotation.
  const start=sim.sec;sim.beginPlayed('reg');const box=carry.map(team=>team.map(([id,end,coin])=>coin?[id,end-start,true]:[id,end-start]));
  const rink2=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:0,kind:'reg',period:2,flip:true,periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed:seed+1,score:[...sim.score],timeouts:[...rink.timeoutLeft],goalies:[sim.goalies[0]??h.lineup.starterG,sim.goalies[1]??a.lineup.starterG],box});
  assert.deepEqual(next.men,rink2.men());const unit=rink2.ppIdx[0];rink2.requestChange(0,'F');assert.deepEqual(JSON.parse(session.command('changeF')),{result:'queued'});
  pads.push({command:'changeF'});samples.push({step:pads.length-1,expected:{result:'queued'}});
  for(let i=0;i<1000&&rink2.mode!=='faceoff';i++){
   rink2.advance(1/60,NO_PAD);const events=rink2.drain(),got=JSON.parse(session.tick(JSON.stringify(pad)));
   assert.deepEqual(got.events,JSON.parse(JSON.stringify(events)));assert.deepEqual(got.men,rink2.men());assert.equal(got.bench.line,rink2.lineOn(0));assert.equal(got.bench.energy,rink2.shiftEnergy(0));
   pads.push(pad);if(i%30===0||rink2.mode==='faceoff')samples.push({step:pads.length-1,expected:got});
  }
  assert.equal(rink2.mode,'faceoff');assert.notEqual(rink2.ppIdx[0],unit,'special-team unit did not rotate');assert.equal(rink2.men()[1],4);
  cases.push({mode:'match',request,seed,pads,samples});
  console.log(`Penalty carryover: ${remaining[0]}, ${next.boxed[1][0].left.toFixed(2)} game seconds remain.`);
 }
 // Identical clubs still have distinct home/away identities in reports and shot maps.
 for(const side of [0,1]) {
  const request={mine,theirs:mine,side,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true},seed=330+side;
  const p=await packTeam(roster,mine,null),h=matchTeam(p,0),a=matchTeam(p,1),players={...h.players,...a.players};
  const sim=new GameSim({id:h.team.id,lineup:h.lineup,name:h.team.name},{id:a.team.id,lineup:a.lineup,name:a.team.name},players);sim.beginPlayed('reg');
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:1,periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed});
  const session=ctx.HockeyInteractiveShootout.createMatch(rosterText,JSON.stringify(request),seed),meta=JSON.parse(session.metadata()),pads=[],samples=[];
  assert.notEqual(meta.home.id,meta.away.id);assert.equal(meta.home.short,meta.away.short);assert.equal(meta.userSide,side);
  const pad={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
  for(let i=0;i<25000&&!rink.ended;i++){
   rink.advance(1/60,NO_PAD);for(const o of rink.drain())if(['shot','penalty','hit','penaltyShot'].includes(o.type))sim.recordPlayed(rink.clock,o);
   const got=JSON.parse(session.tick(JSON.stringify(pad)));pads.push(pad);if(i%120===0||rink.ended)samples.push({step:i,expected:got});
  }
  assert(rink.ended);sim.endPlayed(rink.clock);const report=JSON.parse(session.report());
  assert.deepEqual(report.score,sim.score);assert.deepEqual(report.stats,sim.stats);assert.deepEqual(report.shotMap,sim.shotMap);
  assert(report.events.every(e=>e.team===h.team.id||e.team===a.team.id));
  assert.deepEqual(report.events,JSON.parse(JSON.stringify(sim.events.filter(e=>e.type==='goal'||e.type==='penalty'))));
  pads.push({report:true});samples.push({step:pads.length-1,expected:report});cases.push({mode:'match',request,seed,pads,samples});
 }
 // Independently verify what each change request actually rotates at the first faceoff.
 for(const side of [0,1])for(const same of [false,true])for(const [command,who] of [['changeF','F'],['changeD','D'],['change','all']]){
  const opponent=same?mine:theirs,request={mine,theirs:opponent,side,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:!same},seed=700+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,opponent,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:1,periodMinutes:1,penaltyClock:'period',autoSwitch:request.autoSwitch,difficulty:'pro',seed});
  const session=ctx.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify(request),seed),pads=[],samples=[];
  const initialLine=rink.lineIdx[side],initialPair=rink.pairIdx[side];rink.requestChange(side,who);
  assert.deepEqual(JSON.parse(session.command(command)),{result:'queued'});pads.push({command});samples.push({step:0,expected:{result:'queued'}});
  const pad={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
  for(let i=0;i<1000&&rink.mode!=='faceoff';i++){
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain();const state=JSON.parse(session.tick(JSON.stringify(pad)));
   assert.deepEqual(state.events,JSON.parse(JSON.stringify(events)));assert.equal(state.bench.line,rink.lineOn(side));
   pads.push(pad);if(i%30===0||rink.mode==='faceoff')samples.push({step:pads.length-1,expected:state});
  }
  assert.equal(rink.mode,'faceoff');assert.equal(rink.lineIdx[side]!==initialLine,who!=='D',`forward rotation: ${side}/${who}`);
  assert.equal(rink.pairIdx[side]!==initialPair,who!=='F',`defence rotation: ${side}/${who}`);
  cases.push({mode:'period',request,seed,pads,samples});
 }
 // Pull and return the goalie through the real rink, comparing every step.
 // A command changes the intention immediately; departure and return take time.
 let goalieSteps=0;
 for(const side of [0,1])for(const same of [false,true]){
  const opponent=same?mine:theirs,request={mine,theirs:opponent,side,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true},seed=920+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,opponent,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:1,periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed});
  const session=ctx.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify(request),seed),pads=[],samples=[];
  const pad={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
  const get=(events=[])=>JSON.parse(JSON.stringify({tau:rink.tau,clock:rink.clock,length:rink.len,ended:rink.ended,score:rink.score,shots:rink.shots,hits:rink.hits,faceoffWins:rink.faceoffWins,men:rink.men(),boxed:rink.boxed(),frame:rink.frameAt(rink.tau),hud:rink.hud(),aim:rink.aimMarker(),bench:{line:rink.lineOn(side),energy:rink.shiftEnergy(side),pulled:rink.pulled[side],forecheck:rink.forecheck[side],breakout:rink.breakout[side],timeout:rink.timeoutNow(),timeouts:rink.timeoutLeft},plays:playsOf(rink),events}));
  let stage=0,offIce=0,returnOnIce=0,extra=0;
  for(let i=0;i<16000&&!rink.ended&&stage!==3;i++){
   const onIce=rink.frameAt(rink.tau).skaters.some(s=>s.side===side&&s.goalie&&!s.box);
   if(stage===0&&rink.mode==='play'&&onIce){
    const before=rink.tau;rink.setPulled(side,true);assert.deepEqual(JSON.parse(session.command('pull')),{result:'pull'});assert.equal(JSON.parse(session.snapshot()).tau,before);
    pads.push({command:'pull'});samples.push({step:pads.length-1,expected:{result:'pull'}});stage=1;
   }else if(stage===1&&!onIce){
    offIce++;extra=rink.men()[side];rink.setPulled(side,false);assert.deepEqual(JSON.parse(session.command('pull')),{result:'return'});
    pads.push({command:'pull'});samples.push({step:pads.length-1,expected:{result:'return'}});stage=2;
   }else if(stage===2&&onIce){returnOnIce++;stage=3;break;}
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain(),expected=get(events);
   assert.deepEqual(JSON.parse(session.tick(JSON.stringify(pad))),expected,`goalie pull parity ${side}/${same}/${i}`);
   pads.push(pad);if(i%30===0)samples.push({step:pads.length-1,expected});goalieSteps++;
  }
  assert.equal(stage,3,`goalie did not leave and return ${side}/${same}`);assert(offIce&&returnOnIce&&extra>=4,'goalie fixture missed actual change');
  cases.push({mode:'period',request,seed,pads,samples});
 }
 console.log(`Goalie pull/return parity: ${goalieSteps} steps, actual departures and returns for both sides and identical clubs.`);
 // Single-period adapter uses the same bench contract, including terminal guards.
 for(const side of [0,1]) {
  const request={mine,theirs,side,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true},seed=520+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,theirs,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:1,periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed});
  const session=ctx.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify(request),seed),pads=[],samples=[];
  for(const [name,who] of [['change','all'],['changeF','F'],['changeD','D']]){
   rink.requestChange(side,who);const expected={result:'queued'};assert.deepEqual(JSON.parse(session.command(name)),expected);
   pads.push({command:name});samples.push({step:pads.length-1,expected});
  }
  const r=rink.callTimeout(side),expected={result:r};assert.deepEqual(JSON.parse(session.command('timeout')),expected);
  pads.push({command:'timeout'});samples.push({step:pads.length-1,expected});
  const pad={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
  for(let i=0;i<800;i++){
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain();
   const state=JSON.parse(JSON.stringify({tau:rink.tau,clock:rink.clock,length:rink.len,ended:rink.ended,score:rink.score,shots:rink.shots,hits:rink.hits,faceoffWins:rink.faceoffWins,men:rink.men(),boxed:rink.boxed(),frame:rink.frameAt(rink.tau),hud:rink.hud(),aim:rink.aimMarker(),bench:{line:rink.lineOn(side),energy:rink.shiftEnergy(side),pulled:rink.pulled[side],forecheck:rink.forecheck[side],breakout:rink.breakout[side],timeout:rink.timeoutNow(),timeouts:rink.timeoutLeft},plays:playsOf(rink),events}));
   assert.deepEqual(JSON.parse(session.tick(JSON.stringify(pad))),state);pads.push(pad);if(i%60===0)samples.push({step:pads.length-1,expected:state});
  }
  cases.push({mode:'period',request,seed,pads,samples});
 }
 // Repeated bench commands mixed with live play, penalties and timeouts remain deterministic.
 let mixedSteps=0,mixedCommands=0,minEnergy=1,maxEnergy=0;
 for(const side of [0,1])for(const same of [false,true]) {
  const opponent=same?mine:theirs,request={mine,theirs:opponent,side,difficulty:'pro',periodMinutes:1,penaltyClock:same?'real':'period',autoSwitch:!same},seed=760+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,opponent,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:1,periodMinutes:1,penaltyClock:request.penaltyClock,autoSwitch:request.autoSwitch,difficulty:'pro',seed});
  const session=ctx.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify(request),seed),pads=[],samples=[];
  const get=(events=[])=>JSON.parse(JSON.stringify({tau:rink.tau,clock:rink.clock,length:rink.len,ended:rink.ended,score:rink.score,shots:rink.shots,hits:rink.hits,faceoffWins:rink.faceoffWins,men:rink.men(),boxed:rink.boxed(),frame:rink.frameAt(rink.tau),hud:rink.hud(),aim:rink.aimMarker(),bench:{line:rink.lineOn(side),energy:rink.shiftEnergy(side),pulled:rink.pulled[side],forecheck:rink.forecheck[side],breakout:rink.breakout[side],timeout:rink.timeoutNow(),timeouts:rink.timeoutLeft},plays:playsOf(rink),events}));
  let age=0;
  for(let i=0;i<30000&&!rink.ended;i++) {
   if(i%300===80){
    const command=['changeF','changeD','change'][Math.floor(i/300)%3];rink.requestChange(side,command==='changeF'?'F':command==='changeD'?'D':'all');
    const expected={result:'queued'},before=rink.tau;assert.deepEqual(JSON.parse(session.command(command)),expected);assert.equal(JSON.parse(session.snapshot()).tau,before);
    pads.push({command});samples.push({step:pads.length-1,expected});mixedCommands++;
   }
   if(i%510===160){
    const command=Math.floor(i/510)%2?'breakout':'forecheck',result=command==='forecheck'?rink.cycleForecheck(side):rink.cycleBreakout(side);
    const expected={result},before=rink.tau;assert.deepEqual(JSON.parse(session.command(command)),expected);assert.equal(JSON.parse(session.snapshot()).tau,before);
    pads.push({command});samples.push({step:pads.length-1,expected});mixedCommands++;
   }
   if(i%450===200){
    let result;if(rink.timeoutNow()){rink.endTimeout();result='skip';}else result=rink.callTimeout(side);
    const expected={result};assert.deepEqual(JSON.parse(session.command('timeout')),expected);pads.push({command:'timeout'});samples.push({step:pads.length-1,expected});mixedCommands++;
   }
   const hud=rink.hud();age=hud.context==='carry'?age+1:0;
   const pad={mx:side===0?1:-1,my:Math.sin(i/160)*.5,sprint:i%200<75,shoot:age>=12&&age<28,pass:age>=60&&age<75,swap:i%310===0,faceoff:hud.foCue==='now',deke:i%260===0};
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain(),expected=get(events);
   assert.deepEqual(JSON.parse(session.tick(JSON.stringify(pad))),expected,`mixed bench parity ${side}/${same}/${i}`);
   assert(expected.bench.energy>=0&&expected.bench.energy<=1,'invalid on-ice energy');minEnergy=Math.min(minEnergy,expected.bench.energy);maxEnergy=Math.max(maxEnergy,expected.bench.energy);
   pads.push(pad);if(i%120===0||rink.ended)samples.push({step:pads.length-1,expected});mixedSteps++;
  }
  assert(rink.ended,'mixed bench fixture did not finish');const final=session.snapshot();assert.throws(()=>session.command('change'));assert.equal(session.snapshot(),final);
  cases.push({mode:'period',request,seed,pads,samples});
 }
 assert(mixedCommands>40&&minEnergy<.99&&maxEnergy>.99,'fixtures missed commands or changing energy');
 console.log(`Mixed bench parity: ${mixedSteps} ticks, ${mixedCommands} commands, on-ice energy ${(100*minEnergy).toFixed(1)}–${(100*maxEnergy).toFixed(1)}%, identical clubs and both auto-switch settings.`);
 // The original bench methods are invoked without advancing or dropping the timeout event.
 let benchSteps=0,benchTimeouts=0;
 for(const side of [0,1]) {
  const request={mine,theirs,side,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true},seed=410+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,theirs,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  let rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:1,periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed});
  const sim=new GameSim({id:h.team.id,lineup:h.lineup,name:h.team.name},{id:a.team.id,lineup:a.lineup,name:a.team.name},players);sim.beginPlayed('reg');
  const session=ctx.HockeyInteractiveShootout.createMatch(rosterText,JSON.stringify(request),seed),pads=[],samples=[];
  const pad={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
  function act(name, expected) {
   const time=rink.tau,got=JSON.parse(session.command(name));assert.deepEqual(got,{result:expected});assert.equal(rink.tau,time);assert.equal(JSON.parse(session.snapshot()).tau,time);
   const bench=JSON.parse(session.snapshot()).bench;assert.deepEqual(bench,JSON.parse(JSON.stringify({line:rink.lineOn(side),energy:rink.shiftEnergy(side),pulled:rink.pulled[side],forecheck:rink.forecheck[side],breakout:rink.breakout[side],timeout:rink.timeoutNow(),timeouts:rink.timeoutLeft})));
   pads.push({command:name});samples.push({step:pads.length-1,expected:got});
  }
  function tick() {
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain();
   for(const o of events){if(['shot','penalty','hit','penaltyShot'].includes(o.type))sim.recordPlayed(rink.clock,o);else if(o.type==='timeout'){benchTimeouts++;sim.recordPlayed(rink.clock,{type:'info',side:o.side,text:`Тайм-аут: ${(o.side?a:h).team.name}`});}}
   if(rink.ended)sim.endPlayed(rink.clock);
   const state=JSON.parse(session.tick(JSON.stringify(pad)));assert.deepEqual(state.events,JSON.parse(JSON.stringify(events)));
   assert.deepEqual(state.bench,JSON.parse(JSON.stringify({line:rink.lineOn(side),energy:rink.shiftEnergy(side),pulled:rink.pulled[side],forecheck:rink.forecheck[side],breakout:rink.breakout[side],timeout:rink.timeoutNow(),timeouts:rink.timeoutLeft})));
   assert.deepEqual(state.score,rink.score);pads.push(pad);if(pads.length%120===0||rink.ended)samples.push({step:pads.length-1,expected:state});benchSteps++;
  }
  // Test immediate time-out on faceoff for home and delayed time-out during live play for away.
  for(let i=0;i<3000&&(side===0?rink.mode!=='faceoff':rink.mode!=='play');i++)tick();
  assert.equal(rink.mode,side===0?'faceoff':'play','fixture did not reach the required mode');
  rink.requestChange(side,'F');act('changeF','queued');rink.requestChange(side,'D');act('changeD','queued');rink.requestChange(side);act('change','queued');
  const expected=rink.callTimeout(side);assert.equal(expected,side===0?'now':'next');act('timeout',expected);
  if(side===1){const duplicate=rink.callTimeout(side);assert.equal(duplicate,null);act('timeout',null);}
  for(let i=0;i<12000&&!rink.timeoutNow()&&!rink.ended;i++)tick();assert(rink.timeoutNow(),'time-out never started');
  for(let i=0;i<30;i++)tick();assert(rink.timeoutNow());rink.endTimeout();act('timeout','skip');
  for(let i=0;i<15000&&!rink.ended&&rink.clock<rink.len-2;i++)tick();assert(!rink.ended,'fixture missed the last two seconds');
  for(let i=0;i<2;i++){const value=rink.cycleForecheck(side);sim.setForecheck(side,rink.forecheck[side]===1?'aggressive':rink.forecheck[side]===-1?'trap':'balanced');act('forecheck',value);}
  for(let i=0;i<2;i++){const value=rink.cycleBreakout(side);act('breakout',value);}
  rink.setPulled(side,true);act('pull','pull');
  for(let i=0;i<15000&&!rink.ended;i++)tick();assert(rink.ended,'first period did not end');
  assert.equal(rink.pulled[side],true);assert.equal(rink.timeoutLeft[side],false);const before=session.snapshot();assert.throws(()=>session.command('change'));assert.throws(()=>session.command('timeout'));assert.throws(()=>session.command('pull'));assert.equal(session.snapshot(),before);
  const carry=sim.playedBox(),start=sim.sec;sim.beginPlayed('reg');
  const box=carry.map(team=>team.map(([id,end,coin])=>[id,end-start,coin]));
  rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:2,flip:true,periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed:seed+1,score:[...sim.score],timeouts:[...rink.timeoutLeft],box});
  rink.forecheck[side]=-1;rink.breakout[side]=2;rink.attackStyle[side]=sim.tactics[side].style;
  const next=JSON.parse(session.next());pads.push({next:true});samples.push({step:pads.length-1,expected:next});
  assert.equal(next.bench.pulled,false,'goalie request should reset with the new rink');assert.equal(next.bench.forecheck,-1);assert.equal(next.bench.breakout,2);
  assert.equal(next.bench.timeouts[side],false,'used timeout was restored at intermission');assert.equal(rink.callTimeout(side),null);act('timeout',null);
  for(let i=0;i<900&&!rink.ended;i++)tick();
  const stable=session.snapshot();for(const bad of ['changeX','pullX','',null])assert.throws(()=>session.command(bad));assert.equal(session.snapshot(),stable);
  cases.push({mode:'match',request,seed,pads,samples});
 }
 // A request made on the final horn is refunded rather than leaking into the next period.
 for(const side of [0,1]) {
  const request={mine,theirs,side,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true},seed=630+side;
  const m=await packTeam(roster,mine,null),t=await packTeam(roster,theirs,null),h=matchTeam(side===0?m:t,0),a=matchTeam(side===0?t:m,1),players={...h.players,...a.players};
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:1,periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed});
  const session=ctx.HockeyInteractiveShootout.createMatch(rosterText,JSON.stringify(request),seed),pads=[],samples=[];
  const pad={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};let asked=false,timeouts=0;
  for(let i=0;i<20000&&!rink.ended;i++){
   if(!asked&&rink.clock>=rink.len&&rink.mode==='stop'){
    assert.equal(rink.callTimeout(side),'now');assert.deepEqual(JSON.parse(session.command('timeout')),{result:'now'});
    pads.push({command:'timeout'});samples.push({step:pads.length-1,expected:{result:'now'}});asked=true;
   }
   rink.advance(1/60,{...NO_PAD,...pad});const events=rink.drain();timeouts+=events.filter(e=>e.type==='timeout'&&e.side===side).length;
   const state=JSON.parse(session.tick(JSON.stringify(pad)));assert.deepEqual(state.events,JSON.parse(JSON.stringify(events)));
   assert.deepEqual(state.bench,JSON.parse(JSON.stringify({line:rink.lineOn(side),energy:rink.shiftEnergy(side),pulled:rink.pulled[side],forecheck:rink.forecheck[side],breakout:rink.breakout[side],timeout:rink.timeoutNow(),timeouts:rink.timeoutLeft})));
   pads.push(pad);if(i%120===0||rink.ended)samples.push({step:pads.length-1,expected:state});
  }
  assert(asked&&rink.ended&&rink.timeoutLeft[side]&&timeouts===0,'final-horn request should be refunded');
  const next=JSON.parse(session.next());assert.equal(next.bench.timeouts[side],true);pads.push({next:true});samples.push({step:pads.length-1,expected:next});
  cases.push({mode:'match',request,seed,pads,samples});
 }
 assert.equal(benchTimeouts,2,'timeout event was lost or duplicated');
 console.log(`Bench parity: ${benchSteps} ticks, ${benchTimeouts} timeout events, both sides, all/forward/defence changes and timeout carryover.`);
 // Bad inputs must not move the session; multiple sessions must never share state.
 const request={mine,theirs,side:0,difficulty:'pro'}, x=ctx.HockeyInteractiveShootout.create(rosterText,JSON.stringify(request),12), y=ctx.HockeyInteractiveShootout.create(rosterText,JSON.stringify(request),12), before=x.snapshot();
 for(const pad of [{mx:2,my:0,sprint:false,shoot:false,deke:false},{mx:0,my:0,sprint:false,shoot:1,deke:false},{mx:0,my:0,sx:2,sprint:false,shoot:false,deke:false},{mx:0,my:0,sy:null,sprint:false,shoot:false,deke:false},null])assert.throws(()=>x.tick(JSON.stringify(pad)));
 assert.equal(x.snapshot(),before);x.tick(JSON.stringify({mx:1,my:0,sprint:true,shoot:false,deke:false}));assert.equal(y.snapshot(),before);
 const req={mine,theirs,side:0,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true},period=ctx.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify(req),11),periodBefore=period.snapshot();
 for(const bad of [{...req,periodMinutes:0},{...req,penaltyClock:9},{...req,autoSwitch:null},{...req,side:2}])assert.throws(()=>ctx.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify(bad),11));
 for(const bad of [{mx:0,my:0,sprint:false,shoot:false,deke:false,pass:true,swap:false},{mx:0,my:0,sprint:false,shoot:false,deke:false,pass:2,swap:false,faceoff:false}])assert.throws(()=>period.tick(JSON.stringify(bad)));
 assert.equal(period.snapshot(),periodBefore);
 // Reading line, energy and timeout repeatedly must neither drain events nor change future RNG.
 const peer=ctx.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify(req),11),neutralPad=JSON.stringify({mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false});
 for(let i=0;i<1200;i++){
  if(i===80||i===260){const command=i===80?'changeF':'timeout';assert.equal(period.command(command),peer.command(command));}
  if(i%17===0){const stable=period.snapshot();for(let n=0;n<8;n++)assert.equal(period.snapshot(),stable);}
  assert.equal(period.tick(neutralPad),peer.tick(neutralPad),`bench read changed the rink at ${i}`);
 }
 for(const bad of [{...request,difficulty:'allstar'},{...request,side:2},{...request,shooters:['missing']},{...request,shooters:[shooters[0],shooters[0]]}])assert.throws(()=>ctx.HockeyInteractiveShootout.create(rosterText,JSON.stringify(bad),1));
 assert.equal(JSON.stringify(roster),rosterText);
 // Independent original rink for a same-engine Jint comparison, including its
 // actual goalClip output. No adapter methods or archive code are used here.
 const reference=join(dir,'reference.js');
 await build({stdin:{contents:`import {PlayRink,NO_PAD} from './src/game/playRink';
 export function make(text,seed){
  const {home,away,players,userSide}=JSON.parse(text);
  const rink=new PlayRink({home,away,players,lineups:[home.lineup,away.lineup],userSide,kind:'reg',period:1,flip:false,
   periodMinutes:1,penaltyClock:'period',autoSwitch:true,difficulty:'pro',seed,
   goalies:[home.lineup.starterG,away.lineup.starterG],score:[0,0],timeouts:[true,true]});
  const state=events=>JSON.stringify({frame:rink.frameAt(rink.tau),hud:rink.hud(),score:rink.score,events});
  return {tick:text=>{rink.advance(1/60,{...NO_PAD,...JSON.parse(text)});return state(rink.drain());},
   goals:()=>JSON.stringify({goals:rink.goalsFor}),clip:i=>JSON.stringify({clip:rink.goalClip(rink.goalsFor[i].tau)})};
 }`,resolveDir:resolve('.')},bundle:true,platform:'browser',format:'iife',globalName:'HockeyOriginal',target:'es2020',outfile:reference,logLevel:'silent'});
 // Math vectors for V8Math: real arguments recorded from the rink in Node, plus edges.
 const math=(()=>{
  const names=['sin','cos','acos','exp','log','log2','atan2','pow','hypot'],limit={sin:4000,cos:4000,atan2:4000,hypot:4000};
  const enc=x=>Object.is(x,-0)?'-0':String(x),seen=Object.fromEntries(names.map(f=>[f,new Map()]));
  const rec=vm.createContext({__seen:seen,__limit:limit,__enc:enc});
  vm.runInContext(`for(const f of ${JSON.stringify(names)}){const o=Math[f],m=__seen[f],cap=__limit[f]??1e9;Math[f]=function(...a){const r=o.apply(Math,a);if(m.size<cap){const k=a.map(__enc).join(',');if(!m.has(k))m.set(k,[a.map(__enc),__enc(r)]);}return r;};}`,rec);
  vm.runInContext(readFileSync('godot/assets/runtime/interactive-shootout.js','utf8'),rec);
  const s=rec.HockeyInteractiveShootout.createPeriod(rosterText,JSON.stringify({mine,theirs,side:0,difficulty:'pro',periodMinutes:20,penaltyClock:'period',autoSwitch:true}),1);
  let q=12345;const rnd=()=>((q=(Math.imul(q,1103515245)+12345)>>>0)/4294967296);
  for(let i=0;i<12000;i++)s.tick(JSON.stringify({mx:Math.round(rnd()*2-1),my:Math.round(rnd()*2-1),sprint:rnd()<.3,shoot:rnd()<.02,deke:false,pass:rnd()<.02,swap:false,faceoff:false}));
  const out=Object.fromEntries(names.map(f=>[f,[...seen[f].values()]]));
  const add=(f,...a)=>out[f].push([a.map(enc),enc(Math[f](...a))]);
  const one=[0,-0,NaN,Infinity,-Infinity,1,-1,.5,-.5,1e-9,-1e-9,1e-300,5e-324,-5e-324,Math.PI/4,0.7853981633974484,3*Math.PI/4,Math.PI/2,-Math.PI/2,Math.PI,2*Math.PI,10,-37.5,1e5,-1e5,823549.6,709.78,710,-745.1,-746,0.3,2.5,-20,1+2**-30,1-2**-30,3,0.1,1e308,0.9,-0.7,0.4,1.1,-1.1];
  for(const f of ['sin','cos','acos','exp','log','log2'])for(const x of one)add(f,x);
  const pairs=[[0,0],[-0,0],[0,-0],[-0,-0],[1,0],[-1,0],[0,1],[0,-1],[1,1],[1,-1],[-1,-1],[Infinity,Infinity],[-Infinity,Infinity],[Infinity,-Infinity],[-Infinity,-Infinity],[1,Infinity],[1,-Infinity],[Infinity,3],[NaN,1],[1,NaN],[1e300,1e-300],[-1e-300,-1e300],[3,-4],[-2.5,0.1]];
  for(const [a,b] of pairs)add('atan2',a,b);
  for(const [a,b] of [[2,.5],[-8,1/3],[-2,3],[-2,2],[0,-1],[-0,-1],[-0,-3],[1,Infinity],[-1,-Infinity],[.5,Infinity],[2,-Infinity],[NaN,0],[1,NaN],[2,1024],[2,1023.5],[2,-1074],[2,-1075],[10,308],[10,309],[10,-5],[1.0000001,1e10],[0.9999999,-1e10],[-1.5,2**53],[-1.5,2**53+2],[3,0.5],[7.5,-2],[0.21042080639685934,2],[Infinity,-2],[-Infinity,3],[1e-310,0.5],[1.1,-1]])add('pow',a,b);
  for(const a of [[],[3],[3,4],[NaN,Infinity],[NaN,1],[0,-0],[1e300,1e300],[1e-300,1e-300],[1,2,3],[1,2,3,4],[-6.800000000000001,3.6000000000000014],[5e-324,5e-324]])add('hypot',...a);
  return out;
 })();
 console.log(`Math vectors for Jint: ${Object.entries(math).map(([f,r])=>f+' '+r.length).join(', ')}.`);
 const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify({roster,cases,math}));
 const run=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/interactive-shootout/InteractiveShootout.csproj','--',fixture,reference],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`Original PlayRink parity: ${total} steps, ${seenAttempts} attempts, ${controlFrames} controlled frames.`);
} finally {rmSync(dir,{recursive:true,force:true});}
