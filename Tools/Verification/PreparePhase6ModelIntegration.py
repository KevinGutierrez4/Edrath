"""Preserve the current inputs and stage user FBX files without executing asset code."""
import pathlib, hashlib, shutil, json, datetime
ROOT=pathlib.Path(__file__).resolve().parents[2]
E=ROOT/'Docs/Phase6/Evidence/ModelIntegration-20261115-01'
BACKUP=ROOT/'.phase-backups/Phase6ModelIntegration_20261115_01'
if BACKUP.exists():raise FileExistsError('Preserve existing checkpoint')
E.mkdir(parents=True,exist_ok=True);BACKUP.mkdir(parents=True)
rows=[]
for folder in ['Assets','Packages','ProjectSettings']:
    for p in (ROOT/folder).rglob('*'):
        if not p.is_file():continue
        dst=BACKUP/p.relative_to(ROOT);dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dst)
        a=hashlib.sha256(p.read_bytes()).hexdigest();assert a==hashlib.sha256(dst.read_bytes()).hexdigest()
        rows.append(dict(path=p.relative_to(ROOT).as_posix(),sha256=a,bytes=p.stat().st_size))
for rel in ['Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl']:
    p=ROOT/rel;dst=BACKUP/rel;dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dst)
    rows.append(dict(path=rel,sha256=hashlib.sha256(p.read_bytes()).hexdigest(),bytes=p.stat().st_size))
(BACKUP/'Manifest.json').write_text(json.dumps(dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),files=rows),indent=2),encoding='utf-8')
names=['88ef8156255d3f3462f558c9f7545db0','8cc3dfa47ed1c71ed3949f476b535d8e','d65eae8f97c46557c55b93c243e2ee54','d85b9b7ad758e7dc0d53f42d761eb195','8d6ec4917a6a851c02712860319a5953','5655f7c62f460ca4cd82315cbe694285']
sources=[]
for name in names:
    p=pathlib.Path('C:/Users/Kevin/Downloads')/(name+'.fbx');dst=ROOT/'ArtDirection/raw/3d/Phase6Models'/name/(name+'.fbx');dst.parent.mkdir(parents=True,exist_ok=True)
    if not dst.exists():shutil.copy2(p,dst)
    h=hashlib.sha256(p.read_bytes()).hexdigest();assert h==hashlib.sha256(dst.read_bytes()).hexdigest()
    sources.append(dict(id=name,source=str(p),staged=dst.relative_to(ROOT).as_posix(),sha256=h,bytes=p.stat().st_size))
(E/'Sources.json').write_text(json.dumps(sources,indent=2),encoding='utf-8')
shutil.copy2('C:/Users/Kevin/.codex/attachments/15ad4f85-224d-4e1d-9974-32c00d66d5a7/Pasted text.txt',E/'SourceInstruction.original.txt')
print(json.dumps(dict(backedUp=len(rows),sources=len(sources))))
