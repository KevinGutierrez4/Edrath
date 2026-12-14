import json,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/FirstLamentRoute_20261130_01';folder=root/sys.argv[1]
receipt=json.loads((doc/'Processes/route-guides-play-01/NativeResult.json').read_text(encoding='utf-8'))
if not receipt['success']:raise ValueError('Executed passing Editor route journey required')
files=[{'path':p.relative_to(root).as_posix(),'role':'preview'} for p in sorted(folder.glob('*.png'))]
if len(files)<8:raise ValueError('Actual route and guide captures required')
data=dict(id='phase9/first-lament-route/play-views-v001',kind='qa-sheet',status='candidate',source='authored',parent=['phase9/first-lament-route/direction-arrow-v001'],files=files,tool={'skill':'unity-debug','script':'Tools/FirstLamentRoute/Run.cjs','version':'1'},note='Actual offscreen production-camera renders from the passing Editor PlayMode route journey. Not standalone verification, visible-window performance or human artistic acceptance. Encounters disabled only for the scenic motor walk; fresh combat/persistence verified separately by the six-test regression.')
file=doc/'Registry/PlayViews.json';file.write_text(json.dumps(data,indent=2),encoding='utf-8');subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(file)],check=True)
records=[line for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines() if json.loads(line)['id'].startswith('phase9/first-lament-route/')];scoped=doc/'Registry/ScopedLedger.jsonl';scoped.write_text('\n'.join(records)+'\n',encoding='utf-8')
check=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','check','--root',str(root),'--ledger',str(scoped),'--json'],capture_output=True,text=True,encoding='utf-8');(doc/'Registry/ScopedCheck.json').write_text(check.stdout,encoding='utf-8');print('Scoped art-registry check exit',check.returncode);sys.exit(check.returncode)
