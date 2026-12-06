import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import * as r from '../../../src/game/ratings.ts';

let seed = 20261206;
const rnd = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
const keys = [...r.SKATER_KEYS, ...r.GOALIE_KEYS];
const positions = ['C', 'LW', 'RW', 'D', 'G'];
const players = {};
for (let i = 0; i < 200; i++) {
  const skills = {};
  for (const key of keys) if (rnd() > .2) skills[key] = rnd() > .05 ? Math.floor(rnd() * 120) : null;
  const injured = rnd() < .25, playingThroughInjury = rnd() < .5, inLtir = rnd() < .1;
  players['p' + i] = { position: positions[i % positions.length], skills, injury: injured ? {} : null, playingThroughInjury, inLtir };
}
// Deliberately exercise ties, zero, missing ratings and clamping.
players.tie = { position: 'C', skills: { skating: 0, shooting: 0, passing: 0, puckControl: 0, checking: 0, defense: 0 } };
players.missing = { position: 'G', skills: {} };
const calculated = Object.entries(players).map(([id, p]) => ({ id, overall: r.computeOverall(p), attack: r.attackRating(p), defense: r.defenseRating(p),
  forward: r.isForward(p), defenseman: r.isDefense(p), goalie: r.isGoalie(p), skater: r.isSkater(p) }));
const units = [];
const ids = Object.keys(players);
for (let i = 0; i < 300; i++) {
  const line = Array.from({ length: Math.floor(rnd() * 8) }, () => rnd() < .1 ? null : rnd() < .1 ? 'missing-id' : ids[Math.floor(rnd() * ids.length)]);
  const n = Math.floor(rnd() * 8);
  units.push({ ids: line, n, attack: r.unitAttack(line, n, players), defense: r.unitDefense(line, n, players) });
}
const values = [];
for (const overall of [-10, 0, 50, 69.999, 70, 74.999, 75, 79.999, 80, 84.999, 85, 99, 120])
  for (const age of [18, 23, 24, 29, 30, 32, 33, 35, 36])
    for (const potential of [overall - 1, overall, overall + 1])
      values.push({ overall, age, potential, salary: r.fairSalary(overall), demand: r.salaryDemand(overall, age, potential),
        savePct: r.goalieSavePct(overall), color: r.overallColor(overall), tier: r.overallTier(overall) });
const dir = mkdtempSync(join(tmpdir(), 'hockey-ratings-'));
try {
  const fixture = join(dir, 'reference.json');
  writeFileSync(fixture, JSON.stringify({ players, calculated, units, values }));
  const result = spawnSync(process.env.DOTNET || 'dotnet', ['run', '--project', join(dirname(fileURLToPath(import.meta.url)), 'RatingsParity.csproj'), '--', fixture], { stdio: 'inherit' });
  if (result.error) throw result.error;
  process.exitCode = result.status ?? 1;
} finally { rmSync(dir, { recursive: true, force: true }); }
