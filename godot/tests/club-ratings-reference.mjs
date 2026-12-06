// Compare the committed fixture with the original roster normalizer and club strength.
import { build } from 'esbuild';
import { readFileSync, writeFileSync } from 'node:fs';
import assert from 'node:assert/strict';
const bundle = await build({ stdin: { contents: `export { normalizeRoster } from './src/game/roster'; export { clubStrength } from './src/game/teamInfo'; export { autoLineup } from './src/game/ai'; export { shootoutSkill } from './src/game/engine';`, resolveDir: process.cwd() }, bundle: true, platform: 'node', format: 'cjs', write: false });
const module = { exports: {} };
new Function('module', 'exports', bundle.outputFiles[0].text)(module, module.exports);
const { normalizeRoster, clubStrength, autoLineup, shootoutSkill } = module.exports;
const roster = normalizeRoster(JSON.parse(readFileSync('public/mods/HL_2627/roster.json', 'utf8')));
const data = Object.fromEntries(roster.teams.map(t => {
  // packTeam clears farm, injuries and LTIR before making its automatic lineup.
  const P = Object.fromEntries(t.players.map(id => [id, { ...roster.players[id], inVhl: false, injury: null, inLtir: false }]));
  const lineup = autoLineup(t.players, P);
  const dressed = [...lineup.F.flat(), ...lineup.D.flat(), lineup.u20F, lineup.u20D].filter(id => id && P[id] && P[id].position !== 'G');
  const candidates = [...new Set(dressed)].sort((a, b) => shootoutSkill(P[b]) - shootoutSkill(P[a]));
  return [t.id, { strength: clubStrength(roster.players, t), players: Object.fromEntries(t.players.map(id => [id, roster.players[id].overall])), candidates }];
}));
const path = 'godot/assets/reference/club-ratings.json';
if (process.argv.includes('--update')) writeFileSync(path, JSON.stringify(data, null, 2) + '\n');
assert.deepEqual(JSON.parse(readFileSync(path, 'utf8')), data, 'Club rating fixture must match the original normalizer');
console.log(`Club ratings reference: ${roster.teams.length} clubs, ${roster.teams.reduce((n, t) => n + t.players.length, 0)} club players.`);
