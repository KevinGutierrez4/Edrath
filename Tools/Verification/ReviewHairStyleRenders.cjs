// Review actual Unity renders without scaling, retouching or hiding renderers.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Actual capture source and fresh output required.');fs.mkdirSync(out,{recursive:true});
const views=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'],actions=['Idle','Walk','Run','Dodge'],crop={x:370,y:70,w:220,h:330},groups=[];
for(let style=3;style<=8;style++){
 const sheet=blank(crop.w*8,crop.h*4),cells=[];
 for(let row=0;row<4;row++)for(let d=0;d<8;d++){
  const file=source+'/hair'+style+'-'+actions[row]+'_'+views[d]+'_2.png',im=decode(file);if(im.w!==960||im.h!==540)throw Error('Wrong actual render size');
  for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((row*crop.h+y)*sheet.w+d*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
  cells.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),style,direction:d,action:actions[row],frame:2,crop});
 }
 const file='hair'+style+'.png';fs.writeFileSync(out+'/'+file,encode(sheet),{flag:'wx'});groups.push({style,file,cells});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Unscaled exact crops. Eight columns = directional views; four rows = Idle, Walk, Run, Dodge; frame 2. Source PNGs are retained.',groups},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,images:groups.reduce((n,g)=>n+g.cells.length,0),sheets:groups.length}));
