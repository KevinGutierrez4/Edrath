'use strict';
const fs=require('fs'),path=require('path'),assert=require('assert/strict'),crypto=require('crypto');
process.chdir(path.resolve(__dirname,'../..'));
const root='ArtDirection/candidates/CharacterLocomotion_v004_MouseReview',doc='Docs/CharacterPolish/CharacterMouseReview_20261203';
const read=p=>JSON.parse(fs.readFileSync(p,'utf8')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const edit=read(root+'/Evidence/edit-01/NativeResult.json'),play=read(root+'/Evidence/play-01/NativeResult.json'),build=read(root+'/Processes/edrath-f9-cumulative-20261203-03/NativeResult.json'),native=read(root+'/Processes/player-mouse-review-native-01/NativeResult.json');
for(const r of [edit,play,build,native])assert(r.success&&r.fresh&&r.nativeExitCode===0);
assert.equal(+edit.result.passed,9);assert.equal(+play.result.passed,14);assert.equal(native.result.failed,0);assert.equal(native.result.runtimeErrors,0);
const gate=read(root+'/BuildGate.json');for(const f of gate.sources)assert.equal(sha(f.path),f.sha256,'Source changed after tests/build: '+f.path);
const preservation=read(root+'/Preservation.json');assert(preservation.passed);
const retained=read(root+'/PreviousBuild.json');assert.equal(sha(retained.path),retained.sha256);
const campaign=fs.readdirSync(root+'/Evidence').filter(p=>p.startsWith('Campaign-')&&fs.existsSync(root+'/Evidence/'+p+'/Summary.json')).sort().at(-1),capture=read(root+'/Evidence/'+campaign+'/Summary.json');
assert.equal(capture.combinations,1024);assert.equal(capture.captures,256);assert(capture.maximumGripErrorTexels<.05&&capture.oneTexelNegativeControl);
const summary={dateLocal:'2026-12-03',updatedUtc:new Date().toISOString(),phase:9,phaseClosed:false,humanArtApproved:false,status:'User video deformation corrections integrated and technically verified; visual acceptance pending',changedTextures:2,waistRegistrations:128,edit:9,play:14,combinations:1024,captures:256,maximumGripErrorTexels:capture.maximumGripErrorTexels,build:build.result.output,buildErrors:build.result.errors,buildWarnings:build.result.warnings,nativePassed:native.result.passed,nativeFailed:native.result.failed,runtimeErrors:native.result.runtimeErrors,previousBuildPreserved:true,registryScope:'V4 and current affected live assets only; historical global ledger not certified',preservation};
fs.mkdirSync(doc,{recursive:true});fs.writeFileSync(doc+'/Verification.json',JSON.stringify(summary,null,2)+'\n',{flag:'wx'});
const report=`# Corrección de deformaciones del protagonista señaladas en video

3 de diciembre de 2026. Fase 9 acumulativa abierta; estado de Fase 2 conservado; Fase 10 sin iniciar. Corrección técnica integrada, aceptación artística humana pendiente.

## Resultado

Se conserva el movimiento nuevo solicitado por el usuario. Se corrigieron dos máscaras de cabeza y los anclajes de cintura/torso de las 128 poses nuevas, sin sustituir el motor 3D/billboard, ocho direcciones, controles o cámara. Integrado en el protagonista real de Boot → MainMenu → VeldrathReference y en la build acumulativa **${summary.build}**. Los sonidos R02 aprobados permanecen; este trabajo no modifica audio ni rediseña ataques.

## Qué se examinó del video

Archivo local: Edrath · animaciones del protagonista - Google Chrome 2026-12-03 09-25-20.mp4. Duración 33,5335 s; 1920×1140; 29,970 fps; 1005 fotogramas. Se decodificaron 34 muestras visuales, una por segundo entre 0 y 33 s, mediante Blender portátil ya instalado, y se inspeccionó la secuencia de miniaturas y los sprites fuente. **No se escuchó el audio ni se afirma una visualización continua de los 1005 fotogramas.** SHA256 y metadatos en [VideoMetadata.json](../../../ArtDirection/review/CharacterLocomotion_MouseReview_20261203_01/VideoMetadata.json).

El cursor señala torso/brazos en la columna nueva al caminar aproximadamente en 0–9 s, y después la espalda de la columna anterior al correr en 20–26 s. Se pidió aclaración y el usuario confirmó «Corregir deformaciones del nuevo», por lo que no se restauró la locomoción antigua. [Secuencia temporal](../../../ArtDirection/review/CharacterLocomotion_MouseReview_20261203_01/Timeline.png).

## Defectos y correcciones

1. **Cabeza duplicada parcialmente:** en Walk_FrontRight_5 y Walk_BackRight_2, el compositor confundía componentes de piel de la cara generada con miembros delante del rostro aprobado. Se unificaron los componentes válidos de la cara para excluirlos de la máscara de primer plano. Los restos de piel sobre la cabeza pasan de 88/20 píxeles a cero. Sólo cambian 93/33 píxeles respectivamente, todos en la región superior; las otras 126 texturas quedan idénticas.
2. **Ropa/cintura fuera de registro:** el anclaje fijo (80,72) no seguía el cinturón de las poses nuevas, especialmente las posteriores al correr. Se mide el cinturón real de cada pose con soporte cromático de la prenda y se actualizan Waist/Torso en las 128 filas correspondientes. Todas las medidas fueron válidas, sin usar fallback. Se conservan manos, hombros, cuello y posición anatómica de cabeza.

Un primer ensayo de selección del componente de piel superior arregló el caso señalado pero produjo cuatro regresiones FrontLeft por las separaciones del contorno de ojos. Se descartó **antes de importar** y se sustituyó por la unión de componentes válidos. No fue una prueba Unity aprobada. La comparación estática final verifica exclusivamente los dos cambios de textura previstos.

## Ejecuciones reales

| Ejecución | Resultado | Evidencia |
|---|---|---|
| Importación import-01 | Falló: Unity abierto bloqueaba el proyecto; no se importó la corrección | ${root}/Evidence/import-01 |
| Importación import-02, tras guardar/cerrar Unity por el usuario | Correcta, 2 texturas y 128 registros | ${root}/Evidence/import-02 y ImportResult.json |
| EditMode edit-01 | **9/9**, cero fallos/omitidas; salida nativa 0 | ${root}/Evidence/edit-01/results.xml |
| PlayMode play-01 | **14/14**, cero fallos/omitidas; salida nativa 0 | ${root}/Evidence/play-01/results.xml |
| Compilación Windows x64 20261203-03 | Correcta, **${summary.buildErrors} errores, ${summary.buildWarnings} advertencias**; salida 0 | ${root}/Processes/edrath-f9-cumulative-20261203-03/NativeResult.json |
| Ejecutable de esta nueva build | **${summary.nativePassed} comprobaciones aprobadas**, ${summary.nativeFailed} fallidas, ${summary.runtimeErrors} errores runtime; salida 0 | ${root}/Processes/player-mouse-review-native-01/NativeResult.json |

EditMode comprueba referencias de clips, lienzo/alpha, cabeza anatómica, ropa/manos, continuidad/pausa y dos regresiones nuevas contra los fotogramas defectuosos reales de v003. PlayMode reutiliza pruebas de opciones del personaje, agarres y aceptación de las cuatro armas (básicos, fuertes, especiales, defensa, parada, esquiva, interrupción y enfriamiento), además de una prueba que carga el protagonista real en campaña.

La prueba de campaña ejercita 100 pasos de motor/continuidad y pausa, y renderiza **1024 combinaciones** (128 poses × 4 armas × 2 prendas), con **256 capturas** de bastón y las dos prendas. Error máximo de agarre ${capture.maximumGripErrorTexels.toFixed(8)} texeles (<0,05), con control negativo de desplazamiento de un texel. Las capturas se toman en un suelo temporal de prueba, sin guardarlo en la escena. Son comprobaciones y capturas offscreen; no certifican por sí mismas la naturalidad a velocidad real. [Resumen de campaña](../../../${root}/Evidence/${campaign}/Summary.json).

El ejecutable se verifica de nuevo sobre 03, sin reutilizar los resultados nativos de 02. Utiliza el supervisor acumulativo existente (mapa, Primer Lamento, escala, cuello de NPC y audio/animación); su número de comprobaciones no equivale a igual número de pruebas NUnit. Resultados y límites del supervisor se conservan en su result.json y Player.log. Ninguna ventana se lleva al frente.

## Archivos y respaldo

Recursos activos: dos PNG de MotionFrames (Walk_FrontRight_5, Walk_BackRight_2), Resources/ModularAppearanceLibrary.asset y Art/ModularAppearance_v001/parts.json. Los 128 .meta, WeaponGripLibrary, otras 126 texturas, 576 filas ajenas de apariencia y las piezas modulares conservan su contenido. Los 260 archivos del respaldo de recursos se verificaron por SHA256; la build anterior 02 conserva el hash de su ejecutable. [Preservación](../../../${root}/Preservation.json).

Código/herramientas: ActionHeadPixels.cjs y PrepareLocomotionV3.cjs (máscara y medición); CharacterMouseReviewTasks.cs (importación explícita); CharacterLocomotionV3Tests.cs y CharacterMouseReviewTests.cs; CharacterLocomotionV3Journey.cs cambia sólo la ruta de evidencia. Supervisores de importación/pruebas/build/player y autoría BuildMouseReview reutilizan la canalización acumulativa existente. Scripts de decodificación, comparación, registro y verificación están en Tools/CharacterPolish y Tools/Art. Lista exacta de recursos activos cambiados en Preservation.json; fuentes sometidas a pruebas y build en BuildGate.json.

Respaldos: .phase-backups/CharacterMouseReviewBefore_20261203_01 (herramientas/pruebas/ledger), CharacterMouseReviewAssetsBefore_20261203_01 (260 recursos) y CharacterMouseReviewDocsBefore_20261203_01 (estado y uso de herramientas). Cada uno tiene manifiesto con hashes. No se creó repositorio Git, no se instalaron dependencias ni se generaron imágenes con servicios externos. El registro artístico conserva el estado candidato; su verificación cubre V4, recursos activos afectados y evidencia nueva, no certifica todo el histórico global.

## Cómo revisar y límites

Abrir **${summary.build}**, entrar en la campaña normal y caminar/correr, especialmente en diagonal frontal derecha y posterior derecha, con ropa predeterminada y modular. Comparar la unión de cabeza/cuello y la posición del cinturón mientras cambia la zancada. Equipar el bastón y después las otras armas. [Comparación sincronizada](../../../${root}/Preview.html) permite detenerse en el mismo fotograma de ambas versiones y ver también capturas reales de la campaña.

Pendiente: aprobación humana de naturalidad, silueta y ropa en movimiento a velocidad real. La corrección conserva las poses v003; no representa una nueva animación de ataque, esquiva o muerte, ni afirma arreglar toda posible imperfección artística. Fase 9 sigue abierta; Fase 2 conserva su aceptación visual pendiente.
`;
fs.writeFileSync(doc+'/Report.md',report,{flag:'wx'});
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',logPath='Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',backup='.phase-backups/CharacterMouseReviewDocsBefore_20261203_01';
fs.mkdirSync(backup,{recursive:true});const entries=[];for(const p of [statePath,logPath]){const target=backup+'/'+path.basename(p);fs.copyFileSync(p,target,fs.constants.COPYFILE_EXCL);assert.equal(sha(target),sha(p));entries.push({path:p,backup:target,sha256:sha(target),bytes:fs.statSync(target).size});}
fs.writeFileSync(backup+'/Manifest.json',JSON.stringify({utc:summary.updatedUtc,verified:true,entries},null,2),{flag:'wx'});
const original=fs.readFileSync(statePath),state=JSON.parse(original.toString('utf8'));state.phase9CharacterMouseReviewTask={dateLocal:summary.dateLocal,updatedUtc:summary.updatedUtc,status:summary.status,phase:9,phaseClosed:false,humanArtApproved:false,scene:'Assets/Scenes/VeldrathReference.unity',report:doc+'/Report.md',evidence:root,gallery:root+'/Preview.html',build:summary.build,tests:{edit:9,play:14,native:summary.nativePassed},pending:['Human review of corrected head and modular waist in motion','Phase 2 visual acceptance remains open']};
if(state.phase9CharacterLocomotionV3Task)state.phase9CharacterLocomotionV3Task.correctionSupersededBy='phase9CharacterMouseReviewTask';
const next=statePath+'.mouse-review.tmp';fs.writeFileSync(next,JSON.stringify(state,null,2)+'\n',{flag:'wx'});assert(fs.readFileSync(statePath).equals(original),'Concurrent state edit');fs.renameSync(next,statePath);
fs.appendFileSync(logPath,`\n\n## 2026-12-03 — Correcciones del video del protagonista\n\nUsuario confirmó corregir deformaciones del movimiento nuevo. Maestro, estado y matriz consultados. Skills unity-animation, unity-debug, unity-2d-sprites, codex-visual y art-asset-registry: revisión anatómica, registro de sprites existentes, importación y capturas reales; sin generar arte externo. Blender portátil existente decodificó 34 muestras de un video de 33,53 s; audio no examinado. Dos máscaras de cabeza y 128 anclajes de cintura corregidos. Importación inicial bloqueada por Unity abierto; repetición correcta tras cierre por el usuario. 9/9 EditMode, 14/14 PlayMode; 1024 combinaciones, 256 capturas; build ${summary.buildErrors} errores/${summary.buildWarnings} advertencias y ${summary.nativePassed} comprobaciones nativas nuevas aprobadas. Evidencia y respaldos conservados, sin Git ni paquetes nuevos. Aceptación artística humana pendiente. [Informe](../../CharacterPolish/CharacterMouseReview_20261203/Report.md).\n`);
fs.writeFileSync(root+'/Progress.json',JSON.stringify({...summary,report:doc+'/Report.md',preview:root+'/Preview.html',pending:['Human visual review']},null,2)+'\n');
console.log(JSON.stringify({report:doc+'/Report.md',build:summary.build,edit:9,play:14,native:summary.nativePassed,humanArtApproved:false}));
