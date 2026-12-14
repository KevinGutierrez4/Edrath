const fs=require('fs'),path=require('path'),crypto=require('crypto');const {decode,encode,blank,pixel,put}=require('./BuildPixelMotionAssets.cjs');
const root='Assets/Game/Art/ModularAppearance_v001',file=root+'/parts.json',data=JSON.parse(fs.readFileSync(file));
if(data.pieces.some(p=>p.kind==='Scarf'))throw Error('Already split; preserve this pass.');
const backup='ArtDirection/candidates/ModularAppearance_v001/parts_pass1.json';if(!fs.existsSync(backup))fs.copyFileSync(file,backup);
const added=[];for(const set of data.pieces.filter(p=>p.kind==='Accessories')){
 const im=decode(set.path),b=set.bounds;
 for(const kind of ['Scarf','Belt','Gloves']){
  const image=blank(64,96);let l=64,r=-1,low=96,top=-1;
  for(let y=b.y;y<b.y+b.h;y++)for(let x=b.x;x<b.x+b.w;x++){
   const p=pixel(im,x,y);if(!p)continue;const u=(x-b.x+.5)/b.w,v=(y-b.y+.5)/b.h;
   const keep=kind==='Scarf'?v>.56&&(v>.77||u>.23&&u<.77):kind==='Belt'?v>=.28&&v<=.49:kind==='Gloves'?v<.28:v>.48&&v<.77&&(u<.30||u>.70);
   if(keep){put(image,x,y,p);l=Math.min(l,x);r=Math.max(r,x);low=Math.min(low,y);top=Math.max(top,y);}
  }
  if(r<l)throw Error('Empty independent '+kind+' '+set.path);
  const dest=root+'/'+kind+'/'+path.basename(set.path);fs.mkdirSync(path.dirname(dest),{recursive:true});fs.writeFileSync(dest,encode(image));
  added.push({...set,kind,path:dest,sha256:crypto.createHash('sha256').update(fs.readFileSync(dest)).digest('hex'),source:set.path,bounds:{x:l,y:low,w:r-l+1,h:top-low+1},method:'Independent anatomical cut from generated accessory set, binary alpha, no painting.'});
 }
}
// Dedicated shoulder source supplies actual rear views absent from the first accessory sheet.
const shoulderSource='ArtDirection/candidates/ModularAppearance_v001/Shoulders_source.png',shoulder=decode(shoulderSource);
const palette=[...new Set(fs.readFileSync('ART_DIRECTION.md','utf8').match(/#[0-9a-f]{6}/gi).map(c=>c.slice(1)))].map(c=>Buffer.from(c,'hex'));
for(let variant=1;variant<=3;variant++)for(let direction=0;direction<8;direction++){
 const x0=Math.round(direction*shoulder.w/8),x1=Math.round((direction+1)*shoulder.w/8),y0=Math.round((3-variant)*shoulder.h/3),y1=Math.round((4-variant)*shoulder.h/3);let l=x1,r=-1,b=y1,t=-1;
 for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){const p=pixel(shoulder,x,y);if(p&&p[3]>=128){l=Math.min(l,x);r=Math.max(r,x);b=Math.min(b,y);t=Math.max(t,y);}}
 if(r<l)throw Error('Missing dedicated shoulder '+variant+' '+direction);
 const image=blank(64,96),w=direction===2||direction===6?28:42,h=18;
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){const p=pixel(shoulder,l+Math.min(r-l,Math.floor((x+.5)*(r-l+1)/w)),b+Math.min(t-b,Math.floor((y+.5)*(t-b+1)/h)));if(p&&p[3]>=128){let score=Infinity,color=palette[0];for(const c of palette){const d=(c[0]-p[0])**2+(c[1]-p[1])**2+(c[2]-p[2])**2;if(d<score){score=d;color=c;}}put(image,32-w/2+x,62+y,Buffer.from([...color,255]));}}
 const name=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'][direction],dest=root+'/Shoulders/'+variant+'_'+name+'.png';fs.mkdirSync(path.dirname(dest),{recursive:true});fs.writeFileSync(dest,encode(image));added.push({kind:'Shoulders',variant,direction,path:dest,source:shoulderSource,sha256:crypto.createHash('sha256').update(fs.readFileSync(dest)).digest('hex'),bounds:{x:32-w/2,y:62,w,h}});
}
data.sheets.push({path:shoulderSource,sha256:crypto.createHash('sha256').update(fs.readFileSync(shoulderSource)).digest('hex')});
data.pieces.push(...added);fs.writeFileSync(file,JSON.stringify(data,null,2)+'\n');console.log(JSON.stringify({added:added.length,total:data.pieces.length,backup}));
