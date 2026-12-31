import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-chem-'));
try {
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as game from './src/game/state.ts';export * as roster from './src/game/roster.ts';export * as chem from './src/game/chemistry.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});
 const {game,roster,chem}=await import(pathToFileURL(file));const original=roster.parseRosterText(readFileSync('public/mods/HL_2627/roster.json','utf8'));const base=game.createGameState(original,original.teams[0].id);const cases=[];
 function emit(team,players,ids,query,v) {
  const road=v%7,tone=[0,47,48,64,65,81,82,100][v%8];const common={team,players,ids,query,road,tone};
  const p=players[query],c=chem;
  const expected={key:c.unitChemKey(ids),forward:c.calcForwardChemistry(ids,players,team.chemGP,team.chemPractice),defense:c.calcDefenseChemistry(ids,players,team.chemGP,team.chemPractice),understanding:c.unitUnderstanding(ids,team.chemGP,team.chemPractice),archetype:p?c.getArchetype(p):null,leader:p?c.leaderScore(p):null,fresh:c.goalieFreshness(p),effective:c.effectiveGoalieOvr(p,road),tone:c.freshnessTone(tone),bonus:c.teamLeadershipBonus(team,players),mentor:c.hasCaptainMentorOnLine(team,players,query),role:c.playerCaptainRole(team,query)};
  cases.push({...common,action:'calculate',expected});
  for(const action of ['record','practice','ensure','assign']){
   const t=structuredClone(team),role=[null,'A','C'][v%3];if(action==='record')c.recordLineupChemistryGP(t,t.lineup);else if(action==='practice')c.practiceLineup(t,players);else if(action==='ensure')c.ensureCaptains(t,players);else c.assignTeamRole(t,players,query,role);
   cases.push({...common,action,role,expected:{chemGP:t.chemGP,chemPractice:t.chemPractice,captainId:t.captainId??null,assistantIds:t.assistantIds}});
  }
 }
 for(let ci=0;ci<24;ci++)for(let v=0;v<20;v++) {
  const team0=base.teams[base.teamOrder[ci]],team={players:team0.players,lineup:structuredClone(team0.lineup),captainId:v%4===0?'missing':v%4===1?null:team0.players[v%team0.players.length],assistantIds:v%3===0?[team0.players[2],team0.players[2],'missing']:[team0.players[3],team0.players[4]],chemGP:{},chemPractice:{}};
  const players=Object.fromEntries(team.players.map(id=>[id,structuredClone(base.players[id])]));
  for(let i=0;i<team.players.length;i++) {const p=players[team.players[i]];p.fatigue=(i*13+v*7)%115;p.playingThroughInjury=(i+v)%9===0;if((i+v)%13===0)p.injury={days:5};if((i+v)%17===0)p.inVhl=true;}
  if(v%4===0)team.lineup.F[0]=[team.players[0],team.players[0],null];
  if(v%4===1)team.lineup.D[0]=[team.players[1],'missing'];
  for(let i=0;i<v+8;i++){team.chemGP['old'+i+'|x']=(i*7)%22;team.chemPractice['old'+i+'|x']=(i*3)%14;}
  const ids=v%6===0?[null,null]:v%6===1?[team.players[0]]:v%6===2?team.lineup.D[v%3]:v%6===3?team.lineup.F[v%4]:v%6===4?[team.players[0],team.players[0]]:[team.players[0],team.players[1],team.players[2],team.players[3]];
  const key=chem.unitChemKey(ids);if(key){team.chemGP[key]=[0,3,4,11,12,25][v%6];team.chemPractice[key]=[0,2,3,6,12,16][v%6];}
  if(v%7===0)team.chemGP=null;if(v%8===0)team.chemPractice=null;if(v%9===0)team.assistantIds=null;
  emit(team,players,ids,v%19===0?'missing':team.players[(v*3)%team.players.length],v);
 }
 // Vary all archetype thresholds, handedness and rounded goalie fatigue.
 for(let v=0;v<180;v++) {
  const team0=base.teams[base.teamOrder[0]],team={players:team0.players,lineup:structuredClone(team0.lineup),captainId:null,assistantIds:[],chemGP:{},chemPractice:{}},players=Object.fromEntries(team.players.map(id=>[id,structuredClone(base.players[id])]));
  const id=team.players[v%team.players.length],p=players[id];p.position=['C','LW','D','G'][v%4];p.skills={shooting:60+v%20,passing:60+(v*3)%20,puckControl:60+(v*7)%20,defense:60+(v*11)%20,checking:60+(v*13)%20,reflexes:60+v%20,positioning:60+(v*3)%20};p.weight=85+v%8;p.age=20+v%12;p.morale=60+v%20;p.fatigue=v%110+.5;p.injury=v%5===0?{days:2}:null;p.playingThroughInjury=v%3===0;
  const ids=v%2?team.lineup.F[0]:team.lineup.D[0];emit(team,players,ids,id,v);
 }
 for(const tactics of [null,{}, {forecheck:'aggressive'}, {style:'cycle',pullGoalie:'never',autoGoalie:false}, {forecheck:null,custom:'preserved'}]){
  const forechecks=Object.fromEntries(Object.entries(chem.FORECHECK_INFO).map(([k,v])=>[k,Object.fromEntries(['shotMult','oppShotMult','penMult','hitMult','xgMult','oppXgMult'].map(x=>[x,v[x]]))]));
  const attacks=Object.fromEntries(Object.entries(chem.ATTACK_STYLE_INFO).map(([k,v])=>[k,{shotMult:v.shotMult,xgMult:v.xgMult}]));
  const pull=Object.fromEntries(Object.entries(chem.PULL_GOALIE_INFO).map(([k,v])=>[k,v.secondsLeft]));
  cases.push({action:'tactics',tactics,expected:{tactics:chem.getTeamTactics({tactics}),forechecks,attacks,pull}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const r=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/chemistry/Chemistry.csproj','--',path],{stdio:'inherit'});if(r.error)throw r.error;process.exitCode=r.status??1;
} finally {rmSync(dir,{recursive:true,force:true})}
