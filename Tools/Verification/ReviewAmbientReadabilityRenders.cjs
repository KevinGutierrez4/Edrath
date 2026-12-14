const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Measured lighting run and fresh output required.');
const report=JSON.parse(fs.readFileSync(source+'/ambient-readability.json')),passes=1+Math.max(...report.samples.map(s=>s.pass)),views=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'],crop={x:370,y:70,w:220,h:330},sheet=blank(crop.w*8,crop.h*passes),cells=[];fs.mkdirSync(out,{recursive:true});
for(let pass=0;pass<passes;pass++)for(let d=0;d<8;d++){
 const file=source+'/ambient'+pass+'-'+views[d]+'.png',im=decode(file);if(im.w!==960||im.h!==540)throw Error('Wrong capture size');for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((pass*crop.h+y)*sheet.w+d*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
 cells.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),pass,direction:d,crop,measurement:report.samples.find(s=>s.pass===pass&&s.direction===d)});
}
fs.writeFileSync(out+'/ambient-comparison.png',encode(sheet),{flag:'wx'});fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Exact unscaled crops, no exposure or retouch. Columns = eight views; rows = measured lighting passes, baseline first.',cells},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,passes,captures:cells.length}));
