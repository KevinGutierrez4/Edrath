// Exact camera/source comparisons; no resampling, alignment warp or source mutation.
const fs=require('fs'),path=require('path'),crypto=require('crypto');process.chdir(path.resolve(__dirname,'../..'));
const {decode,encode,pixel,put,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const root='Docs/DevelopmentRoadmap/Phase2Review/R1Correction',passName=process.argv[2]||'02',out=root+'/Comparisons'+(passName==='01'?'':passName);if(!/^\d{2}$/.test(passName))throw Error('Two-digit fresh version required');fs.mkdirSync(out,{recursive:true});
const old=root+'/Evidence/play-20261108T195126039',current=root+'/Evidence/play-20261108T195956220',rows=[];
for(let look=0;look<2;look++)for(const move of ['Basic','Strong','Special']){
 const sheet=blank(1856,620);for(let pass=0;pass<2;pass++)for(let slot=0;slot<8;slot++){
  const p=(pass?current:old)+'/look'+look+'-Axe_'+move+'_Front-slot'+slot+'-world.png',im=decode(p);
  for(let y=0;y<310;y++)for(let x=0;x<232;x++)put(sheet,slot*232+x,(1-pass)*310+309-y,pixel(im,364+x,im.h-1-(88+y)));
  rows.push({file:p,comparison:out+'/look'+look+'-'+move+'-before-after.png',pass:pass?'after':'before',look,move,slot,cropTopLeft:[364,88,232,310],sha256:crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex')});
 }
 fs.writeFileSync(out+'/look'+look+'-'+move+'-before-after.png',encode(sheet),{flag:'wx'});
}
const source='Assets/Game/Art/Phase3Weapons_v001/Poses/Axe_Front_0.png',a=decode('.phase-backups/R1Before_20261108_01/'+source),b=decode(source),full=blank(1536,384);
for(let y=0;y<192;y++)for(let x=0;x<256;x++){
 const p=pixel(a,x,y)||Buffer.from([12,20,24,255]),q=pixel(b,x,y)||Buffer.from([12,20,24,255]);
 const map=p.equals(q)?Buffer.from([35,44,49,255]):Buffer.from([241,156,86,255]);
 for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++){put(full,x*2+xx,y*2+yy,p);put(full,512+x*2+xx,y*2+yy,q);put(full,1024+x*2+xx,y*2+yy,map);}
}
fs.writeFileSync(out+'/full-source-and-change-map.png',encode(full),{flag:'wx'});
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),method:'Camera comparisons:top row before,bottom after; eight actual clip slots left to right. Unscaled232x310 crops. Full source:before,after,change map at integer2x; the orange map is diagnostic only. Other unpatched poses are deliberately shown, not hidden.',rows},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({clipComparisons:6,originalCameraImages:rows.length,sourceComparison:out+'/full-source-and-change-map.png'}));
