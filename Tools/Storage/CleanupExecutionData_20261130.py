import json,gzip
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01'
with gzip.open(doc/'RetiredCapturesPlan.json.gz','rt',encoding='utf-8') as f:captures=json.load(f)
excluded=[v for v in captures['targets'] if any(word in Path(v['path']).name.casefold() for word in ('before','after','baseline','compar'))]
selected=[v for v in captures['targets'] if v not in excluded]
(doc/'CaptureRemovalFiles.json').write_text(json.dumps(selected,indent=2),encoding='utf-8')
(doc/'CaptureAdditionalProtection.json').write_text(json.dumps(excluded,indent=2),encoding='utf-8')
with gzip.open(doc/'IntegrityBefore.json.gz','rt',encoding='utf-8') as f:baseline=json.load(f)
(doc/'MetadataGuards.json').write_text(json.dumps(baseline['protected'],indent=2),encoding='utf-8')
print(json.dumps(dict(captures=len(selected),additionalProtected=len(excluded),logicalBytes=sum(v['bytes'] for v in selected))))
