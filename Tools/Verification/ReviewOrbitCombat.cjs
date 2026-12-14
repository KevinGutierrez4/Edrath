// Unscaled evidence crops, grouped by action; never changes production artwork.
const fs=require('fs'),path=require('path'),crypto=require('crypto');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Capture folder and fresh review output required.');
const rows=fs.readFileSync(path.join(source,'orbit-combat-poses.jsonl'),'utf8').trim().split('\n').map(JSON.parse);if(rows.length!==152||rows.some(r=>!r.valid))throw Error('Complete validated152 poses required.');
fs.mkdirSync(out,{recursive:true});const entries=[],groups=[...new Set(rows.map(r=>r.weapon+'-'+r.stage))];
for(const group of groups){const members=rows.filter(r=>r.weapon+'-'+r.stage===group).sort((a,b)=>a.direction-b.direction);if(members.length!==8)throw Error('Eight views required: '+group);
 const first=members[0],crop=first.width===1280&&first.height===720?{x:260,y:60,w:760,h:600}:first.width===960&&first.height===540?{x:230,y:130,w:500,h:320}:first.width===640&&first.height===360?{x:130,y:30,w:380,h:300}:null;if(!crop)throw Error('Unexpected observed world buffer dimensions.');
 const sheet=blank(crop.w*4,crop.h*2);
 for(let i=0;i<8;i++){const row=members[i],file=path.join(source,'orbit-combat-'+group+'-'+row.direction+'.png'),im=decode(file);if(im.w!==row.width||im.h!==row.height)throw Error('Dimensions differ from captured trace.');
 for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((Math.floor(i/4)*crop.h+y)*sheet.w+i%4*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);
 entries.push({file,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),sheet:group,row:Math.floor(i/4),column:i%4,crop,...row});}
 fs.writeFileSync(path.join(out,group+'.png'),encode(sheet),{flag:'wx'});
}
fs.writeFileSync(path.join(out,'index.json'),JSON.stringify({utc:new Date().toISOString(),source,method:'One frame per eight diagnostic pose views; native PNG crops, no scaling or repainting. Actual combat contacts verified separately.',groups,entries},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,groups:groups.length,images:entries.length}));
