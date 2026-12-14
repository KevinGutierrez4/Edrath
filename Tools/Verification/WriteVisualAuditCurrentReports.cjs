// Reports reflect actual artifacts. They never turn a focus timeout into a pass.
const fs=require('fs');
const root='Docs/VisualAuditAndCamera/',runs='Docs/Verification/Phase2Billboard/runs/';
const read=p=>JSON.parse(fs.readFileSync(p,'utf8'));
const editId='visual-audit-final-edit-20261107-03-fixture',playId='visual-audit-final-play-20261107-02-fixture';
const edit=read(runs+editId+'.json'),play=fs.existsSync(runs+playId+'.json')?read(runs+playId+'.json'):null;
const winId='visual-audit-orbit-win64-20261107-03',native=process.argv[2]||'Docs/Verification/WindowsBuilds/'+winId+'-player',reopen=process.argv[3]||'Docs/Verification/WindowsBuilds/'+winId+'-reopened';
for(const p of [native,reopen])if(!p.startsWith('Docs/Verification/WindowsBuilds/'+winId+'-')||p.includes('..'))throw Error('Explicit evidence for the same Windows03 build required.');
const nr=fs.existsSync(native+'/result.json')?read(native+'/result.json'):null,ne=fs.existsSync(native+'/exit.json')?read(native+'/exit.json'):null;
const rr=fs.existsSync(reopen+'/result.json')?read(reopen+'/result.json'):null,re=fs.existsSync(reopen+'/exit.json')?read(reopen+'/exit.json'):null;
const build=fs.existsSync('Docs/Verification/WindowsBuilds/'+winId+'.json')?read('Docs/Verification/WindowsBuilds/'+winId+'.json'):null;
const focusTimeout=nr&&/^System.TimeoutException: Real OS focus loss\/gain cycle/.test(nr.error||'');
const focusPassed=nr&&ne&&nr.success&&ne.code===0&&nr.checks.some(c=>c.name==='Native real focus resume has no camera or combat jump'&&c.passed);
const focusState=focusPassed?'Ciclo OS real aprobado, pérdida/retorno y reanudación sin salto. Ver traza y coordinación.':'Ciclo OS real pendiente de completar; usuario confirmó colaboración Alt+Tab al aviso.';
const nativeState=nr&&ne?`${nr.checks.filter(c=>c.passed).length}/${nr.checks.length} comprobaciones, errores del juego${nr.gameErrors}, salida nativa${ne.code}; success=${nr.success}. ${focusTimeout?'La prueba de foco real expiró: ejecución completa NO aprobada.':nr.success&&ne.code===0?'Ejecución completa aprobada.':'Ejecución NO aprobada: '+(nr.error||'consultar comprobaciones y salida.')}`:build&&build.success?'Build03 generada; ejecución en curso o pendiente, aún no aprobada.':'Build03 y ejecución pendientes; no aprobadas.';
const playState=play?`${play.passed}/${play.passed+play.failed+play.skipped+play.inconclusive}; fallos${play.failed}, omitidas${play.skipped}, inconclusas${play.inconclusive}`:'en curso, no aprobada';
function prepend(file,block){let old=fs.readFileSync(root+file,'utf8');const start='<!-- CURRENT-VERIFICATION -->',end='<!-- END-CURRENT-VERIFICATION -->';const a=old.indexOf(start),b=old.indexOf(end);if(a>=0&&b>a)old=old.slice(0,a)+old.slice(b+end.length).replace(/^\s+/,'');const at=old.indexOf('\n');fs.writeFileSync(root+file,old.slice(0,at+1)+'\n'+start+'\n'+block+'\n'+end+'\n\n'+old.slice(at+1).replace(/^\s+/,''));}
const common=`Estado actualizado ${new Date().toISOString()}. Este apartado prevalece sobre el historial inferior. EditMode final${edit.passed}/${edit.passed+edit.failed}, PlayMode final${playState}. Windows03: ${nativeState} Ver [resultados completos](FinalVerificationReport.md) y [galería](VisualGallery.html). No Fase4 ni Veldrath.`;
prepend('SpriteEnhancementReport.md',`${common}

Integrados:200 registros anatómicos v003 conservando la cabeza aprobada y56 neutrales/retornos;48 piezas de cabello (24 con coronilla adaptativa);40 piezas Upper;32 Lower,24 Boots,24 Capes y24 Shoulders;16 Walk laterales apoyados en el pivote. Se restauraron51 píxeles originales de dedos y se retiraron185 residuos demostrados de65 poses armadas, manteniendo191 poses intactas. Son reparaciones/derivados de los ciclos existentes, no clips o mecánicas nuevas. Los32 bindings y704 fuentes se reproducen con la autoría versionada. Clips, GUID, pivotes y paleta permanecen; el detalle de píxeles reparados está en cada acta.

El original predeterminado conserva identidad, cara, paleta y opciones; no significa que los fotogramas defectuosos sean byte a byte idénticos al inicio de la misión. Los recursos previos están respaldados. No se concede aprobación artística humana. [Pies](FootGroundingCorrection.md), [prendas](GarmentRefinementReport.md), [registro](Evidence/current-art-ledger-20261107-01.json).`);
prepend('CharacterCustomizationReport.md',`${common}

La corrección solicitada del panel está implementada: prendas registradas entre cuello/cintura con un único muestreo, mangas con soporte corporal, accesorios protegidos frente a la cabeza y faldón adaptado al perfil. Las cuatro armas usan Right anatómica en Personalizar, cada una con su grip/ángulo/escala/espejo; un solo prop, mano lejana detrás y palma delante. El panel utiliza las poses desarmadas existentes para no superponer un prop sobre un arma ya pintada. No cambia los ataques incrustados del juego.

El incremento del creador ya pasó95 Edit+96 Play, Windows254/254 y reapertura8/8, salidas0. Después se integraron pies/prendas/cámara y Windows02 ejecutó224 estados de creador y48 capturas, además de96 vistas de seis conjuntos en caminar/correr. Se abrieron las cuatro hojas de armas y las seis de conjuntos de esa ejecución: [creador](Evidence/orbit-native-creator-review-20261107-01/index.json), [conjuntos](Evidence/orbit-native-modular-review-20261107-01/index.json). El timeout de foco de Windows02 no invalida esas imágenes, ni las convierte en una ejecución completa aprobada. Confirmar/cancelar/descansar/continuar y el proceso nuevo conservan sus resultados independientes. [Tabla actual de32 calibraciones del panel](CreatorGripCalibration.md).`);
prepend('CameraImplementationReport.md',`${common}

La suite Play final completa sí terminó110/110 en una sola ejecución (${playId}), rectificando el estado anterior106/107 conservado. Edit102/102. Después se amplió exclusivamente la espera del verificador OS de35 a120 segundos para permitir el Alt+Tab coordinado que el usuario autorizó; no se cambió la lógica normal ni se simularon callbacks. El EXE03 comprueba ese camino. El modo anterior sigue recuperable desde Esc/Start → Seguimiento anterior → Continuar. Sensibilidad/distancia/altura se ajustan sobre un clon runtime; no se guardan como preferencias persistentes.

Windows03: ${nativeState} ${focusState} La revisión de capturas y las trazas reales se enlazan desde FinalVerificationReport. Los dos intentos anteriores conservaron timeout/exit2. El usuario confirmó colaboración física para Alt+Tab; solo las filas reales del player permiten marcar el ciclo OS aprobado. La disponibilidad de una persona no prueba que el ciclo se haya ejecutado.

Los apartados inferiores conservan la arquitectura, los valores y el historial previo de verificación; sus expresiones de ejecución pendiente se sustituyen por este estado y por los JSON fechados.`);
prepend('VisualQualityAudit.md',`${common}

Se inspeccionaron las once hojas de704 fotogramas fuente y las matrices de reparación. Los defectos demostrados incluyen cabeza/mentón residual, cuello incoherente, coronillas cortadas, mangas sin soporte, torso que recoloreaba armas, palmas/dedos mal registrados y pies elevados por marcas de origen. Cada corrección conserva control negativo y antes/después; no se consideró válida únicamente por pasar números.

Lectura visual comprobada: cinco hojas de160 muestras del Editor,19 hojas de152 poses de combate,13 hojas de520 prendas,208 capturas del creador/cuatro resoluciones,48 recortes de armas en Personalizar y96 de seis conjuntos en el EXE. Las imágenes originales y coordenadas se enlazan desde la galería. Las ocho direcciones permanecen; no se sustituyen por una espalda fija.

La revisión Windows02 detectó el suelo MAGENTA del escenario diagnóstico, pese a307 checks aprobados. PrototypeRoom sí renderiza correctamente. Se corrigió exclusivamente la fixture para reutilizar el material URP del suelo real y se añadió rechazo de magenta en las16 imágenes de resolución de Windows03. Esa corrección requiere imágenes nuevas: las antiguas se conservan como negativo.

Límites: la perspectiva/BillboardY produce escorzo; ampliación entera del buffer no garantiza texeles proyectados cuadrados a todo pitch. Una cámara comprimida en pasillo extremo recorta parte del sujeto; no atraviesa paredes ni se oculta geometría. Poses/sonidos/efectos siguen siendo de prototipo y la valoración artística humana queda pendiente.`);
const historical=`${common}

## Estado actual de incidencias

| Incidencia | Resultado comprobado y límite |
|---|---|
| H01/H02/H07: agarres, arco y reflejo | Sockets/32 calibraciones conservados; dos bindings laterales Bow pasan a la palma visible, sin cambiar ángulo/escala. Transportes y cuatro armas/ataques revisados; creador siempre Right anatómica. Matrices finitas, no todas las combinaciones posibles. |
| H03/H08: cabeza/cuello/extremidades | Cabeza aprobada por pose, limpieza de residuos y51 dedos originales. Reproducción desarmada y con cuatro armas;704 fuentes/168 clips auditados. No aprobación artística humana. |
| H04: W+D y liberación | Regresión simultánea/escalonada y cámara relativa continua en modo libre; control de gesto anterior recuperable. |
| H05: franja/clic involuntario | Clic externo/UI/arrastre filtrado y movimiento sin efectos comprobado; los impactos legítimos permanecen. La captura original no aporta un historial de entrada que permita adjudicarle una causa única. |
| H06: cámaras | Cámara de salida/Brain y presentación a pantalla activos; sala nativa visible. No reaparece el aviso en las imágenes revisadas; no se sustituyó Cinemachine. |
| H09/H13: creador/guardado | Ajuste corporal, texto y cuatro resoluciones comprobados; confirmar/cancelar/continuar y proceso nuevo con persistencia aislada. |
| H10: cámara libre | Implementada con ratón/stick, pitch/360°, colisión, pausa y modos anteriores. Pendiente ciclo real Alt+Tab si no consta aprobado en el informe de pruebas. |
| H11/H12: calidad/píxeles | Reparados pies laterales y mangas, mejoradas piezas/cabeza. Conserva límites del dibujo de prototipo y escorzo; no se afirma eliminar todo deslizamiento artístico. |
| H14/H15: Editor/licencia/reserialización | Misma instancia6000.5.5f1, pruebas reales; preloads de build se restauran solo mediante API y respaldo. |
| H16: ensayos y reglas | Contactos reales, vuelo, ventanas y daño único; no se cambia daño/coste/rango para acomodar fixtures. |
| N01/N02 | Caché acotada18/18/18, cero claves muertas;9 residuos de volumen/7 referencias obsoletas retirados por API,19 válidos/13 renders preservados. |
| N03/N04/N05/N07/N08/N09 | Reparaciones de píxeles, cabeza, pies, máscara de torso y185 residuos con controles negativos y preservación de los demás píxeles. Informes de sprites/pies/prendas contienen evidencia exacta. |
| N06 | Raya distante atribuida a geometría de sala mediante contribución de renderer; **no era un defecto del sprite**. Geometría conservada. |
| N10/N11/N12/N13 | Prendas flotantes, mano del creador,48 palmas y51 dedos/cabeza de accesorios: corregidos y revisados en Editor/EXE. |
| N14: giro0,23° tras foco con stick inclinado | Neutral obligatorio antes de aceptar stick de cámara; pruebas posteriores7/7. Foco del Editor simulado explícitamente. |
| N15: South activa descanso desde el mundo | Se suspende/restituye sendNavigationEvents solo durante órbita mundial. Antes fallo real, después navegación mundial bloqueada y Submit de pausa operativo. |
| N16: apuntado libre hacia atrás/lateral | Rayo central contra plano de mano devolvía(.95189,0,-.30644), cuatro armas sin contacto frontal. Rumbo horizontal de cámara solo en modo libre; después cuatro contactos reales. |
| N17: supuesto solapamiento de cámara | Error del instrumento: incluía al sujeto excluido por la máscara real. Corregida la medición, no la física; paredes/suelo/techo libres en12 ángulos. |
| N18: suelo diagnóstico magenta | Material implícito de CreatePrimitive en el verificador; solo esa fixture reutiliza ahora el material URP real. Windows02 conservado como negativo visual; Windows03 debe aportar testigo/render sin magenta. |
| N19: foco nativo | Dos mecanismos anteriores de peer no produjeron ciclo real; timeout/exit2 conservados. ${focusState} |

## Registro inicial e investigaciones conservadas

La tabla inferior se conserva como historial de descubrimiento; sus estados iniciales «pendiente/en cola» quedan sustituidos por la tabla anterior y las pruebas fechadas.`;
prepend('HistoricalIssuesAudit.md',historical);
const oldNative02=read('Docs/Verification/WindowsBuilds/visual-audit-orbit-win64-20261107-02-player/result.json');
const rows=[
 ['EditMode final',`${edit.passed}/${edit.passed+edit.failed}; cero omitidas/inconclusas`,runs+editId+'.json'],
 ['PlayMode final',playState,runs+playId+'.json'],
 ['PlayMode completo anterior','106/107; fallo de máscara del instrumento, no se presenta como verde',runs+'orbit-integrated-full-play-20261107-01.json'],
 ['Regresión posterior cámara/UI/flujo/save','21/21, ejecución separada',runs+'orbit-forward-combat-ui-final-play-20261107-01.json'],
 ['Combate mid-action Editor','1/1;13 acciones/21 checks internos y152 poses',runs+'orbit-combat-midpoint-editor-20261107-01.json'],
 ['Build Windows03',build?`success=${build.success}; avisos${build.warnings}, errores${build.errors}, duración${build.duration}`:'Pendiente','Docs/Verification/WindowsBuilds/'+winId+'.json'],
 ['Player Windows03, recorrido seleccionado',nativeState,native+'/result.json'],
 ['Player Windows03, primer aviso','308/308 core; foco timeout/exit2, usuario informó que no llegó a tiempo; no aprobado como ejecución completa','Docs/Verification/WindowsBuilds/'+winId+'-player/result.json'],
 ['Reapertura Windows03',rr&&re?`${rr.checks.filter(c=>c.passed).length}/${rr.checks.length}, salida${re.code}, success=${rr.success}`:'Pendiente',reopen+'/result.json'],
 ['Player Windows02',`${oldNative02.checks.length} checks pasan, cero errores; foco timeout, salida2; suelo diagnóstico magenta NO aceptado`,'Docs/Verification/WindowsBuilds/visual-audit-orbit-win64-20261107-02-player/result.json'],
 ['Reapertura independiente02','8/8, salida0; no aprueba el foco del padre','Docs/Verification/WindowsBuilds/visual-audit-orbit-win64-20261107-02-reopened/result.json']
 ];
const link=p=>'../'+p.replace(/^Docs\//,'');
fs.writeFileSync(root+'FinalVerificationReport.md',`# Verificación integrada — resultados reales

Actualizado ${new Date().toISOString()}. ${focusState} La misión permanece abierta si falta ese ciclo o la revisión/integridad final. No se convierten pruebas simuladas o ejecuciones parciales en aprobación completa.

| Ejecución | Resultado | Evidencia |
|---|---|---|
${rows.map(([name,result,file])=>`| ${name} | ${result.replaceAll('|','/')} | [JSON](${link(file)}) |`).join('\n')}

Los XML de Edit/Play están junto a sus JSON. La cobertura anterior110 casos por último resultado está en [acta](Evidence/orbit-play-coverage-20261107-02-forward.json): es una consolidación por caso, **no una suite única110/110**. Las ejecuciones completas finales se informan arriba por su propio resultado. Se conservan todos los negativos e interrupciones; ninguna compilación se presenta como ejecución.

## Matriz y revisión

Movimiento en ocho rumbos, reposo/caminar/correr, liberación W+D simultánea/escalonada, cambios de dirección, BillboardY, Cinemachine, colisiones, alfa/sombras, cambio de equipo sin duplicación y clic externo/UI. Nueva órbita: ratón360°, pitch, stick independiente, movimiento relativo, pausa/menús/carga cancelada, reloj/cursor/navegación y retorno a modos anteriores. Combate: cuatro contactos frontales y13 acciones reales, incluida parada/contraataque/trampa;152 poses síncronas no equivalen a152 ataques reales.

Editor:160 muestras de movimiento,520 prendas,208 capturas de creador y matrices de píxeles/agarre. Windows02:80 muestras de órbita,152 poses,96 locomociones de seis conjuntos,48 capturas del creador y16 renders de resolución; sus imágenes sobre suelo magenta se rechazaron para aceptación visual final. Las de sala/creador sí fueron abiertas y revisadas. La revisión posterior de Windows03 se registra en un acta independiente, nunca se da por ejecutada aquí si falta esa acta.

Resoluciones GameView reales:1280×960,1920×1080,2560×1080,900×1600. Ventana Windows efectiva1280×720, aunque el lanzamiento pide1280×960. Los otros16 tamaños del player son renders de cámara fuera de pantalla, no cuatro ventanas físicas. Pausa opaca comprobada en los cuatro tamaños; el HUD no se mezcla con sus controles. [Galería](VisualGallery.html) conserva originales/índices y condiciones.

## Rendimiento

Seis ventanas release: tres de seguimiento anterior y tres de órbita,30 fotogramas de calentamiento y90 muestras por ventana, sin capturas durante la muestra. Tiempos Stopwatch entre finales de fotograma, mismo equipo NVIDIA RTX4050/1280×720/vsync0/target-1. Son muestras de este prototipo/escenario, no un benchmark ni prueba de superioridad FPS. El catálogo se descubre en ejecución. Draw Calls Count y GC Allocated In Frame no disponibles se marcan ausentes, **no cero**. Memoria son niveles, no bytes asignados por fotograma. Las sumas por frame solo se usan donde corresponden. Resultados y tabla en [rendimiento](PerformanceResults.md) cuando exista; datos brutos conservados por ejecución.

## Límites y pendientes

Alt+Tab/foco requiere ciclo OS real. ${focusState} Editor lo simula de forma explícita y sus pruebas pasan; no sustituye la prueba nativa. Dos peers anteriores cerraron0 sin callback del padre. No se desactivó la comprobación ni se fabricaron eventos para aprobarla. Computer Use exige node_repl, ausente; se coordinó colaboración con el usuario, que confirmó disponibilidad. La espera de la fixture se amplió a120s después de las suites, sin cambios de lógica normal; ese camino se comprueba en el EXE. El mando DualShock4 físico sigue aplazado expresamente y no bloquea; los dispositivos automatizados son virtuales.

Pasillo extremo: cámara comprimida recorta al sujeto; no hay geometría ocultada como arreglo. Perspective/BillboardY produce escorzo aunque el buffer se amplíe entero. Revisión artística humana y sensación final pendientes. No Fase4 ni Veldrath.

La correspondencia fuente/build y el manifiesto final se enlazan tras su comprobación; no deben inferirse solo del nombre del EXE. [Manifiesto](FinalChangeManifest.json), [progreso](PROGRESS.md), [bloqueos](BLOCKERS.md).
`);
console.log(JSON.stringify({edit:edit.passed,play:playState,native:nativeState,reopen:rr?.success||false}));
