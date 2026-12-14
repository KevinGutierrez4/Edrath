const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),base='Docs/Phase9/FirstLamentArchitecture_20261128_01',full=p=>path.join(root,p),read=p=>JSON.parse(fs.readFileSync(full(p),'utf8').replace(/^\uFEFF/,''));
const id='architecture-native-20261128-01',collection='Players/'+id+'/Collection',edit=read(base+'/Processes/architecture-edit-20261128-05/NativeResult.json'),play=read(base+'/Processes/architecture-play-20261128-08/NativeResult.json'),native=read(base+'/Processes/player-'+id+'/NativeResult.json'),integrity=read(base+'/Integrity.json'),gate=read(base+'/BuildGate.json');
if(![edit,play,native,integrity].every(r=>r.success)||!gate.passed)throw Error('Executed passing evidence required');const build=read('Docs/Phase9/TripoMapIntegration_20261125_01/Runs/'+native.build+'-build.json');if(build.result!=='Succeeded'||build.errors!==0)throw Error('Real build required');
const cameras=read(base+'/'+collection+'/architecture-camera.json').samples;if(cameras.length!==192||cameras.some(s=>s.obstructed))throw Error('Complete clear orbit matrix required');
const sites=['Entry','Mural','Sap','Guardian'];const performance=sites.map(site=>{const windows=fs.readFileSync(full(base+'/'+collection+'/Perf-'+site+'-after/Performance.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse);if(windows.length!==3||windows.some(w=>w.frames!==90))throw Error('Three real frame windows required');return{site,windows,medianOfMedians:windows.map(w=>w.medianMs).sort((a,b)=>a-b)[1],p95Range:[Math.min(...windows.map(w=>w.p95Ms)),Math.max(...windows.map(w=>w.p95Ms))]};});
fs.writeFileSync(full(base+'/PerformanceSummary.json'),JSON.stringify({scope:'Actual Windows Development player, new architecture only. No controlled old/new comparison. 30 warm-up then 3x90 frames per site; Stopwatch LateUpdate intervals, not GPU times. Cap=-1 VSync=0. Missing draw counters are not zero draw calls.',samples:performance},null,2));
const pngs=fs.readdirSync(full(base+'/'+collection)).filter(n=>n.endsWith('.png'));const baseline=new Set(read('Docs/Phase9/FirstLamentRoomArt_20261127_01/BuildGate.json').sources.map(s=>s.path));const manifest={utc:new Date().toISOString(),build:native.build,sourceFiles:gate.sources.length,priorSourceChanged:integrity.changed,newSourceFiles:gate.sources.filter(p=>!baseline.has(p.path)),originalSceneObjectsRemoved:integrity.originalSceneObjectsMissing,backupsVerified:integrity.backupsVerified,editPassed:+edit.counts.passed,playPassed:+play.counts.passed,nativePassed:native.passed,nativeExitCode:native.nativeExitCode,cameraSamples:192,overlaps:0,captures:pngs,performanceWindows:12,humanArtApproved:false,durationHumanMeasured:false};fs.writeFileSync(full(base+'/ChangeManifest.json'),JSON.stringify(manifest,null,2));
const esc=s=>s.replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('"','&quot;');
let html='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Primer Lamento · arquitectura y bóvedas</title><style>body{font:17px system-ui;background:#111b1c;color:#e9e4d5;max-width:1250px;margin:auto;padding:25px}h1{font:36px Georgia}a{color:#b5d7b8}p{line-height:1.6}img{width:100%;height:auto;image-rendering:pixelated}.grid{display:grid;grid-template-columns:1fr 1fr;gap:18px}figure{margin:15px 0}figcaption{font-size:14px;padding:8px;overflow-wrap:anywhere}summary{cursor:pointer;padding:16px;background:#293c34;margin:15px 0}@media(max-width:750px){.grid{grid-template-columns:1fr}}</style><h1>Primer Lamento: interior con bóvedas</h1><p>28/11/2026. Capturas del ejecutable Windows real, desde la campaña acumulativa. <a href="ArchitectureReport.md">Informe, pruebas y límites</a>. Revisión artística humana pendiente. Los tiempos de primera visita aún no se han medido.</p>';
function figure(file,label){if(!fs.existsSync(full(base+'/'+file)))throw Error('Missing image '+file);return'<figure><a href="'+file+'"><img loading="lazy" src="'+file+'" alt="'+esc(label)+'"></a><figcaption>'+esc(label)+'</figcaption></figure>';}
html+='<h2>Dentro del juego</h2><div class="grid">';for(const site of sites)html+=figure(collection+'/'+site+'-window.png',site+' · ventana real con interfaz');html+='</div><h2>Ocho vistas por cámara principal</h2>';for(const site of sites){html+='<details><summary>'+site+' · ocho orientaciones</summary><div class="grid">';for(let n=0;n<8;n++)html+=figure(collection+'/Architecture-'+site+'-view'+n+'.png',site+' · yaw '+n*45+'° · pitch17°');html+='</div></details>';}
html+='<details><summary>Galerías y secreto</summary><div class="grid">';for(const site of ['GalleryA','GalleryB','GalleryC','Secret'])html+=figure(collection+'/Architecture-'+site+'-view0.png',site+' · cámara de juego');html+='</div></details><h2>Cuatro armas y cuatro resoluciones</h2><p>Renders de cámara con ampliación entera; no son cuatro tamaños de ventana del sistema.</p>';
for(const weapon of ['Staff','Axe','Rapier','Bow']){html+='<details><summary>'+weapon+'</summary>';for(const size of ['1280x960','1920x1080','2560x1080','900x1600'])html+=figure(collection+'/Architecture-'+weapon+'-'+size+'.png',weapon+' · '+size);html+='</details>';}
html+='<h2>Planta de diagnóstico</h2><p>Solo esta imagen retira visualmente las bóvedas para explicar la planta; el juego normal conserva las cubiertas.</p>'+figure(collection+'/Architecture-cutaway-diagnostic.png','Vista de diagnóstico con cubierta oculta; no es una cámara jugable')+'<h2>Lote de piezas nuevas</h2><p>Un único modelo de colección, seis cuerpos separados localmente,113.390 triángulos en total. <a href="../../../ArtDirection/raw/3d/FirstLamentArchitecture_20261128_01/reference.png">Lámina utilizada en Tripo</a>.</p><div class="grid">';for(let n=0;n<6;n++)html+=figure('CAP_0'+n+'-review.png','CAP_0'+n+' · inspección Blender de la fuente');html+='</div><h2>Estado anterior conservado</h2><p><a href="../FirstLamentRoomArt_20261127_01/Gallery.html">Galería anterior</a> · <a href="../FirstLamentDesignResearch_20261128_01/ExamplePlan.html">Propuesta conceptual</a>. El diagrama no fijaba coordenadas: la adaptación conserva los anclajes de campaña y cambia envolvente y conexiones.</p></html>';fs.writeFileSync(full(base+'/Gallery.html'),html);
const perfTable=performance.map(p=>'| '+p.site+' | '+p.medianOfMedians.toFixed(2)+' | '+p.p95Range.map(n=>n.toFixed(2)).join('–')+' |').join('\n');
const partRows=read(base+'/CollectionInspection.json').parts;const names=['Bóveda intacta','Contrafuerte','Bóveda dañada','Remate roto','Arco de nervadura','Muro con ventana'];const partTable=partRows.map((p,i)=>'| '+p.id+' | '+names[i]+' | '+p.triangles+' |').join('\n');
fs.writeFileSync(full(base+'/ArchitectureReport.md'),`# Primer Lamento — arquitectura, cubiertas y lote complementario

28 de noviembre de2026, America/La_Paz. Autorización del usuario para aplicar la propuesta y crear una lámina de lote si faltaban modelos. **Integrado y verificado técnicamente; revisión artística humana pendiente.** No se cierra F9 ni se inicia otra fase. [Galería](Gallery.html), [plan](WorkPlan.md), [manifiesto exacto](ChangeManifest.json).

## Resultado

Se intervino Assets/Scenes/VeldrathFirstLament.unity, accesible desde VeldrathReference mediante el flujo normal de campaña. Cuatro cámaras con contornos poligonales, conexiones acodadas, bóvedas con roturas puntuales, nervios, mampostería y pavimento con juntas. El eje general y los anclajes mecánicos se conservan: no se trasladaron enemigos, tótems, mural, descansos, secreto o portal. El dibujo de investigación era un esquema sin coordenadas; no se presenta la planta resultante como una copia de su disposición en S ni como siete arenas nuevas.

Las galerías tienen secciones axiales nominales de6m; eso no certifica un mínimo perpendicular de6m en todos los codos. Se verifican mediante motor, colisiones y cámara reales. Arranque de bóveda7,4m y coronas de9,5/10,2m, sin escalones o saltos nuevos. Se inventariaron110.341tri propios acumulados, incluidos candidatos conservados desactivados; no equivale a triángulos visibles por frame. Se mantienen2.179paneles de cubierta y las33 piezas de la colección anterior. Los260 colliders originales de suelo/muro quedan conservados desactivados. La nueva envolvente dispone de colisiones separadas y navegación propia, con versiones anteriores respaldadas.

El acertijo sigue I→III→II, conserva sus condiciones, recompensa y reinicio. Se mantienen los tres encuentros y el patrón real de muros del Vigía. No se trasladan el Santuario, el Ciervo o el Núcleo a esta mazmorra. Protagonista, sprites/paleta, ocho direcciones, motor, controles, estadísticas/P0 y guardado permanecen. Las partidas recuperan descansos por los IDs existentes, en posiciones conservadas. Cinemachine3.1.7 y Unity6000.5.5f1 siguen iguales; la integridad comprueba cámaras y transforms originales de cámara sin cambios.

## Producción de modelos

Se generó una sola lámina con imagegen incorporado y se guardó en [reference.png](../../../ArtDirection/raw/3d/FirstLamentArchitecture_20261128_01/reference.png). [Prompt íntegro](BatchImagePrompt.txt). Se subieron sus bytes por PUT firmado y Tripo Studio produjo un único modelo con seis componentes topológicos reales, no seis trabajos remotos.

| Pieza | Función | Triángulos |
|---|---|---:|
${partTable}

Total113.390tri, objetivo120.000, HD v3.1-20260211, triángulos, calidad estándar, texturas2K, PBR y delight. Tarea01a220da-a815-75f3-87f7-3642591a68ec; modelo01a220db-d04e-7bd9-b7a4-3409b121fcb3. Una conversión FBX del mismo modelo:01a220dd-4807-76ca-9a48-4a3e4d24b859. [Generación](GenerationTerminal.json), [inspección Blender](CollectionInspection.json), [GLB y mapas](GlbInspection.json).

Se conservan GLB comprimido, FBX y mapas originales; Blender4.5.15 separó seis cuerpos sin reducir triángulos ni regenerar texturas. Unity usa FBX, mallas GPU-only, seis prefabs con raíz de escala uno y material URP Lit compartido. Los detalles no añaden colisiones complejas: tres piezas laterales tienen cajas simples separadas de la presentación. Los arcos y bóvedas conservan sus pasos abiertos; la envolvente mantiene su autoridad física. El ORM se adapta a URP; la piedra se fija como no metálica y se modera normal/suavidad, conservando fuentes. Bases de las seis instancias comprobadas a−0,04m: [auditoría](PlacementAudit.json).

Se realizaron una generación Studio y una exportación, sin regeneraciones o nuevas instalaciones. La conexión no aporta un cargo contable verificable: no se afirma gasto cero ni una cifra exacta. Las autorizaciones temporales de transporte se retiraron después de descargar. Ninguna credencial se incorpora a Assets o informes. Los recursos siguen como candidatos en el registro de arte, sin aprobación humana automática.

## Defectos encontrados durante esta ejecución

- El primer lanzamiento confinado no obtuvo acceso a la licencia; no ejecutó el cambio. La ejecución autorizada fuera de ese confinamiento sí terminó. No se cambió la cuenta/licencia.
- Un verificador intentaba acceder a un tipo Cinemachine desde una asamblea sin esa referencia. Se corrigió su cálculo local del volumen de cámara; no se añadió dependencia ni se modificó Cinemachine.
- El inventario diagnóstico solo conocía el bastón. Se habilitan armas únicamente en el snapshot de prueba y se restaura antes del guardado; la restricción normal de equipamiento permanece.
- Una selección de tono por triángulo producía losas partidas. Ahora ambos triángulos de cada piedra usan el mismo material. Se redujo el aspecto metálico del lote, se cerraron encuentros de cubierta y se corrigió el sentido visible del fondo tras los derrumbes. Capturas candidatas conservadas.
- La posición de la barrera se había interpretado como puerta lateral de GalleryB. La prueba [antes](Processes/architecture-gallery-before-20261128-03/results.xml) falló0/1; se corrigió el generador, se cerró el perímetro, se adaptó el hueco del secreto a su suelo y se regeneró navegación. El test equivalente y el nuevo test del lateral del secreto pasan en la ejecución final. Dos intentos previos no ejecutaron pruebas; no se cuentan.
- ClosestPoint sobre colliders desactivados invalidaba una medición de accesibilidad: ahora esa prueba evalúa sólidos activos y otra verifica conservación/desactivación de originales. El primer control de movimiento usaba límites X fijos para una pared diagonal; se sustituyó por apoyo físico en cada paso y traza de posiciones, sin relajar las colisiones del juego. La ejecución previa fallida se conserva.
- El rótulo del portal podía cruzar el encuadre al quedar junto al near-plane. Se limita su presentación por proximidad y distancia a la cámara; el prompt y la interacción siguen con su propietario de campaña.

## Pruebas reales finales

| Ejecución | Resultado | Evidencia |
|---|---|---|
| EditMode integración completa | ${edit.counts.passed}/${edit.counts.total}, cero fallos/omitidas | [XML](Processes/architecture-edit-20261128-05/results.xml) |
| PlayMode mazmorra completa | ${play.counts.passed}/${play.counts.total}, cero fallos/omitidas | [XML](Processes/architecture-play-20261128-08/results.xml) |
| Build Windows acumulativa | ${build.result}, ${build.errors} errores, ${build.warnings} avisos | [Recibo](../TripoMapIntegration_20261125_01/Runs/${native.build}-build.json) |
| Ejecutable real | ${native.passed} aprobadas, cero fallos/errores del juego, salida nativa0 | [Recibo](Processes/player-${id}/NativeResult.json) |

PlayMode recorre movimiento real, acertijo correcto/incorrecto, secreto sin duplicación, descanso, carga entre exterior/interior, combate real de los tres encuentros, muros del Vigía y retorno. El fixture adicional entra por la campaña, pero inyecta el checkpoint del primer encuentro solo para exponer el acertijo; no cuenta como una victoria de combate. El ejecutable combina ese fixture con la regresión acumulativa existente. No se presenta su recorrido de capturas como un combate nuevo del Vigía en Windows.

La matriz de cámara registra192 muestras: ocho sitios×ocho orientaciones×tres inclinaciones. Cero solapamientos del volumen de near-plane con sólidos. Hay movimiento manual del motor contra ambos laterales con apoyo comprobado en cada paso y registro de posiciones. Cuatro armas×cuatro resoluciones producen16 renders enteros, además de vistas de salas, galerías y ventana real. [Traza](Players/${id}/Collection/architecture-camera.json), [motor lateral](Players/${id}/Collection/architecture-side-motor.txt). La cámara normal conserva las cubiertas; solo una imagen diagnóstica las oculta para explicar la planta.

Resoluciones de cámara1280×960,1920×1080,2560×1080 y900×1600; son renders fuera de pantalla, no cuatro ventanas nativas. Ventana real1280×720. La matriz192 comprueba el encuadre de prueba habitual, no todas las combinaciones posibles de resolución, acción y punto del mapa. Las imágenes y límites constan en la galería; no equivalen a aprobación artística humana.

## Coste observado

Nuevo interior únicamente, sin comparación controlada con la versión anterior. Tres ventanas de90 frames después de30 de calentamiento por sala; cap desactivado/VSync0. Intervalos Stopwatch entre LateUpdate en player Development, no medición de GPU ni certificación de hardware. El contador de draw calls no está disponible y−1 no significa cero.

| Sala | Mediana de medianas ms | Rango p95 ms |
|---|---:|---:|
${perfTable}

[Datos originales y contexto](PerformanceSummary.json). No se ajustó combate, controles o balance para acomodar la prueba.

## Integridad, recuperación y límites

[Integridad](Integrity.json): ${integrity.baselineFiles} fuentes anteriores contrastadas, cuatro modificaciones previstas en escena/verificador/tests, cero originales ausentes, cero objetos originales de escena eliminados y cero cambios de cámara detectados. ${integrity.backupsVerified} copias verificadas. ${gate.sources.length} archivos de fuente de la build comprobados contra la puerta de pruebas; documentación posterior no es otra ejecución de tests.

Respaldos: FirstLamentArchitectureBefore_20261128_01, FirstLamentArchitectureShell_20261128_01, FirstLamentArchitectureBeforeKit_20261128_01, FirstLamentArchitectureVisualBefore_20261128_01, FirstLamentArchitecturePerimeterBefore_20261128_01 y FirstLamentArchitectureBeforeSolids_20261128_01, bajo .phase-backups, cada uno con Manifest.json. Se conservan fuentes, candidatos, navegación anterior y respaldos previos. No se alteraron GDD, checklist maestro, paquetes, ProjectSettings, cámara, sprites o estadísticas. La escena exterior permanece byte a byte igual.

Skills utilizadas: unity-3d-level, unity-debug, unity-navigation, unity-3d-models, unity-lighting, imagegen, tripo-studio-mcp y art-asset-registry, con referencias pertinentes. Herramientas existentes: Unity/Test Runner, Blender/Python, Node, PowerShell y curl. [Registro de uso](../../DevelopmentRoadmap/ToolsLibrary/UsageLog.md).

**Pendientes reales:** revisión humana de presentación y sensación; prueba de duración/descubrimiento con jugadores nuevos; validaciones físicas de mando/Alt+Tab aplazadas previamente.25–35min primera visita y30–45min con exploración siguen siendo hipótesis, no tiempos medidos ni un temporizador impuesto. La entrega no certifica duración, toda F9 ni contenido de otras fases.

Build comprobada: [Edrath.exe](../../../Builds/Windows/${native.build}/Edrath.exe). Trabajo detenido para revisión tras esta entrega.
`);
console.log(JSON.stringify({report:base+'/ArchitectureReport.md',gallery:base+'/Gallery.html',pngs:pngs.length,edit:+edit.counts.passed,play:+play.counts.passed,native:native.passed}));
