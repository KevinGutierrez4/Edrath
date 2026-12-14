'use strict';
// New image-generated poses, normalized without touching live assets.
const fs=require('fs'),path=require('path');
const {decode,encode,blank,pixel,put,apng,hash,names}=require('./BuildPixelMotionAssets.cjs');
const {parts}=require('./AuditHandPixels.cjs');
const {registerActionHead}=require('./ActionHeadPixels.cjs');
process.chdir(path.resolve(__dirname,'../..'));
const sourceRoot='ArtDirection/candidates/CharacterLocomotion_v003';
const outputArg=process.argv.find(a=>a.startsWith('--out='));
const root=outputArg?outputArg.slice(6):sourceRoot;
if(root!==sourceRoot&&!root.startsWith('ArtDirection/candidates/CharacterLocomotion_'))throw Error('Scoped candidate output required.');
const palette=[...new Set(fs.readFileSync('ART_DIRECTION.md','utf8').match(/#[0-9a-f]{6}/gi).map(x=>x.slice(1).toLowerCase()))].map(x=>Buffer.from(x,'hex'));
const memo=new Map();function quant(p){let key=p.subarray(0,3).toString('hex');if(!memo.has(key)){let best=palette[0],score=Infinity;for(const c of palette){const s=(c[0]-p[0])**2+(c[1]-p[1])**2+(c[2]-p[2])**2;if(s<score){score=s;best=c;}}memo.set(key,Buffer.from([...best,255]));}return memo.get(key);}
function save(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b);}
function bounds(im,x0=0,y0=0,x1=im.w,y1=im.h){let l=x1,r=-1,b=y1,t=-1;for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){const p=pixel(im,x,y);if(p&&p[3]>=128){l=Math.min(l,x);r=Math.max(r,x);b=Math.min(b,y);t=Math.max(t,y);}}if(r<0)throw Error('Empty cell');return {l,r,b,t,w:r-l+1,h:t-b+1};}
const median=a=>[...a].sort((a,b)=>a-b)[Math.floor(a.length/2)];
function hip(im,b){const centres=[];for(let y=Math.floor(b.b+b.h*.43)-2;y<=b.b+b.h*.43+2;y++){const xs=[];for(let x=b.l;x<=b.r;x++)if(pixel(im,x,y)?.[3]>=128)xs.push(x);if(xs.length)centres.push(median(xs));}return median(centres);}
function palm(c){const p=c.pixels.filter(p=>p[1]<=c.minY+4),cx=p.reduce((n,p)=>n+p[0],0)/p.length,cy=p.reduce((n,p)=>n+p[1],0)/p.length;return p.reduce((a,b)=>(b[0]-cx)**2+(b[1]-cy)**2<(a[0]-cx)**2+(a[1]-cy)**2?b:a).map(n=>n+.5);}
function beltLandmark(im,neck){
 const cloth=new Set(['273743','3c5362','607a85','93aaac','303940','4b555b','66716f','8a958a','172a25','284235','3f5b42','64805a']),earth=new Set(['2a2324','45352d','674b38','916c49']),expected=neck[1]-25;
 const colour=(x,y,set)=>{const p=pixel(im,x,y);return p&&set.has(p.subarray(0,3).toString('hex'));};let best=null;
 for(let y=Math.max(62,Math.round(expected)-10);y<=Math.min(neck[1]-12,Math.round(expected)+10);y++){
  const brown=[];let above=0,below=0;
  for(let x=70;x<=90;x++){if(colour(x,y,earth))brown.push(x);for(let dy=4;dy<=8;dy++){if(colour(x,y+dy,cloth))above++;if(colour(x,y-dy,cloth))below++;}}
  if(brown.length<3||above<5||below<5)continue;
  const score=brown.length*3+Math.min(above,below)*.12-Math.abs(y-expected)*.2;
  if(!best||score>best.score)best={point:[median(brown)+.5,y+.5],score,brown:brown.length,above,below};
 }
 return best?{...best,confident:true}:{point:[80,72],confident:false,reason:'No supported leather band; keep prior landmark for review'};
}
function hands(im,cut,d){const cs=parts(im,cut-1).filter(p=>p.pixels.length>=8&&p.minY>=60&&p.minY<cut-12);if(!cs.length)throw Error('No visible palms '+d);let left,right;const near=cs[0];if(d===2||d===6){const far=cs.find(c=>c!==near&&Math.abs((c.minX+c.maxX-near.minX-near.maxX)/2)>7)||near;left=d===2?near:far;right=d===6?near:far;}else{const lo=cs.find(c=>(c.minX+c.maxX)/2<80)||near,hi=cs.find(c=>(c.minX+c.maxX)/2>=80)||near;const rear=d>=3&&d<=5;left=rear?lo:hi;right=rear?hi:lo;}return {left:palm(left),right:palm(right)};}
const entries=[],cycles=[];
const anchors=JSON.parse(fs.readFileSync('Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/anchors.json')).entries;
for(let d=0;d<8;d++){
 const file=sourceRoot+'/'+names[d]+'_source.png';if(!fs.existsSync(file))continue;
 const sheet=decode(file),anchor=anchors.find(a=>a.direction===d),ref=decode(anchor.path);
 for(let row=0;row<2;row++){
  const gait=row?'Run':'Walk',cells=Array.from({length:8},(_,f)=>bounds(sheet,Math.round(sheet.w*f/8),Math.round(sheet.h*(1-row)/2),Math.round(sheet.w*(f+1)/8),Math.round(sheet.h*(2-row)/2)));
  const rowBaseline=Math.min(...cells.map(b=>b.b)),scale=116/Math.max(...cells.map(b=>b.h));
  // A run contains airborne poses: their lifted boot is not a new ground plane.
  // Use the sheet's common row baseline, retaining the original head/hip heights.
  const raw=cells.map(b=>{const im=blank(160,160),hx=hip(sheet,b),baseline=row?rowBaseline:b.b;for(let y=20;y<148;y++)for(let x=3;x<157;x++){const sx=Math.floor((x+.5-80)/scale+hx),sy=baseline+Math.floor((y+.5-20)/scale);if(sx<b.l||sx>b.r||sy<b.b||sy>b.t)continue;const p=pixel(sheet,sx,sy);if(p?.[3]>=128)put(im,x,y,quant(p));}return im;});
  const heads=raw.map(im=>{const b=bounds(im),h=bounds(im,0,b.t-24,160,160);return {top:b.t,x:(h.l+h.r)/2};});
  const midTop=median(heads.map(h=>h.top)),midX=median(heads.map(h=>h.x));
  const images=raw.map((im,f)=>{
   // Register at the actual generated chin/nape, not a median scalp height.
   // A low running pose can put its old chin below that median cut, leaving
   // a second face under the approved head. Highest central skin component
   // is the face/nape; distal arms and leather shadows are excluded.
   const face=parts(im,160).filter(c=>c.maxY>heads[f].top-38&&Math.abs((c.minX+c.maxX)/2-heads[f].x)<14).sort((a,b)=>b.maxY-a.maxY)[0];
   const hairCut=!face&&d===4?heads[f].top-32:null;
   if(!face&&hairCut===null)throw Error('Actual chin/nape required: '+gait+' '+names[d]+' '+f);
   const sourceCut=heads[f].top-28,name=gait+'_'+names[d]+'_'+f,hand=hands(im,sourceCut,d),waist=[80,72];
   // Existing anatomical compositor masks only the generated head, protecting
   // arms and connected shoulders. Never cut a full rectangle through a torso.
   const registration=registerActionHead(im,{name:'V3_'+name,head:[heads[f].x,heads[f].top],cut:sourceCut,neck:[heads[f].x,sourceCut],waist,...hand},ref,anchor,true,{angleDegrees:0,pivot:[heads[f].x,sourceCut]});
   const posed=im,pose=registration.pose,head=registration.head,neck=pose.pivot,cut=neck[1],p=root+'/Frames/'+name+'.png';save(p,encode(posed));
   const waistRegistration=root===sourceRoot?{point:waist,confident:false,reason:'Historical registration'}:beltLandmark(posed,neck),registeredWaist=waistRegistration.point;
   const headPose={enabled:true,cosMicros:pose.cosMicros,sinMicros:pose.sinMicros,referenceCut:pose.referenceCut,reference:anchor.path,pivot:pose.pivot,referencePivot:pose.referencePivot,referenceHead:anchor.head,foreground:registration.foreground};
   entries.push({name,path:p,target:'Assets/Game/Art/Phase2PixelMotion/MotionFrames/'+name+'.png',sha256:hash(p),source:file,sourceSha256:hash(file),direction:d,gait,frame:f,cut,head,neck,waist:registeredWaist,waistRegistration,shoulderLeft:[neck[0]-9,neck[1]-6],shoulderRight:[neck[0]+9,neck[1]-6],torso:[Math.min(neck[0],registeredWaist[0])-12,registeredWaist[1]-7,24,Math.max(20,neck[1]-registeredWaist[1]+5)],...hand,flight:bounds(posed).b-20,bounds:bounds(posed),headPose,headReference:anchor.path,headReferenceCut:anchor.cut,headReferenceHead:anchor.head,headReferencePivot:pose.referencePivot,headTargetPivot:neck,headRegistration:registration});
   return posed;
  });
  const preview=root+'/Review/'+gait+'_'+names[d]+'.png';save(preview,apng(images,row?14:10));
  const contact=blank(1280,640);images.forEach((im,f)=>{for(let y=0;y<160;y++)for(let x=0;x<160;x++){const p=pixel(im,x,y);if(p)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(contact,(f%4)*320+x*2+xx,(1-Math.floor(f/4))*320+y*2+yy,p);}});save(root+'/Review/'+gait+'_'+names[d]+'_contact.png',encode(contact));
  cycles.push({gait,direction:d,preview,uniqueFrames:new Set(images.map(im=>require('crypto').createHash('sha256').update(im.rgba).digest('hex'))).size});
 }
}
save(root+'/Registration.json',JSON.stringify({version:3,status:'candidate-not-human-approved',canvas:[160,160],pivot:[80,20],ppu:64,method:'New generated limb poses; palette quantization, baseline registration, exact approved directional head pixels; no gameplay changes',entries,cycles},null,2)+'\n');
console.log(JSON.stringify({frames:entries.length,cycles:cycles.length,unique:cycles.map(c=>[c.gait,c.direction,c.uniqueFrames])}));
