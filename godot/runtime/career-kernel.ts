// JSON-only bridge to the original game rules; Godot owns persistence and UI.
import { store, simulateDay, __godotSetNewsId, autoFillLineup, swapStarterBackup, setTeamRole, setUserTactics, setUserTeamFocus, setTrainingPlan, autoAssignYouthPlans, sendToVhlOrWaivers, recallFromVhl, placePlayerInLtir, activatePlayerFromLtir, togglePlayThroughInjury, releasePlayer, offerContract, proposeTrade, pickJuniorProspect, finishJuniorDraftAuto, upgradeClubFacility, tenderQualifyingOffer, setUserLineup, simulateDays, simulateToNextUserGame, playPreseason, answerRoomEvent, answerPress, respondOffer, respondRfaOfferSheet, claimFromWaivers, setTradeFlag, shopTradeBlockNow, pitchToPlayer, offerCoachContract, fireUserCoach, holdTeamMeeting, assignUserScout, cancelUserScout, pitchToCoach, setUserTrainingWeek, prepareUserOpponent, markUserDecision, makeUserSim, commitUserResult, letGo, acquireRfaRights, setTradeBlockWants, toggleHallOfFameJersey } from '../../src/game/state';
import { __godotResetPressSeq } from '../../src/game/press';
import { beginNewSeason } from '../../src/game/offseason';
import { clearTradeCache, tradeWindow, autoLineup, lineupConstraintsFor } from '../../src/game/ai';
import { offerSheetCompensation, isRfaEligibleAge } from '../../src/game/khlRules';
import { cloneLineup, dedupeLineup, assignSpecial, autoSpecialTeams, dressedSkaters } from '../../src/game/lineupEdit';
import { countLineupLegionnaires, teamForeignLimit } from '../../src/game/legionnaires';
import { currentDraftTeamId, isU20ForwardLimiter, isU20DefenseLimiter } from '../../src/game/dynasty';
import { isUnavailable } from '../../src/game/medical';
import { getCapSummary } from '../../src/game/cap';
import { nextUserGame } from '../../src/game/schedule';
import { askingSalary, talksLeft } from '../../src/game/contracts';
import { playerInterest } from '../../src/game/negotiation';
import { opponentBrief, decisionReview } from '../../src/game/seasonAssistant';
import { COACH_PLANS, trainingReadiness } from '../../src/game/hockeyIQ';
import { TEAM_FOCUS } from '../../src/game/coaching';
import { TRAINING_WEEKS } from '../../src/game/weeklyTraining';
import { ATTACK_STYLE_INFO, FORECHECK_INFO, calcDefenseChemistry, calcForwardChemistry, getTeamTactics } from '../../src/game/chemistry';
import type { Lineup } from '../../src/types';

type Args = Record<string, any>;
export function apply(input: string, action: string, seed: number, now: number, rawArgs = '{}'): string {
  const state = JSON.parse(input), args: Args = JSON.parse(rawArgs);
  if (!state || typeof state !== 'object' || !state.teams || !state.players || !Array.isArray(state.schedule)) throw new Error('Invalid career state');
  if (action === 'day' && state.phase === 'offseason') throw new Error('Season is over; complete the offseason first');
  if (action === 'nextSeason' && state.phase !== 'offseason') throw new Error('Not in offseason');
  let rng = seed >>> 0;
  const random = Math.random, time = Date.now;
  Math.random = () => { rng = (Math.imul(rng, 1664525) + 1013904223) >>> 0; return rng / 4294967296; };
  Date.now = () => now;
  try {
    const maxId = (state.news ?? []).reduce((max: number, n: { id?: number }) => Math.max(max, typeof n?.id === 'number' ? n.id : 0), 0);
    clearTradeCache(); __godotSetNewsId(maxId + 1); store.set(state);
    let userPlayed = false, message: string | undefined, match: any;
    const own = (id: unknown) => typeof id === 'string' && state.players[id]?.teamId === state.userTeamId;
    const playerId = () => { if (!own(args.id)) throw new Error('Игрок не принадлежит вашему клубу'); return args.id as string; };
    switch (action) {
      case 'coachMatch': {
        if(state.phase==='offseason'||!Array.isArray(args.steps)||args.steps.length>34||!Number.isInteger(args.gameId)||typeof args.commit!=='boolean') throw new Error('Недопустимое состояние матча');
        const game=(state.schedule[state.day]??[]).find((g: any)=>g.id===args.gameId&&!g.played&&(g.home===state.userTeamId||g.away===state.userTeamId));
        if(!game)throw new Error('Сегодняшний матч недоступен');
        const {sim}=makeUserSim(state,game), side=game.home===state.userTeamId?0:1;
        for(const step of args.steps) {
          if(!step||typeof step!=='object'||sim.status==='done'||!['balanced','aggressive','trap'].includes(step.forecheck)||!['balanced','shoot','cycle'].includes(step.style)||!['normal','early','never'].includes(step.pullGoalie)||typeof step.shortBench!=='boolean'||typeof step.emptyNet!=='boolean'||typeof step.timeout!=='boolean'||typeof step.swapGoalie!=='boolean')throw new Error('Недопустимое решение на скамейке');
          sim.setTactics(side,{forecheck:step.forecheck,style:step.style,pullGoalie:step.pullGoalie});
          sim.setShortBench(side,step.shortBench);sim.setForceEmptyNet(side,step.emptyNet);
          if(step.timeout && !sim.useTeamTimeout(side,sim.sec))throw new Error('Тайм-аут уже использован');
          if(step.swapGoalie){const L=cloneLineup(sim.team(side).lineup);if(!L.backupG || !state.players[L.backupG] || isUnavailable(state.players[L.backupG],state.phase))throw new Error('Запасной вратарь недоступен');const old=L.starterG;L.starterG=L.backupG;L.backupG=old;sim.setLineup(side,L);sim.setGoalie(side,L.starterG);}
          if(sim.status==='so'){
            const candidates=sim.shootoutCandidates(side),selected=step.shooters??[];
            if(!Array.isArray(selected)||selected.length>3||new Set(selected).size!==selected.length||selected.some((id: string)=>!candidates.includes(id)))throw new Error('Недопустимые исполнители буллитов');
            const order=[...selected];for(const id of candidates)if(order.length<3&&!order.includes(id))order.push(id);sim.soOrder[side]=order;
            sim.simShootout();
          } else if(sim.status==='ot') sim.simOT(); else sim.simPeriod();
        }
        match={gameId:game.id,home:game.home,away:game.away,period:sim.period,status:sim.status,score:sim.score,shots:sim.shots,stats:sim.stats,periodScores:sim.periodScores,goalie:sim.goalies[side],backup:sim.team(side).lineup.backupG,timeoutUsed:sim.timeoutUsed[side],tactics:sim.tactics[side],shortBench:sim.shortBench[side],emptyNet:sim.forceEmptyNet[side],shootoutCandidates:sim.status==='so'?sim.shootoutCandidates(side):[],events:sim.events.filter(e=>['goal','penalty','so_goal','so_miss','period_start','period_end','info'].includes(e.type)).slice(-60)};
        if(args.commit){if(sim.status!=='done')throw new Error('Матч ещё не завершён');__godotResetPressSeq();commitUserResult(game.id,sim.result());userPlayed=true;message='Матч и игровой день сохранены.';}
        break;
      }
      case 'day': userPlayed = simulateDay(true); break;
      case 'nextSeason': store.update(s => beginNewSeason(s)); break;
      case 'lineupSlot': {
        const team=state.teams[state.userTeamId], P=state.players, before=team.lineup as Lineup, L=cloneLineup(before);
        const key=args.slot, row=args.row, col=args.col, id=args.id;
        if (id !== null && (!own(id) || !team.players.includes(id) || P[id].inVhl)) throw new Error('Игрок недоступен в основном составе');
        const special=['pp1','pp2','pk1','pk2'].includes(key);
        if (special) {
          if (!Number.isInteger(col) || col < 0 || col >= (key.startsWith('pp')?5:4) || (id && !dressedSkaters(L).has(id))) throw new Error('В спецбригады можно поставить только полевого игрока из звеньев');
          assignSpecial(L,key,col,id);
        } else {
          let current: string | null;
          const scalar=['starterG','backupG','u20F','u20D'].includes(key);
          if (scalar) current=(L as any)[key] ?? null;
          else if (['F','D'].includes(key) && Number.isInteger(row) && row>=0 && row<(key==='F'?4:3) && Number.isInteger(col) && col>=0 && col<(key==='F'?3:2)) current=(L as any)[key][row][col];
          else throw new Error('Неизвестное место в составе');
          if (id && ((['starterG','backupG'].includes(key)) !== (P[id].position==='G'))) throw new Error('Недопустимое амплуа для выбранного места');
          if (id) {
            for (const group of [L.F,L.D]) for (const line of group) for (let i=0;i<line.length;i++) if(line[i]===id) line[i]=current;
            for (const k of ['starterG','backupG','u20F','u20D'] as const) if(L[k]===id) L[k]=current;
          }
          if(scalar)(L as any)[key]=id;else (L as any)[key][row][col]=id;
        }
        dedupeLineup(L,before);
        if (L.u20F && !isU20ForwardLimiter(P[L.u20F])) throw new Error('В слот U20 можно поставить только нападающего ЕАЭС до 20 лет');
        if (L.u20D && !isU20DefenseLimiter(P[L.u20D])) throw new Error('В слот U20 можно поставить только защитника ЕАЭС до 20 лет');
        const limit=teamForeignLimit(team,state.league.foreignLimit);
        if(limit !== null && countLineupLegionnaires(L,P)>limit) throw new Error(`Превышен лимит легионеров в заявке: ${limit}`);
        const used=[...L.F.flat(),...L.D.flat(),...L.pp1,...L.pp2,...L.pk1,...L.pk2,L.starterG,L.backupG,L.u20F,L.u20D].filter(Boolean) as string[];
        for(const p of used) if(isUnavailable(P[p],state.phase))throw new Error(`${P[p]?.name ?? 'Игрок'} недоступен из-за травмы или ДСБТ`);
        for(const p of getCapSummary(state,team.id).suspendedIds) if(used.includes(p))throw new Error(`${P[p]?.name ?? 'Игрок'} заблокирован лигой`);
        setUserLineup(L); message='Звенья обновлены.'; break;
      }
      case 'specialAuto': {
        if(!['pp','pk','all'].includes(args.kind))throw new Error('Неизвестная спецбригада');
        const L=cloneLineup(state.teams[state.userTeamId].lineup); autoSpecialTeams(L,state.players,args.kind==='all'?undefined:args.kind); setUserLineup(L);message='Спецбригады подобраны автоматически.';break;
      }
      case 'days': { if(state.phase==='offseason')throw new Error('Сезон завершён'); const r=simulateDays(5,true); message=`Симулировано дней: ${r.days}. ${r.stop === 'inbox' ? 'Появилась новая задача во входящих.' : 'Симуляция завершена.'}`; break; }
      case 'toGame': { if(state.phase==='offseason')throw new Error('Сезон завершён'); const r=simulateToNextUserGame(true); message=({userGame:'Следующий матч вашей команды готов.',offseason:'Сезон завершён.',stalled:'Симуляция остановлена.',inbox:'Появилась новая задача во входящих.'} as Record<string,string>)[r];break; }
      case 'preseason': if(!['main','youth'].includes(args.mode))throw new Error('Неизвестный состав'); message=playPreseason(args.mode) ?? 'Предсезонный тур сейчас недоступен.'; break;
      case 'press': if(!state.press || (args.option !== null && !state.press.options.some((x: {id:string})=>x.id===args.option)))throw new Error('Вопрос или ответ больше не доступны'); answerPress(args.option);message='Ответ на пресс-конференции сохранён.';break;
      case 'room': { const e=(state.roomEvents??[]).find((x: {id:number})=>x.id===args.id);if(!e || !e.options.some((x: {id:string})=>x.id===args.option))throw new Error('Ситуация или ответ больше не доступны');answerRoomEvent(args.id,args.option);message='Решение в раздевалке сохранено.';break; }
      case 'offer': if(!(state.offers??[]).some((x: {id:number})=>x.id===args.id)||typeof args.accept!=='boolean')throw new Error('Предложение больше не доступно'); message=respondOffer(args.id,args.accept) ?? (args.accept?'Предложение принято.':'Предложение отклонено.'); break;
      case 'rfa': if(!(state.rfaOffers??[]).some((x: {id:number})=>x.id===args.id)||typeof args.match!=='boolean')throw new Error('Оффершит больше не доступен'); message=respondRfaOfferSheet(args.id,args.match) ?? (args.match?'Оффершит повторён.':'Игрок отпущен за компенсацию.');break;
      case 'claim': if(!(state.waivers??[]).some((x: {playerId:string})=>x.playerId===args.id))throw new Error('Игрок больше не на драфте отказов');message=claimFromWaivers(args.id) ?? 'Игрок забран с драфта отказов.';break;
      case 'tradeFlag': if(![null,'block','keep'].includes(args.flag))throw new Error('Неизвестный статус');setTradeFlag(playerId(),args.flag);message='Статус обмена обновлён.';break;
      case 'tradeWants': {
        const {positions,minOvr,maxAge,maxSalary}=args;
        if(!Array.isArray(positions)||positions.length>5||new Set(positions).size!==positions.length||positions.some((p: string)=>!['C','LW','RW','D','G'].includes(p))||!Number.isInteger(minOvr)||minOvr<0||minOvr>85||!Number.isInteger(maxAge)||maxAge<20||maxAge>40||!Number.isFinite(maxSalary)||maxSalary<0||maxSalary>1e9)throw new Error('Недопустимые пожелания к обмену');
        setTradeBlockWants({positions,minOvr,maxAge,maxSalary});message='Пожелания к обмену сохранены.';break;
      }
      case 'buyRights': {
        const p=state.players[args.id];if(!p||p.teamId||!p.rightsTeamId||p.rightsTeamId===state.userTeamId||!state.freeAgents.includes(args.id)||!isRfaEligibleAge(p.age))throw new Error('Права игрока недоступны');
        const window=tradeWindow(state);if(!window.open)throw new Error(window.text);
        const price=Math.round(offerSheetCompensation(p.contract.salary||25000000,p.overall)*0.75);
        message=acquireRfaRights(args.id,price).reason;break;
      }
      case 'hallJersey': if(typeof args.id!=='string'||!(state.hallOfFame??[]).some((h: {id:string,teamId:string})=>h.id===args.id&&h.teamId===state.userTeamId))throw new Error('Запись клуба не найдена');toggleHallOfFameJersey(args.id);message='Статус номера изменён.';break;
      case 'shop': message=shopTradeBlockNow().text; break;
      case 'pitch': if(typeof args.id!=='string'||!state.players[args.id]||(state.players[args.id].teamId&&!own(args.id))||!['role','ambition','coach','development','relocation'].includes(args.pitch))throw new Error('Недопустимые переговоры');message=pitchToPlayer(args.id,args.pitch).text;break;
      case 'coachOffer': {
        if(!(state.coachMarket??[]).some((c: {id:string})=>c.id===args.id)||!['head','assistant'].includes(args.role)||!Number.isFinite(args.salary)||args.salary<0||args.salary>1e9||!Number.isInteger(args.years)||args.years<1||args.years>3)throw new Error('Недопустимые условия тренера');
        const signing=args.signing??0,bonuses=args.bonuses??[];
        if(!Number.isFinite(signing)||signing<0||signing>1e9||!Array.isArray(bonuses)||bonuses.length>5||new Set(bonuses.map((b: any)=>b?.kind)).size!==bonuses.length||bonuses.some((b: any)=>!b||!['playoffs','round2','confFinal','final','cup'].includes(b.kind)||b.target!==0||!Number.isFinite(b.amount)||b.amount<=0||b.amount>1e9))throw new Error('Недопустимые бонусы тренера');
        const r=offerCoachContract(args.id,args.role,{salary:args.salary,years:args.years,signingBonus:signing,bonuses});message=r.text+` Попыток: ${r.left}.`;break;
      }
      case 'coachPitch': if(!(state.coachMarket??[]).some((c: {id:string})=>c.id===args.id)||!['ambition','authority','project','staff'].includes(args.pitch)||!Number.isInteger(args.years)||args.years<1||args.years>3)throw new Error('Недопустимые переговоры с тренером');message=pitchToCoach(args.id,args.pitch,args.years).text;break;
      case 'coachFire': if(!['head','assistant'].includes(args.role))throw new Error('Неизвестная должность');message=fireUserCoach(args.role) ?? 'Тренер уволен.';break;
      case 'meeting': if(!['support','demand','bonding'].includes(args.kind))throw new Error('Неизвестное собрание');message=holdTeamMeeting(args.kind) ?? 'Решение принято.';break;
      case 'scout': if(!['player','team'].includes(args.kind)||typeof args.target!=='string'||!(args.kind==='player'?state.players[args.target]:state.teams[args.target]))throw new Error('Объект скаутинга недоступен');message=assignUserScout(args.kind,args.target) ?? 'Задание скауту выдано.';break;
      case 'scoutCancel': if(!['player','team'].includes(args.kind)||typeof args.target!=='string')throw new Error('Недопустимое задание');cancelUserScout(args.kind,args.target);message='Задание скаута отменено.';break;
      case 'autoLineup': autoFillLineup(); message = 'Звенья подобраны автоматически.'; break;
      // Lines.tsx «Автосостав»: the best lineup under the legionnaire limit and league suspensions («Сбросить» is autoLineup above)
      case 'autoLineupBest': { const U=state.teams[state.userTeamId]; setUserLineup(autoLineup(U.players,state.players,lineupConstraintsFor(state,U.id))); message='Звенья собраны с учётом лимитов (автосостав).'; break; }
      case 'swapGoalies': swapStarterBackup(); message = 'Вратари поменялись местами.'; break;
      case 'role': {
        const id = playerId(); if (![null, 'C', 'A'].includes(args.role) || state.players[id].position === 'G') throw new Error('Недопустимая роль игрока');
        setTeamRole(id, args.role); message = 'Роль игрока обновлена.'; break;
      }
      case 'tactics': {
        if (!['balanced','aggressive','trap'].includes(args.forecheck) || !['balanced','shoot','cycle'].includes(args.style) || !['normal','early','never'].includes(args.pullGoalie)) throw new Error('Недопустимая тактика');
        setUserTactics({forecheck:args.forecheck,style:args.style,pullGoalie:args.pullGoalie}); message = 'Тактика обновлена.'; break;
      }
      case 'focus': {
        if (!['balanced','attack','defense','special','recovery','chemistry','skills'].includes(args.focus)) throw new Error('Недопустимый план подготовки');
        message = setUserTeamFocus(args.focus) ?? 'План подготовки обновлён.'; break;
      }
      case 'training': {
        const id = playerId(), p = state.players[id];
        if (p.age > 23 || !['balanced','sniper','playmaker','twoway','intensive','goalie_reflex','goalie_pos'].includes(args.plan) || (p.position === 'G' ? ['sniper','playmaker','twoway'].includes(args.plan) : ['goalie_reflex','goalie_pos'].includes(args.plan))) throw new Error('Недопустимый план развития');
        setTrainingPlan(id,args.plan); message = 'План развития обновлён.'; break;
      }
      case 'week': if(args.days!==null && (!Array.isArray(args.days)||args.days.length!==7||args.days.some((d: string)=>!['balanced','attack','defense','special','recovery','chemistry','skills'].includes(d))))throw new Error('Недопустимое расписание тренировок');message=setUserTrainingWeek(args.days)??(args.days?'Недельный цикл сохранён.':'Недельный цикл выключен.');break;
      case 'prepare': {const game=nextUserGame(state,state.userTeamId);if(!game||game.id!==args.id||!['balance','pressure','control','safe'].includes(args.plan))throw new Error('Ближайший матч или план недоступны');message=prepareUserOpponent(game.id,args.plan)??'План подготовки к сопернику сохранён.';break;}
      case 'checkpoint': message=markUserDecision()??'Решение отмечено.';break;
      case 'trainingAuto': autoAssignYouthPlans(); message = 'Планы молодых игроков подобраны автоматически.'; break;
      case 'farm': message = sendToVhlOrWaivers(playerId()) ?? 'Решение по фарм-клубу принято.'; break;
      case 'recall': message = recallFromVhl(playerId()) ?? 'Игрок вызван из фарм-клуба.'; break;
      case 'ltir': message = placePlayerInLtir(playerId()) ?? 'Игрок переведён в ДСБТ.'; break;
      case 'activate': message = activatePlayerFromLtir(playerId()) ?? 'Игрок выведен из ДСБТ.'; break;
      case 'playHurt': message = togglePlayThroughInjury(playerId()) ?? 'Решение об игре с травмой обновлено.'; break;
      case 'release': message = releasePlayer(playerId()) ?? 'Контракт расторгнут.'; break;
      case 'qualify': if (state.phase !== 'offseason'||!state.offseason?.expiring?.includes(args.id)) throw new Error('Игрок не входит в список истекающих контрактов'); message = tenderQualifyingOffer(playerId()) ?? 'Квалификационное предложение отправлено.'; break;
      case 'letGo': if(state.phase!=='offseason'||!state.offseason?.expiring?.includes(args.id))throw new Error('Игрок не входит в список истекающих контрактов');letGo(playerId());message='Игрок отпущен без сохранения прав.';break;
      case 'contract': {
        if (typeof args.id !== 'string' || !state.players[args.id] || (state.players[args.id].teamId && !own(args.id))) throw new Error('Игрок недоступен для переговоров');
        if (!Number.isFinite(args.salary) || args.salary <= 0 || args.salary > 1e9 || !Number.isInteger(args.years) || args.years < 1 || args.years > 5) throw new Error('Некорректный оклад или срок');
        const signing=args.signing ?? 0, bonuses=args.bonuses ?? [];
        if(!Number.isFinite(signing)||signing<0||signing>1e9||!Array.isArray(bonuses)||bonuses.length>11||bonuses.some((b: any)=>!b||!['goals','points','games','wins','svpct','shutouts','playoffs','round2','confFinal','final','cup'].includes(b.kind)||!Number.isFinite(b.target)||b.target<0||!Number.isFinite(b.amount)||b.amount<=0||b.amount>1e9))throw new Error('Некорректные бонусы');
        const r = offerContract(args.id,args.salary,args.years,!!args.nmc,!!args.twoWay,{signingBonus:signing,bonuses});
        message = r.text + (r.counter ? ` Предложение игрока: ${Math.round(r.counter / 100000) / 10} млн.` : '') + ` Попыток: ${r.left}.`; break;
      }
      case 'trade': {
        const give=Array.isArray(args.give)?args.give:[args.give], get=Array.isArray(args.get)?args.get:[args.get], cash=args.cash ?? 0;
        if (typeof args.partner !== 'string' || args.partner === state.userTeamId || !state.teams[args.partner] || give.length>30 || get.length>30 || new Set(give).size!==give.length || new Set(get).size!==get.length || give.some((id: unknown)=>!own(id)) || get.some((id: string)=>typeof id!=='string'||state.players[id]?.teamId !== args.partner) || !Number.isFinite(cash) || Math.abs(cash)>200000000) throw new Error('Недопустимые участники или сумма обмена');
        const r = proposeTrade(args.partner,give,get,cash); message = r.reason; break;
      }
      case 'draft': {
        if (state.phase !== 'offseason' || !state.offseason?.draft || state.offseason.draft.completed || currentDraftTeamId(state.offseason.draft)!==state.userTeamId || !state.offseason.draft.prospects.some((p: {id:string}) => p.id === args.id)) throw new Error('Юниор недоступен для выбора');
        const name = pickJuniorProspect(args.id); message = name ? `Выбран игрок: ${name}.` : 'Выбор не состоялся.'; break;
      }
      case 'draftAuto': if (state.phase !== 'offseason') throw new Error('Драфт доступен в межсезонье'); finishJuniorDraftAuto(); message = 'Оставшиеся выборы выполнены автоматически.'; break;
      case 'upgrade': if (!['medical','academy','arena','scouting'].includes(args.key)) throw new Error('Неизвестный отдел'); message = upgradeClubFacility(args.key) ?? 'Отдел модернизирован.'; break;
      default: throw new Error('Неизвестное действие карьеры');
    }
    const result = store.get();
    return JSON.stringify({ state: result, randomState: rng, userPlayed, ...(message === undefined ? {} : { message }), ...(match === undefined ? {} : { match }) });
  } finally { store.set(null); clearTradeCache(); Math.random = random; Date.now = time; }
}

/**
 * Market.tsx / Contracts.tsx read-only quotes for the manager's club: the one-season asking salary (askingSalary),
 * the interest score (playerInterest) and the talks left (talksLeft) of the given players. The state is not changed.
 */
export function quotes(input: string, rawIds: string): string {
  const state = JSON.parse(input), ids = JSON.parse(rawIds);
  if (!state || typeof state !== 'object' || !state.teams || !state.players || !Array.isArray(ids) || ids.length > 400) throw new Error('Invalid quotes request');
  const team = state.userTeamId, out: Record<string, { ask: number; interest: number; left: number }> = {};
  for (const id of ids) {
    const p = typeof id === 'string' ? state.players[id] : null;
    if (!p) continue;
    out[id] = { ask: askingSalary(state, p, 1, team), interest: playerInterest(state, p, team).score, left: talksLeft(state, p) };
  }
  return JSON.stringify(out);
}

/**
 * SeasonDesk.tsx data, read-only: the opponent brief of the next game (seasonAssistant.ts), the coach plans, the training
 * week (TEAM_FOCUS, TRAINING_WEEKS, trainingReadiness), the chemistry of the current units and the decision review at `index`.
 */
export function desk(input: string, rawArgs: string): string {
  const state = JSON.parse(input), args = JSON.parse(rawArgs || '{}');
  if (!state || typeof state !== 'object' || !state.teams || !state.players || !state.teams[state.userTeamId]) throw new Error('Invalid desk request');
  const t = state.teams[state.userTeamId], P = state.players, name = (id: string | null) => (id && P[id]?.name) || id || '—';
  const game = nextUserGame(state, t.id);
  const opponentId = game ? (game.home === t.id ? game.away : game.home) : null;
  const brief = opponentId ? opponentBrief(state, opponentId) : null;
  const tactics = getTeamTactics(t);
  const index = Number.isInteger(args.index) && args.index >= 0 && args.index < 12 ? args.index : 0;
  const review = decisionReview(state, index);
  const history = [...(t.decisionLog ?? [])].reverse().filter((d: { season: string }) => d.season === state.league.season).map((d: { day: number; label: string }) => ({ day: d.day, label: d.label }));
  const units = [...(t.lineup?.F ?? []).map((ids: (string | null)[]) => ({ ids, kind: 'F' })), ...(t.lineup?.D ?? []).map((ids: (string | null)[]) => ({ ids, kind: 'D' }))].map(({ ids, kind }) => {
    const c = kind === 'F' ? calcForwardChemistry(ids, P, t.chemGP, t.chemPractice) : calcDefenseChemistry(ids, P, t.chemGP, t.chemPractice);
    return { kind, names: ids.map(name), roles: c.roles.map(r => r.label), score: c.score, games: c.gamesTogether, summary: c.summary };
  });
  return JSON.stringify({
    phase: state.phase,
    game: game ? { id: game.id, played: !!game.played, opponent: opponentId, short: state.teams[opponentId!]?.short ?? opponentId } : null,
    brief: brief ? { ...brief, threats: brief.threats.map(([id, xg]) => ({ name: name(id), xg })) } : null,
    plans: Object.entries(COACH_PLANS).map(([id, p]) => ({ id, label: p.label, benefit: p.benefit, risk: p.risk, selected: tactics.forecheck === p.forecheck && tactics.style === p.style })),
    readiness: trainingReadiness(t.management?.load),
    load: t.management?.load ?? 0,
    focus: Object.entries(TEAM_FOCUS).map(([id, f]) => ({ id, label: f.label, description: f.description, recovery: f.recovery })),
    weeks: TRAINING_WEEKS,
    weekly: t.weeklyTraining ?? null,
    report: t.trainingReport ?? null,
    units,
    history,
    review: review ? {
      label: review.decision.label, day: review.decision.day,
      snapshot: `${FORECHECK_INFO[review.decision.tactics.forecheck]?.short ?? review.decision.tactics.forecheck} · ${ATTACK_STYLE_INFO[review.decision.tactics.style]?.short ?? review.decision.tactics.style} · подготовка «${TEAM_FOCUS[review.decision.focus as keyof typeof TEAM_FOCUS]?.label ?? review.decision.focus}»`,
      week: review.decision.trainingWeek ? review.decision.trainingWeek.map((f: keyof typeof TEAM_FOCUS) => TEAM_FOCUS[f]?.label ?? f) : null,
      before: review.before, after: review.after, ready: review.ready, delta: review.delta, caution: review.caution,
      units: review.units.map(u => ({ names: u.ids.map(name), before: u.before, after: u.after })),
    } : null,
  });
}
