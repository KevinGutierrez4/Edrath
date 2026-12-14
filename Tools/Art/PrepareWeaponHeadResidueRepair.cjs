// Candidate only: preserve every approved head pixel; remove only tiny disconnected
// dark fragments that map to transparency in that exact registered head reference.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,pixel,blank,put}=require('./BuildPixelMotionAssets.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh candidate directory required.');fs.mkdirSync(out,{recursive:true});
const parts=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')),poses=JSON.parse(fs.readFileSync('Assets/Game/Art/Phase3Weapons_v001/poses.json')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex'),entries=[],failures=[];
for(const pose of poses.frames){
 const source=parts.sources.find(s=>s.path===pose.path),im=decode(pose.path),ref=decode('Assets/Game/Art/Phase2PixelMotion/MotionFrames/Idle_'+pose.view+'_0.png');
 let top=0,cx=0,count=0;const refPoints=[];for(let y=110;y<ref.h;y++)for(let x=0;x<ref.w;x++){const p=pixel(ref,x,y);if(p){top=Math.max(top,y);cx+=x;count++;refPoints.push([x,y,p]);}}cx/=count;
 let best=null;for(let dx=Math.round(pose.head[0]-cx)-4;dx<=Math.round(pose.head[0]-cx)+4;dx++)for(let dy=Math.round(pose.head[1]-top)-2;dy<=Math.round(pose.head[1]-top)+2;dy++){
  let matches=0;for(const [x,y,p]of refPoints){const q=pixel(im,x+dx,y+dy);if(q&&q.equals(p))matches++;}if(!best||matches>best.matches)best={dx,dy,matches};
 }
 if(best.matches!==refPoints.length){failures.push({path:pose.path,best,referencePixels:refPoints.length});continue;}
 const seen=new Uint8Array(im.w*im.h),components=[];
 for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){const i=y*im.w+x;if(seen[i]||!pixel(im,x,y))continue;const points=[[x,y]];seen[i]=1;for(let n=0;n<points.length;n++){const [a,b]=points[n];for(let yy=Math.max(0,b-1);yy<=Math.min(im.h-1,b+1);yy++)for(let xx=Math.max(0,a-1);xx<=Math.min(im.w-1,a+1);xx++){const k=yy*im.w+xx;if(!seen[k]&&pixel(im,xx,yy)){seen[k]=1;points.push([xx,yy]);}}}components.push(points);}
 const removed=[];for(const c of components){if(c.length>4)continue;const valid=c.every(([x,y])=>{
  const rx=x-best.dx,ry=y-best.dy,p=pixel(im,x,y),color=p.subarray(0,3).toString('hex');
  return ry>=110&&ry<=top+2&&Math.abs(x-source.head[0])<=24&&!pixel(ref,rx,ry)&&['11151d','1e242b','303940','4b555b','2a2324','45352d','674b38','916c49'].includes(color)&&[source.left,source.right].every(h=>Math.hypot(x-h[0],y-h[1])>8);
 });if(valid)for(const [x,y]of c){removed.push({x,y,rgba:pixel(im,x,y).toString('hex')});im.rgba.fill(0,((im.h-1-y)*im.w+x)*4,((im.h-1-y)*im.w+x)*4+4);}}
 if(!removed.length)continue;const candidate=out+'/'+source.name+'.png';fs.writeFileSync(candidate,encode(im),{flag:'wx'});for(const [x,y,p]of refPoints)if(!pixel(im,x+best.dx,y+best.dy)?.equals(p))throw Error('Approved pixel changed');
 entries.push({path:pose.path,candidate,before:sha(pose.path),after:sha(candidate),reference:'Assets/Game/Art/Phase2PixelMotion/MotionFrames/Idle_'+pose.view+'_0.png',registration:best,approvedPixels:refPoints.length,removed});
}
const r={utc:new Date().toISOString(),status:'candidate not promoted',method:'All opaque reference pixels y>=110 must match an exact integer translation. Only disconnected components <=4 dark pixels near that reference, wholly mapping to reference transparency and >8 pixels from hand anchors, are removed. No source or metadata written.',entries,failures,pass:failures.length===0};fs.writeFileSync(out+'/registration.json',JSON.stringify(r,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,frames:entries.length,removed:entries.reduce((n,e)=>n+e.removed.length,0),referenceFailures:failures.length,firstFailures:failures.slice(0,3)}));if(failures.length)process.exitCode=2;
