import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-offseason-'));
try{
 const src=readFileSync('src/game/offseason.ts','utf8'),i=src.indexOf('export function startOffseason('),j=src.indexOf('export function letGoUser(',i);if(i<0||j<0)throw Error('missing source marker');
 const code=`import {recordSeasonHistory as recordSeasonHistoryOnce} from './src/game/careerStats';
 import {processVeteranRetirements} from './src/game/dynasty';import {isYouthPlayer,getPlayerPlan,progressPlayerWithTraining,recommendYouthPlan} from './src/game/training';
 import {activeKhlCount,isRfaEligibleAge} from './src/game/khlRules';import {teamForeignLimit,countRosterLegionnaires,isLegionnaire} from './src/game/legionnaires';
 import {teamSalaryCap} from './src/game/cap';
 import {compareTeams} from './src/game/state';import {payroll,salaryDemand} from './src/game/ratings';import {maxYears} from './src/game/contracts';import {LG} from './src/brand';
 export * as roster from './src/game/roster';export * as game from './src/game/state';
 let notes=[];function addNews(_s,type,text,team){notes.push({type,text,team:team??null});}function clearTradeCache(){}
 function ensureCaptains(t,_p){t.testCaptainCalls=(t.testCaptainCalls??0)+1;}
 function toFreeAgency(s,id,rights){const p=s.players[id];if(p.teamId)s.teams[p.teamId].players=s.teams[p.teamId].players.filter(x=>x!==id);p.teamId=null;p.inVhl=false;p.inLtir=false;p.playingThroughInjury=false;p.nmc=false;p.rightsTeamId=rights;p.contract={salary:0,years:0};delete p.tradeFlag;delete p.talks;if(!s.freeAgents.includes(id))s.freeAgents.push(id);}
 function createJuniorDraft(_s,order){return {rounds:2,order,completed:false};}
 const aiYears=(age)=>1+Math.floor(Math.random()*Math.min(3,maxYears(age)));
 ${src.slice(i,j)}
 export function run(s){notes=[];const plan=startOffseason(s);return {plan,notices:notes};}`;
 const file=join(dir,'src.mjs');await build({stdin:{contents:code,resolveDir:resolve('.'),loader:'ts'},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const orig=await import(pathToFileURL(file));
 const raw=orig.roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8'));const base=orig.game.createGameState(raw,raw.teams[0].id),order=base.teamOrder.slice(0,5),cases=[];
 for(let v=0;v<160;v++){
  const state={teams:{},players:{},teamOrder:order,userTeamId:order[v%5],league:{season:'2025/26',salaryCap:[0,100e6,500e6,1e9][v%4],foreignLimit:v%5},freeAgents:[],waivers:[{id:'x'}],rfaOffers:[{id:'y'}],coachTalks:{x:1},hallOfFame:[]};
  for(const [j,id] of order.entries()){
    const t=structuredClone(base.teams[id]);t.players=t.players.slice(0,16);t.coaches=[{role:'head',contract:{years:v%4}}];state.teams[id]=t;
    for(const [k,pid] of t.players.entries()){
     const p=structuredClone(base.players[pid]);p.age=18+(k*3+v+j)%26;p.overall=55+(k*7+v)%40;p.potential=Math.max(p.overall,70+(k*3+v)%25);p.teamId=id;p.contract.years=(k+v)%4;p.contract.salary=5e6*(1+k%5);p.inVhl=(k+v)%6===0;p.inLtir=(k+v)%19===0;p.country=(k+v)%4===0?'США':'Россия';p.talks={count:2};p.tradeFlag='block';p.stats.gp=(k+v)%10;
     if(k%9===0)p.contract.next={salary:12300000,years:2,twoWay:false,bonuses:k%2?[{kind:'goals',target:10,amount:1e6}]:[]};
     if((k+v)%7===0)p.history=[{season:'2023/24',teamId:id,kind:'regular',overall:76,gp:30,goals:10,assists:5,wins:0,shutouts:0}];state.players[pid]=p;
    }
  }
  const input=structuredClone(state);let x=(v*31+19)>>>0,calls=0;const old=Math.random;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;calls++;return x/4294967296};let value;try{value=orig.run(state);}finally{Math.random=old;}
  cases.push({action:'offseason',input,seed:v*31+19,expected:{data:state,value,calls}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
