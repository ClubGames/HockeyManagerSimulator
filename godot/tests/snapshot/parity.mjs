import assert from 'node:assert/strict';
import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
const dir = mkdtempSync(join(tmpdir(), 'hockey-snapshot-'));
try {
  const bundle=join(dir,'source.mjs');
  await build({stdin:{contents:`export * as game from './src/game/state.ts'; export * as roster from './src/game/roster.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:bundle,logLevel:'silent'});
  const {game,roster}=await import(pathToFileURL(bundle));
  const s=game.createGameState(roster.parseRosterText(readFileSync('scripts/fixtures/test-roster.json','utf8')),'ska');
  game.store.set(s); for(let i=0;i<12;i++) game.simulateDay(true);
  const real=structuredClone(game.store.get()); game.store.set(null);
  const cases=[];
  const add=state=>{const before=JSON.stringify(state);const expected=game.snapshot(state);assert.equal(JSON.stringify(state),before);cases.push({state,expected});};
  add(real);
  // More than 12 user games, games for other clubs, absent maps, missing goalies,
  // arbitrary extension properties, multiple games per day and duplicate IDs.
  for(let t=0;t<50;t++) {
    const state={userTeamId:'a', extra:{mod:'🏒'}, schedule:[]};
    for(let i=0;i<40;i++) {
      const result=i%9===0?null:{homeGoalie:i%4?'g1':null,awayGoalie:i%5?'g2':null,lines:{g1:{saves:i},g2:{saves:i+1},skater:{goals:2}},events:[{type:'goal'}],homeDressed:['x'],awayDressed:['y'],...(i%7?{shotMap: i%11===0?[]:[{x:i}]}:{}),extra:{i}};
      const g={id:i===39 && t%2===0?3:i,played:i%6!==0,home:i%3?'a':'b',away:'c',result};
      if(i%2===0)state.schedule.push([]);state.schedule.at(-1).push(g);
    }
    add(state);
  }
  const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify(cases));
  const proc=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/snapshot/SnapshotParity.csproj','--',fixture],{stdio:'inherit'});
  if(proc.error)throw proc.error;process.exitCode=proc.status??1;
} finally {rmSync(dir,{recursive:true,force:true});}
