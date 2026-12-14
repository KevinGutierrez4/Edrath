import sys,json,hashlib,re
from pathlib import Path
from PIL import Image
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
root=Path.cwd(); base=root/(sys.argv[1] if len(sys.argv)>1 else '.phase-evidence/XalkoraInteriorOverhaul_20261208')
png=[]
for p in [base/v['poster'] for v in json.loads((base/'Videos.json').read_text(encoding='utf8'))]:
    try:
        with Image.open(p) as image:
            image.verify()
        with Image.open(p) as image:
            image.load(); size=list(image.size)
        png.append(dict(path=p.relative_to(root).as_posix(),pass_=True,size=size))
    except Exception as error:
        png.append(dict(path=p.relative_to(root).as_posix(),pass_=False,error=str(error)))
(base/'PngIntegrity.json').write_text(json.dumps(png,indent=2),encoding='utf8')
ids=json.loads((base/'RegistryIds.json').read_text()); rows={}
for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf8').splitlines():
    row=json.loads(line)
    if row['id'] in ids: rows[row['id']]=row
audit=[]
for ident in ids:
    row=rows[ident]; errors=ledger.validate(row)
    for file in row['files']:
        p=root/file['path']; current=hashlib.sha256(p.read_bytes()).hexdigest() if p.is_file() else None
        audit.append(dict(id=ident,path=file['path'],pass_=current==file['sha256'],schemaErrors=errors))
(base/'FinalHashAudit.json').write_text(json.dumps(audit,indent=2),encoding='utf8')
html=(base/'Gallery.html').read_text(encoding='utf8'); links=[]
for link in re.findall(r'(?:href|src)="([^"]+)"',html):
    if '://' in link: continue
    links.append(dict(path=link,pass_=(base/link).is_file()))
(base/'GalleryLinks.json').write_text(json.dumps(links,indent=2),encoding='utf8')
passed=all(x['pass_'] for x in png+audit+links) and all(not x['schemaErrors'] for x in audit)
print(json.dumps(dict(png=len(png),hashes=len(audit),links=len(links),passed=passed,scope='Current task files only; no assertion about historical global ledger')))
sys.exit(0 if passed else 2)

