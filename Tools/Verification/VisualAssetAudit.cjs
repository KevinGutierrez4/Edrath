// Read-only source audit and exact-pixel review sheets. No source image or .meta is written.
const fs=require('fs'),path=require('path'),cp=require('child_process'),crypto=require('crypto');
const {decode,encode,blank}=require('../Art/BuildPixelMotionAssets.cjs');
const target=process.argv[2];if(!target||fs.existsSync(target))throw Error('Fresh evidence directory required');fs.mkdirSync(target,{recursive:true});
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const files=cp.execFileSync('rg',['--files','--hidden','--no-ignore','Assets'],{encoding:'utf8',maxBuffer:32*1024*1024}).trim().split(/\r?\n/).map(p=>p.replaceAll('\\','/'));
const packageMetas=cp.execFileSync('rg',['--files','--hidden','--no-ignore','Library/PackageCache','-g','*.meta'],{encoding:'utf8',maxBuffer:32*1024*1024}).trim().split(/\r?\n/).map(p=>p.replaceAll('\\','/'));
const guids=new Map(),duplicateGuids=[];
for(const p of [...files.filter(p=>p.endsWith('.meta')),...packageMetas]){const g=fs.readFileSync(p,'utf8').match(/^guid:\s*([0-9a-f]{32})/mi)?.[1].toLowerCase();if(!g)continue;if(guids.has(g)&&p.startsWith('Assets/')&&guids.get(g).startsWith('Assets/'))duplicateGuids.push([g,guids.get(g),p]);guids.set(g,p);}
const missingGuids=[];for(const p of files.filter(p=>/\.(unity|prefab|asset|mat|controller|anim|overrideController|renderTexture)$/i.test(p))){const bytes=fs.readFileSync(p);if(bytes.includes(0))continue;const text=bytes.toString('utf8');for(const m of text.matchAll(/guid:\s*([0-9a-f]{32})/gi)){const guid=m[1].toLowerCase();if(/^0{16}/.test(guid))continue;if(!guids.has(guid))missingGuids.push({path:p,guid});}}
const meta=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const palette=new Set(fs.readFileSync('ART_DIRECTION.md','utf8').match(/#[0-9a-f]{6}/gi).map(s=>s.slice(1).toLowerCase()));
function inspect(file){
 const im=decode(file),pixels=im.rgba,colors=new Set();let alphaOther=0,foreign=0,left=im.w,right=-1,top=im.h,bottom=-1,opaque=0;
 const seen=new Uint8Array(im.w*im.h),components=[];
 for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){const i=(y*im.w+x)*4,a=pixels[i+3];if(a&&a!==255)alphaOther++;if(!a)continue;opaque++;left=Math.min(left,x);right=Math.max(right,x);top=Math.min(top,y);bottom=Math.max(bottom,y);const rgb=pixels.subarray(i,i+3).toString('hex');colors.add(rgb);if(!palette.has(rgb))foreign++;}
 for(let i=0;i<seen.length;i++)if(!seen[i]&&pixels[i*4+3]){seen[i]=1;const queue=[i];let l=im.w,r=-1,t=im.h,b=-1;for(let k=0;k<queue.length;k++){const x=queue[k]%im.w,y=Math.floor(queue[k]/im.w);l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);for(let yy=Math.max(0,y-1);yy<=Math.min(im.h-1,y+1);yy++)for(let xx=Math.max(0,x-1);xx<=Math.min(im.w-1,x+1);xx++){const n=yy*im.w+xx;if(!seen[n]&&pixels[n*4+3]){seen[n]=1;queue.push(n);}}}components.push({pixels:queue.length,bounds:[l,t,r-l+1,b-t+1]});}
 components.sort((a,b)=>b.pixels-a.pixels);
 return{image:im,report:{path:file,sha256:sha(file),width:im.w,height:im.h,opaque,colors:colors.size,alphaOther,foreignPalettePixels:foreign,bounds:[left,top,right-left+1,bottom-top+1],touchesCanvas:left===0||right===im.w-1||top===0||bottom===im.h-1,components,smallDetached:components.slice(1).filter(c=>c.pixels<=4)}};
}
const measured=new Map();for(const s of [...meta.sources,...meta.pieces])if(!measured.has(s.path))measured.set(s.path,inspect(s.path));
const groups=new Map();for(const s of meta.sources){const name=path.basename(s.path,'.png'),group=name.split('_')[0],frame=Number(name.split('_').at(-1));if(!Number.isInteger(frame)||frame<0||frame>7)throw Error('Frame naming '+name);if(!groups.has(group))groups.set(group,[]);groups.get(group).push({...s,name,frame});}
const sheets=[];
for(const [group,entries]of groups){
 if(entries.length!==64)throw Error('Expected eight directions by eight source frames: '+group+' '+entries.length);
 const w=Math.max(...entries.map(e=>measured.get(e.path).image.w)),h=Math.max(...entries.map(e=>measured.get(e.path).image.h)),sheet=blank(w*8,h*8),cells=[];
 // Explicit checker background only under transparent pixels, to expose dark stray islands.
 for(let y=0;y<sheet.h;y++)for(let x=0;x<sheet.w;x++){const i=(y*sheet.w+x)*4,v=(Math.floor(x/16)+Math.floor(y/16))%2?92:108;sheet.rgba.set([v,v+5,v+8,255],i);}
 for(const e of entries){const im=measured.get(e.path).image;for(let y=0;y<im.h;y++)for(let x=0;x<im.w;x++){const i=(y*im.w+x)*4;if(im.rgba[i+3])im.rgba.copy(sheet.rgba,(((e.direction*h+y)*sheet.w+e.frame*w+x)*4),i,i+4);}cells.push({path:e.path,direction:e.direction,frame:e.frame,sha256:measured.get(e.path).report.sha256});}
 const file=group+'-all-frames.png';fs.writeFileSync(target+'/'+file,encode(sheet));sheets.push({group,file,columns:'frames 0..7',rows:'directions Front, FrontLeft, Left, BackLeft, Back, BackRight, Right, FrontRight',cell:[w,h],cells});
}
const rows=[...measured.values()].map(m=>m.report),sourceFailures=meta.sources.filter(s=>sha(s.path)!==s.sha256.toUpperCase()).map(s=>s.path);
const result={utc:new Date().toISOString(),mode:'offline source audit, not Unity gameplay acceptance',assets:files.length,sourceFrames:meta.sources.length,partPNGs:meta.pieces.length,duplicateGuids,missingGuids,sourceFailures,images:rows,sheets,technicalIssues:{nonBinaryAlpha:rows.filter(r=>r.alphaOther).map(r=>r.path),outsidePalette:rows.filter(r=>r.foreignPalettePixels).map(r=>r.path),canvasTouches:rows.filter(r=>r.touchesCanvas).map(r=>r.path)},visualReviewCandidates:rows.filter(r=>r.components.length>1).map(r=>({path:r.path,components:r.components,smallDetached:r.smallDetached})),note:'Disconnected components are candidates for inspection, not automatic defects: weapons, cloth tips and occluded limbs can be separate. Originals remain unchanged.'};
fs.writeFileSync(target+'/assets.json',JSON.stringify(result,null,2)+'\n');
const html=`<!doctype html><html lang="es"><meta charset="utf-8"><title>Edrath · auditoría de fotogramas</title><style>body{background:#11151d;color:#d9dfc4;font:16px system-ui;margin:28px}img{max-width:100%;image-rendering:pixelated}a{color:#93aaac}h2{margin-top:3em}</style><h1>Auditoría de fuentes: 704 fotogramas</h1><p>Copias de píxeles exactos, sin reescalado. Fondo de cuadros únicamente bajo la transparencia. No son capturas del juego. Columnas: fotogramas 0..7; filas: ocho vistas desde frente hasta frente derecha. Las islas separadas requieren inspección; no se declaran defectos automáticamente.</p>${sheets.map(s=>'<h2>'+s.group+'</h2><a href="'+s.file+'">Abrir imagen completa</a><br><img src="'+s.file+'">').join('')}</html>`;
fs.writeFileSync(target+'/index.html',html);
console.log(JSON.stringify({target,sourceFrames:meta.sources.length,partPNGs:meta.pieces.length,sheets:sheets.length,duplicateGuids:duplicateGuids.length,missingGuids:missingGuids.length,sourceFailures:sourceFailures.length,nonBinary:result.technicalIssues.nonBinaryAlpha.length,foreign:result.technicalIssues.outsidePalette.length,candidates:result.visualReviewCandidates.length}));
