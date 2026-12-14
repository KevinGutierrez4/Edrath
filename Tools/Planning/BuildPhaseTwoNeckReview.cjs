// Diagnostic crops of actual runtime composites. Alpha-zero pixels receive a matte for inspection only.
const fs=require('fs'),path=require('path');const {decode,encode,blank,pixel,put}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Complete captured source and fresh output required');
const report=JSON.parse(fs.readFileSync(source+'/index.json','utf8')),parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json','utf8'));
if(report.rows.length!==2112)throw Error('Complete704x3 capture matrix required');fs.mkdirSync(out,{recursive:true});
const index=[];const matte=Buffer.from([12,20,24,255]);
for(const group of [...new Set(report.rows.map(r=>r.group))])for(let look=0;look<3;look++){
 const file=source+'/look'+look+'-'+group+'.png',image=decode(file),sheet=blank(1024,1152),samples=[];
 for(const r of report.rows.filter(r=>r.group===group&&r.look===look)){
  const s=parts.sources.find(s=>s.name===r.source);if(!s)throw Error(r.source);
  const ox=r.frame*256+(256-(s.embedded?256:160))/2,oy=(7-r.direction)*192,cx=Math.round(s.neck[0]),cy=Math.round(s.neck[1]);
  for(let y=0;y<72;y++)for(let x=0;x<64;x++){const p=pixel(image,ox+cx-32+x,oy+cy-20+y)||matte;for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,r.frame*128+x*2+xx,(7-r.direction)*144+y*2+yy,p);}
  samples.push({source:r.source,direction:r.direction,frame:r.frame,cropBottomOrigin:[cx-32,cy-20,64,72]});
 }
 const output=group+'-look'+look+'-neck.png';fs.writeFileSync(out+'/'+output,encode(sheet),{flag:'wx'});index.push({source:file,file:output,look,group,samples});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,method:'Exact source neck crops, integer2x duplication; alpha0 represented on opaque #0c1418 matte. No visible source pixel retouched, no runtime asset changed. Rows direction0..7; columns frame0..7. These crops exclude feet and weapon tips; complete world/native captures are separate.',sheets:index},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({sheets:index.length,samples:report.rows.length,out}));
