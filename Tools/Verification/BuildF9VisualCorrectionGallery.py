"""Index existing evidence; never generate or relabel screenshots as new game runs."""
from pathlib import Path
import html,json
ROOT=Path(__file__).resolve().parents[2]
E=ROOT/'Docs/Phase9/Evidence/VisualGameplayCorrections_20261125_01'
OUT=ROOT/'Docs/Phase9/VisualGameplayCorrectionsReview'
OUT.mkdir(exist_ok=True)
parts=['''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Veldrath · revisión visual y jugable</title><style>body{margin:auto;max-width:1440px;padding:24px;font:17px system-ui;background:#121d20;color:#e3dfce}a{color:#a6d4c8}img{max-width:100%;height:auto;background:#142021}summary{padding:16px;background:#273e38;cursor:pointer}figure{margin:18px 0}figcaption{font-size:14px;overflow-wrap:anywhere}.pair{display:grid;grid-template-columns:1fr 1fr;gap:14px}@media(max-width:800px){.pair{grid-template-columns:1fr}}</style><h1>Veldrath · correcciones visuales y jugables</h1><p>25/11/2026 · En curso. Sin aprobación visual humana ni cierre de F9. <a href="../VeldrathVisualAndGameplayCorrectionsReport.md">Informe, pruebas y límites</a>.</p><p>Capturas reales de Unity con cámara temporal, sin niebla solo para inspeccionar geometría. No son capturas de ventana, un recorrido manual ni una nueva ejecución por incluirlas aquí. El Editor restaura la escena guardada.</p>''']
sets=[p for p in E.iterdir() if p.is_dir() and list(p.glob('*.png'))]
for stage in sets:
    images=sorted(stage.glob('*.png'))
    parts.append(f'<details><summary>{html.escape(stage.name)} · {len(images)} imágenes</summary>')
    for p in images:
        uri='../Evidence/'+p.relative_to(ROOT/'Docs/Phase9/Evidence').as_posix()
        parts.append(f'<figure><a href="{html.escape(uri)}"><img loading="lazy" src="{html.escape(uri)}" alt="{html.escape(stage.name+" · "+p.stem)}"></a><figcaption>{html.escape(stage.name+" / "+p.name)}</figcaption></figure>')
    parts.append('</details>')
parts.append('</html>')
(OUT/'index.html').write_text(''.join(parts),encoding='utf-8')
(OUT/'index.json').write_text(json.dumps({'status':'in-progress','scope':'Index of existing files only; no execution or artistic approval inferred','sets':{p.name:len(list(p.glob('*.png'))) for p in sets}},indent=2),encoding='utf-8')
print(json.dumps({'sets':{p.name:len(list(p.glob('*.png'))) for p in sets}}))
