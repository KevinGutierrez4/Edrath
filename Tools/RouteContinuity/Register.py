import json,sys,subprocess
from pathlib import Path
from datetime import datetime
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/RouteContinuity_20261201_01';folder=doc/'Registry';folder.mkdir(exist_ok=True)
registry='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py'
mode=sys.argv[1];run=sys.argv[2] if len(sys.argv)>2 else 'layout'
data=dict(id='phase9/route-continuity/'+run,source='authored',status='candidate',tool=dict(skill='unity-3d-level',script='Assets/Tools/StudioMapIntegration/Editor/RouteContinuityAuthor.cs',version='1'))
if mode=='layout':
    data.update(kind='other',parent=['phase9/natural-finish/environment-v002','phase9/first-lament-route/direction-arrow-v001'],files=[dict(path=p,role='source' if p.endswith('.cs') else 'shipped') for p in ['Assets/Game/Resources/F9RouteContinuity.asset','Assets/Game/Resources/F9RouteContinuity.asset.meta','Assets/Game/Scripts/Phase7/Runtime/RouteContinuityPlan.cs','Assets/Game/Scripts/Phase7/Runtime/VeldrathRouteContinuity.cs','Assets/Game/Scripts/Phase7/Runtime/VeldrathRouteSigns.cs']],note='Authored references and deterministic layout reuse four original meshes/materials; roadside grass, leaves, roots and stone. Existing trees remain 2D. Information posts use the existing interaction owner and no floating text. Candidate, not human approval.')
else:
    receipt=json.loads((doc/'Processes'/(('player-' if mode=='native' else '')+run)/'NativeResult.json').read_text(encoding='utf-8'))
    if not receipt['success'] or not receipt['fresh']:raise ValueError('Actual passing fresh run required')
    if mode=='native':files=sorted((doc/'Players'/run).glob('**/RouteContinuity/*.png'))
    elif mode in ('play','prior-play'):
        start=datetime.fromisoformat(receipt['startedUtc'].replace('Z','+00:00')).timestamp();end=datetime.fromisoformat(receipt['finishedUtc'].replace('Z','+00:00')).timestamp()
        sets=[p.parent for p in (doc/'Play').glob('*/Scope.txt') if start<=p.stat().st_mtime<=end]
        if len(sets)!=1:raise ValueError('Unique fresh completed Play evidence required')
        files=sorted((sets[0]/'Continuity').glob('*.png'))
    else:raise ValueError('layout / play / prior-play / native required')
    if len(files)!=6:raise ValueError('Three actual paired stages required')
    data.update(kind='qa-sheet',parent=['phase9/route-continuity/layout'],files=[dict(path=p.relative_to(root).as_posix(),role='preview') for p in files],tool=dict(skill='unity-debug',script='Tools/RouteContinuity/RunPlayer.cjs' if mode=='native' else 'Tools/RouteContinuity/Run.cjs',version='1'),note='Actual paired offscreen production-camera observations; explicit setup teleports, existing wind/time may differ between frames. No window performance or human art acceptance. UI read assertions are separate from these world-camera images.')
    if mode=='prior-play':
        data['status']='diagnostic';data['parent']=['phase9/natural-finish/environment-v002'];data['inputs']=['Docs/Phase9/RouteContinuity_20261201_01/Processes/continuity-wayfinding-01/VeldrathRouteContinuity.before-root-fix.cs.txt'];data['note']='Historical 156-detail layout before scene-root/counter correction and clearing protection. Actual successful initial input journey; not final-layout acceptance. Failed subsequent legacy foliage assertion retained separately.'
target=folder/(run+'.json')
with target.open('x',encoding='utf-8') as f:json.dump(data,f,indent=2)
subprocess.run([sys.executable,registry,'record','--root',str(root),'--json',str(target)],check=True)
records=[json.loads(line) for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines() if line.strip()];by={}
for r in records:by.setdefault(r['id'],[]).append(r)
ids={key for key in by if key.startswith('phase9/route-continuity/')};pending=list(ids)
while pending:
    r=by[pending.pop()][-1]
    for parent in list(r.get('parent',[]))+[l['to'] for l in r.get('links',[]) if l.get('to') in by]:
        if parent not in by:raise ValueError('Missing parent '+parent)
        if parent not in ids:ids.add(parent);pending.append(parent)
scoped=folder/'ScopedLedger.jsonl';scoped.write_text('\n'.join(json.dumps(r,ensure_ascii=False) for r in records if r['id'] in ids)+'\n',encoding='utf-8')
result=subprocess.run([sys.executable,registry,'check','--root',str(root),'--ledger',str(scoped),'--json'],capture_output=True,text=True,encoding='utf-8');(folder/('Check-'+run+'.json')).write_text(result.stdout,encoding='utf-8');print('Scoped registry exit',result.returncode);sys.exit(result.returncode)
