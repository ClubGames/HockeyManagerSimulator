// Isolated, deterministic presentation adapter for unsaved quick games.
import {build} from 'esbuild';import {readFileSync,writeFileSync} from 'node:fs';import assert from 'node:assert/strict';
const out=await build({entryPoints:['godot/runtime/quick-playback.ts'],bundle:true,platform:'browser',format:'iife',globalName:'HockeyQuickPlayback',target:'es2020',minify:false,legalComments:'inline',write:false});
const text=out.outputFiles[0].text,path='godot/assets/runtime/quick-playback.js';if(process.argv.includes('--update'))writeFileSync(path,text);else assert.equal(readFileSync(path,'utf8'),text,'Quick playback bundle is stale');console.log(`Quick playback: ${Buffer.byteLength(text)} bytes, up to date.`);
