import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-training-'));
try{
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as training from './src/game/training.ts';export * as roster from './src/game/roster.ts';export * as game from './src/game/state.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const {training,roster,game}=await import(pathToFileURL(file));
 const data=roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8'));const base=game.createGameState(data,data.teams[0].id), ids=base.teamOrder.slice(0,3),cases=[];
 function add(action,input,seed,fn){const copy=structuredClone(input);let x=seed>>>0,calls=0;const original=Math.random;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;calls++;return x/4294967296};let value;try{value=fn(copy)??null;}finally{Math.random=original;}cases.push({action,input,seed,expected:{data:copy,value,calls}});}
 const members=ids.flatMap(id=>base.teams[id].players).filter(id=>base.players[id]);const plans=['balanced','sniper','playmaker','twoway','intensive','goalie_reflex','goalie_pos','bad',null];
 for(let i=0;i<3600;i++){
  const p=structuredClone(base.players[members[i%members.length]]);p.age=[16,18,19,20,21,22,23,24,25,26,27,28,29,30,32,33,36,41][i%18];p.overall=55+i%40;p.potential=55+(i*7)%43;p.stats.gp=i%45;p.trainingXp=i%130;p.seasonGrowth={shooting:2};
  const plan=plans[Math.floor(i/18)%plans.length];if(plan)p.trainingPlan=plan;else delete p.trainingPlan;
  if(i%13===0){delete p.skills.shooting;delete p.skills.positioning;}if(i%7===0){p.skills.skating=99;p.skills.reflexes=30;}
  add('progress',p,1234+i*17,x=>training.progressPlayerWithTraining(x));if(i<800)add('plan',p,1,x=>({plan:training.getPlayerPlan(x).id,recommend:training.recommendYouthPlan(x)}));
 }
 for(let v=0;v<300;v++){
   const teams={},players={};
   for(const [j,tid] of ids.entries()){
    const t=structuredClone(base.teams[tid]);t.facilities={academy:1+(v+j)%5};t.players=t.players.slice(0,18);teams[tid]=t;
    if(v%6===0)delete t.management;if(v%7===0)t.coaches=[];
    for(const [i,id] of t.players.entries()){
      const p=structuredClone(base.players[id]);p.age=i%5===0?27:17+(i+v)%7;p.overall=65+(i+v)%15;p.potential=65+(i*3+v)%28;p.morale=[35,55,76,91][(i+v)%4];p.trainingXp=[0,80,98,101,195][(i+v)%5];p.injury=(i+v)%13===0?{days:3}:null;p.inVhl=(i+v)%11===0;p.trainingPlan=plans[(i+v+j)%plans.length]??'balanced';players[id]=p;
    }
   }
   const state={teams,players,teamOrder:ids,userTeamId:ids[v%3]};
   add('weekly',state,98765+v*7,s=>{const events=[];training.stepYouthTrainingWeek(s,(p,from,to,skillLabel,planLabel)=>events.push({playerId:p.id,from,to,skillLabel,planLabel}));return events;});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
