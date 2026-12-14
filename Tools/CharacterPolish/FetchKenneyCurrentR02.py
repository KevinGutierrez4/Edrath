"""Use the public download flow advertised in Kenney's own asset page."""
from pathlib import Path
import hashlib,json,re,urllib.request,urllib.parse,zipfile
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'ArtDirection/audio/CharacterPolish_r02/Sources'
rows=[]
def fetch(url,limit=32*1024*1024):
    request=urllib.request.Request(url,headers={'User-Agent':'Edrath asset provenance review'})
    with urllib.request.urlopen(request,timeout=45) as response:
        data=response.read(limit+1)
        if len(data)>limit:raise RuntimeError('Download exceeds audition scope')
        return data
for slug in ['impact-sounds','rpg-audio','voiceover-pack-fighter']:
    page='https://kenney.nl/assets/'+slug
    try:
        text=fetch(page,2*1024*1024).decode('utf-8')
        key=re.search(r"data-download-id=['\"]([^'\"]+)",text)
        if not key:raise RuntimeError('No official public download id')
        info=json.loads(fetch('https://kenney.nl/download-link/'+key.group(1),1024*1024))
        url=info.get('url') or info.get('download') or info.get('link')
        if not isinstance(url,str):raise RuntimeError('Download response keys: '+str(list(info)))
        target=OUT/(slug+'-current.zip')
        if target.exists():raise RuntimeError('Preserve previous archive')
        data=fetch(urllib.parse.urljoin(page,url))
        if not data.startswith(b'PK'):raise RuntimeError('Expected archive, not an HTML redirect')
        target.write_bytes(data)
        with zipfile.ZipFile(target) as z:
            names=z.namelist();licenses={n:z.read(n).decode('utf-8-sig',errors='replace') for n in names if 'license' in n.lower() and n.lower().endswith('.txt')}
        if not licenses:raise RuntimeError('Missing packaged license')
        for i,(name,text) in enumerate(licenses.items()):(OUT/(slug+'-license-'+str(i)+'.txt')).write_text(text,encoding='utf-8')
        row={'file':target.relative_to(ROOT).as_posix(),'page':page,'author':'Kenney','license':'CC0-1.0','bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),'members':names,'candidateOnly':True,'publicDownloadFlow':True}
        rows.append(row);print(json.dumps({'source':slug,'bytes':len(data),'audioNames':[n for n in names if n.lower().endswith(('.wav','.ogg','.mp3'))][:85]}),flush=True)
    except Exception as e:
        rows.append({'page':page,'error':str(e),'downloadSucceeded':False});print(json.dumps(rows[-1]),flush=True)
(OUT/'KenneyCurrentSources.json').write_text(json.dumps(rows,indent=2),encoding='utf-8')
