// Standalone, unsaved simulation: original pack/lineup and GameSim rules, not PlayRink controls.
import { autoLineup } from '../../src/game/ai';
import { emptyStats } from '../../src/game/defaults';
import { GameSim } from '../../src/game/engine';
import { matchTeam } from '../../src/net/teamPack';
import type { NormalizedRoster } from '../../src/game/roster';
import type { Player } from '../../src/types';
import type { TeamPack } from '../../src/net/wire';

// Mirrors packTeam's synchronous match data; it intentionally omits fetching a logo and the
// network-only hash. matchTeam namespaces all ids, including when a club plays itself.
function pack(roster: NormalizedRoster, id: string): TeamPack {
  const t=roster.teams.find(x=>x.id===id);
  if(!t)throw new Error('Клуб не найден во встроенной лиге');
  const ids=t.players.filter(id=>roster.players[id]),P:Record<string,Player>={};
  for(const id of ids){
    const p=roster.players[id];
    P[id]={id:p.id,name:p.name,position:p.position,age:p.age,height:p.height,weight:p.weight,number:p.number,country:p.country,hand:p.hand,
      overall:p.overall,potential:p.potential,skills:{...p.skills},contract:{salary:0,years:1},injury:null,morale:70,teamId:p.teamId,stats:emptyStats(),history:[]};
  }
  return {mod:null,team:{id:t.id,name:t.name,short:t.short,city:t.city,primaryColor:t.primaryColor,secondaryColor:t.secondaryColor,uniforms:t.uniforms},players:ids.map(id=>P[id]),lineup:autoLineup(ids,P),hash:''};
}

export function simulate(rosterText:string, requestText:string, seed:number):string {
  const roster=JSON.parse(rosterText) as NormalizedRoster, request=JSON.parse(requestText);
  if(!roster||!Array.isArray(roster.teams)||!roster.players||typeof roster.players!=='object'||!request||typeof request!=='object'||
    typeof request.mine!=='string'||typeof request.theirs!=='string'||![0,1].includes(request.side)||!['match','so'].includes(request.kind)||
    !Number.isInteger(seed)||seed<0||seed>0xffffffff)throw new Error('Недопустимые параметры быстрого матча');
  const mine=pack(roster,request.mine),theirs=pack(roster,request.theirs),side=request.side as 0|1;
  const h=matchTeam(side===0?mine:theirs,0),a=matchTeam(side===0?theirs:mine,1),players={...h.players,...a.players};
  const sim=new GameSim({id:h.team.id,lineup:h.lineup,name:h.team.name},{id:a.team.id,lineup:a.lineup,name:a.team.name},players,false,null);
  const shooters=request.shooters??[];
  if(!Array.isArray(shooters)||shooters.length>3||shooters.some((x:unknown)=>typeof x!=='string')||new Set(shooters).size!==shooters.length||
    (request.kind==='match'&&shooters.length>0)||shooters.some((id:string)=>!sim.shootoutCandidates(side).includes(`${side}~${id}`)))throw new Error('Недопустимые исполнители буллитов');
  let rng=seed>>>0;const random=Math.random;
  Math.random=()=>{rng=(Math.imul(rng,1664525)+1013904223)>>>0;return rng/4294967296;};
  try{
    let result;
    if(request.kind==='so'){sim.status='so';sim.period=4;if(shooters.length)sim.soOrder[side]=shooters.map((id:string)=>`${side}~${id}`);sim.simShootout();result=sim.result();}
    else result=sim.runAll();
    return JSON.stringify({home:h.team,away:a.team,players,result,randomAfter:rng,kind:request.kind});
  }finally{Math.random=random;}
}
