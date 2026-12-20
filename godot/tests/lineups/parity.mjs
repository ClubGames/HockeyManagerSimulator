import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-lineups-'));
try {
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as game from './src/game/state.ts';export * as roster from './src/game/roster.ts';export * as ai from './src/game/ai.ts';export * as n from './src/game/legionnaires.ts';export * as defs from './src/game/defaults.ts';export * as edit from './src/game/lineupEdit.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const {game,roster,ai,n,defs,edit}=await import(pathToFileURL(file));const cases=[];
 const raw=readFileSync('public/mods/HL_2627/roster.json','utf8'); const original=roster.parseRosterText(raw); const base=game.createGameState(original,original.teams[0].id);
 for(const country of ['',null,'Россия','Беларусь','Казахстан','Армения','КЫРГЫЗСТАН','CAN','Канада','США','Чехия','—'])for(const t of [{id:'barys',city:'',name:''},{id:'x',city:' Минск ',name:'a'},{id:'x',city:'Москва',name:'Драконы Шанхай'},{id:'vyuga',city:'Москва',name:'Выуга'}])cases.push({action:'nationality',country,team:t,leagueLimit:4,expected:{leg:n.isLegionnaire({country}),limit:n.teamForeignLimit(t,4)}});
 for(let ci=0;ci<24;ci++)for(let v=0;v<12;v++) {
  const state=structuredClone(base),team=state.teams[state.teamOrder[ci]];state.userTeamId=v%2?team.id:state.teamOrder[(ci+1)%24];state.phase=v%3===0?'playoffs':'season';
  for(let i=0;i<team.players.length;i++) {
   const p=state.players[team.players[i]];
   if((i+v)%11===0)p.injury={name:'тест',days:(i%6)+1,totalDays:20,severity:'moderate'};
   if((i+v)%13===0)p.playingThroughInjury=true;
   if((i+v)%17===0)p.inLtir=true;
   if((i+v)%19===0)p.inVhl=true;
   if((i+v)%4===0)p.country='Канада';
   if(p.position==='G')p.fatigue=((i+v)%2===0?75:5);
  }
  const subset=Object.fromEntries(team.players.map(id=>[id,state.players[id]]));const ids=team.players;const limit=v%4===0?null:v%4===1?2:5;const excluded=ids.filter((_,i)=>v%5===0&&i%9===0);const opts={foreignLimit:limit,excluded:new Set(excluded),phase:state.phase};
  const lineup=structuredClone(team.lineup);if(v%3===0){lineup.F[0]=[ids[0],ids[0],'missing'];lineup.pp1=[ids[0],ids[0],ids[4],null];lineup.u20F=ids[1];}
  const common={players:subset,ids,options:{foreignLimit:limit,excluded,phase:state.phase},lineup};
  cases.push({...common,action:'auto',expected:ai.autoLineup(ids,subset,opts)});
  cases.push({...common,action:'sanitize',expected:ai.sanitizeLineup(lineup,ids,subset,opts)});
  const special=structuredClone(lineup);Object.assign(special,ai.buildSpecialUnits(special,subset));cases.push({...common,action:'special',expected:special});
  // prepareLineup computes constraints itself, so pass the real source result separately.
  state.teams[team.id].lineup=structuredClone(lineup);state.teams[team.id].tactics={...(team.tactics??{}),autoGoalie:v%4!==0};
  const realOpts=ai.lineupConstraintsFor(state,team.id);const realExcluded=[...realOpts.excluded];const realLimit=realOpts.foreignLimit;
  const saved=Math.random;let calls=0;const random=v%2?.13:.7;Math.random=()=>{calls++;return random};const expected=ai.prepareLineup(state,team.id);Math.random=saved;
  cases.push({...common,action:'prepare',options:{foreignLimit:realLimit,excluded:realExcluded,phase:state.phase},user:state.userTeamId===team.id,autoGoalie:state.teams[team.id].tactics.autoGoalie,random,randomCalls:calls,expected});
 }
 // Sparse squads exercise empty slots, no eligible goalies, and incomplete special teams.
 for(let size=0;size<=20;size++){const t=base.teams[base.teamOrder[0]],ids=t.players.slice(0,size),players=Object.fromEntries(ids.map(id=>[id,base.players[id]]));const lineup=defs.emptyLineup(),opts={foreignLimit:2,excluded:new Set(),phase:'season'},common={players,ids,options:{foreignLimit:2,excluded:[],phase:'season'},lineup};cases.push({...common,action:'auto',expected:ai.autoLineup(ids,players,opts)});cases.push({...common,action:'sanitize',expected:ai.sanitizeLineup(lineup,ids,players,opts)});}
 for(let ci=0;ci<24;ci++)for(let v=0;v<16;v++) {
  const team=base.teams[base.teamOrder[ci]],ids=team.players,players=Object.fromEntries(ids.map(id=>[id,base.players[id]]));
  const original=structuredClone(team.lineup),lineup=structuredClone(original);const query=ids[v%ids.length];
  if(v%3===0) {lineup.F[0][0]=lineup.F[0][1];lineup.pp1=[lineup.F[0][0],lineup.F[0][0],ids[24],null];lineup.u20F=lineup.F[0][0];}
  if(v%3===1) {lineup.F[0][0]=ids[20];lineup.pp1[0]=original.F[0][0];}
  const operation=['dedupe','assign','autoSpecial','dedupe'][v%4],unit=v%2?'pp2':'pk1',index=v%2?3:1,player=v%5===0?null:query,kind=[null,'pp','pk'][v%3],prev=v%2?original:null;
  const result=structuredClone(lineup);
  if(operation==='dedupe')edit.dedupeLineup(result,prev??undefined);else if(operation==='assign')edit.assignSpecial(result,unit,index,player);else edit.autoSpecialTeams(result,players,kind??undefined);
  const expected={lineup:result,spot:edit.evenStrengthSpot(result,query),special:edit.findSpecial(result,'pp',query),dressed:[...edit.dressedSkaters(result)].sort()};
  cases.push({action:'edit',operation,unit,index,player,kind,prev,query,expected,players,ids,options:{foreignLimit:null,excluded:[],phase:'season'},lineup});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/lineups/Lineups.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
} finally {rmSync(dir,{recursive:true,force:true})}
