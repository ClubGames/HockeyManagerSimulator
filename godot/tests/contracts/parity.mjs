import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

// Bundle the original modules including their TS imports, without modifying them.
const dir = mkdtempSync(join(tmpdir(), 'hockey-contracts-'));
try {
  const bundle = join(dir, 'original.mjs');
  await build({ stdin: { contents: `export * as rules from './src/game/khlRules.ts'; export * as cap from './src/game/cap.ts';`, resolveDir: resolve('.') }, bundle: true, platform: 'node', format: 'esm', outfile: bundle, logLevel: 'silent' });
  const { rules: r, cap: c } = await import(pathToFileURL(bundle));
  let seed = 967;
  const random = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
  const ages = [18, 22, 23, 24, 27, 28, 35];
  const overall = [50, 73, 74, 76, 77, 78, 79, 82, 83, 95];
  const salary = [-1, 0, 2_000_000, 3_250_000, 8_000_000, 58_300_000, 90_000_000];
  const players = {};
  for (let i = 0; i < 700; i++) {
    const twoWay = [undefined, false, true][i % 3];
    players['p' + i] = { age: ages[Math.floor(random() * ages.length)], overall: overall[Math.floor(random() * overall.length)],
      contract: { salary: salary[Math.floor(random() * salary.length)], years: Math.floor(random() * 3) - 1, ...(twoWay === undefined ? {} : { twoWay }) },
      inVhl: random() < .4, inLtir: random() < .2 };
  }
  const calculated = Object.entries(players).map(([id,p]) => ({ id, rfa:r.isRfaEligibleAge(p.age), tag:r.playerStatusTag(p), qualify:r.qualifyingOfferSalary(p),
    compensation:r.offerSheetCompensation(p.contract.salary,p.overall), nmc:r.canHaveNmc(p), signTwoWay:r.canSignTwoWay(p),
    hasTwoWay:r.hasTwoWayContract(p), exempt:r.isWaiverExempt(p), farmRelief:r.vhlPlayerCapRelief(p) }));
  const teams = [];
  const all = Object.keys(players);
  for (let i = 0; i < 250; i++) {
    const ids = Array.from({ length: Math.floor(random() * 30) }, () => random() < .08 ? 'missing' : all[Math.floor(random() * all.length)]);
    const deadCap = Math.floor(random() * 40) * 100_000;
    const team = { players:ids, deadCap };
    teams.push({ ids, deadCap, active:r.activeKhlCount(ids,players), farmCount:r.vhlCount(ids,players), farmRelief:r.teamVhlCapRelief(ids,players),
      ltir:c.teamLtirCapRelief(ids,players), base:c.teamBasePayroll(ids,players), baseOff:c.teamBasePayroll(ids,players,'offseason'),
      effective:c.effectivePayroll(team,players), effectiveOff:c.effectivePayroll(team,players,'offseason') });
  }
  const finances = [];
  for (let i = 0; i < 300; i++) {
    const s = Math.floor(random() * 1_000_000_000), excess = i < 3 ? [-1,0,1][i] : s;
    const record = { w:Math.floor(random()*50), otw:Math.floor(random()*10), sow:Math.floor(random()*10), otl:Math.floor(random()*10), sol:Math.floor(random()*10), capPenaltyPoints:Math.floor(random()*100) };
    finances.push({ salary:s, excess, record, buyout:c.buyoutDeadCap(s), fine:c.dailyCapFine(excess), points:c.recomputePoints(record) });
  }
  const constants = [r.UFA_MIN_AGE,r.MAX_VHL_RELIEF_PER_PLAYER,r.VHL_RELIEF_SHARE,r.MAX_VHL_PLAYERS,r.WAIVER_EXEMPT_MAX_AGE,r.WAIVER_DAYS,c.CAP_GRACE_DAYS,c.BUYOUT_DEAD_CAP_SHARE,c.CAP_GAMES_PER_POINT_DEDUCTION];
  const fixture = join(dir, 'reference.json');
  writeFileSync(fixture, JSON.stringify({players,calculated,teams,finances,constants}));
  const project = join(dirname(fileURLToPath(import.meta.url)), 'ContractsParity.csproj');
  const result = spawnSync(process.env.DOTNET || 'dotnet', ['run','--project',project,'--',fixture], {stdio:'inherit'});
  if (result.error) throw result.error;
  process.exitCode = result.status ?? 1;
} finally { rmSync(dir,{recursive:true,force:true}); }
