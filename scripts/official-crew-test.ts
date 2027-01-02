// The public crew snapshot must identify the one official who holds the draw puck.
// Run: npx tsx scripts/official-crew-test.ts
import assert from 'node:assert/strict';
import { OfficialCrew, type Official } from '../src/components/officialCrew';
import type { LiveFrame } from '../src/game/rinkPlayback';

const point = (x: number, y: number) => ({ x, y, h: 1.1 });
const frame = (official: { x: number; y: number }, stopped = true, faceoff = true): LiveFrame => ({
  puck: point(official.x, official.y), skaters: [], stopped, faceoff, official: point(official.x, official.y),
});
const onlyDropper = (officials: readonly Official[]) => {
  const selected = officials.filter(o => o.dropper);
  assert.equal(selected.length, 1, 'exactly one official owns the hand target');
  return selected[0];
};

// Centre ice uses a referee; an end dot uses a linesman. The identity survives
// the same public objects that LiveScene3D records for its replay history.
const centre = new OfficialCrew();
const centreDropper = onlyDropper(centre.update(frame({ x: 50, y: 50 }), [], 0));
assert.equal(centreDropper.role, 'ref');
assert.equal(centre.officials.filter(o => o.gesture === 'ready').length, 1);

const end = new OfficialCrew();
const endDropper = onlyDropper(end.update(frame({ x: 50 - 20 / .6, y: 50 + 6.25 / .3 }), [], 0));
assert.equal(endDropper.role, 'line');
assert.equal(endDropper.gesture, 'ready');

// Resuming play clears the identity as well as the gesture; a stale replay
// snapshot must never make another official reach for the puck.
end.update(frame({ x: 50, y: 50 }, false, false), [], 1);
assert.equal(end.officials.filter(o => o.dropper).length, 0);
assert.equal(end.officials.filter(o => o.gesture === 'ready').length, 0);

console.log('✓ official dropper identity in live and replay crew snapshots');
