// Mods: the Godot importer (mod-kernel.js in Jint, ModLibrary on disk) against the original mods.ts loadMod.
// Node writes fixture mod folders and, with the original loadMod over a mocked fetch, the expected rosters;
// the .NET program zips each fixture, installs it through ModLibrary, lists and loads it and writes the result.
import { build } from 'esbuild'; import assert from 'node:assert/strict'; import { execFileSync } from 'node:child_process';
import { mkdirSync, readFileSync, writeFileSync, rmSync, copyFileSync, readdirSync, existsSync } from 'node:fs'; import { join } from 'node:path'; import { tmpdir } from 'node:os';
import { stubPlugin } from '../../runtime/build-mod-kernel.mjs';
execFileSync(process.execPath, ['godot/runtime/build-mod-kernel.mjs'], { stdio: 'inherit' });
const work = join(tmpdir(), 'hms-mod-parity'); rmSync(work, { recursive: true, force: true }); const fixtures = join(work, 'fixtures'); mkdirSync(fixtures, { recursive: true });
const HL = 'public/mods/HL_2627/', hl = JSON.parse(readFileSync(HL + 'roster.json', 'utf8'));
const put = (dir, rel, text) => { const p = join(fixtures, dir, rel); mkdirSync(join(p, '..'), { recursive: true }); writeFileSync(p, text); };
// 1. «HL Copy»: the built-in league byte for byte under another folder (a space in the id: modBase encodes it).
for (const f of ['roster.json', 'mod.json', 'uniforms.json', 'schedule.json', ...readdirSync(HL + 'logos').map(x => 'logos/' + x)]) { mkdirSync(join(fixtures, 'HL Copy', f, '..'), { recursive: true }); copyFileSync(HL + f, join(fixtures, 'HL Copy', f)); }
// 2. «Mini»: six clubs, contracts and coaches stripped (the importer generates them — Math.random), mod.json with a
// BOM and its own calendar file with games and a pause (one game inside it: a warning), broken uniforms.json.
const six = structuredClone(hl.teams.slice(0, 6)); for (const t of six) { delete t.coaches; for (const p of t.players) delete p.contract; }
put('Mini', 'roster.json', JSON.stringify({ league: { ...hl.league, name: 'Мини-лига', gamesPerTeam: 12 }, teams: six }, null, 1));
put('Mini', 'mod.json', '\ufeff' + JSON.stringify({ name: 'Мини-лига (тест)', description: 'Шесть клубов', author: 'CI', version: 2, schedule: 'calendar.json' }));
const ids = six.map(t => t.id), games = []; let day = 3;
for (let round = 0; round < 2; round++) for (let i = 0; i < 6; i++) for (let j = i + 1; j < 6; j++) { const d = new Date(Date.UTC(2026, 8, 1 + day)); games.push({ date: d.toISOString().slice(0, 10), home: round ? ids[j] : ids[i], away: round ? ids[i] : ids[j] }); day += 2; }
put('Mini', 'calendar.json', JSON.stringify({ season: '2026/27', events: [{ type: 'break', from: games[4].date, to: games[4].date, title: 'Пауза' }], games }));
put('Mini', 'uniforms.json', '{ "teams": { broken');
// 3. «no_meta_pack»: a bare roster at the archive's root (named after the archive), no mod.json/uniforms/calendar.
put('no_meta_pack', 'roster.json', JSON.stringify({ league: { ...hl.league, name: 'Без описания' }, teams: structuredClone(hl.teams.slice(6, 10)) }));
// The original loader over the fixture folders.
const out = await build({ stdin: { contents: `export * as mods from './src/game/mods'; export * as zip from './src/game/zip';`, resolveDir: process.cwd(), loader: 'ts' }, bundle: true, platform: 'node', format: 'cjs', write: false, plugins: [stubPlugin] });
const m = { exports: {} }; new Function('module', 'exports', 'require', out.outputFiles[0].text)(m, m.exports, (await import('node:module')).createRequire(import.meta.url)); const { mods, zip } = m.exports;
const seeded = (seed) => { let s = (seed >>> 0) || 1; return () => { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; return s / 4294967296; }; };
async function original(dir, id, seed) {
  const base = mods.modBase(id), root = join(fixtures, dir);
  globalThis.fetch = async (url) => { const rel = decodeURIComponent(String(url).slice(base.length + 1)); const p = join(root, rel); return existsSync(p) ? { ok: true, status: 200, text: async () => readFileSync(p, 'utf8') } : { ok: false, status: 404, text: async () => '' }; };
  let manifest = { name: id };
  if (existsSync(join(root, 'mod.json'))) { try { manifest = JSON.parse(readFileSync(join(root, 'mod.json'), 'utf8').replace(/^\ufeff/, '')); } catch { /* stored name */ } }
  // listMods' entry for a stored mod; entryFrom is not exported — rebuild it through the kernel-free path of listMods.
  const entry = { ...entryFrom(id, base, manifest), stored: false };
  const random = Math.random; Math.random = seeded(seed);
  try { const r = await mods.loadMod(entry); delete r.raw; delete r.filled; return r; } finally { Math.random = random; }
}
function entryFrom(id, base, m) {
  const str = (v) => (typeof v === 'string' && v.trim() ? v.trim() : undefined);
  const schedule = m?.schedule === null || m?.schedule === false ? null : str(m?.schedule) ?? 'schedule.json';
  return { id, base, name: str(m?.name) ?? id.replace(/_/g, ' '), roster: str(m?.roster) ?? 'roster.json', schedule };
}
const cases = [['HL Copy', 'HL Copy', 11], ['Mini', 'Mini', 12345], ['no_meta_pack', 'no_meta_pack', 99]];
const expected = {};
for (const [dir, id, seed] of cases) expected[id] = await original(dir, id, seed);
assert.equal(expected['HL Copy'].teams.length, 24); assert.equal(expected['HL Copy'].mod.base, './mods/HL%20Copy');
assert.ok(expected.Mini.schedule && expected.Mini.gamesPerTeam === 10, 'Mini calendar from file');
assert.ok(expected.Mini.warnings.some(w => w.includes('uniforms.json') || w.includes('Форма')), 'broken uniforms warned');
assert.ok(expected.Mini.warnings.some(w => w.includes('на паузу')), 'game in a pause warned');
assert.equal(expected.no_meta_pack.mod.name, 'no_meta_pack');
// The original zip plan for a hostile entry list (zip-slip, junk, nested backup, two mods).
const entries = [['A/', true], ['A/roster.json', false], ['A/logos/x.png', false], ['A/backup/roster.json', false], ['B/mod.json', false], ['B/roster.json', false], ['__MACOSX/A/._roster.json', false], ['../evil/roster.json', false], ['C/.DS_Store', false], ['C:/x/roster.json', false]];
const plan = zip.modsInZip(entries.map(([name, dir]) => ({ name, dir, size: 0, read: async () => new Uint8Array() })), 'pack.zip').map(p => ({ id: p.id, files: p.files.map(f => ({ rel: f.rel, name: f.entry.name })) }));
// The bundled kernel in Node gives the same results (Jint is compared below).
{
  const vm = await import('node:vm'); const ctx = {}; vm.createContext(ctx); vm.runInContext(readFileSync('godot/assets/runtime/mod-kernel.js', 'utf8') + ';globalThis.HockeyMods=HockeyMods', ctx);
  const K = ctx.HockeyMods, read = (dir, rel) => { const p = join(fixtures, dir, rel); return existsSync(p) ? readFileSync(p, 'utf8') : null; };
  for (const [dir, id, seed] of cases) {
    const meta = read(dir, 'mod.json'); const entry = JSON.parse(K.manifest(id, meta));
    if (meta === null) entry.name = id; else { try { JSON.parse(meta.replace(/^\ufeff/, '')); } catch { entry.name = id; } }
    const r = JSON.parse(K.load(JSON.stringify(entry), read(dir, entry.roster), read(dir, 'uniforms.json'), entry.schedule ? read(dir, entry.schedule) : null, seed));
    assert.equal(JSON.stringify(r), JSON.stringify(expected[id]), id + ': kernel in Node differs from loadMod');
  }
  assert.equal(K.zipPlan(JSON.stringify(entries.map(([name, dir]) => ({ name, dir }))), 'pack.zip'), JSON.stringify(plan));
}
writeFileSync(join(work, 'zip-entries.json'), JSON.stringify(entries.map(([name, dir]) => ({ name, dir }))));
writeFileSync(join(work, 'cases.json'), JSON.stringify(cases));
const dotnet = process.env.DOTNET ?? 'dotnet';
if (dotnet === '/bin/true') { console.log(`Mods: original loader ran on ${cases.length} fixtures; Jint side skipped (no dotnet).`); process.exit(0); }
execFileSync(dotnet, ['run', '--project', 'godot/tests/mods/Mods.csproj', '--', work], { stdio: 'inherit' });
const got = JSON.parse(readFileSync(join(work, 'result.json'), 'utf8'));
assert.deepEqual(got.zipPlan, plan, 'zip plan differs from modsInZip');
for (const [, id] of cases) {
  const g = got.loaded[id]; assert.ok(g, 'mod not loaded: ' + id);
  const e = structuredClone(expected[id]); const warnings = e.warnings; delete e.warnings;
  // JSON.parse error wording is the engine's own (V8 «Expected property name…», Jint «Unexpected token…»): compared without it.
  const plain = (list) => list.map(w => w.replace(/не загружена: .*?\. Используются/, 'не загружена: <ошибка JSON>. Используются'));
  assert.deepEqual(plain(g.warnings), plain(warnings), id + ': warnings differ');
  assert.equal(JSON.stringify(g.roster), JSON.stringify(e), id + ': normalized roster differs from loadMod');
}
assert.deepEqual(got.listed.map(x => x.id).sort(), cases.map(c => c[1]).sort());
assert.equal(got.listed.find(x => x.id === 'Mini').name, 'Мини-лига (тест)');
console.log(`Mods: ${cases.length} archives installed and loaded in Jint identically to the original loadMod (${Object.values(expected).reduce((n, r) => n + Object.keys(r.players).length, 0)} players); zip plan matches modsInZip; ${got.checks} library checks.`);
