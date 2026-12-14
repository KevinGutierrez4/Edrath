'use strict';
const fs=require('fs'),cp=require('child_process'),crypto=require('crypto');
const root='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion',out=root+'/Evidence/'+(process.argv[2]||'Provenance02');
if(fs.existsSync(out))throw Error('Fresh provenance run required');fs.mkdirSync(out);
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const rows=fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split('\n').map(JSON.parse),latest=new Map(rows.map(r=>[r.id,r])),owners=new Map();for(const r of latest.values())for(const f of r.files)owners.set(f.path,r.id);
const recorded=[];function append(record){const file=out+'/'+record.id.replaceAll('/','_')+'.json';fs.writeFileSync(file,JSON.stringify(record,null,2)+'\n',{flag:'wx'});cp.execFileSync(process.execPath,['Tools/Art/RegisterModularArtwork.cjs',file],{stdio:'inherit'});recorded.push({id:record.id,files:record.files.length});}
for(const r of latest.values())if(r.files.some(f=>hash(f.path)!==f.sha256)){
 const copy={...r};delete copy.rev;delete copy.ts;delete copy.schema;
 copy.files=r.files.map(({path,role})=>({path,role}));copy.status='candidate';copy.tool={skill:'art-asset-registry',script:'Tools/Art/RecordAnatomyFinal.cjs'};
 copy.note='Phase2 anatomy correction:185 distinct source PNGs; nine Axe cervical, thirteen exact canonical head restorations and163 pose-specific weapon neck masks, including seven-pixel Rapier refinement. Original head geometry, hands, material palette, timings and gameplay preserved. Human art approval remains pending. Explicit pixel maps and negative originals retained.';
 append(copy);
}
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
function group(id,files,note){files=files.filter(p=>!owners.has(p));if(!files.length)return;append({id,kind:'qa-sheet',source:'authored',status:'diagnostic',tool:{skill:'art-asset-registry',script:'Tools/Art/RecordAnatomyFinal.cjs'},note,files:files.map(path=>({path,role:path.endsWith('.png')?'preview':'metadata'})),parent:[]});for(const p of files)owners.set(p,id);}
for(const e of fs.readdirSync(root,{withFileTypes:true}).filter(e=>e.isDirectory()&&e.name!=='Evidence')){
 const files=walk(root+'/'+e.name);if(files.some(p=>p.endsWith('.png')))group('diagnostic/anatomy-motion/'+e.name.toLowerCase(),files,'Investigation/reproduction evidence; not human approved. Broad candidates remain rejected. Only AxeCervical01, HeadForeground01 and final WeaponJawFinal pixel maps were promoted; source regenerations prove reproducibility, not independent gameplay.');
}
for(const version of ['anatomy-before-v001','anatomy-after-v001'])group('diagnostic/anatomy-motion/action-regeneration-'+version,walk('ArtDirection/candidates/Phase2Actions_v003/'+version),'Local deterministic regeneration using existing approved art. No external image generation.');
const maps=['ArtDirection/candidates/Phase2Motion_v002/anatomical-foreground-v001.json',...['v001','v002','v003'].map(v=>'ArtDirection/candidates/Phase3Weapons_v001/cervical-registration-'+v+'.json')];
group('diagnostic/anatomy-motion/explicit-pixel-registrations',maps,'Exact masks, input/output hashes and existing directional donors. No human approval.');
if(fs.existsSync(root+'/Evidence/WindowsPlayer/result.json'))group('diagnostic/anatomy-motion/windows-player-captures',walk(root+'/Evidence/WindowsPlayer').filter(p=>p.endsWith('.png')),'Actual final Windows executable captures and composite outputs. Diagnostic sampling is distinguished from real input journeys in the result and traces; no human approval.');
const xml='Docs/Verification/Phase2Billboard/runs/anatomy-full-play-20261108-02.xml';
if(fs.existsSync(xml)){
 const text=fs.readFileSync(xml,'utf8'),neck=text.match(/\[NECK-INTEGRITY\] (Docs\/Verification\/NeckIntegrity\/play-[^\s<]+)/)?.[1],game=text.match(/Docs\/Verification\/Phase3\/captures-[\dT]+/g)?.at(-1);
 if(neck)group('diagnostic/anatomy-motion/final-runtime-neck',walk(neck),'Actual final PlayMode composites,704 sources times3 looks, not2112 independent attack activations. No human approval.');
 if(game)group('diagnostic/anatomy-motion/final-gameview',walk(game),'Actual final PlayMode GameView four-weapon/four-resolution matrix and world pixel controls. No human approval.');
}
fs.writeFileSync(out+'/summary.json',JSON.stringify({utc:new Date().toISOString(),recorded},null,2)+'\n',{flag:'wx'});
