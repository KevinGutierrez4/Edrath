from pathlib import Path
import json,hashlib,shutil
r=Path.cwd();w=r/'.phase-work/NivoriaLayouts_20261208';b=r/'.phase-backups/NivoriaLayouts_20261208_01'
expected=json.loads((w/'ExpectedSources.json').read_text());files=sorted((w/'Assets').rglob('*.cs'))
for p in files:
 rel=p.relative_to(w).as_posix();target=r/rel
 if rel in expected:assert hashlib.sha256(target.read_bytes()).hexdigest()==expected[rel],rel
 else:assert not target.exists(),rel
assert not b.exists(),'Preserve backup';b.mkdir(parents=True);rows=[]
for rel in expected:
 p=r/rel;q=b/rel;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);h=hashlib.sha256(q.read_bytes()).hexdigest();assert h==expected[rel];rows.append(dict(path=rel,sha256=h))
(b/'Manifest.json').write_text(json.dumps(dict(files=rows),indent=2),encoding='utf8')
for p in files:
 rel=p.relative_to(w);q=r/rel;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q)
print(json.dumps(dict(applied=len(files),backedUp=len(rows))))
