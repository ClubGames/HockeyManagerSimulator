import {build} from 'esbuild';
import {readFileSync,writeFileSync} from 'node:fs';
import assert from 'node:assert/strict';
import {resolve} from 'node:path';
// src/net/match.ts takes outroSpecOf from matchOutro.ts, which pulls in the 3D arena (three): the runtime takes the
// checked copy instead (godot/runtime/outro-spec.ts, see godot/tests/match-outro).
const outroCopy={name:'outro-copy',setup(b){b.onResolve({filter:/components\/matchOutro$/},()=>({path:resolve('godot/runtime/outro-spec.ts')}));}};
const out=await build({entryPoints:['godot/runtime/online-match.ts'],bundle:true,platform:'browser',format:'iife',globalName:'HockeyOnlineMatch',target:'es2020',minify:false,legalComments:'inline',define:{'process.env.NODE_ENV':'"production"'},write:false,plugins:[outroCopy]});
const text=out.outputFiles[0].text,path='godot/assets/runtime/online-match.js';
if(process.argv.includes('--update'))writeFileSync(path,text);else assert.equal(readFileSync(path,'utf8'),text,'Online match bundle is stale');
console.log(`Online match: ${Buffer.byteLength(text)} bytes, up to date.`);
