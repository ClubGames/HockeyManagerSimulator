// The teams' entrance (matchIntro.ts) against MatchIntro.cs: the plan's phase times and close-ups, and every skater's,
// official's and coach's pose, the show, the chapter and the camera at many moments of several entrances.
import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const dir = mkdtempSync(join(tmpdir(), 'hockey-match-intro-'));
try {
  const bundle = join(dir, 'original.mjs');
  await build({ stdin: { contents: `export * from './src/components/matchIntro.ts'; export { benchSeat, OFFICIALS_DOOR_X } from './src/components/arenaBenches.ts';`, resolveDir: resolve('.') }, bundle: true, platform: 'node', format: 'esm', outfile: bundle, logLevel: 'silent' });
  const M = await import(pathToFileURL(bundle));
  let seed = 424242; const rnd = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
  const P = p => [p.x, p.y, p.z, p.heading, p.speed, p.visible ? 1 : 0, p.wave, p.sit ? 1 : 0, p.shake, p.walk ?? 0, p.idle ?? 0, p.look ?? 0, p.tap ?? 0, p.still ?? 0, p.stop ?? 0,
    p.vault ? 1 : 0, p.vault?.u ?? 0, p.vault?.lead ?? 0, p.vault?.from ?? 0, p.vault?.to ?? 0, p.vault?.x ?? 0, p.vault?.z ?? 0];
  // entrances: two full clubs with and without captains, a short bench (reserves without seats), the home side attacking either way
  const cases = [];
  for (let c = 0; c < 4; c++) {
    const skaters = [];
    for (let side = 0; side < 2; side++) {
      const e = (c % 2 === 0) === (side === 0) ? -1 : 1, seats = c === 2 ? 9 : 16;
      skaters.push({ id: `0~g${side}`, side, goalie: true, start: true, x: e * (25 + rnd()), z: (rnd() - .5) * .4, rating: 70 + Math.floor(rnd() * 20) });
      for (let k = 0; k < 5; k++) skaters.push({ id: `${side}~s${k}`, side, goalie: false, start: true, x: e * (k < 3 ? .5 + k * .8 + rnd() : 5 + rnd()), z: (k - 2) * 3 + rnd() - .5, captain: c !== 1 && k === (side ? 3 : 1), rating: 60 + Math.floor(rnd() * 30) });
      for (let k = 0; k < 16; k++) skaters.push({ id: `${side}~r${k}`, side, goalie: k === 15, start: false, x: 0, z: 0, seat: k < seats ? M.benchSeat(side, (k * 7 + 3) % 16) : null, rating: 50 + Math.floor(rnd() * 30) });
    }
    const plan = M.planIntro(skaters), T = plan.t;
    const places = [0, 1, 2, 3].map(i => ({ x: (rnd() - .5) * 20, z: (rnd() - .5) * 20 }));
    const times = [];
    for (let t = -.5; t <= T.length + 1; t += .37) times.push(t);
    for (const k of Object.keys(T)) for (const d of [-.01, .01, .6]) times.push(T[k] + d); // (not on a boundary itself: the last bit of a sum may differ)
    for (const s of plan.shots) times.push(s.t0 + .05, s.t1 - .05);
    const samples = times.map(t => {
      const poses = M.introPoses(plan, t);
      const sh = M.introShow(plan, t, poses), cam = M.introCamera(plan, t, poses), shot = M.introShotAt(plan, t);
      return {
        t, poses: Object.fromEntries([...poses].map(([id, p]) => [id, P(p)])),
        officials: M.introOfficials(plan, t, places).map(o => [...P(o), o.gesture === 'shake' ? 1 : 0]),
        coaches: M.introCoaches(plan, t).map(o => [o.side, o.i, o.x, o.z, o.heading, o.speed, o.visible ? 1 : 0]),
        show: [sh.level, sh.team, sh.focus.x, sh.focus.z, sh.burst], camera: [cam.pos.x, cam.pos.y, cam.pos.z, cam.look.x, cam.look.y, cam.look.z, cam.fov],
        chapter: M.introChapter(plan, t), shot: shot ? shot.id : null,
      };
    });
    cases.push({ skaters, places, times: [T.officials, T.away, T.home, T.lineup, T.anthem, T.posts, T.hands, T.present, T.settle, T.length],
      shots: plan.shots.map(s => [s.id, s.side, s.kind, s.t0, s.t1]), samples });
  }
  const fixture = join(dir, 'reference.json');
  writeFileSync(fixture, JSON.stringify({ officialsDoorX: M.OFFICIALS_DOOR_X, cases }));
  const project = join(dirname(fileURLToPath(import.meta.url)), 'MatchIntro.csproj');
  const result = spawnSync(process.env.DOTNET || 'dotnet', ['run', '--project', project, '--', fixture], { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
  console.log(`Match intro reference: ${cases.length} entrances, ${cases.reduce((n, c) => n + c.samples.length, 0)} moments.`);
} finally { rmSync(dir, { recursive: true, force: true }); }
