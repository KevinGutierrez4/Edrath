from pathlib import Path
from PIL import Image, ImageDraw
import json, hashlib
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/ExteriorIntegration_20261206_01'
run=json.loads((doc/'Runs/cinematic-exterior-integration-play-03/Result.json').read_text())
assert run['fresh'] and int(run['counts']['passed'])==4 and int(run['counts']['failed'])==1
sources=[p for p in (doc/'Play').iterdir() if (p/'Result.json').exists() and len(list(p.glob('D*-GameCamera.png')))==4 and (p/'Result.json').stat().st_mtime>__import__('datetime').datetime.fromisoformat(run['startedUtc'].replace('Z','+00:00')).timestamp()]
assert len(sources)==1,sources
source=sources[0];before=source;captures=doc/'Captures';captures.mkdir(exist_ok=True)
native=doc/'PlayerCheck';use_native=all((native/f'D{i}-BeforeY35.png').exists() and (native/f'D{i}-Y35.png').exists() for i in range(1,5))
manifest=[];parts=['<!doctype html><html lang="es"><meta charset="utf-8"><title>Entradas de Veldrath</title><style>body{font:17px system-ui;background:#10191c;color:#e8e2cf;max-width:1400px;margin:auto;padding:24px}a{color:#d3bc78}img{max-width:100%;height:auto}figure{margin:24px 0}summary{padding:14px;background:#263c32;cursor:pointer}</style><h1>Exteriores integrados — suelo, materiales y ambiente</h1><p>6 diciembre 2026. Capturas de la cámara del juego; sin retoque artístico. <a href="Report.md">Informe y pruebas</a>. Revisión humana pendiente.</p>']
names=['Raíces del Primer Lamento','Arboleda de los Susurros','Catacumbas del Polen Negro','Santuario de las Raíces']
for i,name in enumerate(names,1):
    sheet=Image.new('RGB',(1440,429),(14,22,23));draw=ImageDraw.Draw(sheet)
    pair=[native/f'D{i}-BeforeY35.png',native/f'D{i}-Y35.png'] if use_native else [before/f'D{i}-Before.png',source/f'D{i}-GameCamera.png']
    for col,p in enumerate(pair):
        im=Image.open(p).convert('RGB');im.thumbnail((720,405));sheet.paste(im,(720*col,24));draw.text((720*col+12,6),'ANTES' if col==0 else 'DESPUES',fill=(232,224,200))
        manifest.append({'path':str(p.relative_to(root)).replace('\\','/'),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
    sheet.save(captures/f'D{i}-BeforeAfter.png');parts.append(f'<h2>{name}</h2><img src="Captures/D{i}-BeforeAfter.png" alt="Antes y después de la entrada {i}"><details><summary>Capturas completas y vista lateral</summary>')
    if use_native:
        for suffix in ['BeforeY35','Y35']:parts.append(f'<figure><a href="PlayerCheck/D{i}-{suffix}.png"><img loading="lazy" src="PlayerCheck/D{i}-{suffix}.png" alt="{name}: {suffix}"></a></figure>')
    else:
        for suffix in ['GameCamera','Oblique']:parts.append(f'<figure><a href="Play/{source.name}/D{i}-{suffix}.png"><img loading="lazy" src="Play/{source.name}/D{i}-{suffix}.png" alt="{name}: {suffix}"></a></figure>')
    parts.append('</details>')
if (doc/'PlayerCheck/NativeResult.json').exists():
    parts.append('<h2>Ejecutable acumulativo real</h2><p>Partida de diagnóstico aislada; aproximación con el motor real. Capturas fuera de pantalla en segundo plano.</p>')
    for i in range(1,5):
        parts.append(f'<h3>Exterior {i}</h3>')
        for suffix in ['FarY0','FarY35','Y0','Y35']: parts.append(f'<figure><a href="PlayerCheck/D{i}-{suffix}.png"><img loading="lazy" src="PlayerCheck/D{i}-{suffix}.png" alt="Exterior {i}, {suffix} en el ejecutable"></a></figure>')
parts.append('<p>Las pruebas de recorrido usan relocalización explícita entre sectores y caminata real por los caminos. El acceso E, descanso, guardado, carga y retorno se verifican por separado; no se atribuyen victorias ficticias.</p></html>')
(doc/'Gallery.html').write_text(''.join(parts),encoding='utf-8');(doc/'CaptureManifest.json').write_text(json.dumps({'finalSource':'PlayerCheck' if use_native else source.name,'views':manifest},indent=2),encoding='utf-8')
print(json.dumps({'source':source.name,'comparisons':4}))
