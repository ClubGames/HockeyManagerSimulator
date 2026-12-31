import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-bonuses-'));
try {
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as game from './src/game/state.ts';export * as roster from './src/game/roster.ts';export * as bonus from './src/game/bonuses.ts';export * as board from './src/game/board.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const {game,roster,bonus,board}=await import(pathToFileURL(file));const rosterData=roster.parseRosterText(readFileSync('public/mods/HL_2627/roster.json','utf8'));const base=game.createGameState(rosterData,rosterData.teams[0].id),cases=[];
 for(const raw of [null,{},[],[null,7,'x',{}, {kind:'bad',target:10,amount:50}], [{kind:'goals',target:12.5,amount:100.4},{kind:'goals',target:2,amount:100},{kind:'wins',amount:0},{kind:'points',target:-9,amount:.1},{kind:'cup',target:'a',amount:1e12}], Object.keys(bonus.BONUS_DEFS).map((kind,i)=>({kind,target:i*3,amount:(i+1)*1e6}))])cases.push({action:'sanitize',raw,expected:bonus.sanitizeBonuses(raw)});
 for(let v=0;v<20;v++){
  const state=structuredClone(base),team=state.teams[state.teamOrder[v%24]];state.userTeamId=team.id;state.league.gamesPerTeam=[0,1,20,40,68,100][v%6];
  const ids=team.players;state.playoffs=v%3===0?null:{series:[{round:0,high:team.id,low:'other'},{round:1,high:'other',low:team.id},...(v%2?[{round:2,high:team.id,low:'other'}]:[])],champion:v%4===0?team.id:'other'};
  for(const [i,id] of ids.entries()){
   const p=state.players[id];if(i%7===v%7)p.inVhl=true;p.stats.gp=(i+v)*3;p.stats.goals=(i+v)%36;p.stats.assists=(i*2+v)%35;p.stats.wins=(i+v)%30;p.stats.shutouts=(i+v)%8;p.stats.shotsAgainst=(i+v)*20;p.stats.saves=Math.max(0,p.stats.shotsAgainst-(i+v));
   p.history=[{season:'2022/23',kind:'regular',gp:40,goals:i,assists:v},{season:'2023/24',kind:'playoff',gp:25,goals:7,assists:8},{season:'2023/24',kind:'regular',gp:22,goals:v,assists:i}];
   p.contract.bonuses=Object.keys(bonus.BONUS_DEFS).filter((_,j)=>(i+j+v)%6===0).map((kind,j)=>({kind,target:kind==='svpct'?910:kind==='games'?20:j*5,amount:1e6*(j+1)}));
  }
  team.coaches=[{name:'Тренер',contract:{bonuses:[{kind:'playoffs',target:0,amount:3e6},{kind:'cup',target:0,amount:20e6}]}},{name:'Помощник'}];
  const compact={userTeamId:state.userTeamId,league:{gamesPerTeam:state.league.gamesPerTeam,season:state.league.season},teamOrder:state.teamOrder,playoffs:state.playoffs,teams:{},players:{}};
  for(const tid of state.teamOrder){const t=state.teams[tid];compact.teams[tid]={id:t.id,players:t.players,budget:t.budget,conference:t.conference,record:t.record,seed:t.seed??null,...(tid===team.id?{coaches:t.coaches}:{})};for(const pid of t.players){const p=state.players[pid];compact.players[pid]=tid===team.id?{id:p.id,name:p.name,position:p.position,overall:p.overall,inVhl:p.inVhl??false,stats:p.stats,history:p.history,contract:p.contract}:{id:p.id,position:p.position,overall:p.overall};}}
  for(const kind of Object.keys(bonus.BONUS_DEFS))for(const playerId of [ids[(v*3)%ids.length],ids.find(id=>state.players[id].position==='G'),null]){
   const p=playerId?state.players[playerId]:null,target=kind==='svpct'?[905,910,920,930][v%4]:[0,5,20,35,60][v%5],b={kind,target},teamId=team.id;
   const expected={kinds:bonus.bonusKindsFor(p),targets:bonus.bonusTargets(state,kind),text:bonus.bonusText(b),strength:bonus.strengthFraction(state,teamId),rank:p?bonus.depthRank(state,p,teamId):null,chance:bonus.bonusChance(state,b,teamId,p),earned:bonus.bonusEarned(state,b,teamId,p)};
   cases.push({action:'calculate',state:compact,kind,target,teamId,playerId,gamesPerTeam:state.league.gamesPerTeam,expected});
  }
  for(let j=0;j<16;j++){
   const copy=structuredClone(compact),user=copy.teams[team.id];copy.phase=['season','playoffs','offseason'][j%3];user.record.gp=j%2?7:30;user.seed=j%4?8:12;
   copy.board={goal:['top10','playoffs','round2','semis'][j%4],text:'Цель',confidence:(j*9)%100,last:{season:'2022/23',verdict:'met',text:'ok',bonus:0}};
   const setGoal=j%4===0;if(setGoal)board.setBoardGoal(copy);const boardBefore=structuredClone(copy.board),place=board.confPlaceByPoints(copy),track=board.boardOnTrack(copy);
   const result={place:j%13+1,madePlayoffs:j%2===0,roundsWon:j%4},verdict=board.evaluateBoard(copy,result);
   const input=structuredClone(compact);input.phase=['season','playoffs','offseason'][j%3];input.teams[team.id].record.gp=j%2?7:30;input.teams[team.id].seed=j%4?8:12;input.board={goal:['top10','playoffs','round2','semis'][j%4],text:'Цель',confidence:(j*9)%100,last:{season:'2022/23',verdict:'met',text:'ok',bonus:0}};
   cases.push({action:'board',state:input,setGoal,...result,expected:{boardBefore,place,track,verdict,boardAfter:copy.board}});
  }
  for(const stage of ['regular','playoffs']){const copy=structuredClone(state),result=bonus.settleBonuses(copy,stage);cases.push({action:'settle',state:compact,kind:'goals',target:0,teamId:team.id,playerId:null,stage,expected:{result,budget:copy.teams[team.id].budget}});}
 }
 const path=join(dir,'fixture.json');const json=JSON.stringify(cases);console.log(`Bonus fixtures: ${cases.length} scenarios, ${Math.round(json.length/1e6)} MB`);writeFileSync(path,json);const r=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/bonuses/Bonuses.csproj','--',path],{stdio:'inherit'});if(r.error)throw r.error;process.exitCode=r.status??1;
}finally{rmSync(dir,{recursive:true,force:true})}
