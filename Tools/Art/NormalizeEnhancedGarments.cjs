// Register generated garment candidates to the existing modular bounds. Never writes shipped pieces.
const fs=require('fs'),path=require('path'),crypto=require('crypto');const {decode,encode,blank,pixel,put}=require('./BuildPixelMotionAssets.cjs');
const [kind,raw,out]=process.argv.slice(2);if(!['Upper','Lower','Boots','Capes','Shoulders'].includes(kind)||!raw||!out||fs.existsSync(out))throw Error('Known garment kind, raw sheet and fresh output required.');
const library=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')),pieces=library.pieces.filter(p=>p.kind===kind),rows=Math.max(...pieces.map(p=>p.variant)),sheet=decode(raw);fs.mkdirSync(out,{recursive:true});
const colors=['11151d','1e242b','303940','4b555b','66716f','8a958a','b1bba4','d9dfc4','172a25','284235','3f5b42','64805a','2a2324','45352d','674b38','916c49','273743','3c5362','607a85','93aaac'].map(h=>Buffer.from(h,'hex')),memo=new Map();
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
function quant(p){const k=p.subarray(0,3).toString('hex');if(!memo.has(k)){let best,score=Infinity;for(const c of colors){const d=(p[0]-c[0])**2+(p[1]-c[1])**2+(p[2]-c[2])**2;if(d<score){score=d;best=c;}}memo.set(k,Buffer.from([...best,255]));}return memo.get(k);}
const review=blank(1024,rows*96),entries=[];for(let y=0;y<review.h;y++)for(let x=0;x<review.w;x++){const v=(Math.floor(x/8)+Math.floor(y/8))%2?92:108;put(review,x,y,Buffer.from([v,v+5,v+8,255]));}
for(const piece of pieces){
 const row=piece.variant-1,d=piece.direction,x0=Math.round(d*sheet.w/8),x1=Math.round((d+1)*sheet.w/8),y0=Math.round((rows-1-row)*sheet.h/rows),y1=Math.round((rows-row)*sheet.h/rows),seen=new Set(),components=[];
 for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){
  const k=y*sheet.w+x,p=pixel(sheet,x,y);if(seen.has(k)||!p||p[3]<128)continue;const points=[[x,y]];seen.add(k);
  for(let n=0;n<points.length;n++){const [a,b]=points[n];for(let yy=Math.max(y0,b-1);yy<=Math.min(y1-1,b+1);yy++)for(let xx=Math.max(x0,a-1);xx<=Math.min(x1-1,a+1);xx++){const i=yy*sheet.w+xx,q=pixel(sheet,xx,yy);if(!seen.has(i)&&q&&q[3]>=128){seen.add(i);points.push([xx,yy]);}}}components.push(points);
 }
 components.sort((a,b)=>b.length-a.length);if(!components[0])throw Error('Empty garment '+piece.path);
 // Boots and shoulder pads are authored as pairs. Keep both complete silhouettes;
 // the previous largest-component filter silently discarded the second boot.
 const retained=[components[0]],paired=kind==='Boots'||kind==='Shoulders';
 if(paired&&components[1]&&components[1].length>=components[0].length*.2){
  const bounds=points=>({l:Math.min(...points.map(p=>p[0])),r:Math.max(...points.map(p=>p[0])),b:Math.min(...points.map(p=>p[1])),t:Math.max(...points.map(p=>p[1]))});
  const a=bounds(components[0]),b=bounds(components[1]),verticalOverlap=Math.min(a.t,b.t)-Math.max(a.b,b.b)+1;
  if(verticalOverlap>=.5*Math.min(a.t-a.b+1,b.t-b.b+1))retained.push(components[1]);
 }
 const main=retained.flat(),l=Math.min(...main.map(p=>p[0])),r=Math.max(...main.map(p=>p[0])),b=Math.min(...main.map(p=>p[1])),t=Math.max(...main.map(p=>p[1])),mask=new Set(main.map(([x,y])=>y*sheet.w+x)),im=blank(64,96),target=piece.bounds;
 for(let y=0;y<target.h;y++)for(let x=0;x<target.w;x++){
  const cx=l+(x+.5)*(r-l+1)/target.w,cy=b+(y+.5)*(t-b+1)/target.h;let sample,best=Infinity;
  for(let yy=Math.floor(b+y*(t-b+1)/target.h);yy<Math.ceil(b+(y+1)*(t-b+1)/target.h);yy++)for(let xx=Math.floor(l+x*(r-l+1)/target.w);xx<Math.ceil(l+(x+1)*(r-l+1)/target.w);xx++)if(mask.has(yy*sheet.w+xx)){const distance=(xx+.5-cx)**2+(yy+.5-cy)**2;if(distance<best){best=distance;sample=pixel(sheet,xx,yy);}}
  if(sample)put(im,target.x+x,target.y+y,quant(sample));
 }
 const file=out+'/'+path.basename(piece.path);fs.writeFileSync(file,encode(im),{flag:'wx'});const before=decode(piece.path);let changedPixels=0;
 for(let y=0;y<96;y++)for(let x=0;x<64;x++){const a=pixel(before,x,y),p=pixel(im,x,y);if(a?.[3]!==p?.[3]||a&&p&&!a.equals(p))changedPixels++;if(a)put(review,d*128+x,(rows-1-row)*96+y,a);if(p)put(review,d*128+64+x,(rows-1-row)*96+y,p);}
 entries.push({path:piece.path,candidate:file,kind,variant:piece.variant,direction:d,bounds:target,sourceBounds:[l,b,r-l+1,t-b+1],rawComponents:components.map(p=>p.length),retainedComponents:retained.map(p=>p.length),before:sha(piece.path),after:sha(file),changedPixels});
}
fs.writeFileSync(out+'/before-after.png',encode(review),{flag:'wx'});fs.writeFileSync(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate not promoted',kind,raw,rawSha256:sha(raw),rawSize:[sheet.w,sheet.h],method:'Connected garment silhouette; Boots/Shoulders retain up to two substantial vertically overlapping pieces. Registered bounds/canvas preserved; coverage-aware binary alpha and existing 20 cloth/leather/ink palette colors. No skin colors. Left/right review cells show current/candidate.',entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,pieces:entries.length,rawSize:[sheet.w,sheet.h]}));
