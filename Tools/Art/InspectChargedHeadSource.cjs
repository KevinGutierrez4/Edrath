const fs=require('fs'),{decode,pixel}=require('./BuildPixelMotionAssets.cjs');
for(const view of ['Front','Back']){
 const image=decode('Docs/Verification/ChargedSpecial/prehead-20261107-01/Staff_'+view+'_3.png'),seen=new Set(),parts=[];
 const hair=new Set(['11151d','1e242b','2a2324','45352d','674b38','916c49']);
 const allowed=(x,y)=>{const p=pixel(image,x,y);return y>=90&&p&&hair.has(p.subarray(0,3).toString('hex'));};
 for(let y=90;y<image.h;y++)for(let x=0;x<image.w;x++){const k=y*image.w+x;if(seen.has(k)||!allowed(x,y))continue;const q=[[x,y]];seen.add(k);for(let n=0;n<q.length;n++){const[a,b]=q[n];for(let yy=b-1;yy<=b+1;yy++)for(let xx=a-1;xx<=a+1;xx++){const key=yy*image.w+xx;if(xx>=0&&xx<image.w&&yy>=90&&yy<image.h&&!seen.has(key)&&allowed(xx,yy)){seen.add(key);q.push([xx,yy]);}}}parts.push({pixels:q.length,x:[Math.min(...q.map(p=>p[0])),Math.max(...q.map(p=>p[0]))],y:[Math.min(...q.map(p=>p[1])),Math.max(...q.map(p=>p[1]))]});}
 const rows=[];for(let y=100;y<146;y++){let start=-1;const runs=[];for(let x=65;x<=175;x++){if(x<175&&allowed(x,y)){if(start<0)start=x;}else if(start>=0){if(x-start>=7)runs.push([start,x-1]);start=-1;}}if(runs.length)rows.push({y,runs});}
 console.log(JSON.stringify({view,components:parts.sort((a,b)=>b.pixels-a.pixels).slice(0,4),rows}));
}
