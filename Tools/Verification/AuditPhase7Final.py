"""Read-only content and backup correspondence. Writes a fresh evidence file only."""
import pathlib,sys,json,hashlib,datetime
ROOT=pathlib.Path(__file__).resolve().parents[2];E=ROOT/'Docs/Phase7/Evidence/20261116-01'
ident=sys.argv[1];build=sys.argv[2] if len(sys.argv)>2 else None
output=E/(ident+'.json');assert not output.exists(),'Fresh audit required'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
baseline=ROOT/'.phase-backups/Phase7Before_20261116_01';before=json.loads((baseline/'Manifest.json').read_text(encoding='utf-8'))['files'];changed=[];missing=[];backupErrors=[]
current={}
for f in before:
    rel=f['path'];p=ROOT/rel;b=baseline/rel
    if not b.exists() or sha(b)!=f['sha256']:backupErrors.append(rel)
    if not p.exists():missing.append(rel);continue
    h=sha(p);current[rel]=h
    if h!=f['sha256']:changed.append(rel)
allowed={'Assets/Game/Scripts/Phase4/Runtime/ArenaDirector.cs','Assets/Game/Scripts/Phase4/Runtime/ArenaHud.cs','Assets/Game/Scripts/Phase6/Runtime/InventoryDemoHost.cs','Assets/Game/Scripts/Runtime/SceneFlow/Bootstrap.cs','Assets/Game/Scripts/Runtime/SceneFlow/SceneLoader.cs','Assets/Game/Scripts/Runtime/Save/SaveData.cs','Assets/Game/Scripts/Runtime/Save/SaveStore.cs','Assets/Game/Scripts/Runtime/Save/RestPoint.cs','ProjectSettings/EditorBuildSettings.asset','ArtDirection/assets.jsonl','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'}
r=dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),baselineFiles=len(before),changed=changed,unexpectedChanges=sorted(set(changed)-allowed),missing=missing,backupErrors=backupErrors)
latest={}
for line in (ROOT/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines():
    item=json.loads(line);latest[item['id']]=item
f7=[v for k,v in latest.items() if k.startswith('phase7/')];r['f7Registry']={'entries':len(f7),'errors':[f['path'] for item in f7 for f in item['files'] if not (ROOT/f['path']).exists() or sha(ROOT/f['path'])!=f['sha256']]}
if build:
    source=json.loads((E/(build+'.source.json')).read_text(encoding='utf-8'));main={}
    for base in ['Assets','Packages','ProjectSettings']:
        for p in (ROOT/base).rglob('*'):
            if p.is_file():rel=p.relative_to(ROOT).as_posix();main[rel]=current.get(rel) or sha(p)
    r['buildCorrespondence']={'build':build,'testedSourceFiles':len(source),'differences':[k for k in source if main.get(k)!=source[k]],'mainOnly':[k for k in main if k not in source]}
output.write_text(json.dumps(r,indent=2),encoding='utf-8');print(json.dumps(r),flush=True)
sys.exit(0 if not (r['unexpectedChanges'] or missing or backupErrors or r['f7Registry']['errors']) else 2)
