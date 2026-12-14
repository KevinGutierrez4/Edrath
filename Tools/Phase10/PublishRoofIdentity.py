from pathlib import Path
import json,hashlib,datetime,sys,copy,shutil,os
ROOT=Path('C:/Users/Kevin/EDRARH');E=ROOT/'.phase-evidence/NivoriaRoofIdentity_20261208';B=ROOT/'.phase-backups/NivoriaRoofIdentity_20261208_01'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,x):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(x,ensure_ascii=False,indent=2),encoding='utf8')
edit=read(E/'Runs/roof-edit-01/Result.json');play=read(E/'Runs/roof-play-01/Result.json');assert edit['success'] and play['success']
capture=sorted(p for p in E.glob('Review-*')if(p/'Measures.json').exists())[-1]
measures=read(capture/'Measures.json');assert len(measures['features'])==3 and len(measures['props'])==12
names=['Observatorio del Cielo Quieto','Fosa del Permafrost','Cripta del Hielo Inmóvil']
page=['<!doctype html><meta charset="utf-8"><title>Nivoria — tres techos diferentes</title><style>body{background:#101b23;color:#e0edf2;font:18px system-ui;max-width:1500px;margin:30px auto}.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:12px}img{width:100%}a{color:#9ed8ed}</style><h1>Tres arquitecturas de techo</h1><p>Cúpulas astrales, cubierta glacial fracturada y casetones funerarios. Capturas reales de la campaña; cámaras de evidencia sin modificar la cámara del juego.</p>']
for id,name in enumerate(names,1):
    page.append('<h2>'+name+'</h2><h3>Techos principales</h3><div class="grid">')
    for room in range(3):
        src=capture.name+f'/Roof{id}-Room{room}.png';assert(E/src).is_file();page.append(f'<a href="{src}"><img src="{src}"></a>')
    page.append('</div><h3>Vista normal de las salas</h3><div class="grid">')
    for room in range(3):
        src=capture.name+f'/Dungeon{id}-Room{room}.png';page.append(f'<a href="{src}"><img src="{src}"></a>')
    src=capture.name+f'/WingRoof{id}.png';page.append(f'</div><h3>Ala lateral</h3><a href="{src}"><img src="{src}"></a>')
(E/'Gallery.html').write_text('\n'.join(page),encoding='utf8');docs=ROOT/'Docs/Phase10/RoofIdentity_20261208';docs.mkdir(parents=True,exist_ok=True)
(docs/'Gallery.html').write_text('<!doctype html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../../../.phase-evidence/NivoriaRoofIdentity_20261208/Gallery.html"><a href="../../../.phase-evidence/NivoriaRoofIdentity_20261208/Gallery.html">Abrir techos de Nivoria</a>',encoding='utf8')
(docs/'Report.md').write_text('# Nivoria — techos diferenciados\n\n[Informe completo](../../../.phase-evidence/NivoriaRoofIdentity_20261208/Report.md) · [Galería](Gallery.html).\n',encoding='utf8')
build=read(E/'BuildResult.json')if(E/'BuildResult.json').exists()else None;native=read(E/'Native/roof-native-01/Receipt.json')if(E/'Native/roof-native-01/Receipt.json').exists()else None
report='''# Nivoria — techos con identidad regional

Se sustituye la bóveda continua y sus arcos repetidos en los tres interiores regionales, tanto en los recorridos principales como en las alas laterales. La Galería de los Náufragos conserva su cubierta naval.

- Observatorio: tres cúpulas circulares elevadas y nervaduras radiales de bronce; cada cámara lateral recibe su cúpula. Los paños entre cúpulas cierran la cubierta.
- Permafrost: malla irregular y facetada de hielo, variación diagonal de alturas, fracturas de compresión e hielo colgante. Desaparecen los arcos de mampostería repetidos del techo anterior.
- Cripta: techo alto de casetones con profundidad real, dinteles transversales, arquitrabes longitudinales y rosetas pétreas; deja de usar la misma forma semicircular del Observatorio.

Se conservan las huellas de los pilares anteriores, suelos, rutas, mecanismos, jefes y la decoración aprobada. Se mantienen las piezas ampliadas del planetario, cráneo y trono (12/10/12 m de dimensión máxima), la paleta ambiental y los tamaños de enemigos. Las cubiertas nuevas usan cierres laterales y testeros; las aberturas de las alas conservan espacio sobre sus puertas. Geometría de techo sin nuevos obstáculos de navegación. Materiales y texturas existentes, sin paquetes ni generaciones Tripo.

'''
report+=f'EditMode actual: {edit["counts"]["passed"]}/{edit["counts"]["total"]}; PlayMode actual: {play["counts"]["passed"]}/{play["counts"]["total"]}, sin omitidas. Se ejecutan recorridos regionales, mecanismos, cuatro alas y guardado/Continuar; la fixture visual comprueba los tres techos, modelos ampliados, pausa y muerte. Las capturas de evidencia no alteran cámaras del juego.\n\n'
if build:report+=f'Windows x64: {build["result"]}; {build["errors"]} errores, {build["warnings"]} advertencias. `{build["path"]}`. Detalle en BuildMessages.txt.\n\n'
if native:report+=f'Ejecutable: {native["campaign"]["passed"]} comprobaciones aprobadas, {native["campaign"]["failed"]} fallidas y {native["campaign"]["runtimeErrors"]} errores de ejecución.\n\n'
if native and 'Reduced additional punctual light shadows resolution' in (E/'Native/roof-native-01/Player.log').read_text(encoding='utf8',errors='replace'):report+='Aviso de ejecuci\u00f3n conservado: Unity reduce la resoluci\u00f3n de sombras puntuales para encajar 18 mapas en el atlas de 2048. No se modific\u00f3 la configuraci\u00f3n global de URP; queda pendiente de perfilado.\n\n'
report+='[Galería](Gallery.html) · [Archivos](ChangedFiles.json).\n\nFase 10 permanece abierta; decoración previa aceptada por el usuario, techos pendientes de aceptación artística. No se certifica rendimiento ni balance humano. Las fixtures de recorrido y bajas controladas no equivalen a completar una partida humana. Se preservan builds, informes y capturas anteriores.\n'
(E/'Report.md').write_text(report,encoding='utf8')
if '--final'not in sys.argv:print(json.dumps(dict(capture=capture.relative_to(ROOT).as_posix())));sys.exit(0)
assert build['success']and native['success']and read(E/'VisualReview.json')['readyForBuild']
for r in read(E/'Runs/roof-play-01/SourcesBefore.json'):
    if not r['path'].startswith('Assets/Game/Scripts/Phase11/'):assert sha(ROOT/r['path'])==r['sha256'],r['path']
(ROOT/build['path']).parent.joinpath('Jugar-sin-sonido.cmd').write_bytes(b'@echo off\r\ncd /d "%~dp0"\r\nstart "" "%~dp0Edrath.exe" --edrath-quiet\r\n')
manifest=read(B/'Manifest.json')
for path in ['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/Phase10/RemainingInteriors_20261208/Gallery.html','Docs/Phase10/RemainingInteriors_20261208/Report.md']:
    p=ROOT/path;q=B/path;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);assert sha(p)==sha(q);manifest['files'].append(dict(path=path,sha256=sha(q)))
save(B/'Manifest.json',manifest)
(ROOT/'Docs/Phase10/RemainingInteriors_20261208/Gallery.html').write_text('<!doctype html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../../../.phase-evidence/NivoriaRoofIdentity_20261208/Gallery.html"><a href="../../../.phase-evidence/NivoriaRoofIdentity_20261208/Gallery.html">Ver interiores con los techos actuales</a>',encoding='utf8')
(ROOT/'Docs/Phase10/RemainingInteriors_20261208/Report.md').write_text('# Nivoria - interiores y techos actuales\n\n[Informe vigente](../RoofIdentity_20261208/Report.md) - [Galería](Gallery.html). La evidencia anterior de decoración se conserva en .phase-evidence/NivoriaRemainingInteriors_20261208.\n',encoding='utf8')
p=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json';before=p.read_bytes();state=json.loads(before.decode('utf-8-sig'));task=dict(dateLocal='2026-12-08',phase=10,phaseClosed=False,humanDecorationAccepted=True,humanRoofArtApproved=False,status='Three distinct roof structures integrated and technically verified; roof art review pending',build=build['path'],report='Docs/Phase10/RoofIdentity_20261208/Report.md',gallery='Docs/Phase10/RoofIdentity_20261208/Gallery.html',evidence=E.relative_to(ROOT).as_posix(),verification=dict(edit=int(edit['counts']['passed']),play=int(play['counts']['passed']),native=native['campaign']['passed']))
state['phase10RoofIdentity20261208']=task
if 'phase10RemainingInteriors20261208'in state:
    state['phase10RemainingInteriors20261208'].update(status='Completed with subsequent roof differentiation; current build/report in phase10RoofIdentity20261208',build=build['path'],currentRoofTask='phase10RoofIdentity20261208');state['phase10RemainingInteriors20261208'].pop('blocker',None);state['phase10RemainingInteriors20261208']['historicalVerification']=state['phase10RemainingInteriors20261208'].get('verification');state['phase10RemainingInteriors20261208']['verification']=dict(task['verification'],sourceIntegrityPassed=True,currentCompilerSucceeded=True);state['phase10RemainingInteriors20261208']['next']=['Human roof visual acceptance','Human balance review']
assert p.read_bytes()==before;tmp=p.with_suffix('.roof.tmp');save(tmp,state);os.replace(tmp,p);save(E/'Progress.json',task)
with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8')as f:f.write('\n\n### 2026-12-08 - Nivoria roof differentiation\n\nApplied unity-3d-level (existing movement metrics, pillar footprints and routes retained), unity-debug (fresh source-hashed tests, quiet real captures/native build), art-asset-registry. Three authored roof profiles, main rooms and wings; existing materials reused. No generation credits, packages, global URP or camera changes. Evidence: .phase-evidence/NivoriaRoofIdentity_20261208. Human roof acceptance pending; technical passes do not close phase10.\n')
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
lp=ROOT/'ArtDirection/assets.jsonl';records=ledger.last_by_id(ledger.load(lp));owners={f['path']:r['id']for r in records.values()for f in r['files']}
files=['Assets/Game/Scripts/Phase10/Runtime/'+n for n in ['NivoriaLandscape.Finish.cs','NivoriaLandscape.Regional.cs','NivoriaLandscape.DungeonExpeditions.cs','NivoriaLandscape.RegionalRoofs.cs']]
for ident in set(owners[f]for f in files if f in owners):
    r=copy.deepcopy(records[ident]);r.update(ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='candidate',note='Roof geometry differentiated by region; existing approved decoration and feature scales retained; human roof approval pending');r.pop('approver',None)
    for f in r['files']:x=ROOT/f['path'];f.update(sha256=sha(x),bytes=x.stat().st_size)
    r['gates']=[dict(name='current-native',value=native['campaign']['passed'],limit=native['campaign']['passed'],**{'pass':True})];assert not ledger.validate(r);ledger.append(lp,r,assign_rev=True,expect_rev=records[ident]['rev'])
new=[ROOT/f for f in files if f not in owners]+sorted(p for p in capture.glob('*')if p.suffix in ['.png','.jpg'])
r=dict(schema=1,id='nivoria/roof-identity-20261208',rev=1,ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),kind='other',source='authored',status='candidate',parent=['nivoria/remaining-interiors-20261208'],files=[dict(path=x.relative_to(ROOT).as_posix(),role='source'if x.suffix=='.cs'else'preview',sha256=sha(x),bytes=x.stat().st_size)for x in new],note='Three distinct authored ceiling profiles and actual campaign captures; no human approval inferred');assert not ledger.validate(r),ledger.validate(r);ledger.append(lp,r,assign_rev=True,expect_rev=0)
files+=['Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaRoofJourney.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaRoofIdentityBuild.cs']
save(E/'ChangedFiles.json',dict(files=[dict(path=f,sha256=sha(ROOT/f))for f in files]));save(E/'DeliveryIntegrity.json',dict(success=True,build=build['path'],executableSha256=sha(ROOT/build['path']),phaseClosed=False));print(json.dumps(dict(success=True,build=build['path'])))
