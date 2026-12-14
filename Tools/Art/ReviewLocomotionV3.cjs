'use strict';
const fs=require('fs'),path=require('path'),assert=require('assert/strict'),crypto=require('crypto');
const {decode,encode,blank,pixel,put,apng,names}=require('./BuildPixelMotionAssets.cjs');
process.chdir(path.resolve(__dirname,'../..'));
const root='ArtDirection/candidates/CharacterLocomotion_v003',backup='.phase-backups/CharacterLocomotionBefore_20261202_01/';
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const data=JSON.parse(fs.readFileSync(root+'/Registration.json'));
const campaign=fs.readdirSync(root+'/Evidence').filter(p=>p.startsWith('Campaign-')&&fs.existsSync(root+'/Evidence/'+p+'/Summary.json')).sort().at(-1);assert(campaign);
const campaignPath=root+'/Evidence/'+campaign;
const finalPlay=JSON.parse(fs.readFileSync(root+'/Evidence/play-final-04/NativeResult.json'));
assert(finalPlay.success&&finalPlay.nativeExitCode===0);
assert(fs.statSync(campaignPath+'/Summary.json').mtimeMs>=Date.parse(finalPlay.startedUtc),'Fresh final campaign captures required.');
function save(p,b){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,b);}
for(const gait of ['Walk','Run'])for(const view of names){
 const fps=gait==='Walk'?10:14,old=Array.from({length:8},(_,f)=>decode(backup+'Assets/Game/Art/Phase2PixelMotion/MotionFrames/'+gait+'_'+view+'_'+f+'.png'));
 save(root+'/Review/Before/'+gait+'_'+view+'.png',apng(old,fps));
 for(let costume=0;costume<2;costume++){
  const images=Array.from({length:8},(_,f)=>{
   const source=decode(campaignPath+'/'+costume+'-'+gait+'_'+view+'-'+f+'.png'),crop=blank(160,240);
   for(let y=0;y<240;y++)for(let x=0;x<160;x++){const p=pixel(source,x+160,y+60);if(p)put(crop,x,y,p);}return crop;
  });
  save(root+'/Review/Gameplay/'+costume+'-'+gait+'_'+view+'.png',apng(images,fps));
 }
}
const changes=JSON.parse(fs.readFileSync(backup+'Manifest.json')).entries.map(e=>({...e,afterSha256:sha(e.path)}));
const changed=changes.filter(e=>e.sha256!==e.afterSha256),allowed=new Set(data.entries.map(e=>e.target).concat(['Assets/Game/Resources/ModularAppearanceLibrary.asset','Assets/Game/Resources/WeaponGripLibrary.asset','Assets/Game/Art/ModularAppearance_v001/parts.json','ArtDirection/assets.jsonl']));
// 128 PNGs + two libraries + source metadata + append-only provenance ledger.
assert.equal(changed.length,132);for(const e of changed)assert(allowed.has(e.path),e.path);
const guids=new Set(data.entries.map(e=>fs.readFileSync(e.target+'.meta','utf8').match(/guid: ([a-f0-9]+)/)[1]));
function unaffectedLibrary(p,section,next){const before=fs.readFileSync(backup+p,'utf8'),after=fs.readFileSync(p,'utf8');
 function rows(s){return s.slice(s.indexOf('  '+section+':'),s.indexOf('  '+next+':')).split(/\r?\n  - Sprite:/).slice(1);}
 const a=rows(before),b=rows(after);assert.equal(a.length,b.length);let retained=0;
 for(let i=0;i<a.length;i++){const guid=a[i].match(/guid: ([a-f0-9]+)/)[1];if(!guids.has(guid)){assert.equal(b[i],a[i]);retained++;}}
 assert.equal(after.slice(after.indexOf('  '+next+':')),before.slice(before.indexOf('  '+next+':')));
 return{totalRows:a.length,changedRows:128,unchangedRows:retained,remainingLibraryExact:true};
}
const appearance=unaffectedLibrary('Assets/Game/Resources/ModularAppearanceLibrary.asset','Sources','Pieces');
const grips=unaffectedLibrary('Assets/Game/Resources/WeaponGripLibrary.asset','Frames','Bindings');
assert(!fs.existsSync('C:/Users/Kevin/.git'));assert(!fs.existsSync('.git'));
save(root+'/Preservation.json',JSON.stringify({utc:new Date().toISOString(),verifiedBackupFiles:changes.length,changedFiles:changed.length,unchangedFiles:changes.length-changed.length,appearance,grips,oldClipsAndGuidsPreserved:true,noGit:true,changed},null,2));
const html=`<!doctype html><html lang="es"><meta charset="utf-8"><title>Edrath · animaciones del protagonista</title><style>body{background:#172025;color:#e5dfcc;font:17px system-ui;max-width:1150px;margin:30px auto;padding:16px}select,input{font:inherit}main{display:flex;flex-wrap:wrap;gap:22px}figure{margin:0}img{background:#263239;image-rendering:pixelated;object-fit:contain;width:320px;height:420px}a{color:#9edbc7}</style><h1>Caminar y correr: nuevas poses</h1><p>128 fotogramas nuevos, ocho direcciones. La cabeza usa los píxeles originales aprobados. Candidato integrado; naturalidad y aceptación artística pendientes.</p><label>Movimiento <select id="gait"><option value="Walk">Caminar</option><option value="Run">Correr</option></select></label> <label>Vista <select id="view">${names.map(n=>'<option>'+n+'</option>').join('')}</select></label> <label>Ropa <select id="costume"><option value="0">Original</option><option value="1">Prendas modulares</option></select></label><main><figure><figcaption>Antes · ciclo completo</figcaption><img id="before"></figure><figure><figcaption>Ahora · ciclo completo</figcaption><img id="after"></figure><figure><figcaption>Render real de la campaña · bastón</figcaption><img id="game"></figure></main><p>Los renders se capturaron en un suelo temporal de ensayo, usando el protagonista real cargado por Boot → MainMenu → VeldrathReference. No son una revisión del paisaje ni una partida completa. Los cuatro tipos de arma se comprobaron numéricamente; estas capturas muestran el bastón.</p><p><a href="Preservation.json">Conservación de archivos y bibliotecas</a> · <a href="Registration.json">Registro de poses</a> · <a href="Evidence/${campaign}/Summary.json">Prueba de campaña: 1.024 combinaciones</a></p><script>const gait=document.getElementById('gait'),view=document.getElementById('view'),costume=document.getElementById('costume');function update(){const name=gait.value+'_'+view.value;document.getElementById('before').src='Review/Before/'+name+'.png';document.getElementById('after').src='Review/'+name+'.png';document.getElementById('game').src='Review/Gameplay/'+costume.value+'-'+name+'.png'}[gait,view,costume].forEach(e=>e.onchange=update);update();</script></html>`;
save(root+'/Gallery.html',html);console.log(JSON.stringify({campaign,appearance,grips,changedFiles:changed.length,unchangedFiles:changes.length-changed.length,loops:48}));
