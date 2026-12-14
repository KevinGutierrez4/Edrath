# Objetivo 2 — Encuentros con propósito

Integrado en `Assets/Scenes/VeldrathReference.unity`, por Boot y la campaña existente. Incluye la mejora anterior de la ruta al Primer Lamento. Fase 9 abierta; Fase 2 conserva su aceptación pendiente; Fase 10 sin iniciar.

## Implementación

Los ocho encuentros conservan sus enemigos, cantidades, niveles, XP, recursos, IDs y progreso persistente. Los dos primeros conservan su formación de la mejora anterior. Las otras seis formaciones cambian posiciones y orientación para aprovechar los roles existentes:

| Encuentro | Disposición |
|---|---|
| 1 | Lobo solitario; introducción y paso abierto. |
| 2 | Lobo y espora; presión de veneno y accesos laterales. |
| 3 | Acechador y lobo; aproximación dividida. |
| 4 | Espora y druida; apoyo con línea de curación despejada. |
| 5 | Guardián y espora; pantalla pesada y amenaza secundaria. |
| 6 | Acechador, druida y lobo; triángulo de apoyo. |
| 7 | Bestia; espacio para aprovechar su recuperación existente. |
| 8 | Guardián, druida y bestia; formación mixta con asistencia. |

Siete coberturas laterales comparten un prefab derivado de `FLP_27_StoneRubble`: **5570 triángulos por instancia, 38990 en el mapa**. Reutilizan mallas, atlas y materiales originales. BoxCollider simple y NavMeshObstacle estacionario con tallado; sin MeshCollider triangular. Camino central y ambos flancos transitables. No se añaden misiones, enemigos, recompensas ni reglas de victoria.

`PurposefulEncounters` guarda metadatos: no contiene Update ni duplica IA, navegación o guardado. Se conservan cámara, protagonista, armas, controles, árboles 2D, terreno, GDD, paquetes y originales artísticos. Sin Tripo, servicios externos ni créditos.

## Archivos y respaldo

Recursos existentes de juego: `Assets/Scenes/VeldrathReference.unity` y `Assets/Game/Resources/F9ExteriorEncounters.asset`.

Validación existente modificada bajo `Assets/Game/Scripts/Phase7/`: Runtime/FirstLamentExteriorAcceptance.cs, Runtime/FirstLamentRouteAcceptance.cs, Tests/PlayMode/RegionalEntranceJourney.cs y Tests/PlayMode/FirstLamentRouteJourney.cs. Los dos últimos cambios de la ruta afectan solo al ensayo opt-in: encuadre y medición de etiquetas, destino 16:9 de prueba y restauración posterior. No cambian la cámara de producción ni el motor de movimiento.

Nuevos: Runtime/PurposefulEncounters.cs, Runtime/PurposefulEncounterAcceptance.cs, Tests/EditMode/PurposefulEncounterTests.cs, Tests/PlayMode/PurposefulEncounterJourney.cs; `Assets/Tools/StudioMapIntegration/Editor/PurposefulEncountersAuthor.cs`; `Assets/Game/Art/Phase9PurposefulEncounters_v001/WeatheredEncounterCover.prefab` y sus metadatos. Herramientas: `Tools/PurposefulEncounters`. Estado, UsageLog y registro artístico append-only actualizados.

Respaldos SHA256 verificables en `.phase-backups/`: PurposefulEncountersBefore_20261201_01, PurposefulSupportBefore_20261201_01, PurposefulCoverBefore_20261201_01, PurposefulLoadWaitBefore_20261201_01 y PurposefulGuidesBefore_20261201_01. Antes de la entrega se respaldan además estado, UsageLog e informe anterior en BeforeDelivery.

`BeforeSources.json` registra 11920 archivos iniciales. `SourceScope.json` verifica seis cambios persistentes permitidos: dos recursos de juego y cuatro archivos de validación. Todas las definiciones enemigas, estadísticas, reglas, recursos y recompensas permanecen iguales. El movimiento, comprobaciones de progreso y restauración del recorrido permanecen iguales. `BuildGate-01.json` conserva la primera compilación; BuildGate.json fija la entrega final. Entre ambas solo cambian dos archivos del ensayo de ruta; las fuentes del juego normal permanecen iguales a las de los 55 contratos EditMode y la primera regresión PlayMode completa por grupos.

## Pruebas finales realmente ejecutadas

| Ejecución | Resultado |
|---|---|
| encounters-edit-final-01 | **55/55 EditMode**, cero fallidas y omitidas. |
| encounters-purpose-final-01 | **1/1 PlayMode**: flancos, percepción, proyectil, pausa, curación real y XP. |
| encounters-route-native-aspect-final-02 | **2/2 PlayMode**: recorrido, restauración, entrada/retorno y vista 16:9. |
| encounters-entrances-final-02 | **4/4 PlayMode**: exteriores y entradas, campaña nueva y guardado previo. |
| encounters-campaign-final-01 | **1/1 PlayMode**: puentes, servicios, ocho encuentros y Continuar. |
| {{build}} | **Succeeded**, {{errors}} errores y {{warnings}} advertencias BuildReport. |
| {{native}} | **{{passed}} comprobaciones aprobadas**, {{failed}} fallidas, {{runtimeErrors}} errores runtime; salida nativa 0. |

**Total final PlayMode: 8/8 casos distintos.** Los sondeos intermedios y repeticiones no se suman para inflar este total. Recibos frescos, PID, XML, logs y resultados en Processes, Runs y Players. Las builds anteriores 20261130-07 y 20261130-04 permanecen; también se conserva la primera build de esta tarea.

## Fallos, límites y repeticiones conservados

- encounters-apply-01: flanco no navegable; se detuvo antes de guardar la escena. Se acota la búsqueda y se repite correctamente con apply-02.
- encounters-edit-01: 54/54 antes de reforzar la asistencia y completar el visual definitivo; no sustituye los 55 contratos finales.
- encounters-heal-probe-01: 0/1 por línea de curación obstruida. support-refine-01 detectó dos líneas bloqueadas y dejó cero; se corrigieron las formaciones.
- encounters-purpose-play-01: 0/1; la expectativa omitía los 132 XP por bajas existentes, además de 200 de finalización. Se corrige el ensayo, conservando recompensas; purpose-play-02 aprobó 1/1.
- encounters-cover-visual-01: rechazó una roca de 10970 triángulos por exceder 8000; no se guardó. visual-02 aplica escombros de 5570, conservando proxy y navegación. La primera forma demasiado triangular también queda en la evidencia previa.
- encounters-play-final-01 alcanzó **900 segundos**: SIGTERM, sin XML final. Es incompleta y no aprobada. Se repite la suite por grupos, conservando sus comprobaciones.
- encounters-entrances-final-01: 3 aprobadas y 1 fallida al superar 45 s de carga (47,4 s observados). Solo la espera World ready pasa a 120 s; aserciones, accesos y movimiento se conservan. El grupo completo final-02 aprobó 4/4.
- Primera build `edrath-f9-cumulative-20261201-01`: compiló con 0 errores y 2 avisos CS0618. Su ejecutable encounters-native-01 terminó con **901 aprobadas y 3 fallidas**, cero errores runtime. Las fallidas fueron las tres etiquetas de ruta, no los encuentros.
- El sondeo route-native-aspect-probe-01 aprobó 1/1, pero registró 4:3: asignar un RenderTexture no reemplazaba el aspecto explícito del Editor. No se cuenta como reproducción 16:9.
- route-native-aspect-final-01 no compiló por CS0136: una variable local repetía el nombre pitch. Se corrige a viewPitch; no ejecutó pruebas.
- route-native-aspect-final-02 fuerza 16:9 solo en el ensayo y registra cada intento. A 12° las tres etiquetas superan el límite superior 0,73; a 6° caben y el componente real las habilita. El diagnóstico ahora prueba hasta cuatro ángulos admitidos por la órbita normal y exige Renderer habilitado más bounds dentro del área real. No fuerza renderers ni relaja filtros del HUD. Conserva imágenes, aspecto, FOV, pitch y límites proyectados de cada intento. Después se recompila y repite la verificación nativa completa con {{native}}.

## Alcance de la evidencia

Se recorren 16 flancos con el motor real **del protagonista**, sobre navegación tallada, con teletransportes explícitos solo para preparar cada posición de partida. La ruta al Primer Lamento recorre 378,73 m desde la puerta del asentamiento con un único teletransporte de preparación. MotorEvidence.json registra pasos, posiciones, tiempo simulado y límites del ensayo. Esto no representa 16 persecuciones autónomas ni una medición de ritmo humano.

El ensayo dirigido prueba percepción real oculta/despejada, autorización de ataque, un proyectil hostil real que impacta una vez en la cobertura sin dañar al jugador, pausa, curación ejecutada por el cerebro del druida, XP por bajas/finalización y reclamación única. Ese sondeo es PlayMode; no se presenta como el mismo ensayo NUnit repetido en Windows.

El ejecutable repite integración regional, encuentros, puentes, servicios, recorridos, aproximaciones y mazmorra, además de guardado/Continuar. Los combates de integración utilizan daño letal inyectado: comprueban conexiones, progreso y recompensas; **no acreditan victorias humanas ni balance**. Las capturas usan cámara de producción fuera de pantalla. No acreditan FPS de ventana visible, experiencia humana ni aprobación artística. [Galería con origen Editor/Windows identificado](Gallery.html).

## Avisos y metadatos temporales

La build final tiene {{warnings}} advertencias; texto y clasificación reales en BuildWarnings.json. Los avisos CS0618 corresponden a una búsqueda de objetos existente en CanonicalVeldrathGrove.cs:44, cuyo SHA256 coincide con el anterior a esta tarea. Se conserva su funcionamiento; no se altera otro sistema para obtener un contador cero.

El primer SourceScope rechazó cuatro archivos ausentes: Assets/Resources/PerformanceTestRunInfo.json, PerformanceTestRunSettings.json y sus metas. El paquete instalado com.unity.test-framework.performance crea y retira esos temporales; su código y hashes originales constan en PackageTransientMetadata.json. No hubo borrado manual ni modificación del paquete. Los seis cambios persistentes se verifican por separado y estrictamente.

## Cómo probar y pendientes

Ejecutar [Edrath.exe](../../../Builds/Windows/{{build}}/Edrath.exe) y entrar por la campaña habitual. Continuar conserva el progreso; los encuentros ya resueltos siguen resueltos. Para repetirlos desde cero, respaldar el guardado y usar una partida de prueba: Nueva partida puede reemplazar el progreso de campaña.

Probar ambos laterales, interponer la piedra ante el druida y observar la asistencia a sus aliados. La primera ruta mantiene lobo inicial y lobo/espora separados. Las etiquetas de las señales respetan el área del HUD: mirar ligeramente hacia arriba si el texto está fuera del encuadre.

Pendientes: aceptación humana de estética, lectura, naturalidad, balance, orientación y rendimiento en una ventana de juego normal. Fase 9 permanece abierta. Fase 2 conserva su estado y no se inicia Fase 10.

Limpieza: las seis builds obsoletas retiradas por el usuario conservan su verificación. **298 capturas antiguas siguen presentes**. La revisión automática rechazó el borrado antes de ejecutar el comando, sin explicación adicional; no se reintentó por otro mecanismo. Procedimiento manual: [ManualCleanup.md](../../DevelopmentRoadmap/UnusedCleanup_20261130_01/ManualCleanup.md). Se refresca únicamente la guarda del registro artístico después de registrar las nuevas evidencias; sin eliminar archivos. Se conservan builds, respaldos y evidencias de fallos.
