from pathlib import Path
import json,hashlib,shutil,datetime
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntranceExpansion_20261207';BACK=ROOT/'.phase-backups/NivoriaEntranceExpansion_20261207_01'
if BACK.exists():raise RuntimeError('Backup already exists; inspect before repeating')
files=['Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.EntranceArt.cs','Assets/Game/Scripts/Phase10/Runtime/NivoriaPermafrostAscent.cs','Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaEntranceJourney.cs','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl']
rows=[]
for name in files:
    src=ROOT/name;dst=BACK/name;dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(src,dst);digest=hashlib.sha256(src.read_bytes()).hexdigest();assert hashlib.sha256(dst.read_bytes()).hexdigest()==digest;rows.append({'path':name,'sha256':digest})
BACK.mkdir(exist_ok=True);DOC.mkdir(parents=True,exist_ok=True)
(BACK/'Manifest.json').write_text(json.dumps({'verified':True,'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'files':rows},indent=2),encoding='utf8')
protected=['Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Assets/Scenes/VeldrathReference.unity','Packages/manifest.json','ProjectSettings/GraphicsSettings.asset']
(DOC/'ProtectedSources.json').write_text(json.dumps([{'path':p,'sha256':hashlib.sha256((ROOT/p).read_bytes()).hexdigest()} for p in protected],indent=2),encoding='utf8')
print(json.dumps({'backupVerified':len(rows),'protectedSources':len(protected)}))
