// Trace a proven locomotion island through the existing deterministic registration pipeline.
// Writes candidates/evidence only. Does not change Assets or the original metadata.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,pixel,put}=require('../Art/BuildPixelMotionAssets.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh candidate directory required.');fs.mkdirSync(out,{recursive:true});
const meta=JSON.parse(fs.readFileSync('ArtDirection/candidates/Phase2Motion_v002/motion_frames.json'));
const entry=meta.frames.find(f=>f.path.endsWith('/Walk_Left_2.png')),im=decode(entry.path),sheet=decode(entry.source);
const x0=Math.round(sheet.w*entry.sourceCell/8),x1=Math.round(sheet.w*(entry.sourceCell+1)/8),y0=Math.round(sheet.h*(3-entry.sourceRow)/4),y1=Math.round(sheet.h*(4-entry.sourceRow)/4);
let minY=y1;for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++)if(pixel(sheet,x,y)?.[3]>=128)minY=Math.min(minY,y);
const rows=[];for(let y=34;y<=37;y++){
 const sx=Math.floor((3+.5-80)/entry.rowScale+entry.hipSourceX),sy=minY+Math.floor((y+.5-20)/entry.rowScale);
 rows.push({destination:[3,y],source:[sx,sy],sourceRGBA:[...pixel(sheet,sx,sy)],destinationRGBA:[...pixel(im,3,y)],insideCell:sx>=x0&&sx<x1&&sy>=y0&&sy<y1});
 if(pixel(im,3,y)[3]!==255)throw Error('Expected exact proven island');put(im,3,y,Buffer.from([0,0,0,0]));
}
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');const candidate=out+'/Walk_Left_2.png';fs.writeFileSync(candidate,encode(im),{flag:'wx'});
const report={utc:new Date().toISOString(),path:entry.path,before:hash(fs.readFileSync(entry.path)),candidate,after:hash(fs.readFileSync(candidate)),source:entry.source,cell:[x0,y0,x1,y1],mapping:rows,scope:'Four isolated pixels only; original body/head/feet, pivots, clips and GUID unchanged. Candidate, not promoted.'};fs.writeFileSync(out+'/trace.json',JSON.stringify(report,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify(report));
