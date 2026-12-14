// QuickPlay «Боты против ботов»: a full friendly with both benches the AI's — held buttons change nothing, the match ends.
import {readFileSync} from 'node:fs';import vm from 'node:vm';import assert from 'node:assert/strict';
const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
roster.teams=roster.teams.slice(0,2);const ids=new Set(roster.teams.flatMap(t=>t.players));roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>ids.has(id)));
const text=JSON.stringify(roster),ctx=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/interactive-shootout.js','utf8'),ctx);
const mine=roster.teams[0].id,theirs=roster.teams[1].id,idle={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
const busy={mx:1,my:-.4,sprint:true,shoot:true,deke:false,pass:true,swap:true,faceoff:true};
const req=(spectator)=>JSON.stringify({mine,theirs,side:0,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true,...(spectator===undefined?{}:{spectator})});
assert.throws(()=>ctx.HockeyInteractiveShootout.createMatch(text,JSON.stringify({...JSON.parse(req()),spectator:'yes'}),1),/Недопустимые/);
let games=0,ticks=0;
for(const seed of [901,902,903]){
  const a=ctx.HockeyInteractiveShootout.createMatch(text,req(true),seed),b=ctx.HockeyInteractiveShootout.createMatch(text,req(true),seed);
  assert.equal(JSON.parse(a.metadata()).spectator,true);
  let sa=JSON.parse(a.snapshot()),sb=JSON.parse(b.snapshot());
  for(let i=0;i<200000&&!sa.ended;i++){
    if(sa.phase==='break'){sa=JSON.parse(a.next());sb=JSON.parse(b.next());continue;}
    // nobody is human: the pad must not matter, so the two sessions stay identical
    sa=JSON.parse(a.tick(JSON.stringify(idle)));sb=JSON.parse(b.tick(JSON.stringify(i%3?busy:idle)));ticks++;
    if(i%997===0)assert.deepEqual(sa.score,sb.score);
  }
  assert(sa.ended,'spectator match did not finish');assert.equal(a.snapshot(),b.snapshot(),'input changed an AI-only match');games++;
}
assert.equal(JSON.parse(ctx.HockeyInteractiveShootout.createMatch(text,req(),5).metadata()).spectator,undefined,'player metadata stays as before');
console.log(`Spectator match: ${games} AI-only friendlies, ${ticks} ticks, input ignored.`);
