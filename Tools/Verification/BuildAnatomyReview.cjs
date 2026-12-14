'use strict';
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank,pixel,put}=require('../Art/BuildPixelMotionAssets.cjs');
const root='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion',native=root+'/Evidence/WindowsPlayer',runtimeOnly=process.argv.includes('--runtime-only'),out=root+(runtimeOnly?'/RuntimeReview':'/FinalReview');
if(fs.existsSync(out))throw Error('Fresh review only');
if(!runtimeOnly){const result=JSON.parse(fs.readFileSync(native+'/result.json')),exit=JSON.parse(fs.readFileSync(native+'/exit.json'));if(!result.success||exit.code!==0)throw Error('Wait for real successful executable first');}
fs.mkdirSync(out);const index=[];const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
function cell(sheet,file,column,row,crop,width,height){const im=decode(file);for(let y=0;y<height;y++)for(let x=0;x<width;x++)put(sheet,column*width+x,sheet.h-1-(row*height+y),pixel(im,crop[0]+x,im.h-1-(crop[1]+y)));index.push({file,sha256:hash(file),column,row,cropTopLeft:[...crop,width,height]});}
function save(name,im){fs.writeFileSync(out+'/'+name,encode(im),{flag:'wx'});}
for(const mode of runtimeOnly?[]:['Unarmed','Staff','Axe','Rapier','Bow']){const sheet=blank(2560,1360);for(let row=0;row<4;row++)for(let d=0;d<8;d++){const file=native+'/50-'+mode+'-'+(row%2?'Run':'Walk')+'-heading'+d+'-cam'+(row<2?0:90)+'.png';const im=decode(file);if(im.w!==1280||im.h!==720)throw Error('Reinspect native framing');cell(sheet,file,d,row,[480,180],320,340);}save(mode+'-native-motion.png',sheet);}
const sources=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')).sources;
for(let look=0;look<(runtimeOnly?0:3);look++)for(const group of ['Unarmed','Staff','Axe','Rapier','Bow']){
 const files=fs.readdirSync(native).filter(p=>p.startsWith('anatomy-look'+look+'-')&&p.endsWith('.png')&&!p.endsWith('-composite.png')).filter(p=>group==='Unarmed'?!/-(Staff|Axe|Rapier|Bow)_/.test(p):p.startsWith('anatomy-look'+look+'-'+group+'_')).sort();
 const sheet=blank(1280,Math.ceil(files.length/4)*340);files.forEach((p,i)=>cell(sheet,native+'/'+p,i%4,Math.floor(i/4),[480,180],320,340));save('look'+look+'-'+group+'-native-poses.png',sheet);
}
const folder=process.argv[2];if(!folder)throw Error('Explicit completed runtime-neck output required');
const neckIndex=JSON.parse(fs.readFileSync(folder+'/index.json'));if(neckIndex.rows.length!==2112)throw Error('Incomplete runtime atlas');
for(const family of ['Idle','Walk','Run','Attack','Dodge','Hurt','Death','Staff','Axe','Rapier','Bow']){
 const sheet=blank(1920,560);
 for(let look=0;look<3;look++){const im=decode(folder+'/look'+look+'-'+family+'.png');for(let d=0;d<8;d++)for(let f=0;f<8;f++){
  const s=sources.find(s=>s.name===family+'_'+['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'][d]+'_'+f),w=s.embedded?256:160,cx=Math.round(s.head[0]),cy=Math.round(s.neck[1]);
  for(let y=0;y<70;y++)for(let x=0;x<80;x++)put(sheet,look*640+f*80+x,(7-d)*70+y,pixel(im,f*256+(256-w)/2+cx-40+x,(7-d)*192+cy-30+y));
 }}save(family+'-runtime-three-looks.png',sheet);
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),native:runtimeOnly?null:native,neck:folder,runtimeOnly,method:'Unscaled crops, no retouch. Motion columns headings0..7; rows Walk/Run camera0 thenWalk/Run camera90. Runtime neck: three look panels left-to-right, eight views top-to-bottom, eight frames across. Native diagnostic poses are not independent combat activations.',index},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({sheets:runtimeOnly?11:31,crops:index.length,out}));
