const fs=require('node:fs'),path=require('node:path');const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/FirstLamentRoute_20261130_01';const[edit,play,build,native]=process.argv.slice(2);const read=p=>JSON.parse(fs.readFileSync(path.join(root,p)));const e=read(`${doc}/Processes/${edit}/NativeResult.json`),p=read(`${doc}/Processes/${play}/NativeResult.json`),b=read(`${doc}/Processes/${build}/NativeResult.json`),n=read(`${doc}/Processes/player-${native}/NativeResult.json`);if([e,p,b,n].some(r=>!r.success))throw Error('Current passing results required');
const route=process.argv[6],r=read(`${doc}/Processes/${route}/NativeResult.json`);if(!r.success)throw Error('Executed refined route journey required');
const files=read(`${doc}/BuildGate.json`).sources;const baseline=new Set(read(`${doc}/BeforeSources.json`).map(f=>f.path));const added=files.filter(f=>!baseline.has(f.path)).map(f=>f.path);const changed=read(`${doc}/SourceScope.json`).changedExisting;
const text=`# Ruta del asentamiento al Primer Lamento — 30/11/2026

Autorización: Kevin «dale perfecto podes empexar», después de explicar el alcance sobre esta primera ruta. Integración en la campaña existente, VeldrathReference. Fase 9 abierta, Fase 2 conservada, Fase 10 sin iniciar.

## Implementación

- Se conserva el trazado regional de 365,50 m y su aproximación curva existente. Recorrido completo hasta el acceso: 378,73 m. No se amplía el mapa ni se cambia la entrada aprobada, el terreno, la cámara o los controles.
- Primer combate a 109,65 m: lobo solitario. Segundo a 233,92 m: lobo y espora con 10 m de separación, para distinguir aproximación y amenaza a distancia. Los disparadores y sus guardas siguen en el propietario de campaña existente; solo cambian la formación, orientación y etiqueta de estos dos encuentros.
- Las dos recolecciones pasan a unos 20 m después del centro de cada encuentro. Conservan IDs, objetos, cantidades, experiencia y comportamiento de una sola recogida. Son oportunidades de recolección, no nuevos puntos de curación ni recompensas adicionales; no se añade un bloqueo que obligue a matar para recoger.
- Dos señales existentes identifican ahora Primer Lamento; una tercera se sitúa entre encuentros. Comparten una malla propia de tabla direccional de 10 vértices/16 triángulos y material de madera existente. Etiquetas con distancia restante, tamaño conservado y límite de visibilidad de 24 m.
- Ocho raíces reutilizan prefabs 2D existentes en los márgenes del tramo final, con escala progresiva. Sin nuevas texturas, shaders, árboles3D ni colisión decorativa. Se conservan los despejes visuales previos.
- FirstLamentRoute es metadata de autoría, sin Update, lógica de combate, guardado o navegación adicional. La aceptación automatizada es opt-in y no se ejecuta en la campaña normal.

## Ejecuciones reales

| Ejecución | Resultado |
|---|---|
| route-apply-01 | Falló antes de aplicar por referencia ausente a Edrath.Enemies en el ensamblado de herramientas. Se respalda y añade esa referencia; escena y recurso de encuentros aún no se habían modificado. |
| route-apply-02 | Aplicación correcta; 3 señales, 8 raíces; métricas y JSON antes/después conservados. |
| route-edit-01 | 48 aprobadas, 1 fallida. La prueba buscaba el nombre interno SharedDirectionArrow, pero Unity guardó la malla como DirectionArrow. Se cambia a igualdad con el asset compartido real, conservando comprobaciones de vértices, señalización y ausencia de colisión. No se cuenta esta ejecución como aprobada. |
| ${edit} | ${e.result.passed}/${e.result.total} EditMode, ${e.result.failed} fallidas, ${e.result.skipped} omitidas. |
| ${play} | ${p.result.passed}/${p.result.total} PlayMode, ${p.result.failed} fallidas, ${p.result.skipped} omitidas. |
| ${route} | ${r.result.passed}/${r.result.total} PlayMode adicionales. Tras revisar las primeras capturas se corrige el orden SnapToTarget/SetOrbitAngles del diagnóstico, que antes anulaba el ángulo de las señales. Se verifica recorrido completo, visibilidad al mirar cada señal y restauración de posición/entrada/automatismos. No se modifica la cámara de producción. |
| ${build} | ${b.result.result}; ${b.result.errors} errores y ${b.result.warnings} advertencias en BuildReport. ${b.result.bytes} bytes; ${b.result.seconds} segundos. |
| ${native} | ${n.result.passed} comprobaciones nativas aprobadas, ${n.result.failed} fallidas y ${n.result.runtimeErrors} errores runtime registrados. |

Los XML y recibos de salida nativa están en Processes/. El fallo de invocación de una sustitución de texto en la terminal no alteró archivos y se resolvió mediante apply_patch; no fue un resultado de Unity. Los avisos CS0618 de Grove/Whisper preexistentes en la compilación del Editor no se confunden con el recuento de advertencias del BuildReport.

La regresión ejecutada incluye las cuatro aproximaciones, descanso/guardado, pausa, entrada/regreso con E, estado de los árboles2D, suelos, río y contratos de los otros sectores. RegionalImplementationJourney recorre seis puentes y ocho encuentros, prueba muerte/reinicio, reclamaciones únicas, recolección y Continuar. En los encuentros espera percepción/actividad real de IA y después inyecta daño letal mediante el receptor existente: prueba integración, no victorias humanas ni balance final. La build ejecuta además el recorrido acumulativo existente.

FirstLamentRouteAcceptance coloca al actor una vez en la puerta del asentamiento y camina todo el trayecto con el motor de producción, incluidos los puntos curvos finales. Usa pasos fijos de 1/60 y tres pasos por frame renderizado; MotorEvidence.json registra velocidad, pasos, segundos simulados y posiciones. No representa el tiempo de una sesión humana. Desactiva encuentros solo durante esta observación paisajística y restaura posición, habilitación, cámara y automatismos al terminar; no modifica el binding de entrada ni produce EXP o victorias. Las pruebas y el ejecutable usan guardado aislado, sin tocar el progreso personal.

## Evidencia, integridad y archivos

[Galería real](Gallery.html), [comparación de alcance](SourceScope.json), [verificación final](DeliveryVerification.json), [fuentes exactas compiladas](BuildGate.json). Las capturas son renders de la cámara de producción fuera de pantalla, no capturas del escritorio ni aprobación artística humana. No se fuerza el foco de Unity.

Se comparan 11903 archivos fuente previos. Solo cuatro archivos existentes cambian; perfiles, recompensas y los otros seis encuentros/recursos conservan sus datos. Copia previa verificada: .phase-backups/FirstLamentRouteBefore_20261130_01/Manifest.json; respaldo adicional del ensamblado StudioMapIntegration.Editor.asmdef. No se cambia Packages, ProjectSettings, GDD ni originales de paquetes.

Archivos existentes modificados:

${changed.map(f=>'- '+f).join('\n')}

Archivos fuente nuevos (incluye metadatos de Unity):

${added.map(f=>'- '+f).join('\n')}

También se añaden los ejecutores Tools/FirstLamentRoute y este directorio de evidencia. CurrentTaskState.json recibe una entrada nueva, UsageLog.md y ArtDirection/assets.jsonl reciben entradas al final. No se cierran fases ni se aprueba arte automáticamente. No se utilizan servicios externos, paquetes nuevos ni créditos Tripo.

## Cómo probar y límites

Ejecutar Builds/Windows/${build}/Edrath.exe por la campaña normal. Desde el asentamiento, seguir las señales «Raíces del Primer Lamento»: primer lobo, recolección, señal intermedia, lobo/espora, segunda recolección y tramo de raíces hasta la entrada. Usar E para entrar y regresar; comprobar descanso, pausa y Continuar. Una partida que ya tenga estos encuentros despejados conserva ese progreso y no los vuelve a generar; para probar los dos combates hace falta una partida nueva, conservando la anterior.

La build anterior edrath-f9-cumulative-20261130-07 permanece conservada. Las raíces y la señal propia permanecen candidatas de arte. Quedan para revisión humana la legibilidad desde ángulos libres, naturalidad del tránsito, descanso percibido entre amenazas y dificultad real con las cuatro armas. No se acredita 60 FPS ni una mejora de rendimiento con esta tarea: se añaden solo tres usos de una malla compartida y ocho sprites, sin benchmark comparativo nuevo. La aceptación global de Veldrath y las fases posteriores siguen pendientes.
`;
fs.writeFileSync(path.join(root,doc,'ImplementationReport.md'),text);console.log('Report written from actual executed receipts');
