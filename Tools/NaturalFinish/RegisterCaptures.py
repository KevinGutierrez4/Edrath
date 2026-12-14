import json,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/NaturalFinish_20261130_01';native=sys.argv[1]
if not native.replace('-','').isalnum():raise ValueError('Native id required')
r=json.loads((doc/'Processes'/('player-'+native)/'NativeResult.json').read_text(encoding='utf-8'))
if not r['success']:raise ValueError('Completed successful standalone run required')
folder=doc/'Players'/native/'Collection';captures=[folder/'FourSectors/Landscape'/(code+'-'+view+'.png') for code in ['D1','D2','D3','D4'] for view in ['FinishedEntrance','LateralVista']]+[folder/'NaturalFinish'/(name+'.png') for name in ['RiverShore','WaterPausedA','WaterPausedB','WaterResumed']]
if not all(p.is_file() for p in captures):raise ValueError('Twelve fresh frames required')
data=dict(id='phase9/natural-finish/native-captures',kind='qa-sheet',status='candidate',source='authored',parent=['phase9/natural-finish/environment-v002'],files=[{'path':p.relative_to(root).as_posix(),'role':'preview'} for p in captures],tool={'skill':'unity-debug','script':'Tools/NaturalFinish/RunPlayer.cjs','version':'1'},note='Actual standalone production-camera renders: four sectors, river bank and water-only pause/resume evidence. Offscreen, not desktop screenshots or human art acceptance. Trees remain 2D and original camera/controller are unchanged.')
file=doc/'Registry/NativeCaptures.json';file.write_text(json.dumps(data,indent=2),encoding='utf-8');subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(file)],check=True)
