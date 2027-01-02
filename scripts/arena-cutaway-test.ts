// Four-side web arena cutaway, including the goal cages. Run: npx tsx scripts/arena-cutaway-test.ts
import assert from 'node:assert/strict';
import * as T from 'three';
(globalThis as any).document = { createElement: () => ({ width: 0, height: 0, getContext: () => null }) };
const { buildArena } = await import('../src/components/replayArena');
const team = (id: string, color: string) => ({ id, name: id, short: id, primaryColor: color, secondaryColor: '#ffffff' }) as any;
const scene = new T.Scene();
const arena = buildArena(scene, team('A', '#c00000'), team('B', '#0000c0'), 1);
const object = (name: string) => {
  const o = scene.getObjectByName(name);
  assert.ok(o, `missing arena object ${name}`);
  return o;
};
const cameraAt = (x: number, y: number, z: number) => {
  const camera = new T.PerspectiveCamera(45, 1, .05, 250);
  camera.position.set(x, y, z); camera.lookAt(0, 0, 0); camera.updateMatrixWorld(true);
  arena.view(camera);
};
const shown = (name: string) => object(name).visible;

cameraAt(0, 5, 25);
assert.equal(shown('Boards_near'), false, 'near boards cut away');
assert.equal(shown('Glass_near'), false, 'near glass cut away');
assert.equal(shown('GlassRail_near'), false, 'near rail cut away');
assert.equal(shown('Boards_far'), true, 'far boards stay');
assert.equal(shown('GoalLeft'), true); assert.equal(shown('GoalRight'), true);

cameraAt(0, 5, -25);
assert.equal(shown('Boards_far'), false, 'far boards cut away');
assert.equal(shown('Boards_near'), true, 'near boards restore');

cameraAt(-35, 5, 0);
assert.equal(shown('Boards_left'), false, 'left end cut away');
assert.equal(shown('EndNetting_left'), false, 'left end netting cut away');
assert.equal(shown('GoalLeft'), false, 'left goal cage cut away');
assert.equal(shown('GoalRight'), true, 'right goal cage stays');
assert.equal(shown('Boards_right'), true);

cameraAt(35, 5, 0);
assert.equal(shown('Boards_right'), false, 'right end cut away');
assert.equal(shown('EndNetting_right'), false, 'right end netting cut away');
assert.equal(shown('GoalRight'), false, 'right goal cage cut away');
assert.equal(shown('GoalLeft'), true, 'left goal cage stays');

cameraAt(0, 35, 0);
for (const name of ['Boards_near', 'Boards_far', 'Boards_left', 'Boards_right', 'GoalLeft', 'GoalRight']) assert.equal(shown(name), true, `${name} restored from high camera`);
cameraAt(0, 5, 0);
for (const name of ['Boards_near', 'Boards_far', 'Boards_left', 'Boards_right', 'GoalLeft', 'GoalRight']) assert.equal(shown(name), true, `${name} restored inside rink`);

console.log('✓ four-side arena cutaway, goal cages, and visibility restore');
