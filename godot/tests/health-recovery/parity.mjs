// Bundle the actual postDay source section; no independently rewritten JS reference.
import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-recovery-'));
try {
 const original=readFileSync('src/game/state.ts','utf8');const from=original.indexOf('  // Daily goalie recovery for goalies whose club did not play'),to=original.indexOf('  // All-Star Weekend',from);
 if(from<0||to<0)throw Error('postDay health source markers missing');
 const code=`import {isGoalie} from './src/game/ratings';import {medicalGoalieRestRecovery} from './src/game/medical';export {seasonDateObj} from './src/game/schedule';export function apply(state,calStep,addNews) {\n${original.slice(from,to)}\n}`;
 const file=join(dir,'source.mjs');await build({stdin:{contents:code,resolveDir:resolve('.'),loader:'ts'},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const src=await import(pathToFileURL(file));
 const cases=[];for(const day of [0,1,12,202,203,204])for(const reg of [1,202,205])for(let i=0;i<24;i++){
  const injury=(d,just)=>({name:'Тест',days:d,totalDays:14,severity:'moderate',daySustained:just?day-1:day-5});
  const state={day,userTeamId:'a',league:{season:'2026/27'},teams:{a:{facilities:{medical:1+i%5}},b:{facilities:{medical:5}}},schedule:Array.from({length:Math.max(1,day)},()=>[]),players:{
   p:{id:'p',name:'А',position:'C',teamId:'a',injury:injury(i%8+1,i%3===0),inLtir:i%2===0,playingThroughInjury:true},
   q:{id:'q',name:'Б',position:'D',teamId:'b',injury:injury(i%4+1,i%3===1),inLtir:true},
   g:{id:'g',name:'В',position:'G',teamId:'a',injury:null,fatigue:i*3},
   h:{id:'h',name:'Г',position:'G',teamId:'b',injury:injury(i%5+1,false),fatigue:30,inLtir:true},
   f:{id:'f',name:'Д',position:'C',teamId:null,injury:null,fatigue:40}
  }};
  if(day>0&&i%2===0)state.schedule[day-1].push({result:{homeGoalie:'g',awayGoalie:i%4===0?'h':null}});
  const clone=structuredClone(state);const step=day>0?Math.max(1,Math.round((src.seasonDateObj(day,reg,state.league.season)-src.seasonDateObj(day-1,reg,state.league.season))/86400000)):1;const notices=[];
  src.apply(clone,step,(_s,type,text,team)=>notices.push({type,text,team}));cases.push({state,step,regularDays:reg,expected:{players:clone.players,notices}});
 }
 const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/health-recovery/HealthRecovery.csproj','--',fixture],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true})}
