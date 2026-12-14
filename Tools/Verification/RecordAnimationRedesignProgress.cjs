'use strict';
const fs=require('fs'),path=require('path'),cp=require('child_process');
const root='Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign',ledger='ArtDirection/assets.jsonl';
const rows=fs.readFileSync(ledger,'utf8').trim().split('\n').filter(Boolean).map(JSON.parse),owned=new Set(rows.flatMap(r=>r.files.map(f=>f.path)));
function files(dir){return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(dir+'/'+e.name):[dir+'/'+e.name]);}
const groups=fs.readdirSync(root,{withFileTypes:true}).filter(e=>e.isDirectory()&&/^(References|Normalized|AuthoredCarry|RegisteredArmedMotion)/.test(e.name));
for(const g of groups){
 const list=files(root+'/'+g.name).filter(p=>!owned.has(p)&&/\.(png|json)$/.test(p));if(!list.length)continue;
 const partial={id:'animation-redesign/progress/'+g.name.toLowerCase(),kind:g.name==='References'?'ref':'frames',source:'authored',status:'diagnostic',parent:['assets/game/art/phase3weapons-v001/poses'],tool:{skill:'art-asset-registry',script:'Tools/Verification/RecordAnimationRedesignProgress.cjs'},files:list.map(p=>({path:p,role:p.endsWith('.json')?'metadata':p.includes('/Frames/')?'source':'preview'})),note:'Offline normalization/canonical registration or native cutout/projection experiment. No active Unity art and no human artistic approval. Partial failed projection exports are retained; native composition is not newly painted illustration.'};
 const p=root+'/Evidence/ledger-'+g.name+'.json';if(fs.existsSync(p))throw Error('Unexpected unrecorded files in an already inventoried experiment '+g.name);fs.writeFileSync(p,JSON.stringify(partial,null,2)+'\n',{flag:'wx'});cp.execFileSync(process.execPath,['Tools/Art/RegisterModularArtwork.cjs',p],{stdio:'inherit'});
}
