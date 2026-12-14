import json,sys,subprocess,hashlib
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/LandscapeFinish_20261130_01';registry=Path('C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py');(doc/'Registry').mkdir(exist_ok=True)
existing={json.loads(line)['id'] for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines() if line.strip()}
def record(data):
    if data['id'] in existing:return
    p=doc/'Registry'/(data['id'].replace('/','_')+'.json');p.write_text(json.dumps(data,indent=2),encoding='utf-8');subprocess.run([sys.executable,str(registry),'record','--root',str(root),'--json',str(p)],check=True)
def files(folder,role):return [{'path':p.relative_to(root).as_posix(),'role':role} for p in sorted(folder.rglob('*')) if p.is_file()]
parents=[f'phase9/exterior-kits/{code}/unity-v001' for code in ['d1','d2','d3','d4']]
record(dict(id='phase9/landscape-finish/authored-environment-v001',kind='mesh',status='candidate',source='authored',parent=parents,files=files(root/'Assets/Game/Art/Phase9LandscapeFinish_v001','shipped'),tool={'skill':'unity-3d-level','script':'Assets/Tools/StudioMapIntegration/Editor/LandscapeFinishAuthor.cs','version':'1'},inputs=[{'path':p,'sha256':hashlib.sha256((root/p).read_bytes()).hexdigest()} for p in ['Assets/Game/Resources/VeldrathVegetationLibrary.asset','Assets/Game/Resources/F9RegionalRoads.asset']],note='Seven authorized landscape improvements. Own ground-conforming geometry and materials; original Tripo meshes/textures and original 2D vegetation remain unchanged. Optional scenic loops, no new rewards/canon. No external generations or credit consumption in this task. Human artistic acceptance pending.'))
diagnostic=root/'ArtDirection/diagnostics/LandscapeFinish_20261130_01/Attempt01Assets'
if diagnostic.exists():record(dict(id='phase9/landscape-finish/blocked-layout-attempt01',kind='mesh',status='diagnostic',source='authored',files=files(diagnostic,'source'),tool={'skill':'unity-3d-level','script':'Assets/Tools/StudioMapIntegration/Editor/LandscapeFinishAuthor.cs','version':'initial'},note='Initial offline straight lateral layout rejected due actual collision D1 branch1 before saving the scene. Unshipped own draft assets retained outside Assets; corrected using offline collision-aware route search.'))

if len(sys.argv)>1:
    native=sys.argv[1]
    if not native.replace('-','').isalnum():raise ValueError('Native run id required')
    receipt=json.loads((doc/'Processes'/('player-'+native)/'NativeResult.json').read_text(encoding='utf-8'))
    if not receipt.get('success'):raise ValueError('Completed standalone verification required')
    folder=doc/'Players'/native/'Collection/FourSectors/Landscape'
    captures=[folder/(code+'-'+view+'.png') for code in ['D1','D2','D3','D4'] for view in ['FinishedEntrance','LateralVista']]
    if not all(p.is_file() for p in captures):raise ValueError('Eight actual captures required')
    record(dict(id='phase9/landscape-finish/native-captures-v001',kind='qa-sheet',status='candidate',source='authored',parent=['phase9/landscape-finish/authored-environment-v001'],files=[{'path':p.relative_to(root).as_posix(),'role':'preview'} for p in captures],tool={'skill':'unity-debug','script':'Tools/LandscapeFinish/RunPlayer.cjs','version':'1'},note='Actual production-camera offscreen captures from verified Windows campaign build; not desktop captures or human art approval. Camera/hero unchanged. Nearby geometry/foliage can partly occlude the hero at some angles, including D1 views; human free exploration review remains pending.'))
