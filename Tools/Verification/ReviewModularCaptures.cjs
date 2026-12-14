// Exact unscaled crops from real game renders; never retouch source screenshots.
const fs=require('fs'),path=require('path');
const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const source=process.argv[2],target=process.argv[3];
if(!source||!target||fs.existsSync(target))throw Error('Existing source and fresh target required');
fs.mkdirSync(target,{recursive:true});const records=[];
const names=fs.readdirSync(source).filter(n=>/^look\d+-/.test(n)&&n.endsWith('.png'));
if(!names.length)throw Error('No locomotion screenshots');
for(let look=0;look<6;look++){
 const sheet=blank(240*8,300*3),cells=[];
 for(let row=0;row<3;row++)for(let d=0;d<8;d++){
  const gait=['Idle','Walk','Run'][row],file=names.find(n=>n.startsWith(`look${look}-${gait}-heading${d}-`));if(!file)throw Error('Missing cell');
  const im=decode(path.join(source,file));if(im.w!==960||im.h!==540)throw Error('Review crop dimensions');
  const x0=360,y0=100;for(let y=0;y<300;y++)im.rgba.copy(sheet.rgba,((row*300+y)*sheet.w+d*240)*4,((y+y0)*im.w+x0)*4,((y+y0)*im.w+x0+240)*4);
  cells.push({source:file,row,column:d,cropTopLeft:[x0,y0],size:[240,300]});
 }
 const image=`look${look}-actual.png`;fs.writeFileSync(path.join(target,image),encode(sheet));records.push({look,image,cells});
}
fs.writeFileSync(path.join(target,'index.json'),JSON.stringify({utc:new Date().toISOString(),source,method:'Unscaled exact crops; columns headings 0..7, rows Idle/Walk/Run.',records},null,2)+'\n');console.log(JSON.stringify({target,sourceImages:144}));
