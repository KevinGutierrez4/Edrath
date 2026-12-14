import json,sys,subprocess
from pathlib import Path
from datetime import datetime
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/PurposefulEncounters_20261201_01';registry='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py'
receipt=json.loads((doc/'Processes/encounters-route-native-aspect-final-02/NativeResult.json').read_text(encoding='utf-8'))
if not receipt['success']:raise ValueError('Actual passing corrected 16:9 route required')
start=datetime.fromisoformat(receipt['startedUtc'].replace('Z','+00:00')).timestamp();end=datetime.fromisoformat(receipt['finishedUtc'].replace('Z','+00:00')).timestamp()
folders=[p.parent for p in (root/'Docs/Phase9/FirstLamentRoute_20261130_01/Play').glob('*/Guide-0-Frame-attempt-1.json') if start<=p.stat().st_mtime<=end]
if len(folders)!=1:raise ValueError('Unique fresh viewport evidence required')
for i in range(3):
    frame=json.loads((folders[0]/f'Guide-{i}-Frame-attempt-1.json').read_text(encoding='utf-8'))
    if abs(frame['aspect']-16/9)>.001 or not frame['visible'] or not frame['fits']:raise ValueError('Actual visible protected 16:9 framing required')
data=dict(id='phase9/first-lament-route/native-aspect-play-views-v001',kind='qa-sheet',status='candidate',source='authored',parent=['phase9/first-lament-route/direction-arrow-v001'],files=[dict(path=(folders[0]/f'Guide-{i}.png').relative_to(root).as_posix(),role='preview') for i in range(3)],tool=dict(skill='unity-debug',script='Tools/PurposefulEncounters/Run.cjs',version='1'),note='Actual corrected Editor PlayMode 16:9 captures, protected labels visible with normal orbit at 6 degrees. Not standalone validation; repeated build stopped for disk space. Human legibility/style approval pending.')
file=doc/'Registry/GuidePlayViews.json';file.write_text(json.dumps(data,indent=2),encoding='utf-8');subprocess.run([sys.executable,registry,'record','--root',str(root),'--json',str(file)],check=True)
from ScopeLedger import check
sys.exit(check(root,doc))
