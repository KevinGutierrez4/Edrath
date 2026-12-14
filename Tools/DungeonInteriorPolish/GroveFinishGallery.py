from pathlib import Path
from PIL import Image, ImageDraw
import json, hashlib
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/GroveFinish_20261205_01'
sources=sorted([p for p in (doc/'Journeys').iterdir() if len(list(p.glob('Room*-Y*.png')))==32],key=lambda p:p.name)
source=sources[-1];out=doc/'Captures';out.mkdir(exist_ok=True);manifest=[]
parts=['<!doctype html><html lang="es"><meta charset="utf-8"><title>Arboleda — acabado de las cuatro zonas</title><style>body{background:#101719;color:#e9e2cd;font:17px system-ui;max-width:1400px;margin:auto;padding:24px}img{max-width:100%;height:auto}a{color:#d5bd7a}summary{padding:16px;background:#26362d;cursor:pointer}figure{margin:24px 0}</style><h1>Arboleda — suelo, dosel, luz y ambiente</h1><p>Capturas reales mediante la cámara existente. <a href="Report.md">Informe, pruebas y límites</a>. Arte candidato; sin aprobación humana ni nueva build.</p>']
for room in range(4):
 sheet=Image.new('RGB',(1280,768),(15,22,23));draw=ImageDraw.Draw(sheet)
 for i,yaw in enumerate(range(0,360,45)):
  p=source/f'Room{room}-Y{yaw}.png';im=Image.open(p).convert('RGB').resize((640,360));x=(i%2)*640;y=(i//2)*192
  small=im.resize((320,180));x=(i%4)*320;y=(i//4)*384;sheet.paste(small,(x,y+24));draw.text((x+8,y+6),f'Camara {room+1} / {yaw} grados',fill=(230,220,186))
  crop=Image.open(p).crop((430,360,850,540)).resize((320,180));sheet.paste(crop,(x,y+204));manifest.append({'path':str(p.relative_to(root)).replace('\\','/'),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
 sheet.save(out/f'Room{room}-EightViews.png');parts.append(f'<h2>Camara {room+1}</h2><img src="Captures/Room{room}-EightViews.png" alt="Ocho vistas y detalles de suelo"><details><summary>Capturas completas</summary>')
 for yaw in range(0,360,45):parts.append(f'<figure><img loading="lazy" src="Journeys/{source.name}/Room{room}-Y{yaw}.png" alt="Camara{room+1}, {yaw} grados"></figure>')
 parts.append('</details>')
before=root/'Docs/Phase9/GroveGround_20261205_01/Journeys/20261205T171538670'
for yaw in [0,90,180,270]:
 sheet=Image.new('RGB',(1280,744),(15,22,23));draw=ImageDraw.Draw(sheet)
 for i,p in enumerate([before/f'Room1-Y{yaw}.png',source/f'Room1-Y{yaw}.png']):
  im=Image.open(p).convert('RGB').resize((640,360));sheet.paste(im,(i*640,24));draw.text((i*640+12,7),'ANTES' if i==0 else 'DESPUES',fill=(230,220,186));sheet.paste(Image.open(p).crop((180,180,1100,650)).resize((640,360)),(i*640,384))
 sheet.save(out/f'BeforeAfter-Y{yaw}.png');parts.append(f'<h2>Antes / despues — {yaw} grados</h2><img loading="lazy" src="Captures/BeforeAfter-Y{yaw}.png" alt="Comparacion de apoyos y suelo">')
parts.append('<p>Detalles recortados de capturas; los archivos completos conservan su escala y procedencia. Relocalizacion diagnostica entre salas; las caminatas y el combate se verifican por separado.</p></html>');(doc/'Gallery.html').write_text(''.join(parts),encoding='utf-8');(doc/'CaptureManifest.json').write_text(json.dumps({'source':source.name,'views':manifest},indent=2),encoding='utf-8');print(json.dumps({'source':source.name,'views':len(manifest)}))
