// Full-tick comparison against an independently constructed original PlayRink.
// The optional argument increases the deterministic scenario count; --long
// uses 8/12/20-minute periods instead of the short CI fixtures.
import assert from 'node:assert/strict';
import {build} from 'esbuild';
import {readFileSync,mkdtempSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join,resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import vm from 'node:vm';
const playsOf=r=>r.plays.slice(-6).map(p=>({tau:p.tau,kind:p.kind,side:p.side,player:p.player??null,text:p.text}));

const args=process.argv.slice(2),long=args.includes('--long'),numbers=args.filter(arg=>arg!=='--long');
if(numbers.length>1)throw new Error('Use: period-original-stress.mjs [case-count] [--long]');
const count=Number(numbers[0]??4);
if(!Number.isInteger(count)||count<1||count>64)throw new Error('Case count must be an integer from 1 to 64');
const dir=mkdtempSync(join(tmpdir(),'hms-period-stress-'));
try{
 const source=join(dir,'original.mjs');
 await build({stdin:{contents:"export {packTeam,matchTeam} from './src/net/teamPack';export {PlayRink,NO_PAD} from './src/game/playRink';",resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:source,logLevel:'silent'});
 const {packTeam,matchTeam,PlayRink,NO_PAD}=await import(pathToFileURL(source));
 const context=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/interactive-shootout.js','utf8'),context);
 const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 roster.teams=roster.teams.slice(0,2);const ids=new Set(roster.teams.flatMap(t=>t.players));
 roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>ids.has(id)));
 const text=JSON.stringify(roster),mine=roster.teams[0].id,theirs=roster.teams[1].id;
 const packs=[await packTeam(roster,mine,null),await packTeam(roster,theirs,null)];
 let ticks=0,goals=0,shots=0,penalties=0,clipReads=0;
 for(let c=0;c<count;c++){
  const side=c%2,same=c%4>=2,minutes=long?[8,12,20][c%3]:[1,1,3,5][c%4],seed=(2101+c*79)>>>0;
  const request={mine,theirs:same?mine:theirs,side,difficulty:['rookie','pro','star'][c%3],periodMinutes:minutes,penaltyClock:['period','real',2,4][c%4],autoSwitch:c%3!==0};
  const opponent=same?packs[0]:packs[1],h=matchTeam(side===0?packs[0]:opponent,0),a=matchTeam(side===0?opponent:packs[0],1),players={...h.players,...a.players};
  const rink=new PlayRink({home:h.team,away:a.team,players,lineups:[h.lineup,a.lineup],userSide:side,kind:'reg',period:1,periodMinutes:minutes,penaltyClock:request.penaltyClock,autoSwitch:request.autoSwitch,difficulty:request.difficulty,seed});
  const session=context.HockeyInteractiveShootout.createPeriod(text,JSON.stringify(request),seed);
  const get=(events=[])=>JSON.stringify({tau:rink.tau,clock:rink.clock,length:rink.len,ended:rink.ended,score:rink.score,shots:rink.shots,hits:rink.hits,faceoffWins:rink.faceoffWins,
   men:rink.men(),boxed:rink.boxed(),frame:rink.frameAt(rink.tau),hud:rink.hud(),aim:rink.aimMarker(),bench:{line:rink.lineOn(side),energy:rink.shiftEnergy(side),pulled:rink.pulled[side],forecheck:rink.forecheck[side],breakout:rink.breakout[side],timeout:rink.timeoutNow(),timeouts:rink.timeoutLeft},plays:playsOf(rink),events});
  assert.equal(session.snapshot(),get(),'initial state differs');
  let goalStep=-1;
  for(let i=0;i<300000&&!rink.ended;i++){
   const pad={mx:Math.sin((i+c*31)/93),my:Math.cos((i+c*19)/127),sx:i%533<15?.8:0,sy:i%491<20?-1:0,
    sprint:i%180<50,shoot:i%251>=40&&i%251<55,pass:i%331===40,swap:i%389===0,faceoff:i%11===0,deke:i%277===0};
   rink.advance(1/60,{...NO_PAD,...pad});const out=rink.drain();
   assert.equal(session.tick(JSON.stringify(pad)),get(out),`period ${c} seed ${seed} tick ${i}`);ticks++;
   for(const e of out){if(e.type==='shot'){shots++;if(e.outcome==='goal'){goals++;goalStep=i;}}if(e.type==='penalty')penalties++;}
   if(goalStep>=0&&(i===goalStep||i===goalStep+240||i%997===0)){
    const before=session.snapshot(),g=rink.goalsFor.at(-1),clip=rink.goalClip(g.tau);
    const expected={goal:{available:!!clip,period:1,scorer:g.id,side:g.side,clockRemaining:Math.max(0,rink.len-g.clock),clip,
     shortStart:!!clip&&clip.duration*clip.goal<7-1e-6,shortEnd:!!clip&&clip.duration*(1-clip.goal)<3.4-1e-6}};
    assert.deepEqual(JSON.parse(session.lastGoalReplay()),JSON.parse(JSON.stringify(expected)));assert.equal(session.snapshot(),before);clipReads++;
   }
  }
  assert(rink.ended,`period ${c} did not finish`);assert.equal(session.snapshot(),get());
  const before=session.snapshot();assert.throws(()=>session.command('change'));assert.equal(session.tick(JSON.stringify({mx:0,my:0,sx:0,sy:0,sprint:false,shoot:false,pass:false,swap:false,faceoff:false,deke:false})),before);
  if(count>4&&(c+1)%4===0)console.log(`Completed ${c+1}/${count}: ${ticks} original-matching ticks, ${goals} goals, ${penalties} penalties.`);
 }
 if(count>=4&&!long)assert(shots>0&&goals>0&&penalties>0&&clipReads>0,'fixtures missed shots, goals, penalties or recordings');
 console.log(`Original period stress${long?' (long)':''}: ${count} complete periods, ${ticks} identical ticks, ${shots} shots, ${goals} goals, ${penalties} penalties, ${clipReads} live recording reads; both sides, identical clubs and varied settings.`);
}finally{rmSync(dir,{recursive:true,force:true});}
