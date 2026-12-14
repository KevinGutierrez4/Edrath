from pathlib import Path
import json,sys,html
ROOT=Path(__file__).resolve().parents[2]
def main():
    identifier=sys.argv[1]
    if not identifier.replace('-','').isalnum():raise ValueError('Safe native run id required')
    base=ROOT/'Docs/Phase4/Evidence/CartoonFXCombatIntegration'/identifier
    result=json.loads((base/'result.json').read_text(encoding='utf8'));assert result['success']
    out=ROOT/'Docs/Phase4/CartoonFXCombatReview';out.mkdir(exist_ok=True)
    pairs=[]
    for before in sorted(base.glob('*-without-cfx.png')):
        after=base/(before.name.replace('-without-cfx','-with-cfx'));assert after.exists()
        pairs.append({'name':before.name.replace('-without-cfx.png',''),'before':'../Evidence/CartoonFXCombatIntegration/'+identifier+'/'+before.name,'after':'../Evidence/CartoonFXCombatIntegration/'+identifier+'/'+after.name})
    body='''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Edrath · Efectos en combate</title><style>
body{background:#0e141a;color:#ece9dd;font:17px/1.55 system-ui;margin:32px auto;padding:0 24px;max-width:1500px}h1,h2{font-family:Georgia,serif}a,small{color:#cbb07d}header{border-top:2px solid #cbb07d;padding-top:16px}section{border:1px solid #3c484f;padding:18px;margin:24px 0}img{width:100%;display:block}.pair{display:grid;grid-template-columns:1fr 1fr;gap:16px}p{max-width:1000px}figcaption{color:#abb7bd}figure{margin:0}@media(max-width:950px){.pair{grid-template-columns:1fr}}
</style><header><small>EDRATH · FASE 4 ABIERTA · MEJORA 6</small><h1>Efectos en el combate real</h1><p>Capturas del ejecutable Windows. Las 20 variantes individuales fueron aprobadas por el usuario; la valoración artística de su presentación integrada sigue pendiente.</p><p>Izquierda: mismo estado con los renderizadores Cartoon FX ocultos. Derecha: restaurados. No son dos builds diferentes. Se mantiene la cámara del juego; estas capturas no incluyen la UI superpuesta. Pulsa una imagen para verla a tamaño completo.</p><p><a href="../CartoonFXCombatIntegrationReport.md">Informe, resultados y límites</a></p></header>'''
    for pair in pairs:
        body+='<section><h2>'+html.escape(pair['name'])+'</h2><div class="pair">'
        for name,key in (('Sin Cartoon FX','before'),('Con Cartoon FX','after')):
            src=html.escape(pair[key],quote=True);body+='<figure><figcaption>'+name+'</figcaption><a href="'+src+'"><img loading="lazy" src="'+src+'" alt="'+name+'"></a></figure>'
        body+='</div></section>'
    body+='<h2>Estados y jefe</h2>'
    for p in sorted(base.glob('*.png')):
        if p.name.endswith(('-with-cfx.png','-without-cfx.png')):continue
        src='../Evidence/CartoonFXCombatIntegration/'+identifier+'/'+p.name
        body+='<section><h2>'+html.escape(p.stem)+'</h2><a href="'+src+'"><img loading="lazy" src="'+src+'" alt="'+html.escape(p.stem)+'"></a></section>'
    body+='<footer>Fase 2 abierta sin cambios. Fase 5 no iniciada. Comparación visual local; no aprobación automática de arte, sonido o diversión.</footer></html>'
    (out/'index.html').write_text(body,encoding='utf8');print(json.dumps({'pairs':len(pairs),'pngs':len(list(base.glob('*.png'))),'path':(out/'index.html').relative_to(ROOT).as_posix()}))
if __name__=='__main__':main()
