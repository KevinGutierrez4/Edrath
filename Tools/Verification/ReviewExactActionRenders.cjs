// Exact unscaled crops of actual Unity camera captures; originals remain available in the index.
const fs=require('fs'),path=require('path'),crypto=require('crypto');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing capture folder and fresh review folder required.');fs.mkdirSync(out,{recursive:true});const death=process.argv.includes('--death');
const views=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'],crop={x:340,y:70,w:280,h:330},groups=[];
for(let look=0;look<2;look++)for(const action of death?['Death']:['Attack','Dodge','Hurt']){
 const sheet=blank(crop.w*4,crop.h*(death?8:4)),cells=[];let n=0;
 for(let d=0;d<8;d++)for(const frame of death?[2,4,6,7]:[2,4]){
  const file=source+'/look'+look+'-'+action+'_'+views[d]+'_'+frame+'.png',im=decode(file);if(im.w!==960||im.h!==540)throw Error('Unexpected logical capture size');
  for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((Math.floor(n/4)*crop.h+y)*sheet.w+n%4*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
  cells.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),direction:d,frame,cell:n,crop});n++;
 }
 const file='look'+look+'-'+action+'.png';fs.writeFileSync(out+'/'+file,encode(sheet),{flag:'wx'});groups.push({look,action,file,cells});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Exact source pixels, unscaled crops only; no retouch, no hidden renderers. Each group reads left-to-right/top-to-bottom: direction 0 frame 2/4, direction 1 frame 2/4, etc.',groups},null,2)+'\n',{flag:'wx'});fs.writeFileSync(out+'/index.html','<!doctype html><meta charset="utf-8"><title>Revisión de renders reales</title><style>body{background:#11151d;color:#d9dfc4;font:16px system-ui}img{max-width:100%;image-rendering:pixelated}a{color:#93aaac}</style><h1>Renders reales: cabezas y brazos</h1><p>Recortes sin reescalar ni retocar. Ocho vistas, fotogramas 2/4. Apariencia original 0, modular 1. Originales y coordenadas en index.json.</p>'+groups.map(g=>'<h2>'+g.look+' '+g.action+'</h2><img src="'+g.file+'">').join(''),{flag:'wx'});console.log(JSON.stringify({out,images:groups.reduce((s,g)=>s+g.cells.length,0),sheets:groups.length}));
