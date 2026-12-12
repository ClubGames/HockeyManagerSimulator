// Verify a synthetic read-only UI fixture using the original ranking functions.
import { build } from 'esbuild';
import { readFileSync, writeFileSync } from 'node:fs';
import assert from 'node:assert/strict';
const bundle = await build({ stdin: { contents: `export { rankAll, rankConference } from './src/game/state';`, resolveDir: process.cwd() }, bundle: true, platform: 'node', format: 'cjs', write: false });
const module = { exports: {} };
new Function('module', 'exports', bundle.outputFiles[0].text)(module, module.exports);
const { rankAll, rankConference } = module.exports;
const path = 'godot/assets/reference/standings-smoke.json';
if (process.argv.includes('--update')) {
  const clubs = JSON.parse(readFileSync('public/mods/HL_2627/roster.json', 'utf8')).teams;
  const state = { userTeamId: clubs[0].id, league: { season: '2026/27' }, players: {}, schedule: [], teamOrder: clubs.map(t => t.id), teams: {} };
  clubs.forEach((t, i) => {
    // Several teams deliberately tie on points/wins, requiring deeper tiebreakers.
    const group = i % 5;
    state.teams[t.id] = { id: t.id, name: t.name, conference: t.conference, record: { gp: 20, w: 8 + group, otw: i % 3, sow: i % 2, l: 4, otl: 2, sol: 1, gf: 50 + (i % 7), ga: 45 + (i % 4), points: 20 + group * 2, last: ['В', 'П'] } };
  });
  const ids = xs => xs.map(t => t.id);
  const expected = { all: ids(rankAll(state)), west: ids(rankConference(state, 'Запад')), east: ids(rankConference(state, 'Восток')) };
  writeFileSync(path, JSON.stringify({ format: 'khl-gm-save', state, expected }, null, 2) + '\n');
}
const ids = xs => xs.map(t => t.id);
for (const file of [path, 'godot/assets/reference/standings-played-smoke.json']) {
  const fixture = JSON.parse(readFileSync(file, 'utf8'));
  assert.deepEqual(fixture.expected, { all: ids(rankAll(fixture.state)), west: ids(rankConference(fixture.state, 'Запад')), east: ids(rankConference(fixture.state, 'Восток')) });
  console.log(`Standings UI reference: ${Object.keys(fixture.state.teams).length} teams, original conference and overall sorting: ${file}`);
}
