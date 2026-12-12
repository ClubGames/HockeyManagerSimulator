import {build} from 'esbuild';import {spawnSync} from 'node:child_process';import {mkdtempSync,writeFileSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join,resolve} from 'node:path';import {pathToFileURL} from 'node:url';
const dir=mkdtempSync(join(tmpdir(),'hms-medical-'));
try {
 const file=join(dir,'src.mjs');await build({stdin:{contents:`export * from './src/game/medical.ts'`,resolveDir:resolve('.')},bundle:true,platform:'node',format:'esm',outfile:file,logLevel:'silent'});const m=await import(pathToFileURL(file));const cases=[];
 for(const raw of [null,0,[],{}, {name:'',days:3.5}, {name:'Тест',days:0,games:3}, {days:'5',totalDays:20,daySustained:null},{days:-1,games:'4.2',severity:'severe'},{days:22,totalDays:15,severity:'bad',daySustained:8.8},{name:42,days:1.2,totalDays:2.5},{days:0,games:0},{days:3,daySustained:'bad'}, {days:3,severity:'minor'}]) cases.push({kind:'normalize',input:raw,expected:m.normalizeInjury(raw)});
 for(const phase of ['season','playoffs','offseason'])for(const days of [0,1,5,6,7,13,14,22])for(const ltir of [false,true])for(const through of [false,true])for(const total of [0,14,25]){
  const p={injury:{days,totalDays:total},inLtir:ltir,playingThroughInjury:through};cases.push({kind:'health',player:p,phase,expected:{unavailable:m.isUnavailable(p,phase),hurt:m.isPlayingHurt(p,phase),ltir:m.canPlaceInLtir(p),exempt:m.isLtirCapExempt(p),through:m.canPlayThroughInjury(p,phase)}});
 }
 for(const p of [null,{}, {inLtir:true}, {playingThroughInjury:true}])for(const phase of ['season','playoffs'])cases.push({kind:'health',player:p,phase,expected:{unavailable:m.isUnavailable(p,phase),hurt:m.isPlayingHurt(p,phase),ltir:m.canPlaceInLtir(p),exempt:m.isLtirCapExempt(p),through:m.canPlayThroughInjury(p,phase)}});
 for(let level=-2;level<=7;level++)for(const playoff of [false,true])for(const weekend of [false,true])for(const points of [0,59,60,100])for(const team of [{budget:1399999999},{budget:1400000000},{budget:1750000000},{budget:1000000,facilities:{medical:0,academy:1.6,arena:8,scouting:-1}}]) {
  cases.push({kind:'facility',level,playoff,weekend,points,team,expected:{cost:m.facilityUpgradeCost(level),fac:m.ensureFacilities(structuredClone(team)),duration:m.medicalDurationMult(level),risk:m.medicalRiskMult(level),rest:m.medicalGoalieRestRecovery(level),academy:m.academyXpMult(level),spread:m.scoutingMaxSpread(level),demand:m.scoutingDemandMult(level),gate:m.computeHomeGateRevenue(level,playoff,weekend,points)}});
 }
 const old=Math.random;for(const goalie of [false,true])for(let level=1;level<=5;level++)for(const sev of [0,.539999,.54,.879999,.88,.999999])for(const which of [0,.22,.5,.8,.99999])for(const duration of [0,.5,.99999]){
  const random=[sev,which,duration];let i=0;Math.random=()=>random[i++];const expected=m.rollInjury(goalie,level,125);if(i!==3)throw Error('random call count');cases.push({kind:'roll',goalie,level,day:125,random,expected});
 }Math.random=old;
 for(const days of [-3,0,1,2,4,5,6,7,8,11,14,19,21,22,31,101])for(const day of [0,12,199,202])for(const reg of [10,202]){
  const season='2026/27';cases.push({kind:'format',days,day,reg,season,expected:{severity:m.severityOfDays(days),label:m.severityLabel(m.severityOfDays(days)),word:m.daysWord(days),format:m.formatInjuryDays(days),shortText:m.formatInjuryDays(days,true),date:m.injuryReturnDate(day,days,reg,season),allStar:m.allStarTargetDay(reg)}});
 }
 const path=join(dir,'fixture.json');writeFileSync(path,JSON.stringify(cases));const p=spawnSync(process.env.DOTNET||'dotnet',['run','--project','godot/tests/medical/MedicalParity.csproj','--',path],{stdio:'inherit'});if(p.error)throw p.error;process.exitCode=p.status??1;
}finally{rmSync(dir,{recursive:true,force:true})}
