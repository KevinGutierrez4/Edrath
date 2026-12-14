// Posture inspection crops. Originals retain full room, weapon and render buffer.
const fs=require('fs'),path=require('path'),crypto=require('crypto');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing test capture folder and fresh review directory required.');
const report=JSON.parse(fs.readFileSync(source+'/index.json'));if(![256,640].includes(report.entries.length))throw Error('Incomplete frame matrix.');
const groups=[...new Set(report.entries.map(e=>e.equipment+'-look'+e.look))],crop={x:340,y:70,w:280,h:330},entries=[];fs.mkdirSync(out,{recursive:true});
for(const group of groups)for(let half=0;half<2;half++){
 const sheet=blank(crop.w*8,crop.h*4);
 for(const e of report.entries.filter(e=>e.equipment+'-look'+e.look===group&&Math.floor(e.direction/4)===half)){
  const file=path.join(source,e.file),im=decode(file);if(im.w!==960||im.h!==540)throw Error('Inspect new actual buffer dimensions.');
  const row=e.direction%4,col=e.frame;for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((row*crop.h+y)*sheet.w+col*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
  entries.push({...e,file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),sheet:group+'-views'+(half*4)+'-'+(half*4+3),row,column:col,crop});
 }
 fs.writeFileSync(out+'/'+group+'-views'+(half*4)+'-'+(half*4+3)+'.png',encode(sheet),{flag:'wx'});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,corrected:report.corrected,method:'Exact unscaled camera crops focused on head/torso and body. Full source PNGs retain complete weapon tips and room. Rows four directions per sheet; columns frames0..7. No retouch, no hidden scene geometry.',entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,captures:entries.length,sheets:groups.length*2}));
