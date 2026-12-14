const fs=require('fs'),crypto=require('crypto');
const {normalize,meta}=require('./AuditMotionArtifactSources.cjs'),{decode,encode,pixel}=require('./BuildPixelMotionAssets.cjs'),{registerProfileHead}=require('./MotionHeadRegistration.cjs');
const dir='Docs/Verification/MotionArtifacts/registration-candidate-01';if(fs.existsSync(dir))throw Error('Preserve previous candidate.');fs.mkdirSync(dir,{recursive:true});
const sha=b=>crypto.createHash('sha256').update(b).digest('hex'),entries=[];
for(const frame of meta.frames.filter(f=>f.gait==='Run'&&f.direction===6)){
 const image=normalize(frame),approved=decode(meta.sourceSprites[6].path),registration=registerProfileHead(image,approved,frame.headShiftX);
 let identity=0;for(let y=92;y<128;y++)for(let x=0;x<96;x++){const p=pixel(approved,x,y);if(p){identity++;const q=pixel(image,x+frame.headShiftX,y+registration.dy);if(!q||!q.equals(p))throw Error('Identity altered.');}}
 const bytes=encode(image),candidate=dir+'/'+require('path').basename(frame.path);fs.writeFileSync(candidate,bytes);
 entries.push({path:frame.path,candidate,before:frame.sha256,after:sha(bytes),oldHeadShiftY:frame.headShiftY,newHeadShiftY:registration.dy,headShiftX:frame.headShiftX,approvedHeadPixels:identity,registration});
}
fs.writeFileSync(dir+'/registration.json',JSON.stringify({utc:new Date().toISOString(),method:'Register existing approved head/collar to the source face neck cut; source body below cut unchanged; preserve all eight poses, pivots, palette and clips.',entries},null,2)+'\n');console.log(JSON.stringify({dir,frames:entries.length}));
