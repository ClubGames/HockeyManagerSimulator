// The extended controls of a played match (playInput.ts): the NHL gamepad scheme and its extra buttons, a swiped deke
// and the mouse aim reach the original PlayRink; broken values are refused; a pad without them is unchanged.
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
const base={mx:0,my:0,sprint:false,shoot:false,deke:false,pass:false,swap:false,faceoff:false};
const request={mine,theirs,side:0,difficulty:'pro',periodMinutes:1,penaltyClock:'period',autoSwitch:true};
const make=()=>ctx.HockeyInteractiveShootout.createMatch(text,JSON.stringify(request),4242);

// 1. All-false extras are the same as no extras at all (frame for frame).
{
  const a=make(),b=make();
  const off={...base,nhl:false,poke:false,lift:false,pin:false,lb:false,vision:false,hustle:false,push:false,r3:false,fight:false,o:false,sq:false,dekeKind:null,dekeSide:0,aimPct:null};
  for(let i=0;i<900;i++){const sa=a.tick(JSON.stringify(base)),sb=b.tick(JSON.stringify(off));if(i%150===0)assert.equal(sa,sb,'false extras changed the match');}
  assert.equal(a.snapshot(),b.snapshot());
}
// 2. Broken values are refused.
{
  const g=make();
  for(const bad of [{poke:1},{nhl:'yes'},{dekeKind:'loop'},{dekeSide:2},{aimPct:{x:120,y:5}},{aimPct:{x:NaN,y:5}},{aimPct:'centre'}])
    assert.throws(()=>g.tick(JSON.stringify({...base,...bad})),/Недопустимое управление/,JSON.stringify(bad));
}
// 3. The extras are live: a gamepad session (NHL scheme) with every extra button, the swiped dekes and the mouse aim
//    plays on without errors and differs from the plain one.
{
  const plain=make(),nhl=make();let differs=false;
  for(let i=0;i<3600;i++){
    const t=i%240,phase=Math.floor(i/240)%6;
    const p={...base,mx:Math.cos(i/50),my:Math.sin(i/70),sprint:t<30};
    const extra={...p,nhl:true,poke:phase===0&&t%40<6,lift:phase===1&&t%30<5,pin:phase===2&&t%50<4,lb:phase===3&&t<120,vision:phase===4&&t<100,
      hustle:phase===5&&t<8,push:phase===0&&t%60===30,r3:phase===1&&t===100,pass:t%90<10,shoot:t>200&&t<215,
      deke:phase===2&&t>150&&t<160,dekeKind:phase===2?['spin','between','toe'][Math.floor(i/240)%3]:null,dekeSide:phase===2?1:0,
      aimPct:i%3===0?{x:50+40*Math.cos(i/90),y:50+30*Math.sin(i/60)}:null,sx:phase===3?Math.cos(i/9):0,sy:phase===3?Math.sin(i/11):0};
    const a=plain.tick(JSON.stringify(p)),b=nhl.tick(JSON.stringify(extra));
    if(a!==b)differs=true;
    if(JSON.parse(b).ended)break;
  }
  assert(differs,'the extended controls had no effect');
}
console.log('Extended controls: false extras identical, broken values refused, NHL scheme / extra buttons / swiped dekes / mouse aim accepted.');
