'use strict';
// Candidate reconstruction with a measured face component and protected source body.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
process.chdir(path.resolve(__dirname,'../..'));
const actions=process.argv.includes('--actions'),v8=process.argv.includes('--v8'),v7=process.argv.includes('--v7')||v8,v6=process.argv.includes('--v6')||v7,v5=process.argv.includes('--v5')||v6,v4=process.argv.includes('--v4')||v5,v3=process.argv.includes('--v3')||v4,v2=process.argv.includes('--v2')||v3,out='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/'+(actions?(v8?'ActionAnatomy07':v7?'ActionAnatomy06':v6?'ActionAnatomy05':v5?'ActionAnatomy04':v4?'ActionAnatomy03':v3?'ActionAnatomy02':'ActionAnatomy01'):v8?'PoseAnatomy08':v7?'PoseAnatomy07':v6?'PoseAnatomy06':v5?'PoseAnatomy05':v4?'PoseAnatomy04':v3?'PoseAnatomy03':v2?'PoseAnatomy02':'PoseAnatomy01'),parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')),anchors=JSON.parse(fs.readFileSync('Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/anchors.json')).entries;
const skin=new Set(['704b43','a8755f','cea184','edc8a0']),hair=new Set(['2a2324','45352d','674b38','916c49']),ink=new Set(['11151d','1e242b','303940','4b555b','66716f','8a958a']);
function save(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b,{flag:'wx'});}
const hash=b=>crypto.createHash('sha256').update(b).digest('hex'),entries=[];
for(const s of parts.sources.filter(s=>actions?s.headPose?.enabled&&!s.embedded&&!s.name.startsWith('Run_'):s.name.startsWith('Run_'))){
 const before=decode(s.path),body={...before,rgba:Buffer.from(before.rgba)},pose=s.headPose,a=anchors.find(a=>a.direction===s.direction),ref=decode(pose.reference),full=decode(a.source),canonical=[],mask=new Set(),protectedHands=new Set();
 const map=(x,y,p=pose)=>{const vx=x-p.pivot[0],vy=y-p.pivot[1];return[Math.floor((p.cosMicros*vx+p.sinMicros*vy)/1e6+p.referencePivot[0]+.5),Math.floor((-p.sinMicros*vx+p.cosMicros*vy)/1e6+p.referencePivot[1]+.5)];};
 for(const h of [s.left,s.right])for(let y=Math.floor(h[1])-7;y<=Math.ceil(h[1])+7;y++)for(let x=Math.floor(h[0])-7;x<=Math.ceil(h[0])+7;x++)protectedHands.add(y*before.w+x);
 for(let y=0;y<before.h;y++)for(let x=0;x<before.w;x++){const [sx,sy]=map(x,y),c=sy>=pose.referenceCut?pixel(ref,sx,sy):null;if(c){canonical.push({x,y,c:Buffer.from(c)});if(!protectedHands.has(y*before.w+x))mask.add(y*before.w+x);}}
 if(v3){
  const canonicalKeys=new Set(canonical.map(p=>p.y*before.w+p.x));
  for(const p of pose.foreground){const c=pixel(before,p.x,p.y),rgb=c?.subarray(0,3).toString('hex');if(!v8||c&&!skin.has(rgb)&&!hair.has(rgb)&&!ink.has(rgb))protectedHands.add(p.y*before.w+p.x);}
  const seen=new Set(),limbs=[];
  for(let y=0;y<before.h;y++)for(let x=0;x<before.w;x++){const c=pixel(before,x,y),k=y*before.w+x;if(c&&skin.has(c.subarray(0,3).toString('hex'))&&protectedHands.has(k)&&!canonicalKeys.has(k)){limbs.push([x,y]);seen.add(k);}}
  for(let i=0;i<limbs.length;i++){const[x,y]=limbs[i];if(!canonicalKeys.has(y*before.w+x))protectedHands.add(y*before.w+x);for(let yy=y-1;yy<=y+1;yy++)for(let xx=x-1;xx<=x+1;xx++){const c=pixel(before,xx,yy),k=yy*before.w+xx;if(!c||xx<0||xx>=before.w||yy<0||yy>=before.h)continue;if(ink.has(c.subarray(0,3).toString('hex'))&&!canonicalKeys.has(k))protectedHands.add(k);if(skin.has(c.subarray(0,3).toString('hex'))&&!seen.has(k)){seen.add(k);limbs.push([xx,yy]);}}}
  for(const k of protectedHands)mask.delete(k);
 }
 if(v8)for(let y=Math.round(s.neck[1])-8;y<before.h;y++)for(let x=Math.round(s.head[0])-20;x<=s.head[0]+20;x++){const c=pixel(before,x,y),k=y*before.w+x;if(c&&skin.has(c.subarray(0,3).toString('hex'))&&!protectedHands.has(k))mask.add(k);}
 // Flood only warm face/hair components touching the canonical head. The generated
 // lower jaw is connected to that face; separate arms and torso cloth never qualify.
 for(const colours of [skin,hair]){
  const lowestHair=v7&&colours===hair?Math.min(...canonical.filter(p=>hair.has(p.c.subarray(0,3).toString('hex'))).map(p=>p.y))-1:Math.round(s.neck[1])-10;
  const seen=new Set(),queue=[];for(const p of canonical){const c=pixel(before,p.x,p.y),k=p.y*before.w+p.x;if(c&&colours.has(c.subarray(0,3).toString('hex'))&&!seen.has(k)){seen.add(k);queue.push([p.x,p.y]);}}
  for(let i=0;i<queue.length;i++){const [x,y]=queue[i];if(!protectedHands.has(y*before.w+x))mask.add(y*before.w+x);for(let yy=y-1;yy<=y+1;yy++)for(let xx=x-1;xx<=x+1;xx++){
   if(xx<0||xx>=before.w||yy<lowestHair||yy>=before.h||Math.abs(xx-s.head[0])>28)continue;const k=yy*before.w+xx,c=pixel(before,xx,yy);if(c&&colours.has(c.subarray(0,3).toString('hex'))&&!seen.has(k)){seen.add(k);queue.push([xx,yy]);}
  }}
 }
 const outline=[];for(const k of mask){const x=k%before.w,y=Math.floor(k/before.w);for(let yy=y-1;yy<=y+1;yy++)for(let xx=x-1;xx<=x+1;xx++){const c=pixel(before,xx,yy),j=yy*before.w+xx;if(c&&ink.has(c.subarray(0,3).toString('hex'))&&!protectedHands.has(j))outline.push(j);}}
 for(const k of outline)mask.add(k);for(const k of mask)put(body,k%before.w,Math.floor(k/before.w),Buffer.alloc(4));
 const span=v6?3:a.cut-100,delta=[Math.round(-pose.sinMicros*span/1e6),Math.round(pose.cosMicros*span/1e6)],nextPose={...pose,pivot:[pose.pivot[0]+delta[0],pose.pivot[1]+delta[1]],foreground:[]},im={...body,rgba:Buffer.from(body.rgba)};
 const cervical=[];for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){
  const [sx,sy]=map(x,y,nextPose);let center=a.neck[0],halfWidth=v4&&sy>=100?4:18;
  if(v5&&sy>=100){const base=[80,76,82,79,80,81,84,83][s.direction],chin=[80,82,79,79,80,81,80,81][s.direction],t=(sy-100)/Math.max(1,a.cut-101);center=base+(chin-base)*t;halfWidth=4+2*t;}
  if(sy<(v2?88:94)||sy>=a.cut||Math.abs(sx-center)>halfWidth||v3&&sy<100&&!mask.has(y*im.w+x))continue;const c=pixel(full,sx,sy);if(c&&!pixel(body,x,y)&&!protectedHands.has(y*im.w+x)){put(im,x,y,c);cervical.push({x,y,sourceX:sx,sourceY:sy});}
 }
 for(const p of canonical){const x=p.x+delta[0],y=p.y+delta[1];if(pixel(body,x,y))nextPose.foreground.push({x,y});else put(im,x,y,p.c);}
 const changes=[];for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){const i=((im.h-1-y)*im.w+x)*4;if(!im.rgba.subarray(i,i+4).equals(before.rgba.subarray(i,i+4)))changes.push({x,y,before:before.rgba.subarray(i,i+4).toString('hex'),after:im.rgba.subarray(i,i+4).toString('hex')});}
 const candidate=out+'/Frames/'+s.name+'.png';save(candidate,encode(im));entries.push({name:s.name,path:s.path,candidate,before:hash(fs.readFileSync(s.path)),after:hash(fs.readFileSync(candidate)),delta,mask:[...mask].map(k=>({x:k%im.w,y:Math.floor(k/im.w)})),cervical,changes,next:{...s,head:[s.head[0]+delta[0],s.head[1]+delta[1]],headPose:nextPose}});
}
for(const family of actions?['Attack','Dodge','Hurt','Death']:['Run']){const sheet=blank(1280,1120);for(let d=0;d<8;d++)for(let f=0;f<8;f++){const s=parts.sources.find(s=>s.name===family+'_'+names[d]+'_'+f),e=entries.find(e=>e.name===s.name),im=decode(e?e.candidate:s.path),cx=Math.round(s.head[0]),cy=Math.round(s.neck[1]);for(let y=0;y<70;y++)for(let x=0;x<80;x++){const c=pixel(im,cx-40+x,cy-30+y);if(c)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,f*160+x*2+xx,(7-d)*140+y*2+yy,c);}}save(out+'/'+family+'-head-torso.png',encode(sheet));}
save(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate-not-promoted',entries},null,2)+'\n');console.log(JSON.stringify({out,candidates:entries.length}));
