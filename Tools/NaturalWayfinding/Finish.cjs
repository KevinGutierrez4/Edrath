const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),hash=require('../EnvironmentPolish/Hash.cjs');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/NaturalWayfinding_20261201_01';
const [build,native]=process.argv.slice(2);assert(/^edrath-f9-cumulative-\d{8}-\d{2}$/.test(build||''));assert(/^[\w-]+$/.test(native||''));
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
const ids=['wayfinding-regression-edit-01','wayfinding-midroad-03','wayfinding-encounters-01','wayfinding-route-01','wayfinding-entrances-01','wayfinding-campaign-01'];
const runs=ids.map(id=>read(doc+'/Processes/'+id+'/NativeResult.json'));
const b=read(doc+'/Processes/'+build+'/NativeResult.json'),n=read(doc+'/Processes/player-'+native+'/NativeResult.json');
for(const r of [...runs,b,n])assert(r.success&&r.fresh&&r.nativeExitCode===0,'Passing fresh actual execution required: '+r.id);
assert.equal(n.result.failed,0);assert.equal(n.result.runtimeErrors,0);assert.equal(b.result.errors,0);
const warnings=fs.readFileSync(path.join(root,'Docs/Phase9/TripoMapIntegration_20261125_01/Runs/'+build+'-messages.txt'),'utf8').split(/\r?\n/).filter(s=>s.startsWith('Warning:'));
assert.equal(warnings.length,b.result.warnings);assert(warnings.every(s=>s.includes('CanonicalVeldrathGrove.cs')&&s.includes('CS0618')));
fs.writeFileSync(path.join(root,doc,'BuildWarnings.json'),JSON.stringify({utc:new Date().toISOString(),count:warnings.length,warnings,unchangedSourceEvidence:'SourceScope.json'},null,2),{flag:'wx'});
const gate=read(doc+'/BuildGate.json'),scope=read(doc+'/SourceScope.json');assert(scope.passed);
for(const guard of read('Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01/MetadataGuards.json'))if(guard.path!=='ArtDirection/assets.jsonl')assert.equal(hash(path.join(root,guard.path)),guard.sha256,guard.path);
const transients=new Set(['Assets/Resources/PerformanceTestRunInfo.json','Assets/Resources/PerformanceTestRunInfo.json.meta','Assets/Resources/PerformanceTestRunSettings.json','Assets/Resources/PerformanceTestRunSettings.json.meta']);
const drift=gate.sources.filter(f=>!fs.existsSync(path.join(root,f.path))||hash(path.join(root,f.path))!==f.sha256).map(f=>f.path);
assert(drift.every(p=>transients.has(p)),'Persistent source drift since tested build gate: '+drift.join(','));
for(const name of ['NaturalWayfindingBefore_20261201_01','NaturalWayfindingDeliveryBefore_20261201_01','NaturalWayfindingMidroadBefore_20261201_01']){
 const base='.phase-backups/'+name;
 const manifests=['Manifest.json',...(name==='NaturalWayfindingBefore_20261201_01'?['AcceptanceManifest.json']:[])];
 for(const file of manifests){const m=read(base+'/'+file);for(const f of m.files||m)assert.equal(hash(path.join(root,base,f.path)),f.sha256);}
}
const edit=+runs[0].result.passed,play=runs.slice(1).reduce((s,r)=>s+(+r.result.passed),0);
const imagePaths=[];function images(p){if(!fs.existsSync(path.join(root,p)))return;for(const e of fs.readdirSync(path.join(root,p),{withFileTypes:true})){const q=p+'/'+e.name;if(e.isDirectory())images(q);else if(q.endsWith('.png'))imagePaths.push(q);}}
images(doc+'/Play');images(doc+'/Players/'+native);
const escape=s=>s.replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('"','&quot;');
const ownImages=imagePaths.filter(p=>p.includes('/Play/')||p.includes('/NaturalWayfinding/'));
function caption(p){const sidecar=path.join(root,p.replace(/\.png$/,'.json'));const frame=fs.existsSync(sidecar)?read(p.replace(/\.png$/,'.json')):{};return (frame.fits===false?'FALLO DE ENCUADRE CONSERVADO — ':'Captura técnica — ')+(frame.observation||'Encuadre inicial')+' — '+p;}
fs.writeFileSync(path.join(root,doc,'Gallery.html'),'<!doctype html><meta charset="utf-8"><title>Veldrath — orientación</title><style>body{background:#18201d;color:#eee;font:16px system-ui;max-width:1400px;margin:auto}img{width:100%}figure{margin:24px 0}a{color:#bfe0be}</style><h1>Orientación natural de Veldrath</h1><p>Capturas reales fuera de pantalla. Las vistas iniciales y las intermedias se conservan. No constituyen aceptación artística humana.</p>'+ownImages.map(p=>'<figure><a href="'+escape(path.relative(path.join(root,doc),path.join(root,p)).replaceAll('\\','/'))+'"><img loading="lazy" src="'+escape(path.relative(path.join(root,doc),path.join(root,p)).replaceAll('\\','/'))+'"></a><figcaption>'+escape(caption(p))+'</figcaption></figure>').join('\n'),{flag:'wx'});
const lines=[
'# Objetivo 3 — Orientación natural de Veldrath',
'',
'Integrado en la campaña existente mediante VeldrathLandscapeFinish. Fase9 abierta, Fase2 sin cambios y Fase10 sin iniciar. Revisión humana pendiente.',
'',
'## Implementación',
'',
'Diez señales adicionales reutilizan la flecha, poste y materiales existentes. Se rellenan huecos largos de orientación hacia Arboleda de los Susurros, Catacumbas del Polen Negro y Santuario de las Raíces. Se conservan las tres guías del Primer Lamento sin duplicarlas. Los cuatro destinos se inspeccionan; ninguna colocación omitida.',
'',
'La distancia restante se calcula sobre el camino real y su aproximación a la entrada; la flecha sigue su tangente. Separación objetivo125m, hasta8 señales nuevas por ruta; búsqueda lateral fuera de caminos, obstáculos y encuentros. No se garantiza una separación exacta tras ajustar un candidato para evitar obstáculos. Configuración MaximumGuideGap en el propietario existente. Sin nuevos gestores de campaña, colisiones, materiales, mallas, paquetes ni dependencias. Se reutiliza la protección visual CanonicalWorldLabel existente, con su actualización de visibilidad; la clase de distribución no tiene Update.',
'',
'## Archivos',
'',
...scope.changedExisting.map(p=>'- '+p),
...scope.added.map(p=>'- '+p),
'',
'Herramientas y ejecutores: Tools/NaturalWayfinding/. Evidencia y metadatos: este directorio, CurrentTaskState.json, UsageLog.md y registro artístico append-only. Respaldos: .phase-backups/NaturalWayfindingBefore_20261201_01, NaturalWayfindingMidroadBefore_20261201_01 y NaturalWayfindingDeliveryBefore_20261201_01. SHA256 de respaldos y alcance verificados en DeliveryVerification.json y SourceScope.json. La escena guardada y los datos de carreteras/encuentros permanecen iguales a la línea base.',
'',
'## Pruebas realmente ejecutadas',
'',
'| Grupo | Aprobadas | Fallidas |',
'|---|---:|---:|',
...runs.map(r=>'| '+r.id+' | '+r.result.passed+' | '+r.result.failed+' |'),
'| Ejecutable '+native+' | '+n.result.passed+' | '+n.result.failed+' |',
'',
'Total final: '+edit+' EditMode y '+play+' PlayMode; cero omitidas. La ejecución inicial de6 pruebas y la primera vista de entrada repiten casos posteriormente ampliados y no se suman otra vez. Cada ejecución conserva Launch.json, Editor.log/Player.log, XML o resultado nativo y NativeResult.json con proceso, tiempos, frescura y salida.',
'',
'Geometría: curvas, proyección horizontal, puntos repetidos, unión con acceso, preservación de fuentes, separación y presupuestos inválidos. Campaña: diez colocaciones, cuatro destinos, recorridos locales del motor, flechas, visibilidad real del guard de etiquetas, pausa, ciclo de activación, XP/progreso. Regresión: encuentros, ruta completa del Primer Lamento, exteriores, cuatro accesos y campaña regional.',
'',
'Build Windows x64 acumulativa: **'+build+'**, BuildReport '+b.result.result+', '+b.result.errors+' errores y '+b.result.warnings+' advertencias. Son CS0618 de CanonicalVeldrathGrove.cs:44, archivo sin cambios respecto de la línea base; detalle en BuildWarnings.json. Recibo real en Processes/'+build+'/NativeResult.json y mensajes en ../TripoMapIntegration_20261125_01/Runs/'+build+'-messages.txt. Ejecutable: ../../../Builds/Windows/'+build+'/Edrath.exe. Las builds anteriores y el intento parcial02 permanecen conservados; ese intento parcial no debe utilizarse como build completa.',
'',
'Ejecutable: '+n.result.passed+' comprobaciones aprobadas, '+n.result.failed+' fallidas y '+n.result.runtimeErrors+' errores runtime. Verifica las funciones acumulativas existentes y las señales nuevas. La revisión anterior de encuentros con901 aprobadas/3 fallidas se conserva como historia; esta ejecución actual es independiente. Fuente ensayada fijada por BuildGate.json; la diferencia posterior se limita a metadatos generados del paquete de pruebas.',
'',
'## Fallos iniciales y ampliación de evidencia',
'',
'wayfinding-edit-01 terminó con salida1 por CS1503 en una aserción nueva: Does.Not.Contain seleccionaba una sobrecarga string para Vector3. No llegó a ejecutar las seis pruebas. Se conservó la fuente fallida, se cambió a Array.IndexOf y se repitió:6/6; la regresión posterior61/61 incorpora esos mismos seis casos. No se corrigió el juego para satisfacer esa aserción.',
'',
'wayfinding-play-01 pasó y produjo tres vistas cercanas a la ciudad. La inspección mostró que no bastaban para valorar las señales intermedias: se respaldó y modificó solo el diagnóstico dedicado para elegir una señal central de cada sendero y registrar las diez posiciones. wayfinding-midroad-01 pasó, pero encuadraba el poste detrás de la silueta del jugador. Se respaldó NaturalWayfindingAcceptance en NaturalWayfindingAcceptance.before-framing.cs.txt y se cambió únicamente la orientación de observación del diagnóstico para seguir el camino. **wayfinding-midroad-02 falló:0 aprobadas/1 fallida, salida2**, porque la etiqueta lateral de Catacumbas queda fuera del área central28–72% protegida del HUD al mirar solo al frente. Su XML, captura negativa, JSON y código de diagnóstico se conservan (NaturalWayfindingAcceptance.failed-road-view.cs.txt). No se redujo ni desactivó ese guard. El diagnóstico final comprueba las vistas normales de órbita: frente del camino, medio giro hacia el cartel y mirada al cartel, e informa cuál necesitó en cada JSON. wayfinding-midroad-03 pasó con esta comprobación de lectura al mirar. No se cambió ningún propietario de cámara ni la distribución jugable después de la regresión61/8. El ejecutable repite la aceptación compartida final y comprueba las señales iniciales. Los resultados fallidos no se cuentan como aprobados.',
'',
'La recuperación de espacio, el rechazo automático de borrado y la eliminación manual confirmada de PlayerDataCache están documentados en [RecoveryReport.md](../../DevelopmentRoadmap/SpaceRecovery_20261201_01/RecoveryReport.md). Compresión de builds:10195 hashes idénticos. No se eliminaron otras imágenes, documentos, respaldos ni builds.',
'',
'## Límites y revisión humana',
'',
'Las vistas son renders de la cámara real fuera de pantalla, sin traer Unity al frente. Las etiquetas laterales pueden requerir girar hacia el poste para entrar en el área protegida del HUD; no se certifica lectura de todas ellas mirando solo al frente. Las pruebas usan posiciones iniciales explícitas y recorridos locales con el motor; no representan un jugador encontrando su camino sin ayuda ni victorias humanas. Las comprobaciones de combate acumulativas contienen fixtures dirigidos, como documentan los Scope.txt anteriores. No se certifican rendimiento de ventana normal, facilidad de orientación, balance ni aceptación artística. El límite de señales reduce trabajo añadido, pero no sustituye una medición de CPU/GPU.',
'',
'No se alteraron cámara, protagonista, controles, armas, árboles2D, GDD, paquetes ni URP global. Registro artístico de capturas: candidatos, con hashes y linaje; validación acotada a esta evidencia, no auditoría global del ledger.',
'',
'## Cómo probar',
'',
'Ejecutar la build indicada, entrar por el flujo normal de campaña y salir de la ciudad hacia los cuatro destinos. En Arboleda, Catacumbas y Santuario comprobar las confirmaciones iniciales e intermedias, el sentido de la flecha y la distancia restante; en Primer Lamento comprobar las tres señales conservadas. Probar pausa/reanudación, encuentros, entrada/retorno y conservación de progreso. En Editor abrir Boot y usar campaña normal. [Galería](Gallery.html).',
'',
'Pendiente: aprobación humana de legibilidad, densidad, encaje estético y orientación; medición de rendimiento en ventana normal. No se cierra Fase9 ni se inicia Fase10.'
];
fs.writeFileSync(path.join(root,doc,'ImplementationReport.md'),lines.join('\n')+'\n',{flag:'wx'});
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(statePath),before=JSON.parse(JSON.stringify(state));
state.phase9NaturalWayfindingTask={...state.phase9NaturalWayfindingTask,updatedUtc:new Date().toISOString(),status:'Integrated and technically verified in fresh EditMode, PlayMode and cumulative Windows player; human navigation/visual review pending',report:doc+'/ImplementationReport.md',gallery:doc+'/Gallery.html',build:'Builds/Windows/'+build+'/Edrath.exe',tests:{edit,play,native:n.result.passed,runtimeErrors:n.result.runtimeErrors,buildErrors:b.result.errors,buildWarnings:b.result.warnings},pending:['Human visual and navigation acceptance','Normal-window performance review','Phase9 open; Phase2 unchanged; Phase10 not started']};
state.phase9PurposefulEncountersTask.supersedingCumulativeValidation={report:doc+'/ImplementationReport.md',build:'Builds/Windows/'+build+'/Edrath.exe',nativePassed:n.result.passed,nativeFailed:n.result.failed,note:'Previous blocked execution retained as dated history; current combined campaign now rebuilt and verified.'};
for(const key of Object.keys(before))if(!['phase9NaturalWayfindingTask','phase9PurposefulEncountersTask'].includes(key))assert.deepEqual(state[key],before[key]);
const tmp=path.join(root,statePath+'.wayfinding-delivery.tmp');fs.writeFileSync(tmp,JSON.stringify(state,null,2)+'\n',{flag:'wx'});JSON.parse(fs.readFileSync(tmp));fs.renameSync(tmp,path.join(root,statePath));
fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'),'\n\n## Objetivo3 — entrega verificada\n\n'+edit+' EditMode, '+play+' PlayMode y '+n.result.passed+' comprobaciones nativas actuales; '+b.result.errors+' errores y '+b.result.warnings+' advertencias de build. Skills game-designer, unity-3d-level, unity-debug y art-asset-registry (ledger-schema/workflow). Capturas candidatas, linaje y verificación acotada; sin aprobación artística automática. Fallo inicial CS1503 de test, corrección y repetición conservados. Respaldo y alcance SHA256. Informe: '+doc+'/ImplementationReport.md. No nuevas dependencias, modelos remotos, API ni créditos. Fase9 abierta, Fase2 conservada y Fase10 no iniciada.\n');
fs.appendFileSync(path.join(root,'Docs/Phase9/PurposefulEncounters_20261201_01/ImplementationReport.md'),'\n\n## Validación acumulativa posterior\n\nEl bloqueo de espacio anterior queda como historia. La campaña combinada con orientación natural se compiló y verificó en '+build+', con '+edit+' EditMode, '+play+' PlayMode y '+n.result.passed+' comprobaciones nativas actuales. [Informe, evidencias y límites](../NaturalWayfinding_20261201_01/ImplementationReport.md).\n');
const disk=fs.statfsSync(root);
const proof={passed:true,utc:new Date().toISOString(),edit,play,native:n.result.passed,build,sourceFiles:gate.sources.length,persistentSourceDrift:0,generatedTestMetadataDrift:drift,backupHashesVerified:true,phase9Open:true,humanArtApproved:false,images:ownImages.length,freeBytesAtDelivery:disk.bavail*disk.bsize,playerDataCacheRegenerated:fs.existsSync(path.join(root,'Library/PlayerDataCache'))};
fs.writeFileSync(path.join(root,doc,'DeliveryVerification.json'),JSON.stringify(proof,null,2),{flag:'wx'});console.log(JSON.stringify(proof));
