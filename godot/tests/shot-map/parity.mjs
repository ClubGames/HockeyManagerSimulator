import {build,transform} from 'esbuild';import {pathToFileURL} from 'node:url';import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join} from 'node:path';import {spawnSync} from 'node:child_process';
const source=readFileSync('src/components/ShotMap.tsx','utf8');
const filterStart=source.indexOf('    return shots.filter((s) => {'),filterEnd=source.indexOf('\n  }, [shots, teamFilter',filterStart);
const totalStart=source.indexOf('    let hxg = 0'),totalEnd=source.indexOf('\n  }, [shots, periodFilter]',totalStart);
const radius=source.match(/const r = (Math\.max\(1\.9, Math\.min\(6\.4, 1\.6 \+ Math\.sqrt\(s\.xg\) \* 8\.2\)\))/);
if(filterStart<0||filterEnd<0||totalStart<0||totalEnd<0||!radius)throw Error('Original map logic moved');
const filter=new Function('shots','teamFilter','periodFilter','onlyDanger',source.slice(filterStart,filterEnd));
const totals=new Function('shots','periodFilter',source.slice(totalStart,totalEnd).replace("const zones: Record<'slotCrease' | 'circles' | 'point', [number, number]> =",'const zones ='));
const heatStart=source.indexOf("    if (mode !== 'heat' || !filtered.length) return [];");
const heatEnd=source.indexOf('\n  }, [mode, filtered]);',heatStart);if(heatStart<0||heatEnd<0)throw Error('Original heat logic moved');
const heatCode=await transform(`export function originalHeat(mode,filtered) {${source.slice(heatStart,heatEnd)} }`,{loader:'ts',format:'esm'});
const {originalHeat}=await import('data:text/javascript;base64,'+Buffer.from(heatCode.code).toString('base64'));
const rad=new Function('s','return '+radius[1]);let seed=98765;const rand=n=>(seed=(Math.imul(seed,1664525)+1013904223)>>>0)%n,cases=[];
for(let f=0;f<16;f++){
 const shots=Array.from({length:60},(_,i)=>({t:rand(2),x:rand(101),y:rand(101),xg:[0,.119,.12,.5,1][rand(5)],zone:['crease','slot','circles','point','perimeter'][rand(5)],outcome:['goal','save','miss'][rand(3)],period:1+rand(4),time:'12:00',player:'p'+i,strength:['EV','4v4','PP','SH','EN','SO',undefined,'unknown',null,123][i%10]}));
 const malformed=[{t:2,x:3,y:4,xg:.2,zone:'slot',outcome:'save',period:1},{...shots[0],x:-1},{...shots[0],xg:null},{...shots[0],outcome:'bogus'}];
 for(const team of [-1,0,1])for(const period of [0,1,2,3,4])for(const danger of [false,true]){
  const selected=filter(shots,team===-1?'all':team,period,danger);cases.push({shots:[...shots,...malformed],invalid:malformed.length,team,period,danger,ids:selected.map(x=>shots.indexOf(x)),totals:totals(shots,period),radii:selected.map(rad)});
 }
}
const dir=mkdtempSync(join(tmpdir(),'hms-shotmap-'));try{
 const bundle=join(dir,'original.mjs');await build({stdin:{contents:`export * as game from './src/game/state.ts'; export * as roster from './src/game/roster.ts';`,resolveDir:process.cwd()},bundle:true,platform:'node',format:'esm',outfile:bundle,logLevel:'silent'});
 const {game,roster}=await import(pathToFileURL(bundle));const originalRandom=Math.random;let rng=123456789;Math.random=()=>((rng=(Math.imul(rng,1664525)+1013904223)>>>0)/4294967296);
 let saved;try{const state=game.createGameState(roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),'ska');game.store.set(state);for(let i=0;i<20;i++)game.simulateDay(true);saved=game.snapshot(game.store.get());game.store.set(null);}finally{Math.random=originalRandom;}
 const real=saved.schedule.flat().filter(g=>g.played&&(g.home===saved.userTeamId||g.away===saved.userTeamId)&&g.result?.shotMap?.length).map(g=>g.result.shotMap);if(!real.length)throw Error('No real saved user shot map');
 for(const shots of real.slice(0,4))for(const team of [-1,0,1])for(const period of [0,1,2,3,4])for(const danger of [false,true]){const selected=filter(shots,team===-1?'all':team,period,danger);cases.push({shots,invalid:0,team,period,danger,ids:selected.map(x=>shots.indexOf(x)),totals:totals(shots,period),radii:selected.map(rad)});}
 // Situation filters are an additive Godot feature: compare each combination against the
 // original period/team/danger filter followed by an independent exact strength predicate.
 for(let i=0;i<cases.length;i++){
  const c=cases[i],strength=['EV','4v4','PP','SH','EN','SO',''][i%7];
  c.strength=strength;const valid=new Set(['EV','4v4','PP','SH','EN','SO']);c.strengthIds=c.ids.filter(id=>(valid.has(c.shots[id].strength)?c.shots[id].strength:'')===strength);
 }
 // Select scattered combinations, including empty filters, corner shots and real saved games.
 for(let i=0;i<cases.length;i++)if(i%13===0||i>=cases.length-30){const c=cases[i],valid=c.shots.slice(0,c.shots.length-c.invalid),selected=filter(valid,c.team===-1?'all':c.team,c.period,c.danger);c.heat=originalHeat('heat',selected);}
 const edge=[{t:0,x:0,y:0,xg:0,zone:'point',outcome:'miss',period:1},{t:1,x:100,y:100,xg:1,zone:'slot',outcome:'goal',period:4}];
 for(const shots of [[],edge]){const selected=filter(shots,'all',0,false);cases.push({shots,invalid:0,team:-1,period:0,danger:false,ids:selected.map(x=>shots.indexOf(x)),totals:totals(shots,0),radii:selected.map(rad),heat:originalHeat('heat',selected)});}
 const file=join(dir,'cases.json');writeFileSync(file,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/shot-map/ShotMap.csproj','--',file],{stdio:'inherit',timeout:300000});if(p.error)throw p.error;process.exitCode=p.status??1;}finally{rmSync(dir,{recursive:true,force:true});}
