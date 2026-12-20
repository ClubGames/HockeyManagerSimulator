// The played match's 3D cameras: liveCameraPose (replayCameras.ts) against LiveCameras.cs, and toWorld.
import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const dir = mkdtempSync(join(tmpdir(), 'hockey-live-camera-'));
try {
  const bundle = join(dir, 'original.mjs');
  await build({ stdin: { contents: `export * from './src/components/replayCameras.ts';`, resolveDir: resolve('.') }, bundle: true, platform: 'node', format: 'esm', outfile: bundle, logLevel: 'silent' });
  const cams = await import(pathToFileURL(bundle));
  const modes = cams.LIVE_CAMERAS.map(([m]) => m);
  let seed = 987654321; const rnd = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
  const cases = [];
  const add = (mode, fx, fz, zoom, aspect, attack, speed) => {
    const p = cams.liveCameraPose(mode, { x: fx, z: fz }, zoom, aspect, { attack, speed });
    cases.push({ mode, fx, fz, zoom, aspect, attack, speed, pose: [p.pos.x, p.pos.y, p.pos.z, p.look.x, p.look.y, p.look.z, p.fov] });
  };
  for (const mode of modes) {
    for (const fx of [-40, -21, -13, -5, -4.999, 0, 5, 9, 13, 21, 40]) for (const fz of [-20, -11, 0, 3, 11, 20])
      for (const zoom of [.2, .45, .7, 1, 1.45, 1.8, 3]) for (const aspect of [.3, .5, 1, 1.65, 2.4]) add(mode, fx, fz, zoom, aspect, fx > 0 ? -1 : 1, Math.abs(fx));
    for (let i = 0; i < 400; i++) add(mode, (rnd() - .5) * 70, (rnd() - .5) * 34, .3 + rnd() * 1.8, .3 + rnd() * 2.5, rnd() < .5 ? -1 : 1, rnd() * 40 - 3);
  }
  const world = [];
  for (let i = 0; i < 200; i++) { const p = { x: rnd() * 110 - 5, y: rnd() * 110 - 5, h: rnd() * 2 }; const w = cams.toWorld(p); world.push({ ...p, w: [w.x, w.y, w.z] }); }
  const fixture = join(dir, 'reference.json');
  writeFileSync(fixture, JSON.stringify({ modes, cases, world, zoom: [cams.ZOOM.min, cams.ZOOM.max] }));
  const project = join(dirname(fileURLToPath(import.meta.url)), 'LiveCamera.csproj');
  const result = spawnSync(process.env.DOTNET || 'dotnet', ['run', '--project', project, '--', fixture], { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
  console.log(`Live camera reference: ${cases.length} poses over ${modes.length} cameras, ${world.length} points.`);
} finally { rmSync(dir, { recursive: true, force: true }); }
