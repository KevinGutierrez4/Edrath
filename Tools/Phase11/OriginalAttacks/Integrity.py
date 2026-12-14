from pathlib import Path
import json,hashlib,re
from PIL import Image
base=Path('.phase-evidence/XalkoraOriginalAttacks_20261208')
latest={r['id']:r for r in map(json.loads,Path('ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines())}
ids=json.loads((base/'RegistryRuntimeIds.json').read_text())+['xalkora/cut-isolation-'+n+'-20261208' for n in ['priest','priest-safe','mimic','chimera','herald','devorarramas','matriarch','oracle','mother02']]
hashes=[]
for id in ids:
 for f in latest[id]['files']:
  p=Path(f['path']);hashes.append({'id':id,'file':f['path'],'pass':p.is_file() and hashlib.sha256(p.read_bytes()).hexdigest()==f['sha256']})
png=[]
for v in [*json.loads((base/'Videos.json').read_text()),*[{'poster':m['file']} for m in json.loads((base/'CampaignMedia.json').read_text())]]:
 p=base/v['poster']
 try:
  with Image.open(p) as im:im.verify()
  ok=True
 except Exception:ok=False
 png.append({'file':str(p),'pass':ok})
links=[]
for target in re.findall(r'(?:src|href|poster)="([^"]+)"',(base/'Gallery.html').read_text(encoding='utf-8')):
 if '://' not in target:links.append({'target':target,'pass':(base/target).exists()})
report={'scopedFiles':hashes,'posters':png,'links':links,'success':all(r['pass'] for r in hashes+png+links)}
(base/'Integrity.json').write_text(json.dumps(report,indent=2));print(json.dumps({'success':report['success'],'files':len(hashes),'posters':len(png),'links':len(links)}));raise SystemExit(0 if report['success'] else 2)
