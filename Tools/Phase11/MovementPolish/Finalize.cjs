const fs=require('fs'),crypto=require('crypto'),{execFileSync}=require('child_process');const base='.phase-evidence/XalkoraMovementPolish_20261208',run=process.argv[2],buildId=process.argv[3];if(!/^motion-native-\d+$/.test(run||'')||!/^\d+$/.test(buildId||''))throw Error('Explicit successful run/build required');
const native=JSON.parse(fs.readFileSync(base+'/Native/'+run+'.receipt.json')),build=JSON.parse(fs.readFileSync(base+'/BuildResult'+buildId+'.json')),videos=JSON.parse(fs.readFileSync(base+'/Videos.json'));if(!native.success||!build.success||videos.length!==10)throw Error('Incomplete verification');execFileSync(process.execPath,['Tools/Phase11/MovementPolish/Snapshot.cjs','--check'],{stdio:'inherit'});const r=native.result;
const report=`# Xal’Kora — mejora de movimientos

8 diciembre2026. Implementación integrada; aceptación artística humana pendiente. F11 sigue abierta. No se modificaron el protagonista, la cámara/controlador normal, navegación, daño ni trabajo ajeno de F10. La entrega03 se conserva.

## Resultado

Los seis enemigos y cuatro guardianes reciben una superficie articulada continua, exclusiva de Xal’Kora. Cuatro anatomías: erguida, seis patas, cuadrúpeda y raíces. Marcha ligada a distancia real, apoyos alternos, respiración y balanceo; gestos de preparación/ejecución/recuperación ligados a los relojes existentes, retroceso y desplome progresivo. Los ecos del Oráculo comparten la geometría animada.

No se añadieron nuevos fotogramas dibujados: se conservan las once hojas originales, incluida la Madre anterior archivada. Las poses de ataque y cadáver existentes se combinan con deformación de malla. No se presenta esto como un pack nuevo de animaciones dibujadas ni como aprobación artística final.

La primera caída comprimía demasiado la figura: se cambió por articulación de cadera/torso y apoyos que ceden, con parámetros distintos por anatomía. Después se retiró el aplastamiento por vértice contra el suelo: contornos opacos leídos de las640 poses originales permiten elevar la silueta completa conservando su volumen. Son datos JSON derivados, sin retocar los PNG. Al pausar se conserva la geometría tanto en vida como durante la caída, evitando evaluar interpoladores con deltaTime cero. Cada habilidad tiene recuperación visible; las ultimates intensifican el gesto y conservan sus VFX3D existentes.

## Verificación

| Comprobación | Resultado |
|---|---|
| Reglas regionales EditMode |15/15 aprobadas. |
| Perfiles/recursos PlayMode |2/2 aprobadas; configuración y hojas existentes conservadas. |
| Ejecutable actual |${r.checks} comprobaciones; ${r.errors} errores de ejecución; ${r.attacks} ataques reales observados; ${r.frames} renders. |
| Cobertura visual técnica |Diez criaturas, ocho vistas capturadas por criatura, navegación real, reloj continuo, pausa, preparación, ejecución y recuperación de cada ataque, daño, caída y reanudación sin vértices no finitos. |
| Compilación${buildId} |${build.errors} errores, ${build.warnings} advertencias previas. Build acumulativa04, un solo directorio iterado. |
| Originales |Once hojas sin cambios, verificadas por SHA256. Fuente probada fijada en SourceSnapshot.json. |

El diagnóstico crea actores de prueba en la escena acumulativa existente, usa NavMesh y EnemyAttackController reales, y aplica daño de fixture para revisar retroceso/caída. La IA automática se desactiva únicamente en esos actores diagnósticos. Para grabar se usa Time.captureDeltaTime de1/20s: el paso de simulación no depende del tiempo que tarde guardar cada PNG; eso no configura los FPS ni el combate de la campaña normal. Los videos usan cámara editorial y no prueban victorias de campaña ni el encuadre de la cámara normal. La campaña no recibe esos fixtures al ejecutar normalmente. Las310 comprobaciones de campaña pertenecen a la entrega03 anterior; no se recuentan como una nueva ejecución funcional de04.

Fallos conservados: motion-native-01 llegó a12 comprobaciones y aplicaba el golpe letal durante la protección al daño; se cambió el ensayo para esperar esa protección real. motion-native-02 llegó a126 y una vista breve de la Matriarca no quedó capturada; ahora se esperan dos renders efectivos por ángulo. motion-native-03 llegó a13 y detectó un avance de un fotograma al pausar una caída: se corrigió la condición para respetar Time.timeScale inmediatamente, además de deltaTime. motion-native-04 pasó208 comprobaciones y22 ataques, pero la revisión visual detectó aplastamiento al llegar al suelo: se añadieron los contornos de soporte. motion-native-05 llegó a132 y la captura síncrona saltó una ventana de ataque: el diagnóstico final graba con paso fijo de20Hz, sin ampliar ventanas de daño ni tocar el controlador de combate. También se endureció el control de recuperación por cada habilidad y el paso de fase de los jefes. Las ejecuciones fallidas no se cuentan como aprobadas y las compilaciones intermedias no son la versión final probada.

## Ver y probar

[Galería de diez videos](Gallery.html). Los MP4 contienen renders reales de Unity, conservan el espaciado del reloj de juego y se acompañan de Timeline.tsv por criatura con estado corporal, ataque y dirección. Los PNG originales y todos los resultados permanecen en Native/.

Build: [Edrath.exe](../../Builds/Windows/edrath-f11-archipelago-cumulative-20261208-04/Edrath.exe). Ver-Xalkora.cmd abre la revisión jugable aislada; el ejecutable normal utiliza la campaña habitual y sus requisitos de acceso.

## Archivos y límites

XalkoraCreatureMotion.cs añade la articulación sin escribir el transform del actor, la navegación o relojes de daño. XalkoraCast.cs la conecta al crear cada enemigo; su parámetro opcional de cámara solo se usa en diagnóstico. JungleCreature.shader añade el tinte por renderer para los ecos. XalkoraMotionReview.cs y XalkoraMovementBuild.cs son herramientas de verificación/compilación. Respaldos concretos: Before/; fuentes/versiones: SourceSnapshot*.json; registro de arte: ArtDirection/assets.jsonl.

Skills aplicadas: unity-animation, unity-debug, unity-cli y art-asset-registry, con adaptación al Billboard/motor3D existente y ejecutores batch locales. Imagegen se consultó como alternativa, pero no se generaron imágenes nuevas. FFmpeg/ffprobe ya instalados codifican los renders. Sin Tripo, créditos externos, paquetes nuevos, Git o F12.

Pendiente: valoración humana de naturalidad, anatomía, apoyos, textura al deformarse y transición al cadáver; revisión con cámara normal y dificultad/duración del conjunto. La prueba no certifica deslizamiento cero de cada píxel del pie ni aceptación artística. El icono faltante armor.nivoria del informe anterior sigue fuera de este alcance.
`;
fs.writeFileSync(base+'/Report.md',report+'\nNota de ensayo: motion-native-06 completó nueve criaturas y llegó a203 comprobaciones; el límite real de8s agotó la espera del siguiente ataque de la Madre durante la captura offline. Se amplió únicamente ese límite del diagnóstico a60s; no se modificó ninguna recuperación del combate.\n');fs.writeFileSync(base+'/Progress.md',`# Movimientos de Xal’Kora\n\nVerificación técnica completada: ${r.checks} comprobaciones, ${r.attacks} ataques, cero errores. [Informe](Report.md) · [Videos](Gallery.html). Arte humano pendiente; F11 abierta.\n`);
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',raw=fs.readFileSync(statePath,'utf8'),state=JSON.parse(raw);state.phase11MovementPolish20261208={authority:'User: improve all the listed movements',dateLocal:'2026-12-08',updatedUtc:new Date().toISOString(),phase:11,phaseClosed:false,humanArtApproved:false,status:'Continuous anatomical motion integrated and native diagnostic passed; human movement/art acceptance pending',report:base+'/Report.md',gallery:base+'/Gallery.html',build:build.path,sourceSnapshot:base+'/SourceSnapshot.json',backup:base+'/Before',tests:{edit:15,profilePlay:2,native:r.checks,actualAttacks:r.attacks,frames:r.frames,runtimeErrors:r.errors},pending:['Human movement/art acceptance','Normal camera and wider combat balance review'],scope:'F11 only; no Git, F10 or F12 changes. No new drawn frames or paid generation.'};if(fs.readFileSync(statePath,'utf8')!==raw)throw Error('Concurrent state update');fs.writeFileSync(statePath,JSON.stringify(state,null,2)+'\n');
fs.appendFileSync('Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',`\n\n## 8 diciembre2026 — movimientos de Xal’Kora\nSkills unity-animation, unity-debug, unity-cli y art-asset-registry aplicadas al Billboard existente. Articulación continua de diez criaturas sobre once hojas preservadas; sin nuevas imágenes, Tripo o paquetes. Edit15/15, Play2/2; native ${r.checks} comprobaciones, ${r.attacks} ataques reales,0 errores, diez videos. Diagnóstico con actores/cámara editorial y daño de fixture; no victorias de campaña ni aprobación humana. Fallos01/02 conservados. Informe: ${base}/Report.md. Sin Git ni F12.\n`);
fs.appendFileSync('Docs/Phase11/Progress.md',`\n\n## Movimientos — 8 diciembre2026\nDiez criaturas con articulación continua, recuperación y caída: ${r.checks} comprobaciones actuales y cero errores. [Informe](../../${base}/Report.md) · [Videos](../../${base}/Gallery.html). Build04. La verificación310 de campaña corresponde a la build03 anterior; no se presenta como repetida en04. F11 abierta y aceptación humana pendiente.\n`);
console.log(JSON.stringify({report:base+'/Report.md',checks:r.checks,attacks:r.attacks,videos:videos.length}));
