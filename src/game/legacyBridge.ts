// Automatic non-destructive save bridge for migrating careers from the legacy (non-Godot) app
// to the Godot version via Documents/Hockey Simulator Manager/saves/auto-<id>.json.
// Never modifies or deletes existing IndexedDB/localStorage saves.

import { listMetas, readSave } from './storage';

const SYNC_INDEX_KEY = 'khl-gm:legacy-bridge-index:v1';
const SAVE_FORMAT = 'khl-gm-save';
const SAVE_VERSION = 2;

type SyncIndex = Record<string, string>;

declare global {
  interface Window {
    khlAndroid?: {
      autoExportSave?: (name: string, json: string) => boolean;
    };
  }
}

function canAutoExport(): boolean {
  if (typeof window === 'undefined') return false;
  return typeof window.khlDesktop?.autoExportSave === 'function'
    || typeof window.khlAndroid?.autoExportSave === 'function';
}

function safeFileName(id: string): string {
  const clean = id.replace(/[^a-zA-Z0-9_-]/g, '_').slice(0, 64) || 'career';
  return `auto-${clean}.json`;
}

function loadSyncIndex(): SyncIndex {
  try {
    const raw = window.localStorage.getItem(SYNC_INDEX_KEY);
    if (!raw) return {};
    const parsed = JSON.parse(raw);
    return parsed && typeof parsed === 'object' ? (parsed as SyncIndex) : {};
  } catch {
    return {};
  }
}

function saveSyncIndex(index: SyncIndex): void {
  try {
    window.localStorage.setItem(SYNC_INDEX_KEY, JSON.stringify(index));
  } catch {
    /* ignore quota/incognito errors */
  }
}

let running = false;
let pending = false;

/** Exports every changed legacy career slot into the shared handoff folder without dialogs. */
export async function syncLegacyExports(): Promise<number> {
  if (!canAutoExport()) return 0;
  if (running) {
    pending = true;
    return 0;
  }
  running = true;
  let exported = 0;
  try {
    const metas = await listMetas();
    const index = loadSyncIndex();
    let dirty = false;
    for (const meta of metas) {
      const fingerprint = `${meta.updatedAt}:${meta.seasonNumber}:${meta.phase}:${meta.day}:${meta.gp}:${meta.points}`;
      if (index[meta.id] === fingerprint) continue;
      const state = await readSave(meta.id);
      if (!state || typeof state !== 'object') continue;
      const payload = JSON.stringify({
        format: SAVE_FORMAT,
        version: SAVE_VERSION,
        exportedAt: new Date().toISOString(),
        source: 'auto-bridge',
        state,
      });
      const name = safeFileName(meta.id);
      let ok = false;
      if (typeof window.khlDesktop?.autoExportSave === 'function') {
        ok = Boolean(await window.khlDesktop.autoExportSave({ name, json: payload }));
      } else if (typeof window.khlAndroid?.autoExportSave === 'function') {
        ok = Boolean(window.khlAndroid.autoExportSave(name, payload));
      }
      if (ok) {
        index[meta.id] = fingerprint;
        dirty = true;
        exported++;
      }
    }
    if (dirty) saveSyncIndex(index);
  } catch {
    /* bridge is best-effort and must never disturb gameplay */
  } finally {
    running = false;
    if (pending) {
      pending = false;
      void syncLegacyExports();
    }
  }
  return exported;
}

let started = false;

/** Starts periodic + lifecycle-driven automatic export of legacy saves for Godot pickup. */
export function startLegacyAutoExport(): void {
  if (started || !canAutoExport()) return;
  started = true;
  const trigger = () => { void syncLegacyExports(); };
  window.setTimeout(trigger, 4000);
  window.setInterval(trigger, 60_000);
  window.addEventListener('pagehide', trigger);
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'hidden') trigger();
  });
}
