const {pixel,put}=require('./BuildPixelMotionAssets.cjs');
const hair=new Set(['2a2324','45352d','674b38','916c49']),skin=new Set(['704b43','a8755f','cea184','edc8a0']);
const edge=new Set(['11151d','1e242b','303940','4b555b','66716f','8a958a','b1bba4','d9dfc4']);
function registerActionHead(image,source,approved,donor,poseAware=false,poseOptions=null){
 const dx=Math.round(source.head[0]-donor.head[0]),dy=Math.round(source.head[1]-donor.head[1]),cut=poseAware?source.cut:donor.cut+dy;
 const region=(x,y)=>x>=source.head[0]-27&&x<=source.head[0]+27&&y>=source.cut-8;
 const skinParts=[],seen=new Set();
 for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){
  const k=y*image.w+x,p=pixel(image,x,y);if(seen.has(k)||!p||!skin.has(p.subarray(0,3).toString('hex')))continue;
  const points=[[x,y]];seen.add(k);for(let i=0;i<points.length;i++){const [a,b]=points[i];for(let yy=b-1;yy<=b+1;yy++)for(let xx=a-1;xx<=a+1;xx++){
   const n=yy*image.w+xx,q=pixel(image,xx,yy);if(xx<0||xx>=image.w||yy<0||yy>=image.h||seen.has(n)||!q||!skin.has(q.subarray(0,3).toString('hex')))continue;seen.add(n);points.push([xx,yy]);
  }}
  const maxY=Math.max(...points.map(p=>p[1])),cx=points.reduce((s,p)=>s+p[0],0)/points.length;
  skinParts.push({points,maxY,cx,score:points.length/(1+Math.abs(cx-source.head[0]))});
 }
 // Eye outlines can separate forehead, cheek and neck into distinct skin
 // components. New locomotion must mask all of them; picking only one makes
 // another face fragment look like a foreground limb and restores it later.
 const candidates=skinParts.filter(p=>p.points.length>=12&&p.maxY>source.head[1]-25&&Math.abs(p.cx-source.head[0])<22).sort((a,b)=>b.score-a.score);
 const faceMembers=new Set(source.name.startsWith('V3_')?candidates:candidates.slice(0,1));
 const face=source.name.startsWith('V3_')&&candidates.length?{points:candidates.flatMap(p=>p.points),maxY:Math.max(...candidates.map(p=>p.maxY))}:candidates[0];
 const seeds=new Set((face?.points||[]).filter(([x,y])=>region(x,y)).map(([x,y])=>y*image.w+x));
 const hairParts=[],hairSeen=new Set();
 for(let y=Math.max(0,source.cut-8);y<image.h;y++)for(let x=0;x<image.w;x++){
  const k=y*image.w+x,p=pixel(image,x,y);if(!region(x,y)||hairSeen.has(k)||!p||!hair.has(p.subarray(0,3).toString('hex')))continue;
  const points=[[x,y]];hairSeen.add(k);for(let n=0;n<points.length;n++){const [a,b]=points[n];for(let yy=b-1;yy<=b+1;yy++)for(let xx=a-1;xx<=a+1;xx++){const i=yy*image.w+xx,q=pixel(image,xx,yy);if(xx>=0&&xx<image.w&&yy>=0&&yy<image.h&&region(xx,yy)&&!hairSeen.has(i)&&q&&hair.has(q.subarray(0,3).toString('hex'))){hairSeen.add(i);points.push([xx,yy]);}}}
  hairParts.push({points,top:Math.max(...points.map(p=>p[1]))});
 }
 const scalp=hairParts.filter(p=>p.top>=source.head[1]-8).sort((a,b)=>b.points.length-a.points.length)[0];if(!scalp)throw Error('No source scalp');
 const hairLow=Math.min(...scalp.points.map(p=>p[1]));for(const [x,y]of scalp.points)seeds.add(y*image.w+x);
 const mask=new Set(),preserved=[],rows=new Map();
 for(const k of seeds){const x=k%image.w,y=Math.floor(k/image.w),row=rows.get(y)||[image.w,-1];row[0]=Math.min(row[0],x);row[1]=Math.max(row[1],x);rows.set(y,row);}
 // Fill the detected scalp/face silhouette, including eye holes and cool hair highlights.
 // This follows the real head instead of erasing a broad rectangle across raised arms.
 for(const [y,row]of rows)for(let yy=y-2;yy<=y+2;yy++)for(let xx=row[0]-2;xx<=row[1]+2;xx++){
  const q=pixel(image,xx,yy);if(xx>=0&&xx<image.w&&yy>=cut&&yy<image.h&&region(xx,yy)&&q)mask.add(yy*image.w+xx);
 }
 const keep=new Set();for(const part of skinParts)if(!faceMembers.has(part)&&(part.points.length>=20||part.points.some(p=>p[1]<cut-8)))for(const [x,y]of part.points){keep.add(y*image.w+x);for(let yy=y-1;yy<=y+1;yy++)for(let xx=x-1;xx<=x+1;xx++){const p=pixel(image,xx,yy);if(xx>=0&&xx<image.w&&yy>=0&&yy<image.h&&p&&edge.has(p.subarray(0,3).toString('hex')))keep.add(yy*image.w+xx);}}
 const cloth=new Set(['172a25','284235','3f5b42','64805a','273743','3c5362','607a85','93aaac']);
 const supportCloth=new Set([...cloth,'303940','4b555b','66716f','8a958a']);
 for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){const p=pixel(image,x,y),nearNeck=poseAware&&source.neck&&Math.hypot(x-source.neck[0],y-source.neck[1])<=10;if(p&&(y<hairLow&&cloth.has(p.subarray(0,3).toString('hex'))||nearNeck&&supportCloth.has(p.subarray(0,3).toString('hex'))))keep.add(y*image.w+x);}
 for(const hand of [source.left,source.right])for(let y=Math.floor(hand[1])-4;y<=Math.floor(hand[1])+4;y++)for(let x=Math.floor(hand[0])-5;x<=Math.floor(hand[0])+5;x++)if(x>=0&&x<image.w&&y>=0&&y<image.h)keep.add(y*image.w+x);
 // The left-profile punch touched the old generated face in one skin component.
 // Its measured fingertips must survive even though the historical hand box was low.
 // New generated locomotion has its own measured palms, never a historical
 // action's correction mask. Load that archived action fixture only for its lane.
 const protectedPalms=source.name.startsWith('V3_')?[]:require('./RaisedPalmProtection.cjs').raisedPalmProtection(source.name);
 for(const p of protectedPalms){const color=pixel(image,p.x,p.y);if(!color||color.toString('hex')!==p.rgba)throw Error('Original raised palm changed: '+source.name);keep.add(p.y*image.w+p.x);}
 for(const k of keep){const x=k%image.w,y=Math.floor(k/image.w),p=pixel(image,x,y);if(p)preserved.push({x,y,p:Buffer.from(p)});}
 for(const k of mask)put(image,k%image.w,Math.floor(k/image.w),Buffer.from([0,0,0,0]));
 let pose=null;
 if(poseAware){
  if(!source.neck||!donor.neck)throw Error('Pose-aware registration requires neck landmarks.');
  // Put preserved shoulders back before measuring support; never mistake a cleared
  // old face for the torso. Scan only below the authored neck, excluding hair above it.
  for(const p of preserved)put(image,p.x,p.y,p.p);
  const half=(donor.head[1]-donor.cut)*.5,headCenter=[source.head[0],source.head[1]-half];
  let seed=null,seedDistance=Infinity;for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++)if(pixel(image,x,y)){
   const distance=(x-source.waist[0])**2+(y-source.waist[1])**2;if(distance<seedDistance){seed=[x,y];seedDistance=distance;}
  }
  if(!seed)throw Error('No remaining torso');const body=[seed],bodySeen=new Set([seed[1]*image.w+seed[0]]);
  for(let n=0;n<body.length;n++){const [a,b]=body[n];for(let yy=b-1;yy<=b+1;yy++)for(let xx=a-1;xx<=a+1;xx++){const k=yy*image.w+xx;if(xx>=0&&xx<image.w&&yy>=0&&yy<image.h&&!bodySeen.has(k)&&pixel(image,xx,yy)){bodySeen.add(k);body.push([xx,yy]);}}}
  let support=null,supportDistance=Infinity;for(const [x,y]of body){const p=pixel(image,x,y);if(!supportCloth.has(p.subarray(0,3).toString('hex')))continue;const distance=(x-source.neck[0])**2+(y-source.neck[1])**2;if(distance<supportDistance&&distance<=14**2){support=[x,y];supportDistance=distance;}}
  if(!support)throw Error('No torso support for pose-aware neck '+source.name);
  const toward=[headCenter[0]-support[0],headCenter[1]-support[1]],length=Math.hypot(...toward)||1;
  let pivot=[Math.round(support[0]+toward[0]/length),Math.round(support[1]+toward[1]/length)],torsoSupport=support;
  if(poseOptions&&poseOptions.pivot){
   pivot=poseOptions.pivot.map(Math.round);
   if(pivot.length!==2||pivot.some(v=>!Number.isFinite(v)||v<0||v>=image.w))throw Error('Invalid explicit anatomical neck pivot.');
   let distance=Infinity;for(const point of body){const n=(point[0]-pivot[0])**2+(point[1]-pivot[1])**2;if(n<distance){distance=n;torsoSupport=point;}}
   if(distance>8)throw Error('Authored neck has no connected source-body support: '+source.name);
  }
  let referencePivot=null,referenceDistance=Infinity;for(let y=donor.cut;y<=donor.cut+3;y++)for(let x=Math.round(donor.neck[0])-8;x<=Math.round(donor.neck[0])+8;x++)if(pixel(approved,x,y)){
   const distance=(x-donor.neck[0])**2+(y-donor.neck[1])**2;if(distance<referenceDistance){referencePivot=[x,y];referenceDistance=distance;}
  }
  if(!referencePivot)throw Error('Approved head has no neck base');
  const from=Math.atan2(donor.head[1]-half-referencePivot[1],donor.head[0]-referencePivot[0]),to=Math.atan2(headCenter[1]-pivot[1],headCenter[0]-pivot[0]);
  let angle=(to-from)*180/Math.PI;angle=((angle+540)%360)-180;angle=Math.round(angle);
  if(poseOptions&&poseOptions.angleDegrees!==undefined){
   if(!Number.isFinite(poseOptions.angleDegrees)||Math.abs(poseOptions.angleDegrees)>45)throw Error('Invalid explicit anatomical head angle.');
   angle=Math.round(poseOptions.angleDegrees);
  }
  pose={angle,pivot,referencePivot,referenceHead:donor.head,referenceCut:donor.cut,cosMicros:Math.round(Math.cos(angle*Math.PI/180)*1000000),sinMicros:Math.round(Math.sin(angle*Math.PI/180)*1000000),torsoSupport};
 }
 const canonical=new Set();let l=image.w,r=-1,b=image.h,t=-1;
 if(pose){for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){
  const vx=x-pose.pivot[0],vy=y-pose.pivot[1],sx=Math.floor((pose.cosMicros*vx+pose.sinMicros*vy)/1000000+pose.referencePivot[0]+.5),sy=Math.floor((-pose.sinMicros*vx+pose.cosMicros*vy)/1000000+pose.referencePivot[1]+.5);
  const p=sy>=pose.referenceCut?pixel(approved,sx,sy):null;if(p){put(image,x,y,p);canonical.add(y*image.w+x);l=Math.min(l,x);r=Math.max(r,x);b=Math.min(b,y);t=Math.max(t,y);}
 }}else for(let y=donor.cut;y<approved.h;y++)for(let x=0;x<approved.w;x++){const p=pixel(approved,x,y);if(p){put(image,x+dx,y+dy,p);canonical.add((y+dy)*image.w+x+dx);}}
 for(const p of preserved)put(image,p.x,p.y,p.p);
 const foreground=preserved.filter(p=>canonical.has(p.y*image.w+p.x)).map(p=>({x:p.x,y:p.y}));
 const handPoint=(x,y)=>[source.left,source.right].some(h=>x>=Math.floor(h[0])-5&&x<=Math.floor(h[0])+5&&y>=Math.floor(h[1])-4&&y<=Math.floor(h[1])+4);
 // A smaller canonical scalp can leave an old ear/outline fleck outside its silhouette.
 // Remove only tiny detached residues inside the old head region, never a hand, new
 // canonical pixel, connected body pixel or large component (a broken limb must fail QA).
 const alphaSeen=new Set(),parts=[];for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){
  const k=y*image.w+x;if(alphaSeen.has(k)||!pixel(image,x,y))continue;const points=[[x,y]];alphaSeen.add(k);
  for(let n=0;n<points.length;n++){const [a,b]=points[n];for(let yy=b-1;yy<=b+1;yy++)for(let xx=a-1;xx<=a+1;xx++){const i=yy*image.w+xx;if(xx>=0&&xx<image.w&&yy>=0&&yy<image.h&&!alphaSeen.has(i)&&pixel(image,xx,yy)){alphaSeen.add(i);points.push([xx,yy]);}}}parts.push(points);
 }
 parts.sort((a,b)=>b.length-a.length);const removedResidualPixels=[];
 const residualLimit=poseAware?Math.min(48,Math.floor(canonical.size*.08)):16;
 for(const part of parts.slice(1))if(part.length<=residualLimit&&part.every(([x,y])=>region(x,y)&&!canonical.has(y*image.w+x)&&!handPoint(x,y))){for(const [x,y]of part){removedResidualPixels.push({x,y});put(image,x,y,Buffer.from([0,0,0,0]));}}
 return{dx,dy,cut,head:pose?[(l+r)/2,t]:[donor.head[0]+dx,donor.head[1]+dy],...(pose?{pose,canonicalBounds:[l,b,r-l+1,t-b+1],protectedBelow:Math.min(source.cut-8,b)}:{}),clearedHeadPixels:mask.size,preservedHandPixels:preserved.length,canonicalPixels:canonical.size,foreground,removedResidualPixels,detectedScalp:{left:Math.min(...scalp.points.map(p=>p[0])),right:Math.max(...scalp.points.map(p=>p[0])),top:scalp.top},faceRegion:face?{left:Math.min(...face.points.map(p=>p[0])),right:Math.max(...face.points.map(p=>p[0])),bottom:Math.min(...face.points.map(p=>p[1])),top:face.maxY}:null};
}
module.exports={registerActionHead};
