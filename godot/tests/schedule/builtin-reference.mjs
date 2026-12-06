// Expected calendar for the shipped HL mod, produced by the original generator with its schedule.json events.
import assert from 'node:assert/strict';
import { build } from 'esbuild';
import { readFileSync, writeFileSync } from 'node:fs';
const bundle=await build({stdin:{contents:`export * as roster from './src/game/roster.ts';export * as dates from './src/game/schedule.ts';`,resolveDir:process.cwd()},bundle:true,platform:'node',format:'cjs',write:false});
const m={exports:{}};new Function('module','exports',bundle.outputFiles[0].text)(m,m.exports);const {roster,dates}=m.exports;
const raw=JSON.parse(readFileSync('public/mods/HL_2627/roster.json','utf8'));
const normalized=roster.parseRosterText(JSON.stringify(raw));
const rawTeams=raw.teams.map(({id,conference,division})=>({id,conference,division}));
const teams=normalized.teams.map(({id,conference,division})=>({id,conference,division}));assert.deepEqual(teams,rawTeams);
const events=dates.parseCalendarEvents(JSON.parse(readFileSync('public/mods/HL_2627/schedule.json','utf8')),normalized.season);
assert.equal(events.warnings.length,0);
const breaks=dates.eventBreaks(dates.seasonEvents({calendarEvents:events.events,calendarEventsSeason:normalized.season,league:{season:normalized.season}}));
const expected=dates.buildSchedule(teams,normalized.gamesPerTeam,1,normalized.season,breaks);
const path='godot/assets/reference/builtin-schedule-smoke.json';
if(process.argv.includes('--update')) writeFileSync(path,JSON.stringify(expected)+'\n');
assert.deepEqual(JSON.parse(readFileSync(path,'utf8')),expected);
assert.equal(expected.days.flat().length,816);console.log(`Built-in calendar: ${expected.days.length} days, 816 games, original mod event pauses and exact order.`);
