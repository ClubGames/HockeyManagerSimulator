import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-draft-'));
try{
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as draft from './src/game/dynasty.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const {draft}=await import(pathToFileURL(file));const cases=[];
 function make(v){
  const order=['user','other','kunlun','third'],teams={},players={},freeAgents=[];
  for(const [j,tid] of order.entries()){
   const t={id:tid,players:[]};teams[tid]=t;const count=[0,10,23,29,30,35,40][(j+v)%7];
   for(let i=0;i<count;i++){const id=`${tid}-${i}`;const inVhl=i>=30||(i%9===0&&v%2===0);players[id]={id,position:i%10===0?'G':i%3===0?'D':'C',inVhl,inLtir:i%11===0&&v%3===0};t.players.push(id);}
  }
  const prospects=[];const n=[0,1,5,8,16,30,40][v%7];
  for(let i=0;i<n;i++){const id=`p${i}`;players[id]={id,name:id,position:['G','D','C','LW'][i%4],overall:58+(i*7+v)%20,potential:72+(i*5+v)%25,country:['Россия','Беларусь','США','Канада'][i%4],teamId:null,contract:{salary:0,years:0}};prospects.push({id,tag:'Тест',grade:'A',potRange:[70,85],school:'Школа'});}
  if(v%13===0&&n>4)delete players.p3;
  const d={rounds:2,pickIndex:v%5===0?7:0,order,prospects,picks:[],completed:v%19===0};return {teams,players,freeAgents,userTeamId:order[v%4],draft:d};
 }
 function add(action,input,extra,fn){const state=structuredClone(input);const value=fn(state)??null;cases.push({action,input,seed:1,...extra,expected:{data:state,value,calls:0}});}
 for(let v=0;v<350;v++){
  const state=make(v);add('draft-current',state,{},s=>draft.currentDraftTeamId(s.draft));
  for(const prospect of [null,'p2','missing'])add('draft-pick',state,{prospect},s=>draft.executeSingleDraftPick(s,s.draft,prospect??undefined));
  add('draft-advance',state,{},s=>draft.advanceAiDraftToUser(s,s.draft));add('draft-auto',state,{},s=>draft.autoCompleteDraft(s,s.draft));add('draft-finalize',state,{},s=>draft.finalizeRemainingDraftProspects(s,s.draft));
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
