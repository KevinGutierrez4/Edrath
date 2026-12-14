// Run only after the named images have been opened and inspected by the agent.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/FirstLamentConceptTarget_20261128_01';
const id=process.argv[2];if(!/^[\w-]+$/.test(id||''))throw Error('Explicit reviewed native run required');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
const native=read(doc+'/Processes/player-'+id+'/NativeResult.json');if(!native.success||native.failed||native.runtimeErrors||native.nativeExitCode!==0)throw Error('Actual successful native receipt required');
const collection=doc+'/Players/'+id+'/Collection';
const reviewed=['Target-Staff-window.png','Target-Staff-1280x960.png','Target-Axe-1920x1080.png','Target-Rapier-2560x1080.png','Target-Bow-900x1600.png','Architecture-Entry-view0.png','Architecture-Mural-view0.png','Architecture-Sap-view0.png','Architecture-Guardian-view0.png','Target-threshold-reverse.png'].map(n=>collection+'/'+n);
for(const p of reviewed)if(!fs.existsSync(path.join(root,p)))throw Error('Missing reviewed image '+p);
const gate=read(doc+'/RootContactFinal/BuildGate.json');
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const changed=gate.sources.filter(p=>!fs.existsSync(path.join(root,p.path))||hash(p.path)!==p.sha256);
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
const known=new Set(gate.sources.map(p=>p.path));
const outsideGate=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!known.has(p));
// Match the explicit gate policy. Keep these pre-existing runner scenes untouched.
const excludedRunnerFiles=outsideGate.filter(p=>/^Assets\/InitTestScene[\w-]+\.unity(?:\.meta)?$/.test(p)).map(p=>({path:p,sha256:hash(p),createdUtc:fs.statSync(path.join(root,p)).birthtime.toISOString(),retained:true}));
const excluded=new Set(excludedRunnerFiles.map(p=>p.path));const extra=outsideGate.filter(p=>!excluded.has(p));
if(changed.length||extra.length)throw Error('Source drift '+JSON.stringify({changed,extra}));
const review={utc:new Date().toISOString(),reviewer:'Codex technical image inspection',nativeId:id,build:native.build,reviewedImages:reviewed,sourceMatchesExecutedBuild:true,sourceFiles:gate.sources.length,excludedRunnerFiles,findings:[
 'Mural framing shows the complete arch and corridor beyond, warm localized braziers and darker interior.',
 'Guardian roots now retain the visible upper trunk/branches instead of the buried stumps in native 01.',
 'Production camera screenshots retain the original protagonist, equipped weapons and floor contact; no magenta diagnostic frames are presented as normal appearance.'
 ],limitations:[
 'This is a concept-directed game adaptation, not a pixel-identical recreation of the illustration.',
 'Generic roots have simpler branching, stone relief is more regular and the capitals/vault ornament are less detailed than the concept.',
 'Realtime lighting, Pixel Art presentation and existing camera framing remain; no paired performance benchmark or hardware certification.',
 'Human artistic acceptance, duration/discovery playtest and previously deferred physical validations remain pending.'
 ],humanArtApproved:false,phaseClosed:false};
fs.writeFileSync(path.join(root,doc,'VisualReview.json'),JSON.stringify(review,null,2));
const report=path.join(root,doc,'ImplementationReport.md');
fs.appendFileSync(report,'\n## Acta de revisión de las imágenes finales\n\nSe abrieron y revisaron diez imágenes del EXE final: ventana real, cuatro armas/aspectos, cuatro salas y umbral inverso. [Acta, imágenes exactas y límites](VisualReview.json). Los troncos de Guardian ya no quedan reducidos a bases enterradas; el paso central del Mural conserva el arco completo y la luz localizada. Las fuentes actuales coinciden con los '+gate.sources.length+' archivos del gate usado por la build ejecutada. Se conservan dos archivos InitTestScene preexistentes del 26/11, excluidos desde el inicio por la política explícita del gate; sus hashes y fechas figuran en el acta. No hay otros archivos de fuente adicionales ni cambios de contenido.\n\nLa adaptación todavía difiere de la ilustración: ramificación más sencilla en raíces genéricas, piedra más regular y capiteles/bóvedas con menos ornamento. Estas diferencias quedan expuestas para revisión, sin declararlas una coincidencia artística exacta. Los dos avisos de compilación son CS0618 preexistentes en CanonicalVeldrathGrove.cs:44; se conservan en el registro y no se modificó ese sistema ajeno al acabado.\n');
const gallery=path.join(root,doc,'Gallery.html');let html=fs.readFileSync(gallery,'utf8');
const before='Players/target-native-20261128-01/Collection/Architecture-Guardian-view0.png',after='Players/'+id+'/Collection/Architecture-Guardian-view0.png';
html=html.replace('<h2>Cuatro armas</h2>','<h2>Corrección de raíces: build 04 frente a build 05</h2><div class="pair"><figure><img loading="lazy" src="'+before+'" alt="Antes: tronco enterrado"><figcaption>Build 04: tronco superior enterrado, defecto visual conservado.</figcaption></figure><figure><img loading="lazy" src="'+after+'" alt="Después: tronco visible"><figcaption>Build 05: apoyo corregido y colisión propia del tronco.</figcaption></figure></div><p>La ramificación y el ornamento siguen siendo más simples que en el concepto. Esta galería muestra la adaptación real para revisión humana.</p><h2>Cuatro armas</h2>');
fs.writeFileSync(gallery,html);
const statePath=path.join(root,'Docs/DevelopmentRoadmap/CurrentTaskState.json'),state=JSON.parse(fs.readFileSync(statePath,'utf8'));
Object.assign(state.phase9FirstLamentConceptTarget,{updatedUtc:review.utc,latestEdit:'target-root-final-edit-20261128-05',latestPlay:'target-root-final-play-20261128-06',buildGate:doc+'/RootContactFinal/BuildGate.json',visualReview:doc+'/VisualReview.json',scope:'Existing first dungeon/campaign; higher roofs/arches, closed roots and masonry/local light. Original floor/wall XZ footprints and camera/exterior preserved. Six arch proxies and 90 peripheral root capsules added; existing navigation rebuilt. Human artistic comparison remains pending.'});
fs.writeFileSync(statePath,JSON.stringify(state,null,2)+'\n');
fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'),'\nRevisión final de raíces: 90 cápsulas para 18 troncos y navegación regenerada tras descubrir el apoyo enterrado en Windows 04. Windows 05 e imágenes finales revisados; [acta técnica](../../Phase9/FirstLamentConceptTarget_20261128_01/VisualReview.json). El concepto tiene más ramificación y ornamento que la adaptación real; no se concede aprobación artística humana.\n');
const links=[...html.matchAll(/(?:href|src)="([^"]+)"/g)].map(m=>m[1]);const missing=links.filter(p=>!fs.existsSync(path.resolve(root,doc,p)));
fs.writeFileSync(path.join(root,doc,'DeliverableCheck.json'),JSON.stringify({utc:review.utc,linksChecked:links.length,missing,sourceMatchesExecutedBuild:true,sourceFiles:gate.sources.length,excludedRunnerFiles,extraSourceFiles:extra,humanArtApproved:false,phaseClosed:false},null,2));
if(missing.length)throw Error('Missing gallery links');console.log(JSON.stringify({reviewed:reviewed.length,linksChecked:links.length,sourceFiles:gate.sources.length,extra:extra.length}));
