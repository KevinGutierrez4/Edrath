import json, sys, subprocess
from pathlib import Path
from datetime import datetime

root = Path(__file__).resolve().parents[2]
doc = root / 'Docs/Phase9/NaturalWayfinding_20261201_01'
registry = 'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py'
(doc / 'Registry').mkdir(exist_ok=True)

def record(data, name):
    target = doc / 'Registry' / name
    if target.exists():
        raise ValueError('Preserve existing registry receipt')
    target.write_text(json.dumps(data, indent=2), encoding='utf-8')
    subprocess.run([sys.executable, registry, 'record', '--root', str(root), '--json', str(target)], check=True)

mode, run = sys.argv[1:3]
diagnostic = mode == 'failed-play'
receipt = json.loads((doc / 'Processes' / (('player-' if mode == 'native' else '') + run) / 'NativeResult.json').read_text(encoding='utf-8'))
if diagnostic:
    if receipt['success'] or not receipt['fresh'] or receipt['nativeExitCode'] != 2 or int(receipt['result']['failed']) != 1:
        raise ValueError('Actual failed visibility diagnostic required')
elif not receipt['success'] or not receipt['fresh']:
    raise ValueError('Passing fresh execution required')
if mode in ('play', 'failed-play'):
    start = datetime.fromisoformat(receipt['startedUtc'].replace('Z', '+00:00')).timestamp()
    end = datetime.fromisoformat(receipt['finishedUtc'].replace('Z', '+00:00')).timestamp()
    pattern = '*/Destination-*.png' if diagnostic else '*/Scope.txt'
    folders = list({p.parent for p in (doc / 'Play').glob(pattern) if start <= p.stat().st_mtime <= end})
    if len(folders) != 1:
        raise ValueError('Unique completed fresh evidence folder required')
    files = sorted(folders[0].glob('*.png'))
elif mode == 'native':
    files = sorted((doc / 'Players' / run / 'FirstLamentExterior' / 'NaturalWayfinding').glob('*.png'))
    if not files:
        files = sorted((doc / 'Players' / run).glob('**/NaturalWayfinding/*.png'))
else:
    raise ValueError('play or native required')
if not (1 <= len(files) <= 3) or (not diagnostic and len(files) != 3):
    raise ValueError('Three actual destination captures required')
record(dict(id='phase9/natural-wayfinding/' + run, kind='qa-sheet', status='diagnostic' if diagnostic else 'candidate', source='authored',
            parent=['phase9/first-lament-route/direction-arrow-v001'],
            files=[dict(path=p.relative_to(root).as_posix(), role='preview') for p in files],
            tool=dict(skill='unity-debug', script='Tools/NaturalWayfinding/RunPlayer.cjs' if mode == 'native' else 'Tools/NaturalWayfinding/Run.cjs', version='1'),
            note='Actual FAILED road-facing diagnostic: lateral Catacumbas label is outside the central HUD guard. Negative evidence; not passing validation or artistic approval.' if diagnostic else 'Actual offscreen production-camera captures. Explicit viewpoint setup; local motor walks only in the dedicated PlayMode test. Not human navigation, gameplay balance or artistic acceptance.'), run + '.json')

records=[json.loads(line) for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines() if line.strip()]
by={}
for r in records: by.setdefault(r['id'],[]).append(r)
ids={key for key in by if key.startswith('phase9/natural-wayfinding/')}
pending=list(ids)
while pending:
    r=by[pending.pop()][-1]
    for parent in list(r.get('parent',[]))+[link['to'] for link in r.get('links',[]) if link.get('to') in by]:
        if parent not in by: raise ValueError('Missing lineage parent '+parent)
        if parent not in ids: ids.add(parent);pending.append(parent)
scoped=doc/'Registry'/'ScopedLedger.jsonl'
scoped.write_text('\n'.join(json.dumps(r,ensure_ascii=False) for r in records if r['id'] in ids)+'\n',encoding='utf-8')
result=subprocess.run([sys.executable,registry,'check','--root',str(root),'--ledger',str(scoped),'--json'],capture_output=True,text=True,encoding='utf-8')
(doc/'Registry'/('Check-'+run+'.json')).write_text(result.stdout,encoding='utf-8')
print('Scoped registry exit',result.returncode)
sys.exit(result.returncode)
