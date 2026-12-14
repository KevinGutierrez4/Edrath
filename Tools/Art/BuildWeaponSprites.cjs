'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,apng,names}=require('./BuildPixelMotionAssets.cjs');
const {removeRegisteredWeaponHeadResidues}=require('./WeaponHeadResidueRegistration.cjs');
const {restoreRaisedStaffHead,registrations:raisedStaffHeads}=require('./RaisedStaffHeadRegistration.cjs');
const {weaponPoseOrder}=require('./WeaponPoseSequences.cjs');
const {restoreRegisteredWeaponNeck}=require('./WeaponNeckRegistration.cjs');
const {restoreR1Neckline}=require('./R1NecklineRegistration.cjs');
const {restoreCervicalPixels}=require('./CervicalPixelRegistration.cjs');
const root=path.resolve(__dirname,'../..'),base='ArtDirection/candidates/Phase3Weapons_v001',outArg=process.argv.find(a=>a.startsWith('--out=')),out=outArg?outArg.slice('--out='.length):base+'/registered/v011-supported-neck';
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const palette=[...new Set(fs.readFileSync(path.join(root,'ART_DIRECTION.md'),'utf8').match(/#[0-9a-f]{6}/gi).map(x=>x.slice(1).toLowerCase()))].map(x=>Buffer.from(x,'hex'));
const prompts=JSON.parse(fs.readFileSync(path.join(root,base,'prompts.json'),'utf8'));
const memo=new Map();
function quantize(image){const out={w:image.w,h:image.h,rgba:Buffer.alloc(image.rgba.length)};for(let i=0;i<image.rgba.length;i+=4){if(image.rgba[i+3]<128)continue;const key=image.rgba[i]*65536+image.rgba[i+1]*256+image.rgba[i+2];let q=memo.get(key);if(q===undefined){let score=Infinity,index=0;for(let p=0;p<palette.length;p++){const c=palette[p],d=(image.rgba[i]-c[0])**2+(image.rgba[i+1]-c[1])**2+(image.rgba[i+2]-c[2])**2;if(d<score){score=d;index=p}}q=score<=75**2?index:-1;memo.set(key,q)}if(q>=0){palette[q].copy(out.rgba,i);out.rgba[i+3]=255}}return out;}
function components(image,filter){const seen=new Uint8Array(image.w*image.h),all=[];for(let n=0;n<seen.length;n++){const x=n%image.w,y=Math.floor(n/image.w),p=pixel(image,x,y);if(seen[n]||!p||filter&&!filter(p))continue;const queue=[n];seen[n]=1;let minX=x,maxX=x,minY=y,maxY=y,sx=0,sy=0;for(let j=0;j<queue.length;j++){const k=queue[j],ax=k%image.w,ay=Math.floor(k/image.w);minX=Math.min(minX,ax);maxX=Math.max(maxX,ax);minY=Math.min(minY,ay);maxY=Math.max(maxY,ay);sx+=ax;sy+=ay;for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){const bx=ax+dx,by=ay+dy;if(bx<0||bx>=image.w||by<0||by>=image.h)continue;const m=by*image.w+bx;if(seen[m])continue;const c=pixel(image,bx,by);if(!c||filter&&!filter(c))continue;seen[m]=1;queue.push(m)}}all.push({pixels:queue,minX,maxX,minY,maxY,cx:sx/queue.length,cy:sy/queue.length})}return all.sort((a,b)=>b.pixels.length-a.pixels.length);}
const green=p=>palette.slice(2,5).concat(palette.slice(8,12),palette.slice(20,24)).some(c=>p[0]===c[0]&&p[1]===c[1]&&p[2]===c[2]);
function footCenter(image){let sum=0,count=0;for(let y=0;y<Math.min(5,image.h);y++)for(let x=0;x<image.w;x++){const p=pixel(image,x,y);if(p&&palette.slice(12,16).some(c=>p[0]===c[0]&&p[1]===c[1]&&p[2]===c[2])){sum+=x;count++}}return count?sum/count:image.w/2;}
function garment(image,height=image.h,cx=footCenter(image)){const masked=blank(image.w,image.h);for(let y=Math.floor(height*.35);y<Math.min(image.h,height*.85);y++)for(let x=Math.max(0,Math.floor(cx-height*.2));x<Math.min(image.w,cx+height*.2);x++){const p=pixel(image,x,y);if(p&&green(p))put(masked,x,y,p)}const part=components(masked)[0];if(!part||part.pixels.length<15)throw Error('No registered torso colour component');return part;}
const cloth=p=>palette.slice(8,12).concat(palette.slice(20,24)).some(c=>p[0]===c[0]&&p[1]===c[1]&&p[2]===c[2]);
function sourceTorso(image){const p=components(image,cloth)[0];if(p&&p.pixels.length>=8)return p;const fallback=components(image,green)[0];if(!fallback)throw Error('No torso pixels');return fallback;}
function feet(image,torso){const half=Math.max(10,(torso.maxX-torso.minX)*.65);let low=image.h,sx=0,count=0;for(let y=0;y<image.h;y++){for(let x=Math.max(0,Math.floor(torso.cx-half));x<Math.min(image.w,torso.cx+half);x++){const p=pixel(image,x,y);if(p&&palette.slice(12,16).some(c=>p[0]===c[0]&&p[1]===c[1]&&p[2]===c[2])){if(low===image.h)low=y;if(y<=low+3){sx+=x;count++}}}if(y>low+3)break}return{y:low<image.h?low:0,x:count?sx/count:torso.cx};}
const warm=p=>palette.slice(12,16).some(c=>p[0]===c[0]&&p[1]===c[1]&&p[2]===c[2]);
function head(image,height=image.h){const required=Math.max(7,Math.round(height*.075)),rows=[];let streak=0,best=-1;for(let y=0;y<image.h;y++){let run=0,start=0,longest=0,cx=0;for(let x=0;x<image.w;x++){const p=pixel(image,x,y),dark=p&&palette.slice(12,14).concat(palette.slice(0,1)).some(c=>p[0]===c[0]&&p[1]===c[1]&&p[2]===c[2]);if(dark){if(!run)start=x;run++;if(run>longest){longest=run;cx=(start+x)/2}}else run=0}rows[y]={longest,cx};if(longest>=required){streak++;if(streak>=5)best=y}else streak=0}if(best<0)throw Error('No broad contiguous dark hair rows');let cx=0;for(let y=best-4;y<=best;y++)cx+=rows[y].cx;cx/=5;const top=Math.min(image.h-1,best+2);return{x:cx,y:top,bounds:{minX:cx-height*.13,maxX:cx+height*.13,minY:top-height*.25,maxY:top}};}
function bodyFeet(image,hair,height){const cx=hair.x,half=height*.23;return feet(image,{cx,minX:cx-half/.65,maxX:cx+half/.65});}
function save(file,bytes){const p=path.join(root,file);fs.mkdirSync(path.dirname(p),{recursive:true});if(fs.existsSync(p)){if(!fs.readFileSync(p).equals(bytes))throw Error('Use a new registration version: '+file);return}fs.writeFileSync(p,bytes);}
const weapons=['Staff','Axe','Rapier','Bow'],frames=[],sources=[],clips=[],edgeFlags=[];
for(const weapon of weapons){
 const source=base+'/'+weapon+'_source_v001.png',image=quantize(decode(path.join(root,source)));
 const bodies=components(image).filter(p=>p.pixels.length>=150).slice(0,64);
 if(bodies.length!==64)throw Error(weapon+': expected 64 disconnected full bodies; got '+bodies.length);
 const poses=bodies.map(body=>{const cut=blank(body.maxX-body.minX+1,body.maxY-body.minY+1);for(const k of body.pixels){const x=k%image.w,y=Math.floor(k/image.w);put(cut,x-body.minX,y-body.minY,pixel(image,x,y))}return{body,image:cut}});
 poses.sort((a,b)=>b.body.cy-a.body.cy);
 const rows=Array.from({length:8},(_,r)=>poses.slice(r*8,r*8+8).sort((a,b)=>a.body.cx-b.body.cx));
 // Correct generated right-side arms, then retain the approved directional RIGHT head.
 for(const d of [5,6,7]){const from=8-d;rows[d]=rows[from].map(p=>{const mirrored=blank(p.image.w,p.image.h);for(let y=0;y<p.image.h;y++)for(let x=0;x<p.image.w;x++)put(mirrored,p.image.w-1-x,y,pixel(p.image,x,y));return{...p,image:mirrored,sourceDirection:from,reflected:true}});}
 sources.push({weapon,path:source,sha256:sha(source),promptSha256:crypto.createHash('sha256').update(prompts.prompts[weapon]).digest('hex')});
 for(let d=0;d<8;d++){
  const approved=decode(path.join(root,'Assets/Game/Art/Phase2PixelMotion/MotionFrames/Idle_'+names[d]+'_0.png'));
  const refBody=components(approved)[0],neutral=rows[d][0];
  const neutralHead=head(neutral.image),neutralFeet=bodyFeet(neutral.image,neutralHead,neutral.image.h),neutralHeadTop=neutralHead.y;
  const scale=(refBody.maxY-refBody.minY+1)/(neutralHeadTop-neutralFeet.y+1);
  const refTorso={maxY:refBody.maxY-Math.round((refBody.maxY-refBody.minY+1)*.24),cx:head(approved,refBody.maxY-refBody.minY+1).x};
  if(scale<.3||scale>2)throw Error('Unexpected body scale '+weapon+' '+d+': '+scale);
  const images=[];
  for(let f=0;f<8;f++){
   const pose=rows[d][f],img=blank(256,192),poseHead=head(pose.image,neutral.image.h),poseFeet=bodyFeet(pose.image,poseHead,neutral.image.h),cx=poseFeet.x;
   for(let y=0;y<img.h;y++)for(let x=0;x<img.w;x++){const sx=Math.floor((x+.5-128)/scale+cx),sy=poseFeet.y+Math.floor((y+.5-20)/scale);const p=pixel(pose.image,sx,sy);if(p)put(img,x,y,p)}
   const poseName=weapon+'_'+names[d]+'_'+f;
   const raisedSource=raisedStaffHeads[poseName]?{w:img.w,h:img.h,rgba:Buffer.from(img.rgba)}:null;
   const headBottom=refTorso.maxY+1,headTop=refBody.maxY,headCx=refTorso.cx;
   const preheadArg=process.argv.find(a=>a.startsWith('--prehead-out='));
   if(preheadArg)save(preheadArg.slice('--prehead-out='.length)+'/'+weapon+'_'+names[d]+'_'+f+'.png',encode(img));
   // The approved directional head is a registered layer; preserve identity and facing.
   const targetHeadTop=20+(poseHead.y-poseFeet.y)*scale,dx=128+(poseHead.x-cx)*scale-headCx;let dy=targetHeadTop-refBody.maxY;
   let minHX=160,maxHX=0;for(let y=headBottom;y<approved.h;y++)for(let x=0;x<approved.w;x++)if(pixel(approved,x,y)){minHX=Math.min(minHX,x);maxHX=Math.max(maxHX,x)}
   for(let y=Math.round(headBottom+dy);y<=Math.ceil(headTop+dy)+2;y++)for(let x=Math.floor(minHX+dx)-2;x<=Math.ceil(maxHX+dx)+2;x++){
    const p=pixel(img,x,y);if(p&&palette.slice(0,4).concat(palette.slice(12,20)).some(c=>p[0]===c[0]&&p[1]===c[1]&&p[2]===c[2]))put(img,x,y,Buffer.from([0,0,0,0]));
   }
   // Clear only the head replacement interval. The old generous lower margin
   // removed the neckline/shoulders and left the approved head floating.
   const hb=poseHead.bounds;for(let y=Math.round(headBottom+dy);y<=Math.ceil(targetHeadTop)+3;y++)for(let x=Math.floor(128+(hb.minX-cx)*scale)-2;x<=Math.ceil(128+(hb.maxX-cx)*scale)+2;x++)put(img,x,y,Buffer.from([0,0,0,0]));
   // Register the neck to the remaining torso, rather than to a guessed scalp
   // height alone. This closes transparent seams without repainting identity.
   let headLow=approved.h;for(let y=headBottom;y<approved.h;y++)for(let x=Math.round(headCx)-3;x<=Math.round(headCx)+3;x++)if(pixel(approved,x,y))headLow=Math.min(headLow,y);
   let torsoTop=-1;const low=Math.round(headLow+dy),center=Math.round(headCx+dx);
   for(let y=low-1;y>=low-16&&torsoTop<0;y--)for(let x=center-3;x<=center+3;x++)if(pixel(img,x,y)){torsoTop=y;break}
   if(torsoTop<0)throw Error('No neck support '+weapon+' '+d+' '+f);
   dy-=Math.max(0,low-torsoTop-1);
   for(let y=headBottom;y<approved.h;y++)for(let x=0;x<approved.w;x++){const p=pixel(approved,x,y);if(p)put(img,Math.round(x+dx),Math.round(y+dy),p)}
   removeRegisteredWeaponHeadResidues(img,weapon+'_'+names[d]+'_'+f);
   const raisedRegistration=restoreRaisedStaffHead(img,raisedSource,poseName,approved);
   const neckRegistration=restoreRegisteredWeaponNeck(img,poseName,approved);
   const r1Registration=restoreR1Neckline(img,poseName,approved);
   const cervicalRegistration=restoreCervicalPixels(img,poseName);
   const bounds=components(img)[0];if(!bounds||bounds.minX<1||bounds.maxX>=255||bounds.maxY>=191)throw Error('Normalized pose exceeds canvas: '+weapon+' '+d+' '+f);
   const b=pose.body;if(b.minX===0||b.maxX===image.w-1||b.minY===0||b.maxY===image.h-1)edgeFlags.push({weapon,direction:d,view:names[d],pose:f,bounds:{minX:b.minX,maxX:b.maxX,minY:b.minY,maxY:b.maxY}});
   const file=out+'/Frames/'+weapon+'_'+names[d]+'_'+f+'.png';save(file,encode(img));images.push(img);
   frames.push({weapon,direction:d,sourceDirection:pose.sourceDirection??d,reflected:!!pose.reflected,view:names[d],pose:f,path:file,sha256:sha(file),scale,head:neckRegistration?neckRegistration.head:raisedRegistration?raisedRegistration.head:[128+(poseHead.x-cx)*scale,headTop+dy],approvedHead:true,...(raisedRegistration?{raisedHeadRegistration:raisedRegistration}:{}),...(neckRegistration?{neckRegistration}: {}),...(r1Registration?{r1NecklineRegistration:r1Registration}:{})});
  }
  for(const move of ['Basic','Strong','Special']){
   const order=weaponPoseOrder(weapon,move,d);
   const files=order.map(f=>out+'/Frames/'+weapon+'_'+names[d]+'_'+f+'.png');clips.push({weapon,move,direction:d,state:weapon+'_'+move+'_'+names[d],frames:files});
   save(out+'/Review/'+weapon+'_'+move+'_'+names[d]+'.png',apng(order.map(f=>images[f]),12));
  }
 }
}
const metadata={version:1,status:'candidate',tool:'image_gen.imagegen',width:256,height:192,pivot:[128,20],pixelsPerUnit:64,
 method:'Complete alpha components sorted by body row/column; dense warm-hair landmark and boot registration scaled to approved head-to-foot distance; approved directional heads restored as registered layers. Right attack bodies reflect matching left poses to correct the generated attack direction. Hard alpha and locked palette. No v002 file changes.',
 paletteSource:'ART_DIRECTION.md',paletteSha256:sha('ART_DIRECTION.md'),sources,frames,clips,sourceEdgeFlags:edgeFlags,approval:'Prototype generation authorized; no automatic human art approval.'};
save(out+'/frames.json',Buffer.from(JSON.stringify(metadata,null,2)+'\n'));console.log(JSON.stringify({frames:frames.length,clips:clips.length,edgeFlags,metadata:out+'/frames.json'}));
