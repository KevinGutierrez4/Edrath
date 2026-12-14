"""Validate audition files and local review links; no Unity or runtime changes."""
from pathlib import Path
from array import array
from html.parser import HTMLParser
from urllib.parse import unquote, urlsplit
import hashlib, json, math, wave

root=Path(__file__).resolve().parents[2]
doc=root/'Docs/CharacterPolish/AudioRevision_r02'
manifest=json.loads((doc/'Manifest.json').read_text(encoding='utf-8'))
rows=[]
old={hashlib.sha256(p.read_bytes()).hexdigest() for p in (root/'Assets/Game/Resources/GameAudio_v001').glob('*.wav')}
for sample in manifest['samples']:
    p=root/sample['file']
    with wave.open(str(p),'rb') as wav:
        fmt=(wav.getnchannels(),wav.getsampwidth(),wav.getframerate())
        data=array('h',wav.readframes(wav.getnframes()))
    digest=hashlib.sha256(p.read_bytes()).hexdigest()
    peak=max(abs(v) for v in data)/32768
    rms=math.sqrt(sum(v*v for v in data)/len(data))/32768
    checks={'pcmMono44100':fmt==(1,2,44100),'hashMatches':digest==sample['sha256'],
            'nonSilent':rms>.001,'headroom':peak<.9,'zeroEndpoints':data[0]==data[-1]==0,
            'distinctFromOldBank':digest not in old,
            'sourcesResolved':all(key in manifest['sources'] for key in sample['sources'])}
    rows.append({'file':sample['file'],'seconds':len(data)/44100,'peak':peak,'rms':rms,'checks':checks})
class Links(HTMLParser):
    def __init__(self):super().__init__();self.links=[]
    def handle_starttag(self,tag,attrs):
        for key,val in attrs:
            if key in ('href','src') and val and not urlsplit(val).scheme:
                self.links.append(val)
parser=Links();parser.feed((doc/'Listen.html').read_text(encoding='utf-8'))
links=[{'link':link,'exists':(doc/unquote(urlsplit(link).path)).resolve().is_file()} for link in parser.links]
result={'dateLocal':'2026-12-02','samples':rows,'reviewLinks':links,
        'passed':len(rows)==16 and all(all(r['checks'].values()) for r in rows) and all(l['exists'] for l in links),
        'scope':'File validation only; not listening approval or Unity integration testing.',
        'unityLaunched':False,'creditsSpent':0}
(doc/'Validation.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print(json.dumps({'passed':result['passed'],'samples':len(rows),'links':len(links),'bytes':sum((root/r['file']).stat().st_size for r in rows)}))
raise SystemExit(0 if result['passed'] else 1)
