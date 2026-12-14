from pathlib import Path
import json,hashlib,copy,sys,shutil,html
ROOT=Path('C:/Users/Kevin/EDRARH');WORK=ROOT/'.phase-work/NivoriaAtlasExpansion_20261207';REL='.phase-evidence/NivoriaEntranceScale_20261207';DOC=ROOT/REL
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,v):p.write_text(json.dumps(v,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
    edit=read(WORK/'Runs/atlas-expanded-edit-09/Result.json');play=read(WORK/'Runs/atlas-expanded-play-06/Result.json');build=read(WORK/'BuildResult.json');native=read(WORK/'Native/atlas-expanded-native-03/Receipt.json');assert all(r['success'] for r in [edit,play,build,native])
    sources=[r for r in read(WORK/'Runs/atlas-expanded-play-06/SourcesBefore.json') if not r['path'].startswith('Assets/Game/Scripts/Phase11/')];assert all(sha(ROOT/r['path'])==r['sha256'] for r in sources),'Relevant sources changed'
    backup=ROOT/'.phase-backups/NivoriaEntranceScale_20261207_01';originals=read(backup/'Manifest.json');assert all(sha(backup/r['path'])==r['sha256'] for r in originals)
    atlas='Assets/Game/Scripts/Runtime/Exploration/NivoriaAtlasLayout.cs';previous=read(ROOT/'.phase-evidence/NivoriaAtlasExpansion_20261207/ChangedFiles.json');expected=next(r['sha256'] for r in previous['files'] if r['path']==atlas);assert sha(ROOT/atlas)==expected,'Map layout changed'
    DOC.mkdir(parents=True,exist_ok=True);save(DOC/'Integrity.json',{'success':True,'originalBackupFiles':len(originals),'relevantSourcesVerified':len(sources),'atlasLayoutUnchanged':True,'exeSha256':sha(ROOT/build['path'])})
    for name in ['BuildResult.json','BuildMessages.txt','VisualReview.json']:shutil.copy2(WORK/name,DOC/name)
    folders={'After':sorted(p.parent for p in (WORK/'Evidence').glob('*/AtlasExpansion.json'))[-1],'Mountain':sorted(p.parent for p in (WORK/'Evidence').glob('Entrances-*/Entrances.json'))[-1]}
    images=[]
    for label,folder in folders.items():
        target=DOC/label;target.mkdir(exist_ok=True)
        names=['Entrance-'+str(i)+'.png' for i in range(4)] if label=='After' else ['Mountain-bridge.png','Mountain-summit.png']
        for name in names:
            p=target/name;shutil.copy2(folder/name,p);images.append(p)
    before=DOC/'Before';before.mkdir(exist_ok=True)
    for i in range(4):p=before/f'Entrance-{i}.png';shutil.copy2(ROOT/f'.phase-evidence/NivoriaAtlasExpansion_20261207/Images/Map/Entrance-{i}.png',p);images.append(p)
    native_photo=DOC/'Mountain'/'Ascent-entry-build.png';shutil.copy2(WORK/'Native/atlas-expanded-native-03/Campaign/Ascent-entry-bridge.png',native_photo);images.append(native_photo)
    names=['Galería de los Náufragos','Observatorio del Cielo Quieto','Fosa del Permafrost','Cripta del Hielo Inmóvil'];figures=''
    for i,name in enumerate(names):
        figures+='<h2>'+html.escape(name)+'</h2><div class="pair"><figure><img src="Before/Entrance-'+str(i)+'.png"><figcaption>Antes</figcaption></figure><figure><img src="After/Entrance-'+str(i)+'.png"><figcaption>Ahora · construcción ×1,30</figcaption></figure></div>'
    gallery='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Nivoria · escala y puentes corregidos</title><style>body{max-width:1500px;margin:25px auto;padding:0 20px;background:#111b25;color:#e1e8ef;font:17px/1.5 system-ui}h1,h2{color:#dfc58f}a{color:#9bdcfa}.pair{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,480px),1fr));gap:20px}figure{margin:0;background:#20333f;padding:10px}img{width:100%;height:auto}figcaption{padding:7px}</style><h1>Entradas ampliadas y acceso a Permafrost</h1><p>La ampliación del mapa anterior conservó la escala de las entradas. Ahora las cuatro construcciones son un 30 % mayores. El mapa y el protagonista conservan su escala. <a href="Report.md">Informe y pruebas</a></p>'+figures+'<h2>Puente del ascenso</h2><figure><img src="Mountain/Mountain-bridge.png"><figcaption>Entrada ensanchada con transición continua al puente existente.</figcaption></figure><p>Capturas reales de Unity; comparación con cámaras de diagnóstico equivalentes. Revisión artística humana pendiente. Fase 10 abierta.</p></html>'
    gallery=gallery.replace('</html>','<h2>Vista real del ejecutable</h2><figure><img src="Mountain/Ascent-entry-build.png"><figcaption>Acceso al ascenso en la build acumulativa nueva.</figcaption></figure></html>')
    (DOC/'Gallery.html').write_text(gallery,encoding='utf8')
    changed=[r['path'] for r in originals]+['Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.BridgeApproaches.cs'];save(DOC/'ChangedFiles.json',{'files':[{'path':p,'sha256':sha(ROOT/p)} for p in changed],'backup':'.phase-backups/NivoriaEntranceScale_20261207_01'})
    report=f'''# Nivoria — escala de entradas y acceso a puentes

7 de diciembre de 2026. **Integrado en la campaña acumulativa; Fase 10 abierta. Revisión visual humana pendiente.** [Galería antes/después](Gallery.html), [archivos](ChangedFiles.json), [integridad](Integrity.json), [build silenciosa](../../{Path(build['path']).parent.as_posix()}/Jugar-sin-sonido.cmd).

La ampliación anterior del terreno no redujo la escala de los modelos: mantuvo las construcciones y por contraste con el mapa ampliado y los fondos montañosos se percibían menores. Esta entrega aumenta uniformemente las cuatro composiciones exteriores **×1,30**: modelos, decoración y proxies de colisión mantienen la misma transformación. No se modifican los prefabs originales, el protagonista, la cámara, los interiores ni la distribución de 320 × 400 del mapa.

El puente exterior de Permafrost tiene ahora un tablero físico continuo de seis unidades de ancho, tablones visuales sin colisiones separadas, transición ensanchada de diez a seis unidades y plataforma de salida de seis a ocho. El acceso deja de ser un borde abrupto de tablones. Apoyos laterales, postes y faroles quedan fuera del paso central. El puente que inicia el ascenso conserva su recorrido y su modelo; recibe una entrada de piedra ensanchada con una transición suave hacia la pasarela de seis unidades. El descanso, la pausa, los espectros, el guardado y el acceso a la Fosa se conservan.

## Fallos iniciales y correcciones

La primera pasada obtuvo 76/76 EditMode y 6/7 PlayMode. La prueba de aproximaciones detecto que la escalera del Observatorio invadia el camino al ampliar desde el centro; se cambio el pivote de crecimiento al acceso fisico sin debilitar la prueba de colisiones. La repeticion edit-08 se detuvo antes de ejecutar pruebas por CS0136 en XalkoraMonumentalBackdrops.cs de la tarea paralela de Fase 11; no cuenta como aprobada ni se modifico ese archivo desde esta tarea. Los resultados siguientes corresponden a repeticiones nuevas.

## Resultados reales

- EditMode: **{edit['counts']['passed']}/{edit['counts']['total']}**, cero omitidas.
- PlayMode: **{play['counts']['passed']}/{play['counts']['total']}**, cero omitidas. Incluye escala uniforme de las cuatro entradas, colisión continua del puente, recorrido de las ocho rutas, servicios, atlas, ascenso/descenso, combate aéreo y guardado/Continuar. [Resultados](../../.phase-work/NivoriaAtlasExpansion_20261207/Runs/atlas-expanded-play-06/Result.json).
- Windows x64: **{build['result']}**, {build['errors']} errores, {build['warnings']} advertencias. [Resumen conservado](BuildResult.json), [mensajes](BuildMessages.txt).
- Ejecutable: **{native['campaign']['passed']} comprobaciones aprobadas**, {native['campaign']['failed']} fallidas, {native['campaign']['runtimeErrors']} errores de ejecución. {native['status']['passed']} comprobaciones de estados y {native['repertoire']['patterns']} patrones. [Recibo](../../.phase-work/NivoriaAtlasExpansion_20261207/Native/atlas-expanded-native-03/Receipt.json).

Los resultados anteriores no sustituyen estas pruebas. Partidas de pruebas aisladas; no se modifica la partida personal. Se preservan las builds anteriores y los informes de la ampliación. Sin nuevas generaciones de Tripo, paquetes, texturas o cambios al canon. Los registros históricos de arte conservan sus límites anteriores; solo se revalidan los archivos modificados de esta corrección.

## Cómo probar

Abrir la build silenciosa indicada arriba, continuar y viajar a Nivoria. Revisar las cuatro entradas manteniendo el mismo punto de vista del personaje. En Permafrost, cruzar el puente exterior por su plataforma ensanchada, interactuar con el acceso y recorrer la entrada del puente del ascenso. La galería permite comparar el tamaño anterior y el nuevo. Pendientes aceptación artística humana y perfilado GPU objetivo; no se cierra Fase 10.
'''
    (DOC/'Report.md').write_text(report,encoding='utf8')
    sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
    lp=ROOT/'ArtDirection/assets.jsonl';latest=ledger.last_by_id(ledger.load(lp));updates=[]
    for ident,old in latest.items():
        if not any(f['path'] in changed for f in old['files']):continue
        r=copy.deepcopy(old);r['status']='candidate';r['ts']=ledger.now_utc();r['note']='Entrance assemblies enlarged 30 percent and Permafrost bridge approaches corrected; human art review pending. '+REL+'/Report.md'
        for f in r['files']:
            if f['path'] in changed:f['sha256']=sha(ROOT/f['path']);f['bytes']=(ROOT/f['path']).stat().st_size
        assert not ledger.validate(r);ledger.append(lp,r,assign_rev=True,expect_rev=old['rev']);updates.append(ident)
    def record(ident,kind,files):
        r={'schema':1,'id':ident,'rev':1,'ts':ledger.now_utc(),'kind':kind,'status':'candidate','source':'authored','parent':['nivoria/atlas-expanded-layout-20261207-v001'],'files':[{'path':p,'role':role,'sha256':sha(ROOT/p),'bytes':(ROOT/p).stat().st_size} for p,role in files],'note':REL+'/Report.md; human visual acceptance pending'};assert not ledger.validate(r);ledger.append(lp,r,assign_rev=True,expect_rev=0)
    source=changed[-1];record('nivoria/bridge-approach-kit-20261207-v001','mesh',[(source,'source'),(source+'.meta','source')]);record('nivoria/entrance-scale-review-20261207-v001','qa-sheet',[(p.relative_to(ROOT).as_posix(),'preview') for p in images]+[(REL+'/Gallery.html','preview')])
    save(DOC/'Registry.json',{'updatedIds':updates,'newIds':['nivoria/bridge-approach-kit-20261207-v001','nivoria/entrance-scale-review-20261207-v001']})
    p=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json';state=read(p);state['phase10NivoriaEntranceScaleCorrection']={'dateLocal':'2026-12-07','authority':'Kevin: enlarge dungeon entrances and improve Permafrost bridge approaches','status':'Integrated and verified in current cumulative build; human visual review pending','phaseClosed':False,'humanArtApproved':False,'uniformEntranceScale':1.3,'mapLayoutUnchanged':True,'compilationVerified':True,'rebuildPending':False,'report':REL+'/Report.md','gallery':REL+'/Gallery.html','build':build['path'],'tests':{'edit':int(edit['counts']['passed']),'play':int(play['counts']['passed']),'native':native['campaign']['passed']},'backup':'.phase-backups/NivoriaEntranceScale_20261207_01'};temp=p.with_suffix('.entrance-scale.tmp');save(temp,state);temp.replace(p)
    with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as f:f.write('\n\n### 2026-12-07 — Nivoria entrance scale and bridge approaches\n\nunity-3d-level, unity-debug and art-asset-registry applied. Uniform entrance scale 1.30 including existing collision; flared approaches and continuous exterior bridge deck; map, actor, camera and interiors preserved. Actual tests/build/native and comparison captures: '+REL+'/Report.md. No new remote generation, dependency, Git or phase closure. Human art/GPU review pending.\n')
    save(DOC/'Delivery.json',{'success':True,'build':build['path'],'edit':int(edit['counts']['passed']),'play':int(play['counts']['passed']),'native':native['campaign']['passed'],'phaseClosed':False,'humanArtApproved':False});print(json.dumps(read(DOC/'Delivery.json')))
if __name__=='__main__':main()
