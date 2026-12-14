'use strict';
// Low-carried-weapon candidates only. No broad historical foreground preservation.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank,pixel,put,apng,names}=require('./BuildPixelMotionAssets.cjs');
const folder=process.argv[2];if(!folder||!folder.startsWith('Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign/Normalized'))throw Error('Explicit candidate normalization folder required');
const fitProportions=process.argv.includes('--fit-proportions'),data=JSON.parse(fs.readFileSync(folder+'/frames.json')),out=folder+(fitProportions?'Canonical02':'Canonical01');if(fs.existsSync(out))throw Error('Fresh candidate registration required');fs.mkdirSync(out+'/Frames',{recursive:true});
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')),skin=new Set(['704b43','a8755f','cea184','edc8a0']),cloth=new Set(['172a25','284235','3f5b42','64805a','273743','3c5362','607a85','93aaac']);
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
function cut(rows){const max=Math.max(...rows.map(r=>r.skin)),at=rows.findIndex(r=>r.skin===max);const viable=rows.slice(at+1).find(r=>r.skin>=2&&r.skin<=7&&r.right-r.left<=8);if(viable)return viable;const nonzero=rows.filter(r=>r.skin>0);if(nonzero.length)return nonzero.at(-1);return null;}
const frames=[],sheets=new Map();for(const source of data.frames){
 let im=decode(source.path);const before={...im,rgba:Buffer.from(im.rgba)},donor=parts.sources.find(s=>s.path===source.donor),approved=decode(source.donor);let join=cut(source.generatedNeckRows);const reference=cut(source.approvedNeckRows);if(!join||!reference)throw Error('No narrow anatomical junction '+source.name);
 let bodyScaleY=1;if(fitProportions){
  const cuts=data.frames.filter(f=>f.direction===source.direction).map(f=>cut(f.generatedNeckRows).y).sort((a,b)=>a-b),median=cuts[Math.floor(cuts.length/2)];bodyScaleY=(reference.y-20)/(median-20);
  const fitted=blank(im.w,im.h),cx=(join.left+join.right)/2;
  for(let y=0;y<fitted.h;y++)for(let x=0;x<fitted.w;x++){const sy=Math.floor((y-20)/bodyScaleY+20+.5),p=pixel(im,x,sy);if(!p)continue;const shoulder=sy<=join.y+3&&Math.abs(x-cx)>8&&cloth.has(p.subarray(0,3).toString('hex'));if(sy<join.y||shoulder)put(fitted,x,y,p);}
  im=fitted;join={...join,y:20+Math.round((join.y-20)*bodyScaleY)};
 }
 const cx=(join.left+join.right)/2,rcx=(reference.left+reference.right)/2,dx=Math.round(cx-rcx),dy=join.y-reference.y,mask=[];
 // Hands of this carry basis are below the cervical band; protect garment shoulder tips.
 for(let y=join.y;y<im.h;y++)for(let x=Math.floor(source.head[0])-28;x<=source.head[0]+28;x++){
  const p=pixel(im,x,y);if(!p)continue;const preserveShoulder=y<=join.y+3&&Math.abs(x-cx)>8&&cloth.has(p.subarray(0,3).toString('hex'));if(!preserveShoulder){mask.push([x,y]);put(im,x,y,Buffer.alloc(4));}
 }
 let canonical=0;for(let y=reference.y;y<approved.h;y++)for(let x=0;x<approved.w;x++){const p=pixel(approved,x,y);if(p){put(im,x+dx,y+dy,p);canonical++;}}
 const file=out+'/Frames/'+source.name+'.png';fs.writeFileSync(file,encode(im),{flag:'wx'});
 const family=source.name.split('_')[0],review=sheets.get(family)||blank(1280,data.frames.length===8?192:1536);sheets.set(family,review);
 for(let y=0;y<192;y++)for(let x=48;x<208;x++){const p=pixel(im,x,y);if(p)put(review,(data.frames.length===8?source.direction:source.frame)*160+x-48,(data.frames.length===8?0:7-source.direction)*192+y,p);}
 const head=[donor.head[0]+dx,donor.head[1]+dy],canonicalMismatch=[];for(let y=reference.y;y<approved.h;y++)for(let x=0;x<approved.w;x++){const p=pixel(approved,x,y);if(p&&!p.equals(pixel(im,x+dx,y+dy)))canonicalMismatch.push([x,y]);}
 const lowerChanged=[];if(!fitProportions)for(let y=0;y<join.y;y++)for(let x=0;x<im.w;x++)if(!(pixel(im,x,y)||Buffer.alloc(4)).equals(pixel(before,x,y)||Buffer.alloc(4)))lowerChanged.push([x,y]);
 frames.push({...source,path:file,sha256:hash(file),previous:source.path,previousSha256:source.sha256,head,neck:[cx,join.y],headPose:{enabled:true,angle:0,pivot:[rcx+dx,reference.y+dy],referencePivot:[rcx,reference.y],referenceHead:donor.head,referenceCut:reference.y,cosMicros:1000000,sinMicros:0,reference:donor.path,foreground:[]},registration:{donor:donor.path,donorSha256:hash(donor.path),referenceCut:reference.y,join,reference,dx,dy,bodyScaleY,canonicalPixels:canonical,canonicalMismatch,lowerChanged,clearedPixels:mask.length}});
}
for(const [family,sheet]of sheets)fs.writeFileSync(out+'/'+family+'-review.png',encode(sheet),{flag:'wx'});
for(let d=0;d<8;d++){const seq=frames.filter(f=>f.direction===d).sort((a,b)=>a.frame-b.frame);if(seq.length>1)fs.writeFileSync(out+'/'+names[d]+'.png',apng(seq.map(f=>decode(f.path)),10),{flag:'wx'});}
const success=frames.every(f=>!f.registration.canonicalMismatch.length&&!f.registration.lowerChanged.length);fs.writeFileSync(out+'/frames.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate',scope:'Original approved directional head/neck pixels via integer translation onto measured narrow cervical support. No runtime promotion; hands, perspective, loop/cloth QA still required.',source:folder,frames,success},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,frames:frames.length,canonicalExact:success}));if(!success)process.exitCode=1;
