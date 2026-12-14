'use strict';
// Metadata only: preserve every byte/pixel of the image. Boundaries lie in empty alpha gaps.
const fs=require('node:fs'),path=require('node:path');
const {decode,hash}=require('./BuildPixelMotionAssets.cjs');
const [source,target,rowArg,columnArg]=process.argv.slice(2),expectedRows=Number(rowArg||8),expectedColumns=Number(columnArg||8);if(!source||!target||fs.existsSync(target)||!Number.isInteger(expectedRows)||!Number.isInteger(expectedColumns)||expectedRows<1||expectedRows>32||expectedColumns<1||expectedColumns>16)throw Error('Supply source, fresh metadata path and optional row/column counts');
const im=decode(source),rows=Array(im.h).fill(0),columns=Array(im.w).fill(0);
for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++)if(im.rgba[(y*im.w+x)*4+3]>=128){rows[y]++;columns[x]++;}
function runs(a){const found=[];let start=-1;for(let i=0;i<=a.length;i++){if(a[i]>0&&start<0)start=i;else if(!(a[i]>0)&&start>=0){found.push([start,i-1]);start=-1;}}return found;}
const rr=runs(rows),cc=runs(columns);
if(rr.length!==expectedRows||cc.length!==expectedColumns)throw Error(`Expected ${expectedRows} separated row bands and ${expectedColumns} column bands; manual inspection required`);
function cuts(bands,total){return [0,...bands.slice(1).map((b,i)=>Math.floor((bands[i][1]+1+b[0])/2)),total];}
const yc=cuts(rr,im.h),xc=cuts(cc,im.w),cells=[];
for(let pose=0;pose<expectedRows;pose++)for(let direction=0;direction<expectedColumns;direction++){
 const x=xc[direction],top=yc[pose],width=xc[direction+1]-x,height=yc[pose+1]-top;
 let minx=width,maxx=0,miny=height,maxy=0,opaque=0;
 for(let py=0;py<height;py++)for(let px=0;px<width;px++)if(im.rgba[((top+py)*im.w+x+px)*4+3]>=128){opaque++;minx=Math.min(minx,px);maxx=Math.max(maxx,px);miny=Math.min(miny,py);maxy=Math.max(maxy,py);}
 const margins=[minx,width-1-maxx,miny,height-1-maxy];if(Math.min(...margins)<3||opaque<400)throw Error('Unsafe adaptive cell '+pose+':'+direction);
 cells.push({pose,direction,x,y:im.h-yc[pose+1],width,height,pivotX:.5,pivotY:(height-1-maxy)/height,opaque,margins});
}
const report={source,sha256:hash(source),width:im.w,height:im.h,method:'Empty alpha-gap metadata rectangles; no image/pixel modification',alphaThreshold:128,rowBands:rr,columnBands:cc,cells,minimumMargin:Math.min(...cells.flatMap(c=>c.margins)),passed:true,humanAnimationApproval:false};
fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify({cells:cells.length,minimumMargin:report.minimumMargin,passed:true}));
