// The played 3D match's broadcast between the plays: liveShow.ts (replay timing, moment picking, TV cameras)
// against LiveShow.cs.
import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const dir = mkdtempSync(join(tmpdir(), 'hockey-live-show-'));
try {
  const bundle = join(dir, 'original.mjs');
  await build({ stdin: { contents: `export * from './src/components/liveShow.ts'; export { NET_X } from './src/components/replayMotion.ts';`, resolveDir: resolve('.') }, bundle: true, platform: 'node', format: 'esm', outfile: bundle, logLevel: 'silent' });
  const show = await import(pathToFileURL(bundle));
  let seed = 424242; const rnd = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
  const pose = c => [c.pos.x, c.pos.y, c.pos.z, c.look.x, c.look.y, c.look.z, c.fov];
  const specs = [];
  for (let i = 0; i < 300; i++) {
    const key = 20 + rnd() * 600, kind = ['goal', 'save', 'post', 'hit', 'miss'][i % 5];
    const from = key - (1 + rnd() * 6), to = key + rnd() * 4 - (i % 17 === 0 ? 3 : 0);
    const netX = i % 4 === 0 ? null : (rnd() < .5 ? -1 : 1) * show.NET_X * (i % 23 === 0 ? 0 : 1);
    const spec = { kind, from, to, key, netX, text: 'x' };
    const len = show.replayLength(spec), taus = [], cams = [];
    for (let k = 0; k <= 24; k++) { const real = len * (k / 24) * 1.1 - (k === 0 ? .3 : 0); taus.push([real, show.replayTau(spec, real)]); }
    for (let k = 0; k < 8; k++) { const vt = from + (to - from) * rnd(), fx = (rnd() - .5) * 64, fz = (rnd() - .5) * 32; cams.push([vt, fx, fz, show.replayAngle(spec, vt), ...pose(show.replayCamera(spec, vt, { x: fx, z: fz }))]); }
    specs.push({ ...spec, len, taus, cams });
  }
  const celebrate = [];
  for (let i = 0; i < 300; i++) { const t = rnd() * 8, sx = (rnd() - .5) * 60, sz = (rnd() - .5) * 30; celebrate.push([t, sx, sz, ...pose(show.celebrateCamera(t, { x: sx, z: sz }))]); }
  const texts = {
    wide: ['Бросок мимо', 'Штанга! Бросок Иванова', 'Мимо пустых ворот', 'Выше ворот'],
    save: ['Сейв Петрова', 'Отбил'], freeze: ['Сейв! Вратарь ловит шайбу', 'Вратарь накрывает шайбу', 'Сирена: конец периода', 'Остановка'],
    hit: ['Силовой приём: Сидоров на льду', 'Силовой приём, Сидоров увернулся', 'Силовой приём, устоял', 'Жёсткий силовой'],
    block: ['Блок броска'], goal: ['ГОЛ!'], pass: ['Пас'],
  };
  const kinds = Object.keys(texts);
  const picks = [];
  for (let i = 0; i < 400; i++) {
    const plays = []; let tau = rnd() * 50;
    for (let k = 0, n = 1 + Math.floor(rnd() * 9); k < n; k++) {
      tau += rnd() < .2 ? 0 : rnd() * 3;
      const kind = kinds[Math.floor(rnd() * kinds.length)], list = texts[kind];
      if (kind === 'goal' && rnd() < .7) continue;
      plays.push({ tau, g: tau, kind, side: 0, player: rnd() < .8 ? 'p' + k : undefined, text: list[Math.floor(rnd() * list.length)] });
    }
    const from = rnd() * 40, to = from + rnd() * 20;
    const m = show.pickMoment(plays, from, to);
    const limit = to + rnd() * 2, netX = rnd() < .5 ? -show.NET_X : show.NET_X;
    const r = m ? show.momentReplay(m, netX, limit) : null;
    picks.push({ plays, from, to, limit, netX, scores: plays.map(p => { const s = show.momentScore(p); return s ? [s.kind, s.score] : null; }),
      pick: m ? { tau: m.tau, kind: m.kind2, score: m.score, text: m.text } : null, replay: r ? [r.kind, r.from, r.to, r.key, r.netX, r.player ?? null] : null });
  }
  const goal = show.goalReplay(100, -show.NET_X, 'ГОЛ!', 'a1');
  const fixture = join(dir, 'reference.json');
  writeFileSync(fixture, JSON.stringify({ consts: [show.GOAL_SHOW.celebrate, show.GOAL_SHOW.before, show.GOAL_SHOW.after, show.SLOW.before, show.SLOW.after, show.SLOW.rate, show.MOMENT_GAP, show.NET_X], goal: [goal.from, goal.to, goal.key, goal.netX], specs, celebrate, picks }));
  const project = join(dirname(fileURLToPath(import.meta.url)), 'LiveShow.csproj');
  const result = spawnSync(process.env.DOTNET || 'dotnet', ['run', '--project', project, '--', fixture], { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
  console.log(`Live show reference: ${specs.length} replays, ${celebrate.length} close-ups, ${picks.length} stoppages.`);
} finally { rmSync(dir, { recursive: true, force: true }); }
