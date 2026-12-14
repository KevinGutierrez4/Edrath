// Fresh native-window samples only. Keeps original pixels and their coordinates.
const fs=require('fs'),path=require('path'),crypto=require('crypto');process.chdir(path.resolve(__dirname,'../..'));
const {decode,encode,pixel,put,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const root='Docs/DevelopmentRoadmap/Phase2Review/R1Correction',source=root+'/Evidence/WindowsPlayer',out=root+'/NativeMotion';
const result=JSON.parse(fs.readFileSync(source+'/result.json')),exit=JSON.parse(fs.readFileSync(source+'/exit.json'));if(!result.success||exit.code!==0)throw Error('Native verification must actually finish successfully first.');
fs.mkdirSync(out,{recursive:true});const records=[];
for(const label of ['Unarmed','Staff','Axe','Rapier','Bow']){
 const sheet=blank(2560,1360),cells=[];
 for(let row=0;row<4;row++){const angle=row<2?0:90,gait=row%2?'Run':'Walk';for(let d=0;d<8;d++){
  const file=source+'/50-'+label+'-'+gait+'-heading'+d+'-cam'+angle+'.png',im=decode(file);if(im.w!==1280||im.h!==720)throw Error('Native crop contract changed; inspect the new window.');
  for(let y=0;y<340;y++)for(let x=0;x<320;x++)put(sheet,d*320+x,sheet.h-1-(row*340+y),pixel(im,480+x,im.h-1-(180+y)));
  cells.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),row,column:d,camera:angle,gait,cropTopLeft:[480,180,320,340]});
 }}
 const file=out+'/'+label+'-native-motion.png';fs.writeFileSync(file,encode(sheet),{flag:'wx'});records.push({equipment:label,file,cells});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Unscaled crops from1280x720 actual window. Columns headings0..7, rowsWalk/Run camera0 thenWalk/Run camera90. No retouching or renderer removal.',records},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({sheets:5,nativeSamples:160}));
