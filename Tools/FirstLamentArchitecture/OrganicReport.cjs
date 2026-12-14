const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),base='Docs/Phase9/FirstLamentOrganic_20261128_01',full=p=>path.join(root,p),read=p=>JSON.parse(fs.readFileSync(full(p),'utf8').replace(/^\uFEFF/,''));
const id=process.argv[2],build=process.argv[3];if(!id||!build)throw Error('Explicit native ID and build');
const gate=read(base+'/BuildGate.json'),integrity=read(base+'/Integrity.json'),native=read(base+'/Processes/player-'+id+'/NativeResult.json'),shell=read(base+'/Runs/organic-shell-20261128-01.json'),sealed=read(base+'/Runs/organic-union-20261128-01.json');
if(!gate.passed||!integrity.success||!native.success||native.build!==build)throw Error('Fresh real passing evidence required');
const buildResult=read('Docs/Phase9/TripoMapIntegration_20261125_01/Runs/'+build+'-build.json');if(buildResult.result!=='Succeeded')throw Error('Build required');
const shots='Players/'+id+'/Collection',before='../FirstLamentArchitecture_20261128_01/Players/architecture-native-20261128-01/Collection';
const camera=read(base+'/'+shots+'/architecture-camera.json').samples;if(camera.length!==192||camera.some(s=>s.obstructed))throw Error('Camera samples required');
const sites=['Entry','Mural','Sap','Guardian'],weapons=['Staff','Axe','Rapier','Bow'];
const figures=(p,label)=>{if(!fs.existsSync(path.resolve(full(base),p)))throw Error('Missing '+p);return'<figure><a href="'+p+'"><img loading="lazy" src="'+p+'" alt="'+label+'"></a><figcaption>'+label+'</figcaption></figure>';};
let html='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Primer Lamento: curvas y suelo irregular</title><style>body{font:17px system-ui;background:#111b1c;color:#e9e4d5;max-width:1300px;margin:auto;padding:25px}a{color:#b5d7b8}p{line-height:1.6}img{width:100%;height:auto;image-rendering:pixelated}.grid{display:grid;grid-template-columns:1fr 1fr;gap:16px}figure{margin:16px 0}figcaption{font-size:14px}summary{padding:16px;cursor:pointer;background:#293c34;margin:16px 0}@media(max-width:800px){.grid{grid-template-columns:1fr}}</style><h1>Primer Lamento: contornos curvos y asimétricos</h1><p>28/11/2026. Corrección tras el rechazo visual del pase anterior. <a href="OrganicReport.md">Informe y límites</a>. Revisión artística humana pendiente. No se cierra F9.</p><h2>Comparación desde la cámara de juego</h2><p>Izquierda: build anterior. Derecha: nueva build Windows. Mismos sitios y orientación de diagnóstico; no es una comparación de rendimiento.</p>';
for(const site of sites)html+='<h3>'+site+'</h3><div class="grid">'+figures(before+'/Architecture-'+site+'-view0.png','Antes · '+site)+figures(shots+'/Architecture-'+site+'-view0.png','Después · '+site)+'</div>';
html+='<h2>Planta construida</h2><p>Contornos extraídos de los generadores. Puntos naranjas: anclajes de mecanismos/descanso/combate conservados. El eje general continúa siendo longitudinal; no se añade otra mazmorra ni se afirma haber construido el diagrama conceptual en S.</p>'+figures('FloorplanComparison.png','Planta diagnóstica, no captura de juego');
for(const site of sites){html+='<details><summary>'+site+' · ocho vistas nativas</summary><div class="grid">';for(let n=0;n<8;n++)html+=figures(shots+'/Architecture-'+site+'-view'+n+'.png',site+' · yaw '+45*n+' grados');html+='</div></details>';}
html+='<h2>Ventanas reales</h2><div class="grid">';for(const site of sites)html+=figures(shots+'/'+site+'-window.png',site+' · ventana nativa 1280x720');html+='</div><h2>Armas y resoluciones</h2><p>Renders fuera de pantalla, no cuatro ventanas del sistema.</p>';
for(const weapon of weapons){html+='<details><summary>'+weapon+'</summary>';for(const size of ['1280x960','1920x1080','2560x1080','900x1600'])html+=figures(shots+'/Architecture-'+weapon+'-'+size+'.png',weapon+' · '+size);html+='</details>';}
html+='<h2>Galerías y secreto</h2><div class="grid">';for(const site of ['GalleryA','GalleryB','GalleryC','Secret'])html+=figures(shots+'/Architecture-'+site+'-view0.png',site+' · recorrido');html+='</div><details><summary>Planta de diagnóstico con bóvedas ocultas</summary>'+figures(shots+'/Architecture-cutaway-diagnostic.png','Solo diagnóstico: el juego normal conserva el techo')+'</details></html>';fs.writeFileSync(full(base+'/Gallery.html'),html);
const edit=gate.runs.find(r=>r.action==='edit'),play=gate.runs.find(r=>r.action==='play');
const perf=sites.map(site=>{const windows=fs.readFileSync(full(base+'/'+shots+'/Perf-'+site+'-after/Performance.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse);return{site,windows};});fs.writeFileSync(full(base+'/Performance.json'),JSON.stringify({scope:'New shell only, Development player, 3x90 frames after30 warmup per site, Stopwatch LateUpdate intervals. Not GPU or controlled old/new comparison. Draw counter unavailable is not zero.',samples:perf},null,2));
const previous=new Set(read('Docs/Phase9/FirstLamentArchitecture_20261128_01/BuildGate.json').sources.map(p=>p.path));
fs.writeFileSync(full(base+'/ChangeManifest.json'),JSON.stringify({utc:new Date().toISOString(),changed:integrity.changed,newSource:gate.sources.filter(p=>!previous.has(p.path)),native,gate:gate.runs,humanArtApproved:false,phaseClosed:false},null,2));
const report=`# Primer Lamento — corrección de la forma cuadrada

28/11/2026, America/La_Paz. El usuario rechazó la impresión de salas cuadradas del pase anterior. Se retomó esa escena y sus recursos, sin rehacer la campaña ni generar otros modelos. **Integrado y verificado técnicamente; pendiente de aceptación visual humana.** [Galería antes/después](Gallery.html), [planta](FloorplanComparison.png), [manifiesto](ChangeManifest.json).

## Causa y cambio

El pase anterior añadía esquinas biseladas y decoración a salas todavía grandes, alineadas, con paredes largas y suelo en cuadrícula. Eso conservaba la lectura de cajas. Se sustituyó la envolvente visible y física por cuatro contornos curvos asimétricos, entrantes y salientes, conexiones solapadas, bóvedas onduladas más bajas y contrafuertes de raíces que enlazan pared y techo. La base de cubierta varía aproximadamente entre 5,1 y 6,1 m, con 2,2 m adicionales hacia el centro; la de antes arrancaba a 7,4 m.

Se generaron ${shell.pavers} losas Voronoi irregulares; el cierre final utiliza ${sealed.wallSegments} tramos de pared/dintel. La nueva geometría propia activa contabiliza ${sealed.triangles} triángulos; no incluye las mallas anteriores retiradas ni los modelos Tripo reutilizados. La suma de áreas por pieza (${shell.floorArea.toFixed(1)} m²) incluye solapes y no equivale al área neta caminable. Los contornos tienen 586 puntos en total. Se conservan las seis piezas nuevas de Tripo y las 33 de la colección previa; sin otra generación, exportación o gasto mediante estas acciones.

Los anclajes de tótems, mural, secreto, barrera, descansos y combates siguen en sus posiciones. Se mantiene el eje longitudinal: esto cambia la forma de las salas y su lectura interior, no crea un laberinto nuevo ni reproduce exactamente la propuesta conceptual en S. Las galerías todavía emplean tramos poligonales, adecuados a sus pasos existentes.

La presentación y las colisiones anteriores quedan conservadas desactivadas, con navegación regenerada. Se trasladan los tres proxies de detalle al nuevo propietario físico. Durante la inspección se detectó que el primer traslado filtraba el prefijo CAP_ en lugar de DressingSolid_CAP_; se corrigió y se restauraron los tres antes de ejecutar las pruebas finales. Las dos intervenciones tienen recibos y respaldos distintos. No se cambian cámaras, controles, protagonista, sprites, estadísticas/P0, combate o guardado.

La inspección de las primeras capturas también encontró discontinuidades entre cursos de muro y en encuentros de polígonos. Se corrigieron la continuidad de los vértices y sus UV. Después se sustituyó el descarte aproximado con sonda de 0,18 m por cortes en las intersecciones reales de los polígonos; los huecos superiores se cierran con dinteles desde 5,05 m, dejando libre el paso del jugador. Colisiones y navegación se volvieron a generar. Los pases previos que pasaban pruebas técnicas, pero mostraban esas grietas, se conservan y no son la entrega visual final.

## Pruebas ejecutadas

| Ejecución | Resultado real | Evidencia |
|---|---|---|
| EditMode focal final — arquitectura y contornos | ${edit.passed} aprobadas, 0 fallos/omitidas | [XML](Processes/${edit.id}/results.xml) |
| PlayMode — cuatro recorridos de mazmorra | ${play.passed} aprobados, 0 fallos/omitidos | [XML](Processes/${play.id}/results.xml) |
| Build acumulativa Windows | ${buildResult.result}, ${buildResult.errors} errores, ${buildResult.warnings} avisos | [Build](../TripoMapIntegration_20261125_01/Runs/${build}-build.json) |
| EXE real | ${native.passed} aprobadas, ${native.failed} fallos, ${native.runtimeErrors} errores del juego, salida nativa ${native.nativeExitCode} | [Recibo](Processes/player-${id}/NativeResult.json) |

PlayMode comprueba movimiento y navegación reales, acertijo correcto/incorrecto, secreto sin duplicación, descanso/guardado/carga/retorno y combates reales de los tres encuentros. El fixture visual adicional inyecta el checkpoint del primer encuentro para exponer el acertijo; no acredita otra victoria del Vigía en Windows. La matriz de cámara contiene 192 muestras (ocho sitios, ocho rumbos, tres inclinaciones), sin solapamientos de near-plane en esas muestras; no equivale a probar todos los puntos y ataques del mapa.

Antes del cierre de las uniones se ejecutó dos veces la asamblea StudioMap completa: 52/52 en ambos pases. El último cierre se comprobó con nueve casos focales de geometría/colisiones y los cuatro recorridos PlayMode completos. No se presenta el pase anterior de 52 como una nueva ejecución posterior al último cambio.

Se conservan cuatro ventanas nativas de salas a 1280x720 y renders de cuatro armas en 1280x960,1920x1080,2560x1080 y900x1600. Estas cuatro resoluciones son renders de cámara fuera de pantalla. La toma de planta que oculta techos está expresamente marcada como diagnóstica; no es la presentación normal. [Traza](Players/${id}/Collection/architecture-camera.json). Doce ventanas de90 frames, tras30 de calentamiento; no se afirma una mejora GPU ni una comparación antigua/nueva controlada. [Datos](Performance.json).

## Evidencia y límites

La revisión técnica comprueba la lectura curvada y el pavimento irregular desde el juego, además del plano. Se mantienen texturas reutilizadas y salas amplias; no se presentan como arte definitivo. La duración objetivo sigue sin medirse con jugadores. Revisión artística, sensación de combate y validaciones físicas de mando/foco siguen pendientes según el registro previo. No se cierra F9 ni se inicia otra fase.

Límites visibles conservados: un rótulo lejano de tótem todavía se acerca al HUD en Mural-window; en el render vertical del arco se ve una zona oscura alta al fondo del paso. Ese encuentro de cubierta/fondo no se certifica como acabado final ni se afirma que todas las posibles aberturas visuales hayan desaparecido. No impide la corrección de contornos, pero queda como pendiente de presentación. Las miniaturas de las 32 vistas no sustituyen revisar los originales, que siguen enlazados.

Respaldos bajo .phase-backups: FirstLamentOrganicBefore_20261128_01 (6 archivos), FirstLamentOrganicSolidsBefore_20261128_01 (2), FirstLamentOrganicWallBefore_20261128_01 (11), FirstLamentOrganicGalleryBefore_20261128_01 (1) y FirstLamentOrganicUnionBefore_20261128_01 (72). [Integridad de fuentes/build](Integrity.json): dos fuentes anteriores cambiadas (escena y navegación compartida), nuevas mallas y herramientas inventariadas; todo lo demás conservado. Registro de arte append-only con identidad existente de escena, recursos candidatos, sin aprobación humana automática. No se instalaron paquetes ni se llamó a Tripo.

Build comprobada: [Edrath.exe](../../../Builds/Windows/${build}/Edrath.exe). Detenido para revisión visual del usuario.
`;
fs.writeFileSync(full(base+'/OrganicReport.md'),report);
console.log(JSON.stringify({report:true,gallery:true,native:native.passed,edit:edit.passed,play:play.passed,sourceFiles:gate.sources.length}));
