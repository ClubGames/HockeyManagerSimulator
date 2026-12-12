import {build} from 'esbuild';
import {mkdtempSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';import {spawnSync} from 'node:child_process';
import assert from 'node:assert/strict';
const dir=mkdtempSync(join(tmpdir(),'hms-manpower-'));
try{
 const file=join(dir,'original.mjs');await build({stdin:{contents:"export {manpower} from './src/game/live';",resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});
 const {manpower}=await import(pathToFileURL(file));let random=0x1234abcd;const rand=()=>((random=(Math.imul(random,1664525)+1013904223)>>>0)/4294967296),cases=[];
 const add=(live,sec)=>cases.push({live,sec,expected:manpower(live,sec)});
 const queued={box:[[[10,130],[20,140],[130,250]],[[40,160]]],penUntil:[250,160]};
 for(const sec of [0,9.999,10,19.99,20,40,129.999,130,140,160,249.999,250,260])add(queued,sec);
 assert.deepEqual(manpower(queued,130),{state:1,men:[3,4],remaining:10});
 for(let i=0;i<4000;i++){
  const sec=Math.floor(rand()*1200)+(i%3===0?.5:0),until=[Math.floor(rand()*1500),Math.floor(rand()*1500)];
  if(i%4===0){add({box:null,penUntil:until},sec);continue;}
  const box=[[],[]];for(let side=0;side<2;side++)for(let j=0,n=Math.floor(rand()*5);j<n;j++){const start=Math.floor(rand()*1250),end=start+Math.floor(rand()*180)+1;box[side].push([start,end]);}
  add({box,penUntil:until},sec);
  for(const side of box)for(const [start,end] of side){add({box,penUntil:until},start);add({box,penUntil:until},end-.001);add({box,penUntil:until},end);}
 }
 const fixture=join(dir,'cases.json');writeFileSync(fixture,JSON.stringify(cases));
 const run=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/manpower/Manpower.csproj','--',fixture],{stdio:'inherit'});if(run.error)throw run.error;if(run.status!==0)process.exitCode=run.status||1;
 console.log(`Original manpower fixtures: ${cases.length}, including queued penalties and exact boundaries.`);
}finally{rmSync(dir,{recursive:true,force:true});}
