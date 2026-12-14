// Exact canonical-head remap. Existing body pixels always stay in front; no paint.
const fs=require('fs'),crypto=require('crypto'),{pixel,put}=require('./BuildPixelMotionAssets.cjs');
function remapWeaponHead(image,reference,r){
 const oldMask=new Set();for(let y=r.referenceCut;y<reference.h;y++)for(let x=0;x<reference.w;x++){const p=pixel(reference,x,y);if(p)oldMask.add((y+r.old.dy)*image.w+x+r.old.dx);}
 const original=Buffer.from(image.rgba),body=new Map();for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){const p=pixel(image,x,y),k=y*image.w+x;if(p&&!oldMask.has(k))body.set(k,Buffer.from(p));}
 for(const k of oldMask)put(image,k%image.w,Math.floor(k/image.w),Buffer.from([0,0,0,0]));
 const p=r.pose,foreground=[],canonical=[];let l=image.w,b=image.h,right=-1,t=-1;
 for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){
  const vx=x-p.pivot[0],vy=y-p.pivot[1],sx=Math.floor((p.cosMicros*vx+p.sinMicros*vy)/1000000+p.referencePivot[0]+.5),sy=Math.floor((-p.sinMicros*vx+p.cosMicros*vy)/1000000+p.referencePivot[1]+.5),color=sy>=r.referenceCut?pixel(reference,sx,sy):null;if(!color)continue;
  const k=y*image.w+x;canonical.push({x,y});l=Math.min(l,x);right=Math.max(right,x);b=Math.min(b,y);t=Math.max(t,y);if(body.has(k))foreground.push({x,y});else put(image,x,y,color);
 }
 for(const[k,color]of body)put(image,k%image.w,Math.floor(k/image.w),color);
 let changed=0;for(let i=0;i<image.rgba.length;i+=4)if(!image.rgba.subarray(i,i+4).equals(original.subarray(i,i+4)))changed++;
 return{head:[(l+right)/2,t],bounds:[l,b,right-l+1,t-b+1],foreground,canonicalPixels:canonical.length,oldCanonicalPixels:oldMask.size,changedPixels:changed,occludedPixels:foreground.length};
}
function restoreRegisteredWeaponNeck(image,name,approved){
 const file='ArtDirection/candidates/Phase3Weapons_v001/neck-registration-v001.json';if(!fs.existsSync(file))return null;const r=JSON.parse(fs.readFileSync(file)).entries.find(e=>e.name===name);if(!r)return null;
 const hash=crypto.createHash('sha256').update(image.rgba).digest('hex');if(hash!==r.beforeRgba)throw Error('Pre-neck generator registration changed '+name);const result=remapWeaponHead(image,approved,r);if(crypto.createHash('sha256').update(image.rgba).digest('hex')!==r.afterRgba)throw Error('Registered neck pixels diverged '+name);return result;
}
module.exports={remapWeaponHead,restoreRegisteredWeaponNeck};
