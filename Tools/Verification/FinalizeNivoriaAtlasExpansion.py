from pathlib import Path
import json,hashlib,copy,sys,shutil,html
ROOT=Path('C:/Users/Kevin/EDRARH');WORK=ROOT/'.phase-work/NivoriaAtlasExpansion_20261207';REL='.phase-evidence/NivoriaAtlasExpansion_20261207';DOC=ROOT/REL
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,v):p.write_text(json.dumps(v,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
    edit=read(WORK/'Runs/atlas-expanded-edit-06/Result.json');play=read(WORK/'Runs/atlas-expanded-play-04/Result.json');build=read(WORK/'BuildResult.json');native=read(WORK/'Native/atlas-expanded-native-02/Receipt.json')
    assert all(x['success'] for x in [edit,play,build,native]),'Real final verification required'
    sources=[r for r in read(WORK/'Runs/atlas-expanded-play-04/SourcesBefore.json') if not r['path'].startswith('Assets/Game/Scripts/Phase11/')]
    assert all(sha(ROOT/r['path'])==r['sha256'] for r in sources),'Relevant source changed after verification'
    protected=read(WORK/'Applied.json')['protectedSources'];assert all(sha(ROOT/r['path'])==r['sha256'] for r in protected),'Protected source changed'
    assert sha(ROOT/'ArtDirection/candidates/Phase8AtlasG2/nivoria-v001.png')=='2a322fe15cf6aeaa3d156673d947b87afa7a651112409dffdb2c8841efc33e4f'
    backup=ROOT/'.phase-backups/NivoriaAtlasExpansion_20261207_01';originals=read(backup/'Manifest.json')['rows']+read(backup/'JourneyChanges.json')['rows']
    assert all(sha(backup/r['path'])==r['before'] for r in originals)
    DOC.mkdir(parents=True,exist_ok=True)
    save(DOC/'Integrity.json',{'success':True,'relevantSources':len(sources),'originalBackupFilesVerified':len(originals),'protectedSources':protected,'approvedAtlasImageUnchanged':True,'exeSha256':sha(ROOT/build['path']),'phase11NotCertified':True})
    groups=[('Map',sorted(p.parent for p in (WORK/'Evidence').glob('*/AtlasExpansion.json'))[-1]),('Entrances',sorted(p.parent for p in (WORK/'Evidence').glob('Entrances-*/Entrances.json'))[-1]),('Settlement',sorted(p.parent for p in (WORK/'Evidence').glob('Settlement-*/Settlement.json'))[-1])]
    evidence=[]
    for group,folder in groups:
        destination=DOC/'Images'/group;destination.mkdir(parents=True,exist_ok=True)
        for p in folder.glob('*.png'):
            if group=='Entrances' and p.name=='Map-order.png':continue
            if group=='Map' and p.name=='Continent-before-route-survey.png':continue
            target=destination/p.name
            if target.exists():assert sha(target)==sha(p),'Preserve previous delivery image'
            else:shutil.copy2(p,target)
            evidence.append(target)
    atlas=next(r for r in read(ROOT/'Assets/Game/Resources/WorldAtlasG2.json')['regions'] if r['id']=='nivoria')
    positions=[{'name':s['name'],'id':s['id'],'uv':s['uv'],'localXZ':[round((s['uv']['x']-.5)*320,3),round(-16+s['uv']['y']*400,3)]} for s in atlas['sites']]
    save(DOC/'AtlasAlignment.json',{'success':True,'approvedAtlasSourceUnchanged':True,'width':320,'depth':400,'previousWidth':128,'previousDepth':280,'nominalAreaRatio':320*400/(128*280),'sites':positions,'physicalRoutesWalked':8})
    paths=[r['path'] for r in read(WORK/'PatchManifest.json')['rows']]+[r['path'] for r in read(backup/'JourneyChanges.json')['rows']]+['Assets/Game/Scripts/Phase10/Tests/EditMode/NivoriaAtlasLayoutTests.cs','Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaAtlasExpansionJourney.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaAtlasExpansionBuild.cs']
    paths=list(dict.fromkeys(paths));save(DOC/'ChangedFiles.json',{'files':[{'path':p,'sha256':sha(ROOT/p)} for p in paths],'backup':'.phase-backups/NivoriaAtlasExpansion_20261207_01','protected':[p['path'] for p in protected]})
    cards=[('Images/Map/Atlas-current-location.png','Atlas real: ubicación en Nivoria'),('Images/Map/Continent-overhead.png','Terreno jugable: vista cenital de diagnóstico, sin niebla'),('Images/Map/Entrance-0.png','D1 · Galería · suroeste'),('Images/Map/Entrance-1.png','D2 · Observatorio · noroeste'),('Images/Map/Entrance-2.png','D3 · Permafrost · este central'),('Images/Map/Entrance-3.png','D4 · Cripta · noreste'),('Images/Settlement/Town-overview.png','Ciudad y servicios conservados'),('Images/Settlement/Refuge-2.png','Asentamiento secundario y descanso'),('Images/Entrances/Mountain-summit.png','Ascenso del Permafrost conservado')]
    figures=''.join('<figure><a href="'+p+'"><img loading="lazy" src="'+p+'" alt="'+html.escape(title)+'"></a><figcaption>'+html.escape(title)+'</figcaption></figure>' for p,title in cards if (DOC/p).exists())
    gallery='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Nivoria · mapa ampliado y atlas</title><style>body{max-width:1600px;margin:25px auto;padding:0 20px;background:#111b25;color:#e0e8ed;font:17px/1.5 system-ui}h1{color:#dac18c}a{color:#91d6f2}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,520px),1fr));gap:20px}figure{margin:0;padding:10px;background:#20313e}img{width:100%;height:auto}figcaption{padding:8px}</style><h1>Nivoria · mapa ampliado conforme al atlas</h1><p>320 × 400 unidades jugables; límites anteriores 128 × 280. Las posiciones de mazmorras y asentamientos derivan del atlas G2 aprobado, que se conserva.</p><p>Galería al suroeste · Observatorio al noroeste · Permafrost al este · Cripta al noreste. Ocho rutas recorridas con el controlador real. <a href="Report.md">Informe y pruebas</a> · <a href="AtlasAlignment.json">Posiciones verificadas</a></p><div class="grid">'+figures+'</div><p>Capturas reales de Unity. La vista cenital es una cámara auxiliar de diagnóstico sin niebla; no modifica la cámara del juego. Sin sonido ni reproducción automática. Revisión artística humana pendiente; Fase 10 abierta.</p></html>'
    (DOC/'Gallery.html').write_text(gallery,encoding='utf8')
    runs=[]
    for p in sorted((WORK/'Runs').glob('*/Result.json')):
        r=read(p);c=r.get('counts');count=f"{c['passed']}/{c['total']}; fallidas {c['failed']}, omitidas {c['skipped']}" if c else ('Compilación; no es una suite de pruebas' if r['mode']=='build' else 'Sin XML fresco; no se cuentan pruebas aprobadas')
        runs.append(f"| [{r['id']}](../../.phase-work/NivoriaAtlasExpansion_20261207/Runs/{r['id']}/Result.json) | {count} | {'Correcto' if r['success'] else 'Fallido / rechazado'} |")
    table='\n'.join('| '+p['name']+' | '+str(p['localXZ'])+' |' for p in positions)
    report=f'''# Nivoria — ampliación y alineación con el atlas aprobado

7 de diciembre de 2026. **Integrado y verificado en la campaña acumulativa; Fase 10 abierta. Aceptación artística humana pendiente.** [Galería](Gallery.html), [build silenciosa](../../{str(Path(build['path']).parent.as_posix())}/Jugar-sin-sonido.cmd), [archivos modificados](ChangedFiles.json), [integridad](Integrity.json).

## Resultado

El escenario físico conservaba dos cruces simétricos que no coincidían con el atlas del juego: Observatorio al este y Permafrost al oeste. Ahora las cuatro entradas y los dos asentamientos derivan de las coordenadas de WorldAtlasG2.json, sin modificar ese recurso aprobado ni su imagen original. La comprobación anterior que solo conservaba el orden del escenario queda superada por esta alineación real.

Límites nominales: **128 × 280 → 320 × 400 unidades del juego**, 3,57 veces la superficie rectangular nominal. La costa sigue el polígono aprobado y reduce la superficie terrestre respecto a ese rectángulo; no se afirma una superficie continental en kilómetros ni una recreación idéntica píxel a píxel de la ilustración.

| Lugar | Posición X,Z relativa a Nivoria |
|---|---|
{table}

## Implementación

- Terreno de malla, costa, límites y navegación ampliados. Caminos visuales y atlas comparten la misma red de rutas. Corredores transitables y zonas llanas alrededor de construcciones; detalles montañosos y glaciares fuera de los caminos.
- Edificios y protagonista conservan sus escalas. Se reutilizan las cuatro entradas y sus efectos 3D, la ciudad con siete casas y sus tres servicios, habitantes, decoración y todos los interiores/mecanismos/guardianes. El asentamiento secundario incorpora tres casas del kit existente.
- Permafrost queda al este, con puente de entrada sobre una grieta, fondo alpino, ascenso, espectros y acceso a la Fosa conservados. El recorrido interno sigue siendo un sector conectado por interacción; no se presenta como una única superficie continua de todo el continente.
- Cuatro braseros de camino dan calor sin crear checkpoints nuevos. Los descansos anteriores conservan sus IDs y ahora reaparecen en sus nuevas posiciones. Guardados previos restauran las anclas del mismo checkpoint; sin cambio de esquema ni borrado de progreso.
- El atlas se puede abrir en Nivoria; «Mi ubicación» y el marcador pertenecen a esa región. En interiores se muestra el acceso exterior. Descubrimiento, visitas y progreso regional se guardan desde hechos físicos. Mirar otro continente no lo descubre.
- Contrato compartido de ubicación regional para evitar dependencias circulares entre ensamblados. Se conserva el panel uGUI, los controles y los servicios existentes. La salida ya conectada a F11 se conserva en su ancla y tiene un ramal transitable.

No hay cambios al protagonista, armas, cámara/Cinemachine, GDD, paquetes o URP global. Árboles 2D conservados. **Cero nuevas generaciones de Tripo, texturas o paquetes.** Se actualizaron las revisiones de los recursos propios modificados; no se tocaron originales de terceros.

## Verificación realmente ejecutada

- EditMode final: **{edit['counts']['passed']}/{edit['counts']['total']}**, cero omitidas.
- PlayMode final: **{play['counts']['passed']}/{play['counts']['total']}**, cero omitidas. Recorrido de ocho rutas con el controlador real y control positivo que comprueba que una pared sí bloquea. Cuatro accesos, atlas/ubicación, descubrimiento, compra real, cursor, habitantes, pausa, ascenso y descenso, combate aéreo, caída, muerte/cancelación, guardado y Continuar. Incluye regresión del atlas previo de Veldrath.
- Windows x64: **{build['result']}**, **{build['errors']} errores y {build['warnings']} advertencias**. [Resumen real](../../.phase-work/NivoriaAtlasExpansion_20261207/BuildResult.json), [mensajes](../../.phase-work/NivoriaAtlasExpansion_20261207/BuildMessages.txt).
- Ejecutable: **{native['campaign']['passed']} comprobaciones de campaña aprobadas**, {native['campaign']['failed']} fallidas, {native['campaign']['runtimeErrors']} errores de ejecución. {native['status']['passed']} comprobaciones de estados y {native['repertoire']['patterns']} patrones de ataque. [Recibo nativo](../../.phase-work/NivoriaAtlasExpansion_20261207/Native/atlas-expanded-native-02/Receipt.json).

Acceso a Nivoria preparado mediante una partida de pruebas aislada, sin modificar la partida personal. Las rutas se recorrieron por movimiento físico; entrar a cada mazmorra y restaurar Continuar usa el flujo real de campaña. No se confunden las comprobaciones automatizadas con una partida humana completa ni con una certificación de FPS.

## Fallos iniciales y correcciones

La primera importación encontró un parámetro de rotación ausente al orientar una casa; se corrigió. La primera prueba jugable pasó 1/4 y falló 3/4: una estaca de un ramal invadía otro camino, el acceso diagonal a la grieta no seguía el puente y un conteo de prueba esperaba tres efectos aunque ahora había siete fuegos. Se retiraron del corredor las estacas conflictivas mediante distancia a toda la red; la llegada al puente quedó recta y las salidas de refugios respetan sus aperturas. Se actualizó solo el conteo que corresponde al contenido nuevo. Después pasaron 4/4.

La revisión visual posterior detectó bordes de grieta dentados y caminos poco contrastados: el corte se alineó por celdas y se reforzó la nieve compactada. La importación de ese ajuste encontró un nombre local repetido; se corrigió y se repitió la verificación final. Todos los intentos se conservan, incluidos los que no generaron XML. Las repeticiones no se suman como pruebas únicas.

La primera build compiló, pero su ejecución nativa quedó incompleta después de 169 comprobaciones aprobadas: RecordGeometryBudget buscaba el nombre estable anterior del objeto raíz. Se restableció `Nivoria_ConnectedLandscape_v002`, conservando ese contrato de integración. La build01 y Native/atlas-expanded-native-01 conservan el fallo; no se cuentan como una ejecución nativa aprobada. Se repitieron EditMode, PlayMode, compilación en la carpeta02 y regresión nativa completa. Los resúmenes BuildResult-01.json y BuildMessages-01.txt permanecen conservados.

| Ejecución | Resultado real | Estado |
|---|---|---|
'''+ '\n'.join(runs)+f'''

## Evidencia y límites

Los PNG seleccionados son renders reales del último recorrido. La captura cenital usa una cámara auxiliar y niebla desactivada solo durante esa captura; la cámara normal permanece intacta. El atlas conserva su representación cartográfica, con relieve y vegetación ilustrados: la equivalencia verificada es de lugares, costa y rutas, no una reproducción artística exacta del dibujo.

Las fuentes de Nivoria y sistemas compartidos coinciden con la última prueba. Los cambios concurrentes de Fase 11 se conservan y quedan fuera de esta certificación. No se cierra Fase 10 ni se certifica F11. Quedan revisión artística, balance humano del recorrido ampliado y perfilado GPU objetivo. Las advertencias previas de API obsoleta se conservan en los mensajes de compilación.

Limitación de texto heredada: al seleccionar una ciudad, su ficha todavía puede mostrar «Asentamiento sin visitar» aunque el marcador y el estado persistido ya indiquen descubrimiento físico. La ubicación, las rutas y los servicios funcionan; ese texto genérico necesita un ajuste posterior. Las fichas de mazmorras conectadas y «Mi ubicación» sí se actualizaron en esta entrega.

## Cómo probar

Ejecutar [Jugar-sin-sonido.cmd](../../{str(Path(build['path']).parent.as_posix())}/Jugar-sin-sonido.cmd), continuar la campaña y viajar normalmente a Nivoria. Pulsar **M** y **Mi ubicación**: debe centrar Nivoria. Buscar Galería al suroeste, Observatorio al noroeste, puente de Permafrost al este y Cripta al noreste. La Cripta mantiene sus requisitos de guardianes. Descansar en la ciudad o asentamiento, salir y usar Continuar; se conserva el mismo progreso. Builds anteriores conservadas.
'''
    (DOC/'Report.md').write_text(report,encoding='utf8')
    sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
    lp=ROOT/'ArtDirection/assets.jsonl';latest=ledger.last_by_id(ledger.load(lp));changed=set(paths);updated=[];historical=[]
    for ident,old in latest.items():
        if not any(f['path'] in changed for f in old['files']):continue
        record=copy.deepcopy(old);record['status']='candidate';record['ts']=ledger.now_utc();record['note']='Existing kit retained; Nivoria atlas-aligned expansion. New layout evidence '+REL+'/Gallery.html. Historical previews retained, not an approval of the new world.'
        for f in record['files']:
            target=ROOT/f['path']
            if f['path'] in changed:f['sha256']=sha(target);f['bytes']=target.stat().st_size
            elif not target.exists() or sha(target)!=f['sha256']:historical.append({'id':ident,'path':f['path'],'issue':'Pre-existing non-task historical file mismatch retained, not recertified'})
        assert not ledger.validate(record)
        if any(a.get('sha256')!=b.get('sha256') for a,b in zip(record['files'],old['files'])):ledger.append(lp,record,assign_rev=True,expect_rev=old['rev'])
        updated.append(ident)
    def record(ident,kind,files,parent):
        item={'schema':1,'id':ident,'rev':1,'ts':ledger.now_utc(),'kind':kind,'status':'candidate','source':'authored','parent':parent,'files':[{'path':p,'role':role,'sha256':sha(ROOT/p),'bytes':(ROOT/p).stat().st_size} for p,role in files],'note':'Atlas-aligned Nivoria; actual fresh verification, human art acceptance pending. '+REL+'/Report.md'}
        assert not ledger.validate(item);existing=ledger.last_by_id(ledger.load(lp)).get(ident)
        if existing:
            assert sorted((f['path'],f['sha256']) for f in existing['files'])==sorted((f['path'],f['sha256']) for f in item['files']),'Registered delivery differs from retry'
        else:ledger.append(lp,item,assign_rev=True,expect_rev=0)
    newmesh='nivoria/atlas-expanded-layout-20261207-v001';newqa='nivoria/atlas-expanded-review-20261207-v001'
    owned=[]
    for p in ['Assets/Game/Scripts/Runtime/Exploration/NivoriaAtlasLayout.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.Atlas.cs']:
        owned.append((p,'source'))
        if (ROOT/(p+'.meta')).exists():owned.append((p+'.meta','source'))
    record(newmesh,'mesh',owned,['nivoria/entrance-runtime-kit-20261207-v001','assets/game/scripts/phase10/runtime/nivorialandscape'])
    record(newqa,'qa-sheet',[(p.relative_to(ROOT).as_posix(),'preview') for p in evidence]+[(REL+'/Gallery.html','preview')],[newmesh])
    save(DOC/'Registry.json',{'updatedIds':updated,'newIds':[newmesh,newqa],'historicalNonTaskIssues':historical})
    statepath=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json';state=read(statepath)
    state['phase10NivoriaAtlasExpansion']={'dateLocal':'2026-12-07','authority':'Kevin: adapt physical Nivoria to the approved atlas and enlarge it; Nivoria/shared atlas files confirmed free','status':'Integrated and verified in current cumulative Windows build; human art/balance review pending','phaseClosed':False,'humanArtApproved':False,'compilationVerified':True,'rebuildPending':False,'dimensions':[320,400],'nominalAreaRatio':320*400/(128*280),'physicalRoutesWalked':8,'report':REL+'/Report.md','gallery':REL+'/Gallery.html','build':build['path'],'tests':{'edit':int(edit['counts']['passed']),'play':int(play['counts']['passed']),'native':native['campaign']['passed']},'approvedAtlasUnchanged':True,'backup':'.phase-backups/NivoriaAtlasExpansion_20261207_01','newTripoGenerations':0}
    state['phase10NivoriaAtlasExpansion']['pending']=['Human artistic acceptance and traversal balance','Target GPU profiling','Inherited generic city detail text in atlas still needs correction']
    if 'phase10NivoriaAtlasAlignmentReview' in state:state['phase10NivoriaAtlasAlignmentReview']['resolvedBy']='phase10NivoriaAtlasExpansion'
    if 'phase10NivoriaEntranceExpansion' in state:state['phase10NivoriaEntranceExpansion']['supersededBy']='phase10NivoriaAtlasExpansion';state['phase10NivoriaEntranceExpansion']['pendingRebuildResolvedBy']=build['path']
    temporary=statepath.with_suffix('.atlas-expanded.tmp');save(temporary,state);temporary.replace(statepath)
    with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as stream:stream.write('\n\nNivoria atlas expansion final: unity-3d-level, unity-debug, ui-ugui and art-asset-registry. Actual tests/build/native results and failures: '+REL+'/Report.md. Original approved atlas/GDD/campaign scene/packages/URP protected; no new generation, dependency, Git or phase closure. Human art/balance/GPU review pending.\n')
    save(DOC/'Delivery.json',{'success':True,'report':REL+'/Report.md','gallery':REL+'/Gallery.html','build':build['path'],'edit':int(edit['counts']['passed']),'play':int(play['counts']['passed']),'native':native['campaign']['passed'],'phaseClosed':False,'humanArtApproved':False})
    print(json.dumps(read(DOC/'Delivery.json')))
if __name__=='__main__':main()
