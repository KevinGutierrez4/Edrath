"""Three public-library sounds, respecting the provider's three-per-day allowance."""
from pathlib import Path
import hashlib,json,urllib.request
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'ArtDirection/audio/CharacterPolish_r02/Sources'
manifest=OUT/'NpcEmotes.json'
if manifest.exists():raise RuntimeError('Do not repeat daily downloads; inspect previous receipt')
rows=[]
for number,label in [('07','curious-huh'),('06','thinking-hmm'),('02','chuckle')]:
    page='https://sfxmint.com/sounds/character-emote-'+number;target=OUT/('npc-'+label+'.mp3')
    try:
        if target.exists():raise RuntimeError('Preserve existing recording')
        with urllib.request.urlopen(page,timeout=30) as f:html=f.read(1024*1024).decode('utf-8')
        if 'CC0' not in html:raise RuntimeError('Missing public-library CC0 declaration')
        (OUT/('npc-'+label+'-source-page.html')).write_text(html,encoding='utf-8')
        with urllib.request.urlopen('https://sfxmint.com/dl/character-emote-'+number+'.mp3',timeout=30) as f:
            data=f.read(2*1024*1024+1);mime=f.headers.get('Content-Type','')
        if len(data)>2*1024*1024 or not ('audio' in mime or data.startswith(b'ID3')):raise RuntimeError('Expected bounded MP3 audio')
        target.write_bytes(data);rows.append({'file':target.relative_to(ROOT).as_posix(),'page':page,'author':'SFXMint','license':'CC0-1.0','sourceType':'AI-generated public-library expression, not a real actor recording or the rejected local oscillator bank','sha256':hashlib.sha256(data).hexdigest(),'bytes':len(data)})
        print(json.dumps({'download':label,'bytes':len(data)}),flush=True)
    except Exception as e:
        rows.append({'page':page,'error':str(e),'downloadSucceeded':False});print(json.dumps(rows[-1]),flush=True)
        # Do not use other identities or retries to bypass service limits/access controls.
        if '429' in str(e) or '403' in str(e):break
with urllib.request.urlopen('https://sfxmint.com/license',timeout=30) as f:license=f.read(1024*1024)
(OUT/'SFXMint-license-page.html').write_bytes(license)
manifest.write_text(json.dumps(rows,indent=2),encoding='utf-8')
