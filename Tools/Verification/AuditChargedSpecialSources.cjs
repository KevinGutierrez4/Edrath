const fs=require('fs'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh output required');fs.mkdirSync(out,{recursive:true});
const poses=JSON.parse(fs.readFileSync('Assets/Game/Art/Phase3Weapons_v001/poses.json')),files=[];
for(const weapon of ['Staff','Axe','Rapier','Bow']){
 const entries=poses.frames.filter(e=>e.weapon===weapon),sheet=blank(256*8,192*8);
 for(let i=0;i<sheet.rgba.length;i+=4){sheet.rgba[i]=12;sheet.rgba[i+1]=20;sheet.rgba[i+2]=24;sheet.rgba[i+3]=255;}
 for(const e of entries){const im=decode(e.path);if(im.w!==256||im.h!==192)throw Error('Unexpected canvas');for(let y=0;y<192;y++)for(let x=0;x<256;x++){const a=(y*256+x)*4,b=((e.pose*192+y)*sheet.w+e.direction*256+x)*4;if(im.rgba[a+3])im.rgba.copy(sheet.rgba,b,a,a+4);}}
 const file=weapon+'-all-poses.png';fs.writeFileSync(out+'/'+file,encode(sheet),{flag:'wx'});files.push({file,entries});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),method:'Exact source pixels on matte #0c1418. Columns eight views; rows poses0..7. Strong uses0/3/4/5 and specials0/6/7/2; charge Staff/Bow uses3. Not runtime action evidence.',files},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,sheets:4,poses:256,example:poses.frames.find(e=>e.weapon==='Axe'&&e.direction===4&&e.pose===5)}));
