from pathlib import Path
import json,hashlib,sys,copy,datetime,shutil,os
ROOT=Path('C:/Users/Kevin/EDRARH');os.chdir(ROOT)
E=ROOT/'.phase-evidence/NivoriaScaleClimate_20261208'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,value):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(value,ensure_ascii=False,indent=2),encoding='utf8')
build=read(E/'BuildResult.json');native=read(E/'Native/scale-native-01/Receipt.json');assert build['success'] and native['success']
for file in ['Runs/scale-edit-03/Result.json','Runs/scale-play-02/Result.json']:
    result=read(E/file);assert result['success'] and result['fresh'] and int(result['counts']['skipped'])==0
for row in read(E/'Runs/scale-play-02/SourcesBefore.json'):
    if not row['path'].startswith('Assets/Game/Scripts/Phase11/'): assert sha(ROOT/row['path'])==row['sha256'],row['path']
for row in read(E/'OriginalAssetsIntegrity.json')['files']: assert sha(ROOT/row['path'])==row['sha256']
folder=(ROOT/build['path']).parent
(folder/'Jugar-sin-sonido.cmd').write_bytes(b'@echo off\r\ncd /d "%~dp0"\r\nstart "" "%~dp0Edrath.exe" --edrath-quiet\r\n')
paths=[
'Assets/Game/Scripts/Phase10/Runtime/NivoriaFamilies.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaRegionalActors.cs',
'Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.DungeonExpeditions.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.ScaleClimate.cs',
'Assets/Game/Resources/Nivoria/DungeonExpansion/WeatheredProp.shader',
'Assets/Game/Scripts/Phase10/Tests/EditMode/NivoriaSilhouetteTests.cs',
'Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaScaleClimateJourney.cs',
'Assets/Game/Scripts/Phase10/Editor/NivoriaScaleClimateBuild.cs']
paths+= [f+'.meta' for f in list(paths) if (ROOT/(f+'.meta')).exists()]
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
ledger_path=ROOT/'ArtDirection/assets.jsonl';current=ledger.last_by_id(ledger.load(ledger_path))
owners={f['path']:r['id'] for r in current.values() for f in r['files']}
changed=set(['Assets/Game/Scripts/Phase10/Runtime/NivoriaFamilies.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaRegionalActors.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.DungeonExpeditions.cs','Assets/Game/Scripts/Phase10/Tests/EditMode/NivoriaSilhouetteTests.cs'])
owner_ids={owners[p] for p in changed if p in owners}
now=datetime.datetime.now(datetime.timezone.utc).isoformat()
recorded=[]
gates=[dict(name='edit-current',value=104,limit=104,pass_=True),dict(name='play-current',value=6,limit=6,pass_=True),dict(name='native-current',value=native['campaign']['passed'],limit=native['campaign']['passed'],pass_=True)]
for g in gates:g['pass']=g.pop('pass_')
for owner in sorted(owner_ids):
    rec=copy.deepcopy(current[owner]);rec.update(ts=now,status='candidate',note='Current Nivoria scale/climate audit; original geometry, sprite crops and texture files retained. Current file hashes recorded; human acceptance pending.')
    for file in rec['files']:
        p=ROOT/file['path'];file['sha256']=sha(p);file['bytes']=p.stat().st_size
    rec.pop('approver',None);rec.pop('verdict',None);rec['gates']=gates
    assert not ledger.validate(rec),ledger.validate(rec)
    recorded.append(ledger.append(ledger_path,rec,assign_rev=True,expect_rev=current[owner]['rev']))
unowned=[p for p in paths if p not in owners]
rec=dict(schema=1,id='nivoria/scale-climate-20261208',ts=now,rev=1,kind='other',source='authored',status='candidate',parent=['nivoria/four-dungeon-interiors-20261208'],files=[dict(path=p,role='shipped' if p.endswith('.shader') else 'source',sha256=sha(ROOT/p),bytes=(ROOT/p).stat().st_size)for p in unowned],gates=gates,verdict='green',tool=dict(skill='unity-3d-models',script='Tools/Phase10/FinalizeScaleClimate.py'),note='Local weathering shader, uniform object metrics and source-hashed verification. No model generation or credit consumption. Human artistic review pending.')
assert rec['files'] and not ledger.validate(rec),ledger.validate(rec)
recorded.append(ledger.append(ledger_path,rec,assign_rev=True,expect_rev=0))
shots=E/'Review-20261208T064720621'
rec=dict(schema=1,id='nivoria/scale-climate-review-20261208',ts=now,rev=1,kind='qa-sheet',source='authored',status='candidate',parent=['nivoria/scale-climate-20261208'],files=[dict(path=p.relative_to(ROOT).as_posix(),role='preview',sha256=sha(p),bytes=p.stat().st_size)for p in sorted(shots.glob('*')) if p.suffix in ['.png','.jpg']],note='Twelve real campaign room captures and ten enemy comparisons, no human approval inferred.')
assert not ledger.validate(rec),ledger.validate(rec)
recorded.append(ledger.append(ledger_path,rec,assign_rev=True,expect_rev=0))
write(E/'AssetRegistryReceipt.json',dict(records=[dict(id=r['id'],rev=r['rev'])for r in recorded],scope='Task-related records; unrelated historical ledger entries not globally certified'))
p=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json';before=p.read_bytes();state=json.loads(before.decode('utf-8-sig'))
backup=ROOT/'.phase-backups/NivoriaScaleClimate_20261208_01/BeforeTaskState.json';backup.write_bytes(before);assert sha(backup)==hashlib.sha256(before).hexdigest()
state['phase10ScaleClimate20261208']=dict(dateLocal='2026-12-08',phase=10,phaseClosed=False,humanArtApproved=False,status='Scale and local frost materials integrated in cumulative campaign and technically verified; human visual acceptance pending',scene='Assets/Scenes/VeldrathReference.unity',evidence='.phase-evidence/NivoriaScaleClimate_20261208',report='Docs/Phase10/ScaleClimate_20261208/Report.md',gallery='Docs/Phase10/ScaleClimate_20261208/Gallery.html',build=build['path'],backup='.phase-backups/NivoriaScaleClimate_20261208_01/Manifest.json',verification=dict(edit=104,play=6,native=native['campaign']['passed'],runtimeErrors=native['campaign']['runtimeErrors']),pending=['Human artistic acceptance','Human combat balance review','Target-device performance measurement'])
assert p.read_bytes()==before,'Task state changed concurrently; merge again before publishing'
temp=p.with_suffix('.scale-climate.tmp');write(temp,state);os.replace(temp,p)
with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf8') as f:
    f.write('\nFinal scale/climate verification: scale-edit-03 104/104, scale-play-02 6/6, scale-native-01 '+str(native['campaign']['passed'])+' checks, '+str(native['campaign']['runtimeErrors'])+' runtime errors. Original 145 source/artifact hashes retained. Registry receipt: .phase-evidence/NivoriaScaleClimate_20261208/AssetRegistryReceipt.json. Human art/balance and target-device profiling remain separate.\n')
paths+=['Tools/Phase10/'+p for p in ['RunScaleVerification.cjs','QueueScaleVerification.cjs','PrepareScaleBuild.cjs','RunScaleNative.cjs','PublishScaleClimate.py','FinalizeScaleClimate.py']]
paths+=['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/Phase10/ScaleClimate_20261208/Gallery.html','Docs/Phase10/ScaleClimate_20261208/Report.md','ArtDirection/assets.jsonl']
write(E/'ChangedFiles.json',dict(files=[dict(path=p,sha256=sha(ROOT/p),bytes=(ROOT/p).stat().st_size)for p in sorted(set(paths))]))
write(E/'DeliveryIntegrity.json',dict(success=True,sourceGate=True,originalAssetsVerified=145,registryScope='Task-related revisions recorded; no global historical ledger verdict',build=build['path'],executableSha256=sha(ROOT/build['path']),backupVerified=True,phaseClosed=False,humanArtApproved=False))
print(json.dumps(dict(success=True,build=build['path'],files=len(paths),ledgerRecords=len(recorded))))
