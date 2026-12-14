'use strict';
// Candidate only. Reconstruct the missing directional neck, never a generic front neck.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
process.chdir(path.resolve(__dirname,'../..'));
const root='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion',v4=process.argv.includes('--v4'),v3=process.argv.includes('--v3'),v2=process.argv.includes('--v2')||v3||v4,out=root+(v4?'/Candidate04':v3?'/Candidate03':v2?'/Candidate02':'/Candidate01');
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const anchors=JSON.parse(fs.readFileSync('Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/anchors.json')).entries;
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
const clone=im=>({w:im.w,h:im.h,rgba:Buffer.from(im.rgba)});
function write(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b,{flag:'wx'});}
function canonical(im,ref,p){const points=[];for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){const vx=x-p.pivot[0],vy=y-p.pivot[1],sx=Math.floor((p.cosMicros*vx+p.sinMicros*vy)/1e6+p.referencePivot[0]+.5),sy=Math.floor((-p.sinMicros*vx+p.cosMicros*vy)/1e6+p.referencePivot[1]+.5),c=sy>=p.referenceCut?pixel(ref,sx,sy):null;if(c)points.push({x,y,c:Buffer.from(c)});}return points;}
const entries=[];
for(const source of parts.sources.filter(s=>s.headPose?.enabled&&!s.embedded)){
 const before=decode(source.path),image=clone(before),pose=source.headPose,ref=decode(pose.reference),anchor=anchors.find(a=>a.direction===source.direction),full=decode(anchor.source);
 const old=canonical(before,ref,pose),foreground=new Set(pose.foreground.map(p=>p.y*before.w+p.x));
 const body=clone(before);for(const p of old)if(!foreground.has(p.y*before.w+p.x))put(body,p.x,p.y,Buffer.alloc(4));
 if(v2){
  const cloth=new Set(['172a25','284235','3f5b42','64805a','273743','3c5362','607a85','93aaac']);
  const ink=new Set(['11151d','1e242b','303940','4b555b','66716f','8a958a']);
  const keep=new Set(),hands=[source.left,source.right];
  const nearHand=(x,y)=>hands.some(h=>Math.abs(x-h[0])<=7&&Math.abs(y-h[1])<=7);
  for(let y=0;y<before.h;y++)for(let x=0;x<before.w;x++){
   const c=pixel(before,x,y);if(!c)continue;
   if(nearHand(x,y))keep.add(y*before.w+x);
   if(y<=source.neck[1]+5&&cloth.has(c.subarray(0,3).toString('hex'))){keep.add(y*before.w+x);for(let yy=y-1;yy<=y+1;yy++)for(let xx=x-1;xx<=x+1;xx++){const q=pixel(before,xx,yy);if(q&&ink.has(q.subarray(0,3).toString('hex')))keep.add(yy*before.w+xx);}}
  }
  let minX=Math.min(...old.map(p=>p.x))-3,maxX=Math.max(...old.map(p=>p.x))+3;
  for(let y=Math.round(source.neck[1])-(v4?8:2);y<before.h;y++)for(let x=minX;x<=maxX;x++){
   const k=y*before.w+x;if(!keep.has(k))put(body,x,y,Buffer.alloc(4));else put(body,x,y,pixel(before,x,y));
  }
 }
 // Chin was placed on the shoulder socket. Restore the 10px directional collar/neck
 // interval already present in the approved source, measured in that pose's axis.
 const span=v3?3:anchor.cut-100,delta=[Math.round(-pose.sinMicros*span/1e6),Math.round(pose.cosMicros*span/1e6)],nextPose={...pose,pivot:[pose.pivot[0]+delta[0],pose.pivot[1]+delta[1]],foreground:[]};
 image.rgba=Buffer.from(body.rgba);
 const collar=[];for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){
  const vx=x-nextPose.pivot[0],vy=y-nextPose.pivot[1],sx=Math.floor((pose.cosMicros*vx+pose.sinMicros*vy)/1e6+pose.referencePivot[0]+.5),sy=Math.floor((-pose.sinMicros*vx+pose.cosMicros*vy)/1e6+pose.referencePivot[1]+.5);
  if(sy<(v4?94:anchor.cut-span)||sy>=anchor.cut||Math.abs(sx-anchor.neck[0])>(v4?15:7))continue;const c=pixel(full,sx,sy);if(c&&!pixel(body,x,y)){put(image,x,y,c);collar.push({x,y,sourceX:sx,sourceY:sy});}
 }
 // Translation preserves the existing posed face exactly: no new rotation/resampling.
 const occluded=[];for(const p of old){const x=p.x+delta[0],y=p.y+delta[1];if(pixel(body,x,y)){nextPose.foreground.push({x,y});occluded.push({x,y});}else put(image,x,y,v2?p.c:pixel(before,p.x,p.y)||p.c);}
 let changed=0;for(let i=0;i<image.rgba.length;i+=4)if(!image.rgba.subarray(i,i+4).equals(before.rgba.subarray(i,i+4)))changed++;
 const candidate=out+'/Frames/'+source.name+'.png';write(candidate,encode(image));
 entries.push({name:source.name,path:source.path,candidate,before:hash(fs.readFileSync(source.path)),beforeRgba:hash(before.rgba),after:hash(fs.readFileSync(candidate)),afterRgba:hash(image.rgba),delta,neckPixels:collar,occluded,changedPixels:changed,previous:source,next:{...source,head:[source.head[0]+delta[0],source.head[1]+delta[1]],headPose:nextPose}});
}
for(const family of ['Run','Attack','Dodge','Hurt','Death']){
 const sheet=blank(1280,1120);for(let d=0;d<8;d++)for(let f=0;f<8;f++){
  const name=family+'_'+names[d]+'_'+f,s=parts.sources.find(s=>s.name===name),e=entries.find(e=>e.name===name),im=decode(e?e.candidate:s.path),cx=Math.round(s.head[0]),cy=Math.round(s.neck[1]);
  for(let y=0;y<70;y++)for(let x=0;x<80;x++){const c=pixel(im,cx-40+x,cy-30+y);if(c)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,f*160+x*2+xx,(7-d)*140+y*2+yy,c);}
 }write(out+'/'+family+'-head-torso.png',encode(sheet));
}
write(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate-not-promoted',method:'Restore missing directional neck interval at the existing shoulder socket; translate posed face by whole pixels; keep original body in foreground.',entries},null,2)+'\n');
console.log(JSON.stringify({candidates:entries.length,out}));
