import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-season-'));
try {
 const src=readFileSync('src/game/state.ts','utf8');function slice(a,b){const i=src.indexOf(a),j=src.indexOf(b,i);if(i<0||j<0)throw Error('missing '+a);return src.slice(i,j);}
 const code=`import {rankConference,rankAll,roundName,compareTeams} from './src/game/state';
 import {isSkater,isGoalie,isDefense,points,payroll,formatMoney} from './src/game/ratings';
 import {settleBonuses} from './src/game/bonuses';import {evaluateBoard} from './src/game/board';
 export * as game from './src/game/state';export * as roster from './src/game/roster';
 let notices=[];function addNews(_s,type,text,team){notices.push({type,text,team:team??null});}function startOffseason(s){return {marker:'offseason',phase:s.phase};}function checkPromises(_s){return ['Тест обещания'];}
 ${slice('function computeAwards(', 'export function startPlayoffs(')}
 ${slice('export function startPlayoffs(', 'function finishSeason(')}
 ${slice('function finishSeason(', 'export function ensurePlayoffDay(')}
 ${slice('export function ensurePlayoffDay(', '/* ---------------- trades ---------------- */')}
 export function start(s){notices=[];const before=s.schedule.length;startPlayoffs(s);return {notices,outcome:s.schedule.length>before?'Scheduled':'Waiting'};}export function awards(s){return computeAwards(s);}export function finish(s){notices=[];const has=!!s.playoffs.series.find(x=>x.round===3)?.winner;finishSeason(s);return {notices,outcome:has?'Finished':'NoChampion'};}`;
 const file=join(dir,'source.mjs');await build({stdin:{contents:code,resolveDir:resolve('.'),loader:'ts'},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const original=await import(pathToFileURL(file));
 const roster=original.roster.parseRosterText(readFileSync('public/mods/HL_2627/roster.json','utf8'));const base=original.game.createGameState(roster,roster.teams[0].id);const order=[...base.teamOrder.filter(x=>base.teams[x].conference==='Запад').slice(0,4),...base.teamOrder.filter(x=>base.teams[x].conference==='Восток').slice(0,4)];
 const cases=[];
 for(let v=0;v<160;v++){
   const state={phase:'playoffs',day:250,userTeamId:order[v%8],teamOrder:order,teams:{},players:{},league:{season:'2025/26',gamesPerTeam:68},board:{goal:['top10','playoffs','round2','semis'][v%4],text:'Цель',confidence:(v*7)%101},trophies:[],summaries:[]};
   for(const [i,id] of order.entries()){
     const t=structuredClone(base.teams[id]);t.players=t.players.slice(0,9);t.budget=200e6+i*10e6;t.record.points=70+(i+v)%10;t.record.w=20+(i+v)%5;t.record.otw=(i+v)%5;t.record.gf=100+i;t.record.ga=50+i;t.record.capPenaltyPoints=v%5===0?2:0;t.seed=1+i%4;t.seasonGateRevenue=v*100000;t.capFinesTotal=v%4===0?1250000:0;t.facilities={arena:1+i%5};t.coaches=[];state.teams[id]=t;
     for(const [j,pid] of t.players.entries()){
       const p=structuredClone(base.players[pid]);p.teamId=id;p.stats.gp=(j+v)%35;p.stats.goals=(i+j+v)%22;p.stats.assists=(i*2+j+v)%20;p.stats.shotsAgainst=30+(j+v)*7;p.stats.saves=p.stats.shotsAgainst-((i+j)%7);if(p.position==='G'&&v%8===0){p.stats.gp=20;p.stats.shotsAgainst=400;p.stats.saves=49;}p.contract.salary=1000000*(j+1);p.contract.bonuses=(i+j+v)%3===0?[{kind:'cup',target:0,amount:1000000},{kind:'playoffs',target:0,amount:2000000}]:[];state.players[pid]=p;
     }
   }
   if(v<64){const startState=structuredClone(state);startState.phase='season';startState.schedule=[[],[]];startState.day=v%2?1:2;startState.nextGameId=3000;const input=structuredClone(startState);const result=original.start(startState);cases.push({action:'fullstart',state:input,expected:{state:startState,...result}});}
   let aw=original.awards(state);cases.push({action:'awards',state:structuredClone(state),expected:{state:structuredClone(state),notices:[],outcome:null,value:aw}});
   const west=order[0],east=order[4],champ=v%2?west:east;state.playoffs={round:3,champion:null,mvp:null,awards:aw,series:[{id:1,round:0,high:order[0],low:order[1],winner:order[0],wins:[4,2],done:true},{id:2,round:0,high:order[4],low:order[5],winner:order[4],wins:[4,1],done:true},{id:3,round:1,high:order[0],low:order[2],winner:order[0],wins:[4,1],done:true},{id:4,round:1,high:order[4],low:order[6],winner:order[4],wins:[4,0],done:true},{id:5,round:2,high:order[0],low:order[3],winner:order[0],wins:[4,3],done:true},{id:6,round:2,high:order[4],low:order[7],winner:order[4],wins:[4,2],done:true},{id:7,round:3,high:west,low:east,winner:v%10===0?null:champ,wins:v%2?[4,2]:[2,4],done:v%10!==0}]};
   const input=structuredClone(state);const {notices,outcome}=original.finish(state);cases.push({action:'finish',state:input,expected:{state,notices,outcome}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/playoffs/Playoffs.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
