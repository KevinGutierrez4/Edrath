"""Publish an evidence-gated F8 atlas delivery; never close the master phase or approve artwork."""
import pathlib,json,hashlib,shutil,struct,datetime,subprocess,sys,statistics,html
R=pathlib.Path(__file__).resolve().parents[2];D=R/'Docs/Phase8';E=D/'Evidence/Implementation-20261116-01'
BUILD='phase8-atlas-20261116-05';NATIVE='phase8-native-20261116-05';REG='phase8-native-regression-20261116-05'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def good_test(ident):
    data=read(E/(ident+'.json'));assert data['valid'] and data['exitCode']==0;return data
tests={k:good_test(v) for k,v in dict(edit='phase8-edit-final-full-20261116-02',play='phase8-play-final-20261116-05',render='phase8-edit-boundary-final-20261116-02',regression='phase8-play-regression-20261116-01').items()}
build=read(E/(BUILD+'.json'));assert build['result']=='Succeeded' and build['errors']==0
native=read(E/NATIVE/'result.json');native_exit=read(E/NATIVE/'exit.json');regression=read(E/REG/'result.json');reg_exit=read(E/REG/'exit.json')
for data,exit in [(native,native_exit),(regression,reg_exit)]:assert data['completed'] and data['failed']==0 and data['runtimeErrors']==0 and exit['exitCode']==0
assert not (E/'Delivery.json').exists(),'Preserve a completed delivery; use a new amendment id'
baseline=read(R/'.phase-backups/Phase8ImplementationBefore_20261116_01/Manifest.json');before={f['path']:f['sha256'] for f in baseline['files']}
current={p.relative_to(R).as_posix():sha(p) for base in ['Assets','Packages','ProjectSettings'] for p in (R/base).rglob('*') if p.is_file()}
original={p:h for p,h in before.items() if p.startswith(('Assets/','Packages/','ProjectSettings/'))}
changed=[p for p,h in original.items() if current.get(p)!=h];new=[p for p in current if p not in original]
allowed=['Assets/Game/Scripts/Runtime/Input/GameplayInputReader.cs','Assets/Game/Scripts/Runtime/Save/SaveData.cs','Assets/Game/Scripts/Runtime/Save/SaveStore.cs','Assets/Game/Scripts/Phase6/Runtime/InventoryDemoHost.cs']
assert set(changed)==set(allowed),(changed,allowed)
for p in changed:assert sha(R/'.phase-backups/Phase8ImplementationBefore_20261116_01'/p)==original[p]
for p in ['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt']:assert sha(R/p)==before[p]
snapshot=read(E/(BUILD+'.source.json'));content={p:h for p,h in current.items() if not p.endswith('.meta') and '/Tests/' not in p and '/Editor/' not in p}
bad=[p for p,h in content.items() if snapshot.get(p)!=h];assert not bad,('Build content does not correspond',bad)
meta_differences=[p for p,h in current.items() if p.endswith('.meta') and snapshot.get(p)!=h];assert not any(p in original for p in meta_differences),'Old GUID changed between lane and real project'
approval=read(D/'G2Approval_20261116.json');assert all(sha(R/f['path'])==f['sha256'] for f in approval['files'])
latest={}
for line in (R/'ArtDirection/assets.jsonl').read_text(encoding='utf-8-sig').splitlines():
    if line.strip():
        row=json.loads(line);latest[row['id']]=row
module=latest['phase8/atlas-modules/v001'];assert module['status']=='candidate';assert all(sha(R/f['path'])==f['sha256'] for f in module['files'])
images=[]
for p in sorted((E/NATIVE).glob('*.png')):
    raw=p.read_bytes();assert raw[:8]==b'\x89PNG\r\n\x1a\n';w,h=struct.unpack('>II',raw[16:24]);kind='native-window' if p.name.endswith('-window.png') else 'camera-render'
    if p.name.startswith('responsive-'):
        dims=p.stem.rsplit('-',1)[1];assert dims==f'{w}x{h}'
    images.append(dict(path=p.relative_to(R).as_posix(),sha256=sha(p),width=w,height=h,kind=kind))
assert sum(p['path'].split('/')[-1].startswith('responsive-') for p in images)==20
qa=dict(id='phase8/atlas-runtime-review/v001',kind='qa-sheet',source='authored',status='candidate',files=[dict(path=i['path'],role='preview') for i in images],parent=['phase8/atlas-modules/v001'],inputs=['Assets/Game/Resources/WorldAtlasG2.json','Assets/Game/Scripts/Phase8/Runtime/AtlasRelief.cs','Assets/Game/Scripts/Phase8/Runtime/AtlasPanel.cs'],links=[dict(rel='made-by',to='job:'+NATIVE)],tool=dict(skill='unity-debug',script='AtlasNativeVerification and AtlasCapture, actual Windows player'),params=dict(native_checks=native['passed'],responsive_renders=20,native_width=native['width'],native_height=native['height']),gates=[dict(name='native-exit',value=native_exit['exitCode'],limit=0,**{'pass':native_exit['exitCode']==0}),dict(name='runtime-errors',value=native['runtimeErrors'],limit=0,**{'pass':native['runtimeErrors']==0})],verdict='green',note='Actual unchanged engine captures, technically reviewed; camera renders and native window captures differentiated. Candidate for human art review; no automatic approval.')
qa_path=E/'Registry-RuntimeReview-v001.json';qa_path.write_text(json.dumps(qa,indent=2),encoding='utf-8');registered=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(R),'--json',str(qa_path)],capture_output=True,text=True);(E/'Registry-RuntimeReview-v001-result.txt').write_text(registered.stdout+registered.stderr,encoding='utf-8');assert registered.returncode==0,registered.stdout+registered.stderr
for p in ['WorldMapReview/index.html','Phase8WorldMapExplorationReport.md']:
    source=D/p;archive=D/('WorldMapReview/G2-index.html' if p.endswith('.html') else 'PreImplementationReport-G2.md');assert not archive.exists();shutil.copy2(source,archive);assert sha(source)==sha(archive)
clock=datetime.datetime.now(datetime.timezone.utc).isoformat();metrics=[]
for view in ['World','veldrath','nivoria','xalkora','ignaroth']:
    windows=[w for w in native['windows'] if w['view']==view];assert len(windows)==3 and all(w['frames']==90 for w in windows)
    metrics.append(dict(view=view,medianMs=statistics.median(w['medianMs'] for w in windows),p95MaxMs=max(w['p95Ms'] for w in windows),worstMs=max(w['worstMs'] for w in windows),memoryMiB=max(w['memory'] for w in windows)/1048576))
(E/'PerformanceSummary.json').write_text(json.dumps(dict(utc=clock,instrument='Windows player, LateUpdate frame intervals, 30 warmup + 90 samples, three windows/view, target60',views=metrics),indent=2),encoding='utf-8')
rows='\n'.join(f"| {m['view']} | {m['medianMs']:.2f} | {m['p95MaxMs']:.2f} | {m['worstMs']:.2f} | {m['memoryMiB']:.1f} |" for m in metrics)
report=f'''# Fase 8 — entrega técnica del atlas y exploración

Actualización UTC: {clock}. Base G2 aprobada por Kevin: «si estan muy bien»; [acta](G2Approval_20261116.json). Se implementó el encargo de atlas navegable. **F8 permanece abierta para revisión humana y para los objetivos físicos más amplios del maestro. No se inicia F9.** [Galería real](WorldMapReview/index.html), [arquitectura](Architecture.md), [checklist de alcance](AtlasAcceptanceChecklist.md).

## Auditoría y autoridad

Se retomaron los 6187 archivos Unity inventariados, el terreno real F7 y sus sistemas; no se reconstruyeron fases anteriores. Se consultaron GDD v3 (extracción completa local; no se afirma abrir el DOCX original ausente), maestro y original enlazado, CurrentTaskState, matriz/catálogo/log de herramientas, informes F4–F7 y evidencia de las correcciones previas. [Expediente de auditoría inicial](Evidence/ProposalG1/InitialAuditReceipt.json), [informe anterior conservado](PreImplementationReport-G2.md).

El estado central es anterior a F6/F7. Se documenta la diferencia, sin modificar maestro, GDD ni CurrentTaskState. El encargo posterior autoriza F8; no certifica la slice narrativa, fases futuras ni aceptación humana del protagonista. Unity 6000.5.5f1, URP17.5.0, Cinemachine3.1.7 y paquetes originales conservados.

G1 no se aprobó retroactivamente. Se conserva [G1](WorldMapReview/G1-index.html) y [G2 ilustrada](WorldMapReview/G2-index.html). La aprobación G2 se usa como base cartográfica editable: cuatro continentes NW/NE/SW/SE, dieciséis ubicaciones y dos construcciones sin nombre por región. No fija kilómetros ni convierte ciudades propuestas en canon narrativo.

## Implementación

- Un atlas general y cuatro perfiles regionales con costas, relieve, montañas, vegetación, ríos/lava, vías y construcciones. Son mallas/capas y módulos independientes; ninguna ilustración regional completa se usa como fondo plano.
- Las 16 mazmorras mantienen nombres y agrupaciones del GDD. Hay ocho construcciones cartográficas separadas, sin nuevas mazmorras, nombres propios, NPC, servicios, misiones o interiores.
- Consulta de regiones bloqueadas, requisitos de principal/núcleo, selección de las 16 mazmorras, leyenda, pan, zoom, brújula, escala relativa y centrado de la vista en el jugador. Centrar no teletransporta.
- Descubrimiento por proximidad en F7: doce objetos existentes y dos descansos mapeados; visitas/celdas, localización del actor vivo y estados persistentes. La cartografía conocida y la visita física son hechos distintos. El menú no fabrica posición del jugador.
- El guardado utiliza SaveStore/SaveData y el snapshot/restauración del host original. Persiste al guardar/descansar mediante sus puntos existentes, sin otro archivo ni autoguardado paralelo. Guardados antiguos sin exploración siguen admitidos.
- M o D-pad arriba abre desde F7; rueda/arrastre, flechas/stick derecho, gatillos y hombros navegan; Esc/B cierra. El contexto modal existente cede entrada y cursor; no se añade dueño de Time.timeScale ni otro controlador de cámara.

Los módulos ilustrados nuevos permanecen **candidatos técnicos**, no aprobados artísticamente por un script. [PNG fuente](../../ArtDirection/candidates/Phase8AtlasModules/modular-sheet-v001.png), [prompt exacto](../../ArtDirection/candidates/Phase8AtlasModules/prompts/modular-sheet-v001.txt); una generación con imagegen integrada, sin CLI/API externa ni instalaciones. Se conservan bytes y alfa originales. La cabecera usa Georgia de Windows si está disponible, con fuente integrada alternativa; no se copia/distribuye una fuente del sistema.

## Pruebas ejecutadas y evidencia

| Ejecución | Resultado real |
|---|---|
| EditMode completo de regresión | {tests['edit']['tests']['passed']}/{tests['edit']['tests']['total']}, cero fallos/omitidas/inconclusas |
| EditMode específico del render final | {tests['render']['tests']['passed']}/{tests['render']['tests']['total']}, cero fallos/omitidas/inconclusas |
| PlayMode atlas final | {tests['play']['tests']['passed']}/{tests['play']['tests']['total']}, cero fallos/omitidas/inconclusas |
| Regresión PlayMode seleccionada | {tests['regression']['tests']['passed']}/{tests['regression']['tests']['total']}, Veldrath, inventario, contexto, entrada y guardado de armas |
| Build final {BUILD} | {build['result']}; {build['errors']} errores, {build['warnings']} avisos |
| EXE final, recorrido atlas | {native['passed']} comprobaciones; {native['failed']} fallos, {native['runtimeErrors']} errores del juego; salida nativa {native_exit['exitCode']} |
| Mismo EXE, regresión nativa F7 | {regression['passed']} comprobaciones; {regression['failed']} fallos, {regression['runtimeErrors']} errores del juego; salida nativa {reg_exit['exitCode']} |
| UI + relieve a cuatro resoluciones | 20 renders reales: mundo + cuatro regiones × 1280×960 / 1920×1080 / 2560×1080 / 900×1600 |

Actas JSON/XML/logs en [el expediente](Evidence/Implementation-20261116-01); [resultado del player](Evidence/Implementation-20261116-01/{NATIVE}/result.json), [salida nativa](Evidence/Implementation-20261116-01/{NATIVE}/exit.json). Las pruebas finalizadas, no solo compiladas, ejercitan guardado opcional/antiguo, recuperación, progreso imposible, núcleos/prerrequisitos, no descubrimiento por consulta, cercanía a objetos reales, modal, cámara independiente, reapertura sin duplicados y caras de costa.

En el player se ejecutaron eventos reales de Input System sobre teclado/ratón/mando virtuales: M, rueda, arrastre, stick, gatillos, hombro, D-pad y B; botones uGUI de las dieciséis mazmorras, leyenda, rest/save/load, regreso al menú y liberación del modal. No equivale a un DualShock4 físico. El foco del fixture usa la API existente; no se certifica Alt+Tab físico. Las pruebas de proximidad usan Teleport del motor como fixture; la reanudación del movimiento sí se prueba con W real del dispositivo virtual.

La ventana real mide {native['width']}×{native['height']}. Los otros tamaños son renders de la UI y el relieve reales a RenderTextures con layout responsive; **no son cuatro tamaños físicos de ventana**. Las PNG nativas del juego y las de cámara se distinguen en la galería y en [Delivery.json](Evidence/Implementation-20261116-01/Delivery.json). No se retocaron para simular aprobación. La imagen cuyo archivo contiene «closeup» conserva el encuadre regional después del redimensionamiento de captura; se identifica como fuente seleccionada, no como prueba de zoom físico.

## Errores encontrados y corregidos

1. La primera invocación salió con cero pruebas antes de terminar la copia del lane; se conservó como inválida, nunca aprobada. Otra compilación detectó la referencia URP ausente en la asamblea nueva; se añadió la referencia al paquete ya existente.
2. El fixture sin foco encontraba el mundo pausado por la política original de cámara. Se estableció el foco explícito por su API en la prueba, sin modificar esa política del juego.
3. La consulta de botones previamente ocultos omitía hijos inactivos y causaba NullReferenceException. Se corrigió la búsqueda y se repitieron los recorridos.
4. Se corrigieron texto que no cabía en botones, recorte de los continentes superiores, lectura sobre nieve, fragmentos de una celda vecina de la hoja modular y conversión de arrastre de píxeles a unidades del Canvas. Los límites UV usan el componente alfa principal; los píxeles fuente permanecen iguales.
5. Las cuatro costas tenían sus triángulos invertidos: el shader Cull Back descartaba la franja y las paredes miraban dentro. [Reproducción 0/4](Evidence/Implementation-20261116-01/phase8-shore-before-20261116-01.json), corrección del winding y pruebas 4/4 incluidas en EditMode completo. El nivel del océano se alineó con la costa. La revisión visual posterior detectó huecos entre la cuadrícula y el borde continuo, líneas de exploración sobre el mar y tramos de camino bajo triángulos demasiado grandes. Se trianguló el polígono costero exacto y se bisecó por arista máxima de 1,3 unidades cartográficas, conservando costa y caminos. Se limitó la cuadrícula visual al interior. Los cuatro tests geométricos ampliados, incluidos en las 13 pruebas específicas finales, comprueban límite, orientación y precisión. La suite completa de 310 precede a este último cambio de render; las 13 específicas, PlayMode final y el EXE final verifican la malla entregada.
6. El aviso UAC1001 del enlace de sesión de un Graphic se resolvió declarando ese enlace no serializado; el DTO de guardado sigue separado. La build01 conserva su aviso; build02 lo eliminó pero no se ejecutó. La primera build sí ejecutada pasó 69/69, anterior a los últimos ajustes y a la corrección costera.
7. Un PlayMode anterior normalizó en el lane el Fixed Timestep a la representación racional nueva de Unity. El primer completo final pasó 309/310; falló el checksum de TimeManager. El original del proyecto principal seguía intacto. Se preservó el estado del lane, se restauraron sus settings desde el proyecto y se amplió la preparación de pruebas/build, sin relajar la prueba de integridad. La repetición completa final pasó.

La build03 fue ejecutada y pasó 73 comprobaciones antes del último ajuste de continuidad/precisión. Las builds02/04 se conservaron sin ejecución; sus builds correctas no se cuentan como pruebas del player final.

Los intentos fallidos/intermedios y sus logs permanecen. No se convierten capturas ni resultados viejos en ejecución de la build final.

## Rendimiento observado

{native['graphics']}. Quince ventanas del ejecutable: tres por vista, treinta fotogramas de calentamiento y noventa intervalos LateUpdate con Stopwatch. Objetivo 60 FPS; son intervalos con pacing, no tiempo GPU aislado ni garantía para hardware mínimo. Apertura observada por M: {native['openSeconds']:.3f} s, incluyendo los frames de entrada del ensayo. Geometría cartográfica contabilizada: {native['triangles']} triángulos.

| Vista | Mediana de medianas ms | Mayor p95 ms | Peor ms | Máximo Unity MiB |
|---|---:|---:|---:|---:|
{rows}

[Datos completos](Evidence/Implementation-20261116-01/{NATIVE}/result.json), [resumen](Evidence/Implementation-20261116-01/PerformanceSummary.json). La cámara del juego sigue activa; la medición incluye el contexto de juego bajo la interfaz.

## Archivos, respaldo e integridad

Se modificaron exactamente cuatro archivos Unity anteriores: GameplayInputReader, SaveData, SaveStore e InventoryDemoHost. Hay {len(new)} archivos Unity nuevos, incluidos metadatos. La lista y hashes están en [Delivery.json](Evidence/Implementation-20261116-01/Delivery.json). No se modificaron escenas, prefabs, protagonista/paleta, clips, armas/P0/C1C2/CartoonFX, cámara/Cinemachine, paquetes o ProjectSettings del proyecto principal.

Respaldo previo completo: `.phase-backups/Phase8ImplementationBefore_20261116_01/Manifest.json`, 6267 archivos copiados y verificados. Se conserva `.phase-backups/Phase8BeforeShoreFix_20261116_01/Manifest.json` y los respaldos anteriores. Checkpoint de entrega: `.phase-backups/Phase8Delivered_20261116_01/Manifest.json`; builds anteriores permanecen. No se eliminaron originales ni respaldos.

El contenido de código/arte/datos/settings ajeno a Editor/Tests coincide por hash con el snapshot de la build final. Los metadatos nuevos con GUID generado de manera independiente en el lane se enumeran aparte; ningún GUID anterior difiere. GDD, maestro y CurrentTaskState siguen idénticos al respaldo. La comprobación de arte se acota a las cuatro bases aprobadas y la hoja entregada: no se certifica como sano el ledger global histórico.

## Cómo probar y pendientes reales

Abrir [Edrath.exe](../../Builds/Windows/{BUILD}/Edrath.exe) sin flags: «Atlas del mundo» en el menú. Para posición/exploración, entrar en la referencia Veldrath existente y pulsar M/D-pad arriba. Consultar regiones, seleccionar D1–D4, probar leyenda/zoom/arrastre, cerrar, moverse y guardar en un descanso. Los guardados normales permanecen en el perfil existente; los del ensayo están aislados bajo su evidencia.

Pendientes: revisión humana del atlas, módulos nuevos, tipografía y sensación de controles; mando/Alt+Tab físicos aplazados; tamaño físico de las cuatro ventanas; geografía métrica/canon urbano si se define en el futuro; productores reales de finalización de mazmorras/núcleos y continentes jugables de fases posteriores. El contrato probado no certifica esas aventuras ni crea su contenido. La F8 amplia del maestro conserva objetivos físicos parciales: se entrega el atlas autorizado, no un mundo completo ni una aprobación visual automática. Trabajo detenido para revisión tras esta entrega.
'''
(D/'Phase8WorldMapExplorationReport.md').write_text(report,encoding='utf-8')
check='''# Checklist de alcance — atlas F8

Este registro no modifica el maestro ni declara cierre de la fase completa.

| Encargo del atlas | Estado |
|---|---|
| Mundo y cuatro mapas con biomas, relieve y ciudades cartográficas | Implementado y verificado técnicamente; revisión humana pendiente |
| Dieciséis mazmorras canónicas y requisitos de progreso | Catálogo/consulta/contrato comprobados; entradas físicas y contenido no desarrollados |
| Descubrimiento, visita y posición | Verificado en F7 real; no se inventan actores en los otros continentes |
| Persistencia | Verificada con host/descanso/guardado originales y compatibilidad anterior |
| UI, controles y reapertura | Edit/Play/EXE comprobados; mando físico/Alt+Tab no certificados |
| Cuatro resoluciones | Renders responsive reales comprobados; ventana nativa solo 1280×720 |
| Rendimiento | Quince ventanas reales del EXE; no hardware mínimo certificado |
| Aceptación artística del atlas y nuevos módulos | Pendiente de revisión humana |

## Relación con los diez objetivos del maestro

| ID | Estado acotado real |
|---|---|
| F08-01 Estructura mundial | Base cartográfica G2 aprobada e implementada; estructura física mundial parcial |
| F08-02 Transición entre regiones | Navegación entre vistas y menú/F7 verificada; viaje/carga de continentes físicos pendiente |
| F08-03 Caminos/rutas | Cartográficos implementados; rutas reales F7 reutilizadas; no carreteras físicas de cuatro mundos |
| F08-04 Zonas explorables | F7 real reutilizada; resto de continentes solo consultables |
| F08-05 Puntos de interés | Marcadores y descubrimiento F7 comprobados; ciudades sin servicios/interiores |
| F08-06 Obstáculos/límites | Límites de vista comprobados y mundo F7 conservado; no límites físicos de todos los continentes |
| F08-07 Descansos | Dos existentes mapeados; persistencia probada, sin red mundial inventada |
| F08-08 Accesos a mazmorras | Dieciséis marcas/requisitos consultables; accesos físicos no implementados |
| F08-09 Navegación/orientación | Atlas, brújula, posición y controles verificados |
| F08-10 Rendimiento/carga | Atlas y menú/F7 ensayados; no se certifica streaming de continentes inexistentes |

Evidencia y límites: [informe](Phase8WorldMapExplorationReport.md). No se inicia F9.
'''
(D/'AtlasAcceptanceChecklist.md').write_text(check,encoding='utf-8')
gallery=['<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Edrath — atlas en Unity</title><style>body{margin:0;background:#101a21;color:#e5ddc4;font:17px system-ui}main{max-width:1400px;margin:auto;padding:28px}h1,h2{color:#d7bc83}a{color:#b8d8dc}img{max-width:100%;height:auto;border:1px solid #887850}figure{margin:22px 0}figcaption{font-size:14px;color:#b8bbae}summary{padding:18px;background:#213438;cursor:pointer}nav{display:flex;gap:24px;flex-wrap:wrap}p{line-height:1.6}code{overflow-wrap:anywhere}</style><main><h1>Edrath · atlas en Unity</h1><p>Capturas del ejecutable Windows real y de su UI/relieve renderizados a cuatro tamaños. Revisión técnica, sin aprobación artística humana automática. Las ciudades son construcciones cartográficas; no nuevos niveles jugables.</p><nav><a href="../Phase8WorldMapExplorationReport.md">Informe</a><a href="../AtlasAcceptanceChecklist.md">Checklist de alcance</a><a href="G2-index.html">Base ilustrada G2 aprobada</a><a href="../../../Builds/Windows/'+BUILD+'/Edrath.exe">Build Windows</a></nav>']
for region,title in [('World','Mapa general'),('veldrath','Veldrath · Bosque Marchito'),('nivoria','Nivoria · Antártida Eterna'),('xalkora','Xal’Kora · Jungla Devoradora'),('ignaroth','Ignaroth · Reino de las Cenizas')]:
    gallery.append('<h2>'+title+'</h2>')
    for size in ['1920x1080','1280x960','2560x1080','900x1600']:
        src='../Evidence/Implementation-20261116-01/'+NATIVE+'/responsive-'+region+'-'+size+'.png'
        fig=f'<figure><a href="{src}"><img loading="lazy" src="{src}" alt="{html.escape(title)} {size}"></a><figcaption>UI y relieve reales del EXE, cámara a {size}. No tamaño físico de ventana.</figcaption></figure>'
        gallery.append(fig if size=='1920x1080' else '<details><summary>'+size+'</summary>'+fig+'</details>')
gallery.append('<h2>Ventana real y descubrimientos</h2>')
for item in images:
    name=pathlib.Path(item['path']).name
    if item['kind']=='native-window' or 'discovered-reference' in name:
        src='../Evidence/Implementation-20261116-01/'+NATIVE+'/'+name;caption=('Ventana nativa '+str(item['width'])+'×'+str(item['height'])) if item['kind']=='native-window' else 'Fuente descubierta seleccionada: encuadre regional renderizado, no ampliación física de ventana'
        gallery.append(f'<details><summary>{html.escape(name)}</summary><figure><img loading="lazy" src="{src}" alt="{html.escape(name)}"><figcaption>{caption}</figcaption></figure></details>')
gallery.append('<p>Se conservan G1, G2, intentos fallidos, respaldos y versiones intermedias. DualShock4 y Alt+Tab físicos siguen pendientes. No se implementan interiores, viajes ni F9.</p></main></html>')
(D/'WorldMapReview/index.html').write_text('\n'.join(gallery),encoding='utf-8')
usage=f'''\n\n## F8 — atlas implementado, {clock}\n\n- Aprobación de base G2: Kevin, «si estan muy bien», acta Docs/Phase8/G2Approval_20261116.json. Se conservan G1 y revisión G2. F8 abierta para revisión; no F9.\n- Skills realmente aplicadas: unity-game-ui / unity-ui-ugui (uGUI, CanvasScaler/anchors y code-built UI), unity-input, unity-scene-flow (save/DTO), unity-3d-level (relieve cartográfico, no nivel jugable), unity-play-harness, unity-debug, unity-cli (lectura de status beta13; sin Pipeline; puente local existente), unity-profiling (intervalos nativos LateUpdate y límites), imagegen (una hoja modular nativa, prompt conservado), art-asset-registry (ledger append-only, fuentes candidatas e integridad acotada), computer-use:computer-use (sky en Node: observación/activación de la instancia Unity existente). Se leyeron SKILL y referencias pertinentes, no colecciones completas.\n- Sin nuevas instalaciones, cuentas, plugins ni API/CLI de imágenes externa. Unity6000.5.5f1/Cinemachine3.1.7/URP17.5.0, GDD/maestro, actor, cámara, combate y dependencias conservados. Cuatro scripts previos extendidos con entrada/save opcionales.\n- Pruebas reales: EditMode {tests['edit']['tests']['passed']}/{tests['edit']['tests']['total']}, Play atlas {tests['play']['tests']['passed']}/{tests['play']['tests']['total']}, regresión seleccionada39/39; EXE {native['passed']} checks y regresiónF7 {regression['passed']}, ambos salida0 y cero errores del juego. Se conservan fallos previos, normalización TimeManager del lane, importaciones y builds intermedias.\n- Renders UI/relieve:20 a cuatro tamaños, separados de la ventana real1280×720; quince ventanas nativas90 frames con30 de warmup. Dispositivos virtuales/foco API no certifican DS4/Alt+Tab físico. Las pruebas de proximidad usan fixtures declarados.\n- Fuentes/prompts: ArtDirection/candidates/Phase8AtlasModules; informe, galería, arquitectura y actas: Docs/Phase8. Hoja nueva candidate, no aprobación artística automática; ciudades sin nombres/lore. Respaldo previo6267 archivos y checkpoint final con manifest. El maestro amplio conserva tareas físicas parciales; no se marca fase completa.\n'''
with (R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('ab') as f:f.write(usage.encode('utf-8'))
delivery=dict(utc=clock,scope='Functional F8 atlas delivered, broad master phase remains open; no F9',phaseClosed=False,humanRuntimeApproval=False,tests=tests,build=build,native={k:v for k,v in native.items() if k!='checks'},nativeExit=native_exit,regressionPassed=regression['passed'],regressionExit=reg_exit,modifiedPrevious=changed,newUnityFiles=new,unityHashes=current,buildContentFilesMatched=len(content),newMetadataDifferences=meta_differences,images=images,approval=approval,backupManifest='.phase-backups/Phase8ImplementationBefore_20261116_01/Manifest.json',backupManifestHash=sha(R/'.phase-backups/Phase8ImplementationBefore_20261116_01/Manifest.json'))
(E/'Delivery.json').write_text(json.dumps(delivery,ensure_ascii=False,indent=2),encoding='utf-8')
progress=f'''# F8 — estado de entrega\n\n{clock}. Atlas implementado y verificado: EditMode{tests['edit']['tests']['passed']}, PlayMode{tests['play']['tests']['passed']}, regresiónPlay39, EXE{native['passed']}, regresiónnativaF7{regression['passed']}; salidas0. [Informe](Phase8WorldMapExplorationReport.md), [galería](WorldMapReview/index.html).\n\nF8 amplia abierta, aceptación visual humana pendiente, no F9. Se conservan intentos, fuentes, respaldos y límites. No se afirma validación física DS4/Alt+Tab ni cuatro tamaños físicos de ventana.\n'''
(D/'ImplementationProgress.md').write_text(progress,encoding='utf-8')
(D/'ImplementationState.json').write_text(json.dumps(dict(utc=clock,state='ATLAS_TECHNICAL_DELIVERY_FOR_HUMAN_REVIEW',phaseClosed=False,humanRuntimeApproval=False,build=BUILD,native=NATIVE,regression=REG,report='Docs/Phase8/Phase8WorldMapExplorationReport.md',pending=['Human review','Physical DualShock4/Alt+Tab deferred','Broad master physical-world objectives outside this atlas delivery']),indent=2),encoding='utf-8')
checkpoint=R/'.phase-backups/Phase8Delivered_20261116_01';assert not checkpoint.exists();checkpoint.mkdir();paths={R/p for p in changed+new}
paths|={p for base in ['Docs/Phase8','ArtDirection/candidates/Phase8AtlasModules'] for p in (R/base).rglob('*') if p.is_file()};paths|={R/'ArtDirection/assets.jsonl',R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'}
paths|={p for p in (R/'Tools/Verification').glob('*Phase8*.py') if p.is_file()};files=[]
for p in sorted(paths):
    relative=p.relative_to(R).as_posix();destination=checkpoint/relative;destination.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,destination);h=sha(p);assert sha(destination)==h;files.append(dict(path=relative,sha256=h,bytes=p.stat().st_size))
(checkpoint/'Manifest.json').write_text(json.dumps(dict(utc=clock,parent=delivery['backupManifest'],verified=True,files=files,buildPath='Builds/Windows/'+BUILD+'/Edrath.exe',exeHash=sha(R/'Builds/Windows'/BUILD/'Edrath.exe'),scope='Source/docs/evidence delta; build preserved separately; no phase closure'),ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(dict(delivered=True,phaseClosed=False,modifiedPrevious=len(changed),newUnity=len(new),checkpointFiles=len(files),tests={k:v['tests']['passed'] for k,v in tests.items()},native=native['passed'],regression=regression['passed'])),flush=True)
