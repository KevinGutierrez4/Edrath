// Unscaled review crops of actual Unity frames. Every image retains its source/hash/coordinates.
const fs=require('fs'),crypto=require('crypto'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const [mode,source,out]=process.argv.slice(2);if(!['upper','carry','bow'].includes(mode)||!source||!out||fs.existsSync(out))throw Error('Mode upper/carry/bow, actual capture folder and fresh output required.');fs.mkdirSync(out,{recursive:true});
const views=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'],groups=[];
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
function renderGroup(name,columns,rows,crop,files){
 const sheet=blank(crop.w*columns,crop.h*rows),cells=[];
 for(let n=0;n<files.length;n++){const cell=files[n],im=decode(cell.file);if(im.w!==960||im.h!==540)throw Error('Unexpected render size');for(let y=0;y<crop.h;y++)im.rgba.copy(sheet.rgba,((Math.floor(n/columns)*crop.h+y)*sheet.w+n%columns*crop.w)*4,((crop.y+y)*im.w+crop.x)*4,((crop.y+y)*im.w+crop.x+crop.w)*4);cells.push({...cell,sha256:sha(cell.file),crop,cell:n});}
 const file=name+'.png';fs.writeFileSync(out+'/'+file,encode(sheet),{flag:'wx'});groups.push({name,file,cells});
}
if(mode==='upper')for(let upper=1;upper<=5;upper++){
 const cells=[];for(const action of ['Idle','Walk','Run','Dodge','Hurt'])for(let d=0;d<8;d++)cells.push({file:source+'/upper'+upper+'-'+action+'_'+views[d]+'_2.png',upper,action,direction:d,frame:2});renderGroup('upper'+upper,8,5,{x:370,y:70,w:220,h:330},cells);
}else if(mode==='bow')for(const gait of ['Idle','Walk','Run'])for(const d of [2,6]){
 const cells=[];for(let half=0;half<2;half++)for(const phase of ['baseline','candidate'])for(let n=0;n<4;n++){const frame=half*4+n;cells.push({file:source+'/'+phase+'-Bow-'+gait+'_'+views[d]+'_'+frame+'.png',phase,gait,direction:d,frame});}renderGroup('Bow-'+gait+'-'+views[d],4,4,{x:280,y:40,w:400,h:420},cells);
}else for(const weapon of ['Staff','Axe','Rapier','Bow']){
 const cells=[];for(const d of [2,6])for(let frame=0;frame<8;frame++)cells.push({file:source+'/carry-'+weapon+'-Walk_'+views[d]+'_'+frame+'.png',weapon,direction:d,frame});renderGroup('carry-'+weapon,4,4,{x:235,y:40,w:490,h:420},cells);
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,mode,method:mode==='upper'?'Unscaled exact crops. Eight directions across; rows Idle/Walk/Run/Dodge/Hurt, frame 2.':mode==='bow'?'Unscaled exact crops. Rows baseline 0..3, candidate 0..3, baseline 4..7, candidate 4..7.':'Unscaled exact crops. Frames 0..3/4..7 across first two rows for Left; last two rows for Right.',groups},null,2)+'\n',{flag:'wx'});
fs.writeFileSync(out+'/index.html','<!doctype html><meta charset="utf-8"><title>Edrath · revisión '+mode+'</title><style>body{background:#11151d;color:#d9dfc4;font:16px system-ui}img{max-width:100%;image-rendering:pixelated}a{color:#93aaac}</style><h1>Revisión '+mode+'</h1><p>Recortes reales sin retoque. Índice de originales y coordenadas en index.json. No supone aprobación artística humana.</p>'+groups.map(g=>'<h2>'+g.name+'</h2><a href="'+g.file+'"><img src="'+g.file+'"></a>').join(''),{flag:'wx'});console.log(JSON.stringify({out,groups:groups.length,captures:groups.reduce((n,g)=>n+g.cells.length,0)}));
