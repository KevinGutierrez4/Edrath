// A single verified residual-jaw correction. No inferred skin-color deletion.
const fs=require('fs'),crypto=require('crypto'),{pixel,put}=require('./BuildPixelMotionAssets.cjs');
function restoreR1Neckline(image,name,approved){
 if(name!=='Axe_Front_0')return null;
 const file='ArtDirection/candidates/Phase3Weapons_v001/r1-neckline-v002.json';if(!fs.existsSync(file))throw Error('Required R1 neckline registration missing; refusing to regenerate the defective source.');
 const r=JSON.parse(fs.readFileSync(file)),hash=im=>crypto.createHash('sha256').update(im.rgba).digest('hex');
 if(hash(image)!==r.beforeRgba)throw Error('R1 upstream pixels changed; inspect instead of applying an obsolete mask.');
 const [x0,y0,w,h]=r.rectangle,[dx,dy]=r.translation;let changes=0;
 for(let y=y0;y<y0+h;y++)for(let x=x0;x<x0+w;x++){
  const p=pixel(approved,x-dx,y-dy)||Buffer.from([0,0,0,0]);
  if(!image.rgba.subarray(((image.h-1-y)*image.w+x)*4,((image.h-1-y)*image.w+x)*4+4).equals(p))changes++;
  put(image,x,y,p);
 }
 if(hash(image)!==r.afterRgba||changes!==r.changes.length)throw Error('R1 canonical neckline output diverged.');
 return{registration:file,changedPixels:changes,referenceTranslation:r.translation,rectangle:r.rectangle};
}
module.exports={restoreR1Neckline};
