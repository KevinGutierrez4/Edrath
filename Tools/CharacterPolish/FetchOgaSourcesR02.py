from pathlib import Path
import hashlib,json,re,urllib.request,zipfile
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'ArtDirection/audio/CharacterPolish_r02/Sources';rows=[]
for slug in ['80-cc0-rpg-sfx','50-rpg-sound-effects','male-gruntyelling-sounds','rpg-sound-pack']:
    page='https://opengameart.org/content/'+slug
    try:
        with urllib.request.urlopen(page,timeout=30) as f:text=f.read(2*1024*1024).decode('utf-8')
        if 'creativecommons.org/publicdomain/zero' not in text:raise RuntimeError('Expected CC0 badge')
        (OUT/(slug+'-source-page.html')).write_text(text,encoding='utf-8')
        links=sorted(set(x for x in re.findall(r'href=[\"\']([^\"\']+)[\"\']',text) if '/sites/default/files/' in x and re.search(r'\.zip(?:\?|$)',x,re.I)))
        if len(links)!=1:raise RuntimeError('Expected one public archive')
        target=OUT/(slug+'.zip')
        if target.exists():raise RuntimeError('Preserve existing source')
        with urllib.request.urlopen(links[0],timeout=45) as f:data=f.read(24*1024*1024+1)
        if len(data)>24*1024*1024 or not data.startswith(b'PK'):raise RuntimeError('Invalid or oversize archive')
        target.write_bytes(data)
        with zipfile.ZipFile(target) as z:
            names=z.namelist()
            for i,n in enumerate(n for n in names if ('license' in n.lower() or 'readme' in n.lower()) and n.lower().endswith('.txt')):
                (OUT/(slug+'-license-'+str(i)+'.txt')).write_bytes(z.read(n))
        row={'file':target.relative_to(ROOT).as_posix(),'page':page,'license':'CC0-1.0','badgeVerified':True,'sha256':hashlib.sha256(data).hexdigest(),'bytes':len(data),'members':names,'candidateOnly':True};rows.append(row)
        audio=[n for n in names if n.lower().endswith(('.wav','.ogg','.mp3','.flac'))]
        print(json.dumps({'source':slug,'bytes':len(data),'audio':audio[:105]}),flush=True)
    except Exception as e:rows.append({'page':page,'error':str(e),'downloadSucceeded':False});print(json.dumps(rows[-1]),flush=True)
(OUT/'OgaSources.json').write_text(json.dumps(rows,indent=2),encoding='utf-8')
