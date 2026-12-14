import os,json,gzip,hashlib,shutil
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01'
targets=['Builds/Windows/edrath-f9-cumulative-'+s for s in ['20261129-03','20261129-04','20261129-06','20261130-01','20261130-02','20261130-03']]
keep=['Builds/Windows/edrath-f9-cumulative-'+s for s in ['20261130-07','20261130-04','20261129-02','20261128-05','20261122-04']]+['Builds/Windows/edrath-f7-integrated-20261117-01']
def sha(p):
    h=hashlib.sha256()
    with open(p,'rb') as f:
        while b:=f.read(1024*1024):h.update(b)
    return h.hexdigest()
def files(folder):
    for current,dirs,names in os.walk(root/folder,followlinks=False):
        for d in dirs:
            s=os.lstat(Path(current)/d)
            if getattr(s,'st_file_attributes',0)&0x400:raise ValueError('Reparse directory: '+str(Path(current)/d))
        for name in names:
            p=Path(current)/name;s=p.lstat()
            if getattr(s,'st_file_attributes',0)&0x400:raise ValueError('Reparse file: '+str(p))
            yield dict(path=p.relative_to(root).as_posix(),bytes=s.st_size,mtime=s.st_mtime,ino=str(s.st_ino),links=s.st_nlink,sha256=sha(p))
if (doc/'RemovalPlan.json').exists():raise ValueError('Preserve prior preparation')
for folder in targets+keep:
    p=root/folder
    if not p.resolve().is_relative_to((root/'Builds/Windows').resolve()):raise ValueError(folder)
    if not (p/'Edrath.exe').is_file():raise ValueError('Expected actual complete build '+folder)
for f in ['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md']:
    p=doc/'BeforeMetadata'/f;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(root/f,p)
source=json.loads((root/'Docs/Phase9/FirstLamentRoute_20261130_01/BuildGate.json').read_text(encoding='utf-8'))['sources']
bad=[f['path'] for f in source if not (root/f['path']).is_file() or sha(root/f['path'])!=f['sha256']]
if bad:raise ValueError('Sources changed before cleanup: '+str(bad))
protected=[dict(path=f['path'],sha256=sha(root/f['path'])) for f in json.loads((root/'Docs/DevelopmentRoadmap/StorageCleanup_20261129_01/ProtectedFiles.json').read_text(encoding='utf-8-sig'))]
baseline=dict(sources=source,protected=protected,retained=[])
for folder in keep:
    items=list(files(folder));baseline['retained'].extend(items);print('Verified retained build:',folder,len(items),flush=True)
groups=[]
for folder in targets:
    items=list(files(folder));out=doc/('Retired-'+Path(folder).name+'.json.gz')
    with gzip.open(out,'wt',encoding='utf-8') as f:json.dump(items,f,separators=(',',':'))
    groups.append(dict(path=folder,files=len(items),logicalBytes=sum(f['bytes'] for f in items),reason='Superseded intermediate build. Current 20261130-07 and 20261130-04 recovery retained, plus four explicitly protected references. Source content, test results, screenshots and reports retained.',manifest=out.relative_to(root).as_posix()))
with gzip.open(doc/'IntegrityBefore.json.gz','wt',encoding='utf-8') as f:json.dump(baseline,f,separators=(',',':'))
plan=dict(authority='User 30/11/2026: elimina cosas del proyecto que ya no se usen, incluyendo imágenes descartadas. Scoped execution removes only verified superseded compiled payloads; no protected references, source art, final evidence or backups.',targets=groups,keep=keep,freeBefore=shutil.disk_usage(root).free)
(doc/'RemovalPlan.json').write_text(json.dumps(plan,indent=2),encoding='utf-8');print(json.dumps(dict(prepared=True,targets=groups),indent=2))
