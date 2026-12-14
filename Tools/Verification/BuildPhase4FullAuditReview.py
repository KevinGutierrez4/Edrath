from pathlib import Path
import json,html,os
ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/FullAudit-20261113-01'
def main():
    result=json.loads((BASE/'native-full-audit-02/result.json').read_text(encoding='utf8'));assert result['success']
    folder=ROOT/'Docs/Phase4/Phase4FullAuditReview';folder.mkdir(exist_ok=True)
    groups=[('Ejecutable Windows: combate y escena viva',sorted((BASE/'native-full-audit-02').glob('*.png'))),('Presentación y combate: PlayMode final',sorted((BASE/'GeneratedEvidence/phase4-audit-play-02').rglob('*.png')))]
    text='''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Edrath: auditoría Fase 4</title><style>body{background:#11151b;color:#e7e5da;max-width:1500px;margin:32px auto;padding:0 24px;font:17px/1.55 system-ui}a{color:#d1b888}h1,h2{font-family:Georgia,serif}article{border:1px solid #48505b;padding:16px;margin:24px 0}img{display:block;width:100%;height:auto;max-height:2200px;object-fit:contain;object-position:top}small{color:#b5b9bf}code{overflow-wrap:anywhere}</style><header><small>EDRATH · AUDITORÍA TÉCNICA · FASE 4 ABIERTA</small><h1>Combate y enemigos: evidencia nueva</h1><p>Capturas de las ejecuciones finales de esta auditoría. Arte, sonido, dificultad y cierre de fase requieren revisión humana. Las parejas Cartoon FX muestran el mismo estado con esos renderizadores ocultos/restaurados; no son dos builds diferentes. Las hojas son montajes diagnósticos sobre el render real.</p><p>El render explícito no incluye la UI superpuesta. HUD, valores y limpieza se comprobaron mediante sus componentes y eventos reales. La posición lateral del jugador solo pertenece al escenario fotográfico: cámara y escenas no se modificaron.</p><p><a href="../Phase4FullAuditReport.md">Informe completo, fallos y límites</a></p></header>'''
    total=0;paths=[]
    for title,images in groups:
        text+='<h2>'+html.escape(title)+' · '+str(len(images))+' PNG</h2>'
        for p in images:
            link=Path(os.path.relpath(p,folder)).as_posix();paths.append(p.relative_to(ROOT).as_posix());total+=1
            text+='<article><h3>'+html.escape(p.stem)+'</h3><small>'+html.escape(p.parent.name)+'</small><a href="'+html.escape(link,quote=True)+'"><img loading="lazy" src="'+html.escape(link,quote=True)+'" alt="'+html.escape(p.stem,quote=True)+'"></a></article>'
    text+='<footer>Fase 4 abierta. Fase 2 sin cambios. Fase 5 no iniciada.</footer></html>'
    (folder/'index.html').write_text(text,encoding='utf8')
    (BASE/'CaptureIndex.json').write_text(json.dumps({'pngCount':total,'files':paths,'offlinePage':'Docs/Phase4/Phase4FullAuditReview/index.html','artisticApproval':'PENDIENTE','overlayUiCaptured':False},indent=2),encoding='utf8');print(json.dumps({'pngCount':total,'review':str(folder.relative_to(ROOT))}))
if __name__=='__main__':main()
