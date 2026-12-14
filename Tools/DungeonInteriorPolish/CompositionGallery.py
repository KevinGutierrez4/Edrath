"""Evidence contact sheets only; source captures and game textures are untouched."""
from pathlib import Path
from PIL import Image, ImageDraw
import json, hashlib, html
root=Path(__file__).resolve().parents[2]
doc=root/'Docs/Phase9/DungeonComposition_20261205_01'
source=doc/'Journeys/20261205T080621625'
out=doc/'Captures';out.mkdir(exist_ok=True)
names=['Primer Lamento','Arboleda de los Susurros','Catacumbas del Polen Negro','Santuario de las Raíces']
manifest=[]
for d,name in enumerate(names,1):
    sheet=Image.new('RGB',(1280,800),(15,22,23));draw=ImageDraw.Draw(sheet)
    for i,yaw in enumerate(range(0,360,45)):
        p=source/f'D{d}-Y{yaw}.png'
        im=Image.open(p).convert('RGB');im.thumbnail((320,180))
        x=(i%4)*320;y=(i//4)*400
        sheet.paste(im,(x,y+28));draw.text((x+8,y+7),f'{name} / {yaw} grados',fill=(230,220,186))
        # A 2x crop of the actor allows checking face/torso readability without inventing pixels.
        crop=Image.open(p).crop((552,252,728,444)).resize((176,192),Image.Resampling.NEAREST)
        sheet.paste(crop,(x+72,y+208))
        manifest.append({'path':str(p.relative_to(root)).replace('\\','/'),'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'dungeon':d,'yaw':yaw})
    sheet.save(out/f'D{d}-EightViews.png')
gallery=['<!doctype html><html lang="es"><meta charset="utf-8"><title>Veldrath — composición de mazmorras</title><style>body{background:#101719;color:#e9e2cd;font:17px system-ui;max-width:1400px;margin:auto;padding:24px}a{color:#d5bd7a}img{max-width:100%;height:auto}figure{margin:24px 0}summary{cursor:pointer;padding:16px;background:#25302d}p{line-height:1.55}</style><h1>Veldrath — acabado de las cuatro mazmorras</h1><p>5 de diciembre de 2026. Capturas reales de PlayMode mediante la cámara existente. No constituyen aprobación artística humana ni una build nueva. <a href="Report.md">Informe, pruebas y límites</a>.</p><p>Ocho vistas por mazmorra; debajo de cada vista, recorte del protagonista a escala entera. Las posiciones se fijan para comparar; el movimiento se comprueba por separado.</p>']
for d,name in enumerate(names,1):
    gallery.append(f'<h2>{html.escape(name)}</h2><figure><a href="Captures/D{d}-EightViews.png"><img src="Captures/D{d}-EightViews.png" alt="Ocho vistas y recortes de {html.escape(name)}"></a></figure><details><summary>Capturas completas</summary>')
    for yaw in range(0,360,45):gallery.append(f'<figure><a href="Journeys/{source.name}/D{d}-Y{yaw}.png"><img loading="lazy" src="Journeys/{source.name}/D{d}-Y{yaw}.png" alt="Vista {yaw} grados"></a><figcaption>{yaw} grados</figcaption></figure>')
    gallery.append('</details>')
gallery.append('<h2>Comparación con la base</h2><p>Mismos sitios y cámara de la fixture visual anterior. Las escenas ya incorporaban el pase previo Living; esta comparación no representa el proyecto original.</p>')
before=root/'Docs/Phase9/DungeonInteriors_20261203_01/Captures/composition-before-20261205T065420092'
after=root/'Docs/Phase9/DungeonInteriors_20261203_01/Captures/composition-material-final-20261205T080758333'
for d,name in enumerate(names,1):
    files=[before/f'D{d}-S1-Y0.png',after/f'D{d}-S1-Y0.png']
    if not all(p.exists() for p in files):continue
    sheet=Image.new('RGB',(1280,752),(15,22,23));dr=ImageDraw.Draw(sheet)
    for i,p in enumerate(files):
        im=Image.open(p).convert('RGB').resize((640,360));sheet.paste(im,(i*640,32));dr.text((i*640+12,10),'ANTES' if i==0 else 'DESPUES',fill=(230,220,186))
        crop=Image.open(p).crop((400,250,880,610)).resize((640,360));sheet.paste(crop,(i*640,392))
    sheet.save(out/f'D{d}-BeforeAfter.png');gallery.append(f'<h3>{html.escape(name)}</h3><img loading="lazy" src="Captures/D{d}-BeforeAfter.png" alt="Antes y después">')
gallery.append('</html>');(doc/'Gallery.html').write_text(''.join(gallery),encoding='utf-8');(doc/'CaptureManifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(json.dumps({'source':source.name,'views':len(manifest),'sheets':len(list(out.glob('*.png')))}))
