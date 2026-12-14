import json,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/FirstLamentRoute_20261130_01';(doc/'Registry').mkdir(exist_ok=True)
art=root/'Assets/Game/Art/Phase9FirstLamentRoute_v001'
data=dict(id='phase9/first-lament-route/direction-arrow-v001',kind='mesh',status='candidate',source='authored',files=[{'path':p.relative_to(root).as_posix(),'role':'shipped'} for p in sorted(art.rglob('*')) if p.is_file()],tool={'skill':'unity-3d-level','script':'Assets/Tools/StudioMapIntegration/Editor/FirstLamentRouteAuthor.cs','version':'1'},note='One shared 10-vertex directional board. Existing aged wood material and 2D root prefabs reused without source changes. Three in-world guides on the existing settlement-to-First-Lament road. Human review pending; no external assets, API calls or Tripo credits.')
file=doc/'Registry/DirectionArrow.json';file.write_text(json.dumps(data,indent=2),encoding='utf-8');subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(file)],check=True)
