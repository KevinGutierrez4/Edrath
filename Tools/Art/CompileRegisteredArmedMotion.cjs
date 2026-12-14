'use strict';
// Native cutout-animation authoring: existing registered two-hand pose + approved gait legs.
// Candidate export only. No gameplay, Animator, original image or metadata is written.
const fs=require('fs'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,apng,names}=require('./BuildPixelMotionAssets.cjs');
const sourceSet=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')).sources;
const version=process.argv[2];if(!/^\d\d$/.test(version||''))throw Error('Explicit two-digit version required');
const out='Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign/RegisteredArmedMotion'+version;
if(fs.existsSync(out))throw Error('Keep previous candidate exports');fs.mkdirSync(out+'/Frames',{recursive:true});
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex'),skin=new Set(['704b43','a8755f','cea184','edc8a0']);
function distance(p,a,b){const dx=b[0]-a[0],dy=b[1]-a[1],t=Math.max(0,Math.min(1,((p[0]-a[0])*dx+(p[1]-a[1])*dy)/(dx*dx+dy*dy||1)));return Math.hypot(p[0]-a[0]-t*dx,p[1]-a[1]-t*dy);}
const frames=[];
for(const gait of ['Idle','Walk','Run']){
 const review=blank(1280,1536);
 for(let d=0;d<8;d++){
  const pose=sourceSet.find(s=>s.name==='Axe_'+names[d]+'_0'),carry=decode(pose.path),seq=[];
  const neutral=sourceSet.find(s=>s.name==='Idle_'+names[d]+'_0'),neutralImage=decode(neutral.path);let canonical=null;
  for(const cut of [109,110,111,112,113,114,115]){
   for(let dy=Math.round(pose.head[1]-neutral.head[1])-2;dy<=Math.round(pose.head[1]-neutral.head[1])+2;dy++)for(let dx=Math.round(pose.head[0]-neutral.head[0])-2;dx<=Math.round(pose.head[0]-neutral.head[0])+2;dx++){
    let matches=0,total=0;for(let y=cut;y<neutralImage.h;y++)for(let x=0;x<neutralImage.w;x++){const p=pixel(neutralImage,x,y);if(!p)continue;total++;if(p.equals(pixel(carry,x+dx,y+dy)||Buffer.alloc(4)))matches++;}
    if(!canonical||matches/total>canonical.matches/canonical.total)canonical={cut,dx,dy,matches,total};
   }
   if(canonical.matches===canonical.total)break;
  }
  if(canonical.matches!==canonical.total)throw Error('Registered carry does not preserve the neutral head: '+pose.name+' '+JSON.stringify(canonical));
  for(let f=0;f<8;f++){
   const gaitSource=sourceSet.find(s=>s.name===gait+'_'+names[d]+'_'+f),legs=decode(gaitSource.path),image=blank(256,192);
   const breathingOffsetY=gait==='Idle'?Math.round(gaitSource.head[1]-neutral.head[1]):0;
   const anchor=[gaitSource.waist[0]+48,gaitSource.waist[1]+breathingOffsetY],pivot=pose.waist;
   const angle=gait==='Run'?(gaitSource.headPose?.angle??gaitSource.headRegistration?.pose?.angle??0):0;
   // Some registrations store only the exact fixed-point coefficients, rather than an angle.
   const radians=gait==='Run'&&gaitSource.headPose?Math.atan2(gaitSource.headPose.sinMicros,gaitSource.headPose.cosMicros):angle*Math.PI/180;
   const cos=Math.round(Math.cos(radians)*1e6)/1e6,sin=Math.round(Math.sin(radians)*1e6)/1e6;
   const transform=q=>[Math.round(cos*(q[0]-pivot[0])-sin*(q[1]-pivot[1])+anchor[0]),Math.round(sin*(q[0]-pivot[0])+cos*(q[1]-pivot[1])+anchor[1])];
   // Feet, leg poses and their ground/flight displacement are unchanged.
   let retiredHandPixels=0;
   for(let y=0;y<legs.h;y++)for(let x=0;x<legs.w;x++){
    const p=pixel(legs,x,y);if(!p||y>gaitSource.waist[1]+2)continue;
    const oldPalm=[gaitSource.left,gaitSource.right].some(h=>Math.abs(x-h[0])<=5&&Math.abs(y-h[1])<=5);
    if(oldPalm){retiredHandPixels++;continue;}
    put(image,x+48,y,p);
   }
   const shaft=[pose.right,pose.left],sv=[shaft[1][0]-shaft[0][0],shaft[1][1]-shaft[0][1]],length=Math.hypot(...sv),a=[shaft[0][0]-sv[0]/length*12,shaft[0][1]-sv[1]/length*12],b=[shaft[1][0]+sv[0]/length*44,shaft[1][1]+sv[1]/length*44];
   let preservedHead=0;
   for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){
    const dx=x-anchor[0],dy=y-anchor[1],sx=Math.floor(cos*dx+sin*dy+pivot[0]+.5),sy=Math.floor(-sin*dx+cos*dy+pivot[1]+.5),p=pixel(carry,sx,sy);if(!p)continue;
    const upper=sy>=pivot[1]-6,hand=Math.hypot(sx-pose.left[0],sy-pose.left[1])<=8||Math.hypot(sx-pose.right[0],sy-pose.right[1])<=8;
    const arm=distance([sx,sy],pose.shoulderRight,pose.right)<6||distance([sx,sy],pose.shoulderLeft,pose.left)<6,handle=distance([sx,sy],a,b)<5;
    if(!upper&&!hand&&!arm&&!handle)continue;
    put(image,x,y,p);if(sy>=pose.neck[1])preservedHead++;
   }
   const left=transform(pose.left),right=transform(pose.right),waist=anchor,neck=transform(pose.neck),head=transform(pose.head),sl=transform(pose.shoulderLeft),sr=transform(pose.shoulderRight),name=gait+'_Axe_'+names[d]+'_'+f,file=out+'/Frames/'+name+'.png';
   fs.writeFileSync(file,encode(image),{flag:'wx'});seq.push(image);
   const t=pose.torso,corners=[[t.x,t.y],[t.x+t.w,t.y],[t.x,t.y+t.h],[t.x+t.w,t.y+t.h]].map(transform),xs=corners.map(q=>q[0]),ys=corners.map(q=>q[1]);
   frames.push({name,path:file,sha256:hash(file),kind:'Axe',gait,direction:d,frame:f,head,neck,waist,left,right,shoulderLeft:sl,shoulderRight:sr,torso:{x:Math.min(...xs),y:Math.min(...ys),w:Math.max(...xs)-Math.min(...xs),h:Math.max(...ys)-Math.min(...ys)},cut:neck[1],embedded:true,pivot:[128,20],ppu:64,
    parents:[{path:pose.path,sha256:hash(pose.path),role:'registered two-hand upper body, head and axe'},{path:gaitSource.path,sha256:hash(gaitSource.path),role:'legs, phase, anchor and ground/flight'}],
    headPose:{enabled:true,cosMicros:Math.round(cos*1e6),sinMicros:Math.round(sin*1e6),pivot:anchor,referencePivot:[pivot[0]-canonical.dx,pivot[1]-canonical.dy],referenceHead:neutral.head,referenceCut:canonical.cut,reference:neutral.path,foreground:[]},
    registration:{cosMicros:Math.round(cos*1e6),sinMicros:Math.round(sin*1e6),anchor,referencePivot:pivot,preservedHead,retiredHandPixels,breathingOffsetY,canonical,method:'One rigid upper-body pose including both hands/axe; gait legs retained except retired palm rectangles. Existing idle breathing retained. No hand/body piece can independently drift.'}});
   for(let y=0;y<192;y++)for(let x=48;x<208;x++){const p=pixel(image,x,y);if(p)put(review,f*160+x-48,(7-d)*192+y,p);}
  }
  const fps=gait==='Idle'?5:gait==='Walk'?10:14;fs.writeFileSync(out+'/'+gait+'-'+names[d]+'.png',apng(seq,fps),{flag:'wx'});
 }
 fs.writeFileSync(out+'/'+gait+'-review.png',encode(review),{flag:'wx'});
}
fs.writeFileSync(out+'/frames.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate',warning:'192 new registered cutout compositions, not 192 newly painted drawings. Source feet preserved; seams, occlusion, grip, appearance metadata and loops require technical visual review before Unity promotion.',frames},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({out,frames:frames.length}));
