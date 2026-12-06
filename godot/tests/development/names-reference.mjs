import {build} from 'esbuild';import {readFileSync,writeFileSync} from 'node:fs';import assert from 'node:assert/strict';
const bundle=await build({stdin:{contents:`export * from './src/game/fictionalNames.ts';`,resolveDir:process.cwd()},bundle:true,platform:'node',format:'cjs',write:false});const module={exports:{}};new Function('module','exports',bundle.outputFiles[0].text)(module,module.exports);
const x=module.exports, keys=['RU_FIRST','RU_LAST','BY_FIRST','BY_LAST','KZ_FIRST','KZ_LAST','INTL','JUNIOR_SCHOOLS','JUNIOR_SCHOOL_BY','JUNIOR_SCHOOL_KZ','JUNIOR_SCHOOL_ABROAD'];
const text=JSON.stringify(Object.fromEntries(keys.map(k=>[k,x[k]])))+'\n',file='godot/assets/reference/junior-names.json';
if(process.argv.includes('--update'))writeFileSync(file,text);else assert.equal(readFileSync(file,'utf8'),text,'Junior draft name resources differ from source');
console.log('Junior draft names and academy resources match original.');
