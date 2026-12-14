import json,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/NaturalFinish_20261130_01';folder=root/'Docs/Phase9/FirstLamentExterior_20261129_01/Play/ccdf7c10f4ac47b184eabdbd32becf24'
captures=sorted((folder/'FourSectors/Landscape').glob('*.png'))+sorted((folder/'NaturalFinish').glob('*.png'))
if len(captures)!=12:raise ValueError('Actual initial frames required')
data=dict(id='phase9/natural-finish/first-water-look',kind='qa-sheet',status='diagnostic',source='authored',parent=['phase9/natural-finish/environment-v002'],files=[{'path':p.relative_to(root).as_posix(),'role':'preview'} for p in captures],tool={'skill':'unity-debug','script':'Tools/NaturalFinish/Run.cjs','version':'first-play'},note='Initial PlayMode5/5 and pause/resume passed technically, but agent visual review found the water pattern too periodic. Comparison frames preserved; own shader revision1 backed up and revised to organic noise. Not final human approval.')
file=doc/'Registry/FirstEditorLook.json';file.write_text(json.dumps(data,indent=2),encoding='utf-8');subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(file)],check=True)
