import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const dir = mkdtempSync(join(tmpdir(), 'hockey-skating-'));
try {
  const bundle = join(dir, 'original.mjs');
  await build({stdin:{contents:`export * as skate from './src/game/skating.ts'; export * as style from './src/game/playStyle.ts'; export * as gait from './src/components/skateGait.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:bundle,logLevel:'silent'});
  const {skate,style,gait} = await import(pathToFileURL(bundle));
  let seed=12345678;
  const rnd=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;};
  const range=(lo,hi)=>lo+rnd()*(hi-lo);
  const steer=[];
  function one(vx,vy,wx,wy,dt,o) {steer.push({vx,vy,wx,wy,dt,o,result:skate.steer(vx,vy,wx,wy,dt,o),coast:skate.coast(vx,vy,dt)});}
  for (const sp of [0, .5, 1.199999, 1.2, 3, 3.000001, 8]) for(const target of [-10,0,.8,8])
    for(const dt of [-.1,0,1/120,1/60,.1]) one(sp,0,target,0,dt,{acc:4});
  for (let i=0;i<3000;i++) {
    const o={acc:range(.01,10)};
    if(rnd()<.5)o.brake=range(.1,3); if(rnd()<.5)o.grip=range(.1,3); if(rnd()<.5)o.plain=rnd()<.5;
    if(rnd()<.5)o.scrub=range(0,1); if(rnd()<.5)o.burst=range(0,1);
    one(range(-12,12),range(-12,12),range(-12,12),range(-12,12),range(.001,.2),o);
  }
  const styles=[];
  const keys=['skating','shooting','puckControl','puckHandling','checking','defense','passing'];
  const ids=['', '42','Иванов','👨‍👩‍👧‍👦', 'p-123','𝄞'];
  for(let i=0;i<500;i++) {
    const p={position:['C','LW','RW','D','G'][i%5],skills:{},height:Math.floor(range(165,210)),weight:Math.floor(range(65,120)),overall:Math.floor(range(60,101))};
    for(const key of keys)if(rnd()>.2)p.skills[key]=rnd()>.05?Math.floor(range(40,100)):null;
    const id=ids[i%ids.length]+i;
    styles.push({id,p,archetype:style.archetypeOf(p),star:style.starOf(p),style:gait.styleOf(id,p)});
  }
  styles.push({id:'обычный',p:null,archetype:style.archetypeOf(null),star:style.starOf(null),style:gait.styleOf('обычный')});
  const sequences=[];
  for(let seq=0;seq<30;seq++) {
    const side=seq%2?1:-1, state=gait.newGait({stopSide:side});
    const frames=[];
    for(let i=0;i<180;i++) {
      const time=i/30;
      const speed=seq%3===0?Math.min(8,time*4):seq%3===1?Math.max(0,8-time*3):range(0,9);
      const m={speed,prevSpeed:seq%3===0?Math.max(0,speed-.4):seq%3===1?speed+.3:range(0,9),fwd:range(-8,8),lat:range(-6,6),turn:range(-2,2),carrier:rnd()<.3,busy:rnd()<.12};
      const dt=i%71===0?0:1/(seq%2?60:30);
      gait.stepGait(state,m,dt);
      frames.push({m,dt,expected:{...state},stride:gait.strideRate(state)});
    }
    sequences.push({side,frames});
  }
  const fixture=join(dir,'reference.json'); writeFileSync(fixture,JSON.stringify({steer,styles,sequences}));
  const project=join(dirname(fileURLToPath(import.meta.url)),'SkatingParity.csproj');
  const result=spawnSync(process.env.DOTNET||'dotnet',['run','--project',project,'--',fixture],{stdio:'inherit'});
  if(result.error)throw result.error;process.exitCode=result.status??1;
} finally {rmSync(dir,{recursive:true,force:true});}
