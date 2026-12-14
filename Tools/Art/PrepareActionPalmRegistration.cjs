// Diagnose projected action palms from source pixels. Writes candidates/evidence only.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank,pixel,put}=require('./BuildPixelMotionAssets.cjs'),{parts}=require('./AuditHandPixels.cjs');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh candidate folder required.');fs.mkdirSync(out,{recursive:true});
const library=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')),skin=new Set(['704b43','a8755f','cea184','edc8a0']),entries=[];
const sheets=Array.from({length:2},()=>blank(160*4,160*8));
for(const source of library.sources.filter(s=>s.name.startsWith('Attack_'))){
 const image=decode(source.path),mask=blank(image.w,image.h),pose=source.headPose,reference=pose?.enabled?decode(pose.reference):null,foreground=new Set((pose?.foreground||[]).map(p=>p.y*image.w+p.x));
 function inHead(x,y){if(!pose?.enabled)return y>=source.cut&&Math.abs(x-source.head[0])<25;const dx=x-pose.pivot[0],dy=y-pose.pivot[1],rx=Math.floor((pose.cosMicros*dx+pose.sinMicros*dy)/1e6+pose.referencePivot[0]+.5),ry=Math.floor((-pose.sinMicros*dx+pose.cosMicros*dy)/1e6+pose.referencePivot[1]+.5);return !foreground.has(y*image.w+x)&&ry>=pose.referenceCut&&!!pixel(reference,rx,ry);}
 for(let y=0;y<image.h;y++)for(let x=0;x<image.w;x++){const p=pixel(image,x,y);if(p&&skin.has(p.subarray(0,3).toString('hex'))&&!inHead(x,y))put(mask,x,y,p);}
 const components=parts(mask,image.h).filter(c=>c.pixels.length>=8).map(c=>({...c,cx:c.pixels.reduce((n,p)=>n+p[0],0)/c.pixels.length,cy:c.pixels.reduce((n,p)=>n+p[1],0)/c.pixels.length}));
 const neck=pose?.enabled?pose.pivot:source.neck,dx=neck[0]-source.waist[0],dy=neck[1]-source.waist[1],length=Math.hypot(dx,dy),up=[dx/length,dy/length],across=[up[1],-up[0]],width=source.direction===2||source.direction===6?24:Math.max(28,Math.min(40,source.torso.w+8));
 // Open-shirt neck skin is central; retain separated arm components away from it.
 const distinct=Math.hypot(source.left[0]-source.right[0],source.left[1]-source.right[1])>8;
 const hasOldPalm=c=>distinct&&[source.left,source.right].some(h=>c.pixels.some(p=>p[0]===Math.floor(h[0])&&p[1]===Math.floor(h[1])));
 const candidates=components.filter(c=>c.pixels.length>=15&&(hasOldPalm(c)||c.pixels.some(p=>Math.hypot(p[0]-neck[0],p[1]-neck[1])>=16))).sort((a,b)=>b.pixels.length-a.pixels.length).slice(0,2).sort((a,b)=>a.cx-b.cx);
 if(candidates.length<1)throw Error('No visible action palm '+source.name);
 const rightHigh=source.direction>=2&&source.direction<=6;
 const right=candidates[rightHigh?candidates.length-1:0],left=candidates[rightHigh?0:candidates.length-1];
 function palm(c){const sign=(c.cx-neck[0])*across[0]+(c.cy-neck[1])*across[1]>=0?1:-1,shoulder=[neck[0]-up[0]*6+across[0]*sign*(width/2-5),neck[1]-up[1]*6+across[1]*sign*(width/2-5)],dist=p=>Math.hypot(p[0]-shoulder[0],p[1]-shoulder[1]),max=Math.max(...c.pixels.map(dist)),tip=c.pixels.filter(p=>dist(p)>=max-6);const cx=tip.reduce((n,p)=>n+p[0],0)/tip.length,cy=tip.reduce((n,p)=>n+p[1],0)/tip.length;const point=tip.reduce((a,b)=>(b[0]-cx)**2+(b[1]-cy)**2<(a[0]-cx)**2+(a[1]-cy)**2?b:a);return[point[0]+.5,point[1]+.5];}
 const frame=Number(source.name.split('_').at(-1)),next=frame===0||frame===7?{left:source.left,right:source.right}:{left:palm(left),right:palm(right)};
 const sheet=sheets[source.direction<4?0:1],sx=(source.direction%4)*160,sy=(7-frame)*160;
 for(let y=0;y<160;y++)for(let x=0;x<160;x++){const p=pixel(image,x,y);if(p)put(sheet,sx+x,sy+y,p);}
 for(const [point,color]of[[next.left,Buffer.from([255,128,0,255])],[next.right,Buffer.from([0,255,255,255])]]){const x=Math.floor(point[0]),y=Math.floor(point[1]);for(let k=-4;k<=4;k++){if(Math.abs(k)>=2){put(sheet,sx+x+k,sy+y,color);put(sheet,sx+x,sy+y+k,color);}}}
 entries.push({name:source.name,path:source.path,sha256:crypto.createHash('sha256').update(fs.readFileSync(source.path)).digest('hex'),direction:source.direction,frame,old:{left:source.left,right:source.right},next,components:components.map(c=>({count:c.pixels.length,bounds:[c.minX,c.minY,c.maxX-c.minX+1,c.maxY-c.minY+1],center:[c.cx,c.cy]}))});
}
for(let n=0;n<2;n++)fs.writeFileSync(out+'/palms-'+n+'.png',encode(sheets[n]),{flag:'wx'});
fs.writeFileSync(out+'/registration.json',JSON.stringify({utc:new Date().toISOString(),status:'candidate not promoted; anatomical direction/occlusion requires review',method:'Full-height skin components excluding exact canonical posed head; distal palm centres instead of old head-height cut; cyan Right/orange Left diagnostic crosses.',entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,frames:entries.length,collapsed:entries.filter(e=>e.next.left.join()===e.next.right.join()).length}));
