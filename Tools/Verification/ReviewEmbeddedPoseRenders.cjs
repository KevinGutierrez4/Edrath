// Exact camera crops: all eight source poses, eight views, default and isolated shirt.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing capture folder and fresh review folder required.');fs.mkdirSync(out,{recursive:true});
const views=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'],crop={x:280,y:70,w:400,h:330},groups=[];
for(const weapon of ['Staff','Axe','Rapier','Bow'])for(const phase of ['default','shirt']){
 const sheet=blank(crop.w*8,crop.h*8),cells=[];
 for(let frame=0;frame<8;frame++)for(let direction=0;direction<8;direction++){
  const file=source+'/'+phase+'-'+weapon+'_'+views[direction]+'_'+frame+'.png',im=decode(file);if(im.w!==960||im.h!==540)throw Error('Unexpected logical capture size');
  for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((frame*crop.h+y)*sheet.w+direction*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
  cells.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),direction,frame,crop});
 }
 const file=weapon+'-'+phase+'.png';fs.writeFileSync(out+'/'+file,encode(sheet),{flag:'wx'});groups.push({weapon,phase,file,cells});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Unscaled exact camera crops. Columns views 0..7; rows source poses 0..7. Diagnostic source sampling, not actual attack timing.',groups},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,groups:groups.length,captures:512}));
