// QA crops of captured frames. No scaling, repainting or production art writes.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing capture folder and fresh review folder required.');
const names=fs.readdirSync(source).filter(n=>/^mouse-view-\d+\.png$/.test(n)).sort();if(names.length!==8)throw Error('Eight actual orbit views required.');
fs.mkdirSync(out,{recursive:true});const crop={x:700,y:350,w:420,h:450},sheet=blank(crop.w*4,crop.h*2),entries=[];
names.forEach((name,k)=>{const file=path.join(source,name),im=decode(file);if(im.w!==1920||im.h!==1080)throw Error('Expected observed 1920x1080 frames.');
for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((Math.floor(k/4)*crop.h+y)*sheet.w+k%4*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
entries.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),direction:Number(name.match(/\d+/)[0]),crop,row:Math.floor(k/4),column:k%4});});
fs.writeFileSync(path.join(out,'eight-views.png'),encode(sheet),{flag:'wx'});fs.writeFileSync(path.join(out,'index.json'),JSON.stringify({utc:new Date().toISOString(),method:'Native unscaled QA crops',entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,images:entries.length}));
