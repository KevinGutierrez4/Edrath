
'use strict';
const fs=require('fs'),path=require('path');
const base='Docs/Phase4',ev=base+'/Evidence',now=new Date().toISOString();
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const native=read(ev+'/Native-20261109-04/result.json'),exit=read(ev+'/Native-20261109-04/exit.json'),build=read(ev+'/windows-build-20261109-03.json'),conservation=read(ev+'/ProtectedSources-20261109-03.json');
if(!native.success||native.gameErrors||native.checks.length!==29||native.checks.some(c=>!c.passed)||exit.code!==0||!build.success||build.errors||!conservation.success)throw Error('Evidence gate failed');
for(const [file,count]of[['edit-20261109-02.xml',152],['regression-play-20261109-04.xml',18]]){
 const tag=fs.readFileSync(ev+'/'+file,'utf8').match(/<test-run\b[^>]*>/)[0];
 if(!tag.includes('passed="'+count+'"')||!tag.includes('failed="0"')||!tag.includes('skipped="0"'))throw Error('Unexpected XML '+file);
}
const recovery='.phase-backups/Phase4DocumentationBefore_20261109_03';
if(fs.existsSync(recovery))throw Error('Documentation backup already exists');
const docs=['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/DevelopmentRoadmap/ProgressHistory.jsonl','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'];
for(const file of docs){fs.mkdirSync(path.dirname(recovery+'/'+file),{recursive:true});fs.copyFileSync(file,recovery+'/'+file,fs.constants.COPYFILE_EXCL);}
const report=[
'# Fase 4 — demostración técnica para revisión','',
'9 de noviembre de 2026, America/La_Paz. **Fase 4 abierta. Fase 2 sigue abierta; no se inicia Fase 5.** La autorización expresa del adjunto permite F4 con aceptación visual F2 pendiente; se registra la excepción sin cambiar el GDD ni el original del maestro.','',
'## Entrega y uso','',
'Build vigente: [Edrath.exe](../../Builds/Windows/phase4-demo-20261109-03/Edrath.exe). Copiar la carpeta completa con Edrath_Data, UnityPlayer.dll y demás archivos; el EXE aislado no basta. Elegir «Demostración de combate» en el menú. Escena: Assets/Scenes/Phase4CombatDemo.unity.','',
'Cuatro encuentros: normal/resistente; distancia/veneno/apoyo; especial de vuelo bajo/élite; custodio con dos fases. Ocho perfiles P0, cuatro armas existentes, defensa/resistencias/críticos, estados, impactos/muerte, premios únicos de sesión, HUD/barras/telegráficos y reinicio. NavMesh horneado con cobertura y límites. Son efigies de ensayo, no enemigos regionales canónicos.','',
'Controles conservados: WASD/stick mover; clic/RT básico; derecho/LT fuerte/carga; Q/RB especial; R/Y trampa de arco; Espacio/B esquiva; Mayús/LB parada; Esc/Start pausa. Armas por botones inferiores o arsenal. «Comenzar» o cruzar el umbral inicia el encuentro; «Preparar recursos» funciona antes/entre encuentros. Volver al menú restaura el estado anterior de armas; las recompensas de combate no se guardan en la partida original.','',
'## Ejecuciones reales','',
'| Ejecución | Resultado | Evidencia |','|---|---|---|',
'| Compilación inicial heredada | Falló CS0619, GetInstanceID retirado | ../../Logs/phase4-resume-compile-20261109-02.log |',
'| Constructor de escena/datos/NavMesh | Aprobado: 8 roles, 4 oleadas, 16 sprites persistentes | Evidence/scene-build-20261109-02.json |',
'| EditMode completo | **152/152**, sin fallos ni omisiones | Evidence/edit-20261109-02.xml |',
'| Primer PlayMode F4 | **0/8**, fallo común CanvasGroup en preparación | Evidence/play-20261109-02.xml |',
'| PlayMode F4 corregido | **8/8** | Evidence/play-20261109-03.xml |',
'| Regresión conjunta final | **18/18**, sin fallos ni omisiones | Evidence/regression-play-20261109-04.xml |',
'| Windows 02 y 03 | Aprobadas; 03: 0 errores/0 advertencias, '+build.bytes+' bytes | Evidence/windows-build-20261109-03.json |',
'| Nativo 02 | 29/29 y salida 0; primera captura negra, no aceptada visualmente | Evidence/Native-20261109-02/result.json |',
'| Nativo 03 oculto | Guarda de imagen falló; salida 2 | Evidence/Native-20261109-03/result.json |',
'| Nativo 04 visible autorizado, misma build 03 | **29/29**, 0 errores del juego, salida 0 | Evidence/Native-20261109-04/result.json y exit.json |',
'| Conservación | **3.970 archivos protegidos idénticos**, sin faltantes del baseline | Evidence/ProtectedSources-20261109-03.json |','',
'Las 8 pruebas F4 están incluidas en las 18 finales: no sumar ejecuciones como casos distintos. La regresión final incluye colisión de armas, entrada y flujo F1; no es toda la suite PlayMode histórica. EditMode 152 precede a las mejoras finales del HUD/verificador; estas compilaron y pasaron PlayMode, build y nativo posteriores.','',
'PlayMode verifica cuatro armas contra un enemigo real con dos hurtboxes, cobertura/visión positiva y avance con ruta completa, preparación/impacto/recuperación, pausa y fotograma largo, cancelación por muerte, recompensa única, estados y fase 2. El nativo usa ataques reales de cada arma contra un normal inmóvil; luego aplica daño de prueba para recorrer determinísticamente las oleadas, transición del jefe y premios. **No es una partida completa ganada por una persona ni cubre toda combinación arma/arquetipo.**','',
'## Correcciones y revisión','',
'Se conserva el código F4 encontrado y se completa con escena/datos/pruebas/build. EnemyPerception usa GetEntityId; ArenaDirector comprueba explícitamente nulos Unity al añadir CanvasGroup. IA/ataques respetan pausa y consultan una vez un ataque comprometido aunque un fotograma salte su ventana. El conductor no suspende los ataques que debe comprobar. Se corrigió el HUD tras ver barras sobre texto.','',
'La guarda de imagen detectó una limitación real de la ejecución oculta: a 1280×720 no entregaba imagen útil. El intento 03 fallido queda conservado. Con ventana visible autorizada, la misma build pasó sin cambiar cámara ni juego. Se exige contenido renderizado en lugar de una espera fija. No se atribuye el fallo a un defecto del motor.','',
'Capturas nativas 04 abiertas: [1280×720](Evidence/Native-20261109-04/01-ready-1280x720.png), [1024×768](Evidence/Native-20261109-04/01-ready-1024x768.png), [jefe fase 2](Evidence/Native-20261109-04/02-boss-phase-two.png), [victoria](Evidence/Native-20261109-04/03-victory.png). HUD dentro del cuadro, etiquetas separadas de barras y botones legibles; arena gris de ensayo. Revisión técnica, no aprobación artística humana.','',
'Instrumentación del Editor: los recorridos 03/04 reutilizaron inicialmente Visual-20261109-02; sus PNG actuales corresponden al último recorrido 04. Los XML/logs están separados. Se corrigieron las carpetas futuras con marca temporal. La evidencia visual final usa la carpeta nativa 04 nueva y no se sobrescribió.','',
'## Conservación y límites','',
'Baseline previo: 6.706 archivos; respaldos Phase4Before_20261109_01 y Phase4Resume_20261109_02 conservados. Diferencias: tres adaptaciones heredadas de integración (Bootstrap, SceneLoader, WeaponWorld), ledger, UsageLog y nueva escena en EditorBuildSettings. Los 3.970 archivos originales protegidos permanecen idénticos; no hay eliminaciones. Hacha candidata 05 desactivada, PlayMode cancelado sin aprobar y arco pendiente sin integrar.','',
'Dos hojas candidatas locales producen 16 vistas compartidas por roles, registradas con hashes y linaje. Presentación de inclinación/impacto/muerte; no biblioteca completa de nuevas animaciones. Vuelo bajo sobre NavMesh, no navegación volumétrica. Arte, balance P0, lectura de ataques y diversión pendientes de revisión humana. Patrulla/retorno necesitan recorridos dedicados; diferentes terrenos no se certifican desde una arena plana. DS4 físico y Alt+Tab siguen aplazados. No Fase 5 ni contenido regional.','',
'[Auditoría del entorno](EnvironmentAudit-20261109-02.md), [inventario legible](Evidence/SkillsReadability-20261109-02.json), [plan](ImplementationPlan-20261109-02.md), [registro de herramientas](../DevelopmentRoadmap/ToolsLibrary/UsageLog.md). Sin instalaciones, cuentas nuevas, publicaciones o consumo de APIs generativas en esta intervención.',''
].join('\n');
fs.writeFileSync(base+'/ImplementationReport.md',report,{flag:'wx'});
const state=read(docs[0]),verified=new Set([1,2,3,4,5,6,7,9,11,17,19]);
const remaining={8:'Patrulla implementada; falta recorrido dedicado y evaluación de ritmo.',10:'Retorno/memoria implementados; falta recorrido dedicado de pérdida prolongada y reingreso.',12:'Defensa funcional; falta comparación de encuentros con las cuatro armas.',13:'Perfil élite implementado; patrón y balance requieren revisión.',14:'Vuelo bajo sobre NavMesh; arte/animación y alcance requieren revisión.',15:'Distancia implementada; ampliar matriz de armas/obstáculos por perfil.',16:'Veneno/apoyo implementados; ampliar encuentros conjuntos.',18:'Jefe de ensayo jugable; arte y experiencia completa pendientes de revisión humana.',20:'Ruta de arena probada; ampliar contacto con obstáculos y estrechamientos.',21:'Solo arena plana con cobertura; diferentes terrenos pendientes.',22:'P0 conservado; impactos no equivalen a balance aprobado.'};
for(const task of state.tasks.filter(t=>t.phase===4)){
 task.status=verified.has(task.index)?'verified':'partial';task.statusLabel=state.states[task.status];task.evidenceGroup='phase4-demo';
 task.basis='Prototipo F4: ImplementationReport.md; EditMode152/152, PlayMode18/18 y nativo04 29/29; alcance específico y límites en informe.';
 task.remaining=remaining[task.index]||'Verificación técnica de prototipo; revisión humana de F4 pendiente.';task.updatedUtc=now;
}
state.counts={verified:0,partial:0,error:0,pending:0,blocked:0,manual:0};for(const task of state.tasks)state.counts[task.status]++;
const phase=state.phases.find(p=>p.number===4);phase.verified=11;phase.partial=11;phase.counts={verified:11,partial:11,error:0,pending:0,blocked:0,manual:0};
phase.initialState='ABIERTA: DEMOSTRACIÓN TÉCNICA; REVISIÓN HUMANA PENDIENTE';
phase.available='Arena independiente, ocho perfiles de ensayo, cuatro armas, IA/NavMesh, jefe de dos fases, HUD/recompensas; Windows03 y nativo04.';
phase.remaining='Revisión humana, arte/balance de ensayo, recorridos de patrulla/retorno y diferentes terrenos; no cierre automático.';
state.utc=now;state.phase4Started=true;state.activeAuthorizedPhase=4;state.phase4ReviewPending=true;
state.sessionAuthorization={date:'2026-11-09',phase:4,source:'Docs/Phase4/SourceInstruction.original.txt',scope:'F4 autorizada con F2 abierta; sin aprobación artística ni F5.'};
state.phase4Evidence={report:base+'/ImplementationReport.md',edit:ev+'/edit-20261109-02.xml',play:ev+'/regression-play-20261109-04.xml',native:ev+'/Native-20261109-04/result.json',build:build.output};
fs.writeFileSync(docs[0],JSON.stringify(state,null,2)+'\n');
let master=fs.readFileSync(docs[1],'utf8'),start=master.indexOf('## Fase 4 '),end=master.indexOf('## Fase 5 ',start);
let section='## Fase 4 — Combate, enemigos e inteligencia artificial\n\n**ABIERTA: DEMOSTRACIÓN TÉCNICA; REVISIÓN HUMANA PENDIENTE.** Autorización expresa de sesión 2026-11-09 permite F4 con F2 abierta. [Informe y evidencia](../Phase4/ImplementationReport.md). Once objetivos verificados como prototipo y once parciales; sin cierre ni aprobación artística/balance.\n\n| ID | Objetivo original | Estado | Evidencia / qué falta |\n|---|---|---|---|\n';
for(const task of state.tasks.filter(t=>t.phase===4))section+='| '+task.id+' | '+task.text+' | '+task.statusLabel+' | [Informe F4](../Phase4/ImplementationReport.md). '+task.remaining+' |\n';
section+='\nDependencia: base técnica F3 conservada y autorización expresa del usuario para F4; F2 abierta. F5 no autorizada.\n\n';
master=master.slice(0,start)+section+master.slice(end);
master=master.replace('**Fase1 cerrada; trabajo detenido. Primera fase pendiente: Fase2, requiere autorización para continuar.**','**Fase1 cerrada; Fase2 abierta con revisión visual pendiente. Fase4 autorizada expresamente en sesión 2026-11-09 y con demostración técnica abierta a revisión.**');
fs.writeFileSync(docs[1],master);
fs.appendFileSync(docs[2],JSON.stringify({utc:now,event:'phase4-demo-ready-for-review',phase:4,closed:false,phase2Closed:false,verifiedPrototype:11,partial:11,report:base+'/ImplementationReport.md',build:build.output,edit:152,playRegression:18,nativeChecks:29,nativeExit:0})+'\n');
fs.appendFileSync(docs[3],'\n\n## 2026-11-09 — entrega técnica F4, sesión02\n\nEditMode completo152/152; primerPlay0/8 porCanvasGroup conservado; PlayF4corregido8/8 y regresión conjunta18/18. Windows03 con0errores/advertencias; nativo04 visible autorizado29/29,salida0,0errores del juego. Nativo03oculto detectó imagen negra y falló; se conserva con02. Capturas finales1280x720/1024x768,jefe/victoria abiertas. Ningún cambio de cámara para resolver ejecución oculta.\n\nEscena/datos/pruebas/harness y documentación nuevos; APIsretirada/nulosUnity/pausa/ventana saltada/HUD corregidos con respaldo. Dos hojas locales,16vistas registradas; sin generaciónAPI.3970archivos protegidos idénticos. F2/F4abiertas;11objetivosF4verificados como prototipo y11parciales; sin aprobación artística/balance niF5. Informe: ../../Phase4/ImplementationReport.md. Skills/uso/límites en asiento previo y EnvironmentAudit-20261109-02.md.\n');
fs.writeFileSync('Builds/Windows/phase4-demo-20261109-03/LEEME.md','# Edrath: El Último Mandato — demo Fase 4\n\nAbrir Edrath.exe y elegir «Demostración de combate». Copiar toda esta carpeta con Edrath_Data y UnityPlayer.dll.\n\nWASD/stick:mover; clic/RT:básico; derecho/LT:fuerte; Q/RB:especial; R/Y:trampa; Espacio/B:esquiva; Mayús/LB:parada; Esc/Start:pausa. Botones inferiores:armas. Comenzar:encuentro; Preparar recursos:antes/entre encuentros; Reiniciar ensayo:tras derrota/victoria.\n\nArte,animación y balance de ensayo; revisión humana pendiente. Progreso de combate solo de sesión. Informe del proyecto: Docs/Phase4/ImplementationReport.md. Build03, EditMode152/152, regresiónPlay18/18, nativo04 29/29, salida0.\n',{flag:'wx'});
console.log(JSON.stringify({report:base+'/ImplementationReport.md',phase4:phase.counts,total:state.counts,build:build.output,nativeChecks:29}));
