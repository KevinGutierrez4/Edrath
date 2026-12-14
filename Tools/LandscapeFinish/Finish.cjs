const fs=require('node:fs'),path=require('node:path');const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/LandscapeFinish_20261130_01';
const[edit,play,build,native]=process.argv.slice(2);if(!native)throw Error('Four actual final run ids required');const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8')),save=(p,s)=>fs.writeFileSync(path.join(root,p),s,{flag:'wx'});
const e=read(`${doc}/Processes/${edit}/NativeResult.json`),p=read(`${doc}/Processes/${play}/NativeResult.json`),b=read(`${doc}/Processes/${build}/NativeResult.json`),n=read(`${doc}/Processes/player-${native}/NativeResult.json`),scope=read(`${doc}/SourceCheckFinal02.json`),created=read(`${doc}/Runs/landscape-apply-02.json`),clear=read(`${doc}/Runs/landscape-sightlines-01.json`),river=read(`${doc}/Runs/landscape-river-placement-01.json`);
if([e,p,b,n,scope].some(r=>!r.success))throw Error('Actual completed passing runs required');
const images=[];for(const code of ['D1','D2','D3','D4'])for(const view of ['FinishedEntrance','LateralVista']){const file=`Players/${native}/Collection/FourSectors/Landscape/${code}-${view}.png`;if(!fs.existsSync(path.join(root,doc,file)))throw Error('Missing player capture '+file);images.push({name:code+' · '+(view==='FinishedEntrance'?'Acceso terminado':'Desvío lateral'),file});}
const motor=read(`${doc}/Players/${native}/Collection/FourSectors/Landscape/MotorEvidence.json`);if(!motor.completed||motor.loops!==8)throw Error('Eight completed production-motor paths required');
save(`${doc}/Gallery.html`,`<!doctype html><html lang="es"><meta charset="utf-8"><title>Edrath · acabado de Veldrath</title><style>body{background:#111b18;color:#e1ddcc;font:17px system-ui;max-width:1450px;margin:30px auto;padding:20px}img{width:100%;height:auto}section{margin:36px 0}a{color:#aed0ae}</style><h1>Veldrath · cuatro sectores y seis rutas</h1><p>Ocho capturas reales del ejecutable Windows. Cámara de juego renderizada fuera de pantalla; sin HUD ni captura de escritorio. Árboles y vegetación siguen en2D. El protagonista y la cámara conservan sus recursos anteriores. Aceptación artística humana pendiente.</p><p>Partida aislada, prueba a1280×720; las imágenes se presentan a1600×900 mediante el escalado entero existente. Algunos primeros planos laterales incluyen geometría cercana: no se certifica ausencia de oclusión desde todos los ángulos.</p>${images.map(i=>`<section><h2>${i.name}</h2><a href="${i.file}"><img loading="lazy" src="${i.file}"></a></section>`).join('')}</html>`);
const report=`# Acabado de sectores y mapa de Veldrath

Entrega:30/11/2026. Autorización: Kevin pidió aplicar las siete mejoras propuestas. Implementación acumulativa en Assets/Scenes/VeldrathReference.unity. Fase9 abierta; Fase2 y sus revisiones conservadas. No hubo llamadas de generación a Tripo ni consumo de créditos en esta tarea.

## Resultado de las siete mejoras

| Mejora | Implementación y alcance |
|---|---|
| Integración de entradas | ${created.architecture} instancias de los kits existentes conectan muros, raíces, pilares y elementos de los cuatro accesos; fondos propios detrás de criptas/santuario y taludes locales. Se conservó el acceso principal y su interacción canónica. |
| Forma del terreno | Mallas locales conformes a la superficie existente, con relieve irregular, colisión y reserva de circulación. No se aplanó ni sustituyó el terreno regional y no se rehízo la navegación general. |
| Vegetación agrupada | ${clear.groundcoverInstances} nuevas posiciones finales de sotobosque y ${created.trees} árboles adicionales en quads2D, con texturas y paleta existentes. Dos renderizadores compartidos: sotobosque48m y árboles105m. Reservas de ciudades, río, puertas, descansos y caminos. |
| Caminos naturales | Bordes verdes irregulares en las seis rutas existentes y ocho senderos laterales. Se conservaron destinos, anchura física segura, puentes, pavimento de asentamientos y la curva de D1 ya integrada. |
| Identidad de sectores | D1: ruinas, raíces y manchas de savia; D2: raíces, hitos de piedra y claros de bosque; D3: bancales, vivero y criptas; D4: columnas, escalinatas, muros y recinto sagrado. Identidades del GDD8.1/8.5; sin nuevo canon. |
| Orientación | Postes de señalización en rutas y desvíos, nombres procedentes del Atlas y rótulos de entrada ampliados de0.045 a0.095. Los hitos arquitectónicos ayudan a reconocer cada destino. |
| Exploración lateral | Dos conexiones por sector: claro/mirador y detalle ambiental, con regreso al camino. Son opcionales, no entregan recompensas nuevas ni modifican encuentros o progresión. |

Los ocho desvíos miden aproximadamente entre 28 y 52 metros de recorrido autorado (suma de segmentos 3D del recibo landscape-apply-02). Complementan los sectores existentes sin alargar de forma artificial las rutas regionales.

## Pruebas ejecutadas

| Ejecución | Resultado |
|---|---|
| Autoría inicial landscape-apply-01 | Rechazada por colisión al trazar D1 rama1; escena no guardada por ese intento. Borrador propio preservado en ArtDirection/diagnostics/LandscapeFinish_20261130_01/Attempt01Assets. |
| EditMode inicial landscape-edit-01 |28/28 aprobadas; antes de la última separación visual de plantas. |
| PlayMode inicial landscape-play-01 |5/5 aprobadas; los8 desvíos completados mediante4546 pasos del motor. Una revisión visual posterior encontró un arbusto ocultando parte del protagonista. |
| EditMode final ${edit} |${e.result.passed}/${e.result.total}, sin fallos. |
| PlayMode final ${play} |${p.result.passed}/${p.result.total}, sin fallos. |
| Windows x64 ${build} |${b.result.result};${b.result.errors} errores y${b.result.warnings} advertencias del BuildReport. |
| Ejecutable ${native} |${n.result.passed} comprobaciones aprobadas;${n.result.failed} fallidas;${n.result.runtimeErrors} errores runtime registrados. |
| Nuevos desvíos en ejecutable |${motor.loops} recorridos completos;${motor.steps} pasos del motor con delta explícito. Teletransportes solo para preparación entre sectores, no para completar los recorridos. |
| Conservación de fuentes |${scope.registryFilesChecked} archivos de arte comprobados, registro append-only y respaldo verificado. Solo escena principal y hook de aceptación existente alterados entre las fuentes anteriores autorizadas. |

Se ejecutaron las regresiones de caminos, superficies, bosque, entradas, Atlas y fachada D1. PlayMode verifica las cuatro entradas y retornos reales, restricciones del Santuario, pausa, descansos y Continuar. La prueba nueva recorre los ocho desvíos con el motor de producción; encuentros automáticos desactivados para aislar circulación. La ejecución del jugador también conserva el recorrido acumulativo de puentes, ocho encuentros regionales, recursos, inventario y guardado del arnés existente. Daño inyectado en los encuentros del arnés no equivale a victorias humanas ni valida balance de combate.

## Fallos y correcciones conservados

- El primer trazado directo no respetaba obstáculos de D1. Se añadió búsqueda de rutas durante la autoría contra colisiones reales, sin sustituir la navegación del juego. Se conservaron error y recursos parciales; no se ocultó el intento rechazado.
- Se revisó la orientación superior de los taludes antes de integrar la versión guardada; EditMode verifica caras hacia arriba y contacto de bordes con el suelo.
- Las pruebas técnicas iniciales pasaron, pero las capturas mostraron vegetación sobre la curva D1. Se omitieron 76 posiciones nuevas del borrador, dejando 2,9 m de separación respecto a los ejes principales/laterales, y se añadió su prueba de regresión. No se retiró vegetación previa. Esto despeja las nuevas posiciones sobre los recorridos: no elimina todas las oclusiones visuales. La captura final de D1 conserva un arbusto en primer plano que tapa parte inferior del protagonista; el mirador D1 también muestra roca cercana. Son límites pendientes de composición/visibilidad, no pruebas aprobadas de ausencia de oclusión.
- Se reubicaron${river.moves.length} arcos decorativos existentes de D2 que invadían la orilla, conservando cantidad, malla, materiales, proxy y portal canónico. Recibo: Runs/landscape-river-placement-01.json.
- Los avisos previos del compilador se conservan en los logs; el contador de la tabla corresponde al BuildReport real. No se cambiaron sistemas ajenos para silenciarlos.
- SourceCheckFinal.json detectó un hash desactualizado de RootedGreenEarth.mat en el registro de arte y quedó conservado como fallo. El hash real coincide con BuildGate.json, es decir, con la fuente probada y compilada. Se agregó la revisión 2 del recurso candidato sin editar la fila anterior ni cambiar el juego, y se repitió la comprobación en SourceCheckFinal02.json.

## Archivos principales

- Assets/Scenes/VeldrathReference.unity: raíz VeldrathLandscapeFinish_v001 y ajuste de arco decorativo.
- Assets/Game/Art/Phase9LandscapeFinish_v001: taludes, senderos, bordes de caminos, materiales propios y quads para los sprites existentes. Los FBX, texturas originales de Tripo, paquete Cartoon FX, shaders originales y configuración global URP siguen intactos.
- Assets/Game/Scripts/Phase7/Runtime/VeldrathLandscapeFinish.cs: metadatos de rutas y mejora de tamaño de rótulos, restaurando tamaño previo al desactivar.
- Assets/Game/Scripts/Phase7/Runtime/LandscapeFinishAcceptance.cs y hook en DungeonExteriorSectorAcceptance.cs: recorridos de motor y capturas opt-in; no se ejecutan como un nuevo modo de juego normal.
- Assets/Tools/StudioMapIntegration/Editor/LandscapeFinish*.cs y LandscapeRiverPlacement.cs: autoría y correcciones locales.
- Assets/Tools/StudioMapIntegration/Tests/EditMode/LandscapeFinishTests.cs: nuevos contratos de escena, quads, contacto, rutas y visibilidad.
- Tools/LandscapeFinish/: respaldo, ejecutores, registro, comprobación de fuentes, build y entrega.
- ArtDirection/assets.jsonl: recursos candidatos; ninguna aprobación humana automática.

Respaldo: .phase-backups/LandscapeFinishBefore_20261130_01/Manifest.json. Fuentes previas: BeforeSources.json. Versiones de prueba, XML, logs y salidas nativas en Processes/; recibos de autoría en Runs/. Las builds anteriores, especialmente20261129-06, se conservan.

## Cómo probar y límites

Ejecutar Builds/Windows/${build}/Edrath.exe, entrar en Campaña/Continuar y usar el Atlas para visitar los cuatro accesos de Veldrath. Los desvíos laterales regresan al mismo camino. E, las puertas, descansos y requisitos del Santuario mantienen sus controles y reglas. En Unity: abrir VeldrathReference para inspeccionar VeldrathLandscapeFinish_v001; jugar mediante Boot y campaña normal.

[Galería de la build](Gallery.html). Las capturas son renders reales fuera de pantalla, no capturas de la ventana ni del escritorio. Las pruebas se realizaron en segundo plano y no trajeron Unity al frente.

Aceptación artística y recorrido humano pendientes. Se conserva la cámara: la geometría cercana puede ocupar parte de la vista desde ciertos ángulos en los desvíos. El agua regional mantiene su presentación anterior; no se sustituyó su shader. WorldScaleAudit conserva su referencia fija1280×720: no se certifica escala visual equivalente a otras resoluciones. No se certifica60FPS ni un presupuesto final para todos los equipos; se limita alcance/distancia de vegetación y se reutilizan mallas/texturas. No se cierra Fase9 ni se inicia otra fase.
`;
const normalized=report.replace(/(\d)(?=(?:\s?intervalos| posiciones|m de|m y|FPS| pruebas| recorridos| pasos))/g,'$1').replaceAll('Fase9','Fase 9').replaceAll('Fase2','Fase 2').replaceAll('sprites2D','sprites 2D').replaceAll('quads2D','quads 2D').replaceAll('sotobosque48m','sotobosque 48 m').replaceAll('árboles105m','árboles 105 m').replaceAll('mediante4546','mediante 4546').replaceAll('los8','los 8').replaceAll('omitieron76','omitieron 76').replaceAll('dejando2.9m','dejando 2,9 m').replaceAll('ampliados de0.045 a0.095','ampliados de 0,045 a 0,095').replaceAll('referencia fija1280','referencia fija 1280').replaceAll('certifica60FPS','certifica 60 FPS').replaceAll('GDD8.1/8.5','GDD 8.1/8.5').replaceAll('especialmente20261129','especialmente 20261129');save(`${doc}/ImplementationReport.md`,normalized);
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(statePath);state.phase9LandscapeFinishTask={authority:'Kevin: hace todo; seven proposed sector/map improvements',dateLocal:'2026-11-30',updatedUtc:new Date().toISOString(),phase:9,phaseClosed:false,humanArtApproved:false,status:'Seven improvements integrated; current automated Editor and standalone checks pass; human visual review pending',report:doc+'/ImplementationReport.md',gallery:doc+'/Gallery.html',build:'Builds/Windows/'+build+'/Edrath.exe',backup:'.phase-backups/LandscapeFinishBefore_20261130_01/Manifest.json',tests:{edit:+e.result.passed,play:+p.result.passed,native:n.result.passed,motorLoops:motor.loops},pending:['Human art and free exploration review','Camera occlusion from arbitrary angles remains outside this camera-preserving task','Visual scale at resolutions other than the legacy 1280x720 audit reference','Target hardware performance']};fs.writeFileSync(path.join(root,statePath),JSON.stringify(state,null,2)+'\n');
fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'),`\n\n## 2026-11-30 — Siete mejoras de sectores y mapa implementadas\n\nAutorización: Kevin, hace todo. Skills unity-3d-level (terrain/modular-kit), unity-debug (harness-trust), art-asset-registry; revisión conceptual previa game-designer. Se reutilizan arquitectura Tripo y vegetación2D existentes, sin consumo de APIs ni créditos. Se integran taludes locales con colisión, arquitectura conectada, vegetación por lotes, seis rutas con bordes y señales y ocho desvíos opcionales. Respaldo verificado y resultados actuales: ${e.result.passed} EditMode, ${p.result.passed} PlayMode, ${n.result.passed} comprobaciones del ejecutable; ocho recorridos del motor. Fallo de trazado y revisión visual que detectó sotobosque sobre D1 conservados con correcciones/repeticiones. Informe: ${doc}/ImplementationReport.md. Capturas fuera de pantalla; no se fuerza primer plano de Unity ni se afirma revisión artística humana. Cámara, protagonista, controles, canon y progreso conservados; Fase 9 abierta.\n`);
console.log(JSON.stringify({report:doc+'/ImplementationReport.md',build,edit:e.result.passed,play:p.result.passed,native:n.result.passed,loops:motor.loops}));
