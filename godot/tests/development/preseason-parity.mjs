import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-preseason-'));
try{
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as pre from './src/game/preseason.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const {pre}=await import(pathToFileURL(file));const cases=[];
 const names=['ska','cska','spartak','dinamo-msk','torpedo','metallurg-mg','salavat','dinamo-mn','sochi','avangard','akbars','barys','unknown'];
 for(let v=0;v<500;v++){
  const ids=names.slice(0,[2,3,4,6,10,13][v%6]);if(v%10===0)ids.splice(0,ids.length,'random1','random2','random3','random4');
  const state={teamOrder:ids,teams:Object.fromEntries(ids.map((id,i)=>[id,{id,city:`Город ${id}`,conference:i%2?'Восток':'Запад'}])),userTeamId:v%37===0?'missing':ids[v%ids.length],league:{season:v%9?'2025/26':'nonsense'}};
  const input=structuredClone(state);let x=(v*517+13)>>>0,calls=0;const old=Math.random;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;calls++;return x/4294967296};let value;try{value=pre.createPreseason(state);}finally{Math.random=old;}
  cases.push({action:'preseason-create',input,seed:v*517+13,expected:{data:state,value,calls}});
 }
 for(let v=0;v<500;v++){
  const t=['a','b','c','d'],games=[];for(const [i,[h,a]] of [[0,1],[2,3],[0,2],[1,3],[0,3],[1,2]].entries()){
   const g={home:t[h],away:t[a],date:'2025'};if(i<v%7)g.result={home:(v+i*2)%7,away:(v*3+i)%6,ot:(v+i)%3===1,so:(v+i)%3===2};games.push(g);
  }
  const ps={teams:t,games};cases.push({action:'preseason-table',input:ps,seed:1,expected:{data:ps,value:{table:pre.preseasonTable(ps),next:pre.nextPreseasonRound(ps)},calls:0}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
