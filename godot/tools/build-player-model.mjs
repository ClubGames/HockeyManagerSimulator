// Makes the Godot copy of the original player model: src/assets/hockey-player.glb decoded from
// EXT_meshopt_compression and KHR_mesh_quantization (Godot 4.4 imports neither) into plain float glTF.
// Same skin, bones, materials and the baked COLOR_0 kit coordinates. The kit volume the original adds at load
// (kitUp, src/components/playerGear.ts: jersey over shoulder pads, hockey pants, shin guards) is baked into the
// bind-pose positions here with the same shape functions, so Godot gets the body already in full kit.
// npm install --no-save @gltf-transform/core@4 @gltf-transform/extensions@4 @gltf-transform/functions@4 meshoptimizer
// node godot/tools/build-player-model.mjs   (checked by godot/tests/player-model/check.mjs)
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { dequantize, prune } from '@gltf-transform/functions';
import { MeshoptDecoder } from 'meshoptimizer';

const source = new URL('../../src/assets/hockey-player.glb', import.meta.url);
const target = new URL('../assets/models/hockey-player.glb', import.meta.url);
await MeshoptDecoder.ready;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.decoder': MeshoptDecoder });
const doc = await io.read(source.pathname);
await doc.transform(dequantize({ pattern: /.*/ }));
for (const ext of doc.getRoot().listExtensionsUsed()) ext.dispose();
// A skinned mesh's own node transform is ignored by the glTF spec (the skin's inverse bind matrices carry the bind
// pose) but not by every importer; the Casual meshes still have the FBX one (−90° about x, ×100). Identity makes
// every reading agree on the rest body: feet at 0, the top of the head at 1.82 m.
for (const node of doc.getRoot().listNodes()) if (node.getSkin()) node.setTranslation([0, 0, 0]).setRotation([0, 0, 0, 1]).setScale([1, 1, 1]);
// ---- kitUp (playerGear.ts), verbatim maths: character space of the rest pose, metres, +y up, +z forward ----
const smooth = (a, b, v) => { const t = Math.max(0, Math.min(1, (v - a) / (b - a))); return t * t * (3 - 2 * t); };
const lerp = (a, b, t) => a + (b - a) * t;
const ARM_AXIS = { y: 1.432, z: .06 }, SHOULDER_X = .28, TORSO_Z = .05;
const HIP = { y: .964, z: .045 }, KNEE = { y: .533, z: .087 }, ANKLE = { y: .023, z: .062 }, LEG_X = .121;
const jersey = p => {
  const ax = Math.abs(p[0]), side = Math.sign(p[0]) || 1;
  const arm = smooth(.2, .31, ax);
  const collar = 1 - smooth(1.49, 1.56, p[1]) * (1 - smooth(.07, .13, ax));
  const shoulders = smooth(1.28, 1.4, p[1]);
  const sx = 1 + collar * lerp(.36, .13, shoulders), sz = 1 + collar * lerp(.32, .36, shoulders);
  const pad = smooth(.1, .2, ax) * smooth(1.36, 1.46, p[1]) * (1 - arm) * .028;
  const tx = p[0] * sx, ty = p[1] + pad, tz = TORSO_Z + (p[2] - TORSO_Z) * sz;
  const along = ax - SHOULDER_X;
  const sa = 1.42 - .2 * smooth(.05, .3, along) + .08 * Math.exp(-(((along - .07) / .05) ** 2));
  const ay = ARM_AXIS.y + (p[1] - ARM_AXIS.y) * sa, az = ARM_AXIS.z + (p[2] - ARM_AXIS.z) * sa;
  const axx = p[0] + side * SHOULDER_X * (sx - 1);
  return [lerp(tx, axx, arm), lerp(ty, ay, arm), lerp(tz, az, arm)];
};
const pants = p => {
  const hips = smooth(.78, .95, p[1]), side = Math.sign(p[0]) || 1;
  const hx = p[0] * lerp(1.3, 1.5, smooth(.9, 1.02, p[1])), hz = TORSO_Z + (p[2] - TORSO_Z) * 1.42;
  const t = (p[1] - KNEE.y) / (HIP.y - KNEE.y), cz = lerp(KNEE.z, HIP.z, t), cx = side * LEG_X;
  const lx = cx * 1.12 + (p[0] - cx) * 1.42, lz = cz + (p[2] - cz) * 1.45;
  return [lerp(lx, hx, hips), p[1], lerp(lz, hz, hips)];
};
const shins = p => {
  const side = Math.sign(p[0]) || 1, cx = side * LEG_X;
  const t = Math.max(0, Math.min(1, (p[1] - ANKLE.y) / (KNEE.y - ANKLE.y))), cz = lerp(ANKLE.z, KNEE.z, t);
  const s = lerp(1.3, 1.55, smooth(.15, .5, p[1]));
  const cap = Math.exp(-(((p[1] - .54) / .06) ** 2)) * Math.max(0, p[2] - cz) * .5;
  return [cx * 1.1 + (p[0] - cx) * s, p[1], cz + (p[2] - cz) * (s + cap)];
};
// Body_1 = the Jersey section of Casual_Body, Legs_1 = the Skin section of Casual_Legs (socks), Legs_2 = Pants.
const SHAPES = { 'Casual_Body/Jersey': jersey, 'Casual_Legs/Pants': pants, 'Casual_Legs/Skin': shins };
const mat4 = () => new Array(16).fill(0);
const mul4 = (a, b) => { const o = mat4(); for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) { let v = 0; for (let k = 0; k < 4; k++) v += a[k * 4 + r] * b[c * 4 + k]; o[c * 4 + r] = v; } return o; };
const apply = (m, p) => [m[0] * p[0] + m[4] * p[1] + m[8] * p[2] + m[12], m[1] * p[0] + m[5] * p[1] + m[9] * p[2] + m[13], m[2] * p[0] + m[6] * p[1] + m[10] * p[2] + m[14]];
const invert = m => { // general 4×4 inverse (affine blend of bone matrices)
  const inv = mat4(), [a00, a01, a02, a03, a10, a11, a12, a13, a20, a21, a22, a23, a30, a31, a32, a33] = m;
  const b00 = a00 * a11 - a01 * a10, b01 = a00 * a12 - a02 * a10, b02 = a00 * a13 - a03 * a10, b03 = a01 * a12 - a02 * a11;
  const b04 = a01 * a13 - a03 * a11, b05 = a02 * a13 - a03 * a12, b06 = a20 * a31 - a21 * a30, b07 = a20 * a32 - a22 * a30;
  const b08 = a20 * a33 - a23 * a30, b09 = a21 * a32 - a22 * a31, b10 = a21 * a33 - a23 * a31, b11 = a22 * a33 - a23 * a32;
  const det = 1 / (b00 * b11 - b01 * b10 + b02 * b09 + b03 * b08 - b04 * b07 + b05 * b06);
  inv[0] = (a11 * b11 - a12 * b10 + a13 * b09) * det; inv[1] = (a02 * b10 - a01 * b11 - a03 * b09) * det; inv[2] = (a31 * b05 - a32 * b04 + a33 * b03) * det; inv[3] = (a22 * b04 - a21 * b05 - a23 * b03) * det;
  inv[4] = (a12 * b08 - a10 * b11 - a13 * b07) * det; inv[5] = (a00 * b11 - a02 * b08 + a03 * b07) * det; inv[6] = (a32 * b02 - a30 * b05 - a33 * b01) * det; inv[7] = (a20 * b05 - a22 * b02 + a23 * b01) * det;
  inv[8] = (a10 * b10 - a11 * b08 + a13 * b06) * det; inv[9] = (a01 * b08 - a00 * b10 - a03 * b06) * det; inv[10] = (a30 * b04 - a31 * b02 + a33 * b00) * det; inv[11] = (a21 * b02 - a20 * b04 - a23 * b00) * det;
  inv[12] = (a11 * b07 - a10 * b09 - a12 * b06) * det; inv[13] = (a00 * b09 - a01 * b07 + a02 * b06) * det; inv[14] = (a31 * b01 - a30 * b03 - a32 * b00) * det; inv[15] = (a20 * b03 - a21 * b01 + a22 * b00) * det;
  return inv;
};
let reshaped = 0;
for (const node of doc.getRoot().listNodes()) {
  const mesh = node.getMesh(), skin = node.getSkin(); if (!mesh || !skin) continue;
  const joints = skin.listJoints(), ibm = skin.getInverseBindMatrices();
  const bind = joints.map((j, k) => mul4(j.getWorldMatrix(), ibm.getElement(k, [])));
  for (const prim of mesh.listPrimitives()) {
    const shape = SHAPES[node.getName() + '/' + prim.getMaterial()?.getName()]; if (!shape) continue;
    const src = prim.getAttribute('POSITION'), J = prim.getAttribute('JOINTS_0'), W = prim.getAttribute('WEIGHTS_0');
    const out = new Float32Array(src.getCount() * 3), p = [], j = [], w = [];
    for (let i = 0; i < src.getCount(); i++) {
      src.getElement(i, p); J.getElement(i, j); W.getElement(i, w);
      const blend = mat4(); for (let k = 0; k < 4; k++) if (w[k]) for (let e = 0; e < 16; e++) blend[e] += bind[j[k]][e] * w[k];
      const q = apply(invert(blend), shape(apply(blend, p))); out.set(q, i * 3);
    }
    // A section of its own (an accessor shared with another section must not change there).
    prim.setAttribute('POSITION', doc.createAccessor().setType('VEC3').setArray(out).setBuffer(src.getBuffer())); reshaped++;
  }
}
if (reshaped !== 3) throw new Error('kitUp sections not found: ' + reshaped);
await doc.transform(prune({ propertyTypes: ['Accessor'], keepAttributes: true }));
const sha = createHash('sha256').update(readFileSync(source)).digest('hex');
doc.getRoot().getAsset().extras = { source: 'src/assets/hockey-player.glb', sourceSha256: sha, tool: 'godot/tools/build-player-model.mjs' };
await io.write(target.pathname, doc);
console.log('wrote', target.pathname, 'from', sha);
