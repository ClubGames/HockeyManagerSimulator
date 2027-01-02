// Live report rows on both online peers: regulation, overtime, and a real played shootout.
// The seed and input pattern are deterministic; the wire has a small lag just like the smoke test.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';

const bundle = readFileSync('godot/assets/runtime/online-match.js', 'utf8');
function device(seed) {
  const context = vm.createContext({ Date });
  vm.runInContext(`let s=${seed}>>>0;Math.random=()=>((s=(Math.imul(s,1664525)+1013904223)>>>0)/4294967296)`, context);
  vm.runInContext(bundle, context);
  return context.HockeyOnlineMatch;
}
const lib = device(1);
const roster = JSON.parse(readFileSync('godot/assets/reference/builtin-career-roster.json', 'utf8'));
const [home, away] = roster.teams, text = JSON.stringify(roster);
const packs = JSON.stringify([
  JSON.parse(lib.packClub(text, home.id, JSON.stringify({ id: 'HL', name: 'HL', version: '1' }), '')),
  JSON.parse(lib.packClub(text, away.id, 'null', '')),
]);
const settings = JSON.stringify({ periodMinutes: 1, penaltyClock: 'period', hostSide: 0 });
class Wire {
  constructor(lag) { this.lag = lag; this.queue = []; }
  push(text, now) { if (text) this.queue.push([now + this.lag, text]); }
  take(now) { const out = []; while (this.queue.length && this.queue[0][0] <= now) out.push(this.queue.shift()[1]); return out.join('\n'); }
}
// Simulate an older host for the first live view of each period. Later views are new-style, so the
// regression covers both the mirror fallback and preservation of an already-published active row.
const legacyPeriods = new Set();
function legacyView(text) {
  return text.split('\n').filter(Boolean).map(line => {
    const message = JSON.parse(line);
    if (message.t === 'view' && message.v.phase === 'playing' &&
        message.v.periodScores.length === message.v.period && !legacyPeriods.has(message.v.period)) {
      message.v.periodScores = message.v.periodScores.slice(0, -1);
      legacyPeriods.add(message.v.period);
    }
    return JSON.stringify(message);
  }).join('\n');
}
const pad = i => JSON.stringify({
  mx: Math.sin((i + 17) / 79), my: Math.cos((i + 23) / 97), sprint: i % 200 < 45,
  shoot: i % 257 >= 30 && i % 257 < 44, pass: i % 337 === 60, swap: i % 431 === 0,
  faceoff: i % 13 === 0, deke: i % 293 === 0,
});
const tally = attempts => attempts.reduce((t, a) => { if (a.goal) t[a.side]++; return t; }, [0, 0]);
function checkLive(report, state, label) {
  assert.equal(report.phase, 'playing', `${label}: wrong report phase`);
  assert.equal(report.period, state.period, `${label}: wrong active period`);
  assert.equal(report.periodScores.length, state.period, `${label}: missing active period row`);
  assert.deepEqual(report.score, state.score, `${label}: score differs from the live picture`);
  if (state.kind === 'so') {
    assert(Array.isArray(report.shootout), `${label}: shootout tally missing`);
    assert.deepEqual(report.periodScores.at(-1), report.shootout, `${label}: shootout row is not the series tally`);
    if (label === 'host') assert.deepEqual(report.shootout, tally(report.attempts), 'host tally is not derived from soAttempts');
  } else {
    assert.deepEqual(report.periodScores.reduce((s, p) => [s[0] + p[0], s[1] + p[1]], [0, 0]), report.score,
      `${label}: regulation/overtime rows do not sum to the score`);
  }
}

const H = device(7).createOnline(packs, settings, 'host');
const G = device(7).createOnline(packs, settings, 'guest');
const toG = new Wire(2), toH = new Wire(2);
let h = JSON.parse(H.snapshot()), g = JSON.parse(G.snapshot());
let lastBlock = '', liveReads = 0, guestReads = 0, shootoutReads = 0, nonzeroShootoutReads = 0;
const seen = new Set();
for (let i = 0; i < 100000 && !(h.ended && g.ended); i++) {
  const hTick = JSON.parse(H.tick(pad(i))), gTick = JSON.parse(G.tick(pad(i)));
  toG.push(legacyView(H.outbox()), i); toH.push(G.outbox(), i);
  const a = toG.take(i), b = toH.take(i);
  if (a) G.receive(a); if (b) H.receive(b);
  h = JSON.parse(H.snapshot()); g = JSON.parse(G.snapshot());
  if (h.phase === 'break' && g.phase === 'break') { H.next(); G.next(); }
  if (h.phase !== 'playing' || g.phase !== 'playing' || h.online.waiting || g.online.waiting) continue;
  const block = `${h.kind}:${h.period}`;
  const soAttempt = hTick.events.some(e => e.type === 'soAttempt') || gTick.events.some(e => e.type === 'soAttempt');
  if (block === lastBlock && i % 500 !== 0 && !soAttempt) continue;
  lastBlock = block;
  const beforeH = H.snapshot(), beforeG = G.snapshot();
  const hr = JSON.parse(H.liveReport()), gr = JSON.parse(G.liveReport());
  assert.equal(H.snapshot(), beforeH, 'host report advanced the match');
  assert.equal(G.snapshot(), beforeG, 'guest report advanced the match');
  checkLive(hr, h, 'host'); checkLive(gr, g, 'guest');
  liveReads++; guestReads++;
  seen.add(h.kind === 'so' ? 'so' : h.period > 3 ? 'ot' : 'reg');
  if (h.kind === 'so') {
    shootoutReads++;
    if (hr.shootout[0] + hr.shootout[1] > 0) nonzeroShootoutReads++;
  }
}
assert(h.ended && g.ended, `match did not finish (host ${h.phase}, guest ${g.phase})`);
assert(seen.has('reg') && seen.has('ot') && seen.has('so'), `missing live block coverage: ${[...seen]}`);
assert(liveReads > 0 && guestReads > 0 && shootoutReads > 0 && nonzeroShootoutReads > 0, 'missing host/guest or nonzero shootout report coverage');
// The completed report retains the attempts and the series row; the bonus is in score, not another period goal.
const hr = JSON.parse(H.report()), gr = JSON.parse(G.report());
assert.deepEqual(hr.periodScores, gr.periodScores, 'final host/guest period rows differ');
assert.deepEqual(hr.attempts, gr.attempts, 'final host/guest shootout attempts differ');
assert.deepEqual(hr.periodScores.at(-1), hr.shootout, 'final shootout row is not the tally');
assert.equal(hr.score[0] + hr.score[1] - hr.periodScores.slice(0, -1).reduce((s, p) => s + p[0] + p[1], 0), 1,
  'the shootout bonus should be exactly one final score point');
console.log(`Online live report: ${liveReads} paired reads (${guestReads} guest), ${shootoutReads} shootout reads, nonzero tally ${nonzeroShootoutReads}; final ${hr.score.join(':')}.`);
