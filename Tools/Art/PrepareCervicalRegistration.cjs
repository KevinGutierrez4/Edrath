'use strict';
// Diagnose a cropped cervical layer without moving an existing face or torso.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
process.chdir(path.resolve(__dirname,'../..'));
const out='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/Cervical01';
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const anchors=JSON.parse(fs.readFileSync('Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/anchors.json')).entries;
const skin=new Set(['704b43','a8755f','cea184','edc8a0']),hair=new Set(['2a2324','45352d','674b38','916c49']);
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function save(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b,{flag:'wx'});}
const entries=[];
for(const s of parts.sources.filter(s=>s.name.startsWith('Run_'))){
 const before=decode(s.path),im={...before,rgba:Buffer.from(before.rgba)},p=s.headPose,a=anchors.find(a=>a.direction===s.direction),full=decode(a.source),changes=[];
 for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){
  const vx=x-p.pivot[0],vy=y-p.pivot[1],sx=Math.floor((p.cosMicros*vx+p.sinMicros*vy)/1e6+p.referencePivot[0]+.5),sy=Math.floor((-p.sinMicros*vx+p.cosMicros*vy)/1e6+p.referencePivot[1]+.5);
  if(sy<100||sy>=a.cut||Math.abs(sx-a.neck[0])>17)continue;
  if([s.left,s.right].some(h=>Math.abs(x-h[0])<=7&&Math.abs(y-h[1])<=7))continue;
  const old=pixel(before,x,y),donor=pixel(full,sx,sy),rgb=old?.subarray(0,3).toString('hex');
  // The face/cervical strip alone is reconstructed. Existing cloth and hands stay.
  if(old&&(skin.has(rgb)||hair.has(rgb)) || !old&&donor&&skin.has(donor.subarray(0,3).toString('hex'))){
   put(im,x,y,donor||Buffer.alloc(4));
  }
 }
 for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){const i=((im.h-1-y)*im.w+x)*4;if(!im.rgba.subarray(i,i+4).equals(before.rgba.subarray(i,i+4)))changes.push({x,y,before:before.rgba.subarray(i,i+4).toString('hex'),after:im.rgba.subarray(i,i+4).toString('hex')});}
 const file=out+'/Frames/'+s.name+'.png';save(file,encode(im));entries.push({name:s.name,path:s.path,candidate:file,before:sha(fs.readFileSync(s.path)),after:sha(fs.readFileSync(file)),changes});
}
const sheet=blank(1280,1120);for(let d=0;d<8;d++)for(let f=0;f<8;f++){const s=parts.sources.find(s=>s.name==='Run_'+names[d]+'_'+f),e=entries.find(e=>e.name===s.name),im=decode(e.candidate),cx=Math.round(s.head[0]),cy=Math.round(s.neck[1]);for(let y=0;y<70;y++)for(let x=0;x<80;x++){const c=pixel(im,cx-40+x,cy-30+y);if(c)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,f*160+x*2+xx,(7-d)*140+y*2+yy,c);}}
save(out+'/Run-head-torso.png',encode(sheet));save(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate-not-promoted',faceTranslation:[0,0],entries},null,2)+'\n');console.log(JSON.stringify({out,candidates:entries.length,changed:entries.reduce((n,e)=>n+e.changes.length,0)}));
