// Head/shoulder crops of the 65 affected actual default renders, before beside after.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [comparison,out]=process.argv.slice(2);if(!comparison||!out||fs.existsSync(out))throw Error('Comparison and fresh review directory required.');fs.mkdirSync(out,{recursive:true});
const data=JSON.parse(fs.readFileSync(comparison)),crop={x:350,y:60,w:260,h:240},groups=[];
for(const weapon of ['Staff','Axe','Rapier','Bow']){
 const selected=data.rows.filter(r=>r.expectedChange&&r.file.startsWith('default-'+weapon+'_')),columns=8,rows=Math.ceil(selected.length*2/columns),sheet=blank(columns*crop.w,rows*crop.h),cells=[];
 for(let n=0;n<selected.length;n++)for(let k=0;k<2;k++){
  const i=n*2+k,phase=k?'after':'before',file=data[phase]+'/'+selected[n].file,im=decode(file);
  for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((Math.floor(i/columns)*crop.h+y)*sheet.w+i%columns*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
  cells.push({file,phase,cell:i,crop,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex')});
 }
 const file=weapon+'-head-residues-before-after.png';fs.writeFileSync(out+'/'+file,encode(sheet),{flag:'wx'});groups.push({weapon,file,cells});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),comparison,method:'Unscaled original camera crops. Adjacent pairs before/after, four pairs per row. Only affected frames; all 382 controls byte-identical. Shirt changes checked numerically against the same region.',groups},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,groups:groups.length,affectedPairs:groups.reduce((n,g)=>n+g.cells.length/2,0)}));
