// Diagnostic comparison of current neutral weapon poses with the approved directional face.
// Measurements nominate visual review cases; they do not replace artistic judgment or alter pixels.
const fs=require('fs');const {decode,pixel,put,blank,encode,names}=require('../Art/BuildPixelMotionAssets.cjs');
const root='Docs/DevelopmentRoadmap/Phase2Review',parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json','utf8'));
const pass=process.argv[2]||'01';if(!/^\d{2}$/.test(pass))throw Error('Two-digit pass required');
const reportFile=root+'/Evidence/NeckBandInspection'+(pass==='01'?'':'-'+pass)+'.json',gallery=root+'/Captures/NeckBands'+(pass==='01'?'':'-'+pass);
if(fs.existsSync(reportFile))throw Error('Fresh evidence required');
const skin=new Set(['704b43','a8755f','cea184','edc8a0']),matte=Buffer.from([12,20,24,255]),rows=[];
const isSkin=p=>p&&skin.has(p.subarray(0,3).toString('hex'));
for(const weapon of ['Staff','Axe','Rapier','Bow']){
 const sheet=blank(1024,288);
 for(let d=0;d<8;d++){
  const s=parts.sources.find(s=>s.name===weapon+'_'+names[d]+'_0'),ref=parts.sources.find(s=>s.name==='Idle_'+names[d]+'_0');
  const actual=decode(s.path),reference=decode(ref.path);let best=null;
  for(let dx=Math.round(s.head[0]-ref.head[0])-2;dx<=Math.round(s.head[0]-ref.head[0])+2;dx++)for(let dy=Math.round(s.head[1]-ref.head[1])-2;dy<=Math.round(s.head[1]-ref.head[1])+2;dy++){
   let exact=0,total=0;for(let y=110;y<=140;y++)for(let x=50;x<110;x++){const p=pixel(reference,x,y);if(!p)continue;total++;const a=pixel(actual,x+dx,y+dy);if(a&&a.equals(p))exact++;}
   if(!best||exact>best.exact)best={dx,dy,exact,total};
  }
  const band=[];for(let y=100;y<=109;y++){const a=[],r=[];for(let x=68;x<=92;x++){if(isSkin(pixel(actual,x+best.dx,y+best.dy)))a.push(x-80);if(isSkin(pixel(reference,x,y)))r.push(x-80);}band.push({referenceY:y,actualY:y+best.dy,actualSkin:a.length,referenceSkin:r.length,actualXs:a,referenceXs:r});}
  rows.push({source:s.name,path:s.path,direction:d,weapon,canonicalFaceMatch:best.exact/best.total,alignment:best,headPoseRegistered:!!s.headPose?.enabled,band,usedByClips:JSON.parse(fs.readFileSync('Docs/VisualAuditAndCamera/Evidence/phase2-review-project-20261108-01/project.json','utf8')).clips.filter(c=>c.spriteNames.includes(s.name)).map(c=>c.name)});
  for(let which=0;which<2;which++)for(let y=0;y<72;y++)for(let x=0;x<64;x++){
   const sx=48+x+(which?best.dx:0),sy=85+y+(which?best.dy:0),p=pixel(which?actual:reference,sx,sy)||matte;
   for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,d*128+x*2+xx,(1-which)*144+y*2+yy,p);
  }
 }
 fs.mkdirSync(gallery,{recursive:true});fs.writeFileSync(gallery+'/'+weapon+'-reference-and-pose0.png',encode(sheet),{flag:'wx'});
}
const axe=rows.find(r=>r.source==='Axe_Front_0');
const result={utc:new Date().toISOString(),method:'CurrentPNG only; exact face translation search and skin-color row counts. Band differences can include legitimate exposed neck/torso: review the image and animation before assigning each candidate as a defect. No art regenerated or modified.',rows,confirmedWitness:{source:axe.source,faceMatch:axe.canonicalFaceMatch,alignment:axe.alignment,row107:axe.band.find(b=>b.referenceY===107),sourceRegistrationHasHeadPose:axe.headPoseRegistered,clips:axe.usedByClips,observation:'Wide skin band below correctly copied approved face in current Axe_Front_0; visible in current runtime composite. The legacy generator clears only its replacement interval, preserving underlying generated neck pixels. The later55pose neck correction does not register this neutral pose. Audit finding only; no correction applied.'},galleryMethod:'Eight directions in columns; reference above, current weapon pose0 below. Exact uniform2x pixel duplication; proportions preserved. The first diagnostic pass had unequalX/Y enlargement and must not be used for proportion judgment; original evidence retained.'};
fs.writeFileSync(reportFile,JSON.stringify(result,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({witness:result.confirmedWitness,neutralPoses:rows.length,gallery}));
