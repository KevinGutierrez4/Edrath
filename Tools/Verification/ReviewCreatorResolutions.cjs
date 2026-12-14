// Exact crops of the four real GameView resolutions, using the creator's existing anchors.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing capture folder and fresh output folder required.');fs.mkdirSync(out,{recursive:true});
const sizes=[[1280,960],[1920,1080],[2560,1080],[900,1600]],weapons=['Staff','Axe','Rapier','Bow'],sheet=blank(280*4,320*4),entries=[];
for(let row=0;row<4;row++)for(let col=0;col<4;col++){
 const [w,h]=sizes[row],file=source+'/'+weapons[col]+'-'+w+'x'+h+'.png',im=decode(file);if(im.w!==w||im.h!==h)throw Error('Actual dimensions differ: '+file);
 const scale=Math.min(w/900,h/720),x0=Math.round(w/2+296.4*scale-140),y0=Math.round(h/2-153*scale-160);
 for(let y=0;y<320;y++)im.rgba.copy(sheet.rgba,((row*320+y)*sheet.w+col*280)*4,((y0+y)*w+x0)*4,((y0+y)*w+x0+280)*4);
 entries.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),actual:[w,h],crop:[x0,y0,280,320],row,column:col});
}
fs.writeFileSync(out+'/four-resolutions.png',encode(sheet),{flag:'wx'});fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Unscaled native PNG crops. Rows 1280x960/1920x1080/2560x1080/900x1600; columns Staff/Axe/Rapier/Bow. Portrait anchor follows existing Canvas Expand and panel bounds.',entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,captures:entries.length}));
