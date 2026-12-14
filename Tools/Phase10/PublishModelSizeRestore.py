from pathlib import Path
import json,html,re,datetime,hashlib
ROOT=Path('C:/Users/Kevin/EDRARH');E=ROOT/'.phase-evidence/NivoriaModelSizeRestore_20261208';PREVIOUS=ROOT/'.phase-evidence/NivoriaScaleClimate_20261208'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def save(p,x):p.write_text(json.dumps(x,ensure_ascii=False,indent=2),encoding='utf8')
run=read(E/'Runs/restore-play-01/Result.json');assert run['success'] and run['fresh']
started=datetime.datetime.fromisoformat(run['startedUtc'].replace('Z','+00:00')).timestamp()
folders=sorted(p for p in PREVIOUS.glob('Review-*') if (p/'Measures.json').is_file() and (p/'Measures.json').stat().st_mtime>=started)
assert folders;capture=folders[-1];actual=read(capture/'Measures.json');base=PREVIOUS/'Review-20261208T062652342';original=read(base/'Measures.json')
def index(name):return int(re.findall(r'\d+',name)[0])
by_index={index(p['name']):p for p in original['props']};checks=[]
assert len(actual['props'])==len(by_index)==16
for p in actual['props']:
    i=index(p['name']);old=by_index[i];delta=max(abs(p['height']-old['height']),abs(p['width']-old['width']),*(abs(p['position'][a]-old['position'][a]) for a in ['x','y','z']))
    assert delta<.002,(i,delta)
    checks.append(dict(index=i,maxBoundsDeltaMetres=delta,original=old,restored=p))
accepted=read(PREVIOUS/'ChangedFiles.json');protected=[]
for row in accepted['files']:
    if row['path'].endswith(('NivoriaFamilies.cs','NivoriaRegionalActors.cs','WeatheredProp.shader')):
        digest=hashlib.sha256((ROOT/row['path']).read_bytes()).hexdigest();assert digest==row['sha256'];protected.append(row)
save(E/'BaselineComparison.json',dict(success=True,originalBoundsMatched=16,toleranceMetres=.002,checks=checks,acceptedEnemyScaleAndWeatherShaderUnchanged=protected))
names=['Galería de los Náufragos','Observatorio del Cielo Quieto','Fosa del Permafrost','Cripta del Hielo Inmóvil']
page=['<!doctype html><meta charset="utf-8"><title>Nivoria — tamaños originales y color ambiental</title><style>body{background:#111c23;color:#e5edf0;font:17px system-ui;max-width:1500px;margin:30px auto}.pair{display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-bottom:30px}figure{margin:0}img{width:100%}a{color:#9adbe8}</style><h1>Modelos: tamaño original y color ambiental</h1><p>Las medidas y posiciones de los dieciséis modelos coinciden con las anteriores al ajuste de escala. Se conserva el color y la escarcha por ambiente. Los enemigos mantienen el tamaño aprobado.</p>']
for i,name in enumerate(names):
    page.append('<h2>'+html.escape(name)+'</h2>')
    for room in range(3):
        page.append('<div class="pair">')
        for folder,label in [(base,'Medidas originales, antes del color ambiental'),(capture,'Medidas restauradas y color ambiental')]:
            source='../NivoriaScaleClimate_20261208/'+folder.name+f'/Dungeon{i}-Room{room}.png';assert (E/source).is_file();page.append(f'<figure><a href="{source}"><img loading="lazy" src="{source}"></a><figcaption>{label}</figcaption></figure>')
        page.append('</div>')
(E/'Gallery.html').write_text('\n'.join(page),encoding='utf8')
save(E/'VisualReviewPending.json',dict(captureFolder=capture.relative_to(ROOT).as_posix(),technicalReviewPending=True,humanModelColorApproved=False,humanEnemySizeApproved=True))
build=read(E/'BuildResult.json') if (E/'BuildResult.json').exists() else None
native=read(E/'Native/restore-native-01/Receipt.json') if (E/'Native/restore-native-01/Receipt.json').exists() else None
report='''# Nivoria — restitución del tamaño original de los modelos

El usuario aprobó el tamaño de los enemigos y aclaró que los modelos del escenario debían conservar sus alturas anteriores, cambiando únicamente su integración cromática con el ambiente.

Se restituyen las dimensiones originales de los dieciséis modelos (9/8 m en cámaras y 7 m en depósitos, según su ubicación anterior) y sus posiciones originales. Se conservan los materiales locales de color y escarcha, los mapas PBR y las escalas aprobadas de las seis familias y cuatro jefes. No se modifican los sprites, sus recortes, el protagonista ni la cámara.

La comparación con las medidas reales anteriores confirma las dieciséis alturas, anchuras y centros dentro de 2 mm; se conservan las geometrías y el escalado uniforme. El shader climático y los scripts de escalas enemigas conservan exactamente sus hashes de la entrega aprobada.

'''
edit=read(E/'Runs/restore-edit-01/Result.json');assert edit['success'];report+=f'- EditMode actual: {edit["counts"]["passed"]}/{edit["counts"]["total"]}.\n- PlayMode actual: {run["counts"]["passed"]}/{run["counts"]["total"]}; incluye medidas, capturas y los cuatro recorridos físicos con pausa, muerte, recompensas y Continuar.\n'
if build:report+=f'- Build Windows x64: {build["result"]}, {build["errors"]} errores y {build["warnings"]} advertencias; las advertencias CS0618 de Fase 7 permanecen documentadas en BuildMessages.txt. `{build["path"]}`.\n'
if native:report+=f'- Ejecutable: {native["campaign"]["passed"]} comprobaciones aprobadas, {native["campaign"]["failed"]} fallidas, {native["campaign"]["runtimeErrors"]} errores de ejecución.\n'
report+='\n[Comparación antes/después](Gallery.html) · [Medidas independientes anteriores y actuales](BaselineComparison.json).\n\nLa reducción de los modelos de la entrega previa queda descartada por corrección del usuario. Sus evidencias y builds se conservan como historial. Fase 10 abierta; revisión artística del color y balance humano pendientes. Sin nuevas generaciones ni gasto de créditos Tripo.\n'
(E/'Report.md').write_text(report,encoding='utf8')
print(json.dumps(dict(success=True,capture=capture.relative_to(ROOT).as_posix(),restoredModels=16)))
