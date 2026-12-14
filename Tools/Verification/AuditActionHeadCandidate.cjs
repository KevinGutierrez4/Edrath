const fs=require('fs'),path=require('path'),{decode}=require('../Art/BuildPixelMotionAssets.cjs');
const folder=process.argv[2];if(!folder||fs.existsSync(folder+'/audit.json'))throw Error('Fresh audit required');
const data=JSON.parse(fs.readFileSync(folder+'/registration.json')),rows=[];
function components(im){const seen=new Uint8Array(im.w*im.h),parts=[];for(let i=0;i<seen.length;i++)if(!seen[i]&&im.rgba[i*4+3]){const queue=[i];seen[i]=1;let l=im.w,r=-1,t=im.h,b=-1;for(let k=0;k<queue.length;k++){const x=queue[k]%im.w,y=Math.floor(queue[k]/im.w);l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);for(let yy=Math.max(0,y-1);yy<=Math.min(im.h-1,y+1);yy++)for(let xx=Math.max(0,x-1);xx<=Math.min(im.w-1,x+1);xx++){const n=yy*im.w+xx;if(!seen[n]&&im.rgba[n*4+3]){seen[n]=1;queue.push(n);}}}parts.push({pixels:queue.length,bounds:[l,t,r-l+1,b-t+1]});}return parts.sort((a,b)=>b.pixels-a.pixels);}
const includeDeath=process.argv.includes('--include-death');
for(const e of data.entries.filter(e=>includeDeath||e.action!=='Death')){
 let original='.phase-backups/VisualAuditActionHeads_20261105_01/'+e.path;if(!fs.existsSync(original))original='.phase-backups/VisualAuditBefore_20261105_01/'+e.path;
 const a=decode(original),b=decode(e.candidate),before=components(a),after=components(b);
 rows.push({path:e.path,before,after,foreground:e.foreground?.length||0,canonical:e.canonicalPixels||0,pass:after.length<=before.length&&(!e.foreground||e.foreground.length<e.canonicalPixels*.4)});
}
const pass=rows.length===(includeDeath?200:144)&&rows.every(r=>r.pass);fs.writeFileSync(folder+'/audit.json',JSON.stringify({utc:new Date().toISOString(),pass,includeDeath,rows},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({pass,frames:rows.length,failures:rows.filter(r=>!r.pass)}));if(!pass)process.exitCode=2;
