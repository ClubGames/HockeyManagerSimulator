import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-simulation-'));
try{
 const file=join(dir,'original.mjs');await build({stdin:{contents:`export * as game from './src/game/state';export * as off from './src/game/offseason';export * as edit from './src/game/lineupEdit';export {clearTradeCache} from './src/game/ai';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent',plugins:[{name:'news-id',setup(b){b.onLoad({filter:/[\\/]src[\\/]game[\\/]state\.ts$/},args=>({loader:'ts',contents:readFileSync(args.path,'utf8')+'\nexport function __godotSetNewsId(id: number) { newsId = id; }\n'}));}}]});
 const {game,off,edit,clearTradeCache}=await import(pathToFileURL(file));const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));const chosen=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.teams=chosen;roster.gamesPerTeam=8;delete roster.calendarEvents;const state=game.createGameState(roster,chosen[0].id);state.preseason.done=true;const first=state.schedule.findIndex(day=>day.length>0);state.day=first;
 const cases=[];for(let v=0;v<3;v++){
  const input=structuredClone(state);if(v===1){input.userTeamId=chosen[2].id;input.preseason.done=false;}if(v===2){input.day=0;input.news=[];}
  let x=(v*1151+427)>>>0;const old=Math.random,now=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296};Date.now=()=>1700000000000;let output;
  try{const s=structuredClone(input);game.__godotSetNewsId(Math.max(0,...s.news.map(n=>n.id))+1);game.store.set(s);const userPlayed=game.simulateDay(true);output={state:game.store.get(),randomState:x,userPlayed};game.store.set(null);}finally{Math.random=old;Date.now=now;}
  cases.push({input,action:'day',seed:v*1151+427,now:1700000000000,expected:output});
 }
 // Management actions are compared with the corresponding unwrapped original functions.
 const own=state.teams[state.userTeamId].players.map(id=>state.players[id]);const farm=own.find(p=>p.inVhl), skater=own.find(p=>p.position!=='G'&&!p.inVhl), youth=own.find(p=>p.age<=23&&p.position!=='G'), fa=state.players[state.freeAgents[0]], rival=chosen[1];
 const actions=[
  ['autoLineup',{},()=>{game.autoFillLineup();return 'Звенья подобраны автоматически.'}],
  ['swapGoalies',{},()=>{game.swapStarterBackup();return 'Вратари поменялись местами.'}],
  ['role',{id:skater.id,role:'C'},a=>{game.setTeamRole(a.id,a.role);return 'Роль игрока обновлена.'}],
  ['tactics',{forecheck:'aggressive',style:'cycle',pullGoalie:'early'},a=>{game.setUserTactics(a);return 'Тактика обновлена.'}],
  ['focus',{focus:'attack'},a=>game.setUserTeamFocus(a.focus)??'План подготовки обновлён.'],
  ['training',{id:youth.id,plan:'sniper'},a=>{game.setTrainingPlan(a.id,a.plan);return 'План развития обновлён.'}],
  ['week',{days:['recovery','attack','attack','special','skills','chemistry','balanced']},a=>game.setUserTrainingWeek(a.days)??'Недельный цикл сохранён.'],
  ['week',{days:null},a=>game.setUserTrainingWeek(a.days)??'Недельный цикл выключен.'],
  ['prepare',{id:state.schedule.flat().find(g=>!g.played&&(g.home===state.userTeamId||g.away===state.userTeamId)).id,plan:'pressure'},a=>game.prepareUserOpponent(a.id,a.plan)??'План подготовки к сопернику сохранён.'],
  ['checkpoint',{},()=>game.markUserDecision()??'Решение отмечено.'],
  ['trainingAuto',{},()=>{game.autoAssignYouthPlans();return 'Планы молодых игроков подобраны автоматически.'}],
  ['farm',{id:skater.id},a=>game.sendToVhlOrWaivers(a.id)??'Решение по фарм-клубу принято.'],
  ['recall',{id:farm.id},a=>game.recallFromVhl(a.id)??'Игрок вызван из фарм-клуба.'],
  ['ltir',{id:skater.id},a=>game.placePlayerInLtir(a.id)??'Игрок переведён в ДСБТ.'],
  ['release',{id:skater.id},a=>game.releasePlayer(a.id)??'Контракт расторгнут.'],
  ['upgrade',{key:'academy'},a=>game.upgradeClubFacility(a.key)??'Отдел модернизирован.'],
  ['contract',{id:fa.id,salary:40000000,years:2,nmc:false,twoWay:false},a=>{const r=game.offerContract(a.id,a.salary,a.years,a.nmc,a.twoWay);return r.text+(r.counter?` Предложение игрока: ${Math.round(r.counter/100000)/10} млн.`:'')+` Попыток: ${r.left}.`;}],
  ['trade',{partner:rival.id,give:skater.id,get:rival.players[0]},a=>game.proposeTrade(a.partner,[a.give],[a.get],0).reason],
  ['trade',{partner:rival.id,give:[skater.id,own[1].id],get:[rival.players[0]],cash:5000000},a=>game.proposeTrade(a.partner,a.give,a.get,a.cash).reason],
  ['contract',{id:fa.id,salary:40000000,years:2,nmc:false,twoWay:false,signing:1000000,bonuses:[{kind:'playoffs',target:0,amount:1000000}]},a=>{const r=game.offerContract(a.id,a.salary,a.years,a.nmc,a.twoWay,{signingBonus:a.signing,bonuses:a.bonuses});return r.text+(r.counter?` Предложение игрока: ${Math.round(r.counter/100000)/10} млн.`:'')+` Попыток: ${r.left}.`}],
  ['coachPitch',{id:state.coachMarket[0].id,pitch:'authority',years:2},a=>game.pitchToCoach(a.id,a.pitch,a.years).text],
  ['tradeFlag',{id:skater.id,flag:'block'},a=>{game.setTradeFlag(a.id,a.flag);return 'Статус обмена обновлён.'}],
  ['shop',{},()=>game.shopTradeBlockNow().text],
  ['pitch',{id:fa.id,pitch:'ambition'},a=>game.pitchToPlayer(a.id,a.pitch).text],
  ['meeting',{kind:'support'},a=>game.holdTeamMeeting(a.kind)??'Решение принято.'],
  ['scout',{kind:'player',target:rival.players[0]},a=>game.assignUserScout(a.kind,a.target)??'Задание скауту выдано.'],
  ['scoutCancel',{kind:'player',target:rival.players[0]},a=>{game.cancelUserScout(a.kind,a.target);return 'Задание скаута отменено.'}],
  ['coachOffer',{id:state.coachMarket[0].id,role:'head',salary:20000000,years:2},a=>{const r=game.offerCoachContract(a.id,a.role,{salary:a.salary,years:a.years,signingBonus:0,bonuses:[]});return r.text+` Попыток: ${r.left}.`}],
  ['coachFire',{role:'assistant'},a=>game.fireUserCoach(a.role)??'Тренер уволен.'],
  ['specialAuto',{kind:'all'},()=>{const s=game.store.get(),L=edit.cloneLineup(s.teams[s.userTeamId].lineup);edit.autoSpecialTeams(L,s.players);game.setUserLineup(L);return 'Спецбригады подобраны автоматически.'}],
  ['lineupSlot',{slot:'F',row:0,col:0,id:state.teams[state.userTeamId].lineup.F[1][0]},a=>{const s=game.store.get(),before=s.teams[s.userTeamId].lineup,L=edit.cloneLineup(before),cur=L.F[0][0];for(const group of [L.F,L.D])for(const line of group)for(let i=0;i<line.length;i++)if(line[i]===a.id)line[i]=cur;for(const k of ['starterG','backupG','u20F','u20D'])if(L[k]===a.id)L[k]=cur;L.F[0][0]=a.id;edit.dedupeLineup(L,before);game.setUserLineup(L);return 'Звенья обновлены.'}],
  ['lineupSlot',{slot:'pp1',row:0,col:0,id:state.teams[state.userTeamId].lineup.F[1][0]},a=>{const s=game.store.get(),before=s.teams[s.userTeamId].lineup,L=edit.cloneLineup(before);edit.assignSpecial(L,'pp1',0,a.id);edit.dedupeLineup(L,before);game.setUserLineup(L);return 'Звенья обновлены.'}],
 ];
 for(const [j,[action,args,fn]] of actions.entries()){
  const input=structuredClone(state);let seed=(3281+j)>>>0;const old=Math.random,now=Date.now;Math.random=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296};Date.now=()=>1700000000000;
  let expected;try{clearTradeCache();game.__godotSetNewsId(Math.max(0,...input.news.map(n=>n.id))+1);game.store.set(structuredClone(input));const message=fn(args);expected={state:game.store.get(),randomState:seed,userPlayed:false,message};game.store.set(null);}finally{Math.random=old;Date.now=now;clearTradeCache();}
  cases.push({input,action,args,seed:3281+j,now:1700000000000,expected});
 }
 // Real press and room decisions, and playing preseason before the regular schedule.
 for(const [action,args,make,fn] of [
  ['preseason',{mode:'youth'},s=>{s.day=0;s.preseason.done=false;},a=>game.playPreseason(a.mode)??'Предсезонный тур сейчас недоступен.'],
  ['press',{option:'yes'},s=>{s.press={id:91,day:s.day,gameId:1,topic:'Тема',question:'Вопрос?',options:[{id:'yes',text:'Да',effects:{morale:1,board:2,fans:1}}]};},a=>{game.answerPress(a.option);return 'Ответ на пресс-конференции сохранён.'}],
  ['room',{id:91,option:'yes'},s=>{s.roomEvents=[{id:91,key:'test',day:s.day,expires:s.day+2,kind:'team',title:'Вопрос',text:'Решение',playerIds:[],options:[{id:'yes',text:'Да',effects:{morale:1,board:0,fans:0}}],fallback:'yes'}];},a=>{game.answerRoomEvent(a.id,a.option);return 'Решение в раздевалке сохранено.'}],
  ['offer',{id:71,accept:false},s=>{s.offers=[{id:71,from:rival.id,give:[rival.players[0]],get:[skater.id],day:s.day,expires:s.day+2}];},a=>game.respondOffer(a.id,a.accept)??'Предложение отклонено.'],
  ['rfa',{id:72,match:false},s=>{s.rfaOffers=[{id:72,playerId:fa.id,fromTeamId:rival.id,rightsTeamId:s.userTeamId,salary:20000000,years:2,compensation:10000000,day:s.day}];},a=>game.respondRfaOfferSheet(a.id,a.match)??'Игрок отпущен за компенсацию.'],
  ['claim',{id:rival.players[0]},s=>{s.waivers=[{playerId:rival.players[0],fromTeamId:rival.id,postedDay:s.day,expiresDay:s.day+2}];},a=>game.claimFromWaivers(a.id)??'Игрок забран с драфта отказов.'],
  ['toGame',{},s=>{s.day=0;},()=>({userGame:'Следующий матч вашей команды готов.',offseason:'Сезон завершён.',stalled:'Симуляция остановлена.',inbox:'Появилась новая задача во входящих.'})[game.simulateToNextUserGame(true)]],
  ['days',{},s=>{},()=>{const r=game.simulateDays(5,true);return `Симулировано дней: ${r.days}. ${r.stop === 'inbox' ? 'Появилась новая задача во входящих.' : 'Симуляция завершена.'}`}],
 ]){
  const input=structuredClone(state);make(input);let x=901;const random=Math.random,time=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296};Date.now=()=>1700000000000;
  try{clearTradeCache();game.__godotSetNewsId(Math.max(0,...input.news.map(n=>n.id))+1);game.store.set(structuredClone(input));const message=fn(args),expected={state:game.store.get(),randomState:x,userPlayed:false,message};game.store.set(null);cases.push({input,action,args,seed:901,now:1700000000000,expected});}finally{Math.random=random;Date.now=time;clearTradeCache();}
 }
 // A low extension must spend negotiation attempts even though the player refuses.
 let rejected;
 for(const player of own.filter(p=>p.position!=='G'&&p.age<34)) {
  const input=structuredClone(state); input.players[player.id].contract.years=1; delete input.players[player.id].contract.next;
  input.league.salaryCap=10000000000; input.teams[input.userTeamId].budget=10000000000;
  const args={id:player.id,salary:100000,years:1,nmc:false,twoWay:false}; let seed=8091;const random=Math.random,time=Date.now;
  Math.random=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296};Date.now=()=>1700000000000;
  try{clearTradeCache();game.__godotSetNewsId(Math.max(0,...input.news.map(n=>n.id))+1);game.store.set(structuredClone(input));const r=game.offerContract(args.id,args.salary,args.years,false,false);const result=game.store.get();game.store.set(null);
   if(!r.ok&&result.players[player.id].talks){const message=r.text+(r.counter?` Предложение игрока: ${Math.round(r.counter/100000)/10} млн.`:'')+` Попыток: ${r.left}.`; rejected={input,action:'contract',args,seed:8091,now:1700000000000,expected:{state:result,randomState:seed,userPlayed:false,message},rejected:true};break;}
  }finally{Math.random=random;Date.now=time;clearTradeCache();}
 }
 if(!rejected)throw new Error('Expected a rejected offer that changes negotiation attempts');cases.push(rejected);
 // A full-size 24-club match day checks the shipped roster and real daily workload.
 const fullRoster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 const full=game.createGameState(fullRoster,fullRoster.teams[0].id);full.preseason.done=true;full.day=full.schedule.reduce((best,day,i)=>day.length>full.schedule[best].length?i:best,0);
 const fullInput=structuredClone(full);let fullSeed=1234567;const oldRandom=Math.random,oldTime=Date.now;
 Math.random=()=>{fullSeed=(Math.imul(fullSeed,1664525)+1013904223)>>>0;return fullSeed/4294967296};Date.now=()=>1700000000000;let fullOutput;
 try{clearTradeCache();game.__godotSetNewsId(Math.max(0,...full.news.map(n=>n.id))+1);game.store.set(full);const userPlayed=game.simulateDay(true);fullOutput={state:game.store.get(),randomState:fullSeed,userPlayed};game.store.set(null);}finally{Math.random=oldRandom;Date.now=oldTime;clearTradeCache();}
 console.log(`Full built-in league day: ${fullInput.schedule[fullInput.day].length} games.`);cases.push({input:fullInput,action:'day',seed:1234567,now:1700000000000,expected:fullOutput});
 // A complete short league: regular games, full best-of-seven playoffs, offseason and a new season.
 const shortRoster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));
 shortRoster.teams=[shortRoster.teams[0],shortRoster.teams[1],shortRoster.teams[12],shortRoster.teams[13]];shortRoster.gamesPerTeam=2;delete shortRoster.calendarEvents;
 const keep=new Set([...shortRoster.teams.flatMap(t=>t.players),...shortRoster.freeAgents]);shortRoster.players=Object.fromEntries(Object.entries(shortRoster.players).filter(([id])=>keep.has(id)));
 const initial=game.createGameState(shortRoster,shortRoster.teams[0].id);initial.preseason.done=true;const input=structuredClone(initial);let seed=191919,days=0,old=Math.random,clock=Date.now;
 Math.random=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296};Date.now=()=>1700000000000;
 let output,offseason;try{
  clearTradeCache();game.__godotSetNewsId(Math.max(0,...input.news.map(n=>n.id))+1);game.store.set(structuredClone(input));
  while(game.store.get().phase!=='offseason' && days<100){game.simulateDay(true);game.store.set(game.snapshot(game.store.get()));days++;}
  if(game.store.get().phase!=='offseason')throw Error('Cycle did not reach offseason');
  offseason=structuredClone(game.store.get());
  game.store.update(s=>off.beginNewSeason(s));output={state:game.store.get(),randomState:seed,userPlayed:false};game.store.set(null);
 }finally{Math.random=old;Date.now=clock;clearTradeCache();}
 console.log(`Reference cycle reached season two after ${days} days.`);cases.push({input,action:'cycle',seed:191919,now:1700000000000,expected:output});
 // Compare draft picks and qualifying offers against the original in a real generated offseason.
 const prospect=offseason.offseason?.draft?.prospects?.[0];
 if(!prospect)throw Error('Offseason draft fixture missing');
 for(const [action,args,fn] of [
  ['draft',{id:prospect.id},a=>{const name=game.pickJuniorProspect(a.id);return name?`Выбран игрок: ${name}.`:'Выбор не состоялся.';}],
  ['draftAuto',{},()=>{game.finishJuniorDraftAuto();return 'Оставшиеся выборы выполнены автоматически.';}],
  ['qualify',{id:offseason.teams[offseason.userTeamId].players[0]},a=>game.tenderQualifyingOffer(a.id)??'Квалификационное предложение отправлено.'],
 ]){
  let x=707;const random=Math.random,time=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296};Date.now=()=>1700000000000;
  try{clearTradeCache();game.__godotSetNewsId(Math.max(0,...offseason.news.map(n=>n.id))+1);game.store.set(structuredClone(offseason));const message=fn(args);const expected={state:game.store.get(),randomState:x,userPlayed:false,message};game.store.set(null);cases.push({input:offseason,action,args,seed:707,now:1700000000000,expected});}finally{Math.random=random;Date.now=time;clearTradeCache();}
 }
 for(const args of [
  {slot:'F',row:0,col:0,id:rival.players[0]},
  {slot:'F',row:0,col:0,id:own.find(p=>p.position==='G').id},
  {slot:'pp1',row:0,col:0,id:farm.id},
  {slot:'F',row:99,col:0,id:null},
 ])cases.push({input:state,action:'lineupSlot',args,seed:112,now:1700000000000,invalid:true});
 // End-to-end managed career: execute and persist decisions throughout a full season.
 const managedInput=structuredClone(input);managedInput.day=0;managedInput.preseason.done=false;
 const steps=[];let mx=393939;const savedRandom=Math.random,savedClock=Date.now;Math.random=()=>{mx=(Math.imul(mx,1664525)+1013904223)>>>0;return mx/4294967296};Date.now=()=>1700000000000;let managedExpected,pressCount=0,roomCount=0;
 try {
  game.store.set(structuredClone(managedInput));
  const step=(action,args,fn)=>{const s=game.store.get();clearTradeCache();game.__godotSetNewsId(Math.max(0,...s.news.map(n=>n.id))+1);fn();game.store.set(game.snapshot(game.store.get()));steps.push({action,args});};
  step('preseason',{mode:'youth'},()=>game.playPreseason('youth'));
  step('autoLineup',{},()=>game.autoFillLineup());
  const U=game.store.get().teams[game.store.get().userTeamId],id=U.lineup.F[1][0];
  step('lineupSlot',{slot:'F',row:0,col:0,id},()=>{const s=game.store.get(),before=s.teams[s.userTeamId].lineup,L=edit.cloneLineup(before),cur=L.F[0][0];for(const group of [L.F,L.D])for(const line of group)for(let i=0;i<line.length;i++)if(line[i]===id)line[i]=cur;for(const k of ['starterG','backupG','u20F','u20D'])if(L[k]===id)L[k]=cur;L.F[0][0]=id;edit.dedupeLineup(L,before);game.setUserLineup(L);});
  step('tactics',{forecheck:'trap',style:'shoot',pullGoalie:'normal'},()=>game.setUserTactics({forecheck:'trap',style:'shoot',pullGoalie:'normal'}));
  step('week',{days:['recovery','attack','attack','special','skills','chemistry','balanced']},()=>game.setUserTrainingWeek(['recovery','attack','attack','special','skills','chemistry','balanced']));
  const next=game.store.get().schedule.flat().find(g=>!g.played&&(g.home===game.store.get().userTeamId||g.away===game.store.get().userTeamId));
  step('prepare',{id:next.id,plan:'pressure'},()=>game.prepareUserOpponent(next.id,'pressure'));
  step('checkpoint',{},()=>game.markUserDecision());
  step('specialAuto',{kind:'all'},()=>{const s=game.store.get(),L=edit.cloneLineup(s.teams[s.userTeamId].lineup);edit.autoSpecialTeams(L,s.players);game.setUserLineup(L);});
  let days=0;
  while(game.store.get().phase!=='offseason'&&days++<100){
   while(game.store.get().press){const opt=game.store.get().press.options[0].id;step('press',{option:opt},()=>game.answerPress(opt));pressCount++;}
   for(const event of [...(game.store.get().roomEvents??[])]){const opt=event.options[0].id;step('room',{id:event.id,option:opt},()=>game.answerRoomEvent(event.id,opt));roomCount++;}
   step('day',{},()=>game.simulateDay(true));
  }
  if(game.store.get().phase!=='offseason'||!pressCount)throw Error('Managed season did not finish or generate a press conference');
  const pr=game.store.get().offseason.draft.prospects[0];step('draft',{id:pr.id},()=>game.pickJuniorProspect(pr.id));
  step('draftAuto',{},()=>game.finishJuniorDraftAuto());
  step('nextSeason',{},()=>game.store.update(s=>off.beginNewSeason(s)));
  managedExpected={state:game.store.get(),randomState:mx,userPlayed:false};game.store.set(null);
 } finally {Math.random=savedRandom;Date.now=savedClock;clearTradeCache();}
 console.log(`Managed career: ${steps.length} persisted steps, ${pressCount} press answers, ${roomCount} room decisions.`);
 cases.push({input:managedInput,action:'managedCycle',steps,seed:393939,now:1700000000000,expected:managedExpected});
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/career-simulation/CareerSimulation.csproj','--',path],{stdio:'inherit',timeout:600000});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
