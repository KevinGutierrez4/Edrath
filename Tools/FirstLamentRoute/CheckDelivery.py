import json,re
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/FirstLamentRoute_20261130_01'
gallery=(doc/'Gallery.html').read_text(encoding='utf-8');refs=re.findall(r'(?:src|href)="([^"]+)"',gallery)
missing=[f for f in refs if not (doc/f).resolve().is_file()]
assert not missing,missing
state=json.loads((root/'Docs/DevelopmentRoadmap/CurrentTaskState.json').read_text(encoding='utf-8'))['phase9FirstLamentRouteTask']
assert state['tests']['edit']==49 and state['tests']['play']==7 and state['tests']['native'] is None
assert state['build'] is None and not state['previousBuildIncludesThisChange'] and not state['phaseClosed']
scope=json.loads((doc/'DeliveryVerification.json').read_text(encoding='utf-8'));assert scope['sourceDrift']==0 and not scope['buildApproved'] and not scope['nativeExecuted']
data=dict(passed=True,linksChecked=len(refs),missing=[],scope='Current Editor delivery only; failed build and incomplete cache after-verification remain explicitly pending')
(doc/'FinalLinks.json').write_text(json.dumps(data,indent=2),encoding='utf-8');print(json.dumps(data))
