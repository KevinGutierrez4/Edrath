const fs=require('fs'),path=require('path'),crypto=require('crypto');
const doc='Docs/Phase9/DungeonLivingInteriors_20261204_01',old='Docs/Phase9/DungeonInteriors_20261203_01/Captures';
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const receipts=[];
for(const [name,source] of [['Before','before-living-20261204T232251628'],['After','living-final-20261204T235829720']]){
 const out=path.join(doc,'Captures',name);fs.mkdirSync(out,{recursive:true});
 for(const file of fs.readdirSync(path.join(old,source)).filter(n=>/^D[234]-.*\.png$/.test(n))){
  const a=path.join(old,source,file),b=path.join(out,file);fs.copyFileSync(a,b);if(hash(a)!==hash(b))throw Error('Capture copy failed');receipts.push({source:a,path:b,sha256:hash(b)});
 }
}
fs.writeFileSync(path.join(doc,'CaptureCopies.json'),JSON.stringify(receipts,null,2));
const protectedFiles=JSON.parse(fs.readFileSync(path.join(doc,'ProtectedBaseline.json'))).map(r=>({...r,current:hash(r.path),unchanged:hash(r.path)===r.sha256}));
const sources=JSON.parse(fs.readFileSync(path.join(doc,'PreparedModels.json'))).models.map(r=>({id:r.id,source:r.source,sourceUnchanged:hash(r.source)===r.sourceSha256,preparedUnchanged:hash(r.fbx)===r.sha256}));
fs.writeFileSync(path.join(doc,'ProtectedAndSourceVerification.json'),JSON.stringify({success:protectedFiles.every(r=>r.unchanged)&&sources.every(r=>r.sourceUnchanged&&r.preparedUnchanged),protectedFiles,sources},null,2));
let html='<!doctype html><html lang="es"><meta charset="utf-8"><title>Edrath — interiores vivos</title><style>body{background:#111915;color:#e4ddca;font:17px system-ui;margin:30px auto;max-width:1500px;padding:20px}a{color:#cdb57e}img{width:100%;image-rendering:pixelated}section{display:grid;grid-template-columns:1fr 1fr;gap:12px}figure{margin:0}h2{margin-top:35px}details{margin:24px 0}summary{cursor:pointer}small{color:#aba99d}</style><h1>Edrath: El Último Mandato — interiores vivos</h1><p>4 diciembre 2026 · D2, D3 y D4. Capturas reales del motor: izquierda antes, derecha después. Sin aprobación artística humana. <a href="Report.md">Informe, pruebas y límites</a>.</p>';
for(const [d,name] of [[2,'Arboleda'],[3,'Catacumbas'],[4,'Santuario']]){
 html+='<h2>'+name+'</h2><p>Vista central: antes / después</p><section><figure><img src="Captures/Before/D'+d+'-S1-Y0.png" alt="Antes"><figcaption>Antes</figcaption></figure><figure><img src="Captures/After/D'+d+'-S1-Y0.png" alt="Después"><figcaption>Después</figcaption></figure></section><details><summary>Nueve vistas actuales y comparación</summary>';
 for(const f of receipts.filter(r=>r.path.includes('/After/')&&r.path.includes('/D'+d+'-')).map(r=>path.basename(r.path)))html+='<p>'+f+'</p><section><img loading="lazy" src="Captures/Before/'+f+'" alt="Antes '+f+'"><img loading="lazy" src="Captures/After/'+f+'" alt="Después '+f+'"></section>';
 html+='</details>';
}
html+='<p>Las capturas de comparación usan posiciones diagnósticas; los recorridos con el motor real y las pruebas de combate se documentan aparte. La primera mazmorra y el exterior permanecen intactos. Integración en escenas de Unity; no se ha creado una nueva build.</p></html>';
fs.writeFileSync(path.join(doc,'Gallery.html'),html);
console.log(JSON.stringify({captures:receipts.length,protected:protectedFiles.every(r=>r.unchanged),sources:sources.every(r=>r.sourceUnchanged&&r.preparedUnchanged)}));
const taskFiles=new Set();
const enumerate=p=>{for(const e of fs.readdirSync(p,{withFileTypes:true})){const f=path.join(p,e.name).replaceAll('\\','/');if(e.isDirectory())enumerate(f);else taskFiles.add(f);}};
enumerate('Assets/Game/Art/Phase9LivingDungeons_v001');
for(const dir of ['Assets/Tools/StudioMapIntegration/Editor','Tools/DungeonInteriorPolish'])for(const n of fs.readdirSync(dir))if(/Living|PrepareLiving|InspectLivingPair|StudioBatch/.test(n))taskFiles.add(dir+'/'+n);
for(const p of ['Assets/Game/Scripts/Phase7/Runtime/LivingDungeonAmbience.cs','Assets/Game/Scripts/Phase7/Tests/PlayMode/LivingDungeonJourney.cs','Assets/Game/Scripts/Phase7/Tests/PlayMode/RegionalBlackPollenJourney.cs','Assets/Tools/StudioMapIntegration/Tests/EditMode/LivingDungeonEditTests.cs','Assets/Tools/StudioMapIntegration/Tests/EditMode/DungeonInteriorPolishTests.cs','Tools/Verification/RunLivingDungeonTests.cjs','Assets/Scenes/VeldrathWhisperGrove.unity','Assets/Scenes/VeldrathBlackPollen.unity','Assets/Scenes/VeldrathSanctuary.unity']){taskFiles.add(p);if(fs.existsSync(p+'.meta'))taskFiles.add(p+'.meta');}
fs.writeFileSync(path.join(doc,'TaskFiles.json'),JSON.stringify([...taskFiles].sort().map(p=>({path:p,bytes:fs.statSync(p).size,sha256:hash(p)})),null,2));
const latestLedger=new Map();for(const line of fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split(/\r?\n/)){const r=JSON.parse(line);latestLedger.set(r.id,r);}
const checked=[];for(const r of latestLedger.values())if(r.id.startsWith('phase9/living-dungeons-20261204/'))for(const f of r.files)checked.push({id:r.id,path:f.path,exists:fs.existsSync(f.path),match:fs.existsSync(f.path)&&hash(f.path)===f.sha256});
fs.writeFileSync(path.join(doc,'ScopedRegistryCheck.json'),JSON.stringify({success:checked.every(r=>r.match),checked:checked.length,results:checked},null,2));
if(!checked.every(r=>r.match))throw Error('Scoped registry mismatch');
