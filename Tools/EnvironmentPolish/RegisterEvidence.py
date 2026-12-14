import json,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/EnvironmentPolish_20261130_01';run=sys.argv[1];mode=sys.argv[2]
if mode=='baseline':
    folder=doc/'Collected'/run/'EnvironmentPolish';status='diagnostic';label='BaselineViews';parent=[]
else:
    receipt=json.loads((doc/'Processes'/('player-'+run)/'NativeResult.json').read_text(encoding='utf-8'))
    if not receipt['success']:raise ValueError('Actual successful standalone result required')
    folder=doc/'Players'/run/'Collection';status='candidate';label='NativeViews';parent=['phase9/environment-polish/scenery-v001']
files=[{'path':p.relative_to(root).as_posix(),'role':'preview'} for p in sorted(folder.rglob('*.png'))]
if len(files)<5:raise ValueError('At least five actual camera captures required')
data=dict(id='phase9/environment-polish/'+('baseline-views' if mode=='baseline' else 'native-views'),kind='qa-sheet',status=status,source='authored',parent=parent,files=files,tool={'skill':'unity-debug','script':'Tools/EnvironmentPolish/RunPlayer.cjs' if mode!='baseline' else 'Tools/EnvironmentPolish/Baseline.cjs','version':'1'},note='Actual offscreen production-camera renders. Baseline references and current native evidence remain separate. Not desktop screenshots, visible-player FPS certification, or human art acceptance.')
if mode=='baseline' and run.endswith('-04'):
    data['id']='phase9/environment-polish/baseline-paired-views';label='BaselinePairedViews'
file=doc/'Registry'/(label+'.json');file.write_text(json.dumps(data,indent=2),encoding='utf-8');subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(file)],check=True)
