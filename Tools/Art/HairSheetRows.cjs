// Generated rows are not assumed to follow exact arithmetic cell boundaries.
const {pixel}=require('./BuildPixelMotionAssets.cjs');
function hairColumnRows(sheet,d){
 const x0=Math.round(d*sheet.w/8),x1=Math.round((d+1)*sheet.w/8),seen=new Set(),components=[];
 for(let y=0;y<sheet.h;y++)for(let x=x0;x<x1;x++){
  const k=y*sheet.w+x,p=pixel(sheet,x,y);if(seen.has(k)||!p||p[3]<128)continue;const points=[[x,y]];seen.add(k);
  for(let n=0;n<points.length;n++){const [a,b]=points[n];for(let yy=Math.max(0,b-1);yy<=Math.min(sheet.h-1,b+1);yy++)for(let xx=Math.max(x0,a-1);xx<=Math.min(x1-1,a+1);xx++){const i=yy*sheet.w+xx,q=pixel(sheet,xx,yy);if(!seen.has(i)&&q&&q[3]>=128){seen.add(i);points.push([xx,yy]);}}}
  components.push({points,bottom:Math.min(...points.map(p=>p[1])),top:Math.max(...points.map(p=>p[1]))});
 }
 const heads=components.filter(p=>p.points.length>=3000).sort((a,b)=>b.points.length-a.points.length).slice(0,6).sort((a,b)=>b.top-a.top);
 if(heads.length!==6)throw Error('Cannot identify six complete hair silhouettes in column '+d);
 for(let n=1;n<heads.length;n++)if(heads[n].top>=heads[n-1].bottom)throw Error('Hair row silhouettes overlap in column '+d);
 return{heads,components};
}
module.exports={hairColumnRows};
if(require.main===module){
 const fs=require('fs'),{decode}=require('./BuildPixelMotionAssets.cjs'),raw='ArtDirection/candidates/VisualAuditEnhancement_v002/Hair_source_02.png',im=decode(raw),columns=[];
 for(let d=0;d<8;d++){const result=hairColumnRows(im,d);columns.push({direction:d,heads:result.heads.map(p=>({pixels:p.points.length,bottom:p.bottom,top:p.top})),largeComponents:result.components.filter(p=>p.points.length>=3000).map(p=>({pixels:p.points.length,bottom:p.bottom,top:p.top}))});}
 const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh row report required');fs.writeFileSync(out,JSON.stringify({utc:new Date().toISOString(),raw,columns},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,columns}));
}
