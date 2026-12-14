from pathlib import Path
import json, html

root=Path('C:/Users/Kevin/EDRARH')
doc=root/'Docs/Phase10/SettlementPolish_20261207'
folders=[p.parent for p in (doc/'Evidence').glob('*/Settlement.json') if json.loads(p.read_text(encoding='utf-8')).get('success')]
if not folders:
    raise SystemExit('Successful current capture required')
folder=sorted(folders)[-1]
before=root/'Docs/Phase10/Settlement_20261207/Evidence/Campaign-20261207T084132703'
parts=['''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Nivoria · Asentamientos mejorados</title><style>body{margin:32px auto;max-width:1400px;background:#131e25;color:#e4e6e5;font:18px system-ui;padding:0 20px}h1,h2{color:#efcf9b}img{width:100%;display:block;border-radius:8px}section{margin:36px 0}.pair{display:grid;grid-template-columns:1fr 1fr;gap:16px}figure{margin:0}figcaption{padding:12px;color:#cbd7dc}a{color:#e6c58a}@media(max-width:850px){.pair{grid-template-columns:1fr}}</style><h1>Nivoria · Poblado y refugios</h1><p>Capturas reales de Unity. Caminos suaves, toldos curvos, muebles completos, suministros apoyados en el terreno y tres fogatas 3D. Las vistas comparativas usan la misma posición de cámara; los habitantes pueden estar en otros puntos de sus rutas.</p><p><a href="ImplementationReport.md">Informe y verificación</a> · <a href="../../../Builds/Windows/edrath-f10-settlement-cumulative-20261207-02/Jugar-sin-sonido.cmd">Build nueva sin sonido</a></p>''']
for name,title in [('Town-overview','Composición del poblado'),('Town-mainstreet','Plaza y caminos'),('Town-market','Mercado')]:
    old='../Settlement_20261207/'+(before/(name+'.png')).relative_to(root/'Docs/Phase10/Settlement_20261207').as_posix()
    new=(folder/(name+'.png')).relative_to(doc).as_posix()
    parts.append(f'<section><h2>{title}</h2><div class="pair"><figure><img src="{old}"><figcaption>Anterior: build 01</figcaption></figure><figure><img src="{new}"><figcaption>Mejorado: build 02</figcaption></figure></div></section>')
for i,title in [(2,'Refugio de abastecimiento'),(3,'Refugio de la expedición del norte')]:
    src=(folder/f'Refuge-{i}.png').relative_to(doc).as_posix()
    parts.append(f'<section><h2>{title}</h2><img src="{src}"></section>')
parts.append('<p>Los servicios, el guardado y las rutas pertenecen a la campaña acumulativa. La revisión artística humana sigue pendiente.</p></html>')
(doc/'Gallery.html').write_text('\n'.join(parts),encoding='utf-8')
print(folder.relative_to(root).as_posix())
