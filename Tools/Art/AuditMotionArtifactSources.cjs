// Read-only diagnosis of the historical compositor, before any promotion.
const fs=require('fs'),{decode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs'),{parts}=require('./AuditHandPixels.cjs');
const meta=JSON.parse(fs.readFileSync('ArtDirection/candidates/Phase2Motion_v002/motion_frames.json'));
const palette=[...new Set(meta.sourceSprites.flatMap(s=>{const a=decode(s.path),v=[];for(let i=0;i<a.rgba.length;i+=4)if(a.rgba[i+3])v.push(a.rgba.subarray(i,i+3).toString('hex'));return v;}))].map(h=>Buffer.from(h,'hex'));
function quant(p){let best,score=Infinity;for(const c of palette){const n=(p[0]-c[0])**2*.2126+(p[1]-c[1])**2*.7152+(p[2]-c[2])**2*.0722;if(n<score){score=n;best=c;}}return Buffer.from([...best,255]);}
const cache=new Map();
function normalize(f){let src=cache.get(f.source);if(!src){src=decode(f.source);cache.set(f.source,src);}const x0=Math.round(src.w*f.sourceCell/8),x1=Math.round(src.w*(f.sourceCell+1)/8),y0=Math.round(src.h*(3-f.sourceRow)/4),y1=Math.round(src.h*(4-f.sourceRow)/4);let minY=y1,minX=x1,maxX=-1,maxY=-1;
 for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){const p=pixel(src,x,y);if(p&&p[3]>=128){minY=Math.min(minY,y);minX=Math.min(minX,x);maxX=Math.max(maxX,x);maxY=Math.max(maxY,y);}}
 const out=blank(160,160);for(let y=20;y<148;y++)for(let x=3;x<157;x++){const sx=Math.floor((x+.5-80)/f.rowScale+f.hipSourceX),sy=minY+Math.floor((y+.5-20)/f.rowScale);if(sx<minX||sx>maxX||sy>maxY)continue;const p=pixel(src,sx,sy);if(p&&p[3]>=128)put(out,x,y+(f.flight||0),quant(p));}return out;
}
module.exports={normalize,meta};
if(require.main===module){const entries=[];for(const f of meta.frames.filter(f=>f.gait!=='Idle')){const src=normalize(f),skin=parts(src,160).filter(c=>c.maxY>95&&c.pixels.length>12).sort((a,b)=>b.maxY-a.maxY),face=skin[0];entries.push({frame:f.path,view:names[f.direction],gait:f.gait,index:f.frame,oldCut:f.headShiftY+84,face:face?{n:face.pixels.length,x:[face.minX,face.maxX],y:[face.minY,face.maxY]}:null,otherSkin:skin.slice(1).map(c=>({n:c.pixels.length,x:[c.minX,c.maxX],y:[c.minY,c.maxY]}))});}
 const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh diagnosis path required.');fs.mkdirSync(require('path').dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify({utc:new Date().toISOString(),cause:'Historical top-based head replacement can leave generated chin pixels below its fixed lower cut.',entries},null,2)+'\n');console.log(JSON.stringify(entries.filter(e=>e.view==='Right'&&e.gait==='Run')));}
