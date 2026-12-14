const fs=require('fs');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing native capture source and fresh output required');
const report=JSON.parse(fs.readFileSync(source+'/index.json'));if(report.entries.length!==336)throw Error('336 actual native captures required');fs.mkdirSync(out,{recursive:true});
const files=[],crop={x:40,y:35,w:80,h:100},scale=3,modes=[0,2,5];
for(const option of [...new Set(report.entries.map(e=>e.option))])for(const value of [...new Set(report.entries.filter(e=>e.option===option).map(e=>e.value))]){
 const entries=report.entries.filter(e=>e.option===option&&e.value===value),sheet=blank(crop.w*8*scale,crop.h*3*scale);if(entries.length!==24)throw Error('Incomplete option');
 for(const e of entries){const im=decode(source+'/'+e.file),row=modes.indexOf(e.mode);if(im.w!==160||im.h!==160||row<0)throw Error('Unexpected native sample');
  for(let y=0;y<crop.h;y++)for(let x=0;x<crop.w;x++)for(let yy=0;yy<scale;yy++)for(let xx=0;xx<scale;xx++){const a=((crop.y+y)*im.w+crop.x+x)*4,b=((row*crop.h*scale+y*scale+yy)*sheet.w+e.direction*crop.w*scale+x*scale+xx)*4;if(im.rgba[a+3]===0){sheet.rgba[b]=12;sheet.rgba[b+1]=20;sheet.rgba[b+2]=24;sheet.rgba[b+3]=255;}else im.rgba.copy(sheet.rgba,b,a,a+4);}
 }
 const file=entries[0].file.split('-d')[0]+'.png';fs.writeFileSync(out+'/'+file,encode(sheet),{flag:'wx'});files.push({option,value,file,entries});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,crop,scale,method:'Exact native texels, nearest3x. Alpha0 shown on opaque #0c1418. Columns eight views; rows idle/run/fixed charge inspection. Originals unchanged.',files},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({sheets:files.length,samples:336,out}));
