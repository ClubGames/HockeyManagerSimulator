import {readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join} from 'node:path';import {spawnSync} from 'node:child_process';import {transform} from 'esbuild';
const source=readFileSync('src/components/Leaders.tsx','utf8');
const start=source.indexOf('const pts ='),end=source.indexOf('const SK_COLS:',start);if(start<0||end<0)throw Error('Original Leader metrics moved');
const defs=source.slice(start,end);const compiled=await transform(defs+'\nexport {pts,svPct,gaa,SK_VAL};',{loader:'ts',format:'esm'});
const original=await import('data:text/javascript;base64,'+Buffer.from(compiled.code).toString('base64'));
for(const marker of ['v(b) - v(a) || pts(b) - pts(a) || b.stats.goals - a.stats.goals || a.stats.gp - b.stats.gp','Number(qualified(b)) - Number(qualified(a))','v(b) - v(a) || b.stats.wins - a.stats.wins','Math.ceil(maxGp * 0.25)'])if(!source.includes(marker))throw Error('Original comparator changed: '+marker);
let seed=781233;const rand=n=>(seed=(Math.imul(seed,1664525)+1013904223)>>>0)%n;const cases=[];
for(let fixture=0;fixture<24;fixture++){
 const state={userTeamId:'t0',teamOrder:['t0','t1','t2'],teams:{t0:{conference:'Запад',record:{gp:rand(50)}},t1:{conference:'Восток',record:{gp:rand(50)}},t2:{conference:'Запад',record:{gp:rand(50)}}},players:{}};
 for(let i=0;i<65;i++){
  const gp=rand(12),shots=rand(50),goals=rand(15),against=rand(120);const stats={gp,goals,assists:rand(16),plusMinus:rand(11)-5,pim:rand(18),shots,wins:rand(10),shutouts:rand(4),saves:Math.max(0,against-rand(15)),shotsAgainst:against,minutes:rand(3)?gp*60:0};
  const id='p'+i;state.players[id]={id,name:id,teamId:i%13===0?null:'t'+rand(3),position:['C','LW','RW','D','G'][i%5],stats};
 }
 const min=Math.max(1,Math.ceil(Math.max(...state.teamOrder.map(t=>state.teams[t].record.gp))*.25));
 for(const tab of ['skaters','goalies'])for(const scope of ['all','mine','Запад','Восток'])for(const position of tab==='skaters'?['ALL','F','D']:['ALL'])for(const key of tab==='skaters'?['points','goals','assists','plusMinus','pim','shots','pct','ppg','gp']:['sv','gaa','wins','shutouts','gp','saves']){
  const list=Object.values(state.players).filter(p=>p.teamId&&p.stats.gp>0&&(tab==='goalies'?p.position==='G':p.position!=='G')&&(scope==='all'||(scope==='mine'?p.teamId===state.userTeamId:state.teams[p.teamId]?.conference===scope))&&(tab==='goalies'||position==='ALL'||(position==='D'?p.position==='D':['C','LW','RW'].includes(p.position))));
  const value=tab==='skaters'?original.SK_VAL[key]:p=>key==='sv'?original.svPct(p):key==='gaa'?-original.gaa(p):p.stats[key];
  list.sort(tab==='skaters'?(a,b)=>value(b)-value(a)||original.pts(b)-original.pts(a)||b.stats.goals-a.stats.goals||a.stats.gp-b.stats.gp:(a,b)=>((key==='sv'||key==='gaa')?Number(b.stats.gp>=min)-Number(a.stats.gp>=min):0)||value(b)-value(a)||b.stats.wins-a.stats.wins);
  const selected=list.slice(0,40);cases.push({state,tab,scope,position,key,min,ids:selected.map(p=>p.id),values:selected.map(value)});
 }
}
const dir=mkdtempSync(join(tmpdir(),'hms-leaders-'));try{const file=join(dir,'fixture.json');writeFileSync(file,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/league-leaders/LeagueLeaders.csproj','--',file],{stdio:'inherit',timeout:300000});if(p.error)throw p.error;process.exitCode=p.status??1;}finally{rmSync(dir,{recursive:true,force:true});}
