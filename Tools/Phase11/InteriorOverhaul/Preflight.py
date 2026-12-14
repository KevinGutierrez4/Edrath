import json,hashlib
from pathlib import Path
from PIL import Image
b=Path('.phase-evidence/XalkoraInteriorOverhaul_20261208'); checks=[]
for p in b.rglob('*.png'):
    try:
        with Image.open(p) as image: image.load()
        checks.append({'path':p.as_posix(),'pass':True})
    except Exception as error: checks.append({'path':p.as_posix(),'pass':False,'error':str(error)})
ids=json.loads((b/'RegistryIds.json').read_text()); current={}
for line in Path('ArtDirection/assets.jsonl').read_text(encoding='utf8').splitlines():
    row=json.loads(line)
    if row['id'] in ids: current[row['id']]=row
files=0
for row in current.values():
    for item in row['files']:
        p=Path(item['path']); ok=p.is_file() and hashlib.sha256(p.read_bytes()).hexdigest()==item['sha256']; files+=1
        checks.append({'path':p.as_posix(),'pass':ok})
result={'provisional':True,'registryFiles':files,'png':len(checks)-files,'passed':all(x['pass'] for x in checks),'checks':checks}
(b/'PreflightIntegrity.json').write_text(json.dumps(result,indent=2),encoding='utf8')
print(json.dumps({k:v for k,v in result.items() if k!='checks'}))
raise SystemExit(0 if result['passed'] else 2)
