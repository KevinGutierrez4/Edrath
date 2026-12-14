import pathlib,hashlib,json,shutil,datetime
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase7/Evidence/20261116-01';backup=root/'.phase-backups/Phase7Before_20261116_01'
assert not backup.exists(),'Preserve checkpoint';backup.mkdir();e.mkdir(parents=True,exist_ok=True);rows=[]
for folder in ['Assets','Packages','ProjectSettings']:
    for p in (root/folder).rglob('*'):
        if not p.is_file():continue
        rel=p.relative_to(root);dest=backup/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest);h=hashlib.sha256(p.read_bytes()).hexdigest();assert h==hashlib.sha256(dest.read_bytes()).hexdigest();rows.append(dict(path=rel.as_posix(),sha256=h))
for rel in ['ArtDirection/assets.jsonl','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt']:
    p=root/rel;dest=backup/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest);rows.append(dict(path=rel,sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
(backup/'Manifest.json').write_text(json.dumps(dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),files=rows),indent=2),encoding='utf-8')
shutil.copy2('C:/Users/Kevin/.codex/attachments/d2d29ca0-ea90-45cf-945c-0658845f361f/Pasted text.txt',e/'SourceInstruction.original.txt');print(json.dumps(dict(files=len(rows),backup=str(backup))))
