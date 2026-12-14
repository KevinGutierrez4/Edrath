// Reads immutable PNGs; writes anchor metadata only. Never repaints or reslices art.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,pixel,blank,put}=require('./BuildPixelMotionAssets.cjs'),{parts}=require('./AuditHandPixels.cjs');
const {registeredActionPalms}=require('./ActionPalmOverrides.cjs');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const views=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'];
const poses=JSON.parse(fs.readFileSync('Assets/Game/Art/Phase3Weapons_v001/poses.json'));
const calibrated=JSON.parse(fs.readFileSync(['Docs/Verification/WeaponGrips/authoring-v8.json','Docs/Verification/WeaponGrips/authoring-v7.json','Docs/Verification/WeaponGrips/authoring-v6.json','Docs/Verification/WeaponGrips/authoring-v5.json','Docs/Verification/WeaponGrips/authoring-v4.json','Docs/Verification/WeaponGrips/authoring-v3.json'].find(p=>fs.existsSync(p))));
const poseMap=new Map(poses.frames.map(f=>[f.path,f]));
function hand(component){const low=component.minY,points=component.pixels.filter(p=>p[1]<=low+4);const cx=points.reduce((s,p)=>s+p[0],0)/points.length,cy=points.reduce((s,p)=>s+p[1],0)/points.length;return points.reduce((a,b)=>(b[0]-cx)**2+(b[1]-cy)**2<(a[0]-cx)**2+(a[1]-cy)**2?b:a).map(n=>n+.5);}
const frames=[];
for(const folder of ['Assets/Game/Art/Phase2PixelMotion/MotionFrames','Assets/Game/Art/Phase2Actions_v003/Frames','Assets/Game/Art/Phase3Weapons_v001/Poses'])for(const file of fs.readdirSync(folder).filter(f=>f.endsWith('.png'))){
 const source=folder+'/'+file,img=decode(source),name=path.basename(file,'.png'),direction=views.findIndex(v=>name.includes('_'+v+'_'));if(direction<0)throw Error(name);
 const retained=calibrated.frames.find(f=>f.path===source);if(retained){if(retained.sha256!==sha(source))throw Error('Source changed; projected palm review required: '+source);frames.push(registeredActionPalms(retained));continue;}
 let top=0;for(let y=0;y<img.h;y++)for(let x=0;x<img.w;x++)if(pixel(img,x,y))top=Math.max(top,y);
 const entry=poseMap.get(source),head=entry?entry.head:[img.w/2,top],cut=Math.max(20,Math.min(img.h,Math.round(head[1]-30)));
 let candidates=parts(img,cut).filter(p=>p.minY<head[1]-45&&p.pixels.length>=8);
 if(!candidates.length)candidates=parts(img,img.h);
 if(!candidates.length)throw Error('No hand skin '+source);
 let left,right;const near=candidates[0];
 if(direction===2||direction===6){const far=candidates.find(p=>p!==near&&Math.abs((p.minX+p.maxX-near.minX-near.maxX)/2)>8)||near;left=direction===2?near:far;right=direction===6?near:far;}
 else{const lo=candidates.filter(p=>(p.minX+p.maxX)/2<img.w/2).sort((a,b)=>b.pixels.length-a.pixels.length)[0]||near,hi=candidates.filter(p=>(p.minX+p.maxX)/2>=img.w/2).sort((a,b)=>b.pixels.length-a.pixels.length)[0]||near;const rear=direction>=3&&direction<=5;right=rear?hi:lo;left=rear?lo:hi;}
 const l=hand(left),r=hand(right);frames.push(registeredActionPalms({name,path:source,sha256:sha(source),direction,left:l,right:r,embedded:!!entry}));
}
const bindings=[];
for(const [kind,y] of [['Staff',52],['Axe',45],['Rapier',29],['Bow',64]])for(let d=0;d<8;d++){
 const source=`Assets/Game/Art/Phase3Weapons_v001/Equipment/${kind}_${d}.png`,img=decode(source),runs=[];let start=-1;
 for(let x=0;x<=img.w;x++){if(x<img.w&&pixel(img,x,y)){if(start<0)start=x;}else if(start>=0){runs.push({x:(start+x-1)/2+.5,width:x-start});start=-1;}}
 runs.sort((a,b)=>b.width-a.width);if(!runs.length)throw Error('No handle at '+source+' y='+y);
 const leftHand=kind==='Bow'?[true,true,false,false,false,true,true,false][d]:kind==='Rapier'?[false,false,true,true,false,false,false,true][d]:[false,false,true,true,true,false,false,true][d];
 bindings.push({kind,direction:d,path:source,sha256:sha(source),grip:[runs[0].x,y+.5],angle:kind==='Rapier'?(d===2?90:d===6?-90:0):0,mirror:kind==='Bow'&&d>=5,hand:leftHand?'Left':'Right',scale:1});
}
for(let n=0;n<32;n++){if(bindings[n].path!==calibrated.bindings[n].path||bindings[n].sha256!==calibrated.bindings[n].sha256)throw Error('Weapon equipment changed; calibration review required.');bindings[n]=calibrated.bindings[n];}
const out=process.argv.find(a=>a.startsWith('--out='))?.slice(6)||'Docs/Verification/WeaponGrips/authoring-v4.json';if(fs.existsSync(out))throw Error('Preserve existing authoring');fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify({version:4,method:'Reviewed raised action palms exclude the posed canonical head and follow distal hand skin; existing calibrated32 weapon bindings preserved; no texture/animation writes',frames,bindings},null,2)+'\n');console.log(JSON.stringify({out,frames:frames.length,bindings:bindings.length}));
