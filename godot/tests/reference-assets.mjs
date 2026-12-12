// Byte equality guards against accidentally replacing original visual assets during porting.
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
const base = 'godot/assets/reference/';
const pairs = [
  ['public/arena.jpg', base + 'arena.jpg'],
  ['public/icon-game.png', base + 'icon-game.png'],
  ['src/assets/hockey-player.glb', base + 'hockey-player.glb'],
  ['node_modules/@fontsource/oswald/LICENSE', base + 'fonts/LICENSE.txt'],
];
for (const subset of ['cyrillic', 'latin']) for (const weight of ['500', '700']) {
  const name = `oswald-${subset}-${weight}-normal.woff2`;
  pairs.push([`node_modules/@fontsource/oswald/files/${name}`, base + `fonts/${name}`]);
}
for (const file of ['roster.json', 'mod.json', 'uniforms.json', 'schedule.json', ...readdirSync('public/mods/HL_2627/logos').map(x => `logos/${x}`)]) {
  pairs.push([`public/mods/HL_2627/${file}`, `${base}mods/HL_2627/${file}`]);
}
for (const [source, copy] of pairs) assert.deepEqual(readFileSync(copy), readFileSync(source), `${copy} differs from ${source}`);
console.log(`Visual reference assets: ${pairs.length} byte-identical files.`);
