// Reproducibly bundle original game logic for the embedded runtime.
import {build} from 'esbuild';import {readFileSync,writeFileSync} from 'node:fs';import assert from 'node:assert/strict';
const out=await build({entryPoints:['godot/runtime/career-kernel.ts'],bundle:true,platform:'browser',format:'iife',globalName:'HockeyCareerKernel',target:'es2020',minify:false,legalComments:'inline',define:{'process.env.NODE_ENV':'"production"'},write:false,plugins:[{name:'live-match-adapter',setup(b){
 b.onLoad({filter:/[\\/]godot[\\/]runtime[\\/]career-kernel\.ts$/},args=>{
  let src=readFileSync(args.path,'utf8');
  const opening="          if(sim.status==='so'){";
  const closing="            sim.simShootout();\n          } else if(sim.status==='ot') sim.simOT(); else sim.simPeriod();";
  if(src.split(opening).length!==2||src.split(closing).length!==2)throw Error('Coach-match kernel markers changed');
  src="import { applyLiveInterventions } from './live-coaching-v4';\nimport { installLiveSnapshots } from './live-snapshot-v5';\nimport { applyIntermissionPP } from './intermission-pp-v6';\nimport { applyIntermissionSwap } from './intermission-swap-v7';\n"+src;
  const match="        const {sim}=makeUserSim(state,game), side=game.home===state.userTeamId?0:1;";
  if(src.split(match).length!==2)throw Error('Match construction marker changed');
  src=src.replace(match,match+"\n        installLiveSnapshots(sim);");
  const tactics="          sim.setTactics(side,{forecheck:step.forecheck,style:step.style,pullGoalie:step.pullGoalie});";
  if(src.split(tactics).length!==2)throw Error('Coach-match tactics marker changed');
  src=src.replace(tactics,"          applyIntermissionPP(sim,step,state,side);\n          applyIntermissionSwap(sim,step,state,side);\n"+tactics);
  src=src.replace(opening,"          const blockStart=sim.sec, blockKind=sim.status; let blockEvents;\n          if(sim.status==='so'){");
  src=src.replace(closing,"            blockEvents=sim.simShootout();\n          } else if(sim.status==='ot') blockEvents=sim.simOT(); else blockEvents=sim.simPeriod();\n          applyLiveInterventions(sim,step,state,game,blockEvents,blockStart,blockKind);");
  return {loader:'ts',contents:src};
 });
}},{name:'state-adapter',setup(b){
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
const text=out.outputFiles[0].text,path='godot/assets/runtime/live-career-v7.js';if(process.argv.includes('--update')){const {mkdirSync}=await import('node:fs');mkdirSync('godot/assets/runtime',{recursive:true});writeFileSync(path,text);}else assert.equal(readFileSync(path,'utf8'),text,'Bundled live career v7 kernel is stale');console.log(`Live career v7 kernel: ${Buffer.byteLength(text)} bytes, up to date.`);
