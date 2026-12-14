"""Render requested reports from preserved real test/build artifacts. No result is invented."""
import pathlib,json,xml.etree.ElementTree as ET,html,datetime
root=pathlib.Path(__file__).resolve().parents[2];docs=root/'Docs/Phase9';e=docs/'Evidence/FreeImplementation_20261121_01'
def read(name,default=None):
    p=e/name;return json.loads(p.read_text(encoding='utf-8-sig')) if p.is_file() else default
def emit(name,text):(docs/name).write_text(text.strip()+'\n',encoding='utf-8')
def link(path):return '['+path.name+']('+path.relative_to(docs).as_posix()+')'
summary=read('VerificationSummary.json',{});protection=read('ProtectionCheck.json',{});model=read('EconomyModel.json',{});registry=read('AssetRegistryCurrentTaskCheck.json',{})
builds=sorted(e.glob('edrath-f9-cumulative-*.json'));build=json.loads(builds[-1].read_text()) if builds else None
native=[]
for p in sorted(e.glob('Native*/result.json')):
    d=json.loads(p.read_text());native.append(dict(path=p.relative_to(root).as_posix(),completed=d.get('completed'),passed=d.get('passed'),failed=d.get('failed'),runtimeErrors=d.get('runtimeErrors'),error=d.get('error')))
tables='| Ejecución real | Aprobadas / total | Fallidas |\n|---|---:|---:|\n'
for r in summary.get('runs',[]):tables+=f"| [{pathlib.Path(r['path']).name}]({r['path'][len('Docs/Phase9/'):]}) | {r['passed']}/{r['total']} | {r['failed']} |\n"
nativeTable='| Ejecutable: ejecución | Controles aprobados | Fallidos | Errores runtime | Completa |\n|---|---:|---:|---:|---|\n'
for r in native:nativeTable+=f"| [{r['path'].split('/')[-2]}]({r['path'][len('Docs/Phase9/'):]}) | {r['passed']} | {r['failed']} | {r['runtimeErrors']} | {r['completed']} |\n"
if not native:nativeTable+='| No ejecutado | — | — | — | No |\n'
buildText=f"`{build['output']}`; resultado **{build['result']}**, {build['errors']} errores, {build['warnings']} advertencias; {build['bytes']:,} bytes, {build['seconds']:.1f} s." if build else '**Build no generada todavía.**'
common='''
Entrega técnica del 22/11/2026; tarea y respaldos iniciados el 21/11/2026.
Fase 9 abierta. Presupuesto USD 0. Sin inicio de Fase 10 ni aprobación artística automática.
Proyecto oficial y única campaña: `C:/Users/Kevin/EDRARH`, `Assets/Scenes/VeldrathReference.unity`, Boot → menú → crear/Continuar. Unity 6000.5.5f1, URP 17.5.0 y cuenta/perfil Cuenta2 conservados.
'''
emit('FreeAssetImplementationReport.md',f'''# F9 — implementación acumulativa gratuita de Veldrath

{common}

## Resultado integrado

Cuatro brazos de agua descendentes, cauces con suelo físico refinado, seis puentes con apoyos y navegación, dos asentamientos en las reservas existentes (3 y 5 edificios), seis servicios que reutilizan inventario/fabricación/herrería, dos grupos de ruinas de linde, ocho encuentros exteriores persistentes y ocho recursos de una sola recompensa. Los vendedores usan el banco Pixel Art 2D existente; no hay NPC 3D nuevos. Tres iconos regionales propios completan el catálogo del boticario.

La base previa se reutilizó; no se creó otro proyecto ni una demo/build por fase. Los prefabs, mapas, entradas, cuatro mazmorras y progresión anterior permanecen en la campaña. La nueva build es una validación acumulativa solicitada expresamente.

## Recursos gratuitos evaluados

| Candidato oficial | Consulta pública del 21/11/2026 | Decisión real |
|---|---|---|
| [Simple Water Shader](https://assetstore.unity.com/packages/2d/textures-materials/water/simple-water-shader-364730) | FREE, 496.1 KB publicados, Unity 6000.3.9/URP declarados | Sin copia local ni descarga oficial utilizable desde esta sesión; compatibilidad exacta 6000.5.5/17.5 no certificada. Agua propia. |
| [Slavic Medieval Village Free](https://assetstore.unity.com/packages/3d/environments/fantasy/slavic-medieval-village-free-modular-environment-kit-167010) | FREE, 27.8 MB publicados; Unity 2022.3.62/URP declarados | Sin adquisición autenticada/copia local utilizable; arquitectura propia. |
| [MossgateRuins](https://assetstore.unity.com/packages/3d/environments/mossgateruins-417884) | FREE, 943.7 KB publicados; Unity 6000.4.3/URP declarados | Sin descarga oficial utilizable/copia local; ruinas propias. |

Las fichas consultadas remiten a Standard Unity Asset Store EULA y no mostraban una promoción temporal. No se completó adquisición/importación ni se certificaron dependencias/instalación exacta; por ello no se incorporó ningún archivo de esos paquetes. No se usaron reuploads. **Paquetes nuevos descargados/importados: 0; compras, APIs y dependencias nuevas: 0.** Esto no declara incompatibles los paquetes: faltaba una copia oficial comprobable. La autorización permite desarrollar internamente cuando un candidato no supera la verificación.

## Archivos, respaldo y conservación

Respaldo inicial: `.phase-backups/Phase9FreeImplementation_20261121_01/Manifest.json`, 94 archivos y hashes verificados. Respaldos adicionales identificados en [ProtectionCheck.json](Evidence/FreeImplementation_20261121_01/ProtectionCheck.json). No se eliminó ninguna build ni respaldo.

Inventario exacto: [archivos modificados/nuevos y comprobaciones](Evidence/FreeImplementation_20261121_01/ProtectionCheck.json). {len(protection.get('modified',[]))} archivos previos modificados, {len(protection.get('new',[]))} archivos nuevos en Assets/Packages/ProjectSettings; {len(protection.get('missing',[]))} archivos previos ausentes. El manifiesto enumera también metas y recursos generados.

Fuera de esas carpetas se actualizan `CurrentTaskState.json`, `DefinitiveMasterChecklist.md`, `ToolsLibrary/UsageLog.md` y el ledger append-only `ArtDirection/assets.jsonl`; se añaden los cinco informes, la galería, cinco utilidades de verificación/entrega y sus evidencias. [Lista completa de entrega y artefactos documentales nuevos](Evidence/FreeImplementation_20261121_01/FullDeliveryFileManifest.json).

Cambios principales: `VeldrathGround.cs`, `VeldrathRegionalTerrainGrid.cs`, `CanonicalVeldrathDirector.cs`, nuevo parcial `CanonicalVeldrathExteriorEncounters.cs`, contrato de datos `VeldrathRiverNetwork`/`VeldrathSettlementContent`/`VeldrathExteriorContent`; `InventoryDemoHost.AddWorldSource` admite un visual opcional conservando el mismo dueño de las transacciones. Autores regionales y recursos versionados en `Assets/Game/Data/Phase9Veldrath/`; datos en `Assets/Game/Resources/F9Settlements.asset` y `F9ExteriorEncounters.asset`. Captura y ejecutores existentes recibieron soporte de pruebas batch, sin cambiar la cámara del juego. Pruebas nuevas: `RegionalRiverContracts`, `RegionalImplementationContracts`, `RegionalImplementationJourney`.

La escena conserva los 12.948 IDs serializados anteriores y los bloques de cámara/prefabs, según el comprobador. Los 3.500 árboles y 11.821 plantas conservan familia/X/Z: solo cinco Y ajustadas al suelo excavado. `Packages` y los ajustes globales se verifican contra hashes iniciales al terminar. Los 20 efectos aprobados, C1/C2, sprites del protagonista, controles, armas, cofre y mazmorras no se reemplazaron.

## Verificación real e incidencias

{tables}

Los renglones son ejecuciones históricas, incluidas repeticiones; **no se suman como suites independientes**. [VerificationSummary.json](Evidence/FreeImplementation_20261121_01/VerificationSummary.json) deduplica por plataforma y nombre completo y conserva los mensajes fallidos.

- Primera prueba de río: 7/9, dos llegadas flotaban .416 m y 2.275 m. Corregidas muestreando suelo físico en vez de interpolar alturas de la ruta; repetición 9/9. Detalles estáticos agrupados: tres renderizadores por puente.
- Primera regresión EditMode: 378/380. Faltaban tres iconos de ingredientes y la prueba del bosque consultaba el grid previo. Se crearon iconos propios 32 px y se conservó la exigencia de altura exacta, usando el grid de la escena vigente.
- Primer PlayMode: 0/1. Un SpriteRenderer duplicado en la inicialización de vendedores impedía completar el arranque. Corregido creando el plano billboard antes del renderer; raíz y plano separados para mantener las ocho vistas. Repeticiones preservadas.
- Segunda regresión EditMode: 382/383. Unity reserializó el paso fijo de `TimeManager.asset` (2822400 → 2822399 cuentas). Se preservó esa evidencia y se restauraron los bytes originales desde una copia cuyo SHA coincide con la línea base; no se cambia la regla física del proyecto.
- Primera regresión PlayMode amplia: 25/27. El boticario esperaba las 17 fuentes previas y la prueba Smoke del explorador no preparaba foco/disponibilidad en batch. Se mantuvieron las comprobaciones de interacción y se añadieron las fuentes nuevas al recuento con unicidad de IDs; se preparó foco simulado y disponibilidad antes de interactuar. Repetición focal: 2/2. No se modificó combate/diálogo para hacer pasar estas pruebas.
- Compilaciones iniciales de autores detectaron imports de namespace ausentes; corregidos, logs originales conservados. Son fallos de preparación, no pruebas aprobadas.
- El verificador documental encontró primero un manifiesto antiguo de investigación con otro esquema. Se acotó a los ocho respaldos de esta tarea; repetición verificada. Ese fallo de herramienta se conserva en `DeliveryVerifierInitialFailure.json` y no se cuenta como prueba Unity.
- Primeras panorámicas con niebla/iluminación distante impedían leer la geometría; se conservaron. `images-v002` quita niebla solo en memoria y `images-v003` usa colores planos Unlit temporales para la panorámica esquemática. No cambia materiales fuente ni la apariencia guardada del juego.

## Build y ejecutable

{buildText}

{nativeTable}

Los logs y recibos quedan en `Logs/Phase9-*` y [evidencias](Evidence/FreeImplementation_20261121_01/). El ejecutor nuevo usa guardados aislados; no toca el progreso del usuario. Las capturas batch son renders de cámara, no capturas de una ventana presentada. No se activó la ventana de Unity ni se usaron llamadas para traerla al frente.

## Límites y revisión humana

La prueba de los ocho encuentros inyecta daño letal **después de comprobar aparición, percepción y persecución**, para aislar persistencia/recompensas. No equivale a ocho victorias manuales ni valida dificultad final. La regresión de mazmorras y el ejecutor canónico sí prueban sus rutas de combate existentes; sus resultados figuran por separado.

Balance P0: modelo de {model.get('total','pendiente')} EXP, nivel {model.get('levelAtTotal','pendiente')} al recoger todo lo modelado; no se alteró la curva global. Pendientes: una partida humana completa, lectura de telegráficos en grupos, consumo real de curas/recursos, aceptación de arquitectura/agua/paleta y pruebas de rendimiento en otras máquinas. Las casas son exteriores, con puertas cerradas; no se añadieron interiores ni narrativas nuevas. Los servicios reutilizan arte de NPC existente, sin afirmar nuevos personajes artísticos finales. El agua no implementa natación ni simulación de fluidos.

Registro artístico: seis IDs actuales comprobados por SHA y estado candidate; [comprobación acotada](Evidence/FreeImplementation_20261121_01/AssetRegistryCurrentTaskCheck.json). La comprobación global del ledger devuelve código {registry.get('globalLedgerExit','N/D')} por {registry.get('globalLedgerErrors','N/D')} incidencias históricas de esquema/hashes; no se borró ni reescribió esa historia para ocultarlas. No se presenta el ledger completo como limpio.

## Cómo probar

Abrir `Assets/Scenes/Boot.unity` y Play, o ejecutar la build nueva sin argumentos de verificación. Usar el flujo normal de campaña, crear personaje o Continuar. Seguir los caminos del atlas hacia los dos asentamientos y las cuatro entradas regionales. Los cruces ocupan las seis intersecciones documentadas; acercarse a las sendas activa los grupos exteriores. E abre servicios/recursos, I inventario y M atlas, con los controles existentes. Descansar para guardar y probar Continuar. Un encuentro ya despejado no vuelve a entregar EXP. Revisar [galería antes/después](ImplementationReview/index.html).

No se cierra F9. La aprobación visual final corresponde al usuario.
''')
emit('WaterAndRiverImplementationReport.md',f'''# F9 — agua y cauces

{common}

Cuatro brazos conservan los puntos X/Z y el perfil descendente del plan `RegionalRiverProfilePlan_20261120_01.json`, con una fuente compartida. El agua se resuelve con shader URP propio `Edrath/VeldrathRiverWater`, tono frío oscuro, ondas escalonadas y espuma en el borde; el reloj es escalado y se congela en pausa. No se modificó URP, ningún shader de terceros ni la cámara.

Se refinaron 2.305 celdas afectadas a triángulos de 1 m, reemplazando referencias de 43 chunks por mallas versionadas. El grid v002 y sus mallas originales permanecen. El fondo se rebaja hasta agua −0,45 m, con orilla de 25°; ese margen sustituye los 0,25 m del plan técnico para evitar que la interpolación de triángulos gruesos corte el agua. No se sube el relieve ni se toca el terreno protegido F7. `VeldrathGround.At` distingue cubierta del puente y fondo; la malla tiene colisión física, el agua visual no bloquea la navegación.

`WaterAuthor01.json` confirma autoría; sus campos por defecto como `maxWaterIntrusion=0` **no son mediciones**. La verificación real de cobertura está en `RegionalRiverContracts.WaterIsBelowRealBankTrianglesAcrossAllFourArms` (más de 1.000 posiciones contra triángulos interpolados). También se ejecutan descenso común y ausencia de elevación/invasión del área protegida. Resultados y fallos: [índice de pruebas](Evidence/FreeImplementation_20261121_01/VerificationSummary.json).

La navegación existente se volvió a hornear en un asset nuevo; las pruebas verifican conexiones y el controlador físico cruza las cubiertas. El agua no tiene natación, corrientes físicas, refracción ni interacción de fluidos. Los empalmes y la estética requieren revisión humana de la [fuente y brazos](ImplementationReview/index.html); no se afirma validación artística por compilar el shader.

Rendimiento: cuatro superficies, sin simulación por partícula ni render feature nuevo. La escena diagnóstica cuenta 225.074 triángulos de malla authored y 388 renderizadores en total; esto no es el número de draw calls de un frame. En el EXE Development/batch con gráficos, RTX4050 Laptop, 1280×720 y objetivo 60 fps, tres ventanas de 90 frames tras 30 de calentamiento midieron medianas 16,61–16,65 ms, p95 17,49–18,20 ms y peor 25,30 ms. Son intervalos Stopwatch entre frames con limitador, no tiempos GPU ni un benchmark. El Editor a 640×480 es otro instrumento y no se resta para afirmar mejoras. El contador total Draw Calls Count no estaba expuesto: N/D, no cero. Datos/catálogos reales en las carpetas Play/Native de evidencia.
''')
emit('SixBridgesImplementationReport.md',f'''# F9 — seis puentes físicos

{common}

Se construyeron los seis cruces de `RegionalWaterPlan_20261120_01.json`, ajustados a las rutas existentes. Cubiertas de 6 m, madera oscura, largueros, barandillas y apoyos de piedra propios. MeshCollider de cubierta y proxies de barandilla; navegación horneada. Los extremos muestrean el terreno original real y se prolongan sobre ambas orillas. No se reemplazaron las seis rutas ni se quitó el bosque.

La primera comprobación pasó 7/9: los puentes 1 y 6 tenían una llegada suspendida .416144 m y 2.274960 m. La interpolación de las pocas alturas de la polilínea no representaba el terreno fino; se corrigió usando muestras físicas. `river-edit-01.xml` fallido se conserva, `river-edit-02.xml` pasó 9/9. No se amplió la tolerancia para ocultar el error.

La aceptación acumulativa recorre **los seis cruces con el motor de producción**. Solo usa teleport de preparación para situar al actor antes de cada puente; durante el cruce camina la secuencia de puntos y registra raycast, soporte esperado, altura y ausencia de vuelo/caída. Se comprueba además ruta NavMesh completa y pausa. No se cuentan las capturas como pruebas de colisión.

Cada puente tiene tres renderizadores agrupados por material, en vez de un renderer por poste/tablón; los colliders se conservan. Mallas y NavMesh versionados en `WaterAndBridges_v001` y `BridgeLandings_v002`; los candidatos iniciales también permanecen. [Resultados](Evidence/FreeImplementation_20261121_01/VerificationSummary.json), [galería de los seis cruces](ImplementationReview/index.html), [protección](Evidence/FreeImplementation_20261121_01/ProtectionCheck.json). La prueba automatizada no sustituye la revisión humana de barandillas y presentación.
''')
emit('SettlementsImplementationReport.md',f'''# F9 — asentamientos y ruinas

{common}

Se ocuparon las dos reservas existentes, sin mover sus centros: ciudad 1 `(249.6,21.6)` y ciudad 2 `(297.6,357.6)`. Se colocaron 3 y 5 edificios según espacio libre real de caminos, boticario, agua y otras huellas. Cada exterior reúne cimientos de piedra, muros, vigas, contrafuertes, ventanas/postigos, puerta, escalones, tejado inclinado, caballete y chimenea. Texturas propias de 32 px, paleta apagada, filtrado Point, sin recursos externos ni modificación de materiales originales.

No hay interiores nuevos: las puertas permanecen cerradas. El criterio es completar los exteriores y accesos pendientes en la reserva, no certificar una ciudad artística final. Dos grupos pequeños de muros rotos/pilares completan lindes; no alteran ninguna de las cuatro mazmorras ni sus entradas.

Seis mostradores (comercio, fabricación y herrería por asentamiento) se incorporan al mismo `InventoryDemoHost` con IDs estables. Transacciones, precios, estaciones, panel modal y guardado siguen en sus dueños existentes. Los comerciantes/herrero de entrada y el boticario original permanecen donde estaban. Los asistentes nuevos reutilizan el banco Pixel Art del boticario con variación de tintes, root/plane separados y ocho vistas; son presentación provisional reutilizada, no NPC 3D ni nuevos personajes canónicos.

El ejecutor abre/cierra cada servicio desde una posición físicamente accesible y verifica la suspensión/liberación del input. Los contratos comprueban edificios con colliders, shaders soportados y como máximo seis renderizadores agrupados por edificio. La persistencia se prueba por el guardado existente, sin introducir un segundo inventario.

Fallos iniciales: namespace faltante en el autor y renderer duplicado al crear asistentes; corregidos y conservados en logs/primer Play fallido. [Resultados reales](Evidence/FreeImplementation_20261121_01/VerificationSummary.json), [datos de edificios y servicios](Evidence/FreeImplementation_20261121_01/SettlementsAuthor01.json), [antes/después y cámara de juego](ImplementationReview/index.html).

Pendiente aceptación humana de siluetas, escala percibida, repetición de sprites, orientación de fachadas y grado de detalle. El número de edificios no se presenta como un mandato nuevo del GDD ni como cierre automático de F9.
''')
balance=(e/'BalanceChanges01.txt').read_text(encoding='utf-8-sig') if (e/'BalanceChanges01.txt').exists() else 'Pendiente.'
emit('ExteriorEncountersAndBalanceReport.md',f'''# F9 — encuentros exteriores y balance P0

{common}

Ocho zonas, dos por acceso a las cuatro mazmorras, con inicio por proximidad y un solo encuentro activo. Se reutilizan ArenaDirector, percepción, coordinación, ataques, daño, estados, presentación 2D y recompensas. Se selecciona una familia por ID explícito, sin sustituir un enemigo por otro de igual rol. La composición escala de un lobo a combinaciones de apoyo, control y bestia; 1–3 enemigos por zona, posiciones muestreadas y conectadas sobre el NavMesh existente.

El parcial `CanonicalVeldrathExteriorEncounters` adapta la campaña al Arena actual. Usa slots estables 2–9 para que los IDs de recompensa no colisionen con los dos encuentros F7 (0–1). Mientras un encuentro regional está activo, `Completed` conserva el checkpoint anterior de F7. Al despejar se registra el bit correspondiente en `VeldrathRegionalState.exteriorEncounterMask` ya existente y una claim de EXP; se restauran perfiles/ondas anteriores. No cambia el esquema de guardado. Morir, pausar o cargar no fabrica una victoria. La restauración cancela el encuentro y limpia actores/transitorios por la API existente.

## Valores iniciales → nuevos

Solo clones versionados para estos encuentros; perfiles originales, arte, especies, roles y guardianes canónicos conservados.

```text
{balance.strip()}
```

Recompensa por despejar: 80, 120, 160, 200, 240, 280, 320 y 360 EXP; niveles sugeridos 1, 2, 3, 4, 5, 6, 8 y 10. Se conserva la fórmula de EXP por enemigo `30 + rol*8` (jefe 200), precios/recetas/reglas de armas existentes y curva global. Las ocho fuentes nuevas conceden 70 EXP una sola vez, con hierbas/materiales de Veldrath u ore/basic; no habilitan farmeo de EXP. Recursos y encuentros despejados mantienen claims al cargar/Continuar. Las fuentes renovables previas conservan su contrato propio.

## Modelo, no partida humana

| Fuente única considerada | EXP |
|---|---:|
| Muertes en exteriores nuevos | {model.get('exteriorKills','N/D')} |
| Despejar ocho zonas | {model.get('exteriorCompletion','N/D')} |
| Ocho recursos nuevos | {model.get('regionalGathering','N/D')} |
| Enemigos de las tres mazmorras locales | {model.get('localDungeonKills','N/D')} |
| Sus tres secretos | {model.get('localSecrets','N/D')} |
| Boticario | {model.get('apothecary','N/D')} |
| Exterior F7 y Santuario | {model.get('legacyExteriorAndSanctuary','N/D')} |
| Total modelado | **{model.get('total','N/D')}** |

El nivel 10 requiere 4.500 EXP; el total modelado cae en nivel {model.get('levelAtTotal','N/D')}. No incluye EXP opcional del gathering inicial ni inventa recompensas de misión adicionales. Es un cálculo de los assets actuales, no una medición de duración/dificultad de campaña ni garantía de que todo recorrido opcional llegue al mismo nivel. [Modelo JSON](Evidence/FreeImplementation_20261121_01/EconomyModel.json).

## Verificación y límites

[Pruebas completas y fallidas iniciales](Evidence/FreeImplementation_20261121_01/VerificationSummary.json). La aceptación nueva prueba trigger automático, pausa con enemigos, muerte por receptor existente, limpieza al cargar, aparición/IA de las seis familias a través de ocho zonas, recolección, recompensas de una vez y guardado/Continuar. Las muertes de enemigos se inyectan para aislar contratos de persistencia; no son combate manual ni prueban el balance definitivo. Las regresiones de familias, armas, efectos y mazmorras se ejecutan por separado y conservan su alcance.

Pendiente: partida humana 1–10 con las cuatro armas, consumo real de pociones, caminos opcionales, presión de combinaciones, derrotas/reintentos y percepción visual de todos los telegráficos. No se cierra F9 ni se inicia F10 por el modelo aritmético.
''')
cards=[]
labels={'panorama':'Panorámica regional','source':'Fuente y cauces','town1':'Asentamiento 1 · tres edificios','town2':'Asentamiento 2 · cinco edificios'}
for i in range(1,7):labels['bridge'+str(i)]='Puente '+str(i)
for id,label in labels.items():
    folder='images-v003' if id=='panorama' else 'images-v002'
    label=label+' · esquema con materiales planos temporales' if id=='panorama' else label
    cards.append(f'<section><h2>{html.escape(label)}</h2><div class="pair"><figure><a href="{folder}/{id}-before.png"><img loading="lazy" src="{folder}/{id}-before.png" alt="Antes reconstruido: {html.escape(label)}"></a><figcaption>Antes · reconstrucción geométrica en memoria</figcaption></figure><figure><a href="{folder}/{id}-after.png"><img loading="lazy" src="{folder}/{id}-after.png" alt="Después: {html.escape(label)}"></a><figcaption>Después · geometría actual</figcaption></figure></div></section>')
plays=sorted(e.glob('Play-*/CampaignSnapshot.json'),key=lambda p:p.stat().st_mtime)
game=[]
if plays:
    folder=plays[-1].parent
    for name in ['Bridge1-arrival','Bridge6-arrival','Settlement1','Settlement2','Encounter1','Encounter4','Encounter8']:
        p=folder/(name+'.png')
        if p.exists():
            url='../Evidence/FreeImplementation_20261121_01/'+folder.name+'/'+p.name;game.append(f'<figure><a href="{url}"><img loading="lazy" src="{url}" alt="Cámara de juego {name}"></a><figcaption>Cámara del juego · {name} · render fuera de pantalla, sin HUD overlay</figcaption></figure>')
page='''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Edrath · F9 acumulativa</title><style>body{margin:auto;max-width:1440px;padding:24px;background:#111c20;color:#e4e7dd;font:17px/1.55 system-ui}h1,h2{color:#c0ceae}a{color:#b9d6d5}img{width:100%;image-rendering:pixelated}figure{margin:0}figcaption{padding:8px;color:#c4cbc3;font-size:14px}.pair{display:grid;grid-template-columns:1fr 1fr;gap:12px}section{margin:36px 0;padding-top:12px;border-top:1px solid #435352}.note{background:#253139;padding:16px;border-left:4px solid #a2b89b}button{padding:10px;background:#34463c;color:white;border:1px solid #8c9b86;cursor:pointer}@media(max-width:800px){.pair{grid-template-columns:1fr}}.after-only .pair figure:first-child{display:none}.after-only .pair{grid-template-columns:1fr}</style><h1>Veldrath · implementación acumulativa F9</h1><p>Agua, seis puentes, asentamientos, encuentros y progresión P0. F9 abierta; aceptación artística y balance humano pendientes. USD 0, sin nuevos paquetes.</p><p><a href="../FreeAssetImplementationReport.md">Informe acumulativo</a> · <a href="../WaterAndRiverImplementationReport.md">Agua</a> · <a href="../SixBridgesImplementationReport.md">Puentes</a> · <a href="../SettlementsImplementationReport.md">Asentamientos</a> · <a href="../ExteriorEncountersAndBalanceReport.md">Encuentros/balance</a></p><p class="note">Comparación diagnóstica: cámara temporal, niebla desactivada y distancia de vegetación panorámica ampliada solo en memoria. No modifica la cámara ni el ambiente guardado del juego. Antes = mallas originales v002 con las adiciones desactivadas; las cinco correcciones de Y de plantas permanecen. No es una captura histórica del ejecutable. Los primeros renders con niebla se conservan en images/. Más abajo están capturas reales de la cámara de juego con su niebla habitual.</p><button onclick="document.body.classList.toggle('after-only')">Alternar comparación / solo después</button>'''+''.join(cards)+'''<section><h2>Cámara de juego durante la prueba ejecutada</h2><p>Teleports de preparación entre sitios; los seis puentes se cruzan con el motor normal. Las capturas no sustituyen los resultados XML ni aprueban arte. Las ocho muertes de encuentros son fixtures de recompensa; sus IA sí se activan antes.</p><div class="pair">'''+''.join(game)+'''</div></section><section><h2>Referencia del bosque conservado</h2><p><a href="../RegionalForestReview/index.html">Galería aprobable del bosque anterior</a> · <a href="../Evidence/FreeImplementation_20261121_01/ProtectionCheck.json">Manifiesto y conservación</a> · <a href="../Evidence/FreeImplementation_20261121_01/VerificationSummary.json">Resultados históricos y últimos por caso</a></p><p>Se conservan 3.500 árboles y 11.821 plantas. No hay cierre automático de F9 ni avance a F10.</p></section></html>'''
page=page.replace('No modifica la cámara ni el ambiente guardado del juego.','La panorámica usa colores planos Unlit temporales: es un esquema de extensión y conexiones, no una muestra de iluminación/texturas finales. No modifica la cámara ni el ambiente guardado del juego.')
(docs/'ImplementationReview/index.html').write_text(page,encoding='utf-8')
print('Wrote five requested reports and ImplementationReview/index.html from real artifacts.')
