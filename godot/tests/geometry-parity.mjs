// Node 22+ strips types and executes the original module directly. No generated
// expectations are checked in: changes to the original are detected immediately.
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import * as original from '../../src/game/rinkGeometry.ts';

const { RINK: r } = original;
const constants = [r.length, r.width, r.corner, r.goalLine, r.blueLine, r.blueWidth, r.redWidth,
  r.lineWidth, r.circleR, r.endDot, r.neutralDot, r.dotOffset, r.dotR, r.crease, r.goalWidth,
  r.goalHeight, r.goalDepth, r.trapezoid.atGoalLine, r.trapezoid.atBoards, original.BOARDS_H,
  ...original.BENCH_FRONT];
const spots = [original.FACEOFF_SPOTS.center, ...original.FACEOFF_SPOTS.end, ...original.FACEOFF_SPOTS.neutral];
const cases = [];
function add(op, a, b, expected) { cases.push({ op, a, b, expected }); }
for (const x of [-50, -30, -27.025, -21.5, -21, -10.5, -10.499999, -1.5, -1.500001, 0, 1.5, 1.500001, 10.499999, 10.5, 20.5, 21, 21.5, 25, 27.025, 30, 50]) {
  for (const z of [-15, -1, 0, 1, 15]) {
    add('bench', x, z, original.inBenchFront(x, z));
    add('glass', x, z, original.glassTop(x, z));
  }
  add('netting', x, 0, original.nettingAt(x));
  add('pctX', x, 0, original.pctX(x));
  add('pctY', x, 0, original.pctY(x));
}
for (const behind of [-10, 0, 0.001, 1, 2, 4, 10]) {
  const edge = r.trapezoid.atGoalLine + (r.trapezoid.atBoards - r.trapezoid.atGoalLine) * Math.min(1, behind / r.goalLine);
  for (const across of [-10, -edge - 1e-8, -edge, 0, edge, edge + 1e-8, 10])
    add('trapezoid', behind, across, original.inTrapezoid(behind, across));
}
for (let p = -5; p <= 12; p++) add('ends', p, 0, original.endsSwitched(p));

const dir = mkdtempSync(join(tmpdir(), 'hockey-geometry-'));
try {
  const fixture = join(dir, 'reference.json');
  writeFileSync(fixture, JSON.stringify({ constants, spots, cases }));
  const project = join(dirname(fileURLToPath(import.meta.url)), 'GeometryParity.csproj');
  const result = spawnSync(process.env.DOTNET || 'dotnet', ['run', '--project', project, '--', fixture], { stdio: 'inherit' });
  if (result.error) throw result.error;
  process.exitCode = result.status ?? 1;
} finally {
  rmSync(dir, { recursive: true, force: true });
}
