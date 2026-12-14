'use strict';
// Small pose-space correction: two whole pixels, no body reconstruction or colour flood.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
process.chdir(path.resolve(__dirname,'../..'));
const out='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/MinimalNeck01',parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')),anchors=JSON.parse(fs.readFileSync('Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/anchors.json')).entries;
const hash=b=>crypto.createHash('sha256').update(b).digest('hex'),entries=[];
function save(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b,{flag:'wx'});}
for(const s of parts.sources.filter(s=>s.headPose?.enabled&&!s.embedded)){
 const before=decode(s.path),body={...before,rgba:Buffer.from(before.rgba)},pose=s.headPose,a=anchors.find(a=>a.direction===s.direction),ref=decode(pose.reference),full=decode(a.source),canonical=[],removed=new Set(),fg=new Set(pose.foreground.map(p=>p.y*before.w+p.x));
 const map=(x,y,p=pose)=>{const vx=x-p.pivot[0],vy=y-p.pivot[1];return[Math.floor((p.cosMicros*vx+p.sinMicros*vy)/1e6+p.referencePivot[0]+.5),Math.floor((-p.sinMicros*vx+p.cosMicros*vy)/1e6+p.referencePivot[1]+.5)];};
 for(let y=0;y<before.h;y++)for(let x=0;x<before.w;x++){const[sx,sy]=map(x,y),c=sy>=pose.referenceCut?pixel(ref,sx,sy):null;if(!c)continue;canonical.push({x,y,c:Buffer.from(c)});const actual=pixel(before,x,y);if(!fg.has(y*before.w+x)&&actual&&actual.equals(c)){put(body,x,y,Buffer.alloc(4));removed.add(y*before.w+x);}}
 const delta=[Math.round(-pose.sinMicros*2/1e6),Math.round(pose.cosMicros*2/1e6)],nextPose={...pose,pivot:[pose.pivot[0]+delta[0],pose.pivot[1]+delta[1]],foreground:[]},im={...body,rgba:Buffer.from(body.rgba)};
 for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){if(!removed.has(y*im.w+x))continue;const[sx,sy]=map(x,y,nextPose),c=sy>=a.cut-3&&sy<a.cut?pixel(full,sx,sy):null;if(c)put(im,x,y,c);}
 for(const p of canonical){const x=p.x+delta[0],y=p.y+delta[1];if(pixel(body,x,y))nextPose.foreground.push({x,y});else put(im,x,y,p.c);}
 const changes=[];for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){const i=((im.h-1-y)*im.w+x)*4;if(!im.rgba.subarray(i,i+4).equals(before.rgba.subarray(i,i+4)))changes.push({x,y,before:before.rgba.subarray(i,i+4).toString('hex'),after:im.rgba.subarray(i,i+4).toString('hex')});}
 const candidate=out+'/Frames/'+s.name+'.png';save(candidate,encode(im));entries.push({name:s.name,path:s.path,candidate,before:hash(fs.readFileSync(s.path)),after:hash(fs.readFileSync(candidate)),delta,changes,next:{...s,head:[s.head[0]+delta[0],s.head[1]+delta[1]],headPose:nextPose}});
}
for(const family of ['Run','Attack','Dodge','Hurt','Death']){const sheet=blank(1280,1120);for(let d=0;d<8;d++)for(let f=0;f<8;f++){const s=parts.sources.find(s=>s.name===family+'_'+names[d]+'_'+f),e=entries.find(e=>e.name===s.name),im=decode(e?e.candidate:s.path),cx=Math.round(s.head[0]),cy=Math.round(s.neck[1]);for(let y=0;y<70;y++)for(let x=0;x<80;x++){const c=pixel(im,cx-40+x,cy-30+y);if(c)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,f*160+x*2+xx,(7-d)*140+y*2+yy,c);}}save(out+'/'+family+'-head-torso.png',encode(sheet));}
save(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate-not-promoted',entries},null,2)+'\n');console.log(JSON.stringify({out,candidates:entries.length}));
