// Candidate only. Production source bytes remain untouched.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,names,pixel}=require('./BuildPixelMotionAssets.cjs');
const {normalize,meta}=require('./AuditMotionArtifactSources.cjs');
const {registerRunningHead}=require('./MotionPostureRegistration.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh candidate directory required.');fs.mkdirSync(out,{recursive:true});
const sources=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')).sources;
const donors=JSON.parse(fs.readFileSync('Assets/Game/Art/VisualRefinement_v002/HeadAnchors_v002/anchors.json')).entries;
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const entries=[];
for(const f of meta.frames.filter(f=>f.gait==='Run')){
 const source=sources.find(s=>s.path===f.path),donor=donors.find(s=>s.direction===f.direction);if(!source||!donor)throw Error('Missing existing source/head anchor.');
 const raw=normalize(f),before=decode(f.path),reg=registerRunningHead(raw,source,decode(donor.path),donor),candidate=out+'/'+path.basename(f.path);fs.writeFileSync(candidate,encode(raw),{flag:'wx'});
 const protectedDifferences=[],handDifferences=[];
 for(let y=0;y<Math.floor(reg.protectedBelow);y++)for(let x=0;x<160;x++){const k=((159-y)*160+x)*4;if(!raw.rgba.subarray(k,k+4).equals(before.rgba.subarray(k,k+4)))protectedDifferences.push([x,y]);}
 for(const h of [source.left,source.right])for(let y=Math.floor(h[1])-3;y<Math.floor(h[1])+5;y++)for(let x=Math.floor(h[0])-4;x<Math.floor(h[0])+5;x++){const k=((159-y)*160+x)*4;if(!raw.rgba.subarray(k,k+4).equals(before.rgba.subarray(k,k+4)))handDifferences.push([x,y]);}
 entries.push({path:f.path,before:sha(f.path),candidate,after:sha(candidate),direction:f.direction,frame:f.frame,donor:donor.path,original:{name:source.name,head:source.head,cut:source.cut,left:source.left,right:source.right,neck:source.neck,waist:source.waist,torso:source.torso},...reg,protectedDifferences,handDifferences});
}
for(let d=0;d<8;d++){
 const sheet=blank(1280,320);for(let f=0;f<8;f++){const e=entries.find(e=>e.direction===d&&e.frame===f);for(const [row,file]of [e.path,e.candidate].entries()){const im=decode(file);for(let y=0;y<160;y++)im.rgba.copy(sheet.rgba,((row*160+y)*sheet.w+f*160)*4,y*160*4,(y+1)*160*4);}}
 fs.writeFileSync(out+'/Run_'+names[d]+'-before-after.png',encode(sheet),{flag:'wx'});
}
const violations=entries.filter(e=>e.protectedDifferences.length||e.handDifferences.length);
const report={utc:new Date().toISOString(),status:'Candidate only; no promotion or artistic approval',method:'Reuse anatomical head anchors and pose compositor. Keep original normalized source torso instead of pasting a standing head/collar block. Existing palette, hands, lower body and pivots preserved.',entries,violations:violations.map(e=>({path:e.path,body:e.protectedDifferences.length,hands:e.handDifferences.length})),pass:violations.length===0};
fs.writeFileSync(out+'/registration.json',JSON.stringify(report,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,candidates:entries.length,violations:report.violations,angles:entries.map(e=>e.pose.angle)}));
