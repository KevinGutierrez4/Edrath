import hashlib, json, os, html
from pathlib import Path
import xml.etree.ElementTree as ET

root=Path(__file__).resolve().parents[2]
report=root/'Docs/Phase10/AttackMotion_20261206'
evidence=report/'Evidence'
runs=root/'ArtDirection/candidates/NivoriaFinish_v001/Evidence'
out=evidence/'VerificationSummary.json'
if out.exists(): raise SystemExit('Preserve prior verification summary')
records=[]
for receipt in sorted(runs.glob('enemy-motion-*/NativeResult.json')):
    data=json.loads(receipt.read_text(encoding='utf-8-sig'))
    data['failures']=[]
    xml=receipt.parent/'results.xml'
    if xml.exists():
        for test in ET.parse(xml).iter('test-case'):
            if test.get('result')!='Passed': data['failures'].append({'name':test.get('name'),'message':test.findtext('failure/message')})
    records.append(data)
gate=json.loads((evidence/'BuildGate.json').read_text(encoding='utf-8-sig'))
changed=[]
for item in gate['sources']:
    actual=hashlib.sha256((root/item['path']).read_bytes()).hexdigest()
    if actual!=item['sha256']: changed.append(item['path'])
if changed: raise SystemExit('Sources changed: '+str(changed))
native=json.loads((runs/'native13-receipt.json').read_text(encoding='utf-8-sig'))
if not native['success']: raise SystemExit('Native acceptance failed')
build=json.loads((evidence/'edrath-f10-cumulative-20261206-11-build/NativeResult.json').read_text(encoding='utf-8-sig'))
if not build['success']: raise SystemExit('Build failed')
play=json.loads((runs/'enemy-motion-play01/NativeResult.json').read_text(encoding='utf-8-sig'))
if not play['success']: raise SystemExit('Final PlayMode failed')
launch=json.loads((runs/'enemy-motion-play01/Launch.json').read_text(encoding='utf-8-sig'))
candidates=[p for p in runs.glob('Campaign-*/EnemyPolish/Bosses-2.png') if p.stat().st_mtime>=__import__('datetime').datetime.fromisoformat(launch['startedUtc'].replace('Z','+00:00')).timestamp()]
capture=max(candidates,key=lambda p:p.stat().st_mtime).parent
summary={'runs':records,'build':build,'native':native,'priorNativeFailures':[json.loads((runs/(name+'-receipt.json')).read_text(encoding='utf-8-sig')) for name in ['native11','native12']],'pinnedSources':len(gate['sources']),'postNativeSourceChanges':changed,'captureFolder':capture.relative_to(root).as_posix(),'humanArtApproved':False,'phase10Closed':False,'phase11Started':False}
out.write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8')
cards=[]
for prefix,titles in [('Families',['Familias: reposo','Familias: paso A','Familias: paso B']),('Bosses',['Jefes: reposo','Jefes: preparacion','Jefes: ejecucion']),('FamilyAttacks',['Familias: referencia','Familias: preparacion propia','Familias: ejecucion propia'])]:
    for i,title in enumerate(titles):
        file=capture/f'{prefix}-{i}.png';relative=os.path.relpath(file,report).replace('\\','/')
        cards.append(f'<h2>{html.escape(title)}</h2><a href="{relative}"><img src="{relative}"></a>')
for file in sorted(capture.parent.glob('*visible.png')):
    relative=os.path.relpath(file,report).replace('\\','/')
    cards.append(f'<h2>{html.escape(file.stem)}</h2><img src="{relative}">')
page='<!doctype html><meta charset="utf-8"><title>Edrath - enemigos de Nivoria</title><style>body{background:#141a20;color:#ddd;font:17px system-ui;max-width:1400px;margin:32px auto}img{width:100%;height:auto;border:1px solid #596776}a{color:#a8d7ff}</style><h1>Nivoria: recortes y escalas</h1><p>Capturas reales de Unity. Ocho vistas por fila. Familias: caballero, espectro, gusano, coloso, sacerdote, lobo. Jefes: Capitan, Astronoma, gusano del Abismo, Reina. Camara de revision separada; no cambia la camara de juego. Candidato pendiente de aceptacion humana.</p><p><a href="ImplementationReport.md">Informe y resultados</a></p>'+''.join(cards)
from GalleryLayout import comfortable_gallery
(report/'Gallery.html').write_text(comfortable_gallery(page),encoding='utf-8')
print(json.dumps({'summary':str(out),'captureFolder':summary['captureFolder'],'pinnedSources':len(gate['sources']),'changes':changed}))
