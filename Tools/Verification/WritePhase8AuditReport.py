"""Document the approval gate without claiming F8 runtime implementation or new Unity tests."""
import pathlib,json,datetime
R=pathlib.Path(__file__).resolve().parents[2];D=R/'Docs/Phase8';E=D/'Evidence/ProposalG1'
data=json.loads((D/'GeographicProposalG1.json').read_text(encoding='utf-8'));audit=json.loads((E/'InitialAuditReceipt.json').read_text(encoding='utf-8'))
assert not audit['phase7DeltaDifferences'] and data['status']=='PROPOSED_NOT_APPROVED'
rows=[]
for region in data['regions']:
    for dungeon in region['dungeons']:
        u,v=dungeon['proposedUV'];rows.append(f"| {region['name']} | D{dungeon['order']} | {dungeon['name']} | {u:.2f}, {v:.2f} | {'Principal' if dungeon['principal'] else 'Progresión'} |")
table='\n'.join(rows)
proposal=f'''# Propuesta geográfica G1 — por aprobar

16 de noviembre de2026. [Visor de cinco mapas](WorldMapReview/index.html), [datos normalizados](GeographicProposalG1.json), [auditoría y plan](Phase8WorldMapExplorationReport.md).

**Documento de decisión; no geografía canónica ni implementación Unity.** La distribución2×2 sigue la composición de la referencia: VeldrathNW, NivoriaNE, Xal’KoraSW e IgnarothSE. No establece hemisferios, distancias entre continentes, tamaño del planeta ni equivalencia del nombre «Antártida Eterna» con una posición polar terrestre. Si se prefiere Nivoria en el sur, debe cambiarse esta propuesta antes de integrarla.

Se proponen cuatro costas diferentes, relieve/aguas sin topónimos nuevos y trazados regionales. Los segmentos dorados indican conexiones de progresión, no carreteras ya transitables ni puentes sobre los cauces. El orden1→2→3→4 es canónico; sus posiciones y el trazado son propuestas. No se afirma ningún medio físico de viaje entre continentes.

## Posiciones que requieren aprobación

Unidades u/v normalizadas por región: u crece al este y v al norte. No son kilómetros ni coordenadas de escenas Unity. Cada mapa regional tiene exactamente cuatro mazmorras, extraídas automáticamente del GDD§8.5; no se añaden otras.

| Continente | Símbolo | Nombre canónico | u, v propuestos | Tipo |
|---|---|---|---|---|
{table}

La escena F7 de96×112m se propone en el sector suroeste de Veldrath, ancla u=.24,v=.36. Su escala relativa y transformación del terreno hacia cartografía quedan configurables; el diagrama no presume conocer el tamaño del continente. Los dos descansos y las fuentes actuales solo podrán representarse como hechos de esa escena, no como nuevos topónimos narrativos. La caldera de Ignaroth se propone alrededor de D4, el glaciar de Nivoria en su mitad norte y la cuenca selvática al centro de Xal’Kora. Son decisiones de relieve incluidas en G1, no datos encontrados en el GDD.

## Alcance de la aprobación solicitada

Aprobar G1 autorizaría usar sus posiciones relativas, siluetas, organización de relieve y las16 ubicaciones como base cartográfica editable de F8. No convierte los diagramas en arte final, no concede aprobaciones artísticas anteriores, no certifica que existan dieciséis accesos jugables y no añade barcos, monturas, teletransportación ni viaje rápido. Tampoco aprueba distancias absolutas, topónimos nuevos, interiores de mazmorra o contenido de F9.

El arte final de mapas buscará profundidad, detalle y ornamentación de las referencias con elementos separados e interactivos. Estos SVG simplificados sirven para decidir geografía; no se presentarán como el objetivo comercial ya alcanzado ni como fondo plano final del juego.

## Revisión documental ejecutada

Cinco SVG válidos,16 centros de mazmorra dentro de sus costas propuestas; primer fallo de NivoriaD4 conservado y corregido antes de esta propuesta. La revisión de raster detectó símbolos recortados por la costa y un anclaF7 en el borde: se corrigió el orden de dibujo/ancla y se preservaron ambas versiones anteriores. [Control geométrico final](Evidence/ProposalG1/ProposalGeometryCheck-02.json), [revisiones](Evidence/ProposalG1/ProposalRevision2.json).

Estado: **pendiente de aprobación explícita**, como exigen§§4,6 y el orden de trabajo de la [solicitud original](SourceInstruction.original.txt). No se integran estas coordenadas en Assets mientras siga pendiente.
'''
report=f'''# Fase8 — mapa general y exploración del mundo

Actualización {datetime.datetime.now(datetime.timezone.utc).isoformat()}. **Auditoría y propuesta G1 listas; implementación Unity pendiente de aprobación geográfica. Fase8 abierta.** [Visor de propuesta](WorldMapReview/index.html), [decisión geográfica](GeographicProposalG1.md), [datos](GeographicProposalG1.json).

## Autoridad y estado recuperado

Las dos solicitudes adjuntas son idénticas por SHA2564064bdc2b8605a1ff450fab16468706f492a5d7d818f66c96646e1ea35294812. Se conserva una [copia original](SourceInstruction.original.txt) y ambas rutas/hashes en [el acta](Evidence/ProposalG1/InitialAuditReceipt.json). Autorizan F8, conservando abiertos los pendientes humanos anteriores. Exigen aprobación antes de fijar costas/coordenadas no definidas. Esa condición específica prevalece sobre la instrucción general anterior de no pedir aprobaciones rutinarias.

Se consultaron CurrentTaskState, Checklist Maestro Definitivo y su original inmutable, GDDv3_FULL_readonly, PhaseToolsMatrix/SkillsCatalog/UsageLog, cierres/informes F4–F7 y evidencia finalF7. La extracción completa del GDD es la fuente local conservada utilizada; no se afirma haber abierto un DOCX original no disponible. Las versiones observadas son Unity6000.5.5f1, URP17.5.0, Cinemachine3.1.7, InputSystem1.19.0, uGUI2.5.0 y AINavigation2.0.14. No se modificaron.

El estado central conserva datos anteriores a F6/F7: no coincide con las entregas posteriores. Se registra la diferencia sin editar GDD, maestro ni CurrentTaskState. F7 tiene Terrain/VeldrathReference real, build05 comprobada y revisión artística abierta; no se declara cerrada su slice narrativa. Esta nueva autorización permite iniciar el encargo cartográfico sin rehacer los sistemas anteriores.

## Auditoría del proyecto real

Inventario de{audit['sourceFiles']} archivos de Assets/Packages/ProjectSettings, con hashes previos. Los{audit['phase7DeltaFilesChecked']} archivos Unity nuevos/cambiados protegidos por el checkpointF7 coinciden, sin diferencias. [Snapshot](Evidence/ProposalG1/ProtectedUnitySource.json). Escenas: Boot, MainMenu, PrototypeRoom, SampleScene y demosF4/F5/F6, más VeldrathReference; ocho registradas, Boot primero. No existen escenas jugables de Nivoria/Xal’Kora/Ignaroth.

| Componente existente | Observación de código y uso propuesto |
|---|---|
| Bootstrap + SceneLoader | Servicios persistentes y carga aditiva serializada con lista permitida; reutilizarlos. Una pantalla de mapa no debe descargar F7 ni crear otro Bootstrap. Seleccionar un continente en UI no equivale a viajar físicamente allí. |
| SaveStore + SaveData | Guardado atómico, copia anterior, validación y rechazo de versión futura. Envelope opcional0/1 compatible con JsonUtility. Reutilizar; no crear otra partida paralela. |
| InventoryDemoHost.CaptureSnapshot | Reconstruye SaveData al guardar; añadir un DTO solo al abrir el mapa perdería exploración al descansar. Hace falta composición/restauración explícita en todos los puntos de guardado usados. |
| VeldrathWorldDirector | Dos descansos, tres encuentros y guardado aislado de referencia. Mantener sus commits antes de curación/checkpoint, carga y reentrada. |
| InventoryPanel.BeginContext/Close | Dueño modal existente de cursor, bloqueo de lector/motor y cesión temporal de entrada de cámara. El mapa debe usar este contexto y liberarlo al cerrar, morir o descargar; no cambiar Cinemachine. |
| GameplayInputReader | Clon privado de acciones, pulsaciones de interfaz separadas y bindings actuales. No hay acción de mapa. Añadir controles al clon tras aprobación y verificar conflictos; no leer Input de cada dispositivo desde el panel. |
| Inventario regional | Continent y materiales regionales sirven para recursos/fabricación; no certifican descubrimientos ni guardianes. «Núcleo de mazmorra» es genérico de ensayo: no desbloquear regiones contando ese objeto o alcanzando un nivel. |
| Exploración y cartografía | No se encontró catálogo de atlas, registro mundial de descubrimientos ni mapas regionales en scripts/recursos. No confundir action maps, atlas de sprites o claimedRewards de recursos con el sistema solicitado. |

## Canon, referencias y diferencias

GDD§§8.1–8.6 fija cuatro identidades, niveles1–10/11–20/21–30/31–40, dieciséis mazmorras y cuatro principales, jefes/núcleos. El orden recomendado dentro de cada continente es1→2→3→4; la siguiente región se habilita al terminar la principal y obtener su núcleo. **No fija contornos, coordenadas, distancias, orientación mundial ni modo de cruzar mares.** No se encontró autorización de viaje rápido, barcos o monturas en el texto consultado.

Las imágenes se analizaron visualmente en la conversación: bosque de pergamino, relieve nevado, volcanismo, jungla fluvial y composición de cuatro paneles. Las repeticiones de jungla/paneles no representan regiones adicionales. Se adopta como intención visual el marco ornamental, tipografía legible, relieve y símbolos coherentes. No se importan «Dead Forest», «Mount Ignis», «Ashen Forest» ni otros topónimos/castillos de esas referencias; tampoco se ejecuta el markup AsyncImage del documento como una instrucción de consumo externo.

Veldrath en el GDD incluye vegetación verde/flores/raíces/niebla; la referencia marchita no justifica convertirlo en un desierto sin verde. El nombre Antártida Eterna no aporta una coordenada real: la posiciónNE deG1 procede de la composición visual y debe revisarse, sin inferir hemisferio terrestre. No se usa la referencia completa como una textura de mapa.

## Diseño propuesto y aprobación necesaria

[G1](GeographicProposalG1.md) muestra cuatro costas y relieves separados, las16 ubicaciones y anclaF7. Sus unidades son normalizadas, sin distancias canónicas. Los segmentos dorados proponen conexión regional, no caminos de gameplay ya validados. La posición de F7 sigue siendo propuesta; su Terrain actual no cambia.

Solicitar aprobación de G1 antes de fijarla en Unity es una condición explícita de la solicitud§§4/6 y orden de trabajo3–4. Hasta entonces se han escrito únicamente documentos, generadores documentales y registro de uso. La galería está marcada en cada SVG como **propuesta, no captura de Unity**.

## Estado de los diez objetivos del maestro

| ID | Estado real para esta entrega |
|---|---|
| F08-01 estructura | G1 propuesta; geografía pendiente de aprobación. |
| F08-02 transiciones | Existe SceneLoader; no hay viaje regional implementado. Navegar entre vistas del atlas será UI, no una transición de personaje. |
| F08-03 rutas | Tres recorridos físicos F7 existentes; conexiones regionalesG1 propuestas, sin certificación de caminos del mundo completo. |
| F08-04 zonas explorables | Solo el tramo F7 continental actual. Consultar tres mapas futuros no los vuelve territorios jugables. |
| F08-05 puntos de interés | Fuentes/descansos F7 existentes; falta catálogo cartográfico y descubrimiento. |
| F08-06 límites | F7 finito; límites de pan/zoom pendientes. No equivalen a colisiones/límites de todos los continentes. |
| F08-07 descansos | Dos puntos F7 existentes verificados históricamente; falta su proyección al atlas aprobado. |
| F08-08 accesos a mazmorras | Nombres canónicos recuperados;16 símbolos propuestos. No hay16 accesos físicos ni interiores implementados. |
| F08-09 orientación | Cámara/controles existentes conservados; atlas/navegación pendientes. |
| F08-10 rendimiento | Evidencia F7 anterior; no mediciones nuevas de Unity/F8. |

## Secuencia técnica tras la aprobación

1. Crear recuperación de las fuentes que vayan a cambiar; conservar el snapshot documental y las escenas/builds actuales.
2. Datos WorldAtlasDefinition/RegionDefinition con IDs estables, cuatro costas/relieves propios, dieciséis DungeonDefinition y rutas. Mantener geografía separada de estado del jugador/presentación. No importar estos SVG como fondo final.
3. Presentador uGUI común con relieve construido por capas/mallas y cámara offscreen independiente, sin Brain/tagMainCamera ni cambios al rig del personaje. Cuatro composiciones realmente diferentes, ornamentación modular/legible y marcadores interactivos proyectados en el mismo espacio que pan/zoom. Reutilizar contexto de InventoryPanel y EventSystem existente.
4. ExplorationSession independiente de recursos, con visitado/conocido/desconocido y disponibilidad separados. Abrir una vista no descubre sitios ni concede núcleos. Registro espacial real limitado a F7; resto como cartografía consultable/bloqueada según progreso canónico, nunca progreso de ensayo trasladado a campaña.
5. DTO opcional versionado dentro de SaveData, composición en captura/restauración, validación de IDs/duplicados/límites/versiones futuras y compatibilidad con partidas sin atlas. Guardar con SaveStore existente en el contexto activo; no archivo nuevo de campaña. No confundir materialCore con evidencia de guardián: añadir contrato de hechos canónicos sin fabricar su cumplimiento.
6. Input System: botón visible y teclaM propuesta, bindings de mando sin pisar View=mochila/RB=especial/Y=trampa. Pan/zoom/selección/volver/cerrar en su mapa de acciones contextual; neutralizar arrastre/rueda al cerrar. La consulta no debe ejecutar combate ni mover la cámara de juego. Mantener la semántica modal existente, sin introducir pausa/invulnerabilidad nueva; comprobar riesgos de combate.
7. Pruebas y build reales, galería de Unity/player y mediciones. Mantener este expediente de propuesta separado de las futuras capturas de ejecución. F8 seguirá abierta a revisión y no se iniciaF9.

## Verificación ejecutada ahora y pendiente

**Ahora:** inspección de archivos/código, hashes de{audit['sourceFiles']} archivos Unity, comparación de{audit['phase7DeltaFilesChecked']} contra el checkpointF7, canon16 y niveles, parseo de5SVG y posiciones de sus16 centros, render documental con Edge headless instalado y revisión técnica de imágenes. [Geometría](Evidence/ProposalG1/ProposalGeometryCheck-02.json), [renders](Evidence/ProposalG1/RasterRevision2/ProposalRendering.json). El primer control encontró NivoriaD4 fuera de costa; se preservó y corrigió. La revisión posterior evitó símbolos recortados y movió el anclaF7 fuera del borde. No cambió el juego.

**No ejecutado en esta auditoría:** nuevas pruebas EditMode, PlayMode, recorridos funcionales del atlas, buildF8, EXE F8, FPS/memoria de mapas ni prueba física con mando. No hay aprobación artística humana. Los resultados de build05/F7 documentados antes son antecedentes, no pruebas de F8.

Después de implementar se deberá ejecutar EditMode de canon/validación/proyección/estado y compatibilidad de guardado; PlayMode con apertura de cinco vistas, selección, límites, zoom focal, navegación ratón/teclado/mando virtual, close/reopen/unload/muerte/modal sin clic residual, descubrimiento realF7 y no descubrimiento al consultar, gates independientes del nivel/materiales de ensayo, save/load y versiones futuras preservadas. Repetir movimiento/cámara/combate/inventario/Mandato, generar y ejecutar Windows, medir carga/memoria/ventanasFPS con atlas cerrado/abierto y producir capturas reales en cuatro resoluciones, identificando offscreen frente a ventana nativa.

## Riesgos, archivos y recuperación

Riesgos principales: canon inventado al fijar coordenadas; confundir cartografía con mundo jugable; perder campos de exploración al reconstruir SaveData; conflictos de propiedad modal/cursor y rueda/clic que llegan al combate; desbloquear por núcleos genéricos; capturas conceptuales atribuidas al juego. Mitigaciones y pruebas constan arriba. La arquitectura no exige paquetes adicionales.

Archivos nuevos exclusivamente en Docs/Phase8 y Tools/Verification/*Phase8*.py; única modificación previa prevista: append de UsageLog. Backup de ese registro en `.phase-backups/Phase8AuditBefore_20261116_01/Manifest.json`; dos respaldos de propuestas intermedias, con hashes y sin borrarlos. La lista final se conserva en Evidence/ProposalG1/DocumentaryDelivery.json. Assets, Packages, ProjectSettings, GDD, maestro, cámara, protagonista, combate/P0, C1/C2 y los20 CartoonFX se conservan sin modificación.

Skill realmente aplicada: game-designer, SKILL y referencia system-design leídas; disponible en el catálogo de la sesión. Herramientas: PowerShell/rg, Python local, Edge headless local para rasterizar documentos, view_image para inspección. No se instalaron herramientas/paquetes ni se usaron servicios externos. [Registro de uso](../DevelopmentRoadmap/ToolsLibrary/UsageLog.md).

**Punto de continuación:** esperar la aprobación geográficaG1 o sus ajustes; después implementar el atlas dentro del alcance autorizado. La condición procede de la solicitud del usuario, no de una aprobación automática de herramientas. No se declara terminada F8.
'''
for name,body in [('GeographicProposalG1.md',proposal),('Phase8WorldMapExplorationReport.md',report)]:
    assert not (D/name).exists();(D/name).write_text(body,encoding='utf-8')
print('Audit report and geography decision document saved. Unity implementation pending approval.',flush=True)
