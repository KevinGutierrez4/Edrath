"""Update scoped roadmap/usage only after real build and four native receipts exist."""
import pathlib,json,datetime
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase9/Evidence/FreeImplementation_20261121_01'
summary=json.loads((e/'VerificationSummary.json').read_text());protection=json.loads((e/'ProtectionCheck.json').read_text());registry=json.loads((e/'AssetRegistryCurrentTaskCheck.json').read_text());build=json.loads((e/'edrath-f9-cumulative-20261122-01.json').read_text())
assert build['result']=='Succeeded' and build['errors']==0
assert not protection['missing'] and not protection['oldSceneObjectsDeleted'] and protection['protectedCameraAndPrefabBlocksUnchanged'] and protection['forestOnlyYChanged'] and protection['forestYChanges']==5
assert not protection['packagesChanged'] and not protection['projectSettingsChanged'] and all(r['unchanged'] for r in protection['canonicalTextReferences']) and registry['passed']
assert len(protection['backupManifests'])==8 and all(r['verified'] for r in protection['backupManifests'])
assert summary['latestCounts']['EditMode']['Passed']==383 and summary['latestCounts']['EditMode']['Failed']==0 and summary['latestCounts']['PlayMode']['Passed']==27 and summary['latestCounts']['PlayMode']['Failed']==0
native=[]
for name in ['Native-Regional-01','Native-Regional-Resume-01','Native-Canonical-01','Native-Canonical-Resume-01']:
    d=json.loads((e/name/'result.json').read_text());process=json.loads((e/name/'ProcessExit.json').read_text(encoding='utf-8-sig'));assert d['completed'] and d['failed']==0 and d['runtimeErrors']==0 and process['exitCode']==0,name
    native.append(dict(name=name,passed=d['passed'],failed=d['failed'],runtimeErrors=d['runtimeErrors'],processExit=process['exitCode']))
state=root/'Docs/DevelopmentRoadmap/CurrentTaskState.json';current=json.loads(state.read_text(encoding='utf-8-sig'))
current['phase9FreeCumulativeImplementationTask']=dict(dateLocal='2026-11-22',startedLocal='2026-11-21',authority='860478eb-cf7b-4f7e-a32c-e01eb6b35245/Pasted text.txt',status='Implementación acumulativa candidata y validación técnica entregadas; F9 abierta para revisión humana, sin iniciar F10.',scene='Assets/Scenes/VeldrathReference.unity',report='Docs/Phase9/FreeAssetImplementationReport.md',gallery='Docs/Phase9/ImplementationReview/index.html',build=build['output'],budgetUSD=0,newPackages=0,phaseClosed=False,humanReviewPending=True,phase10Started=False,editMode=dict(finalFullPassed=383,total=383,earlierFailuresRetained=True),playMode=dict(latestUniquePassed=27,total=27,initialWideRun='25/27',targetedRepeat='2/2',fixtureLimits='Bridge motor is real; exterior enemy deaths injected after actual AI engages. Regional model is not a complete human balance playthrough.'),native=native,protected='Docs/Phase9/Evidence/FreeImplementation_20261121_01/ProtectionCheck.json',registryHistoricalIssues=registry['globalLedgerErrors'],next='Revisión humana de agua, arquitectura, seis cruces y balance 1–10. No cerrar F9 ni iniciar F10 por superar pruebas técnicas.')
state.write_text(json.dumps(current,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
master=root/'Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md'
entry='''

## 22/11/2026 — F9: implementación acumulativa gratuita, pendiente de aceptación humana

Autorización: solicitud `860478eb-cf7b-4f7e-a32c-e01eb6b35245`, presupuesto USD 0, conservación de la campaña existente. Cuatro brazos de agua y cauces, seis puentes, dos asentamientos (3/5 edificios), seis servicios compartidos, dos grupos de ruinas, ocho encuentros y ocho recursos integrados en VeldrathReference. Sin nuevos paquetes ni proyecto paralelo.

Verificación: EditMode final 383/383; PlayMode 27 casos únicos aprobados por últimos resultados (primera regresión 25/27 + repetición focal 2/2; iniciales conservados). Build Windows acumulativa correcta, 0 errores/2 avisos obsoletos; cuatro ejecuciones nativas con salida 0 y controles sin fallos, incluyendo dos reaperturas. Detalle y límites en [FreeAssetImplementationReport.md](../Phase9/FreeAssetImplementationReport.md), [galería](../Phase9/ImplementationReview/index.html) y [estado/evidencias](../Phase9/Evidence/FreeImplementation_20261121_01/VerificationSummary.json).

Los contratos técnicos, fixtures de combate, cálculo de EXP y aceptación humana son estados distintos. Pendientes arte, naturalidad, balance humano 1–10 y otras máquinas; el ledger artístico global conserva incidencias históricas, los seis registros de recursos de esta tarea se verificaron por SHA. **F9 sigue abierta. F2 conserva su estado. No se inicia F10 ni se cambian el GDD o el checklist original.** Esta nota no recalcula ni elimina los estados históricos del maestro.
'''
if '## 22/11/2026 — F9: implementación acumulativa gratuita' not in master.read_text(encoding='utf-8-sig'):
    with master.open('a',encoding='utf-8') as f:f.write(entry)
usage=root/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'
entry='''

## 21–22/11/2026 — F9, implementación acumulativa gratuita de Veldrath

Autoridad y alcance: solicitud 860478eb-cf7b-4f7e-a32c-e01eb6b35245; proyecto oficial Cuenta2/VS Code Insiders, presupuesto USD 0, campaña existente. Se leyeron estado/maestro/GDD, política acumulativa, matriz de herramientas, auditoría e investigación F9 antes de modificar. Respaldos iniciales 94 archivos y suplementarios verificados; evidencia bajo Docs/Phase9/Evidence/FreeImplementation_20261121_01.

Skills del catálogo aplicadas: unity-cli (CLI instalada 1.0.0-beta.13 consultada, sin actualización ni Pipeline; fallback a ejecutable Unity 6000.5.5f1 y ejecutores existentes); unity-debug y referencias de confianza/veredictos/captura (logs/XML frescos, RenderTexture fuera de pantalla, sin activar ventanas); unity-3d-level/terrain/collision (cauces, seis cubiertas físicas, arquitectura y proxies); unity-navigation (AI Navigation2.0.14 existente, rebake versionado y rutas reales); unity-render-urp (shader de agua propio, sin tocar renderer/settings/terceros); game-designer/system-design (composición, fuentes/sumideros/EXP y alcance P0); unity-game-ai (reutilización del cerebro/actuador/Arena ya probado, no FSM paralela); unity-profiling/counters/frame-windows (catálogo real, 30 warmup y 3×90 frames Editor/native, instrumentos separados, no benchmark ni comparación inventada); art-asset-registry/workflow/schema (ledger existente append-only, candidatos y QA diagnóstica, sin aprobar arte).

Se consultaron las fichas oficiales gratuitas Simple Water Shader, Slavic Medieval Village Free y MossgateRuins. Sin copia oficial utilizable ni adquisición autenticada comprobable: no se descargó/importó ninguno, no se usaron reuploads. Implementación propia permitida por la solicitud. Cero compras, APIs, instalaciones o dependencias nuevas. No se mezclaron CODEX_HOME, credenciales ni perfiles.

Resultados: cuatro brazos/2.305 celdas refinadas/43 chunks, seis puentes, ocho edificios en dos reservas, seis servicios compartidos/NPC 2D existentes, dos lindes en ruina, ocho encuentros y ocho fuentes de una sola recompensa. Bosque 3.500/11.821 conservado, cinco Y reancladas. EditMode final 383/383; PlayMode 27 únicos por últimos resultados (25/27+2/2, no suma de suites repetidas); build nueva edrath-f9-cumulative-20261122-01 correcta, 0 errores/2 avisos obsoletos. Cuatro procesos nativos con resultado completo, 0 fallos/errores runtime y salida0. Registros y reaperturas en Native-*.

Fallos iniciales preservados: dos apoyos flotantes (7/9→9/9), iconos faltantes y contrato de altura antiguo (378/380), renderer duplicado en arranque Play (0/1→1/1), serialización del timestep por Unity (382/383→383/383 restaurando SHA original), dos expectativas de arnés (25/27→2/2). Se soportó captura batch sin WaitForEndOfFrame/ScreenCapture en los arneses relevantes, sin modificar la cámara aprobada ni las aserciones de combate.

Límites: muertes exteriores inyectadas después de la activación real de IA; no equivalen a victorias manuales. Modelo 5.286 EXP/nivel10, no balance humano definitivo. Fotos de cámara sin HUD overlay y panorámica geométrica con materiales temporales declarados; no capturas de ventana. Draw Calls Count total no expuesto en el catálogo de estas ventanas: N/D, no cero. Ledger global conserva errores históricos; seis IDs actuales de recursos comprobados sin reescribir historia. F9 abierta a aceptación visual y partida 1–10; F2 sin cambios, F10 no iniciada. Informes y galería: Docs/Phase9/FreeAssetImplementationReport.md y ImplementationReview/index.html.
'''
if '## 21–22/11/2026 — F9, implementación acumulativa gratuita' not in usage.read_text(encoding='utf-8-sig'):
    with usage.open('a',encoding='utf-8') as f:f.write(entry)
(e/'DeliveryState.json').write_text(json.dumps(dict(dateLocal='2026-11-22',phase9Closed=False,phase10Started=False,humanReviewPending=True,build=build,native=native),ensure_ascii=False,indent=2),encoding='utf-8')
print('Scoped roadmap, master note and skill usage updated; F9 remains open.')
