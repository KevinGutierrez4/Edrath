"""Comfortable report preview; preserves original PNGs and offers explicit close inspection."""
import re

def comfortable_gallery(page):
    content=page[page.index('<h1>'):]
    content=content.replace('<img src=', '<img loading="lazy" src=')
    content=re.sub(r'<h2>([^<]+)</h2>(<a[^>]+>)?<img ',
        lambda m:'<h2>'+m[1]+'</h2>'+(m[2] or '')+'<img alt="'+m[1]+'" ',content)
    content=re.sub(r'<img ([^>]*src="[^"]*visible\.png"[^>]*)>',r'<img class="closeup" \1>',content)
    note='''<section class="view-controls" aria-label="Escala de las vistas">
<button type="button" id="detail" aria-pressed="false">Ampliar para inspeccionar</button>
<p id="scale-note">Vista cómoda: láminas hasta 960 px y tomas cercanas hasta 640 px. Pulsa una lámina para abrir el original. Las capturas muestran sprites Pixel Art; el zoom hace visibles sus píxeles.</p>
</section>'''
    content=content.replace('</h1>','</h1>'+note,1)
    return '''<!doctype html>
<html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Edrath — enemigos de Nivoria</title>
<style>
*{box-sizing:border-box}body{background:#141a20;color:#ddd;font:17px/1.5 system-ui;max-width:1040px;margin:32px auto;padding:0 20px}
img{display:block;width:auto;height:auto;max-width:100%;max-height:none;border:1px solid #596776;image-rendering:auto;margin:16px auto 40px}
img:not(.closeup){max-width:min(100%,960px)}img.closeup{max-width:min(100%,640px)}
body.detail{max-width:1480px}body.detail img:not(.closeup){max-width:min(100%,1400px)}body.detail img.closeup{max-width:min(100%,1280px)}
a{color:#a8d7ff}.view-controls{padding:16px;background:#202b35;border:1px solid #596776;border-radius:8px}.view-controls p{margin-bottom:0}
button{font:inherit;color:#14212c;background:#a8d7ff;border:0;border-radius:6px;padding:10px 16px;cursor:pointer}button:focus-visible{outline:3px solid white;outline-offset:3px}
h2{margin-top:44px;font-size:1.25rem}
</style></head><body>'''+content+'''
<script>
const toggle=document.getElementById('detail');
toggle.addEventListener('click',()=>{const expanded=document.body.classList.toggle('detail');toggle.setAttribute('aria-pressed',String(expanded));toggle.textContent=expanded?'Volver a vista cómoda':'Ampliar para inspeccionar';});
</script></body></html>'''
