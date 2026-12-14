// Extract shared anatomical head pieces from approved pixels. No redrawing or palette change.
const fs=require('fs'),path=require('path'),crypto=require('crypto');const {decode,encode,blank,pixel,put}=require('./BuildPixelMotionAssets.cjs');
const out=process.argv[2]||'Assets/Game/Art/VisualRefinement_v002/HeadAnchors';if(fs.existsSync(out))throw Error('Fresh anchor version required.');fs.mkdirSync(out,{recursive:true});
const library=JSON.parse(fs.readFileSync('.phase-backups/VisualAuditActionHeads_20261105_01/Assets/Game/Art/ModularAppearance_v001/parts.json'));
const skin=new Set(['704b43','a8755f','cea184','edc8a0']),core=new Set([...skin,'2a2324','45352d','674b38','916c49']),entries=[];
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
for(let d=0;d<8;d++){
 const neutral=library.sources.find(s=>s.direction===d&&s.name.startsWith('Idle_')&&s.name.endsWith('_0')),im=decode(neutral.path),rows=new Map(),skinPoints=[];
 for(let y=neutral.cut;y<im.h;y++)for(let x=0;x<im.w;x++){const p=pixel(im,x,y);if(!p)continue;const c=p.subarray(0,3).toString('hex');if(skin.has(c))skinPoints.push([x,y]);if(core.has(c)){const r=rows.get(y)||[im.w,-1];r[0]=Math.min(r[0],x);r[1]=Math.max(r[1],x);rows.set(y,r);}}
 if(!skinPoints.length)throw Error('No approved neck skin: '+neutral.name);
 // The open shirt and its leather trim share the skin/hair palette. Palette alone
 // cannot distinguish them. These measured lower jaw/nape rows exclude the shirt.
 const cut=[110,110,110,110,109,110,110,110][d],image=blank(im.w,im.h);
 // The actual skin neck sets the bottom, rather than the old rectangle containing shirt flaps.
 for(let y=cut;y<im.h;y++){
  const near=[...rows].filter(([yy])=>Math.abs(yy-y)<=2).map(e=>e[1]);if(!near.length)continue;
  const l=Math.min(...near.map(r=>r[0]))-1,r=Math.max(...near.map(r=>r[1]))+1;
  for(let x=Math.max(0,l);x<=Math.min(im.w-1,r);x++){const p=pixel(im,x,y);if(p)put(image,x,y,p);}
 }
 const neck=skinPoints.filter(p=>p[1]===cut).sort((a,b)=>Math.abs(a[0]-neutral.head[0])-Math.abs(b[0]-neutral.head[0]))[0];
 if(!neck)throw Error('Measured anatomical cut must contain neck skin: '+neutral.name);
 const view=neutral.name.replace('Idle_','').replace('_0',''),file=out+'/HeadAnchor_'+view+'_0.png';fs.writeFileSync(file,encode(image),{flag:'wx'});
 entries.push({direction:d,name:'HeadAnchor_'+view+'_0',path:file,head:neutral.head,cut,neck,source:neutral.path,sourceSha256:sha(neutral.path),sha256:sha(file)});
}
fs.writeFileSync(out+'/anchors.json',JSON.stringify({utc:new Date().toISOString(),method:'Existing approved head/skin/hair pixels only, row contour and anatomical skin neck. The shirt stays with the source torso. Shared by all posed actions.',entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,anchors:entries.length,cuts:entries.map(e=>e.cut)}));
