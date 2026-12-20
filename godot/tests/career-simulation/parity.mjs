import vm from 'node:vm';import assert from 'node:assert/strict';
import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,readFileSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-simulation-'));
try{
 const file=join(dir,'original.mjs');await build({stdin:{contents:`export * as game from './src/game/state';export * as off from './src/game/offseason';export * as edit from './src/game/lineupEdit';export {__godotResetPressSeq} from './src/game/press';export {clearTradeCache,autoLineup,lineupConstraintsFor} from './src/game/ai';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent',plugins:[{name:'news-id',setup(b){b.onLoad({filter:/[\\/]src[\\/]game[\\/]press\.ts$/},args=>({loader:'ts',contents:readFileSync(args.path,'utf8')+'\nexport function __godotResetPressSeq() { pressSeq = 1; }\n'}));b.onLoad({filter:/[\\/]src[\\/]game[\\/]state\.ts$/},args=>({loader:'ts',contents:readFileSync(args.path,'utf8')+'\nexport function __godotSetNewsId(id: number) { newsId = id; }\n'}));}}]});
 const {game,off,edit,clearTradeCache,autoLineup,lineupConstraintsFor,__godotResetPressSeq}=await import(pathToFileURL(file));const roster=JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json','utf8'));const chosen=[roster.teams[0],roster.teams[1],roster.teams[12],roster.teams[13]];roster.teams=chosen;roster.gamesPerTeam=8;delete roster.calendarEvents;const state=game.createGameState(roster,chosen[0].id);state.preseason.done=true;const first=state.schedule.findIndex(day=>day.length>0);state.day=first;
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
  ['autoLineupBest',{},()=>{const s=game.store.get(),U=s.teams[s.userTeamId];game.setUserLineup(autoLineup(U.players,s.players,lineupConstraintsFor(s,U.id)));return 'Звенья собраны с учётом лимитов (автосостав).'}],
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
  ['tradeWants',{positions:['C','D'],minOvr:74,maxAge:28,maxSalary:25000000},a=>{game.setTradeBlockWants(a);return 'Пожелания к обмену сохранены.';}],
  ['contract',{id:fa.id,salary:100000000,years:2,nmc:false,twoWay:false,signing:2000000,bonuses:[{kind:'playoffs',target:0,amount:1000000},{kind:'cup',target:0,amount:2000000}]},a=>{const r=game.offerContract(a.id,a.salary,a.years,a.nmc,a.twoWay,{signingBonus:a.signing,bonuses:a.bonuses});return r.text+(r.counter?` Предложение игрока: ${Math.round(r.counter/100000)/10} млн.`:'')+` Попыток: ${r.left}.`}],
  ['tradeFlag',{id:skater.id,flag:'block'},a=>{game.setTradeFlag(a.id,a.flag);return 'Статус обмена обновлён.'}],
  ['shop',{},()=>game.shopTradeBlockNow().text],
  ['pitch',{id:fa.id,pitch:'ambition'},a=>game.pitchToPlayer(a.id,a.pitch).text],
  ['meeting',{kind:'support'},a=>game.holdTeamMeeting(a.kind)??'Решение принято.'],
  ['scout',{kind:'player',target:rival.players[0]},a=>game.assignUserScout(a.kind,a.target)??'Задание скауту выдано.'],
  ['scoutCancel',{kind:'player',target:rival.players[0]},a=>{game.cancelUserScout(a.kind,a.target);return 'Задание скаута отменено.'}],
  ['coachOffer',{id:state.coachMarket[0].id,role:'head',salary:20000000,years:2},a=>{const r=game.offerCoachContract(a.id,a.role,{salary:a.salary,years:a.years,signingBonus:0,bonuses:[]});return r.text+` Попыток: ${r.left}.`}],
  ['coachOffer',{id:state.coachMarket[0].id,role:'head',salary:40000000,years:2,signing:2000000,bonuses:[{kind:'playoffs',target:0,amount:1000000},{kind:'cup',target:0,amount:2000000}]},a=>{const r=game.offerCoachContract(a.id,a.role,{salary:a.salary,years:a.years,signingBonus:a.signing,bonuses:a.bonuses});return r.text+` Попыток: ${r.left}.`}],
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
 // Exercise both an accepted and a refused trade end-to-end, with an independently chosen
 // verdict and disk/revision checks in the C# harness. No localized result text is used as a flag.
 {
  const input=structuredClone(state),user=input.teams[input.userTeamId],partner=input.teams[rival.id];input.league.salaryCap=10000000000;user.budget=partner.budget=1000000000;
  for(const id of [...user.players,...partner.players]){const p=input.players[id];p.nmc=false;p.country='Россия';delete p.injury;}
  const us=user.players.map(id=>input.players[id]).filter(p=>p.position!=='G').sort((a,b)=>a.overall-b.overall),them=partner.players.map(id=>input.players[id]).filter(p=>p.position!=='G').sort((a,b)=>a.overall-b.overall),found={};clearTradeCache();
  for(const p of us)for(const q of them){for(const cash of [0,100000000,200000000]){const v=game.tradeVerdict(input,partner.id,[p.id],[q.id],cash);const type=v.status==='yes'?'yes':['no','close'].includes(v.status)?'no':null;if(type&&!found[type])found[type]={partner:partner.id,give:[p.id],get:[q.id],cash};}if(found.yes&&found.no)break;}
  if(!found.yes||!found.no)throw Error('Could not construct accepted and rejected trade fixtures');
  for(const [type,args] of Object.entries(found)){
   let x=776;const random=Math.random,time=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296};Date.now=()=>1700000000000;
   try{clearTradeCache();game.__godotSetNewsId(Math.max(0,...input.news.map(n=>n.id))+1);game.store.set(structuredClone(input));const r=game.proposeTrade(args.partner,args.give,args.get,args.cash);assert.equal(r.ok,type==='yes');const expected={state:game.store.get(),randomState:x,userPlayed:false,message:r.reason};game.store.set(null);cases.push({input,action:'trade',args,seed:776,now:1700000000000,expected,persistAction:true,tradeExecuted:r.ok});}finally{Math.random=random;Date.now=time;clearTradeCache();}
  }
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

 ]){
  let x=707;const random=Math.random,time=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296};Date.now=()=>1700000000000;
  try{clearTradeCache();game.__godotSetNewsId(Math.max(0,...offseason.news.map(n=>n.id))+1);game.store.set(structuredClone(offseason));const message=fn(args);const expected={state:game.store.get(),randomState:x,userPlayed:false,message};game.store.set(null);cases.push({input:offseason,action,args,seed:707,now:1700000000000,expected});}finally{Math.random=random;Date.now=time;clearTradeCache();}
 }
 // Explicit expiring contracts, RFA rights, and own hall entries; compare original mutations.
 const expiringInput=structuredClone(offseason);const eid=expiringInput.teams[expiringInput.userTeamId].players.find(id=>expiringInput.players[id].age<28);
 if(!eid)throw Error('No qualifying player');expiringInput.offseason.expiring=[eid];expiringInput.players[eid].contract.years=0;
 const rightsInput=structuredClone(state);rightsInput.players[fa.id].age=25;rightsInput.players[fa.id].rightsTeamId=rival.id;rightsInput.players[fa.id].teamId=null;
 const hallInput=structuredClone(state);hallInput.hallOfFame=[{id:'legend-test',teamId:state.userTeamId,name:'Ветеран',jerseyRetired:false}];
 for(const [input,action,args,fn] of [
  [expiringInput,'qualify',{id:eid},a=>game.tenderQualifyingOffer(a.id)??'Квалификационное предложение отправлено.'],
  [expiringInput,'letGo',{id:eid},a=>{game.letGo(a.id);return 'Игрок отпущен без сохранения прав.';}],
  [rightsInput,'buyRights',{id:fa.id,price:-999999},a=>{const p=game.store.get().players[a.id],salary=p.contract.salary||25000000,tier=p.overall>=83?.45:p.overall>=78?.32:p.overall>=74?.22:.14;const price=Math.round(Math.max(3000000,Math.round(salary*tier/500000)*500000)*.75);return game.acquireRfaRights(a.id,price).reason;}],
  [hallInput,'hallJersey',{id:'legend-test'},a=>{game.toggleHallOfFameJersey(a.id);return 'Статус номера изменён.';}],
 ]){
  let x=1729;const random=Math.random,clock=Date.now;Math.random=()=>{x=(Math.imul(x,1664525)+1013904223)>>>0;return x/4294967296};Date.now=()=>1700000000000;
  try{clearTradeCache();game.__godotSetNewsId(Math.max(0,...input.news.map(n=>n.id))+1);game.store.set(structuredClone(input));const message=fn(args),expected={state:game.store.get(),randomState:x,userPlayed:false,message};game.store.set(null);cases.push({input,action,args,seed:1729,now:1700000000000,expected,persistAction:true});}finally{Math.random=random;Date.now=clock;clearTradeCache();}
 }
 for(const [input,action,args] of [
  [state,'qualify',{id:youth.id}], [expiringInput,'qualify',{id:expiringInput.teams[expiringInput.userTeamId].players.find(id=>id!==eid)}],
  [expiringInput,'letGo',{id:rival.players[0]}], [state,'buyRights',{id:fa.id}], [hallInput,'hallJersey',{id:'missing'}],
  [state,'coachOffer',{id:state.coachMarket[0].id,role:'head',salary:30000000,years:2,signing:-1}],
  [state,'coachOffer',{id:state.coachMarket[0].id,role:'head',salary:30000000,years:2,bonuses:[{kind:'goals',target:1,amount:1000000}]}],
  [state,'tradeWants',{positions:['C','C'],minOvr:0,maxAge:40,maxSalary:0}], [state,'tradeWants',{positions:[],minOvr:0,maxAge:40,maxSalary:-1}],
 ])cases.push({input,action,args,seed:1729,now:1700000000000,invalid:true});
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
  step('tradeWants',{positions:['D'],minOvr:65,maxAge:30,maxSalary:25000000},()=>game.setTradeBlockWants({positions:['D'],minOvr:65,maxAge:30,maxSalary:25000000}));
  const scoutId=rival.players[0];step('scout',{kind:'player',target:scoutId},()=>{if(game.assignUserScout('player',scoutId))throw Error('Scout player assignment failed');});
  step('scout',{kind:'team',target:rival.id},()=>{if(game.assignUserScout('team',rival.id))throw Error('Scout team assignment failed');});
  step('specialAuto',{kind:'all'},()=>{const s=game.store.get(),L=edit.cloneLineup(s.teams[s.userTeamId].lineup);edit.autoSpecialTeams(L,s.players);game.setUserLineup(L);});
  let days=0;
  while(game.store.get().phase!=='offseason'&&days++<100){
   while(game.store.get().press){const opt=game.store.get().press.options[0].id;step('press',{option:opt},()=>game.answerPress(opt));pressCount++;}
   for(const event of [...(game.store.get().roomEvents??[])]){const opt=event.options[0].id;step('room',{id:event.id,option:opt},()=>game.answerRoomEvent(event.id,opt));roomCount++;}
   step('day',{},()=>game.simulateDay(true));
  }
  if(game.store.get().phase!=='offseason'||!pressCount)throw Error('Managed season did not finish or generate a press conference');
  if(!(game.store.get().scouting.knowledge[scoutId]>0)||game.store.get().scouting.assignments.some(a=>a.kind==='player'&&a.target===scoutId))throw Error('Scouting did not progress and complete during the managed season');
  const exp=game.store.get().offseason.expiring;const q=exp.find(id=>game.store.get().players[id].age<28);if(q)step('qualify',{id:q},()=>game.tenderQualifyingOffer(q));const release=game.store.get().offseason.expiring[0];if(release)step('letGo',{id:release},()=>game.letGo(release));
  const pr=game.store.get().offseason.draft.prospects[0];step('draft',{id:pr.id},()=>game.pickJuniorProspect(pr.id));
  step('draftAuto',{},()=>game.finishJuniorDraftAuto());
  step('nextSeason',{},()=>game.store.update(s=>off.beginNewSeason(s)));
  managedExpected={state:game.store.get(),randomState:mx,userPlayed:false};game.store.set(null);
 } finally {Math.random=savedRandom;Date.now=savedClock;clearTradeCache();}
 console.log(`Managed career: ${steps.length} persisted steps, ${pressCount} press answers, ${roomCount} room decisions.`);
 cases.push({input:managedInput,action:'managedCycle',steps,seed:393939,now:1700000000000,expected:managedExpected});
 // Independently drive the original GameSim, comparing every intermission and the committed day.
 const matchInput=structuredClone(initial);matchInput.day=matchInput.schedule.findIndex(d=>d.some(g=>g.home===matchInput.userTeamId||g.away===matchInput.userTeamId));
 const fixtureGame=matchInput.schedule[matchInput.day].find(g=>g.home===matchInput.userTeamId||g.away===matchInput.userTeamId);
 const matchSteps=[];let finalMatch;
 const basic={forecheck:'balanced',style:'balanced',pullGoalie:'normal',shortBench:false,emptyNet:false,timeout:false,swapGoalie:false,shooters:[]};
 function matchReference(steps,commit,initialSeed=462971,base=matchInput){
  let rng=initialSeed;const random=Math.random,clock=Date.now;Math.random=()=>{rng=(Math.imul(rng,1664525)+1013904223)>>>0;return rng/4294967296};Date.now=()=>1700000000000;
  try{
   clearTradeCache();const s=structuredClone(base);game.__godotSetNewsId(Math.max(0,...s.news.map(n=>n.id))+1);game.store.set(s);
   const g=s.schedule[s.day].find(g=>g.id===fixtureGame.id),sim=game.makeUserSim(s,g).sim,side=g.home===s.userTeamId?0:1;
   for(const step of steps){
    sim.setTactics(side,{forecheck:step.forecheck,style:step.style,pullGoalie:step.pullGoalie});sim.setShortBench(side,step.shortBench);sim.setForceEmptyNet(side,step.emptyNet);
    if(step.timeout)sim.useTeamTimeout(side,sim.sec);
    if(step.swapGoalie){const L=edit.cloneLineup(sim.team(side).lineup),old=L.starterG;L.starterG=L.backupG;L.backupG=old;sim.setLineup(side,L);sim.setGoalie(side,L.starterG);}
    if(sim.status==='so'){const order=[...step.shooters];for(const id of sim.shootoutCandidates(side))if(order.length<3&&!order.includes(id))order.push(id);sim.soOrder[side]=order;sim.simShootout();}
    else if(sim.status==='ot')sim.simOT();else sim.simPeriod();
   }
   const match={gameId:g.id,home:g.home,away:g.away,period:sim.period,status:sim.status,score:sim.score,shots:sim.shots,stats:sim.stats,periodScores:sim.periodScores,goalie:sim.goalies[side],backup:sim.team(side).lineup.backupG,timeoutUsed:sim.timeoutUsed[side],tactics:sim.tactics[side],shortBench:sim.shortBench[side],emptyNet:sim.forceEmptyNet[side],shootoutCandidates:sim.status==='so'?sim.shootoutCandidates(side):[],events:sim.events.filter(e=>['goal','penalty','so_goal','so_miss','period_start','period_end','info'].includes(e.type)).slice(-60)};
   const copied=structuredClone(match);if(commit){__godotResetPressSeq();game.commitUserResult(g.id,sim.result());}
   const out={state:game.store.get(),randomState:rng,userPlayed:commit,...(commit?{message:'Матч и игровой день сохранены.'}:{}),match:copied};game.store.set(null);return out;
  }finally{Math.random=random;Date.now=clock;clearTradeCache();}
 }
 for(let i=0;i<34;i++){
  const preview=matchReference(matchSteps,false);cases.push({input:matchInput,action:'coachMatch',args:{gameId:fixtureGame.id,steps:structuredClone(matchSteps),commit:false},seed:462971,now:1700000000000,expected:preview});
  if(preview.match.status==='done'){finalMatch=matchReference(matchSteps,true);break;}
  const step={...basic,forecheck:i===1?'trap':'aggressive',style:i===1?'cycle':'shoot',shortBench:i===2,timeout:i===1,swapGoalie:i===1&&!!preview.match.backup,shooters:preview.match.status==='so'?preview.match.shootoutCandidates.slice(0,3):[]};matchSteps.push(step);
 }
 if(!finalMatch)throw Error('Coached match did not end');
 cases.push({input:matchInput,action:'coachMatch',args:{gameId:fixtureGame.id,steps:matchSteps,commit:true},seed:462971,now:1700000000000,expected:finalMatch,matchSession:true});
 // Cover both regular-season shootouts and playoff overtime, including home bench.
 for(const playoff of [false,true]){
  const base=structuredClone(matchInput);const g=base.schedule[base.day].find(g=>g.id===fixtureGame.id);base.userTeamId=g.home;if(playoff)g.kind='playoff';
  let found=false;
  for(let seed=1;seed<=180&&!found;seed++){
   const decisions=[{...basic},{...basic},{...basic}];let r=matchReference(decisions,false,seed,base);
   if(r.match.status!=='ot')continue;
   decisions.push({...basic});r=matchReference(decisions,false,seed,base);
   if(!playoff&&r.match.status!=='so')continue;
   if(!playoff){decisions.push({...basic,shooters:r.match.shootoutCandidates.slice(0,3).reverse()});r=matchReference(decisions,false,seed,base);if(r.match.status!=='done')throw Error('Shootout did not finish');}
   cases.push({input:base,action:'coachMatch',args:{gameId:g.id,steps:decisions,commit:false},seed,now:1700000000000,expected:r});
   if(!playoff)cases.push({input:base,action:'coachMatch',args:{gameId:g.id,steps:decisions,commit:true},seed,now:1700000000000,expected:matchReference(decisions,true,seed,base),matchSession:true,expectShootoutArchive:true});
   found=true;
  }
  if(!found)throw Error('Unable to construct overtime/shootout fixture');
 }
 console.log(`Coached match: ${matchSteps.length} independently replayed blocks, tactics, timeout, goalie change and final day.`);
 const context=vm.createContext({});vm.runInContext(readFileSync('godot/assets/runtime/career-kernel.js','utf8'),context);
 for(const c of cases.filter(c=>c.action==='coachMatch'||c.persistAction||((c.action==='coachOffer'||c.action==='contract')&&!c.invalid))){
  const got=JSON.parse(context.HockeyCareerKernel.apply(JSON.stringify(c.input),c.action,c.seed,c.now,JSON.stringify(c.args)));
  assert.deepStrictEqual(got,JSON.parse(JSON.stringify(c.expected)),'Career action differs from original');
 }

 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/career-simulation/CareerSimulation.csproj','--',path],{stdio:'inherit',timeout:600000});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
