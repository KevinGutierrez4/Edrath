// Review original/candidate PNG rows only; no sprite edits.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [report,out]=process.argv.slice(2);if(!report||!out||fs.existsSync(out))throw Error('Registration and fresh review directory required.');fs.mkdirSync(out,{recursive:true});
const r=JSON.parse(fs.readFileSync(report)),sheet=blank(1280,640),entries=[];
for(let i=0;i<sheet.rgba.length;i+=4){sheet.rgba[i]=40;sheet.rgba[i+1]=48;sheet.rgba[i+2]=55;sheet.rgba[i+3]=255;}
for(const e of r.entries){const match=e.next.name.match(/^Walk_(Left|Right)_(\d)$/);if(!match)throw Error('Unexpected frame');const f=+match[2],base=match[1]==='Left'?0:2;
 for(let n=0;n<2;n++){const path=n===0?e.path:e.candidate,im=decode(path);if(im.w!==160||im.h!==160)throw Error('Canvas changed');for(let y=0;y<160;y++)for(let x=0;x<160;x++){const k=(y*160+x)*4;if(im.rgba[k+3])im.rgba.copy(sheet.rgba,(((base+n)*160+y)*1280+f*160+x)*4,k,k+4);}entries.push({path,sha256:crypto.createHash('sha256').update(fs.readFileSync(path)).digest('hex'),row:base+n,column:f});}
}
fs.writeFileSync(out+'/before-after.png',encode(sheet),{flag:'wx'});fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),method:'Unscaled source RGBA. Rows Left before/after, Right before/after. Columns frame0..7.',entries},null,2)+'\n',{flag:'wx'});
