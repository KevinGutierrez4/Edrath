const fs=require('fs'),path=require('path');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const source=process.argv[2],target=process.argv[3];if(!source||!target||fs.existsSync(target))throw Error('Fresh target required');fs.mkdirSync(target,{recursive:true});const sheet=blank(230*8,240*2),cells=[];
for(let row=0;row<2;row++)for(let d=0;d<8;d++){
 const mode=['Idle','Run'][row],file=`62-creator-${mode}-direction${d}.png`,im=decode(path.join(source,file));if(im.w!==1280||im.h!==720)throw Error('UI dimensions changed');
 const x0=830,y0=100;for(let y=0;y<240;y++)im.rgba.copy(sheet.rgba,((row*240+y)*sheet.w+d*230)*4,((y+y0)*im.w+x0)*4,((y+y0)*im.w+x0+230)*4);
 cells.push({source:file,row,direction:d,mode,cropTopLeft:[x0,y0],size:[230,240]});
}
fs.writeFileSync(target+'/creator-actual-eight-views.png',encode(sheet));fs.writeFileSync(target+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Exact unscaled native UI preview crops; no retouching.',cells},null,2)+'\n');console.log(JSON.stringify({target,images:16}));
