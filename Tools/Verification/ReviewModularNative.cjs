const fs=require('fs'),path=require('path');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const source=process.argv[2],target=process.argv[3];if(!source||!target||fs.existsSync(target))throw Error('Existing native evidence and fresh target required');fs.mkdirSync(target,{recursive:true});const records=[];
const names=fs.readdirSync(source);
for(let look=0;look<6;look++){
 const sheet=blank(320*8,340*2),cells=[];
 for(let row=0;row<2;row++)for(let d=0;d<8;d++){
  const gait=['Walk','Run'][row],file=names.find(n=>n.startsWith(`60-look${look}-${gait}-heading${d}-`)&&n.endsWith('.png'));if(!file)throw Error('Missing native cell');
  const im=decode(path.join(source,file));if(im.w!==1280||im.h!==720)throw Error('Native dimensions changed');
  const x0=480,y0=180;for(let y=0;y<340;y++)im.rgba.copy(sheet.rgba,((row*340+y)*sheet.w+d*320)*4,((y+y0)*im.w+x0)*4,((y+y0)*im.w+x0+320)*4);
  cells.push({source:file,row,column:d,cropTopLeft:[x0,y0],size:[320,340]});
 }
 const image=`look${look}-native.png`;fs.writeFileSync(path.join(target,image),encode(sheet));records.push({look,image,cells});
}
fs.writeFileSync(path.join(target,'index.json'),JSON.stringify({utc:new Date().toISOString(),source,method:'Exact unscaled native crops, no retouching. Columns movement headings 0..7; rows Walk/Run.',records},null,2)+'\n');console.log(JSON.stringify({target,screenshots:96}));
