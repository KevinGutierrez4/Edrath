// Inspection sheets only; never changes runtime art. Classifications are human-readable evidence.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,pixel,put,blank,names}=require('./BuildPixelMotionAssets.cjs');
const dir='Docs/DevelopmentRoadmap/Phase2Review/R1Correction/RelatedPoses';fs.mkdirSync(dir,{recursive:true});
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const old=JSON.parse(fs.readFileSync('ArtDirection/candidates/Phase3Weapons_v001/neck-registration-v001.json')).entries;
const rows=[];for(let d=0;d<8;d++){
 const sheet=blank(1152,128);const sources=[parts.sources.find(s=>s.name==='Idle_'+names[d]+'_0'),...Array.from({length:8},(_,f)=>parts.sources.find(s=>s.name==='Axe_'+names[d]+'_'+f))];
 sources.forEach((s,c)=>{const im=decode(s.path),cx=Math.round(s.head[0]),cy=Math.round(s.head[1])-24;for(let y=0;y<64;y++)for(let x=0;x<64;x++){const p=pixel(im,cx-32+x,cy-32+y)||Buffer.from([12,20,24,255]);for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,c*128+x*2+xx,y*2+yy,p);}if(c)rows.push({name:s.name,path:s.path,sha256:crypto.createHash('sha256').update(fs.readFileSync(s.path)).digest('hex'),previouslyRegistered:old.some(e=>e.name===s.name),file:dir+'/'+names[d]+'.png',column:c});});
 fs.writeFileSync(dir+'/'+names[d]+'.png',encode(sheet),{flag:'wx'});
}fs.writeFileSync(dir+'/index.json',JSON.stringify({utc:new Date().toISOString(),method:'Reference then poses0..7, registered head crop, uniform integer2x. No pixel edit. Existing55-pose correction covers21 Axe sources;43 are outside it.',rows},null,2)+'\n',{flag:'wx'});
