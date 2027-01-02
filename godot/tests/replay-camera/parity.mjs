// The 3D goal replay's cameras and timing: replayCameras.ts (cameraPose, autoCamera, broadcastFocus),
// replayPlayback.ts (goalImpact, replayAutoSlow, advanceReplay) and replayCelebration.ts against ReplayCameras.cs.
import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const dir = mkdtempSync(join(tmpdir(), 'hockey-replay-camera-'));
try {
  const bundle = join(dir, 'original.mjs');
  await build({ stdin: { contents: `export * from './src/components/replayCameras.ts'; export * from './src/components/replayPlayback.ts'; export * from './src/components/replayCelebration.ts'; export { sampleSmooth } from './src/game/rinkPlayback.ts';`, resolveDir: resolve('.') }, bundle: true, platform: 'node', format: 'esm', outfile: bundle, logLevel: 'silent' });
  const o = await import(pathToFileURL(bundle));
  let seed = 1357911; const rnd = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
  const round = v => Math.round(v * 1e6) / 1e6;
  const views = [...o.CAMERAS.map(([c]) => c).filter(c => c !== 'auto'), 'celebrate'];
  const clips = [];
  for (let n = 0; n < 40; n++) {
    const duration = n % 10 === 0 ? .2 + rnd() * .25 : 3 + rnd() * 6, release = .45 + rnd() * .3, goal = Math.min(.97, release + .04 + rnd() * .12);
    const motionDuration = Math.max(.5, round(duration));
    const attacking = n % 2, dir = n % 5 === 0 ? (attacking ? 1 : -1) : undefined, ad = dir ?? (attacking ? -1 : 1);
    const keys = (x0, y0, vx, vy) => { const k = []; let x = x0, y = y0; for (let t = 0; t <= 1.0001; t += .05) { k.push({ t: round(t), x: round(x), y: round(y), h: 0 }); x = Math.max(2, Math.min(98, x + vx + (rnd() - .5) * 2)); y = Math.max(3, Math.min(97, y + vy + (rnd() - .5) * 3)); } return k; };
    const tracks = [];
    for (let i = 0; i < 10; i++) tracks.push({ id: (i < 5 ? 'h' : 'a') + i, side: i < 5 ? 0 : 1, ...(i === 4 || i === 9 ? { goalie: true } : {}), keys: keys(20 + rnd() * 60, 10 + rnd() * 80, ad * rnd() * 2, (rnd() - .5) * 2) });
    // the puck: carried, shot at release toward the net, in at the goal (sometimes high, sometimes wide)
    const netX = ad > 0 ? 100 - 4 / 60 * 100 : 4 / 60 * 100, puck = [];
    const sx = 50 + ad * (10 + rnd() * 20), sy = 30 + rnd() * 40, ty = 50 + (rnd() - .5) * (n % 7 === 0 ? 30 : 5), th = n % 9 === 0 ? 2.5 : rnd() * 1.1;
    for (let t = 0; t <= release; t += .05) puck.push({ t: round(t), x: round(sx - ad * (release - t) * 30), y: round(sy), h: 0 });
    puck.push({ t: round(release), x: round(sx), y: round(sy), h: 0 });
    puck.push({ t: round(goal), x: round(netX + ad * .3), y: round(ty), h: round(th) });
    puck.push({ t: 1, x: round(netX + ad * 2), y: round(ty), h: 0 });
    const scorer = tracks[Math.floor(rnd() * 4) + (attacking ? 5 : 0)].id;
    const celebrations = n % 3 === 0 ? [{ id: scorer, kind: 'fistPump', t0: goal + .02, t1: goal + .3, start: goal + .02 }, { id: tracks[attacking ? 6 : 1].id, kind: 'kneeSlide', t0: goal, t1: 1, start: goal + .01 }] : undefined;
    const clip = { label: 'Бросок', duration: round(duration), release: round(release), goal: round(goal), tracks, puck, scorer, attacking, ...(dir ? { dir } : {}), ...(celebrations ? { celebrations } : {}) };
    const times = [0, .1, .3, release - .2 / motionDuration, release - .13 / motionDuration, release - .11 / motionDuration, release, (release + goal) / 2, goal - .01, goal + .005, goal + .1, goal + .36 / motionDuration, goal + 1 / motionDuration, .99, 1];
    for (let i = 0; i < 8; i++) times.push(rnd());
    const poses = [], autos = [], focus = [], slow = [], adv = [], celeb = [];
    for (const t of times) {
      autos.push(o.autoCamera(clip, t));
      const f = o.broadcastFocus(clip, t); focus.push([f.x, f.z]);
      for (const cam of ['auto', 'broadcast', 'ice']) slow.push(o.replayAutoSlow(clip, t, cam));
      for (const v of views) for (const [zoom, aspect] of [[1, 16 / 9], [.45, .6], [1.8, 2.4], [.7 + rnd(), .4 + rnd() * 2]]) { const p = o.cameraPose(clip, t, v, zoom, aspect); poses.push([t, v, zoom, aspect, p.pos.x, p.pos.y, p.pos.z, p.look.x, p.look.y, p.look.z, p.fov]); }
      for (const [el, sp, cam] of [[1 / 60, 1, 'auto'], [.25, 1, 'auto'], [1 / 30, .5, 'auto'], [.5, 2, 'broadcast'], [.1, 1, 'net']]) adv.push([t, el, sp, cam, o.advanceReplay(clip, t, el, sp, cam)]);
      for (const tr of tracks.slice(0, 10)) { const c = o.replayCelebration(clip, tr.id, tr.side, t); celeb.push([t, tr.id, tr.side, c.cheer, c.move ?? null, c.moveT ?? 0, c.pump, c.kneel, c.t]); }
    }
    const impact = o.goalImpact(clip);
    const smooth = [];
    for (let i = 0; i < 20; i++) { const tr = tracks[i % tracks.length], t = rnd() * 1.1 - .05, p = o.sampleSmooth(tr.keys, t); smooth.push([i % tracks.length, t, p.x, p.y, p.h]); }
    clips.push({ clip, times, autos, focus, slow, poses, adv, celeb, smooth, impact: impact ? [impact.t, impact.x, impact.y, impact.h] : null });
  }
  const fixture = join(dir, 'reference.json');
  writeFileSync(fixture, JSON.stringify({ cameras: o.CAMERAS, labels: o.VIEW_LABEL, zoom: [o.ZOOM.min, o.ZOOM.max], clips }));
  const project = join(dirname(fileURLToPath(import.meta.url)), 'ReplayCamera.csproj');
  const result = spawnSync(process.env.DOTNET || 'dotnet', ['run', '--project', project, '--', fixture], { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
  console.log(`Replay camera reference: ${clips.length} clips, ${clips.reduce((s, c) => s + c.poses.length, 0)} poses over ${views.length} views.`);
} finally { rmSync(dir, { recursive: true, force: true }); }
