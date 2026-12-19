// The Godot copy of the player model (godot/assets/models/hockey-player.glb, made by godot/tools/build-player-model.mjs)
// still matches the original src/assets/hockey-player.glb: built from these exact bytes, plain glTF Godot 4.4 imports
// (no EXT_meshopt_compression / KHR_mesh_quantization), the same nodes, skins, joints, materials and vertex counts.
// The kitUp volume changes positions only. Plain Node, no packages.
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';

const root = new URL('../../../', import.meta.url);
const read = path => readFileSync(new URL(path, root));
const json = glb => {
  if (glb.readUInt32LE(0) !== 0x46546c67 || glb.readUInt32LE(4) !== 2) throw new Error('not a glTF 2 binary');
  const len = glb.readUInt32LE(12); if (glb.readUInt32LE(16) !== 0x4e4f534a) throw new Error('first chunk is not JSON');
  return JSON.parse(glb.subarray(20, 20 + len).toString('utf8'));
};
const src = read('src/assets/hockey-player.glb'), dst = read('godot/assets/models/hockey-player.glb');
const a = json(src), b = json(dst);
const fail = m => { console.error('player model: ' + m); process.exit(1); };
const sha = createHash('sha256').update(src).digest('hex');
if (b.asset?.extras?.sourceSha256 !== sha) fail(`built from another original (${b.asset?.extras?.sourceSha256} ≠ ${sha}); rerun godot/tools/build-player-model.mjs`);
if ((b.extensionsUsed ?? []).length || (b.extensionsRequired ?? []).length) fail('still uses extensions: ' + [...(b.extensionsUsed ?? [])].join(', '));
const names = g => g.nodes.map(n => n.name).join(',');
if (names(a) !== names(b)) fail('nodes differ');
if (JSON.stringify(a.skins.map(s => s.joints)) !== JSON.stringify(b.skins.map(s => s.joints))) fail('skins differ');
if (a.materials.map(m => m.name).join() !== b.materials.map(m => m.name).join()) fail('materials differ');
const counts = g => g.meshes.map(m => m.primitives.map(p => [g.accessors[p.attributes.POSITION].count, Object.keys(p.attributes).sort().join('/'), g.materials[p.material].name].join(':')).join(' ')).join(' | ');
if (counts(a) !== counts(b)) fail(`vertex layout differs:\n${counts(a)}\n${counts(b)}`);
for (const n of b.nodes) if (n.skin !== undefined && (n.translation || n.rotation || n.scale)) fail(`skinned node ${n.name} keeps a transform`);
let floats = 0; for (const m of b.meshes) for (const p of m.primitives) for (const k of ['POSITION', 'NORMAL']) if (b.accessors[p.attributes[k]].componentType === 5126) floats++;
console.log(`Player model: Godot copy of ${sha.slice(0, 12)}, ${b.nodes.length} nodes, ${b.skins[0].joints.length} joints, ${b.meshes.reduce((n, m) => n + m.primitives.length, 0)} sections, ${floats} float position/normal streams.`);
