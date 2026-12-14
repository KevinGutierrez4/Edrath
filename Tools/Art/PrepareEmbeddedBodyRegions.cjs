const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank,pixel,put}=require('./BuildPixelMotionAssets.cjs'),{embeddedBodyRegion}=require('./EmbeddedBodyRegistration.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh candidate output required.');fs.mkdirSync(out,{recursive:true});
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')),entries=[];
for(const source of parts.sources.filter(s=>s.embedded))entries.push({path:source.path,name:source.name,direction:source.direction,sha256:crypto.createHash('sha256').update(fs.readFileSync(source.path)).digest('hex'),old:source,next:{...source,...embeddedBodyRegion(source)}});
if(entries.length!==256)throw Error('Expected 256 embedded sources.');
for(const weapon of ['Staff','Axe','Rapier','Bow']){
 const im=blank(256*8,192*8),selected=entries.filter(e=>e.name.startsWith(weapon+'_'));
 for(const e of selected){const frame=Number(e.name.split('_').at(-1)),source=decode(e.path),ox=e.direction*256,oy=(7-frame)*192;for(let y=0;y<source.h;y++)for(let x=0;x<source.w;x++){const p=pixel(source,x,y);if(p)put(im,ox+x,oy+y,p);}
  for(const [b,color]of[[e.old.torso,Buffer.from([199,141,171,255])],[e.next.torso,Buffer.from([113,181,174,255])]])for(let x=b.x;x<b.x+b.w;x++){put(im,ox+x,oy+b.y,color);put(im,ox+x,oy+b.y+b.h-1,color);}for(const [b,color]of[[e.old.torso,Buffer.from([199,141,171,255])],[e.next.torso,Buffer.from([113,181,174,255])]])for(let y=b.y;y<b.y+b.h;y++){put(im,ox+b.x,oy+y,color);put(im,ox+b.x+b.w-1,oy+y,color);}
 }
 fs.writeFileSync(out+'/'+weapon+'-regions.png',encode(im),{flag:'wx'});
}
fs.writeFileSync(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate not promoted',method:'Intersect material-derived torso bounds with the head-to-registered-feet body axis (feet x128/y20 from source normalizer). Half width at most 18 front/diagonal, 12 profile. Preserve vertical extent; waist/neck/shoulders follow same body axis. Pink=previous, cyan=candidate; diagnostic overlays only. No source pixels modified.',entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,entries:entries.length,witness:entries.find(e=>e.name==='Axe_Front_0')}));
