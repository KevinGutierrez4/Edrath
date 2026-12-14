// Compare the same actual camera frames before/after source repair. Never alters captures.
const fs=require('fs'),crypto=require('crypto'),{decode}=require('../Art/BuildPixelMotionAssets.cjs');
const [before,after,out]=process.argv.slice(2);if(!before||!after||!out||fs.existsSync(out))throw Error('Two capture folders and fresh JSON output required.');
const report=JSON.parse(fs.readFileSync('Docs/VisualAuditAndCamera/Evidence/weapon-head-residue-candidate-01/registration.json')),affected=new Set(report.entries.map(e=>e.path.split('/').pop()));
const files=fs.readdirSync(before).filter(f=>/^(default|shirt)-.*\.png$/.test(f)).sort(),next=fs.readdirSync(after).filter(f=>/^(default|shirt)-.*\.png$/.test(f)).sort();if(files.length!==512||JSON.stringify(files)!==JSON.stringify(next))throw Error('The 512 capture names must match.');
const rows=[];for(const file of files){const a=fs.readFileSync(before+'/'+file),b=fs.readFileSync(after+'/'+file),expectedChange=affected.has(file.replace(/^(default|shirt)-/,''));let changedPixels=0,bounds=null;
 if(!a.equals(b)){const x=decode(before+'/'+file),y=decode(after+'/'+file);if(x.w!==y.w||x.h!==y.h)throw Error('Camera dimensions changed');let left=x.w,right=-1,top=x.h,bottom=-1;
  for(let i=0;i<x.w*x.h;i++)if(!x.rgba.subarray(i*4,i*4+4).equals(y.rgba.subarray(i*4,i*4+4))){changedPixels++;const px=i%x.w,py=Math.floor(i/x.w);left=Math.min(left,px);right=Math.max(right,px);top=Math.min(top,py);bottom=Math.max(bottom,py);}if(changedPixels)bounds=[left,top,right-left+1,bottom-top+1];
 }
 rows.push({file,expectedChange,changedPixels,bounds,beforeSha256:crypto.createHash('sha256').update(a).digest('hex'),afterSha256:crypto.createHash('sha256').update(b).digest('hex')});
}
const r={utc:new Date().toISOString(),before,after,rows,controls:rows.filter(r=>!r.expectedChange).length,unchangedControls:rows.filter(r=>!r.expectedChange&&!r.changedPixels).length,affected:rows.filter(r=>r.expectedChange).length,visibleAffected:rows.filter(r=>r.expectedChange&&r.changedPixels).length,unexpected:rows.filter(r=>!r.expectedChange&&r.changedPixels),note:'Exact render differences, not human artistic approval.'};fs.writeFileSync(out,JSON.stringify(r,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({...r,rows:undefined,unexpected:r.unexpected.map(r=>r.file)}));if(r.unexpected.length)process.exitCode=2;
