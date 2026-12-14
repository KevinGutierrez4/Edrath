'use strict';
// Read-only analysis: never rewrites any image or approved resource.
const fs=require('node:fs'),path=require('node:path');
const {decode,hash}=require('./BuildPixelMotionAssets.cjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'ArtDirection/candidates/Phase7Vegetation_v001');
const rows=[];
for(const file of fs.readdirSync(folder).filter(p=>p.endsWith('.png'))){
 const p=path.join(folder,file),i=decode(p);let zero=0,soft=0,opaque=0,over=0,min=255,max=0;
 for(let a=3;a<i.rgba.length;a+=4){const v=i.rgba[a];if(v===0)zero++;else if(v===255)opaque++;else soft++;if(v>=128)over++;min=Math.min(min,v);max=Math.max(max,v);}
 rows.push({file,width:i.w,height:i.h,zero,soft,opaque,overThreshold:over,alphaMin:min,alphaMax:max,sha256:hash(p)});
}
const out=path.join(root,process.argv[2]||'Docs/Phase7/Evidence/20261116-01/SourceAlphaAudit-01.json');if(fs.existsSync(out))throw Error('Keep previous evidence');fs.writeFileSync(out,JSON.stringify({utc:new Date().toISOString(),rows},null,2));console.log(JSON.stringify(rows.map(r=>({file:r.file,solid:r.overThreshold,zero:r.zero,soft:r.soft,max:r.alphaMax}))));
