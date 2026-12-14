"""Final delivery is written only from fresh real receipts; does not close a phase."""
from pathlib import Path
import json,hashlib,datetime,html,sys
ROOT=Path('C:/Users/Kevin/EDRARH');REL='Docs/Phase10/EntrancesImplementation_20261207';DOC=ROOT/REL
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def save(p,v):p.write_text(json.dumps(v,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    edit=read(DOC/'Runs/entrances-edit-10/Result.json');broad=read(DOC/'Runs/entrances-play-08/Result.json');final=read(DOC/'Runs/entrances-play-15/Result.json');build=read(DOC/'BuildResult.json');native=read(DOC/'Native/entrances-native-04/Receipt.json')
    assert all(x['success'] for x in [edit,broad,final,build,native]),'Unfinished/failed verification; no completion report'
    backup=ROOT/'.phase-backups/NivoriaEntrancesImplementation_20261207_01';manifest=read(backup/'Manifest.json');checks=[{'path':r['path'],'match':sha(backup/r['path'])==r['sha256']} for r in manifest['files']];assert all(r['match'] for r in checks)
    save(DOC/'BackupVerification.json',{'verified':True,'files':checks,'utc':datetime.datetime.now(datetime.timezone.utc).isoformat()})
    all_sources=read(DOC/'Runs/entrances-play-15/SourcesBefore.json');sources=[r for r in all_sources if not r['path'].startswith('Assets/Game/Scripts/Phase11/')];changed=[r['path'] for r in sources if sha(ROOT/r['path'])!=r['sha256']];assert not changed,changed
    external=[r['path'] for r in all_sources if r['path'].startswith('Assets/Game/Scripts/Phase11/') and sha(ROOT/r['path'])!=r['sha256']]
    save(DOC/'DeliverySourceVerification.json',{'matchesNivoriaAndSharedSources':True,'sourceCount':len(sources),'externalPhase11ChangesAfterPlaySnapshot':external,'phase11NotCertified':True,'includesFbxAndPng':True,'build':build['path'],'exeSha256':sha(ROOT/build['path'])})
    before=[{'path':r['path'],'changed':sha(ROOT/r['path'])!=r['sha256']} for r in manifest['files'] if (ROOT/r['path']).exists()]
    new_names=['NivoriaLandscape.EntranceArt.cs','NivoriaLandscape.EntranceModels.cs','NivoriaPermafrostAscent.cs','NivoriaAscentBackdrop.cs','NivoriaNativeVerification.Ascent.cs','NivoriaEntrancesBuild.cs','NivoriaEntranceModelsAuthor.cs','NivoriaBridgePoseAuthor.cs','NivoriaEntranceJourney.cs','NivoriaAscentRulesTests.cs']
    new_files=[p.relative_to(ROOT).as_posix() for p in (ROOT/'Assets/Game/Scripts/Phase10').rglob('*.cs') if p.name in new_names]
    resources=[p.relative_to(ROOT).as_posix() for p in (ROOT/'Assets/Game/Resources/Nivoria/Entrances').rglob('*') if p.is_file()]
    tools=[p.relative_to(ROOT).as_posix() for p in (ROOT/'Tools/Verification').glob('*Nivoria*') if p.is_file() and 'Settlement' not in p.name]
    save(DOC/'ChangeManifest.json',{'backedUpFilesCompared':before,'newScripts':new_files,'newResources':resources,'verificationTools':tools,'documentationFolder':REL,'noCameraPlayerWeaponPackageOrGlobalUrpChangesByThisTask':True,'scene':'Assets/Scenes/VeldrathReference.unity','note':'Runtime authoring uses the existing cumulative scene; no independent demo scene.'})
    evidence=sorted(p.parent for p in (DOC/'Evidence').glob('Campaign-*/Entrances.json') if p.stat().st_mtime>datetime.datetime.fromisoformat(final['startedUtc'].replace('Z','+00:00')).timestamp())[-1]
    cards=[('Naufragos-detail','Galería · casco congelado y cueva'),('Observatory-detail','Observatorio · torre, cúpula y esfera armilar'),('Crypt-detail','Cripta · mausoleo y relieves funerarios'),('Entrance-2','Permafrost · umbral del puente'),('Mountain-bridge','Puente de expedición dentro del ascenso'),('Mountain-aerial-combat','Espectros voladores en una plataforma de combate'),('Mountain-overview','Recorrido de subida y descansos'),('Mountain-summit','Grieta de la cumbre y descenso a la Fosa')]
    figures=''.join('<figure><a href="'+p.relative_to(DOC).as_posix()+'"><img loading="lazy" src="'+p.relative_to(DOC).as_posix()+'" alt="'+html.escape(c)+'"></a><figcaption>'+html.escape(c)+'</figcaption></figure>' for n,c in cards for p in [evidence/(n+'.png')] if p.exists())
    gallery='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Nivoria · entradas integradas</title><style>body{margin:30px auto;max-width:1450px;padding:0 20px;background:#111b24;color:#dce5ec;font:17px/1.55 system-ui}h1{color:#d7b37a}a{color:#8ed7ff}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(420px,1fr));gap:20px}figure{margin:0;background:#1d2b36;padding:10px}img{width:100%;height:auto}figcaption{padding:8px}small{color:#b2c0ca}</style><h1>Nivoria · cuatro entradas en la campaña</h1><p>7 de diciembre de 2026. Capturas reales de Unity; no confundir con los bocetos. Propuesta artística integrada, pendiente de aceptación humana.</p><p><a href="Report.md">Informe y pruebas</a> · <a href="NivoriaEntranceModels-Sheet-v001.png">Lámina de un único lote Tripo</a> · <a href="../NivoriaEntranceConcepts_20261207/NivoriaEntrances-Concept-v002.png">Concepto aprobado</a></p><div class="grid">'+figures+'</div><p>Permafrost: puente → ascenso con tres espectros → grieta de la cumbre → Fosa subterránea existente. Cámaras auxiliares de captura, sin cambios en la cámara de juego.</p><small>Sin reproducción de audio ni reproducción automática. Las capturas anteriores y los fallos se conservan en Evidence y Runs.</small></html>'
    (DOC/'Gallery.html').write_text(gallery,encoding='utf8')
    rows=[]
    for f in sorted((DOC/'Runs').glob('*/Result.json')):
        r=read(f);c=r.get('counts');out=(f"{c['passed']}/{c['total']}; fallidas {c['failed']}" if c else ('operación completada' if r['success'] else 'sin XML válido / no prueba aprobada'))
        rows.append(f"| [{r['id']}](Runs/{r['id']}/Result.json) | {out} | {'Correcto' if r['success'] else 'Falló / no ejecutada'} |")
    campaign=native['campaign'];passed=campaign['passed'];status=native['status'];repertoire=native['repertoire']
    report=f'''# Nivoria — cuatro entradas y ascenso del Permafrost

7 de diciembre de 2026, America/La_Paz. Implementación integrada en la campaña acumulativa. **Fase 10 permanece abierta. Aceptación artística y balance humano pendientes.** [Galería real](Gallery.html), [build Windows x64](../../../{build['path']}), [archivos modificados](ChangeManifest.json), [respaldo verificado](BackupVerification.json).

## Resultado jugable

- **Galería de los Náufragos:** casco tallado, mástil y velas congelados sobre una cueva glaciar; conserva drenajes, deshielo, capitán y regreso.
- **Observatorio del Cielo Quieto:** torre circular de piedra, cúpula, esfera armilar, ventanas y acceso con escalones transitables; conserva espejos y Astrónoma.
- **Cripta del Hielo Inmóvil:** fachada funeraria con profundidad, alas inclinadas, relieves y sello; conserva los mecanismos, combate y retorno de la mazmorra.
- **Fosa del Permafrost:** puente como umbral, recorrido de montaña con seis tramos y descansos anchos, tres espectros glaciares voladores existentes, cumbre a 20 m de altura y grieta que conecta con la Fosa subterránea original. Retorno por cumbre y puente, punto de descanso/guardado, recuperación de caída y persistencia de los enemigos derrotados.

Se reutilizan los controles, motor CharacterController, IA, navegación, ataques y servicios existentes. Los espectros flotan a alcance del combate y una prueba comprueba daño real con hacha. No se añadió una familia canónica ni controles de escalada. La geometría visual no tiene colisiones complejas: las rampas, muros y barandas conservan proxies independientes.

## Arte y coste real

Una lámina con los cuatro modelos y **una sola generación Tripo Studio HD v3.5 standard**, objetivo 160.000, salida **158.772 triángulos**. Barco66.416, Observatorio27.346, Puente36.406, Cripta28.604. Atlas PBR compartido 2048×2048, normal y metal/suavidad, importación nativa FBX y cuatro prefabs. Se conserva GLB original, FBX original, derivado y recibos. No se simplificaron UV o geometría después de hornear mapas.

Una conversión FBX del mismo modelo fue necesaria: este Blender no admite la extensión EXT_meshopt_compression del GLB. No hubo una segunda generación ni una compra de paquete. La generación utiliza créditos Studio; **el importe cobrado y el saldo no se expusieron en las herramientas usadas**. No se afirma que fuese gratis. Conexión MCP temporal usando OAuth existente, sin modificar perfiles, credenciales o configuración persistente.

La estimación de polígonos es provisional para estas cuatro piezas únicas, no un presupuesto de clase aprobado mediante comparación humana. Los conteos, UV, dimensiones, materiales y ausencia de colliders importados se comprobaron en [auditoría Unity](AuthorResult.json). Los modelos generados son una interpretación del boceto, no una reconstrucción idéntica. [Procedencia y estado Tripo](TripoStatus.json).

## Verificación ejecutada

- [EditMode final](Runs/entrances-edit-10/Result.json): **{edit['counts']['passed']}/{edit['counts']['total']}**.
- [Regresión PlayMode completa](Runs/entrances-play-08/Result.json): **{broad['counts']['passed']}/{broad['counts']['total']}**, antes de importar los modelos finales. Incluye cuatro armas, familias, estados, jefes, mecanismos, coordinación, servicios, guardado, frío y medidas de rendimiento existentes.
- [PlayMode posterior al arte final](Runs/entrances-play-15/Result.json): **{final['counts']['passed']}/{final['counts']['total']}**: accesos con control positivo de obstáculos, recorrido físico completo de subida/bajada y servicios del asentamiento.
- [Build](BuildResult.json): **{build['result']}**, {build['errors']} errores y {build['warnings']} advertencias del informe de compilación. Las advertencias previas de obsolescencia visibles en los logs del Editor no se presentan como inexistentes.
- [Ejecutable](Native/entrances-native-04/Receipt.json): **{passed} comprobaciones de campaña aprobadas**, {campaign['failed']} fallidas, {campaign['runtimeErrors']} errores de ejecución; validación de estados y repertorio adjunta en ese recibo. Ejecución real, silenciosa y con persistencia aislada de pruebas.

No se suman las repeticiones como casos únicos. La prueba de montaña recorre los tramos con el motor real: un bloqueo deliberado debe detenerlo antes de quitarlo, y luego sube y baja. Comprueba preparación de ataques, pausa, muerte/cancelación, golpe de hacha, acceso al mecanismo de congelación subterráneo, caída, guardado y Continuar sin revivir enemigos. Los antiguos recorridos regionales se adaptaron para cruzar las interacciones públicas del nuevo umbral; no se atribuye recorrido físico a sus teletransportes de fixture.

## Fallos conservados y correcciones

1. Primer EditMode interrumpido sin XML: no aprobado. Varias ejecuciones encontraron Unity ocupado por pruebas/builds F11: no se cuentan como pruebas ejecutadas. Se incorporó una cola que espera sin interrumpir otros procesos.
2. Primer PlayMode detectó bloqueo en el Observatorio y curvas de la montaña: escaleras fuera del cruce, barandas recortadas antes de descansos y transiciones planas a ambos lados de cada rampa.
3. El acceso a la Cripta estaba cruzado por sepulcros/braseros: se retiraron del eje de tránsito sin eliminar contenido.
4. Regresión amplia inicial29/30: el guardado añadió un único sobre vacío no visitado de Xalkora. Se corrigió el fixture para aceptar exclusivamente esa inicialización válida, manteniendo la igualdad del inventario, equipo y progreso. No se modificó producción F11.
5. Capturas con modelos mostraron fachadas hacia atrás aunque los tests funcionales pasaron: se corrigió la orientación180° en la unión visual y se repitieron pruebas/capturas. Las imágenes iniciales se conservan.
6. Se mejoraron normales del casco, sombras/derivadas del atlas y horizonte local de montaña. No se alteró cámara ni cielo/URP global. Los modelos del lote sustituyen la presentación básica conservando los proxies ya comprobados.
7. [Primer ejecutable](Native/entrances-native-01/Receipt.json):204 comprobaciones aprobadas,1 fallida y1 error registrado. El recorrido de acabado volvió a visitar la montaña e intentó guardar Ascent-entry-bridge.png por segunda vez. La protección de captura rechazó sobrescribirlo. Se separaron los prefijos de ambas visitas en el verificador y se repitieron EditMode/PlayMode. La build01 y toda su evidencia se conservaron; el intento02 no tiene resumen válido y no se cuenta como build aprobada. No se ocultó la excepción ni se contaron204 como una campaña aprobada.
8. entrances-edit-05 seleccionó cero pruebas por un namespace incorrecto: el ejecutor lo rechazó aunque Unity etiquetase el XML vacío como Passed. La corrección ejecutó49 casos reales. [Incidencias de herramientas](PipelineNotes.md).
9. Al sustituir el kit visible se habían ocultado sepulcros/braseros con colisiones y el telescopio. Se conservó su presentación y la profundidad oscura de la cueva. El recorrido final comprueba seis sepulcros con representación visible, incluso tras consolidar las mallas, y el telescopio del Observatorio.
10. La cubierta del modelo generado tenía inclinación y altura respecto al plano de colisión. Se midió la malla importada y se corrigió únicamente la pose rígida de su hijo visual al importar, sin remallar, modificar UV/texturas ni mover los colliders. [Medición y ajuste](BridgeFitResult.json). La irregularidad residual de los tablones requiere revisión visual humana.
11. entrances-play-11 se interrumpió sin XML y se repitió. entrances-play-13 ejecutó3/3 casos, pero el control global de fuentes detectó cambios concurrentes en siete archivos de Fase11. Se conservó el resultado rechazado y se delimitó explícitamente la estabilidad a Nivoria y sistemas compartidos; los cambios ajenos de Fase11 se siguen registrando, no se ocultan ni se certifican. El ejecutable final se prueba después de compilar esa instantánea. Esta entrega no constituye una auditoría de Fase11.

| Ejecución | Resultado real | Estado |
|---|---|---|
'''+ '\n'.join(rows)+f'''

## Cómo probar

Ejecutar `Builds/Windows/edrath-f10-entrances-cumulative-20261207-04/Jugar-sin-sonido.cmd` para probar sin audio. Desde Boot/menú, continuar la campaña acumulativa y viajar a Nivoria con su desbloqueo normal. Los cuatro cruces regionales llevan a las entradas existentes; usar la interacción configurada junto al indicador. En Permafrost, cruzar el puente, subir por las pasarelas, combatir los tres espectros y usar la grieta de la cumbre; regresar por el mismo itinerario. Guardar en el descanso y probar Continuar. Las pruebas usan un guardado aislado y no desbloquean ni alteran la partida personal.

Los prefabs están en `Assets/Game/Resources/Nivoria/Entrances/Models/`; el entorno se monta con los parciales de NivoriaLandscape y NivoriaPermafrostAscent dentro de `Assets/Scenes/VeldrathReference.unity`. No es necesario buscar una nueva escena de demostración.

## Límites y pendientes

Aceptación visual humana de las cuatro entradas y de la composición completa de la montaña; balance de la subida con equipo real; revisión en GPU/hardware objetivo. Los tests técnicos y capturas no certifican esos criterios. La regresión amplia precede al último cambio decorativo; la verificación posterior incluye los tres recorridos afectados y el ejecutable completo. El perfilado anterior de la región se conserva, pero no se presenta como una medición GPU del nuevo lote. No se cierra Fase10 ni se modifica el estado de otras fases.
'''
    (DOC/'Report.md').write_text(report,encoding='utf8')
    statepath=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json';state=read(statepath);state['phase10NivoriaEntrancesTask']={'dateLocal':'2026-12-07','status':'Four approved entrance concepts integrated, mountain ascent verified and cumulative Windows build tested; human art review pending','phase':10,'phaseClosed':False,'humanArtApproved':False,'report':REL+'/Report.md','gallery':REL+'/Gallery.html','build':build['path'],'backup':'.phase-backups/NivoriaEntrancesImplementation_20261207_01/Manifest.json','tests':{'edit':int(edit['counts']['passed']),'broadPlayBeforeHeroModels':int(broad['counts']['passed']),'finalAffectedPlay':int(final['counts']['passed']),'nativeCampaign':passed},'tripo':{'generationCalls':1,'exports':1,'triangles':158772,'creditsCharged':'not exposed'},'pending':['Human visual acceptance','Human encounter balance','Target GPU profiling'],'constraints':'Cumulative campaign, existing controls/player/camera/vendor/global URP preserved; no Git'};save(statepath,state)
    usage=ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'
    with usage.open('a',encoding='utf8') as stream:stream.write('' if 'Nivoria entrances implementation and Permafrost ascent' in usage.read_text(encoding='utf8') else '\n\n### 2026-12-07 — Nivoria entrances implementation and Permafrost ascent\n\nunity-3d-level (modular kit/collision proxies), unity-3d-models (import/decimate, asset classes/budgets), unity-game-ai, unity-navigation, unity-debug and unity-cli adapted to existing batch runners. imagegen built-in: shared surface atlas and one four-model source sheet. art-asset-registry: concept approval is reference-only; new runtime art candidate. plugin-management/openai-docs used for read-only service inspection; official Tripo temporary app-server connection used existing OAuth, one generation/one same-model FBX export, no configuration or credentials altered. No new package/tool dependency, no Git. Evidence '+REL+'/Report.md and Gallery.html. Real tests/build/native receipts retained, including failures; no human art acceptance or GPU budget certification inferred.\n')
    print(json.dumps({'report':REL+'/Report.md','gallery':REL+'/Gallery.html','nativePassed':passed,'backupFiles':len(checks),'sourceHashes':len(sources)}))
if __name__=='__main__':main()
