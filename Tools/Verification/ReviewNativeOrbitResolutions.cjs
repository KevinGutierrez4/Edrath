const fs=require('fs'),path=require('path'),crypto=require('crypto');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing native folder and fresh output required.');fs.mkdirSync(out,{recursive:true});const entries=[];
const sizes=[[1280,960],[1920,1080],[2560,1080],[900,1600]],weapons=['Staff','Axe','Rapier','Bow'];
for(const [w,h] of sizes){const cw=500,ch=600,sheet=blank(cw*4,ch);
 for(let i=0;i<4;i++){
  const file=path.join(source,'orbit-'+weapons[i]+'-'+w+'x'+h+'.png'),im=decode(file);if(im.w!==w||im.h!==h)throw Error('Actual dimensions differ.');
  const crop={x:Math.floor(w/2-cw/2),y:Math.floor(h/2-ch/2),w:cw,h:ch};
  let magenta=0;for(let p=0;p<im.rgba.length;p+=4)if(im.rgba[p]>=250&&im.rgba[p+1]<=5&&im.rgba[p+2]>=250)magenta++;
  for(let y=0;y<ch;y++)im.rgba.copy(sheet.rgba,(y*sheet.w+i*cw)*4,((crop.y+y)*w+crop.x)*4,((crop.y+y)*w+crop.x+cw)*4);
  entries.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),actual:[w,h],crop,errorMagentaPixels:magenta,weapon:weapons[i],column:i});
 }
 fs.writeFileSync(path.join(out,w+'x'+h+'.png'),encode(sheet),{flag:'wx'});
}
fs.writeFileSync(path.join(out,'index.json'),JSON.stringify({utc:new Date().toISOString(),source,method:'Exact unscaled center crops of16 offscreen real player camera renders; no UI. Not four physical native window sizes.',entries,success:entries.every(x=>x.errorMagentaPixels===0)},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,captures:entries.length,magenta:entries.reduce((s,x)=>s+x.errorMagentaPixels,0)}));
