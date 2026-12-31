import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-cap-'));
try {
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as game from './src/game/state.ts';export * as roster from './src/game/roster.ts';export * as cap from './src/game/cap.ts';export * as ai from './src/game/ai.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const {game,roster,cap,ai}=await import(pathToFileURL(file));const original=roster.parseRosterText(readFileSync('public/mods/HL_2627/roster.json','utf8'));const base=game.createGameState(original,original.teams[0].id);const cases=[];
 for(let ci=0;ci<24;ci++)for(let v=0;v<36;v++){
  const state=structuredClone(base),team=state.teams[state.teamOrder[ci]];state.phase=['season','playoffs','offseason'][v%3];state.day=[0,6,7,8,100,200][v%6];state.userTeamId=v%2?team.id:state.teamOrder[(ci+1)%24];state.league.foreignLimit=v%8;state.league.salaryCap=[0,200e6,700e6,950e6,2e9,5e9][Math.floor(v/3)%6];
  team.deadCap=v%4*45e6;team.capViolationDays=v%13;team.capViolationGames=v%17;team.record.capPenaltyPoints=v%5*2;team.capFinesTotal=v*500000;team.tactics={...(team.tactics??{}),autoGoalie:v%4!==0};
  team.players.forEach((id,i)=>{const p=state.players[id];p.contract.salary=[0,10e6,35e6,70e6,110e6][(i+v)%5];p.contract.years=(i+v)%4;if((i+v)%9===0)p.inVhl=true;if((i+v)%11===0)p.inLtir=true;if((i+v)%7===0){p.injury={days:(i+v)%8+1};p.playingThroughInjury=true}if((i+v)%6===0)p.country='Канада';if(p.position==='G')p.fatigue=(i%2)*70;});
  if(v%6===0)team.lineup.F[0]=[team.players[0],team.players[0],null];
  const players=Object.fromEntries(team.players.map(id=>[id,state.players[id]]));const summary=cap.getCapSummary(state,team.id);const opts=ai.lineupConstraintsFor(state,team.id);const foreignLimit=opts.foreignLimit,excluded=[...opts.excluded].sort();
  const orig=Math.random;let randomCalls=0;const random=v%4===0?.13:.7;Math.random=()=>{randomCalls++;return random};const before=structuredClone(team);const prepared=ai.prepareLineup(state,team.id);Math.random=orig;
  cases.push({team:before,players,phase:state.phase,day:state.day,cap:state.league.salaryCap,foreignLimit:state.league.foreignLimit,user:team.id===state.userTeamId,autoGoalie:before.tactics.autoGoalie,random,expected:{summary,foreignLimit,excluded,prepared,randomCalls}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const r=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/cap-management/CapManagement.csproj','--',path],{stdio:'inherit'});if(r.error)throw r.error;process.exitCode=r.status??1;
}finally{rmSync(dir,{recursive:true,force:true})}
