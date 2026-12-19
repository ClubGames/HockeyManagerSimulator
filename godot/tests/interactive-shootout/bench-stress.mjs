import {readFileSync} from 'node:fs';import vm from 'node:vm';import assert from 'node:assert/strict';
const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
roster.teams=roster.teams.slice(0,2);const ids=new Set(roster.teams.flatMap(t=>t.players));roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>ids.has(id)));
const text=JSON.stringify(roster),ctx=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/interactive-shootout.js','utf8'),ctx);
const mine=roster.teams[0].id,theirs=roster.teams[1].id;let ticks=0,changes=0,timeouts=0,breaks=0,ot=0,so=0;
for(const side of [0,1])for(const same of [false,true])for(const index of [0,1]){
 const req={mine,theirs:same?mine:theirs,side,difficulty:'pro',periodMinutes:1,penaltyClock:index?'real':'period',autoSwitch:!same};
 const session=ctx.HockeyInteractiveShootout.createMatch(text,JSON.stringify(req),820+side*10+index),pad={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
 let state=JSON.parse(session.snapshot()),spent=false,commands=0,periods=0;
 for(let i=0;i<100000&&!state.ended;i++){
  if(state.phase==='break'){
   const before=session.snapshot(),report=JSON.parse(session.report());assert.equal(session.snapshot(),before);assert.deepEqual(report.score,state.score);assert.throws(()=>session.command('timeout'));assert.equal(session.snapshot(),before);
   breaks++;periods++;state=JSON.parse(session.next());if(state.kind==='ot3')ot++;if(state.kind==='so')so++;
   if(state.kind!=='so'&&spent)assert.equal(state.bench.timeouts[side],false,'spent timeout was restored');continue;
  }
  if(state.kind==='so'){const before=session.snapshot();assert.throws(()=>session.command('change'));assert.equal(session.snapshot(),before);}
  else if(i%180===3){
   const before=JSON.parse(session.snapshot()),command=['change','changeF','changeD'][commands++%3];assert.deepEqual(JSON.parse(session.command(command)),{result:'queued'});
   assert.equal(JSON.parse(session.snapshot()).tau,before.tau);changes++;
  }
  if(state.kind!=='so'&&i%700===100){
   const before=JSON.parse(session.snapshot()),result=JSON.parse(session.command('timeout')).result;assert([null,'now','next','skip'].includes(result));assert.equal(JSON.parse(session.snapshot()).tau,before.tau);
  }
  state=JSON.parse(session.tick(JSON.stringify(pad)));ticks++;
  for(const e of state.events)if(e.type==='timeout'&&e.side===side){assert(!spent,'duplicate user timeout');spent=true;timeouts++;}
 }
 assert(state.ended,'match did not finish');assert(periods>=2);const before=session.snapshot(),report=JSON.parse(session.report());assert.equal(session.snapshot(),before);assert.deepEqual(report.score,state.score);assert.notEqual(report.score[0],report.score[1]);assert.throws(()=>session.command('change'));assert.equal(session.snapshot(),before);
}
assert.equal(timeouts,8,'each user timeout should start exactly once');assert(ot>0&&so>0,'fixtures must include overtime and shootouts');
console.log(`Bench match stress: 8 matches, ${ticks} ticks, ${changes} change requests, ${timeouts} timeout events, ${breaks} breaks, ${ot} OTs, ${so} shootouts; both sides, identical clubs and both auto-switch / penalty clock settings.`);
