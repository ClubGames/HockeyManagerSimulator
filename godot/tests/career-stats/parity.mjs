import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-careerstats-'));
try{
 const bundle=join(dir,'s.mjs');await build({stdin:{contents:`export * as stats from './src/game/careerStats.ts';export * as game from './src/game/state.ts';export * as roster from './src/game/roster.ts';export * as defaults from './src/game/defaults.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:bundle,logLevel:'silent'});
 const {stats,game,roster,defaults}=await import(pathToFileURL(bundle));
 const cases=[];
 function add(state,action,credit) {
  const input=structuredClone(state), current=structuredClone(state);
  if(action==='ensure')stats.ensureSeasonSplits(current);if(action==='record')stats.recordSeasonHistory(current);if(action==='reset')stats.resetSeasonSplits(current);
  if(action==='credit')stats.creditGame(current.players[credit.id],credit.teamId,credit.kind,credit);
  const players=Object.fromEntries(Object.entries(current.players).map(([id,p])=>{const rows=stats.careerRows(current,p);return[id,{stats:p.stats,seasonSplits:p.seasonSplits??null,history:p.history,rows,sum:stats.sumRows(rows),past:stats.pastSeasonTotals(p),clubs:stats.careerClubs(current,p)}]}));
  cases.push({state:input,action,credit,expected:{splitsSeason:current.splitsSeason??null,players}});
 }
 const s=game.createGameState(roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),'ska');game.store.set(s);for(let i=0;i<12;i++)game.simulateDay(true);const real=structuredClone(game.store.get());game.store.set(null);
 // Retain a few real players and games but preserve all data used by reconstruction.
 const chosen=Object.keys(real.players).filter(id=>real.players[id].teamId==='ska').slice(0,30);
 real.players=Object.fromEntries(chosen.map(id=>[id,real.players[id]]));
 for(const p of Object.values(real.players)) delete p.seasonSplits;delete real.splitsSeason;
 add(real,'ensure');add(real,'record');add(real,'reset');
 const zero=()=>defaults.emptyStats();
 function base(){return {league:{season:'2026/27'},phase:'playoffs',players:{p:{id:'p',position:'C',overall:80,teamId:'b',stats:{...zero(),gp:9,goals:4,assists:5,shots:33,plusMinus:-3},history:[]},g:{id:'g',position:'G',overall:82,teamId:'a',stats:{...zero(),gp:7,wins:4,losses:1,otl:2,shutouts:2,saves:190,shotsAgainst:200,minutes:440},history:[]}},schedule:[]}}
 const result=(homeScore,awayScore,ot=false,so=false)=>({homeScore,awayScore,ot,so,homeDressed:['p','g'],awayDressed:['p'],homeGoalie:'g',awayGoalie:null,homeStats:{shots:29},awayStats:{shots:30},scorers:[{scorer:'p',team:'a',assists:['g']}]});
 for(let t=0;t<80;t++) {
  const st=base();st.phase=t%2?'season':'playoffs';
  for(let i=0;i<t%11;i++)st.schedule.push([{home:'a',away:'b',played:true,kind:i%3?'regular':'playoff',result:result(i%3?3:0,i%3?1:2,i%2===0,i%5===0)}]);
  if(t%4===0)st.players.p.history=[{season:'2026/27',teamId:'a',overall:77,gp:9,goals:4,assists:5,wins:0,shutouts:0}];
  if(t%7===0)st.players.g.history=[{season:'2026/27',kind:'regular',teamId:'a',overall:82,gp:7,goals:0,assists:0,wins:4,shutouts:2}];
  if(t%6===0) st.players.p.seasonSplits=[{...zero(),teamId:'a',kind:'playoff',gp:2,goals:1},{...zero(),teamId:'b',kind:'regular',gp:7,goals:3,assists:5}];
  if(t%10===0) st.players.g.history.unshift({season:'2024/25',kind:'regular',teamId:'a',overall:76,gp:5,goals:0,assists:0,wins:2,shutouts:1});
  if(t%9===0)st.splitsSeason='2026/27';
  add(st,'ensure');add(st,'record');add(st,'reset');
  const goalie=t%2===0;const line={goals:t%3,assists:t%4,plusMinus:-1,pim:2,shots:4,minutes:goalie?60:0,saves:goalie?27:0,shotsAgainst:goalie?27:0,goalsAgainst:t%3};
  add(st,'credit',{id:goalie?'g':'p',teamId:t%2?'b':'a',kind:t%3?'regular':'playoff',line,goalie,won:t%3!==0,beyond:t%4===0});
 }
 const file=join(dir,'fixture.json');writeFileSync(file,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/career-stats/CareerStats.csproj','--',file],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true})}
