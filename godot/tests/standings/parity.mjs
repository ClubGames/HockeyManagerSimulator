import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hockey-standings-'));
try {
  const bundle=join(dir,'original.mjs');
  await build({stdin:{contents:`export {compareTeams,rankAll,rankConference,roundName} from './src/game/state.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:bundle,logLevel:'silent'});
  const src=await import(pathToFileURL(bundle));
  let seed=9183;const rnd=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;};
  const teams={};const teamOrder=[];
  for(let i=0;i<200;i++) {
    const id=`club-${i}`;teamOrder.push(id);
    teams[id]={id,conference:i%2?'East':'West',record:{points:Math.floor(rnd()*10),w:Math.floor(rnd()*8),otw:Math.floor(rnd()*5),gf:Math.floor(rnd()*15),ga:Math.floor(rnd()*15)}};
  }
  for(let i=0;i<7;i++) teams['tied-'+i]={id:'tied-'+i,conference:'West',record:{points:8,w:3,otw:1,gf:10,ga:9}},teamOrder.push('tied-'+i);
  const state={teams,teamOrder};
  const pairs=[];
  for(let i=0;i<2000;i++) {
    const a=teamOrder[Math.floor(rnd()*teamOrder.length)],b=teamOrder[Math.floor(rnd()*teamOrder.length)];
    pairs.push({a,b,sign:Math.sign(src.compareTeams(teams[a],teams[b]))});
  }
  const ranking={all:src.rankAll(state).map(t=>t.id),east:src.rankConference(state,'East').map(t=>t.id),west:src.rankConference(state,'West').map(t=>t.id),empty:src.rankConference(state,'unknown').map(t=>t.id)};
  const rounds=Array.from({length:9},(_,i)=>({round:i-2,name:src.roundName(i-2)}));
  const fixture=join(dir,'reference.json');writeFileSync(fixture,JSON.stringify({teams,teamOrder,pairs,ranking,rounds}));
  const project=join(dirname(fileURLToPath(import.meta.url)),'StandingsParity.csproj');
  const result=spawnSync(process.env.DOTNET||'dotnet',['run','--project',project,'--',fixture],{stdio:'inherit'});
  if(result.error)throw result.error;process.exitCode=result.status??1;
} finally {rmSync(dir,{recursive:true,force:true});}
