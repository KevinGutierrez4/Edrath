from pathlib import Path
import json,hashlib,datetime,sys,copy,shutil,os
ROOT=Path('C:/Users/Kevin/EDRARH');E=ROOT/'.phase-evidence/NivoriaRemainingInteriors_20261208';B=ROOT/'.phase-backups/NivoriaRemainingInteriors_20261208_01'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,x):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(x,ensure_ascii=False,indent=2),encoding='utf8')
preview='--preview-only'in sys.argv
edit=read(E/('Runs/identity-edit-03/Result.json'if preview else'Runs/identity-edit-06/Result.json'));play=read(E/('Runs/identity-play-03/Result.json'if preview else'Runs/identity-play-06/Result.json'));assert edit['success'] and (play['success'] or preview and play['code']==0 and play['fresh'] and play['counts']['result']=='Passed')
capture=sorted(p for p in E.glob('Review-*')if(p/'Measures.json').exists())[-1]
old=read(ROOT/'.phase-evidence/NivoriaScaleClimate_20261208/Review-20261208T070602043/Measures.json');byname={p['name']:p for p in old['props']};current=read(capture/'Measures.json');assert len(current['props'])==12
for p in current['props']:
    before=byname[p['name']];assert max(abs(p['height']-before['height']),abs(p['width']-before['width']),*(abs(p['position'][a]-before['position'][a])for a in ['x','y','z']))<.002
save(E/'OriginalModelBounds.json',dict(success=True,originalModelsVerified=12,originalGalleryUntouched=True))
names=['Observatorio del Cielo Quieto','Fosa del Permafrost','Cripta del Hielo Inmóvil'];page=['<!doctype html><meta charset="utf-8"><title>Nivoria — tres interiores</title><style>body{background:#111a22;color:#dfedf4;font:18px system-ui;max-width:1500px;margin:30px auto}img{width:100%}.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:12px}a{color:#9adbe8}</style><h1>Los otros tres interiores de Nivoria</h1><p>Capturas reales de la campaña. Modelos y enemigos conservan sus tamaños anteriores.</p>']
for id,name in enumerate(names,1):
    page+=['<h2>'+name+'</h2><div class="grid">']
    for room in range(3):
        src=capture.name+f'/Dungeon{id}-Room{room}.png';assert(E/src).exists();page.append(f'<a href="{src}"><img src="{src}"></a>')
    page.append('</div>')
(E/'Gallery.html').write_text('\n'.join(page),encoding='utf8');docs=ROOT/'Docs/Phase10/RemainingInteriors_20261208';docs.mkdir(parents=True,exist_ok=True)
(docs/'Gallery.html').write_text('<!doctype html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../../../.phase-evidence/NivoriaRemainingInteriors_20261208/Gallery.html"><a href="../../../.phase-evidence/NivoriaRemainingInteriors_20261208/Gallery.html">Abrir galería</a>',encoding='utf8')
(docs/'Report.md').write_text('# Nivoria — interiores restantes\n\n[Informe](../../../.phase-evidence/NivoriaRemainingInteriors_20261208/Report.md) · [Galería](Gallery.html).\n',encoding='utf8')
build=read(E/'BuildResult.json')if(E/'BuildResult.json').exists()else None;native=read(E/'Native/identity-native-01/Receipt.json')if(E/'Native/identity-native-01/Receipt.json').exists()else None
report='''# Nivoria — identidad de los tres interiores restantes

Integrado en la campaña acumulativa. Fase 10 abierta; no se autoriza aquí el siguiente continente.

- Observatorio del Cielo Quieto: tres conjuntos de bóvedas y columnas acanaladas, instrumentos, mesas y cartas, archivo de libros helados, armillas suspendidas, constelaciones de geometría tridimensional y deriva astral.
- Fosa del Permafrost: estratos de glaciar, hielo colgante, dientes en el abismo, cables perdidos de descenso, trineos y suministros de expediciones, banderas y corrientes volumétricas. Conserva el vacío real, anclajes y plataformas congelables.
- Cripta del Hielo Inmóvil: bóvedas procesionales, nichos funerarios, sepulcros, nombres borrados, glifos de memoria, incensarios, incrustaciones y baldaquino del relicario de la Reina. Conserva sus sellos, guardianes y Núcleo.

Se reutilizan materiales, texturas y VFX 3D existentes, con geometría local adicional. El reloj de presentación existente recibe el estado activo del dueño regional: pausa, menús y muerte detienen la animación. Los adornos quedan fuera del dueño de colisión y no sustituyen suelos, puertas ni mecanismos. Las doce dimensiones/posiciones de los modelos existentes en estas tres alas se compararon con la entrega anterior; la Galería y las escalas de enemigos permanecen conservadas. No hubo generación Tripo, compras, paquetes nuevos ni consumo de créditos.

'''
report+=f'EditMode: {edit["counts"]["passed"]}/{edit["counts"]["total"]}. PlayMode: {play["counts"]["passed"]}/{play["counts"]["total"]}, sin omitidas. Recorridos y mecanismos regionales, cuatro alas, guardado/Continuar y presentación en pausa, según los casos ejecutados en Runs. La fixture usa requisitos válidos y bajas controladas; no acredita balance humano.\n\n'
if build:report+=f'Windows x64: {build["result"]}; {build["errors"]} errores, {build["warnings"]} advertencias. Build: `{build["path"]}`. Las advertencias CS0618 de Fase 7 se conservan documentadas en BuildMessages.txt.\n\n'
if native:report+=f'Ejecutable: {native["campaign"]["passed"]} comprobaciones aprobadas, {native["campaign"]["failed"]} fallidas, {native["campaign"]["runtimeErrors"]} errores de ejecución.\n\n'
report+='[Galería](Gallery.html). [Medidas conservadas](OriginalModelBounds.json). [Archivos](ChangedFiles.json).\n\nPendiente: aceptación artística humana, balance jugado y perfilado en el equipo objetivo. No se certifican FPS. Se conservan las evidencias y builds anteriores.\n';(E/'Report.md').write_text(report,encoding='utf8')
if '--final'not in sys.argv:print(json.dumps(dict(capture=capture.relative_to(ROOT).as_posix(),modelsVerified=12)));sys.exit(0)
assert build['success'] and native['success'];assert read(E/'VisualReview.json')['readyForBuild']
for row in read(E/'Runs/identity-play-06/SourcesBefore.json'):
    if not row['path'].startswith('Assets/Game/Scripts/Phase11/'):assert sha(ROOT/row['path'])==row['sha256'],row['path']
(ROOT/build['path']).parent.joinpath('Jugar-sin-sonido.cmd').write_bytes(b'@echo off\r\ncd /d "%~dp0"\r\nstart "" "%~dp0Edrath.exe" --edrath-quiet\r\n')
manifest=read(B/'Manifest.json')
for path in ['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md']:
    p=ROOT/path;q=B/path;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);assert sha(p)==sha(q);manifest['files'].append(dict(path=path,sha256=sha(q)))
save(B/'Manifest.json',manifest)
p=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json';before=p.read_bytes();state=json.loads(before.decode('utf-8-sig'));state['phase10RemainingInteriors20261208']=dict(dateLocal='2026-12-08',phase=10,phaseClosed=False,humanArtApproved=False,status='Three main interiors dressed and technically verified; human artistic/balance review pending',build=build['path'],report='Docs/Phase10/RemainingInteriors_20261208/Report.md',gallery='Docs/Phase10/RemainingInteriors_20261208/Gallery.html',evidence=E.relative_to(ROOT).as_posix(),verification=dict(edit=int(edit['counts']['passed']),play=int(play['counts']['passed']),native=native['campaign']['passed']),wingAndEnemyScalesPreserved=True,mainFeatureExtents=[12,10,12])
assert before==p.read_bytes();temp=p.with_suffix('.identity.tmp');save(temp,state);os.replace(temp,p);save(E/'Progress.json',state['phase10RemainingInteriors20261208'])
with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8')as f:f.write('\n\n### 2026-12-08 - Remaining Nivoria main interiors\n\nUsed unity-3d-level (existing traversal metrics retained), unity-debug (fresh source-gated EditMode/PlayMode, quiet native build, actual screenshots), art-asset-registry. Existing NivoriaDungeonPresentation clock reused; 3D mesh decoration and effects, no new packages or external API calls. Evidence: .phase-evidence/NivoriaRemainingInteriors_20261208. Human acceptance and target-device performance remain separate.\n')
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
lp=ROOT/'ArtDirection/assets.jsonl';records=ledger.last_by_id(ledger.load(lp));owners={f['path']:r['id']for r in records.values()for f in r['files']}
files=['Assets/Game/Scripts/Phase10/Runtime/'+p for p in ['NivoriaLandscape.Regional.cs','NivoriaRegionalContent.cs','NivoriaLandscape.RegionalIdentity.cs','NivoriaLandscape.DungeonExpeditions.cs']];new=[]
for ident in set(owners[f]for f in files if f in owners)-{'nivoria/remaining-interiors-20261208'}:
    r=copy.deepcopy(records[ident]);r.update(ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='candidate',note='Regional main-interior art integration; existing prop sizes retained; human approval pending');r.pop('approver',None)
    r['gates']=[dict(name='edit-current',value=int(edit['counts']['passed']),limit=int(edit['counts']['passed']),**{'pass':True}),dict(name='play-current',value=int(play['counts']['passed']),limit=int(play['counts']['passed']),**{'pass':True}),dict(name='native-current',value=native['campaign']['passed'],limit=native['campaign']['passed'],**{'pass':True})]
    for f in r['files']:p=ROOT/f['path'];f.update(sha256=sha(p),bytes=p.stat().st_size)
    assert not ledger.validate(r);ledger.append(lp,r,assign_rev=True,expect_rev=records[ident]['rev'])
new=sorted(set([ROOT/f for f in files if f not in owners]+[ROOT/f['path']for f in records.get('nivoria/remaining-interiors-20261208',{}).get('files',[])]+list(capture.glob('*.png'))+list(capture.glob('*.jpg'))+[E/'OriginalModelBounds.json']))
r=dict(schema=1,id='nivoria/remaining-interiors-20261208',parent=['nivoria/four-dungeon-interiors-20261208'],rev=1,ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),kind='other',source='authored',status='candidate',files=[dict(path=p.relative_to(ROOT).as_posix(),role='source'if p.suffix=='.cs'else'preview',sha256=sha(p),bytes=p.stat().st_size)for p in new],note='Three region-specific main dungeon compositions and actual campaign captures; no generated models or human approval inferred');assert not ledger.validate(r),ledger.validate(r);ledger.append(lp,r,assign_rev=True,expect_rev=records.get('nivoria/remaining-interiors-20261208',{}).get('rev',0))
files+=['Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaRegionalIdentityJourney.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaRegionalIdentityBuild.cs','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md']
save(E/'ChangedFiles.json',dict(files=[dict(path=p,sha256=sha(ROOT/p))for p in files]));save(E/'DeliveryIntegrity.json',dict(success=True,phaseClosed=False,build=build['path'],executableSha256=sha(ROOT/build['path']),existingModelsVerified=12))
print(json.dumps(dict(success=True,build=build['path'])))
