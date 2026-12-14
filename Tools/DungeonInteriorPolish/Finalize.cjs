const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),rel='Docs/Phase9/DungeonInteriors_20261203_01',dir=path.join(root,rel);
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
const write=(p,s)=>fs.writeFileSync(path.join(root,p),s);
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(path.join(p,e.name)):[path.join(p,e.name)]);
const applied=read(rel+'/Applied.json'),edit=read(rel+'/Runs/cinematic-dungeon-final-edit-01/Result.json'),play=read(rel+'/Runs/cinematic-dungeon-final-play-01/Result.json');
if(!applied.success||!edit.success||!play.success||+edit.counts.passed!==12||+play.counts.passed!==6)throw Error('Fresh required results not passed');
const before='before-20261203T235913602',after='final-20261204T145238900';
const names=['Raíces del Primer Lamento','Arboleda de los Susurros','Catacumbas del Polen Negro','Santuario de las Raíces'];
const reviewed=[];
let html='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Edrath — Interiores D1–D4</title><style>body{background:#101719;color:#e1ded2;font:17px system-ui;max-width:1400px;margin:auto;padding:24px}a{color:#b4d4bb}img{width:100%;height:auto}figure{margin:8px 0}.pair{display:grid;grid-template-columns:1fr 1fr;gap:12px}summary{padding:16px;cursor:pointer;background:#23302d}figcaption{font-size:14px} @media(max-width:800px){.pair{grid-template-columns:1fr}}</style><h1>Interiores de Veldrath</h1><p>4 diciembre 2026. Segundo pase integrado en D2–D4; D1 inspeccionada, sin modificar su escena. <a href="Report.md">Informe, pruebas y límites</a>.</p><p>Capturas reales de la cámara existente, 1280×720. Colocación diagnóstica en tres puntos: no representan por sí mismas un recorrido completo. 12/12 EditMode y 6/6 PlayMode. Sin aprobación artística humana.</p><p>Limitaciones visibles: repetición de raíces y mampostería, bordes negros del bosque, etiquetas de prototipo y espacios todavía poco ornamentados. Este pase no se presenta como arte definitivo.</p>';
for(let d=1;d<=4;d++){
 html+=`<h2>${d}. ${names[d-1]}</h2><div class="pair">`;
 for(const [folder,label] of [[before,'Antes'],[after,'Actual']]){const p=`Captures/${folder}/D${d}-S1-Y0.png`;if(!fs.existsSync(path.join(dir,p)))throw Error(p);html+=`<figure><a href="${p}"><img loading="lazy" src="${p}" alt="${label}: ${names[d-1]}"></a><figcaption>${label}, punto intermedio, yaw 0°</figcaption></figure>`;}
 html+='</div><details><summary>Nueve vistas actuales: tres puntos × tres orientaciones</summary>';
 const contact=`Captures/Final-D${d}-contact.png`;html+=`<a href="${contact}"><img loading="lazy" src="${contact}" alt="Contacto D${d}"></a>`;
 for(let s=0;s<3;s++)for(const y of [0,90,180]){const p=`Captures/${after}/D${d}-S${s}-Y${y}.png`;reviewed.push(p);html+=`<a href="${p}">Punto ${s}, yaw ${y}°</a> · `;}
 html+='</details>';
}
write(rel+'/Gallery.html',html+'</html>');
const table=applied.scenes.map((s,i)=>`| D${i+2} | ${s.authoredTriangles.toLocaleString('es-ES')} | ${s.reusedTriangles.toLocaleString('es-ES')} | ${(s.authoredTriangles+s.reusedTriangles).toLocaleString('es-ES')} | ${s.props} | ${s.collidersBefore} → ${s.collidersAfter} |`).join('\n');
write(rel+'/Report.md',`# Interiores D2–D4 y revisión D1

4 diciembre 2026, America/La_Paz. Fase 9 permanece abierta. Encargo: mejorar segunda, tercera y cuarta mazmorra e inspeccionar la primera. [Galería antes/actual](Gallery.html). Sin nueva build en esta tarea ni aprobación artística humana.

## Resultado integrado

- **D1, Raíces del Primer Lamento:** inspeccionadas entrada, zona intermedia y arena en tres orientaciones. Ya posee arquitectura cerrada, luces cálidas, raíces y suelo irregular; sigue siendo la referencia más elaborada. Su escena no fue guardada por el autor. Persisten sombras muy profundas y repetición de algunos módulos en las vistas revisadas. No se certifica una visita completa ni duración.
- **D2, Arboleda:** suelo continuo de tierra con fragmentos de piedra, bordes elevados, raíces curvas, helechos, siluetas vegetales, troncos y luces de dosel. Los senderos ocultos conservan su componente y control de visibilidad. Se revisó el primer pase demasiado pavimentado y se sustituyó por tierra.
- **D3, Catacumbas:** mampostería alta, bóvedas con nervaduras y cierres, pasos arqueados, nichos, rejillas y restos reutilizados. Iluminación local cálida con acentos fríos; se conservan polen, válvulas, refugios y jefe.
- **D4, Santuario:** columnatas, arcos, bóveda, losas e incrustaciones ceremoniales, altar, braseros y raíces arquitectónicas. Las marcas de los sellos continúan visibles. Barreras de raíces con malla curva siguen el mismo objeto de estado del mecanismo original.

Se reutilizaron recursos locales. No se usó Tripo, generación remota, programas nuevos, paquetes ni créditos. Cámara, controles, motor, escenas de campaña y persistencia existentes conservados. Las escenas modificadas son VeldrathWhisperGrove, VeldrathBlackPollen y VeldrathSanctuary; se accede por el flujo acumulativo existente desde VeldrathReference. Los ejecutables previos no se consideran actualizados automáticamente.

## Referencias y decisiones

GDD v3 §§8–8.6 y checklist vigente: bosque de voces/Viuda, criptas de polen/ventilación y santuario de sellos/Ciervo. No se añadieron acontecimientos narrativos ni mecánicas. La [actualización ambiental oficial de Diablo IV](https://news.blizzard.com/en-us/article/23788294/diablo-iv-quarterly-updatemarch-2022) orientó la diferenciación mediante materiales, arquitectura, utilería y luz. El [material visual oficial de Hades](https://www.supergiantgames.com/games/hades/) sirvió de referencia para separar interés visual y espacio jugable: interpretación propia, sin copiar recursos, perspectiva o sistemas. [Auditoría y plan previos](Plan.md).

## Geometría y protección

| Escena | Triángulos nuevos | Triángulos reutilizados | Suma de fuentes | Props reutilizados | Colliders |
|---|---:|---:|---:|---:|---|
${table}

Son sumas de fuentes, no triángulos visibles por fotograma ni una medición de rendimiento. Presupuesto preventivo: 1,2 M por escena; máximo 220.000 vértices/150.000 triángulos por malla; máximo 180 bordes. Se agrupa por zona/material y no se agregan colliders decorativos. Luces locales sin sombras adicionales. Antes y después coinciden los hashes de colisión, navegación, descansos, cámaras y datos de componentes originales: [aplicación final](Applied.json). El [ejecutor nativo](Processes/interiors-apply-06/NativeResult.json) confirmó D1 y exterior sin cambios durante la operación, sin cambios de ajustes.

Respaldos originales concretos en Backup/Scenes; primera candidata válida en .phase-backups/DungeonInteriorCandidate01_20261203_01. Recursos nuevos en Assets/Game/Art/Phase9DungeonInteriors_v001. No se eliminan los renderers heredados: se conservan desactivados para recuperación. DungeonInteriorPresentation agrega únicamente arte hijo al objeto de barrera existente, conserva etiquetas y deja apertura/cierre al mecanismo original.

## Pruebas ejecutadas

| Ejecución final | Resultado | Evidencia |
|---|---|---|
| Autor nativo apply-06 | Salida 0, aplicación e invariantes correctas | [NativeResult](Processes/interiors-apply-06/NativeResult.json) |
| EditMode | **12/12**, salida CLI 0, sin omitidas | [Resultado](Runs/cinematic-dungeon-final-edit-01/Result.json), [XML](Runs/cinematic-dungeon-final-edit-01/results.xml) |
| PlayMode | **6/6**, salida CLI 0, sin omitidas | [Resultado](Runs/cinematic-dungeon-final-play-01/Result.json), [XML](Runs/cinematic-dungeon-final-play-01/results.xml) |
| Captura antes/actual | 36 imágenes por pase final, tres sitios × tres yaws × cuatro mazmorras | [Galería](Gallery.html) |

EditMode verifica presupuesto, mallas persistentes, materiales/shaders, límites de luces, navegación y colisiones; incluye regresión del ambiente D1. PlayMode ejecutó DungeonInteriorVisualJourney, RegionalGroveJourney, los dos casos RegionalBlackPollenJourney, SealsUseRealKeyboardFromEightApproachDirections y CanonicalFullJourneyUsesActualWeaponsAndAi. Cubren mecanismos, desplazamiento/control en sitios muestreados, armas/IA, pistas, polen/ventilación, sellos, descanso, persistencia y retorno.

Límites: la captura usa reubicaciones diagnósticas; los recorridos funcionales también usan ayudas entre situaciones. El caso canónico completo emplea el fixture histórico autorizado de vertical slice: no demuestra todos los prerrequisitos de la campaña regional completa. No se ejecutó RegionalSanctuaryMemoryJourney porque falta su partida histórica de referencia; no se inventó ni recreó esa evidencia. Sin nuevo ejecutable, perfilado de FPS/memoria, mando físico ni aprobación humana.

## Revisión visual real y pendientes

Se inspeccionaron las 36 vistas finales en cuatro hojas de contacto y se ampliaron las vistas intermedias de D2/D3/D4 y una vista lateral D2. Las bóvedas cierran el encuadre de D3/D4 y las pistas permanecen presentes. **Este pase aún no alcanza un acabado artístico definitivo:**

1. D2: vacíos negros visibles detrás de algunos bordes, raíces demasiado uniformes y suelo amplio con pocos hitos. Hace falta variar siluetas, cubrir uniones y enriquecer el sotobosque sin revelar los senderos ocultos.
2. D3: patrón de losas/muros repetido y utilería pequeña desde cámara; faltan composiciones funerarias más singulares y más contraste en puntos de interés.
3. D4: barreras curvas todavía parecen barrotes; faltan ramificaciones y variación orgánica. Ornamentación ceremonial y distinción de salas todavía moderadas.
4. Común: etiquetas grandes de prototipo, zonas oscuras con personaje poco separado del fondo, lectura a otras distancias y coste real de las fuentes reutilizadas pendientes de pulido/perfilado.

Estas observaciones no se convierten en aprobaciones por haber pasado pruebas técnicas. No se modifica la primera mazmorra ni se inicia otra fase para resolverlas en este encargo.

## Fallos, recuperación y almacenamiento

Se conservan intentos fallidos/interrumpidos: editor ocupado en varios arranques, carrera de Boot en el primer fixture (corregida esperando la escena real), símbolo de RestPoint con namespace equivocado (corregido), compilación antigua del fixture y guardas de recuperación. No se cuentan como resultados aprobados. La primera candidata correcta fue inspeccionada y sustituida por el segundo pase.

**Error propio del autor en apply-02:** un else quedó asociado al if interior de un bucle y multiplicó el perímetro, produciendo mallas desproporcionadas (7.006.708.824 bytes). Se interrumpió el proceso, se restauró D2 desde su respaldo original, se aislaron los archivos fuera de Assets y se corrigió con llaves explícitas y límites de geometría. Los applies posteriores rechazados por guardas tampoco cuentan como entregas.

La limpieza recursiva y luego una eliminación por inventario exacto fueron rechazadas por revisión automática con el único motivo «blocked by policy»; ninguna eliminación ocurrió. No se intentó evadir el rechazo. Archivos en .phase-backups/DungeonInteriorMalformed_20261203_01/Unshipped y copia parcial en InterruptedCandidate_01 de esta biblioteca; escena parcial diagnóstica también fuera de Assets. **Siguen ocupando espacio** pero no participan en el juego. [Inventario](MalformedGeneratedInventory.json), [bloqueo](CleanupBlocked.json). No confundirlos con el respaldo válido Candidate01.

## Herramientas y archivos

Skills utilizadas: unity-3d-level (modular-kit), unity-lighting (sombras), unity-cli, unity-debug y art-asset-registry (workflow/esquema). Unity CLI/Editor 6000.5.5f1 en segundo plano; C# de autor y pruebas; Node para ejecutores/documentación/hashes; Pillow para contactos diagnósticos, sin alterar las capturas fuente. Sin Git.

Código: DungeonInteriorPolishAuthor/Apply/Geometry bajo Assets/Tools/StudioMapIntegration/Editor; DungeonInteriorPresentation en Phase7/Runtime; DungeonInteriorPolishTests EditMode; DungeonInteriorVisualJourney PlayMode; ejecutores acotados bajo Tools/DungeonInteriorPolish y Tools/Verification/RunDungeonInteriorTests.cjs. El añadido temporal al puente histórico se retiró quirúrgicamente conservando otros cambios. [Manifest de archivos y evidencia](FinalManifest.json). Registro append-only ArtDirection/assets.jsonl: candidate01 unused y current candidate; ninguna aceptación artística.
`);
write(rel+'/Progress.md',`# Estado guardado — interiores de Veldrath\n\n4 diciembre 2026. Segundo pase D2/D3/D4 integrado; D1 inspeccionada y conservada. Autor final correcto; EditMode 12/12; PlayMode 6/6. Sin nueva build. [Informe](Report.md), [comparación](Gallery.html).\n\nPersisten pendientes artísticos explícitos: raíces uniformes/barrotes, huecos negros D2, repetición arquitectónica y decoración escasa en algunos encuadres. Sin aprobación humana ni cierre de fase. No se ejecutó el fixture histórico ausente de memoria del santuario. No repetir automáticamente apply: carpeta de arte y escenas ya existen. Respaldar antes de otra revisión.\n\nLimpieza de 7.006.708.824 bytes defectuosos bloqueada por revisión automática dos veces; siguen aislados fuera de Assets. No reintentar con otro método para evadirlo. [Detalles](CleanupBlocked.json).\n`);
const files=[...walk(path.join(root,'Assets/Game/Art/Phase9DungeonInteriors_v001')),...walk(path.join(root,'Assets/Tools/StudioMapIntegration/Editor')).filter(p=>path.basename(p).startsWith('DungeonInteriorPolish')),path.join(root,'Assets/Game/Scripts/Phase7/Runtime/DungeonInteriorPresentation.cs'),path.join(root,'Assets/Game/Scripts/Phase7/Tests/PlayMode/DungeonInteriorVisualJourney.cs'),path.join(root,'Assets/Tools/StudioMapIntegration/Tests/EditMode/DungeonInteriorPolishTests.cs'),...applied.scenes.map(s=>path.join(root,s.path)),...reviewed.map(p=>path.join(dir,p))];
const manifest=files.map(p=>{const r=path.relative(root,p).replaceAll('\\','/');return{path:r,bytes:fs.statSync(p).size,sha256:hash(r)}});
write(rel+'/FinalManifest.json',JSON.stringify({utc:new Date().toISOString(),phaseClosed:false,humanArtApproved:false,files:manifest},null,2));
const registry=read(rel+'/FinalRegistryInput.json');registry.gates.push({name:'play-tests',value:6,limit:6,pass:true});registry.note='Second visual iteration integrated. Final 12/12 EditMode, 6/6 PlayMode and 36 camera views inspected. Art limitations recorded in Report.md; candidate only, no human visual approval or new build.';write(rel+'/FinalRegistryInput.json',JSON.stringify(registry,null,2));
const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(statePath),entry=state.phase9DungeonInteriors20261203;
Object.assign(entry,{updatedUtc:new Date().toISOString(),status:'Second environment pass integrated and technically verified; artistic finishing remains pending',gallery:rel+'/Gallery.html',tests:{editPassed:12,playPassed:6},pending:['Human visual review','Artistic follow-up listed in Report.md: D2 voids and root repetition; D3/D4 detail and root silhouettes','Profiling and missing historical SanctuaryMemoryJourney fixture','Automatic review blocked cleanup of 7.006 GB malformed unshipped generation; quarantined outside Assets']});write(statePath,JSON.stringify(state,null,2)+'\n');
fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'),`\n\n## 2026-12-04 — Interiores D2–D4 y revisión D1\n\nMatriz, estado, maestro y GDD v3 consultados. Skills unity-3d-level (modular-kit), unity-lighting (sombras), unity-debug, unity-cli y art-asset-registry (workflow/esquema) aplicadas. Recursos locales reutilizados y mallas/materiales propios; sin paquetes, Tripo, servicios, créditos ni Git. D2/D3/D4 existentes integradas, D1/exterior sin cambios durante autoría. Autor apply-06 salida 0; 12/12 EditMode y 6/6 PlayMode finales, 36 vistas finales inspeccionadas. Sin build nueva. Limitaciones artísticas, fixture histórico ausente e intentos fallidos explícitos en [informe](../../Phase9/DungeonInteriors_20261203_01/Report.md). Error del autor multiplicó geometría: corregido y D2 restaurada antes del pase válido. 7.006 GB defectuosos aislados fuera de Assets; dos eliminaciones bloqueadas automáticamente, no borrados. Fase abierta y revisión humana pendiente.\n`);
fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ProgressHistory.jsonl'),JSON.stringify({utc:new Date().toISOString(),dateLocal:'2026-12-04',task:'D2-D4 interiors, D1 inspection',phase:9,closed:false,editPassed:12,playPassed:6,buildCreated:false,humanArtApproved:false,report:rel+'/Report.md',cleanupBlockedBytes:7006708824})+'\n');
const redactions=[];for(const base of ['Processes','Runs'])for(const p of walk(path.join(dir,base)).filter(p=>/Editor\.log$/.test(p))){let s=fs.readFileSync(p,'utf8');const fixed=s.replace(/(-(?:accessToken|licensingAccessToken|password|serial)\s+)(?:"[^"]*"|\S+)/gi,'$1[REDACTED]');if(s!==fixed){fs.writeFileSync(p,fixed);redactions.push(path.relative(dir,p));}}
write(rel+'/LogSanitization.json',JSON.stringify({utc:new Date().toISOString(),scope:'Only own Editor.log files; secret command-line values redacted, XML unchanged',redactedFiles:redactions},null,2));
let references=0;for(const m of html.matchAll(/(?:src|href)="([^"]+)"/g)){if(!fs.existsSync(path.join(dir,m[1])))throw Error('Broken gallery link: '+m[1]);references++;}
console.log(JSON.stringify({success:true,manifestFiles:manifest.length,inspectedFinalViews:reviewed.length,galleryReferences:references,edit:12,play:6,buildCreated:false,redactedLogs:redactions.length}));
