import json,sys,subprocess,re
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/PurposefulEncounters_20261201_01';run=sys.argv[1]
receipt=json.loads((doc/'Processes'/('player-'+run)/'NativeResult.json').read_text(encoding='utf-8'));diagnostic=sys.argv[3:]==['diagnostic']
if diagnostic:
    if receipt['success'] or not receipt['fresh'] or not receipt['result']['completed'] or receipt['result']['failed']!=3 or receipt['result']['runtimeErrors']:raise ValueError('Expected initial completed diagnostic failure required')
elif not receipt['success']:raise ValueError('Successful fresh native receipt required')
files=[dict(path=p.relative_to(root).as_posix(),role='preview') for p in sorted((doc/'Players'/run).rglob('*.png')) if 'PurposefulEncounters' in p.parts or 'FirstLamentRoute' in p.parts or re.fullmatch(r'Encounter[1-8]\.png',p.name)]
if len(files)<16:raise ValueError('Actual layout and route captures required')
data=dict(id='phase9/purposeful-encounters/native-views-v001',kind='qa-sheet',status='candidate',source='authored',parent=['phase9/purposeful-encounters/cover-prefab-v001','phase9/first-lament-route/direction-arrow-v001'],files=files,tool=dict(skill='unity-debug',script='Tools/PurposefulEncounters/RunPlayer.cjs',version='1'),note='Actual offscreen production-camera captures in the cumulative Windows player. Spatial walks disable automatic encounters; regional combat fixtures use injected lethal damage. Not human victories, balance acceptance or visible-window performance. Route and encounter arrangement remain candidates for human review.')
file=doc/'Registry/NativeViews.json';file.write_text(json.dumps(data,indent=2),encoding='utf-8')
if diagnostic:
    data['id']='phase9/purposeful-encounters/native-initial-diagnostic-v001';data['status']='diagnostic';data['note']='Actual initial Windows captures; completed run had 901 passing checks and three failed guide-visibility checks. Not a passing native validation, not human acceptance. All negative evidence retained.';file=doc/'Registry/InitialNativeViews.json';file.write_text(json.dumps(data,indent=2),encoding='utf-8')
registry='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py'
subprocess.run([sys.executable,registry,'record','--root',str(root),'--json',str(file)],check=True)
from datetime import datetime
purpose=json.loads((doc/'Processes'/sys.argv[2]/'NativeResult.json').read_text(encoding='utf-8'))
if not purpose['success']:raise ValueError('Passing actual directed PlayMode run required')
start=datetime.fromisoformat(purpose['startedUtc'].replace('Z','+00:00')).timestamp();end=datetime.fromisoformat(purpose['finishedUtc'].replace('Z','+00:00')).timestamp()
folders=[p.parent for p in (doc/'Play').glob('*/Scope.txt') if start<=p.stat().st_mtime<=end]
if len(folders)!=1:raise ValueError('One fresh completed directed capture set required')
live=dict(id='phase9/purposeful-encounters/live-support-play-v001',kind='qa-sheet',status='candidate',source='authored',parent=['phase9/purposeful-encounters/cover-prefab-v001'],files=[dict(path=p.relative_to(root).as_posix(),role='preview') for p in sorted(folders[0].glob('*.png'))],tool=dict(skill='unity-debug',script='Tools/PurposefulEncounters/Run.cjs',version='1'),note='Actual offscreen Editor PlayMode captures. The real support brain heals its injured ally, then decisions are frozen for the live view. Projectile and lethal cleanup are controlled fixtures, not human combat wins or artistic acceptance.')
livefile=doc/'Registry/LivePlayViews.json';livefile.write_text(json.dumps(live,indent=2),encoding='utf-8');subprocess.run([sys.executable,registry,'record','--root',str(root),'--json',str(livefile)],check=True)
records=[line for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines() if json.loads(line)['id'].startswith(('phase9/purposeful-encounters/','phase9/first-lament-route/'))]
scoped=doc/'Registry/ScopedLedger.jsonl';scoped.write_text('\n'.join(records)+'\n',encoding='utf-8')
check=subprocess.run([sys.executable,registry,'check','--root',str(root),'--ledger',str(scoped),'--json'],capture_output=True,text=True,encoding='utf-8');(doc/'Registry/ScopedCheck.json').write_text(check.stdout,encoding='utf-8');print('Scoped registry exit',check.returncode);sys.exit(check.returncode)
