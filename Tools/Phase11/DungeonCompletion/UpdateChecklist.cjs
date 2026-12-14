const fs=require('fs');const file='Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md',base='.phase-evidence/XalkoraDungeonCompletion_20261208',run=process.argv[2];
if(!/^completion-native-\d+$/.test(run||''))throw Error('Verified run required');const receipt=JSON.parse(fs.readFileSync(`${base}/Native/${run}.receipt.json`));if(!receipt.success||!fs.existsSync(base+'/ImplementationReport.md'))throw Error('Report and real run must exist');
const raw=fs.readFileSync(file,'utf8'),start=raw.indexOf('## Fase 11 —'),end=raw.indexOf('## Fase 12 —',start);if(start<0||end<0)throw Error('Scoped section missing');
const link='[Informe actual](../../'+base+'/ImplementationReport.md)',section=`## Fase 11 — Xal’Kora: Jungla Devoradora

**IMPLEMENTADOS PERO INCOMPLETOS; aceptación visual y balance humano pendientes.** Autoría e integración autorizadas expresamente por Kevin en paralelo con Nivoria. Cuatro mazmorras jugables y su progreso regional implementados; F11 no cerrada. Prioridad: riqueza visual, sin reducir decoración por rendimiento.

Actualización8/12/2026:15/15 EditMode; siete casos Play aprobados en la ejecución general y el octavo aprobado tras corregir su fixture en repetición independiente. Recorrido nativo final: **${receipt.result.checks} comprobaciones,0 errores**, con movimiento real interior, combates, cuatro ultimates, peligros, mecanismos, Núcleo, misión y Continuar. Los prerrequisitos anteriores son fixtures aislados declarados. ${link}.

| ID | Objetivo original | Estado | Evidencia / qué falta |
|---|---|---|---|
| F11-01 | Crear mapa exterior. | IMPLEMENTADOS PERO INCOMPLETOS | Cinco islas, cuatro asentamientos y campaña acumulativa; cinco viajes de bote comprobados. Revisión artística humana pendiente. ${link}. |
| F11-02 | Implementar vegetación y terreno selvático. | IMPLEMENTADOS PERO INCOMPLETOS | Relieve, vegetación, monumentos, accesos e interiores conservados; visibilidad regional y claros de interacción corregidos. Aceptación artística pendiente. ${link}. |
| F11-03 | Implementar peligros ambientales. | IMPLEMENTADOS PERO INCOMPLETOS | Mordida real, ácido mal orientado, veneno/antídoto y reformación comprobados; trampas de esporas suspendidas al pausar/morir. Balance humano pendiente. ${link}. |
| F11-04 | Implementar enemigos propios de la región. | IMPLEMENTADOS PERO INCOMPLETOS | Seis familias canónicas con arte direccional propio, patrones y estados;24 enemigos derrotados por armas reales. Aceptación de animaciones y balance pendiente. ${link}. |
| F11-05 | Implementar NPC y misiones. | IMPLEMENTADOS PERO INCOMPLETOS | Residente anónimo del puerto e investigación La aldea sin sombras: tres pares de pistas, entrega y recompensa únicas comprobadas. Ubicación editable de producción; revisión narrativa/UX humana pendiente. ${link}. |
| F11-06 | Implementar recursos y recompensas. | IMPLEMENTADOS PERO INCOMPLETOS | Cebo, antídotos, materiales, doce encuentros, mecanismos, cuatro guardianes y cuatro relicarios opcionales. Recompensas persistentes y únicas; revisión económica humana pendiente. ${link}. |
| F11-07 | Implementar cuatro mazmorras. | IMPLEMENTADOS PERO INCOMPLETOS | Mandíbulas, ácido, ilusiones y sellos diferenciados, descansos y bloqueo del Templo por tres guardianes reales. Recorrido interior del motor verificado; revisión artística/duración humana pendiente. ${link}. |
| F11-08 | Implementar a la Madre de las Esporas. | IMPLEMENTADOS PERO INCOMPLETOS | Hoja propia corregida, dos fases, ultimate3D y victoria real verificados. Aceptación artística y balance pendientes. ${link}. |
| F11-09 | Implementar el Núcleo de Germinación. | IMPLEMENTADOS PERO INCOMPLETOS | Núcleo protegido/legendario con icono propio; bolsa llena no pierde recompensa, unicidad y Continuar comprobados. Revisión visual del icono pendiente. ${link}. |
| F11-10 | Verificar progresión y nivel recomendado. | IMPLEMENTADOS PERO INCOMPLETOS |24.500XP obligatoria: umbral20→30 sin nivel regalado al entrar; investigación+400XP. Dificultad/duración con jugador y partidas reales variadas pendientes. ${link}. |

Autoridad vigente: autorización expresa del usuario para F11 paralela; no certifica cierreF10, no elimina el requisito jugable del Núcleo de Escarcha y no iniciaF12. Se preservan GDD, checklist original y el trabajo ajeno de Nivoria. Regresión general de inventario63/64: icono armor.nivoria ajeno aF11, documentado y sin alterarF10.

Histórico conservado: [archipiélago](../Phase11/ArchipelagoImplementation/ImplementationReport.md), [ampliación](../Phase11/IslandExpansion/ImplementationReport.md), y todos los fallos de esta entrega. Compilaciones iteradas en un solo directorio candidato; entrega anterior conservada. La aprobación técnica no sustituye la aprobación artística humana.

`;
if(fs.readFileSync(file,'utf8')!==raw)throw Error('Concurrent checklist edit; retry');fs.writeFileSync(file,raw.slice(0,start)+section+raw.slice(end));console.log('Only F11 checklist section updated');
