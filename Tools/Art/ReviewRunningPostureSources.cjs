// Read-only comparison of pre-composition motion cells and the actual runtime PNGs.
const fs=require('fs'),path=require('path');const {decode,encode,blank,names}=require('./BuildPixelMotionAssets.cjs');
const {normalize,meta}=require('./AuditMotionArtifactSources.cjs');const {parts}=require('./AuditHandPixels.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh diagnosis folder required.');fs.mkdirSync(out,{recursive:true});const entries=[];
for(let d=0;d<8;d++){
 const sheet=blank(1280,320);
 for(let f=0;f<8;f++){
  const info=meta.frames.find(e=>e.gait==='Run'&&e.direction===d&&e.frame===f),raw=normalize(info),current=decode(info.path);
  for(const [row,im]of [raw,current].entries())for(let y=0;y<160;y++)im.rgba.copy(sheet.rgba,((row*160+y)*sheet.w+f*160)*4,y*160*4,(y+1)*160*4);
  const face=parts(raw,160).filter(c=>c.maxY>95&&c.pixels.length>12).sort((a,b)=>b.maxY-a.maxY)[0];
  entries.push({path:info.path,direction:d,frame:f,headShiftX:info.headShiftX,headShiftY:info.headShiftY,oldCut:info.headShiftY+84,rawFace:face?{x:[face.minX,face.maxX],y:[face.minY,face.maxY],pixels:face.pixels.length}:null});
  fs.writeFileSync(path.join(out,'raw-Run_'+names[d]+'_'+f+'.png'),encode(raw),{flag:'wx'});
 }
 fs.writeFileSync(path.join(out,'Run_'+names[d]+'.png'),encode(sheet),{flag:'wx'});
}
fs.writeFileSync(path.join(out,'index.json'),JSON.stringify({utc:new Date().toISOString(),method:'Raw generated body normalized with the original scale/hip/flight, before approved-head/collar replacement, top row; current game PNGs bottom row. Eight cells0..7, no retouch or resampling. Raw generated heads are diagnosis only, not approved replacements.',entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,frames:entries.length}));
