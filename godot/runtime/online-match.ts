// The online match for the Godot build: the web's own HostMatch / GuestMatch (src/net/match.ts) behind the session API
// the played-match screen (InteractivePeriod) already speaks — snapshot / tick / command / next / report / goal replays —
// plus the wire: receive() takes the peer's lines, outbox() hands over this side's. The sockets, the lobby and the pings
// are C#'s (godot/Net); the match messages are exactly the web's, so a Godot build plays the web, Android and Windows apps.
import { autoLineup } from '../../src/game/ai';
import { emptyStats } from '../../src/game/defaults';
import { NO_PAD, type PadState, type PlayOut, type PlayRink } from '../../src/game/playRink';
import { buildCtx, GuestMatch, HostMatch, outToast, type MatchCommand, type MatchSide } from '../../src/net/match';
import { validPack } from '../../src/net/teamPack';
import { hash36, PROTO, type BlockInit, type MatchSettings, type MatchView, type ModInfo, type NetMsg, type TeamPack } from '../../src/net/wire';
import type { NormalizedRoster } from '../../src/game/roster';
import type { Player } from '../../src/types';
import type { ReplayClip } from '../../src/game/rinkPlayback';
import { extraPad, kitsOf, playedCarryReport } from './interactive-shootout';
import { periodScoresForReport } from '../../src/game/periodReport';
import { soTally } from '../../src/game/shootout';
import { goalClipBounds } from './goal-replay-archive';

export const proto = PROTO;

/** A player as the match needs him (teamPack.ts matchPlayer: no photo, no career data). */
function matchPlayer(p: Player): Player {
  return {
    id: p.id, name: p.name, position: p.position, age: p.age, height: p.height, weight: p.weight, number: p.number, country: p.country, hand: p.hand,
    overall: p.overall, potential: p.potential, skills: { ...p.skills }, contract: { salary: 0, years: 1 }, injury: null, morale: 70, teamId: p.teamId, stats: emptyStats(), history: [],
  } as Player;
}

/**
 * packTeam (teamPack.ts) without the fetch: the club `teamId` of a loaded roster, ready to go to the other device.
 * `logo` is the club's picture as a data URL (C# reads the mod's file), or empty.
 */
export function packClub(rosterText: string, teamId: string, modText: string, logo: string): string {
  const r = JSON.parse(rosterText) as NormalizedRoster, mod = JSON.parse(modText) as ModInfo | null;
  const t = r.teams.find(x => x.id === teamId);
  if (!t) throw new Error(`клуб ${teamId} не найден`);
  const ids = t.players.filter(id => r.players[id]);
  const P: Record<string, Player> = {};
  for (const id of ids) P[id] = matchPlayer({ ...r.players[id], injury: null, inLtir: false, inVhl: false } as Player);
  const lineup = autoLineup(ids, P);
  const players = ids.map(id => P[id]);
  const team = { id: t.id, name: t.name, short: t.short, city: t.city, primaryColor: t.primaryColor, secondaryColor: t.secondaryColor, uniforms: t.uniforms };
  const hash = hash36(JSON.stringify({ team, players: players.map(p => [p.id, p.name, p.overall, p.position, p.skills]), lineup }));
  const pack: TeamPack = { mod: mod && typeof mod.id === 'string' ? mod : null, team: logo ? { ...team, logo } : team, players, lineup, hash };
  if (!validPack(pack)) throw new Error('в клубе меньше пяти полевых игроков или нет вратаря');
  return JSON.stringify(pack);
}
/** validPack for C# (a club from the other device is checked before it is used). */
export function checkPack(text: string): boolean { try { return validPack(JSON.parse(text)); } catch { return false; } }

/** The guest's picture runs this far behind the newest frame (OnlineMatch GUEST_DELAY). */
const GUEST_DELAY = 0.1;
const STEP = 1 / 60;
const COMMANDS = ['change', 'changeF', 'changeD', 'timeout', 'pull', 'forecheck', 'breakout'];

function padOf(raw: any, rink: PlayRink | null): PadState {
  if (!raw || typeof raw !== 'object' || Array.isArray(raw) ||
      !Number.isFinite(raw.mx) || !Number.isFinite(raw.my) || Math.abs(raw.mx) > 1 || Math.abs(raw.my) > 1 ||
      (raw.sx !== undefined && (!Number.isFinite(raw.sx) || Math.abs(raw.sx) > 1)) ||
      (raw.sy !== undefined && (!Number.isFinite(raw.sy) || Math.abs(raw.sy) > 1)) ||
      ['sprint', 'shoot', 'deke', 'pass', 'swap', 'faceoff'].some(k => typeof raw[k] !== 'boolean')) throw new Error('Недопустимое управление');
  const pad: PadState = { ...NO_PAD, mx: raw.mx, my: raw.my, sx: raw.sx ?? 0, sy: raw.sy ?? 0, sprint: raw.sprint, shoot: raw.shoot, deke: raw.deke, pass: raw.pass, swap: raw.swap, faceoff: raw.faceoff };
  return rink ? { ...pad, ...extraPad(raw, rink) } : pad;
}
/** A pad from the other device (the host plays it): only sane values reach the rink. */
function cleanPad(p: any): PadState | null {
  if (!p || typeof p !== 'object' || Array.isArray(p)) return null;
  const n = (v: unknown, lim = 1) => (typeof v === 'number' && Number.isFinite(v) ? Math.max(-lim, Math.min(lim, v)) : 0);
  const out: Record<string, unknown> = { ...NO_PAD };
  for (const [k, v] of Object.entries(p)) {
    if (typeof v === 'boolean') out[k] = v;
    else if (k === 'mx' || k === 'my' || k === 'sx' || k === 'sy') out[k] = n(v);
    else if (k === 'dekeSide') out[k] = v === 1 || v === -1 ? v : 0;
    else if (k === 'dekeKind') out[k] = typeof v === 'string' && v.length < 12 ? v : undefined;
    else if (k === 'aimAt') out[k] = v && typeof v === 'object' && Number.isFinite((v as { x: number }).x) && Number.isFinite((v as { y: number }).y)
      ? { x: n((v as { x: number }).x, 200), y: n((v as { y: number }).y, 200), ...(Number.isFinite((v as { h?: number }).h) ? { h: n((v as { h: number }).h, 10) } : {}) } : null;
    else if (typeof v === 'number' && Number.isFinite(v)) out[k] = n(v, 1e6);
  }
  return out as unknown as PadState;
}

type Clip = { tau: number; period: number; clip: ReplayClip | null };

/**
 * One device's side of the online match. packs: [the host's club, the guest's club]; settings: the lobby's.
 */
export function createOnline(packsText: string, settingsText: string, role: string) {
  const packs = JSON.parse(packsText) as [TeamPack, TeamPack], settings = JSON.parse(settingsText) as MatchSettings;
  if (role !== 'host' && role !== 'guest') throw new Error('Недопустимая роль');
  if (!Array.isArray(packs) || packs.length !== 2 || !validPack(packs[0]) || !validPack(packs[1])) throw new Error('Клубы матча повреждены');
  if (!settings || ![1, 3, 5, 8, 12, 20].includes(settings.periodMinutes) || !['period', 'real', 2, 4].includes(settings.penaltyClock as never) || ![0, 1].includes(settings.hostSide))
    throw new Error('Недопустимые настройки матча');
  const ctx = buildCtx(packs, settings, role);
  const { home, away, players, mySide } = ctx;
  const outbox: string[] = [];
  let events: PlayOut[] = [], toasts: { id: number; text: string; tone: string }[] = [], toastN = 0;
  let shown: PlayRink | null = null, init: Omit<BlockInit, 'ids'> | null = null;
  let pres = -1, loadingTicks = 0, autoNext = '';
  const clips: Clip[] = [];
  const toast = (text: string, tone = 'info') => { toasts.push({ id: ++toastN, text, tone }); if (toasts.length > 6) toasts = toasts.slice(-6); };
  const send = (m: NetMsg) => {
    if (m.t === 'block') init = m.init;
    outbox.push(JSON.stringify(m));
  };
  // the goal clips are cut while the period's rink still has their frames (OnlineMatch keepClips)
  const keepClips = (v: MatchView) => {
    if (!shown) return;
    for (const g of v.goals) if (g.period === v.period && !clips.some(c => Math.abs(c.tau - g.tau) < 1e-6 && c.period === g.period)) clips.push({ tau: g.tau, period: g.period, clip: shown.goalClip(g.tau) });
  };
  const ev = {
    view: (v: MatchView) => { if (v.phase !== 'playing' && v.phase !== 'loading') keepClips(v); },
    rink: (k: PlayRink | null) => { if (k) { shown = k; pres = -1; loadingTicks = 0; } },
    out: (o: PlayOut[]) => { for (const x of o) { events.push(x); const t = outToast(x, mySide, players); if (t) toast(t.text, t.tone); } },
    toast: (t: string) => toast(t),
  };
  const side: MatchSide = role === 'host' ? new HostMatch(ctx, send, ev) : new GuestMatch(ctx, send, ev);
  const host = side instanceof HostMatch ? side : null, guest = side instanceof GuestMatch ? side : null;
  // the guest learns the block from the host's message
  const receiveOne = (m: NetMsg) => {
    if (m.t === 'block' && guest) init = m.init;
    if (m.t === 'pad') { const p = cleanPad((m as { p: unknown }).p); if (p) side.onMessage({ t: 'pad', p }); return; }
    side.onMessage(m);
  };
  if (host) host.begin();
  const metadata = JSON.stringify({ home, away, players, userSide: mySide, kits: kitsOf(home, away), online: { role, hostSide: settings.hostSide } });
  const roster: { id: string; side: 0 | 1; goalie: boolean; rating: number | null }[] = [], seen = new Set<string>();
  ([0, 1] as const).forEach((s) => {
    const L = ctx.lineups[s];
    const add = (id: string | null | undefined, goalie: boolean) => { if (id && !seen.has(id)) { seen.add(id); roster.push({ id, side: s, goalie, rating: players[id]?.overall ?? null }); } };
    [...L.F.flat(), ...L.D.flat(), L.u20F, L.u20D, ...L.pp1, ...L.pp2, ...L.pk1, ...L.pk2].forEach((id) => add(id, false));
    add(L.starterG, true); add(L.backupG, true);
  });
  const introRoster = JSON.stringify({ roster, captains: [null, null] });

  const over = () => side.view.status === 'done' && (side.view.phase === 'final' || side.view.phase === 'shootout');
  const phaseOf = () => over() ? 'done' : side.view.phase === 'break' ? 'break' : 'playing';
  /** The picture's moment: the host shows its newest step, the guest a little behind the host's newest frame. */
  const shownTau = () => {
    const k = shown;
    if (!k) return 0;
    if (host || !k.frames.length) return k.tau;
    const f = k.frames;
    return Math.max(f[0].tau, Math.min(f[f.length - 1].tau, pres < 0 ? k.tau : pres));
  };
  /** The scoreboard clock of the picture's moment (the guest's runs behind the host's newest frame). */
  const clockAt = (k: PlayRink, t: number) => {
    const f = k.frames;
    if (!f.length) return k.clock;
    let lo = 0, hi = f.length - 1;
    if (t >= f[hi].tau) return f[hi].clock;
    while (hi - lo > 1) { const m = (lo + hi) >> 1; if (f[m].tau <= t) lo = m; else hi = m; }
    return f[lo].clock;
  };
  function state(drain: boolean) {
    const v = side.view, k = shown, phase = phaseOf();
    const kind = init?.kind ?? 'reg';
    const live = v.phase === 'playing' && !!k;
    const tau = shownTau();
    const frame = k ? k.frameAt(tau) : null;
    const out = { events: drain ? events : [], toasts: drain ? toasts : [] };
    if (drain) { events = []; toasts = []; }
    const away: [boolean, boolean] = v.away ?? [false, false], ready: [boolean, boolean] = v.ready ?? [false, false];
    return JSON.stringify({
      phase, kind, period: kind === 'so' && phase !== 'done' ? init?.period ?? v.period : v.period, flip: !!init?.flip && kind !== 'so',
      tau, clock: k ? (guest ? clockAt(k, tau) : k.clock) : 0, length: k?.len ?? settings.periodMinutes * 60, ended: phase === 'done',
      score: live && k ? [k.score[0], k.score[1]] : v.score, shots: side.shots(), hits: v.hits, periodScores: v.periodScores,
      men: k ? k.men() : [5, 5], boxed: k ? k.boxed() : [[], []], frame, hud: k ? k.hud(0) : null, aim: k ? k.aimMarker(0) : null,
      bench: !k || kind === 'so' ? null : { line: k.lineOn(mySide), energy: k.shiftEnergy(mySide), pulled: k.pulled[mySide], forecheck: k.forecheck[mySide], breakout: k.breakout[mySide], timeout: k.timeoutNow(), timeouts: k.timeoutLeft },
      shootout: k ? k.shootout : null, attempts: k ? k.soAttempts : [], events: out.events,
      online: { role, view: v.phase, status: v.status, ready: [ready[mySide], ready[1 - mySide]], away: [away[mySide], away[1 - mySide]], held: !!v.held,
        waiting: v.phase === 'loading', toasts: out.toasts, beyond: v.beyond, timeouts: v.timeouts ?? null, goals: v.goals.length },
    });
  }
  /** The final whistle of a shootout: its board waits for both players on the web; this screen goes straight to the final. */
  const maybeAutoNext = () => {
    const key = `${side.view.phase}:${side.view.status}`;
    if (side.view.phase === 'shootout' && side.view.status === 'done' && autoNext !== key && !side.view.ready[mySide]) { autoNext = key; side.next(); }
  };
  const report = (live: boolean) => {
    const v = side.view;
    if (host) {
      const sim = host.sim, block = host.rink ?? shown;
      // init survives the final transition; shown still owns the completed shootout's attempts.
      const shootout = (init?.kind === 'so' || host.rink?.opts.kind === 'so' || block?.opts.kind === 'so') && (live || v.phase === 'shootout' || v.phase === 'final');
      const period = shootout && live ? block?.opts.period ?? init?.period ?? sim.period + 1 : sim.period;
      const attempts = shootout ? block?.soAttempts ?? [] : [];
      const tally = shootout ? soTally(attempts) : null;
      return JSON.stringify({ phase: live ? 'playing' : phaseOf(), period, score: sim.score,
        periodScores: periodScoresForReport(sim.periodScores, sim.score, period, live, tally ?? undefined),
        stats: sim.stats, shotMap: sim.shotMap, events: sim.events.filter(e => e.type === 'goal' || e.type === 'penalty'),
        carry: !live && v.phase === 'break' ? playedCarryReport(sim.playedBox(), sim.sec) : [[], []],
        attempts, shootout: tally });
    }
    // the guest has the host's view only: the score, shots, hits and the goals and penalties. The mirrored
    // rink supplies the shootout tally even when the peer sent an older view without the active row.
    const evs = v.events.filter(e => e.type === 'goal' || e.type === 'penalty');
    const pim = [0, 1].map(s => evs.filter(e => e.type === 'penalty' && (e.team === (s ? away.id : home.id))).reduce((sum, e) => sum + (e.pim ?? 2), 0));
    const pp = [0, 1].map(s => evs.filter(e => e.type === 'goal' && (e.team === (s ? away.id : home.id)) && e.strength === 'PP').length);
    const block = shown;
    const shootout = (init?.kind === 'so' || block?.opts.kind === 'so') && (live || v.phase === 'shootout' || v.phase === 'final');
    const period = shootout && live ? init?.period ?? block?.opts.period ?? v.period + 1 : v.period;
    const attempts = shootout ? block?.soAttempts ?? [] : [];
    const localTally = shootout ? soTally(attempts) : null;
    const periodScores = periodScoresForReport(v.periodScores, v.score, period, live, localTally ?? undefined);
    // A new host publishes the active row before the guest's mirrored tick catches up. Keep that authoritative
    // row (and its tally); an older host without the row gets the mirror-derived row instead.
    const publishedActive = live && shootout && v.periodScores.length >= period;
    const tally = publishedActive ? periodScores[periodScores.length - 1] : localTally;
    return JSON.stringify({ phase: live ? 'playing' : phaseOf(), period, score: v.score, periodScores,
      stats: [0, 1].map(s => ({ shots: v.shots[s], hits: v.hits[s], pim: pim[s], ppGoals: pp[s], ppChances: 0 })),
      events: evs, carry: [[], []], attempts, shootout: tally });
  };
  const goalClips = () => side.view.goals.map(g => clips.find(c => Math.abs(c.tau - g.tau) < 1e-6 && c.period === g.period)?.clip ?? null);

  return {
    metadata: () => metadata,
    introRoster: () => introRoster,
    outroSpec: () => JSON.stringify({ spec: over() ? side.view.outro ?? null : null }),
    snapshot: () => state(false),
    /** The peer's lines (one message each, '\n'-separated). */
    receive: (text: string) => {
      for (const line of String(text).split('\n')) {
        if (!line) continue;
        let m: NetMsg | null = null;
        try { const x = JSON.parse(line); if (x && typeof x === 'object' && typeof x.t === 'string') m = x; } catch { /* not ours */ }
        if (m) receiveOne(m);
      }
      maybeAutoNext();
    },
    /** This side's lines for the peer since the last call ('\n'-separated, empty: none). */
    outbox: () => { const s = outbox.join('\n'); outbox.length = 0; return s; },
    /** One 1/60-second step: the host plays it with this player's pad, the guest sends the pad and moves its picture. */
    tick: (padText: string) => {
      const raw = JSON.parse(padText), k = shown;
      const live = side.view.phase === 'playing' && !!k;
      const pad = live && raw && raw.idle !== true ? padOf(raw, k) : NO_PAD;
      if (side.view.phase === 'loading' && k) {
        loadingTicks++;
        // this screen is ready at once (Godot builds its figures with the screen); a slow peer is not waited for forever
        if (host) { if (loadingTicks === 1) side.loaded(); if (loadingTicks > 20 * 60) host.forceStart(); }
        else if (loadingTicks % 15 === 1) side.loaded();
      }
      if (host) host.advance(STEP, pad);
      else if (guest && k) {
        if (live) guest.pad(pad, Date.now());
        const f = k.frames;
        if (f.length) {
          const held = !!side.view.held, target = held ? f[f.length - 1].tau : k.tau - GUEST_DELAY;
          pres = pres < 0 || Math.abs(pres - target) > 0.6 ? target : held ? Math.min(target, pres + STEP * 3) : pres + STEP + (target - pres - STEP) * 0.08;
        }
      }
      maybeAutoNext();
      return state(true);
    },
    command: (name: string) => {
      if (!COMMANDS.includes(name)) throw new Error('Неизвестная команда скамейки');
      if (side.view.phase !== 'playing' || init?.kind === 'so') throw new Error('Команда скамейки сейчас недоступна');
      side.command(name as MatchCommand);
      return JSON.stringify({ result: null });
    },
    /** Ready for the next period (the host starts it once both are). */
    next: () => { side.next(); return state(false); },
    /** This player in his menu: the match goes on, the AI skates his team meanwhile. */
    pause: (on: boolean) => { side.pause(!!on); },
    /** This screen holds the play (the entrance): the host waits for both screens. */
    hold: (on: boolean) => { side.hold(!!on); },
    report: () => { if (side.view.phase === 'playing' || side.view.phase === 'loading') throw new Error('Протокол доступен в перерыве или после матча'); return report(false); },
    liveReport: () => { if (side.view.phase !== 'playing') throw new Error('Текущий протокол сейчас недоступен'); return report(true); },
    goalReplays: () => {
      if (side.view.phase === 'playing' || side.view.phase === 'loading') throw new Error('Повторы доступны в перерыве или после матча');
      return JSON.stringify({ goals: goalClips().map(clip => ({ available: !!clip, ...goalClipBounds(clip), reason: clip ? null : 'unavailable' })) });
    },
    goalReplay: (index: number) => {
      const list = goalClips();
      if (!Number.isInteger(index) || index < 0 || index >= list.length) throw new Error('Недопустимый номер гола');
      return JSON.stringify({ clip: list[index] });
    },
    lastGoalReplay: () => { throw new Error('В сетевом матче повторы — в перерыве'); },
    liveGoalCount: () => { throw new Error('В сетевом матче повторы — в перерыве'); },
    liveGoalList: () => { throw new Error('В сетевом матче повторы — в перерыве'); },
    liveGoalReplay: () => { throw new Error('В сетевом матче повторы — в перерыве'); },
    shooters: () => JSON.stringify({ available: false }),
    setShooters: () => { throw new Error('В сетевом матче исполнителей выбирает тренер'); },
    simRest: () => { throw new Error('Сетевой матч не досимулируется'); },
    finished: () => { throw new Error('Сетевой матч не сохраняется'); },
  };
}
