const fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib'),assert=require('node:assert/strict'),hash=require('../EnvironmentPolish/Hash.cjs');
const root=path.resolve(__dirname,'../..'),doc='Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01';const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''));const write=(p,v)=>fs.writeFileSync(path.join(root,p),typeof v==='string'?v:JSON.stringify(v,null,2)+'\n');const unzip=p=>JSON.parse(zlib.gunzipSync(fs.readFileSync(path.join(root,p))).toString('utf8'));
assert(!fs.existsSync(path.join(root,doc,'DeletionJournal.jsonl')));assert(!fs.existsSync(path.join(root,doc,'RemovalResult.json')));
const plan=read(doc+'/RemovalPlan.json'),captures=read(doc+'/CaptureRemovalFiles.json'),baseline=unzip(doc+'/IntegrityBefore.json.gz'),picturePlan=unzip(doc+'/RetiredCapturesPlan.json.gz');
function files(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(f=>f.isDirectory()?files(p+'/'+f.name):[p+'/'+f.name]);}
for(const f of baseline.sources)assert.equal(hash(path.join(root,f.path)),f.sha256,f.path);
for(const f of baseline.protected)assert.equal(hash(path.join(root,f.path)),f.sha256,f.path);
for(const f of baseline.retained){const s=fs.statSync(path.join(root,f.path));assert.equal(s.size,f.bytes,f.path);assert(Math.abs(s.mtimeMs/1000-f.mtime)<.01,f.path);if(f.path.endsWith('/Edrath.exe'))assert.equal(hash(path.join(root,f.path)),f.sha256,f.path);}
for(const group of plan.targets){const intended=unzip(group.manifest),actual=files(group.path);assert.equal(actual.length,intended.length);for(const f of intended){const s=fs.statSync(path.join(root,f.path));assert.equal(s.size,f.bytes,f.path);assert(Math.abs(s.mtimeMs/1000-f.mtime)<.01,f.path);}}
for(const f of captures)assert.equal(hash(path.join(root,f.path)),f.sha256,f.path);for(const f of picturePlan.existingImageReferences)assert(fs.existsSync(path.join(root,f)),f);
const logicalBuildBytes=plan.targets.reduce((n,f)=>n+f.logicalBytes,0),logicalCaptureBytes=captures.reduce((n,f)=>n+f.bytes,0),s=fs.statfsSync(root),freeBytes=s.bavail*s.bsize;
write(doc+'/BlockedRemoval.json',{utc:new Date().toISOString(),executed:false,reason:'Automatic review rejected the native PowerShell cleanup command before CreateProcess: blocked by policy. No further reason provided.',buildsRequested:plan.targets.map(v=>v.path),capturesRequested:captures.length,filesDeleted:0,logicalBytesDeleted:0});
write(doc+'/Verification.json',{passed:true,scope:'Nothing was deleted; prepared targets remain intact. Not a successful cleanup.',utc:new Date().toISOString(),sourceFilesHashVerified:baseline.sources.length,protectedMetadataHashVerified:baseline.protected.length,retainedBuildFilesSizeAndTimeVerified:baseline.retained.length,retainedExecutableHashesVerified:plan.keep.length,retiredTargetsStillPresent:plan.targets.length,captureHashesVerified:captures.length,existingImageReferencesPreserved:picturePlan.existingImageReferences.length,filesDeleted:0,bytesFreedByDeletion:0,freeBytesObserved:freeBytes});
const prior=read(doc+'/BeforeMetadata/Docs/DevelopmentRoadmap/CurrentTaskState.json'),state=read('Docs/DevelopmentRoadmap/CurrentTaskState.json');for(const k of Object.keys(prior))assert.deepEqual(state[k],prior[k],k);
state.phase9UnusedCleanupTask={authority:'User explicitly requests deletion of unused project files and unused images, 30/11/2026',dateLocal:'2026-11-30',phase:9,phaseClosed:false,status:'Safe list, integrity verification and manual procedure prepared; automatic removal blocked by policy; zero files deleted',report:doc+'/CleanupReport.md',manual:doc+'/ManualCleanup.md',requestedBuilds:6,requestedCaptures:captures.length,logicalBytesSelected:logicalBuildBytes+logicalCaptureBytes,deletedFiles:0,freedBytesByDeletion:0,keepBuilds:plan.keep,pending:['Manual execution of reviewed cleanup or an external change allowing the authorized operation','No Phase 9 closeout or Phase 10 start authorized by this cleanup']};write('Docs/DevelopmentRoadmap/CurrentTaskState.json',state);
const usage='Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',old=fs.readFileSync(path.join(root,doc,'BeforeMetadata',usage));assert(fs.readFileSync(path.join(root,usage)).equals(old));fs.appendFileSync(path.join(root,usage),`\n\n## 30/11/2026 — Limpieza de recursos no utilizados\n\nAutorización: usuario solicita retirar archivos/imágenes sin uso antes de terminar el primer mapa. art-asset-registry leído y aplicado para excluir todas las imágenes registradas, sin modificar estados ni ledger. unity-cli consultado; no se ejecutó Unity ni se instaló ninguna herramienta. Inventario NTFS por identidad: se conserva un primer intento inválido (DirEntry.stat devolvía inode0 en Windows); se corrige con os.stat y se repite antes de seleccionar. Lista exacta: seis builds intermedias y ${captures.length} PNG de pruebas exitosas antiguas, preservando seis referencias, arte, fuentes, resultados/fallos, galerías y comparaciones. La revisión automática rechazó la retirada nativa con «blocked by policy», antes de crear el proceso; no se eludió mediante otra herramienta. Cero archivos eliminados y cero ahorro por borrado. ${baseline.sources.length} hashes de fuentes y ${captures.length} hashes de capturas verificados; payloads conservados por conjunto/tamaño/fecha y seis hashes EXE. Evidencia: ${doc}/CleanupReport.md, ManualCleanup.md y Verification.json. Sin pruebas EditMode/PlayMode/build: no cambió el juego. Fase9 permanece abierta; Fase10 no se inicia.\n`);
write(doc+'/ManualCleanup.md',`# Retirada manual de la lista verificada

La autorización del usuario ya existe. La revisión automática de Codex bloqueó la ejecución; no se necesita volver a aprobar el alcance. Cero archivos fueron borrados por Codex.

## Procedimiento completo (seis builds y ${captures.length} capturas)

1. Cerrar Unity y cualquier Edrath.exe. No hay que modificar políticas de Windows.
2. Abrir en VS Code **Tools/Storage/ApplyUnusedCleanup_20261130.ps1** y revisar sus seis carpetas permitidas y guardas. No ejecutar los archivos de inventario ni modificar RemovalPlan.json/CaptureRemovalFiles.json.
3. Abrir una terminal **PowerShell** normal y escribir: cd C:\\Users\\Kevin\\EDRARH
4. Copiar todo el texto del archivo .ps1, pegarlo en esa terminal y pulsar Enter. Son comandos interactivos; no requiere cambiar ExecutionPolicy ni privilegios administrativos. No usar un comando alternativo con rutas generales.
5. El script comprueba referencias protegidas, hashes de cada captura, ausencia de Editor/player, rutas absolutas y ausencia de enlaces de directorio. Si algo no coincide, se detiene antes de borrar. Conservar DeletionJournal.jsonl y RemovalResult.json que genere. La ejecución repetida se rechaza para evitar confundir una retirada parcial con otra nueva.

Se retiran únicamente compilados intermedios sustituidos y PNG revisados. No hay una copia binaria adicional de esos payloads: su eliminación es definitiva y la reproducción histórica exacta no está garantizada. Se mantienen las fuentes, respaldos, resultados y distribuciones indicadas abajo.

## Alternativa por Explorador: solo las seis builds

Abrir C:\\Users\\Kevin\\EDRARH\\Builds\\Windows y seleccionar únicamente:

${plan.targets.map(v=>'- '+path.basename(v.path)).join('\n')}

Usar Shift+Supr para liberarlas directamente. Esta alternativa **solo** retira builds; las ${captures.length} capturas quedan pendientes. No ejecutar después el procedimiento completo sin actualizar su inventario, porque detectará que faltan esas carpetas y se detendrá.

## Conservar

${plan.keep.map(v=>'- '+path.basename(v)).join('\n')}

Conservar Assets, Packages, ProjectSettings, ArtDirection, todas las carpetas de respaldo y los XML/JSON/logs/informes/galerías. No retirar carpetas enteras de pruebas para borrar sus imágenes.
`);
write(doc+'/CleanupReport.md',`# Limpieza revisada — 30/11/2026

**Preparada, bloqueada al ejecutar. Cero archivos eliminados; cero GB liberados por borrado.** La revisión automática rechazó el comando nativo de PowerShell antes de CreateProcess con «blocked by policy», sin explicación adicional. No se intentó eludirla con otra herramienta de eliminación. [Procedimiento manual](ManualCleanup.md), [verificación posterior](Verification.json), [bloqueo](BlockedRemoval.json).

El usuario solicita retirar archivos e imágenes que ya no se usan antes de terminar el primer mapa. Esto no cierra Fase9 ni inicia Fase10. Se consultaron AGENTS, estado, maestro, matriz de herramientas y antecedentes de almacenamiento; el encargo actual autoriza preparar y ejecutar una limpieza segura, no borrar por antigüedad todo el contenido de otras fases.

## Selección concreta

| Elemento | Cantidad | GB lógicos seleccionados | Eliminados |
|---|---:|---:|---:|
| Builds intermedias sustituidas |6|${(logicalBuildBytes/1e9).toFixed(3)}|0|
| Capturas PNG de pruebas antiguas exitosas |${captures.length}|${(logicalCaptureBytes/1e9).toFixed(3)}|0|
| Total |${6+captures.length}|${((logicalBuildBytes+logicalCaptureBytes)/1e9).toFixed(3)}|0|

Son longitudes de archivo, no ahorro ya realizado ni necesariamente asignación física recuperable: los enlaces duros y la compresión pueden reducirla. El espacio libre observado al verificar fue ${freeBytes} bytes; no se atribuye su variación a una eliminación inexistente.

Builds seleccionadas, con manifiesto completo de tamaño/fecha/SHA256 por payload:

${plan.targets.map(v=>'- '+v.path+' — '+(v.logicalBytes/1e9).toFixed(3)+' GB; '+v.files+' archivos.').join('\n')}

Las sustituyen los recursos acumulativos actuales y las referencias retenidas. Se preservan seis distribuciones, incluidas la 20261130-07 actual, 20261130-04 de recuperación y cuatro referencias protegidas:

${plan.keep.map(v=>'- '+v).join('\n')}

Las capturas proceden de ejecuciones PlayMode exitosas antiguas del Primer Lamento y de los cuatro exteriores. Se conservan las dos ejecuciones exitosas más recientes de cada familia, todos los runs sin prueba explícita de éxito, los negativos/fallos, XML/JSON/logs y las imágenes registradas o enlazadas por documentos/galerías revisadas. Se excluyen también rutas y nombres de baseline/antes/después/comparación. La ausencia de uso dentro del juego no se infiere de una sola escena: **no se seleccionaron imágenes originales de Assets**, prefabs, modelos, materiales ni paquetes, que pueden cargarse por Resources o servir al resto de regiones.

## Integridad y límites reales

- ${baseline.sources.length} archivos fuente de Assets/Packages/ProjectSettings comparados por SHA256 con el gate vigente, sin discrepancias antes de actualizar los documentos administrativos.
- ${baseline.protected.length} documentos y ledger protegidos con SHA256 intacto. El registro de arte se usó solo para proteger recursos, sin reescritura ni aprobación artística automática.
- ${baseline.retained.length} archivos de seis distribuciones conservadas contrastados por tamaño/fecha; seis ejecutables vueltos a verificar por SHA256. Todos los cuerpos fueron inventariados con hash antes de solicitar el borrado. La comprobación posterior no se presenta como un segundo hash completo de todos los payloads.
- Seis destinos de builds y ${captures.length} capturas siguen presentes e intactos; los PNG pasan SHA256. Todas las referencias de imágenes existentes revisadas siguen presentes. No hay DeletionJournal.jsonl ni RemovalResult.json de ejecución, porque el proceso fue rechazado antes de empezar.
- El primer cálculo de asignación NTFS no fue válido: DirEntry.stat devolvía inode0 en Windows. Se conserva InitialDirEntryStat.json.gz y su resumen como diagnóstico descartado. Inventory.json.gz/SizeSummary.json corresponden a la repetición corregida con os.stat. No se usó la primera asignación para afirmar ahorro.
- Copia selectiva de estado/UsageLog en BeforeMetadata antes de añadir el resultado. Los campos históricos del estado y el contenido previo del registro de uso se conservan. No se tocan respaldos históricos, partidas personales ni configuraciones globales.

No se ejecutaron Unity, pruebas EditMode/PlayMode ni builds: no se cambió contenido del juego. Es una revisión de almacenamiento y una lista concreta lista para retirar; **no una limpieza completada**. Las pruebas y la build pendientes de la ruta al Primer Lamento conservan su estado.

## Evidencia

RemovalPlan.json lista las seis carpetas y sus referencias conservadas. Retired-*.json.gz guarda cada manifiesto. CaptureRemovalFiles.json contiene las imágenes exactas y sus hashes; RetiredCapturesPlan.json.gz conserva clasificación, runs protegidos y referencias. MetadataGuards.json protege GDD/maestro/ledger. ApplyUnusedCleanup_20261130.ps1 es el procedimiento revisable, con whitelists, rutas dentro del proyecto, guardas de reparse points, verificación previa y diario por operación. No modifica políticas de ejecución o privilegios.

Pendiente: retirada manual o cambio externo que permita ejecutar la operación ya autorizada. No se vuelve a pedir autorización ni se cuenta la lista preparada como espacio liberado.
`);
console.log(JSON.stringify({status:'Blocked before execution',filesDeleted:0,buildsSelected:6,capturesSelected:captures.length,selectedLogicalGB:(logicalBuildBytes+logicalCaptureBytes)/1e9,sourcesVerified:baseline.sources.length,retainedFilesStatVerified:baseline.retained.length,freeBytesObserved:freeBytes}));
