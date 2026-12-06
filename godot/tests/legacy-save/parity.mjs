import assert from 'node:assert/strict';
import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

// Generate real career snapshots with the original engine, not simplified mock saves.
const dir = mkdtempSync(join(tmpdir(), 'hockey-legacy-save-'));
try {
  const bundle = join(dir, 'original.mjs');
  await build({stdin:{contents:`export * as game from './src/game/state.ts'; export * as roster from './src/game/roster.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:bundle,logLevel:'silent'});
  const {game,roster}=await import(pathToFileURL(bundle));
  const original=game.createGameState(roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),'ska');
  game.store.set(original);
  for(let i=0;i<12;i++) game.simulateDay(true);
  const played=game.snapshot(game.store.get());
  game.store.set(null); // cancel the original autosave timer; no browser storage is touched.
  assert.equal(played.day,12);
  assert(played.schedule.some(day=>day.some(g=>g.played)), 'career should contain played games');
  // Unknown mod fields must survive exactly, not be lost through a partial C# DTO.
  played.extraModField={ arbitrary:['форма','🏒',null,{x:9007199254740991}],keepMe:true };
  const raw=JSON.stringify(played);
  const wrapped=JSON.stringify({format:'khl-gm-save',version:2,exportedAt:'2026-01-01T00:00:00.000Z',state:played});
  const noVersion=structuredClone(played);delete noVersion.version;
  const future=structuredClone(played);future.version=999;
  const cases=[
    {text:raw,ok:true,wrapped:false,version:2,state:raw},
    {text:wrapped,ok:true,wrapped:true,version:2,state:raw},
    {text:JSON.stringify(noVersion),ok:true,wrapped:false,version:null,state:JSON.stringify(noVersion)},
    {text:JSON.stringify(future),ok:true,wrapped:false,version:999,state:JSON.stringify(future)},
    ...['not json','null','[]','{}',JSON.stringify({format:'khl-gm-save'}),JSON.stringify({format:'khl-gm-save',state:{}}),
      readFileSync('scripts/fixtures/test-roster.json','utf8'),JSON.stringify({...played,userTeamId:'missing'}),
      JSON.stringify({...played,schedule:{}}),JSON.stringify({...played,teams:null}),JSON.stringify({...played,league:null})].map(text=>({text,ok:false}))
  ];
  const fixture=join(dir,'reference.json');writeFileSync(fixture,JSON.stringify({cases}));
  const project=join(dirname(fileURLToPath(import.meta.url)),'LegacySaveParity.csproj');
  const result=spawnSync(process.env.DOTNET||'dotnet',['run','--project',project,'--',fixture],{stdio:'inherit'});
  if(result.error)throw result.error;process.exitCode=result.status??1;
} finally {rmSync(dir,{recursive:true,force:true});}
