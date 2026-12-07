import {build} from 'esbuild';import vm from 'node:vm';import assert from 'node:assert/strict';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-trades-'));
try{
 const file=join(dir,'source.mjs');await build({stdin:{contents:`export {createGameState,tradeVerdict} from './src/game/state';export {clearTradeCache} from './src/game/ai';export {setCurrentLeague} from './src/brand';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});
 const original=await import(pathToFileURL(file)),roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));roster.teams=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.gamesPerTeam=8;delete roster.calendarEvents;
 const keep=new Set([...roster.teams.flatMap(t=>t.players),...roster.freeAgents]);roster.players=Object.fromEntries(Object.entries(roster.players).filter(([id])=>keep.has(id)));
 const base=JSON.parse(JSON.stringify(original.createGameState(roster,roster.teams[0].id)));base.preseason.done=true;base.day=base.schedule.findIndex(d=>d.length);const ctx=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/trade-preview.js','utf8'),ctx);const cases=[],statuses=new Set();
 for(let n=0;n<100;n++){
  const state=structuredClone(base),user=state.teams[state.userTeamId],partner=state.teams[roster.teams[1+n%3].id];state.godotSimulationRandom=123456;
  if(n%13===0)state.phase='playoffs';if(n%17===0)user.budget=0;if(n%11===0)state.league.farm='Фарм-лига';
  const give=n%7===0?[]:user.players.slice(n%15,n%15+1+n%3),get=n%9===0?[]:partner.players.slice((n*3)%15,(n*3)%15+1+(n+1)%3),cash=[0,0,10000000,-15000000,200000000][n%5],offer={partner:partner.id,give,get,cash};
  const before=JSON.stringify(state);original.setCurrentLeague(state.league?.name,state.league?.farm);original.clearTradeCache();const old=Math.random;Math.random=()=>{throw Error('unexpected random')};let expected;try{expected=original.tradeVerdict(structuredClone(state),offer.partner,give,get,cash);}finally{Math.random=old;original.clearTradeCache();}
  const result=JSON.parse(ctx.HockeyTradePreview.preview(before,JSON.stringify(offer)));assert.deepEqual(result,expected);assert.equal(JSON.stringify(state),before);statuses.add(result.status);cases.push({state,offer,expected});
 }
 const a=cases[1];for(const offer of [{...a.offer,partner:base.userTeamId},{...a.offer,give:[a.offer.give[0],a.offer.give[0]]},{...a.offer,get:[a.offer.give[0]]},{...a.offer,cash:200000001}])assert.throws(()=>ctx.HockeyTradePreview.preview(JSON.stringify(a.state),JSON.stringify(offer)));
 assert(statuses.has('empty')&&statuses.has('blocked')&&statuses.has('no'));const fixture=join(dir,'cases.json');writeFileSync(fixture,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/trade-preview/TradePreview.csproj','--',fixture],{stdio:'inherit'});if(p.error)throw p.error;if(p.status!==0)process.exitCode=p.status||1;console.log('Trade preview JS parity:',cases.length,'offers;', [...statuses].join(', '),'and invalid input guards passed.');
}finally{rmSync(dir,{recursive:true,force:true});}
