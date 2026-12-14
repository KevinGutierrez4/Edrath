const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/FirstLamentEntranceRear_20261129_01',prior='Docs/Phase9/FirstLamentEntranceImplementation_20261129_02';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,'')),write=(p,s)=>fs.writeFileSync(path.join(root,p),s),json=(p,r)=>write(p,JSON.stringify(r,null,2)+'\n');
const verified=read(doc+'/FinalVerification.json'),gate=read(doc+'/BuildGate.json'),registry=read(doc+'/RegistryCheck.json');
if(!verified.passed||!registry.passed)throw Error('Final current verification required');
const shots=prior+'/Play/51f912338c98457886b0ea67e771436e',relative=p=>path.posix.relative(doc,p),link=(name,p)=>`[${name}](<${relative(p)}>)`;
const report=`# Primer Lamento: cierre trasero de la salida

29/11/2026. Encargo de Kevin: «tapa la parte de atras de la salida». Ajuste integrado en el prefab existente de la campaña. F9 permanece abierta; aceptación artística humana pendiente.

Se añadió una pared trasera opaca de piedra con juntas, base, coronación y dos raíces pequeñas, reutilizando los materiales existentes. Está completamente detrás de la imagen del bosque. El frente, el acercamiento del protagonista y la interacción E se conservan. Sin colliders nuevos, cambios de navegación, cámara, controles, protagonista, paquetes ni ajustes globales.

Geometría estática de la entrada: **11.890 triángulos**, frente a 10.870 anteriores, dentro del límite existente de 12.000. No se midió rendimiento en otra máquina.

## Verificación ejecutada

| Ejecución nueva | Resultado | Evidencia |
| --- | --- | --- |
| EditMode inicial, rear-edit-20261129-01 | 3 aprobadas, **1 fallida** | ${link('XML inicial',prior+'/Processes/rear-edit-20261129-01/results.xml')} |
| PlayMode inicial, rear-play-20261129-01 | 1 aprobada sobre la versión inicial; no acredita la corrección final | ${link('XML inicial',prior+'/Processes/rear-play-20261129-01/results.xml')} |
| EditMode final, rear-edit-20261129-02 | **4/4**, sin omitidas ni inconclusas | ${link('XML final',prior+'/Processes/rear-edit-20261129-02/results.xml')} |
| PlayMode final, rear-play-20261129-02 | **1/1**, sin omitidas ni inconclusas | ${link('XML final',prior+'/Processes/rear-play-20261129-02/results.xml')} |

La prueba nueva comprueba 323 rayos desde atrás, incluidas juntas, orientación visible de las caras y separación respecto a la imagen del bosque. Las otras tres pruebas verifican presupuesto, prefab, frente libre, materiales, luces y pasaje. La prueba real de campaña recorre Boot → Veldrath → Primer Lamento → retorno con la interacción existente; también verifica pausa de braseros, vinculación/limpieza de presentación, cápsulas originales y 16 rayos de cámara a cuatro relaciones de aspecto.

El fallo inicial detectó que el núcleo de la pared sobresalía delante del plano del bosque (-3,52 frente a -3,549 locales) y lo tapaba. Se corrigieron el grosor del núcleo y la posición de base/coronación. Las dos pruebas finales se ejecutaron nuevamente después de corregirlo. Se conservan XML, capturas y ${link('recibo de aplicación final',prior+'/Runs/rear-apply-20261129-02.json')}; no se cuentan las pruebas iniciales como validación de la revisión final.

Inspeccioné personalmente las tres capturas finales. Revisión técnica automatizada y aceptación artística humana son estados distintos.

## Capturas finales

Frente: bosque conservado.

![Frente](<${relative(shots+'/Entrance-front.png')}>)

Parte trasera cerrada.

![Trasera](<${relative(shots+'/Entrance-rear.png')}>)

${link('Vista hacia el interior',shots+'/Entry-away.png')}.

## Archivos y preservación

${gate.changed.map(p=>'- '+p).join('\n')}

Nuevos recursos/código, incluidos sus meta:

${gate.added.map(p=>'- '+p).join('\n')}

La escena VeldrathFirstLament.unity conserva sus bytes; su instancia del prefab recibe el cierre desde el recurso referenciado. Ningún original fue retirado. ${link('Verificación de fuentes y respaldos',doc+'/BuildGate.json')} conserva el inventario completo: ${gate.sources.length} archivos, ${gate.backupFilesVerified} copias previas verificadas. Respaldo previo: .phase-backups/FirstLamentEntranceRearBefore_20261129_01/Manifest.json. Versión inicial fallida conservada en .phase-backups/FirstLamentEntranceRearInitialFailed_20261129_01/Manifest.json. Herramientas locales: Tools/FirstLamentEntranceImplementation/Rear*. Registro artístico actualizado por anexado, ${link('tres registros actuales comprobados',doc+'/RegistryCheck.json')}; no se repitió ni resolvió la auditoría histórica global del registro.

## Cómo probar y límites

En Unity, abre Assets/Scenes/VeldrathFirstLament.unity y haz Play, o entra en el Primer Lamento desde la campaña. Observa la salida desde atrás; desde el frente sigue viéndose el bosque y E regresa a Veldrath.

**No se generó una nueva build ni se ejecutó un EXE para este ajuste puntual.** La build edrath-f9-cumulative-20261129-04 conserva la entrada anterior a este cierre. Sus 784 comprobaciones nativas son evidencia histórica de esa versión y no se atribuyen a este cambio. Todas las builds previas siguen conservadas. Pruebas ejecutadas mediante el Editor abierto, sin forzar su ventana al frente.
`;
write(doc+'/ImplementationReport.md',report);
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(statePath);
state.phase9FirstLamentEntranceRear={authority:'Kevin: tapa la parte de atras de la salida',dateLocal:'2026-11-29',updatedUtc:new Date().toISOString(),status:'Rear stone closure integrated and verified in Unity Editor campaign; no new standalone build',phaseClosed:false,humanArtApproved:false,scene:'Assets/Scenes/VeldrathFirstLament.unity',prefab:'Assets/Game/Art/Phase9FirstLamentEntrance_v002/FirstLamentReturnEntrance.prefab',evidence:doc,report:doc+'/ImplementationReport.md',backup:'.phase-backups/FirstLamentEntranceRearBefore_20261129_01/Manifest.json',tests:{editPassed:4,playPassed:1,initialEditFailed:1,editId:'rear-edit-20261129-02',playId:'rear-play-20261129-02',nativeExecuted:false},newBuildGenerated:false,previousBuild:'Builds/Windows/edrath-f9-cumulative-20261129-04/Edrath.exe',previousBuildIncludesThisAdjustment:false,pending:['Human artistic acceptance','Standalone compilation and native validation of this adjustment if requested']};
state.phase9FirstLamentEntranceImplementation.latestScopedAdjustment='phase9FirstLamentEntranceRear';json(statePath,state);
fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'),`\n## 29/11/2026 — cierre trasero de la salida del Primer Lamento\n\nAutorización expresa de Kevin. Skills unity-3d-level, unity-debug y art-asset-registry: cierre visual de mampostería detrás del bosque, materiales reutilizados, prefab conservado. Herramienta local del Editor existente; sin instalar Pipeline ni dependencias ni traer Unity al frente. Respaldo previo verificado: 58 archivos. Prueba inicial 3/4 detectó solapamiento que tapaba el bosque; corregido. Resultado final real: EditMode 4/4 y PlayMode de campaña 1/1, tres capturas inspeccionadas. Fuentes/colliders/navegación preservadas fuera del alcance; 11.890 triángulos estáticos. Tres registros artísticos actuales con esquema/hash válidos. No nueva build ni pruebas EXE en este ajuste; F9 abierta, aprobación artística pendiente. [Informe](../../Phase9/FirstLamentEntranceRear_20261129_01/ImplementationReport.md).\n`);
console.log(JSON.stringify({report:doc+'/ImplementationReport.md',stateUpdated:true,usageLogged:true,newBuildGenerated:false}));
