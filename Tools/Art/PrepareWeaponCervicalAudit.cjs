'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
process.chdir(path.resolve(__dirname,'../..'));
const out='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/WeaponCervical01',parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')),legacy=JSON.parse(fs.readFileSync('ArtDirection/candidates/Phase3Weapons_v001/neck-registration-v001.json')).entries;
const current=JSON.parse(fs.readFileSync('ArtDirection/candidates/Phase3Weapons_v001/cervical-registration-v001.json')).entries,hash=b=>crypto.createHash('sha256').update(b).digest('hex'),entries=[],skipped=[];
function save(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b,{flag:'wx'});}
for(const s of parts.sources.filter(s=>s.embedded)){
 if(current.some(e=>e.name===s.name)||s.name==='Axe_Front_0'){skipped.push({name:s.name,reason:'Already controlled R1/cervical repair'});continue;}
 const source=decode(s.path),im={...source,rgba:Buffer.from(source.rgba)},d=parts.sources.find(p=>p.name==='Idle_'+names[s.direction]+'_0'),ref=decode(d.path),l=legacy.find(e=>e.name===s.name),p=s.headPose;
 let old=l?{...l.old,score:1}:null;
 if(!old){for(let dy=Math.round(s.head[1]-d.head[1])-3;dy<=Math.round(s.head[1]-d.head[1])+3;dy++)for(let dx=Math.round(s.head[0]-d.head[0])-3;dx<=Math.round(s.head[0]-d.head[0])+3;dx++){
  let equal=0,total=0;for(let y=110;y<ref.h;y++)for(let x=0;x<ref.w;x++){const c=pixel(ref,x,y);if(!c)continue;total++;const q=pixel(source,x+dx,y+dy);if(q&&q.equals(c))equal++;}const score=equal/total;if(!old||score>old.score)old={dx,dy,score};
 }}
 if(old.score<.97){skipped.push({name:s.name,reason:'Face registration ambiguous/occluded',fit:old});continue;}
 const protectedHead=new Set();if(p?.enabled){for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){const vx=x-p.pivot[0],vy=y-p.pivot[1],sx=Math.floor((p.cosMicros*vx+p.sinMicros*vy)/1e6+p.referencePivot[0]+.5),sy=Math.floor((-p.sinMicros*vx+p.cosMicros*vy)/1e6+p.referencePivot[1]+.5);if(sy>=p.referenceCut&&pixel(ref,sx,sy))protectedHead.add(y*im.w+x);}}
 else for(let y=108;y<ref.h;y++)for(let x=0;x<ref.w;x++)if(pixel(ref,x,y))protectedHead.add((y+old.dy)*im.w+x+old.dx);
 let handOverlap=false;const changes=[],x0=Math.round(d.head[0])-15;
 for(let y=99;y<=107;y++)for(let x=x0;x<=x0+30;x++){
  const tx=x+old.dx,ty=y+old.dy,k=ty*im.w+tx;if(protectedHead.has(k))continue;
  if([s.left,s.right].some(h=>Math.abs(tx-h[0])<=8&&Math.abs(ty-h[1])<=8)){handOverlap=true;continue;}
  const c=pixel(ref,x,y)||Buffer.alloc(4),before=pixel(source,tx,ty)||Buffer.alloc(4);if(!c.equals(before)){put(im,tx,ty,c);changes.push({x:tx,y:ty,before:before.toString('hex'),after:c.toString('hex'),referenceX:x,referenceY:y});}
 }
 const candidate=out+'/Frames/'+s.name+'.png';save(candidate,encode(im));entries.push({name:s.name,path:s.path,candidate,reference:d.path,before:hash(fs.readFileSync(s.path)),after:hash(fs.readFileSync(candidate)),beforeRgba:hash(source.rgba),afterRgba:hash(im.rgba),old,handOverlap,changes,requiresIndividualReview:true});
}
for(const family of ['Staff','Axe','Rapier','Bow']){const sheet=blank(1280,1120);for(let direction=0;direction<8;direction++)for(let f=0;f<8;f++){const s=parts.sources.find(s=>s.name===family+'_'+names[direction]+'_'+f),e=entries.find(e=>e.name===s.name),im=decode(e?e.candidate:s.path),cx=Math.round(s.head[0]),cy=Math.round(s.neck[1]);for(let y=0;y<70;y++)for(let x=0;x<80;x++){const c=pixel(im,cx-40+x,cy-30+y);if(c)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,f*160+x*2+xx,(7-direction)*140+y*2+yy,c);}}save(out+'/'+family+'-head-torso.png',encode(sheet));}
save(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'diagnostic-not-promoted',entries,skipped},null,2)+'\n');console.log(JSON.stringify({out,candidates:entries.length,skipped:skipped.length,handOverlap:entries.filter(e=>e.handOverlap).length}));
