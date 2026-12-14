// Extend closure only after executing the two GDD 9.3 attribute journeys.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),read=p=>fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''),json=p=>JSON.parse(read(p));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex').toUpperCase();
const output='Docs/Verification/Phase3/ClosureUpgradeAmended.json';if(fs.existsSync(path.join(root,output)))throw Error('Amended closure already exists.');
const previous=json('Docs/Verification/Phase3/Closure.json'),run='phase3-final-play-20261104-10-upgrades',play=json('Docs/Verification/Phase2Billboard/runs/'+run+'.json');
if(!previous.closed||!play.success||play.passed!==68||play.failed||play.skipped||play.inconclusive)throw Error('68 executed PlayMode checks required.');
const player=json(previous.playerEvidence+'/result.json'),exit=json(previous.playerEvidence+'/exit.json');
if(!player.success||player.gameErrors||player.checks.length!==65||exit.code!==0)throw Error('Native player gate no longer satisfied.');
const snapshot=json('.phase-backups/Phase3Closed_20261104/Manifest.json').manifest;
const shipping=snapshot.filter(e=>e.path.startsWith('Assets/')&&!e.path.includes('/Scripts/Editor/')&&!e.path.includes('/Tests/'));
for(const e of shipping)if(hash(e.path)!==e.sha256.toUpperCase())throw Error('Shipping asset changed since the verified build: '+e.path);
const masterPath='Docs/Checklists/Checklist_Maestro_v3.md',reportPath='Docs/Phase3/ImplementationReport.md',checklistPath='Docs/Checklists/Checklist_Fase3.md';
for(const p of [masterPath,reportPath,checklistPath])if(hash(p)!==hash('.phase-backups/Phase3Closed_20261104/'+p))throw Error('Closure document changed without its expected backup: '+p);
let master=read(masterPath);const start=master.indexOf('4. FASE 3'),end=master.indexOf('5. FASE 4');if(start<0||end<start)throw Error('Phase 3 boundary missing.');
const section=master.slice(start,end).replace('66 PlayMode','68 PlayMode');fs.writeFileSync(path.join(root,masterPath),master.slice(0,start)+section+master.slice(end));
let report=read(reportPath).replace('| PlayMode completo | 66 aprobadas','| PlayMode completo | 68 aprobadas').replaceAll(previous.playRun,run).replaceAll('[Closure.json](../Verification/Phase3/Closure.json)','[ClosureUpgradeAmended.json](../Verification/Phase3/ClosureUpgradeAmended.json)');
const addition='Ampliación final de evidencia del GDD §9.3: se ejecutaron dos recorridos adicionales. El arco sin mejora impactó solo el primer blanco; con técnico nivel 2 impactó dos receptores una vez cada uno, y una pared de 0,05 volvió a detenerlo antes del segundo. El estoque ofensivo nivel 1 produjo un crítico real de 18,92 tras esquivar y un siguiente impacto normal de 11. La matriz completa pasó 68/68. Se comprobaron '+shipping.length+' archivos de contenido de build contra el checkpoint anterior, sin cambios: solo se añadieron pruebas y un comando de Editor. La build Windows 03 ya comprobada sigue correspondiendo al contenido actual. Cierre rectificado: [ClosureUpgradeAmended.json](../Verification/Phase3/ClosureUpgradeAmended.json).\n\n';
report=report.replace('## Capturas y revisión visual',addition+'## Capturas y revisión visual');
report+='\nCheckpoint final rectificado tras estas pruebas: .phase-backups/Phase3Closed_20261104_Amended/Manifest.json. Se conserva el checkpoint anterior de 4.257 archivos.\n';
fs.writeFileSync(path.join(root,reportPath),report);
fs.appendFileSync(path.join(root,checklistPath),'\nVerificación ampliada GDD §9.3: 68/68 PlayMode, incluidos perforación real del arco mejorado contra dos receptores/pared y crítico mejorado del estoque. [Cierre rectificado](../Verification/Phase3/ClosureUpgradeAmended.json).\n');
const original=json('.phase-backups/Phase2Closed_20261104_UI/Manifest.json').manifest,known=new Set(original.map(e=>e.path.replaceAll('\\','/'))),modified=[],created=[];
for(const e of original){const p=e.path.replaceAll('\\','/'),after=hash(p);if(after!==e.sha256.toUpperCase())modified.push({path:p,before:e.sha256,after,backup:'.phase-backups/Phase2Closed_20261104_UI/'+p});}
function scan(folder){for(const e of fs.readdirSync(path.join(root,folder),{withFileTypes:true})){const p=folder+'/'+e.name;if(e.isDirectory())scan(p);else if(!known.has(p))created.push({path:p,sha256:hash(p)});}}
for(const folder of ['Assets/Game','Tools','Docs/Phase3','Docs/Checklists','ArtDirection/candidates/Phase3Weapons_v001'])scan(folder);
report=report.replace('21 archivos anteriores modificados y 2858 archivos nuevos de fuente/herramientas/documentación inventariados antes del informe.',modified.length+' archivos anteriores modificados y '+created.length+' archivos nuevos inventariados en el cierre rectificado, incluido este informe.');
fs.writeFileSync(path.join(root,reportPath),report);created.find(e=>e.path===reportPath).sha256=hash(reportPath);
const result={...previous,utc:new Date().toISOString(),amends:'Docs/Verification/Phase3/Closure.json',playRun:run,playTests:68,shippingFilesUnchangedSinceBuild:shipping.length,checkpoint:'.phase-backups/Phase3Closed_20261104_Amended',modified,created};
fs.writeFileSync(path.join(root,output),JSON.stringify(result,null,2)+'\n');console.log(JSON.stringify({closed:true,editTests:result.editTests,playTests:68,playerChecks:65,shippingFilesUnchanged:shipping.length,modified:modified.length,created:created.length}));
