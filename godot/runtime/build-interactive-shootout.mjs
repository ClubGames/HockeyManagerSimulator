import {build} from 'esbuild';
import {readFileSync,writeFileSync} from 'node:fs';
import assert from 'node:assert/strict';
const out=await build({entryPoints:['godot/runtime/interactive-shootout.ts'],bundle:true,platform:'browser',format:'iife',globalName:'HockeyInteractiveShootout',target:'es2020',minify:false,legalComments:'inline',define:{'process.env.NODE_ENV':'"production"'},write:false});
const text=out.outputFiles[0].text,path='godot/assets/runtime/interactive-shootout.js';
if(process.argv.includes('--update'))writeFileSync(path,text);else assert.equal(readFileSync(path,'utf8'),text,'Interactive shootout bundle is stale');
console.log(`Interactive shootout: ${Buffer.byteLength(text)} bytes, up to date.`);
