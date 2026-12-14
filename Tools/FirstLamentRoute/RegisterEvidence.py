import json,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/FirstLamentRoute_20261130_01';run=sys.argv[1]
receipt=json.loads((doc/'Processes'/('player-'+run)/'NativeResult.json').read_text(encoding='utf-8'))
if not receipt['success']:raise ValueError('Actual successful native receipt required')
files=[{'path':p.relative_to(root).as_posix(),'role':'preview'} for p in sorted((doc/'Players'/run).rglob('*.png')) if 'FirstLamentRoute' in p.parts or p.name in ('Encounter1.png','Encounter2.png')]
if len(files)<8:raise ValueError('Actual route, guide and encounter captures required')
data=dict(id='phase9/first-lament-route/native-views-v001',kind='qa-sheet',status='candidate',source='authored',parent=['phase9/first-lament-route/direction-arrow-v001'],files=files,tool={'skill':'unity-debug','script':'Tools/FirstLamentRoute/RunPlayer.cjs','version':'1'},note='Actual offscreen native production-camera renders. Route observation disables encounters temporarily; encounter images come from the real regional integration fixture with injected lethal cleanup. Not visible-window performance, human victories or human artistic acceptance.')
file=doc/'Registry/NativeViews.json';file.write_text(json.dumps(data,indent=2),encoding='utf-8');subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(file)],check=True)
records=[line for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines() if json.loads(line)['id'].startswith('phase9/first-lament-route/')];scoped=doc/'Registry/ScopedLedger.jsonl';scoped.write_text('\n'.join(records)+'\n',encoding='utf-8')
check=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','check','--root',str(root),'--ledger',str(scoped),'--json'],capture_output=True,text=True,encoding='utf-8');(doc/'Registry/ScopedCheck.json').write_text(check.stdout,encoding='utf-8');print('Scoped art-registry check exit',check.returncode);sys.exit(check.returncode)
