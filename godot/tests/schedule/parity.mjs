import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-schedule-'));
try {
  const file=join(dir,'source.mjs');await build({stdin:{contents:`export * from './src/game/schedule.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});
  const src=await import(pathToFileURL(file));const cases=[];
  function add(teams,games,season='2026/27',breaks,firstId=1) {
    cases.push({teams,games,season,breaks,firstId,layout:src.seasonLayout(games,season),expected:src.buildSchedule(teams,games,firstId,season,breaks)});
  }
  const built=JSON.parse(readFileSync('public/mods/HL_2627/roster.json','utf8')).teams.map(({id,conference,division})=>({id,conference,division}));
  const calendar=JSON.parse(readFileSync('public/mods/HL_2627/schedule.json','utf8'));
  const events=src.parseCalendarEvents(calendar,'2026/27').events;
  const breaks=src.eventBreaks(src.seasonEvents({calendarEvents:events,calendarEventsSeason:'2026/27',league:{season:'2026/27'}}));
  add(built.slice(0,6),40,'0001/02'); add(built.slice(0,6),40,'0099/00');
  add(built,68,'2026/27',breaks);add(built,68);add(built,68,'2025/26');add(built,68,'2027/28',[],100);
  for(let n=0;n<=16;n++) for(const games of [0,1,4,11,30,40,54]) {
    const teams=Array.from({length:n},(_,i)=>({id:`team-${i}`, ...(n%3===0?{}:{conference:i<n/2?'West':'East',division:`div-${Math.floor(i/3)}`})}));
    add(teams,games,['2025/26','2026/27','2032/33'][n%3],n%4===0?[[3,5],[18,22]]:undefined,n+1);
  }
  const fixture=join(dir,'fixture.json');writeFileSync(fixture,JSON.stringify(cases));
  const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/schedule/ScheduleParity.csproj','--',fixture],{stdio:'inherit'});
  if(p.error)throw p.error;process.exitCode=p.status??1;
} finally {rmSync(dir,{recursive:true,force:true});}
