from pathlib import Path
import json, hashlib, datetime, sys, shutil, copy, re, html, os

R=Path.cwd(); E=R/'.phase-evidence/NivoriaGlacialDressing_20261208'; OLD=R/'.phase-evidence/NivoriaSpatialPlans_20261208'
B=R/'.phase-backups/NivoriaGlacialDressing_20261208_01'; D=R/'Docs/Phase10/DungeonLayouts_20261208'
def read(p): return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,v): p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
playId=sys.argv[1]; play=read(E/f'Runs/{playId}/Result.json'); assert play['success'] and play['fresh']
review=sorted(p for p in E.glob('Review-*') if (p/'Graph3.json').exists() and (p/'Result.json').exists())[-1]
before=OLD/'Review-20261208T190657043'; plans=read(R/'Assets/Game/Resources/Nivoria/DungeonPlans/SpatialPlans_v2.json')['plans']
palette=['Cascos náufragos dentro del glaciar: envolvente de hielo y madera escarchada localizada.',
         'Torre sepultada: hielo mineral, pizarra helada e instrumentos de bronce.',
         'Composición y materiales principales conservados; pequeños crecimientos minerales.',
         'Sepulcro congelado: hielo azul oscuro, escarcha y restos de arquitectura funeraria.']
page=['<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Nivoria: decoración glacial</title><style>body{background:#101923;color:#dbe6ec;font:18px/1.5 system-ui;max-width:1600px;margin:auto;padding:28px}a{color:#9ed6e9}img{width:100%;border-radius:7px}.pair{display:grid;grid-template-columns:1fr 1fr;gap:18px}figure{margin:0}section{border-top:1px solid #354653;padding-top:20px;margin-top:30px}h3{margin-top:32px}.notice{padding:16px;background:#183643}@media(max-width:800px){.pair{grid-template-columns:1fr}}</style><h1>Nivoria: hielo y decoración regional</h1><p class="notice">Comparación de capturas reales con las mismas vistas de diagnóstico. Distribución y colisiones conservadas. La revisión artística del resultado sigue pendiente.</p><nav>'+ ' · '.join(f'<a href="#zone{p["id"]}">{html.escape(p["name"])}</a>' for p in plans)+'</nav>']
for plan in plans:
    i=plan['id'];page.append(f'<section id="zone{i}"><h2>{html.escape(plan["name"])}</h2><p>{palette[i]}</p><p><a href="../NivoriaSpatialPlans_20261208/ActualPlan{i}.svg">Plano de distribución conservado</a></p>')
    for node in plan['rooms']:
        name=f'Main-{i}-{node["key"]}.png'; assert (review/name).exists()
        page.append(f'<h3>{html.escape(node["label"])}</h3><div class="pair"><figure><figcaption>Antes</figcaption><a href="../NivoriaSpatialPlans_20261208/{before.name}/{name}"><img loading="lazy" src="../NivoriaSpatialPlans_20261208/{before.name}/{name}"></a></figure><figure><figcaption>Ahora</figcaption><a href="{review.name}/{name}"><img loading="lazy" src="{review.name}/{name}"></a></figure></div>')
    page.append('</section>')
page.append('<p><a href="Report.md">Informe técnico</a>. Las capturas no alteran la cámara normal del juego.</p></html>')
(E/'Gallery.html').write_text('\n'.join(page),encoding='utf8')
save(E/'GalleryEvidence.json',dict(playRun=playId,review=review.name,before=before.name,mainImages=28))
if '--final' not in sys.argv:
    print(json.dumps(dict(gallery=True,review=review.name)));sys.exit(0)
edit=read(E/'Runs/spatial-edit-03/Result.json');regression=read(E/'Runs/spatial-play-02/Result.json');assert regression['success'];build=read(E/'BuildResult.json');native=read(E/'Native/spatial-native-01/Receipt.json')
assert all(x['success'] for x in [edit,build,native]);assert read(E/'VisualReview.json')['readyForBuild']
for x in read(E/f'Runs/{playId}/SourcesBefore.json'):
    if not x['path'].startswith('Assets/Game/Scripts/Phase11/'): assert sha(R/x['path'])==x['sha256'],x['path']
manifest=read(B/'Manifest.json')
for rel in ['Docs/Phase10/DungeonLayouts_20261208/Gallery.html','Docs/Phase10/DungeonLayouts_20261208/Report.md','Docs/Phase10/DungeonLayouts_20261208/Progress.md','Docs/Phase10/RoofIdentity_20261208/Gallery.html','Docs/Phase10/RemainingInteriors_20261208/Gallery.html']:
    p=R/rel;q=B/rel;q.parent.mkdir(parents=True,exist_ok=True)
    if not q.exists():shutil.copy2(p,q);manifest['files'].append(dict(path=rel,sha256=sha(q)))
save(B/'Manifest.json',manifest)
changed=['Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.SpatialGraph.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaSpatialIntegration.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.GlacialDressing.cs','Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaSpatialJourney.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaGlacialBuild.cs','Assets/Game/Resources/Nivoria/DungeonExpansion/GlacialArchitecture.shader']
changed += [f+'.meta' for f in changed if f in ['Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.GlacialDressing.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaGlacialBuild.cs','Assets/Game/Resources/Nivoria/DungeonExpansion/GlacialArchitecture.shader']]
manifest['created']=[f for f in changed if not (B/f).exists()];save(B/'Manifest.json',manifest)
save(E/'ChangedFiles.json',dict(files=[dict(path=f,sha256=sha(R/f),action='modified' if (B/f).exists() else 'created')for f in changed],tooling=['Tools/Phase10/RunGlacialVerification.cjs','Tools/Phase10/QueueGlacialVerification.cjs','Tools/Phase10/PrepareGlacialBuild.cjs','Tools/Phase10/RunGlacialNative.cjs','Tools/Phase10/ReviseGlacialMaterial.py','Tools/Phase10/PublishGlacialDressing.py']))
failed=[read(p) for p in (E/'Runs').glob('*/Result.json') if not read(p)['success']]
report=f'''# Nivoria — decoración y materiales glaciares

Petición del usuario: reducir el aspecto doméstico de madera/piedra y reforzar hielo y variedad; conservar la composición de Permafrost. Integrado en la campaña acumulativa existente, sin cambiar sus plantas, dimensiones, enemigos, progresión ni colisiones.

## Cambios

- Galería: envolvente glacial azul, vetas y aire atrapado; hielo en los pasajes y techo; madera escarchada en costillas, cubiertas secas y detalles náuticos. Se mantienen barcos, anclas, bomba, drenajes y braseros.
- Observatorio: hielo mineral con sustrato de pizarra, abanicos de escarcha y carámbanos; se conserva el planetario y el bronce astronómico.
- Cripta: hielo sepulcral oscuro, piedra enterrada y crecimientos congelados alrededor de los límites de las salas; tumbas, sellos y trono conservados.
- Permafrost: materiales originales de paredes/suelos/techo y estructura conservados; solo acentos minerales espaciados.
- Alas opcionales y retornos reciben la misma familia de materiales que su mazmorra. Decoración 3D sin colisión; las puertas se dejan libres mediante las direcciones de acceso del plano.
- Shader PBR opaco propio con variación espacial, inclusiones, fracturas y escarcha, sin necesidad de transparencias ordenadas ni refracción de pantalla. No es simulación física de hielo translúcido. No se alteran shaders originales, materiales compartidos del exterior ni globales URP.

## Verificación ejecutada

- EditMode final `spatial-edit-03`: {edit['counts']['passed']}/{edit['counts']['total']}, omitidas {edit['counts']['skipped']}.
- PlayMode de regresión `spatial-play-02`: {regression['counts']['passed']}/{regression['counts']['total']}. Recorre pasajes, retornos, 12 salas opcionales, mecanismos, jefes, inundación/deshielo, pausa, muerte y Continuar.
- PlayMode final `{playId}`: {play['counts']['passed']}/{play['counts']['total']}, omitidas {play['counts']['skipped']}. Tras sustituir únicamente las líneas periódicas del grano de madera por ruido suave, repite 27 pasajes en ambos sentidos, retornos y capturas de las 28 salas. Verifica shader compatible y sin errores, normales de cristales válidas y ausencia de colliders decorativos. El ajuste de grano no cambia geometría, colisiones ni lógica.
- Capturas actuales: 28 salas principales, comparadas con las capturas de la entrega espacial anterior. Revisión técnica de imágenes separada de aprobación humana.
- Build Windows x64: {build['result']}; {build['errors']} errores, {build['warnings']} advertencias. `{build['path']}`. Las anteriores siguen conservadas.
- Ejecutable real, silencioso, partida aislada: {native['campaign']['passed']} comprobaciones aprobadas, {native['campaign']['failed']} fallidas, {native['campaign']['runtimeErrors']} errores de ejecución; {native['status']['passed']} comprobaciones de estados; {native['repertoire']['patterns']} patrones validados. Las fixtures de prerrequisitos y bajas no equivalen a una partida humana completa.

La primera revisión visual detectó un patrón de grietas excesivamente continuo: se conserva en VisualReview01.json. Se redujeron y fragmentaron las fracturas y se aumentó la variación de madera/pizarra bajo la escarcha; después se repitieron las verificaciones indicadas.

La primera pasada PlayMode dio 7/8. La nueva comprobación de materiales contaba renderizadores originales que el consolidador existente elimina después de combinar las mallas. Se corrigió la fixture para inspeccionar las mallas combinadas y los proxies de colisión conservados, sin alterar el consolidador ni omitir la prueba. El resultado fallido original y su XML se conservan.

Intentos automatizados fallidos conservados: {json.dumps(failed,ensure_ascii=False)}.

## Entrega y límites

[Galería antes/después](Gallery.html), [archivos modificados](ChangedFiles.json), respaldo `.phase-backups/NivoriaGlacialDressing_20261208_01/Manifest.json`.

No hay generaciones externas, paquetes nuevos ni consumo de créditos. Cámara, protagonista, controles y tamaños de modelos conservados. Fase 10 abierta; pendientes aprobación artística, balance humano y perfilado de rendimiento. Las pruebas de Nivoria no certifican los cambios concurrentes de Fase 11.
'''
log=(E/'Native/spatial-native-01/Player.log').read_text(encoding='utf8',errors='replace')
if 'Reduced additional punctual light shadows resolution' in log:report+='\nSe conserva el aviso de reducción de resolución de sombras puntuales para caber en el atlas existente. No se modificó URP global.\n'
(E/'Report.md').write_text(report,encoding='utf8')
forward='<!doctype html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../../../.phase-evidence/NivoriaGlacialDressing_20261208/Gallery.html"><a href="../../../.phase-evidence/NivoriaGlacialDressing_20261208/Gallery.html">Ver decoración glacial</a>'
(D/'Gallery.html').write_text(forward,encoding='utf8');(D/'Report.md').write_text('# Nivoria — decoración glacial\n\n[Informe vigente](../../../.phase-evidence/NivoriaGlacialDressing_20261208/Report.md) · [Galería](Gallery.html).\n',encoding='utf8');(D/'Progress.md').write_text('# Nivoria — decoración glacial integrada\n\n[Informe](Report.md) · [Galería](Gallery.html). Fase 10 abierta; aceptación artística pendiente.\n',encoding='utf8')
for rel in ['Docs/Phase10/RoofIdentity_20261208/Gallery.html','Docs/Phase10/RemainingInteriors_20261208/Gallery.html']:(R/rel).write_text(forward,encoding='utf8')
exe=R/build['path'];exe.parent.joinpath('Jugar-sin-sonido.cmd').write_bytes(b'@echo off\r\ncd /d "%~dp0"\r\nstart "" "%~dp0Edrath.exe" --edrath-quiet\r\n')
p=R/'Docs/DevelopmentRoadmap/CurrentTaskState.json';raw=p.read_bytes();state=json.loads(raw.decode('utf-8-sig'))
state['phase10GlacialDressing20261208']=dict(phase=10,phaseClosed=False,status='Glacial decoration integrated and technically verified; human art review pending',humanArtApproved=False,report='.phase-evidence/NivoriaGlacialDressing_20261208/Report.md',gallery='Docs/Phase10/DungeonLayouts_20261208/Gallery.html',build=build['path'],backup='.phase-backups/NivoriaGlacialDressing_20261208_01/Manifest.json',edit=int(edit['counts']['passed']),play=int(play['counts']['passed']),regressionPlay=int(regression['counts']['passed']),native=native['campaign']['passed'])
state['phase10GlacialDressing20261208']['dateLocal']='2026-12-08'
state['phase10SpatialPlans20261208']['latestGlacialDressing']='phase10GlacialDressing20261208'
assert p.read_bytes()==raw;tmp=p.with_suffix('.glacial.tmp');save(tmp,state);os.replace(tmp,p)
with (R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as f:
    f.write('\n\n### 2026-12-08 — Nivoria glacial decoration\n\nApplied unity-3d-level (render-only trim and preserved collision), unity-debug (fresh Edit/Play/native and actual captures), unity-cli (existing batch Editor workflow), art-asset-registry (authored ice shader and mesh-source revisions). Evidence: .phase-evidence/NivoriaGlacialDressing_20261208. No Git, external generation/credits, packages or global URP/camera changes. Permafrost composition retained. Human art acceptance pending; Fase 10 open.\n')
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as l
lp=R/'ArtDirection/assets.jsonl';records=l.last_by_id(l.load(lp));owners={f['path']:v['id']for v in records.values()for f in v['files']}
ident='nivoria/glacial-dungeon-materials-20261208';updated=set(owners[f]for f in changed if f in owners);updated.add(ident)
for owner in updated:
    v=copy.deepcopy(records[owner]);v.update(ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='candidate',note='Glacial material/dressing revision verified technically; human runtime art review pending');v.pop('approver',None)
    for f in v['files']:
        if f['path'] in changed:f.update(sha256=sha(R/f['path']),bytes=(R/f['path']).stat().st_size)
    if owner==ident:
        extra=list(review.glob('*.png'))+[R/f for f in changed if f not in owners];present={x['path']for x in v['files']}
        for p in extra:
            rel=p.relative_to(R).as_posix()
            if rel not in present:v['files'].append(dict(path=rel,role='preview' if p.suffix=='.png' else 'source',sha256=sha(p),bytes=p.stat().st_size));present.add(rel)
    v['gates']=[dict(name='current-native-checks',value=native['campaign']['passed'],limit=native['campaign']['passed'],**{'pass':True})]
    assert not l.validate(v),l.validate(v);l.append(lp,v,assign_rev=True,expect_rev=records[owner]['rev'])
save(E/'DeliveryIntegrity.json',dict(success=True,executableSha256=sha(exe),phaseClosed=False))
print(json.dumps(dict(success=True,edit=edit['counts']['passed'],play=play['counts']['passed'],native=native['campaign']['passed'],build=build['path'])))
