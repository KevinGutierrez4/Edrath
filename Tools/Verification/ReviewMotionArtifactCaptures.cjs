// Read-only native screenshots -> unscaled inspection crops; originals stay intact.
const fs=require('fs'),path=require('path');
const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const source=process.argv[2],target=process.argv[3];
if(!source||!target||fs.existsSync(target))throw Error('Existing player evidence and fresh review directory required.');
fs.mkdirSync(target,{recursive:true});
const records=[];
for(const equipment of ['Unarmed','Staff','Axe','Rapier','Bow']){
 const sheet=blank(320*8,340*4),cells=[];let row=0;
 for(const camera of [0,90])for(const gait of ['Walk','Run']){
  for(let heading=0;heading<8;heading++){
   const file=`50-${equipment}-${gait}-heading${heading}-cam${camera}.png`,image=decode(path.join(source,file));
   if(image.w!==1280||image.h!==720)throw Error('Inspect crop origin for changed native window dimensions.');
   const x0=480,y0=180;
   for(let y=0;y<340;y++)image.rgba.copy(sheet.rgba,((row*340+y)*sheet.w+heading*320)*4,((y+y0)*image.w+x0)*4,((y+y0)*image.w+x0+320)*4);
   cells.push({row,column:heading,source:file,camera,gait,cropTopLeft:[x0,y0],size:[320,340]});
  }row++;
 }
 const file=equipment+'-native-motion.png';fs.writeFileSync(path.join(target,file),encode(sheet));records.push({equipment,image:file,cells});
}
fs.writeFileSync(path.join(target,'index.json'),JSON.stringify({utc:new Date().toISOString(),source,method:'Exact unscaled crops. Columns headings 0..7; rows Walk camera0, Run camera0, Walk camera90, Run camera90. No retouching.',records},null,2)+'\n');
console.log(JSON.stringify({target,sheets:records.length,sourceImages:records.reduce((n,r)=>n+r.cells.length,0)}));
