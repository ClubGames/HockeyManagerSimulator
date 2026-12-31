import {build} from 'esbuild';import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';import assert from 'node:assert/strict';
const result=await build({entryPoints:['godot/runtime/replay-kernel.ts'],bundle:true,platform:'browser',format:'iife',globalName:'HockeyReplayKernel',target:'es2020',minify:false,legalComments:'inline',write:false});
const text=result.outputFiles[0].text,path='godot/assets/runtime/replay-kernel.js';
if(process.argv.includes('--update')){mkdirSync('godot/assets/runtime',{recursive:true});writeFileSync(path,text);}else assert.equal(readFileSync(path,'utf8'),text,'Bundled replay kernel is stale');
console.log(`Original replay reconstruction: ${Buffer.byteLength(text)} bytes, up to date.`);
