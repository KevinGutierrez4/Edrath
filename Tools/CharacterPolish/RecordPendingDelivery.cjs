// Records current, executed results without claiming a built executable or overwriting
// the shared roadmap/usage log while the UI instance still owns those files.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),rel='Docs/CharacterPolish/20261202_01',folder=path.join(root,rel);
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''));
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const processResult=id=>read(rel+'/Processes/'+id+'/NativeResult.json');
const selected=['character-ui-refresh-edit-02','character-polish-play-03','character-npc-campaign-final-01'];
const tests=selected.map(processResult);
for(const test of tests)if(!test.success||!test.fresh||test.nativeExitCode!==0)throw Error('Executed successful evidence required: '+test.id);
const audio=read(rel+'/AudioManifest.json');
for(const file of audio.files)if(sha(file.path)!==file.sha256)throw Error('Original sound changed: '+file.path);
const original=read('.phase-backups/CharacterPolishBefore_20261202_01/Manifest.json');
const modified=original.filter(f=>f.path.startsWith('Assets/')&&sha(f.path)!==f.sha256).map(f=>f.path);
const addedRuntime=['Assets/Game/Scripts/Runtime/Weapons/GameAudioBank.cs','Assets/Game/Scripts/Runtime/Weapons/NpcConversationAudio.cs','Assets/Game/Scripts/Phase4/Runtime/EnemySoundFeedback.cs'];
const failures=[
 {id:'character-grip-baseline-01',where:'Docs/Phase9/RouteContinuity_20261201_01/Processes',result:'Editor exited 1 before tests; no fresh XML. No cause inferred beyond the log.'},
 {id:'character-polish-edit-01',result:'2 passed / 1 failed: lossy importer changed zero-ended waveform boundary.'},
 {id:'character-polish-edit-02',result:'10 passed / 1 failed: boundary remained outside relaxed tolerance; tolerance relaxation abandoned, new bank imported losslessly.'},
 {id:'character-polish-edit-03',result:'No tests: missing Core/Phase6 namespace imports in new campaign test; corrected.'},
 {id:'character-polish-play-01',result:'11 passed / 15 failed: 12 F4 cases paused by unfocused fixture, two legacy GameView cases unsupported in batch, and explorer voice started before its panel activation.'},
 {id:'character-polish-play-02',result:'No tests: missing System.IO import in fixture diagnostics; corrected.'},
 {id:'audio-pcm-01',result:'143 clips configured and verified by Editor receipt; supervisor lacked quit flag, own completed process explicitly stopped; native exit nonzero is retained, not counted as a passed run.'},
 {id:'edrath-f9-cumulative-20261202-01',result:'Build supervisor stopped at low-space guard (592691200 bytes observed); no verified executable.'},
 {id:'edrath-f9-cumulative-20261202-02',result:'Build rejected changed EdrathOptionsView.cs after test fingerprint; no verified executable.'},
 {id:'character-ui-refresh-edit-01',result:'Editor exited before tests because the UI instance was using this project; no fresh XML.'}
];
const continuation={dateLocal:'2026-12-02',status:'Implemented in F9 cumulative project; verified feature snapshot; final UI recheck/build waiting for other UI instance to release Unity and source editing.',
 cumulativeScene:'Assets/Scenes/VeldrathReference.unity',normalEntry:'Boot -> normal campaign',
 tests:tests.map(t=>({id:t.id,passed:+t.result.passed,failed:+t.result.failed})),
 note:'These are separate executions; one expanded NPC journey repeats a test from the 24-case suite. Two legacy GameView cases failed in batch and are not declared passed.',
 bank:{clips:audio.files.length,weaponVariants:39,enemyVariants:72,npcSyllables:32,channels:1,sampleRate:44100,compression:'PCM',thirdPartyServicesUsed:false,creditsSpent:0},
 modifiedRuntime:modified,newRuntime:addedRuntime,failedAttempts:failures,
 build:null,currentWorkingTreeVerified:false,featureSnapshotGate:rel+'/BuildGate.json',uiDrift:rel+'/PostGateUiChanges.json',
 pending:['Wait for explicit completion/release of other UI instance; do not launch competing Editors.',
 'Run character-ui-refresh-play-01 with CharacterOptionsJourneyTests and NpcConversationCampaignJourney; expected 3 cases.',
 'Check source differences remain only the two recorded UI files before refreshing gate. Gate --refresh-ui preserves original gate.',
 'Create a fresh cumulative build id, e.g. edrath-f9-cumulative-20261202-03, preserving earlier attempts and 2GB reserve.',
 'If build succeeds, run background standalone verification and record actual result; do not claim success in advance.',
 'Merge prepared usage/state entries only when shared files are available; preserve current fields.',
 'Human visual/listening acceptance and final mix remain pending; no phase closure or next phase.']};
fs.writeFileSync(path.join(folder,'Continuation.json'),JSON.stringify(continuation,null,2));
const rows=continuation.tests.map(t=>`| ${t.id} | ${t.passed} | ${t.failed} |`).join('\n');
const codeFiles=[...modified,...addedRuntime,
 'Assets/Game/Scripts/Phase4/Tests/PlayMode/EnemyAttackJourneyTests.cs',
 'Assets/Game/Scripts/Editor/GameSoundImportTasks.cs',
 'Assets/Tools/StudioMapIntegration/Editor/CharacterPolishBuild.cs',
 'Assets/Game/Tests/EditMode/CharacterPolishTests.cs',
 'Assets/Game/Tests/PlayMode/ConversationSoundJourneyTests.cs',
 'Assets/Game/Tests/PlayMode/CharacterGripVisualJourneyTests.cs',
 'Assets/Game/Scripts/Phase7/Tests/PlayMode/NpcConversationCampaignJourney.cs'];
const report=`# Fase 9 acumulativa — personaje y audio

Fecha local: 2 de diciembre de 2026. **Implementado en el proyecto acumulativo; build nueva pendiente por uso concurrente de Unity/interfaz.** No hay un ejecutable nuevo verificado para estos cambios. Fase9 abierta; no se inicia otra fase ni se otorga aceptación artística automática.

## Resultado funcional

- Agarres: se sustituye el recorte de palma/puño de 9x8 por una región de dedos de 5x4. El mango queda más visible manteniendo el anclaje medido y los guantes personalizados. Las poses compuestas de ataque/carga se conservan para evitar armas duplicadas. No se repintan sprites fuente.
- Ropa: la capa usa un ciclo periódico por texeles, con movimiento de caminar y correr; se elimina el salto de tres píxeles que había al reiniciar media zancada. No se presenta como un rediseño completo de todas las prendas.
- Desplazamiento: caminar/correr avanzan sus fotogramas por distancia horizontal real; se descartan saltos de posición de teletransporte. El motor, controles, estados de combate y ocho vistas siguen siendo los existentes. No hay clips nuevos dibujados ni root motion.
- Sonidos de armas: 39 variantes propias para básicos, fuertes, especiales y trampa del arco; el pool de WeaponWorld reproduce el banco nuevo y conserva el anterior como respaldo funcional. No se alteran daño, costes o ventanas de ataque.
- Enemigos: 72 señales por ocho perfiles para ataque ejecutado, daño y muerte. Se reutiliza el pool limitado existente, con enfriamiento de reacción a daño y suscripciones retiradas al desactivar.
- NPC: 32 sílabas no verbales y cuatro timbres para explorador, boticario, comerciante y herrero. La petición posterior del usuario sustituyó el doblaje hablado por sonidos breves acompañados del texto. Hay frases cortas y pausas; cerrar, morir o desactivar detiene la voz; la pausa retiene el sonido. Los canales existentes de efectos y voces controlan el volumen.

## Integración acumulativa

Entrada normal **Boot → campaña → Assets/Scenes/VeldrathReference.unity**, con servicios y progreso compartidos. Los cambios se conectan a los componentes compartidos del protagonista, a EnemyActor.Configure y a las interacciones reales del host y director canónico. No se creó una campaña/demo separada. Las capturas grises de manos aíslan el problema en una escena de diagnóstico; no representan el mapa entregado.

La prueba de campaña arranca desde Boot, abre boticario/explorador/tienda/herrero con sus contratos reales y comprueba los cuatro timbres y su cierre. Usa partidas aisladas y teletransportes de preparación explícitos; no se presenta como un recorrido humano completo del mapa.

## Pruebas ejecutadas

| Ejecución | Aprobadas | Fallidas |
|---|---:|---:|
${rows}

Las 24 pruebas incluyen ataques enemigos (telegráficos, pausa, cancelación, muerte, proyectiles y jefe), agarres de las cuatro armas, movimiento, sombras y opciones. El caso ampliado de cuatro NPC repite un caso ya existente en la suite; no se suman como 25 casos distintos. Última comprobación EditMode: 11/11 con el estado de UI actualizado. Las 24 y el recorrido de NPC corresponden al snapshot de funcionalidad anterior al último cambio ajeno de interfaz.

Las capturas nuevas comparan el bastón en ocho vistas y dos vestuarios: 16 pares, 351 píxeles de diferencia renderizada en la primera comprobación. Se verifica el mango en su punto de mano, texturas de apariencia y no duplicar el arma en ataques compuestos. Los 143 sonidos importados se comprueban por contenido, mono44.1kHz, energía, ausencia de recorte y extremos casi nulos con PCM.

**No se declaran aprobadas** dos pruebas antiguas PixelMotion de GameView que fallaron con WaitForEndOfFrame en batch. No se lanzó un Editor visible ni se forzó el foco para ellas. Las pruebas finales seleccionan los casos de movimiento compatibles y dejan esas dos comprobaciones para otra ejecución adecuada; no se modificó su aserción ni la cámara de juego.

## Fallos y correcciones, sin ocultar intentos

${failures.map(f=>`- **${f.id}:** ${f.result}`).join('\n')}

El diagnóstico del fixture F4 registra timeScaleBefore=0 con el control de órbita activo. Se adapta únicamente su preparación de pruebas al patrón ya usado por los fixtures actuales: desactivar su control de pausa por foco y fijar tiempo lógico del ensayo, conservando todas las aserciones de combate. No se cambiaron las reglas de ataques para satisfacer las pruebas.

El fallo real del explorador se corrigió iniciando la voz después de activar el panel. Los fallos de extremos de audio se resolvieron importando sin pérdida los clips nuevos, restaurando el criterio estricto; no continuando con tolerancias crecientes.

## Estado de compilación y fuentes

Las pruebas finales compilaron sin errores de scripts. Existen advertencias CS0618 heredadas en código/pruebas ajenos; no se afirma cero advertencias globales. Primer intento de build: protección de espacio. Segundo: fingerprint rechazó una edición posterior de EdrathOptionsView.cs. **No se generó ni ejecutó un Windows nuevo verificado.**

El gate de 12.402 archivos conserva el snapshot probado. La comparación con el gate de diciembre1 detectó previamente un único cambio de ThirdPersonOrbitControl.cs, anterior al inicio de este encargo (06:33UTC frente a primer intento06:41UTC), relacionado con la ventana de opciones. Se conserva y fija por hash exacto; no se revirtió ni se editó aquí. Después cambiaron EdrathOptionsView.cs y CharacterOptionsJourneyTests.cs: [diferencias](PostGateUiChanges.json). No se aceptan otras diferencias automáticamente. La interfaz sigue en otra instancia, según confirmó el usuario; no se lanzarán más pruebas/builds mientras la esté terminando.

Para disponer de margen se prepararon temporales de la build y PlayerDataCache con compresión NTFS sin pérdida. Los hashes de los siete archivos iniciales de esa caché se comprobaron antes/después. No se borraron fuentes ni se sobrescribieron builds para ello. TEMP/TMP redirigidos afectan solo al proceso de build, no a Windows ni perfiles/cuentas.

## Archivos

${codeFiles.map(p=>'- '+p).join('\n')}

- Assets/Game/Resources/GameAudio_v001: 143 WAV y sus metadatos; [manifiesto](AudioManifest.json). 39 variantes de armas,72 de enemigos,32 de NPC; ${audio.files.reduce((n,f)=>n+f.seconds,0).toFixed(3)} segundos de audio fuente. Síntesis original por capas, no grabaciones de terceros ni APIs. La licencia/comercialidad de un proveedor externo no se utiliza; no se gastaron créditos.
- Tools/CharacterPolish: generador determinista, wrappers con ids frescos, gate, build acumulativa, ejecutor standalone preparado y galería. Las herramientas anteriores se reutilizaron como base y no se reemplazaron.
- Respaldos: .phase-backups/CharacterPolishBefore_20261202_01/Manifest.json, Supplement.json y .phase-backups/CharacterPolishAudioImportBefore_20261202_01. Se conservan fuentes originales, intentos y resultados.

## Cómo revisar ahora

1. Cuando quede libre el Editor, abrir Assets/Scenes/Boot.unity y Play; entrar/continuar la campaña existente de Veldrath.
2. Equipar bastón, girar y caminar/correr; probar prendas con capa y guantes. Los ataques mantienen las animaciones originales.
3. Probar ataques básicos/fuertes/especiales de las cuatro armas y encuentros; escuchar ataques, impactos/reacciones y muerte según perfil.
4. Usar E con explorador, boticario, comerciante y herrero. Deben sonar timbres distintos, mantenerse el texto y detenerse al cerrar. Revisar Opciones → Sonido: efectos y voces.
5. [Galería y audiciones locales](Gallery.html): previews técnicos; no certifican escucha por hardware ni aceptación visual humana.

## Pendiente concreto

Finalizar la tarea paralela de interfaz y liberar Unity/fuentes; ejecutar los tres casos actualizados de opciones+NPC, renovar el gate conservando el anterior y crear una build acumulativa fresca. Verificar luego el ejecutable y registrar cifras reales. [Continuación precisa](Continuation.json). Estado y UsageLog compartidos quedan pendientes de mezcla para respetar la edición simultánea; las entradas preparadas se guardan con este informe.

La selección de sonidos y naturalidad visual requiere tu escucha/revisión. No se afirma doblaje hablado, un nuevo set de dibujos, rendimiento de hardware certificado ni cierre de fases.
`;
fs.writeFileSync(path.join(folder,'ImplementationReport.md'),report);
fs.writeFileSync(path.join(folder,'UsageLogEntry.pending.md'),`## 2026-12-02 — F9 acumulativa: personaje y audio\n\nSkills unity-animation (parameter-contract), unity-audio (synth-and-band-limits/mixer-routing), audio-design, unity-debug (harness-trust), art-asset-registry y plugin-management aplicadas. Sincronización visual por distancia sin motor/cámara nuevos; dedos/capa,143 sonidos propios PCM44.1mono y cuatro voces no verbales. Uso de servicios de voz investigado pero cancelado por petición posterior de no verbal; sin cuentas, instalaciones ni créditos. Revisión de fuentes y procedencia en ${rel}/AudioManifest.json. 11 EditMode,24 PlayMode y recorrido ampliado de4NPC aprobados en ejecuciones referenciadas; fallos previos y dos GameView incompatibles con batch conservados. Primer build detenido por espacio; segundo por cambio de UI posterior al gate. Usuario confirmó otra instancia terminando interfaz: espera de liberación para último recheck/build; sin ejecutable nuevo verificado. Informe: ${rel}/ImplementationReport.md. No inicio/cierre de fases.\n`);
console.log(JSON.stringify({report:rel+'/ImplementationReport.md',audioFiles:audio.files.length,modifiedRuntime:modified.length,tests:continuation.tests,buildVerified:false,currentWorkingTreeVerified:false,waitingForUi:true}));
