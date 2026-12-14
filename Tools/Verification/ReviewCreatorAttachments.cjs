// Exact PNG row copies; this is a review sheet, never a runtime sprite edit.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Capture folder and fresh review folder required.');fs.mkdirSync(out,{recursive:true});
const names=['Default','Upper','Lower','Boots','Cape','Scarf','Belt','Gloves','Shoulders','Combined'],index=[];
function group(name,rows,columns,crop){const sheet=blank(crop.w*columns,crop.h*rows.length);for(let i=0;i<sheet.rgba.length;i+=4){sheet.rgba[i]=40;sheet.rgba[i+1]=48;sheet.rgba[i+2]=55;sheet.rgba[i+3]=255;}
 rows.forEach((label,row)=>{for(let d=0;d<columns;d++){const file=source+'/'+label+'-'+d+'.png',im=decode(file);if(crop.x+crop.w>im.w||crop.y+crop.h>im.h)throw Error('Invalid crop '+file);for(let y=0;y<crop.h;y++)for(let x=0;x<crop.w;x++){const i=((crop.y+y)*im.w+crop.x+x)*4;if(im.rgba[i+3])im.rgba.copy(sheet.rgba,((row*crop.h+y)*sheet.w+d*crop.w+x)*4,i,i+4);}index.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),sheet:name,row,column:d,crop});}});
 fs.writeFileSync(out+'/'+name+'.png',encode(sheet),{flag:'wx'});
}
group('individual',names,8,{x:0,y:0,w:160,h:160});
group('weapons',['UI-Staff','UI-Axe','UI-Rapier','UI-Bow'],8,{x:1240,y:140,w:340,h:360});
if(fs.existsSync(source+'/Action-Staff-0-mode3.png'))for(const weapon of ['Staff','Axe','Rapier','Bow'])for(const mode of [3,5,6]){
 const crop={x:1220,y:0,w:380,h:520},sheet=blank(crop.w*4,crop.h*2),name=weapon+'-mode'+mode;
 for(let d=0;d<8;d++){
  const file=source+'/Action-'+weapon+'-'+d+'-mode'+mode+'.png',im=decode(file);if(im.w!==1920||im.h!==1080)throw Error('Action capture needs observed 1920x1080 GameView.');
  for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((Math.floor(d/4)*crop.h+y)*sheet.w+d%4*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
  index.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),sheet:name,row:Math.floor(d/4),column:d%4,direction:d,mode,crop});
 }
 fs.writeFileSync(out+'/'+name+'.png',encode(sheet),{flag:'wx'});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Native PNG crops, no scaling or pixel corrections. Columns directions 0..7. Individual rows and weapon rows listed in each entry.',entries:index},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,captures:index.length}));
