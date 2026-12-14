const fs=require('node:fs'),path=require('node:path');const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/NaturalFinish_20261130_01';const[edit,play,build,native]=process.argv.slice(2);if(!native)throw Error('Actual completed run ids required');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8')),save=(p,s)=>fs.writeFileSync(path.join(root,p),s,{flag:'wx'});
const e=read(`${doc}/Processes/${edit}/NativeResult.json`),p=read(`${doc}/Processes/${play}/NativeResult.json`),b=read(`${doc}/Processes/${build}/NativeResult.json`),n=read(`${doc}/Processes/player-${native}/NativeResult.json`),scope=read(`${doc}/SourceCheckFinal.json`),authored=read(`${doc}/Runs/natural-apply-02.json`);
if([e,p,b,n,scope].some(v=>!v.success))throw Error('Only current successful final verification can be delivered');
const folder=`Players/${native}/Collection`,images=[];for(const code of ['D1','D2','D3','D4'])for(const view of ['FinishedEntrance','LateralVista'])images.push({name:code+' · '+(view==='FinishedEntrance'?'Acceso y suelo desgastado':'Entorno lateral'),file:`${folder}/FourSectors/Landscape/${code}-${view}.png`});images.push({name:'Ribera y corriente',file:`${folder}/NaturalFinish/RiverShore.png`});
const timing=['WaterPausedA','WaterPausedB','WaterResumed'].map(name=>({name,file:`${folder}/NaturalFinish/${name}.png`}));for(const i of [...images,...timing])if(!fs.existsSync(path.join(root,doc,i.file)))throw Error('Missing real frame '+i.file);
const motor=read(`${doc}/${folder}/FourSectors/Landscape/MotorEvidence.json`);if(!motor.completed||motor.loops!==8)throw Error('Actual complete motor paths required');
const render=i=>`<section><h2>${i.name}</h2><a href="${i.file}"><img loading="lazy" src="${i.file}"></a></section>`;
save(`${doc}/Gallery.html`,`<!doctype html><html lang="es"><meta charset="utf-8"><title>Edrath · acabado natural</title><style>body{background:#121c18;color:#dedac9;font:17px system-ui;max-width:1450px;margin:30px auto;padding:20px}img{width:100%;height:auto}section{margin:40px 0}a{color:#bad4b3}</style><h1>Acabado natural · suelos, río y estructuras</h1><p>Suelos más oscuros y erosionados; agua con corriente y orillas ajustadas al terreno; vegetación 2D y escombros pequeños compartidos. Entrada del Primer Lamento hacia el este conservada.</p><p>Capturas reales de cámara del ejecutable Windows, fuera de pantalla, sin traer Unity al frente. No son capturas del escritorio ni aceptación artística humana. Prueba a1280×720 con renders de presentación a1600×900.</p>${images.map(render).join('')}<details><summary>Comprobación técnica del agua: pausa A/B y reanudación</summary><p>Pose fija y solo capa de agua, 640×360. Pausa A/B deben coincidir exactamente; reanudar debe cambiar la imagen. No es una revisión humana del movimiento.</p>${timing.map(render).join('')}</details></html>`);
save(`${doc}/ImplementationReport.md`,`# Acabado natural de Veldrath

Entrega: 30/11/2026. Kevin autorizó empezar las tres prioridades propuestas: suelos, río/orillas e integración de estructuras. Integración acumulativa en VeldrathReference; Fase 9 abierta, Fase 2 conservada. Árboles 2D y cámara/protagonista/controles originales intactos. Sin descargas, paquetes nuevos, Tripo ni consumo de APIs/créditos.

## Implementación

1. Suelos: copias propias más oscuras, erosionadas y con manchas de musgo/tierra. Se conserva cada píxel alfa del acabado anterior, por lo que carreteras y huecos del río mantienen sus máscaras. Las cuatro identidades cromáticas se conservan. Materiales/texturas anteriores no se editaron.
2. Agua: shader URP propio de corriente pixelada, variación entre centro y orilla, pequeñas crestas apagadas y niebla existente. Cuatro nuevas mallas visuales llevan la superficie hasta el contacto con el terreno real. No se mueve el eje físico del cauce ni se modifican niveles, datos de suelo, seis puentes o navegación. La curvatura añadida corresponde al borde visible guiado por el terreno, no a una nueva red fluvial. No requiere textura de profundidad, refracción, cambios globales de URP ni sombras emitidas por agua.
3. Integración: ${authored.settled} estructuras decorativas ligeramente asentadas (hasta 0,22 m, junto con su proxy cuando existe); ${authored.rubble} piedras/escombros pequeños de 14 triángulos compartidos, con ${authored.plants} plantas de ribera en quads 2D. Material de piedra reutiliza textura existente; vegetación reutiliza la librería del juego. Dos renderizadores VeldrathGrassBatch, límites de distancia 65 m/48 m, sin nuevos colisionadores o Update por adorno. Se reservan vías, desvíos, puentes y accesos.

Se conserva la entrada D1 orientada al este, sus 19 colisionadores y el descanso/regreso despejado. Las definiciones y cantidades de colisionadores se mantienen; algunos proxies decorativos acompañan el pequeño ajuste vertical de sus modelos. No se afirma que todas las poses físicas sean idénticas.

## Pruebas reales

| Ejecución | Resultado |
|---|---|
| natural-apply-01 | Fallo de autoría: decoración de ribera fuera de la tierra en un extremo del río. Escena sin guardar; hash de la escena aún igual al respaldo. Recursos parciales v001 conservados como diagnóstico; shader propio v001 reutilizado como fuente válida. |
| natural-apply-02 | Integración correcta en revisión artística v002; cuatro superficies de agua, ${authored.settled} props asentados, ${authored.rubble} piedras y ${authored.plants} plantas. |
| natural-edit-01 / natural-play-01 | 48/48 EditMode y 5/5 PlayMode aprobados. La revisión visual posterior detectó repetición demasiado regular en la corriente. Se preservó shader propio inicial y se sustituyó su patrón periódico por ruido orgánico; luego se repitieron contratos relevantes de agua y PlayMode completo. |
| EditMode ${edit} | ${e.result.passed}/${e.result.total}; ${e.result.failed} fallos y ${e.result.skipped} omitidas. |
| PlayMode ${play} | ${p.result.passed}/${p.result.total}; ${p.result.failed} fallos y ${p.result.skipped} omitidas. |
| Windows x64 ${build} | ${b.result.result}; ${b.result.errors} errores y ${b.result.warnings} advertencias del BuildReport. |
| Ejecutable ${native} | ${n.result.passed} comprobaciones aprobadas; ${n.result.failed} fallidas; ${n.result.runtimeErrors} errores runtime registrados. |
| Conservación de fuentes | ${scope.registryFilesChecked} archivos de arte comprobados, respaldos válidos y registro append-only; ninguna fuente inesperada o faltante. |

Regresión: cuatro accesos completos, ocho desvíos con motor real (${motor.steps} pasos), E, pausa, regreso, descanso, menú/Continuar, restricciones del Santuario y los contratos de seis puentes. EditMode comprueba máscaras alfa idénticas, oscurecimiento medido de cada suelo, cuatro niveles originales del agua, cobertura del canal central, shader, instanciado y presupuesto de mallas pequeñas.

La nueva comprobación visual de agua usa la cámara de producción temporalmente con capa de agua aislada y pose fija: dos PNG durante pausa deben coincidir exactamente y el PNG posterior a reanudar debe diferir. Restaura pose, máscara, fondo, actor y escala temporal en finally. Es instrumentación opt-in; no cambia el controlador de cámara. La regresión nativa conserva el arnés de campaña/combate existente; daño inyectado no acredita victorias humanas ni balance.

Los errores iniciales y todas las repeticiones quedan en Processes/ y Runs/. No se contabilizan intentos incompletos como aprobados. Los renders no certifican aceptación artística ni rendimiento en todos los equipos.

## Archivos principales

- Assets/Scenes/VeldrathReference.unity: materiales/mallas visuales sustituidos por referencias propias, apoyo de props y raíz VeldrathNaturalFinish_v001.
- Assets/Game/Art/Phase9NaturalFinish_v001/NaturalRiverFlow.shader: shader propio válido. Otros recursos parciales v001, sin referencias de la escena, conservados como diagnóstico.
- Assets/Game/Art/Phase9NaturalFinish_v002/: texturas, materiales, orillas y mallas compartidas del acabado integrado.
- Assets/Tools/StudioMapIntegration/Editor/NaturalFinishAuthor.cs y NaturalFinishInstances.cs: autoría local.
- Assets/Game/Scripts/Phase7/Runtime/NaturalEnvironmentFinish.cs y NaturalFinishAcceptance.cs: metadatos y verificación opt-in; hook en FirstLamentExteriorAcceptance.cs.
- Assets/Tools/StudioMapIntegration/Tests/EditMode/NaturalFinishTests.cs y Tools/NaturalFinish/: contratos, ejecución, registro y entrega.
- ArtDirection/assets.jsonl, UsageLog y CurrentTaskState: trazabilidad y estado; recursos candidatos, sin aprobación humana automática.

Respaldo: .phase-backups/NaturalFinishBefore_20261130_01/Manifest.json. BeforeSources.json guarda hashes de partida. Paquetes, shaders originales, datos físicos del río y recursos anteriores intactos. Se conservan las builds anteriores, incluida03;02 continúa siendo el intento parcial documentado de la entrega anterior.

## Cómo probar y pendientes

Ejecutar Builds/Windows/${build}/Edrath.exe, campaña/Continuar y Atlas para visitar los cuatro accesos. D2 permite comparar orilla y corriente de cerca. En Unity: VeldrathReference y raíz VeldrathNaturalFinish_v001; jugar desde Boot por campaña normal. [Galería actual](Gallery.html).

Pendientes: aceptación artística humana, exploración libre desde otros ángulos y rendimiento en equipos objetivo. Se mantiene la referencia de escala1280×720. En RiverShore del ejecutable, una planta en primer plano tapa parte inferior del protagonista; algunos laterales también contienen árboles/geometría cercana. Las pruebas no certifican ausencia de oclusión y no se cambió la cámara para ocultarla. No se implementaron aún las otras propuestas de relieve general, composición adicional de árboles o nuevas recompensas. Fase 9 permanece abierta.
`);
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(statePath);state.phase9NaturalFinishTask={authority:'Kevin: dale empieza, three recommended priorities: ground, river and structure integration',dateLocal:'2026-11-30',updatedUtc:new Date().toISOString(),phase:9,phaseClosed:false,humanArtApproved:false,status:'Three natural environment priorities integrated and technically verified; human art acceptance pending',report:doc+'/ImplementationReport.md',gallery:doc+'/Gallery.html',build:'Builds/Windows/'+build+'/Edrath.exe',backup:'.phase-backups/NaturalFinishBefore_20261130_01/Manifest.json',tests:{regressionEdit:48,edit:+e.result.passed,play:+p.result.passed,native:n.result.passed},pending:['Human artistic acceptance','Free exploration and occlusion review','Target hardware performance']};fs.writeFileSync(path.join(root,statePath),JSON.stringify(state,null,2)+'\n');
fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'),`\n\n## 2026-11-30 — Acabado natural integrado\n\nAutorización Kevin: empezar suelo, río y estructuras. Skills unity-3d-level (terrain, modular-kit y splines/decoración), unity-debug (harness-trust), art-asset-registry. Copias propias de suelos conservan máscaras; agua visual ajustada a terreno sin mover cauce físico/puentes; ${authored.rubble} piedras de bajo poligonaje y ${authored.plants} plantas 2D por lotes; ${authored.settled} props asentados. Borrador fuera de tierra rechazado antes de guardar escena y conservado. Resultados actuales: ${e.result.passed} EditMode, ${p.result.passed} PlayMode, ${n.result.passed} comprobaciones nativas; pausa/reanudación del agua por imágenes de pose fija. Informe ${doc}/ImplementationReport.md. Sin nuevas dependencias ni APIs/créditos; originales conservados, cámara y controles intactos; aceptación humana pendiente y Fase 9 abierta.\n`);
console.log(JSON.stringify({report:doc+'/ImplementationReport.md',gallery:doc+'/Gallery.html',build,edit:e.result.passed,play:p.result.passed,native:n.result.passed}));
