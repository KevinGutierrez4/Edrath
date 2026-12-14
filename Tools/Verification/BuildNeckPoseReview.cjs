// Diagnostic contact sheets from Unity composites; no writes to game artwork.
const fs=require('fs'),path=require('path'),{decode,encode,blank,pixel,put}=require('../Art/BuildPixelMotionAssets.cjs');const [before,after,atlas,out]=process.argv.slice(2);if(!out||fs.existsSync(out))throw Error('Before/after actual512 renders,2112 atlas samples and fresh output required');
const reports=[before,after].map(p=>JSON.parse(fs.readFileSync(p+'/index.json'))),all=JSON.parse(fs.readFileSync(atlas+'/index.json')),parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));if(reports.some(r=>r.entries.length!==512)||all.rows.length!==2112)throw Error('Incomplete executed capture matrix');fs.mkdirSync(out,{recursive:true});const index=[];
for(const weapon of ['Staff','Axe','Rapier','Bow'])for(const look of [0,1]){
 const sheet=blank(8*128,16*144);for(let d=0;d<8;d++)for(let pose=0;pose<8;pose++)for(let stage=0;stage<2;stage++){
  const r=reports[stage].entries.find(r=>r.weapon===weapon&&r.look===look&&r.direction===d&&r.pose===pose),file=[before,after][stage]+'/'+r.file+'-composite.png',im=decode(file),s=parts.sources.find(s=>s.name===r.source),cx=Math.round(s.neck[0]),cy=Math.round(s.neck[1]);
  for(let y=0;y<72;y++)for(let x=0;x<64;x++){let p=pixel(im,cx-32+x,cy-20+y)||Buffer.from([48,55,62,255]);for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,pose*128+x*2+xx,(15-(d*2+stage))*144+y*2+yy,p);}
  index.push({file,source:r.source,look,stage:stage?'after':'before',crop:[cx-32,cy-20,64,72],scale:2});
 }fs.writeFileSync(out+'/'+weapon+'-look'+look+'-before-after.png',encode(sheet),{flag:'wx'});
}
for(const group of [...new Set(all.rows.map(r=>r.group))])for(let look=0;look<3;look++){
 const file=atlas+'/look'+look+'-'+group+'.png',im=decode(file),sheet=blank(8*64,8*72);for(const r of all.rows.filter(r=>r.group===group&&r.look===look)){
  const s=parts.sources.find(s=>s.name===r.source),ox=r.frame*256+(256-(s.embedded?256:160))/2,oy=(7-r.direction)*192;
  for(let y=0;y<72;y++)for(let x=0;x<64;x++)put(sheet,r.frame*64+x,(7-r.direction)*72+y,pixel(im,ox+Math.round(s.neck[0])-32+x,oy+Math.round(s.neck[1])-20+y)||Buffer.from([48,55,62,255]));
 }fs.writeFileSync(out+'/'+group+'-look'+look+'-neck.png',encode(sheet),{flag:'wx'});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),before,after,atlas,scope:'512 before/after runtime composites and704 sources x3 appearances. Poses sampled diagnostically; actual gameplay checked separately. Neck crops are integer aligned, twofold duplication only for before/after; original captures retained.',index},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,beforeAfterSheets:8,allSourceSheets:33,comparisons:index.length}));
