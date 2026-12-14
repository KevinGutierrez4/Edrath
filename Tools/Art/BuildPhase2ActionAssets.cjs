'use strict';
// Deterministic import/registration of separately generated action sheets.
// Source sheets and v002 frames are never overwritten.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const {decode,encode,blank,pixel,put,apng,names}=require('./BuildPixelMotionAssets.cjs');
const {registerActionHead}=require('./ActionHeadPixels.cjs');
const {restoreAnatomicalForeground}=require('./AnatomicalForegroundRegistration.cjs');
const root=path.resolve(__dirname,'../..');
const candidate='ArtDirection/candidates/Phase2Actions_v003';
const anatomic=process.argv.includes('--anatomic-head-registration'),posed=anatomic||process.argv.includes('--pose-aware-head-registration'),heads=posed||process.argv.includes('--candidate-head-registration'),pass2=heads||process.argv.includes('--candidate-pass2');
const requestedHeadVersion=process.argv.find(a=>a.startsWith('--head-version='))?.slice(15);
if(requestedHeadVersion&&!/^[a-zA-Z0-9_-]+$/.test(requestedHeadVersion))throw Error('Safe fresh head registration folder required.');
const headVersion=requestedHeadVersion||(anatomic?'registered_heads_anatomic_v002':posed?'registered_heads_pose_v001':'registered_heads_v005');
const output=heads?candidate+'/'+headVersion+'/Frames':pass2?candidate+'/registration_pass2/Frames':'Assets/Game/Art/Phase2Actions_v003/Frames';
const review=heads?candidate+'/'+headVersion+'/review':pass2?candidate+'/registration_pass2/review':'ArtDirection/review/Phase2Actions_v003';
const appearance=heads?JSON.parse(fs.readFileSync(path.join(root,'Assets/Game/Art/ModularAppearance_v001/parts.json'))):null;
const anatomicalAnchors=anatomic?JSON.parse(fs.readFileSync(path.join(root,'Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/anchors.json'))).entries:null;
const actions=['Attack','Dodge','Hurt','Death'];
const sha=file=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,file))).digest('hex');
const palette=[...new Set(fs.readFileSync(path.join(root,'ART_DIRECTION.md'),'utf8').match(/#[0-9a-f]{6}/gi).map(v=>v.slice(1).toLowerCase()))].map(v=>Buffer.from(v,'hex'));
if(palette.length!==32)throw Error('The approved 32-colour palette is required.');
const sources=actions.map(action=>({action,path:`${candidate}/${action}_source.png`,prompt:`${candidate}/${action==='Attack'?'Attack_prompt_actual':action+'_prompt'}.txt`}));
function save(relative,data){const file=path.join(root,relative);fs.mkdirSync(path.dirname(file),{recursive:true});if(fs.existsSync(file)){if(!fs.readFileSync(file).equals(data))throw Error('Refusing overwrite: '+relative);return;}fs.writeFileSync(file,data);}
function nearest(p){let best=palette[0],score=Infinity;for(const c of palette){const d=(p[0]-c[0])**2+(p[1]-c[1])**2+(p[2]-c[2])**2;if(d<score){score=d;best=c;}}return{colour:Buffer.from([...best,255]),distance:Math.sqrt(score)};}
function largestCell(sheet,row,col){
 const x0=Math.round(col*sheet.w/8),x1=Math.round((col+1)*sheet.w/8),y0=Math.round((7-row)*sheet.h/8),y1=Math.round((8-row)*sheet.h/8),w=x1-x0,h=y1-y0;
 const mask=new Uint8Array(w*h),seen=new Uint8Array(w*h),colours=Array(w*h);
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){const p=pixel(sheet,x0+x,y0+y);if(!p||p[3]<128)continue;const q=nearest(p);if(q.distance>75)continue;mask[y*w+x]=1;colours[y*w+x]=q.colour;}
 let largest=[];
 for(let start=0;start<mask.length;start++)if(mask[start]&&!seen[start]){
  const queue=[start];seen[start]=1;
  for(let i=0;i<queue.length;i++){const k=queue[i],x=k%w,y=Math.floor(k/w);for(let yy=-1;yy<=1;yy++)for(let xx=-1;xx<=1;xx++){const ax=x+xx,ay=y+yy,n=ay*w+ax;if(ax>=0&&ax<w&&ay>=0&&ay<h&&mask[n]&&!seen[n]){seen[n]=1;queue.push(n);}}}
  if(queue.length>largest.length)largest=queue;
 }
 if(largest.length<150)throw Error('Missing full-body pose '+row+','+col);
 const image=blank(w,h);let minX=w,minY=h,maxX=-1,maxY=-1;
 for(const k of largest){const x=k%w,y=Math.floor(k/w);put(image,x,y,colours[k]);minX=Math.min(minX,x);maxX=Math.max(maxX,x);minY=Math.min(minY,y);maxY=Math.max(maxY,y);}
 return{image,bounds:{minX,minY,maxX,maxY,width:maxX-minX+1,height:maxY-minY+1},pixels:largest.length};
}
function extractColumn(sheet,col){
 const x0=Math.round(col*sheet.w/8),x1=Math.round((col+1)*sheet.w/8),w=x1-x0,h=sheet.h;
 const colours=Array(w*h),seen=new Uint8Array(w*h),parts=[];
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){const p=pixel(sheet,x0+x,y);if(!p||p[3]<128)continue;const q=nearest(p);if(q.distance<=75)colours[y*w+x]=q.colour;}
 for(let start=0;start<colours.length;start++)if(colours[start]&&!seen[start]){
  const queue=[start];seen[start]=1;
  for(let i=0;i<queue.length;i++){const k=queue[i],x=k%w,y=Math.floor(k/w);for(let yy=-1;yy<=1;yy++)for(let xx=-1;xx<=1;xx++){const ax=x+xx,ay=y+yy,n=ay*w+ax;if(ax>=0&&ax<w&&ay>=0&&ay<h&&colours[n]&&!seen[n]){seen[n]=1;queue.push(n);}}}
  if(queue.length>=150)parts.push(queue);
 }
 const bodies=parts.sort((a,b)=>b.length-a.length).slice(0,8).map(part=>{
  let minX=w,minY=h,maxX=-1,maxY=-1;for(const k of part){const x=k%w,y=Math.floor(k/w);minX=Math.min(minX,x);maxX=Math.max(maxX,x);minY=Math.min(minY,y);maxY=Math.max(maxY,y);}
  const image=blank(w,maxY-minY+1);for(const k of part){const x=k%w,y=Math.floor(k/w);put(image,x,y-minY,colours[k]);}
  return{image,bounds:{minX,minY:0,maxX,maxY:maxY-minY,width:maxX-minX+1,height:maxY-minY+1},sourceBounds:{minX:x0+minX,minY,maxX:x0+maxX,maxY},pixels:part.length,center:(minY+maxY)/2};
 }).sort((a,b)=>b.center-a.center);
 if(bodies.length!==8)throw Error('Expected eight separate complete silhouettes in column '+col+'; got '+bodies.length);
 return bodies;
}
const frames=[],clips=[];
for(const source of sources){
 const sheet=decode(path.join(root,source.path));if(sheet.w<800||sheet.h<800)throw Error('Action sheet resolution is too small.');
 const columns=pass2?Array.from({length:8},(_,col)=>extractColumn(sheet,col)):null;
 for(let direction=0;direction<8;direction++){
  const cells=Array.from({length:8},(_,f)=>columns?columns[f][direction]:largestCell(sheet,direction,f));
  let scale=116/cells[0].bounds.height;
  scale=Math.min(scale,150/Math.max(...cells.map(c=>c.bounds.width)));
  const images=cells.map(({image,bounds:b})=>{
   const out=blank(160,160),cx=(b.minX+b.maxX)/2;
   for(let y=20;y<158;y++)for(let x=2;x<158;x++){
    const sx=Math.floor((x+.5-80)/scale+cx),sy=b.minY+Math.floor((y+.5-20)/scale);
    if(sx>=b.minX&&sx<=b.maxX&&sy<=b.maxY)put(out,x,y,pixel(image,sx,sy));
   }
   return out;
  });
  const approved=decode(path.join(root,`Assets/Game/Art/Phase2PixelMotion/MotionFrames/Idle_${names[direction]}_0.png`));
  images[0]=approved;
  if(source.action==='Death')images[7]={w:160,h:160,rgba:Buffer.from(images[6].rgba)};
  else images[7]={w:160,h:160,rgba:Buffer.from(approved.rgba)};
  const registrations={};
  if(heads&&(anatomic||source.action!=='Death'))for(let f=1;f<(anatomic&&source.action==='Death'?8:7);f++){
   const name=source.action+'_'+names[direction]+'_'+f,registered=appearance.sources.find(s=>s.name===name),donor=anatomic?anatomicalAnchors.find(s=>s.direction===direction):appearance.sources.find(s=>s.name==='Idle_'+names[direction]+'_0');
   if(!registered||!donor)throw Error('Missing head registration '+name);
   registrations[f]=registerActionHead(images[f],registered.actionHeadRegistrationOriginal||registered,anatomic?decode(path.join(root,donor.path)):approved,donor,posed);
   if(anatomic){const repair=restoreAnatomicalForeground(images[f],name,registrations[f]);if(repair)registrations[f].anatomicalForeground=repair;}
  }
  const files=[];
  for(let frame=0;frame<8;frame++){
   const file=`${output}/${source.action}_${names[direction]}_${frame}.png`;
   save(file,encode(images[frame]));files.push(file);
   frames.push({action:source.action,direction,view:names[direction],frame,path:file,sha256:sha(file),source:source.path,sourceRow:direction,sourceColumn:frame,sourceBounds:cells[frame].sourceBounds,scale,neutralApprovedPixels:frame===0||(frame===7&&source.action!=='Death'),...(registrations[frame]?{approvedHeadRegistration:registrations[frame]}:{})});
  }
  save(`${review}/${source.action}_${names[direction]}.png`,apng(images,source.action==='Death'?10:source.action==='Dodge'?24:source.action==='Hurt'?24:16));
  clips.push({action:source.action,direction,frames:files});
 }
}
const metadata={version:3,tool:'image_gen.imagegen built-in',status:'candidate',approval:'Generation authorized; no automatic human art approval claimed.',
 paletteSource:'ART_DIRECTION.md',paletteSha256:sha('ART_DIRECTION.md'),anchor:'ArtDirection/anchors/Protagonist_v001_pixel_anchor.png',anchorSha256:sha('ArtDirection/anchors/Protagonist_v001_pixel_anchor.png'),
 width:160,height:160,pivot:[80,20],framesPerClip:8,actions,directions:names,
 sources:sources.map(s=>({...s,sha256:sha(s.path),promptSha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,s.prompt),'utf8').trim()).digest('hex'),promptNormalization:'trim before invocation'})),
 method:pass2?'Adaptive complete silhouettes: eight largest components per column sorted by vertical position; no fixed row crop; hard alpha and approved palette, common row scale and baseline. Neutral copies v002; Death holds its full final pose.':'Exact 8x8 slicing; largest connected component removes stray generation pixels; hard alpha; nearest approved colour; common row scale and foot baseline. First and neutral-return frames copy approved v002 pixels. Death holds its final pose. Source sheets, originals and v002 remain intact.',clips,frames};
save(`${candidate}/${heads?headVersion+'/':pass2?'registration_pass2/':''}action_frames.json`,Buffer.from(JSON.stringify(metadata,null,2)+'\n'));
console.log(JSON.stringify({actions:actions.length,clips:clips.length,frames:frames.length,canvas:[160,160],metadata:`${candidate}/${heads?headVersion+'/':pass2?'registration_pass2/':''}action_frames.json`}));
