// Stateful invariants for repeated bench tactics and goalie decisions across full
// unsaved matches. This is a stress test, not a substitute for original parity.
import { readFileSync } from 'node:fs';
import vm from 'node:vm';
import assert from 'node:assert/strict';

const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
roster.teams=roster.teams.slice(0,2);
const ids=new Set(roster.teams.flatMap(t=>t.players));
roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>ids.has(id)));
const text=JSON.stringify(roster),ctx=vm.createContext({});
vm.runInContext(readFileSync('godot/assets/runtime/interactive-shootout.js','utf8'),ctx);
const mine=roster.teams[0].id,theirs=roster.teams[1].id;
const pad=JSON.stringify({mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false});
let ticks=0,cycles=0,pulls=0,breaks=0,selected=0;
for(const side of [0,1])for(const same of [false,true]){
 const request={mine,theirs:same?mine:theirs,side,difficulty:'pro',periodMinutes:1,penaltyClock:same?'real':'period',autoSwitch:!same};
 const game=ctx.HockeyInteractiveShootout.createMatch(text,JSON.stringify(request),1030+side*4+Number(same));
 let state=JSON.parse(game.snapshot()),forecheck=0,breakout=0,pulled=false,chosen=null;
 for(let i=0;i<100000&&!state.ended;i++){
  if(state.phase==='break'){
   breaks++;const before=game.snapshot(),report=JSON.parse(game.report()),picker=JSON.parse(game.shooters());
   assert.equal(game.snapshot(),before);assert.deepEqual(report.score,state.score);
   for(const command of ['forecheck','breakout','pull'])assert.throws(()=>game.command(command));
   if(picker.available){
    assert(picker.candidates.length>=3);chosen=picker.candidates.slice(0,3).reverse();
    assert.throws(()=>game.setShooters(JSON.stringify([chosen[0],chosen[0]])));
    assert.deepEqual(JSON.parse(game.setShooters(JSON.stringify(chosen))).selected,chosen);selected++;
    assert.equal(game.snapshot(),before,'shootout choice advanced match');
   } else assert.throws(()=>game.setShooters('[]'));
   state=JSON.parse(game.next());
   if(state.kind!=='so'){
    assert.equal(state.bench.forecheck,forecheck,'forecheck lost at break');
    assert.equal(state.bench.breakout,breakout,'breakout lost at break');
    assert.equal(state.bench.pulled,false,'goalie request should reset at break');pulled=false;
   }
   continue;
  }
  if(state.kind!=='so'){
   if(i%490===50||i%490===130){
    const name=i%490===50?'forecheck':'breakout',before=JSON.parse(game.snapshot());
    const result=JSON.parse(game.command(name));assert.equal(typeof result.result,'string');
    if(name==='forecheck')forecheck=forecheck===0?1:forecheck===1?-1:0;else breakout=(breakout+1)%3;
    before.bench.forecheck=forecheck;before.bench.breakout=breakout;
    assert.deepEqual(JSON.parse(game.snapshot()),before,'tactical request advanced or changed unrelated visible state');cycles++;
   }
   if(i%1450===240){
    const before=JSON.parse(game.snapshot()),result=JSON.parse(game.command('pull'));pulled=!pulled;
    assert.equal(result.result,pulled?'pull':'return');before.bench.pulled=pulled;
    assert.deepEqual(JSON.parse(game.snapshot()),before,'goalie request advanced or changed unrelated visible state');pulls++;
   }
  }else {
   assert.deepEqual(JSON.parse(game.shooters()),{available:false});
   assert.throws(()=>game.setShooters('[]'));assert.throws(()=>game.command('forecheck'));assert.throws(()=>game.command('pull'));
  }
  state=JSON.parse(game.tick(pad));ticks++;
  if(state.phase==='playing'&&state.kind!=='so'){
   assert.equal(state.bench.forecheck,forecheck);assert.equal(state.bench.breakout,breakout);assert.equal(state.bench.pulled,pulled);
  }
  if(chosen&&state.kind==='so')for(const a of state.attempts)if(a.side===side&&a.round<=3)assert.equal(a.shooter,chosen[a.round-1]);
 }
 assert(state.ended,'stress match did not finish');
 const before=game.snapshot(),report=JSON.parse(game.report());assert.equal(game.snapshot(),before);assert.deepEqual(report.score,state.score);
 assert.notEqual(report.score[0],report.score[1]);assert.throws(()=>game.command('breakout'));assert.throws(()=>game.setShooters('[]'));
}
assert(cycles>20&&pulls>5&&breaks>=8,'stress fixtures missed bench commands or breaks');
console.log(`Tactical match stress: 4 matches, ${ticks} ticks, ${cycles} tactical cycles, ${pulls} goalie toggles, ${breaks} breaks, ${selected} shootout choices; both sides, identical clubs and mixed settings.`);
