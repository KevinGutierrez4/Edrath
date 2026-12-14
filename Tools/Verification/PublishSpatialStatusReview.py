"""Publish diagnostic model views only after the corrected, independent-camera capture succeeds."""
import json,html
from pathlib import Path
root=Path(__file__).resolve().parents[2];base=root/'Docs/VFX/AttackIdentity_20261206'
evidence=json.loads((base/'SpatialReview/Latest.json').read_text(encoding='utf-8-sig'))
assert evidence['success'] and len(evidence['images'])==60
board=json.loads((root/'Docs/CombatAttackVideoGallery_20261206/Storyboard.json').read_text(encoding='utf-8'))
models=json.loads((base/'ModelsCreated.json').read_text(encoding='utf-8'))['models'];subjects={s['id']:s for s in board['items']}
cards=[]
for i,m in enumerate(models):
    s=subjects[m['id']];pictures=[]
    for angle in range(3):
        file=root/evidence['folder']/('Model'+str(i)+'-Angle'+str(angle)+'.png');assert file.exists()
        relative=file.relative_to(base).as_posix();pictures.append('<a href="'+relative+'"><img loading="lazy" src="'+relative+'" alt="Vista '+str(angle+1)+' de '+html.escape(s['name'])+'"></a>')
    cards.append('<article><h2>'+html.escape(s['name'])+'</h2><p>'+html.escape(s['actions'][-1]['debuff'])+'</p><div class="views">'+''.join(pictures)+'</div><small>'+str(m['vertices'])+' vértices · '+str(m['triangles'])+' triángulos</small></article>')
page='''<!doctype html><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Edrath · VFX 3D</title><style>body{background:#121b23;color:#e5edf2;font:16px/1.5 system-ui;max-width:1250px;margin:30px auto;padding:15px}a{color:#a8d7ff}article{padding:15px;margin:20px 0;border:1px solid #49616d;border-radius:9px}.views{display:flex;gap:8px}.views a{width:33%}img{width:100%;height:auto}h2{font-size:20px}small{color:#b7c5d1}</style><h1>Veinte identidades de efectos 3D</h1><p>El modelo permanece fijo y la cámara cambia de posición. Son tres vistas de mallas reales, con normales y profundidad. No se usan sprites de efectos, texturas de VFX ni billboards. La cámara de esta revisión es independiente de la del juego.</p><p>Modelos y shader iniciales pendientes de aceptación artística; estas imágenes no certifican rendimiento ni balance. La galería de ataques usa los mismos constructores espaciales en movimiento.</p><p><a href="../../CombatAttackVideoGallery_20261206/Gallery.html">Volver a los ataques en video</a> · <a href="ImplementationReport.md">Implementación y resultados</a></p>'''+''.join(cards)
(base/'SpatialGallery.html').write_text(page,encoding='utf-8')
print(json.dumps({'models':len(models),'images':60,'folder':evidence['folder']}))
