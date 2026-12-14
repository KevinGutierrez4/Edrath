const fs=require('fs'),path=require('path'),crypto=require('crypto'),{execFileSync}=require('child_process');
const base='.phase-evidence/XalkoraDungeonCompletion_20261208',run=process.argv[2],buildNo=process.argv[3];
if(!/^completion-native-\d+$/.test(run||'')||!/^\d+$/.test(buildNo||''))throw Error('Explicit verified native run and build required');
const receipt=JSON.parse(fs.readFileSync(`${base}/Native/${run}.receipt.json`)),native=receipt.result,build=JSON.parse(fs.readFileSync(`${base}/BuildResult${buildNo}.json`));
if(!receipt.success||!native.completed||native.runtimeErrors||!build.success||build.errors)throw Error('Cannot deliver an unverified candidate');
execFileSync(process.execPath,['Tools/Phase11/DungeonCompletion/Snapshot.cjs','--check'],{stdio:'inherit'});
const now=new Date().toISOString(),report=`# Xal’Kora — cuatro mazmorras integradas

Actualización: 8 diciembre2026. Estado: implementación jugable verificada; aceptación artística y balance humano pendientes. F11 continúa abierta y no se inicia F12. Prioridad del usuario: riqueza visual, sin reducir decoración por rendimiento.

## Resultado

La campaña acumulativa conserva Veldrath, Nivoria, el archipiélago, transporte, asentamientos y las colecciones3D existentes. Se añaden seis familias regionales y cuatro guardianes, doce encuentros persistentes, mecanismos diferenciados, investigación regional, recompensas y el Núcleo de Germinación. La entrada normal conserva el requisito del Núcleo de Escarcha. No se modificaron el protagonista, cámara, motor, controles ni GDD.

| Mazmorra | Mecánica y contenido |
|---|---|
| Sendero de las Mandíbulas | Cebo consumible, plantas con ventanas de apertura y mordida real, barreras de raíces retráctiles, Devorarramas con segunda fase y embestida de raíces. |
| Colmenar de Cristal Verde | Tres depósitos rompibles con ataques reales, conductos orientables, veneno por orientación incorrecta, reformación sin bloqueo permanente y Matriarca Prismática con caparazón cambiante. |
| Jardines del Sueño Podrido | Comparación de huellas físicas y visiones, tres alternativas por estación, errores sin progreso falso, Oráculo Esporal y ecos ilusorios. |
| Templo de la Carne Verde | Requiere los tres guardianes anteriores; tres sellos protegidos y crecimiento retráctil, Madre de las Esporas en dos fases y recompensa única. |

Las seis familias son Cazador de Lianas, Insecto de Ácido, Sacerdote de Esporas, Mímico Vegetal, Quimera de la Jungla y Heraldo Micótico. Utilizan EnemyActor/Brain/Attack, daño, estados y VFX3D existentes. Cada guardián ejecuta una habilidad de segunda fase real. No son enemigos abatidos mediante asignación artificial de vida.

## Arte e integración

Diez hojas propias de64 poses, una corrección de la Madre y un icono de Núcleo: doce generaciones imagegen, originales y procedencia conservados. El runtime utiliza640 poses de diez hojas activas; la Madre original se conserva. Medidas de pies y altura por fotograma, Point y transparencia recortada; no se sustituyó el protagonista por un rig3D. Los contactos con bordes de celda siguen requiriendo valoración humana.

Mecanismos volumétricos, partículas de malla, corteza/resina/micelio/piedra con materiales regionales y recorte de elementos que ocultan al jugador. Las propiedades PBR de los modelos se conservan mediante una derivación local de URP17.5 Lit; licencia Unity Companion archivada. No se modificaron paquetes ni se instalaron dependencias. No se hicieron llamadas nuevas a Tripo ni se gastaron créditos de Tripo.

Se preservan los modelos monumentales, fachadas, suelos y techos físicos existentes. El NavMesh interior toma caminos y claros, sin atajos por el suelo de respaldo que atravesaban el techo sólido. Los depósitos de ácido tienen su volumen representado en navegación; la rotura correcta desactiva su colisión. Un depósito intacto se rodea para interactuar a distancia válida.

## Progreso y guardado

Estado escalar aditivo compatible con partidas anteriores:12 encuentros, orientaciones de ácido, pistas físicas/oníricas, misión y secretos. Desactivar un enemigo no cuenta como victoria. Pausa/menús/muerte suspenden combate regional. Recompensas con identificadores únicos; la bolsa llena conserva el Núcleo y su experiencia pendientes. Descanso, regreso al menú y Continuar reutilizan los servicios de campaña.

La ruta obligatoria concede24.500XP: encuentros8.700, mecanismos5.700, guardianes9.000 y núcleo1.100. Desde el umbral de nivel20(19.000XP) alcanza naturalmente nivel30(43.500XP), sin conceder niveles al entrar. La investigación opcional suma400XP; hay cuatro relicarios opcionales. Balance de dificultad y duración requieren prueba humana.

«La aldea sin sombras» reutiliza una misión nombrada por el GDD: residente anónimo del puerto, tres pares de pistas y entrega única. Su ubicación es una decisión editable de producción; no introduce una revelación narrativa ni un personaje nuevo con nombre canónico.

## Verificación y evidencia

| Verificación | Resultado |
|---|---|
| EditMode regional |15/15 aprobadas, segunda ejecución fresca. |
| PlayMode regional |7/8 en la ejecución general; el fixture lineal mezclado con archipiélago se corrigió y pasó1/1 en repetición independiente: ocho casos distintos aprobados, sin ocultar el primer fallo. |
| Recorrido nativo final |${native.checks} comprobaciones, código${receipt.code}, ${native.runtimeErrors} errores de ejecución. ${native.weaponActivations} activaciones reales de arma; ${native.ultimateExecutions} ultimates observadas. |
| Guardado |Doce grupos y cuatro guardianes conservados al Continuar; núcleo único y misión entregada sin duplicar recompensa. XP final${native.experience}, nivel${native.level}. |
| Acceso directo de revisión |27 comprobaciones de arranque aislado aprobadas,0 errores. Reasignación de input verificada técnicamente; ratón/mando humanos no certificados por esta prueba. |
| Compilación ${buildNo} |${build.errors} errores, ${build.warnings} advertencias previas; ${(build.bytes/1073741824).toFixed(2)}GiB. Un mismo directorio candidato iterado, no una build conservada nueva por cada iteración. |
| Inventario general |63/64; fallo en icono armor.nivoria de la integración paralelaF10. No se alteró F10. El icono F11 tiene su prueba aprobada. |

El recorrido usa desplazamiento real del motor y rutas NavMesh para mecanismos, descansos, botines y salidas; combate real del bastón, veneno, antídoto, mordida, mecanismos y fases. Los prerrequisitosF7/F10, nivel20 inicial, consumibles, posicionamientos exteriores, sondas de peligro y colocación inicial frente a cada arena de jefe son fixtures aislados, declarados expresamente. No certifica haber jugado F7/F10 completos ni cada arma del protagonista. Los cuatro relicarios opcionales están implementados, pero no se recogieron todos en este recorrido de aceptación. Los encuentros de F11 no se regalan.

Historial conservado: native01 falló en una ventana temporal; native02 pasó222 comprobaciones pero posicionaba los desplazamientos; native03/04 detectaron un atajo que atravesaba ContinuousOrganicCaveVault; native05 corrigió una aproximación fuera de la curva; native06 llegó a104 comprobaciones y detectó el depósito de ácido ausente en navegación. Native07 llegó a140 y el conductor no pudo seleccionar una meta dentro del centro ya ocupado por el depósito: se ajustó la selección a la distancia de interacción real, conservando colisión y desplazamiento físico. Native08 llegó a115: la prueba intentaba reequipar el bastón ya equipado durante una reacción a un golpe; ahora comprueba el arma actual y espera recuperación si hace falta cambiarla. Las ejecuciones fallidas no cuentan como aprobadas. Los registros completos están en Runs/ y Native/.

Las capturas son renders reales de cámara. Algunas imágenes de ultimate encuadran mal al jefe y NO demuestran calidad visual del efecto; los eventos sí prueban su ejecución. Los renders de cámara no incluyen el Canvas superpuesto, por lo que la vinculación técnica del HUD no equivale a aprobación visual del HUD. No hay aceptación artística humana ni certificación de FPS.

## Cómo probar

Ejecutable acumulativo: [Edrath.exe](../../Builds/Windows/edrath-f11-archipelago-cumulative-20261208-03/Edrath.exe). Inicio normal: campaña habitual. El acceso regional exige el progreso previo legítimo.

Revisión directa: Ver-Xalkora.cmd junto al ejecutable abre una partida aislada nueva, nivel20 con prerrequisitos previos y consumibles. Los guardianes de Xal’Kora siguen vivos y deben superarse. No modifica la partida habitual. Galería: [Gallery.html](Gallery.html).

## Alcance y pendientes

Se aplicaron unity-game-ai, unity-combat, unity-interaction, game-designer, imagegen, unity-cli, unity-debug, art-asset-registry y ui/ ui-ugui. unity-2d-sprites se consultó para evaluar metadata; no se alteró slicing del importador. Sin Git, instalaciones ni trabajo de F12.

Respaldos concretos: Before/ y BeforeManifest.json. Archivos modificados y SHA256: SourceSnapshot.json; las revisiones anteriores se conservan. El snapshot cubre240 archivosF11 y la adición puntual al catálogo/icono compartido. La lista completa incluye archivos sin cambios para fijar la versión probada.

Pendiente de cierre: revisión humana del arte, siluetas y animaciones direccionales; dificultad/duración con un jugador; evaluación del HUD en ventana real; regresión completa de armas y partidas reales variadas. El fallo de iconoF10 permanece separado. No se declara el juego terminado ni la fase cerrada automáticamente.
`;
fs.writeFileSync(base+'/ImplementationReport.md',report);
fs.writeFileSync(base+'/Progress.md',`# Xal’Kora — estado de entrega\n\n${now}. Recorrido final ${run}: ${native.checks} comprobaciones, cero errores. Build${buildNo}: cero errores. [Informe](ImplementationReport.md) · [Galería](Gallery.html). F11 abierta, aceptación humana y balance pendientes. Fallos anteriores conservados.\n`);
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',raw=fs.readFileSync(statePath,'utf8'),state=JSON.parse(raw);
state.phase11DungeonCompletion20261208={...state.phase11DungeonCompletion20261208,updatedUtc:now,status:'Four dungeons implemented and real-motor/combat progression verified; human art and balance acceptance pending',phaseClosed:false,humanArtApproved:false,report:base+'/ImplementationReport.md',gallery:base+'/Gallery.html',nativeRun:run,build:build.path,tests:{edit:15,playDistinct:8,playFullRun:'7/8; failed fixture corrected and targeted rerun1/1',native:native.checks,runtimeErrors:0,weaponActivations:native.weaponActivations,ultimates:native.ultimateExecutions,inventoryRegression:'63/64: existing armor.nivoria icon missing'},pending:['Human art/animation and HUD acceptance','Human difficulty/duration balance','Wider real-save and all-player-weapon regression','Independent F10 inventory icon issue'],scope:'F11 only; no F12, no Git; preserve concurrent F10 work'};
if(fs.readFileSync(statePath,'utf8')!==raw)throw Error('Concurrent state edit; retry with fresh data');fs.writeFileSync(statePath,JSON.stringify(state,null,2)+'\n');
fs.appendFileSync('Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',`\n\n## 8 diciembre2026 — F11: verificación final de las cuatro mazmorras\nSkills: unity-game-ai, unity-combat, unity-interaction, game-designer, imagegen, unity-cli, unity-debug, art-asset-registry y ui/ui-ugui (adaptador del BossHUD existente). unity-2d-sprites consultada; metadata propia Sprite.Create. Doce generaciones imagegen: diez hojas, corrección Madre e icono. Tripo: cero llamadas nuevas. Edit15/15; Play7/8+repetición1/1; native ${native.checks} comprobaciones, ${native.ultimateExecutions} ultimates, cero errores. Inventario general63/64 (icono armor.nivoria, F10 ajena). Build${buildNo}:0 errores/2 advertencias. Fallos01/03/04/05/06 retenidos; sin aprobación artística, Git, paquetes nuevos ni F12. Informe: ${base}/ImplementationReport.md.\n`);
fs.appendFileSync('Docs/Phase11/Progress.md',`\n\n## Cuatro mazmorras — 8 diciembre2026\nContenido regional, enemigos propios, guardianes, mecanismos y Núcleo integrados. Native ${native.checks} comprobaciones, cero errores; Edit15/15 y ocho casos Play distintos aprobados con un fixture corregido. [Informe actual](../../${base}/ImplementationReport.md). Build acumulativa20261208-03. F11 sigue abierta hasta revisión artística/balance humano. Se conserva el historial y la entrega anterior.\n`);
console.log(JSON.stringify({report:base+'/ImplementationReport.md',run,checks:native.checks,status:'Reporting complete; integrity, checklist and build launch helpers still require finalization'}));
