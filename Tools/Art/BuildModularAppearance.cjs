// Normalize generated part libraries, never write a protected protagonist source.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
const base='ArtDirection/candidates/ModularAppearance_v001',out='Assets/Game/Art/ModularAppearance_v001';
if(fs.existsSync(out+'/parts.json'))throw Error('Use a sibling version; preserve generated/registered art.');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const palette=[...new Set(fs.readFileSync('ART_DIRECTION.md','utf8').match(/#[0-9a-f]{6}/gi).map(c=>c.slice(1).toLowerCase()))].map(c=>Buffer.from(c,'hex'));
const memo=new Map();function quant(p){const key=p.subarray(0,3).toString('hex');if(!memo.has(key)){let best=palette[0],score=Infinity;for(const c of palette){const d=(c[0]-p[0])**2+(c[1]-p[1])**2+(c[2]-p[2])**2;if(d<score){best=c;score=d}}memo.set(key,Buffer.from([...best,255]));}return memo.get(key);}
function bounds(im,x0=0,y0=0,x1=im.w,y1=im.h){let l=x1,r=-1,b=y1,t=-1;for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){const p=pixel(im,x,y);if(p&&p[3]>=128){l=Math.min(l,x);r=Math.max(r,x);b=Math.min(b,y);t=Math.max(t,y)}}if(r<0)throw Error('Empty source cell');return{x:l,y:b,w:r-l+1,h:t-b+1};}
const pieces=[],sheets=[];
const specs=[['Hair',6,[32,24]],['Upper',5,[44,48]],['Lower',4,[34,52]],['Capes',3,[48,64]],['Boots',3,[32,30]],['Accessories',3,[44,68]]];
for(const [kind,rows,size]of specs){const source=base+'/'+kind+'_source.png',im=decode(source);sheets.push({path:source,sha256:sha(source)});
 for(let variant=0;variant<rows;variant++)for(let d=0;d<8;d++){
  const cell={x0:Math.round(d*im.w/8),x1:Math.round((d+1)*im.w/8),y0:Math.round((rows-1-variant)*im.h/rows),y1:Math.round((rows-variant)*im.h/rows)};
  const b=bounds(im,cell.x0,cell.y0,cell.x1,cell.y1);const image=blank(64,96);
  let [w,h]=size;if(kind==='Hair'){h=[23,21,28,35,43,47][variant];w=[30,31,33,33,36,34][variant];}
  if(kind==='Capes')h=[35,75,49][variant];if(kind==='Upper')h=[39,48,42,54,47][variant];
  // Directional side widths remain narrower than the frontal and rear views.
  if(d===2||d===6)w=Math.round(w*(kind==='Hair'?.86:.62));
  const x0=Math.round(32-w/2),top=kind==='Hair'?78:88,y0=top-h+1;
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   const p=pixel(im,b.x+Math.min(b.w-1,Math.floor((x+.5)*b.w/w)),b.y+Math.min(b.h-1,Math.floor((y+.5)*b.h/h)));
   if(p&&p[3]>=128)put(image,x0+x,y0+y,quant(p));
  }
  const file=out+'/'+kind+'/'+(variant+1)+'_'+names[d]+'.png';fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,encode(image));
  pieces.push({kind,variant:variant+1,direction:d,path:file,sha256:sha(file),source,sourceBounds:b,bounds:{x:x0,y:y0,w,h},top});
 }
}
const motion=JSON.parse(fs.readFileSync('ArtDirection/candidates/Phase2Motion_v002/motion_frames.json'));
const poses=JSON.parse(fs.readFileSync('Assets/Game/Art/Phase3Weapons_v001/poses.json'));
const grips=JSON.parse(fs.readFileSync('Docs/Verification/WeaponGrips/authoring-v2.json'));
const mMap=new Map(motion.frames.map(f=>[f.path,f])),pMap=new Map(poses.frames.map(f=>[f.path,f])),source=[];
function head(im){const dark=new Set(['2a2324','45352d','11151d']);let best=-1,cx=im.w/2,streak=0;const rows=[];for(let y=0;y<im.h;y++){let run=0,start=0,longest=0,m=0;for(let x=0;x<im.w;x++){const p=pixel(im,x,y);if(p&&dark.has(p.subarray(0,3).toString('hex'))){if(!run)start=x;run++;if(run>longest){longest=run;m=(start+x)/2}}else run=0}rows[y]=m;if(longest>=9){streak++;if(streak>=4){best=y;cx=rows.slice(y-3,y+1).reduce((a,b)=>a+b,0)/4}}else streak=0}if(best<0){const b=bounds(im);return[(b.x+b.w/2),b.y+b.h-1]}return[cx,best+2];}
for(const entry of grips.frames){const im=decode(entry.path),m=mMap.get(entry.path),p=pMap.get(entry.path);let point,cut;
 if(m){const ref=decode(motion.sourceSprites[m.direction].path),b=bounds(ref,0,84,ref.w,ref.h);point=[b.x+(b.w-1)/2+m.headShiftX,b.y+b.h-1+m.headShiftY];cut=84+m.headShiftY;}
 else if(p){point=p.head.map(Math.round);cut=point[1]-28;}
 else{point=head(im).map(Math.round);cut=point[1]-30;}
 source.push({path:entry.path,name:entry.name,sha256:sha(entry.path),direction:entry.direction,head:point,cut,left:entry.left,right:entry.right,embedded:entry.embedded});
}
fs.writeFileSync(out+'/parts.json',JSON.stringify({version:1,palette:'ART_DIRECTION.md',paletteSha256:sha('ART_DIRECTION.md'),dimensions:[64,96],pivot:[32,0],ppu:64,method:'Generated directional part sheets -> threshold 128 -> nearest-neighbor integer canvas and existing 32-colour palette. Runtime registers one part to each original animation source; no combination sprites stored.',sheets,pieces,sources:source},null,2)+'\n');
console.log(JSON.stringify({parts:pieces.length,registeredSources:source.length,sourceSheets:sheets.length,out}));
