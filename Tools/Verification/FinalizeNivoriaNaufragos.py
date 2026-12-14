from pathlib import Path
import json,hashlib,shutil,sys,copy,html
R=Path('C:/Users/Kevin/EDRARH');W=R/'.phase-work/NivoriaAtlasExpansion_20261207';REL='.phase-evidence/NivoriaNaufragosInterior_20261207';D=R/REL
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,o):p.write_text(json.dumps(o,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
    cfg=read(W/'NaufragosDeliveryConfig.json');edit=read(W/'Runs'/cfg['edit']/'Result.json');play=read(W/'Runs'/cfg['play']/'Result.json');build=read(W/'BuildResult.json');native=read(W/'Native'/cfg['native']/'Receipt.json')
    if cfg.get('focused'):assert read(W/'Runs'/cfg['focused']/'Result.json')['success']
    assert all(s['success'] for s in [edit,play,build,native]);assert ('-'+cfg['suffix']+'/') in build['path']
    sources=[s for s in read(W/'Runs'/cfg['play']/'SourcesBefore.json') if not s['path'].startswith('Assets/Game/Scripts/Phase11/')];assert all(sha(R/s['path'])==s['sha256'] for s in sources)
    backup=R/'.phase-backups/NivoriaNaufragosInterior_20261207_01';originals=read(backup/'Manifest.json');assert all(sha(backup/s['path'])==s['sha256'] for s in originals)
    previous=read(R/'.phase-evidence/NivoriaBridgeBackdrop_20261207/ChangedFiles.json');assert all(sha(R/s['path'])==s['sha256'] for s in previous['files']),'Previous entrance/bridge correction changed'
    D.mkdir(exist_ok=False);save(D/'Integrity.json',{'success':True,'originalBackupFiles':len(originals),'sourcesVerified':len(sources),'previousEntranceCorrectionPreserved':True,'exeSha256':sha(R/build['path'])})
    evidence=sorted(p.parent for p in (W/'Evidence').glob('Naufragos-*/Naufragos.json'))[-1];assert read(evidence/'Naufragos.json')['success'];images=[]
    for name in ['01-Boarding.png','02-Melting.png','03-Flood.png','04-CaptainChamber.png']:
        p=D/name;shutil.copy2(evidence/name,p);images.append(p)
    for name,source in [('Before-game.png',W/'Native/atlas-expanded-native-04/Campaign/Gallery-entry.png'),('After-game.png',W/'Native'/cfg['native']/'Campaign/Gallery-entry.png')]:
        p=D/name;shutil.copy2(source,p);images.append(p)
    for name in ['BuildResult.json','BuildMessages.txt','VisualReview.json','NaufragosDeliveryConfig.json']:shutil.copy2(W/name,D/name)
    shutil.copy2(evidence/'Naufragos.json',D/'Journey.json');shutil.copy2(W/'Native'/cfg['native']/'Campaign/GeometryBudget.json',D/'GeometryBudget.json')
    changed=['Assets/Game/Scripts/Phase10/Runtime/NivoriaExpansion.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.NaufragosInterior.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaGalleryPresentation.cs','Assets/Game/Resources/Nivoria/NaufragosSurface.shader','Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaNaufragosJourney.cs','Tools/Verification/RunNivoriaAtlasExpansion.cjs','Assets/Game/Resources/Nivoria/NaufragosMist.shader'];save(D/'ChangedFiles.json',{'files':[{'path':p,'sha256':sha(R/p)} for p in changed+[p+'.meta' for p in changed if p not in [originals[0]['path'],originals[1]['path']] and (R/(p+'.meta')).exists()]],'backup':backup.relative_to(R).as_posix()})
    pair='<div class="pair"><figure><img src="Before-game.png"><figcaption>Build anterior · cámara del juego</figcaption></figure><figure><img src="After-game.png"><figcaption>Build nueva · cámara del juego</figcaption></figure></div>'
    figures=''
    for name,label in [('01-Boarding.png','Desembarco y estructura naval'),('02-Melting.png','Deshielo: vapor volumétrico controlado por el mecanismo'),('03-Flood.png','Agua, espuma y señal de inundación'),('04-CaptainChamber.png','Cámara del Capitán')]:figures+='<figure><img src="'+name+'"><figcaption>'+html.escape(label)+' · cámara de diagnóstico</figcaption></figure>'
    gallery='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Nivoria · interior de los Náufragos</title><style>body{max-width:1500px;margin:25px auto;padding:0 20px;background:#101a24;color:#e0e8ef;font:17px/1.5 system-ui}h1,h2{color:#dfc58f}a{color:#9bdcfa}.pair{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,480px),1fr));gap:18px}figure{margin:18px 0;background:#20333f;padding:10px}img{width:100%;height:auto}figcaption{padding:8px}</style><h1>Galería de los Náufragos · interior integrado</h1><p><a href="Report.md">Informe, pruebas y límites</a>. Capturas reales. Fase 10 abierta; aceptación artística humana pendiente.</p><h2>Antes y ahora</h2>'+pair+'<h2>Salas y mecanismos</h2>'+figures+'</html>'
    (D/'Gallery.html').write_text(gallery,encoding='utf8')
    history='\n'.join('- '+s for s in cfg['history']);before=read(W/'Native/atlas-expanded-native-04/Campaign/GeometryBudget.json');after=read(D/'GeometryBudget.json')
    report=f'''# Galería de los Náufragos — interior, recorrido y VFX

7 de diciembre de 2026. **Integrado en la campaña acumulativa. Fase 10 abierta; aceptación visual humana pendiente.** [Galería](Gallery.html), [archivos](ChangedFiles.json), [respaldo e integridad](Integrity.json), [build silenciosa](../../{Path(build['path']).parent.as_posix()}/Jugar-sin-sonido.cmd).

## Implementación

GDD v3, apartados 8.2 y 8.5: barcos atrapados en un glaciar; abrir rutas derritiendo hielo sin inundar las cámaras; Capitán Escarchado con anclas y oleadas. Se mantienen estos mecanismos, los tres sellos, los drenajes, los encuentros, la arena, recompensas y puntos de guardado. No se cambian el GDD, los controles ni el protagonista; no se inicia otra fase.

Se añade una bóveda glaciar continua con cierres, costillas y tracas navales, cuatro zonas separadas por mamparos con pasos amplios, plataformas laterales con rampas, cargamento, témpanos e instrumentos de nivel. Las cubiertas altas ofrecen un respiro real: la inundación solo daña cuando los pies están a la altura del agua, sin cambiar el daño base ni la acumulación de frío ambiental. La exploración conserva el depósito opcional y su decisión de suministros o calor. El retorno lateral elevado conecta la cámara del Capitán con el desembarco y se abre tras su derrota. Reutiliza el indicador persistente captainDefeated; no añade campos de guardado, tablas de recompensas ni una economía nueva.

El shader local crea vetas de hielo, profundidad visual, agua animada y espuma con un aviso ámbar durante la inundación peligrosa. El agua sigue siendo la superficie del mecanismo existente; no se simula un líquido físico independiente. Vapor, drenajes, bruma y cristales son geometría 3D con volumen, no sprites ni láminas de partículas. La presentación consume los estados reales del mecanismo; no escribe daño ni progreso. Sus relojes respetan pausa y muerte. Cuatro luces locales sin sombras adicionales refuerzan el contraste cálido/frío. No se modifican la cámara, los paquetes, el renderer ni ajustes globales de URP. Se reutilizan superficies y recursos locales; sin nuevas generaciones de Tripo ni consumo de créditos. El audio existente se conserva.

## Pruebas ejecutadas

- EditMode: **{edit['counts']['passed']}/{edit['counts']['total']}**, cero omitidas. [Recibo](../../.phase-work/NivoriaAtlasExpansion_20261207/Runs/{cfg['edit']}/Result.json).
- PlayMode: **{play['counts']['passed']}/{play['counts']['total']}**, cero omitidas. Incluye deshielo, cancelación por daño de inundación, vaciado, protección real en una cubierta elevada, recorrido de los tres mamparos, pausa de VFX, derrota controlada del Capitán, retorno con el controlador, guardado/Continuar y detención visual al morir con control positivo del reloj vivo; además de la regresión de entradas, ocho rutas, ascenso, asentamiento y atlas. El guardián se elimina en la fixture de ambiente para aislar la mecánica; los enemigos y las fases del jefe se ejercitan en la regresión del ejecutable. [Recibo](../../.phase-work/NivoriaAtlasExpansion_20261207/Runs/{cfg['play']}/Result.json), [viaje específico](Journey.json).
- Windows x64: **{build['result']}**, {build['errors']} errores y {build['warnings']} advertencias. [Build](BuildResult.json), [mensajes](BuildMessages.txt).
- Ejecutable acumulativo: **{native['campaign']['passed']} aprobaciones**, {native['campaign']['failed']} fallos y {native['campaign']['runtimeErrors']} errores de ejecución. {native['status']['passed']} comprobaciones de estados y {native['repertoire']['patterns']} patrones. Incluye los mecanismos originales, dos fases del Capitán, botín único, guardado, los cuatro accesos y mazmorras de Nivoria. [Recibo](../../.phase-work/NivoriaAtlasExpansion_20261207/Native/{cfg['native']}/Receipt.json).

Las partidas y capturas usan directorios aislados. No se modifica la partida personal. Se preservan las correcciones de escala, puente y fondos anteriores por SHA256. Las pruebas de Fase 11 y cambios concurrentes se registran separadamente y no quedan certificados por este trabajo.

## Intentos iniciales y repeticiones

{history}

Los recibos iniciales permanecen en .phase-work y no se suman a los resultados finales. La revisión visual técnica usa las capturas actuales, y no sustituye la aprobación artística humana.

## Coste medido y límites

| Métrica residente de Nivoria | Build anterior 04 | Build nueva {cfg['suffix']} |
|---|---:|---:|
| Triángulos instanciados | {before['instantiatedTriangles']} | {after['instantiatedTriangles']} |
| Vértices instanciados | {before['instantiatedVertices']} | {after['instantiatedVertices']} |
| Renderizadores activos en la muestra | {before['activeRenderers']} | {after['activeRenderers']} |
| Luces puntuales residentes | {before['pointLights']} | {after['pointLights']} |

[Medición completa](GeometryBudget.json). Incluye sectores inactivos; no representa triángulos visibles por fotograma ni mide FPS/GPU. Quedan aceptación artística, balance humano y perfilado del equipo objetivo. El acabado de Observatorio, Permafrost y Cripta no se declara completado con esta mejora de la Galería.

## Cómo probar

Abrir la nueva build, viajar a Nivoria y entrar a la Galería de los Náufragos. Recorrer el desembarco, cubiertas y bodegas; observar vapor al fundir y el agua al omitir drenajes. Abrirlos para recuperar una ruta segura. Derrotar al Capitán y recorrer la pasarela elevada de retorno a la izquierda. Descansar, volver al menú y continuar: el atajo debe seguir abierto. Las imágenes de las salas usan cámaras de diagnóstico; el par antes/después usa la cámara del juego.
'''
    (D/'Report.md').write_text(report,encoding='utf8')
    sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
    lp=R/'ArtDirection/assets.jsonl';latest=ledger.last_by_id(ledger.load(lp));updated=[]
    for ident,old in latest.items():
        if not any(f['path'] in changed for f in old['files']):continue
        entry=copy.deepcopy(old);entry['ts']=ledger.now_utc();entry['status']='candidate';entry['note']=REL+'/Report.md; gallery-specific art callback; human visual review pending'
        for f in entry['files']:
            if f['path'] in changed:f['sha256']=sha(R/f['path']);f['bytes']=(R/f['path']).stat().st_size
        assert not ledger.validate(entry);ledger.append(lp,entry,assign_rev=True,expect_rev=old['rev']);updated.append(ident)
    records=[('nivoria/naufragos-interior-20261207-v001','mesh',[(p,'source') for p in changed[1:3]]+[(p+'.meta','source') for p in changed[1:3]]),('nivoria/naufragos-surface-20261207-v001','other',[(changed[3],'source'),(changed[3]+'.meta','source'),(changed[6],'source'),(changed[6]+'.meta','source')]),('nivoria/naufragos-review-20261207-v001','qa-sheet',[(p.relative_to(R).as_posix(),'preview') for p in images]+[(REL+'/Gallery.html','preview')])]
    for ident,kind,files in records:
        entry={'schema':1,'id':ident,'rev':1,'ts':ledger.now_utc(),'kind':kind,'status':'candidate','source':'authored','parent':['nivoria/bridge-backdrop-models-20261207-v001'],'files':[{'path':p,'role':role,'sha256':sha(R/p),'bytes':(R/p).stat().st_size} for p,role in files],'note':REL+'/Report.md; human art review pending'};assert not ledger.validate(entry);ledger.append(lp,entry,assign_rev=True,expect_rev=0)
    save(D/'Registry.json',{'updatedIds':updated,'newIds':[r[0] for r in records]})
    p=R/'Docs/DevelopmentRoadmap/CurrentTaskState.json';state=read(p);state['phase10NivoriaNaufragosInterior']={'dateLocal':'2026-12-07','authority':'Kevin: implement proposed gallery interior; richer 3D VFX/shaders and decoration authorized','status':'Integrated and verified; human art and balance review pending','phaseClosed':False,'humanArtApproved':False,'compilationVerified':True,'report':REL+'/Report.md','gallery':REL+'/Gallery.html','build':build['path'],'tests':{'edit':int(edit['counts']['passed']),'play':int(play['counts']['passed']),'native':native['campaign']['passed']},'backup':backup.relative_to(R).as_posix(),'saveSchemaUnchanged':True,'dryDecksAvoidFloodDamage':True,'rooms':4,'returnUnlock':'existing captainDefeated flag'};tmp=p.with_suffix('.naufragos.tmp');save(tmp,state);tmp.replace(p)
    with (R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as f:f.write('\n\n### 2026-12-07 — Naufragos interior and 3D environmental effects\n\nunity-3d-level, unity-lighting, unity-debug and art-asset-registry applied: physical ramps/return, closed vault, localized realtime lighting, current captures, pause/death clock and SHA ledger. URP renderer/pipeline and camera unchanged; no new external resource generation. Evidence and initial failures: '+REL+'/Report.md. Human art/balance and target GPU profile pending; F10 remains open.\n')
    save(D/'Delivery.json',{'success':True,'build':build['path'],'edit':int(edit['counts']['passed']),'play':int(play['counts']['passed']),'native':native['campaign']['passed'],'phaseClosed':False,'humanArtApproved':False});print(json.dumps(read(D/'Delivery.json')))
if __name__=='__main__':main()
