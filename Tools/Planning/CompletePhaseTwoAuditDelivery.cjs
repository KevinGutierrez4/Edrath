// Package only the completed audit. No game-source mutations or new Unity runs.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process');
const root=path.resolve(__dirname,'../..');process.chdir(root);
const dir='Docs/DevelopmentRoadmap/Phase2Review',ev=dir+'/Evidence';
const read=p=>JSON.parse(fs.readFileSync(p,'utf8'));
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
const write=(p,x)=>fs.writeFileSync(p,JSON.stringify(x,null,2)+'\n',{flag:'wx'});
if(fs.existsSync(ev+'/DeliveryValidation.json'))throw Error('Delivery already completed; inspect it instead of repeating.');
const baseline=read(ev+'/Baseline.json'),oldPaths=new Set(baseline.files.map(f=>f.path));
const changed=baseline.files.filter(f=>!fs.existsSync(f.path)||sha(f.path)!==f.sha256);
const added=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!oldPaths.has(p));
if(changed.length||added.length)throw Error(JSON.stringify({changed,added}));
const suites={};for(const mode of ['edit','play']){
 const stem='Docs/Verification/Phase2Billboard/runs/phase2-review-'+mode+'-20261108-01';
 const xml=fs.readFileSync(stem+'.xml','utf8');
 suites[mode]={json:stem+'.json',xml:stem+'.xml',cases:[...xml.matchAll(/<test-case\b[^>]*>/g)].map(m=>({name:(m[0].match(/fullname="([^"]*)"/)||m[0].match(/name="([^"]*)"/))[1],result:m[0].match(/result="([^"]*)"/)[1]}))};
}
write(ev+'/TestCoverage.json',{utc:new Date().toISOString(),method:'Actual test-case entries from the completed current XML runs; no new test execution.',suites,nativeChecks:read(ev+'/WindowsPlayer/result.json').checks});
fs.writeFileSync(dir+'/ReviewProgress.md',`# Revisión de Fase 2 — auditoría terminada, fase sin cerrar

2026-11-08. Entrega: [Phase2CurrentAudit.md](Phase2CurrentAudit.md) y [galería](Gallery.html). Trabajo detenido para revisión y autorización; no implementar automáticamente.

Se retomó el proyecto existente. Unity6000.5.5f1/PID21660, Cinemachine3.1.7. Nuevas ejecuciones completas:127/127 EditMode,119/119 PlayMode; EXE existente de identidad03, ejecución nueva PID49880 del16:11:52 al16:17:18UTC:358/358, cero errores del juego y salida nativa0. No repetir estas ejecuciones por cambios exclusivamente documentales. No se generó una build nueva:2.999 archivos de contenido/configuración coinciden con su snapshot.

Hallazgo R1 confirmado y SIN CORREGIR: banda ancha de piel bajo el rostro de Axe_Front_0; fuentePNG, composición runtime y renders3D original/camisa.545/545 píxeles del rostro canónico coinciden; fila107:22 colores de piel frente a7 en referencia. Pose sin HeadPose, fuera de las55 anteriores; usada por Basic/Strong/Special_Front. No es fallo de cámara o socket. Las otras diferencias de triaje no son automáticamente errores anatómicos.

Revisión visual terminada:33 hojas de cuello,16 accesorios,24 familias,5 movimiento nativo,160 muestras de marcha/carrera desarmado y4armas. Se abrió además Axe NeckBands-02 uniforme2x,5 renders de pose,4 ejemplos GameView/resoluciones y4 renders nativos fuera de pantalla, Q trasera y desarmado nativos;100 imágenes explícitas inventariadas con hashes. Cuatro matrices GameView:16 capturas, cero píxeles desiguales medidos,1280x960/1920x1080/2560x1080/900x1600. Ventana nativa efectiva1280x720: no confundir con renders offscreen.

R2: algunas vistas de bastón/hacha ocultan parte del rostro; requiere juicio visual. L1: preview de ataque/carga/especial genérica desarmada, no simulación exacta de combate. Revisar legibilidad de UI vertical. F02-17 sigue pendiente de aprobación humana. Propuesta de estado de los27 objetivos:24 verificados técnicos,1 errorR1,1 parcial y1 manual. El maestro26V/1M y CurrentTaskState NO se editaron, por restricción del encargo.

Fuentes/metadatos:120 scripts,704 registros de apariencia/manos,32 bindings; ocho vistas;9 peinados,6 colores,6 superiores y5 inferiores contando originales. Ledger4.762 archivos sin diferencias. Auditoría final16:26:41UTC:seis escenas limpias/cero scripts ausentes;PrototypeRoom detenido/sin compilación.

Integridad:3.071 archivos protegidos idénticos y cero añadidos a Assets/Packages/ProjectSettings. GDD, maestro, cámara, materiales, arte y gameplay intactos. No instalaciones ni servicios externos. Alt+Tab OS y DualShock4 físico no ejecutados/aprobados. No se inició otra fase ni se concedió aprobación artística.

Skills realmente usadas y límites en ToolsLibrary/UsageLog.md. Respaldo previo Phase2ReviewBefore_20261108_01 más puntero de evidencia; cierre documental Phase2CurrentAudit_20261108_01. Índices/resultados/hashes en Evidence. El intento NeckBands01 es anisotrópico y está excluido de proporciones; usar02 o los renders originales.

Pendiente tras esta entrega: revisión del usuario y autorización concreta antes de corregir R1, mejorar porte/preview/personalización, actualizar maestro o modificar cámara. No hay pruebas ejecutándose ni implementación en curso.
`);
const report=dir+'/Phase2CurrentAudit.md',text=fs.readFileSync(report,'utf8');
const ids=[...text.matchAll(/^\| (F02-\d\d) \|/gm)].map(m=>m[1]);
const expected=Array.from({length:27},(_,i)=>'F02-'+String(i+1).padStart(2,'0'));
if(JSON.stringify(ids)!==JSON.stringify(expected))throw Error('Checklist table incomplete or duplicated');
const failures=[],links=[];
function checkLink(from,to){
 to=to.split('#')[0];if(!to||/^[a-z]+:/i.test(to))return;
 const resolved=path.resolve(path.dirname(from),decodeURIComponent(to));
 if(!resolved.startsWith(root+path.sep))throw Error('Link escaped project: '+to);
 const p=path.relative(root,resolved).replaceAll('\\','/');links.push({from,target:p});
 if(!fs.existsSync(resolved)&&p!==ev+'/DeliveryValidation.json')failures.push({from,target:p});
}
for(const p of [report,dir+'/ReviewProgress.md']){
 const s=fs.readFileSync(p,'utf8');for(const m of s.matchAll(/\]\(([^)]+)\)/g))checkLink(p,m[1]);
 if(s.includes('\ufffd'))throw Error('Invalid UTF8 in '+p);
}
for(const m of fs.readFileSync(dir+'/Gallery.html','utf8').matchAll(/(?:href|src)="([^"]+)"/g))checkLink(dir+'/Gallery.html',m[1]);
if(failures.length)throw Error(JSON.stringify(failures));
const tools=fs.readdirSync('Tools/Planning').filter(n=>/PhaseTwo.*\.cjs$/.test(n)).map(n=>'Tools/Planning/'+n);
const evidence=new Set([...walk(dir),...tools,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md']);
// Fixed evidence directories from this audit, plus current fixed-command run files.
for(const p of ['Docs/Verification','Docs/VisualAuditAndCamera/Evidence'])for(const q of walk(p)){
 if(/(?:phase2-review-(?:edit|play|status|postplay-status|project)-20261108|(?:play|creator|creator-attachments|creator-resolutions|captures)-20261108T1[56])/.test(q))evidence.add(q);
}
for(const p of read(ev+'/VisualReview.json').openedImages.map(x=>x.path))evidence.add(p);
const inventory=[...evidence].sort().map(p=>({path:p,bytes:fs.statSync(p).size,sha256:sha(p)}));
write(ev+'/DeliveryManifest.json',{utc:new Date().toISOString(),scope:'Audit documents, tools, evidence and capture hashes. Original captures retained; this is not a duplicate archive of all PNGs. DeliveryValidation and backup manifests are subsequent self-excluded annexes.',files:inventory});
const backup='Phase2CurrentAudit_20261108_01',annex=backup+'_Validation';
const copyFiles=[...walk(dir).filter(p=>!p.endsWith('.png')&&!p.endsWith('.jpg')),...tools,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'];
const result=cp.spawnSync(process.execPath,['Tools/Verification/BackupFiles.cjs',backup,...copyFiles],{cwd:root,encoding:'utf8'});
if(result.status!==0)throw Error(result.stderr||result.stdout);console.log(result.stdout.trim());
const manifest=read('.phase-backups/'+backup+'/Manifest.json');
for(const e of manifest.entries)if(sha(e.path)!==e.sha256||sha(e.backup)!==e.sha256)throw Error('Backup mismatch '+e.path);
for(const f of baseline.files)if(sha(f.path)!==f.sha256)throw Error('Late protected-source mutation '+f.path);
write(ev+'/DeliveryValidation.json',{utc:new Date().toISOString(),auditComplete:true,phaseClosed:false,implementationPerformed:false,humanArtApproval:false,protectedFilesUnchanged:baseline.files.length,addedGameFiles:0,checklistRows:ids,localLinksChecked:links.length,brokenLinks:failures,explicitImagesOpened:read(ev+'/VisualReview.json').openedImages.length,inventoryFiles:inventory.length,backup:{path:'.phase-backups/'+backup+'/Manifest.json',verifiedCopies:manifest.entries.length},validationAnnex:'.phase-backups/'+annex+'/Manifest.json',tests:{edit:127,play:119,windows:358,windowsExit:0},pending:['User review and authorization','R1 correction and corresponding regression/build after authorization','F02-17 human visual acceptance','R2 carry-pose readability decision','OS Alt+Tab and physical DualShock4 deferred'],stoppedForReview:true});
const annexResult=cp.spawnSync(process.execPath,['Tools/Verification/BackupFiles.cjs',annex,ev+'/DeliveryValidation.json'],{cwd:root,encoding:'utf8'});
if(annexResult.status!==0)throw Error(annexResult.stderr||annexResult.stdout);console.log(annexResult.stdout.trim());
for(const e of read('.phase-backups/'+annex+'/Manifest.json').entries)if(sha(e.path)!==e.sha256||sha(e.backup)!==e.sha256)throw Error('Validation annex mismatch');
console.log(JSON.stringify({completeAudit:true,phaseClosed:false,protectedFiles:baseline.files.length,inventoryFiles:inventory.length,backupCopies:manifest.entries.length,links:links.length,imagesExplicitlyOpened:100}));
