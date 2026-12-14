const fs=require('fs'),path=require('path');
const root=path.resolve(__dirname,'../..'),read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''));
const gate=read('Docs/Verification/Phase3/Closure.json');if(!gate.closed)throw Error('Phase 3 acceptance closure required.');
const file=path.join(root,'Docs/Phase3/ImplementationReport.md');if(fs.existsSync(file))throw Error('Report exists; do not replace prior evidence.');
const balance=read(gate.balance),gallery=read(gate.gallery+'/gallery.json'),num=n=>n.toFixed(2),buildId=path.basename(path.dirname(gate.build));
const rows=balance.samples.map(s=>`| ${s.weapon} | ${s.defense} | ${num(s.seconds)} | ${s.hits} | ${num(s.damage)} | ${num(s.dps)} | ${num(s.staminaUsed)} / ${num(s.manaUsed)} / ${s.arrowsUsed} |`).join('\n');
const links=gallery.shots.map(s=>`- [${s.weapon} ${s.width}×${s.height}](../..${'/'+gate.gallery.replace(/^Docs\//,'Docs/')+'/'+s.image})`).join('\n');
const text=`# Fase 3 — informe de implementación y cierre técnico

Fecha de cierre: ${gate.utc}. Se retomó el proyecto existente y se conservó el cierre de [Fase 2](../Phase2/Completion_20261104/CloseoutReport.md). Fase 3 cumple sus 26 objetivos de prototipo conforme al GDD v3 y Checklist Maestro v3, con el perfil provisional configurable autorizado. No se inicia Fase 4 ni se integra Veldrath.

## Resultado

Bastón: proyectil arcano, descarga cargada y esfera de energía con área/control. Hacha: combo de tres golpes, ataque pesado y ruptura de defensa. Estoque: estocadas rápidas/precisas, contraataque condicionado a una parada o golpe realmente evadido y un crítico válido tras esquivar. Arco: disparo, carga, lluvia de cinco flechas, reserva consumible y trampas de inmovilización.

El creador permite elegir cualquiera de las cuatro armas iniciales. El arsenal de ensayo permite equipar armas conocidas, consultar estadísticas, pagar mejoras independientes de tres ramas y reponer flechas expresamente. Descansar restaura recursos y guarda, pero no fabrica munición ni borra cooldowns. Los requisitos legendarios mantienen su certificación de misión; el ensayo no concede esa certificación.

Se conservan los sprites/paleta originales, las 24 animaciones v002, las 32 acciones v003, el motor, colisiones, Billboard Y y Cinemachine 3.1.7. Se añadieron 256 poses, 32 vistas de equipo, 96 clips propios y 16 estados de carga. El controlador adicional referencia los 56 clips anteriores. Los cosméticos son opcionales y no alteran estadísticas. [Arquitectura](Architecture.md), [registro de arte](ArtRegistration.md) y [perfil P0](DesignAndAcceptance.md).

## Pruebas ejecutadas

| Ejecución | Resultado |
|---|---|
| EditMode completo | ${gate.editTests} aprobadas, cero fallos/omitidas/inconclusas |
| PlayMode completo | ${gate.playTests} aprobadas, cero fallos/omitidas/inconclusas |
| Ejecutable Windows real | ${gate.playerChecks} comprobaciones aprobadas, cero errores del juego, salida nativa ${gate.nativePlayerExitCode} |
| Capturas GameView | 4 armas × 4 resoluciones = 16, con 16 controles del mundo sin UI |
| Cuadrícula de píxeles | Cero píxeles desiguales en las 16 capturas del mundo |
| Comparación P0 | Ocho ensayos reales de seis segundos, cuatro armas con/sin defensa |
| Integridad | 453 archivos protegidos y 256 fotogramas de acciones sin alteraciones |

Los informes JSON y XML de pruebas están en 'Docs/Verification/Phase2Billboard/runs', reutilizando el ejecutor del Editor. Los resultados de cierre y la relación exacta de archivos están en [Closure.json](../Verification/Phase3/Closure.json). La build se encuentra en [Edrath.exe](../../Builds/Windows/${buildId}/Edrath.exe). Registro de build y ejecución: 'Docs/Verification/WindowsBuilds/${buildId}*'. La build terminó con ${gate.buildWarnings} avisos y cero errores; los mensajes se conservan. 'exit.json' registra la salida del proceso nativo mediante Node, sin inferirla del estado de PowerShell.

Ejecuciones finales: [EditMode](../Verification/Phase2Billboard/runs/${gate.editRun}.json), [XML EditMode](../Verification/Phase2Billboard/runs/${gate.editRun}.xml), [PlayMode](../Verification/Phase2Billboard/runs/${gate.playRun}.json), [XML PlayMode](../Verification/Phase2Billboard/runs/${gate.playRun}.xml), [build](../Verification/WindowsBuilds/${buildId}.json), [player](../../${gate.playerEvidence}/result.json), [salida nativa](../../${gate.playerEvidence}/exit.json).

La matriz cubre ocho vistas y reposo/caminar/correr, cambios de dirección, W+D y liberación simultánea/escalonada, Billboard vertical y orientación relativa a cámara, seguimiento Cinemachine, movimiento/colisiones, sombras y Alpha Clipping con controles negativos. Para armas verifica recursos/carga/liberación/cancelación, ventanas melee e interrupciones, duplicación de hurtboxes, proyectiles rápidos y paredes finas, áreas con línea de visión, combos/ruptura, parada/bloqueo posterior o trasero, contraataque, crítico de un solo impacto tras esquiva, lluvia y trampas. El guardado ejecuta selección inicial de las cuatro armas y descanso/menú/continuar con 12 ramas, materiales, flechas, armas conocidas y reutilización.

Teclado/ratón y gamepad virtual se prueban con eventos reales de Input System que llegan al lector y al módulo de armas. Las comprobaciones del player ejecutan además un recorrido con dispositivos virtuales aislados y persistencia bajo su carpeta de evidencia. No equivalen a una prueba con un mando físico. El recorrido sin armas de Fase 2 se conserva como regresión explícita antes de habilitar y probar el módulo armado.

## Capturas y revisión visual

Resoluciones: 1280×960, 1920×1080, 2560×1080 y 900×1600. Ampliación entera 2/2/2/3, con buffers lógicos 640×480, 960×540, 1280×540 y 300×533. Se revisaron capturas reales, las galerías de ocho vistas de las cuatro armas y las imágenes del ejecutable. La máscara conserva alfa binario/recorte, las sombras se apoyan en suelo y no se inclinó el plano del sprite. Se corrigieron las juntas de cuello y las vistas derechas de las poses generadas antes de su promoción. Esta revisión técnica no concede aprobación artística humana definitiva.

${links}

## Comparación observada del perfil P0

Sin regeneración durante el ensayo, ramas por defecto y blancos de 5.000 de vida. La defensa inicial 50 absorbe el 75 % hasta romperse. Se mide el daño dentro de una ventana finita; el golpe inicial puede elevar la media frente a una cadencia sostenida infinita. Los costes reflejan activaciones observadas, no una fórmula que sustituya la prueba.

| Arma | Defensa inicial | Segundos | Impactos | Daño | Daño/s | Resistencia / maná / flechas |
|---|---:|---:|---:|---:|---:|---:|
${rows}

El hacha obtiene mayor daño cercano y ruptura; su alcance básico es 1,65. El estoque tiene cadencia y movilidad mayores, alcance 2 y peor rendimiento frente a armadura. Bastón y arco conservan alcance 14/20 y costes de maná/flechas diferentes. El perfil deja cuatro opciones utilizables con funciones distintas; no se presenta como balance definitivo ni como prueba de todos los encuentros del juego. Datos originales: [ensayos P0](../../${gate.balance}).

## Errores corregidos

- Importación de audio: la opción de precarga se trasladó al bloque de configuración de muestras compatible con Unity 6000.5.5f1.
- Registro de arte: orientación incorrecta de brazos derechos, confusión del arco elevado con cabello y separación transparente entre cabeza/torso. Se preservaron pases anteriores y píxeles direccionales de la cabeza.
- Descarga de escena: se protege la limpieza de AudioSources ya destruidas por Unity antes de desactivar el actor.
- Descanso: identifica al protagonista de forma explícita entre varios objetos con vida de ensayo.
- Animator: se sincronizan la referencia serializada del prefab y el controlador adicional, conservando los clips originales.
- Guardado antiguo: se verificó la representación de valores predeterminados que materializa JsonUtility; no se exige incorrectamente una referencia nula.
- Presentación: se actualizaron instrucciones antiguas, se evitó texto recortado y la esfera mágica usa malla esférica. Las capturas anteriores se conservan como evidencia histórica.
- Comparación de referencias: el puente visual usa ReferenceEquals explícito al retirar su presentador, eliminando el aviso CS0252.
- Verificación de ejecutable: se esperó al procesamiento real de la liberación del clic, se convirtieron coordenadas del cursor mediante el viewport y se eligió el primer blanco de la trayectoria. El verificador espera también a resolver el vuelo, porque la animación de lanzamiento puede terminar antes del impacto. Los ejecutables 01/02 y sus salidas nativas 2 se conservan; no se cuentan como aprobados. El ejecutable 03 pasó las 65 comprobaciones sin cambiar daño, alcance, colisiones ni recuperación para acomodar el ensayo.

## Archivos y respaldos

Archivos nuevos: 'Scripts/Runtime/Weapons', puente/DTOs, arsenal/HUD, verificador, herramientas y pruebas; datos P0 en 'Data/Weapons/P0' y 'Resources'; arte adicional en 'Art/Phase3Weapons_v001'. Cambios a contratos existentes: entrada, acciones/recursos, puente/cosméticos, Bootstrap/guardado/descanso, creador/HUD, enlace de escena, prefab y PrototypeRoom. Relación exacta con hashes y respaldo previo: [Closure.json](../Verification/Phase3/Closure.json), ${gate.modified.length} archivos anteriores modificados y ${gate.created.length} archivos nuevos de fuente/herramientas/documentación inventariados antes del informe.

Se conservan '.phase-backups/Phase2Closed_20261104_UI/Manifest.json' (1.404 archivos), 'Phase3BeforeIntegration_20261104_01/Manifest.json' (4.782), los respaldos específicos de escena/registro/aceptación/revisión visual y todos los respaldos anteriores de cámara y arte. No se eliminó ningún original. No se instalaron dependencias. El checkpoint final de fuente queda en '.phase-backups/Phase3Closed_20261104/Manifest.json' tras generar este informe.

## Pendientes reales y límite de esta entrega

- DualShock 4 físico: aplazado expresamente, no ejecutado y no bloqueante.
- Revisión humana de sensación y arte. Poses/sonidos/efectos son recursos conservadores de prototipo; el balance P0 es configurable y provisional.
- Las certificaciones legendarias, adquisición narrativa/materiales del mundo, inventario completo, enemigos/IA y contenido de Veldrath corresponden a fases posteriores. Los fixtures no los completan ni se marcan como tales.

El checklist se actualiza solo después de pasar la puerta de evidencia. Trabajo detenido al terminar Fase 3 para revisión del usuario.
`;
fs.writeFileSync(file,text);console.log(JSON.stringify({report:file,editTests:gate.editTests,playTests:gate.playTests,playerChecks:gate.playerChecks}));
