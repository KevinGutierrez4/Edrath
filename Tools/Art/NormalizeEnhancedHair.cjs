// Candidate normalization in the existing editable sprite pipeline; no shipped pieces overwritten.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put}=require('./BuildPixelMotionAssets.cjs');
const {hairColumnRows}=require('./HairSheetRows.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh output required.');fs.mkdirSync(out,{recursive:true});
const raw='ArtDirection/candidates/VisualAuditEnhancement_v002/Hair_source_02.png',sheet=decode(raw),library=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const adaptive=process.argv.includes('--adaptive-rows'),columnRows=new Map();
const colors=['11151d','2a2324','45352d','674b38','916c49'].map(h=>Buffer.from(h,'hex')),quantCache=new Map(),rows=[];
function quant(p){const key=p.subarray(0,3).toString('hex');if(!quantCache.has(key)){let best=colors[0],score=Infinity;for(const c of colors){const d=(p[0]-c[0])**2+(p[1]-c[1])**2+(p[2]-c[2])**2;if(d<score){score=d;best=c;}}quantCache.set(key,Buffer.from([...best,255]));}return quantCache.get(key);}
const review=blank(1024,576);for(let y=0;y<review.h;y++)for(let x=0;x<review.w;x++){const v=(Math.floor(x/8)+Math.floor(y/8))%2?92:108;put(review,x,y,Buffer.from([v,v+5,v+8,255]));}
for(const part of library.pieces.filter(p=>p.kind==='Hair')){
 const row=part.variant-1,d=part.direction,x0=Math.round(d*sheet.w/8),x1=Math.round((d+1)*sheet.w/8),y0=Math.round((5-row)*sheet.h/6),y1=Math.round((6-row)*sheet.h/6);
 const components=[],seen=new Set();for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){
  const k=y*sheet.w+x;if(seen.has(k)||pixel(sheet,x,y)?.[3]<128||!pixel(sheet,x,y))continue;const points=[[x,y]];seen.add(k);
  for(let n=0;n<points.length;n++){const [a,b]=points[n];for(let yy=Math.max(y0,b-1);yy<=Math.min(y1-1,b+1);yy++)for(let xx=Math.max(x0,a-1);xx<=Math.min(x1-1,a+1);xx++){const i=yy*sheet.w+xx,p=pixel(sheet,xx,yy);if(!seen.has(i)&&p&&p[3]>=128){seen.add(i);points.push([xx,yy]);}}}components.push(points);
 }
 components.sort((a,b)=>b.length-a.length);
 if(adaptive&&!columnRows.has(d))columnRows.set(d,hairColumnRows(sheet,d));
 const main=adaptive?columnRows.get(d).heads[row].points:components[0];if(!main)throw Error('Empty cell');const mask=new Set(main.map(([x,y])=>y*sheet.w+x));
 let l=Math.min(...main.map(p=>p[0])),r=Math.max(...main.map(p=>p[0])),b=Math.min(...main.map(p=>p[1])),t=Math.max(...main.map(p=>p[1]));
 if(r<l)throw Error('Empty hair cell '+row+','+d);const im=blank(64,96),target=part.bounds;
 for(let y=0;y<target.h;y++)for(let x=0;x<target.w;x++){
  const cx=l+(x+.5)*(r-l+1)/target.w,cy=b+(y+.5)*(t-b+1)/target.h;
  let sample=null,best=Infinity;
  // Keep coverage of thin connections while copying a real source color. This avoids
  // a downsampled ponytail detaching because its one-pixel bridge falls between samples.
  for(let yy=Math.floor(b+y*(t-b+1)/target.h);yy<Math.ceil(b+(y+1)*(t-b+1)/target.h);yy++)for(let xx=Math.floor(l+x*(r-l+1)/target.w);xx<Math.ceil(l+(x+1)*(r-l+1)/target.w);xx++){
   if(!mask.has(yy*sheet.w+xx))continue;const distance=(xx+.5-cx)**2+(yy+.5-cy)**2;if(distance<best){best=distance;sample=pixel(sheet,xx,yy);}
  }
  if(sample)put(im,target.x+x,target.y+y,quant(sample));
 }
 const file=out+'/'+path.basename(part.path);fs.writeFileSync(file,encode(im),{flag:'wx'});const before=decode(part.path);let changed=0;
 for(let y=0;y<96;y++)for(let x=0;x<64;x++){
  const a=pixel(before,x,y),p=pixel(im,x,y);if(a?.[3]!==p?.[3]||a&&p&&!a.equals(p))changed++;
  if(a)put(review,d*128+x,(5-row)*96+y,a);if(p)put(review,d*128+64+x,(5-row)*96+y,p);
 }
 rows.push({path:part.path,candidate:file,kind:part.kind,variant:part.variant,direction:d,bounds:target,sourceBounds:[l,b,r-l+1,t-b+1],rawComponents:components.map(c=>c.length),changedPixels:changed,before:crypto.createHash('sha256').update(fs.readFileSync(part.path)).digest('hex'),after:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex')});
}
fs.writeFileSync(out+'/before-after.png',encode(review),{flag:'wx'});fs.writeFileSync(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate not promoted',raw,rawSize:[sheet.w,sheet.h],adaptiveRows:adaptive,method:(adaptive?'Six complete connected silhouettes measured over each whole column, avoiding crowns crossing arithmetic row boundaries. ':'')+'Largest connected raw silhouette; existing target bounds/canvas/pivot; conservative binary alpha coverage and nearest opaque source color in the same five approved hair colors. Left half of each review cell is current, right half candidate.',entries:rows},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,pieces:rows.length,rawSize:[sheet.w,sheet.h],changedPixels:rows.map(r=>r.changedPixels)}));
