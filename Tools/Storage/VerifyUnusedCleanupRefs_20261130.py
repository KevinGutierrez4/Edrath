import json,gzip
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01'
with gzip.open(doc/'RetiredCapturesPlan.json.gz','rt',encoding='utf-8') as f:plan=json.load(f)
missing=[p for p in plan['existingImageReferences'] if not (root/p).is_file()]
if missing:raise ValueError(missing)
old=json.loads((doc/'BeforeMetadata/Docs/DevelopmentRoadmap/CurrentTaskState.json').read_text(encoding='utf-8-sig'));new=json.loads((root/'Docs/DevelopmentRoadmap/CurrentTaskState.json').read_text(encoding='utf-8-sig'))
for key,value in old.items():
    if new[key]!=value:raise ValueError('Previous state changed: '+key)
oldlog=(doc/'BeforeMetadata/Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').read_bytes()
if not (root/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').read_bytes().startswith(oldlog):raise ValueError('Usage log not append-only')
for p in ['CleanupReport.md','ManualCleanup.md','RemovalPlan.json','MetadataGuards.json','CaptureRemovalFiles.json']:
    if not (doc/p).is_file():raise FileNotFoundError(p)
if (doc/'DeletionJournal.jsonl').exists():raise ValueError('Unexpected deletion journal')
data=dict(passed=True,scope='Verification of blocked cleanup preparation, not space freed',imageReferencesChecked=len(plan['existingImageReferences']),missingReferences=missing,previousStateKeysPreserved=len(old),usageAppendOnly=True,filesDeleted=0)
(doc/'ReferenceVerification.json').write_text(json.dumps(data,indent=2),encoding='utf-8');print(json.dumps(data))
