from pathlib import Path
import json,hashlib,shutil
r=Path.cwd();w=r/'.phase-work/NivoriaSpatialPlans_20261208';b=r/'.phase-backups/NivoriaSpatialPlans_20261208_02';expected=json.loads((w/'ExpectedSources.json').read_text());sources=[p for p in(w/'Assets').rglob('*')if p.is_file()and p.suffix in['.cs','.json']]
assert not b.exists(),'Preserve backups'
for p in sources:
 rel=p.relative_to(w).as_posix();target=r/rel;assert target.resolve().is_relative_to(r.resolve())
 if target.exists():assert rel in expected and hashlib.sha256(target.read_bytes()).hexdigest()==expected[rel],rel
 else:assert rel not in expected,rel
b.mkdir(parents=True);manifest=dict(files=[],created=[])
for p in sources:
 rel=p.relative_to(w);target=r/rel
 if target.exists():
  q=b/rel;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(target,q);h=hashlib.sha256(q.read_bytes()).hexdigest();assert h==expected[rel.as_posix()];manifest['files'].append(dict(path=rel.as_posix(),sha256=h))
 else:manifest['created'].append(rel.as_posix())
(b/'Manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
for p in sources:
 target=r/p.relative_to(w);target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target);assert hashlib.sha256(target.read_bytes()).digest()==hashlib.sha256(p.read_bytes()).digest()
print(json.dumps(dict(applied=len(sources),originalsBackedUp=len(manifest['files']),created=len(manifest['created']))))
