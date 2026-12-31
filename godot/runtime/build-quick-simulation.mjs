// Reproducible standalone adapter; it does not change any frozen career kernels.
import {build} from 'esbuild';
import {readFileSync,writeFileSync} from 'node:fs';
import assert from 'node:assert/strict';
const out=await build({entryPoints:['godot/runtime/quick-simulation.ts'],bundle:true,platform:'browser',format:'iife',globalName:'HockeyQuickSimulation',target:'es2020',minify:false,legalComments:'inline',define:{'process.env.NODE_ENV':'"production"'},write:false});
const text=out.outputFiles[0].text,path='godot/assets/runtime/quick-simulation.js';
if(process.argv.includes('--update'))writeFileSync(path,text);else assert.equal(readFileSync(path,'utf8'),text,'Quick simulation bundle is stale');
console.log(`Quick simulation: ${Buffer.byteLength(text)} bytes, up to date.`);
