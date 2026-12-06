// JSON-only bridge to the original game rules; Godot owns persistence and UI.
import { store, simulateDay, __godotSetNewsId, autoFillLineup, swapStarterBackup, setTeamRole, setUserTactics, setUserTeamFocus, setTrainingPlan, autoAssignYouthPlans, sendToVhlOrWaivers, recallFromVhl, placePlayerInLtir, activatePlayerFromLtir, togglePlayThroughInjury, releasePlayer, offerContract, proposeTrade, pickJuniorProspect, finishJuniorDraftAuto, upgradeClubFacility, tenderQualifyingOffer } from '../../src/game/state';
import { beginNewSeason } from '../../src/game/offseason';
import { clearTradeCache } from '../../src/game/ai';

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
    let userPlayed = false, message: string | undefined;
    const own = (id: unknown) => typeof id === 'string' && state.players[id]?.teamId === state.userTeamId;
    const playerId = () => { if (!own(args.id)) throw new Error('Игрок не принадлежит вашему клубу'); return args.id as string; };
    switch (action) {
      case 'day': userPlayed = simulateDay(true); break;
      case 'nextSeason': store.update(s => beginNewSeason(s)); break;
      case 'autoLineup': autoFillLineup(); message = 'Звенья подобраны автоматически.'; break;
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
      case 'trainingAuto': autoAssignYouthPlans(); message = 'Планы молодых игроков подобраны автоматически.'; break;
      case 'farm': message = sendToVhlOrWaivers(playerId()) ?? 'Решение по фарм-клубу принято.'; break;
      case 'recall': message = recallFromVhl(playerId()) ?? 'Игрок вызван из фарм-клуба.'; break;
      case 'ltir': message = placePlayerInLtir(playerId()) ?? 'Игрок переведён в ДСБТ.'; break;
      case 'activate': message = activatePlayerFromLtir(playerId()) ?? 'Игрок выведен из ДСБТ.'; break;
      case 'playHurt': message = togglePlayThroughInjury(playerId()) ?? 'Решение об игре с травмой обновлено.'; break;
      case 'release': message = releasePlayer(playerId()) ?? 'Контракт расторгнут.'; break;
      case 'qualify': if (state.phase !== 'offseason') throw new Error('Квалифицировать игрока можно только в межсезонье'); message = tenderQualifyingOffer(playerId()) ?? 'Квалификационное предложение отправлено.'; break;
      case 'contract': {
        if (typeof args.id !== 'string' || !state.players[args.id] || (state.players[args.id].teamId && !own(args.id))) throw new Error('Игрок недоступен для переговоров');
        if (!Number.isFinite(args.salary) || args.salary <= 0 || args.salary > 1e9 || !Number.isInteger(args.years) || args.years < 1 || args.years > 5) throw new Error('Некорректный оклад или срок');
        const r = offerContract(args.id,args.salary,args.years,!!args.nmc,!!args.twoWay);
        message = r.text + (r.counter ? ` Предложение игрока: ${Math.round(r.counter / 100000) / 10} млн.` : '') + ` Попыток: ${r.left}.`; break;
      }
      case 'trade': {
        if (typeof args.partner !== 'string' || args.partner === state.userTeamId || !state.teams[args.partner] || !own(args.give) || state.players[args.get]?.teamId !== args.partner) throw new Error('Недопустимые участники обмена');
        const r = proposeTrade(args.partner,[args.give],[args.get],0); message = r.reason; break;
      }
      case 'draft': {
        if (state.phase !== 'offseason' || !state.offseason?.draft || state.offseason.draft.completed || !state.offseason.draft.prospects.some((p: {id:string}) => p.id === args.id)) throw new Error('Юниор недоступен для выбора');
        const name = pickJuniorProspect(args.id); message = name ? `Выбран игрок: ${name}.` : 'Выбор не состоялся.'; break;
      }
      case 'draftAuto': if (state.phase !== 'offseason') throw new Error('Драфт доступен в межсезонье'); finishJuniorDraftAuto(); message = 'Оставшиеся выборы выполнены автоматически.'; break;
      case 'upgrade': if (!['medical','academy','arena','scouting'].includes(args.key)) throw new Error('Неизвестный отдел'); message = upgradeClubFacility(args.key) ?? 'Отдел модернизирован.'; break;
      default: throw new Error('Неизвестное действие карьеры');
    }
    const result = store.get();
    return JSON.stringify({ state: result, randomState: rng, userPlayed, ...(message === undefined ? {} : { message }) });
  } finally { store.set(null); clearTradeCache(); Math.random = random; Date.now = time; }
}
