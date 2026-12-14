const fs=require('fs');const {decode,pixel}=require('./BuildPixelMotionAssets.cjs');
const {embeddedBodyRegion}=require('./EmbeddedBodyRegistration.cjs');
const file='Assets/Game/Art/ModularAppearance_v001/parts.json',backup='ArtDirection/candidates/ModularAppearance_v001/'+(process.argv.includes('--refine-material-region')?'parts_pass4.json':'parts_pass3.json');
if(fs.existsSync(backup))throw Error('Use a new registration pass.');
const data=JSON.parse(fs.readFileSync(file)),colors=new Set(['303940','4b555b','66716f','8a958a','172a25','284235','3f5b42','64805a','273743','3c5362','607a85','93aaac']);
const quant=(values,f)=>[...values].sort((a,b)=>a-b)[Math.min(values.length-1,Math.floor(values.length*f))];
let fallbacks=0;
for(const s of data.sources){
 const im=decode(s.path),seen=new Uint8Array(im.w*im.h),components=[];
 function valid(x,y){const p=pixel(im,x,y);return p&&colors.has(p.subarray(0,3).toString('hex'))&&!(y>=s.cut&&y<=s.head[1]+2&&Math.abs(x-s.head[0])<25);}
 for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){
  const n=y*im.w+x;if(seen[n]||!valid(x,y))continue;const points=[[x,y]];seen[n]=1;
  for(let i=0;i<points.length;i++){const [a,b]=points[i];for(let yy=Math.max(0,b-1);yy<=Math.min(im.h-1,b+1);yy++)for(let xx=Math.max(0,a-1);xx<=Math.min(im.w-1,a+1);xx++){const k=yy*im.w+xx;if(!seen[k]&&valid(xx,yy)){seen[k]=1;points.push([xx,yy]);}}}
  if(points.length>=20){const cx=points.reduce((n,p)=>n+p[0],0)/points.length,cy=points.reduce((n,p)=>n+p[1],0)/points.length;const score=points.length/(1+Math.hypot(cx-s.head[0],cy-(s.cut-15))/25)**2;components.push({points,score});}
 }
 components.sort((a,b)=>b.score-a.score);let points=components[0]?.points;
 if(!points){fallbacks++;points=[];for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++)if(valid(x,y))points.push([x,y]);}
 if(!points.length)throw Error('No torso material '+s.path);
 // A seam can disconnect the chest from the hem. Gather nearby material islands,
 // rather than treating one connected hem panel as the complete torso.
 const centerX=quant(points.map(p=>p[0]),.5),centerY=quant(points.map(p=>p[1]),.5),horizontal=centerY>s.cut+4;
 const region=[];for(let y=Math.max(0,Math.floor(horizontal?centerY-25:s.cut-43));y<Math.min(im.h,Math.ceil(horizontal?centerY+25:s.cut+3));y++)for(let x=Math.max(0,centerX-38);x<Math.min(im.w,centerX+39);x++)if(valid(x,y))region.push([x,y]);
 if(region.length>=20)points=region;
 const xs=points.map(p=>p[0]),ys=points.map(p=>p[1]),l=quant(xs,.08),r=quant(xs,.92),b=quant(ys,.08),t=quant(ys,.92);
 const upper=points.filter(p=>p[1]>=b+(t-b)*.65),lower=points.filter(p=>p[1]<=b+(t-b)*.35);
 const shoulderX=quant(upper.map(p=>p[0]),.5),shoulderY=t-2,waistX=quant(lower.map(p=>p[0]),.5),waistY=Math.round(b+(t-b)*.30);
 const half=s.direction===2||s.direction===6?4:Math.max(8,Math.min(15,Math.round((r-l)*.32)));
 const shoulder=p=>[shoulderX+(p[0]>=shoulderX?half:-half),shoulderY];
 s.torso={x:l,y:b,w:r-l+1,h:t-b+1};s.neck=[Math.round((s.head[0]+shoulderX)/2),Math.max(s.cut,shoulderY+3)];s.waist=[waistX,waistY];s.shoulderLeft=shoulder(s.left);s.shoulderRight=shoulder(s.right);
 if(s.embedded)Object.assign(s,embeddedBodyRegion(s));
}
fs.copyFileSync(file,backup);fs.writeFileSync(file,JSON.stringify(data,null,2)+'\n');console.log(JSON.stringify({registered:data.sources.length,fallbacks,backup}));
