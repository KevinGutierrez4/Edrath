"""Create the offline review page from actual catalogue and captured evidence."""
from pathlib import Path
import json
import html
import csv
import sys

ROOT=Path(__file__).resolve().parents[2]
EVIDENCE=ROOT/'Docs/Phase4/Evidence/CartoonFXSelection'
CAPTURE='cfx-capture-20261112-02'

def main():
    catalogue=json.loads((EVIDENCE/'Selection.json').read_text(encoding='utf-8'))
    audit=json.loads((EVIDENCE/'PrefabAudit.json').read_text(encoding='utf-8'))
    metrics=json.loads((EVIDENCE/CAPTURE/'Metrics.json').read_text(encoding='utf-8'))
    measured={m['id']:m for m in metrics['effects']}
    artistic='--artistic' in sys.argv
    if artistic:
        refined=ROOT/'Docs/Phase4/Evidence/CartoonFXArtisticAudit/cfx-art-capture-20261112-02'
        new_metrics=json.loads((refined/'Metrics.json').read_text(encoding='utf8'));measured.update({m['id']:m for m in new_metrics['effects']})
    entries=catalogue['entries']
    for e in entries:
        e['metrics']=measured.get(e['id'],{})
        e['samples']=[80,200,450,850,1400] if e['selected'] else [200]
        e['beforeBase']='../Evidence/CartoonFXSelection/'+CAPTURE+'/'
        e['imageBase']='../Evidence/CartoonFXArtisticAudit/cfx-art-capture-20261112-02/' if artistic and e['selected'] and e.get('decision')!='DESCARTAR' else e['beforeBase']
        for time in e['samples']:
            target=(refined if artistic and e['selected'] and e.get('decision')!='DESCARTAR' else EVIDENCE/CAPTURE)/f"{e['id']}-{time}.png"
            if not target.exists():raise RuntimeError('Missing fresh capture '+e['title'])
    output=ROOT/'Docs/Phase4/CartoonFXGallery';output.mkdir(parents=True,exist_ok=True)
    data=json.dumps(entries,ensure_ascii=False).replace('<','\\u003c')
    page=r'''<!doctype html>
<html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Edrath · Archivo de efectos</title>
<style>
:root{color-scheme:dark;--bg:#0e141a;--panel:#182128;--line:#34414a;--ink:#e9e5da;--muted:#abb9bc;--gold:#cfb080}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:17px/1.5 system-ui,sans-serif}main{max-width:1600px;margin:auto;padding:40px 34px 80px}a{color:var(--gold)}header{border-top:2px solid var(--gold);padding:28px 0 32px;display:grid;grid-template-columns:1fr auto;gap:28px}h1{font:54px/1.1 Georgia,serif;margin:10px 0 18px}h2{font:30px/1.15 Georgia,serif;margin:0 0 12px}.eyebrow{color:var(--gold);letter-spacing:.17em;font-size:13px}.muted,small{color:var(--muted)}p{max-width:920px}.status{border:1px solid var(--line);padding:15px 22px;align-self:start;color:var(--gold);font-size:14px}.toolbar{position:sticky;top:0;z-index:2;background:#182128f5;border:1px solid var(--line);padding:16px;display:flex;gap:16px;flex-wrap:wrap;align-items:center;margin:8px 0 24px}select,input,button,textarea{font:inherit;color:var(--ink);background:#22303a;border:1px solid #4c5e69;border-radius:3px;padding:10px 13px}button{cursor:pointer}button:hover,button.active{border-color:var(--gold);color:var(--gold)}input{flex:1;min-width:180px}#grid{display:grid;grid-template-columns:1fr 1fr;gap:24px}.card{border:1px solid var(--line);background:var(--panel);padding:24px;min-width:0}.card .category{font-size:12px;color:var(--gold);letter-spacing:.1em;margin-bottom:8px}.legends{display:flex;justify-content:space-around;font-size:13px;color:var(--muted);padding:12px 0 8px;border-top:1px solid var(--line)}.preview{overflow:hidden;background:#0e141a;aspect-ratio:8/3}.preview img{display:block;width:100%;height:auto}.discard .preview{aspect-ratio:4/3}.discard .preview img{width:200%;max-width:none}.frames{display:flex;gap:6px;flex-wrap:wrap;margin-top:12px}.frames button{padding:7px 10px;font-size:13px}.path{font-size:12px;word-break:break-all;margin-top:16px}.facts{display:flex;gap:14px;flex-wrap:wrap;font-size:14px;margin:15px 0}.swatch{display:inline-block;width:15px;height:15px;vertical-align:middle;border:1px solid #ddd9}.reason{font-size:15px;color:var(--muted)}textarea{width:100%;height:72px;font-size:14px;margin-top:12px}.intro{display:grid;grid-template-columns:1fr 1fr;gap:24px;margin-bottom:28px}.intro img{width:100%;border:1px solid var(--line)}details{margin:18px 0;padding:16px;border:1px solid var(--line)}footer{margin-top:36px;color:var(--muted)}@media(max-width:950px){#grid,.intro{grid-template-columns:1fr}header{display:block}h1{font-size:42px}.status{display:inline-block}}
</style><main>
<header><div><div class="eyebrow">EDRATH · EL ÚLTIMO MANDATO / FASE 4</div><h1>Archivo de efectos</h1><p class="muted">Estudio 01 · Cartoon FX Remaster Free R 1.5.1. Biblioteca de 65 prefabs; 24 candidatos adaptados para revisar su escala, color y legibilidad junto al Pixel Art existente.</p></div><div class="status">SELECCIÓN PROVISIONAL<br>ACEPTACIÓN ARTÍSTICA PENDIENTE</div></header>
<section class="intro"><div><h2>Una biblioteca para elegir</h2><p>Izquierda: original. Derecha: adaptación. Las dos vistas usan la misma óptica y una referencia estática de 1,65 m. Las imágenes muestran momentos de la simulación real, con semilla fija; pulsa los tiempos para comparar.</p><p>La galería de Unity permite reproducir, pausar, reiniciar y ajustar escala, color y ventana de emisión. Ningún efecto está conectado al combate.</p><p><a href="../CartoonFXRemasterSelectionReport.md">Informe técnico</a> · <a href="../Evidence/CartoonFXSelection/Selection.json">Catálogo y valores</a></p></div><a href="../Evidence/CartoonFXSelection/UI/Gallery-1920x1080.png"><img src="../Evidence/CartoonFXSelection/UI/Gallery-1920x1080.png" alt="Interfaz de la galería capturada sin activar Unity"></a></section>
<details><summary>Cómo interpretar las comprobaciones</summary><p>Partículas: máximo observado entre los cinco momentos capturados, no límite absoluto. Sobreposición: rasterización de la geometría de partículas con material aditivo de diagnóstico, sin descartar píxeles transparentes; es una prueba de presión de relleno, no tiempo GPU ni medida exacta del shader original. Los valores de CPU provienen de ventanas fuera de pantalla y no certifican FPS del juego.</p><p>Los descartes son propuestas de selección, se conservan los originales. Las notas se guardan únicamente en este navegador y se pueden exportar. No cambian el estado de aprobación del proyecto.</p></details>
<nav class="toolbar"><select id="scope"><option value="selected">24 candidatos</option><option value="all">Catálogo completo: 65</option><option value="discarded">41 sin seleccionar</option></select><select id="category"><option>Todas las categorías</option></select><input id="search" placeholder="Buscar arma, efecto o uso" aria-label="Buscar"><button id="export">Exportar notas</button><span id="count" class="muted"></span></nav><section id="grid"></section>
<footer>Revisión local. Fase 4 abierta · Fase 2 sin cambios · Fase 5 sin iniciar. Jean Moreno conserva la autoría de los recursos originales; uso bajo Standard Unity Asset Store EULA. Esta página no incluye descarga de los prefabs.</footer>
<script>const entries=__DATA__;const base='../Evidence/CartoonFXSelection/__CAPTURE__/';
const $=s=>document.querySelector(s);const esc=s=>String(s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const notes=JSON.parse(localStorage.getItem('edrath-cfx-notes-v1')||'{}');
for(const name of [...new Set(entries.map(e=>e.category))].sort())$('#category').add(new Option(name,name));
function draw(){const q=$('#search').value.toLocaleLowerCase();const scope=$('#scope').value;const cat=$('#category').value;
const list=entries.filter(e=>(scope==='all'||(scope==='selected'?e.selected:!e.selected))&&(cat==='Todas las categorías'||e.category===cat)&&[e.title,e.use,e.sourcePath].join(' ').toLocaleLowerCase().includes(q));$('#count').textContent=list.length+' efectos';$('#grid').replaceChildren();
for(const e of list){const card=document.createElement('article');card.className='card'+(e.selected?'':' discard');const tint=e.tint;const rgb=`rgb(${Math.round(tint.r*255)},${Math.round(tint.g*255)},${Math.round(tint.b*255)})`;const m=e.metrics;
card.innerHTML=`<div class="category">${esc(e.category.toUpperCase())} / ${e.selected?'CANDIDATO':'SIN SELECCIONAR'}</div><h2>${esc(e.title)}</h2><div class="muted">${esc(e.use)}</div><div class="legends"><span>ORIGINAL</span>${e.selected?'<span>ADAPTACIÓN EDRATH</span>':''}</div><div class="preview"><img loading="lazy" src="${base+e.id}-200.png" alt="${esc(e.title)}"></div><div class="frames"></div><div class="facts"><span>Escala ×${e.scale.toFixed(2)}</span><span>Emisión ${e.duration.toFixed(2)} s</span><span><i class="swatch" style="background:${rgb}"></i> ${rgb}</span></div><div class="facts"><span>Partículas: ${m.peakOriginal??'—'} → ${m.peakAdapted??'—'}</span>${e.selected?`<span>Geometría: ${Number(m.maxOverlap||0).toFixed(1)} capas máx.</span>`:''}</div><p class="reason">${esc(e.reason)}</p><div class="path">${esc(e.sourcePath)}</div><textarea aria-label="Notas de ${esc(e.title)}" placeholder="Notas de revisión artística…"></textarea>`;
const img=card.querySelector('img');for(const t of e.samples){const b=document.createElement('button');b.textContent=(t/1000).toFixed(2)+' s';if(t===200)b.classList.add('active');b.onclick=()=>{img.src=base+e.id+'-'+t+'.png';card.querySelectorAll('.frames button').forEach(x=>x.classList.toggle('active',x===b));};card.querySelector('.frames').append(b);}
const area=card.querySelector('textarea');area.value=notes[e.id]||'';area.oninput=()=>{notes[e.id]=area.value;localStorage.setItem('edrath-cfx-notes-v1',JSON.stringify(notes));};$('#grid').append(card);}}
$('#scope').onchange=$('#category').onchange=$('#search').oninput=draw;$('#export').onclick=()=>{const url=URL.createObjectURL(new Blob([JSON.stringify({project:'Edrath',status:'human-review-notes',utc:new Date().toISOString(),notes},null,2)],{type:'application/json'}));const a=document.createElement('a');a.href=url;a.download='Edrath-CartoonFX-notas.json';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);};draw();
</script></main></html>'''.replace('__DATA__',data).replace('__CAPTURE__',CAPTURE)
    if artistic:
        page=page.replace('Estudio 01','Auditoría individual').replace('24 candidatos adaptados para revisar su escala, color y legibilidad junto al Pixel Art existente.','24 revisados: 6 conservar, 14 ajustados y 4 descartados. Selección propuesta, pendiente de aprobación humana.')
        page=page.replace('../CartoonFXRemasterSelectionReport.md','../CartoonFXArtisticAuditReport.md').replace('../Evidence/CartoonFXSelection/UI/Gallery-1920x1080.png','../Evidence/CartoonFXArtisticAudit/UI/Gallery-1920x1080.png')
        page=page.replace('Las imágenes muestran momentos de la simulación real, con semilla fija; pulsa los tiempos para comparar.','Las imágenes muestran momentos de la simulación real, con semilla fija. Usa Antes / Refinado y los tiempos. La referencia anterior estaba a altura de suelo; la nueva vista sitúa los contactos en el torso cuando corresponde.')
        extension=(ROOT/'Tools/Verification/CartoonFXArtisticReview.js').read_text(encoding='utf8')
        page=page.replace('</main></html>','<script>'+extension+'</script></main></html>')
    (output/'index.html').write_text(page,encoding='utf-8')
    with (EVIDENCE/'Inventory.csv').open('w',encoding='utf-8-sig',newline='') as file:
        writer=csv.writer(file);writer.writerow(['Prefab','Category','Decision','Reason','Systems','Configured capacity','Materials','Shaders'])
        by_path={e['sourcePath']:e for e in entries}
        for e in audit['prefabs']:
            review=by_path[e['path']];writer.writerow([e['path'],e['category'],review.get('decision',e['decision']) if artistic else e['decision'],review.get('artisticReason') or e['reason'],e['particleSystems'],e['maxParticles'],'; '.join(e['materials']),'; '.join(e['shaders'])])
    print(json.dumps({'html':str(output/'index.html'),'entries':len(entries),'selected':sum(e['selected'] for e in entries),'captures':sum(len(e['samples']) for e in entries)}))

if __name__=='__main__':main()
