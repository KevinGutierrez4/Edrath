// Native screenshot crops only. No image resampling or production art edits.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing source and fresh output required.');
const trace=fs.readFileSync(path.join(source,'orbit-motion.jsonl'),'utf8').trim().split('\n').map(JSON.parse);
if(trace.length!==80||trace.some(r=>r.effects))throw Error('Expected80 motion samples without movement-only combat effects.');
fs.mkdirSync(out,{recursive:true});const entries=[],crop={x:360,y:120,w:560,h:460};
for(const equipment of ['Unarmed','Staff','Axe','Rapier','Bow'])for(const gait of ['Walk','Run']){
 const group=equipment+'-'+gait,sheet=blank(crop.w*4,crop.h*2);
 for(let d=0;d<8;d++){
  const row=trace.find(r=>r.equipment===equipment&&r.gait===gait&&r.heading===d);if(!row)throw Error('Missing '+group+' '+d);
  const file=path.join(source,'orbit-motion-'+group+'-'+d+'.png'),im=decode(file);if(im.w!==1280||im.h!==720)throw Error('Inspect new actual dimensions.');
  for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((Math.floor(d/4)*crop.h+y)*sheet.w+(d%4)*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
  entries.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),sheet:group,row:Math.floor(d/4),column:d%4,crop,...row});
 }
 fs.writeFileSync(path.join(out,group+'.png'),encode(sheet),{flag:'wx'});
}
fs.writeFileSync(path.join(out,'index.json'),JSON.stringify({utc:new Date().toISOString(),source,method:'Unscaled native crops; camera yaw/pitch and actor sample preserved. Columns0..3 first row,4..7 second.',entries},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({out,images:entries.length,sheets:10}));
