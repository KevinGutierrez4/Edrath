const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..'),base='Docs/Phase9/FirstLamentRoomArt_20261127_01',full=p=>path.join(root,p),read=p=>JSON.parse(fs.readFileSync(full(p),'utf8'));
const [id]=process.argv.slice(2);if(!/^[A-Za-z0-9_-]+$/.test(id||''))throw Error('Verified native id required');
const native=read(base+'/Processes/player-'+id+'/NativeResult.json'),edit=read(base+'/Processes/room-art-edit-20261127-01/NativeResult.json'),editFinal=read(base+'/Processes/room-art-edit-20261127-02/NativeResult.json'),play=read(base+'/Processes/room-art-play-20261127-02/NativeResult.json'),playFinal=read(base+'/Processes/room-art-play-20261127-05-help/NativeResult.json'),integrity=read(base+'/IntegrityFinal.json');
if(![native,edit,editFinal,play,playFinal,integrity].every(r=>r.success))throw Error('Executed passing suites, native player and integrity required');
const build=read('Docs/Phase9/TripoMapIntegration_20261125_01/Runs/'+native.build+'-build.json');if(build.result!=='Succeeded'||build.errors!==0)throw Error('Real build receipt required');
const collection='Players/'+id+'/Collection',sites=['Entry','Mural','Sap','Guardian'];
const performance=sites.flatMap(site=>['before','after'].map(state=>{const windows=fs.readFileSync(full(base+'/'+collection+'/Perf-'+site+'-'+state+'/Performance.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse);if(windows.length!==3||windows.some(w=>w.frames!==90))throw Error('Incomplete frame measurement');return{site,state,windows,medianOfMedians:windows.map(w=>w.medianMs).sort((a,b)=>a-b)[1],p95Range:[Math.min(...windows.map(w=>w.p95Ms)),Math.max(...windows.map(w=>w.p95Ms))]};}));
fs.writeFileSync(full(base+'/PerformanceSummary.json'),JSON.stringify({utc:new Date().toISOString(),scope:'Actual Windows development player. Before/after toggles only room art, local lights and compact UI; original 33 collection pieces, collision and nav stay active in both. Same camera per room. Cap=-1/VSync=0, 30 warm-up then 3x90 frames per state. Stopwatch LateUpdate intervals, not GPU times or whole-game certification.',samples:performance},null,2));
const pngs=fs.readdirSync(full(base+'/'+collection)).filter(n=>n.endsWith('.png'));
let html='<!doctype html><html lang="es"><meta charset="utf-8"><title>Primer Lamento — entrada y mural</title><style>body{font:17px system-ui;background:#11191b;color:#e6e4d6;max-width:1300px;margin:auto;padding:24px}a{color:#abd3d8}img{width:100%;image-rendering:pixelated}section{margin:36px 0}.pair{display:grid;grid-template-columns:1fr 1fr;gap:14px}figure{margin:0}figcaption{padding:8px;font-size:14px}@media(max-width:800px){.pair{grid-template-columns:1fr}}</style><h1>Primer Lamento: acabado de entrada y sala del mural</h1><p><a href="RoomArtReport.md">Informe, pruebas y límites</a>. Capturas del ejecutable Windows real. Comparación del acabado nuevo con el estado integrado anterior: las 33 piezas originales, colisiones y navegación permanecen en ambos estados. Aprobación artística humana pendiente.</p>';
for(const site of ['Entry','Mural']){html+='<section><h2>'+site+'</h2><div class="pair">';for(const state of ['before','after']){const p=collection+'/'+site+'-game-'+state+'.png';if(!fs.existsSync(full(base+'/'+p)))throw Error('Missing '+p);html+='<figure><a href="'+p+'"><img src="'+p+'" alt="'+site+' '+state+'"></a><figcaption>'+state+'</figcaption></figure>';}html+='</div><p><a href="'+collection+'/'+site+'-overview-after.png">Conjunto de la sala</a> · <a href="'+collection+'/'+site+'-window.png">Ventana real con interfaz</a></p></section>';}
html+='<section><h2>Mural y punto de lectura</h2><img src="'+collection+'/MuralRelief-game.png" alt="Relieve I III II y marcador en el punto de interacción conservado"><p><a href="'+collection+'/MuralRelief-window.png">Ventana real</a> · <a href="'+collection+'/Help-open-window.png">Ayuda completa abierta</a></p></section><h2>Cuatro resoluciones de cámara</h2><p>Renders a escala entera; no equivalen a cuatro tamaños de ventana de Windows.</p>';
for(const size of ['1280x960','1920x1080','2560x1080','900x1600'])html+='<p><a href="'+collection+'/MuralRelief-'+size+'.png">'+size+'</a></p>';
html+='<details><summary>Controles de regresión: savia y guardián mantienen su acabado anterior</summary>';for(const site of ['Sap','Guardian'])html+='<p><a href="'+collection+'/'+site+'-window.png">'+site+'</a></p>';html+='</details></html>';fs.writeFileSync(full(base+'/Gallery.html'),html);
const table=sites.map(s=>{const a=performance.find(p=>p.site===s&&p.state==='before'),b=performance.find(p=>p.site===s&&p.state==='after');return'| '+s+' | '+a.medianOfMedians.toFixed(2)+' | '+b.medianOfMedians.toFixed(2)+' | '+b.p95Range.map(n=>n.toFixed(2)).join('–')+' |';}).join('\n');
fs.writeFileSync(full(base+'/RoomArtReport.md'),`# Primer Lamento — acabado de entrada y sala del mural

27 de noviembre de 2026, America/La_Paz. Autorización: «dale», tras la revisión visual y la propuesta de terminar primero estas dos salas como referencia. Se retoma la integración existente; no se inicia ni se cierra otra fase. Unity 6000.5.5f1 / Cinemachine 3.1.7 conservados.

## Resultado

Se renovó la presentación de 78 celdas y 53 secciones de muro de la entrada, conexiones y sala del mural, incluido su bucle lateral. El pavimento tiene piezas de aproximadamente un metro con anchos variados, juntas estrechas y una base de tierra continua. Los muros usan mampostería con fondo opaco y remate de musgo. Se añadieron raíces curvas, charcos de savia y un relieve que representa el orden canónico I → III → II. Se reutilizaron cinco piezas del kit para dar forma a los umbrales; el saliente de raíces se apoya en el lateral de mampostería.

La iluminación añade tres luces locales Realtime sin sombras adicionales. Se respeta el límite URP de cuatro luces adicionales por objeto contando la luz de relleno direccional existente. Las otras dos luces del borrador quedaron desactivadas y recuperables. No se cambió el pipeline, la luz principal, la niebla global ni los parámetros de cámara. No se afirma haber horneado iluminación: el entorno usa luces Realtime y cero lightmaps.

El HUD conserva vida, recursos, progreso, inventario, atlas y controles completos. Se retira la repetición del título/objetivo, manteniendo el contador de mazmorras en una línea propia. Los controles se despliegan mediante un botón; el texto del portal se reduce. El marcador de lectura queda exactamente en el ancla original del mural, con una etiqueta breve, mientras el relieve se sitúa en la pared. La interacción conserva su posición, alcance, comprobación de obstáculos y contenido.

Geometría nueva: **39.266 triángulos**; cinco instancias de piezas existentes: **89.468 triángulos**, sin otra generación Tripo. Las 33 piezas anteriores se conservan. Dos texturas procedurales de 512² para piedra y normal, materiales URP Lit y mallas independientes en Assets/Game/Art/Phase9FirstLamentRooms_v001. No se rediseñaron sprites ni se modificó la paleta, los clips, el motor, el combate o el guardado.

## Verificación ejecutada

| Prueba | Resultado real | Evidencia |
|---|---|---|
| EditMode integración/escala/puentes/acabado | ${edit.counts.passed}/${edit.counts.total}; cero fallos u omitidas | [Recibo](Processes/room-art-edit-20261127-01/NativeResult.json), [XML](Processes/room-art-edit-20261127-01/results.xml) |
| Revisión final de acabado y marcador | ${editFinal.counts.passed}/${editFinal.counts.total}; repetición focal de cuatro casos, no cuatro casos únicos adicionales | [XML](Processes/room-art-edit-20261127-02/results.xml) |
| PlayMode completo de la mazmorra | ${play.counts.passed}/${play.counts.total}; recorrido, combate real de las tres salas/Vigía, puzzle, secreto, navegación y guardado | [Recibo](Processes/room-art-play-20261127-02/NativeResult.json), [XML](Processes/room-art-play-20261127-02/results.xml) |
| PlayMode final tras corregir la ayuda | ${playFinal.counts.passed}/${playFinal.counts.total}; entrada real, ayuda abre/cierra, todas las líneas caben y no solapa mochila; tres luces, interacción y persistencia | [XML](Processes/room-art-play-20261127-05-help/results.xml) |
| Build acumulativa ${native.build} | ${build.result}; ${build.errors} errores, ${build.warnings} avisos, ${build.seconds.toFixed(2)} s | [Compilación](../TripoMapIntegration_20261125_01/Runs/${native.build}-build.json) |
| Ejecutable Windows real | ${native.passed} aprobadas, ${native.failed} fallidas, ${native.runtimeErrors} errores del juego, salida nativa ${native.nativeExitCode} | [Recibo](Processes/player-${id}/NativeResult.json), [resultado](Players/${id}/result.json) |

La primera candidata también pasó 4/4 PlayMode; sus capturas motivaron ajustes visuales de pavimento, curvatura de raíces, apoyo del saliente y reflejos de savia. No se compilaron esas candidatas de geometría. La primera build 08 pasó 331 comprobaciones técnicas, pero su [captura de ayuda](Players/room-art-native-20261127-01/Collection/Help-open-window.png) mostró que el botón de mochila tapaba la última línea. No se aprobó visualmente. Una nueva [regresión antes del arreglo](Processes/room-art-help-before-20261127-01/results.xml) falló de verdad por ese solapamiento. Se redujo la altura del panel y la fuente local a 13, preservando el texto completo y la restauración del estilo anterior. La repetición final pasó; se generó una segunda build para verificar la corrección. Se conserva la 08 y sus resultados, sin contarlos como aprobación visual final.

El recorrido de combate completo usa los ataques/IA reales; su preparación inicial entra mediante un snapshot aislado. El ensayo adicional comprueba el portal exterior real e inyecta el checkpoint del primer encuentro únicamente para exponer el acertijo: no se cuenta como otra victoria de combate. La ayuda se prueba mediante los callbacks reales de los botones Unity y límites geométricos de UI; no se presenta como una prueba de pulsación física. El ejecutable conserva además la regresión acumulativa de exterior, puentes, servicios y persistencia, con los límites de sus fixtures existentes.

## Capturas y coste

[Galería antes/después](Gallery.html). ${pngs.length} PNG del recorrido de acabado en el EXE, incluidas ventanas completas con UI, ayuda abierta, vistas de conjunto y el relieve. Ocho renders a cuatro resoluciones: 1280×960, 1920×1080, 2560×1080 y 900×1600, con presentación entera existente. Son renders de cámara; la ventana real del entorno es 1280×720.

Comparación del acabado nuevo con la integración anterior, manteniendo activas las 33 piezas, las mismas colisiones y navegación. Tres ventanas de 90 frames después de 30 de calentamiento por estado/sala; límite desactivado y VSync=0. Intervalos Stopwatch entre LateUpdate en player Development, no tiempos de GPU ni certificación de todos los equipos.

| Sala | Mediana antes ms | Mediana después ms | Rango p95 después ms |
|---|---:|---:|---:|
${table}

Se muestra la mediana de las tres medianas. [Datos originales](PerformanceSummary.json). El contador de draw calls no estuvo disponible; -1 significa dato ausente. Savia/guardián son controles de regresión y conservan su acabado anterior.

## Integridad y recuperación

Las **294 colisiones** y la navegación se mantienen. [Auditoría de ${integrity.baselineFiles} archivos previos](IntegrityFinal.json): ${integrity.physicsChanges.length} cambios en componentes físicos originales, ${integrity.transformChanges.length} en transforms originales y ${integrity.cameraChanges.length} en cámaras originales. Solo cambian la escena interior y el verificador optativo previo dentro de la fuente existente. Exterior, escenarios anteriores, datos de combate, paquetes y ajustes del proyecto preservados. ${integrity.newSourceFiles.length} archivos de fuente nuevos, incluidos materiales, mallas, metadatos y herramientas. ${integrity.gateFilesChecked} archivos corresponden al gate de la build, con ${integrity.gateMismatches.length} diferencias.

Respaldos: .phase-backups/FirstLamentRoomArtBefore_20261127_01/Manifest.json, FirstLamentRoomArtCandidate01_20261127_01/Manifest.json, FirstLamentRoomArtCandidate02_20261127_01/Manifest.json y FirstLamentRoomArtHelpBefore_20261127_01/Manifest.json; ${integrity.backupFilesChecked} archivos contrastados. Se conservan las candidatas y las builds protegidas anteriores. Registro de arte append-only, tres revisiones del candidato y evidencia diagnóstica; no hay aprobación artística automática. Sin instalaciones, llamadas a Tripo ni consumo de créditos durante este trabajo.

Build comprobada: [Edrath.exe](../../../Builds/Windows/${native.build}/Edrath.exe). Los avisos de compilación se conservan en el recibo y mensajes originales; no se arreglan otros sistemas fuera del alcance para ocultarlos.

Skills: unity-3d-level, unity-lighting, ui/ui-ugui, unity-debug, unity-profiling y art-asset-registry; herramientas locales existentes, Test Runner y ejecutores de campaña. No se instalaron herramientas nuevas.

## Pendientes y límite

Esta entrega termina el pase de referencia de **entrada y mural**. El acabado de las salas de savia y del guardián sigue pendiente de extensión. Las omisiones de la colección original frente a la lámina permanecen. Sonido y sensación del recorrido no se evalúan a partir de imágenes; DualShock físico y Alt+Tab siguen con su estado aplazado. La aceptación artística humana está pendiente. No se cierra Fase 9 ni se avanza a otra fase.
`);
console.log(JSON.stringify({report:base+'/RoomArtReport.md',gallery:base+'/Gallery.html',nativePassed:native.passed,images:pngs.length,windows:performance.reduce((n,p)=>n+p.windows.length,0)}));
