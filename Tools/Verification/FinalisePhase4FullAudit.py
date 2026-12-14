from pathlib import Path
import json,hashlib,xml.etree.ElementTree as ET,collections,statistics,re
ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/FullAudit-20261113-01'
BACKUP=ROOT/'.phase-backups/Phase4FullAudit_Before_20261113_01'
BUILD='phase4-full-audit-build-20261113-02'
NATIVE='native-full-audit-02'
def load(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,x):p.write_text(json.dumps(x,ensure_ascii=False,indent=2),encoding='utf8')
def test(identifier):
    x=load(BASE/(identifier+'-exit.json'));assert x['exitCode']==0 and x['freshXml'] and x['result']=='Passed'
    assert all(x[k]=='0' for k in ('failed','skipped','inconclusive')) and int(x['passed'])>0
    root=ET.parse(BASE/(identifier+'.xml')).getroot();cases=list(root.iter('test-case'))
    assert len(cases)==int(x['total']) and all(c.get('result')=='Passed' for c in cases)
    return {k:v for k,v in x.items() if k!='generatedEvidence'},cases
def main():
    edit,_=test('phase4-audit-edit-03');play,cases=test('phase4-audit-play-02');targeted,_=test('phase4-audit-api-d3d11-01')
    build=load(BASE/(BUILD+'-build.json'));assert build['success'] and build['errors']==0
    native=load(BASE/NATIVE/'exit.json');combat=load(BASE/NATIVE/'checks.json');extra=load(BASE/NATIVE/'audit-extra.json')
    assert native['success'] and native['exitCode']==0 and all(c['passed'] for c in combat['checks']+extra['checks'])
    assert native['checks']==len(combat['checks'])+len(extra['checks']) and len(extra['windows'])==9
    snapshot=load(BASE/'ProtectedSnapshot.json');changed=[]
    for f in snapshot:
        p=ROOT/f['path'];assert p.is_file(),f['path']
        if sha(p)!=f['sha256']:changed.append(f['path'])
    allowed={'Assets/Game/Scripts/Phase4/Runtime/ArenaHud.cs','Assets/Game/Scripts/Phase4/Runtime/CombatStatusReceiver.cs','Assets/Game/Scripts/Phase4/Tests/PlayMode/EnemyVisualJourneyTests.cs','Assets/Game/Scripts/Phase4/Tests/PlayMode/EnemyCoordinationJourneyTests.cs'}
    assert set(changed)==allowed,changed
    manifest=load(BACKUP/'Manifest.json')
    for f in manifest:assert sha(BACKUP/f['path'])==f['sha256'],f['path']
    for canonical in ('AGENTS.md','.gitignore','Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md'):
        assert sha(ROOT/canonical)==next(f['sha256'] for f in manifest if f['path']==canonical),canonical
    previous=load(BASE/'PreviousBuildSnapshot.json')
    for f in previous:assert sha(ROOT/f['path'])==f['sha256'],f['path']
    builds=load(BASE/'AllBuildsInventory.json')
    for f in builds:
        p=ROOT/f['path'];assert p.is_file() and p.stat().st_size==f['bytes'] and p.stat().st_mtime_ns==f['mtimeNs'],f['path']
    approval=load(ROOT/'Docs/Phase4/Evidence/CartoonFXCombatIntegration/HumanArtisticApproval.json');assert len(approval['effects'])==20
    approved_files=0
    for e in approval['effects']:
        for f in e['files']:assert sha(ROOT/f['path'])==f['sha256'];approved_files+=1
    vendor=load(ROOT/'Docs/Phase4/Evidence/CartoonFXSelection/PackageInventory.json');payloads=0
    for f in vendor['assets']:
        if not f['imported']:continue
        if f.get('bytes',0)>0:assert sha(ROOT/f['path'])==f['sha256'];payloads+=1
        assert sha(ROOT/(f['path']+'.meta'))==f['sha256.meta']
    regression_source=load(BASE/'phase4-audit-play-02-source.json')
    regression_differences=[f['path'] for f in regression_source if sha(ROOT/f['path'])!=f['sha256']]
    helper='Assets/Game/Scripts/Phase4/Runtime/Phase4AuditScenario.cs'
    assert regression_differences==[helper] or set(regression_differences)=={helper},regression_differences
    before_api=BASE/'BeforeAuditApiCleanup/Phase4AuditScenario.cs'
    assert sha(before_api)==next(f['sha256'] for f in regression_source if f['path']==helper)
    assert before_api.read_bytes().replace(b'Object.FindObjectsByType<ArenaHud>(FindObjectsSortMode.None)',b'Object.FindObjectsByType<ArenaHud>()')==(ROOT/helper).read_bytes()
    sources=[load(BASE/(identifier+'-source.json')) for identifier in ('phase4-audit-api-d3d11-01','phase4-audit-edit-03',BUILD)]
    for snapshot_source in sources:
        for f in snapshot_source:assert sha(ROOT/f['path'])==f['sha256'],f['path']
    original={f['path'] for f in snapshot};new_assets=[p.relative_to(ROOT).as_posix() for p in (ROOT/'Assets').rglob('*') if p.is_file() and p.relative_to(ROOT).as_posix() not in original]
    counts=collections.Counter(c.get('fullname').rsplit('.',1)[0] for c in cases)
    receipt={'edit':edit,'play':play,'native':native,'build':build,'existingAssetsModified':changed,'newAssets':new_assets,'sourceResourcesCompared':len(snapshot),'sourceResourcesUnchanged':len(snapshot)-len(changed),'backupFilesVerified':len(manifest),'latestPreviousBuildFilesSha256Verified':len(previous),'allPreviousBuildInventoryEntriesUnchanged':len(builds),'approvedVariantsUnchanged':20,'approvedAppearanceFilesVerified':approved_files,'vendorPayloadsUnchanged':payloads,'finalTestsBuildAndDiskSourcesMatch':True,'caseCountsByClass':dict(counts),'nativePngs':len(list((BASE/NATIVE).glob('*.png'))),'phase4':'ABIERTA','phase2':'SIN CAMBIOS, ABIERTA','phase5':'NO INICIADA','humanArtisticBalanceAcceptance':'PENDIENTE'}
    receipt['targetedAfterAuditApiCleanup']=targeted
    receipt['editorShutdownFinding']={'module':'D3D12Core.dll','processExit':3221225477,'affectedRuns':['phase4-audit-hud-before-01','phase4-audit-api-after-01','phase4-audit-api-after-02'],'dx11Diagnostic':'phase4-audit-api-d3d11-01','defaultGraphicsApiChanged':False,'rootCauseIsolated':False,'status':'PENDIENTE DE ESTABILIDAD DEL EDITOR DX12; no crash observed in audited native players'}
    receipt['fullRegressionFollowupDifference']={'path':helper,'gameplayChanged':False,'change':'Removed obsolete sort argument from audit-only HUD instance-count query; targeted tests and native repeated.'}
    registry=load(BASE/'RegistryAcceptance.json');assert registry['newRecordStatus']=='diagnostic' and registry['originalLedgerPrefixPreserved']
    receipt['diagnosticArtRegistry']=registry
    write(BASE/'Acceptance.json',receipt)
    rel='Evidence/FullAudit-20261113-01/'
    rows=['# Auditoría integral de Fase 4 — Combate y enemigos','',
        '2026-11-13 · Unity 6000.5.5f1 · URP 17.5.0 · Cinemachine 3.1.7. **Fase 4 ABIERTA; Fase 2 abierta sin cambios; Fase 5 NO INICIADA.**','',
        'Se ejecutaron pruebas nuevas sobre el código y escena actuales. El resultado técnico corresponde a la demostración existente, no al contenido regional completo ni a una aprobación artística o de dificultad. Se corrigieron dos errores de Fase 4 reproducidos con pruebas fallidas conservadas: referencias/barras de HUD retenidas al reiniciar y daño de veneno en el límite de pausa. No se reemplazaron sistemas, paquetes, arte aprobado o cámara.','',
        '## Fuentes y alcance inspeccionado','',
        'Consultados AGENTS, CurrentTaskState, checklist definitivo vigente y su original enlazado, GDD v3 conservado y PhaseToolsMatrix. Leídos los informes de IA, ataques, presentación, balance, coordinación e integración Cartoon FX; contrastados selección/auditoría artística y aprobación humana de veinte variantes. El maestro conserva el estado de prototipo y las tareas parciales: esta auditoría no modifica su canon, sus contadores ni las puertas de cierre.','',
        'Inspeccionados Phase4CombatDemo.unity, sus ocho perfiles y cuatro oleadas, bibliotecas de presentación/efectos/balance y NavMesh; EnemyBrain, EnemyPerception, EnemyLocomotion, EnemyCombatObserver, EnemyTacticalDecision, ArenaDirector y su coordinación, EnemyAttackController, EnemyDefense, CombatStatusReceiver, EnemyPresentation, EnemySpriteMotion, EnemyVisualEffects, ArenaHud, CombatFxLibrary/Director/Actor/Pool y WeaponCombat/WeaponWorld. CharacterActions, CharacterVitals, controles y binding del protagonista se consultaron sin modificarlos. [Índice de informes]('+rel+'ReportsInspectionIndex.json), [archivos y versiones]('+rel+'TechnicalInspection.json).','',
        '## Estado de las seis mejoras','',
        '| Mejora | Estado técnico actual | Evidencia y límite |','|---|---|---|',
        '| 1. IA | Verificada en la arena | Doce recorridos de IA: patrulla/espera, cono/rango/cobertura, persecución, memoria congelada, investigación, retorno, interrupción, pausa/muerte, ruta parcial, falta de progreso y recuperación. No certifica nuevos terrenos ni vuelo volumétrico. |',
        '| 2. Ataques | Verificados en integración | Trece recorridos de ataques y los de armas/balance: selección legal, preparación antes del daño, dirección comprometida, ventana activa, recuperación, enfriamientos, cancelación/muerte y proyectiles. Los tiempos no se aceleraron para aprobar pruebas. |',
        '| 3. Presentación | Verificada técnicamente; arte humano pendiente | Siete pruebas visuales ejecutadas ahora en segundo plano: ocho perfiles/ocho vistas, poses, pasos reales/apoyo, reacción, tinte, aturdimiento, pausa, cadáver y límites de partículas. Animación procedimental sobre los sprites existentes; no clips nuevos dibujados. |',
        '| 4. Balance/dificultad | Reglas verificadas; dificultad humana pendiente | Modelos y recorridos de las cuatro armas, resistencias física/mágica, defensa, precisión/crítico, veneno, curación, separación, corona y vulnerabilidad del jefe. Objetivos controlados/modelos no equivalen a una partida humana con presión. |',
        '| 5. Coordinación | Verificada con decisiones reales | Diez recorridos: observación demorada y visible, cobertura, contraataque tras esquiva/parada, prioridades, dos/cinco solicitantes, línea aliada, apoyo/cambio de aliado, cancelación y grupo mixto. Equidad condicionada a elegibilidad. |',
        '| 6. Cartoon FX | Veinte variantes aprobadas e integración verificadas | Biblioteca/hashes, seis recorridos de combate/FX y ejecutable: cuatro armas con básico/fuerte/especial, contacto real, defensa/parada/crítico, estados, ocho perfiles, Custodio, pausa, muerte y limpieza. Apariencias originales aprobadas sin cambios. |','',
        '## Pruebas realmente ejecutadas','',
        '| Ejecución | Resultado | Evidencia |','|---|---|---|',
        '| EditMode inicial | 17/17, salida 0 | [XML]('+rel+'phase4-audit-edit-01.xml) |',
        '| HUD antes de corregir | 0/1; retención reproducida | [XML fallido]('+rel+'phase4-audit-hud-before-01.xml) |',
        '| HUD después de corregir | 1/1, salida 0 | [XML]('+rel+'phase4-audit-hud-after-01.xml) |',
        '| Primera integración/regresión | 82/82, salida 0; incluye siete pruebas visuales | [XML]('+rel+'phase4-audit-play-01.xml) |',
        '| Límite de pausa/veneno antes de corregir | 0/1; tick durante pausa reproducido | [XML fallido]('+rel+'phase4-audit-poison-before-01.xml) |',
        '| Repetición dirigida HUD + pausa/veneno | 2/2, salida 0 | [XML]('+rel+'phase4-audit-integration-after-01.xml) |',
        '| EditMode tras correcciones de combate | 18/18, salida 0 | [XML]('+rel+'phase4-audit-edit-02.xml) |',
        f'| EditMode final tras limpieza de API de auditoría | **{edit["passed"]}/{edit["total"]}**, salida 0 | [XML]('+rel+'phase4-audit-edit-03.xml) |',
        f'| PlayMode final integrado/regresión | **{play["passed"]}/{play["total"]}**, salida 0 | [XML]('+rel+'phase4-audit-play-02.xml) |',
        '| Repeticiones del ejecutor, Editor D3D12 | 2/2 en cada XML; ambas salidas 3221225477, NO ejecuciones limpias | [Salida 01]('+rel+'phase4-audit-api-after-01-exit.json), [salida 02]('+rel+'phase4-audit-api-after-02-exit.json) |',
        f'| Diagnóstico puntual del ejecutor, Editor D3D11 | **{targeted["passed"]}/{targeted["total"]}**, salida 0 | [XML]('+rel+'phase4-audit-api-d3d11-01.xml) |',
        f'| Ejecutable Windows | **{native["checks"]} comprobaciones** ({native["combatChecks"]} combate/FX y {native["auditChecks"]} HUD/limpieza/pausa/rendimiento), salida {native["exitCode"]} | [Resultado]('+rel+NATIVE+'/result.json), [combate]('+rel+NATIVE+'/checks.json), [auditoría adicional]('+rel+NATIVE+'/audit-extra.json) |','',
        'Los XML finales seleccionados no tienen pruebas omitidas ni inconclusas. Cada ejecución usa ID/directorio nuevos, XML fresco, log, código de salida y snapshot de fuentes. Las repeticiones no se suman como pruebas diferentes. Se detectaron tres cierres anómalos del Editor: primero tras el caso HUD fallido y después en dos repeticiones que habían escrito XML 2/2. Esas dos ejecuciones NO se cuentan como limpias. Windows registra excepción 0xc0000005 en D3D12Core.dll. El mismo código aprobó el diagnóstico 2/2 con salida 0 al usar D3D11 solo en ese proceso. Esto ayuda a acotar el problema al contexto gráfico de cierre, pero no demuestra una causa raíz ni una reparación de D3D12. [Eventos de Windows]('+rel+'WindowsEditorExitDiagnostics.json). La regresión completa 83/83 sí terminó con salida 0 usando el backend configurado.','',
        'La selección cubre Fase 4 más regresión de armas, colisiones, entrada y un caso de entrada del flujo base. No se afirma ejecutar toda la auditoría de Fase 1/Fase 2 ni todas las pruebas de interfaz histórica. Las siete pruebas de presentación de Fase 4 sí se ejecutaron de nuevo: ya no se excluyen por falta de foco. Entrada virtual y botones del HUD se verifican por sus contratos reales; mando físico, clic físico y Alt+Tab requieren revisión humana.','',
        '## Fallos y correcciones','',
        '1. **Retención del HUD:** las barras de enemigos muertos solo se ocultaban. Sus jerarquías y claves permanecían hasta descargar la escena. ArenaHud elimina ahora las barras de actores muertos/desactivados/destruidos y sus referencias; evita recrearlas para actores inactivos. La prueba reproduce el fallo inicial y luego verifica tres reinicios, contadores de suscripciones del mundo hostil, ausencia de proyectiles/trampas/FX y premios únicos. También recorre los cuatro sectores mediante los botones existentes y comprueba barra/fase del Custodio, victoria, derrota y reinicio.','',
        '2. **Veneno al pausar:** Update podía ejecutar un tick ya vencido con timeScale=0. CombatStatusReceiver comprueba ahora pausa antes de procesar el tick. La prueba fija únicamente el vencimiento en el escenario de ensayo, observa la salud real en pausa y exige exactamente un tick pendiente al reanudar. Daño, duración, intervalo y reglas de aplicación no cambian.','',
        '3. **Instrumentación visual:** los WaitForEndOfFrame antiguos impedían el modo batch. Ahora se utiliza render explícito sobre un target temporal restaurado en finally y un muestreador posterior a LateUpdate para medir pies/pose coherentemente. Se mantiene el camino anterior para ejecuciones con ventana. El observador de las fotografías se coloca lateralmente para no tapar al enemigo; solo se mueve al jugador de ensayo, sin modificar la cámara. La hoja del jefe espera a que termine su transición configurada antes de preparar el ataque de fase dos.','',
        '4. **Instrumentación de coordinación:** una espera fija podía acabar entre confirmación de una esquiva/parada y el siguiente tick de decisión. La prueba observa ahora la transición real a CounterWindow con timeout, conservando sus exigencias de no iniciar otro ataque y no cambiar el objetivo comprometido. No se modifica el cerebro ni la duración de esa ventana.','',
        '5. **API del ejecutor nuevo:** la primera build aprobó el recorrido nativo con 315 comprobaciones, pero emitió dos CS0618 por el argumento FindObjectsSortMode de la consulta que cuenta HUD. Se retiró únicamente ese argumento obsoleto. Después se repitieron EditMode, los dos casos afectados del ejecutor y el recorrido nativo sobre una build nueva. El código de combate permanece idéntico al de la regresión 83/83; esa diferencia del ejecutor se conserva y coteja con la versión anterior completa. La build 01 y su resultado permanecen disponibles.','',
        '6. **Estabilidad de cierre del Editor, pendiente:** el módulo D3D12Core.dll aparece en los eventos de Windows de los tres procesos anómalos. No se actualizaron motor, controladores ni paquetes, ni se cambió la API gráfica guardada del proyecto o del juego. El diagnóstico utiliza únicamente el argumento oficial [-force-d3d11 de Unity 6000.5](https://docs.unity.com/en-us/engine/6000.5/manual/unity-editor/command-line-arguments/editor). No se presenta como reparación del juego ni se ocultan las salidas fallidas. La estabilidad de cierre del Editor D3D12 queda pendiente; los ejecutables auditados conservan el backend del proyecto.','',
        'No se detectaron otras regresiones en la selección final ejecutada. Esto no prueba ausencia universal de errores fuera de esos escenarios.','',
        '## Compilación y ejecutable','',
        f'Windows x64, build de desarrollo: **{build["errors"]} errores, {build["warnings"]} advertencias**, {build["bytes"]} bytes. [Resumen de Unity]('+rel+BUILD+'-build.json), [log]('+rel+BUILD+'.log). La compilación se realiza en la copia aislada tras restaurar allí Assets/Packages/ProjectSettings desde el proyecto. Después se copia la carpeta completa a un destino nuevo; las fuentes de las repeticiones finales, la build y el disco se cotejan por hash. La única diferencia respecto al snapshot de 83/83 es la llamada de API del ejecutor descrita arriba.','',
        '[Ejecutable nuevo](../../Builds/Windows/'+BUILD+'/Edrath.exe) → **Demostración de combate → Comenzar**. El recorrido nativo arranca desde Boot/menú, usa la escena real, ejecuta las cuatro armas y sus modalidades, recibe ataques de los ocho perfiles, comprueba defensa/parada/esquiva/crítico/estados y ambas fases del jefe, recorre cuatro encuentros, pausa/reanuda, muere/reinicia y vuelve al menú. Persistencia aislada bajo la evidencia; arsenal original restaurado y ausencia de pool/HUD de combate al salir. Los objetivos se controlan en los escenarios de contacto y recompensas; las ventanas de rendimiento usan IA activa con salud del receptor repuesta para observarla. No son partidas ganadas por una persona.','',
        '## Rendimiento y estabilidad','',
        'Nueve ventanas nuevas de escena viva: normal/resistente; distancia/veneno/apoyo; Custodio en fase dos. Tres repeticiones por situación, 30 fotogramas de calentamiento y 90 muestras. El catálogo de contadores procede de ese ejecutable; los ausentes/siempre cero quedan identificados, no se interpretan como coste nulo. Instrumento: Windows batchmode con dispositivo gráfico real, build de desarrollo, límite solicitado de 60 FPS solo durante la medición; se restaura al terminar. No equivale a una certificación de GPU o presentación en monitor. La fila de intervalo entre frames incluye esperas/límite del instrumento. Los marcadores de hilo pueden incluir esperas y coste de instrumentación.','',
        '| Situación | Intervalo mediana ms (mediana de 3) | p95 ms (mediana de 3) | Máximo ms | Nuevos ataques | FX iniciados |','|---|---:|---:|---:|---:|---:|']
    for name in dict.fromkeys(w['situation'] for w in extra['windows']):
        ws=[w for w in extra['windows'] if w['situation']==name];ms=[next(m for m in w['metrics'] if m['name']=='frame interval') for w in ws]
        rows.append(f'| {name} | {statistics.median(m["median"] for m in ms):.3f} | {statistics.median(m["p95"] for m in ms):.3f} | {max(m["max"] for m in ms):.3f} | {sum(w["attacks"] for w in ws)} | {sum(w["fxPlayed"] for w in ws)} |')
    rows += ['','Asignaciones del instrumento/escena (no atribuidas exclusivamente a un sistema):','', '| Situación | GC bytes/frame mediana (mediana de 3) | GC p95 bytes/frame (mediana de 3) | Pico GC bytes/frame |','|---|---:|---:|---:|']
    for name in dict.fromkeys(w['situation'] for w in extra['windows']):
        ms=[m for w in extra['windows'] if w['situation']==name for m in w['metrics'] if m['name']=='GC Allocated In Frame' and m['status']=='available']
        if ms:rows.append(f'| {name} | {statistics.median(m["median"] for m in ms):.0f} | {statistics.median(m["p95"] for m in ms):.0f} | {max(m["max"] for m in ms):.0f} |')
    rows += ['','El hilo principal ronda el intervalo limitado por espera; no se interpreta como 16 ms de trabajo activo. Render Thread/Draw Calls no estuvieron disponibles en el primer ejecutable y Triangles quedó siempre cero: un contador cero no certifica ausencia de coste GPU. Las capturas se renderizan explícitamente fuera de las ventanas de medición. Existe asignación administrada durante combate; no se declara un resultado sin GC ni se atribuyen sus bytes a partículas sin un perfilado adicional.','',
        '| Solicitudes de FX | CPU simulación mediana ms (mediana de 3) | CPU p95 ms (mediana de 3) | Máximo ms | Partículas pico | Instancias pico |','|---:|---:|---:|---:|---:|---:|']
    for requested in (0,1,8,16):
        ws=[w for w in combat['windows'] if w['requested']==requested];assert len(ws)==3
        rows.append(f'| {requested} | {statistics.median(w["medianMs"] for w in ws):.3f} | {statistics.median(w["p95Ms"] for w in ws):.3f} | {max(w["maxMs"] for w in ws):.3f} | {max(w["peakParticles"] for w in ws)} | {max(w["peakInstances"] for w in ws)} |')
    pose_files=list((BASE/'GeneratedEvidence/phase4-audit-play-02/EnemyVisuals').glob('ActualNavigationPlantsFeetAndAnimationHasBoundedCost-*/metrics.json'));assert len(pose_files)==1
    pose=load(pose_files[0]);rows += ['',f'Apoyo/pose de un enemigo normal en navegación real: {pose["vertices"]} vértices, {pose["samples"]} muestras de apoyo; deslizamiento p95 {pose["slideP95"]:.6g} m y máximo {pose["slideMax"]:.6g} m; evaluación de pose p95 {pose["poseMicrosecondsP95"]:.2f} µs. Son medidas del Editor de ese caso, no un FPS global ni una comparación directa con las ventanas de Windows.','']
    rows += ['',
        'El JSON adicional conserva Main Thread/Render Thread, asignaciones GC, memoria usada y contadores de render según disponibilidad. Se verifica actividad real de ataques, cantidades y límites. No se hace una comparación porcentual con builds anteriores ni entre Editor y player. Además se ejecutan doce ventanas del pool de partículas con 0/1/8/16 solicitudes; las 16 solicitudes están sujetas al límite de cinco inicios por fotograma y no se publican como dieciséis instancias simultáneas. Pool Cartoon FX: 12 activos/256 partículas reservadas/40 jerarquías como máximo; emisor procedimental anterior: presupuesto independiente de 96 partículas.','',
        'La prueba de apoyo de pies usa navegación real y conserva métricas de deslizamiento/coste de pose. Los reinicios comprueban liberación de UI, actores, suscripciones, proyectiles, trampas y FX. No se realizó un soak de varias horas, medición GPU multiplataforma ni análisis de todos los terrenos. El escritorio compartido limita la atribución de picos; se conserva el instrumento y no se promete una tasa de FPS del producto a partir de estos números.','',
        '## Evidencias y capturas','',
        '[Capturas nativas]('+rel+NATIVE+'/), [salidas nuevas por prueba]('+rel+'GeneratedEvidence/), [índice de capturas](Phase4FullAuditReview/index.html). Las hojas muestran los ocho perfiles y estados/direcciones; las parejas Cartoon FX comparan el mismo estado ocultando/restaurando sus renderizadores, no dos builds diferentes. Las capturas explícitas no incluyen la UI superpuesta: HUD se verifica estructuralmente y contra valores reales, y su legibilidad final requiere revisión humana en pantalla. Imágenes, relojes/posiciones y resultados pertenecen a esta auditoría; las evidencias anteriores se conservan.','',
        '## Archivos modificados, respaldo e integridad','',
        '- Runtime de producción: `Assets/Game/Scripts/Phase4/Runtime/ArenaHud.cs` y `CombatStatusReceiver.cs`; correcciones anteriores descritas, sin cambios numéricos de balance.',
        '- Pruebas existentes: `Tests/PlayMode/EnemyVisualJourneyTests.cs` y `EnemyCoordinationJourneyTests.cs`; solo capturador/observación del ensayo.',
        '- Nuevos: `Runtime/Phase4AuditScenario.cs`, `Phase4FullAuditNativeJourney.cs`, `Tests/PlayMode/Phase4FullAuditJourneyTests.cs`, `Tests/EditMode/Phase4FullAuditContractTests.cs` y sus metas; ejecutores/finalizador en Tools/Verification, informe/ImplementationReport/UsageLog y evidencia. Los escenarios nuevos solo se ejecutan desde tests o mediante `-edrath-phase4-audit`; no cambian una partida normal.',
        f'- Respaldo verificable de **{len(manifest)} archivos**: `.phase-backups/Phase4FullAudit_Before_20261113_01/Manifest.json`. Los originales respaldados se cotejan otra vez al finalizar.',
        f'- **{len(snapshot)} recursos previos** de Assets/Packages/ProjectSettings: {len(snapshot)-len(changed)} idénticos, cuatro cambios de fuentes esperados, ninguno perdido. Veinte variantes y {approved_files} archivos de apariencia aprobados idénticos; {payloads} fuentes del fabricante y sus metadatos intactos.',
        f'- Build 05 anterior: {len(previous)} archivos verificados por SHA256. Todas las builds anteriores: {len(builds)} entradas de inventario mantienen tamaño/fecha; las herramientas no sobrescriben sus destinos.',
        '- Escena/NavMesh, cámaras/Cinemachine, protagonista/Fase 2, datos de armas/enemigos, bibliotecas de balance/arte, shaders originales, Packages y ProjectSettings permanecen idénticos. No se modifican configuraciones globales, perfiles/autenticaciones ni repositorio personal.',
        f'Registro artístico append-only: una inserción de QA como **diagnóstico**, con {registry["newFilesVerified"]} archivos cotejados, preservando el prefijo histórico. No se cambian aprobaciones ni se afirma validez global del historial anterior. [Acta del registro]('+rel+'RegistryAcceptance.json).','',
        '[Acta con rutas y conteos exactos]('+rel+'Acceptance.json).','',
        '## Revisión humana y riesgos pendientes','',
        'Pendientes: naturalidad de marcha/poses, siluetas y lectura de señales en movimiento, superposiciones en todos los ángulos/fondos, legibilidad del HUD, sensación sonora, recursos sonoros específicos, dificultad/diversión con represalias, paradas/esquivas realizadas por personas y comparación entre armas según destreza. No se aprueban automáticamente arte, balance ni canon por superar tests. El prototipo mantiene animación procedimental sobre arte compartido; la aprobación individual de veinte efectos no equivale a aprobar todas sus combinaciones.',
        'También pendientes: distintos terrenos/estrechamientos ajenos a la arena, cantidades arbitrarias de enemigos, vuelo volumétrico, mando físico/Alt+Tab, soak prolongado y GPU/hardware objetivo. Los límites cosméticos pueden descartar efectos bajo saturación; los telegráficos y reglas de daño siguen siendo la autoridad del peligro. No se agregaron enemigos regionales, mapas, progresión ni contenido de Veldrath.',
        '**Se entrega esta auditoría para revisión del usuario. Fase 4 permanece abierta; no se formaliza su cierre ni se inicia Fase 5 sin aprobación expresa.**','']
    (ROOT/'Docs/Phase4/Phase4FullAuditReport.md').write_text('\n'.join(rows),encoding='utf8')
    print(json.dumps({'edit':edit['passed'],'play':play['passed'],'native':native['checks'],'unchanged':len(snapshot)-len(changed),'changed':changed,'backup':len(manifest)}))
if __name__=='__main__':main()
