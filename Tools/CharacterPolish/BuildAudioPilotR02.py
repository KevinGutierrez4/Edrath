"""New audition-only sound designs built from independently sourced CC0 material.
No reads of v001 audio while composing; v001 is linked only for A/B listening.
"""
from pathlib import Path
from array import array
import hashlib,html,json,math,random,shutil,struct,subprocess,wave,zipfile

ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'ArtDirection/audio/CharacterPolish_r02'
SOURCES=BASE/'Sources';SELECTED=BASE/'Selected';OUTPUT=BASE/'Auditions'
DOC=ROOT/'Docs/CharacterPolish/AudioRevision_r02'
if OUTPUT.exists() or DOC.exists():raise RuntimeError('Preserve a previous audition revision')
SELECTED.mkdir(exist_ok=True);OUTPUT.mkdir();DOC.mkdir(parents=True)
RATE=44100;FFMPEG=shutil.which('ffmpeg')
if not FFMPEG:raise RuntimeError('Use existing FFmpeg; do not install dependencies')
origins={};cache={};records=[]
packs={'rpg':'rpg-sound-pack.zip','kenney':'50-rpg-sound-effects.zip','rubberduck':'80-cc0-rpg-sfx.zip','human':'male-gruntyelling-sounds.zip'}
pages={'rpg':'https://opengameart.org/content/rpg-sound-pack','kenney':'https://opengameart.org/content/50-rpg-sound-effects','rubberduck':'https://opengameart.org/content/80-cc0-rpg-sfx','human':'https://opengameart.org/content/male-gruntyelling-sounds'}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def clip(key,pack,member):
    with zipfile.ZipFile(SOURCES/packs[pack]) as z:body=z.read(member)
    path=SELECTED/(key+Path(member).suffix)
    path.write_bytes(body)
    origins[key]={'source':str(path.relative_to(ROOT)).replace('\\','/'),'archive':packs[pack],'member':member,'page':pages[pack],'license':'CC0-1.0','sha256':sha(path)}
    return key
clip('air-light','rpg','RPG Sound Pack/battle/swing.wav')
clip('air-heavy','rpg','RPG Sound Pack/battle/swing3.wav')
clip('blade-friction','rpg','RPG Sound Pack/battle/sword-unsheathe3.wav')
clip('metal-ring','rpg','RPG Sound Pack/inventory/metal-ringing.wav')
clip('metal-contact','rpg','RPG Sound Pack/inventory/metal-small2.wav')
clip('wood-body','rpg','RPG Sound Pack/inventory/wood-small.wav')
clip('cloth-body','rpg','RPG Sound Pack/inventory/cloth-heavy.wav')
clip('glass','rpg','RPG Sound Pack/inventory/bottle.wav')
clip('beads','rpg','RPG Sound Pack/inventory/beads.wav')
clip('wood-cut','kenney','OGG/chop.ogg')
clip('wood-strain','kenney','OGG/creak2.ogg')
clip('string-release','kenney','OGG/clothBelt2.ogg')
clip('knife-air','kenney','OGG/knifeSlice.ogg')
clip('gem','rubberduck','item_gem_01.ogg')
clip('stone','rubberduck','stones_02.ogg')
clip('beast','rpg','RPG Sound Pack/NPC/gutteral beast/mnstr3.wav')
clip('human-effort','human','yelling sounds/3grunt2.wav')
origins['murmur']={'source':'ArtDirection/audio/CharacterPolish_r02/Sources/littlegrunts.ogg','page':'https://opengameart.org/content/little-grunts','author':'crueltyinc','license':'CC0-1.0','sha256':sha(SOURCES/'littlegrunts.ogg')}
def decode(key):
    if key not in cache:
        path=ROOT/origins[key]['source']
        result=subprocess.run([FFMPEG,'-v','error','-i',str(path),'-ac','1','-ar',str(RATE),'-f','f32le','pipe:1'],capture_output=True,check=True)
        data=array('f');data.frombytes(result.stdout)
        cache[key]=list(data)
    return cache[key][:]
def cut(data,start=0,seconds=None):return data[round(start*RATE):round((start+seconds)*RATE) if seconds is not None else None]
def fades(data,attack=.004,release=.025):
    data=data[:];a=max(1,round(attack*RATE));r=max(1,round(release*RATE))
    for i in range(min(a,len(data))):data[i]*=.5-.5*math.cos(math.pi*i/a)
    for i in range(min(r,len(data))):data[-i-1]*=.5-.5*math.cos(math.pi*i/r)
    if data:data[0]=data[-1]=0
    return data
def speed(data,factor):
    # Resampling is used sparingly on physical layers, not as the new design itself.
    count=int(len(data)/factor);result=[]
    for i in range(count):
        x=i*factor;j=int(x);u=x-j
        result.append(data[j]*(1-u)+data[min(j+1,len(data)-1)]*u)
    return result
def lowpass(data,hz):
    a=1-math.exp(-math.tau*hz/RATE);y=0;result=[]
    for x in data:y+=a*(x-y);result.append(y)
    return result
def highpass(data,hz):
    low=lowpass(data,hz);return [x-y for x,y in zip(data,low)]
def trim(data,threshold=.006):
    active=[i for i,x in enumerate(data) if abs(x)>threshold]
    if not active:raise RuntimeError('Silent source')
    return data[max(0,active[0]-200):min(len(data),active[-1]+650)]
def layer(key,gain=1,at=0,seconds=None,rate=1,reverse=False,low=None):
    data=trim(decode(key));data=cut(data,0,seconds)
    if reverse:data=list(reversed(data))
    if rate!=1:data=speed(data,rate)
    if low:data=lowpass(data,low)
    return (fades(data),gain,at,key)
def mix(parts):
    result=[0.0]*max(round(at*RATE)+len(data) for data,gain,at,key in parts)
    for data,gain,at,key in parts:
        offset=round(at*RATE)
        for i,x in enumerate(data):result[offset+i]+=gain*x
    return result
def pluck():
    # A damped travelling-wave string, rather than v001's sinusoidal beep/twang.
    rng=random.Random(9402);size=round(RATE/180);line=[rng.uniform(-.5,.5) for _ in range(size)];result=[];p=0
    for _ in range(round(.34*RATE)):
        value=line[p];line[p]=.494*(line[p]+line[(p+1)%size]);result.append(value);p=(p+1)%size
    return fades(result)
def emit(name,label,category,parts,description,event,baseline=None):
    data=fades(mix(parts));peak=max(abs(x) for x in data);rms=math.sqrt(sum(x*x for x in data)/len(data))
    gain=min(.78/max(peak,.00001),.075/max(rms,.00001),3)
    samples=[round(max(-.999,min(.999,x*gain))*32767) for x in data];samples[0]=samples[-1]=0
    out=OUTPUT/(name+'.wav')
    with wave.open(str(out),'wb') as f:f.setnchannels(1);f.setsampwidth(2);f.setframerate(RATE);f.writeframes(struct.pack('<'+'h'*len(samples),*samples))
    sources=sorted(set(key for _,_,_,key in parts));records.append({'name':name,'label':label,'category':category,'file':out.relative_to(ROOT).as_posix(),'sha256':sha(out),'seconds':len(samples)/RATE,'peak':max(abs(x) for x in samples)/32768,'rms':math.sqrt(sum((x/32768)**2 for x in samples)/len(samples)),
        'sources':sources,'design':description,'intendedEvent':event,'baseline':baseline,'candidate':True,'humanApproved':False,'integratedInUnity':False})

emit('axe-release','Hacha · barrido con peso','Armas',[layer('air-heavy',.7,seconds=.42),layer('cloth-body',.22,seconds=.28)],'Aire ancho y ropa/agarre; sin golpe falso al fallar.','Liberación, incluso sin contacto','weapon_1_0_0.wav')
emit('axe-contact','Hacha · golpe y cuerpo de madera','Armas',[layer('wood-cut',.7,seconds=.32),layer('wood-body',.45,at=.012,seconds=.26,low=1800),layer('metal-contact',.2,at=.005,seconds=.2)],'Transitorio seco, masa de madera y una punta metálica.','Impacto aceptado, no inicio de animación')
emit('rapier-release','Estoque · corte rápido','Armas',[layer('knife-air',.8,seconds=.25),layer('blade-friction',.18,seconds=.18)],'Movimiento fino y fricción de hoja, corto y definido.','Liberación del estoque','weapon_2_0_0.wav')
emit('rapier-contact','Estoque · contacto metálico','Armas',[layer('metal-contact',.6,seconds=.18),layer('metal-ring',.2,at=.008,seconds=.32)],'Contacto corto con una resonancia separada.','Impacto aceptado')
emit('bow-draw','Arco · madera bajo tensión','Armas',[layer('wood-strain',.7,seconds=.46),layer('string-release',.22,at=.03,seconds=.32)],'Foley de madera y rozamiento; preparación separada del disparo.','Inicio de tensión, sin disparar')
emit('bow-release','Arco · cuerda y salida de flecha','Armas',[(pluck(),.55,0,'original-string-model'),layer('string-release',.28,seconds=.13),layer('air-light',.18,at=.025,seconds=.21)],'Cuerda física amortiguada más roce y aire de salida.','Disparo real de la flecha','weapon_3_0_0.wav')
emit('staff-release','Bastón · madera, cristal y aire','Armas',[layer('wood-body',.28,seconds=.22),layer('glass',.32,at=.015,seconds=.36),layer('gem',.24,at=.01,seconds=.42,reverse=True),layer('air-light',.24,seconds=.3)],'Material del bastón y cristal aspirado; sin el oscilador anterior.','Liberación de energía','weapon_0_0_0.wav')
emit('staff-contact','Bastón · ruptura arcana','Armas',[layer('glass',.36,seconds=.28),layer('stone',.35,at=.01,seconds=.34),layer('beads',.18,at=.05,seconds=.3)],'Cristal y partículas minerales, con cierre corto.','Impacto mágico aceptado')
emit('parry','Parada · choque limpio','Defensa',[layer('metal-contact',.7,seconds=.17),layer('metal-ring',.36,at=.006,seconds=.44)],'Ataque metálico frontal y cola resonante.','Parada confirmada')
emit('block','Defensa · golpe amortiguado','Defensa',[layer('wood-body',.58,seconds=.22,low=2000),layer('cloth-body',.34,seconds=.2),layer('metal-contact',.2,seconds=.15)],'Cuerpo y amortiguación, distinto de la parada.','Bloqueo confirmado')

# Use different recorded mouth gestures, not pain screams or a tone per letter.
voice=highpass(decode('murmur'),90);window=round(.02*RATE);levels=[]
for i in range(0,len(voice),window):
    part=voice[i:i+window];levels.append(math.sqrt(sum(x*x for x in part)/max(1,len(part))))
threshold=max(.006,max(levels)*.16);segments=[];start=None;silent=0
for i,value in enumerate(levels):
    if value>threshold:
        if start is None:start=max(0,i-1)
        silent=0
    elif start is not None:
        silent+=1
        if silent>=6:segments.append((start*window,min(len(voice),(i-silent+2)*window)));start=None;silent=0
if start is not None:segments.append((start*window,len(voice)))
segments=[(a,b) for a,b in segments if b-a>=int(.09*RATE)]
if len(segments)<4:
    # Four separate, energy-centred regions; never select the same gesture four times.
    segments=[]
    for quarter in range(4):
        lo=quarter*len(levels)//4;hi=(quarter+1)*len(levels)//4;center=max(range(lo,hi),key=lambda i:levels[i])*window
        a=max(0,center-int(.10*RATE));b=min(len(voice),center+int(.22*RATE));segments.append((a,b))
profiles=[('npc-explorer','Explorador · gesto ágil',1.08,.045,5500),('npc-apothecary','Boticario · murmullo pausado',.94,.16,3500),('npc-merchant','Comerciante · respuesta expresiva',1.02,.085,5800),('npc-smith','Herrero · respuesta grave',.88,.12,2800)]
for i,(name,label,rate,gap,cutoff) in enumerate(profiles):
    a,b=segments[i%len(segments)];gesture=trim(voice[a:b],.002);gesture=lowpass(speed(gesture,rate),cutoff)
    # Distinct gesture and phrase punctuation; no recycling of the v001 synthetic vowels.
    first=fades(gesture);second=fades(cut(gesture,.03,min(.16,len(gesture)/RATE-.03)))
    parts=[(first,.7,0,'murmur')]
    if len(second)>100:parts.append((second,.38,len(first)/RATE+gap,'murmur'))
    emit(name,label,'NPC',parts,'Gesto grabado independiente, articulación y pausa propia; sílabas sin palabras.','Apertura o respuesta breve de conversación')
    records[-1]['sourceSegmentSeconds']=[a/RATE,b/RATE]
emit('hero-effort','Personaje · esfuerzo corporal','Personajes y enemigos',[layer('human-effort',.7,seconds=.55)],'Toma humana para esfuerzo/daño; no usar como voz de comerciante.','Daño o esfuerzo confirmado')
emit('beast-response','Criatura · reacción áspera','Personajes y enemigos',[layer('beast',.65,seconds=.75),layer('wood-strain',.12,at=.01,seconds=.32,low=1700)],'Vocalización y textura; no el gruñido armónico de v001.','Reacción de criatura')

origins['original-string-model']={'source':'Tools/CharacterPolish/BuildAudioPilotR02.py','author':'Edrath project','license':'Original project synthesis','method':'Damped travelling-wave string excited by noise; not the v001 oscillator design.'}
manifest={'revision':'r02-audition','purpose':'User selected organic weapons + stylized characters; new sources and event separation before Unity replacement.','integrated':False,'approval':'Pending human listening; no quality verdict inferred from waveform metrics.','sources':origins,'voiceSegments':[[a/RATE,b/RATE] for a,b in segments],'samples':records}
(DOC/'Manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')

def href(p):return '../../../'+p
parts=['<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Edrath · Audio R02</title><style>body{max-width:1000px;margin:auto;padding:24px;background:#151a1b;color:#e8e0cd;font:17px system-ui}section{border:1px solid #58605c;margin:18px 0;padding:18px}h1,h2{color:#d6b374}audio{width:100%;height:38px}small{color:#bbb}p{line-height:1.5}a{color:#9ed6d7}</style><h1>Audio R02 · armas orgánicas y personajes estilizados</h1><p>Muestras nuevas para elegir la dirección sonora. No sustituyen todavía el banco del juego. La integración, cuando se apruebe, seguirá en la Fase9 acumulativa.</p><p>Los sonidos de liberación y contacto están separados: una espada que falla no debe reproducir un impacto. Las voces son gestos no verbales; no contienen doblaje del texto.</p>']
for category in ['Armas','Defensa','NPC','Personajes y enemigos']:
    parts.append('<h2>'+category+'</h2>')
    for r in (r for r in records if r['category']==category):
        parts.append('<section><strong>'+html.escape(r['label'])+'</strong><p>'+html.escape(r['design'])+'</p><audio controls preload="none" src="'+href(r['file'])+'"></audio><small>Evento propuesto: '+html.escape(r['intendedEvent'])+'</small>')
        if r['baseline']:parts.append('<details><summary>Comparar con el banco anterior rechazado</summary><audio controls preload="none" src="../../../Assets/Game/Resources/GameAudio_v001/'+r['baseline']+'"></audio></details>')
        parts.append('</section>')
parts.append('<p>Foley: Kenney, artisticdude y rubberduck; voz murmurada: crueltyinc; esfuerzo humano: HaelDB. Fuentes CC0 documentadas, sin suscripciones ni créditos. La procedencia no equivale a aprobación auditiva.</p><p><a href="Manifest.json">Fuentes, mezclas y hashes</a> · <a href="ReviewReport.md">Verificación y límites</a></p></html>')
(DOC/'Listen.html').write_text('\n'.join(parts),encoding='utf-8')
print(json.dumps({'samples':len(records),'preview':str(DOC/'Listen.html'),'voiceSegments':manifest['voiceSegments']}))
