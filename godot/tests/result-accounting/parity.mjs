import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-result-'));
try {
 const src=readFileSync('src/game/state.ts','utf8');function slice(a,b){const from=src.indexOf(a),to=src.indexOf(b,from);if(from<0||to<0)throw Error('source markers missing: '+a);return src.slice(from,to)}
 const code=`import {recordLineupChemistryGP} from './src/game/chemistry';import {getCapSummary,recomputePoints,CAP_GAMES_PER_POINT_DEDUCTION} from './src/game/cap';import {isGoalie,clamp} from './src/game/ratings';import {creditGame} from './src/game/careerStats';import {LG} from './src/brand';import {roundName} from './src/game/state';export * as game from './src/game/state';export * as roster from './src/game/roster';
 ${slice('function applyRecord(', 'function commitResult(')}
 export function apply(state,g,res,farEast,moraleMult,addNews){g.played=true;g.result=res;const P=state.players,H=state.teams[g.home],A=state.teams[g.away],beyond=res.ot||res.so,hw=res.homeScore>res.awayScore;const isFarEastClub=()=>farEast;
 ${slice('  recordLineupChemistryGP(H, H.lineup);','  let homeGate =')}
 ${slice("  if (g.kind === 'regular') {\n    applyRecord",'  recordCoachingResult(H, hw);')}
 const winnerId=hw?g.home:g.away;
 ${slice('  for (const id in res.lines) {','  if (derby && (g.home === U || g.away === U)')}
 ${slice("  if (g.kind === 'playoff' && g.seriesId != null && state.playoffs) {",'  if (g.home === U || g.away === U) {')}
 }`;
 const file=join(dir,'source.mjs');await build({stdin:{contents:code,resolveDir:resolve('.'),loader:'ts'},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const source=await import(pathToFileURL(file));
 const original=source.roster.parseRosterText(readFileSync('public/mods/HL_2627/roster.json','utf8'));const state=source.game.createGameState(original,original.teams[0].id);source.game.store.set(state);for(let i=0;i<12;i++)source.game.simulateDay(true);const played=source.game.store.get();source.game.store.set(null);
 const games=played.schedule.slice(0,12).flat().filter(g=>g.played&&g.result);if(games.length<20)throw Error('source match fixtures missing');const cases=[];
 for(const [i,g0] of games.entries())for(let v=0;v<12;v++){
  const home=structuredClone(played.teams[g0.home]),away=structuredClone(played.teams[g0.away]);const ids=[...new Set([...home.players,...away.players,...Object.keys(g0.result.lines)])];const players=Object.fromEntries(ids.filter(id=>played.players[id]).map(id=>[id,structuredClone(played.players[id])]));
  home.capViolationGames=v%5===0?4:9;away.capViolationGames=v%4===0?4:2;home.deadCap=v%2?100e6:0;away.deadCap=v%3?50e6:0;
  home.chemGP={};away.chemGP={};for(let j=0;j<v+10;j++){home.chemGP[`old${j}|key`]=j;away.chemGP[`old${j}|key`]=20-j;}
  const g={...structuredClone(g0),played:false};delete g.result;g.kind=v%3===0?'playoff':'regular';
  const res=structuredClone(g0.result);res.ot=v%3===1;res.so=v%3===2;if(v%2===0){res.homeScore=4;res.awayScore=2;}else{res.homeScore=1;res.awayScore=3;}
  const goalies=home.players.filter(id=>players[id]?.position==='G');
  if(goalies.length){const id=goalies[v%goalies.length];res.lines[id]??={goals:0,assists:0,plusMinus:0,pim:0,shots:0,minutes:0,shotsAgainst:0,saves:0,goalsAgainst:0};if(!res.homeDressed.includes(id))res.homeDressed.push(id);Object.assign(res.lines[id],{minutes:[0,15,55,60][v%4],shotsAgainst:[20,28,34][v%3],saves:19,goalsAgainst:v%2});}
  for(const [id,p] of Object.entries(players)){p.fatigue=(i+v)%70;p.morale=30+(i*7+v)%70;if((i+v)%11===0)p.injury={days:5};}
  const input={phase:v%3===0?'playoffs':'season',day:[1,6,7,9,60][v%5],userTeamId:home.id,league:{salaryCap:v%4===0?0:1e9},teams:{[home.id]:home,[away.id]:away},players};
  if(g.kind==='playoff'){g.seriesId=1;input.playoffs={series:[{id:1,round:v%4,high:home.id,low:away.id,wins:v%2?[2,3]:[3,1],done:false,winner:null}]};}
  const farEast=v%2===0,derbyMult=[1,1.25,1.5][v%3];const expectedState=structuredClone(input),expectedGame=structuredClone(g),expectedRes=structuredClone(res),notices=[];
  source.apply(expectedState,expectedGame,expectedRes,farEast,derbyMult,(_state,type,text,team)=>notices.push({type,text,team:team??null}));cases.push({state:input,game:g,result:res,farEast,derbyMult,expected:{state:expectedState,game:expectedGame,notices}});
 }
 const path=join(dir,'fixture.json');const json=JSON.stringify(cases);console.log(`Result accounting fixtures: ${cases.length} scenarios, ${Math.round(json.length/1e6)} MB`);writeFileSync(path,json);const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/result-accounting/ResultAccounting.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true})}
