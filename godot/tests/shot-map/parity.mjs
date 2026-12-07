import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join} from 'node:path';import {spawnSync} from 'node:child_process';
const source=readFileSync('src/components/ShotMap.tsx','utf8');
const filterStart=source.indexOf('    return shots.filter((s) => {'),filterEnd=source.indexOf('\n  }, [shots, teamFilter',filterStart);
const totalStart=source.indexOf('    let hxg = 0'),totalEnd=source.indexOf('\n  }, [shots, periodFilter]',totalStart);
const radius=source.match(/const r = (Math\.max\(1\.9, Math\.min\(6\.4, 1\.6 \+ Math\.sqrt\(s\.xg\) \* 8\.2\)\))/);
if(filterStart<0||filterEnd<0||totalStart<0||totalEnd<0||!radius)throw Error('Original map logic moved');
const filter=new Function('shots','teamFilter','periodFilter','onlyDanger',source.slice(filterStart,filterEnd));
const totals=new Function('shots','periodFilter',source.slice(totalStart,totalEnd).replace("const zones: Record<'slotCrease' | 'circles' | 'point', [number, number]> =",'const zones ='));
const rad=new Function('s','return '+radius[1]);let seed=98765;const rand=n=>(seed=(Math.imul(seed,1664525)+1013904223)>>>0)%n,cases=[];
for(let f=0;f<16;f++){
 const shots=Array.from({length:60},(_,i)=>({t:rand(2),x:rand(101),y:rand(101),xg:[0,.119,.12,.5,1][rand(5)],zone:['crease','slot','circles','point','perimeter'][rand(5)],outcome:['goal','save','miss'][rand(3)],period:1+rand(4),time:'12:00',player:'p'+i}));
 const malformed=[{t:2,x:3,y:4,xg:.2,zone:'slot',outcome:'save',period:1},{...shots[0],x:-1},{...shots[0],xg:null},{...shots[0],outcome:'bogus'}];
 for(const team of [-1,0,1])for(const period of [0,1,2,3,4])for(const danger of [false,true]){
  const selected=filter(shots,team===-1?'all':team,period,danger);cases.push({shots:[...shots,...malformed],invalid:malformed.length,team,period,danger,ids:selected.map(x=>shots.indexOf(x)),totals:totals(shots,period),radii:selected.map(rad)});
 }
}
const dir=mkdtempSync(join(tmpdir(),'hms-shotmap-'));try{const file=join(dir,'cases.json');writeFileSync(file,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/shot-map/ShotMap.csproj','--',file],{stdio:'inherit',timeout:300000});if(p.error)throw p.error;process.exitCode=p.status??1;}finally{rmSync(dir,{recursive:true,force:true});}
