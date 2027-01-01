// The online match of the Godot build (godot/runtime/online-match.ts → assets/runtime/online-match.js):
// 1. two Godot sides (host and guest, each in its own JS context as on two devices) play a whole match over the
//    wire's lines — the guest's picture follows the host's, the guest's pad steers its own skater, the intermissions
//    wait for both players, both screens end with the same result;
// 2. the web's own HostMatch / GuestMatch (src/net/match.ts, bundled here as the web app has it) plays a Godot side
//    both ways — the Godot build and the web / Android / Windows apps speak the same match.
import { readFileSync, writeFileSync, mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import vm from 'node:vm';
import assert from 'node:assert/strict';
import { build } from 'esbuild';

const bundle = readFileSync('godot/assets/runtime/online-match.js', 'utf8');
const device = () => { const c = vm.createContext({ Date }); vm.runInContext(bundle, c); return c.HockeyOnlineMatch; };
const roster = JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json', 'utf8'));
const lib = device();
const [t0, t1] = roster.teams;
const text = JSON.stringify(roster);
const packA = lib.packClub(text, t0.id, JSON.stringify({ id: 'HL_2627', name: 'ХЛ', version: '1' }), 'data:image/png;base64,iVBORw0KGgo=');
const packB = lib.packClub(text, t1.id, 'null', '');
assert(lib.checkPack(packA) && lib.checkPack(packB), 'packed clubs are not valid');
assert.equal(JSON.parse(packA).team.logo, 'data:image/png;base64,iVBORw0KGgo=');
assert.equal(lib.checkPack('{"team":{}}'), false);
assert.throws(() => lib.packClub(text, 'nope', 'null', ''), /не найден/);
const packs = JSON.stringify([JSON.parse(packA), JSON.parse(packB)]);
const idle = { mx: 0, my: 0, sprint: false, shoot: false, deke: false, pass: false, swap: false, faceoff: false };

/** A test player: his skater goes for the net he attacks and shoots from close in (a shootout waits for each team's own
 *  shooter, so the match ends only if both players do shoot). */
function player(st, side, i) {
  const me = st.frame?.skaters?.find(s => s.id === st.hud?.ctl);
  if (!me) return { ...idle, mx: Math.sin(i / 60 + side), my: Math.cos(i / 90), sprint: i % 180 < 50 };
  const right = (side === 0) !== !!st.flip, nx = right ? 89 : 11, dx = nx - me.pos.x, dy = 50 - me.pos.y, d = Math.hypot(dx, dy) || 1;
  const close = Math.abs(dx) < 16 && Math.abs(dy) < 25;
  return { ...idle, mx: dx / d, my: dy / d, sprint: !close, shoot: close && i % 40 < 12, pass: i % 211 === 0 };
}
/** Messages on the way, `lag` steps late (a Wi-Fi hop). */
class Wire { constructor(lag) { this.lag = lag; this.q = []; } push(text, now) { if (text) this.q.push([now + this.lag, text]); } take(now) { const out = []; while (this.q.length && this.q[0][0] <= now) out.push(this.q.shift()[1]); return out.join('\n'); } }

// 1. Godot host ↔ Godot guest, a whole match
{
  const settings = JSON.stringify({ periodMinutes: 1, penaltyClock: 'period', hostSide: 1 });
  const H = device().createOnline(packs, settings, 'host'), G = device().createOnline(packs, settings, 'guest');
  const meta = JSON.parse(G.metadata());
  assert.equal(meta.userSide, 0, 'the guest of a host playing away is the home side');
  assert(meta.home.id.startsWith('0~') && meta.away.id.startsWith('1~'));
  assert.equal(meta.home.short, t1.short, 'hostSide 1: the guest\'s club is at home');
  const toG = new Wire(3), toH = new Wire(2);
  let h = JSON.parse(H.snapshot()), g = JSON.parse(G.snapshot()), breaks = 0, guestCtl = 0, lagSum = 0, lagN = 0, waitChecked = false, gEvents = 0, hEvents = 0, steps = 0;
  for (let i = 0; i < 80000 && !(h.ended && g.ended); i++, steps++) {
    const hp = player(h, 1, i), gp = player(g, 0, i);
    h = JSON.parse(H.tick(JSON.stringify(hp)));
    g = JSON.parse(G.tick(JSON.stringify(gp)));
    hEvents += h.events.length; gEvents += g.events.length;
    toG.push(H.outbox(), i); toH.push(G.outbox(), i);
    const a = toG.take(i), b = toH.take(i);
    if (a) G.receive(a); if (b) H.receive(b);
    if (h.phase === 'playing' && !h.online.waiting && g.phase === 'playing' && !g.online.waiting && g.frame) {
      lagSum += h.tau - g.tau; lagN++;
      if (g.hud?.ctl) { assert(g.hud.ctl.startsWith('0~'), `the guest steers ${g.hud.ctl}, not one of his own`); guestCtl++; }
      if (h.hud?.ctl) assert(h.hud.ctl.startsWith('1~'), `the host steers ${h.hud.ctl}, not one of his own`);
    }
    if (h.phase === 'break' && g.phase === 'break' && h.online.ready[0] === false) {
      breaks++;
      assert.deepEqual(g.score, h.score, 'the intermission score differs');
      const hr = JSON.parse(H.report()), gr = JSON.parse(G.report());
      assert.deepEqual(gr.score, hr.score); assert.deepEqual(gr.periodScores, hr.periodScores);
      assert.deepEqual(gr.stats.map(s => s.shots), hr.stats.map(s => s.shots));
      H.next();
      if (!waitChecked) {
        // the host is ready, the guest is not: the next period waits for him
        for (let k = 0; k < 40; k++) { h = JSON.parse(H.tick(JSON.stringify(idle))); G.tick(JSON.stringify(idle)); toG.push(H.outbox(), i); toH.push(G.outbox(), i); G.receive(toG.take(i + 100)); H.receive(toH.take(i + 100)); }
        assert.equal(h.phase, 'break', 'the host went on without the guest'); assert.deepEqual(h.online.ready, [true, false]);
        g = JSON.parse(G.snapshot()); assert.deepEqual(g.online.ready, [false, true], 'the guest does not see the host ready');
        waitChecked = true;
      }
      G.next();
    }
  }
  if (!(h.ended && g.ended)) console.log(steps, JSON.stringify(h.online), h.period, h.kind, h.clock, JSON.stringify(g.online));
  assert(h.ended && g.ended, `the match did not end on both screens (host ${h.phase}, guest ${g.phase})`);
  assert.deepEqual(g.score, h.score, 'the final score differs');
  assert(breaks >= 2, 'fewer than two intermissions');
  assert(guestCtl > 1000, 'the guest never had his skater');
  const lag = lagSum / lagN;
  assert(lag > 0.05 && lag < 0.4, `the guest\'s picture lags ${lag.toFixed(3)} s`);
  const hs = JSON.parse(H.outroSpec()).spec, gs = JSON.parse(G.outroSpec()).spec;
  assert(hs && gs, 'no outro'); assert.deepEqual(gs, hs, 'the outro differs');
  const hr = JSON.parse(H.report()), gr = JSON.parse(G.report());
  assert.deepEqual(gr.score, hr.score);
  assert.equal(gr.events.filter(e => e.type === 'goal').length, hr.events.filter(e => e.type === 'goal').length, 'the goals differ');
  const hc = JSON.parse(H.goalReplays()).goals, gc = JSON.parse(G.goalReplays()).goals;
  assert.equal(gc.length, hc.length);
  assert(gc.filter(x => x.available).length >= Math.min(1, hc.length), 'the guest has no goal clips');
  if (gc.length) assert(JSON.parse(G.goalReplay(0)).clip !== undefined);
  assert.throws(() => H.simRest(), /не досимулируется/);
  assert.equal(JSON.parse(H.shooters()).available, false);
  console.log(`Godot ↔ Godot: ${steps} steps, ${h.score.join(':')}${h.online.beyond ? ' ' + h.online.beyond : ''}, ${breaks} breaks, guest lag ${lag.toFixed(3)} s, ${gc.filter(x => x.available).length}/${gc.length} guest clips, events ${hEvents}/${gEvents}.`);
}

// 2. The web's own match code against a Godot side, both ways (one period each).
const dir = mkdtempSync(join(tmpdir(), 'online-web-'));
const entry = join(dir, 'entry.ts');
writeFileSync(entry, `export { buildCtx, HostMatch, GuestMatch } from '${process.cwd()}/src/net/match';\nexport { NO_PAD } from '${process.cwd()}/src/game/playRink';\nexport { validPack } from '${process.cwd()}/src/net/teamPack';\nexport { periodScoresForReport } from '${process.cwd()}/src/game/periodReport';\n`);
const webFile = join(dir, 'web.cjs');
await build({ entryPoints: [entry], bundle: true, platform: 'node', format: 'cjs', outfile: webFile, logLevel: 'error', define: { 'import.meta.env.DEV': 'false' } });
const web = (await import(webFile)).default;
assert(web.validPack(JSON.parse(packA)), 'the web refuses the Godot build\'s club');
// Existing peers may omit the active row; new peers must not duplicate or overwrite one already published.
assert.deepEqual(web.periodScoresForReport([[1, 0]], [2, 0], 2, true), [[1, 0], [1, 0]]);
assert.deepEqual(web.periodScoresForReport([[1, 0]], [1, 1], 2, true, [1, 0]), [[1, 0], [1, 0]]);
assert.deepEqual(web.periodScoresForReport([[1, 0], [1, 0]], [1, 1], 2, true, [0, 1]), [[1, 0], [1, 0]]);

function webSide(role, settings) {
  const out = [], ctx = web.buildCtx(JSON.parse(packs), settings, role);
  const ev = { view() {}, rink() {}, out() {}, toast() {} };
  const side = role === 'host' ? new web.HostMatch(ctx, (m) => out.push(JSON.stringify(m)), ev) : new web.GuestMatch(ctx, (m) => out.push(JSON.stringify(m)), ev);
  return { side, ctx, take: () => { const s = out.join('\n'); out.length = 0; return s; } };
}
for (const godotRole of ['guest', 'host']) {
  const settings = { periodMinutes: 1, penaltyClock: 'real', hostSide: 0 };
  const W = webSide(godotRole === 'guest' ? 'host' : 'guest', settings), D = device().createOnline(packs, JSON.stringify(settings), godotRole);
  if (W.side instanceof web.HostMatch) W.side.begin();
  let d = JSON.parse(D.snapshot()), loadedSent = false, steps = 0, ctl = 0;
  // (each player shoots now and then while he has the puck: a penalty shot stops the clock until its shooter shoots)
  for (let i = 0; i < 20000; i++, steps++) {
    const shoot = i % 90 < 8, wCarry = W.side.rink?.hud?.(0)?.context === 'carry';
    const pad = { ...idle, mx: Math.sin(i / 50), my: Math.cos(i / 80), sprint: i % 120 < 30, shoot: shoot && d.hud?.context === 'carry' };
    d = JSON.parse(D.tick(JSON.stringify(pad)));
    if (W.side instanceof web.HostMatch) { if (W.side.view.phase === 'loading' && !loadedSent) { W.side.loaded(); loadedSent = true; } W.side.advance(1 / 60, { ...web.NO_PAD, shoot: shoot && wCarry }); }
    else { if (W.side.view.phase === 'loading') W.side.loaded(); if (W.side.rink) W.side.pad({ ...web.NO_PAD, mx: 1, my: 0, shoot: shoot && wCarry }, i * 16.7); }
    const a = W.take(), b = D.outbox();
    if (a) D.receive(a);
    for (const line of b.split('\n')) if (line) W.side.onMessage(JSON.parse(line));
    if (d.phase === 'playing' && !d.online.waiting && d.hud?.ctl) { assert(d.hud.ctl.startsWith('0~') === (godotRole === 'host'), `the Godot ${godotRole} steers ${d.hud.ctl}`); ctl++; }
    if (W.side.view.phase === 'break' && d.phase === 'break') break;
  }
  if (W.side.view.phase !== 'break') console.log(steps, d.phase, d.kind, d.clock, JSON.stringify(d.online), JSON.stringify(d.hud), W.side.rink?.ps ? 'penalty shot live' : '');
  assert.equal(W.side.view.phase, 'break', `web ${godotRole === 'guest' ? 'host' : 'guest'}: the first period did not end (${W.side.view.phase})`);
  assert.equal(d.phase, 'break', `Godot ${godotRole}: the first period did not end`);
  assert.deepEqual(d.score, W.side.view.score, 'the score differs between the web and Godot');
  assert(ctl > 500, `the Godot ${godotRole} had no skater`);
  if (godotRole === 'guest') assert(W.side.rink === null && W.side.sim.period === 1);
  console.log(`web ${godotRole === 'guest' ? 'host' : 'guest'} ↔ Godot ${godotRole}: ${steps} steps, first period ${d.score.join(':')}.`);
}
