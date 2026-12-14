import json,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/SectorGround_20261130_01';native=sys.argv[1]
if not native.replace('-','').isalnum():raise ValueError('Explicit native run id required')
r=json.loads((doc/'Processes'/('player-'+native)/'NativeResult.json').read_text(encoding='utf-8'))
if not r['success']:raise ValueError('Actual successful player verification required')
folder=doc/'Players'/native/'Collection/FourSectors/Landscape';captures=[folder/(code+'-'+view+'.png') for code in ['D1','D2','D3','D4'] for view in ['FinishedEntrance','LateralVista']]
if not all(p.is_file() for p in captures):raise ValueError('Eight actual frames required')
data=dict(id='phase9/sector-ground/native-captures-v001',kind='qa-sheet',status='candidate',source='authored',parent=['phase9/sector-ground/surfaces-v001'],files=[{'path':p.relative_to(root).as_posix(),'role':'preview'} for p in captures],tool={'skill':'unity-debug','script':'Tools/SectorGround/RunPlayer.cjs','version':'1'},note='Actual production-camera offscreen captures from verified Windows campaign executable. First Lament facade now faces east toward the revised approach; four ground treatments separate sectors from original roads. Not desktop screenshots or human art approval. Trees remain 2D. No generation API credits used.')
file=doc/'Registry/NativeCaptures.json';file.write_text(json.dumps(data,indent=2),encoding='utf-8')
subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(file)],check=True)
