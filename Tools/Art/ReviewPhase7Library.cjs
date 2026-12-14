'use strict';
// QA contact sheet only; no source or game pixels are overwritten.
const fs=require('node:fs'),path=require('node:path');
const {decode,encode}=require('./BuildPixelMotionAssets.cjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Game/Art/Phase7Vegetation_v001'),out=path.join(root,'Docs/Phase7/Evidence/20261116-01/SpriteLibrary.png');
if(fs.existsSync(out))throw Error('Keep prior QA sheet');
const files=fs.readdirSync(folder).filter(p=>p.endsWith('.png')).sort(),sheet={w:2000,h:2250,rgba:Buffer.alloc(2000*2250*4)},index=[];
for(let i=0;i<sheet.rgba.length;i+=4){sheet.rgba[i]=17;sheet.rgba[i+1]=27;sheet.rgba[i+2]=31;sheet.rgba[i+3]=255;}
files.forEach((file,n)=>{const image=decode(path.join(folder,file)),scale=Math.min(4,Math.floor(Math.min(380/image.w,430/image.h)))||Math.min(380/image.w,430/image.h),w=Math.floor(image.w*scale),h=Math.floor(image.h*scale),x0=n%5*400+Math.floor((400-w)/2),y0=Math.floor(n/5)*450+Math.floor((450-h)/2);for(let y=0;y<h;y++)for(let x=0;x<w;x++){const a=(Math.min(image.h-1,Math.floor(y/scale))*image.w+Math.min(image.w-1,Math.floor(x/scale)))*4,b=((y+y0)*sheet.w+x+x0)*4;if(image.rgba[a+3]===255)image.rgba.copy(sheet.rgba,b,a,a+4);}index.push({cell:n+1,file,width:image.w,height:image.h,qaScale:scale});});
fs.writeFileSync(out,encode(sheet));fs.writeFileSync(out+'.json',JSON.stringify(index,null,2));console.log(JSON.stringify(index));
