'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=fs.realpathSync('.'),ev='Docs/Phase4/Evidence/AdvancedAI',sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const buildId='phase4-advanced-ai-20261109-01',build=read(ev+'/'+buildId+'.json');
const nativeDir='Docs/Phase4/Evidence/Native-advanced-ai-01',native=read(nativeDir+'/result.json'),nativeExit=read(nativeDir+'/exit.json');
if(!build.success||build.errors||!native.success||native.gameErrors||native.checks.length!==29||nativeExit.code!==0)throw Error('Build/native gate failed');
const tests={};
for(const [id,count]of[['advanced-ai-edit-02',8],['advanced-ai-play-02',29],['advanced-ai-obstacle-01',1]]){
 const tag=fs.readFileSync(ev+'/'+id+'.xml','utf8').match(/<test-run\b[^>]*>/)[0],exit=read(ev+'/'+id+'-exit.json');
 if(!tag.includes('passed="'+count+'"')||!tag.includes('failed="0"')||!tag.includes('skipped="0"')||exit.code!==0)throw Error('XML/native process mismatch '+id);
 tests[id]={passed:count,failed:0,skipped:0,exit:exit.code};
}
const runtimeFiles=['EnemyBrain','EnemyDefinition','EnemyLocomotion','EnemyPerception'].map(n=>'Assets/Game/Scripts/Phase4/Runtime/'+n+'.cs');
const roles=['Normal','Armored','Ranged','Flying','Afflicter','Support','Elite','Boss'];
const profiles=roles.map(n=>'Assets/Game/Data/Phase4Demo/'+n+'.asset');
const allowed=new Set([...runtimeFiles,...profiles,'Assets/Game/Scripts/Phase4/Editor/CombatDemoBuild.cs']);
const baseline=read('Docs/Phase4/Evidence/DeliverySourceSnapshot-20261109-03.json');
const changed=baseline.files.filter(r=>!fs.existsSync(r.path)||sha(r.path)!==r.sha256).map(r=>r.path);
const unexpected=changed.filter(p=>!allowed.has(p));
if(unexpected.length)throw Error('Unexpected source differences: '+unexpected.join(','));
if([...runtimeFiles,...profiles].some(p=>fs.statSync(p).mtimeMs>Date.parse(build.utc)))throw Error('Runtime changed after build; regenerate before release.');
const oldBuild='Builds/Windows/phase4-demo-20261109-03/Edrath.exe';
if(sha(oldBuild)!==read('Docs/Phase4/Evidence/DeliveryAcceptance-20261109-03.json').exeSha256)throw Error('Previous demo changed');
const beforeState=read('.phase-backups/AdvancedAI_Before_20261109_01/Docs/DevelopmentRoadmap/CurrentTaskState.json');
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(statePath);
if(JSON.stringify(state.phases.find(p=>p.number===2))!==JSON.stringify(beforeState.phases.find(p=>p.number===2)))throw Error('Phase2 state changed');
const sourceEvidence={utc:new Date().toISOString(),success:true,baselineFiles:baseline.files.length,unchangedExistingFiles:baseline.files.length-changed.length,changed,unexpected,sceneUnchanged:!changed.includes('Assets/Scenes/Phase4CombatDemo.unity'),previousBuildUnchanged:true,runtimeBuiltWithoutLaterChanges:true,tests,nativeChecks:29,nativeExit:0};
fs.writeFileSync(ev+'/Acceptance-01.json',JSON.stringify(sourceEvidence,null,2)+'\n',{flag:'wx'});
const traces=fs.readdirSync(ev+'/Traces').filter(p=>p.endsWith('.json'));
const latest=new Map();
for(const file of traces){const row=read(ev+'/Traces/'+file),previous=latest.get(row.test);if(!previous||file>previous.file)latest.set(row.test,{file,...row});}
if(latest.size!==12)throw Error('Expected twelve distinct new AI journeys, got '+latest.size);
fs.writeFileSync(ev+'/JourneyIndex-01.json',JSON.stringify([...latest].map(([test,row])=>({test,file:'Traces/'+row.file,states:[...new Set(row.samples.map(s=>s.state))],navigation:[...new Set(row.samples.map(s=>s.navigation))]})),null,2)+'\n',{flag:'wx'});
const report=[
'# IA avanzada de enemigos — Fase 4','',
'9 de noviembre de 2026, America/La_Paz. Implementación integrada; Fase 4 permanece abierta y Fase 2 conserva su estado. No Fase 5, cambios de canon ni herramientas nuevas.','',
'## Implementación','',
'Se ampliaron los componentes existentes. EnemyBrain coordina Patrol, Alert, Chase, Investigate y Return, además de los estados de combate/control/jefe/muerte conservados. EnemyLocomotion mantiene al NavMeshAgent como único propietario del desplazamiento. EnemyPerception aplica rango, cono, histéresis territorial, obstáculos y presupuesto de consultas; el cerebro no consulta la posición oculta del jugador.','',
'Patrulla: puntos locales respecto a posición/rotación inicial, esperas globales o por punto, velocidad, aceleración y giro configurables. La escena existente y su NavMesh no se rehicieron: sus ocho perfiles ahora tienen tres puntos y esperas explícitas; Unity verificó 24 destinos alcanzables. Ruta vacía mantiene el puesto.','',
'Pérdida de visión: conserva la última posición observada, la visita y realiza un barrido de orientación durante SearchSeconds. Una nueva detección interrumpe la búsqueda. InvestigationTravelSeconds limita el desplazamiento de búsqueda; ReturnTravelSeconds limita el retorno. Al regresar, reanuda el punto de patrulla que se había interrumpido. ReacquireDelay evita oscilar inmediatamente entre retorno y alerta.','',
'Navegación: no considera llegada una ruta parcial o la ausencia de ruta. Destinos limitados por intervalo y desplazamiento; detección de falta de progreso mediante StuckSeconds/ProgressDistance; reintentos con presupuesto por recorrido. Un punto de patrulla inaccesible se omite tras agotar intentos. Si el puesto está desconectado, el enemigo se detiene en una posición alcanzable y reanuda la conducta segura, con ReturnedHome=false/ReturnFallbacks: no se teletransporta ni se afirma una llegada falsa.','',
'La pausa detiene el agente conservando su ruta y congela los relojes de búsqueda. Muerte cancela ataque/movimiento/percepción. Se conservan patrones del jefe, entrega única de premios, ventanas de combate, presentación existente y cuatro armas. Los nuevos estados se añadieron al final del enum para preservar los valores anteriores.','',
'## Archivos','',
'Modificados:','',
'- [EnemyBrain.cs](../../Assets/Game/Scripts/Phase4/Runtime/EnemyBrain.cs): ciclo de comportamiento y transiciones.',
'- [EnemyLocomotion.cs](../../Assets/Game/Scripts/Phase4/Runtime/EnemyLocomotion.cs): rutas completas/parciales, pausa, reintentos y progreso.',
'- [EnemyPerception.cs](../../Assets/Game/Scripts/Phase4/Runtime/EnemyPerception.cs): memoria explícita, estímulos y detección segura.',
'- [EnemyDefinition.cs](../../Assets/Game/Scripts/Phase4/Runtime/EnemyDefinition.cs): parámetros y validaciones.',
'- Assets/Game/Data/Phase4Demo/{Normal,Armored,Ranged,Flying,Afflicter,Support,Elite,Boss}.asset: rutas/esperas y nuevos ajustes de IA; ataques/vida/recompensas preservados.',
'- [CombatDemoBuild.cs](../../Assets/Game/Scripts/Phase4/Editor/CombatDemoBuild.cs): ID de build validado; conserva el constructor anterior.',
'- [RunPhaseFourPlayer.cjs](../../Tools/Verification/RunPhaseFourPlayer.cjs): reutiliza el verificador nativo con IDs de build/evidencia.',
'- Informe F4, estado/maestro/historial y UsageLog: resultados y trazabilidad.','',
'Nuevos: AdvancedAiTasks.cs (configuración/validación en Editor); EnemyAiConfigurationTests.cs; EnemyAiJourneyTests.cs; sus .meta; RunAdvancedAiTests.cjs; finalizador de evidencia; este informe y resultados. Lista exacta de cambios de fuentes originales en [Acceptance-01.json](Evidence/AdvancedAI/Acceptance-01.json).','',
'## Pruebas ejecutadas','',
'| Ejecución | Resultado | Evidencia |','|---|---|---|',
'| Configuración Unity | 8 perfiles y 24 rutas completas | [configuration-01.json](Evidence/AdvancedAI/configuration-01.json) |',
'| EditMode inicial | 7/8; expectativa errónea del test sobre valor Dead | [XML fallido](Evidence/AdvancedAI/advanced-ai-edit-01.xml) |',
'| EditMode corregido focal | **8/8**, salida 0, sin omitidas | [XML](Evidence/AdvancedAI/advanced-ai-edit-02.xml) |',
'| PlayMode inicial | 28/29; aceptación prematura de destino nuevo | [XML fallido](Evidence/AdvancedAI/advanced-ai-play-01.xml) |',
'| PlayMode final | **29/29**, salida 0, sin omitidas: 11 nuevos + 18 regresiones | [XML](Evidence/AdvancedAI/advanced-ai-play-02.xml) |',
'| Trayecto completo alrededor del pilar | **1/1**, salida 0; caso nuevo adicional | [XML](Evidence/AdvancedAI/advanced-ai-obstacle-01.xml) |',
'| Windows | **0 errores, 0 advertencias** | [BuildReport](Evidence/AdvancedAI/'+buildId+'.json) |',
'| Nativo Windows | **29/29**, 0 errores del juego, salida 0 | [resultado](Evidence/Native-advanced-ai-01/result.json), [salida](Evidence/Native-advanced-ai-01/exit.json) |','',
'Se ejecutaron 12 recorridos nuevos de IA. Sus trazas observan estados, navegación, posición, memoria, visitas, omisiones y reintentos; [índice de los últimos recorridos](Evidence/AdvancedAI/JourneyIndex-01.json). No se suman reejecuciones como pruebas distintas. Las 18 regresiones comprueban enemigos/daño/jefe/armas, colisiones de armas, entrada y flujo de escenas existentes. No se repitió toda la auditoría ni se presenta el EditMode histórico 152 como ejecución actual.','',
'| Requisito solicitado | Comprobación real |','|---|---|',
'| Inicio y recorrido de patrulla | Tres puntos alcanzados, sin omisiones y espera observada |',
'| Detección y persecución | Fuera de cono/rango y detrás de pared no detecta; retirar cobertura inicia persecución y avance |',
'| Pérdida e investigación | Última posición congelada pese a mover al jugador oculto; llega, busca y abandona por tiempo |',
'| Retorno y reanudación | Alcanza el puesto inicial y vuelve a visitar puntos; nueva visión interrumpe investigación |',
'| Pausa | Posición/transiciones/reloj de búsqueda estables y continuación al reanudar |',
'| Muerte en persecución | Sin desplazamiento ni nuevos ataques; memoria olvidada |',
'| Obstáculos/rutas incompletas | Cuerpo separado del pilar en cada muestra durante investigación; retorno; islas desconectadas generan ruta parcial real |',
'| Bloqueo/retorno imposible | Watchdog detecta falta real de progreso y recupera; retorno imposible usa salida limitada sin teleport |',
'| Referencias/destinos inválidos | Objetivo nulo, coordenadas no finitas, destino fuera de malla y agente deshabilitado tratados sin falsas llegadas |',
'| Encuentros y jefe | Ocho enemigos de las cuatro oleadas usan la ampliación; regresión de fase/patrón/recompensa del jefe; nativo prueba menú/cuatro armas/oleadas/restauración |','',
'El nativo reutiliza el recorrido de integración anterior: ataques reales de cada arma a un enemigo inmóvil y daño de ensayo para recorrer oleadas/jefe. No sustituye los recorridos vivos de IA de PlayMode ni certifica una partida completa ganada por una persona. La prueba adicional de obstáculo solo añadió código de tests tras la build; el runtime no cambió después de compilar.','',
'## Errores corregidos','',
'Además de sustituir la patrulla fija y la persecución implícita de memoria por comportamientos configurables, se eliminó la interpretación de «sin ruta» como llegada, el riesgo de perseguir indefinidamente un destino parcial, la repetición excesiva de destinos y el uso de visibilidad obsoleta cuando se agota el presupuesto de percepción.','',
'La primera batería encontró un error real en el nuevo control de frecuencia: tras Stop(), MoveTo() podía devolver éxito dentro del intervalo anterior sin planificar el nuevo destino. Stop invalida ahora ese intervalo y un comando todavía no aceptado no devuelve éxito. La prueba que lo detectó pasa en la batería final. El primer fallo EditMode fue una expectativa numérica del test, no un cambio del enum; se corrigió conservando el resultado fallido. No se ocultaron reintentos ni se marcaron como fluctuaciones.','',
'## Cómo probarlo','',
'1. Abrir [la build nueva](../../Builds/Windows/'+buildId+'/Edrath.exe) y elegir «Demostración de combate». Copiar la carpeta completa para compartirla; la build anterior permanece disponible.',
'2. Para observar patrulla antes de la detección, moverse hacia una esquina lateral/sur sin cruzar el umbral y pulsar «Comenzar». Desde fuera del rango/cono, los enemigos recorren los puntos.',
'3. Acercarse por una zona abierta: alerta, persecución y ataques existentes. Cortar visión con un pilar y alejarse: van a la última posición conocida, buscan y regresan. La búsqueda puede terminar antes por agotarse el trayecto o los reintentos configurados.',
'4. Mantenerse fuera de la visión hasta el retorno; comprobar que reanudan patrulla. Esc/Start pausa y reanuda. Repetir con las cuatro armas, oleadas y jefe.',
'5. En Unity, abrir Assets/Scenes/Phase4CombatDemo.unity y Play. Los perfiles están en Assets/Game/Data/Phase4Demo. Ajustar PatrolOffsets (coordenadas locales al spawn), PatrolWaits o PatrolWait, PatrolSpeed/ChaseSpeed, SearchSeconds y límites de navegación. Los gizmos seleccionados dibujan la ruta y la posición investigada.','',
'## Conservación y pendientes','',
'Se verificaron '+(baseline.files.length-changed.length)+' archivos originales de Assets/Packages/ProjectSettings idénticos respecto al snapshot anterior; solo cambiaron los 13 recursos previstos: cuatro componentes, constructor de build y ocho perfiles. Escena, NavMesh serializado, cámara/Cinemachine, controles, armas, personalización, arte y animaciones F2 no cambiaron. La build anterior conserva su SHA256.','',
'Respaldo previo verificado: .phase-backups/AdvancedAI_Before_20261109_01/Manifest.json (157 archivos). Se conserva también la versión del movimiento que originó el fallo. La entrega guarda un nuevo punto de recuperación.','',
'Pendiente: revisión humana de naturalidad, arte/animaciones y balance P0, así como navegación en terrenos distintos a la arena plana (F04-21). Ante un puesto físicamente inaccesible se garantiza una salida segura, no atravesar paredes ni una llegada imposible. No se certifica vuelo volumétrico, DS4 físico ni Alt+Tab. Fase 4 abierta; Fase 2 con exactamente el mismo estado y Fase 5 sin iniciar.','',
'Skills aplicadas: unity-game-ai (patrol-and-chase), unity-navigation (agent-api y contratos de ruta) y unity-debug (harness-trust). Solo Unity 6000.5.5f1, NavMesh/combate/Test Runner instalados y herramientas locales. Sin paquetes, APIs, cuentas o rediseños nuevos.',''
].join('\n');
fs.writeFileSync('Docs/Phase4/AdvancedAIReport.md',report,{flag:'wx'});
const current='Docs/Phase4/ImplementationReport.md';
let main=fs.readFileSync(current,'utf8');
main=main.replace('Build vigente: [Edrath.exe](../../Builds/Windows/phase4-demo-20261109-03/Edrath.exe).','Build vigente: [Edrath.exe](../../Builds/Windows/'+buildId+'/Edrath.exe). La build anterior phase4-demo-20261109-03 se conserva.');
main=main.replace('## Entrega y uso','## Actualización — IA avanzada\n\nImplementada sobre los componentes existentes: rutas configurables, memoria/investigación, retorno y reanudación, recuperación de rutas parciales/bloqueadas, pausa y muerte. Integrada en los ocho perfiles sin modificar escena/cámara/armas ni F2. Resultados nuevos: EditMode focal **8/8**, PlayMode **29/29** más comprobación adicional de obstáculo **1/1**, Windows con **0 errores/advertencias**, nativo **29/29**, salida 0. [Archivos, pruebas, correcciones y cómo probar](AdvancedAIReport.md). Fase 4 abierta.\n\n## Entrega y uso');
main=main.replace('## Ejecuciones reales','## Evidencia de la entrega anterior');
main=main.replace('Patrulla/retorno necesitan recorridos dedicados; diferentes terrenos no se certifican desde una arena plana.','Patrulla/investigación/retorno ya cuentan con recorridos dedicados en la actualización de IA; diferentes terrenos no se certifican desde una arena plana.');
fs.writeFileSync(current,main);
for(const task of state.tasks.filter(t=>t.id==='F04-08'||t.id==='F04-10')){
 task.status='verified';task.statusLabel=state.states.verified;task.updatedUtc=new Date().toISOString();
 task.basis='AdvancedAIReport.md: ciclo de patrulla/búsqueda/retorno real, EditMode8/8, PlayMode29/29 + obstáculo1/1 y nativo29/29.';
 task.remaining='Verificado técnicamente en la arena; naturalidad/arte y cierre de F4 requieren revisión humana.';
}
state.counts={verified:0,partial:0,error:0,pending:0,blocked:0,manual:0};for(const task of state.tasks)state.counts[task.status]++;
const phase=state.phases.find(p=>p.number===4);phase.verified=13;phase.partial=9;phase.counts={verified:13,partial:9,error:0,pending:0,blocked:0,manual:0};
phase.available='Demo conservada y ampliada: patrulla configurable, detección/persecución, investigación, retorno/reanudación y recuperación de rutas; pruebas y build de IA avanzada.';
phase.remaining='Revisión humana de naturalidad/arte/balance y ampliación a terrenos diferentes; F4 abierta.';
state.phase4Evidence.advancedAi={report:'Docs/Phase4/AdvancedAIReport.md',edit:ev+'/advanced-ai-edit-02.xml',play:ev+'/advanced-ai-play-02.xml',obstacle:ev+'/advanced-ai-obstacle-01.xml',native:nativeDir+'/result.json',build:build.output};
state.utc=new Date().toISOString();
if(JSON.stringify(state.phases.find(p=>p.number===2))!==JSON.stringify(beforeState.phases.find(p=>p.number===2))||
 JSON.stringify(state.tasks.filter(t=>t.phase===2))!==JSON.stringify(beforeState.tasks.filter(t=>t.phase===2)))throw Error('Do not alter Phase2');
fs.writeFileSync(statePath,JSON.stringify(state,null,2)+'\n');
const masterPath='Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md';
let master=fs.readFileSync(masterPath,'utf8');
for(const task of state.tasks.filter(t=>t.id==='F04-08'||t.id==='F04-10')){
 const lines=master.split('\n');const index=lines.findIndex(s=>s.startsWith('| '+task.id+' |'));
 if(index<0)throw Error('Checklist objective missing');
 lines[index]='| '+task.id+' | '+task.text+' | '+task.statusLabel+' | [IA avanzada](../Phase4/AdvancedAIReport.md). '+task.remaining+' |';master=lines.join('\n');
}
master=master.replace('Once objetivos verificados como prototipo y once parciales','Trece objetivos verificados como prototipo y nueve parciales');
master=master.replace(/Actualización: \d{4}-\d{2}-\d{2}T[0-9:.]+Z\./,'Actualización: '+state.utc+'.');
fs.writeFileSync(masterPath,master);
fs.appendFileSync('Docs/DevelopmentRoadmap/ProgressHistory.jsonl',JSON.stringify({utc:state.utc,event:'phase4-advanced-enemy-ai',phase:4,closed:false,phase2Changed:false,objectives:['F04-08','F04-10'],edit:8,play:29,additionalObstacle:1,native:29,report:'Docs/Phase4/AdvancedAIReport.md',build:build.output})+'\n');
fs.appendFileSync('Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','\n\n## 2026-11-09 — IA avanzada de enemigos, F4 abierta\n\nSkills leídas/aplicadas: unity-game-ai (patrol-and-chase), unity-navigation (agent-api, rutas completas/parciales) y unity-debug (harness-trust). Se reutilizan componentes, NavMesh, combate, Test Runner y constructor/verificador existentes. Sin paquetes, instalaciones, cuentas o APIs. Otra instancia no editaba los archivos, confirmado por el usuario; respaldo previo157archivos.\n\nIntegración: ocho perfiles con rutas/esperas; patrulla, investigación congelada, retorno/reanudación, pausa/muerte y reintentos limitados. Configuración24rutas completas. Edit inicial7/8 por expectativa del test; corregido8/8. Play inicial28/29 detectó éxito falso por caché de destino trasStop; corregido29/29. Recorrido adicional contra pilar1/1. Windows0errores/advertencias y nativo29/29,salida0,0erroresdeljuego. Captura de jefe abierta. Traces/índice y Acceptance-01.json conservados.\n\nInforme: ../../Phase4/AdvancedAIReport.md. Cámara/controles/armas/arte/F2 y escena/NavMesh conservados; 4092fuentes originales idénticas, solo13recursos previstos modificados. F04-08/10 verificados en arena; otros terrenos, naturalidad/arte/balance y revisión humana pendientes. F4/F2 abiertas; noF5.\n');
const readme=[
'# Edrath — prueba de IA avanzada, Fase 4','',
'Abrir Edrath.exe y elegir «Demostración de combate». Copiar toda esta carpeta para compartirla. La build anterior no se sobrescribió.','',
'Patrulla → alerta → persecución → investigación de última posición → retorno → patrulla. Para observarla, comenzar desde una esquina lateral/sur fuera del rango de visión, acercarse y luego cortar visión con cobertura y alejarse. Esc/Start pausa/reanuda.','',
'Controles y cuatro armas conservados. Rutas, esperas y búsqueda se configuran en los perfiles de enemigos dentro del proyecto. Retorno imposible usa posición segura; no teleport.','',
'Pruebas actuales: EditMode8/8; PlayMode29/29 + recorrido adicional de pilar1/1; nativo29/29,salida0. Build0errores/advertencias. Detalle: Docs/Phase4/AdvancedAIReport.md. Arte/balance y revisión humana pendientes; F4 abierta y F2 intacta.',''
].join('\n');
fs.writeFileSync('Builds/Windows/'+buildId+'/LEEME.md',readme,{flag:'wx'});
const walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isSymbolicLink()?[]:e.isDirectory()?walk(d+'/'+e.name):[d+'/'+e.name]);
const backup='.phase-backups/AdvancedAI_Delivery_20261109_01';
if(!path.resolve(backup).startsWith(root+path.sep)||fs.existsSync(backup))throw Error('Fresh workspace checkpoint required');
const files=[...runtimeFiles,...profiles,'Assets/Game/Scripts/Phase4/Editor/CombatDemoBuild.cs','Assets/Game/Scripts/Phase4/Editor/AdvancedAiTasks.cs','Assets/Game/Scripts/Phase4/Editor/AdvancedAiTasks.cs.meta','Assets/Game/Scripts/Phase4/Tests/EditMode/EnemyAiConfigurationTests.cs','Assets/Game/Scripts/Phase4/Tests/EditMode/EnemyAiConfigurationTests.cs.meta','Assets/Game/Scripts/Phase4/Tests/PlayMode/EnemyAiJourneyTests.cs','Assets/Game/Scripts/Phase4/Tests/PlayMode/EnemyAiJourneyTests.cs.meta','Tools/Verification/RunAdvancedAiTests.cjs','Tools/Verification/RunPhaseFourPlayer.cjs','Tools/Verification/FinalizeAdvancedAi.cjs','Docs/Phase4/AdvancedAIReport.md',current,statePath,masterPath,'Docs/DevelopmentRoadmap/ProgressHistory.jsonl','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',...walk(ev),...walk(nativeDir)];
const manifest=[];
for(const file of [...new Set(files)]){const out=backup+'/'+file;fs.mkdirSync(path.dirname(out),{recursive:true});fs.copyFileSync(file,out,fs.constants.COPYFILE_EXCL);if(sha(file)!==sha(out))throw Error('Backup mismatch');manifest.push({path:file,sha256:sha(file),bytes:fs.statSync(file).size});}
fs.writeFileSync(backup+'/Manifest.json',JSON.stringify({utc:new Date().toISOString(),files:manifest},null,2)+'\n',{flag:'wx'});
const links=[...report.matchAll(/\]\(([^)]+)\)/g)].map(m=>m[1]);
for(const link of links)if(!fs.existsSync(path.resolve('Docs/Phase4',link)))throw Error('Missing report link '+link);
const delivery={utc:new Date().toISOString(),success:true,tests,additionalJourneys:12,nativeChecks:29,nativeExit:0,build:build.output,backup,copies:manifest.length,protectedOriginals:sourceEvidence.unchangedExistingFiles,phase2Changed:false,phase4Closed:false,files:[...runtimeFiles,...profiles],exeSha256:sha(build.output)};
fs.writeFileSync(ev+'/Delivery-01.json',JSON.stringify(delivery,null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify(delivery));
