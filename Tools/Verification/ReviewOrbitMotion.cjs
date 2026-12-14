const fs=require('fs'),crypto=require('crypto'),path=require('path');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing capture folder and fresh output required.');
const rows=['default-Walk','default-Run','custom-Walk','custom-Run'],crop={x:700,y:300,w:420,h:580},entries=[];fs.mkdirSync(out,{recursive:true});
for(const weapon of ['Unarmed','Staff','Axe','Rapier','Bow']){
const sheet=blank(crop.w*8,crop.h*4);
rows.forEach((row,r)=>{const [look,gait]=row.split('-');for(let d=0;d<8;d++){
const file=path.join(source,look+'-'+weapon+'-'+gait+'-'+d+'.png'),im=decode(file);if(im.w!==1920||im.h!==1080)throw Error('Expected observed1920x1080 captures.');
for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((r*crop.h+y)*sheet.w+d*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
entries.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),sheet:weapon,row:r,column:d,crop});
}});fs.writeFileSync(path.join(out,weapon+'.png'),encode(sheet),{flag:'wx'});
}
fs.writeFileSync(path.join(out,'index.json'),JSON.stringify({utc:new Date().toISOString(),method:'Unscaled camera crops, no repaint or production asset changes.',rows,entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,captures:entries.length,sheets:5}));
