'use strict';
// Extends the project's existing cutout-animation authoring format. Offline candidates only.
// The body/face/legs are sampled from approved frames. Joint poses are authored coordinates;
// neither root motion nor runtime skeletal deformation is introduced.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,apng,names}=require('./BuildPixelMotionAssets.cjs');
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const grips=JSON.parse(fs.readFileSync('Docs/Verification/WeaponGrips/authoring-v8.json'));
const version=process.argv[2]||'01',out='Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign/AuthoredCarry'+version;
if(!/^\d\d$/.test(version)||fs.existsSync(out))throw Error('Fresh two-digit candidate version required');
fs.mkdirSync(out+'/Frames',{recursive:true});
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const clear=Buffer.alloc(4),skin=new Set(['704b43','a8755f','cea184','edc8a0']),blue=new Set(['273743','3c5362','607a85','93aaac']);
const add=(a,b)=>a.map((n,i)=>n+b[i]),sub=(a,b)=>a.map((n,i)=>n-b[i]),mul=(a,s)=>a.map(n=>n*s),len=a=>Math.hypot(...a),unit=a=>mul(a,1/Math.max(.00001,len(a)));
function point(im,p){return pixel(im,Math.round(p[0]),Math.round(p[1]));}
function along(p,a,b){const v=sub(b,a),t=Math.max(0,Math.min(1,sub(p,a).reduce((n,q,i)=>n+q*v[i],0)/Math.max(.001,len(v)**2)));return{t,d:len(sub(p,add(a,mul(v,t))))};}
function elbow(s,h,side){const v=sub(h,s),d=Math.min(33.8,len(v)),mid=add(s,mul(v,.5)),n=[-v[1],v[0]],u=unit(n),height=Math.sqrt(Math.max(0,17**2-(d/2)**2));if(u[0]*side<0){u[0]*=-1;u[1]*=-1;}return add(mid,mul(u,height));}
function transplantSegment(dst,src,sa,sb,ta,tb,radius){
 const sv=sub(sb,sa),tv=sub(tb,ta),sl=len(sv),tl=len(tv),su=unit(sv),tu=unit(tv),sn=[-su[1],su[0]],tn=[-tu[1],tu[0]];
 for(let y=Math.floor(Math.min(ta[1],tb[1])-radius);y<=Math.ceil(Math.max(ta[1],tb[1])+radius);y++)for(let x=Math.floor(Math.min(ta[0],tb[0])-radius);x<=Math.ceil(Math.max(ta[0],tb[0])+radius);x++){
  const delta=sub([x,y],ta),t=delta[0]*tu[0]+delta[1]*tu[1],w=delta[0]*tn[0]+delta[1]*tn[1];if(t<-.7||t>tl+.7||Math.abs(w)>radius)continue;
  const q=add(add(sa,mul(su,t/Math.max(.01,tl)*sl)),mul(sn,w));let p=point(src,q);
  if(!p&&Math.abs(w)<radius-1)for(const step of [-1,1,-2,2]){p=point(src,add(q,mul(sn,step)));if(p)break;}
  if(p)put(dst,x,y,p);
 }
}
function renderFrame(source,kind,gait,f){
 const original=decode(source.path),offset=[48,0],body=blank(256,192),protectedHead=[];
 for(let y=0;y<original.h;y++)for(let x=0;x<original.w;x++){let p=pixel(original,x,y);if(p){put(body,x+offset[0],y,p);if(y>=source.cut+8)protectedHead.push([x+48,y,p.toString('hex')]);}}
 const shift=p=>add(p,offset),waist=shift(source.waist),sl=shift(source.shoulderLeft),sr=shift(source.shoulderRight),hl=shift(source.left),hr=shift(source.right),theta=source.direction*Math.PI/4,pitch=20*Math.PI/180;
 const project=(v)=>[waist[0]+64*(-v[0]*Math.cos(theta)-v[2]*Math.sin(theta)),waist[1]+64*(v[1]*Math.cos(pitch)-(-v[0]*Math.sin(theta)+v[2]*Math.cos(theta))*Math.sin(pitch))];
 const depth=v=>-v[0]*Math.sin(theta)+v[2]*Math.cos(theta);
 const phase=f/8*Math.PI*2,sway=gait==='Idle'?0:Math.sin(phase)*(gait==='Run'?.055:.025);
 let right3,left3,axis3,width3;
 if(kind==='Axe'){
  right3=[.16,-.02+sway,.22];left3=[-.14,.03+sway,.50];axis3=unit(sub(left3,right3));width3=unit([0,1,.25]);
 }else{
  // The bow's long axis is in the WORLD horizontal plane, including profile foreshortening.
  right3=[.27,-.13+sway,.20];left3=null;
  const yaw=(gait==='Idle'?0:gait==='Run'?.09:.05)*Math.sin(phase);axis3=[Math.cos(yaw),0,Math.sin(yaw)];width3=[-Math.sin(yaw),0,Math.cos(yaw)];
 }
 const right=project(right3),left=left3?project(left3):hl;
 // Remove only the old arm capsules; keep the approved head and the blue torso pixels.
 const removed=[];
 const headCentre=shift([source.head[0],source.head[1]-12]),headArea=(x,y)=>((x-headCentre[0])/18)**2+((y-headCentre[1])/21)**2<=1;
 for(let y=0;y<body.h;y++)for(let x=0;x<body.w;x++){
  if(y>source.cut+10||headArea(x,y))continue;let p=pixel(body,x,y);if(!p)continue;
  const t=source.torso,inside=x-48>=t.x+3&&x-48<t.x+t.w-3&&y>=t.y&&y<t.y+t.h;
  const outer=y>=t.y-7&&y<=source.cut+7&&!inside&&((kind==='Axe')||(sr[0]<waist[0]?x<waist[0]:x>waist[0]));
  const near=outer||(kind==='Axe'&&along([x,y],sl,hl).d<6.6)||along([x,y],sr,hr).d<6.6;if(!near)continue;
  const isSkin=skin.has(p.subarray(0,3).toString('hex'));
  if(inside&&!isSkin)continue;
  removed.push([x,y]);put(body,x,y,clear);
  if(inside&&isSkin){let replacement=null;for(let r=1;r<=t.w&&!replacement;r++)for(const side of [-1,1]){const q=pixel(original,x-48+side*r,y);if(q&&blue.has(q.subarray(0,3).toString('hex'))){replacement=q;break;}}if(replacement)put(body,x,y,replacement);}
 }
 const src=blank(256,192);for(let y=0;y<original.h;y++)for(let x=0;x<original.w;x++){const p=pixel(original,x,y);if(p)put(src,x+48,y,p);}
 const armLayer=(s,h,target,side)=>{const layer=blank(256,192),se=add(s,mul(sub(h,s),.49)),te=elbow(s,target,side);transplantSegment(layer,src,s,se,s,te,5);transplantSegment(layer,src,se,h,te,target,4.4);
  // The distal palm is copied last at integer translation: it cannot drift off the shaft.
  const dx=Math.round(target[0]-h[0]),dy=Math.round(target[1]-h[1]);for(let y=Math.floor(h[1])-3;y<=h[1]+4;y++)for(let x=Math.floor(h[0])-4;x<=h[0]+4;x++){const p=pixel(src,x,y);if(p)put(layer,x+dx,y+dy,p);}return{layer,elbow:te};};
 const rarm=armLayer(sr,hr,right,sr[0]<waist[0]?-1:1),larm=kind==='Axe'?armLayer(sl,hl,left,sl[0]<waist[0]?-1:1):null;
 const equipment=grips.bindings.find(b=>b.kind===kind&&b.direction===0),weapon=decode(equipment.path),weaponLayer=blank(256,192),origin=right3;
 const axis2=sub(project(add(origin,mul(axis3,1/64))),project(origin));let width2=sub(project(add(origin,mul(width3,1/64))),project(origin)),det=width2[0]*axis2[1]-axis2[0]*width2[1];
 const facetMinimum=kind==='Axe'?.18:0;
 if(Math.abs(det)<facetMinimum*len(axis2)){const perpendicular=unit([-axis2[1],axis2[0]]),sign=det<0?-1:1;width2=mul(perpendicular,-sign*facetMinimum);det=width2[0]*axis2[1]-axis2[0]*width2[1];}
 if(Math.abs(det)<.02)throw Error('Degenerate projection '+kind+'/'+source.direction);
 // Inverse rasterization retains a continuous one-pixel string/shaft at oblique angles.
 for(let y=0;y<192;y++)for(let x=0;x<256;x++){
  const dx=x-right[0],dy=y-right[1],u=(dx*axis2[1]-axis2[0]*dy)/det,v=(width2[0]*dy-dx*width2[1])/det;
  const p=pixel(weapon,Math.round(u+equipment.grip[0]-.5),Math.round(v+equipment.grip[1]-.5));if(p)put(weaponLayer,x,y,p);
 }
 const image=blank(256,192),blit=layer=>{for(let y=0;y<192;y++)for(let x=0;x<256;x++){let p=pixel(layer,x,y);if(p)put(image,x,y,p);}};
 if(depth(right3)<0)blit(weaponLayer);if(depth(right3)<0)blit(rarm.layer);if(larm&&depth(left3)<0)blit(larm.layer);
 blit(body);if(depth(right3)>=0)blit(weaponLayer);if(depth(right3)>=0)blit(rarm.layer);if(larm&&depth(left3)>=0)blit(larm.layer);
 let headChanged=0;for(const[x,y,c]of protectedHead)if(point(image,[x,y])?.toString('hex')!==c)headChanged++;
 const name=gait+'_'+kind+'_'+names[source.direction]+'_'+f,file=out+'/Frames/'+name+'.png';fs.writeFileSync(file,encode(image),{flag:'wx'});
 const data={...source,name,path:file,sha256:hash(file),kind,gait,frame:f,parent:source.path,parentSha256:hash(source.path),head:shift(source.head),neck:shift(source.neck),waist,shoulderLeft:sl,shoulderRight:sr,left,right,torso:{...source.torso,x:source.torso.x+48},embedded:true,headPose:source.headPose?JSON.parse(JSON.stringify(source.headPose)):undefined,carry:{right3,left3,axis3,width3,axis2,width2,det,rightElbow:rarm.elbow,leftElbow:larm?.elbow,oldArmRemoved:removed.length,headChanged},sourceSize:[original.w,original.h],pivot:[128,20],ppu:64};
 if(data.headPose){data.headPose.pivot=shift(data.headPose.pivot);data.headPose.foreground=data.headPose.foreground.map(p=>Array.isArray(p)?shift(p):{x:p.x+48,y:p.y});}
 return{image,data};
}
const frames=[],gaits=process.argv.includes('--all-gaits')?['Idle','Walk','Run']:['Idle'];
for(const kind of ['Axe','Bow'])for(const gait of gaits){const review=blank(1280,192*(gait==='Idle'?1:8));for(let d=0;d<8;d++){const seq=[];for(let f=0;f<(gait==='Idle'?1:8);f++){
 const source=parts.sources.find(s=>s.name===gait+'_'+names[d]+'_'+f);if(!source)throw Error('Missing source');const r=renderFrame(source,kind,gait,f);frames.push(r.data);seq.push(r.image);
 for(let y=0;y<192;y++)for(let x=48;x<208;x++){let p=pixel(r.image,x,y);if(p)put(review,(gait==='Idle'?d:f)*160+x-48,(gait==='Idle'?0:7-d)*192+y,p);}
 }if(seq.length>1)fs.writeFileSync(out+'/'+kind+'-'+gait+'-'+names[d]+'.png',apng(seq,10),{flag:'wx'});}
 fs.writeFileSync(out+'/'+kind+'-'+gait+'-review.png',encode(review),{flag:'wx'});
}
fs.writeFileSync(out+'/frames.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate',method:'Authored cutout joint poses and world-plane weapon projection, nearest sampling. No active Unity assets. Body/head/legs from existing source; arm erasure, anatomy, occlusion and loop gates still require visual review.',frames},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({out,frames:frames.length,headPixelsChanged:frames.reduce((n,f)=>n+f.carry.headChanged,0)}));
