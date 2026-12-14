from pathlib import Path
import html,json,wave

ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/CharacterPolish/20261202_01'
BANK=ROOT/'Assets/Game/Resources/GameAudio_v001'
review=DOC/'AudioReview';review.mkdir(exist_ok=True)
speakers=['Explorador','Boticario','Comerciante','Herrero']
for speaker in range(4):
    target=review/(str(speaker)+'-conversation.wav')
    with wave.open(str(target),'wb') as output:
        output.setnchannels(1);output.setsampwidth(2);output.setframerate(44100)
        for i in range(8):
            with wave.open(str(BANK/f'npc_{speaker}_{(i*3+speaker)%8}.wav'),'rb') as source: output.writeframes(source.readframes(source.getnframes()))
            output.writeframes(b'\0\0'*round(44100*(.28 if i%3==2 else .045)))
def audio(path):return '<audio controls preload="none" src="'+html.escape(path)+'"></audio>'
parts=['''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Edrath · F9 acumulativa · personaje y audio</title><style>
body{background:#14191b;color:#e4decc;font:17px system-ui;margin:auto;max-width:1100px;padding:24px}h1,h2{color:#cfaa70}a{color:#a9d8dc}section{border:1px solid #47504c;padding:16px;margin:16px 0}audio{max-width:100%;height:36px}img{max-width:48%;image-rendering:pixelated}p{line-height:1.5}details{padding:10px}
</style><h1>Fase 9 acumulativa · Personaje y sonidos</h1>
<p>Integración por Boot → VeldrathReference. Estos controles permiten escuchar el banco original, no una grabación de la salida de audio del dispositivo. La mezcla espacial y los volúmenes de opciones se aplican dentro del juego. Aceptación visual y de escucha humana pendiente.</p>
<h2>Conversaciones no verbales</h2><p>Timbres breves acompañan al texto existente. No son palabras pronunciadas ni doblaje realista. No usan servicios externos ni créditos.</p>''']
for i,name in enumerate(speakers):parts.append('<section><strong>'+name+'</strong><br>'+audio(f'AudioReview/{i}-conversation.wav')+'</section>')
parts.append('<h2>Armas</h2>')
for kind,name in enumerate(['Bastón','Hacha','Estoque','Arco']):
    parts.append('<section><strong>'+name+'</strong>')
    for move,label in enumerate(['Básico','Fuerte','Especial']):parts.append('<p>'+label+' '+audio(f'../../../Assets/Game/Resources/GameAudio_v001/weapon_{kind}_{move}_0.wav')+'</p>')
    parts.append('</section>')
parts.append('<h2>Enemigos</h2>')
for role,name in enumerate(['Normal','Resistente','A distancia','Volador bajo','Veneno','Apoyo','Élite','Custodio']):
    parts.append('<details><summary>'+name+'</summary>')
    for cue,label in [('attack','Ataque'),('hurt','Daño'),('death','Muerte')]:parts.append('<p>'+label+' '+audio(f'../../../Assets/Game/Resources/GameAudio_v001/enemy_{cue}_{role}_0.wav')+'</p>')
    parts.append('</details>')
views=[]
for folder in DOC.glob('Views-*'):
    marker=folder/'Result.json'
    if marker.exists() and json.loads(marker.read_text()).get('success'):views.append(folder)
if views:
    selected=max(views,key=lambda p:p.name)
    parts.append('<h2>Agarre del bastón · comparación técnica</h2><p>Escena de diagnóstico para aislar manos y prendas, no una demostración nueva de campaña. Cada pareja usa la misma cámara. Izquierda: recorte anterior de palma y puño. Derecha: dedos con más mango visible. Se conservan todos los sprites fuente.</p>')
    names=['Frente','Frente izquierda','Izquierda','Espalda izquierda','Espalda','Espalda derecha','Derecha','Frente derecha']
    for look in range(2):
        for d,name in enumerate(names):
            prefix=selected.name+f'/look{look}-view{d}'
            parts.append('<details><summary>'+('Ropa original' if look==0 else 'Prendas y guantes')+' · '+name+'</summary><img src="'+prefix+'-before.png"><img src="'+prefix+'-after.png"></details>')
parts.append('<p><a href="ImplementationReport.md">Informe y resultados reales</a> · <a href="AudioManifest.json">Procedencia y hashes del audio</a></p></html>')
(DOC/'Gallery.html').write_text('\n'.join(parts),encoding='utf-8')
print(json.dumps({'gallery':str(DOC/'Gallery.html'),'voiceAuditions':4,'visualComparisons':16 if views else 0}))
