// Compare against the original TypeScript implementation, not hand-copied fixtures.
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import * as original from '../../../src/game/penalties.ts';

const kinds = ['minor', 'bench', 'double', 'major', 'misconduct', 'game', 'match'];
const calls = [];
for (const kind of kinds) for (const plus of [null, 'misconduct', 'game']) {
  const c = { kind, reason: 'проверка', ...(plus ? { plus } : {}) };
  calls.push({ kind, plus, label: original.PEN_KIND_LABEL[kind], shortMinutes: original.SHORT_MIN[kind],
    pim: original.pimOf(c), ejects: original.ejects(c), length: original.penLength(c), headline: original.penHeadline(c) });
}
const draws = [];
function add(a, b) {
  const values = [a, b];
  let i = 0;
  const result = original.drawCall(() => values[i++]);
  draws.push({ a, b, kind: result.kind, reason: result.reason, plus: result.plus ?? null, breakaway: result.breakaway, consumed: i });
}
// Exercise every infraction, all option boundaries, and both sides of infraction boundaries.
const total = original.INFRACTIONS.reduce((s, x) => s + x.w, 0);
let preceding = 0;
for (const inf of original.INFRACTIONS) {
  const midpoint = (preceding + inf.w / 2) / total;
  let optionEdge = 0;
  for (const opt of inf.kinds) {
    optionEdge += opt[2];
    for (const offset of [-1e-10, 0, 1e-10]) add(midpoint, Math.max(0, Math.min(1, optionEdge + offset)));
  }
  for (const offset of [-1e-10, 0, 1e-10]) add(Math.max(0, Math.min(1, preceding / total + offset)), 0.5);
  preceding += inf.w;
}
let seed = 123456789;
const random = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
for (let i = 0; i < 3000; i++) add(random(), random());

const dir = mkdtempSync(join(tmpdir(), 'hockey-penalties-'));
try {
  const fixture = join(dir, 'reference.json');
  writeFileSync(fixture, JSON.stringify({ calls, draws, ejectEnd: original.EJECT_END, shotGoal: original.PENALTY_SHOT_GOAL, gmShort: original.GM_SHORT }));
  const project = join(dirname(fileURLToPath(import.meta.url)), 'PenaltiesParity.csproj');
  const result = spawnSync(process.env.DOTNET || 'dotnet', ['run', '--project', project, '--', fixture], { stdio: 'inherit' });
  if (result.error) throw result.error;
  process.exitCode = result.status ?? 1;
} finally { rmSync(dir, { recursive: true, force: true }); }
