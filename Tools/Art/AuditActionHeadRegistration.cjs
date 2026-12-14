// Candidate only. Reuse exact approved head pixels on registered action necks, preserving hands.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,pixel,put,blank,names}=require('./BuildPixelMotionAssets.cjs');
const {registerActionHead}=require('./ActionHeadPixels.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh candidate folder required.');fs.mkdirSync(out,{recursive:true});
const poseAware=process.argv.includes('--pose-aware');
const anatomic=process.argv.includes('--anatomic'),anchorArg=process.argv.find(a=>a.startsWith('--anchors=')),anchors=anatomic?JSON.parse(fs.readFileSync(anchorArg?anchorArg.slice(10):'Assets/Game/Art/VisualRefinement_v002/HeadAnchors/anchors.json')).entries:null;
const library=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const meta=JSON.parse(fs.readFileSync('ArtDirection/candidates/Phase2Actions_v003/action_frames.json'));
const sources=new Map(library.sources.map(s=>[s.path,s])),sha=b=>crypto.createHash('sha256').update(b).digest('hex'),entries=[];
const landmarks=JSON.parse(fs.readFileSync('Docs/VisualAuditAndCamera/Evidence/action-head-landmarks.json')).entries;
const originalSources=poseAware?new Map(JSON.parse(fs.readFileSync('.phase-backups/VisualAuditActionHeads_20261105_01/Assets/Game/Art/ModularAppearance_v001/parts.json')).sources.map(s=>[s.path,s])):null;
for(const f of meta.frames){
 const original='.phase-backups/VisualAuditActionHeads_20261105_01/'+f.path,im=decode(fs.existsSync(original)?original:f.path),current=sources.get(f.path),s=poseAware?{...originalSources.get(f.path)}:{...current,...(current.actionHeadRegistrationOriginal||{})},name=path.basename(f.path,'.png');
 const landmark=landmarks.find(e=>e.name===name);if(landmark)s.head=landmark.head;
 const selected=f.frame>0&&(f.frame<7||poseAware&&f.action==='Death')&&(poseAware||f.action!=='Death'||f.frame<=3);
 if(selected){
  const donor=anatomic?anchors.find(s=>s.direction===f.direction):library.sources.find(s=>s.name==='Idle_'+names[f.direction]+'_0'),approved=decode(donor.path);
  const registration=registerActionHead(im,s,approved,donor,poseAware);
  const candidate=out+'/'+path.basename(f.path);fs.writeFileSync(candidate,encode(im),{flag:'wx'});
  entries.push({path:f.path,before:sha(fs.readFileSync(f.path)),candidate,after:sha(fs.readFileSync(candidate)),direction:f.direction,frame:f.frame,action:f.action,...registration,donor:donor.path,...(landmark?{landmark}: {})});
 }
}
for(const action of ['Attack','Dodge','Hurt','Death']){
 const sheet=blank(1280,1280);for(let y=0;y<sheet.h;y++)for(let x=0;x<sheet.w;x++){const i=(y*sheet.w+x)*4,v=(Math.floor(x/16)+Math.floor(y/16))%2?92:108;sheet.rgba.set([v,v+5,v+8,255],i);}
 for(const f of meta.frames.filter(f=>f.action===action)){
  const e=entries.find(e=>e.path===f.path),im=decode(e?e.candidate:f.path);
  for(let y=0;y<160;y++)for(let x=0;x<160;x++){const i=(y*160+x)*4;if(im.rgba[i+3])im.rgba.copy(sheet.rgba,((f.direction*160+y)*1280+f.frame*160+x)*4,i,i+4);}
 }
 fs.writeFileSync(out+'/'+action+'-all-frames.png',encode(sheet),{flag:'wx'});
}
fs.writeFileSync(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate not promoted',poseAware,anatomic,entries,remaining:poseAware?'Runtime modular pose support and visual acceptance required.':'Death frames 4..7 retain existing falling/lying poses pending separate registration; no claim all heads corrected.'},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({out,candidates:entries.length,sourceChanges:0}));
