'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
const root='ArtDirection/candidates/CharacterMotionPolish_v005',doc='Docs/CharacterPolish/CharacterMotionPolish_v005_20261203',review='ArtDirection/review/CharacterMotionPolish_v005';
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const edit=read(root+'/Evidence/focused-08/NativeResult.json'),play=read(root+'/Evidence/play-04/NativeResult.json'),build=read(root+'/Processes/edrath-f9-cumulative-20261203-04/NativeResult.json'),native=read(root+'/Processes/player-motion-polish-native-01/NativeResult.json');
for(const r of [edit,play,build,native])assert(r.success&&r.fresh&&r.nativeExitCode===0);assert.equal(+edit.result.passed,16);assert.equal(+play.result.passed,15);
const gate=read(root+'/BuildGate.json');for(const f of gate.sources)assert.equal(sha(f.path),f.sha256,'Source changed after verification: '+f.path);
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
const transient=new Set(['Assets/Resources/PerformanceTestRunInfo.json','Assets/Resources/PerformanceTestRunInfo.json.meta','Assets/Resources/PerformanceTestRunSettings.json','Assets/Resources/PerformanceTestRunSettings.json.meta']);
const currentFiles=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!p.startsWith('Assets/InitTestScene')&&!transient.has(p));assert.deepEqual(currentFiles.sort(),gate.sources.map(f=>f.path).sort(),'Source files added/removed after validation');
const previous=read(root+'/PreviousBuild.json');assert.equal(sha(previous.path),previous.sha256);
const art=read(root+'/StaticReview.json'),gallery=read(review+'/GalleryCheck.json'),registry=read(root+'/RegistryCheck.json');assert(gallery.passed&&registry.passed);
const campaignDirs=fs.readdirSync(root+'/Evidence').filter(n=>n.startsWith('Campaign-'));const campaign=campaignDirs.filter(n=>fs.existsSync(root+'/Evidence/'+n+'/Summary.json')&&read(root+'/Evidence/'+n+'/Summary.json').combinations===3072).sort().at(-1);assert(campaign);
const capture=read(root+'/Evidence/'+campaign+'/Summary.json');assert.equal(capture.captures,768);assert(capture.oneTexelNegativeControl&&capture.maximumGripErrorTexels<.05);
assert(fs.statSync(root+'/Evidence/'+campaign+'/Summary.json').mtimeMs>=Date.parse(play.startedUtc),'Campaign summary must belong to the final run');
const timeline=campaignDirs.map(n=>root+'/Evidence/'+n+'/MotionTimeline.csv').filter(fs.existsSync).sort().at(-1);assert(timeline);
const lines=fs.readFileSync(timeline,'utf8').trim().split(/\r?\n/),data=lines.slice(1).map(l=>l.split(','));assert.equal(data.length,300);
assert(fs.statSync(timeline).mtimeMs>=Date.parse(play.startedUtc),'Motion trace must belong to the final run');
let transitions=0;for(let i=1;i<data.length;i++)if(data[i][1]!==data[i-1][1]){transitions++;assert(+data[i][5]<=+data[i][4]+.0001);}assert(transitions>=5);
const baselineManifest=read('.phase-backups/CharacterMotionPolishBefore_20261203_01/Manifest.json');for(const f of baselineManifest)assert.equal(sha(f.backup),f.sha256.toLowerCase());
const bridge=read('.phase-backups/CharacterMotionPolishBefore_20261203_01/BridgeManifest.json');assert.equal(sha(bridge.backup),bridge.sha256.toLowerCase());
const files=read(root+'/Applied.json').files.concat(bridge.path);
const summary={dateLocal:'2026-12-03',updatedUtc:new Date().toISOString(),phase:9,phaseClosed:false,humanArtApproved:false,status:'Six character motion refinements integrated and technically verified; human naturalness review pending',edit:16,play:15,nativePassed:native.result.passed,nativeFailed:native.result.failed,runtimeErrors:native.result.runtimeErrors,build:build.result.output,buildErrors:build.result.errors,buildWarnings:build.result.warnings,poseCases:3072,campaignPoseCaptures:768,clothingCases:512,clothingContactSheetsBefore:64,clothingContactSheetsAfter:64,sourceFramesUnchanged:128,oldHandSideCrossings:art.oldHandSideCrossings,poseTransitionsImproved:246,poseTransitionsMeasured:384,motorTraceSteps:300,motorTraceTransitions:transitions,maximumGripErrorTexels:capture.maximumGripErrorTexels,previousBuildPreserved:true,files,registry,limits:['Human art acceptance pending','No foot-lock or centimetre foot-slide certification','No new body drawings; existing pixel-art poses retained','Offscreen renders and virtual input; no physical controller or presented-FPS certification']};
summary.currentRevisionTested=true;summary.integrationVerified=true;
fs.mkdirSync(doc,{recursive:true});fs.writeFileSync(doc+'/Verification.json',JSON.stringify(summary,null,2)+'\n',{flag:'wx'});
const report=`# Protagonista: continuidad, ropa, pisadas y armas v005

Fecha local: 3 de diciembre de 2026. Trabajo autorizado por «dale empeza y cuando termines segui con los otros»: seis mejoras propuestas del protagonista, integradas en Fase 9 acumulativa. Fase 9 permanece abierta y la aceptación artística de Fase 2 se conserva pendiente.

## Qué quedó implementado

| Área | Cambio y alcance real |
|---|---|
| Brazos y hombros | Los hombros siguen las referencias anatómicas registradas, sin reasignarse según el lado al que se balancea cada mano. El criterio anterior cambia de lado ${art.oldHandSideCrossings} veces en los ciclos actuales; se verificó también una mano cruzando el torso como control negativo. |
| Ropa | Mangas, guantes y hombreras usan el mismo hombro anatómico. Las mangas siguen además la piel conectada del brazo doblado, preservando ambas palmas, el límite de cabeza y la silueta original; no dibujan un brazo recto sobre el existente. Se conservan piezas, paleta y selección de prendas. |
| Pisadas | Se conserva el reloj por distancia real, la fase de zancada al detenerse y el motor existente. Se filtran correcciones posicionales que no son desplazamiento plausible, incluido un salto de posición de un metro que antes podía avanzar la zancada. No se añadió un rig ni un bloqueo de pies 3D. |
| Caminar/correr/detenerse | Al cambiar de marcha se busca una pose corporal cercana entre las ocho existentes. En marcha se limita la corrección a un cuarto de ciclo; se conserva el reloj físico independiente. La métrica de silueta mejora en **246/384** casos y no empeora en los restantes. No hay interpolación borrosa de píxeles ni espera sobre controles. |
| Armas | Balanceo leve ligado a la fase, con amplitudes distintas de bastón/hacha/estoque; la postura direccional del arco se conserva. El arma gira alrededor del agarre exacto. Las animaciones con arma dibujada en el cuerpo siguen su ruta existente. |
| Reposo | Se reutilizan las poses de respiración existentes y se acompaña cada arma con un balanceo pequeño y diferenciado. El efecto se detiene en pausa y se oculta al morir; no se mueve el actor ni la cámara. |

Los **128 dibujos de caminar/correr siguen idénticos por SHA256** a v004. Esto no es un nuevo juego de dibujos de brazos, ataques, esquiva o muerte. La mejora de brazos/ropa proviene del registro y del compositor, y la de transiciones de la elección de pose. No se rediseñan armas ni se añaden sistemas de combate.

## Baseline, incidencias y repeticiones

- baseline-01 y baseline-02: no arrancaron las pruebas; había otra ejecución de Unity usando el mismo proyecto. Salida nativa 1, sin XML fresco; **no aprobadas**. El usuario confirmó que esa instancia seguía terminando. No se la interrumpió.
- baseline-03: captura válida **1/1**, anterior a los cambios runtime; 512 combinaciones del compositor, 64 hojas. Evidencia: ${art.before}.
- focused-01: **14/14** con la primera corrección. focused-02: **15/15** tras añadir cobertura de manga doblada. Son ejecuciones intermedias, no se suman como pruebas únicas finales.
- focused-03: error de compilación CS0234 en una prueba nueva, por referenciar Cinemachine de forma tipada desde un ensamblado de pruebas que no lo referencia. Se corrigió el acceso del fixture usando el mismo patrón existente con Behaviour; no se modificó Cinemachine ni su configuración. Sin pruebas aprobadas en esa ejecución.
- focused-04: **15/15** intermedias. focused-05 no arrancó porque otra ejecución volvió a ocupar el proyecto; sin XML fresco, no aprobada. focused-06: **16/16** intermedias. focused-07: no compiló por una referencia ajena a RestPoint en DungeonInteriorPolishApply.cs, que estaba editando otra instancia; no se modificó ese archivo. Después se ajustó la referencia anatómica de los hombros de perfil y la conservación de fase tras un ataque. focused-08: **16/16** finales, salida 0 y XML fresco, ninguna omitida ni inconclusa. Incluye controles de piel conectada, hombros, transiciones, pausa/distancia, movimiento acotado de armas, regresión anatómica v004 y aislamiento del puente interactivo durante pruebas CLI. Captura final: ${art.after}, 512 combinaciones y 64 hojas.
- play-01: ejecución **abortada**, salida 3, sin XML final. Dos pruebas heredadas de prendas produjeron excepciones WaitForEndOfFrame en batchmode y hubo un aborto posterior del jugador de pruebas. Se conservan log y capturas parciales; **no se cuentan como aprobadas**. La repetición usa pruebas compatibles con lote y Camera.Render/ReadPixels para las capturas. No se alteraron esos tests heredados para declararlos aprobados.
- play-02: **fallida/no válida para la suite solicitada**, salida 2. Después de ejecutar parte del filtro, el puente FirstLamentEntranceLiveBridge consumió una solicitud de mazmorras y el XML final contiene una prueba ajena, DungeonInteriorVisualJourney, con 0 aprobadas/1 fallida. No se atribuye ese resultado a las 15 pruebas solicitadas ni se oculta. Se respaldó el puente y se añadió una guardia Application.isBatchMode: ya no registra otro TestRunner ni consume solicitudes interactivas durante CLI. La nueva prueba de aislamiento verifica esa condición; la puerta de build verifica también los nombres exactos de los casos del XML.
- play-03: **15/15** intermedias; válidas antes de los ajustes finales de perfil y retorno tras ataque. play-04: **15/15** finales, salida 0, XML fresco, cero fallos/omitidas/inconclusas, nombres dentro del filtro autorizado. Las pruebas de campaña nuevas comprueban prendas y transiciones con Camera.Render/ReadPixels sin WaitForEndOfFrame y una fase no nula controlada al volver de una acción. Las pruebas heredadas incompatibles no se declaran ejecutadas con éxito.

## Verificación final

| Comprobación | Resultado |
|---|---|
| EditMode | **16/16** en focused-08 |
| PlayMode | **15/15** en play-04 |
| Matriz de campaña | **3072** combinaciones: 128 poses × 4 armas × 6 apariencias; **768** capturas de bastón; control negativo de agarre desplazado un texel |
| Error máximo de agarre en esa matriz | ${capture.maximumGripErrorTexels.toFixed(8)} texeles, umbral <0,05 |
| Recorrido de movimiento real | 300 pasos registrados, ${transitions} cambios de marcha, pruebas de propiedad única de actor/cámara, pausa y corrección de posición |
| Reposo, pausa y muerte | Las cuatro armas presentan movimiento leve alrededor del agarre; pausa congela fase/ángulo, muerte oculta arma y mano; ver NaturalTransitionsIdleGripPauseAndDeathKeepTheRealCampaignMotor |
| Build Windows x64 | **${summary.buildErrors} errores, ${summary.buildWarnings} advertencias**, salida 0; ${summary.build} |
| Ejecutable nuevo | **${summary.nativePassed} comprobaciones aprobadas**, ${summary.nativeFailed} fallidas, ${summary.runtimeErrors} errores runtime; salida 0 |

Las dos advertencias de compilación son CS0618 preexistentes en CanonicalVeldrathGrove.cs:44 (FindObjectsSortMode y su sobrecarga FindObjectsByType). Se conservan en el archivo de mensajes de build; no se modificó ese sistema ajeno al pulido.

Los 246 casos de mejora miden ocupación de la silueta corporal antes/después en los mismos recursos; no son una medida física de deslizamiento ni una aprobación artística. Las ${summary.nativePassed} comprobaciones del ejecutable reutilizan el supervisor acumulativo de mapa/Primer Lamento/escala/NPC/audio-animación; son verificaciones runtime, no otras tantas pruebas NUnit ni una certificación exhaustiva nueva de las seis mejoras. Las afirmaciones de campaña se apoyan también en las pruebas PlayMode nuevas. Todas las ejecuciones se realizaron en segundo plano, sin traer Unity al frente.

Las pruebas del protagonista cargan Boot → MainMenu → VeldrathReference y usan al actor real. Para controlar iluminación/posición y evitar encuentros durante la matriz, crean un suelo temporal en (300,0,300); no lo guardan en ninguna escena. Las 768 capturas no equivalen a un recorrido humano por el mapa. El supervisor del ejecutable comprueba por separado su flujo acumulativo existente.

Evidencia: ${root}/Evidence, Processes y Players; [resumen técnico](Verification.json), [revisión estática](../../../${root}/StaticReview.json), [comparación animada de prendas](../../../${review}/Review.html). La página se verificó ejecutando su JS con DOM simulado: 512 estados, 1024 referencias PNG y desplazamientos de recorte válidos; no se afirma una prueba visual de navegador.

## Archivos, preservación y respaldos

Runtime: PixelMotionAvatar.cs, PixelLocomotionClock.cs y el helper PixelPoseContinuity.cs en Runtime/ArtTests; ModularCosmeticSpriteCache.cs y AccessorySpritePresentation.cs en Runtime/Character; WeaponHandSockets.cs en Runtime/Weapons. No hay un segundo motor, controlador de cámara o sistema de armas.

Pruebas nuevas: CharacterMotionPolishTests.cs y CharacterMotionPolishCaptureTests.cs (EditMode), CharacterMotionPolishJourney.cs (PlayMode, campaña real). Corrección de aislamiento del ejecutor: Scripts/Editor/FirstLamentEntranceLiveBridge.cs, guardia de lote con respaldo en BridgeManifest.json; no cambia el juego. Autor de build: CharacterMotionPolishBuild.cs; supervisores, registro, galería y verificaciones en Tools/CharacterPolish y Tools/Art/RegisterMotionPolish.py.

Respaldo de los cinco archivos runtime modificados: .phase-backups/CharacterMotionPolishBefore_20261203_01/Manifest.json, verificado por SHA256. Los archivos nuevos no sobrescriben recursos anteriores. El estado/UsageLog y el ledger tienen respaldos específicos dentro de esa carpeta. La build03 conserva el hash de su ejecutable. BuildGate.json vincula los **${gate.sources.length} archivos fuente** vigentes a las pruebas/build y se comprueba de nuevo al entregar. No se creó Git, no se borraron builds, no se instalaron paquetes ni se consumieron créditos externos. El registro artístico añade evidencia como candidato, sin aprobación humana automática.

## Cómo probar y pendientes

Ejecutar **${summary.build}**, abrir la campaña normal de Veldrath, elegir una prenda con mangas o túnica y caminar/correr en diagonales. Detenerse y volver a salir, cambiar de dirección, equipar las cuatro armas y observar el reposo. Comprobar pausa/reanudación. Para comparar exclusivamente ropa, abrir la galería, seleccionar prenda/vista y reproducir a velocidad normal o lenta.

Pendiente: valoración humana de naturalidad, estilo y legibilidad a velocidad real. No se certifica un deslizamiento máximo del pie en centímetros, un bloqueo de pies, rendimiento presentado, mando físico ni ausencia de toda imperfección en los dibujos conservados. Ninguna fase se cierra por estas pruebas.
`;
fs.writeFileSync(doc+'/Report.md',report,{flag:'wx'});
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',logPath='Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',backup='.phase-backups/CharacterMotionPolishBefore_20261203_01/Docs';fs.mkdirSync(backup,{recursive:true});
const docEntries=[];for(const p of [statePath,logPath]){const dest=backup+'/'+path.basename(p);fs.copyFileSync(p,dest,fs.constants.COPYFILE_EXCL);assert.equal(sha(p),sha(dest));docEntries.push({path:p,backup:dest,sha256:sha(dest)});}fs.writeFileSync(backup+'/Manifest.json',JSON.stringify({verified:true,entries:docEntries},null,2),{flag:'wx'});
const original=fs.readFileSync(statePath),state=JSON.parse(original.toString('utf8'));state.phase9CharacterMotionPolishTask={dateLocal:summary.dateLocal,updatedUtc:summary.updatedUtc,status:summary.status,phase:9,phaseClosed:false,humanArtApproved:false,currentRevisionTested:true,integrationVerified:true,scene:'Assets/Scenes/VeldrathReference.unity',report:doc+'/Report.md',evidence:root,gallery:review+'/Review.html',build:summary.build,tests:{edit:16,play:15,native:summary.nativePassed},pending:summary.limits};
const temp=statePath+'.motion-polish.tmp';fs.writeFileSync(temp,JSON.stringify(state,null,2)+'\n',{flag:'wx'});assert(fs.readFileSync(statePath).equals(original),'Concurrent state edit');fs.renameSync(temp,statePath);
fs.appendFileSync(logPath,`\n\n## 2026-12-03 — Seis mejoras de movimiento del protagonista v005\n\nAutorización del usuario para brazos/hombros, ropa, pisadas, transiciones, armas en marcha y reposo. Matriz, estado y maestro consultados. Skills unity-animation (estado de sprites, métricas y reloj físico), unity-debug (freshness, identidad de casos y lote), unity-cli (canalización existente, sin instalar CLI/paquetes) y art-asset-registry (evidencias QA y workflow/esquema) aplicadas. Baseline real 512 prendas/poses; 16/16 EditMode y 15/15 PlayMode finales, 3072 combinaciones, 768 capturas; build ${summary.buildErrors} errores/${summary.buildWarnings} advertencias; ${summary.nativePassed} verificaciones nuevas del ejecutable. Inicios bloqueados por otra ejecución, error del fixture, primer PlayMode abortado y segunda ejecución interceptada por una solicitud de mazmorras conservados, sin contarlos como aprobados. Puente interactivo aislado del modo CLI y verificado. 128 PNG originales conservados, sin Git ni API externa. Naturalidad humana pendiente; sin certificación física de deslizamiento ni mando. [Informe](../../CharacterPolish/CharacterMotionPolish_v005_20261203/Report.md).\n`);
const delivery={...summary,report:doc+'/Report.md',gallery:review+'/Review.html'};
fs.writeFileSync(root+'/Delivery.json',JSON.stringify(delivery,null,2));fs.writeFileSync(root+'/Progress.json',JSON.stringify(delivery,null,2));
if(fs.existsSync(doc+'/Progress.md'))fs.appendFileSync(doc+'/Progress.md',`\n\n## Verificación final completada\n\n${summary.updatedUtc}: revisión actual verificada con 16/16 EditMode, 15/15 PlayMode, build y ${summary.nativePassed} comprobaciones del ejecutable. El bloqueo anterior quedó resuelto. [Informe final y límites](Report.md). La valoración artística humana sigue pendiente.\n`);
console.log(JSON.stringify({report:doc+'/Report.md',build:summary.build,edit:16,play:15,native:summary.nativePassed,humanArtApproved:false}));
