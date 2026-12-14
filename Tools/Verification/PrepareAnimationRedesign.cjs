'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('../Art/BuildPixelMotionAssets.cjs');
const root=path.resolve(__dirname,'../..');process.chdir(root);
const out='Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign',backup='.phase-backups/AnimationRedesignBefore_20261108_01';
if(fs.existsSync(out)||fs.existsSync(backup))throw Error('Fresh intervention only; resume existing evidence instead of overwriting');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex'),walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
const prior=JSON.parse(fs.readFileSync('Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/Evidence/BuildSourceSnapshot.json'));
const drift=prior.files.filter(f=>!fs.existsSync(f.path)||sha(f.path)!==f.sha256);if(drift.length)throw Error('Prior delivered content differs: '+drift.map(r=>r.path).join(', '));
const docs=['Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt','ART_DIRECTION.md','ArtDirection/assets.jsonl'];
const files=[...new Set([...walk('Assets'),...walk('Packages'),...walk('ProjectSettings'),...walk('Tools/Art'),...walk('Tools/Verification'),...docs])].sort(),entries=[];
for(const file of files){const absolute=fs.realpathSync(file);if(!absolute.startsWith(root+path.sep))throw Error('Backup escaped workspace');const bytes=fs.readFileSync(file),destination=backup+'/'+file;fs.mkdirSync(path.dirname(destination),{recursive:true});fs.writeFileSync(destination,bytes,{flag:'wx'});if(!fs.readFileSync(destination).equals(bytes))throw Error('Backup copy mismatch');entries.push({path:file,backup:destination,sha256:sha(file),bytes:bytes.length});}
fs.writeFileSync(backup+'/Manifest.json',JSON.stringify({utc:new Date().toISOString(),verified:true,scope:'All current Assets/Packages/ProjectSettings and local art/verification tools, approved direction, ledger, GDD/master/state and usage log before redesign. No historical backups removed.',entries},null,2)+'\n',{flag:'wx'});
fs.mkdirSync(out+'/Evidence',{recursive:true});fs.mkdirSync(out+'/References');
fs.writeFileSync(out+'/Evidence/Baseline.json',JSON.stringify({utc:new Date().toISOString(),backup,priorBuildSources:prior.files.length,priorContentDrift:drift,files:entries.map(({path,sha256,bytes})=>({path,sha256,bytes}))},null,2)+'\n',{flag:'wx'});
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const board=blank(1280,480),refs=[];
for(let row=0;row<3;row++)for(let d=0;d<8;d++){
 const name=['Idle','Walk','Run'][row]+'_'+names[d]+'_0',source=parts.sources.find(s=>s.name===name),image=decode(source.path);
 for(let y=0;y<160;y++)for(let x=0;x<160;x++)put(board,d*160+x,(2-row)*160+y,pixel(image,x,y));refs.push({row,d,name,path:source.path,sha256:sha(source.path)});
}
fs.writeFileSync(out+'/References/ApprovedIdentityEightViews.png',encode(board),{flag:'wx'});
fs.writeFileSync(out+'/References/index.json',JSON.stringify({role:'Existing current sprites, reference only. Rows Idle/Walk/Run, columns Front/FrontLeft/Left/BackLeft/Back/BackRight/Right/FrontRight. No new animation claimed.',refs},null,2)+'\n',{flag:'wx'});
const timing=JSON.parse(fs.readFileSync('Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/Evidence/AnimationTimingDetailed.json'));
fs.writeFileSync(out+'/Evidence/TimingBefore.json',JSON.stringify({...timing,referenceOnly:true,source:'Current original168 clips, unchanged since prior verified source snapshot. New task tests not executed yet.'},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({out,backup,verified:entries.length,priorContentUnchanged:prior.files.length,registeredSources:parts.sources.length}));
