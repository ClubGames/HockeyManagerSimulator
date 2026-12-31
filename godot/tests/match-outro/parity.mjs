// The scene after the final siren (matchOutro.ts) against MatchOutro.cs: the plan's phase times, shots, chapters, the Cup's
// holders, the handshake line and the throws, and every skater's pose, the Cup, the show, the officials, the chapter, the
// shot and the camera at many moments of several scenes (a win, a series, the Cup; overtime, a shootout; the home side or
// the visitors winning, either end). Also: godot/runtime/outro-spec.ts (the copy in the runtime) against outroSpecOf.
import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { deepStrictEqual } from 'node:assert';

const dir = mkdtempSync(join(tmpdir(), 'hockey-match-outro-'));
try {
  const bundle = join(dir, 'original.mjs');
  await build({ stdin: { contents: `export * from './src/components/matchOutro.ts'; export { benchSeat, boxSeat, OFFICIALS_DOOR_X } from './src/components/arenaBenches.ts'; export * as Copy from './godot/runtime/outro-spec.ts';`, resolveDir: resolve('.') }, bundle: true, platform: 'node', format: 'esm', outfile: bundle, logLevel: 'silent' });
  const M = await import(pathToFileURL(bundle));
  let seed = 515151; const rnd = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
  // the runtime's copy of outroSpecOf / careerOutroInfo
  for (let i = 0; i < 400; i++) {
    const h = Math.floor(rnd() * 6), a = Math.floor(rnd() * 6), so = rnd() < .2, ot = !so && rnd() < .3;
    const res = { homeScore: h, awayScore: h === a ? a + 1 : a, ot, so, stars: ['A1', 'B2', 'A3', 'B4'].sort(() => rnd() - .5) };
    const series = rnd() < .5 ? null : { high: rnd() < .5 ? 'A' : 'B', low: 'X', wins: [Math.floor(rnd() * 4), Math.floor(rnd() * 4)], final: rnd() < .5 };
    if (series) series.low = series.high === 'A' ? 'B' : 'A';
    const ctx = { home: 'A', away: 'B', series, cup: 'Кубок Гагарина', season: '2026/27', teamOf: id => id[0] };
    deepStrictEqual(M.Copy.outroSpecOf(res, ctx), M.outroSpecOf(res, ctx));
    const st = { playoffs: { series: [{ id: 3, round: 1 + Math.floor(rnd() * 3), high: 'A', low: 'B', wins: [1, 2] }] }, league: { season: '2026/27' } };
    const game = { kind: rnd() < .5 ? 'playoff' : 'regular', seriesId: rnd() < .8 ? 3 : null };
    deepStrictEqual(M.Copy.careerOutroInfo(st, game), M.careerOutroInfo(st, game));
  }
  const HW = 15, NET = 26;
  const P = p => [p.x, p.y, p.z, p.heading, p.speed, p.visible ? 1 : 0, p.walk, p.sit ? 1 : 0, p.cheer, p.pump, p.shake, p.kneel, p.slump, p.trophy, p.noStick ? 1 : 0];
  const N = v => (Number.isNaN(v) ? null : v);
  const kinds = [
    { kind: 'win', winner: 0, flip: false }, { kind: 'win', winner: 1, flip: true, end: 'ot' }, { kind: 'series', winner: 0, flip: true },
    { kind: 'series', winner: 1, flip: false, end: 'ot' }, { kind: 'cup', winner: 0, flip: false }, { kind: 'cup', winner: 1, flip: true, end: 'so' },
    { kind: 'win', winner: 0, flip: false, end: 'so' }, { kind: 'cup', winner: 0, flip: true, short: true },
  ];
  const cases = [];
  for (const k of kinds) {
    const so = k.end === 'so', skaters = [];
    const nets = k.flip ? [NET, -NET] : [-NET, NET];
    for (let side = 0; side < 2; side++) {
      // in a shootout only the goalies are out at the end (both at the same end), everybody else on the bench
      const gx = so ? nets[0] : nets[side];
      skaters.push({ id: `${side}~g`, side, goalie: true, x: gx + (rnd() - .5) * .6, z: (rnd() - .5) * .8, heading: gx > 0 ? Math.PI : 0, onIce: true, starter: true, rating: 70 + Math.floor(rnd() * 20) });
      const onIce = so ? 0 : 5, seats = k.short ? 8 : 15;
      for (let i = 0; i < onIce; i++) skaters.push({ id: `${side}~s${i}`, side, goalie: false, x: (rnd() - .5) * 50, z: (rnd() - .5) * 26, heading: (rnd() - .5) * 6, onIce: true, captain: i === 2, rating: 60 + Math.floor(rnd() * 30) });
      if (!so && side === 1 && k.kind !== 'cup') { const b = M.boxSeat(side, 0); skaters.push({ id: `${side}~box`, side, goalie: false, x: b.x, z: HW - .8, heading: -Math.PI / 2, onIce: true, rating: 66 }); }
      for (let i = 0; i < seats; i++) {
        const s = M.benchSeat(side, (i * 5 + 2) % 16);
        skaters.push({ id: `${side}~r${i}`, side, goalie: i === seats - 1, x: s.x, z: s.z, heading: Math.PI / 2 * (s.z < 0 ? -1 : 1), onIce: false, captain: so && i === 3, rating: 50 + Math.floor(rnd() * 35) });
      }
    }
    const winners = skaters.filter(s => s.side === k.winner && !s.goalie);
    const spec = { winner: k.winner, kind: k.kind, score: k.winner ? [2, 3] : [4, 1], end: k.end, star: winners[Math.floor(rnd() * winners.length)].id,
      series: k.kind === 'win' ? undefined : (k.winner ? [2, 4] : [4, 3]), cup: k.kind === 'cup' ? 'Кубок Гагарина' : undefined, season: '2026/27' };
    const plan = M.planOutro(spec, skaters, nets), T = plan.t;
    const places = [0, 1, 2, 3].map(() => ({ x: (rnd() - .5) * 30, z: (rnd() - .5) * 20 }));
    const times = [];
    for (let t = .013; t <= T.length + 1; t += .41) times.push(t);
    for (const key of Object.keys(T)) if (!Number.isNaN(T[key])) for (const d of [-.01, .01, .6, 1.7]) times.push(T[key] + d); // (not on a boundary itself)
    for (const s of plan.shots) times.push(s.t0 + .05, s.t0 + .3, s.t1 - .05);
    if (plan.line) for (let u = .05; u < 1; u += .1) times.push(plan.line.t0 + (plan.line.t1 - plan.line.t0) * u);
    const samples = times.filter(t => t >= 0).map(t => {
      const poses = M.outroPoses(plan, t);
      const cup = M.outroCup(plan, t), sh = M.outroShow(plan, t), cam = M.outroCamera(plan, t, poses), ch = M.outroChapter(plan, t), shot = M.outroShotAt(plan, t);
      return {
        t, poses: Object.fromEntries([...poses].map(([id, p]) => [id, P(p)])),
        cup: [cup.holder, cup.onTable ? 1 : 0, cup.table, cup.carpet], show: [sh.level, sh.burst, sh.confetti, sh.flashes],
        officials: M.outroOfficials(plan, t, places).map(o => [o.x, o.z, o.heading, o.speed, o.visible ? 1 : 0, o.walk]),
        chapter: [ch.t0, ch.title, ch.who ?? null, ch.sub ?? null], shot: [shot.kind, shot.id ?? null, shot.t0, shot.t1],
        camera: [cam.pos.x, cam.pos.y, cam.pos.z, cam.look.x, cam.look.y, cam.look.z, cam.fov],
      };
    });
    cases.push({
      spec, skaters, nets, places,
      times: ['mob', 'shake', 'salute', 'star', 'exit', 'setup', 'lift', 'lap', 'photo', 'length'].map(key => N(T[key])),
      shots: plan.shots.map(s => [s.kind, s.id ?? null, s.t0, s.t1]), chapters: plan.chapters.map(c => [c.t0, c.title, c.who ?? null, c.sub ?? null]),
      holders: plan.holders.map(h => [h.id, h.t0, h.t1]), throws: plan.throws.map(th => [th.id, th.t, th.seed]),
      line: plan.line ? { t0: plan.line.t0, t1: plan.line.t1, v: plan.line.v, gap: plan.line.gap, files: plan.line.files, z: plan.line.z, x0: plan.line.x0 } : null,
      samples,
    });
  }
  const fixture = join(dir, 'reference.json');
  writeFileSync(fixture, JSON.stringify({ officialsDoorX: M.OFFICIALS_DOOR_X, cases }));
  const project = join(dirname(fileURLToPath(import.meta.url)), 'MatchOutro.csproj');
  const result = spawnSync(process.env.DOTNET || 'dotnet', ['run', '--project', project, '--', fixture], { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
  console.log(`Match outro reference: ${cases.length} scenes, ${cases.reduce((n, c) => n + c.samples.length, 0)} moments; outro-spec copy: 400 results.`);
} finally { rmSync(dir, { recursive: true, force: true }); }
