'use strict';
const fs=require('node:fs'),path=require('node:path'),{decode,encode}=require('./BuildPixelMotionAssets.cjs');
const root=path.resolve(__dirname,'../..'),id=process.argv[2]||'native-f7-20261116-02',dir=path.join(root,'Docs/Phase7/Evidence/20261116-01',id);
if(!/^native-f7-[a-z0-9-]+$/.test(id))throw Error('Invalid native run id');
const names=['01-entrance','02-main-path','05-tree-roots','06-plants','08-point-of-interest','09-walking','10-chest-ui','11-combat','13-performance-site'];
const out=path.join(root,'Docs/Phase7/Evidence/20261116-01',process.argv[2]?'NativeReviewSheet-'+id+'.png':'NativeReviewSheet.png');if(fs.existsSync(out))throw Error('Keep prior evidence');
const sheet={w:1920,h:1080,rgba:Buffer.alloc(1920*1080*4)},index=[];
names.forEach((name,n)=>{const image=decode(path.join(dir,name+'-window.png'));if(image.w!==1280||image.h!==720)throw Error('Unexpected native dimensions');for(let y=0;y<360;y++)for(let x=0;x<640;x++){const a=(y*2*image.w+x*2)*4,b=((Math.floor(n/3)*360+y)*sheet.w+n%3*640+x)*4;image.rgba.copy(sheet.rgba,b,a,a+4);}index.push({cell:n+1,file:name+'-window.png',sourceWidth:image.w,sourceHeight:image.h,qaScale:.5});});
fs.writeFileSync(out,encode(sheet));fs.writeFileSync(out+'.json',JSON.stringify(index,null,2));
