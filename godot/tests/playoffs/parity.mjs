import {build} from 'esbuild';
import {spawnSync} from 'node:child_process';
import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join,resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-playoffs-'));
try {
 const src=readFileSync('src/game/state.ts','utf8');
 function slice(a,b){const i=src.indexOf(a),j=src.indexOf(b,i);if(i<0||j<0)throw Error('source markers missing: '+a);return src.slice(i,j);}
 // Use the actual original function bodies, isolating effects outside this bracket module.
 const code=`import {rankConference,compareTeams,roundName} from './src/game/state';
 let notes=[];let finished=false;function addNews(_s,type,text,team){notes.push({type,text,team:team??null});}
 function finishSeason(_s){finished=true;}
 ${slice('function buildNextRound(', 'function finishSeason(')}
 ${slice('export function ensurePlayoffDay(', '/* ---------------- trades ---------------- */')}
 export function start(state,awards){
 ${slice("  state.phase = 'playoffs';\n  const series: Series[] = [];", '  const awards = computeAwards(state);')}
 state.playoffs={round:0,series,champion:null,mvp:null,awards};}
 export function record(state,g,winnerId){
 ${slice("  if (g.kind === 'playoff' && g.seriesId != null && state.playoffs) {",'  if (g.home === U || g.away === U) {')}
 }
 export function day(state){notes=[];finished=false;const before=state.schedule.length;ensurePlayoffDay(state);return {notices:notes,outcome:finished?'Finished':state.schedule.length>before?'Scheduled':state.day<state.schedule.length||!state.playoffs||state.playoffs.champion?'Waiting':'GuardLimit'};}
 export function result(state,g,winner){notes=[];record(state,g,winner);return notes;}`;
 const file=join(dir,'source.mjs');await build({stdin:{contents:code,resolveDir:resolve('.'),loader:'ts'},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const original=await import(pathToFileURL(file));
 const cases=[];function add(action,state,extra,run){const input=structuredClone(state);let {notices=[],outcome=null}=run()??{};cases.push({action,state:input,...extra,expected:{state:structuredClone(state),notices,outcome}});}
 // Conferences of different sizes exercise stable ties, reseeding, byes and unequal brackets.
 for(let variant=0;variant<64;variant++){
   const nWest=[2,3,4,5,6,8,10,12][variant%8], nEast=[2,3,4,5,6,8,10,12][Math.floor(variant/8)];
   const teams={},order=[];for(const [conf,n,prefix] of [['Запад',nWest,'w'],['Восток',nEast,'e']])for(let i=0;i<n;i++){
     const id=prefix+i;order.push(id);const z=(i*13+variant*7)%13;teams[id]={id,name:`Клуб ${id}`,conference:conf,record:{points:z%4*10,w:z%3,otw:z%4,gf:z%5,ga:z%3}};
   }
   const state={teamOrder:order,teams,phase:'season',day:2,schedule:[[],[]],nextGameId:1000+variant*100};
   const awards=[{title:'Тест',player:'p',team:'w0',value:'10 очков'}];
   add('start',state,{awards},()=>{original.start(state,structuredClone(awards));});
   let days=0;
   while(days++<50){
     let result;add('day',state,{},()=>{result=original.day(state);return result;});
     if(result.outcome==='Finished')break;
     if(result.outcome!=='Scheduled')throw Error('unexpected '+result.outcome);
     const games=state.schedule.at(-1);
     for(const game of games){const winner=((game.id+variant+days)%3===0)?game.away:game.home;
       add('result',state,{game:structuredClone(game),winner},()=>({notices:original.result(state,game,winner)}));
     }
     // Verify a repeated ensure call cannot add another day before advancing state.day.
     add('day',state,{},()=>original.day(state));
     state.day++;
   }
   if(days>=50)throw Error('tournament stalled');
   const champion=state.playoffs.series.find(s=>s.round===3).winner;if(!champion)throw Error('no winner');
   state.playoffs.champion=champion;add('day',state,{},()=>original.day(state));
 }
 // Missing series, regular games and already completed series match the source behaviour.
 const edge={teamOrder:['w','e'],teams:{w:{id:'w',name:'West',conference:'Запад',record:{points:1,w:0,otw:0,gf:0,ga:0}},e:{id:'e',name:'East',conference:'Восток',record:{points:1,w:0,otw:0,gf:0,ga:0}}},schedule:[],day:0,nextGameId:10,playoffs:{round:3,champion:null,series:[{id:1,round:3,conf:'Финал',high:'w',low:'e',wins:[4,0],games:[],done:true,winner:'w'}]}};
 for(const g of [{kind:'regular',seriesId:1},{kind:'playoff',seriesId:99},{kind:'playoff'},{kind:'playoff',seriesId:1}])add('result',edge,{game:g,winner:'w'},()=>({notices:original.result(edge,g,'w')}));
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/playoffs/Playoffs.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
} finally {rmSync(dir,{recursive:true,force:true});}
