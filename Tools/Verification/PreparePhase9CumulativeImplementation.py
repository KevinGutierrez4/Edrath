"""Verified selective backup and source baseline for the authorized F9 work."""
import pathlib,json,hashlib,shutil,datetime,sys
sys.stdout.reconfigure(encoding='utf-8')
root=pathlib.Path(__file__).resolve().parents[2]
e=root/'Docs/Phase9/Evidence/FreeImplementation_20261121_01';e.mkdir(parents=True,exist_ok=True)
b=root/'.phase-backups/Phase9FreeImplementation_20261121_01'
assert not b.exists(),'Fresh backup required.'
def sha(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
paths=[root/p for p in ['Assets/Scenes/VeldrathReference.unity','Assets/Scenes/VeldrathReference.unity.meta','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl']]
for folder,pattern in [('Assets/Game/Scripts/Phase7/Runtime','*.cs'),('Assets/Game/Scripts/Phase7/Editor','*.cs'),('Assets/Game/Scripts/Runtime/Persistence','*.cs'),('Assets/Game/Scripts/Runtime/Save','*.cs'),('Assets/Game/Data/Phase9Veldrath/FamilyProfiles','*.asset'),('Assets/Game/Resources','F9*.asset')]:paths+=list((root/folder).glob(pattern))
paths+=[root/'Assets/Game/Scripts/Editor/PhaseTwoBillboardVerification.cs']
entries=[]
for p in sorted(set(paths)):
    if not p.is_file():continue
    relative=p.relative_to(root);q=b/relative;q.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(p,q)
    assert sha(p)==sha(q)
    entries.append(dict(path=relative.as_posix(),bytes=p.stat().st_size,sha256=sha(p)))
(b/'Manifest.json').write_text(json.dumps(dict(dateLocal='2026-11-21',verified=True,entries=entries),indent=2),encoding='utf-8')
protected={p.relative_to(root).as_posix():dict(bytes=p.stat().st_size,sha256=sha(p)) for d in ['Assets','Packages','ProjectSettings'] for p in (root/d).rglob('*') if p.is_file()}
(e/'ProtectedBefore.json').write_text(json.dumps(protected,indent=2),encoding='utf-8')
source=pathlib.Path('C:/Codex/Cuenta2/attachments/860478eb-cf7b-4f7e-a32c-e01eb6b35245/Pasted text.txt')
(e/'SourceInstruction.original.txt').write_bytes(source.read_bytes())
prior=json.loads((root/'Docs/Phase9/Evidence/FreeAssetAudit_20261121_01/ProtectedBefore.json').read_text(encoding='utf-8'))
common=set(prior)&set(protected);changed=[p for p in common if prior[p]!=protected[p]]
(e/'InitialReceipt.json').write_text(json.dumps(dict(dateLocal='2026-11-21',account='Cuenta2',host='VS Code Insiders',codexHome='C:/Codex/Cuenta2',priorAuditCommonFiles=len(common),changedSinceAudit=changed,backupEntries=len(entries),protectedFiles=len(protected),freeBytes=shutil.disk_usage(root).free,editorInitiallyRunning=False,budgetUSD=0,phase9Closed=False),indent=2),encoding='utf-8')
print(json.dumps(dict(backup=str(b),backedUp=len(entries),protected=len(protected),changedSinceAudit=changed,freeBytes=shutil.disk_usage(root).free)))
