from pathlib import Path
import json,base64,hashlib
root=Path('ArtDirection/candidates/HybridWardrobe_v001')
folder=sorted(p for p in (root/'Evidence').glob('Collection-*') if p.is_dir() and (p/'Rows.json').exists())[-1]
rows=json.loads((folder/'Rows.json').read_text())['garments']
images={key:'data:image/png;base64,'+base64.b64encode((folder/(key+'.png')).read_bytes()).decode() for key in ['Idle','Walk','Run','Attack']}
html='''<!doctype html><html lang="es"><meta charset="utf-8"><title>Edrath · vestuario por pose</title><style>body{margin:30px auto;max-width:1050px;padding:0 20px;background:#182126;color:#efdfbf;font:18px system-ui}select,button{font:inherit;margin:8px;padding:8px;background:#26343b;color:#efdfbf;border:1px solid #8c7955}canvas{max-width:100%;height:auto;image-rendering:pixelated;background:repeating-conic-gradient(#243137 0% 25%,#202b31 0% 50%) 50%/24px 24px;border:1px solid #807255}label{display:inline-block}p{line-height:1.5}.muted{color:#c6bda8}#directions{font-size:14px}</style><h1>Vestuario integrado de Edrath</h1><p>Capturas del compositor de Unity: 32 prendas, ocho direcciones y cuatro acciones. Esta lámina muestra el fotograma 2; el movimiento completo se revisa dentro del juego.</p><label>Prenda <select id="garment"></select></label><label>Acción <select id="motion"><option>Idle</option><option>Walk</option><option>Run</option><option>Attack</option></select></label><label>Vista <select id="direction"></select></label><p>Izquierda: atuendo original. Derecha: prenda seleccionada.</p><canvas id="comparison" width="960" height="480"></canvas><p id="directions">Todas las vistas de la selección</p><canvas id="all" width="1280" height="160"></canvas><p class="muted">Arte actual preparado por pose. No es una colección redibujada a mano ni una aprobación artística automática. La chaqueta abierta y el abrigo se pueden combinar y teñir desde Ropa y Tintes dentro del juego.</p><script>
const rows=ROWS, sources=IMAGES, count=rows.length, images={};
const names=['Frente','Frente derecha','Derecha','Espalda derecha','Espalda','Espalda izquierda','Izquierda','Frente izquierda'];
rows.forEach((r,i)=>garment.add(new Option(r,i)));names.forEach((r,i)=>direction.add(new Option(r,i)));
garment.value='6';motion.value='Walk';
const loaded=Promise.all(Object.entries(sources).map(([key,url])=>new Promise((resolve,reject)=>{const im=new Image();im.onload=()=>{images[key]=im;resolve()};im.onerror=reject;im.src=url;})));
function draw(){if(!images[motion.value])return;const im=images[motion.value],row=+garment.value,d=+direction.value,ctx=comparison.getContext('2d');ctx.imageSmoothingEnabled=false;ctx.clearRect(0,0,960,480);ctx.drawImage(im,d*160,0,160,160,0,0,480,480);ctx.drawImage(im,d*160,row*160,160,160,480,0,480,480);const a=all.getContext('2d');a.imageSmoothingEnabled=false;a.clearRect(0,0,1280,160);a.drawImage(im,0,row*160,1280,160,0,0,1280,160);document.documentElement.dataset.ready='true';}
[garment,motion,direction].forEach(el=>el.onchange=draw);loaded.then(draw).catch(()=>{document.body.append('No se pudieron leer las capturas integradas.');});
</script></html>'''.replace('ROWS',json.dumps(rows,ensure_ascii=False)).replace('IMAGES',json.dumps(images))
# All source rows are embedded, so moving the HTML cannot break image paths.
output=root/'Review.html';output.write_text(html,encoding='utf-8')
receipt={'passed':len(rows)==32 and len(images)==4,'sourceFolder':folder.as_posix(),'rows':len(rows),'embeddedPngImages':len(images),'htmlSha256':hashlib.sha256(output.read_bytes()).hexdigest(),'noExternalImagePaths':True,'humanArtApproved':False}
(root/'ReviewCheck.json').write_text(json.dumps(receipt,indent=2));print(json.dumps(receipt))

