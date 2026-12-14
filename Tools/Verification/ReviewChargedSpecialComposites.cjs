const fs=require('fs'),{decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');const[source,out]=process.argv.slice(2);if(!source||!out||fs.existsSync(out))throw Error('Existing source and fresh output required');
const report=JSON.parse(fs.readFileSync(source+'/index.json'));if(report.entries.length!==512)throw Error('512 real samples required');fs.mkdirSync(out,{recursive:true});const files=[];
for(const weapon of ['Staff','Axe','Rapier','Bow'])for(let look=0;look<2;look++){
 const entries=report.entries.filter(e=>e.weapon===weapon&&e.look===look),sheet=blank(128*8*2,150*8*2);
 for(const e of entries){const im=decode(source+'/'+e.file+'-composite.png');for(let y=0;y<150;y++)for(let x=0;x<128;x++)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++){const a=((y+20)*im.w+x+64)*4,b=((e.pose*150*2+y*2+yy)*sheet.w+e.direction*128*2+x*2+xx)*4;if(im.rgba[a+3])im.rgba.copy(sheet.rgba,b,a,a+4);else{sheet.rgba[b]=12;sheet.rgba[b+1]=20;sheet.rgba[b+2]=24;sheet.rgba[b+3]=255;}}}
 const file=weapon+'-look'+look+'.png';fs.writeFileSync(out+'/'+file,encode(sheet),{flag:'wx'});files.push({file,entries});
}
fs.writeFileSync(out+'/index.json',JSON.stringify({utc:new Date().toISOString(),source,crop:{x:64,y:20,w:128,h:150},scale:2,method:'Exact captured composite texels on opaque matte; columns8views, rows8poses; 512 source PNGs and512 world renders retained.',files},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({out,sheets:8,samples:512}));
