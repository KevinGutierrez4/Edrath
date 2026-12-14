"""Public, small CC0 source downloads for audition only. Never writes Assets."""
from pathlib import Path
import hashlib,json,re,urllib.request,zipfile

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'ArtDirection/audio/CharacterPolish_r02/Sources'
OUT.mkdir(parents=True,exist_ok=True)
sources=[
 ('kenney-impact.zip','https://kenney.nl/media/pages/assets/impact-sounds/87b4ddecda-1677589768/kenney_impact-sounds.zip','https://kenney.nl/assets/impact-sounds','Kenney','CC0-1.0'),
 ('kenney-fighter.zip','https://kenney.nl/media/pages/assets/voiceover-pack-fighter/6ceb77c6f1-1677589837/kenney_voiceover-pack-fighter.zip','https://kenney.nl/assets/voiceover-pack-fighter','Kenney','CC0-1.0'),
 ('littlegrunts.ogg','https://opengameart.org/sites/default/files/littlegrunts.ogg','https://opengameart.org/content/little-grunts','crueltyinc','CC0-1.0'),
]
rows=[]
for name,url,page,author,license in sources:
    target=OUT/name
    if target.exists():raise RuntimeError('Preserve existing download: '+str(target))
    try:
        req=urllib.request.Request(url,headers={'User-Agent':'Edrath asset provenance review'})
        with urllib.request.urlopen(req,timeout=40) as response:
            data=response.read(24*1024*1024+1)
            if len(data)>24*1024*1024:raise RuntimeError('Source exceeds scoped download limit')
        target.write_bytes(data)
        row={'file':target.relative_to(ROOT).as_posix(),'download':url,'page':page,'author':author,'license':license,'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),'candidateOnly':True}
        if target.suffix=='.zip':
            with zipfile.ZipFile(target) as archive:
                row['members']=archive.namelist()
                licenses=[p for p in archive.namelist() if 'license' in p.lower() and p.lower().endswith('.txt')]
                for i,entry in enumerate(licenses):
                    text=archive.read(entry).decode('utf-8-sig',errors='replace');(OUT/(target.stem+'-license-'+str(i)+'.txt')).write_text(text,encoding='utf-8')
                if not licenses:row['licenseFileMissing']=True
        rows.append(row);print(json.dumps({'source':name,'bytes':len(data),'members':len(row.get('members',[]))}),flush=True)
    except Exception as e:
        rows.append({'source':name,'page':page,'error':str(e),'downloadSucceeded':False});print(json.dumps(rows[-1]),flush=True)
# Retrieve the unavailable-through-web RPG page directly, without accounts or bypasses.
try:
    page='https://kenney.nl/assets/rpg-audio'
    req=urllib.request.Request(page,headers={'User-Agent':'Edrath asset provenance review'})
    with urllib.request.urlopen(req,timeout=30) as response:text=response.read(2*1024*1024).decode('utf-8')
    links=re.findall(r'href=[\"\']([^\"\']+\.zip)[\"\']',text)
    (OUT/'rpg-download-links.json').write_text(json.dumps({'page':page,'links':links},indent=2),encoding='utf-8')
    print(json.dumps({'rpgLinks':links}),flush=True)
except Exception as e:print(json.dumps({'rpgPageError':str(e)}),flush=True)
(OUT/'Sources.json').write_text(json.dumps(rows,indent=2),encoding='utf-8')
for row in rows:
    if 'members' in row:
        print(json.dumps({'source':row['file'],'audioNames':[p for p in row['members'] if p.lower().endswith(('.wav','.ogg','.mp3'))][:85]}),flush=True)
