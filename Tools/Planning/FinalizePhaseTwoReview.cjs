// Audit evidence only. Does not mutate game files, settings, GDD or checklist.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..');process.chdir(root);
const base='Docs/DevelopmentRoadmap/Phase2Review',ev=base+'/Evidence';
const read=p=>JSON.parse(fs.readFileSync(p,'utf8'));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const list=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?list(p+'/'+e.name):[p+'/'+e.name]);
const write=(p,j)=>fs.writeFileSync(p,JSON.stringify(j,null,2)+'\n',{flag:'wx'});
const baseline=read(ev+'/Baseline.json'),protectedSet=new Set(baseline.files.map(f=>f.path));
const differences=baseline.files.filter(f=>!fs.existsSync(f.path)||hash(f.path)!==f.sha256);
const additions=['Assets','Packages','ProjectSettings'].flatMap(list).filter(p=>!protectedSet.has(p));
const build=read(baseline.previousBuildSnapshot);
const buildDifferences=build.files.filter(f=>!fs.existsSync(f.path)||hash(f.path).toUpperCase()!==f.sha256.toUpperCase());
if(differences.length||additions.length||buildDifferences.length)throw Error(JSON.stringify({differences,additions,buildDifferences}));
if(process.argv[2]==='integrity'){
 const p=read('Docs/VisualAuditAndCamera/Evidence/phase2-review-project-20261108-02-final/project.json');
 const edit=read('Docs/Verification/Phase2Billboard/runs/phase2-review-edit-20261108-01.json');
 const play=read('Docs/Verification/Phase2Billboard/runs/phase2-review-play-20261108-01.json');
 const player=read(ev+'/WindowsPlayer/result.json'),exit=read(ev+'/WindowsPlayer/exit.json');
 const xmlCounts={};for(const [name,r] of [['edit',edit],['play',play]]){
  const xml=fs.readFileSync('Docs/Verification/Phase2Billboard/runs/'+r.runId+'.xml','utf8');
  const cases=[...xml.matchAll(/<test-case\b[^>]*>/g)].map(m=>m[0]);
  const passed=cases.filter(s=>/result="Passed"/.test(s)).length;
  if(cases.length!==r.passed||passed!==r.passed||!r.success||r.failed||r.skipped||r.inconclusive)throw Error('Test evidence mismatch '+name);
  xmlCounts[name]={cases:cases.length,passed,runId:r.runId,processId:r.processId,utc:r.utc};
 }
 if(p.issues.length||p.scenes.some(s=>s.dirtyBefore||s.dirtyAfter||s.missingScripts)||!player.success||player.gameErrors||exit.code!==0||player.checks.some(c=>!c.passed))throw Error('Runtime verification failed');
 write(ev+'/IntegrityFinal.json',{utc:new Date().toISOString(),protectedFiles:baseline.files.length,differences,addedGameFiles:additions,buildFiles:build.files.length,buildDifferences,projectAudit:{path:'Docs/VisualAuditAndCamera/Evidence/phase2-review-project-20261108-02-final/project.json',utc:p.utc,issues:p.issues,scenes:p.scenes},tests:xmlCounts,player:{checks:player.checks.length,passed:player.checks.filter(c=>c.passed).length,gameErrors:player.gameErrors,scope:player.scope,completeScope:player.completeScope,deferredChecks:player.deferredChecks,...exit},humanArtApproval:false,implementationPerformed:false});
 console.log('Integrity and executed tests verified; '+baseline.files.length+' protected files unchanged.');
}else if(process.argv[2]==='package'){
 const reviewed=['Accessories','Neck','NativeMotion','Families'].flatMap(n=>list(base+'/Captures/'+n).filter(p=>p.endsWith('.png')));
 reviewed.push(base+'/Captures/NeckBands-02/Axe-reference-and-pose0.png');
 const world='Docs/VisualAuditAndCamera/Evidence/play-20261108T160521246/';
 reviewed.push(...['default-Axe_Front_0','shirt-Axe_Front_0','default-Staff_Front_0','default-Rapier_Front_0','default-Bow_Front_0'].map(n=>world+n+'.png'));
 reviewed.push(...['look0-Idle','look0-Run','look0-Axe'].map(n=>'Docs/Verification/NeckIntegrity/play-20261108T160233476/'+n+'.png'));
 reviewed.push(...['UI-1-v1','1-v1-d0-m0'].map(n=>'Docs/Verification/Accessories/creator-20261108T155114147/'+n+'.png'));
 const player=ev+'/WindowsPlayer/';
 reviewed.push(...['orbit-combat-Axe-Basic-0','axe-rear-q-d4-impact','54-Unarmed-RunRight-frame2','grip-Staff-1280x960','grip-Axe-1920x1080','grip-Rapier-2560x1080','grip-Bow-900x1600'].map(n=>player+n+'.png'));
 const views='Docs/Verification/Phase3/captures-20261108T160808272/';
 reviewed.push(...['Staff-1280x960','Axe-1920x1080','Rapier-2560x1080','Bow-900x1600'].map(n=>views+n+'.png'));
 for(const p of reviewed)if(!fs.existsSync(p))throw Error('Reviewed image missing: '+p);
 write(ev+'/VisualReview.json',{utc:new Date().toISOString(),reviewer:'Codex technical image inspection; no human artistic approval',openedImages:reviewed.map(p=>({path:p,sha256:hash(p)})),groups:{accessorySheets:16,neckSheets:33,familySheets:24,nativeMotionSheets:5},limits:['Finite samples; not all wardrobe permutations or continuous video frames.','Family sheets opened with viewer resizing for overview; source crops unscaled and full PNGs retained.','Transparent RGB in raw neck atlases is not visible geometry; matte derivatives preserve opaque pixels.','NeckBands attempt01 has anisotropic scaling and is excluded from proportion evidence; only Axe attempt02 explicitly opened.','Only four representative GameView images and four representative native offscreen grip images explicitly opened; all16 GameView files have numerical pixel controls.','Native window1280x720; four other native resolutions are offscreen camera renders.','R1 visually exposed in current default and shirt Editor world renders; customized native scarf can hide it.'],findings:[{id:'R1',status:'Confirmed preexisting visual defect, not fixed',pose:'Axe_Front_0',evidence:[world+'default-Axe_Front_0.png',world+'shirt-Axe_Front_0.png',base+'/Captures/Neck/Axe-look0-neck.png',base+'/Captures/NeckBands-02/Axe-reference-and-pose0.png']},{id:'R2',status:'Readability decision pending human review',detail:'Staff gem and axe head occlude part of the face from some carrying views. Grip alignment alone does not approve the pose.'},{id:'L1',status:'Known preview limitation',detail:'Creator attack/charge/special use generic unarmed poses, not each weapon combat clip.'}],humanApproval:false});
 const rel=p=>path.relative(base,p).replaceAll('\\','/');
 const esc=s=>s.replaceAll('&','&amp;').replaceAll('"','&quot;').replaceAll('<','&lt;');
 const section=(title,paths)=>'<details><summary>'+esc(title)+'</summary>'+paths.map(p=>'<figure><a href="'+esc(rel(p))+'"><img loading="lazy" src="'+esc(rel(p))+'" alt="'+esc(path.basename(p))+'"></a><figcaption>'+esc(path.basename(p))+'</figcaption></figure>').join('')+'</details>';
 let html='<!doctype html><html lang="es"><meta charset="utf-8"><title>Fase2: auditoría visual actual</title><style>body{font:17px system-ui;background:#11191e;color:#e7e4d5;max-width:1200px;margin:auto;padding:24px}a{color:#b2d5ee}img{max-width:100%;height:auto;image-rendering:pixelated;background:#0c1418}figure{margin:22px 0}summary{cursor:pointer;padding:16px;background:#273b34;margin:8px 0}figcaption{overflow-wrap:anywhere;font:14px monospace}</style><h1>Auditoría Fase2 — 8 noviembre2026</h1><p>Revisión técnica; sin aprobación artística humana. No se implementaron correcciones. <a href="Phase2CurrentAudit.md">Informe y límites</a>.</p><h2>R1: banda bajo el rostro del hacha</h2><p>Presente en la fuente y en el mundo actual. Las pruebas técnicas no la descartan. Primera imagen base; segunda con camisa. Comparación: referencia arriba y pose0 abajo, ocho vistas. Otras bandas requieren valoración individual.</p>';
 html+=world&&[world+'default-Axe_Front_0.png',world+'shirt-Axe_Front_0.png',base+'/Captures/NeckBands-02/Axe-reference-and-pose0.png'].map(p=>'<figure><img src="'+esc(rel(p))+'" alt="'+esc(path.basename(p))+'"><figcaption>'+esc(path.basename(p))+'</figcaption></figure>').join('');
 html+=section('Movimiento nativo: desarmado y cuatro armas, cámaras0°/90°',reviewed.filter(p=>p.includes('/NativeMotion/')));
 html+=section('Cuello: 33 hojas, tres apariencias; atención a Axe/look0/fotograma0',reviewed.filter(p=>p.includes('/Captures/Neck/')));
 html+=section('Peinados y prendas:24 hojas, fotograma2 por acción',reviewed.filter(p=>p.includes('/Families/')));
 html+=section('Accesorios:16 hojas,640 muestras',reviewed.filter(p=>p.includes('/Captures/Accessories/')));
 html+=section('GameView: cuatro ejemplos de las cuatro resoluciones',reviewed.filter(p=>p.startsWith(views)));
 html+=section('Windows: ventana real y renders fuera de pantalla',reviewed.filter(p=>p.startsWith(player)));
 html+='<p>Columnas de las hojas: ocho vistas. Las capturas completas y los índices conservan procedencia y coordenadas. Ninguna hoja es una nueva ejecución de combate. Alt+Tab y mando físico siguen pendientes.</p></html>';
 fs.writeFileSync(base+'/Gallery.html',html,{flag:'wx'});
 console.log(JSON.stringify({reviewedImages:reviewed.length,unchangedProtectedFiles:baseline.files.length}));
}else throw Error('Choose integrity or package');
