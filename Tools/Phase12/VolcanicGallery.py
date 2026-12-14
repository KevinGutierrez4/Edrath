"""Write the review gallery only from a run of the redesigned exterior."""
from pathlib import Path
from datetime import datetime, timezone
import json, os, sys
root=Path(__file__).resolve().parents[2]
docs=root/'Docs/Phase12/VolcanicMap'
ev=root/'.phase-evidence/IgnarothStart_20261208'
run=ev/'Runs'/sys.argv[1] if len(sys.argv)>1 else None
folder=None
if run:
    start=datetime.fromisoformat(json.loads((run/'Launch.json').read_text())['startedUtc'].replace('Z','+00:00'))
    end=datetime.fromisoformat(json.loads((run/'Result.json').read_text())['finishedUtc'].replace('Z','+00:00'))
    for result in sorted(ev.glob('Review-*/Result.json')):
        when=datetime.fromtimestamp(result.stat().st_mtime,timezone.utc)
        if start<=when<=end and json.loads(result.read_text())['success']: folder=result.parent
    if not folder: raise ValueError('No completed campaign capture from this run')
def card(title,path):
    link=os.path.relpath(path,docs).replace('\\','/')
    return f'<figure><a href="{link}"><img loading="lazy" src="{link}" alt="{title}"></a><figcaption>{title}</figcaption></figure>'
panels=card('Seis modelos del conjunto volcánico',docs/'Modelos.svg')
if folder:
    for name,title in [('Arrival','Llegada desde Xal’Kora'),('Refuge','Refugio'),('Entrance-0','Minas del Carbón Vivo'),('Entrance-1','Bastión de Obsidiana'),('Entrance-2','Forja de los Juramentos'),('Entrance-3','Corazón de la Caldera'),('ThermalVent','Fumarola')]:
        image=folder/(name+'.png')
        assert image.is_file()
        panels+=card(title,image)
(docs/'Gallery.html').write_text('''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Ignaroth · Exterior volcánico</title><style>body{margin:auto;max-width:1200px;padding:3vw;background:#191719;color:#eee2d5;font:18px system-ui}h1{font:42px Georgia}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(400px,100%),1fr));gap:20px}figure{margin:0;background:#30292a}figure:first-child{grid-column:1/-1}img{display:block;width:100%}figcaption{padding:12px}</style><h1>Ignaroth · Exterior volcánico</h1><main>'''+panels+'</main></html>',encoding='utf-8')
