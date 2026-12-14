'use strict';
const fs=require('node:fs'),path=require('node:path');
const {decode,encode,blank,pixel,put,apng,hash,names}=require('./BuildPixelMotionAssets.cjs');
const {registerProfileHead}=require('./MotionHeadRegistration.cjs');
const {removeDistantMotionIslands}=require('./MotionIslandRegistration.cjs');
const {registerRunningHead}=require('./MotionPostureRegistration.cjs');
const root=path.resolve(__dirname,'../..'),dir='ArtDirection/candidates/Phase2Motion_v002';
const groundArg=process.argv.find(a=>a.startsWith('--profile-grounding=')),groundFolder=groundArg?.slice('--profile-grounding='.length);
if(groundFolder&&fs.existsSync(groundFolder))throw Error('Fresh grounding candidate folder required.');
const out=groundFolder?groundFolder+'/Frames':'Assets/Game/Art/Phase2PixelMotion/MotionFrames',review=groundFolder?groundFolder+'/review':'ArtDirection/review/Phase2Motion_v002/final';
const base=names.map(name=>{const p='Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_'+name+'.png';return{name,path:p,sha256:hash(path.join(root,p)),image:decode(path.join(root,p))};});
const runningSources=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')).sources;
const runningAnchors=JSON.parse(fs.readFileSync('Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/anchors.json')).entries;
const priorMotion=JSON.parse(fs.readFileSync(dir+'/motion_frames.json'));
const palette=[...new Set(base.flatMap(({image})=>{const colours=[];for(let i=0;i<image.rgba.length;i+=4)if(image.rgba[i+3])colours.push(image.rgba.subarray(i,i+3).toString('hex'));return colours;}))].map(h=>Buffer.from(h,'hex'));
function save(relative,bytes){const p=path.join(root,relative);if(fs.existsSync(p)){
  if(fs.readFileSync(p).equals(bytes))return;
  if(!process.argv.includes('--revise')||!(relative.startsWith(out+'/')||relative.startsWith(review+'/')||relative===dir+'/motion_frames.json'))throw Error('Refusing overwrite '+relative);
  const archive=path.join(root,dir,'normalized_pass01',relative.replaceAll('/','__'));fs.mkdirSync(path.dirname(archive),{recursive:true});if(!fs.existsSync(archive))fs.copyFileSync(p,archive);
}fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,bytes);}
function quantize(p){let best=palette[0],distance=Infinity;for(const c of palette){const r=p[0]-c[0],g=p[1]-c[1],b=p[2]-c[2],n=r*r*.2126+g*g*.7152+b*b*.0722;if(n<distance){distance=n;best=c;}}return Buffer.from([...best,255]);}
function bounds(image,x0=0,y0=0,x1=image.w,y1=image.h){let minX=x1,minY=y1,maxX=-1,maxY=-1;
  for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){const p=pixel(image,x,y);if(p&&p[3]>=128){minX=Math.min(minX,x);minY=Math.min(minY,y);maxX=Math.max(maxX,x);maxY=Math.max(maxY,y);}}
  if(maxX<0)throw Error('Empty frame');return{minX,minY,maxX,maxY,w:maxX-minX+1,h:maxY-minY+1};}
function median(a){const n=[...a].sort((x,y)=>x-y);return n[Math.floor(n.length/2)];}
function bodyCell(image,cell){
 const seen=new Set(),parts=[];
 for(let y=cell.y0;y<cell.y1;y++)for(let x=cell.x0;x<cell.x1;x++){
  const k=y*image.w+x,p=pixel(image,x,y);if(seen.has(k)||!p||p[3]<128)continue;
  const points=[[x,y]];seen.add(k);for(let i=0;i<points.length;i++){const [a,b]=points[i];for(let yy=Math.max(cell.y0,b-1);yy<=Math.min(cell.y1-1,b+1);yy++)for(let xx=Math.max(cell.x0,a-1);xx<=Math.min(cell.x1-1,a+1);xx++){const n=yy*image.w+xx,q=pixel(image,xx,yy);if(!seen.has(n)&&q&&q[3]>=128){seen.add(n);points.push([xx,yy]);}}}parts.push(points);
 }
 parts.sort((a,b)=>b.length-a.length);if(!parts[0])throw Error('No profile body');const points=parts[0],xs=points.map(p=>p[0]),ys=points.map(p=>p[1]);
 const minX=Math.min(...xs),maxX=Math.max(...xs),minY=Math.min(...ys),maxY=Math.max(...ys);
 return{b:{minX,maxX,minY,maxY,w:maxX-minX+1,h:maxY-minY+1},mask:new Set(points.map(([x,y])=>y*image.w+x)),removed:parts.slice(1).map(p=>({pixels:p.length,bottom:Math.min(...p.map(p=>p[1])),top:Math.max(...p.map(p=>p[1]))}))};
}
function hip(image,b){const centres=[];for(let y=Math.round(b.minY+b.h*.43)-2;y<=Math.round(b.minY+b.h*.43)+2;y++){
  const runs=[];let start=-1;for(let x=b.minX;x<=b.maxX+1;x++){const p=x<=b.maxX?pixel(image,x,y):null;if(p&&p[3]>=128){if(start<0)start=x;}else if(start>=0){runs.push({x:(x-1+start)/2,w:x-start});start=-1;}}
  runs.sort((a,c)=>c.w-a.w);if(runs.length)centres.push(runs[0].x);
}return centres.length?median(centres):(b.minX+b.maxX)/2;}
function framePath(g,d,f){return out+'/'+g+'_'+names[d]+'_'+f+'.png';}
const frames=[],clips=[];
function record(g,d,images,details){
  // Raw generated sheets can contain faint isolated marks which thresholding makes opaque.
  // Discard only tiny components far outside the registered body, retaining toes/cloth nearby.
  images.forEach((image,i)=>{const removed=removeDistantMotionIslands(image);if(removed.length)details[i].removedDistantIslands=removed;});
  images.forEach((image,i)=>{const p=framePath(g,d,i);save(p,encode(image));frames.push({gait:g,direction:d,frame:i,path:p,sha256:hash(path.join(root,p)),...details[i]});});
  save(review+'/'+g+'_'+names[d]+'.png',apng(images,g==='Idle'?5:g==='Walk'?10:14));
  const contact=blank(1280,640);images.forEach((image,i)=>{for(let y=0;y<160;y++)for(let x=0;x<160;x++){const p=pixel(image,x,y);if(p)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(contact,(i%4)*320+x*2+xx,(1-Math.floor(i/4))*320+y*2+yy,p);}});
  save(review+'/'+g+'_'+names[d]+'_contact.png',encode(contact));
  clips.push({gait:g,direction:d,frames:images.map((_,i)=>framePath(g,d,i)),preview:review+'/'+g+'_'+names[d]+'.png'});
}
for(let d=0;d<8;d++){
  const images=[],details=[];
  for(let f=0;f<8;f++){const image=blank(160,160),dy=[0,0,1,1,2,1,1,0][f];
    for(let y=0;y<128;y++)for(let x=0;x<96;x++){const p=pixel(base[d].image,x,y);if(p)put(image,x+32,y+16+(y>=75?dy:0),p);}
    // Extend the chest boundary rather than opening a seam under the breathing region.
    for(let y=75;y<75+dy;y++)for(let x=0;x<96;x++)put(image,x+32,y+16,pixel(base[d].image,x,75));
    images.push(image);details.push({source:base[d].path,headShiftX:32,headShiftY:16+dy,flight:0});
  }record('Idle',d,images,details);
}
const jobs=[['Walk','Walk_A_corrected_source.png',0],['Walk','Walk_B_source.png',4],['Run','Run_A_source.png',0],['Run','Run_B_source.png',4]];
for(const [gait,file,first]of jobs){const sourcePath=dir+'/'+file,sheet=decode(path.join(root,sourcePath));
 for(let row=0;row<4;row++){
  const direction=first+row,cells=[];
  for(let f=0;f<8;f++){
    const x0=Math.round(sheet.w*f/8),x1=Math.round(sheet.w*(f+1)/8),y0=Math.round(sheet.h*(3-row)/4),y1=Math.round(sheet.h*(4-row)/4);
    const original=bounds(sheet,x0,y0,x1,y1),body=gait==='Walk'&&(direction===2||direction===6)?bodyCell(sheet,{x0,x1,y0,y1}):null,b=body?body.b:original;
    cells.push({b,hip:hip(sheet,b),cell:{x0,x1,y0,y1},body,original});
  }
  const scale=116/Math.max(...cells.map(c=>c.b.h));
  const normalized=cells.map(({b,hip,body})=>{
    const image=blank(160,160);
    for(let y=20;y<148;y++)for(let x=3;x<157;x++){
      const sx=Math.floor((x+.5-80)/scale+hip),sy=b.minY+Math.floor((y+.5-20)/scale);
      if(sx<b.minX||sx>b.maxX||sy>b.maxY)continue;
      const p=pixel(sheet,sx,sy);if(p&&p[3]>=128&&(!body||body.mask.has(sy*sheet.w+sx)))put(image,x,y,quantize(p));
    }return image;
  });
  const originalHead=bounds(base[direction].image,0,92,96,128);
  const measurements=normalized.map(image=>{const b=bounds(image),head=bounds(image,0,Math.max(0,b.maxY-27),160,160);return{top:b.maxY,centre:(head.minX+head.maxX)/2};});
  const medianHead=median(measurements.map(m=>m.centre)),medianTop=median(measurements.map(m=>m.top));
  const details=[];
  normalized.forEach((image,f)=>{
    if(gait==='Run'){
      const flight=f===3||f===7?2:0;let posed=image;
      if(flight){posed=blank(160,160);for(let y=0;y<158;y++)for(let x=0;x<160;x++)put(posed,x,y+flight,pixel(image,x,y));}
      const source=runningSources.find(s=>s.name==='Run_'+names[direction]+'_'+f),donor=runningAnchors.find(s=>s.direction===direction);
      if(!source||!donor)throw Error('Existing anatomical running source/reference required.');
      const registration=registerRunningHead(posed,source,decode(donor.path),donor),old=priorMotion.frames.find(e=>e.gait==='Run'&&e.direction===direction&&e.frame===f);
      normalized[f]=posed;
      details.push({source:sourcePath,sourceRow:row,sourceCell:f,rowScale:scale,headShiftX:old.headShiftX,headShiftY:old.headShiftY,flight,hipSourceX:cells[f].hip,headRegistration:{method:'Anatomical head on running neck; legacy shifts retained as history only',donor:donor.path,...registration}});
      return;
    }
    const top=Math.max(medianTop-2,Math.min(medianTop+2,measurements[f].top));
    const centre=Math.max(medianHead-1,Math.min(medianHead+1,measurements[f].centre));
    const dx=Math.round(centre-(originalHead.minX+originalHead.maxX)/2);let dy=top-originalHead.maxY;
    // Lock face/hair/neck to the actual approved pixels, not to AI's per-frame redraw.
    if(gait==='Run'&&direction===6)dy=registerProfileHead(image,base[direction].image,dx).dy;
    else {
      for(let y=dy+84;y<160;y++)for(let x=0;x<160;x++)image.rgba.fill(0,((159-y)*160+x)*4,((159-y)*160+x)*4+4);
      for(let y=84;y<128;y++)for(let x=0;x<96;x++)put(image,x+dx,y+dy,pixel(base[direction].image,x,y));
    }
    const flight=gait==='Run'&&(f===3||f===7)?2:0;
    if(flight){const elevated=blank(160,160);for(let y=0;y<158;y++)for(let x=0;x<160;x++)put(elevated,x,y+flight,pixel(image,x,y));normalized[f]=elevated;}
    details.push({source:sourcePath,sourceRow:row,sourceCell:f,rowScale:scale,headShiftX:dx,headShiftY:dy+flight,flight,hipSourceX:cells[f].hip,...(cells[f].body?{profileGrounding:{originalBounds:cells[f].original,bodyBounds:cells[f].b,removed:cells[f].body.removed}}:{})});
  });
  record(gait,direction,normalized,details);
 }
}
const metadata={version:2,width:160,height:160,pivot:[80,20],bodyHeight:116,paletteSource:'ART_DIRECTION.md unchanged palette',sourceIdentity:'approved-v001',method:'imagegen poses registered in a shared canvas; exact approved head pixels; source-pixel breathing',
  sourceSprites:base.map(({image,...b})=>b),clips,frames};
save(groundFolder?groundFolder+'/motion_frames.json':dir+'/motion_frames.json',Buffer.from(JSON.stringify(metadata,null,2)+'\n'));
console.log(JSON.stringify({clips:clips.length,frames:frames.length,canvas:[160,160],sourceSpritesUnchanged:base.every(b=>hash(path.join(root,b.path))===b.sha256)}));
