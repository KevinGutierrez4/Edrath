const fs=require('node:fs'),path=require('node:path');const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/SectorGround_20261130_01';
const[edit,play,build,native]=process.argv.slice(2);if(!native)throw Error('Four actual run ids required');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8')),save=(p,s)=>fs.writeFileSync(path.join(root,p),s,{flag:'wx'});
const e=read(`${doc}/Processes/${edit}/NativeResult.json`),p=read(`${doc}/Processes/${play}/NativeResult.json`),b=read(`${doc}/Processes/${build}/NativeResult.json`),n=read(`${doc}/Processes/player-${native}/NativeResult.json`),scope=read(`${doc}/SourceCheckFinal.json`);
if([e,p,b,n,scope].some(v=>!v.success))throw Error('Current passing results required');
const align=read(`${doc}/Runs/ground-align-d1-01.json`),rest=read(`${doc}/Runs/ground-rest-clearance-01.json`),motor=read(`${doc}/Players/${native}/Collection/FourSectors/Landscape/MotorEvidence.json`);
if(!motor.completed||motor.loops!==8)throw Error('Completed production-motor paths required');
const images=[];for(const code of ['D1','D2','D3','D4'])for(const view of ['FinishedEntrance','LateralVista']){const file=`Players/${native}/Collection/FourSectors/Landscape/${code}-${view}.png`;if(!fs.existsSync(path.join(root,doc,file)))throw Error('Missing actual image');images.push({file,name:code+' · '+(view==='FinishedEntrance'?'Entrada desde su aproximación':'Vista lateral del sector')});}
save(`${doc}/Gallery.html`,`<!doctype html><html lang="es"><meta charset="utf-8"><title>Edrath · suelos y entrada D1</title><style>body{background:#131c18;color:#dddac7;font:17px system-ui;max-width:1450px;margin:30px auto;padding:20px}img{width:100%;height:auto}section{margin:40px 0}a{color:#bdceb0}</style><h1>Suelos diferenciados y entrada del Primer Lamento</h1><p>D1: piedra rota con musgo. D2: tierra húmeda y hojarasca. D3: losas claras gastadas. D4: pavimento gris del recinto. Fachada D1 girada hacia el este y tramo final adaptado; E y regreso canónicos conservados.</p><p>Capturas reales de cámara del ejecutable, fuera de pantalla. La captura ahora apunta al acceso: la galería previa reiniciaba el ángulo en algunos encuadres. No son capturas de escritorio ni aprobación artística humana. Árboles 2D; cámara y protagonista originales. Referencia de prueba 1280×720, imágenes renderizadas a1600×900 mediante el presentador existente.</p>${images.map(i=>`<section><h2>${i.name}</h2><a href="${i.file}"><img loading="lazy" src="${i.file}"></a></section>`).join('')}</html>`);
save(`${doc}/ImplementationReport.md`,`# Suelos diferenciados y acceso del Primer Lamento

Entrega: 30/11/2026. Kevin pidió separar visualmente el suelo y arreglar la entrada de costado; aclaró que era Raíces del Primer Lamento. Cambios acumulativos en Assets/Scenes/VeldrathReference.unity. Fase 9 abierta; Fase 2 conservada.

## Implementación

- Cuatro acabados propios: piedra rota con musgo (D1), tierra húmeda con hojarasca (D2), losas claras gastadas (D3) y pavimento gris (D4). Texturas RGBA 512×512, recorte irregular y máscaras de caminos/río. Cuatro superficies ajustadas al terreno, 34.988 triángulos en total, sin nuevos colisionadores ni sombras emitidas. Materiales URP/Lit existentes como tecnología, sin editar shaders ni configuración URP.
- Fachada D1 girada de ${align.beforeYaw}° a ${align.afterYaw}°. Se conserva la instancia del prefab y se derivan ${align.derivedMeshes} mallas para ajustar apoyos al terreno nuevo; originales intactos. Los 19 colisionadores de esa fachada se mantienen con sus propietarios y se ajustan al mismo relieve. La física fuera de esa fachada se conserva.
- Tramo final D1 de 78,27 m, con entrada hacia el este. Conservados puntos de conexión de los ocho desvíos. Se omitieron ${align.removedNewUnderstory} posiciones de sotobosque nuevo cercanas al nuevo tramo; quedan 3.235 en LandscapeFinish. Árboles siguen siendo sprites/quads 2D.
- Los dos postes físicos existentes del portal D1 se orientan con la fachada al vincular la presentación. Al desactivarla, se restauran rotación, visibilidad y rótulo anteriores. No se mueven punto E, descanso, guardado, regreso ni requisitos de campaña.
- Se corrigió el montaje de las capturas: SnapToTarget reiniciaba el ángulo configurado antes y la pose del actor seguía global. Ahora se prepara una pose hacia el acceso y se configura el ángulo después del reset; cuatro comprobaciones verifican la dirección real. No se modificaron cámara, Cinemachine, protagonista ni controles.

## Ejecuciones y resultados reales

| Ejecución | Resultado |
|---|---|
| ground-orientation-01 | Inspección D3 en cuatro ángulos; confirmó que su puerta ya miraba a la vía. No guardó cambios de orientación. La aclaración del usuario dirigió la corrección real a D1. |
| ground-apply-01 | Cuatro suelos integrados; física original preservada en esa etapa. |
| ground-align-d1-01 | Giro D1, terreno derivado y tramo de acceso integrados. Física ajena preservada. |
| ground-edit-01 | 35/35; aún sin la comprobación superior contra montículo hueco. |
| ground-rest-clearance-01 | Detectó montículo hasta ${rest.before[0].aboveGround.toFixed(2)} m sobre el regreso; corrigió la zona. Las tres comprobaciones finales dejan superficie del montículo unos 0,035 m bajo el terreno. |
| EditMode final ${edit} | ${e.result.passed}/${e.result.total}; ${e.result.failed} fallos, ${e.result.skipped} omitidas. |
| PlayMode final ${play} | ${p.result.passed}/${p.result.total}; ${p.result.failed} fallos, ${p.result.skipped} omitidas. |
| Build edrath-f9-cumulative-20261130-02 | Interrumpida durante CopyFiles al abortarse el turno; sin recibo de salida/build completo. Payload parcial conservado, no contado como éxito. Se restauraron ProjectSettings.asset y UnityConnectSettings.asset desde los bytes probados; evidencia en Processes/edrath-f9-cumulative-20261130-02/InterruptedRecovery.json. |
| Windows x64 ${build} | ${b.result.result}; ${b.result.errors} errores, ${b.result.warnings} advertencias del BuildReport. |
| Ejecutable ${native} | ${n.result.passed} comprobaciones aprobadas; ${n.result.failed} fallidas; ${n.result.runtimeErrors} errores runtime registrados. |
| Ocho desvíos en ejecutable | ${motor.loops} completos, ${motor.steps} pasos explícitos del motor. |
| Conservación | ${scope.registryFilesChecked} archivos de arte comprobados; respaldo verificado; registro append-only. |

Los tests de PlayMode conservan recorrido completo de las cuatro aproximaciones con el motor real, entrada E, pausa, fallback, descanso, regreso, menú/Continuar y restricciones del Santuario. Se adapta la aproximación de la prueba D1 a la orientación autorizada, sin omitir el movimiento ni la pulsación E. Las pruebas de EditMode comprueban separación efectiva de texturas, bordes recortados, caminos reales (incluido tramo D1), río, apoyo del suelo, orientación de puertas y regreso sin cápsula bloqueada ni montículo superior.

El primer contrato de cápsula libre no detectaba la cubierta de un montículo hueco. Esa limitación se conservó, se añadió raycast superior y se repitió la suite. No se declara que los 35 casos iniciales ya verificaran ese escenario. Registros, XML y recibos íntegros en Processes/ y Runs/. Las advertencias previas de obsolescencia de CanonicalVeldrathGrove permanecen en los logs; no se tocaron sistemas ajenos para ocultarlas.

La regresión nativa incluye el arnés acumulativo de campaña, inventario, guardado y encuentros existente; el daño inyectado por ese arnés no certifica victorias humanas ni balance de combate. Los teletransportes de preparación entre sectores no se cuentan como recorridos del motor. No se hizo revisión humana ni prueba de rendimiento para todos los equipos.

## Archivos

- Assets/Scenes/VeldrathReference.unity: cuatro suelos y overrides de fachada, apoyos, carretera final y vegetación D1.
- Assets/Game/Art/Phase9SectorGround_v001/: texturas, materiales y mallas propios/derivados. Originales de Tripo, prefab exterior y recursos previos sin modificar.
- Assets/Game/Scripts/Phase7/Runtime/FirstLamentEntrancePresentation.cs: alineación reversible de postes/rótulo existentes.
- FirstLamentExteriorAcceptance.cs, DungeonExteriorSectorAcceptance.cs y LandscapeFinishAcceptance.cs del mismo directorio: comprobaciones/capturas opt-in.
- Assets/Tools/StudioMapIntegration/Editor/SectorGroundAuthor.cs, SectorSurfaceAuthor.cs, SectorFirstEntranceAlignment.cs y SectorRestClearance.cs: autoría local.
- Assets/Tools/StudioMapIntegration/Tests/EditMode/SectorGroundTests.cs y FirstLamentExteriorTests.cs; Assets/Game/Scripts/Phase7/Tests/PlayMode/RegionalEntranceJourney.cs, FirstLamentExteriorJourney.cs y DungeonExteriorSectorJourney.cs: contratos y fixtures adaptados a la geometría real.
- Tools/SectorGround/, ArtDirection/assets.jsonl, CurrentTaskState y UsageLog: ejecución, trazabilidad y evidencia.

Respaldo: .phase-backups/SectorGroundBefore_20261130_01/Manifest.json y manifiestos suplementarios. Se conservan borradores propios y todas las builds anteriores. El registro mantiene recursos como candidatos: ninguna aprobación artística automática. No se usó Tripo ni otra API de generación ni se gastaron créditos.

## Cómo probar y límites

Ejecutar Builds/Windows/${build}/Edrath.exe, entrar por campaña/Continuar y usar el Atlas para seguir los cuatro accesos. D1 ahora presenta la fachada hacia su tramo de acceso desde el este; E y el regreso mantienen sus puntos. En Unity: inspeccionar VeldrathReference, raíz DungeonExteriorGround_v001 y FirstLamentExteriorEntrance; para jugar usar Boot y campaña normal.

[Galería actual](Gallery.html). Las pruebas se ejecutaron en segundo plano sin traer Unity al frente. El cambio de suelos y fachada requiere aceptación artística humana. No se certifica ausencia de oclusión desde cualquier ángulo, rendimiento de todos los equipos ni escala visual idéntica fuera de la referencia histórica 1280×720. Fase 9 permanece abierta.
`);
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(statePath);state.phase9SectorGroundTask={authority:'Kevin: separate ground visually and correct side-facing entrance; explicitly First Lament',dateLocal:'2026-11-30',updatedUtc:new Date().toISOString(),phase:9,phaseClosed:false,humanArtApproved:false,status:'Distinct ground and road-facing D1 entrance integrated; current automated verification passed; human art review pending',report:doc+'/ImplementationReport.md',gallery:doc+'/Gallery.html',build:'Builds/Windows/'+build+'/Edrath.exe',backup:'.phase-backups/SectorGroundBefore_20261130_01/Manifest.json',tests:{edit:+e.result.passed,play:+p.result.passed,native:n.result.passed},pending:['Human artistic acceptance','Free exploration/occlusion review','Target hardware visible-window performance']};fs.writeFileSync(path.join(root,statePath),JSON.stringify(state,null,2)+'\n');
fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'),`\n\n## 2026-11-30 — Suelos diferenciados y orientación del Primer Lamento\n\nKevin autorizó cambio visual de suelo y corrigió el destino de la entrada a D1. Skills unity-3d-level (terrain/modular-kit), unity-debug (harness-trust), art-asset-registry. Cuatro suelos locales propios; giro de la instancia D1 hacia el este, geometría derivada apoyada en terreno y postes físicos existentes alineados de forma reversible; E, descanso y progreso conservados. Se detectó cubierta hueca sobre el regreso y se corrigió el montículo derivado; se reforzó el contrato de prueba. Corrección de poses del arnés sin cambiar la cámara. Resultados actuales: ${e.result.passed} EditMode, ${p.result.passed} PlayMode, ${n.result.passed} comprobaciones nativas. Informe: ${doc}/ImplementationReport.md. Sin nuevas dependencias/APIs/créditos; árboles 2D; respaldo y fuentes verificados; aceptación artística humana pendiente; Fase 9 abierta.\n`);
console.log(JSON.stringify({report:doc+'/ImplementationReport.md',gallery:doc+'/Gallery.html',build,edit:e.result.passed,play:p.result.passed,native:n.result.passed}));
