import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-coaching-'));
try {
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * as coaching from './src/game/coaching.ts';export * as data from './src/game/coachData.ts';`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const {coaching,data}=await import(pathToFileURL(file)),cases=[];
 const clubs=['ska','cska','avangard','unknown','dinamo-msk','kunlun','torpedo','alias-club'];const profiles=['balanced','attack','defense','development','motivator','Наставник','offensive','bad',null];
 function raw(i){return {id:i%7?' id-'+i+' ':null,name:i%5?' Имя '+i+' ':null,role:i%2?'head':'assistant',profile:profiles[i%profiles.length],attack:20+i%100,defense:i%3?72:999,special:i%2?60:null,development:80,motivation:45,salary:25000000,fictional:i%4===0,source:i%3?'https://example.com/source':'http://invalid',snapshot:'2025/26',label:i%4?' Метка ':'',face:i%5?'./coach.png':'badface',acting:i%3===0,actingFromAssistant:i%5===0,contract:{years:(i%9)-2,bonuses:[{kind:'cup',target:0,amount:1000000},{kind:'bad',amount:4}],signingBonus:1230000,guarantee:i%2===0}};}
 for(let i=0;i<1600;i++){
  const fallback=data.defaultStaff(clubs[i%clubs.length])[i%2],coach=i%15===0?null:raw(i);if(i%31===0&&coach)coach.source=42;const candidate=i%47===0?[]:coach;const value=coaching.normalizeCoach(candidate,fallback);cases.push({action:'coach-normalize',input:fallback,raw:candidate,seed:1,expected:{data:fallback,value,calls:0}});
 }
 for(let i=0;i<1200;i++){
  const team={id:clubs[i%clubs.length],name:i%8===0?'СКА':'Команда',short:i%9===0?'ЦСКА':'',coaches:[raw(i),raw(i+1)]};
  if(i%7===0)team.coaches=[];if(i%11!==0)team.management={staffVersion:i%3===0?2:1,focus:['balanced','recovery','bad'][i%3],focusDays:i%40,load:i%120,cohesion:55,trust:70,familiarity:85,meetingCooldown:i%20,staffCooldown:{head:i%36,assistant:i%38},disciplineDays:i%9,lastAction:'прошлое'};
  const input=structuredClone(team);coaching.ensureTeamManagement(team);cases.push({action:'management',input,seed:1,expected:{data:team,value:null,calls:0}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/development/Development.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true});}
