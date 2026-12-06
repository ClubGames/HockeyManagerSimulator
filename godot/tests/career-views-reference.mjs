// Fixture is made by the original career engine, then projected to the fields used by the UI.
import { build } from 'esbuild';
import { readFileSync, writeFileSync } from 'node:fs';
import assert from 'node:assert/strict';
const bundle = await build({ stdin: { contents: `export * as game from './src/game/state.ts'; export * as roster from './src/game/roster.ts'; export * as dates from './src/game/schedule.ts'; export * as medical from './src/game/medical.ts'; export * as chem from './src/game/chemistry.ts'; export * as cap from './src/game/cap.ts';`, resolveDir: process.cwd() }, bundle: true, platform: 'node', format: 'cjs', write: false });
const module = { exports: {} }; new Function('module', 'exports', bundle.outputFiles[0].text)(module, module.exports);
const {game, roster, dates, medical, chem, cap} = module.exports;
const path = 'godot/assets/reference/career-views-smoke.json';
function expected(s) {
  const ps = s.teams[s.userTeamId].players.map(id => s.players[id]).filter(Boolean);
  const sorted = arr => arr.slice().sort((a,b)=>b.overall-a.overall).map(p=>p.id);
  const first = s.schedule.flat().find(g=>g.played && g.result && Number.isInteger(g.result.homeScore) && Number.isInteger(g.result.awayScore));
  const date = (d, regular) => {const x=dates.seasonDateObj(d,regular,s.league.season); return [d,x.getFullYear(),x.getMonth()+1,x.getDate()];};
  const team=s.teams[s.userTeamId];
  const patients=ps.filter(p=>p.injury||p.inLtir).sort((a,b)=>(b.injury?.days??0)-(a.injury?.days??0)).map(p=>p.id);
  const l=team.lineup;
  const lineup=Object.fromEntries(['F','D','pp1','pp2','pk1','pk2','starterG','backupG','u20F','u20D'].map(key=>[key,key==='F'||key==='D'?(l?.[key]??[]).flat():['pp1','pp2','pk1','pk2'].includes(key)?(l?.[key]??[]):[l?.[key]??null]]));
  const chemistry=Object.fromEntries(['F','D'].map(key=>[key,(l?.[key]??[]).map(ids=>{
    const r=key==='F'?chem.calcForwardChemistry(ids,s.players,team.chemGP,team.chemPractice):chem.calcDefenseChemistry(ids,s.players,team.chemGP,team.chemPractice);
    return `Сыгранность ${r.score>0?'+':''}${r.score} · ${r.summary}`;
  })]));
  const name=id=>id?(s.players[id]?.name??id+' · нет данных'):'—';
  const fresh=id=>{const p=s.players[id];return `${name(id)}: свежесть ${chem.goalieFreshness(p)} · ${chem.freshnessTone(chem.goalieFreshness(p)).label}`;};
  const leadership={captain:`Капитан: ${name(team.captainId)}`,assistants:`Ассистенты: ${(team.assistantIds??[]).map(name).join('  ·  ')}`,starterFresh:fresh(l.starterG),backupFresh:fresh(l.backupG)};
  return { lineup, chemistry, leadership, cap:cap.getCapSummary(s,s.userTeamId), facility: medical.ensureFacilities(structuredClone(team)), patients, gate: medical.computeHomeGateRevenue(team.facilities.arena,s.phase==='playoffs',false,50), firstPlayed: {day:first.day,home:first.home,away:first.away,homeScore:first.result.homeScore,awayScore:first.result.awayScore},
    playoffDates: [0,1,2,3,4].map(d=>date(d,2)), players: ps.length, days: s.schedule.length, games: s.schedule.flat().length,
    forwards: sorted(ps.filter(p=>['C','LW','RW'].includes(p.position))),
    farm: sorted(ps.filter(p=>p.inVhl)), youth: ps.filter(p=>p.age<=23).sort((a,b)=>b.potential-a.potential||b.overall-a.overall).map(p=>p.id),
    dates: [0, 12, s.schedule.length - 1].map(d=>date(d,dates.regularSeasonLength(s.schedule))) };
}
if (process.argv.includes('--update')) {
  const s=game.createGameState(roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),'ska');
  game.store.set(s); for(let i=0;i<12;i++) game.simulateDay(true);
  const played=game.snapshot(game.store.get()); game.store.set(null);
  // Keep actual source data without unrelated large match logs and player histories.
  for (const p of Object.values(played.players)) for (const key of Object.keys(p)) if (!['id','name','position','age','number','country','overall','potential','skills','contract','inVhl','stats','history','seasonSplits','injury','inLtir','playingThroughInjury','hand','weight','morale','fatigue'].includes(key)) delete p[key];
  for (const day of played.schedule) for (const g of day) if (g.result) g.result = {homeScore:g.result.homeScore,awayScore:g.result.awayScore,ot:g.result.ot,so:g.result.so};
  for (const t of Object.values(played.teams)) for (const key of Object.keys(t)) if (!['id','name','short','conference','record','players','budget','facilities','seasonGateRevenue','lineup','deadCap','capViolationDays','capViolationGames','capFinesTotal','city','chemGP','chemPractice','captainId','assistantIds','tactics'].includes(key)) delete t[key];
  // Add explicit health cases to an engine-generated career, for deterministic UI coverage.
  const members=played.teams[played.userTeamId].players;
  played.players[members[0]].injury={name:'Тестовая травма',days:22,totalDays:28,severity:'severe',daySustained:10};
  played.players[members[1]].injury=null; played.players[members[1]].inLtir=true;
  played.players[members[2]].injury={name:'Ушиб',days:5,totalDays:7,severity:'minor',daySustained:11};
  const active=played.teams[played.userTeamId];active.deadCap=250_000_000;active.capViolationDays=9;active.capViolationGames=4;active.capFinesTotal=3_000_000;
  played.players[active.lineup.starterG].fatigue=45;played.players[active.lineup.backupG].fatigue=10;
  active.chemGP={};active.chemPractice={};
  for(const [i,line] of [...active.lineup.F,...active.lineup.D].entries()){const k=chem.unitChemKey(line);if(k){active.chemGP[k]=i*2+3;active.chemPractice[k]=i+2;}}
  const state = Object.fromEntries(['userTeamId','league','players','teams','teamOrder','schedule','day','phase'].map(k=>[k,played[k]]));
  writeFileSync(path,JSON.stringify({format:'khl-gm-save',version:2,state,expected:expected(state)})+'\n');
}
if(process.argv.includes('--refresh')) { const f=JSON.parse(readFileSync(path,'utf8'));f.expected=expected(f.state);writeFileSync(path,JSON.stringify(f)+'\n'); }
if(process.argv.includes('--add-lineup') || process.argv.includes('--add-chem')) {
  const f=JSON.parse(readFileSync(path,'utf8'));
  const source=game.createGameState(roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),f.state.userTeamId);
  const t=f.state.teams[f.state.userTeamId],orig=source.teams[f.state.userTeamId];
  t.deadCap=250_000_000;t.capViolationDays=9;t.capViolationGames=4;t.capFinesTotal=3_000_000;
  if(process.argv.includes('--add-lineup'))t.lineup=orig.lineup;
  for(const id of t.players)for(const key of ['hand','weight','morale','fatigue'])if(source.players[id]?.[key]!==undefined)f.state.players[id][key]=source.players[id][key];
  for(const key of ['captainId','assistantIds','tactics'])if(orig[key]!==undefined)t[key]=orig[key];
  f.state.players[t.lineup.starterG].fatigue=45;f.state.players[t.lineup.backupG].fatigue=10;
  t.chemGP={};t.chemPractice={};
  for(const [i,line] of [...t.lineup.F,...t.lineup.D].entries()){const k=chem.unitChemKey(line);if(k){t.chemGP[k]=i*2+3;t.chemPractice[k]=i+2;}}
  f.expected=expected(f.state);writeFileSync(path,JSON.stringify(f)+'\n');
}
const f=JSON.parse(readFileSync(path,'utf8')); assert.deepEqual(f.expected,expected(f.state));
assert(f.state.schedule.flat().some(g=>g.played)); assert(f.expected.players>0);
console.log(`Career views reference: ${f.expected.players} players, ${f.expected.days} days, ${f.expected.games} games`);
