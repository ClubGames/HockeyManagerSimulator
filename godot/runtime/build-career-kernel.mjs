// Reproducibly bundle original game logic for the embedded runtime.
import {build} from 'esbuild';import {readFileSync,writeFileSync} from 'node:fs';import assert from 'node:assert/strict';
const out=await build({entryPoints:['godot/runtime/career-kernel.ts'],bundle:true,platform:'browser',format:'iife',globalName:'HockeyCareerKernel',target:'es2020',minify:false,legalComments:'inline',define:{'process.env.NODE_ENV':'"production"'},write:false,plugins:[{name:'state-adapter',setup(b){
 b.onResolve({filter:/^react$/},()=>({path:'react-stub',namespace:'godot-stubs'}));
 b.onLoad({filter:/.*/,namespace:'godot-stubs'},()=>({loader:'js',contents:'export function useSyncExternalStore(){throw Error(\"React unavailable in Godot\");}'}));
 const stub=(names)=>names.map(n=>`export function ${n}(){throw Error(\"${n} unavailable in Godot\");}`).join('\n');
 b.onLoad({filter:/[\\/]src[\\/]platform\.ts$/},()=>({loader:'js',contents:stub(['isApp','saveFile'])}));
 b.onLoad({filter:/[\\/]src[\\/]game[\\/]mods\.ts$/},()=>({loader:'js',contents:stub(['careerMod','loadModRoster'])}));
 b.onLoad({filter:/[\\/]src[\\/]game[\\/]storage\.ts$/},()=>({loader:'js',contents:stub(['clearLegacy','deleteSave','getBackend','listMetas','readLegacy','readSave','storageError','writeSave'])}));
 b.onLoad({filter:/[\\/]src[\\/]game[\\/]press\.ts$/},args=>({loader:'ts',contents:readFileSync(args.path,'utf8')+'\nexport function __godotResetPressSeq() { pressSeq = 1; }\n'}));
 b.onLoad({filter:/[\\/]src[\\/]game[\\/]state\.ts$/},args=>{
 const src=readFileSync(args.path,'utf8');if(!src.includes('let newsId = 1;'))throw Error('state.ts news marker changed');
 return {loader:'ts',contents:src+'\nconst setTimeout = (_fn: () => void, _ms: number) => 0; const clearTimeout = (_id: unknown) => {};\nexport function __godotSetNewsId(id: number) { newsId = id; }\n'};
});}}]});
const text=out.outputFiles[0].text,path='godot/assets/runtime/career-kernel.js';if(process.argv.includes('--update')){const {mkdirSync}=await import('node:fs');mkdirSync('godot/assets/runtime',{recursive:true});writeFileSync(path,text);}else assert.equal(readFileSync(path,'utf8'),text,'Bundled original career kernel is stale');console.log(`Original career kernel: ${Buffer.byteLength(text)} bytes, up to date.`);
