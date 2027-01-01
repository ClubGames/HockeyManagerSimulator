import { setSettings } from '../../src/game/settings';
import { countRenderedFrame, readFrameStats } from '../../src/components/frameStats';
import * as T from 'three';
import React from 'react';
import { PlayerFigure } from '../../src/components/playerModel';
import { FpsOverlay } from '../../src/components/FpsOverlay';
import { createRoot } from 'react-dom/client';
import '../../src/index.css';
import { GoalReplay } from '../../src/components/GoalReplay';
import { parseRosterText } from '../../src/game/roster';
import { GameSim } from '../../src/game/engine';
import { RinkAI } from '../../src/game/rinkAI';
import type { GameEvent } from '../../src/types';

const r = parseRosterText(await (await fetch('/scripts/fixtures/test-roster.json')).text());
const H = r.teams.find(t => t.id === 'ska')!, A = r.teams.find(t => t.id === 'avangard')!;

// Build the agent-rink clip of the first goal (bodies: true — the path the live match uses).
const sim = new GameSim(H, A, r.players);
let clip = null;
let chosenEvent: GameEvent | null = null;
for (let k = 0; k < 3 && !clip; k++) {
  const start = sim.sec;
  const evs = sim.simPeriod();
  const ai = new RinkAI(evs, H, A, r.players, start, sim.sec).runToEnd();
  const goals = evs.filter(e => e.type === 'goal' && e.player);
  for (const e of goals) {
    const c = ai.goalClip(e);
    if (c) { clip = c; chosenEvent = e; break; }
  }
}
if (!clip || !chosenEvent) throw new Error('no goal clip built');
const event: GameEvent = { ...chosenEvent };

let activeScene: T.Object3D | null = null;
const updateWorld = T.Object3D.prototype.updateMatrixWorld;
T.Object3D.prototype.updateMatrixWorld = function(force) {
  if ((this as T.Scene).isScene) { let bones = 0; this.traverse(o => { if ((o as T.Bone).isBone) bones++; }); if (bones) { activeScene = this; (this as T.Scene).onAfterRender = () => { presentedTime = posedTime / clip!.duration; }; } }
  return updateWorld.call(this, force);
};
let posedTime = -1, presentedTime = -1;
const skate = PlayerFigure.prototype.skate;
PlayerFigure.prototype.skate = function(...args: Parameters<PlayerFigure['skate']>) {
  posedTime = args[4]?.now ?? posedTime;
  return skate.apply(this, args);
};
const poses = () => { const out: number[] = []; activeScene?.traverse(o => { if ((o as T.Bone).isBone) out.push(...o.matrixWorld.elements); }); return out; };
const surfaces = () => {
  const materials = new Set<T.Material>();
  activeScene?.traverse(o => { const m = (o as T.Mesh).material; if (m) (Array.isArray(m) ? m : [m]).forEach(x => materials.add(x)); });
  const ice = [...materials].find(m => m.customProgramCacheKey() === 'khl-ice-reflect-4') as T.MeshStandardMaterial | undefined;
  const kits = [...materials].filter(m => m.customProgramCacheKey().startsWith('khl-kit-2')) as T.MeshStandardMaterial[];
  return { ice: ice ? { size: [ice.bumpMap?.image.width, ice.bumpMap?.image.height], shared: ice.bumpMap === ice.roughnessMap,
    data: ice.bumpMap?.colorSpace === T.NoColorSpace, roughness: ice.roughness, bump: ice.bumpScale } : null,
    kits: kits.map(m => m.roughness) };
};
const root = createRoot(document.getElementById('root')!);
const mount = () => root.render(<><FpsOverlay /><GoalReplay motionClip={clip!} event={event} home={H} away={A} players={r.players} onClose={() => root.render(null)} /></>);
(window as unknown as { replayPreview: unknown }).replayPreview = {
  clip, mount, poses, surfaces, setSettings,
  disabledStats: () => { countRenderedFrame(document.querySelector('canvas')!); return readFrameStats(); },
  presentedTime: () => presentedTime,
  tracks: () => { const t = activeScene?.getObjectByName('Skate tracks') as T.LineSegments | undefined; return t ? { count: t.geometry.drawRange.count, size: t.geometry.attributes.position.count } : null; },
  positions: () => {
    const out: { role: string; pos: [number, number, number]; children?: number }[] = [];
    const scene = activeScene;
    if (!scene) return out;
    for (const child of scene.children) {
      const o = child as T.Object3D;
      if ((o as T.Mesh).isMesh) {
        const geo = (o as T.Mesh).geometry as T.BufferGeometry & { parameters?: { radius?: number } };
        if (geo && geo.type === 'CylinderGeometry') out.push({ role: 'puck', pos: [o.position.x, o.position.y, o.position.z] });
        continue;
      }
      if ((o as T.Group).isGroup) {
        const world = new T.Vector3(); o.getWorldPosition(world);
        out.push({ role: 'actor?', pos: [world.x, world.y, world.z], children: o.children.length });
      }
    }
    return out;
  }
};
mount();
