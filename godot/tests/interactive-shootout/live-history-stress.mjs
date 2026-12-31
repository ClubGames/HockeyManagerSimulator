// Compare a session that repeatedly reads live history with one that never does.
// Optional argument: an older interactive-shootout bundle for a cross-version comparison.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import vm from 'node:vm';

function api(path) {
 const c=vm.createContext({});vm.runInContext(readFileSync(path,'utf8'),c);
 return c.HockeyInteractiveShootout;
}
const newer=api('godot/assets/runtime/interactive-shootout.js');
const baseline=api(process.argv[2] ?? 'godot/assets/runtime/interactive-shootout.js');
const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
roster.teams=roster.teams.slice(0,2);const ids=new Set(roster.teams.flatMap(t=>t.players));
roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>ids.has(id)));
const rosterText=JSON.stringify(roster),pad=JSON.stringify({mx:0,my:0,sx:0,sy:0,sprint:false,shoot:false,pass:false,swap:false,faceoff:false,deke:false});
let ticks=0,breaks=0,reads=0,clips=0,multi=0,shootouts=0,finished=0;
for(const [side,seed,same] of [[0,1,false],[1,39,false],[0,30,false],[1,30,true]]) {
 const request=JSON.stringify({mine:roster.teams[0].id,theirs:roster.teams[same?0:1].id,side,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true});
 const a=newer.createMatch(rosterText,request,seed),b=baseline.createMatch(rosterText,request,seed);
 assert.equal(a.snapshot(),b.snapshot());let state=JSON.parse(a.snapshot());
 for(let i=0;i<100000&&state.phase!=='done';i++) {
  if(state.phase==='break') {
   assert.throws(()=>a.liveGoalCount());assert.throws(()=>a.liveGoalList());assert.throws(()=>a.liveGoalReplay(0));
   assert.equal(a.report(),b.report());assert.equal(a.goalReplays(),b.goalReplays());
   const x=a.next(),y=b.next();assert.equal(x,y);state=JSON.parse(x);breaks++;if(state.kind==='so')shootouts++;
  } else {
   const x=a.tick(pad),y=b.tick(pad);assert.equal(x,y,`state diverged: side ${side}, seed ${seed}, tick ${i}`);state=JSON.parse(x);ticks++;
  }
  if(state.phase==='playing'&&state.kind!=='so'&&(i%97===0||state.events.some(e=>e.type==='shot'&&e.outcome==='goal'))) {
   const before=a.snapshot(),report=a.liveReport(),w=JSON.parse(a.liveGoalCount());
   assert.equal(a.liveReport(),report);const books=JSON.parse(report);
   assert.deepEqual(books.score,state.score);assert.equal(books.period,state.period);
   assert.deepEqual(books.periodScores.reduce((s,p)=>[s[0]+p[0],s[1]+p[1]],[0,0]),books.score);
   assert(books.events.every(e=>e.type==='goal'||e.type==='penalty'));
   assert(w.count>=0&&w.count<=20&&w.omitted>=0);assert.equal(a.liveGoalCount(),JSON.stringify(w));
   const list=JSON.parse(a.liveGoalList());assert.equal(a.liveGoalList(),JSON.stringify(list));assert.equal(list.omitted,w.omitted);assert.equal(list.goals.length,w.count);
   for(const goal of list.goals)assert.deepEqual(Object.keys(goal).sort(),['clockRemaining','period','scorer','side']);
   if(w.count>1)multi++;
   for(const n of new Set(w.count?[0,w.count-1]:[])) {
    const x=a.liveGoalReplay(n);assert.equal(a.liveGoalReplay(n),x);const goal=JSON.parse(x).goal;
    assert.deepEqual(list.goals[n],{period:goal.period,scorer:goal.scorer,side:goal.side,clockRemaining:goal.clockRemaining});
    if(goal?.available){assert(goal.clip&&goal.period>=1);clips++;}
    if(n===w.count-1)assert.equal(x,a.lastGoalReplay(),'latest history entry differs from last replay');
   }
   assert.throws(()=>a.liveGoalReplay(-1));assert.throws(()=>a.liveGoalReplay(w.count));assert.equal(a.snapshot(),before,'history advanced the match');reads++;
  }
  if(state.phase==='playing'&&state.kind==='so') {assert.throws(()=>a.liveGoalCount());assert.throws(()=>a.liveGoalList());assert.throws(()=>a.liveGoalReplay(0));}
 }
 assert.equal(state.phase,'done',`match did not finish: ${side}/${seed}`);assert.equal(a.snapshot(),b.snapshot());
 assert.throws(()=>a.liveGoalCount());assert.throws(()=>a.liveGoalList());assert.throws(()=>a.liveGoalReplay(0));finished++;
}
assert(finished===4&&reads>0&&clips>0&&multi>0&&shootouts>0,'fixture missed live history, multiple goals or shootouts');
console.log(`History stress: ${finished} matches, ${ticks} identical ticks, ${breaks} breaks, ${shootouts} shootouts, ${reads} history reads, ${clips} clips, ${multi} multi-goal views; no state divergence.`);
