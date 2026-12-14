const fs=require('fs'),path=require('path');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const source=process.argv[2],target=process.argv[3];if(!source||!target||fs.existsSync(target))throw Error('Existing source and fresh target required');fs.mkdirSync(target,{recursive:true});const records=[];
for(const weapon of ['Staff','Axe','Rapier','Bow']){
 const rows=['Basic','Strong','Special','guard',...(['Staff','Bow'].includes(weapon)?['charge']:[])],sheet=blank(280*8,300*rows.length),cells=[];
 for(let row=0;row<rows.length;row++)for(let d=0;d<8;d++){
  const file=`${weapon}-${rows[row]}-${d}.png`,im=decode(path.join(source,file));if(im.w!==960||im.h!==540)throw Error('Crop dimensions changed');
  const x0=340,y0=100;for(let y=0;y<300;y++)im.rgba.copy(sheet.rgba,((row*300+y)*sheet.w+d*280)*4,((y+y0)*im.w+x0)*4,((y+y0)*im.w+x0+280)*4);
  cells.push({source:file,row,column:d,cropTopLeft:[x0,y0],size:[280,300]});
 }
 const image=weapon+'-actual-combat.png';fs.writeFileSync(path.join(target,image),encode(sheet));records.push({weapon,image,rows,cells});
}
fs.writeFileSync(path.join(target,'index.json'),JSON.stringify({utc:new Date().toISOString(),source,method:'Exact unscaled crops, no retouching. Columns camera view 0..7; named action rows.',records},null,2)+'\n');console.log(JSON.stringify({target,screenshots:records.reduce((n,r)=>n+r.cells.length,0)}));
