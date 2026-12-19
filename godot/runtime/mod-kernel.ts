// User mods (leagues) for Godot: the original's importer, unchanged, run on file texts the C# side reads.
// - manifest(): mods.ts entryFrom — name, roster/schedule file names, cover — from mod.json (BOM stripped);
// - load(): mods.ts loadMod + loadModRoster, with the files already read instead of fetched;
// - zipPlan(): zip.ts modsInZip — which archive entries form which mod folder (zip-slip and junk filtered).
// Math.random (generated contracts, coaches of a roster that lacks them) is a seeded LCG for the call, so a
// mod imports the same way in Jint as in Node for the same seed.
import { parseRosterText } from '../../src/game/roster';
import type { NormalizedRoster } from '../../src/game/roster';
import { applyUniformsFile } from '../../src/game/uniforms';
import { modBase, modUrl, rebaseRosterAssets } from '../../src/game/mods';
import { parseCalendarEvents, parseScheduleFile, scheduleDateToDay } from '../../src/game/schedule';
import { modsInZip, safeFolderName, zipSegments } from '../../src/game/zip';
import type { ZipEntry } from '../../src/game/zip';

const str = (v: unknown) => (typeof v === 'string' && v.trim() ? v.trim() : undefined);

export interface Entry { id: string; base: string; name: string; description?: string; author?: string; version?: string; roster: string; schedule: string | null; cover?: string }

/** mods.ts entryFrom, for a folder id and the mod.json text (null — no mod.json; broken JSON — defaults). */
export function manifest(id: string, text: string | null): string {
  let m: any = {};
  if (text !== null) { try { m = JSON.parse(text.replace(/^\ufeff/, '')); } catch { m = {}; } }
  const base = modBase(id);
  const schedule = m?.schedule === null || m?.schedule === false ? null : str(m?.schedule) ?? 'schedule.json';
  const cover = str(m?.cover) ?? str(m?.logo);
  const e: Entry = {
    id, base,
    name: str(m?.name) ?? id.replace(/_/g, ' '),
    ...(str(m?.description) ? { description: str(m?.description) } : {}),
    ...(str(m?.author) ? { author: str(m?.author) } : {}),
    ...(m?.version !== undefined && m?.version !== null && String(m.version).trim() ? { version: String(m.version).trim() } : {}),
    roster: str(m?.roster) ?? 'roster.json',
    schedule,
    ...(cover ? { cover: modUrl(base, cover) } : {}),
  };
  return JSON.stringify(e);
}

function fetchLikeJson(text: string): unknown {
  const t = text.trim();
  if (!t.startsWith('{') && !t.startsWith('[')) throw new Error('файл не найден (сервер вернул не JSON)');
  try { return JSON.parse(t); } catch (e) { throw new Error('ошибка разбора JSON: ' + (e as Error).message); }
}

function seeded<T>(seed: number, fn: () => T): T {
  const original = Math.random; let s = (seed >>> 0) || 1;
  Math.random = () => { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; return s / 4294967296; };
  try { return fn(); } finally { Math.random = original; }
}

/**
 * mods.ts loadMod for an entry and its files' texts (null — the file is absent). Returns the normalized roster
 * with `mod` set and its `warnings` kept (raw/filled dropped, as the built-in reference does).
 */
export function load(entryJson: string, rosterText: string, uniformsText: string | null, scheduleText: string | null, seed: number): string {
  const m = JSON.parse(entryJson) as Entry;
  return seeded(seed, () => {
    const rosterUrl = modUrl(m.base, m.roster);
    let r: NormalizedRoster;
    try {
      const t = rosterText.trim();
      if (!t.startsWith('{') && !t.startsWith('[')) throw new Error('Файл не похож на JSON (возможно, сервер вернул index.html вместо roster.json)');
      r = parseRosterText(t);
      const uniformsUrl = modUrl(m.base, 'uniforms.json');
      if (uniformsText !== null) {
        try {
          const text = uniformsText.trim();
          if (!/^<!doctype html|^<html/i.test(text)) applyUniformsFile(r.teams, JSON.parse(text), message => r.warnings.push(`uniforms.json: ${message}`));
        } catch (e) {
          r.warnings.push(`Форма ${uniformsUrl} не загружена: ${(e as Error).message}. Используются прежние комплекты`);
        }
      }
      rebaseRosterAssets(r, m.base);
    } catch (e) {
      throw new Error(`${rosterUrl}: ${(e as Error)?.message ?? e}`);
    }
    if (m.schedule) {
      let json: unknown;
      try { json = scheduleText === null ? undefined : fetchLikeJson(scheduleText); } catch { json = undefined; }
      const ev = json !== undefined ? parseCalendarEvents(json, r.season) : { warnings: [] as string[], events: undefined };
      r.warnings.push(...ev.warnings);
      if (ev.events) r.calendarEvents = { season: r.season, events: ev.events };
      const games = Array.isArray(json) ? json : (json as { games?: unknown } | undefined)?.games;
      if (json !== undefined && !(ev.events && (!Array.isArray(games) || !games.length))) {
        try {
          const sch = parseScheduleFile(json, r.teams.map((t) => t.id), r.season, 1);
          for (const e of ev.events ?? []) {
            if (e.type !== 'break') continue;
            const a = scheduleDateToDay(e.from, r.season), b = scheduleDateToDay(e.to, r.season);
            const n = sch.days.slice(a, b + 1).reduce((k, d) => k + d.length, 0);
            if (n) sch.warnings.push(`Календарь: на паузу «${e.title}» (${e.from}–${e.to}) назначено матчей: ${n}`);
          }
          r.schedule = { days: sch.days, nextId: sch.nextId };
          r.warnings.push(...sch.warnings);
          if (sch.gamesPerTeam !== null && sch.gamesPerTeam !== r.gamesPerTeam) {
            r.warnings.push(`Календарь: ${sch.gamesPerTeam} матчей на клуб (в ростере указано ${r.gamesPerTeam}) — используется календарь`);
            r.gamesPerTeam = sch.gamesPerTeam;
          }
        } catch (e) {
          r.warnings.push(`Календарь ${m.schedule} не подошёл (${(e as Error).message}) — календарь составлен автоматически`);
        }
      }
    }
    r.mod = { id: m.id, name: m.name, base: m.base, roster: rosterUrl };
    const out = r as NormalizedRoster & { raw?: unknown; filled?: unknown };
    delete out.raw; delete out.filled;
    return JSON.stringify(out);
  });
}

/** zip.ts modsInZip over the archive's entry names: [{ id, files: [{ rel, name }] }]; throws when it holds no mod. */
export function zipPlan(entriesJson: string, archiveName: string): string {
  const names = JSON.parse(entriesJson) as { name: string; dir: boolean }[];
  const entries = names.map((n) => ({ name: n.name, dir: n.dir, size: 0, read: async () => new Uint8Array() }) as unknown as ZipEntry);
  const packs = modsInZip(entries, archiveName);
  return JSON.stringify(packs.map((p) => ({ id: p.id, files: p.files.map((f) => ({ rel: f.rel, name: f.entry.name })) })));
}

/** The name an installed mod is listed under: mod.json `name` (BOM stripped), else the folder (storeModZip). */
export function installedName(id: string, modJsonText: string | null): string {
  if (modJsonText === null) return id;
  try {
    const m = JSON.parse(modJsonText.replace(/^\ufeff/, ''));
    if (m && typeof m.name === 'string' && m.name.trim()) return m.name.trim();
  } catch { /* broken mod.json: the folder name */ }
  return id;
}

export { safeFolderName, zipSegments, modBase, modUrl };
