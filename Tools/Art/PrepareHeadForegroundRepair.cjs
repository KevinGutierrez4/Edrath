'use strict';
// Restore canonical pixels hidden by measured generated-face foreground. No alpha/pose changes.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
process.chdir(path.resolve(__dirname,'../..'));
const out='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/HeadForeground01',parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const skin=new Set(['704b43','a8755f','cea184','edc8a0']),cloth=new Set(['172a25','284235','3f5b42','64805a','273743','3c5362','607a85','93aaac']);
const hash=b=>crypto.createHash('sha256').update(b).digest('hex'),entries=[],classified=[];
function save(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b,{flag:'wx'});}
for(const s of parts.sources.filter(s=>s.headPose?.enabled&&!s.embedded)){
 const before=decode(s.path),p=s.headPose,ref=decode(p.reference),skinPoints=p.foreground.filter(p=>{const c=pixel(before,p.x,p.y);return c&&skin.has(c.subarray(0,3).toString('hex'));});
 if(skinPoints.length<8)continue;
 const minY=Math.min(...skinPoints.map(p=>p.y)),handY=Math.max(s.left[1],s.right[1]),shoulderY=Math.max(s.shoulderLeft[1],s.shoulderRight[1]),eligible=minY>=handY+10&&minY>=shoulderY+3;
 classified.push({name:s.name,skinPixels:skinPoints.length,minY,handY,shoulderY,eligible});if(!eligible)continue;
 const image={...before,rgba:Buffer.from(before.rgba)},mask=[],changes=[];
 for(const point of p.foreground){
  const c=pixel(before,point.x,point.y);if(!c||cloth.has(c.subarray(0,3).toString('hex'))||!skinPoints.some(q=>Math.abs(q.x-point.x)<=1&&Math.abs(q.y-point.y)<=1))continue;
  const vx=point.x-p.pivot[0],vy=point.y-p.pivot[1],sx=Math.floor((p.cosMicros*vx+p.sinMicros*vy)/1e6+p.referencePivot[0]+.5),sy=Math.floor((-p.sinMicros*vx+p.cosMicros*vy)/1e6+p.referencePivot[1]+.5),donor=sy>=p.referenceCut?pixel(ref,sx,sy):null;
  if(!donor)throw Error('Foreground point is not on the canonical head '+s.name);
  mask.push({...point,referenceX:sx,referenceY:sy});if(!c.equals(donor)){changes.push({...point,before:c.toString('hex'),after:donor.toString('hex'),referenceX:sx,referenceY:sy});put(image,point.x,point.y,donor);}
 }
 const candidate=out+'/Frames/'+s.name+'.png';save(candidate,encode(image));const maskKeys=new Set(mask.map(p=>p.y*before.w+p.x)),nextPose={...p,foreground:p.foreground.filter(p=>!maskKeys.has(p.y*before.w+p.x))};
 entries.push({name:s.name,path:s.path,candidate,before:hash(fs.readFileSync(s.path)),after:hash(fs.readFileSync(candidate)),beforeRgba:hash(before.rgba),afterRgba:hash(image.rgba),reference:p.reference,referenceSha256:hash(fs.readFileSync(p.reference)),mask,changes,previous:s,next:{...s,headPose:nextPose},evidence:{skinPixels:skinPoints.length,minY,handY,shoulderY},headTranslation:[0,0],alphaChanges:0});
}
for(const family of ['Run','Attack','Dodge','Hurt','Death']){const sheet=blank(1280,1120);for(let d=0;d<8;d++)for(let f=0;f<8;f++){const s=parts.sources.find(s=>s.name===family+'_'+names[d]+'_'+f),e=entries.find(e=>e.name===s.name),im=decode(e?e.candidate:s.path),cx=Math.round(s.head[0]),cy=Math.round(s.neck[1]);for(let y=0;y<70;y++)for(let x=0;x<80;x++){const c=pixel(im,cx-40+x,cy-30+y);if(c)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,f*160+x*2+xx,(7-d)*140+y*2+yy,c);}}save(out+'/'+family+'-head-torso.png',encode(sheet));}
save(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate-not-promoted',entries,classified},null,2)+'\n');console.log(JSON.stringify({out,candidates:entries.length,poses:entries.map(e=>({name:e.name,mask:e.mask.length,changed:e.changes.length}))}));
