"""Validate every decoded MP4 and publish the local, explicitly labelled design gallery."""
import hashlib,html,json,subprocess,sys
from pathlib import Path
root=Path(__file__).resolve().parents[2]
base=root/'Docs/CombatAttackVideoGallery_20261206'
run=sys.argv[1];receipt=json.loads((base/'Runs'/run/'Result.json').read_text(encoding='utf-8-sig'))
if not receipt['success']:raise SystemExit('Fresh successful capture required')
out=base/('Verification-'+run+'.json')
if out.exists():raise SystemExit('Preserve previous publication')
board=json.loads((base/'Storyboard.json').read_text(encoding='utf-8'));clips=base/'Clips'/run
visual_changes=json.loads((base/'VisualChanges.json').read_text(encoding='utf-8'))
assert json.loads((clips/'Completed.json').read_text())['complete']
assert len(list(clips.glob('*.mp4')))==20
posters=base/'Posters'/run;posters.mkdir(parents=True,exist_ok=True)
cards=[];checks=[]
for index,subject in enumerate(board['items']):
    name=subject['id'].replace(':','-');file=clips/(name+'.mp4');capture=json.loads(file.with_suffix('.mp4.json').read_text(encoding='utf-8-sig'))
    probe=json.loads(subprocess.check_output(['ffprobe','-v','error','-count_frames','-select_streams','v:0','-show_entries','stream=codec_name,width,height,r_frame_rate,nb_read_frames,duration','-of','json',str(file)]))['streams'][0]
    assert probe['codec_name']=='h264' and probe['width']==960 and probe['height']==540 and probe['r_frame_rate']=='24/1'
    assert int(probe['nb_read_frames'])==capture['frames'] and len(capture['chapters'])==len(subject['actions'])
    assert all(c['preparation'] and c['execution'] and c['recovery'] for c in capture['chapters'])
    assert all(c.get('features') for c in capture['chapters']),'A move still uses the generic fallback'
    assert all(c.get('autonomous') and c.get('stationaryTarget') and c.get('visualContactFrames',0)>0 for c in capture['chapters']),'Every autonomous attack must complete against a stationary target and show contact'
    assert all(all(actual[key]==expected[key] for key in ['name','pattern','response','rule','trigger','phase','autonomous','debuff']) for actual,expected in zip(capture['chapters'],subject['actions']))
    assert all('spatial-status-mesh-no-billboard' in c['features'] for c in capture['chapters'] if c.get('debuff'))
    if subject['boss']:assert [c['phase'] for c in capture['chapters']]==[1,1,1,2,2,2]
    else:assert len(capture['chapters'])==(4 if subject['id']=='veldrath:guardian-corteza' else 3)
    hashes=subprocess.check_output(['ffmpeg','-v','error','-i',str(file),'-an','-f','framemd5','-'],text=True)
    unique=len({line.split(',')[-1].strip() for line in hashes.splitlines() if line and not line.startswith('#')})
    assert unique>20,'Static clip: '+name
    poster=posters/(name+'.png');assert not poster.exists()
    poster_time=capture['chapters'][-1]['firstFrame']/capture['fps']+subject['actions'][-1]['windup']+subject['actions'][-1]['execution']*.55
    subprocess.run(['ffmpeg','-v','error','-ss',str(poster_time),'-i',str(file),'-frames:v','1','-n',str(poster)],check=True)
    chapters=[]
    for c in capture['chapters']:
        seconds=c['firstFrame']/capture['fps'];label=('F'+str(c['phase'])+' · ' if subject['boss'] else '')+c['name']
        approved=next(a for a in subject['actions'] if a['pattern']==c['pattern'])['designApproval']=='approved-by-Kevin'
        label+=(' · conservado' if approved else ' · NUEVO')
        chapters.append('<li><button type="button" data-time="'+str(seconds)+'">'+html.escape(label)+'</button><small>'+html.escape(c['rule'])+'</small>'+('<small><strong>Estado: '+html.escape(c['debuff'])+'</strong></small>' if c.get('debuff') else '')+'<small>Se activa: '+html.escape(c['trigger'])+'</small><small>Como evitarlo: '+html.escape(c['response'])+'</small></li>')
    src=file.relative_to(base).as_posix();poster_src=poster.relative_to(base).as_posix()
    cards.append('<article data-region="'+subject['id'].split(':')[0]+'" data-boss="'+str(subject['boss']).lower()+'"><h2>'+html.escape(subject['name'])+'</h2><p class="badge">'+('Jefe · Fases 1 y 2' if subject['boss'] else 'Familia · repertorio propuesto')+'</p><p>'+html.escape(visual_changes[subject['id']])+'</p><video controls playsinline muted loop preload="none" poster="'+poster_src+'"><source src="'+src+'" type="video/mp4"></video><p><a href="'+src+'">Abrir MP4</a> · '+str(round(float(probe['duration']),1))+' s · sin audio</p><ol>'+''.join(chapters)+'</ol></article>')
    checks.append({'enemy':subject['id'],'file':src,'sha256':hashlib.sha256(file.read_bytes()).hexdigest(),'bytes':file.stat().st_size,'decodedDistinctFrames':unique,'probe':probe,'chapters':capture['chapters']})
page='''<!doctype html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Edrath · ataques propuestos en video</title>
<style>*{box-sizing:border-box}body{margin:32px auto;max-width:1180px;padding:0 20px;background:#121b23;color:#e3e8ed;font:16px/1.5 system-ui}a{color:#a5d5ff}h1{font-size:1.85rem}h2{font-size:1.2rem}.notice{border:1px solid #8caaae;background:#20313b;padding:18px;border-radius:10px}.toolbar{display:flex;gap:10px;flex-wrap:wrap;margin:24px 0}button,select,input{font:inherit;padding:8px;border-radius:6px}button{background:#243e4e;color:#d6efff;border:1px solid #608092;cursor:pointer}button:hover{background:#34596b}button:focus-visible{outline:3px solid #d7eafa;outline-offset:2px}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,460px),1fr));gap:24px}article{border:1px solid #3e5465;border-radius:10px;background:#192630;padding:16px}article[hidden]{display:none}video{display:block;width:100%;max-width:640px;height:auto;background:#10171e;border-radius:6px}.badge{color:#b7d7e7;font-size:.9rem}ol{padding-left:22px}li{margin:12px 0}li button{text-align:left}small{display:block;color:#b5c8d4;margin-top:3px}footer{margin:32px 0;color:#b5c8d4}</style></head><body>
<h1>Edrath · ataques y estados con VFX 3D</h1><div class="notice"><strong>Revisión 6 · 85 ataques · veinte identidades espaciales.</strong><p>El lobo incorpora Aullido quebrantador: reduce la eficacia de la defensa durante seis segundos sin causar daño. Cada enemigo tiene un ataque señalado con su estado. El frío se acumula antes de congelar; las congelaciones tienen una protección temporal contra repetición.</p><p>Los efectos nuevos utilizan mallas con profundidad y shaders procedimentales, sin sprites de efectos ni billboards. Se conservan los sprites de los personajes. <a href="../VFX/AttackIdentity_20261206/SpatialGallery.html">Ver los veinte modelos desde tres ángulos</a>.</p><p>Las veinte firmas actuales de campaña ya aplican estados mediante el combate real. Esta galería muestra además el repertorio propuesto de 85 ataques: su integración completa, colisiones y balance siguen pendientes. El contacto de estos videos es una explicación geométrica, no una prueba de daño de los 85 movimientos.</p><p>Clips mudos: H.264, 960 × 540, 24 FPS de exportación. <a href="Gallery-v5.html">Revisión anterior</a> · <a href="Storyboard.json">Reglas y estados</a> · <a href="../VFX/AttackIdentity_20261206/ImplementationReport.md">Implementación, pruebas y límites</a>.</p></div>
<div class="toolbar"><label>Buscar <input id="search" type="search" placeholder="Enemigo o ataque"></label><label>Región <select id="region"><option value="all">Ambas</option><option value="veldrath">Veldrath</option><option value="nivoria">Nivoria</option></select></label><label>Tipo <select id="kind"><option value="all">Todos</option><option value="true">Jefes</option><option value="false">Familias</option></select></label><button id="pause" type="button">Pausar todos</button></div><p id="count" aria-live="polite">20 videos</p><main class="grid">'''+''.join(cards)+'''</main><footer>Los capítulos permiten saltar a cada propuesta. Las fases no cambian las partidas ni las reglas de campaña. Revisión artística y aprobación de implementación pendientes.</footer>
<script>const cards=[...document.querySelectorAll('article')],videos=[...document.querySelectorAll('video')];function filter(){const q=document.getElementById('search').value.toLocaleLowerCase(),region=document.getElementById('region').value,kind=document.getElementById('kind').value;let n=0;for(const card of cards){card.hidden=!(card.textContent.toLocaleLowerCase().includes(q)&&(region==='all'||card.dataset.region===region)&&(kind==='all'||card.dataset.boss===kind));if(card.hidden)card.querySelector('video').pause();else n++;}document.getElementById('count').textContent=n+' videos';}for(const id of ['search','region','kind'])document.getElementById(id).addEventListener('input',filter);document.getElementById('pause').addEventListener('click',()=>videos.forEach(v=>v.pause()));for(const v of videos)v.addEventListener('play',()=>videos.forEach(other=>{if(other!==v)other.pause();}));for(const button of document.querySelectorAll('[data-time]'))button.addEventListener('click',()=>{const video=button.closest('article').querySelector('video'),go=()=>{video.currentTime=Number(button.dataset.time);video.play().catch(()=>{});};if(video.readyState>=1)go();else{video.addEventListener('loadedmetadata',go,{once:true});video.load();}});</script></body></html>'''
(base/'Gallery.html').write_text(page,encoding='utf-8')
verification={'success':True,'run':receipt,'clips':checks,'clipCount':len(checks),'attackStudies':sum(len(c['chapters']) for c in checks),'bytes':sum(c['bytes'] for c in checks),'productionIntegration':False,'silent':True}
assert verification['attackStudies']==board['expectedStudies']==85 and len({c['pattern'] for clip in checks for c in clip['chapters']})==85
assert not any(c['pattern']=='new_auto_abyss_roll' for clip in checks for c in clip['chapters'])
out.write_text(json.dumps(verification,ensure_ascii=False,indent=2),encoding='utf-8')
(base/'Verification.json').write_text(json.dumps(verification,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({'clips':len(checks),'studies':verification['attackStudies'],'bytes':verification['bytes']}))
