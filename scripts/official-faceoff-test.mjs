// The official's world face and the displayed puck contact, using the real rig and the same fixed
// model-to-body quarter-turn as replayCache. Run: node scripts/official-faceoff-test.mjs
import assert from 'node:assert/strict';
import { Group, Quaternion, Vector3 } from 'three';
import { playerFigures } from './fixtures/playerFigure.mjs';

const fixture = await playerFigures();
try {
  const figure = fixture.make('R', { official: 'ref' });
  const parent = new Group();
  parent.add(figure.root);
  figure.root.rotation.y = Math.PI / 2; // model +z forward -> body +x forward
  const basePuck = new Vector3(.75, 1.32, 0);
  for (const heading of [0, .7, -1.2]) {
    parent.rotation.y = heading;
    parent.updateMatrixWorld(true);
    const expectedPuck = basePuck.clone().applyAxisAngle(new Vector3(0, 1, 0), heading);
    const localPuck = figure.root.worldToLocal(expectedPuck.clone());
    figure.officiate({ phase: 0, amp: 0, gesture: 'ready', t: 1, windup: 1, puck: localPuck });
    figure.root.updateMatrixWorld(true);
    const hand = figure.bones.HandR.getWorldPosition(new Vector3());
    // The glove approaches from behind/below the centre. Without the puck target the old pose is
    // about 0.21 m away; the attached pose stays below 0.18 m without changing the puck track.
    assert.ok(hand.distanceTo(expectedPuck) < .18, `official hand missed the puck at heading ${heading}: ${hand.distanceTo(expectedPuck)}`);
    const face = new Vector3(0, 0, 1).applyQuaternion(figure.root.getWorldQuaternion(new Quaternion()));
    const expectedFace = new Vector3(Math.cos(heading), 0, -Math.sin(heading));
    assert.ok(face.distanceTo(expectedFace) < 1e-6, `world face mismatch at heading ${heading}`);
  }
  console.log('✓ official world heading and faceoff hand contact at three headings');
} finally {
  await fixture.close();
}
