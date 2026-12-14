const {parts}=require('./AuditHandPixels.cjs');
const {pixel,put}=require('./BuildPixelMotionAssets.cjs');
// The generated chin defines the neck cut, rather than a fixed offset from the scalp.
// Copy the existing approved head/collar pixels; do not paint or synthesize a pixel.
function registerProfileHead(image,approved,dx){
 const face=parts(image,160).filter(c=>c.maxY>95&&c.pixels.length>12).sort((a,b)=>b.maxY-a.maxY)[0];
 if(!face)throw Error('No source face for profile registration.');
 const cut=face.minY,dy=cut-84;
 for(let y=cut;y<image.h;y++)for(let x=0;x<image.w;x++)put(image,x,y,Buffer.from([0,0,0,0]));
 for(let y=84;y<approved.h;y++)for(let x=0;x<approved.w;x++)put(image,x+dx,y+dy,pixel(approved,x,y));
 return {dy,cut,face:{minX:face.minX,maxX:face.maxX,minY:face.minY,maxY:face.maxY}};
}
module.exports={registerProfileHead};
