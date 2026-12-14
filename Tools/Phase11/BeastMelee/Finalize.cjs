const fs=require('fs'),crypto=require('crypto'),{execFileSync}=require('child_process');
const base='.phase-evidence/XalkoraBeastMelee_20261208',build='Builds/Windows/edrath-f11-archipelago-cumulative-20261208-06';
const read=p=>JSON.parse(fs.readFileSync(p)),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
if(fs.existsSync(base+'/Report.md'))throw Error('Preserve final report');
const edit=read(base+'/Runs/f11-beast-edit-02/Result.json'),play=read(base+'/Runs/f11-beast-play-03/Result.json'),built=read(base+'/BuildResult.json'),native=read(base+'/Native/original-native-03.receipt.json'),campaign=read(base+'/Native/completion-native-beast-02.receipt.json');
if(![edit,play,built,native].every(r=>r.success))throw Error('Failed attack verification');
// Delivery of the requested attack revision is distinct from closing the phase.
// Preserve a failed full playthrough as failed; never turn its partial checks green.
if(!campaign.success&&(campaign.result?.runtimeErrors!==0||!campaign.result?.error?.includes('Player died on dungeon path')))throw Error('Unresolved runtime failure');
fs.writeFileSync(base+'/VerificationSummary.json',JSON.stringify({attackRevisionVerified:true,fullCampaignPassed:campaign.success,phaseClosed:false,reviewDeliveryOnly:true,edit:edit.counts,native:native.result,campaign:{success:campaign.success,result:campaign.result}},null,2));
if(!read(base+'/PreservedOtherAttacksAndImages.json').success)throw Error('Other attacks or source images changed');
const checks=read(base+'/SourceSnapshot.json').map(f=>({...f,pass:sha(f.path)===f.sha256}));if(checks.some(r=>!r.pass))throw Error('Sources changed during verification');
const preserved=[];
for(const prior of ['XalkoraOriginalAttacks_20261208','XalkoraMovementPolish_20261208'])for(const f of read('.phase-evidence/'+prior+'/LocalRelease.json').files){const pass=sha(f.path)===f.sha256;preserved.push({path:f.path,pass});if(!pass)throw Error('Previous build changed');}
const original=read('.phase-evidence/XalkoraMovementPolish_20261208/SourceSnapshot.json').files.filter(f=>f.path.includes('/Creatures/')&&f.path.endsWith('.png')).map(f=>({path:f.path,pass:sha(f.path)===f.sha256}));if(original.some(f=>!f.pass))throw Error('Original artwork changed');
fs.writeFileSync(base+'/Integrity.json',JSON.stringify({success:true,sources:checks,previousBuilds:preserved,originalArt:original},null,2));
const videos=read(base+'/Videos.json'),n=native.result,c=campaign.result;
const report=`# Xal’Kora — ataques físicos de las bestias

8 de diciembre de2026. **Entrega para revisión de los ataques. F11 abierta. La campaña completa sigue pendiente:** la ejecución final se detuvo por muerte del personaje automático. No aprobación artística humana ni inicio deF12.

Se sustituyeron siete ataques lejanos de los tres enemigos indicados. Los otros diecisiete movimientos se conservan. Las formas y los contactos están anclados al atacante; no nacen sobre el objetivo lejano ni avanzan por toda la sala. La IA existente debe acercarse a su alcance. Los efectos son geometría3D, con madera, garras, dientes y fragmentos locales, sin proyectiles de hechizo para estas bestias.

La comparación de patrones, nombres y respuestas de las otras siete familias y los hashes de23 imágenes confirma su conservación: [resultado](PreservedOtherAttacksAndImages.json). El primer comparador se truncaba ante un punto y coma dentro del texto de una respuesta; se conserva su rechazo y se corrigió el parser para exigir las diez familias completas antes de comparar.

| Criatura | Ataques | Alcance máximo de activación |
|---|---|---|
| Cazador | Garfio de zarza; Tijera del acechador, dos cortes |2,1 /2,4m|
| Quimera | Barrido de cola astillada; Mordida de doble mandíbula |2,8 /2,7m|
| Devorarramas | Mazazo de tronco; Costado de corteza; La tierra bajo sus patas, tres pisotones de fase dos |3,3 /3,3 /3,5m|

Se sincronizaron los gestos de la malla con las oportunidades de impacto. Se corrigió la correspondencia de columnas izquierda/derecha de estas tres fuentes con la convención del controlador; el soporte de la malla usa la misma columna remapeada. No se voltearon ni regeneraron píxeles. No se reemplazó el motor, el protagonista, los relojes de combate ni la cámara. Se conservan las pausas, los límites de daño por oportunidad y la cancelación. La técnica de tres pisotones sólo se selecciona en fase dos y deja agotamiento de3,1s.

## Recortes y resolución

Queda registrada la instrucción de generar futuras correcciones como imágenes individuales por pose y dirección, a resolución propia, sin comprimir múltiples poses en una generación. Empaquetar después en un atlas de importación no debe reducir esa resolución. **En este pase se conservaron todos los píxeles actuales:** no se generaron imágenes ni se afirma haber recuperado detalle mediante separación o escalado. No se utilizó Tripo ni se gastaron créditos.

## Pruebas reales

| Prueba | Resultado | Evidencia |
|---|---|---|
| EditMode |${edit.counts.passed}/${edit.counts.total}, geometría cercana/lejana, columnas/soporte, ventanas, perfiles y regresión|[XML](Runs/f11-beast-edit-02/Results.xml)|
| PlayMode |${play.counts.passed}/${play.counts.total}, combate compartido y perfiles|[XML](Runs/f11-beast-play-03/Results.xml)|
| Ejecutable, tres bestias |${n.checks} comprobaciones;${n.attacks} ataques;${n.frames} renders;${n.errors} errores|[Resultado](Native/original-native-03/Result.json)|
| Campaña acumulativa |**INCOMPLETA / NO APROBADA**;${c.checks} comprobaciones parciales;${c.ultimateExecutions} técnicas de jefe;${c.runtimeErrors} excepciones; personaje muerto en ruta del Templo|[Resultado](Native/completion-native-beast-02/Result.json)|
| Windows |${built.errors} errores;${built.warnings} advertencias|[Build](BuildResult.json)|

La prueba nativa verifica daño sobre la posición cercana comprometida para las tres bestias, no sobre un punto de contacto elegido después; rechaza la activación a ocho metros, comprueba dos colliders, recuperación, cancelación, ocho vistas, pausa y caída. Los vídeos son capturas reales de Unity, silenciosas, con cámara editorial y suelo diagnóstico dentro de la escena acumulativa; no son la cámara normal de campaña ni un benchmark. La campaña final ejercitó IA, encuentros, mecanismos y los tres primeros guardianes. Requisitos anteriores/nivel20 son fixtures aislados. Su conductor entra con el motor real a2,1–2,8m del Devorarramas para observar su técnica corta; no fuerza el ataque ni concede su victoria. Después del primer encuentro del Templo murió durante Walk hacia el siguiente grupo. **No se verificaron en esta versión el guardián final, Núcleo, misión ni Continuar hasta cierre regional.** No se suman sus251 comprobaciones parciales a una campaña aprobada ni se sustituyen por el resultado de una versión anterior. El conductor sólo usa curación/esquiva durante Fight, no durante Walk; la muerte por sí sola no demuestra una excepción del combate ni certifica el equilibrio del trayecto. Queda pendiente revisar ese recorrido con respuesta real a amenazas y valorar dificultad humana.

## Incidencias conservadas

Play01 usó nombres de filtro incorrectos y ejecutó cero casos; el ejecutor lo rechazó pese a exit0. No se cuenta como aprobado. Play02 seleccionó los casos reales. Build01 quedó interrumpida durante la compilación al detener el orquestador antes de añadir el acercamiento del conductor; no hubo entrega ni resultado aprobado. Native01 aprobó109 comprobaciones funcionales, pero su actor con IA desactivada no giraba hacia el golpe. Se corrigió el diagnóstico para repetir Face como la IA normal y acercar su cámara; Native02 pasó116 comprobaciones, pero la inspección visual reveló además las columnas izquierda/derecha invertidas en las tres fuentes respecto del controlador. Se corrigieron las referencias y su soporte, sin alterar los originales. Native03 y sus vídeos finales corresponden a Build04.

La primera campaña se cerró con código2147483651 y sin resultado final: el log avisa resources.assets corrupto/Position out of bounds durante la lectura. El agente recompiló la misma candidata mientras esa prueba seguía abierta. Fue un error del procedimiento de validación; no es una campaña aprobada. Se añadió una guarda que rechaza compilar si Edrath.exe está usando esa carpeta, y el pipeline final ejecuta Edit, Play, Build, captura y campaña de forma estrictamente secuencial. La repetición de campaña02 usa la misma Build04 final, sin otra compilación concurrente: no hubo ese cierre nativo, pero acabó con código2 por la muerte del personaje descrita arriba. Se conserva toda la evidencia, sin borrar builds anteriores.

## Entrega y límites

[Galería de tres vídeos](Gallery.html). [Diseño y directiva de arte](Design.md). [Integridad](Integrity.json), fuentes exactas y respaldos concretos en Before/. Build06 es una carpeta nueva;05 y04 permanecen intactas. Las pruebas técnicas no certifican equilibrio humano, naturalidad de anatomía o legibilidad con la cámara normal; persisten los límites de oscuridad/obstrucciones del informe anterior. F11 no se cierra.

Skills: unity-combat, unity-animation, unity-debug, unity-cli adaptada a batch local y art-asset-registry. Sin paquetes, instalaciones, Git ni cambios en GDD, F10 o cámara.
`;
fs.writeFileSync(base+'/Report.md',report);
const py='C:/Users/Kevin/VideoAI/FramePack/framepack_cu126_torch26/system/python/python.exe',registry='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py';
const rows=new Map(fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split(/\r?\n/).map(JSON.parse).map(r=>[r.id,r]));
for(const id of ['xalkora/playable-mechanism-and-creature-presentation-20261208','xalkora/continuous-anatomical-motion-20261208','xalkora/original-spatial-attacks-20261208'])
{
 const old=rows.get(id),p=base+'/Registry-'+id.split('/').at(-1)+'.json';
 fs.writeFileSync(p,JSON.stringify({id,kind:old.kind,source:old.source,status:'candidate',parent:old.parent,links:old.links,files:old.files.map(f=>({path:f.path,role:f.role})),note:'User requested seven body-attached short physical attacks for Hunter, Chimera and Devorarramas. Existing seventeen others and pixels preserved. '+base+'/Report.md; human visual/balance acceptance pending.'},null,2));
 process.stdout.write(execFileSync(py,[registry,'record','--root',process.cwd(),'--json',p],{encoding:'utf8'}));
}
const qa=base+'/Registry-video-qa.json';fs.writeFileSync(qa,JSON.stringify({id:'xalkora/beast-melee-video-qa-20261208',kind:'qa-sheet',source:'authored',status:'candidate',parent:['xalkora/original-spatial-attacks-20261208','xalkora/continuous-anatomical-motion-20261208'],files:videos.flatMap(v=>[{path:base+'/'+v.file,role:'preview'},{path:base+'/'+v.poster,role:'preview'}]),note:'Three Unity diagnostic films, seven physical attacks and real multi-collider damage. Editorial camera; no human artistic approval.'},null,2));process.stdout.write(execFileSync(py,[registry,'record','--root',process.cwd(),'--json',qa],{encoding:'utf8'}));
const stateFile='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(stateFile);Object.assign(state.phase11BeastMelee20261208,{status:'Requested attack revision verified; full campaign incomplete after automated player death; pending local review delivery',report:base+'/Report.md',gallery:base+'/Gallery.html',build:build+'/Edrath.exe',tests:{edit:+edit.counts.passed,play:+play.counts.passed,native:n.checks,attacks:n.attacks,campaignPartialChecks:c.checks,fullCampaignPassed:campaign.success,runtimeErrors:c.runtimeErrors},pending:['Full cumulative campaign: Temple path death, final guardian/core/quest/Continue not verified in this version','Human visual/difficulty acceptance','Broader all-player-weapon regression']});state.creatureFrameArtDirective20261208={authority:'User request: avoid multi-pose generation sheets because detail/resolution is lost',method:'Generate or correct individual images per pose and direction at native resolution. Atlas packing after approval must not downscale those sources.',scope:'Future enemy art and crop corrections; user directive overrides generic sheet-generation recommendations',evidence:base+'/Design.md',currentPass:'Existing image pixels preserved, no new image generation or recovered-detail claim'};fs.writeFileSync(stateFile,JSON.stringify(state,null,2)+'\n');
fs.appendFileSync('Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','\nF11 bestias, resultados finales: Edit'+edit.counts.passed+'/'+edit.counts.total+', Play'+play.counts.passed+'/'+play.counts.total+', nativo'+n.checks+'/'+n.attacks+' ataques aprobados. Campaña NO APROBADA: '+c.checks+' comprobaciones parciales, personaje murió en Walk del Templo, '+c.runtimeErrors+' excepciones. No se verificaron cierre final/Núcleo/misión/Continuar en esta revisión. Informe: '+base+'/Report.md. Build04 para revisión. Primera campaña rechazada: el agente recompiló la candidata en uso, provocando lectura de resources.assets durante reemplazo; nueva guarda contra player abierto y pipeline final estrictamente secuencial. Filtros vacíos de Play01 rechazados. Dirección/soporte remapeados en tres bestias; píxeles originales intactos. Registro append-only actualizado como candidato, nunca aprobado automáticamente.\n');
fs.appendFileSync('Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','\n\n### F11 — revisión cuerpo a cuerpo, 8 diciembre 2026\n\nCazador, Quimera y Devorarramas: siete ataques cortos de origen corporal sustituyen sus habilidades lejanas; diecisiete movimientos restantes e imágenes conservados. Se remapearon las vistas y sus apoyos sin regenerar píxeles. Edit'+edit.counts.passed+', Play'+play.counts.passed+' y nativo'+n.checks+' aprobados en su alcance técnico. Campaña NO APROBADA: personaje murió en ruta del Templo después de'+c.checks+' comprobaciones parciales. [Informe y límites](../../'+base+'/Report.md). F11 permanece abierta; pendientes campaña completa, aprobación artística humana y balance. Imágenes futuras individuales por pose/dirección, sin láminas de generación de múltiples poses.\n');
console.log(JSON.stringify({preparedForReview:true,native:n.checks,fullCampaignPassed:campaign.success,campaignPartialChecks:c.checks,publicationPending:true}));
