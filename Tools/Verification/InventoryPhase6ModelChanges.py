import pathlib,json,hashlib,datetime
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01';backup=root/'.phase-backups/Phase6ModelIntegration_20261115_01'
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
before=json.loads((backup/'Manifest.json').read_text())['files'];old={f['path']:f for f in before};changes=[];missing=[]
allowed={'Assets/Game/Scripts/Runtime/Inventory/InventoryState.cs','Assets/Game/Scripts/Runtime/Inventory/InventoryPanel.cs',*[f'Assets/Game/Scripts/Phase6/Runtime/{n}.cs' for n in ['InventoryDemoHost','InventoryWorldSource','InventoryPropView','InventoryNativeVerification','InventoryCampaignExtensions']],*[f'Assets/Game/Scripts/Phase6/Tests/PlayMode/{n}.cs' for n in ['InventoryDesignJourneyTests','InventoryIntegratedJourneyTests']],*[f'Assets/Game/Resources/InventoryProps/{n}.prefab' for n in ['Workbench','Blacksmith','Merchant','Mineral','Plant','Quest']],'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl'}
for row in before:
    p=root/row['path']
    if not p.exists():missing.append(row['path']);continue
    current=digest(p)
    if current!=row['sha256']:changes.append(dict(path=row['path'],before=row['sha256'],after=current,authorizedPath=row['path'] in allowed))
new=[]
for folder in ['Assets','Packages','ProjectSettings']:
    for p in (root/folder).rglob('*'):
        if p.is_file() and p.relative_to(root).as_posix() not in old:new.append(dict(path=p.relative_to(root).as_posix(),sha256=digest(p),bytes=p.stat().st_size))
sources=[]
for row in json.loads((e/'Sources.json').read_text()):sources.append(dict(id=row['id'],stagedMatches=digest(root/row['staged'])==row['sha256'],downloadMatches=digest(pathlib.Path(row['source']))==row['sha256']))
prefix=(root/'ArtDirection/assets.jsonl').read_bytes().startswith((backup/'ArtDirection/assets.jsonl').read_bytes())
result=dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),baselineFiles=len(before),changed=changes,new=new,missing=missing,unexpected=[r for r in changes if not r['authorizedPath']],originalSources=sources,ledgerPrefixPreserved=prefix)
(e/'ChangeManifest.json').write_text(json.dumps(result,indent=2),encoding='utf-8');print(json.dumps(dict(changed=len(changes),new=len(new),missing=missing,unexpected=result['unexpected'],sources=sources,ledgerPrefixPreserved=prefix)),flush=True)
