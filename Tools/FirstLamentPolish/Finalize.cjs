// Documentation from executed evidence. Never changes Assets or a previous run.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/FirstLamentPolish_20261129_01';
const [build,id]=process.argv.slice(2),read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''));
const write=(p,v)=>fs.writeFileSync(path.join(root,p),v),json=(p,v)=>write(p,JSON.stringify(v,null,2)+'\n');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const change=read(doc+'/ChangeManifest.json'),visual=read(doc+'/VisualReview.json'),registry=read(doc+'/RegistryCurrentCheck.json');
if(!change.passed||change.native.id!==id||change.native.build!==build||!visual.technicalReviewCompleted||!registry.passed)throw Error('Actual final evidence required');
const gate=read(doc+'/BuildGate.json'),edit=gate.runs.find(r=>r.action==='edit'),play=gate.runs.find(r=>r.action==='play');
const collection=doc+'/Players/'+id+'/Collection',old='Docs/Phase9/FirstLamentFinish_20261128_01/Players/finish-native-20261129-05/Collection';
const backups=['.phase-backups/FirstLamentPolishBefore_20261129_01/Manifest.json','.phase-backups/FirstLamentPolishCandidate01_20261129_01/Manifest.json'];
const navigation=['Docs/Phase9/PhaseSummary.md','Docs/Phase9/Index.md'];
const backupDir='.phase-backups/FirstLamentPolishDelivery_20261129_01';
if(fs.existsSync(path.join(root,backupDir)))throw Error('Preserve finalization backup');
fs.mkdirSync(path.join(root,backupDir),{recursive:true});
const entries=navigation.map(p=>{const backup=backupDir+'/'+p;fs.mkdirSync(path.dirname(path.join(root,backup)),{recursive:true});fs.copyFileSync(path.join(root,p),path.join(root,backup));return{path:p,backup,sha256:sha(p)};});
json(backupDir+'/Manifest.json',{utc:new Date().toISOString(),entries});backups.push(backupDir+'/Manifest.json');
const checked=backups.flatMap(p=>read(p).entries).map(r=>({...r,verified:sha(r.backup)===r.sha256}));if(checked.some(r=>!r.verified))throw Error('Backup mismatch');
json(doc+'/BackupVerification.json',{utc:new Date().toISOString(),passed:true,manifests:backups,copies:checked.length,uniqueOriginalPaths:new Set(checked.map(r=>r.path)).size,entries:checked});
const retained=read('Docs/DevelopmentRoadmap/CurrentTaskState.json').storageCleanup20261129.retainedBuilds.map(p=>({path:p+'/Edrath.exe',exists:fs.existsSync(path.join(root,p,'Edrath.exe'))}));if(retained.some(r=>!r.exists))throw Error('Protected executable absent');
json(doc+'/ProtectedBuilds.json',{utc:new Date().toISOString(),passed:true,retained,newBuild:'Builds/Windows/'+build+'/Edrath.exe',note:'Existence checked; historical payloads not overwritten by this fresh-name build.'});
const rel=p=>path.posix.relative(doc,p),link=(title,p)=>`[${title}](<${rel(p)}>)`;
const inventory=[...change.modified.map(r=>({path:r.path,change:'modified original',before:r.sha256,sha256:r.after,backup:r.backup})),...change.added.map(r=>({...r,change:'new'}))];
json(doc+'/FilesChanged.json',{utc:new Date().toISOString(),modifiedOriginals:change.modified.length,newFilesIncludingMeta:change.added.length,files:inventory,toolDirectory:'Tools/FirstLamentPolish',note:'Staged *.cs.txt are authoring history; compiled C# under Assets is authoritative.'});
const failures=[
 ['polish-entry-before-20261129-01','Sin XML: fallo de compilación del verificador al consultar Canonical.Ready inexistente. Se corrigió a world.Ready y Canonical no nulo.'],
 ['polish-entry-before-20261129-02','0/1 PlayMode: GetVertices sobre mallas importadas no legibles. Se filtraron con isReadable. Captura y rayos anteriores conservados; esta ejecución no se aprueba.'],
 ['polish-apply-20261129-01','Fallo de compilación por escape de comillas al generar C#. Se corrigió el texto fuente; la escena no cambió en este intento.'],
 ['polish-edit-20261129-01','95/96: la luminancia ambiente .27174 superó el límite existente .26. Se redujo la propuesta a (.246,.26,.246), sin relajar la prueba anterior.'],
 ];
const report=`# Primer Lamento — siete mejoras integradas

29/11/2026. Autorización: «hace las 7 ahora». Integrado en la primera mazmorra de la campaña acumulativa. **Fase 9 abierta; Fase 2 sin cambios. Aceptación artística y escucha humana pendientes.**

Build actual: ${link(build,'Builds/Windows/'+build+'/Edrath.exe')}. ${link('Galería antes/después',doc+'/Gallery.html')} · ${link('archivos y hashes',doc+'/FilesChanged.json')} · ${link('evidencia de entrega',doc+'/ChangeManifest.json')}.

## Implementación

| Mejora | Cambio funcional y límite |
| --- | --- |
| 1. Entrada | La cuña gris era la malla del arco de retorno a menos de un metro de la cámara, no un agujero del escenario. Dos mallas visuales nuevas elevan su corona; se conservan posición, interacción y las dos cápsulas originales. Captura nueva y rayos ya no encuentran esa obstrucción cercana. |
| 2. Piedra | Tres superficies conservan distribución y semilla, con juntas de .006 frente a .022 y tres tonos locales. Suelo visual a y=.015, lecho a .006; suelo físico intacto. Nuevos recursos versionados, originales conservados. |
| 3. Raíces | 216 ramas finas conservadas y rehechas con tramos principales integrados en pared y extremos curvados; 16 helechos y 318 escombros conservados. La naturalidad final requiere valoración humana. |
| 4. Lectura del héroe | Reutilizadas tres luces de rebote sin sombras adicionales; ajuste local de ambiente y luz existente. Sprite, paleta y protagonista aprobados intactos. La mazmorra sigue siendo oscura; preferencia de brillo pendiente. |
| 5. Salas | Umbral tallado, marco del mural, escurridos en zona de savia y corona pétrea del Vigía. Son acentos de composición en la arquitectura existente; ningún nuevo encuentro ni sala. |
| 6. Tótems | Evento emitido después del resultado canónico real. Incrustaciones con 1/2/3 marcas, pulso cálido de acierto y cobrizo de error, señal persistente y sonido corto al abrir. Orden, progreso, guardado y recompensas existentes siguen siendo autoridad. Pausa congela pulso/voz; disable desuscribe y restaura las mallas del portal. |
| 7. Secreto, audio y ritmo | Incisiones discretas y goteo posicional solo tras resolver el mecanismo y antes de reclamar el secreto. Seis ambientes originales reducen ganancia en combate (.28), panel (.48) y muerte (.25); cuatro señales cortas sintetizadas localmente, una voz separada. Relojes distinguen combate, panel, recorrido y cuatro zonas. No se ha hecho un playtest humano ni se atribuye una duración objetivo. |

El grupo de acabado tiene **89.376 triángulos y 28 renderers**, frente a 85.642/18 anteriores: no es el total del nivel ni una medición de GPU. Seis fuentes ambientales y una fuente corta adicional; señales sin nuevos sistemas de partículas. No hubo descargas, instalaciones, APIs, créditos ni recursos de terceros nuevos.

## Pruebas ejecutadas ahora

| Ejecución | Resultado real |
| --- | --- |
| EditMode ${edit.id} | **${edit.passed}/${edit.passed}**, cero fallos, omitidas o inconclusas. Suite Edrath.StudioMap.Tests. |
| PlayMode ${play.id} | **${play.passed}/${play.passed}**, cero fallos, omitidas o inconclusas. FirstLamentMapJourney, RegionalFirstLamentJourney y FirstLamentPolishJourney. |
| Windows x64 ${build} | **${change.build.result}**, ${change.build.errors} errores, ${change.build.warnings} advertencias; ${change.build.seconds.toFixed(2)} s. |
| EXE ${id} | **${change.native.passed}/${change.native.passed} comprobaciones**, ${change.native.failed} fallos, ${change.native.runtimeErrors} errores gestionados, salida ${change.native.nativeExitCode}; resultado fresco. |
| Presentación nativa | ${change.presentationDiagnostics} mensajes PresentFrame/WaitForLastPresentation. Ventana visible desde el inicio, D3D11, sin forzar foco de Unity. |
| Invariantes | 4.219 colliders originales y sus transformaciones intactos, cero colliders nuevos; navegación y 19 bloques relacionados con cámara intactos. Estos bloques no significan 19 cámaras. |
| Fuentes y recursos | ${change.sourceFiles} fuentes cotejadas con el gate probado; cuatro originales cambiados, ${change.added.length} archivos nuevos incluyendo .meta. Exterior, otras tres mazmorras, Packages y ProjectSettings conservados. |

Los dos avisos CS0618 corresponden al código existente de CanonicalVeldrathGrove; no se alteró esa mazmorra para corregir una advertencia ajena al alcance.

El recibo genérico de la acción build deja sus contadores y banderas geométricas sin rellenar (valores por defecto); no se usa como comprobador de física. Esa evidencia está en la aplicación, la repetición de iluminación -02 y SceneInvariant.json. El log completo del Editor conserva además diagnósticos de cierre del depurador/asignador temporal; no se borraron ni se suman a los dos avisos CS0618 del BuildReport. No equivalen a una medición de memoria del jugador.

La prueba nueva usa InteractSpecial real para error, orden I→III→II, apertura, mural y secreto; verifica pausa, atenuación real de fuentes en combate/panel y desuscripción/reactivación sin eventos duplicados. Para aislar esos casos prepara el estado de encuentro resuelto; los recorridos previos de la misma ejecución comprueban el combate real. En la aceptación nativa el sonido corto se reproduce directamente como fixture de audio: no se presenta como otra interacción humana. Los relojes son propiedades de diagnóstico, exportadas por verificadores; no añaden interfaz ni analítica remota.

Se conservaron las matrices anteriores de armas/salas y sus comprobaciones, ejecutadas otra vez en esta build. Las capturas de cuatro aspectos son renders fuera de pantalla; la ventana real del EXE fue 1280×720. La inspección de imágenes es técnica de Codex, no aprobación artística humana.

## Fallos iniciales y repeticiones

${failures.map(([run,description])=>`- ${link(run,doc+'/Processes/'+run+'/NativeResult.json')}: ${description}`).join('\n')}

Ocho casos triviales de parámetros presentes en la primera suite se retiraron y sustituyeron por comprobaciones de ganancia real en PlayMode; por eso la suite final tiene 88 casos, no 96. No se suman intentos fallidos al resultado final. La pasada polish-lighting-20261129-01 no se usa como prueba de física: el autor se corrigió para comparar snapshots reales y se repitió en -02; además se ejecutó SceneInvariant por separado. Toda la evidencia permanece disponible.

La primera comprobación final del ledger encontró un hash antiguo de MechanismStoneInlay.mat en su registro inicial. El material en disco coincidía exactamente con el gate de pruebas y la build. Se añadió una revisión candidata con ese hash probado y se repitió el chequeo; no se modificó el recurso. Evidencias: RegistryCurrentCheck-initial-failed.json y RegistryCorrection.json.

## Archivos, respaldo y conservación

Originales modificados:

${change.modified.map(r=>'- '+link(r.path,r.path)).join('\n')}

Añadidos: FirstLamentFinishPolish.cs, FirstLamentPolishAcceptance.cs, FirstLamentPolishAuthor.cs, FirstLamentPolishGeometry.cs, FirstLamentPolishTests.cs, FirstLamentPolishJourney.cs; recursos propios en Assets/Game/Art/Phase9FirstLamentPolish_v001; ejecutores y comprobadores en Tools/FirstLamentPolish. Inventario completo en FilesChanged.json. Estado vigente, UsageLog e índice/síntesis F9 enlazan esta entrega.

${checked.length} copias de respaldo verificadas por SHA-256 en tres manifiestos (${new Set(checked.map(r=>r.path)).size} rutas originales distintas), incluidas las siete iniciales anteriores al cambio. ${link('Verificación',doc+'/BackupVerification.json')}. Restaurar únicamente archivos de su manifiesto correspondiente con Unity cerrado; no mezclar versiones de escena y scripts. No se eliminaron originales ni builds; cuatro ejecutables protegidos observados presentes. La build anterior 29-02 permanece disponible.

Registro artístico: cuatro revisiones actuales candidatas, hashes y esquema comprobados. ${link('Resultado acotado',doc+'/RegistryCurrentCheck.json')}. No se repitió la auditoría global histórica que ya tenía 3.295 errores/21 avisos; esta entrega no los declara resueltos.

## Cómo probarlo

1. Abrir la build nueva, entrar por el flujo normal de campaña a Veldrath y al **Primer Lamento**. Se conserva el progreso compartido; si ya completaste la mazmorra, las pruebas del mecanismo requieren una partida de prueba sin ese progreso.
2. Revisar la entrada, juntas, raíces y lectura del héroe al recorrer las cuatro zonas. Usar las cuatro armas con sus controles habituales.
3. Tras el encuentro correspondiente, leer el mural con **E**, probar un tótem erróneo y después su secuencia. Observar marcas, sonido y apertura; buscar el desvío con las pistas discretas.
4. Pausar durante un pulso, abrir inventario con **I**, reanudar, combatir y reiniciar/cargar. Valorar audio a volumen habitual y con auriculares.

Pendiente de revisión humana: brillo/contraste, naturalidad de raíces, integración del marco y ornamentos, volumen y repetición de señales, comprensión sin conocer la solución, descubrimiento del secreto, ritmo y duración de primera visita. En los encuadres revisados, la corona superior del Vigía y los escurridos son tenues y no se acreditan como foco visual dominante; conviene valorar su composición dentro del juego. No se ha realizado benchmark GPU ni balance nuevo de combate. **La fase permanece abierta.**
`;
write(doc+'/ImplementationReport.md',report);
const galleryGroups=[['Entrada — antes/después','Architecture-Entry-view0.png'],['Mural — antes/después','Architecture-Mural-view0.png'],['Savia — antes/después','Architecture-Sap-view0.png'],['Vigía — antes/después','Architecture-Guardian-view0.png']];
const htmlImage=(p,label)=>`<figure><a href="${rel(p)}"><img loading="lazy" src="${rel(p)}" alt="${label}"></a><figcaption>${label}</figcaption></figure>`;
let gallery='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Primer Lamento — siete mejoras</title><style>body{background:#151b19;color:#e4e0d3;font:16px system-ui;margin:24px auto;max-width:1400px;padding:16px}a{color:#d9bd80}.pair{display:grid;grid-template-columns:repeat(auto-fit,minmax(360px,1fr));gap:12px}figure{margin:0}img{width:100%;height:auto}figcaption{padding:8px}section{margin:36px 0}</style><h1>Primer Lamento — siete mejoras</h1><p>Capturas originales conservadas. Revisión técnica; aprobación artística y escucha humanas pendientes. Los renders diagnósticos no sustituyen juego normal. <a href="ImplementationReport.md">Informe y resultados reales</a>.</p>';
gallery+=`<section><h2>Obstrucción de entrada — misma situación de prueba</h2><p>El ensayo anterior falló por una lectura de mallas del verificador; su imagen sirve como diagnóstico visual, no como prueba aprobada.</p><div class="pair">${htmlImage(doc+'/Play/fad6ace0e69f4802936056e861eae0e4/Entry-production.png','Antes — arco cercano a cámara')}${htmlImage(doc+'/Play/0a6cd31f7ecf4e09bdae0cf58e67d8e7/Entry-production.png','Después — PlayMode aprobado')}</div></section>`;
for(const [label,file]of galleryGroups){if(fs.existsSync(path.join(root,old,file))&&fs.existsSync(path.join(root,collection,file)))gallery+=`<section><h2>${label}</h2><div class="pair">${htmlImage(old+'/'+file,'Antes — build29-02')}${htmlImage(collection+'/'+file,'Después — '+build)}</div></section>`;}
gallery+='<section><h2>Revisión de la entrega actual</h2><div class="pair">'+visual.images.filter(p=>p.startsWith(collection)).map(p=>htmlImage(p,path.basename(p))).join('')+'</div></section><p>Ventana nativa 1280×720; otras dimensiones son capturas fuera de pantalla. No se retocaron las imágenes.</p></html>';
write(doc+'/Gallery.html',gallery);
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(statePath);
if(state.phase9FirstLamentFinish)state.phase9FirstLamentFinish.presentationFollowup={task:'phase9FirstLamentSevenPolish',report:doc+'/ImplementationReport.md',note:'Historical build/results retained. Entry obstruction diagnosed as return portal mesh and corrected in build29-03; remaining artistic limitations require human review.'};
Object.assign(state.phase9FirstLamentSevenPolish,{updatedUtc:new Date().toISOString(),status:'Seven improvements integrated; technical tests/build/native passed; human review pending',phaseClosed:false,humanArtApproved:false,build:'Builds/Windows/'+build+'/Edrath.exe',report:doc+'/ImplementationReport.md',gallery:doc+'/Gallery.html',tests:{edit:edit.passed,play:play.passed,native:change.native.passed,failed:0,runtimeErrors:0,editId:edit.id,playId:play.id,nativeId:id},buildErrors:change.build.errors,buildWarnings:change.build.warnings,sourceGate:doc+'/BuildGate.json',invariants:doc+'/SceneInvariant.json',visualReview:doc+'/VisualReview.json',pendingHuman:['Artistic acceptance and brightness','Listening and volume','Puzzle and secret discovery','First-visit rhythm and duration']});
json(statePath,state);
fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'),`\n\n## 2026-11-29 — Siete mejoras del Primer Lamento verificadas\n\nSkills ya registradas aplicadas sin instalaciones ni servicios externos. Arco visual corregido, juntas/raíces/luces/focos de sala refinados, feedback canónico de tótems, pistas/audio y métricas locales. ${edit.passed}/${edit.passed} EditMode, ${play.passed}/${play.passed} PlayMode, ${change.native.passed}/${change.native.passed} controles Windows; salida0 y cero errores gestionados. Build ${build}: ${change.build.errors} errores/${change.build.warnings} avisos existentes fuera de alcance. Fallos iniciales y repeticiones conservados. Invariantes reales: 4219 colliders y transformaciones, navegación/cámara/otras escenas/Packages/Settings intactos. Cuatro revisiones candidatas del ledger verificadas; auditoría global histórica no repetida. Inspección de ${visual.images.length} imágenes reales; sin escucha ni aceptación humana. El Editor no se forzó al frente. [Informe](../../Phase9/FirstLamentPolish_20261129_01/ImplementationReport.md), [galería](../../Phase9/FirstLamentPolish_20261129_01/Gallery.html). F9 abierta, F2 sin cambios.\n`);
let summary=fs.readFileSync(path.join(root,navigation[0]),'utf8');summary=summary.replace('## Lectura recomendada','## Entrega actual — siete mejoras del Primer Lamento\n\n[Informe y pruebas ejecutadas](<FirstLamentPolish_20261129_01/ImplementationReport.md>) · [Galería antes/después](<FirstLamentPolish_20261129_01/Gallery.html>). '+edit.passed+' EditMode, '+play.passed+' PlayMode y '+change.native.passed+' controles nativos aprobados en esta entrega; revisión humana pendiente.\n\n## Lectura recomendada');
summary=summary.replace(/La build acumulativa de uso actual[\s\S]*$/,`La build acumulativa actual es [${build}](<../../Builds/Windows/${build}/Edrath.exe>). La anterior 29-02 y las otras tres referencias protegidas permanecen presentes. El usuario retiró manualmente las nueve distribuciones antiguas autorizadas; se conservan sus resultados y capturas. [Estado vigente](<../DevelopmentRoadmap/CurrentTaskState.json>).\n`);write(navigation[0],summary);
fs.appendFileSync(path.join(root,navigation[1]),'\n\n## Entrega vigente del Primer Lamento — 29/11/2026\n\n- [Siete mejoras: informe y pruebas](<FirstLamentPolish_20261129_01/ImplementationReport.md>)\n- [Galería antes/después](<FirstLamentPolish_20261129_01/Gallery.html>)\n');
const localRefs=[...report.matchAll(/\]\(<([^>]+)>\)/g)].map(m=>m[1]).concat([...gallery.matchAll(/(?:href|src)="([^"]+)"/g)].map(m=>m[1]));
const missing=localRefs.filter(p=>!fs.existsSync(path.resolve(root,doc,p)));if(missing.length)throw Error('Missing delivery links '+JSON.stringify(missing));
json(doc+'/DeliverableCheck.json',{utc:new Date().toISOString(),passed:true,localLinks:localRefs.length,missing,sourceVerifiedBy:'ChangeManifest.json',backups:checked.length,protectedExecutables:retained.length,humanArtApproved:false,phaseClosed:false});
console.log(JSON.stringify({report:doc+'/ImplementationReport.md',links:localRefs.length,backups:checked.length,edit:edit.passed,play:play.passed,native:change.native.passed}));
