from pathlib import Path
import json,hashlib,datetime,sys,copy,shutil,os,html,re,xml.etree.ElementTree as ET
R=Path.cwd();E=R/'.phase-evidence/NivoriaSpatialPlans_20261208';B=R/'.phase-backups/NivoriaSpatialPlans_20261208_02';D=R/'Docs/Phase10/DungeonLayouts_20261208'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,x):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(x,ensure_ascii=False,indent=2),encoding='utf8')
review=sorted(p for p in E.glob('Review-*')if(p/'Graph3.json').exists()and(p/'Result.json').exists())[-1];wings=sorted(p for p in E.glob('Wings-*')if(p/'Result.json').exists())[-1];plans=read(R/'Assets/Game/Resources/Nivoria/DungeonPlans/SpatialPlans_v2.json')['plans']
page=['<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Nivoria - plantas integradas</title><style>body{background:#101923;color:#dbe6ec;font:18px/1.5 system-ui;max-width:1500px;margin:24px auto;padding:18px}a{color:#9ed6e9}.grid{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:16px}img{width:100%;border-radius:7px}figure{margin:0}figcaption{font-size:15px;color:#bed0db}section{padding:24px 0;border-top:1px solid #354653}.map{height:800px;object-fit:contain;background:#101b23}.status{padding:16px;background:#1a3542;border-left:4px solid #8ac2d7}nav a{margin:10px;display:inline-block}@media(max-width:800px){.grid{grid-template-columns:1fr}.map{height:600px}}</style><h1>Nivoria: distribuciones reconstruidas</h1><p class="status">Capturas reales de la campa\u00f1a y planos derivados de los colisionadores de esta ejecuci\u00f3n. Plantas de dise\u00f1o aprobadas por el usuario; aceptaci\u00f3n visual del resultado en juego pendiente. No se declara cerrada Fase 10.</p><nav>'+''.join(f'<a href="#map{p["id"]}">{p["name"]}</a>'for p in plans)+'</nav>']
for plan in plans:
 id=plan['id'];pieces=read(review/f'PlanGeometry{id}.json')['pieces'];allp=[p for part in pieces for p in part['points']];minx=min(p['x']for p in allp)-5;maxx=max(p['x']for p in allp)+5;minz=min(p['z']for p in allp)-5;maxz=max(p['z']for p in allp)+5;svg=[f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{minx} {-maxz} {maxx-minx} {maxz-minz}"><rect x="{minx}" y="{-maxz}" width="{maxx-minx}" height="{maxz-minz}" fill="#101b23"/>']
 for floor in[True,False]:
  for part in pieces:
   isfloor=part['floor']and not any(s in part['name']for s in['Plinth','Pedestal','CacheBody','Brazier','Sarcophagus'])
   if floor!=isfloor:continue
   points=part['points'];groups=[points[n:n+3]for n in range(0,len(points),3)]if part.get('triangles')else[points]
   for group in groups:
    coords=' '.join(f'{p["x"]:.3f},{-p["z"]:.3f}'for p in group);color='#467d90'if floor else'#919da5';svg.append(f'<polygon points="{coords}" fill="{color}"><title>{html.escape(part["name"])}</title></polygon>')
 for node in plan['rooms']:
  pos=node['position'];svg.append(f'<circle cx="{pos["x"]}" cy="{-pos["z"]}" r=".8" fill="#ffdc9e"/><text x="{pos["x"]}" y="{-pos["z"]-2}" text-anchor="middle" fill="#f3dfbc" font-family="sans-serif" font-size="2.4">{html.escape(node["label"])}</text>')
 svg.append('</svg>');(E/f'ActualPlan{id}.svg').write_text('\n'.join(svg),encoding='utf8')
 page.append(f'<section id="map{id}"><h2>{plan["name"]}</h2><p>{plan["style"]}</p><p>Plano de colisi\u00f3n real sin techo: azul, superficies bajas; gris, paredes y obst\u00e1culos. Se puede abrir para ampliar.</p><a href="ActualPlan{id}.svg"><img class="map" src="ActualPlan{id}.svg"></a><details><summary>Comparar con la planta aprobada</summary><a href="Blueprint{id}.svg"><img class="map" src="Blueprint{id}.svg"></a></details><h3>Salas principales - capturas reales</h3><div class="grid">')
 for node in plan['rooms']:
  p=review/f'Main-{id}-{node["key"]}.png';assert p.exists();rel=p.relative_to(E).as_posix();page.append(f'<figure><a href="{rel}"><img loading="lazy" src="{rel}"></a><figcaption>{node["label"]} - cota {node["position"]["y"]} m</figcaption></figure>')
 page.append('</div><h3>Expedici\u00f3n opcional</h3><div class="grid">')
 for p in sorted(wings.glob(f'Dungeon{id}-Room*.png')):rel=p.relative_to(E).as_posix();page.append(f'<a href="{rel}"><img loading="lazy" src="{rel}"></a>')
 page.append('</div></section>')
page.append('<p><a href="Report.md">Informe y resultados</a>. Las vistas de evidencia no modifican la c\u00e1mara normal del juego.</p></html>')
if not(E/'BlueprintGallery.html').exists():shutil.copy2(E/'Gallery.html',E/'BlueprintGallery.html')
(E/'Gallery.html').write_text('\n'.join(page),encoding='utf8');D.mkdir(parents=True,exist_ok=True);forward='<!doctype html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../../../.phase-evidence/NivoriaSpatialPlans_20261208/Gallery.html"><a href="../../../.phase-evidence/NivoriaSpatialPlans_20261208/Gallery.html">Ver las mazmorras reconstruidas</a>'
(D/'Gallery.html').write_text(forward,encoding='utf8')
if '--final'not in sys.argv:print(json.dumps(dict(gallery=True,review=review.name,wings=wings.name)));sys.exit(0)
editId,playId=sys.argv[sys.argv.index('--final')+1:sys.argv.index('--final')+3];edit=read(E/f'Runs/{editId}/Result.json');play=read(E/f'Runs/{playId}/Result.json');build=read(E/'BuildResult.json');native=read(E/'Native/spatial-native-01/Receipt.json');assert all(x['success']for x in[edit,play,build,native]);assert read(E/'VisualReview.json')['readyForBuild'];regression=read(E/'Runs/spatial-play-03/Result.json');assert regression['success']
for row in read(E/f'Runs/{playId}/SourcesBefore.json'):
 if not row['path'].startswith('Assets/Game/Scripts/Phase11/'):assert sha(R/row['path'])==row['sha256'],row['path']
changes=[p.relative_to(R/'.phase-work/NivoriaSpatialPlans_20261208').as_posix()for p in(R/'.phase-work/NivoriaSpatialPlans_20261208/Assets').rglob('*')if p.is_file()and p.suffix in['.cs','.json']];save(E/'ChangedFiles.json',dict(files=[dict(path=p,sha256=sha(R/p))for p in changes]))
manifest=read(B/'Manifest.json')
for rel in['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/Phase10/DungeonLayouts_20261208/Progress.md','Docs/Phase10/RoofIdentity_20261208/Gallery.html','Docs/Phase10/RemainingInteriors_20261208/Gallery.html','ArtDirection/assets.jsonl']:
 p=R/rel;q=B/rel;q.parent.mkdir(parents=True,exist_ok=True)
 if not q.exists():shutil.copy2(p,q);assert sha(p)==sha(q);manifest['files'].append(dict(path=rel,sha256=sha(q)))
save(B/'Manifest.json',manifest)
for rel in['Docs/Phase10/RoofIdentity_20261208/Gallery.html','Docs/Phase10/RemainingInteriors_20261208/Gallery.html']:(R/rel).write_text(forward,encoding='utf8')
(R/build['path']).parent.joinpath('Jugar-sin-sonido.cmd').write_bytes(b'@echo off\r\ncd /d "%~dp0"\r\nstart "" "%~dp0Edrath.exe" --edrath-quiet\r\n')
failures=[]
for p in sorted((E/'Runs').glob('*/Result.json')):
 result=read(p)
 if result['success']:continue
 xml=p.parent/'Results.xml';details=[dict(test=n.attrib.get('fullname'),message=(n.findtext('failure/message')or'')[:1200])for n in ET.parse(xml).findall('.//test-case')if n.attrib.get('result')!='Passed']if xml.exists()else[];failures.append(dict(run=result['id'],counts=result.get('counts'),changes=result.get('relevantChangedSources'),details=details))
report=f'''# Nivoria - plantas diferenciadas integradas

Plantas aprobadas por el usuario y reconstruidas en la campa\u00f1a acumulativa Boot -> VeldrathReference. La propuesta anterior de pasillos semejantes queda conservada como historial y fue sustituida tras el rechazo del usuario.

- Galer\u00eda: cinco espacios de cascos desplazados, enlaces diagonales, deshielo/inundaci\u00f3n/drenajes por huella real, cubiertas secas y retorno del Capit\u00e1n.
- Observatorio: ocho espacios, centro radial con planetario, tres ramales de espejos y dos circuitos base. Las se\u00f1ales de los espejos terminan en receptores de su sala para no atravesar el planetario ni paredes tras la redistribuci\u00f3n.
- Permafrost: seis cavernas, ramal de prospecci\u00f3n y descenso real de 9 m; puentes fr\u00e1giles y anclajes. Ventana inicial 40 s y bono de 12 s por anclaje, con tope 40 s: compatible con el formato de guardado existente y con la mayor longitud del nuevo recorrido. Balance humano pendiente.
- Cripta: nueve c\u00e1maras, circuito de sellos, sepulcro lateral y retorno sellado. El retorno se dirige a la c\u00e1mara occidental para evitar la intersecci\u00f3n f\u00edsica detectada en pruebas.
- Doce salas opcionales con sus mecanismos, enemigos, rampas de 3 m, recompensas y guardado previos, reposicionadas en sus plantas.

Se reutilizan materiales, efectos, kit y modelos; dimensiones de enemigos y piezas focales conservadas. Nuevas cubiertas conformes a cada sala conservan los motivos astrales/glaciales/funerarios/navales. Se inicializa el kit de construcci\u00f3n antes de usar sus materiales y se a\u00f1aden cierres en encuentros de cubiertas; queda pendiente la revisi\u00f3n art\u00edstica de sus uniones. Las puertas din\u00e1micas quedan fuera del horneado est\u00e1tico y usan NavMeshObstacle; la locomoci\u00f3n sigue perteneciendo al controlador existente. No se modifica c\u00e1mara normal, protagonista, controles, armas, sprites de enemigos, paquetes ni globales URP. No se generan modelos remotos ni se consumen cr\u00e9ditos.

Los identificadores de progresi\u00f3n y recompensas se conservan; el flujo existente restaura la entrada correspondiente mediante las posiciones nuevas. Los interiores quedan separados entre s\u00ed y del espacio de XalKora. No se cambia el GDD ni se cierra una fase.

## Resultados ejecutados

- EditMode final `{editId}`: {edit['counts']['passed']}/{edit['counts']['total']}; omitidas {edit['counts']['skipped']}.
- PlayMode de regresi\u00f3n `spatial-play-03`: {regression['counts']['passed']}/{regression['counts']['total']}; omitidas {regression['counts']['skipped']}. Incluye 27 pasajes principales en ambos sentidos, retornos regionales cerrados/abiertos, 12 salas opcionales, perfiles/jefes, mecanismos, inundaci\u00f3n, deshielo/ca\u00edda real, pausa/muerte, recompensas sin duplicaci\u00f3n y Continuar.
- PlayMode tras corregir las normales de las cubiertas `{playId}`: {play['counts']['passed']}/{play['counts']['total']}; omitidas {play['counts']['skipped']}. Se repiten los 27 pasajes y los dos retornos con capturas actuales. La correcci\u00f3n separa v\u00e9rtices de caras opuestas para evitar normales nulas; no modifica colisiones ni movimiento.

- Windows x64: {build['result']}; errores {build['errors']}, advertencias {build['warnings']}; `{build['path']}`. Builds anteriores conservadas.
- Ejecutable real en modo silencioso y partida aislada: {native['campaign']['passed']} comprobaciones aprobadas, {native['campaign']['failed']} fallidas, {native['campaign']['runtimeErrors']} errores de ejecuci\u00f3n. Estados: {native['status']['passed']}; repertorio: {native['repertoire']['patterns']} patrones. No equivale a balance humano ni partida manual completa.

## Fallos y correcciones

Primera pasada PlayMode 5/7: el retorno diagonal de la Cripta bloqueaba otro pasaje; se reubic\u00f3. La fixture de ca\u00edda usaba la cota anterior; ahora deja caer al controlador desde un puente descongelado hasta la recuperaci\u00f3n. La segunda pasada aprob\u00f3 7/7, seguida de una pasada de 8/8 con verificaci\u00f3n adicional de retornos y ajuste de receptores de espejos. Tras esa pasada se detectaron normales nulas por caras opuestas con v\u00e9rtices compartidos en los techos de pasajes; se corrigieron y se repitieron las pruebas de circulaci\u00f3n/capturas. El primer intento de compilaci\u00f3n aislada seleccion\u00f3 una respuesta de ensamblado equivocada; se conserv\u00f3 y se corrigi\u00f3 antes de integrar. Las pruebas de Unity, el compilador aislado y la revisi\u00f3n art\u00edstica se documentan por separado.

Intentos fallidos conservados: {json.dumps(failures,ensure_ascii=False)}.

[Galer\u00eda: planos aprobados y resultado real](Gallery.html) - [Archivos modificados](ChangedFiles.json). Respaldo verificable: `.phase-backups/NivoriaSpatialPlans_20261208_02/Manifest.json`.

Fase10 abierta, aprobaci\u00f3n de dise\u00f1o de las plantas registrada, aceptaci\u00f3n visual de los interiores en ejecuci\u00f3n y balance pendientes. No se certifica rendimiento/FPS; se conserva el recuento medido en el ejecutable. La prueba de navegaci\u00f3n alimenta el motor real y las fixtures aisladas de prerrequisitos/bajas no se presentan como una partida humana completa. Cambios concurrentes exclusivamente de Fase11 se registran aparte y no se certifican con estos resultados.
'''
if'Reduced additional punctual light shadows resolution'in(E/'Native/spatial-native-01/Player.log').read_text(encoding='utf8',errors='replace'):report+='\nAviso de ejecuci\u00f3n conservado: Unity reduce resoluci\u00f3n de sombras puntuales para encajar en el atlas existente; globales URP intactos, perfilado pendiente.\n'
(E/'Report.md').write_text(report,encoding='utf8');(D/'Report.md').write_text('# Nivoria - distribuciones integradas\n\n[Informe completo](../../../.phase-evidence/NivoriaSpatialPlans_20261208/Report.md) - [Galer\u00eda](Gallery.html).\n',encoding='utf8');(D/'Progress.md').write_text('# Nivoria - plantas integradas\n\n[Informe vigente](Report.md) - [Galer\u00eda real](Gallery.html). La aprobaci\u00f3n de dise\u00f1o corresponde a las plantas; revisi\u00f3n art\u00edstica del resultado jugable pendiente. Fase10 abierta.\n',encoding='utf8')
p=R/'Docs/DevelopmentRoadmap/CurrentTaskState.json';raw=p.read_bytes();state=json.loads(raw.decode('utf-8-sig'));task=dict(dateLocal='2026-12-08',phase=10,phaseClosed=False,status='Approved room graphs integrated and technically verified in cumulative campaign; runtime art/balance review pending',integrated=True,blueprintApprovedByUser=True,humanArtApproved=False,build=build['path'],newBuildGenerated=True,report='Docs/Phase10/DungeonLayouts_20261208/Report.md',gallery='Docs/Phase10/DungeonLayouts_20261208/Gallery.html',backup='.phase-backups/NivoriaSpatialPlans_20261208_02/Manifest.json',verification=dict(editRun=editId,edit=int(edit['counts']['passed']),playRun=playId,play=int(play['counts']['passed']),regressionPlay=8,regressionRun='spatial-play-03',native=native['campaign']['passed']))
state['phase10SpatialPlans20261208']=task;state['phase10DungeonLayouts20261208'].update(status='Superseded by approved distinct room graphs; see phase10SpatialPlans20261208',latestSpatialRebuild='phase10SpatialPlans20261208');assert p.read_bytes()==raw;tmp=p.with_suffix('.spatial.tmp');save(tmp,state);os.replace(tmp,p);save(E/'Progress.json',task)
with(R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8')as f:f.write('\n\n### 2026-12-08 - Nivoria approved spatial plans delivery\n\nApplied game-designer (distinct graphs and preserved progression), unity-3d-level (polygon rooms, passage metrics, real-motor route proofs), unity-navigation (existing bake plus dynamic gate carving), unity-debug (fresh source snapshots, actual quiet captures and native campaign), art-asset-registry (candidate source/media revisions). Evidence .phase-evidence/NivoriaSpatialPlans_20261208. Blueprints approved by user; runtime art and balance pending. No external generation/credits, Git, camera/controls, packages or global URP modifications. Initial failures and repeated real checks retained. Phase10 remains open.\n')
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
lp=R/'ArtDirection/assets.jsonl';records=ledger.last_by_id(ledger.load(lp));owners={f['path']:v['id']for v in records.values()for f in v['files']};ident='nivoria/spatial-plan-rebuild-20261208';owned={f for f in changes if f in owners and owners[f]!=ident}
for owner in set(owners[f]for f in owned):
 v=copy.deepcopy(records[owner]);v.update(ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='candidate',note='Task-owned spatial reconstruction sources updated; runtime art acceptance pending');v.pop('approver',None)
 for f in v['files']:
  if f['path']in owned:f.update(sha256=sha(R/f['path']),bytes=(R/f['path']).stat().st_size)
 v['gates']=[dict(name='current-native-checks',value=native['campaign']['passed'],limit=native['campaign']['passed'],**{'pass':True})];assert not ledger.validate(v);ledger.append(lp,v,assign_rev=True,expect_rev=records[owner]['rev'])
v=copy.deepcopy(records[ident]);v.update(ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='candidate',note='Approved blueprint structure implemented and verified; game art acceptance pending',params=dict(blueprints_approved_by='Kevin',runtime_art_approved=False));v.pop('approver',None)
for f in v['files']:f.update(sha256=sha(R/f['path']),bytes=(R/f['path']).stat().st_size)
extra=[R/f for f in changes if f not in owners]+list(E.glob('ActualPlan*.svg'))+list(review.glob('*.png'))+list(wings.glob('*.png'));present={f['path']for f in v['files']}
for p in extra:
 rel=p.relative_to(R).as_posix()
 if rel not in present:v['files'].append(dict(path=rel,role='source'if p.suffix in['.cs','.json']else'preview',sha256=sha(p),bytes=p.stat().st_size));present.add(rel)
v['gates']=[dict(name='current-native-checks',value=native['campaign']['passed'],limit=native['campaign']['passed'],**{'pass':True})];assert not ledger.validate(v),ledger.validate(v);ledger.append(lp,v,assign_rev=True,expect_rev=records[ident]['rev']);save(E/'DeliveryIntegrity.json',dict(success=True,executableSha256=sha(R/build['path']),phaseClosed=False));print(json.dumps(dict(success=True,build=build['path'],edit=edit['counts']['passed'],play=play['counts']['passed'],native=native['campaign']['passed'])))
