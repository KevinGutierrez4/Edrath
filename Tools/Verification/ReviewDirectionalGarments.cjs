// Native rendered pixels only: no resampling, repaint or visibility changes.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');const [source,out]=process.argv.slice(2);
if(!source||!out||fs.existsSync(out))throw Error('Existing renders and fresh target required.');fs.mkdirSync(out,{recursive:true});const views=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'],groups=[];
for(const kind of ['Lower','Boots','Capes','Shoulders'])for(let v=1;v<=(kind==='Lower'?4:3);v++){
 if(!fs.existsSync(source+'/'+kind+v+'-Idle_Front_2.png'))continue;
 const sheet=blank(1760,1650),entries=[];
 for(let row=0;row<5;row++)for(let d=0;d<8;d++){
  const action=['Idle','Walk','Run','Attack','Hurt'][row],file=source+'/'+kind+v+'-'+action+'_'+views[d]+'_2.png',im=decode(file);if(im.w!==960||im.h!==540)throw Error('Observed render dimensions required.');
  for(let y=0;y<330;y++)im.rgba.copy(sheet.rgba,((row*330+y)*sheet.w+d*220)*4,((y+70)*im.w+370)*4,((y+70)*im.w+590)*4);
  entries.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),row,view:d,action,crop:[370,70,220,330]});
 }
 const image=kind+v+'.png';fs.writeFileSync(out+'/'+image,encode(sheet),{flag:'wx'});groups.push({kind,variant:v,image,entries});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Unscaled exact crops. Columns eight views; rows Idle/Walk/Run/Attack/Hurt, frame2. Diagnostic source poses, not combat activations.',groups},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({groups:groups.length,images:groups.reduce((n,g)=>n+g.entries.length,0),out}));
