'use strict';
const fs=require('fs'),cp=require('child_process');
const root='Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign',ledger=fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split('\n').filter(Boolean).map(JSON.parse),owned=new Set(ledger.flatMap(r=>r.files.map(f=>f.path)));
const walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(d+'/'+e.name):[d+'/'+e.name]);
const groups=[
 ['animation-redesign/imported-axe-carry04','Assets/Game/Art/AnimationRedesign_v001/RegisteredAxeCarry04'],
 ['animation-redesign/imported-axe-carry05','Assets/Game/Art/AnimationRedesign_v001/RegisteredAxeCarry05'],
 ['animation-redesign/bow-horizontal-projection01',root+'/BowCarryProjection01']
];
for(const[id,dir]of groups){const list=walk(dir).filter(p=>!owned.has(p));if(!list.length)continue;const record={id,kind:'frames',source:'authored',status:'candidate',parent:['assets/game/art/phase3weapons-v001/poses'],files:list.map(p=>({path:p,role:p.endsWith('.meta')||p.endsWith('.json')?'metadata':p.includes('/Frames/')?'source':'preview'})),tool:{skill:'unity-animation',script:dir.includes('BowCarryProjection')?'Tools/Art/ProjectHorizontalBowCarry.cjs':'Tools/Art/CompileRegisteredArmedMotion.cjs'},note:'Registered native compositions/projections of existing approved art. Candidate, not human approval. Axe04 retains superseded breathing experiment; Axe05 is opt-in and disabled. This is not newly painted frame production.'};const file=root+'/Evidence/ledger-'+id.split('/').pop()+'.json';fs.writeFileSync(file,JSON.stringify(record,null,2)+'\n',{flag:'wx'});cp.execFileSync(process.execPath,['Tools/Art/RegisterModularArtwork.cjs',file],{stdio:'inherit'});}
const resource='Assets/Game/Resources/WeaponPresentationLibrary.asset';if(!owned.has(resource)){
 const record={id:'animation-redesign/presentation-library',kind:'other',source:'authored',status:'candidate',parent:['animation-redesign/imported-axe-carry05'],files:[{path:resource,role:'metadata'},{path:resource+'.meta',role:'metadata'}],note:'Additional presentation library; candidate bundles disabled. Scene/prefab/base controller unchanged; no artistic approval.'},file=root+'/Evidence/ledger-presentation-library.json';fs.writeFileSync(file,JSON.stringify(record,null,2)+'\n',{flag:'wx'});cp.execFileSync(process.execPath,['Tools/Art/RegisterModularArtwork.cjs',file],{stdio:'inherit'});
}
