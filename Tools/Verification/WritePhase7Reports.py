"""Publish local reports only after actual native evidence and technical visual review exist."""
import pathlib,json,sys,datetime,shutil,statistics,html,xml.etree.ElementTree as ET
R=pathlib.Path(__file__).resolve().parents[2];D=R/'Docs/Phase7';E=D/'Evidence/20261116-01'
build,native,regression,play,audit=sys.argv[1:6]
enemy=sys.argv[6]
focus=sys.argv[7] if len(sys.argv)>7 else 'mandate-focus-final-play-20261116-01'
camera=sys.argv[8] if len(sys.argv)>8 else 'camera-visible-final-play-20261116-01'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
n=read(E/native/'result.json');x=read(E/native/'exit.json');b=read(E/(build+'.json'));f6=read(E/regression/'result.json');p=read(E/(play+'.json'));proof=read(E/(audit+'.json'));visual=read(E/'NativeVisualReview.json');perf=read(E/native/'performance.json')
enemyResult=read(E/(enemy+'.json'));assert enemyResult['valid']
focusResult=read(E/(focus+'.json'));cameraResult=read(E/(camera+'.json'))
assert focusResult['valid'] and cameraResult['valid']
baseCases=list(ET.parse(E/(play+'.xml')).iter('test-case'))
failedCases={t.attrib['fullname'] for t in baseCases if t.attrib['result']=='Failed'}
rerunCases=[t for run in [focus,camera] for t in ET.parse(E/(run+'.xml')).iter('test-case')]
assert failedCases=={t.attrib['fullname'] for t in rerunCases} and all(t.attrib['result']=='Passed' for t in rerunCases)
assert n['completed'] and n['failed']==0 and n['runtimeErrors']==0 and x['exitCode']==0
assert f6['completed'] and f6['failed']==0 and f6['runtimeErrors']==0 and read(E/regression/'exit.json')['exitCode']==0
assert b['result']=='Succeeded' and b['errors']==0 and visual['reviewed'] and not visual['humanApproval']
assert int(p['tests']['skipped'])==0 and int(p['tests']['inconclusive'])==0
assert not proof['unexpectedChanges'] and not proof['missing'] and not proof['backupErrors'] and not proof['f7Registry']['errors']
assert len(perf['windows'])==18 and len(perf['overlaps'])==3
assert all(o['grassCovered']>16 and o['sumError']<.03 for o in perf['overlaps'])
f7tests=[t for t in ET.parse(E/(play+'.xml')).iter('test-case') if t.attrib.get('fullname','').startswith('Edrath.Veldrath.Tests.')]
assert f7tests and all(t.attrib['result']=='Passed' for t in f7tests)
assert 'output Render Texture must have a depth buffer' not in (E/native/'Player.log').read_text(encoding='utf-8-sig')
backup=R/'.phase-backups/Phase7ReportDrafts_20261116_01'
assert not backup.exists(),'Inspect prior published reports before regenerating'
backup.mkdir()
for name in ['Phase7ImplementationReport.md','VeldrathEnvironmentReport.md','VegetationSpritesReport.md','VideoReferenceAnalysis.md','Progress.md']:
    if (D/name).exists():shutil.copy2(D/name,backup/name)
date=datetime.datetime.now(datetime.timezone.utc).isoformat()
base='Evidence/20261116-01/'+native
rows=[]
for site in ['entry','dense-west','north-clearing']:
    for mode in ['individual diagnostic','instanced production']:
        ws=[w for w in perf['windows'] if w['site']==site and w['mode']==mode]
        rows.append(f"| {site} | {mode} | {statistics.median(w['medianFps'] for w in ws):.1f} | {statistics.median(w['medianMs'] for w in ws):.2f} | {max(w['p95Ms'] for w in ws):.2f} | {ws[0]['submittedInstances']} / {ws[0]['submittedDraws']} |")
performance='\n'.join(rows)
report=f'''# Fase 7 — primer tramo jugable de Veldrath

Entrega técnica: {date}. **Fase abierta para revisión artística del usuario; no se inicia F8.** Alcance: primera zona ambiental y encuentros existentes, no la totalidad narrativa de la vertical slice del maestro. [Galería](Gallery.html), [estado e historial](Progress.md), [auditoría previa](InitialAuditAndPlan.md), [referencia de vídeo](VideoReferenceAnalysis.md).

## Resultado

Escena nueva `Assets/Scenes/VeldrathReference.unity`: Terrain 3D de 96×112 m, tres recorridos conectados, colinas/depresión, cuatro capas de suelo, niebla/cielo propios y vegetación Pixel Art nueva. Se conservan protagonista, proporciones/paleta, ocho direcciones, clips, motor, controles, Billboard Y y Cinemachine 3.1.7. Las escenas anteriores permanecen recuperables.

Biblioteca de 25 sprites y 25 prefabs/materiales: 21 familias y cuatro variantes. Se colocaron 777 decoraciones vegetales, 4.981 matas GPU y 28 rocas de cuatro mallas compartidas, además de dos hitos de descanso. Ocho plantas recolectables usan un prefab derivado; su silueta se reserva para recursos reales. [Arte](VegetationSpritesReport.md), [entorno](VeldrathEnvironmentReport.md).

Tres encuentros localizados reutilizan perfiles P0 de F4: normales, acorazado/distancia y élite/afligidor; son efigies de ensayo existentes, no enemigos narrativos nuevos. Hay doce interacciones: ocho plantas, dos minerales, un cofre y una mesa de trabajo. Se reutilizan inventario, contenedor, fabricación, Mandato, RestPoint y guardado atómico. El descanso restaura recursos, sin fabricar flechas ni borrar cooldowns.

Entrada: menú principal → «Veldrath · primer tramo». Guardado normal separado bajo `Phase7Reference/inventory-trial.json`; el verificador usa carpetas aisladas bajo sus evidencias. Volver al menú conserva la campaña anterior. No se conceden certificaciones de misión, fragmentos ni materiales de ensayo de la demo como progreso canónico.

| Etapa del encargo | Estado y evidencia |
|---|---|
| 1. Auditoría, vídeo y plan | Inspección real y [auditoría inicial](InitialAuditAndPlan.md); vídeo indexado, sin atribuirle narración no escuchada |
| 2. Terrain y rutas | Implementadas; alturas, cuatro capas, pendientes, rutas físicas y NavMesh comprobados |
| 3. Biblioteca vegetal | 21 familias + cuatro variantes importadas; revisión técnica, aceptación artística pendiente |
| 4. Distribución y movimiento | Agrupaciones, Billboard Y/suelo por familia, viento y culling comprobados |
| 5. Atmósfera | Cielo/niebla/iluminación propios; capturas de cámara jugable disponibles para revisión humana |
| 6. Integración | Movimiento, combate existente, inventario/recursos, Mandato y descanso/guardado/carga ejecutados |
| 7. Verificación y entrega | Edit/Play, EXE Windows real, mediciones, capturas e integridad documentados abajo; no equivale al cierre de toda F7 |

## Pruebas reales

| Ejecución | Resultado | Evidencia |
|---|---|---|
| EditMode general, antes del último ajuste de errores de guardado | 296/296 | [JSON](Evidence/20261116-01/integration-edit-20261116-01.json), [XML](Evidence/20261116-01/integration-edit-20261116-01.xml) |
| Regresión final de guardado/HUD F1, inventario F6 y F7 | 75/75 | [JSON](Evidence/20261116-01/visual-final-edit-20261116-01.json), [XML](Evidence/20261116-01/visual-final-edit-20261116-01.xml) |
| F7 PlayMode dentro de la matriz final | {len(f7tests)}/{len(f7tests)} | [JSON](Evidence/20261116-01/{play}.json), [XML](Evidence/20261116-01/{play}.xml) |
| Regresión PlayMode: cámara, F1, F5, F6 y F7, primer ejecutor | {p['tests']['passed']}/{p['tests']['total']}; tres fallos de ejecución conservados y repetidos abajo | [JSON](Evidence/20261116-01/{play}.json), [XML](Evidence/20261116-01/{play}.xml) |
| Repetición Mandato sin pausa por foco externo | {focusResult['tests']['passed']}/{focusResult['tests']['total']} | [JSON](Evidence/20261116-01/{focus}.json), [XML](Evidence/20261116-01/{focus}.xml) |
| Repetición cámara con Editor sin batchmode | {cameraResult['tests']['passed']}/{cameraResult['tests']['total']} | [JSON](Evidence/20261116-01/{camera}.json), [XML](Evidence/20261116-01/{camera}.xml) |
| Regresión IA/combate F4 aislada del foco externo | {enemyResult['tests']['passed']}/{enemyResult['tests']['total']} | [JSON](Evidence/20261116-01/{enemy}.json), [XML](Evidence/20261116-01/{enemy}.xml) |
| Build Windows real | {b['errors']} errores, {b['warnings']} avisos; {b['seconds']:.2f} s | [Build](Evidence/20261116-01/{build}.json), [log](Evidence/20261116-01/{build}.log) |
| Player F7 | {n['passed']} comprobaciones, cero fallos/errores del juego; salida {x['exitCode']} | [Resultado]({base}/result.json), [salida nativa]({base}/exit.json) |
| Regresión F6 en ese mismo EXE | {f6['passed']} comprobaciones; cero fallos/errores del juego; salida 0 | [Resultado](Evidence/20261116-01/{regression}/result.json), [salida](Evidence/20261116-01/{regression}/exit.json) |

Las comprobaciones del player incluyen cada paso de los recorridos; no son miles de casos independientes. El recorrido rápido prueba física del motor, mientras el movimiento en tiempo real comprueba ocho rumbos/liberación y las capturas de marcha. El combate nativo comprueba percepción y un impacto real del bastón; la finalización forzada posterior de enemigos está identificada como fixture de persistencia, no como juego humano de todos los encuentros.

Edit/Play comprueban pendientes y rutas ida/vuelta, NavMesh, transparencia/importación, Billboard/collider/culling, viento real con control sin viento, recolección/regeneración persistente, cofre y modalidad de UI, descanso/carga, progreso de encuentros, contactos contra tronco y barrido de roca con controles sin collider. Las regresiones de fases anteriores cubren sus controles, animaciones y combate. No equivalen a DualShock 4 físico ni Alt+Tab real, aplazados previamente.

## Rendimiento observado en Windows

{n['graphics']}; CPU {n['processor']}. Ventana efectiva {n['width']}×{n['height']}. Carga hasta disponibilidad de sistemas: {n['loadSeconds']:.2f} s. Memoria Unity asignada al final: {n['memoryBytes']/1048576:.1f} MiB; no es el working set del SO ni una prueba prolongada de fugas.

Mismo EXE, vegetación, cámara y situación; tres ventanas de 90 fotogramas por combinación, 45 de calentamiento, vSync y límite de FPS retirados temporalmente/restaurados. Mediana de las tres medianas; p95 más alto de esas tres ventanas. Escritorio compartido con el Editor principal abierto e inactivo; no benchmark de hardware exclusivo.

| Sitio | Envío de hierba | FPS mediana | ms mediana | ms p95 máx. | Instancias / envíos |
|---|---|---:|---:|---:|---:|
{performance}

[Datos, contadores y catálogo]({base}/performance.json). El contraste es envío individual diagnóstico frente a instancing de producción; no una comparación engañosa entre Editor y player. No se atribuye una mejora donde los valores no la muestren.

El diagnóstico de solapamiento ejecutó controles de cero, una y dos capas y tres vistas reales. Mide capas alfa opacas proyectadas con profundidad desactivada: cota de solapamiento tras recorte, **no** tiempo GPU, coste de texels descartados ni overdraw efectivo con early-Z. Los mapas y medidas están en la galería/JSON. No se obtuvo una medición independiente de tiempo GPU. No se instalaron herramientas para ocultar esa limitación.

Se exige un testigo de hierba renderizada por separado y que la captura conjunta equivalga a sprites + hierba. Solo en esa captura diagnóstica se dibuja la hierba individualmente; los ensayos FPS y el juego normal mantienen instancing. Los primeros mapas de native01/02 no demostraban la presencia de esa capa y quedan señalados como mediciones parciales, sin reutilizarlos como resultado final.

## Problemas corregidos y trazabilidad

- Grupos de hierba con límites de culling insuficientes: fallo inicial conservado y repetición aprobada después de ampliar sus límites.
- Referencia interna de MonoScript experimental sin tipo: Unity informaba cero scripts faltantes pese al componente nulo. Se preservó la escena y se recreó solo el ancla nueva de metadatos, con el mismo Terrain y script externo; recarga/pruebas sin huérfanos. No se reconstruyeron sistemas del personaje.
- Descanso fallido: el checkpoint en memoria ahora cambia después del commit. InvalidDataException se devuelve como error controlado tanto al descansar como al leer datos inválidos. Ensayo de fallo conserva archivo, vida e identificador.
- Ensayos: se corrigió una expectativa de excepción y se respetó la animación real de recolección de 0,22 s. El contacto con un tronco se valida sin exigir que el motor deje de deslizarse alrededor de él.
- Revisión del primer EXE: aviso/botón nuevos sobre el HUD del Mandato. Se reservó el centro inferior al aviso y se usa el prompt E existente para descanso; comprobado también en el ancho mínimo del canvas. ArenaHud sobrescribía el dato real del inventario con su contador de ensayo: el host de inventario es ahora su único presentador, sin cambiar recompensas. El ensayo comprueba monedas reales.
- Rocas demasiado claras: conversión de colores de vértice sRGB a entrada lineal del shader, manteniendo geometría y matiz. Cámaras de diagnóstico con RT sin profundidad generaban avisos de RenderGraph; se añadió profundidad al instrumento, sin cambiar la cámara jugable. [Antes](Evidence/20261116-01/native-f7-20261116-01/07-moss-rocks-window.png), [después]({base}/07-moss-rocks-window.png). El primer player funcional queda conservado y no sustituye la revisión del último.
- Preparación Windows 01 rechazada por escena ausente en la copia aislada. Unity generó 02, pero el informe falló al no existir su carpeta; no se ejecutó ni aprobó. Ambos intentos/logs se conservan. Esta entrega usa {build}.
- Regresión general integration-final-play-01 retirada sin XML final: dos sondas mostraron fotogramas avanzando con timeScale=0. No se cuenta como aprobada. Se separaron los recorridos de IA con el modo de aislamiento de foco ya existente y los grupos de entrada/UI sin ese modo; no se cambió la cámara de producción para acomodar la prueba.
- normal-final-play-01 terminó85/88: dos recorridos antiguos de partículas no alcanzaron CanAct al quedar pausados por foco externo y un recorrido visual usa WaitForEndOfFrame, incompatible con batchmode de Unity Test Runner. Los dos primeros se repitieron con el aislamiento existente; el tercero, sin batchmode. Los tres nombres exactos se cotejaron contra los XML aprobados de repetición. No se cambió código de cámara, partículas, arte ni combate. Esto cubre los88 casos, pero no se presenta el primer intento como88/88.

Cambios previos compartidos: ArenaDirector, ArenaHud, InventoryDemoHost, Bootstrap/SceneLoader, RestPoint, SaveData/SaveStore y lista de escenas. Son extensiones optativas; las demos conservan sus valores predeterminados. Módulo, arte, datos y pruebas F7 son aditivos. [Inventario exacto e integridad](Evidence/20261116-01/{audit}.json). Se comprobaron 5.902 respaldos anteriores, sin faltantes ni alteraciones inesperadas. No se modificaron daños/P0, paquetes, GDD, maestro, protagonista, Cartoon FX ni C1/C2.

El snapshot de la copia de pruebas difiere en cinco archivos: una utilidad de Editor F6 con sus metadatos y una escena temporal del test runner con su metadato. La utilidad no se compila en Windows y la escena temporal no figura en la lista de escenas de build. Se conservaron; el contenido jugable coincide por hash. La normalización del TimeManager de la copia de pruebas no se trasladó al proyecto principal. Verificar el cotejo de contenido en el acta enlazada, sin afirmar igualdad de archivos que difieran.

Respaldos: Phase7Before_20261116_01; TerrainStage2; GroundComponent; EnvironmentVisualPass; DensityBoundsBefore; GameplaySeams; MissingGroundBefore (incluido estado en memoria); RestTransactionBefore; NativeReviewBefore; AlphaWitnessBefore; ReportDrafts y checkpoint final. Todos bajo `.phase-backups`; no se borraron originales ni respaldos. El [manifiesto final](Evidence/20261116-01/FinalCheckpoint.json) inventaría las fuentes nuevas/cambiadas, documentación y su copia verificada. No se instalaron paquetes/programas ni se alteró la raíz Git del directorio personal.

## Pendientes reales

Herramientas utilizadas: Unity y su Test Runner en copia aislada, ejecutores Python/Node locales, ffprobe/ffmpeg y Blender ya instalados para inspección del vídeo, ProfilerRecorder para contadores y la herramienta imagegen integrada para fuentes nuevas. Skills aplicadas: unity-game-brief, unity-3d-level, unity-cli/debug, unity-navigation, unity-lighting, unity-profiling, unity-play-harness, unity-game-ai, unity-game-ui/unity-ui-ugui, unity-scene-optimisation, unity-scene-flow, imagegen y art-asset-registry. Se consultaron sus instrucciones/referencias pertinentes y la matriz por fase; [registro de uso](../DevelopmentRoadmap/ToolsLibrary/UsageLog.md). No se instaló software ni se consumieron APIs externas nuevas.

Aprobación artística y sensación de juego del usuario; balance P0 y recursos de enemigos de prototipo siguen provisionales. Algunas ramas/plantas de primer plano pueden ocultar parte del personaje o props según el ángulo; la densidad/coherencia visual debe revisarse humanamente. Las etiquetas e impactos de enemigos existentes pueden solaparse en combate. La slice completa del maestro aún requiere NPC/misión/decisión, mazmorra y jefe definidos por su diseño; este encargo ambiental no los inventa ni los marca completos. No se construyen otros continentes o las 16 mazmorras. El escenario finito es una referencia, no el mundo completo.

Capturas desde framebuffer de Windows y cámara del juego, identificadas por separado. Los cuatro tamaños 1280×960, 1920×1080, 2560×1080 y 900×1600 son renders fuera de pantalla con presentación entera; no se presentan como cuatro ventanas físicas ni como aprobación humana. Los bloques de salida tienen cero píxeles desiguales en los cuatro casos; el formato vertical conserva una fila superior de letterbox. [Medición](Evidence/20261116-01/IntegerPresentationCheck-02.json), [acta de revisión técnica](Evidence/20261116-01/NativeVisualReview.json). El primer comprobador de bloques no contemplaba el origen vertical de PNG y queda conservado con su resultado; se corrigió el comprobador, sin retocar las imágenes.

Ejecutable: [Edrath.exe](../../Builds/Windows/{build}/Edrath.exe). Trabajo detenido para revisión; F7 permanece abierta.
'''
(D/'Phase7ImplementationReport.md').write_text(report,encoding='utf-8')
(D/'VeldrathEnvironmentReport.md').write_text('''# Veldrath — entorno del primer tramo

Referencia de trabajo de 96×112 m; datos de altura de 12 m, rango real 1,356–9,341 m. Heightmap 257, alphamap 256; cuatro muestras de suelo 64×64 propias: bosque, senda, musgo y piedra. Escala derivada de cápsula 1,8 m/radio 0,4, paso 0,2 y caminar 4 m/s; no dimensiones canónicas.

Entrada al sur; camino principal sinuoso al claro norte y dos desvíos que regresan al mismo eje. Altura del eje de rutas validada por 517 muestras, pendiente máxima 2,59°; el ancho útil completo se comprueba por debajo de 25°. Colina noroeste, hondonada este, troncos/raíces, agrupaciones y claros permiten orientarse sin inventar hitos narrativos. Rutas recorridas ida/vuelta con el motor real y verificadas en NavMesh.

777 decoraciones y 4.981 matas de hierba en parches, no filas ni una planta única. Las 60 decoraciones con la silueta recolectable se sustituyeron por hoja ancha conservando posición; las ocho plantas de gameplay se distinguen como fuentes reales. Árboles y rocas con proxies físicos, vegetación pequeña sin colisiones de locomoción. Los recursos F6 conservan sus contratos de interacción. No se añadieron NPC o pedestales sin misión.

Tronco/raíces se orientan como elementos de suelo; formas verticales giran solo en Y mediante un hijo visual, sin mover collider ni raíz. Viento acotado por altura, fase según posición y ritmos variados; restos de suelo/troncos no se ondulan. Shader URP recortado, profundidad escrita y sombras para árboles/rocas; sin mezcla alfa para toda la planta. Los materiales originales del protagonista no se sustituyeron.

Sol controlado, relleno suave sin sombra adicional, ambiente Trilight, cielo nublado nativo y niebla exponencial 0,017. Ajustes propios de esta escena, no del pipeline global. Se revisó la legibilidad desde el juego; la conformidad artística corresponde al usuario. No se cambió lente, seguimiento, controles ni Cinemachine 3.1.7.

Culling por distancia de los SpriteRenderer, revisado cada ocho fotogramas; árboles 105 m, medianas 65 m, pequeñas 38 m y suelo 40 m. La hierba usa grupos espaciales de 8 m, máximo 400 matrices, culling de frustum/distancia 40 m, 480 grupos. No hay GameObjects/colliders por brizna. Geometría mínima y culling antes de introducir otro sistema LOD o paquetes. La comparación nativa mide el resultado; no se atribuyen ahorros por intuición.

[Informe de implementación y resultados actuales](Phase7ImplementationReport.md), [galería](Gallery.html). Fuente de composición: Evidence/20261116-01/EnvironmentPlacement.json; ampliación: DensityVisualPass.json; integración: GameplayComposition.json. La primera versión visual y los fallos de autoría/culling permanecen como evidencia histórica. No se declara cerrada la Fase 7.
''',encoding='utf-8')
art=read(E/'VegetationImport.json')['items'];table='\n'.join(f"| {a['id']} | {a['width']}×{a['height']} | {a['opaque']} | {a['ground']} |" for a in art)
(D/'VegetationSpritesReport.md').write_text(f'''# Vegetación Pixel Art — biblioteca inicial

25 sprites individuales, 21 familias y cuatro variantes. Se crearon 26 fuentes: las enredaderas tienen dos propuestas conservadas; solo se utiliza su derivado v002. Fuentes/prompts en `ArtDirection/candidates/Phase7Vegetation_v001`, derivados en `Assets/Game/Art/Phase7Vegetation_v001`. El primer intento de enredaderas con halo no se presenta como aprobado.

Proceso: recorte de caja alfa, muestreo vecino más próximo, subconjunto ambiental de 24 colores existentes, alfa binario con umbral 128, margen transparente y pivote de base a dos píxeles; 64 PPU, Point, sin compresión ni mipmaps para sprites. Los restos de suelo usan pivote central. No se cambian píxeles del protagonista. El alfa de fuentes sin procesar puede tener valores parciales; los PNG importados de juego no.

| Recurso | Resolución importada | Píxeles opacos | En suelo |
|---|---:|---:|---|
{table}

Un SpriteRenderer/material/prefab por recurso; variante adicional HarvestableHerb utiliza el contrato de recolección F6 y la nueva planta, manteniendo su modelo anterior inactivo. No duplica inventario ni recompensas. Los cuatro tipos de matas se reutilizan como mallas instanciadas; no son sprites adicionales ni miles de imágenes nuevas.

Registro append-only: `ArtDirection/assets.jsonl`; fuentes, linaje, derivados, shader, terreno, rocas y revisiones. Estado **candidate**, sin aprobación humana automática. [Índice de importación](Evidence/20261116-01/VegetationImport.json), [hoja técnica](Evidence/20261116-01/SpriteLibrary.png), [índice y escala de la hoja](Evidence/20261116-01/SpriteLibrary.png.json). La hoja es una composición de QA y no se importa al juego; los originales individuales siguen intactos.

Se revisaron los 25 derivados y capturas de mundo/player. Point/PPU/alfa/materiales/prefabs se verificaron en EditMode; Billboard/culling/collider y viento real con control negativo en PlayMode. La revisión técnica no garantiza todas las combinaciones artísticas posibles ni reemplaza la aceptación del usuario. [Resultados y límites de Windows](Phase7ImplementationReport.md), [galería](Gallery.html).
''',encoding='utf-8')
sections=[('Vista general desde la entrada','01-entrance'),('Camino principal','02-main-path'),('Bosque denso','03-dense-west'),('Claro norte','04-clearing'),('Árboles y raíces','05-tree-roots'),('Plantas en el mundo','06-plants'),('Rocas y suelo','07-moss-rocks'),('Punto de interés','08-point-of-interest'),('Protagonista en movimiento','09-walking'),('Cofre e inventario','10-chest-ui'),('Combate existente','11-combat'),('Descanso y guardado','12-rest-ui'),('Rendimiento medido','13-performance-site')]
figures=''.join(f'<section><h2>{html.escape(label)}</h2><a href="{base}/{name}-window.png"><img loading="lazy" src="{base}/{name}-window.png" alt="{html.escape(label)}: framebuffer nativo"></a><p>Framebuffer real de Windows. <a href="{base}/{name}-world.png">Render directo de cámara sin UI</a>.</p></section>' for label,name in sections)
overlap=''.join(f'<figure><img loading="lazy" src="{base}/overlap-{o["site"]}.png" alt="Capas combinadas {o["site"]}"><figcaption>{o["site"]}: cobertura {o["coverage"]:.1%}; media {o["meanCovered"]:.2f}, p95 {o["p95Covered"]:.1f}, máximo {o["max"]:.1f} capas alfa. Controles 0/1/2: {o["negativeMax"]:.2f}/{o["oneMax"]:.2f}/{o["twoMax"]:.2f}.</figcaption></figure><figure><img loading="lazy" src="{base}/overlap-{o["site"]}-grass-only.png" alt="Testigo de hierba {o["site"]}"><figcaption>Hierba sola: {o["grassCovered"]} píxeles. Error máximo combinado − sprites − hierba: {o["sumError"]:.4f}.</figcaption></figure>' for o in perf['overlaps'])
library=''.join(f'<figure><img loading="lazy" src="../../Assets/Game/Art/Phase7Vegetation_v001/{a["id"]}.png" alt="{a["id"]}"><figcaption>{a["id"]} · {a["width"]}×{a["height"]}</figcaption></figure>' for a in art)
resolutions=''.join(f'<figure><a href="{base}/integer-{w}x{h}.png"><img loading="lazy" src="{base}/integer-{w}x{h}.png" alt="{w}×{h}"></a><figcaption>Render fuera de pantalla, presentación entera {w}×{h}; no ventana física.</figcaption></figure>' for w,h in [(1280,960),(1920,1080),(2560,1080),(900,1600)])
(D/'Gallery.html').write_text(f'''<!doctype html><html lang="es"><meta charset="utf-8"><title>Veldrath · primer tramo</title><style>body{{font:17px system-ui;background:#10191c;color:#dfdfcc;max-width:1280px;margin:auto;padding:28px}}a{{color:#a9ced3}}img{{max-width:100%;height:auto;image-rendering:pixelated}}section{{margin:36px 0}}figure{{margin:12px 0}}.library{{display:grid;grid-template-columns:repeat(auto-fit,minmax(220px,1fr));gap:20px}}.library img{{height:260px;max-width:100%;object-fit:contain}}summary{{cursor:pointer;padding:18px;background:#273e34}}p,figcaption{{line-height:1.55}}.notice{{padding:18px;background:#394135}}</style><h1>Veldrath · Bosque Marchito</h1><p class="notice">Primer tramo de referencia. Fase 7 abierta para revisión humana; sin F8. <a href="Phase7ImplementationReport.md">Informe, pruebas y límites</a> · <a href="VegetationSpritesReport.md">Biblioteca</a> · <a href="VideoReferenceAnalysis.md">Vídeo</a>.</p><p>{html.escape(n['graphics'])}. Carga {n['loadSeconds']:.2f} s. Todas las imágenes de mundo proceden de Unity; no son imágenes generadas para simular el juego. La vista general usa la cámara jugable, no una vista aérea de Scene.</p>{figures}<details><summary>Cuatro resoluciones de presentación del mundo</summary>{resolutions}</details><details><summary>Capas alfa proyectadas: medición y controles</summary><p>Negro: sin cobertura; verde: menos de 2; ocre: menos de 4; rojo: 4 o más. Profundidad desactivada, tras recorte alfa. No es una lectura del coste GPU ni incluye los texels transparentes descartados.</p>{overlap}</details><details><summary>25 sprites individuales nuevos</summary><div class="library">{library}</div></details><p>Originales, pruebas, errores iniciales y respaldos conservados. Aprobación artística pendiente del usuario.</p></html>''',encoding='utf-8')
print(json.dumps(dict(reports=3,gallery='Docs/Phase7/Gallery.html',utc=date,native=native,phaseClosed=False)),flush=True)
