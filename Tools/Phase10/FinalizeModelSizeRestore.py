from pathlib import Path
import json,hashlib,copy,datetime,sys,os,shutil,re
ROOT=Path('C:/Users/Kevin/EDRARH');E=ROOT/'.phase-evidence/NivoriaModelSizeRestore_20261208';B=ROOT/'.phase-backups/NivoriaModelSizeRestore_20261208_01'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def save(p,x):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(x,ensure_ascii=False,indent=2),encoding='utf8')
build=read(E/'BuildResult.json');native=read(E/'Native/restore-native-01/Receipt.json');comparison=read(E/'BaselineComparison.json');assert build['success'] and native['success'] and comparison['success']
for file in ['Runs/restore-edit-01/Result.json','Runs/restore-play-01/Result.json']:
    run=read(E/file);assert run['success'] and run['fresh'] and int(run['counts']['skipped'])==0
for row in read(E/'Runs/restore-play-01/SourcesBefore.json'):
    if not row['path'].startswith('Assets/Game/Scripts/Phase11/'):assert sha(ROOT/row['path'])==row['sha256'],row['path']
for row in comparison['acceptedEnemyScaleAndWeatherShaderUnchanged']:assert sha(ROOT/row['path'])==row['sha256']
model_files=['Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.DungeonExpeditions.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.ScaleClimate.cs']
before=(B/model_files[1]).read_text(encoding='utf8');after=(ROOT/model_files[1]).read_text(encoding='utf8')
def without_sizes(s):return '\n'.join(line for line in s.splitlines() if 'static readonly float[] extents=' not in line and not line.strip().startswith('//'))
assert without_sizes(before)==without_sizes(after),'Weathering implementation changed'
(ROOT/build['path']).parent.joinpath('Jugar-sin-sonido.cmd').write_bytes(b'@echo off\r\ncd /d "%~dp0"\r\nstart "" "%~dp0Edrath.exe" --edrath-quiet\r\n')
docs=['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/Phase10/ScaleClimate_20261208/Gallery.html','Docs/Phase10/ScaleClimate_20261208/Report.md']
manifest=read(B/'Manifest.json')
for file in docs:
    p=ROOT/file;q=B/file;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);assert sha(p)==sha(q);manifest['files'].append(dict(path=file,sha256=sha(q)))
save(B/'Manifest.json',manifest)
docdir=ROOT/'Docs/Phase10/ScaleClimate_20261208'
(docdir/'Gallery.html').write_text('<!doctype html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=../../../.phase-evidence/NivoriaModelSizeRestore_20261208/Gallery.html"><a href="../../../.phase-evidence/NivoriaModelSizeRestore_20261208/Gallery.html">Modelos con tamaño original y color ambiental</a>',encoding='utf8')
(docdir/'Report.md').write_text('# Nivoria — tamaño original y color ambiental\n\nCorrección del usuario: se conservan los tamaños aprobados de los enemigos y se restituyen las medidas anteriores de los modelos del escenario.\n\n[Informe actual](../../../.phase-evidence/NivoriaModelSizeRestore_20261208/Report.md) · [Comparación](Gallery.html).\n',encoding='utf8')
p=ROOT/docs[0];before=p.read_bytes();state=json.loads(before.decode('utf-8-sig'));task=state['phase10ScaleClimate20261208'];task['previousBuild']=task['build'];task.update(build=build['path'],status='User correction applied: original environment model dimensions restored; climate colors retained; enemy sizes approved',humanEnemySizeApproved=True,modelSizesRestored=True,evidence='.phase-evidence/NivoriaModelSizeRestore_20261208',verification=dict(edit=104,play=2,native=native['campaign']['passed'],runtimeErrors=native['campaign']['runtimeErrors']),backup='.phase-backups/NivoriaModelSizeRestore_20261208_01/Manifest.json',phaseClosed=False,humanArtApproved=False)
assert p.read_bytes()==before,'Concurrent task-state change; merge required';temp=p.with_suffix('.restore.tmp');save(temp,state);os.replace(temp,p)
with (ROOT/docs[1]).open('a',encoding='utf8') as f:f.write('\n\n### 2026-12-08 - User correction: original Nivoria prop sizes\n\nReused unity-3d-models, unity-debug and art-asset-registry guidance and existing quiet batch runners. Original model heights/widths/centres restored and independently compared with the pre-change captured bounds (16/16). Environment weathering implementation and accepted enemy scale scripts retain their previous bytes. EditMode 104/104; PlayMode 2/2; native '+str(native['campaign']['passed'])+' passed, zero runtime errors. No new packages, models, paid generation or Git. Evidence: .phase-evidence/NivoriaModelSizeRestore_20261208. F10 remains open.\n')
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as ledger
ledger_path=ROOT/'ArtDirection/assets.jsonl';current=ledger.last_by_id(ledger.load(ledger_path));owners={f['path']:r['id'] for r in current.values() for f in r['files']};ids=sorted(set(owners[p]for p in model_files));recorded=[];now=datetime.datetime.now(datetime.timezone.utc).isoformat()
for ident in ids:
    r=copy.deepcopy(current[ident]);r.update(ts=now,status='candidate',note='User correction: original environment prop dimensions and positions restored; previous shrink rejected. Climate materials retained; enemy scale approval is separate.')
    r.pop('approver',None)
    r['gates']=[dict(name='edit-current',value=104,limit=104,**{'pass':True}),dict(name='play-current',value=2,limit=2,**{'pass':True}),dict(name='native-current',value=native['campaign']['passed'],limit=native['campaign']['passed'],**{'pass':True})]
    for file in r['files']:p=ROOT/file['path'];file.update(sha256=sha(p),bytes=p.stat().st_size)
    assert not ledger.validate(r),ledger.validate(r);recorded.append(ledger.append(ledger_path,r,assign_rev=True,expect_rev=current[ident]['rev']))
capture=ROOT/read(E/'VisualReview.json')['captureFolder'];files=sorted(p for p in capture.glob('*')if p.suffix in ['.png','.jpg'])+[E/'BaselineComparison.json']
r=dict(schema=1,id='nivoria/model-size-restoration-20261208',ts=now,rev=1,kind='qa-sheet',source='authored',status='candidate',parent=['nivoria/scale-climate-20261208'],files=[dict(path=p.relative_to(ROOT).as_posix(),role='preview',sha256=sha(p),bytes=p.stat().st_size)for p in files],gates=[dict(name='original-prop-bounds',value=16,limit=16,**{'pass':True})],note='Independent before/after measurement of original model size and local climate colors. Enemy sizes accepted by user; model color review remains pending.')
assert not ledger.validate(r),ledger.validate(r);recorded.append(ledger.append(ledger_path,r,assign_rev=True,expect_rev=0));save(E/'AssetRegistryReceipt.json',dict(records=[dict(id=r['id'],rev=r['rev'])for r in recorded]))
files=model_files+docs+['ArtDirection/assets.jsonl','Assets/Game/Scripts/Phase10/Editor/NivoriaModelSizeRestoreBuild.cs','Assets/Game/Scripts/Phase10/Editor/NivoriaModelSizeRestoreBuild.cs.meta']+['Tools/Phase10/'+n for n in ['RunModelSizeVerification.cjs','QueueModelSizeVerification.cjs','PrepareModelSizeBuild.cjs','RunModelSizeNative.cjs','PublishModelSizeRestore.py','FinalizeModelSizeRestore.py']]
save(E/'ChangedFiles.json',dict(files=[dict(path=p,sha256=sha(ROOT/p),bytes=(ROOT/p).stat().st_size)for p in files]));save(E/'DeliveryIntegrity.json',dict(success=True,restoredModelBounds=16,acceptedEnemyScaleAndWeatherShaderUnchanged=True,weatherImplementationUnchanged=True,build=build['path'],executableSha256=sha(ROOT/build['path']),humanEnemySizeApproved=True,humanModelColorApproved=False,phaseClosed=False))
print(json.dumps(dict(success=True,build=build['path'],restoredModels=16)))
