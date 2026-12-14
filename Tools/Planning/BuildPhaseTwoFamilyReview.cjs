// Unscaled crops of the fresh Unity family inspections, not generated character art.
const fs=require('fs'),path=require('path');const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const out='Docs/DevelopmentRoadmap/Phase2Review/Captures/Families';if(fs.existsSync(out))throw Error('Fresh output required');
const base='Docs/VisualAuditAndCamera/Evidence',indexes=['hair-style-capture-index.txt','upper-garment-capture-index.txt','lower-boots-capes-index.txt'];
const dirs=fs.readdirSync(base).filter(n=>n.startsWith('play-20261108T16')).map(n=>base+'/'+n).filter(d=>indexes.some(i=>fs.existsSync(d+'/'+i)));
if(dirs.length!==3)throw Error('Expected three complete fresh family capture folders');
const views=['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'];const groups=[];fs.mkdirSync(out,{recursive:true});
for(const source of dirs){const selected=fs.readdirSync(source).map(file=>({file,match:/^(hair\d+|upper\d+|Lower\d+|Boots\d+|Capes\d+|Shoulders\d+)-(Idle|Walk|Run|Attack|Dodge|Hurt)_(Front|FrontLeft|Left|BackLeft|Back|BackRight|Right|FrontRight)_2\.png$/.exec(file)})).filter(e=>e.match);
 for(const name of [...new Set(selected.map(e=>e.match[1]))]){const entries=selected.filter(e=>e.match[1]===name),actions=['Idle','Walk','Run','Attack','Dodge','Hurt'].filter(a=>entries.some(e=>e.match[2]===a)),sheet=blank(1760,330*actions.length),cells=[];
  for(const e of entries){const row=actions.indexOf(e.match[2]),column=views.indexOf(e.match[3]),im=decode(source+'/'+e.file);if(im.w!==960||im.h!==540)throw Error('Unexpected render size');for(let y=0;y<330;y++)im.rgba.copy(sheet.rgba,((row*330+y)*sheet.w+column*220)*4,((70+y)*im.w+370)*4,((70+y)*im.w+590)*4);cells.push({source:source+'/'+e.file,row,column,action:e.match[2],view:e.match[3],cropTopLeft:[370,70,220,330]});}
  if(cells.length!==8*actions.length)throw Error('Incomplete family matrix');const file=name+'.png';fs.writeFileSync(out+'/'+file,encode(sheet),{flag:'wx'});groups.push({name,file,source,actions,cells});
 }
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),method:'Exact unscaled camera crops; no resampling, retouching, renderer removal or resource edits. Columns8views; rows listed separately per group. Frame2 only, not every animation frame.',groups},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({groups:groups.length,samples:groups.reduce((n,g)=>n+g.cells.length,0),out}));
