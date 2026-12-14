"""Publish fresh real-contact evidence; retain the old videos as explicitly labelled design references."""
from pathlib import Path
from html import escape
import json,sys,shutil
r=Path(__file__).resolve().parents[2];b=r/'Docs/CombatRepertoire_20261207';run=sys.argv[1]
receipt=json.loads((b/'Runs'/run/'Result.json').read_text(encoding='utf-8-sig'));assert receipt['success'] and not receipt['changedSources']
results=[]
for p in (b/'Combat').glob('*/Result.json'):
 data=json.loads(p.read_text())
 if data['success'] and len(data['cases'])==85 and p.stat().st_mtime >= __import__('datetime').datetime.fromisoformat(receipt['startedUtc'].replace('Z','+00:00')).timestamp():results.append((p,data))
assert len(results)==1,results
file,data=results[0];folder=file.parent;overlayCases={};overlayFolders={}
if len(sys.argv)>2:
 overlayReceipt=json.loads((b/'Runs'/sys.argv[2]/'Result.json').read_text(encoding='utf-8-sig'));assert overlayReceipt['success'] and not overlayReceipt['changedSources']
 for candidate in (b/'Combat').glob('*/Result.json'):
  overlay=json.loads(candidate.read_text())
  if overlay['success'] and candidate.stat().st_mtime>=__import__('datetime').datetime.fromisoformat(overlayReceipt['startedUtc'].replace('Z','+00:00')).timestamp():
   for row in overlay['cases']:overlayCases[row['pattern']]=row;overlayFolders[row['pattern']]=candidate.parent
board=json.loads((r/'Assets/Game/Resources/EnemyRepertoires_v001.json').read_text(encoding='utf-8'));cases={x['pattern']:x for x in data['cases']};groups=[]
for subject in board['items']:
 cards=[]
 for move in subject['actions']:
  case=overlayCases.get(move['pattern'],cases[move['pattern']]);caseFolder=overlayFolders.get(move['pattern'],folder);assert case['passed']
  images=[]
  for suffix,label in [('Windup','Preparacion real'),('Contact','Contacto real')]:
   p=caseFolder/(move['pattern']+'-'+suffix+'.png');assert p.exists();src=p.relative_to(b).as_posix();images.append('<a href="'+src+'"><img loading="lazy" src="'+src+'" alt="'+label+'"><span>'+label+'</span></a>')
  cards.append('<article><h3>'+escape(move['name'])+' <small>Fase '+str(move['phase'])+'</small></h3><p>'+escape(move['rule'])+'</p><div class="images">'+''.join(images)+'</div><p class="stats">Verificado: '+str(case['offers'])+' impactos ofrecidos · '+format(case['healthLost'],'.2f')+' vida perdida por el objetivo de prueba · '+str(case['maxVertices'])+' vertices maximos.</p><p>Respuesta: '+escape(move['response'])+'</p></article>')
 groups.append('<details open data-name="'+escape(subject['name'].lower(),quote=True)+'"><summary>'+escape(subject['name'])+' · '+str(len(cards))+' ataques</summary>'+''.join(cards)+'</details>')
page='''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Edrath · 85 ataques integrados</title><style>body{background:#111b23;color:#e3ecf0;font:16px/1.5 system-ui;margin:30px auto;max-width:1250px;padding:20px}a{color:#a0dcff}summary{font-size:24px;cursor:pointer}details{margin:24px 0;padding:15px;border:1px solid #496573;border-radius:10px}article{border-top:1px solid #3c505b;padding:18px 0}h3{font-size:20px}small,.stats{color:#adc6ce}.images{display:flex;gap:12px}.images a{width:50%}img{width:100%;height:auto}span{display:block}input{font:inherit;padding:8px;width:min(90%,500px);background:#22333e;color:white;border:1px solid #668494}</style><h1>85 ataques integrados en combate real</h1><p>20 enemigos. Tres ataques por familia, cuatro para el Guardian y tres por fase de cada jefe. Efectos 3D y pruebas sin sonido.</p><p>Estas capturas usan el controlador, NavMesh, colliders, vida y defensa reales en el escenario de comprobacion de combate. La integracion en la campana acumulativa se verifica por separado. La vida perdida depende del equipo y la proteccion del protagonista de prueba; un impacto ofrecido puede ser rechazado por invulnerabilidad.</p><p><a href="ImplementationReport.md">Informe y limitaciones</a> · <a href="../CombatAttackVideoGallery_20261206/Gallery-v6.html">Videos de diseno (ralentizados y sin sonido)</a></p><p>Revision visual y balance humano en juego pendientes. Las capturas no son una medicion de rendimiento.</p><input id="q" placeholder="Buscar enemigo o ataque" aria-label="Buscar">'''+''.join(groups)+'''<script>document.getElementById('q').addEventListener('input',e=>{const q=e.target.value.toLocaleLowerCase();for(const d of document.querySelectorAll('details')){let n=0;for(const a of d.querySelectorAll('article')){a.hidden=!(a.textContent.toLocaleLowerCase().includes(q)||d.dataset.name.includes(q));if(!a.hidden)n++;}d.hidden=n===0;if(q)d.open=true;}});</script></html>'''
(b/'Gallery.html').write_text(page,encoding='utf-8')
old=r/'Docs/CombatAttackVideoGallery_20261206/Gallery.html';archive=old.with_name('Gallery-v6.html')
if not archive.exists():shutil.copyfile(old,archive)
text=old.read_text(encoding='utf-8');banner='<div style="padding:20px;background:#173e40;border:1px solid #64b8ab"><strong>Los 85 ataques ya tienen integracion de combate.</strong> <a href="../CombatRepertoire_20261207/Gallery.html">Ver las pruebas reales y capturas nuevas</a>. Estos videos conservan la cadencia lenta de la revision de diseno.</div>'
assert 'Los 85 ataques ya tienen integracion de combate.' not in text
position=text.find('>',text.find('<body'))+1;assert position>0;text=text[:position]+banner+text[position:];old.write_text(text,encoding='utf-8')
(b/'GalleryReceipt.json').write_text(json.dumps({'success':True,'run':run,'caseResult':file.relative_to(r).as_posix(),'verifiedPatterns':85,'images':170,'scope':'Real runtime components in diagnostic arena, separate cumulative campaign integration and native receipts; old videos remain design studies.'},indent=2),encoding='utf-8');print(json.dumps({'patterns':85,'images':170,'folder':str(folder)}))
