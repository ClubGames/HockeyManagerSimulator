// Paired deterministic matches: one repeatedly reads the current report, one never does.
// This is a read-only / consistency stress test, not a device performance benchmark.
// Pass a case count for a longer local soak (default 4).
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import vm from 'node:vm';

const count=Number(process.argv[2] ?? 4);
if(!Number.isInteger(count)||count<1||count>128)throw new Error('Case count must be an integer from 1 to 128');
const context=vm.createContext({});
vm.runInContext(readFileSync('godot/assets/runtime/interactive-shootout.js','utf8'),context);
const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
roster.teams=roster.teams.slice(0,2);const ids=new Set(roster.teams.flatMap(t=>t.players));
roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>ids.has(id)));
const text=JSON.stringify(roster),api=context.HockeyInteractiveShootout;
let ticks=0,reads=0,shootoutReads=0,goals=0,penalties=0,breaks=0,ot=0,shootouts=0,commands=0;
for(let c=0;c<count;c++){
 const side=c%2,same=c%4>=2,minutes=c%8===7?3:1;
 const request=JSON.stringify({mine:roster.teams[0].id,theirs:roster.teams[same?0:1].id,side,
  difficulty:['rookie','pro','star'][c%3],periodMinutes:minutes,penaltyClock:['period','real',2,4][c%4],autoSwitch:c%3!==0});
 const seed=1001+c*37,a=api.createMatch(text,request,seed),b=api.createMatch(text,request,seed);
 let state=JSON.parse(a.snapshot()),previousEvents=[],previousShots=0;
 assert.equal(a.snapshot(),b.snapshot());
 function checkLive(){
  const before=a.snapshot(),raw=a.liveReport(),report=JSON.parse(raw),shootout=state.kind==='so',tally=[0,0];
  if(shootout)for(const attempt of state.attempts??[])if(attempt.goal)tally[attempt.side]++;
  assert.equal(a.liveReport(),raw);assert.equal(a.snapshot(),before,'report read advanced rink');
  assert.equal(report.phase,'playing');assert.equal(report.period,state.period);assert.deepEqual(report.score,state.score);
  assert.equal(report.periodScores.length,state.period,'missing current period');
  if(shootout){
   // The series row is the tally, while the score is still the score before the winner's bonus.
   assert.deepEqual(report.shootout,tally,'live shootout tally differs from attempts');
   assert.deepEqual(report.attempts,state.attempts??[],'live shootout attempts differ from rink');
   assert.deepEqual(report.periodScores.at(-1),tally,'shootout row is not the series tally');
   const completed=report.periodScores.slice(0,-1).reduce((s,p)=>[s[0]+p[0],s[1]+p[1]],[0,0]);
   assert.deepEqual(completed,state.score,'completed periods do not match the pre-shootout score');
   shootoutReads++;
  }else assert.deepEqual(report.periodScores.reduce((s,p)=>[s[0]+p[0],s[1]+p[1]],[0,0]),state.score,'period scores do not sum to live score');
  assert.deepEqual(report.stats.map(s=>s.shots),state.shots,'live shots do not match rink state');
  assert(report.events.every(e=>e.type==='goal'||e.type==='penalty'));
  assert.equal(report.events.filter(e=>e.type==='goal').length,state.score[0]+state.score[1],'goal events do not match live score');
  assert.equal(report.shotMap.filter(s=>s.outcome==='goal').length,state.score[0]+state.score[1],'goal map does not match live score');
  assert.deepEqual(report.events.slice(0,previousEvents.length),previousEvents,'previous events changed or disappeared');
  assert(report.shotMap.length>=previousShots,'already-played shot map shrank');
  previousEvents=report.events;previousShots=report.shotMap.length;reads++;
 }
 checkLive();
 for(let i=0;i<180000&&!state.ended;i++){
  if(state.phase==='break'){
   const before=a.snapshot();assert.throws(()=>a.liveReport());assert.equal(a.snapshot(),before);
   assert.equal(a.report(),b.report());const report=JSON.parse(a.report());assert.deepEqual(report.score,state.score);
   assert.equal(report.events.filter(e=>e.type==='goal').length,state.score[0]+state.score[1]);
   const x=a.next(),y=b.next();assert.equal(x,y,'transition diverged');state=JSON.parse(x);breaks++;
   if(state.kind==='ot3')ot++;if(state.kind==='so')shootouts++;checkLive();
   continue;
  }
  if(state.kind!=='so'&&i%911===17){
   const command=['changeF','changeD','forecheck','breakout','pull','timeout'][Math.floor(i/911)%6];
   assert.equal(a.command(command),b.command(command),'command result diverged');assert.equal(a.snapshot(),b.snapshot());commands++;
  }
  const pad=JSON.stringify({mx:Math.sin((i+c*17)/79),my:Math.cos((i+c*23)/97),sx:0,sy:0,
   sprint:i%200<45,shoot:i%257>=30&&i%257<44,pass:i%337===60,swap:i%431===0,faceoff:i%13===0,deke:i%293===0});
  const x=a.tick(pad),y=b.tick(pad);assert.equal(x,y,`state diverged in case ${c}, tick ${i}`);state=JSON.parse(x);ticks++;
  for(const event of state.events){if(event.type==='shot'&&event.outcome==='goal')goals++;if(event.type==='penalty')penalties++;}
  if(state.phase==='playing'&&state.kind!=='so'&&(i%173===0||state.events.some(e=>e.type==='penalty'||(e.type==='shot'&&e.outcome==='goal'))))checkLive();
  if(state.phase==='playing'&&state.kind==='so'&&(i%997===0||state.events.some(e=>e.type==='soAttempt')))checkLive();
 }
 assert(state.ended,`case ${c} did not finish`);assert.equal(a.snapshot(),b.snapshot());assert.equal(a.report(),b.report());
 assert.throws(()=>a.liveReport());const result=JSON.parse(a.report());assert.deepEqual(result.score,state.score);
 if(count>8&&(c+1)%8===0)console.log(`Completed ${c+1}/${count}: ${ticks} identical ticks, ${reads} live reads, ${goals} goals, ${penalties} penalties.`);
}
assert(shootouts===0||shootoutReads>0,'shootout fixture never read a live series report');
console.log(`Live report stress: ${count} completed matches, ${ticks} identical ticks, ${reads} live reads (${shootoutReads} shootout), ${goals} goals, ${penalties} penalties, ${breaks} breaks, ${ot} OTs, ${shootouts} shootouts, ${commands} paired bench commands; both sides, identical clubs, varied settings.`);
