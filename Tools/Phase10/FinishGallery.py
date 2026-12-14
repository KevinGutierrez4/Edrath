import html,json,sys
from pathlib import Path
root=Path('ArtDirection/candidates/NivoriaFinish_v001');native=root/'Evidence'/sys.argv[1];out=root/'Gallery.html'
if out.exists():raise SystemExit('Preserve prior gallery')
comparison=json.loads((root/'Evidence/PerformanceComparison.json').read_text())
cards=[]
for p in sorted(native.glob('*.png'),key=lambda p:p.stat().st_mtime):
 rel=p.relative_to(root).as_posix();name=html.escape(p.stem.replace('-',' '));cards.append(f'<figure><a href="{rel}"><img loading="lazy" src="{rel}" alt="{name}"></a><figcaption>{name}</figcaption></figure>')
refs=[]
for name in ['KitReference','Families','BossPoses','FamilyWalk']:
 rel='Art/'+name+'.png';refs.append(f'<figure><a href="{rel}"><img loading="lazy" class="sheet" src="{rel}"></a><figcaption>{name} — referencia o atlas, pendiente de aceptación humana</figcaption></figure>')
rows=[]
for label,row in comparison['situations'].items():
 a,b=row['disabled'],row['enabled'];counter='Render/SRP Batcher Draw Calls Count';ca=a['counters'].get(counter,{}).get('median','n/d');cb=b['counters'].get(counter,{}).get('median','n/d')
 rows.append(f'<tr><td>{label}</td><td>{a["frameMs"]["median"]:.2f}</td><td>{b["frameMs"]["median"]:.2f}</td><td>{ca}</td><td>{cb}</td></tr>')
page='''<!doctype html><html lang="es"><meta charset="utf-8"><title>Nivoria — entrega regional</title><style>body{margin:2rem auto;max-width:1500px;padding:0 1rem;background:#121c24;color:#e7e5d9;font:18px system-ui}h1,h2{color:#bbdfed}p{max-width:1000px;line-height:1.5}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(400px,1fr));gap:20px}figure{margin:0;background:#1d2b35;padding:12px}img{width:100%;height:auto}.sheet{max-height:700px;object-fit:contain}figcaption{padding:.6em 0;font-size:15px}a{color:#acdced}td,th{border:1px solid #52636c;padding:.7em}table{border-collapse:collapse;margin:1em 0}</style><h1>Nivoria — candidata de entrega</h1><p>Capturas del ejecutable acumulativo real. Las imágenes de cámara no incluyen el Canvas Overlay; interfaz, sonido, naturalidad y dificultad requieren revisión dentro del juego. Fase 10 abierta a aceptación humana; Fase 11 sin iniciar.</p><h2>Medición del ejecutable</h2><p>Misma build Windows de desarrollo, sin agrupación y con agrupación. Medianas de tres ventanas de 90 frames, tras 30 frames de calentamiento por ventana. Son mediciones diagnósticas por lotes, separadas de una certificación de FPS en ventana.</p><table><tr><th>Situación</th><th>Intervalo sin agrupar (ms)</th><th>Intervalo agrupado (ms)</th><th>SRP draw calls sin agrupar</th><th>SRP draw calls agrupados</th></tr>'''+''.join(rows)+'</table><h2>Recorrido real</h2><div class="grid">'+''.join(cards)+'</div><h2>Láminas conjuntas</h2><p>La lámina de doce objetos es referencia artística. La geometría del juego se construyó localmente; no representa una conversión de Tripo.</p><div class="grid">'+''.join(refs)+'</div></html>'
out.write_text(page,encoding='utf-8');print(json.dumps({'gallery':str(out),'nativeCaptures':len(cards),'referenceSheets':len(refs)}))
