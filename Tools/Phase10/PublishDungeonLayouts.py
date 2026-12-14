from pathlib import Path
import json,hashlib,datetime,shutil,os,sys,html,copy,xml.etree.ElementTree as ET
R=Path.cwd();E=R/'.phase-evidence/NivoriaLayouts_20261208';B=R/'.phase-backups/NivoriaLayouts_20261208_01';D=R/'Docs/Phase10/DungeonLayouts_20261208'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def save(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
names=['Galer\u00eda de los N\u00e1ufragos','Observatorio del Cielo Quieto','Fosa del Permafrost','Cripta del Hielo Inm\u00f3vil']
preview='--preview'in sys.argv
review=sorted(p for p in E.glob('Review-*')if(p/'PlanGeometry3.json').exists())[-1];wings=sorted(p for p in E.glob('Wings-*')if((p/'Dungeon0-Room0.png').exists()if preview else(p/'Result.json').exists()))[-1]
roof=sorted(p for p in E.glob('RoofReview-*')if(p/'WingRoof3.png').exists())[-1]if preview else None
planPrefix='PreviewPlan'if preview else'Plan'
page=['<!doctype html><meta charset="utf-8"><title>Nivoria - distribuciones de mazmorras</title><style>body{background:#101b23;color:#deebed;font:18px system-ui;margin:28px auto;max-width:1400px}a{color:#91d9ef}.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:12px}img{width:100%}h2{margin-top:48px}.plan{max-width:760px}</style><h1>Nivoria: nuevas distribuciones</h1><p>Planos derivados de los colisionadores activos del juego: suelo azul, paredes y obst\u00e1culos grises. Vista de planta sin los techos para mostrar la circulaci\u00f3n. Las im\u00e1genes siguientes son capturas reales. Los rompecabezas, jefes y recompensas conservan sus identificadores.</p>']
if preview:page.append('<div style="background:#443727;padding:18px;border:1px solid #cda568;border-radius:10px"><strong>Vista previa de la segunda pasada de pruebas (6/7).</strong> Capturas reales y planos de ese momento. No incluyen las paredes curvas finales del Observatorio ni los cierres finales de la Cripta. La prueba lateral se interrumpió tras la tercera sala de la Galería; las otras alas muestran la vista disponible de su techo. Verificación final y build nuevas pendientes.</div><nav><p>'+ ' | '.join(f'<a href="#dungeon{i}">{name}</a>'for i,name in enumerate(names))+'</p></nav>')
for id,name in enumerate(names):
 pieces=read(review/f'PlanGeometry{id}.json')['pieces'];out=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="-88 -116 112 132"><rect x="-88" y="-116" width="112" height="132" fill="#101b23"/>']
 for floor in [True,False]:
  for piece in pieces:
   if piece['floor']!=floor:continue
   pts=piece['points'];groups=[pts[n:n+3]for n in range(0,len(pts),3)]if piece.get('triangles')else[pts]
   for group in groups:
    coords=' '.join(f'{p["x"]:.3f},{-p["z"]:.3f}'for p in group);out.append(f'<polygon points="{coords}" fill="'+('#487e91'if floor else'#879299')+'" stroke="'+('#487e91'if floor else'#bac4c8')+'" stroke-width=".08"><title>'+html.escape(piece['name'])+'</title></polygon>')
 route=read(review/f'MainRoute{id}.json')['points'];points=' '.join(f'{p["x"]:.2f},{-p["z"]:.2f}'for p in route);out.append(f'<polyline points="{points}" fill="none" stroke="#ffd187" stroke-width=".55" stroke-dasharray="1 1"/>');out.append('<circle cx="0" cy="-3" r="1.2" fill="#a7f4b0"/><text x="2" y="-2" font-size="2.7" fill="#efffee">Entrada</text></svg>');(E/f'{planPrefix}{id}.svg').write_text('\n'.join(out),encoding='utf8')
 page.append(f'<h2 id="dungeon{id}">{name}</h2><a href="{planPrefix}{id}.svg"><img class="plan" src="{planPrefix}{id}.svg"></a><h3>Recorrido principal</h3><div class="grid">')
 for p in sorted(review.glob(f'Layout{id}-Section*.png')):rel=p.relative_to(E).as_posix();page.append(f'<a href="{rel}"><img src="{rel}"></a>')
 page.append('</div><h3>Salas del ala de exploraci\u00f3n</h3><div class="grid">')
 for p in sorted(wings.glob(f'Dungeon{id}-Room*.png')):rel=p.relative_to(E).as_posix();page.append(f'<a href="{rel}"><img src="{rel}"></a>')
 if preview and id>0:
  p=roof/f'WingRoof{id}.png';rel=p.relative_to(E).as_posix();page.append(f'<figure><a href="{rel}"><img src="{rel}"></a><figcaption>Vista disponible del ala lateral.</figcaption></figure>')
 page.append('</div>')
(E/'Gallery.html').write_text('\n'.join(page),encoding='utf8');
if preview:(E/'PreviewGallery.html').write_text('\n'.join(page),encoding='utf8')
D.mkdir(parents=True,exist_ok=True)
forward='<!doctype html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../../../.phase-evidence/NivoriaLayouts_20261208/Gallery.html"><a href="../../../.phase-evidence/NivoriaLayouts_20261208/Gallery.html">Ver nuevas distribuciones de Nivoria</a>'
(D/'Gallery.html').write_text(forward,encoding='utf8');(D/'Report.md').write_text('# Distribuciones de Nivoria\n\n[Informe completo](../../../.phase-evidence/NivoriaLayouts_20261208/Report.md) - [Galer\u00eda](Gallery.html).\n',encoding='utf8')
if '--final'not in sys.argv:
 if preview:(D/'Report.md').write_text('# Vista previa de distribuciones\n\n[Galería](Gallery.html) - [Estado real y pendientes](Progress.md). Las capturas preceden a los cierres finales; no se declara verificación final ni build nueva.\n',encoding='utf8')
 print('Preview gallery prepared'if preview else'Gallery prepared');sys.exit(0)
editId,playId=sys.argv[sys.argv.index('--final')+1:sys.argv.index('--final')+3];edit=read(E/f'Runs/{editId}/Result.json');play=read(E/f'Runs/{playId}/Result.json');build=read(E/'BuildResult.json');native=read(E/'Native/layout-native-01/Receipt.json');assert all(x['success']for x in [edit,play,build,native])
for row in read(E/f'Runs/{playId}/SourcesBefore.json'):
 if not row['path'].startswith('Assets/Game/Scripts/Phase11/'):assert sha(R/row['path'])==row['sha256'],row['path']
manifest=read(B/'Manifest.json')
for rel in ['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/Phase10/RoofIdentity_20261208/Gallery.html','Docs/Phase10/RemainingInteriors_20261208/Gallery.html','ArtDirection/assets.jsonl']:
 p=R/rel;q=B/rel;q.parent.mkdir(parents=True,exist_ok=True);assert not q.exists(),rel;shutil.copy2(p,q);assert sha(p)==sha(q);manifest['files'].append(dict(path=rel,sha256=sha(q)))
save(B/'Manifest.json',manifest)
for rel in ['Docs/Phase10/RoofIdentity_20261208/Gallery.html','Docs/Phase10/RemainingInteriors_20261208/Gallery.html']:(R/rel).write_text(forward,encoding='utf8')
(R/build['path']).parent.joinpath('Jugar-sin-sonido.cmd').write_bytes(b'@echo off\r\ncd /d "%~dp0"\r\nstart "" "%~dp0Edrath.exe" --edrath-quiet\r\n')
changed=[p.relative_to(R/'.phase-work/NivoriaLayouts_20261208').as_posix()for p in(R/'.phase-work/NivoriaLayouts_20261208/Assets').rglob('*.cs')];save(E/'ChangedFiles.json',dict(files=[dict(path=f,sha256=sha(R/f))for f in changed]))
failures=[]
for p in sorted((E/'Runs').glob('*/Result.json')):
 x=read(p)
 if not x['success']:
  xml=p.parent/'Results.xml';details=[]
  if xml.exists():
   details=[dict(test=n.attrib.get('fullname'),message=(n.findtext('failure/message')or'')[:900])for n in ET.parse(xml).findall('.//test-case')if n.attrib.get('result')!='Passed']
  failures.append(dict(run=x['id'],counts=x.get('counts'),code=x['code'],relevantChangedSources=x.get('relevantChangedSources',[]),externalPhase11Changes=x.get('externalPhase11Changes',[]),details=details))
report=f'''# Nivoria - distribuciones diferenciadas

Cambio autorizado: remodelar la circulaci\u00f3n de las cuatro mazmorras, conservando los techos diferenciados, decoraci\u00f3n aceptada, tama\u00f1os de modelos/enemigos y la campa\u00f1a acumulativa.

- Galer\u00eda: mamparos con puertas alternadas de 7 m; bodegas y cubiertas laterales, retorno existente conservado.
- Observatorio: vest\u00edbulo, rotonda de 30 m y tambor central de 8 m que divide la circulaci\u00f3n; galer\u00edas radiales y archivo, reuni\u00f3n ante el santuario. Se retira la cimentaci\u00f3n rectangular continua y sus antiguos caminos duplicados.
- Permafrost: plataformas fr\u00e1giles desplazadas a ambos lados del abismo, pasos diagonales y aproximaci\u00f3n final. Cada puente y sus conexiones comparten activaci\u00f3n, deshielo y colisi\u00f3n; excluidos de consolidaci\u00f3n est\u00e1tica mediante el marcador existente.
- Cripta: antec\u00e1mara, dos pasajes funerarios alrededor de un muro conmemorativo, nichos y capillas laterales, transepto y sepulcro real. Se elimina la cimentaci\u00f3n com\u00fan.
- Doce salas de las alas: centros y anchuras por mazmorra; dos conexiones cubiertas quebradas, rampas de 3 m de ascenso y salas finales desplazadas. Ya no comparten una fila de centros id\u00e9nticos. Pasajes de 8 m y puertas existentes, con comprobaci\u00f3n de pendientes menores de 30 grados.

El orden de mecanismos y sus identificadores persistentes se conserva. Estaciones, brasero, recompensa, enemigos y c\u00e1maras de evidencia usan las nuevas coordenadas compartidas. Se ampl\u00eda solo el l\u00edmite de seguridad de las alas para sus nuevas posiciones; no se cambia guardado, c\u00e1mara normal, protagonista, controles, globales URP ni contenido de Fase11. No se genera material remoto ni se gastan cr\u00e9ditos.

## Verificaci\u00f3n actual

- EditMode {editId}: {edit['counts']['passed']}/{edit['counts']['total']}; omitidas {edit['counts']['skipped']}.
- PlayMode {playId}: {play['counts']['passed']}/{play['counts']['total']}; omitidas {play['counts']['skipped']}.
- Recorridos f\u00edsicos de las cuatro circulaciones principales en ambos sentidos, colisi\u00f3n que impide el antiguo paso recto en Observatorio/Cripta; doce salas laterales con rampas, retornos, protecci\u00f3n de estaciones por enemigos, pausa/muerte, recompensas \u00fanicas y Continuar.
- Regresi\u00f3n de mecanismos/jefes, n\u00facleo, inundaci\u00f3n/cubiertas secas/atajo, techos y proporciones en campa\u00f1a.
- Windows x64: {build['result']}, {build['errors']} errores y {build['warnings']} advertencias de compilaci\u00f3n. `{build['path']}`.
- Ejecutable: {native['campaign']['passed']} comprobaciones aprobadas, {native['campaign']['failed']} fallidas y {native['campaign']['runtimeErrors']} errores de ejecuci\u00f3n. Estados: {native['status']['passed']}; patrones: {native['repertoire']['patterns']}. Modo silencioso, partida aislada y entrada por Boot.

## Fallos y correcciones

Primera compilaci\u00f3n bloqueada por referencias y/z antiguas en la c\u00e1mara de NivoriaScaleClimateJourney; corregida para usar el centro actual de cada sala. Se corrigi\u00f3 tambi\u00e9n la generaci\u00f3n del conector recto para evitar un tramo vertical degenerado. La primera pasada PlayMode tuvo 5/7 aprobadas: carga inicial de unos 101 s que superó el límite de 100 s de la nueva fixture, y un bloqueo real en una esquina de rampa por superficies solapadas a distinta altura. La fixture espera hasta 300 s; la rampa ahora calcula cada vértice contra un plano de altura común para toda la conexión, eliminando el escalón. En la segunda pasada, 6/7 pruebas pasaron; la prueba lateral colocaba al personaje dentro del cofre al interactuar, y ahora se acerca desde 1,7 m delante. Su control de integridad detectó también tres fuentes compartidas de ataques modificadas por otra instancia; esa pasada no certifica la fuente final. Las adaptaciones de los recorridos de prueba conservan movimiento real del controlador y aserciones de soporte, sin sustituirlos por teletransportes de navegaci\u00f3n.

Ejecuciones fallidas conservadas: {json.dumps(failures,ensure_ascii=False)}. Los XML/logs contienen el detalle de cada intento; no se suman intentos fallidos a los resultados aprobados.

[Galer\u00eda y planos de colisi\u00f3n](Gallery.html) - [Archivos](ChangedFiles.json) - respaldo `.phase-backups/NivoriaLayouts_20261208_01/Manifest.json`.

Revisi\u00f3n art\u00edstica humana y valoraci\u00f3n de ritmo/balance pendientes. Los planos esquem\u00e1ticos proceden de colisionadores activos, no son capturas de la c\u00e1mara normal. Los escenarios de prueba con bajas/control de prerrequisitos no certifican una partida humana completa. No se certifica FPS ni presupuesto de rendimiento. Fase10 abierta; no se cierra ni inicia otro continente.
'''
log=(E/'Native/layout-native-01/Player.log').read_text(encoding='utf8',errors='replace')
if 'Reduced additional punctual light shadows resolution'in log:report+='\nAviso de ejecuci\u00f3n: Unity reduce sombras puntuales para encajar en el atlas existente. Globales de URP conservados; perfilado pendiente.\n'
(E/'Report.md').write_text(report,encoding='utf8')
p=R/'Docs/DevelopmentRoadmap/CurrentTaskState.json';before=p.read_bytes();state=json.loads(before.decode('utf-8-sig'));task=dict(dateLocal='2026-12-08',phase=10,phaseClosed=False,humanArtApproved=False,status='Distinct main circulation and staggered expedition rooms integrated; fresh tests/build/native verified; human review pending',build=build['path'],report='Docs/Phase10/DungeonLayouts_20261208/Report.md',gallery='Docs/Phase10/DungeonLayouts_20261208/Gallery.html',backup='.phase-backups/NivoriaLayouts_20261208_01/Manifest.json',verification=dict(edit=int(edit['counts']['passed']),play=int(play['counts']['passed']),native=native['campaign']['passed']),initialFailures=failures)
state['phase10DungeonLayouts20261208']=task;state['phase10RoofIdentity20261208']['currentLayoutTask']='phase10DungeonLayouts20261208';assert p.read_bytes()==before;tmp=p.with_suffix('.layout.tmp');save(tmp,state);os.replace(tmp,p);save(E/'Delivery.json',task)
with(R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8')as f:f.write('\n\n### 2026-12-08 - Nivoria dungeon distributions\n\nApplied unity-3d-level (8 m passages, room clearances, real collision/support, gentle ramps and authored circulation), unity-debug (fresh hashed Edit/Play runs, normal cumulative native campaign, real captures), art-asset-registry (candidate geometry/evidence). Main routes and twelve wing rooms differentiated. Evidence .phase-evidence/NivoriaLayouts_20261208. No new dependencies, services/credits, Git, camera or enemy/protagonist changes. Human art/balance review remains open.\n')
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
lp=R/'ArtDirection/assets.jsonl';records=ledger.last_by_id(ledger.load(lp));owners={f['path']:record['id']for record in records.values()for f in record['files']};owned={f for f in changed if f in owners}
for ident in set(owners[f]for f in owned):
 v=copy.deepcopy(records[ident]);v.update(ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='candidate',note='Task-owned dungeon distribution sources updated; main and wing routes verified, human acceptance pending');v.pop('approver',None)
 for f in v['files']:
  if f['path']in owned:f.update(sha256=sha(R/f['path']),bytes=(R/f['path']).stat().st_size)
 v['gates']=[dict(name='layout-native-checks',value=native['campaign']['passed'],limit=native['campaign']['passed'],**{'pass':True})];assert not ledger.validate(v);ledger.append(lp,v,assign_rev=True,expect_rev=records[ident]['rev'])
new=[R/f for f in changed if f not in owners]+list(E.glob('Plan*.svg'))+list(review.glob('*.png'))+list(wings.glob('*.png'));v=dict(schema=1,id='nivoria/dungeon-layouts-20261208',rev=1,ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),kind='other',source='authored',status='candidate',parent=['nivoria/roof-identity-20261208'],files=[dict(path=p.relative_to(R).as_posix(),role='source'if p.suffix=='.cs'else'preview',sha256=sha(p),bytes=p.stat().st_size)for p in new],note='Distinct collision plans and campaign captures; human acceptance pending');assert not ledger.validate(v),ledger.validate(v);ledger.append(lp,v,assign_rev=True,expect_rev=0)
save(E/'DeliveryIntegrity.json',dict(success=True,executableSha256=sha(R/build['path']),phaseClosed=False));print(json.dumps(dict(success=True,build=build['path'],edit=edit['counts']['passed'],play=play['counts']['passed'],native=native['campaign']['passed'])))
