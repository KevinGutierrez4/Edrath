'use strict';
// Nine independently identified duplicate-jaw poses; no head translation.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
process.chdir(path.resolve(__dirname,'../..'));
const out='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/AxeCervical01',parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const selected=['Axe_Front_1','Axe_Front_2','Axe_Front_5','Axe_FrontLeft_0','Axe_Left_0','Axe_BackLeft_0','Axe_BackRight_0','Axe_Right_0','Axe_FrontRight_0'];
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function save(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b,{flag:'wx'});}
const entries=[];
for(const name of selected){
 const s=parts.sources.find(s=>s.name===name),donor=parts.sources.find(r=>r.name==='Idle_'+names[s.direction]+'_0'),ref=decode(donor.path),before=decode(s.path),im={...before,rgba:Buffer.from(before.rgba)};
 let best=null;for(let dy=Math.round(s.head[1]-donor.head[1])-2;dy<=Math.round(s.head[1]-donor.head[1])+2;dy++)for(let dx=Math.round(s.head[0]-donor.head[0])-2;dx<=Math.round(s.head[0]-donor.head[0])+2;dx++){
  let equal=0,unequal=0;for(let y=110;y<ref.h;y++)for(let x=0;x<ref.w;x++){const p=pixel(ref,x,y);if(p){const q=pixel(before,x+dx,y+dy);if(q&&q.equals(p))equal++;else unequal++;}}
  if(!best||equal-unequal>best.score)best={dx,dy,equal,unequal,score:equal-unequal};
 }
 if(best.unequal!==0)throw Error('This narrow repair requires an exact unrotated face: '+name+' '+JSON.stringify(best));
 const changes=[];const x0=Math.round(donor.head[0])-15,x1=x0+30;
 for(let y=99;y<=107;y++)for(let x=x0;x<=x1;x++){
  const tx=x+best.dx,ty=y+best.dy,old=pixel(before,tx,ty),p=pixel(ref,x,y);
  if([s.left,s.right].some(h=>Math.abs(tx-h[0])<=6&&Math.abs(ty-h[1])<=6))throw Error('Hand intersection '+name);
  const next=p||Buffer.alloc(4),raw=old||Buffer.alloc(4);if(!next.equals(raw)){put(im,tx,ty,next);changes.push({x:tx,y:ty,before:raw.toString('hex'),after:next.toString('hex'),referenceX:x,referenceY:y});}
 }
 const candidate=out+'/Frames/'+name+'.png';save(candidate,encode(im));entries.push({name,path:s.path,candidate,before:sha(fs.readFileSync(s.path)),after:sha(fs.readFileSync(candidate)),beforeRgba:sha(before.rgba),afterRgba:sha(im.rgba),reference:donor.path,referenceSha256:sha(fs.readFileSync(donor.path)),registration:best,mask:{x0:x0+best.dx,x1:x1+best.dx,y0:99+best.dy,y1:107+best.dy},changes});
}
const sheet=blank(9*160,280);entries.forEach((e,i)=>{const s=parts.sources.find(s=>s.name===e.name);for(const [r,p]of [[1,e.path],[0,e.candidate]]){const im=decode(p);for(let y=0;y<70;y++)for(let x=0;x<80;x++){const c=pixel(im,Math.round(s.head[0])-40+x,Math.round(s.neck[1])-30+y);if(c)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,i*160+x*2+xx,r*140+y*2+yy,c);}}});
save(out+'/before-after.png',encode(sheet));save(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate-not-promoted',entries},null,2)+'\n');console.log(JSON.stringify({candidates:entries.length,out}));
