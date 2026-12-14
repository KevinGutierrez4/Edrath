'use strict';
// Offline view authoring for the existing equipment, not a screen-space rotation at runtime.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
const out='Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign/BowCarryProjection01';if(fs.existsSync(out))throw Error('Keep prior projection evidence');fs.mkdirSync(out+'/Frames',{recursive:true});
const source='Assets/Game/Art/Phase3Weapons_v001/Equipment/Bow_0.png',im=decode(source),grip=[41,64.5],pitch=20*Math.PI/180,yaw=25*Math.PI/180;
const axis=[Math.sin(yaw),0,Math.cos(yaw)],width=[Math.cos(yaw),0,-Math.sin(yaw)],rows=[],review=blank(1024,96);
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
for(let d=0;d<8;d++){
 const theta=d*Math.PI/4,project=v=>[-v[0]*Math.cos(theta)-v[2]*Math.sin(theta),v[1]*Math.cos(pitch)-(-v[0]*Math.sin(theta)+v[2]*Math.cos(theta))*Math.sin(pitch)];
 const a=project(axis),u=project(width),det=u[0]*a[1]-a[0]*u[1];if(Math.abs(det)<.3)throw Error('Horizontal plane projection collapsed');
 const image=blank(128,96),binding=[64,48];let opaque=0,bounds=[128,96,0,0];
 for(let y=0;y<96;y++)for(let x=0;x<128;x++){
  const dx=x+.5-binding[0],dy=y+.5-binding[1],sx=(dx*a[1]-a[0]*dy)/det+grip[0],sy=(u[0]*dy-dx*u[1])/det+grip[1],p=pixel(im,Math.floor(sx),Math.floor(sy));
  if(p){put(image,x,y,p);put(review,d*128+x,y,p);opaque++;bounds=[Math.min(bounds[0],x),Math.min(bounds[1],y),Math.max(bounds[2],x),Math.max(bounds[3],y)];}
 }
 if(opaque<90||bounds[0]===0||bounds[1]===0||bounds[2]===127||bounds[3]===95)throw Error('Clipped or empty projected equipment');
 const file=out+'/Frames/BowHorizontal_'+names[d]+'.png';fs.writeFileSync(file,encode(image),{flag:'wx'});
 const handDepth=-.24*Math.sin(theta)+.20*Math.cos(theta);
 rows.push({path:file,sha256:sha(file),direction:d,grip:binding,pivot:[64,48],ppu:64,source,sourceSha256:sha(source),sourceGrip:grip,axis,width,projectedAxis:a,projectedWidth:u,det,pitchDegrees:20,yawDegrees:25,anatomicalHand:'Right',sortOffset:handDepth>=0?12:-2,opaque,bounds});
}
fs.writeFileSync(out+'/review.png',encode(review),{flag:'wx'});fs.writeFileSync(out+'/projection.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate',scope:'Eight fixed directional projections of existing bow in horizontal character-local world plane, central riser at grip. No body pixels or animations changed; no runtime activation.',frames:rows},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,views:8,worldAxisVerticalComponent:axis[1],worldWidthVerticalComponent:width[1]}));
