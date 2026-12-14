from pathlib import Path
import json,hashlib,datetime,sys,copy,html,shutil,os

R=Path.cwd();E=R/'.phase-evidence/NivoriaPlayReview_20261208';B=R/'.phase-backups/NivoriaPlayReview_20261208_01';D=R/'Docs/Phase10/PlayReview_20261208'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
playId=sys.argv[1];play=read(E/f'Runs/{playId}/Result.json');assert play['success'] and play['fresh']
review=sorted(p for p in E.glob('Review-*')if (p/'Graph3.json').exists()and(p/'Result.json').exists())[-1]
base=E/'Review-20261208T210118290';plans=read(R/'Assets/Game/Resources/Nivoria/DungeonPlans/SpatialPlans_v2.json')['plans']
page=['<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Nivoria: revisión jugable</title><style>body{background:#101923;color:#dbe6ec;font:18px/1.5 system-ui;max-width:1500px;margin:auto;padding:28px}a{color:#9ed6e9}img{width:100%;border-radius:7px}.pair{display:grid;grid-template-columns:1fr 1fr;gap:18px}figure{margin:0}section{border-top:1px solid #354653;padding-top:20px;margin-top:30px}.notice{padding:16px;background:#183643}figcaption{color:#b5c7d1}@media(max-width:800px){.pair{grid-template-columns:1fr}}</style><h1>Nivoria: recorrido y orientación</h1><p class="notice">Capturas de la cámara de juego, sin sustituir el controlador ni la cámara. RenderTexture no incluye Canvas Overlay. La primera pasada cambió de fuentes compartidas durante su ejecución: sus imágenes son referencia visual, no una comparación válida de rendimiento. No sustituye una partida humana ni cierra Fase 10.</p><p><a href="Report.md">Informe y mediciones</a> · <a href="../NivoriaGlacialDressing_20261208/Gallery.html">Decoración glacial</a></p><h2>Exterior</h2><div class="pair">']
for p in sorted(review.glob('Exterior-*.png')):page.append(f'<figure><a href="{review.name}/{p.name}"><img loading="lazy" src="{review.name}/{p.name}"></a><figcaption>{html.escape(p.stem)}</figcaption></figure>')
page.append('</div>')
for plan in plans:
    i=plan['id'];page.append(f'<section><h2>{html.escape(plan["name"])}</h2>')
    for node in plan['rooms']:
        name=f'Normal-{i}-{node["key"]}.png';assert(review/name).exists();page.append(f'<h3>{html.escape(node["label"])}</h3><div class="pair">')
        for folder,title in [(base,'Referencia inicial'),(review,'Después de la revisión')]:
            if(folder/name).exists():page.append(f'<figure><figcaption>{title}</figcaption><a href="{folder.name}/{name}"><img loading="lazy" src="{folder.name}/{name}"></a></figure>')
        page.append('</div>')
    page.append('</section>')
page.append('</html>');(E/'Gallery.html').write_text('\n'.join(page),encoding='utf8');save(E/'GalleryEvidence.json',dict(review=review.name,playRun=playId,normalRoomImages=28))
if '--final'not in sys.argv:print(json.dumps(dict(gallery=True,review=review.name)));sys.exit(0)
edit=read(E/'Runs/spatial-edit-02/Result.json');regression=read(E/'Runs/spatial-play-01/Result.json');build=read(E/'BuildResult.json');native=read(E/'Native/spatial-native-01/Receipt.json');assert all(x['success']for x in[edit,regression,build,native]);assert read(E/'VisualReview.json')['readyForBuild']
for row in read(E/f'Runs/{playId}/SourcesBefore.json'):
    if not row['path'].startswith('Assets/Game/Scripts/Phase11/'):assert sha(R/row['path'])==row['sha256'],row['path']
manifest=read(B/'Manifest.json');changed=['Assets/Game/Scripts/Phase10/Runtime/'+s for s in ['NivoriaFrontier.cs','NivoriaExpansion.cs','NivoriaLandscape.SpatialGraph.cs','NivoriaLandscape.Wayfinding.cs','NivoriaRouteLabel.cs','NivoriaNativeVerification.cs','NivoriaNativeVerification.Finish.cs']]+['Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaPlayReviewJourney.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaPlayReviewBuild.cs']
changed += [f+'.meta'for f in changed if not (B/f).exists()and(R/(f+'.meta')).exists()]
manifest['created']=[f for f in changed if not (B/f).exists()];save(B/'Manifest.json',manifest);save(E/'ChangedFiles.json',dict(files=[dict(path=f,sha256=sha(R/f),action='modified'if(B/f).exists()else'created')for f in changed]))
rows=[]
for label in ['exterior','gallery','dungeon-1','dungeon-2','dungeon-3']:
    windows=[read(E/f'Native/spatial-native-01/Campaign/{label}-{i}.json')for i in range(3)];assert all(w['frames']==90 for w in windows)
    med=sorted(w['frameMs']['median']for w in windows)[1];p95=max(w['frameMs']['p95']for w in windows);rows.append(dict(label=label,mode=windows[0]['mode'],medianOfMediansMs=med,worstP95Ms=p95,device=windows[0]['device'],missing=sorted({s for w in windows for s in w['missing']})))
save(E/'PerformanceSummary.json',dict(scope='Exploration, three warmed windows per location, actual development Windows player with explicit offscreen rendering; no human presentation/FPS certification and no valid before-after pair.',windows=rows))
table='\n'.join(f'| {x["label"]} | {x["medianOfMediansMs"]:.2f} | {x["worstP95Ms"]:.2f} |'for x in rows)
attempts=[read(p)for p in sorted((E/'Runs').glob('*/Result.json'))if not read(p)['success']]
report=f'''# Nivoria — revisión jugable y orientación

## Resultado

Recorridos del exterior y de las cuatro mazmorras ejecutados con el motor existente, capturas de la cámara normal y comprobación de recompensas/guardado mediante fixtures aisladas. Se conserva la dirección glacial aceptada por el usuario, el diseño de los mapas, sus escalas y los sistemas de combate. No hay participantes humanos en esta revisión: no acredita diversión, duración ni dificultad humanas.

## Hallazgos y correcciones

1. Los rótulos se filtraban solo por distancia (24 m) y podían aparecer detrás de paredes. Ahora usan consulta de oclusión sin asignaciones, alcance de 14 m, tamaño proyectado limitado y ocultación durante pausa/inactividad. No se sustituyen cámara, controles ni HUD. La prueba tiene controles de pared presente/retirada, distancia e inactividad.
2. Los cruces de varias salidas carecían de indicaciones locales. Se añadieron incrustaciones 3D en el suelo y nombres de salas contiguas en los cruces principales; las conexiones a la tumba secreta no se marcan. No tienen colisión ni revelan soluciones de los mecanismos.
3. Se midieron caminos y pasajes; no se acortaron ni añadieron combates de relleno. `RouteMetrics.json` contiene longitudes entre centros, no minutos de partida: redes principales de 213,7 / 412,0 / 265,4 / 378,0 m, además de las alas opcionales. El recorrido de prueba real usa navegación y puede ser más largo.
4. Se repitieron comprobaciones de depósitos, recompensas únicas, alternativas de suministros/calor y Continuar. No se modificaron tablas de botín, estadísticas ni economía sin evidencia de un fallo.
5. Se capturaron los espacios para revisar juntas, bloqueos y objetos desde la cámara normal. Las estructuras y materiales aprobados no se reemplazaron; los nuevos indicadores siguen separados de la colisión.

## Pruebas actuales

- EditMode: {edit['counts']['passed']}/{edit['counts']['total']}, omitidas {edit['counts']['skipped']}.
- PlayMode de regresión `spatial-play-01`: {regression['counts']['passed']}/{regression['counts']['total']}; exterior, 27 pasajes en ambos sentidos, retornos, 12 salas opcionales, rótulos con/sin pared, mecanismos, pausa/muerte, recompensas y guardado.
- PlayMode final `{playId}`: {play['counts']['passed']}/{play['counts']['total']}, omitidas {play['counts']['skipped']}; tras refinar únicamente el dibujo de las marcas del suelo, se repiten el recorrido exterior, los 27 pasajes en ambos sentidos, la captura de 28 salas y los controles de rótulos con/sin pared, distancia e inactividad. Las marcas siguen sin colisión.
- Windows x64 acumulativa de desarrollo: {build['result']}; {build['errors']} errores y {build['warnings']} advertencias; `{build['path']}`. La opción de desarrollo pertenece a esta build, no a una modificación global de PlayerSettings. Versiones anteriores conservadas.
- Ejecutable real: {native['campaign']['passed']} comprobaciones aprobadas, {native['campaign']['failed']} fallidas, {native['campaign']['runtimeErrors']} errores de ejecución; {native['status']['passed']} comprobaciones de estados y {native['repertoire']['patterns']} patrones. Los prerrequisitos y bajas asistidas del harness no se presentan como combates ganados por un jugador humano.

## Fluidez medida y límites

| Situación | Mediana de las 3 medianas (ms) | Mayor p95 (ms) |
| --- | ---: | ---: |
{table}

Instrumento: `{rows[0]['mode']}`, {rows[0]['device']}. Tres ventanas de 90 fotogramas por situación tras 30 de calentamiento, exploración sin combate activo; resolución de render explícita 1280×720 y límite/vSync retirados temporalmente y restaurados. Se conservaron los catálogos de contadores, los no disponibles y los que dieron cero. Estos valores incluyen el modo de diagnóstico y el render fuera de pantalla: no son FPS certificados de una partida presentada en pantalla, ni aíslan el coste GPU. No se compara con el Editor ni con la pasada inicial de fuentes inestables.

En estas ventanas el exterior tiene la mayor mediana; sería el primer lugar que perfilar con presentación normal si se decide optimizar. `NativeSamplingContext.json` conserva una muestra de procesos/CPU tomada durante la ejecución. Es un equipo compartido: no se certifica exclusividad de CPU/GPU durante toda la prueba. No se redujo la calidad visual para obtener una cifra mejor.

## Intentos y concurrencia

La primera pasada completó su caso, pero se rechazó como certificación al cambiar EnemyActor.cs y EnemyRepertoireDriver.cs durante la ejecución. Se conserva como observación; las pruebas de entrega se ejecutaron de nuevo. La primera revisión visual de las nuevas marcas detectó flechas demasiado grandes y planas: se sustituyeron por pequeños chevrones metálicos y se repitió el recorrido. No se editaron los archivos compartidos de enemigos ni se interrumpió Unity ajeno. Intentos no aprobados conservados: {json.dumps(attempts,ensure_ascii=False)}.

## Entrega y revisión humana pendiente

[Galería de cámara normal](Gallery.html), [archivos modificados](ChangedFiles.json), [mediciones](PerformanceSummary.json), [última revisión humana](HumanPlaytestChecklist.md). Respaldo `.phase-backups/NivoriaPlayReview_20261208_01/Manifest.json`.

Antes de cerrar Fase 10 falta valorar sin ayuda del harness: encontrar entradas y retornos, entender los cruces sin abrir el atlas, descubrir desvíos, duración real con combates/acertijos, utilidad de las recompensas y dificultad con equipo del nivel correspondiente. También queda la revisión artística de todas las uniones y fondos y la fluidez con presentación real en pantalla. Esta revisión técnica no sustituye esa aceptación. Fase 10 permanece abierta; ninguna fase nueva iniciada.
'''
(E/'Report.md').write_text(report,encoding='utf8');(E/'Progress.md').write_text('# Revisión entregada\n\n[Informe](Report.md) · [Galería](Gallery.html). Pruebas actuales y ejecutable verificados; balance humano y aceptación final pendientes. Fase 10 abierta.\n',encoding='utf8')
D.mkdir(parents=True,exist_ok=True);(D/'Gallery.html').write_text('<!doctype html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../../../.phase-evidence/NivoriaPlayReview_20261208/Gallery.html"><a href="../../../.phase-evidence/NivoriaPlayReview_20261208/Gallery.html">Abrir revisión de Nivoria</a>',encoding='utf8');(D/'Report.md').write_text('# Revisión de Nivoria\n\n[Informe completo](../../../.phase-evidence/NivoriaPlayReview_20261208/Report.md) · [Galería](Gallery.html).\n',encoding='utf8')
exe=R/build['path'];exe.parent.joinpath('Jugar-sin-sonido.cmd').write_bytes(b'@echo off\r\ncd /d "%~dp0"\r\nstart "" "%~dp0Edrath.exe" --edrath-quiet\r\n')
p=R/'Docs/DevelopmentRoadmap/CurrentTaskState.json';raw=p.read_bytes();state=json.loads(raw.decode('utf-8-sig'));state['phase10PlayReview20261208']=dict(phase=10,dateLocal='2026-12-08',phaseClosed=False,humanArtApproved=False,status='Agent-driven map review, wayfinding fixes and instrumented development player verified; human balance/final art acceptance pending',report='Docs/Phase10/PlayReview_20261208/Report.md',gallery='Docs/Phase10/PlayReview_20261208/Gallery.html',build=build['path'],backup='.phase-backups/NivoriaPlayReview_20261208_01/Manifest.json',verification=dict(edit=int(edit['counts']['passed']),play=int(play['counts']['passed']),regressionPlay=int(regression['counts']['passed']),native=native['campaign']['passed']),visualDirection='User feedback: mucho mejor after glacial dressing; retained, not blanket phase closure');assert p.read_bytes()==raw;tmp=p.with_suffix('.review.tmp');save(tmp,state);os.replace(tmp,p)
with(R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8')as f:f.write('\n\n### 2026-12-08 — Nivoria playable review\n\nUsed game-designer/playtesting (observations versus human balance), unity-3d-level (non-colliding junction guides), unity-debug (normal-camera captures and fresh source guards), unity-profiling (existing recorder/catalogue, 3×90 after 30 warm-up, labelled offscreen development player), unity-game-ui (readability guidance for existing 3D TextMesh labels only; no Canvas/framework change), art-asset-registry (authored guide sources and evidence). Evidence .phase-evidence/NivoriaPlayReview_20261208. Initial shared-source drift rejected, no hardware FPS claim or human playtest certification, no Git/new packages/remote generation/credits. Fase 10 open.\n')
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as l
lp=R/'ArtDirection/assets.jsonl';records=l.last_by_id(l.load(lp));owners={f['path']:v['id']for v in records.values()for f in v['files']};ident='nivoria/play-review-guidance-20261208';updates=set(owners[f]for f in changed if f in owners);updates.add(ident)
for owner in updates:
    v=copy.deepcopy(records[owner]);v.update(ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='candidate',note='Nivoria wayfinding review technically verified; human final acceptance pending');v.pop('approver',None)
    for f in v['files']:
        if f['path']in changed:f.update(sha256=sha(R/f['path']),bytes=(R/f['path']).stat().st_size)
    if owner==ident:
        present={x['path']for x in v['files']}
        for p in [R/f for f in changed if f not in owners]+list(review.glob('*.png')):
            rel=p.relative_to(R).as_posix()
            if rel not in present:v['files'].append(dict(path=rel,role='preview'if p.suffix=='.png'else'source',sha256=sha(p),bytes=p.stat().st_size));present.add(rel)
    v['gates']=[dict(name='current-native-checks',value=native['campaign']['passed'],limit=native['campaign']['passed'],**{'pass':True})];assert not l.validate(v),l.validate(v);l.append(lp,v,assign_rev=True,expect_rev=records[owner]['rev'])
save(E/'DeliveryIntegrity.json',dict(success=True,executableSha256=sha(exe),phaseClosed=False));print(json.dumps(dict(success=True,edit=edit['counts']['passed'],play=play['counts']['passed'],native=native['campaign']['passed'],build=build['path'])))
