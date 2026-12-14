// Narrow 16-frame promotion after source/hand review. Does not save Unity assets itself.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const reportPath='Docs/VisualAuditAndCamera/Evidence/profile-grounding-registration-02/registration.json',r=JSON.parse(fs.readFileSync(reportPath));
const parts='Assets/Game/Art/ModularAppearance_v001/parts.json',motion='ArtDirection/candidates/Phase2Motion_v002/motion_frames.json',grip='Docs/Verification/WeaponGrips/authoring-v5.json',nextGrip='Docs/Verification/WeaponGrips/authoring-v6.json',ledger='ArtDirection/assets.jsonl',name='VisualAuditProfileGrounding_20261107_01';
if(fs.existsSync(nextGrip))throw Error('Refusing to overwrite later authoring.');
if(!r.pass||r.entries.length!==16||!r.unchangedOther176)throw Error('Sixteen gated frames required.');
for(const e of r.entries)if(sha(e.path)!==e.before||sha(e.candidate)!==e.after)throw Error('Source/candidate changed '+e.path);
const files=[...r.entries.flatMap(e=>[e.path,e.path+'.meta']),parts,motion,grip,ledger,'Assets/Game/Resources/ModularAppearanceLibrary.asset','Assets/Game/Resources/WeaponGripLibrary.asset','Tools/Art/BuildPixelMotionSheets.cjs','Assets/Game/Tests/EditMode/VisualAuditCorrectionTests.cs','Assets/Game/Scripts/Editor/VisualAuditTasks.cs'];
cp.execFileSync(process.execPath,['Tools/Verification/BackupFiles.cjs',name,...files],{stdio:'inherit'});
const p=JSON.parse(fs.readFileSync(parts)),m=JSON.parse(fs.readFileSync(motion)),g=JSON.parse(fs.readFileSync(grip)),changes=[];
for(const e of r.entries){
 const old=p.sources.find(s=>s.path===e.path),mf=m.frames.find(s=>s.path===e.path),gf=g.frames.find(s=>s.path===e.path);if(!old||!mf||!gf||old.name!==e.next.name)throw Error('Missing source registration '+e.path);
 fs.writeFileSync(e.path,fs.readFileSync(e.candidate));const next={...e.next,sha256:e.after,profileGrounding:{report:reportPath,previous:old}};
 p.sources[p.sources.indexOf(old)]=next;m.frames[m.frames.indexOf(mf)]={...e.metadata,path:e.path,sha256:e.after};gf.left=next.left;gf.right=next.right;gf.sha256=e.after;
 changes.push({path:e.path,before:e.before,after:e.after});
}
for(const [file,data]of[[parts,p],[motion,m]])fs.writeFileSync(file,JSON.stringify(data,null,2)+'\n');
fs.writeFileSync(nextGrip,JSON.stringify(g,null,2)+'\n',{flag:'wx'});
const records=fs.readFileSync(ledger,'utf8').trim().split('\n').map(JSON.parse),ids=new Set();
for(const file of [parts,motion,...r.entries.map(e=>e.path)]){const record=records.filter(x=>x.files.some(f=>f.path===file)).at(-1);if(!record)continue;if(ids.has(record.id))continue;ids.add(record.id);const current=records.filter(x=>x.id===record.id).at(-1);for(const key of ['schema','rev','ts','status'])delete current[key];current.inputs=[...(current.inputs||[]),{path:reportPath}];current.note+=' Sixteen lateral walking frames registered on body-only bounds; approved head identity and other 176 locomotion frames preserved. Live review pending, no human approval.';const partial='Docs/VisualAuditAndCamera/Evidence/profile-grounding-registration-02/ledger-'+ids.size+'.json';fs.writeFileSync(partial,JSON.stringify(current,null,2)+'\n',{flag:'wx'});cp.execFileSync(process.execPath,['Tools/Art/RegisterModularArtwork.cjs',partial],{stdio:'inherit'});}
cp.execFileSync(process.execPath,['Tools/Art/FinishProfileGroundingPromotion.cjs'],{stdio:'inherit'});
console.log(JSON.stringify({promoted:16,backup:name,next:'SDK synchronization required.'}));
