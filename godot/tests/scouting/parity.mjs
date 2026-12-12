import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-scouting-'));
try{
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * from './src/game/scouting.ts'`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const m=await import(pathToFileURL(file));const cases=[];
 for(const id of ['p1','junior-абв','s123-🔥'])for(const season of ['2026/27','2032/33'])for(const overall of [48,69,70,74,75,79,80,83,84,95,99])for(const knowledge of [0,1,10,40,70,85,95,100])for(let level=1;level<=5;level++)for(const own of [false,true]){
 const age=[19,21,22,24,25,35][(overall+knowledge)%6],potential=Math.min(99,overall+8);const p={id,overall,potential,age,teamId:own?'user':'other'},s={userTeamId:'user',league:{season},teams:{user:{facilities:{scouting:level}}},scouting:{knowledge:{[id]:knowledge}}};cases.push({id,season,overall,knowledge,level,own,expected:m.scoutedOvr(s,p),age,potential,expectedPotential:m.scoutedPotential(s,p),slots:m.scoutSlots(s)});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/scouting/Scouting.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
