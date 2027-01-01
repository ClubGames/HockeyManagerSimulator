import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-new-season-'));
try{
 const src=readFileSync('src/game/offseason.ts','utf8');const i=src.indexOf('function fillRoster(');if(i<0)throw Error('source marker missing');
 const real=process.argv.includes('--real');
 const code=`${real?"import {ensureTeamManagement} from './src/game/coaching';":""}import {recordSeasonHistory as recordSeasonHistoryOnce,resetSeasonSplits} from './src/game/careerStats';
 import {buildSchedule,eventBreaks,seasonEvents} from './src/game/schedule';import {formatMoney,isDefense,isGoalie,payroll,salaryDemand} from './src/game/ratings';
 import {autoLineup,byOvr,groupOf,lineupConstraintsFor,sanitizeLineup} from './src/game/ai';import {defaultTactics,emptyRecord,emptyStats} from './src/game/defaults';import {maxYears} from './src/game/contracts';
 import {setBoardGoal} from './src/game/board';import {countRosterLegionnaires,isLegionnaire,teamForeignLimit} from './src/game/legionnaires';import {ensureCaptains} from './src/game/chemistry';import {ageScoutingReports} from './src/game/scouting';import {createPreseason} from './src/game/preseason';import {autoCompleteDraft} from './src/game/dynasty';import {isRfaEligibleAge} from './src/game/khlRules';import {toFreeAgency} from './src/game/offseason';import {teamSalaryCap} from './src/game/cap';
 export * as game from './src/game/state';export * as roster from './src/game/roster';let notes=[];function addNews(_s,type,text,team){notes.push({type,text,team:team??null});}function clearTradeCache(){}
 ${real?"":"function ensureTeamManagement(t){t.management.normalizedByTest=true;return t.management;}"}const aiYears=(age)=>1+Math.floor(Math.random()*Math.min(3,maxYears(age)));
 ${src.slice(i)}\nexport function run(s){notes=[];beginNewSeason(s);return notes;}`;
 const file=join(dir,'source.mjs');await build({stdin:{contents:code,resolveDir:resolve('.'),loader:'ts'},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const orig=await import(pathToFileURL(file));
 const roster=orig.roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),base=orig.game.createGameState(roster,roster.teams[0].id),cases=[];
 for(let v=0;v<100;v++){
  const order=base.teamOrder.slice(0,[2,4,6,8][v%4]);const state={teams:{},players:{},teamOrder:order,userTeamId:order[v%order.length],league:{season:v%15===0?'weird':'2025/26',gamesPerTeam:[8,12,20,40][v%4],salaryCap:[100e6,500e6,1e9][v%3],foreignLimit:1+v%5},seasonNumber:1+v%7,freeAgents:[],phase:'offseason',day:202,offseason:{expiring:[],draft:{completed:true}},playoffs:null,board:{goal:'playoffs',text:'Цель',confidence:55},offers:[{id:1}],waivers:[{id:'x'}],rfaOffers:[{id:'y'}],scouting:{knowledge:{a:1,b:15,c:100},assignments:[{id:'x'}]},press:{id:1},schedule:[]};
  for(const [j,id] of order.entries()){
   const t=structuredClone(base.teams[id]);t.players=t.players.slice(0,[12,17,20,22][(j+v)%4]);state.teams[id]=t;
   for(const [k,pid] of t.players.entries()){
    const p=structuredClone(base.players[pid]);p.age=18+(k*3+v+j)%24;p.teamId=id;p.contract.years=(k+v)%3;p.country=(k+v)%4===0?'США':'Россия';p.inVhl=(k+v)%8===0;p.inLtir=(k+v)%21===0;p.injury=(k+v)%17===0?{days:4}:null;p.seasonGrowth={shooting:1};p.talks={count:2};p.stats.gp=(k+v)%10;state.players[pid]=p;
   }
  }
  for(const [k,id] of base.freeAgents.slice(0,12).entries()){const p=structuredClone(base.players[id]);p.teamId=null;p.rightsTeamId=k%4===0?state.userTeamId:null;p.country=k%3?'Россия':'Канада';state.players[id]=p;state.freeAgents.push(id);}
  state.offseason.expiring=state.teams[state.userTeamId].players.filter((_,i)=>i%7===0).slice(0,3);
  if(v%3===0)state.calendarEvents=[{type:'break',title:'Пауза',from:'2025-11-01',to:'2025-11-04',date:'2025-11-01'},{type:'deadline',title:'Дедлайн',from:'2025-12-20',to:'2025-12-20',date:'2025-12-20'}],state.calendarEventsSeason='2025/26';
  const input=structuredClone(state);let x=(v*7919+63)>>>0,calls=0;const old=Math.random;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;calls++;return x/4294967296};let value;try{value=orig.run(state);}finally{Math.random=old;}
  cases.push({action:real?'new-season-real':'new-season',input,seed:v*7919+63,expected:{data:state,value,calls}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
