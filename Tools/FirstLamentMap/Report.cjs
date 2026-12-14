const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..'),base='Docs/Phase9/FirstLamentMapIntegration_20261127_01',full=p=>path.join(root,p),read=p=>JSON.parse(fs.readFileSync(full(p),'utf8'));
const [nativeId]=process.argv.slice(2);if(!/^[A-Za-z0-9_-]+$/.test(nativeId||''))throw Error('Verified native id required');
const native=read(base+'/Processes/player-'+nativeId+'/NativeResult.json'),edit=read(base+'/Processes/interior-edit-20261127-01/NativeResult.json'),play=read(base+'/Processes/interior-play-20261127-03/NativeResult.json'),integrity=read(base+'/IntegrityFinal.json'),placement=read(base+'/InteriorPlacementResult.json');
if(![native,edit,play,integrity].every(r=>r.success))throw Error('Real passing native, Editor tests and integrity required');
const build=read('Docs/Phase9/TripoMapIntegration_20261125_01/Runs/'+native.build+'-build.json');if(build.result!=='Succeeded'||build.errors!==0)throw Error('Successful cumulative build receipt required');
const player='Players/'+nativeId+'/Collection',parts=placement.placements,sites=['Entry','Mural','Sap','Guardian'];
const performance=sites.flatMap(site=>['before','after'].map(state=>{const file=base+'/'+player+'/Perf-'+site+'-'+state+'/Performance.jsonl';const windows=fs.readFileSync(full(file),'utf8').trim().split(/\r?\n/).map(JSON.parse);if(windows.length!==3||windows.some(w=>w.frames!==90))throw Error('Complete performance windows required');return{site,state,windows,medianOfMedians:windows.map(w=>w.medianMs).sort((a,b)=>a-b)[1],p95Range:[Math.min(...windows.map(w=>w.p95Ms)),Math.max(...windows.map(w=>w.p95Ms))],drawRange:[Math.min(...windows.map(w=>w.drawMedian)),Math.max(...windows.map(w=>w.drawMedian))]};}));
fs.writeFileSync(full(base+'/PerformanceSummary.json'),JSON.stringify({utc:new Date().toISOString(),scope:'Development windowed native, same camera and after-state physics; art only toggle. 30 warm-up frames then 3 windows of90 frames per state per room. Stopwatch LateUpdate interval; not GPU timing or a shipping hardware certification.',samples:performance},null,2));
const esc=s=>String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('"','&quot;');
let html='<!doctype html><html lang="es"><meta charset="utf-8"><title>Primer Lamento — integración interior</title><style>body{font:17px system-ui;background:#11191b;color:#e6e4d6;max-width:1300px;margin:auto;padding:24px}a{color:#abd3d8}img{width:100%;image-rendering:pixelated}section{margin:36px 0}.pair{display:grid;grid-template-columns:1fr 1fr;gap:14px}figure{margin:0}figcaption{padding:8px;font-size:14px}td,th{text-align:left;padding:8px;border-bottom:1px solid #384448}table{border-collapse:collapse;width:100%}@media(max-width:800px){.pair{grid-template-columns:1fr}}</style><h1>Raíces del Primer Lamento: modelos dentro de la mazmorra</h1><p><a href="InteriorIntegrationReport.md">Informe, pruebas y límites</a>. Exterior restaurado. Las comparaciones alternan solo la presentación nueva; conservan las mismas colisiones. Capturas del ejecutable Windows verificado. Revisión técnica; aprobación visual humana pendiente.</p>';
for(const s of sites){html+='<section><h2>'+s+'</h2><div class="pair">';for(const state of ['before','after']){const p=player+'/'+s+'-game-'+state+'.png';if(!fs.existsSync(full(base+'/'+p)))throw Error('Missing capture '+p);html+='<figure><a href="'+p+'"><img src="'+p+'" loading="lazy" alt="'+s+' '+state+'"></a><figcaption>'+state+'</figcaption></figure>';}html+='</div><p><a href="'+player+'/'+s+'-overview-after.png">Vista de conjunto</a> · <a href="'+player+'/'+s+'-window.png">Ventana real con interfaz</a></p></section>';}
html+='<h2>Cuatro resoluciones de cámara</h2><p>No equivalen a cuatro ventanas de Windows redimensionadas.</p>';for(const res of ['1280x960','1920x1080','2560x1080','900x1600'])html+='<p><a href="'+player+'/Mural-'+res+'.png">'+res+'</a></p>';
html+='<h2>Piezas colocadas</h2><table><tr><th>ID</th><th>Pieza</th><th>Posición X/Y/Z</th><th>Yaw</th><th>Triángulos</th></tr>'+parts.map(p=>'<tr><td>'+esc(p.id)+'</td><td>'+esc(p.kind)+'</td><td>'+[p.position.x,p.position.y,p.position.z].map(n=>n.toFixed(2)).join(' / ')+'</td><td>'+p.yaw+'°</td><td>'+p.triangles+'</td></tr>').join('')+'</table></html>';
fs.writeFileSync(full(base+'/Gallery.html'),html);
const perfTable=sites.map(s=>{const a=performance.find(p=>p.site===s&&p.state==='before'),b=performance.find(p=>p.site===s&&p.state==='after');return'| '+s+' | '+a.medianOfMedians.toFixed(2)+' | '+b.medianOfMedians.toFixed(2)+' | '+b.p95Range.map(v=>v.toFixed(2)).join('–')+' | '+(b.windows.every(w=>w.drawCounterAvailable)?b.drawRange.join('–'):'No disponible')+' |';}).join('\n');
fs.writeFileSync(full(base+'/InteriorIntegrationReport.md'),`# Raíces del Primer Lamento — integración interior de la colección 3D

27 de noviembre de 2026, America/La_Paz. Autorización corregida por el usuario: «los modelos 3d son para adentro de la primera mazmorra». Trabajo sobre Unity 6000.5.5f1 y la campaña existente; sin iniciar ni cerrar fases.

## Resultado

Las 33 piezas están en **Assets/Scenes/VeldrathFirstLament.unity**, dentro de las salas de entrada, mural, savia y guardián. Se accede mediante la entrada normal de D1 en Veldrath. El exterior VeldrathReference se restauró byte por byte desde su respaldo; la colocación exterior inicial queda retirada y archivada, con sus pruebas identificadas como históricas.

Se reutilizó la colección aprobada para este uso. Una copia del FBX se separó en 33 componentes independientes, con pivote al centro de su base. Se conservan 884.932 triángulos, 442.424 vértices, normales y UV; no hubo decimación ni otra generación Tripo. Los 33 prefabs comparten el material URP Lit y el atlas 2K existentes. Cada pieza se coloca una vez, con escala de raíz 1. [Posiciones, dimensiones y rotaciones](InteriorPlacementResult.json).

Los sólidos nuevos usan 33 BoxColliders separados de la presentación y una navegación interior nueva. Son nichos y decoración de bordes: los arcos decorativos no son nuevos portales y las escalinatas de esas composiciones no añaden rutas. Se conservan las salas/celdas, suelo, muros y sus colisiones, tótems, orden I → III → II, mural, secreto, descansos, enemigos, jefe, progreso compartido y entrada/retorno. El suelo y los muros de prototipo existentes siguen siendo la base visual: esta entrega no los convierte en arte final de mazmorra. No se modificaron controles, cámara/Cinemachine, sprites, armas ni balance.

## Pruebas ejecutadas

| Ejecución | Resultado real | Evidencia |
|---|---|---|
| EditMode de integración/escala/puentes | 39/39 aprobadas; cero fallos u omitidas | [Recibo](Processes/interior-edit-20261127-01/NativeResult.json), [XML](Processes/interior-edit-20261127-01/results.xml) |
| Recorridos existentes de la primera mazmorra | Tres casos aprobados: combate completo con motor/IA, navegación del secreto y guardado entre escenas | [XML de los casos](Processes/interior-play-20261127-01/results.xml) |
| Ensayo adicional de integración interior | 1/1 aprobado después de corregir la preparación del ensayo | [Recibo](Processes/interior-play-20261127-03/NativeResult.json), [XML](Processes/interior-play-20261127-03/results.xml) |
| Windows acumulativo ${native.build} | Ejecutable real: ${native.passed} comprobaciones aprobadas, ${native.failed} fallidas, ${native.runtimeErrors} errores del juego, salida nativa ${native.nativeExitCode} | [Recibo](Processes/player-${nativeId}/NativeResult.json), [comprobaciones](Players/${nativeId}/result.json) |

El primer PlayMode conjunto terminó 3/4, no aprobado globalmente: el nuevo ensayo intentó interactuar mientras el modo de pruebas había suspendido la entrada y puesto timeScale=0. La repetición 02 ya entró por el portal real, pero su ruta al cofre se calculó antes de terminar el carving del obstáculo. La repetición 03 usa la preparación explícita de foco/entrada aislada y espera una ruta físicamente libre, como el recorrido existente. [Registro de foco](Play/9de1f24b83e149859957cc5a81412161/FocusSetup.txt), [espera por el cofre](Play/9de1f24b83e149859957cc5a81412161/NavigationReadiness.txt). Se conservan los dos resultados fallidos; no se cambiaron las reglas del juego para acomodarlos.

El recorrido completo existente ejecutó combate real contra las tres salas, incluido el patrón de muros del Vigía. Su preparación entra mediante el cargador real con un snapshot de prueba; el ensayo nuevo verifica además el portal exterior real. Este último inyecta explícitamente el checkpoint del primer encuentro únicamente para exponer el acertijo: sus interacciones y recorridos no se presentan como otra victoria de combate. Las partidas de prueba y del EXE están aisladas de las del usuario.

## Revisión visual y rendimiento

[Galería antes/después](Gallery.html): cuatro salas, cámara de juego, vistas de conjunto y ventana real del EXE con interfaz. Se revisaron los modelos dentro de las salas, su material y la libertad de los accesos. Los renders de cámara a 1280×960, 1920×1080, 2560×1080 y 900×1600 conservan la presentación entera existente; no se presentan como cuatro tamaños reales de ventana Windows. Las comparaciones alternan solo la presentación nueva, manteniendo las mismas colisiones/navegación posteriores en ambos estados.

Medición nativa Development, misma cámara y física, límite de frames desactivado y VSync=0; 30 frames de calentamiento y tres ventanas de 90 por estado/sala. Son intervalos Stopwatch entre LateUpdate, no tiempos de GPU. Tabla: mediana de las tres medianas, rango de p95 de las tres ventanas y rango de draw calls medianos.

| Sala | Antes ms | Después ms | p95 después ms | Draw calls después |
|---|---:|---:|---:|---:|
${perfTable}

[Datos y límites](PerformanceSummary.json). El contador de draw calls no estuvo disponible en este player; el -1 del JSON representa ausencia de dato, no cero draw calls. Estas muestras no constituyen certificación de todos los equipos ni balance/rendimiento de toda F9. El arte de origen conserva sus omisiones frente a la lámina: esta integración no reconstruye los elementos que faltaban ni aprueba fidelidad completa o calidad artística humana.

## Archivos, integridad y recuperación

Cambios a fuente previa: la escena interior y el verificador nativo optativo StudioMapNativeVerification.cs. Derivados nuevos: FBX separado, 33 prefabs, navegación interior, metadatos, autor de colocación y pruebas. [Inventario exacto y hashes](IntegrityFinal.json): ${integrity.baselineFiles} originales contrastados, sin faltantes ni cambios fuera del alcance; ${integrity.newSourceFiles.length} archivos nuevos de fuente inventariados, incluidos metadatos y auxiliares de la colocación exterior retirada. Los auxiliares exteriores no están asignados al mapa restaurado.

Respaldos: .phase-backups/FirstLamentMapBefore_20261127_01/Manifest.json y .phase-backups/FirstLamentInteriorBefore_20261127_01/Manifest.json; ${integrity.backupFilesChecked} archivos contrastados. Registro de arte append-only: dos registros nuevos para derivado y kit, ambos candidatos, y un registro diagnóstico de las 24 capturas nativas; se preservó el prefijo anterior. [Restauración exterior](ExteriorRestoration.json). Los assets originales, atlas/material y respaldos anteriores permanecen. No se instalaron dependencias ni se consumieron créditos durante la integración.

Build: [Edrath.exe](../../../Builds/Windows/${native.build}/Edrath.exe). ${build.seconds.toFixed(2)} segundos de compilación, ${build.errors} errores y ${build.warnings} avisos. Son los dos CS0618 existentes de FindObjectsSortMode/FindObjectsByType en CanonicalVeldrathGrove.cs; no se ocultaron ni se modificó la Arboleda fuera del alcance. Una build acumulativa nueva; se conservan 06/05 y las versiones protegidas. La compilación usa el gate de fuentes y pruebas [BuildGate.json](BuildGate.json); el recibo de compilación queda en [Windows](../TripoMapIntegration_20261125_01/Runs/${native.build}-build.json). La auditoría final compara ${integrity.gateFilesChecked} archivos contra ese gate, con ${integrity.gateMismatches.length} diferencias.

Skills utilizadas: unity-3d-models, unity-3d-level, unity-debug, unity-profiling y art-asset-registry. unity-cli fue consultada; no estaba disponible en PATH y no se instaló. Blender/Python, Node, PowerShell, Test Runner y ejecutores de Unity existentes. Tripo Studio no se invocó de nuevo. No hay aprobación artística automática, no se cierra Fase 9 ni se avanza a otra fase. Integración terminada para revisión del usuario.
`);
console.log(JSON.stringify({report:base+'/InteriorIntegrationReport.md',gallery:base+'/Gallery.html',nativePassed:native.passed,performanceWindows:performance.reduce((n,p)=>n+p.windows.length,0)}));
