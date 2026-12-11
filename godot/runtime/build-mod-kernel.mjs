// Reproducibly bundle the mod importer (godot/runtime/mod-kernel.ts) for Jint.
import {build} from 'esbuild';import {readFileSync,writeFileSync} from 'node:fs';import assert from 'node:assert/strict';
export const stubPlugin={name:'mod-stubs',setup(b){
 const stub=(names)=>names.map(n=>`export function ${n}(){throw Error("${n} unavailable in Godot");}`).join('\n');
 b.onLoad({filter:/[\\/]src[\\/]platform\.ts$/},()=>({loader:'js',contents:stub(['isApp','saveFile'])}));
 // zip.ts builds its name decoders at load time; Jint has no TextDecoder (Godot's ZIPReader decodes the names).
 b.onLoad({filter:/[\\/]src[\\/]game[\\/]zip\.ts$/},args=>({loader:'ts',contents:'class TextDecoder { constructor(..._a: unknown[]) {} decode(_b?: unknown): string { throw new Error("TextDecoder unavailable in Godot"); } }\n'+readFileSync(args.path,'utf8')}));
 b.onLoad({filter:/[\\/]src[\\/]game[\\/]modStore\.ts$/},()=>({loader:'js',contents:stub(['ensureModWorker','storedFile','storedMods'])}));
}};
if(import.meta.url===`file://${process.argv[1]}`){
 const out=await build({entryPoints:['godot/runtime/mod-kernel.ts'],bundle:true,platform:'browser',format:'iife',globalName:'HockeyMods',target:'es2020',minify:false,legalComments:'inline',define:{'process.env.NODE_ENV':'"production"'},write:false,plugins:[stubPlugin]});
 const text=out.outputFiles[0].text,path='godot/assets/runtime/mod-kernel.js';
 if(process.argv.includes('--update'))writeFileSync(path,text);else assert.equal(readFileSync(path,'utf8'),text,'Mod kernel bundle is stale');
 console.log(`Mod kernel: ${Buffer.byteLength(text)} bytes, up to date.`);
}
