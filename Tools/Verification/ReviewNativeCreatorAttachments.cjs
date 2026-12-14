// Exact native screenshots -> inspection crops. No resampling or runtime art edits.
const fs=require('fs'),crypto=require('crypto');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing native captures and fresh target required.');fs.mkdirSync(out,{recursive:true});
const entries=[];
for(const weapon of ['Staff','Axe','Rapier','Bow']){
 const sheet=blank(260*4,320*3);
 for(let row=0;row<3;row++)for(let col=0;col<4;col++){
  const mode=[0,3,5][row],view=[0,2,4,6][col],file=source+'/64-creator-right-'+weapon+'-view'+view+'-mode'+mode+'.png',im=decode(file);
  if(im.w!==1280||im.h!==720)throw Error('Inspect crop for new native dimensions.');
  const x=820,y=0,w=260,h=320;
  for(let yy=0;yy<h;yy++)im.rgba.copy(sheet.rgba,((row*h+yy)*sheet.w+col*w)*4,((y+yy)*im.w+x)*4,((y+yy)*im.w+x+w)*4);
  entries.push({weapon,mode,view,file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),actual:[im.w,im.h],crop:[x,y,w,h],row,column:col});
 }
 fs.writeFileSync(out+'/'+weapon+'.png',encode(sheet),{flag:'wx'});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Native unscaled RGBA crops. Columns views0/2/4/6; rows idle/attack/charge.',entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({images:entries.length,out}));
