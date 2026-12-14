'use strict';
const fs=require('node:fs'),path=require('node:path');
const {decode,hash}=require('./BuildPixelMotionAssets.cjs');
const [source,report]=process.argv.slice(2);
if(!source||!report||fs.existsSync(report))throw Error('Supply source and fresh report path');
const im=decode(source),entries=[];
for(let row=0;row<8;row++)for(let column=0;column<8;column++){
  const x0=Math.round(column*im.w/8),x1=Math.round((column+1)*im.w/8),y0=Math.round(row*im.h/8),y1=Math.round((row+1)*im.h/8);
  let minx=x1,miny=y1,maxx=x0,maxy=y0,opaque=0;
  for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++)if(im.rgba[(y*im.w+x)*4+3]>=128){
    opaque++;minx=Math.min(minx,x);maxx=Math.max(maxx,x);miny=Math.min(miny,y);maxy=Math.max(maxy,y);
  }
  entries.push({row,column,opaque,rect:[x0,y0,x1-x0,y1-y0],margins:[minx-x0,x1-1-maxx,miny-y0,y1-1-maxy]});
}
const minimumMargin=Math.min(...entries.flatMap(e=>e.margins));
const result={source,sha256:hash(source),width:im.w,height:im.h,minimumMargin,passed:minimumMargin>=3&&entries.every(e=>e.opaque>=400),entries,humanAnimationApproval:false};
fs.mkdirSync(path.dirname(report),{recursive:true});fs.writeFileSync(report,JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({report,minimumMargin,passed:result.passed}));process.exitCode=result.passed?0:2;
