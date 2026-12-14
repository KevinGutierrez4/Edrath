"""Original project sound design, deterministic PCM; no downloaded samples or TTS."""
from pathlib import Path
import hashlib,json,math,random,struct,wave

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/Game/Resources/GameAudio_v001'
MANIFEST=ROOT/'Docs/CharacterPolish/20261202_01/AudioManifest.json'
if OUT.exists() or MANIFEST.exists():raise RuntimeError('Never overwrite an audio revision')
OUT.mkdir(parents=True)
RATE=44100
rows=[]
def render(name,seconds,seed,sample):
    rng=random.Random(seed);noise=0;data=[]
    for i in range(round(seconds*RATE)):
        t=i/RATE;u=t/seconds;noise+=.16*(rng.uniform(-1,1)-noise)
        # Raised cosine edges, with an exact silent ending, prevent clicks.
        edge=min(1,t/.006,(seconds-t)/.015);edge=.5-.5*math.cos(math.pi*max(0,edge))
        data.append(sample(t,u,noise)*edge)
    data[-1]=0
    peak=max(abs(x) for x in data);gain=min(1,.68/max(.001,peak))
    data=[x*gain for x in data]
    path=OUT/(name+'.wav');pcm=struct.pack('<'+'h'*len(data),*(round(max(-1,min(1,x))*32767) for x in data))
    with wave.open(str(path),'wb') as f:f.setnchannels(1);f.setsampwidth(2);f.setframerate(RATE);f.writeframes(pcm)
    rows.append({'path':path.relative_to(ROOT).as_posix(),'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),
                 'seconds':seconds,'rate':RATE,'channels':1,'peak':max(abs(x) for x in data),
                 'rms':math.sqrt(sum(x*x for x in data)/len(data)), 'seed':seed})
def tone(hz,t):return math.sin(math.tau*hz*t)
for kind in range(4):
 for move in range(4 if kind==3 else 3):
  for v in range(3):
   length=[.38,.56,.8,.5][move];pitch=1+(v-1)*.025
   def weapon(t,u,n,k=kind,m=move,p=pitch):
    attack=math.exp(-((u-.16)/.15)**2);tail=(1-u)**2
    if k==0:return (.3*n*attack+.23*tone(330*p+150*u,t)+.08*tone(660*p,t)+.04*tone(990*p,t))*tail+.16*n*math.exp(-((u-.3)/.08)**2)
    if k==1:return .95*n*attack+.30*tone(63*p,t)*math.exp(-t*18)+.11*tone(171*p,t)*math.exp(-t*13)
    if k==2:return .6*n*attack+.12*tone(1120*p,t)*math.exp(-t*11)+.08*tone(2490*p,t)*math.exp(-t*20)
    return (.19*tone((180+120*math.exp(-t*25))*p,t)+.09*tone(590*p,t))*math.exp(-t*17)+.6*n*attack
   render(f'weapon_{kind}_{move}_{v}',length,1000+kind*100+move*10+v,weapon)
for role in range(8):
 for event in ['attack','hurt','death']:
  for v in range(3):
   length=.32 if event=='hurt' else .5 if event=='attack' else .85
   hz=[115,72,155,180,92,140,100,52][role]*(1+(v-1)*.035)
   def enemy(t,u,n,h=hz,e=event):
    fall=1-.3*u if e=='death' else 1+.1*math.sin(u*math.pi)
    growl=.22*tone(h*fall,t)+.10*tone(h*2*fall,t)+.05*tone(h*3.03*fall,t)
    return (growl+.42*n)*(math.sin(math.pi*u)**.65)*(1-u)
   render(f'enemy_{event}_{role}_{v}',length,3000+role*100+len(event)*10+v,enemy)
# Four nonverbal characters, eight short mouth sounds each. These are not spoken words.
vowels=[(700,1200),(350,1900),(450,800),(300,2200),(650,1050),(500,1500),(400,1750),(550,900)]
for speaker,base in enumerate([150,100,125,82]):
 for v,(f1,f2) in enumerate(vowels):
  hz=base*(1+(.035*(v%3-1)));seconds=.095+.012*(v%4)
  harmonics=[(i,math.exp(-((i*hz-f1)/220)**2)+.6*math.exp(-((i*hz-f2)/340)**2)) for i in range(1,27)]
  def syllable(t,u,n,h=hz,hs=harmonics):
   voice=sum(a*math.sin(math.tau*i*h*(t+.0004*math.sin(t*31))) for i,a in hs)
   return (.115*voice+.09*n)*math.sin(math.pi*u)**.75
  render(f'npc_{speaker}_{v}',seconds,6000+speaker*100+v,syllable)
MANIFEST.write_text(json.dumps({'revision':'GameAudio_v001','source':'Original deterministic layered sound design; no third-party samples, accounts, APIs or credits.',
 'notSpeech':'NPC sounds are deliberately nonverbal. Text/subtitles remain authoritative.',
 'humanListeningApproved':False,'files':rows},indent=2),encoding='utf-8')
print(json.dumps({'files':len(rows),'pcmSeconds':sum(r['seconds'] for r in rows),'manifest':str(MANIFEST)}))
